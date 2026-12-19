#nullable enable
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;
using StarMark.Integrations.GitHub;

namespace StarMark.Tests;

/// <summary>
/// 片317·P-317 第一刀（㉘ issue 收藏·引擎刀）的三面行为：
/// <see cref="IssueUrlParser"/>（纯函数：URL 入口定门・规范形・拒绝族）・
/// <see cref="GitHubClient.GetIssueAsync"/>（探针族三态：Ok/NotFound/Unavailable・半截回执不认领）・
/// <see cref="ItemRepository"/> 收藏读写面（业务键幂等・首收身世不刷・作用域）。
/// API 查询走脚本化 <see cref="HttpMessageHandler"/>（不触网）；仓储走真 SQLite temp 库。
/// </summary>
public sealed class IssueBookmarkTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public IssueBookmarkTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_issuebookmark_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    private static GitHubOptions ConfiguredOptions()
        => new() { Token = "ghp_testtoken", PageSize = 100 };

    // ============================================================
    // 节 A・IssueUrlParser：入口定门・规范形・拒绝族（纯函数）
    // ============================================================

    [Fact]
    public void Parse_IssueUrl_OwnerRepoKindNumber_AndCanonicalUrl()
    {
        var parsed = IssueUrlParser.TryParse("https://github.com/dotnet/runtime/issues/12345");

        Assert.True(parsed is not null, "标准 issue 网址必须解析成功");
        Assert.Equal("dotnet", parsed!.Value.Owner);
        Assert.Equal("runtime", parsed.Value.Repo);
        Assert.Equal(IssueBookmarkKind.Issue, parsed.Value.Kind);
        Assert.Equal(12345, parsed.Value.Number);
        Assert.Equal("https://github.com/dotnet/runtime/issues/12345", parsed.Value.CanonicalUrl);
    }

    [Fact]
    public void Parse_PullUrl_IsPullRequest()
    {
        var parsed = IssueUrlParser.TryParse("https://github.com/dotnet/runtime/pull/456");

        Assert.True(parsed is not null, "标准 PR 网址必须解析成功");
        Assert.Equal(IssueBookmarkKind.PullRequest, parsed!.Value.Kind);
        Assert.Equal(456, parsed.Value.Number);
        Assert.Equal("https://github.com/dotnet/runtime/pull/456", parsed.Value.CanonicalUrl);
    }

    [Fact]
    public void Parse_PullFilesSubview_StillSamePull()
    {
        // /pull/{n}/files 是 diff 子视图——用户真实会从浏览器复制下来的地址，收的仍是同一颗 PR。
        var parsed = IssueUrlParser.TryParse("https://github.com/dotnet/runtime/pull/456/files");

        Assert.True(parsed is not null, "PR diff 子视图必须解析成功");
        Assert.Equal(IssueBookmarkKind.PullRequest, parsed!.Value.Kind);
        Assert.Equal(456, parsed.Value.Number);
        // 规范形不带 /files：收藏的是那颗 PR，不是那颗 PR 的某个视图。
        Assert.Equal("https://github.com/dotnet/runtime/pull/456", parsed.Value.CanonicalUrl);
    }

    [Fact]
    public void Parse_DiscussionUrl_IsDiscussion()
    {
        // 片321（第五刀）起收 discussions：GraphQL 另一族（REST 404 实锤），kind 仍以 URL 入口为准。
        var parsed = IssueUrlParser.TryParse("https://github.com/vercel/next.js/discussions/102551");

        Assert.True(parsed is not null, "标准 discussion 网址必须解析成功");
        Assert.Equal("vercel", parsed!.Value.Owner);
        Assert.Equal("next.js", parsed.Value.Repo);
        Assert.Equal(IssueBookmarkKind.Discussion, parsed.Value.Kind);
        Assert.Equal(102551, parsed.Value.Number);
        Assert.Equal("https://github.com/vercel/next.js/discussions/102551", parsed.Value.CanonicalUrl);
        // 存储层三臂齐：discussion 进库读回还是 discussion（ToStorage/FromStorage 往返）。
        Assert.Equal("discussion", IssueBookmarkKinds.ToStorage(parsed.Value.Kind));
        Assert.Equal(IssueBookmarkKind.Discussion, IssueBookmarkKinds.FromStorage("discussion"));
    }

    [Fact]
    public void Parse_QueryFragment_TrailingSlash_WwwUpperHost_AllSameStar()
    {
        // 同一颗 issue 的几种真实长相（查询串/锚点/末尾斜杠/www/大写 host）都得收进同一个 IssueRef。
        var variants = new[]
        {
            "https://github.com/dotnet/runtime/issues/7?tab=comments#issuecomment-998877",
            "https://github.com/dotnet/runtime/issues/7/",
            "https://www.github.com/dotnet/runtime/issues/7",
            "https://WWW.GITHUB.COM/dotnet/runtime/issues/7",
        };
        foreach (var v in variants)
        {
            var parsed = IssueUrlParser.TryParse(v);
            Assert.True(parsed is not null, $"该长相必须解析成功：{v}");
            Assert.Equal("dotnet", parsed!.Value.Owner);
            Assert.Equal("runtime", parsed.Value.Repo);
            Assert.Equal(IssueBookmarkKind.Issue, parsed.Value.Kind);
            Assert.Equal(7, parsed.Value.Number);
            Assert.Equal("https://github.com/dotnet/runtime/issues/7", parsed.Value.CanonicalUrl);
        }
    }

    [Fact]
    public void Parse_Rejects_NonIssueShapes()
    {
        // 拒绝族：不是「github.com 的 /{owner}/{repo}/{issues|pull|discussions}/{number}」一律 null——
        // 不猜近亲（把 commit 网址猜成 issue 收进去，用户下次点开是 404）。
        // （discussion 网址片321 起收——第五刀翻案，正测见 Parse_DiscussionUrl_IsDiscussion。）
        var rejects = new[]
        {
            "https://github.com/dotnet/runtime",                                  // repo 主页
            "https://github.com/dotnet/runtime/stargazers",                       // repo 子页
            "https://github.com/dotnet/runtime/commits/main",                     // commits
            "https://github.com/dotnet/runtime/releases/tag/v1.0",                // release
            "https://gist.github.com/dotnet/abc123",                              // gist（余下・顶层实体不挂 repo）
            "https://example.com/dotnet/runtime/issues/1",                        // 非 GitHub 域
            "ftp://github.com/dotnet/runtime/issues/1",                           // 非 http(s) 协议
            "https://github.com/dotnet/runtime/tree/main/issues",                 // 多段路径：第三段不是门
            "", "   ", "not a url", "dotnet/runtime/issues/1",                    // 空白/纯文本/裸两段式
        };
        foreach (var r in rejects)
        {
            Assert.True(IssueUrlParser.TryParse(r) is null, $"不该收的收了：「{r}」");
        }
    }

    [Fact]
    public void Parse_Rejects_BadNumbers()
    {
        var rejects = new[]
        {
            "https://github.com/dotnet/runtime/issues/0",                         // 0 不是编号
            "https://github.com/dotnet/runtime/issues/-1",                        // 负数
            "https://github.com/dotnet/runtime/issues/abc",                       // 非数字
            "https://github.com/dotnet/runtime/issues/",                          // 编号空段
            "https://github.com/dotnet/runtime/issues/99999999999999999999",      // long 溢出（GitHub 编号到不了这么长）
        };
        foreach (var r in rejects)
        {
            Assert.True(IssueUrlParser.TryParse(r) is null, $"编号不合法却收了：「{r}」");
        }
    }

    [Fact]
    public void Parse_Rejects_SignedIssueNumber_NotIssueNumber()
    {
        // 编号必须是纯正整数：URL 里的「+5」不是 GitHub 会认的编号；long.TryParse 默认 Integer 样式
        // 会吞掉正号并映射成 #5，等于把一条坏地址猜成另一颗 issue 收藏——必须拒绝而不是归一化。
        var rejects = new[]
        {
            "https://github.com/dotnet/runtime/issues/+5",
            "https://github.com/dotnet/runtime/pull/+5",
            "https://github.com/dotnet/runtime/discussions/+5",
        };
        foreach (var r in rejects)
        {
            Assert.True(IssueUrlParser.TryParse(r) is null, $"带正号编号不该收：「{r}」");
        }
    }

    [Fact]
    public void Parse_Rejects_ExtraPathSegmentsBeyondTheAllowedShapes()
    {
        // 只认 /{owner}/{repo}/{门}/{number} 与 PR 的 /files 子视图；多出来的段不是 issue 面。
        var rejects = new[]
        {
            "https://github.com/dotnet/runtime/issues/12345/extra",
            "https://github.com/dotnet/runtime/discussions/7/extra",
            "https://github.com/dotnet/runtime/pull/456/commits",
            "https://github.com/dotnet/runtime/pull/456/files/extra",
        };
        foreach (var r in rejects)
        {
            Assert.True(IssueUrlParser.TryParse(r) is null, $"多出路径段却收了：「{r}」");
        }
    }

    [Fact]
    public void Parse_Rejects_NonDefaultPort()
    {
        Assert.NotNull(IssueUrlParser.TryParse("https://github.com:443/dotnet/runtime/issues/1"));
        foreach (var r in new[]
        {
            "https://github.com:8443/dotnet/runtime/issues/1",
            "http://github.com:8080/dotnet/runtime/pull/2",
        })
        {
            Assert.True(IssueUrlParser.TryParse(r) is null, $"非默认端口不该收：「{r}」");
        }
    }

    // ============================================================
    // 节 B・GitHubClient.GetIssueAsync：探针族三态（脚本 handler・不触网）
    // ============================================================

    private sealed class ScriptedHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;
        public int Requests;
        public string? LastPath;
        public ScriptedHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Requests);
            LastPath = request.RequestUri!.AbsolutePath;
            return Task.FromResult(_respond(request));
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string json)
        => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task GetIssue_Ok_ParsesTitleStateAuthor()
    {
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"title\":\"Fix the thing\",\"state\":\"open\",\"user\":{\"login\":\"alice\"}}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetIssueAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.Issue, 12345), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Ok, result.Status);
        Assert.Equal("Fix the thing", result.Title);
        Assert.Equal("open", result.State);
        Assert.Equal("alice", result.Author);
        // issues 端点（PR 同端点应答——issues API 是 PR 的超集视图）。
        Assert.Equal("/repos/dotnet/runtime/issues/12345", handler.LastPath);
    }

    [Fact]
    public async Task GetIssue_PullRequest_SameEndpoint_KindNotGuessedFromReceipt()
    {
        // PR 也走 issues 端点；回执形状与 issue 几乎一样——kind 以 IssueRef（URL 入口）为准，
        // 回执里读不出也不读「pull_request」键来改判。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"title\":\"Improve perf\",\"state\":\"closed\",\"user\":{\"login\":\"bob\"},\"pull_request\":{\"url\":\"ignored\"}}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetIssueAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.PullRequest, 456), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Ok, result.Status);
        Assert.Equal("Improve perf", result.Title);
        Assert.Equal("/repos/dotnet/runtime/issues/456", handler.LastPath);
    }

    [Fact]
    public async Task GetIssue_404_IsNotFound_LegalAnswer()
    {
        var handler = new ScriptedHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetIssueAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.Issue, 999999), CancellationToken.None);

        // 404 是合法答案（贴错编号/已删/不可见）——与「问失败」分开。
        Assert.Equal(IssueApiStatus.NotFound, result.Status);
        Assert.Null(result.Title);
    }

    [Fact]
    public async Task GetIssue_5xx_IsUnavailable()
    {
        var handler = new ScriptedHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetIssueAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.Issue, 1), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
        Assert.Null(result.Title);
    }

    [Fact]
    public async Task GetIssue_NotConfigured_Unavailable_NoRequestSent()
    {
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "{\"title\":\"x\",\"state\":\"open\"}"));
        using var client = new GitHubClient(new GitHubOptions { Token = "", PageSize = 100 }, new HttpClient(handler));

        var result = await client.GetIssueAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.Issue, 1), CancellationToken.None);

        // 未配 Token＝「这次说不清」：不认领、也⛔ 白白发请求（发出去也是 401）。
        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
        Assert.Equal(0, handler.Requests);
    }

    [Fact]
    public async Task GetIssue_HalfReceipt_MissingTitle_Unavailable()
    {
        // 200 但缺 title 的半截回执不认领——拿半截当「问到了」收藏进去，用户拿到一条打不开的假收藏。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "{\"state\":\"open\"}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetIssueAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.Issue, 1), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
        Assert.Null(result.Title);
    }

    [Fact]
    public async Task GetIssue_BadJson_Unavailable_NoThrow()
    {
        // 坏 JSON 是半截回执的一种：不崩（收藏路上一颗坏回执不该掀翻调用方）、不认领。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "this is not json at all"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetIssueAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.Issue, 1), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
    }

    // ============================================================
    // 节 B2・GitHubClient.GetPullMergeAsync（片319·P-317 第三刀）：
    // closed PR 的 merged 补问（pulls 端点・追问不换门・三态同主查询）
    // ============================================================

    [Fact]
    public async Task GetPullMerge_Ok_TrueAndFalse_BothLegible()
    {
        // merged 两格真值各自要能读出——「合并关」与「被拒关」是两句话的事，读不出 true 就全成了被拒。
        foreach (var (json, expected) in new (string, bool)[]
                 {
                     ("{\"merged\":true,\"state\":\"closed\"}", true),
                     ("{\"merged\":false,\"state\":\"closed\"}", false),
                 })
        {
            var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, json));
            using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

            var result = await client.GetPullMergeAsync(
                new IssueRef("dotnet", "runtime", IssueBookmarkKind.PullRequest, 456), CancellationToken.None);

            Assert.Equal(IssueApiStatus.Ok, result.Status);
            Assert.Equal(expected, result.Merged);
            // 追问走 pulls 端点——issues 端点不给 merged，这正是这颗方法存在的理由。
            Assert.Equal("/repos/dotnet/runtime/pulls/456", handler.LastPath);
        }
    }

    [Fact]
    public async Task GetPullMerge_HalfReceipt_MissingMerged_Unavailable()
    {
        // merged 缺失＝半截回执：模型用 nullable bool 区分「没给」与「显式 false」——
        // 不区分就会把半截回执读成「没合并」，被拒的假话比不说更糟。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "{\"state\":\"closed\"}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetPullMergeAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.PullRequest, 456), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
    }

    // ============================================================
    // 节 B3・GitHubClient.GetDiscussionAsync（片321·P-317 第五刀）：
    // discussion 主查询——GraphQL-only（REST 404 实锤），NOT_FOUND 住在 body
    // ============================================================

    [Fact]
    public async Task GetDiscussion_Ok_Open_IsAnsweredNullIsLegalUnknown()
    {
        // isAnswered null＝还没答案＝合法未知（实测 next.js 开放讨论 null/false 并存）——照收 Ok，
        // ⛔ 当半截（与 merged 那颗「半截不认领」的 nullable 语义相反，各记各的）。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"data\":{\"repository\":{\"discussion\":{\"title\":\"Turbopack error\",\"closed\":false,\"isAnswered\":null,\"author\":{\"login\":\"alice\"}}}}}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetDiscussionAsync(
            new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 102551), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Ok, result.Status);
        Assert.Equal("Turbopack error", result.Title);
        Assert.Equal("open", result.State);
        Assert.Equal("alice", result.Author);
        // GraphQL-only：discussions 没有 REST 端点（实测 404），唯一通道 POST /graphql。
        Assert.Equal("/graphql", handler.LastPath);
    }

    [Fact]
    public async Task GetDiscussion_Ok_Closed_NoAnswerYet()
    {
        // 关了且没人选答案：closed 臂（isAnswered 显式 false＝「有人明确说没答案」，也不是半截）。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"data\":{\"repository\":{\"discussion\":{\"title\":\"Locked\",\"closed\":true,\"isAnswered\":false,\"author\":{\"login\":\"bob\"}}}}}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetDiscussionAsync(
            new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 7), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Ok, result.Status);
        Assert.Equal("closed", result.State);
    }

    [Fact]
    public async Task GetDiscussion_Ok_IsAnsweredWinsOverClosed()
    {
        // answered 优先：closed 且已选定答案的讨论念「已解决」——已选定答案比 closed 更具体的
        // 结局（同 merged 优先先例）；只有 isAnswered 显式 true 才开这臂（null 不开）。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"data\":{\"repository\":{\"discussion\":{\"title\":\"How to X\",\"closed\":true,\"isAnswered\":true,\"author\":{\"login\":\"carol\"}}}}}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetDiscussionAsync(
            new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 8), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Ok, result.Status);
        Assert.Equal("answered", result.State);
    }

    [Fact]
    public async Task GetDiscussion_NotFound_ErrorInBody_HttpStill200()
    {
        // GraphQL 的 404 语义住在 body：HTTP 200＋errors[].type:"NOT_FOUND"＋discussion:null
        // （贴错编号/已删同 arm）——与 REST 404 同一句话：合法答案，与「问失败」分开。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"data\":{\"repository\":{\"discussion\":null}},\"errors\":[{\"type\":\"NOT_FOUND\",\"message\":\"Could not resolve to a Discussion with the number of 1.\"}]}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetDiscussionAsync(
            new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 1), CancellationToken.None);

        Assert.Equal(IssueApiStatus.NotFound, result.Status);
        Assert.Null(result.Title);
        Assert.Equal("/graphql", handler.LastPath);
    }

    [Fact]
    public async Task GetDiscussion_RepoMissing_SameNotFoundArm()
    {
        // 仓库不存在/不可见：repository 那格也是 null＋NOT_FOUND——与编号贴错同一 arm
        // （调用方不需要知道「是编号错了还是仓库没了」，都是「这里没有这颗」）。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"data\":{\"repository\":null},\"errors\":[{\"type\":\"NOT_FOUND\",\"message\":\"Could not resolve to a Repository with the name 'nope/nope'.\"}]}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetDiscussionAsync(
            new IssueRef("nope", "nope", IssueBookmarkKind.Discussion, 5), CancellationToken.None);

        Assert.Equal(IssueApiStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task GetDiscussion_5xx_IsUnavailable()
    {
        var handler = new ScriptedHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetDiscussionAsync(
            new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 9), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
        Assert.Null(result.Title);
    }

    [Fact]
    public async Task GetDiscussion_NotConfigured_Unavailable_NoRequestSent()
    {
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "{\"data\":{}}"));
        using var client = new GitHubClient(new GitHubOptions { Token = "", PageSize = 100 }, new HttpClient(handler));

        var result = await client.GetDiscussionAsync(
            new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 1), CancellationToken.None);

        // 未配 Token＝「这次说不清」：不认领、也⛔ 白白发请求（GraphQL 必须认证，发出去也是 401）。
        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
        Assert.Equal(0, handler.Requests);
    }

    [Fact]
    public async Task GetDiscussion_BadJson_Unavailable_NoThrow()
    {
        // 坏 JSON 不崩：GraphQL 路上的坏回执不该掀翻收藏（同 GetPullMerge_BadJson 口径）。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "not json"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetDiscussionAsync(
            new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 2), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
    }

    [Fact]
    public async Task GetDiscussion_HalfReceipt_OrNullWithoutEvidence_Unavailable()
    {
        // 半截/说不清的三种长相都→Unavailable（⛔ NotFound——「这次没问清」与「那里没有」两句话）：
        // ① discussion null 而 errors 里没有 NOT_FOUND 证据（比如服务端半截错误回执）；
        var handler1 = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"data\":{\"repository\":{\"discussion\":null}}}"));
        using (var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1)))
        {
            var r1 = await client1.GetDiscussionAsync(
                new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 3), CancellationToken.None);
            Assert.Equal(IssueApiStatus.Unavailable, r1.Status);
        }

        // ② closed 缺失（schema 是 Boolean! 竟缺＝半截——状态腿没了念不出开闭）；
        var handler2 = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"data\":{\"repository\":{\"discussion\":{\"title\":\"No closed\",\"isAnswered\":true}}}}"));
        using (var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2)))
        {
            var r2 = await client2.GetDiscussionAsync(
                new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 4), CancellationToken.None);
            Assert.Equal(IssueApiStatus.Unavailable, r2.Status);
        }

        // ③ title 空（同 GetIssue_HalfReceipt 的口径：拿半截当「问到了」收藏是给用户一条假收藏）。
        var handler3 = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"data\":{\"repository\":{\"discussion\":{\"title\":\"\",\"closed\":false,\"isAnswered\":null}}}}"));
        using (var client3 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler3)))
        {
            var r3 = await client3.GetDiscussionAsync(
                new IssueRef("vercel", "next.js", IssueBookmarkKind.Discussion, 5), CancellationToken.None);
            Assert.Equal(IssueApiStatus.Unavailable, r3.Status);
        }
    }

    [Fact]
    public async Task GetPullMerge_404_IsNotFound()
    {
        // 404 是合法答案（编号贴错/PR 已删/仓库不可见）——调用方 fail-open，但三态仍要分清。
        var handler = new ScriptedHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetPullMergeAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.PullRequest, 456), CancellationToken.None);

        Assert.Equal(IssueApiStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task GetPullMerge_5xx_IsUnavailable()
    {
        var handler = new ScriptedHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetPullMergeAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.PullRequest, 456), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
    }

    [Fact]
    public async Task GetPullMerge_NotConfigured_Unavailable_NoRequestSent()
    {
        // 未配 Token＝「这次说不清」：不认领、也 ⛔ 白白发请求——追问是锦上添花，更不该白付。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "{\"merged\":true}"));
        using var client = new GitHubClient(new GitHubOptions { Token = "", PageSize = 100 }, new HttpClient(handler));

        var result = await client.GetPullMergeAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.PullRequest, 456), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
        Assert.Equal(0, handler.Requests);
    }

    [Fact]
    public async Task GetPullMerge_BadJson_Unavailable_NoThrow()
    {
        // 坏 JSON 不崩：追问路上的坏回执不该掀翻收藏（调用方 fail-open 收编成 State 原值）。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "not json"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetPullMergeAsync(
            new IssueRef("dotnet", "runtime", IssueBookmarkKind.PullRequest, 456), CancellationToken.None);

        Assert.Equal(IssueApiStatus.Unavailable, result.Status);
    }

    // ============================================================
    // 节 C・仓储真库：业务键幂等・首收身世不刷・作用域（temp 库）
    // ============================================================

    private static IssueBookmark Row(long itemId, IssueBookmarkKind kind, long number,
        string title = "T", string state = "open", string? author = "alice", long collectedAt = 100)
        => new()
        {
            ItemId = itemId,
            Kind = kind,
            Number = number,
            Url = kind == IssueBookmarkKind.PullRequest
                ? $"https://github.com/dotnet/runtime/pull/{number}"
                : kind == IssueBookmarkKind.Discussion
                    ? $"https://github.com/dotnet/runtime/discussions/{number}"
                    : $"https://github.com/dotnet/runtime/issues/{number}",
            Title = title,
            State = state,
            Author = author,
            CollectedAt = collectedAt,
        };

    [Fact]
    public async Task Bookmark_AddGet_Roundtrip_NumberAscending_AuthorHonestNull()
    {
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 10, title: "Ten"));
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.PullRequest, 1, title: "One PR"));
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 2, title: "Two", author: null));

        var rows = await _repo.GetIssueBookmarksAsync(1);

        // 编号升序＝GitHub 上的自然叙事序（1 的 PR 排最前——收藏是「这个 repo 里我在追哪几颗」的清单）。
        Assert.Equal(new long[] { 1, 2, 10 }, System.Linq.Enumerable.Select(rows, r => r.Number));
        Assert.Equal(IssueBookmarkKind.PullRequest, rows[0].Kind);
        Assert.Equal("One PR", rows[0].Title);
        Assert.Equal(IssueBookmarkKind.Issue, rows[2].Kind);
        Assert.Equal("Ten", rows[2].Title);
        // author 空是诚实空（GitHub 没给＝null），⛔ 假名填充。
        Assert.Null(rows[1].Author);
        Assert.Equal("alice", rows[0].Author);
        Assert.Equal("https://github.com/dotnet/runtime/issues/2", rows[1].Url);
        Assert.Equal(100, rows[1].CollectedAt);
    }

    [Fact]
    public async Task Bookmark_ReAdd_RefreshesReads_KeepsFirstCollectedAt()
    {
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 5, title: "Old title", state: "open", collectedAt: 100));

        // 重复收藏＝幂等刷新：现况读数（title/state/author）换成这拍的，首收那拍（身世）不刷。
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 5, title: "New title", state: "closed", author: "bob", collectedAt: 999));

        var rows = await _repo.GetIssueBookmarksAsync(1);
        Assert.Single(rows);
        Assert.Equal("New title", rows[0].Title);
        Assert.Equal("closed", rows[0].State);
        Assert.Equal("bob", rows[0].Author);
        Assert.Equal(100, rows[0].CollectedAt);      // 首见语义：写一次永不改
    }

    [Fact]
    public async Task Bookmark_Remove_TrueThenFalse_GetEmpty()
    {
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 5));

        Assert.True(await _repo.RemoveIssueBookmarkAsync(1, IssueBookmarkKind.Issue, 5));   // 真删掉一行
        Assert.False(await _repo.RemoveIssueBookmarkAsync(1, IssueBookmarkKind.Issue, 5));  // 本来就不在＝幂等答案
        Assert.Empty(await _repo.GetIssueBookmarksAsync(1));
    }

    [Fact]
    public async Task Bookmark_ScopedPerItem_SameNumberCoexists()
    {
        // 同一 issue 编号挂在两颗条目上＝两条独立收藏（作用域按条目）。
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 5, title: "On item 1"));
        await _repo.AddIssueBookmarkAsync(Row(2, IssueBookmarkKind.Issue, 5, title: "On item 2"));

        var on1 = await _repo.GetIssueBookmarksAsync(1);
        var on2 = await _repo.GetIssueBookmarksAsync(2);
        Assert.Single(on1);
        Assert.Single(on2);
        Assert.Equal("On item 1", on1[0].Title);
        Assert.Equal("On item 2", on2[0].Title);

        // 删一颗条目的收藏不动另一颗的。
        Assert.True(await _repo.RemoveIssueBookmarkAsync(1, IssueBookmarkKind.Issue, 5));
        Assert.Single(await _repo.GetIssueBookmarksAsync(2));
    }

    [Fact]
    public async Task Bookmark_KindDistinct_IssueAndPrSameNumber_BothRows()
    {
        // 业务键含 kind：同一颗条目上 issue 5 与 PR 5 是两条收藏（URL 入口不同＝两个门）。
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 5, title: "The issue"));
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.PullRequest, 5, title: "The PR"));

        var rows = await _repo.GetIssueBookmarksAsync(1);
        Assert.Equal(2, rows.Count);
        Assert.Equal(IssueBookmarkKind.Issue, rows[0].Kind);
        Assert.Equal(IssueBookmarkKind.PullRequest, rows[1].Kind);

        // 删 issue 不动 PR（业务键三元组各删各的）。
        Assert.True(await _repo.RemoveIssueBookmarkAsync(1, IssueBookmarkKind.Issue, 5));
        var left = await _repo.GetIssueBookmarksAsync(1);
        Assert.Single(left);
        Assert.Equal(IssueBookmarkKind.PullRequest, left[0].Kind);
    }

    [Fact]
    public async Task Bookmark_KindDistinct_DiscussionSameNumber_ThirdRow()
    {
        // 片321（第五刀）：kind 三族隔行——issue #5・PR #5・discussion #5 是三行（业务键含 kind），
        // 零 schema 改动（v11 kind TEXT 现成），同编号三行共存＝三个门三条收藏。
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 5, title: "The issue"));
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.PullRequest, 5, title: "The PR"));
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Discussion, 5, title: "The discussion"));

        var rows = await _repo.GetIssueBookmarksAsync(1);
        // 同编号三族的相对次序不是承诺面（查询只 ORDER BY number，tiebreak 是索引扫描的副产品）——
        // 集合齐才算数，别给次序立字据。
        Assert.Equal(3, rows.Count);
        var kinds = System.Linq.Enumerable.Select(rows, r => r.Kind).ToArray();
        Assert.Contains(IssueBookmarkKind.Issue, kinds);
        Assert.Contains(IssueBookmarkKind.PullRequest, kinds);
        Assert.Contains(IssueBookmarkKind.Discussion, kinds);
        var discussion = System.Linq.Enumerable.Single(rows, r => r.Kind == IssueBookmarkKind.Discussion);
        Assert.Equal("The discussion", discussion.Title);
        Assert.Equal("https://github.com/dotnet/runtime/discussions/5", discussion.Url);

        // 删 discussion 不动另外两行（GraphQL 族进出不惊动 REST 族）。
        Assert.True(await _repo.RemoveIssueBookmarkAsync(1, IssueBookmarkKind.Discussion, 5));
        var left = await _repo.GetIssueBookmarksAsync(1);
        Assert.Equal(2, left.Count);
        Assert.DoesNotContain(left, r => r.Kind == IssueBookmarkKind.Discussion);
    }

    [Fact]
    public async Task Bookmark_AuthorRefresh_BackToNullIsHonest()
    {
        // 刷新臂整写 author：这拍 GitHub 没给（null）就写回 NULL——「现在不知道」不许被上一拍的旧值顶替。
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 5, author: "alice"));
        await _repo.AddIssueBookmarkAsync(Row(1, IssueBookmarkKind.Issue, 5, author: null));

        var rows = await _repo.GetIssueBookmarksAsync(1);
        Assert.Single(rows);
        Assert.Null(rows[0].Author);
    }

    // ============================================================
    // 节 C2·孤儿清扫（片320·P-317 第四刀）：挂靠条目已不在 items 的行
    // 顺带扫掉（temp 库・真删真扫）
    // ============================================================

    private async Task<long> UpsertRealItemAsync(string sourceId)
    {
        // 真造一颗条目行拿真 id（节 C 上面那些例子的 itemId 是编的——清扫的判据要对着真 items 表说话）。
        await _repo.UpsertAsync(new[]
        {
            new Item { Type = ItemType.Bookmark, Source = "fake", SourceId = sourceId, Title = sourceId },
        }, CancellationToken.None);
        var all = await _repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        return System.Linq.Enumerable.Single(all, i => i.SourceId == sourceId).Id;
    }

    private async Task ExecItemSqlAsync(string sql, long id)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Sweep_OrphanRowDeleted_IdempotentSecondPass()
    {
        // 条目硬删后残留的收藏行要被扫掉：先读得出（残留不是错误）→ 扫掉 → 再扫 0（行真没了，不是查不见）。
        var itemId = await UpsertRealItemAsync("orphaned");
        await _repo.AddIssueBookmarkAsync(Row(itemId, IssueBookmarkKind.Issue, 5));
        await ExecItemSqlAsync("DELETE FROM items WHERE id = @id;", itemId);

        Assert.Single(await _repo.GetIssueBookmarksAsync(itemId));   // 残留行读得出（无害≠不存在）
        Assert.Equal(1, await _repo.SweepOrphanIssueBookmarksAsync());
        Assert.Empty(await _repo.GetIssueBookmarksAsync(itemId));
        Assert.Equal(0, await _repo.SweepOrphanIssueBookmarksAsync());   // 幂等：第二遍没有孤儿可扫
    }

    [Fact]
    public async Task Sweep_KeepsBookmarksOfLiveItems()
    {
        // 活条目的收藏不陪绑：扫的是「挂靠条目没了」的行，不是清场。
        var live = await UpsertRealItemAsync("live");
        var dead = await UpsertRealItemAsync("dead");
        await _repo.AddIssueBookmarkAsync(Row(live, IssueBookmarkKind.Issue, 5, title: "On live"));
        await _repo.AddIssueBookmarkAsync(Row(dead, IssueBookmarkKind.Issue, 5, title: "On dead"));
        await ExecItemSqlAsync("DELETE FROM items WHERE id = @id;", dead);

        Assert.Equal(1, await _repo.SweepOrphanIssueBookmarksAsync());

        var onLive = await _repo.GetIssueBookmarksAsync(live);
        Assert.Single(onLive);
        Assert.Equal("On live", onLive[0].Title);
        Assert.Empty(await _repo.GetIssueBookmarksAsync(dead));
    }

    [Fact]
    public async Task Sweep_KeepsBookmarksOfStaleItems()
    {
        // stale 条目仍在 items（标灰＝失联 ⛔ 删除）——它的收藏一行都不许动。
        var stale = await UpsertRealItemAsync("stale-item");
        await _repo.AddIssueBookmarkAsync(Row(stale, IssueBookmarkKind.Issue, 5));
        await ExecItemSqlAsync("UPDATE items SET stale = 1 WHERE id = @id;", stale);

        Assert.Equal(0, await _repo.SweepOrphanIssueBookmarksAsync());

        Assert.Single(await _repo.GetIssueBookmarksAsync(stale));
    }
}
