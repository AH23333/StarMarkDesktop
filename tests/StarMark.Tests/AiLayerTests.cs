#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions.Ai;
using StarMark.Abstractions.I18n;
using StarMark.Integrations.Ai;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// AI 基础层里<b>不需要网络就能成立</b>的那一半：配置闸门、两家的 wire 形式、失败分型。
/// <para>批次 A 刻意把"发什么/读什么"全部做成字符串进字符串出的纯函数——
/// 真机才能验的部分因此只剩下"这个端口到底通不通"，其余都能在这里断言。</para>
/// </summary>
public sealed class AiLayerTests
{
    // ────────── 配置闸门：唯一一处说"能不能用"的地方 ──────────

    [Fact]
    public void OffByDefaultAndThatIsThePoint()
    {
        var fresh = new AiSettings();
        Assert.False(fresh.Enabled);
        Assert.Equal("ai.problem.notEnabled", fresh.Problem()!.Key);   // 键＝表里那颗（⛔ 在产地取词）
        Assert.Equal("AI 功能没有开启", fresh.Problem()!.Render());      // zh 那一格逐字＝搬走前屏幕上那句
    }

    [Fact]
    public void OllamaNeedsNoKey_TheExemptionTheExtensionGotWrongTwice()
    {
        var settings = new AiSettings(Enabled: true, Provider: AiProviderKind.Ollama, Model: "qwen2.5:7b");
        Assert.Null(settings.ApiKey);
        Assert.True(settings.IsUsable);
    }

    [Fact]
    public void ModelNameIsRequiredRegardlessOfChannel()
    {
        Assert.Equal("没有填模型名", new AiSettings(Enabled: true, Model: "   ").Problem()!.Render());
        Assert.Equal("没有填模型名",
            new AiSettings(Enabled: true, Provider: AiProviderKind.OpenAiCompatible, ApiKey: "sk-x").Problem()!.Render());
    }

    [Fact]
    public void LocalChannelMayStayUnencryptedButPublicOneMayNot()
    {
        var viaLocal = new AiSettings(
            Enabled: true, Provider: AiProviderKind.OpenAiCompatible, Model: "m",
            ApiKey: "sk-x", BaseUrl: "http://127.0.0.1:1234/v1");
        Assert.True(viaLocal.IsUsable);                       // LM Studio / Ollama 的 openai 模式就是本机明文

        var viaPublic = viaLocal with { BaseUrl = "http://api.example.com/v1" };
        Assert.Contains("https", viaPublic.Problem()!.Render());        // 带 Key 走公网明文＝把凭据送给路径上任何人
    }

    /// <summary>本机端点不需要 Key：LM Studio 的 openai 服务模式默认不校验 Authorization，
    /// 逼用户编一个假 Key 才能开门，等于把「本机能用」报成「没配好」（P-293 那条豁免的反面）。
    /// <b>公网端点仍必须填</b>：那条要求说的是凭据，不是通道。</summary>
    [Fact]
    public void LocalOpenAiEndpointNeedsNoKey_PublicOneStillDoes()
    {
        var local = new AiSettings(
            Enabled: true, Provider: AiProviderKind.OpenAiCompatible, Model: "qwen2.5-7b-instruct",
            BaseUrl: "http://127.0.0.1:1234/v1");
        Assert.Null(local.ApiKey);
        Assert.True(local.IsUsable);                                     // 本机进程之间没有凭据这回事

        Assert.True((local with { BaseUrl = "http://localhost:1234/v1" }).IsUsable);

        var remote = local with { BaseUrl = "https://api.example.com/v1" };
        Assert.Equal("ai.problem.noApiKey", remote.Problem()!.Key);      // 公网不带凭据：仍然是没配好（键＝表里那颗）
    }

    [Theory]
    [InlineData("", AiProviderKind.OpenAiCompatible)]
    [InlineData("api.openai.com/v1", AiProviderKind.OpenAiCompatible)]
    [InlineData("file:///c:/x", AiProviderKind.OpenAiCompatible)]
    [InlineData("http://:11434", AiProviderKind.Ollama)]
    public void MalformedServiceAddressesAreRejectedEarly(string url, AiProviderKind kind)
        => Assert.NotNull(AiSettings.UrlProblem(url, kind));

    [Fact]
    public void DefaultsArePinnedBecauseTheyAreUserVisibleText()
    {
        var settings = new AiSettings();
        Assert.Equal("http://127.0.0.1:11434", settings.EffectiveOllamaBaseUrl);
        Assert.Equal("https://api.openai.com/v1",
            new AiSettings(Provider: AiProviderKind.OpenAiCompatible).EffectiveBaseUrl);
        // 127.0.0.1 而不是 localhost：后者在 IPv6 优先的机器上先解析到 ::1，而 Ollama 只听 IPv4
        Assert.DoesNotContain("localhost", AiSettings.DefaultOllamaBaseUrl);
    }

    [Fact]
    public void TrailingSlashDoesNotDoubleUpInThePath()
        => Assert.Equal("http://127.0.0.1:11434",
            new AiSettings(OllamaBaseUrl: "http://127.0.0.1:11434///").EffectiveOllamaBaseUrl);

    /// <summary>档位序号是持久化值：改了它，用户设置里那一格就会指向另一个通道。</summary>
    [Theory]
    [InlineData(AiProviderKind.Ollama, 0)]
    [InlineData(AiProviderKind.OpenAiCompatible, 1)]
    public void ProviderNumbersAreNailedDown(AiProviderKind kind, int stored)
        => Assert.Equal(stored, (int)kind);

    [Fact]
    public void WhereWeReachedIsSpelledOutForEachChannel()
    {
        Assert.Equal("本机 Ollama（http://127.0.0.1:11434，模型 a）",
            new AiSettings(Provider: AiProviderKind.Ollama, Model: "a").DescribeWhere().Render());
        Assert.Equal("OpenAI 兼容端点（https://api.openai.com/v1，模型 b）",
            new AiSettings(Provider: AiProviderKind.OpenAiCompatible, Model: "b").DescribeWhere().Render());
    }

    // ────────── 请求体 ──────────

    [Fact]
    public void OllamaBodyMustSayNonStreaming()
    {
        var body = AiWire.OllamaChatBody(
            new AiSettings(Model: "qwen2.5"),
            new AiRequest("只要 JSON", "标题：浏览器扩展"));

        Assert.Contains("\"stream\":false", body);            // 漏了它拿回来的是换行分片，不是一份 JSON
        Assert.Contains("\"model\":\"qwen2.5\"", body);
        Assert.Contains("\"role\":\"system\"", body);
        Assert.Contains("只要 JSON", body);                    // 中文不转义成 \uXXXX：可读性与体积都要
        Assert.Contains("\"num_predict\":1200", body);
    }

    [Fact]
    public void OpenAiBodyUsesItsOwnFieldNames()
    {
        var body = AiWire.OpenAiChatBody(new AiSettings(Model: "gpt-4o-mini"), new AiRequest("s", "u", MaxTokens: 300));

        Assert.Contains("\"max_tokens\":300", body);
        Assert.Contains("\"model\":\"gpt-4o-mini\"", body);
        Assert.DoesNotContain("num_predict", body);            // 两家的字段不能串台
    }

    [Fact]
    public void QuotesAndBracesInThePromptSurviveAsData()
    {
        var body = AiWire.OllamaChatBody(new AiSettings(Model: "m"), new AiRequest("s", "他说\"干净\"并留下 { }"));

        Assert.Contains("\\\"干净\\\"", body);                 // 引号必须转义，否则一整批都发不出去
        Assert.DoesNotContain("他说\"干净\"", body);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("x", false)]
    public void AnEmptyBatchIsRefusedBeforeItReachesTheWire(string user, bool rejected)
    {
        var problem = new AiRequest("s", user).Problem();
        Assert.Equal(rejected, problem is not null);
    }

    [Fact]
    public void OverlongPromptsAreNamedBySize()
    {
        var big = new AiRequest("s", new string('字', AiRequest.MaxPromptChars));
        Assert.NotNull(big.Problem());
        Assert.Contains("缩小批量", big.Problem()!.Render());
    }

    // ────────── 读答复：形状漂移是常态，两种都得认 ──────────

    [Theory]
    [InlineData("""{"message":{"role":"assistant","content":"结果"}}""", "结果")]
    [InlineData("""{"response":"旧的 generate 形式"}""", "旧的 generate 形式")]
    public void OllamaRepliesOfBothShapes(string json, string expected)
        => Assert.Equal(expected, AiWire.ReadOllamaText(json));

    [Theory]
    [InlineData("""{"choices":[{"message":{"content":"甲"}}]}""", "甲")]
    [InlineData("""{"choices":[{"text":"乙"}]}""", "乙")]
    public void OpenAiRepliesOfBothShapes(string json, string expected)
        => Assert.Equal(expected, AiWire.ReadOpenAiText(json));

    /// <summary>
    /// 形状漂移不止"少字段"，还有"字段类型换了"（片833）：代理/中间件把 message 写成字符串或数组、
    /// choices 写成对象、usage 写成一句 n/a、error 写成布尔——JsonNode 对非对象索引器、AsArray() 都会抛
    /// InvalidOperationException（不是 JsonException，TryParse 接不住）。契约同上一格：认不出的形状当没有，
    /// 绝不把异常抛给调用方。
    /// </summary>
    [Theory]
    [InlineData("""{"message":"不是对象"}""")]
    [InlineData("""{"message":["数组"]}""")]
    [InlineData("""{"message":123}""")]
    [InlineData("""{"choices":"不是数组"}""")]
    [InlineData("""{"choices":{"message":{"content":"x"}}}""")]
    [InlineData("""{"choices":123}""")]
    public void WrongTypedReplyFieldsReadAsNothingRatherThanThrowing(string json)
    {
        Assert.Null(AiWire.ReadOllamaText(json));
        Assert.Null(AiWire.ReadOpenAiText(json));
        Assert.Null(AiWire.ReadOpenAiFinishReason(json));
    }

    [Theory]
    [InlineData("""{"error":true}""")]
    [InlineData("""{"error":[1,2]}""")]
    public void WrongTypedErrorFieldsReadAsNothingRatherThanThrowing(string json)
        => Assert.Null(AiWire.ReadErrorText(json));

    [Theory]
    [InlineData("""{"usage":"n/a"}""")]
    [InlineData("""{"usage":42}""")]
    [InlineData("""{"usage":[]}""")]
    public void WrongTypedUsageReadsAsNoUsageInsteadOfThrowing(string json)
        => Assert.Null(AiWire.ReadOpenAiUsage(json));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json at all")]
    [InlineData("""{"choices":[]}""")]
    [InlineData("""{"message":{"content":""}}""")]
    public void UnreadableRepliesReadAsNothingRatherThanCrashing(string? json)
    {
        Assert.Null(AiWire.ReadOllamaText(json));
        Assert.Null(AiWire.ReadOpenAiText(json));
    }

    [Theory]
    [InlineData("""{"error":"model not found"}""", "model not found")]
    [InlineData("""{"error":{"message":"Incorrect API key"}}""", "Incorrect API key")]
    public void BothErrorShapesAreUnwrapped(string json, string expected)
        => Assert.Equal(expected, AiWire.ReadErrorText(json));

    [Fact]
    public void HtmlErrorPagesComeBackAsThemselves()
        => Assert.Contains("<html>", AiWire.ReadErrorText("<html><body>502 Bad Gateway</body></html>")!);

    [Fact]
    public void ModelListsAreReadFromEachShapesOwnField()
    {
        Assert.Equal(new[] { "llama3.2:latest", "qwen2.5:7b" },
            AiWire.ReadOllamaModelNames("""{"models":[{"name":"llama3.2:latest"},{"name":"qwen2.5:7b"}]}"""));
        Assert.Equal(new[] { "gpt-4o-mini" },
            AiWire.ReadOpenAiModelNames("""{"data":[{"id":"gpt-4o-mini"},{"id":null},{"object":"model"}]}"""));
    }

    [Theory]
    [InlineData("qwen2.5", "qwen2.5:7b", false)]      // 家族名相同不算：Ollama 会去找 qwen2.5:latest 而失败
    [InlineData("llama3", "llama3:latest", true)]     // 没写标签＝就是那个 latest
    [InlineData("LLAMA3", "llama3:latest", true)]
    [InlineData("mistral", "llama3:latest", false)]
    public void TagLessModelNamesMatchTheirFamily(string configured, string available, bool found)
        => Assert.Equal(found, AiWire.ListsModel(configured, new[] { available }));

    [Theory]
    [InlineData("glm-5.3-flash", "glm-5.3-flash", true)]     // 真 GLM 真测的形状：远程名没有标签段（P-293）
    [InlineData("GLM-5.3-Flash", "glm-5.3-flash", true)]     // 大小写不敏感照旧
    [InlineData("gpt-4o", "gpt-4o-mini", false)]             // 前缀相同不算：远程名的精确是真精确
    [InlineData("qwen2.5", "qwen2.5:latest", true)]          // Ollama 的 :latest 宽容不因这次收窄而丢
    public void RemoteColonlessNamesMatchExactlyBeforeTagTolerance(string configured, string available, bool found)
        => Assert.Equal(found, AiWire.ListsModel(configured, new[] { available }));

    [Fact]
    public void EmptyModelListIsSaidOutLoud()
    {
        Assert.Equal("（本机一个模型也没有）", AiWire.Preview(Array.Empty<string>()).Render());
        Assert.Equal("a、b", AiWire.Preview(new[] { "a", "b" }).Render());
        Assert.Contains("共 7 个", AiWire.Preview(new[] { "a", "b", "c", "d", "e", "f", "g" }).Render());
    }

    // ────────── 失败分型：决定用户下一步做什么 ──────────

    [Theory]
    [InlineData(null, "unable to connect", AiFailureKind.Unreachable)]
    [InlineData(401, "bad key", AiFailureKind.Unauthorized)]
    [InlineData(403, "forbidden", AiFailureKind.Unauthorized)]
    [InlineData(429, "slow down", AiFailureKind.RateLimited)]
    [InlineData(408, null, AiFailureKind.TimedOut)]
    [InlineData(504, null, AiFailureKind.TimedOut)]
    [InlineData(500, "boom", AiFailureKind.ServiceError)]
    [InlineData(400, "bad request", AiFailureKind.BadResponse)]
    [InlineData(404, "no route", AiFailureKind.BadResponse)]
    // 额度耗尽是"掏钱"的事，和"太快了等一等"分开分型（P-297）——用户下一步完全不同
    [InlineData(402, "payment required", AiFailureKind.QuotaExhausted)]
    [InlineData(429, "You exceeded your current quota, please check your plan and billing details", AiFailureKind.QuotaExhausted)]
    [InlineData(429, "insufficient_quota", AiFailureKind.QuotaExhausted)]
    [InlineData(429, "Insufficient balance", AiFailureKind.QuotaExhausted)]
    [InlineData(429, "余额不足", AiFailureKind.QuotaExhausted)]
    public void StatusCodesMapToKinds(int? status, string? body, AiFailureKind expected)
        => Assert.Equal(expected, AiFailures.FromStatus(status, body));

    [Fact]
    public void KindsSplitIntoRetryableAndFatal()
    {
        // 网络抖/限流/超时/5xx/看不懂 ⇒ 值得再试一次；配置/名字/钥匙/余额/格式 ⇒ 再试一百次也一样
        foreach (AiFailureKind kind in Enum.GetValues<AiFailureKind>())
        {
            var expected = kind is AiFailureKind.Unreachable or AiFailureKind.RateLimited
                or AiFailureKind.TimedOut or AiFailureKind.ServiceError or AiFailureKind.Unknown;
            Assert.Equal(expected, AiFailures.IsRetryable(kind));
        }
    }

    [Fact]
    public void TheQuotaReasonTellsWhereToTopUp()
    {
        var where = new AiSettings(Provider: AiProviderKind.Ollama, Model: "q").DescribeWhere();
        var reason = AiFailures.Reason(AiFailureKind.QuotaExhausted,
            LocMessage.Of("common.rawValue", "余额不足"), where).Render();
        Assert.Contains("充值", reason);
        Assert.Contains("余额不足", reason);   // 服务商原话跟着走——用户对账时靠它认出是哪笔账
    }

    // ────────── 截断分型（P-298 丙）：帽不够装与协议不认是两堵墙 ──────────

    [Theory]
    [InlineData("""{"choices":[{"message":{"content":"x"},"finish_reason":"stop"}]}""", "stop")]
    [InlineData("""{"choices":[{"message":{"content":"x"},"finish_reason":"length"}]}""", "length")]
    [InlineData("""{"choices":[{"message":{"content":"x"}}]}""", null)]
    [InlineData("""{"choices":[]}""", null)]
    public void OpenAiFinishReasonIsReadFromTheFirstChoice(string json, string? expected)
        => Assert.Equal(expected, AiWire.ReadOpenAiFinishReason(json));

    [Theory]
    [InlineData("""{"message":{"content":"x"},"done_reason":"stop"}""", "stop")]
    [InlineData("""{"message":{"content":"x"},"done_reason":"length"}""", "length")]
    [InlineData("""{"message":{"content":"x"}}""", null)]
    public void OllamaDoneReasonIsReadWhereOllamaPutsIt(string json, string? expected)
        => Assert.Equal(expected, AiWire.ReadOllamaDoneReason(json));

    [Fact]
    public void TruncationIsFatalBecauseTheSameCapHitsEveryRetry()
        => Assert.False(AiFailures.IsRetryable(AiFailureKind.Truncated));   // 同帽重试＝再撞同一堵墙：熔断省 token（P-298 丙）

    /// <summary>拿脚本化的 <c>HttpMessageHandler</c> 顶替网络（GitHub 那一族同款台架）：
    /// 截断三态是 provider 把 JSON 翻成 <see cref="AiReply"/> 的那段逻辑，真网测不到——
    /// 服务不会按测试的需要正好回一个 <c>finish_reason=length</c>。</summary>
    private sealed class StubbedHandler : HttpMessageHandler
    {
        private readonly string _body;
        public StubbedHandler(string body) => _body = body;
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json"),
            });
        }
    }

    private static OpenAiCompatibleProvider OpenAiOver(string body)
        => new(new HttpClient(new StubbedHandler(body)));

    private static OllamaProvider OllamaOver(string body)
        => new(new HttpClient(new StubbedHandler(body)));

    private static AiSettings UsableOpenAi => new(Enabled: true, Provider: AiProviderKind.OpenAiCompatible,
        Model: "m", ApiKey: "sk-x", BaseUrl: "https://api.example.com/v1");

    private static AiSettings UsableOllama => new(Enabled: true, Provider: AiProviderKind.Ollama,
        Model: "qwen2.5:7b");

    [Fact]
    public async Task AnEmptyOpenAiReplyCutByTheCapIsTypedTruncatedAndCarriesItsRealUsage()
    {
        using var provider = OpenAiOver(
            """{"choices":[{"message":{"content":""},"finish_reason":"length"}],"usage":{"prompt_tokens":10,"completion_tokens":1200}}""");
        var reply = await provider.CompleteAsync(UsableOpenAi, new AiRequest("s", "u", MaxTokens: 1200),
            CancellationToken.None);

        Assert.False(reply.Ok);
        Assert.Equal(AiFailureKind.Truncated, reply.Failure);   // 旧分型把它误报成 BadResponse——P-298 丙要拆的混型
        Assert.Equal(1200, reply.Usage!.OutputTokens);          // 丁：真账随 Fail 带出——那批 token 服务已计费
        Assert.Contains("1200", reply.Detail!.Render());        // 帽值进了那半句，用户看得到该调哪一格
    }

    [Fact]
    public async Task AnEmptyOllamaReplyCutByTheCapIsTypedTruncatedToo()
    {
        using var provider = OllamaOver(
            """{"message":{"content":""},"done_reason":"length","prompt_eval_count":10,"eval_count":1200}""");
        var reply = await provider.CompleteAsync(UsableOllama, new AiRequest("s", "u", MaxTokens: 1200),
            CancellationToken.None);

        Assert.False(reply.Ok);
        Assert.Equal(AiFailureKind.Truncated, reply.Failure);   // 两家对称臂：判型同一条路，差别的只有字段名
        Assert.Equal(1200, reply.Usage!.OutputTokens);
    }

    [Fact]
    public async Task AHalfOpenAiAnswerCutByTheCapStaysOkAndIsFlagged()
    {
        using var provider = OpenAiOver(
            """{"choices":[{"message":{"content":"1: tool"},"finish_reason":"length"}],"usage":{"prompt_tokens":10,"completion_tokens":1200}}""");
        var reply = await provider.CompleteAsync(UsableOpenAi, new AiRequest("s", "u"), CancellationToken.None);

        Assert.True(reply.Ok);                                   // 答了一半：正文照常成功，提案不丢（GLM 半行变体）
        Assert.Equal("1: tool", reply.Text);
        Assert.Equal(AiWire.CutOffReason, reply.FinishReason);   // 截断标带出去，由编排层汇成「没答完」那半句
    }

    [Fact]
    public async Task AFullOpenAiAnswerCarriesNoCutFlag()
    {
        using var provider = OpenAiOver(
            """{"choices":[{"message":{"content":"1: tool"},"finish_reason":"stop"}],"usage":{"prompt_tokens":10,"completion_tokens":30}}""");
        var reply = await provider.CompleteAsync(UsableOpenAi, new AiRequest("s", "u"), CancellationToken.None);

        Assert.True(reply.Ok);
        Assert.Null(reply.FinishReason);                         // 答完即止：与被切齐的批在状态行上分得开
    }

    [Theory]
    [InlineData("model \"qwen2.5:7b\" not found")]
    [InlineData("no such model")]
    [InlineData("The model does not exist.")]
    public void A404ThatNamesTheModelIsADifferentThingThanA404OnARoute(string body)
        => Assert.Equal(AiFailureKind.ModelNotFound, AiFailures.FromStatus(404, body));

    [Fact]
    public void EveryReasonTellsWhereToLook()
    {
        var where = new AiSettings(Provider: AiProviderKind.Ollama, Model: "q").DescribeWhere();
        foreach (AiFailureKind kind in Enum.GetValues<AiFailureKind>())
        {
            var reason = AiFailures.Reason(kind, LocMessage.Of("common.rawValue", "x"), where).Render();
            Assert.False(string.IsNullOrWhiteSpace(reason));
            // "连不上/模型名不对"这两类必须指名地址，否则用户不知道改哪一格；
            // "未配置"要说的是"去设置那一栏"。超时不同：该改的是模型或时限，地址写对了也一样会超时。
            if (kind is AiFailureKind.Unreachable or AiFailureKind.ModelNotFound)
                Assert.Contains("Ollama", reason);
            if (kind == AiFailureKind.NotConfigured)
                Assert.Contains("设置", reason);
        }
    }

    [Fact]
    public void LongServiceReasonsDoNotBreakTheRow()
    {
        // 明细的压平与截断要到"贴上去那一刻"才算（那颗实参交的是还没算过的东西）⇒ 这里比的是 Render 之后
        var reason = AiFailures.Reason(AiFailureKind.ServiceError,
            LocMessage.Of("common.rawValue", new string('长', 400)), LocMessage.Of("common.rawValue", "w")).Render();
        Assert.True(reason.Length < 200, reason.Length.ToString());
        Assert.DoesNotContain("\n", reason);
    }

    [Fact]
    public void InventoryReportCarriesChannelListAndVerdict()
    {
        var ok = new AiModelInventory(true, new[] { "llama3", "qwen2.5:7b" });
        var where = LocMessage.Of("common.rawValue", "本机 Ollama");
        Assert.Contains("✓", ok.Explain(where, "qwen2.5:7b").Render());

        var miss = ok.Explain(where, "mistral").Render();
        Assert.Contains("没有", miss);
        Assert.Contains("llama3", miss);                      // 报"现有几个"是这一步唯一有用的信息
    }

    // ────────── 网关：闸门在前，网络在后 ──────────

    [Fact]
    public async Task UnconfiguredSettingsNeverTouchTheNetwork()
    {
        using var gateway = new AiGateway();
        var reply = await gateway.CompleteAsync(new AiSettings(Enabled: false, Model: null),
            new AiRequest("s", "u"), CancellationToken.None);

        Assert.False(reply.Ok);
        Assert.Equal(AiFailureKind.NotConfigured, reply.Failure);
        Assert.Contains("没有开启", reply.Detail!.Render());
    }

    [Fact]
    public async Task ProbingIsAllowedWhileUnconfigured_ItIsHowOneGetsConfigured()
    {
        using var gateway = new AiGateway();
        // 端口上没人监听：要拿到"连不上 + 连的是哪儿"，而不是被闸门挡下来说"你还没配置"
        var probe = await gateway.ProbeAsync(
            new AiSettings(Provider: AiProviderKind.Ollama, Model: "m", OllamaBaseUrl: "http://127.0.0.1:1"),
            CancellationToken.None);

        Assert.False(probe.Ok);
        Assert.Contains("127.0.0.1:1", probe.Report.Render());
        Assert.Contains("没在服务端口上监听", probe.Report.Render());
    }

    [Fact]
    public async Task ProbeRefusesToSendAnApiKeyOverPublicPlainHttpButStillProbesLoopback()
    {
        var handler = new StubbedHandler("""{"data":[{"id":"m"}]}""");
        using var http = new HttpClient(handler);
        using var gateway = new AiGateway(http);
        var publicPlain = new AiSettings(Enabled: true, Provider: AiProviderKind.OpenAiCompatible,
            Model: "m", ApiKey: "sk-secret", BaseUrl: "http://api.example.com/v1");

        var blocked = await gateway.ProbeAsync(publicPlain, CancellationToken.None);
        Assert.False(blocked.Ok);
        Assert.Equal("ai.problem.insecureUrl", blocked.Report.Key);
        Assert.Equal(0, handler.Calls);   // 旧码这里已把 Bearer Key 明文发出（Calls=1）

        var allowed = await gateway.ProbeAsync(publicPlain with { BaseUrl = "http://127.0.0.1:9/v1" },
            CancellationToken.None);
        Assert.True(allowed.Ok);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task ACallTheServiceRefusesSurfacesTheServiceOwnWords()
    {
        using var gateway = new AiGateway();
        var reply = await gateway.CompleteAsync(
            new AiSettings(Enabled: true, Provider: AiProviderKind.OpenAiCompatible,
                Model: "nope", ApiKey: "sk-x", BaseUrl: "http://127.0.0.1:1/v1"),
            new AiRequest("s", "u", TimeoutSeconds: 5), CancellationToken.None);
        Assert.False(reply.Ok);
        Assert.Equal(AiFailureKind.Unreachable, reply.Failure);   // 连不上就说是连不上，别报成"答的形式不对"
    }

    [Fact]
    public void UnknownProviderNumberHasANameInItsComplaint()
    {
        using var gateway = new AiGateway();
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => gateway.Of((AiProviderKind)99));
        Assert.Equal("kind", ex.ParamName);
    }

    // ────────── 注入的 HttpClient 是调用方的财产：Dispose 只收自己 new 的那一颗 ──────────

    [Fact]
    public async Task DisposingOllama_LeavesAnInjectedHttpClientUsable()
    {
        // 片429 归属旗：provider 的 Dispose ⛔ 顺手带走注入的 HttpClient（与 RssClient._ownsClient／
        // TrendingFetcher._ownsHttp／OpenMeteoClient._ownsHttp 同一口径）——共享同一实例的下一个
        // 使用者会拿到已被关闭的连接池。旧实现（无条件 Dispose）在第一段结束就把注入的那颗关了，
        // 第二发会当场抛——这条测就是为它写的。
        var handler = new StubbedHandler("""{"message":{"content":"好"},"done_reason":"stop"}""");
        var injected = new HttpClient(handler);
        using (var first = new OllamaProvider(injected))
        {
            Assert.True((await first.CompleteAsync(UsableOllama, new AiRequest("s", "u"), CancellationToken.None)).Ok);
        }
        using (var second = new OllamaProvider(injected))
        {
            Assert.True((await second.CompleteAsync(UsableOllama, new AiRequest("s", "u"), CancellationToken.None)).Ok);
        }
        injected.Dispose();
    }

    [Fact]
    public async Task DisposingOpenAiCompatible_LeavesAnInjectedHttpClientUsable()
    {
        // 对称臂：两家的构造形状相同，归属旗的纪律也必须相同——只修一头另一头迟早回潮。
        var handler = new StubbedHandler("""{"choices":[{"message":{"content":"好"},"finish_reason":"stop"}]}""");
        var injected = new HttpClient(handler);
        using (var first = new OpenAiCompatibleProvider(injected))
        {
            Assert.True((await first.CompleteAsync(UsableOpenAi, new AiRequest("s", "u"), CancellationToken.None)).Ok);
        }
        using (var second = new OpenAiCompatibleProvider(injected))
        {
            Assert.True((await second.CompleteAsync(UsableOpenAi, new AiRequest("s", "u"), CancellationToken.None)).Ok);
        }
        injected.Dispose();
    }

    [Fact]
    public async Task AnOversized200ChatReplyIsRefusedAsTooBigInsteadOfAnEmptyReply()
    {
        var huge = new string('x', (int)AiHttp.MaxReplyBytes + 1);
        using var openAi = OpenAiOver(huge);
        var openAiReply = await openAi.CompleteAsync(UsableOpenAi, new AiRequest("s", "u"), CancellationToken.None);
        Assert.False(openAiReply.Ok);
        Assert.Equal(AiFailureKind.BadResponse, openAiReply.Failure);
        Assert.Equal("ai.transport.replyTooBig", openAiReply.Detail!.Key);

        using var ollama = OllamaOver(huge);
        var ollamaReply = await ollama.CompleteAsync(UsableOllama, new AiRequest("s", "u"), CancellationToken.None);
        Assert.False(ollamaReply.Ok);
        Assert.Equal(AiFailureKind.BadResponse, ollamaReply.Failure);
        Assert.Equal("ai.transport.replyTooBig", ollamaReply.Detail!.Key);
    }

    [Fact]
    public async Task AnOversized200ModelListIsRefusedAsTooBigInsteadOfAnUnreadableList()
    {
        var huge = new string('x', (int)AiHttp.MaxReplyBytes + 1);
        using var openAi = OpenAiOver(huge);
        var openAiInventory = await openAi.ListModelsAsync(UsableOpenAi, CancellationToken.None);
        Assert.False(openAiInventory.Ok);
        Assert.Equal(AiFailureKind.BadResponse, openAiInventory.Failure);
        Assert.Equal("ai.transport.replyTooBig", openAiInventory.Detail!.Key);

        using var ollama = OllamaOver(huge);
        var ollamaInventory = await ollama.ListModelsAsync(UsableOllama, CancellationToken.None);
        Assert.False(ollamaInventory.Ok);
        Assert.Equal(AiFailureKind.BadResponse, ollamaInventory.Failure);
        Assert.Equal("ai.transport.replyTooBig", ollamaInventory.Detail!.Key);
    }
}
