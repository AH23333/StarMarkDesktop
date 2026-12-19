#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions.Ai;
using StarMark.Abstractions.I18n;
using StarMark.Core.Ai;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// ㉜AI 摘要（片385·P-337）里<b>不需要模型</b>的那一半：提示词（答复语言点名・字段裁剪・README
/// 摘录收口）与编排（截断升帽・可重试退避・致命即停・空正文算失败・异常收口）。
/// 调用以委托注入（界面给 AiGateway，这里给假答复——<see cref="AiClassifyTests"/> 同一条缝）。
/// <para>服务面（预算闸/通道判定/用量入账）的接线由 <c>AiSummaryUiGateTests</c> 按源码守门
/// （测试工程不引用 StarMark.UI，构造不了那一侧）。</para>
/// </summary>
public sealed class AiSummaryTests
{
    private static SummaryInput Input(
        long id = 7, string title = "star desktop", string? description = "A desktop bookmarks app",
        string? readme = "# StarMark\nDesktop bookmarks with AI.",
        IReadOnlyList<string>? excerpts = null, string? uri = "https://github.com/a/star-desktop") => new(
        id, title, uri, description, readme, excerpts, AppLanguage.Chinese);

    /// <summary>假通道：按序吐出预置的答复，把每一发请求都记下来（帽/超时/提示词的断言全靠它）。</summary>
    private sealed class FakeCall
    {
        private readonly Queue<AiReply> _replies;
        public List<AiRequest> Requests { get; } = new();
        public FakeCall(params AiReply[] replies) => _replies = new Queue<AiReply>(replies);
        public Task<AiReply> Invoke(AiRequest request)
        {
            Requests.Add(request);
            return Task.FromResult(_replies.Count > 0
                ? _replies.Dequeue()
                : throw new InvalidOperationException("测试里没料到还有这一发"));
        }
    }

    // ────────── 提示词 ──────────

    [Theory]
    [InlineData(AppLanguage.Chinese, "简体中文")]
    [InlineData(AppLanguage.English, "English")]
    [InlineData(AppLanguage.Japanese, "日本語")]
    public void SystemPromptNamesTheAnswerLanguageInItsOwnScript(AppLanguage language, string selfName)
    {
        var prompt = SummaryPrompt.System(language);
        // 答复语言跟界面走（摘要是念给人读的一句话）：用语言自己的写法点名——
        // 模型认得「简体中文」远胜 "Chinese"（AppLanguages.SelfName 的存在理由）。
        Assert.Contains("Reply in " + selfName + ".", prompt);
        // 一两句话的纪律写进提示词：不写，模型就爱铺陈。
        Assert.Contains("one or two plain sentences", prompt);
    }

    [Fact]
    public void UserPromptCarriesTheFieldsAndSkipsTheEmptyOnes()
    {
        var full = SummaryPrompt.User(Input());
        Assert.Contains("Title: star desktop", full);
        Assert.Contains("Uri: https://github.com/a/star-desktop", full);
        Assert.Contains("Description: A desktop bookmarks app", full);
        Assert.Contains("README excerpt (offline snapshot):", full);
        Assert.Contains("# StarMark", full);

        // 空白字段整段不发：占一行「Description:」只会教模型把空槽当「没有描述」这件事本身答出来
        var thin = SummaryPrompt.User(Input(description: "   ", readme: null));
        Assert.DoesNotContain("Description:", thin);
        Assert.DoesNotContain("README", thin);
    }

    [Fact]
    public void ReadmeExcerptIsCappedAndBlankNormalized()
    {
        // 空白（含纯空格）→ null（＝「没有快照」那条路）
        Assert.Null(SummaryPrompt.TrimReadme(null));
        Assert.Null(SummaryPrompt.TrimReadme("   "));
        // 没超长原样返回（不许多长出省略号）
        Assert.Equal("# Hi", SummaryPrompt.TrimReadme("# Hi"));
        // 超长截到上限并补省略号：省略号是给模型看的诚实（「后面还有」，不截是把它当全文）
        var capped = SummaryPrompt.TrimReadme(new string('字', SummaryPrompt.MaxReadmeChars + 700));
        Assert.EndsWith("…", capped);
        Assert.True(capped!.Length <= SummaryPrompt.MaxReadmeChars + 1, "截完的长度要留在上限（＋省略号）内");
    }

    // ────────── 编排：一发成 ──────────

    [Fact]
    public async Task HappyPathReturnsTrimmedTextWithUsageAndFloorCap()
    {
        var usage = new AiUsage(120, 40, false);
        var call = new FakeCall(AiReply.Success("  一句话总结。  ", usage));

        var outcome = await SummaryRunner.SummarizeAsync(Input(), call.Invoke, CancellationToken.None,
            timeoutSeconds: 77);

        Assert.True(outcome.Ok);
        Assert.Equal("一句话总结。", outcome.Text);
        Assert.Null(outcome.Error);
        Assert.Equal(1, outcome.Attempts);
        Assert.Same(usage, outcome.Usage);

        var request = call.Requests.Single();
        // 首发的帽站在 ClassifyRunner.MinBatchMaxTokens 地板上（P-298 甲：思考型模型把帽全花在推理上
        // 正文零字；帽是天花板不是成本）——数字引用那边，一处不改两处跟着动
        Assert.Equal(ClassifyRunner.MinBatchMaxTokens, request.MaxTokens);
        Assert.Equal(77, request.TimeoutSeconds);
        Assert.Contains("简体中文", request.SystemPrompt);
        Assert.Contains("star desktop", request.UserPrompt);
    }

    [Fact]
    public async Task TruncatedReplyRaisesCapOnceAndCombinesUsage()
    {
        var first = new AiUsage(100, 50, false);
        var second = new AiUsage(200, 80, true);
        var call = new FakeCall(
            new AiReply(false, null, AiFailureKind.Truncated, Usage: first),
            AiReply.Success("升帽后答出的那句话", second));

        var outcome = await SummaryRunner.SummarizeAsync(Input(), call.Invoke, CancellationToken.None);

        Assert.True(outcome.Ok);
        Assert.Equal(2, outcome.Attempts);
        // P-300：升帽才是换墙的高度；两发的总账并一笔——撞墙那一发已花的真账不许在救回之后消失
        Assert.Equal(2, call.Requests.Count);
        Assert.Equal(ClassifyRunner.MaxBatchMaxTokens, call.Requests[1].MaxTokens);
        var spent = outcome.Usage!;
        Assert.Equal(300, spent.InputTokens);
        Assert.Equal(130, spent.OutputTokens);
        Assert.True(spent.Estimated);
    }

    [Fact]
    public async Task TruncatedAtTheCapStopsInsteadOfLooping()
    {
        var call = new FakeCall(
            new AiReply(false, null, AiFailureKind.Truncated),
            new AiReply(false, null, AiFailureKind.Truncated));

        var outcome = await SummaryRunner.SummarizeAsync(Input(), call.Invoke, CancellationToken.None);

        // 帽已到天花板再撞还是 Truncated ⇒ 收口：同帽再发是再撞同一堵墙
        Assert.False(outcome.Ok);
        Assert.Equal(AiFailureKind.Truncated, outcome.Failure);
        Assert.Equal(2, outcome.Attempts);
        Assert.Equal(2, call.Requests.Count);
    }

    [Fact]
    public async Task RetryableFailureBacksOffThenSucceeds()
    {
        var call = new FakeCall(
            AiReply.Fail(AiFailureKind.Unreachable),
            AiReply.Success("重试后答出的那句话"));
        var waits = new List<TimeSpan>();

        var outcome = await SummaryRunner.SummarizeAsync(Input(), call.Invoke, CancellationToken.None,
            wait: (delay, _) => { waits.Add(delay); return Task.CompletedTask; });

        Assert.True(outcome.Ok);
        Assert.Equal(2, outcome.Attempts);
        // 退避档引用 ClassifyRunner（P-297 的定值只有一份）
        Assert.Equal(TimeSpan.FromSeconds(ClassifyRunner.FirstRetryDelaySeconds), waits.Single());
    }

    [Fact]
    public async Task RetryAfterHeaderIsClampedToTheClassifyCeiling()
    {
        var call = new FakeCall(
            AiReply.Fail(AiFailureKind.RateLimited, retryAfterSeconds: 600),
            AiReply.Success("好"));
        var waits = new List<TimeSpan>();

        var outcome = await SummaryRunner.SummarizeAsync(Input(), call.Invoke, CancellationToken.None,
            wait: (delay, _) => { waits.Add(delay); return Task.CompletedTask; });

        // 服务说「十分钟后再来」不等于「用户愿意等」：夹到 MaxRetryAfterSeconds（ClassifyRunner 同款）
        Assert.True(outcome.Ok);
        Assert.Equal(TimeSpan.FromSeconds(ClassifyRunner.MaxRetryAfterSeconds), waits.Single());
    }

    [Fact]
    public async Task FatalFailureDoesNotRetry()
    {
        var call = new FakeCall(AiReply.Fail(AiFailureKind.Unauthorized));

        var outcome = await SummaryRunner.SummarizeAsync(Input(), call.Invoke, CancellationToken.None);

        // 致命型（Key 被拒）即停：重试只是把同一堵墙再撞两遍
        Assert.False(outcome.Ok);
        Assert.Single(call.Requests);
        Assert.Equal(AiFailureKind.Unauthorized, outcome.Failure);
        Assert.Equal("ai.failure.unauthorized", outcome.Error?.Key);
    }

    [Fact]
    public async Task BlankAnswerIsAFailureNotAnEmptySuccess()
    {
        var call = new FakeCall(AiReply.Success("   "));

        var outcome = await SummaryRunner.SummarizeAsync(Input(), call.Invoke, CancellationToken.None);

        // 答了但正文一个字不剩：「总结：」吊着一个空回执比一句「没给出内容」更让人摸不着头脑
        Assert.False(outcome.Ok);
        Assert.Equal("ai.summary.blank", outcome.Error?.Key);
        Assert.Equal(AiFailureKind.BadResponse, outcome.Failure);
    }

    [Fact]
    public async Task CallExceptionBecomesAFailedOutcome()
    {
        Task<AiReply> Boom(AiRequest _) => throw new InvalidOperationException("boom");

        var outcome = await SummaryRunner.SummarizeAsync(Input(), Boom, CancellationToken.None);

        // 没料到的异常收成一句话，而不是把弹窗晾在「正在总结…」上
        Assert.False(outcome.Ok);
        Assert.Equal("ai.summary.failed", outcome.Error?.Key);
        Assert.Equal(1, outcome.Attempts);
    }

    // ────────── 问答（片386·P-337 第二刀「README 问答」） ──────────

    [Fact]
    public void AskSystemNamesTheLanguageAndBansInvention()
    {
        var prompt = SummaryPrompt.AskSystem(AppLanguage.Japanese);
        // 答复语言跟界面走：用语言自己的写法点名（与总结同一张脸）
        Assert.Contains("Reply in 日本語.", prompt);
        // 诚实纪律：材料里没有的就直说没有——README 问答的答案全靠快照原文，编一个「它支持 X」
        // 比一句「材料里没写」糟糕得多
        Assert.Contains("say so honestly", prompt);
        // 开场白/markdown 禁令照钉
        Assert.Contains("No preamble, no markdown", prompt);
    }

    [Fact]
    public void AskUserCarriesFieldsSummaryTurnsAndQuestion_SkipsEmptySections()
    {
        var turns = new[] { new ChatTurn("支持标签吗？", "支持，还能自动打标。") };
        var prompt = SummaryPrompt.AskUser(Input(), "一句话总结。", turns, "  它要钱吗？  ");
        Assert.Contains("Title: star desktop", prompt);
        Assert.Contains("Summary: 一句话总结。", prompt);
        Assert.Contains("Earlier questions and answers:", prompt);
        Assert.Contains("Q: 支持标签吗？", prompt);
        Assert.Contains("A: 支持，还能自动打标。", prompt);
        // 问题先 Trim 再进提示词
        Assert.Contains("Question: 它要钱吗？", prompt);

        // 空段整段不发（与 User 同纪律）：没有总结没有往轮 ⇒ 那两节不出现，问答照走
        var thin = SummaryPrompt.AskUser(Input(), null, Array.Empty<ChatTurn>(), "要钱吗");
        Assert.DoesNotContain("Summary:", thin);
        Assert.DoesNotContain("Earlier", thin);
        Assert.Contains("Question: 要钱吗", thin);
    }

    [Fact]
    public void AskUserKeepsOnlyTheLastTurnsAndCapsEachPiece()
    {
        // 超往轮帽只留最近的（老问题让位给新问题——把 token 烧在旧账上不值）
        var turns = Enumerable.Range(0, 8).Select(i => new ChatTurn("问题" + i, "答" + i)).ToArray();
        var prompt = SummaryPrompt.AskUser(Input(), null, turns, "q");
        for (var i = 0; i < turns.Length - SummaryPrompt.MaxHistoryTurns; i++)
            Assert.DoesNotContain("Q: 问题" + i, prompt);
        Assert.Contains("Q: 问题" + (turns.Length - SummaryPrompt.MaxHistoryTurns), prompt);
        Assert.Contains("Q: 问题7", prompt);

        // 单轮问/答超长各截到 MaxHistoryChars 并补省略号（省略号是给模型看的诚实——「后面还有」）
        var longTurn = new[] { new ChatTurn(new string('问', SummaryPrompt.MaxHistoryChars + 300), "短答") };
        var capped = SummaryPrompt.AskUser(Input(), null, longTurn, "q");
        var qLine = capped.Split('\n').First(line => line.StartsWith("Q: ", StringComparison.Ordinal));
        Assert.EndsWith("…", qLine);
        Assert.True(qLine.Length <= "Q: ".Length + SummaryPrompt.MaxHistoryChars + 1, "截完的长度要留在上限（＋省略号）内");
    }

    [Fact]
    public void AskUserTrimsAndCapsTheQuestion()
    {
        var question = "  " + new string('啥', SummaryPrompt.MaxQuestionChars + 100) + "  ";
        var prompt = SummaryPrompt.AskUser(Input(), null, Array.Empty<ChatTurn>(), question);
        var line = prompt.Split('\n').Single(l => l.StartsWith("Question: ", StringComparison.Ordinal));
        // 用户手滑粘一整段进问框：超长截到 MaxQuestionChars 并补省略号，空白先剥掉
        Assert.EndsWith("…", line);
        Assert.True(line.Length <= "Question: ".Length + SummaryPrompt.MaxQuestionChars + 1, "截完的长度要留在上限（＋省略号）内");
    }

    [Fact]
    public async Task AskHappyPathSendsTheAskPromptAndReturnsText()
    {
        var call = new FakeCall(AiReply.Success("  不要钱，MIT 协议。  "));

        var outcome = await SummaryRunner.AskAsync(Input(), "总结", new[] { new ChatTurn("q1", "a1") },
            "要钱吗", call.Invoke, CancellationToken.None, timeoutSeconds: 66);

        Assert.True(outcome.Ok);
        Assert.Equal("不要钱，MIT 协议。", outcome.Text);
        Assert.Equal(1, outcome.Attempts);
        var request = call.Requests.Single();
        // 历史扁平化进单发提示（AiRequest 只有 System+User 两格）：总结/往轮/问题都在 UserPrompt 里
        Assert.Contains("Reply in 简体中文", request.SystemPrompt);
        Assert.Contains("Summary: 总结", request.UserPrompt);
        Assert.Contains("Q: q1", request.UserPrompt);
        Assert.Contains("Question: 要钱吗", request.UserPrompt);
        // 帽的地板与总结同站（P-298 甲——数字引用 ClassifyRunner，一处不改两处跟着动）
        Assert.Equal(ClassifyRunner.MinBatchMaxTokens, request.MaxTokens);
        Assert.Equal(66, request.TimeoutSeconds);
    }

    [Fact]
    public async Task AskSharesTheResilientSendLoopWithSummary()
    {
        var call = new FakeCall(
            new AiReply(false, null, AiFailureKind.Truncated, Usage: new AiUsage(10, 5, false)),
            AiReply.Success("答"));

        var outcome = await SummaryRunner.AskAsync(Input(), null, Array.Empty<ChatTurn>(), "q",
            call.Invoke, CancellationToken.None);

        // 升帽与总结同一道编排（P-300）：Truncated ⇒ 帽推到天花板立即重发，不退避
        Assert.True(outcome.Ok);
        Assert.Equal(2, outcome.Attempts);
        Assert.Equal(ClassifyRunner.MaxBatchMaxTokens, call.Requests[1].MaxTokens);
    }

    // ────────── 摘抄面联动（片387·P-337 第三刀＝㉗/㉜ 合流点） ──────────

    [Fact]
    public void UserPromptCarriesSavedExcerpts_SkipsBlankPieces_OmitsTheSectionWhenNone()
    {
        var prompt = SummaryPrompt.User(Input(excerpts: new[] { "var x = 1;", "  ", "支持离线快照" }));
        // 摘抄进材料（㉗/㉜ 合流）：README 是仓库的自述，摘抄是用户为什么存这颗的第一手证据
        Assert.Contains("Saved excerpts (user clippings):", prompt);
        Assert.Contains("Excerpt 1: var x = 1;", prompt);
        // 空白段跳过：空段不占编号也不占行（空段占一行只会教模型把「没有摘抄」当答案的一部分念出来）
        Assert.DoesNotContain("Excerpt 3:", prompt);
        Assert.Contains("Excerpt 2: 支持离线快照", prompt);

        // 没挂摘抄（null/空表）＝整节不发（空节整段不发的纪律与字段同款）
        Assert.DoesNotContain("Saved excerpts", SummaryPrompt.User(Input(excerpts: null)));
        Assert.DoesNotContain("Saved excerpts", SummaryPrompt.User(Input(excerpts: Array.Empty<string>())));
    }

    [Fact]
    public void UserPromptCapsExcerptCountAndPieceLength()
    {
        var many = Enumerable.Range(0, 8).Select(i => "摘抄" + i).ToArray();
        var prompt = SummaryPrompt.User(Input(excerpts: many));
        // 超段数帽只留最近的 MaxExcerpts 段（新挂的在前——老摘抄让位给新摘抄，与往轮同一取舍）
        Assert.DoesNotContain("Excerpt 4:", prompt);
        Assert.Contains("Excerpt 1: 摘抄0", prompt);
        Assert.Contains("Excerpt 3: 摘抄2", prompt);

        // 单段超长截到 MaxExcerptChars 并补省略号（摘抄面存时可到 1 万字符，进提示词再截一层）
        var longPiece = new string('码', SummaryPrompt.MaxExcerptChars + 500);
        var capped = SummaryPrompt.User(Input(excerpts: new[] { longPiece }));
        var line = capped.Split('\n').Single(l => l.StartsWith("Excerpt 1: ", StringComparison.Ordinal));
        Assert.EndsWith("…", line);
        Assert.True(line.Length <= "Excerpt 1: ".Length + SummaryPrompt.MaxExcerptChars + 1,
            "截完的长度要留在上限（＋省略号）内");
    }

    [Fact]
    public async Task AskAlsoCarriesSavedExcerpts_SameFieldsSameRoad()
    {
        var call = new FakeCall(AiReply.Success("答"));
        var input = Input(excerpts: new[] { "var x = 1;" });

        await SummaryRunner.AskAsync(input, null, Array.Empty<ChatTurn>(), "q", call.Invoke, CancellationToken.None);

        // 合流是两条腿都通：问答的材料也带摘抄（Fields 共用——摘抄只在 Fields 里拼一遍）
        var request = call.Requests.Single();
        Assert.Contains("Saved excerpts (user clippings):", request.UserPrompt);
        Assert.Contains("Excerpt 1: var x = 1;", request.UserPrompt);

        await SummaryRunner.SummarizeAsync(input, call.Invoke, CancellationToken.None);
        Assert.Contains("Saved excerpts (user clippings):", call.Requests[1].UserPrompt);
    }

    // ────────── 材料指纹（片393·P-337 ㉜ 第四刀「总结缓存」） ──────────

    [Fact]
    public void MaterialKeyIsStableLowercaseHexOfSha256()
    {
        var key = SummaryPrompt.MaterialKey(Input());
        // SHA-256 小写十六进制 64 字符：指纹是存库的身份锚，形状漂移＝旧缓存整批误判
        Assert.Equal(64, key.Length);
        Assert.All(key, c => Assert.True((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'),
            "指纹只许是小写十六进制：" + key));
        // 纯函数：同一份材料两次算，指纹一致（指纹不稳定＝缓存永远命不中）
        Assert.Equal(key, SummaryPrompt.MaterialKey(Input()));
    }

    [Fact]
    public void MaterialKeyFollowsEveryEdgeThatChangesTheAnswer()
    {
        var key = SummaryPrompt.MaterialKey(Input());
        // 字段/摘抄/README——哪一头变了都是另一份材料，旧总结按新材料念就是不诚实
        Assert.NotEqual(key, SummaryPrompt.MaterialKey(Input(title: "star desktop 2")));
        Assert.NotEqual(key, SummaryPrompt.MaterialKey(Input(description: "A CLI app")));
        Assert.NotEqual(key, SummaryPrompt.MaterialKey(Input(readme: "# StarMark\nCLI.")));
        Assert.NotEqual(key, SummaryPrompt.MaterialKey(Input(excerpts: new[] { "Console.WriteLine();" })));
        // 同一份材料换答复语言＝另一句总结（同一材料的中/日文总结是两句话，指纹跟着语言走）
        var chinese = SummaryPrompt.MaterialKey(Input());
        var japanese = SummaryPrompt.MaterialKey(Input() with { Language = AppLanguage.Japanese });
        Assert.NotEqual(chinese, japanese);
    }

    // ────────── 合预算（片835）：System＋User 必须整个落进 AiRequest.MaxPromptChars ──────────

    /// <summary>每个字段都顶到帽（Uri 也顶到自己的帽）的满材料；语言可换。</summary>
    private static SummaryInput FullCapsInput(AppLanguage language) => new(
        7,
        new string('标', SummaryPrompt.MaxTitleChars + 50),
        "https://example.com/?q=" + new string('u', SummaryPrompt.MaxUriChars + 50),
        new string('描', SummaryPrompt.MaxDescriptionChars + 50),
        new string('读', SummaryPrompt.MaxReadmeChars + 50),
        Enumerable.Range(0, SummaryPrompt.MaxExcerpts)
            .Select(i => i + new string('抄', SummaryPrompt.MaxExcerptChars + 50)).ToArray(),
        language);

    [Theory]
    [InlineData(AppLanguage.Chinese)]
    [InlineData(AppLanguage.English)]
    [InlineData(AppLanguage.Japanese)]
    public void AskUserAtEveryCapSimultaneously_StillFitsTheRequestWindow(AppLanguage language)
    {
        // 每颗帽同时顶满：旧实现把这些帽各自相加以为 ≈23 600「稳在 24000 窗内」，实际连系统提示、
        // 标签与换行算进去是 24 078——Problem() 报 tooLong，这一条问答一发都发不出去（片835）。
        // 修后：窗不够时从最旧的往轮开始让位（老问题让位给新问题），系统＋用户提示整个落进窗内。
        var input = FullCapsInput(language);
        var turns = Enumerable.Range(0, SummaryPrompt.MaxHistoryTurns)
            .Select(i => new ChatTurn("第" + i + new string('问', SummaryPrompt.MaxHistoryChars + 50),
                new string('答', SummaryPrompt.MaxHistoryChars + 50)))
            .ToArray();
        var prompt = SummaryPrompt.AskUser(input, new string('总', SummaryPrompt.MaxHistoryChars + 50), turns,
            new string('啥', SummaryPrompt.MaxQuestionChars + 50));
        var request = new AiRequest(SummaryPrompt.AskSystem(language), prompt);
        Assert.Null(request.Problem());
        // 当前提问与最新一轮一个不少；被让位的是最旧那轮
        Assert.Contains("Question: 啥", prompt);
        Assert.Contains("Q: 第" + (SummaryPrompt.MaxHistoryTurns - 1), prompt);
        Assert.DoesNotContain("Q: 第0", prompt);
    }

    [Fact]
    public void LongUriIsCapped_SoNeitherLegBlowsTheWindow()
    {
        // 链接是地址不是正文，但可以被粘成一整段（data: / 带超长 query）；旧实现原样灌进提示词，
        // 一条 30k 字符的 URI 单独就把 System＋User 顶出 24000——总结与问答两腿一起哑火（片835）。
        var longUri = "https://example.com/?q=" + new string('x', 30_000);
        var input = Input(title: "bookmark with a data uri", description: "一段描述", uri: longUri);
        var user = SummaryPrompt.User(input);
        var uriLine = user.Split('\n').Single(l => l.StartsWith("Uri: ", StringComparison.Ordinal));
        Assert.EndsWith("…", uriLine);
        Assert.True(uriLine.Length <= "Uri: ".Length + SummaryPrompt.MaxUriChars + 1, "Uri 要留在自己的帽内（＋省略号）");
        Assert.Null(new AiRequest(SummaryPrompt.System(AppLanguage.Chinese), user).Problem());
        var ask = SummaryPrompt.AskUser(input, null, Array.Empty<ChatTurn>(), "这是什么？");
        Assert.Null(new AiRequest(SummaryPrompt.AskSystem(AppLanguage.Chinese), ask).Problem());
    }

    [Fact]
    public void FieldsCapsRawReadmeAndSkipsBlank_EvenWhenCalledDirectly()
    {
        // README 的收口（TrimReadme）此前只在服务侧调：直接构造 SummaryInput 传原文进 Fields 就整篇灌
        // 进提示词（快照可达 20 MB），纯空白的 readme 也会发一段空节——Fields 自己也要过同一道收口（片835）。
        var huge = Input(readme: new string('R', SummaryPrompt.MaxReadmeChars * 3));
        var user = SummaryPrompt.User(huge);
        const string header = "README excerpt (offline snapshot):\n";
        var idx = user.IndexOf(header, StringComparison.Ordinal);
        Assert.True(idx >= 0);
        var readme = user[(idx + header.Length)..];
        Assert.True(readme.Length <= SummaryPrompt.MaxReadmeChars + 1, "README 进提示词要过帽（直接传原文也不许整篇灌进去）");
        Assert.Null(new AiRequest(SummaryPrompt.System(AppLanguage.Chinese), user).Problem());

        var blank = SummaryPrompt.User(Input(readme: "   \n  "));
        Assert.DoesNotContain("README", blank);
    }

    [Fact]
    public async Task AlreadyCanceledToken_ThrowsBeforeCallingModel()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var calls = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            SummaryRunner.SummarizeAsync(Input(), _ =>
            {
                calls++;
                return Task.FromResult(AiReply.Success("不该发出去"));
            }, cts.Token));
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task CancellationDuringRetryWait_ThrowsInsteadOfSendingAnotherAttempt()
    {
        using var cts = new CancellationTokenSource();
        var calls = 0;
        var waits = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            SummaryRunner.SummarizeAsync(
                Input(),
                _ =>
                {
                    calls++;
                    return Task.FromResult(new AiReply(false, null, AiFailureKind.TimedOut, RetryAfterSeconds: 1));
                },
                cts.Token,
                wait: (_, _) =>
                {
                    waits++;
                    cts.Cancel();
                    return Task.CompletedTask;
                }));
        Assert.Equal(1, calls);
        Assert.Equal(1, waits);
    }
}
