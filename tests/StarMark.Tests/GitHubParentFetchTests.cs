#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Data;
using StarMark.Integrations.GitHub;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片328·⑮ parent 补拉刀的全链钉测。<b>刀的来由是真机实锤</b>（片327 真机走查）：
/// GitHub starred list API 的回执<b>不内嵌 parent</b>——196 颗真库唯一一颗 fork 行
/// <c>Fork:true, ParentFullName:null</c>，文档口径与实机不符——fork 链归并判据的
/// 「上游全名」那一腿在 starred 腿上永久断供，P-319 落库链形同虚设。
/// <para>这一刀三段：<see cref="GitHubClient.GetRepoParentAsync"/>（单仓查询补 parent，
/// 三态口径同探针）；<see cref="GitHubSource.MapToItem"/> 的 <c>parentOverride</c> 腿
/// （映射层仍只有一处写 meta）；<see cref="GitHubSource.FetchAsync"/> 的预算补拉
/// （10 颗/轮防「收藏全是 fork」的账号把同步打成限流风暴）。</para>
/// </summary>
public sealed class GitHubParentFetchTests : IDisposable
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"starmark_ghparent_{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        foreach (var p in new[] { _db, _db + "-wal", _db + "-shm" })
            try { File.Delete(p); } catch { /* 临时库清理失败不影响断言 */ }
    }

    private static GitHubOptions Options(string? token = "ghp_test") => new() { Token = token, PageSize = 100 };

    private ItemRepository Repo()
    {
        var factory = new DbConnectionFactory(_db);
        new MigrationRunner(factory).EnsureSchema();
        return new ItemRepository(factory);
    }

    /// <summary>脚本化 handler：按请求走回调，并把每颗请求的路径记进 <see cref="Paths"/>（预算断言的账本）。</summary>
    private sealed class RoutingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;
        public System.Collections.Generic.List<string> Paths { get; } = new();

        public RoutingHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Paths.Add(request.RequestUri?.AbsolutePath ?? "");
            return Task.FromResult(_respond(request));
        }
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    // ==================== GitHubClient.GetRepoParentAsync：三态口径 ====================

    [Fact]
    public async Task ParentFetch_200WithForkAndParent_ReturnsParentFullName()
    {
        var handler = new RoutingHandler(_ => Json("""{"fork":true,"parent":{"full_name":"upstream/Real"}}"""));
        using var client = new GitHubClient(Options(), new HttpClient(handler));

        Assert.Equal("upstream/Real", await client.GetRepoParentAsync("me/forked", CancellationToken.None));
    }

    [Fact]
    public async Task ParentFetch_200ButNotForkOnDetail_ParentNotTaken()
    {
        // fork 位复验：单仓回执说「不是 fork」时 parent 字段无意义（甚至可能带脏值）——不采信。
        var handler = new RoutingHandler(_ => Json("""{"fork":false,"parent":{"full_name":"upstream/Phantom"}}"""));
        using var client = new GitHubClient(Options(), new HttpClient(handler));

        Assert.Null(await client.GetRepoParentAsync("me/forked", CancellationToken.None));
    }

    [Fact]
    public async Task ParentFetch_200WithoutParentField_ReturnsNull()
    {
        var handler = new RoutingHandler(_ => Json("""{"fork":true}"""));
        using var client = new GitHubClient(Options(), new HttpClient(handler));

        Assert.Null(await client.GetRepoParentAsync("me/forked", CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]          // fork 被删/上游没了：真实结局，与「问不成」同走 null
    [InlineData(HttpStatusCode.Forbidden)]         // 403/429/5xx＝「这次说不清」：不认领、不抛
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ParentFetch_NonSuccessStates_AllCollapseToNull(HttpStatusCode status)
    {
        var handler = new RoutingHandler(_ => new HttpResponseMessage(status));
        using var client = new GitHubClient(Options(), new HttpClient(handler));

        Assert.Null(await client.GetRepoParentAsync("me/forked", CancellationToken.None));
    }

    [Fact]
    public async Task ParentFetch_MalformedJson_ReturnsNullNotThrow()
    {
        // 坏 JSON＝半截回执：不认领也⛔ 不抛（口径同 GetIssueAsync 的 JsonException 守卫）。
        var handler = new RoutingHandler(_ => Json("{not json"));
        using var client = new GitHubClient(Options(), new HttpClient(handler));

        Assert.Null(await client.GetRepoParentAsync("me/forked", CancellationToken.None));
    }

    [Fact]
    public async Task ParentFetch_NotConfigured_ReturnsNullWithoutSending()
    {
        var handler = new RoutingHandler(_ => Json("{}"));
        using var client = new GitHubClient(Options(token: null), new HttpClient(handler));

        Assert.Null(await client.GetRepoParentAsync("me/forked", CancellationToken.None));
        Assert.Empty(handler.Paths);   // 未配 Token：一发都不发
    }

    [Fact]
    public async Task ParentFetch_InvalidShape_ReturnsNullWithoutSending()
    {
        // fullName 过 GitHubRepoId.Normalize（拼进 REST 路径的安全边界，同 SetStarredAsync 先例）；
        // 形状不对不发——"../"那族形状拼进路径能把单仓查询变成任意端点请求。
        var handler = new RoutingHandler(_ => Json("{}"));
        using var client = new GitHubClient(Options(), new HttpClient(handler));

        Assert.Null(await client.GetRepoParentAsync("../../user", CancellationToken.None));
        Assert.Empty(handler.Paths);
    }

    // ==================== MapToItem：override 腿（映射层仍只有一处写 meta） ====================

    private const long Now = 1_700_000_000;

    private static GitHubStarApiModel Repo(long id, string fullName, bool fork, string? parentFullName) => new()
    {
        Id = id,
        FullName = fullName,
        HtmlUrl = "https://github.com/" + fullName,
        Fork = fork,
        Parent = parentFullName is null ? null : new GitHubRepoParentApiModel { FullName = parentFullName },
    };

    [Fact]
    public void MapToItem_ParentOverride_CarriedIntoMeta()
    {
        // 补拉结果从 override 腿进 meta——starred 腿不带 parent（真机实锤），这是上游全名的唯一来路。
        var item = GitHubSource.MapToItem(Repo(1, "me/forked", fork: true, parentFullName: null), Now, "upstream/Real");
        Assert.Contains("\"ParentFullName\":\"upstream/Real\"", item.ExtraJson);
    }

    [Fact]
    public void MapToItem_OverrideNull_PayloadParentTakenAsFallback()
    {
        // payload 万一给了 parent 就白拿（顺手腿）；override 优先（补拉是更新的真值）。
        var item = GitHubSource.MapToItem(Repo(2, "me/forked", fork: true, parentFullName: "upstream/FromPayload"), Now, null);
        Assert.Contains("\"ParentFullName\":\"upstream/FromPayload\"", item.ExtraJson);
    }

    [Fact]
    public void MapToItem_OverrideBeatsPayloadParent()
    {
        var item = GitHubSource.MapToItem(Repo(3, "me/forked", fork: true, parentFullName: "upstream/Stale"), Now, "upstream/Fresh");
        Assert.Contains("\"ParentFullName\":\"upstream/Fresh\"", item.ExtraJson);
    }

    [Fact]
    public void MapToItem_NotFork_OverrideDroppedByForkGate()
    {
        // fork 位是门（片327 钉过）：非 fork 连 override 一起丢——「上游在别处」只有 fork 位说了才算。
        var item = GitHubSource.MapToItem(Repo(4, "me/plain", fork: false, parentFullName: null), Now, "upstream/Ignored");
        Assert.Contains("\"ParentFullName\":null", item.ExtraJson);
    }

    // ==================== FetchAsync：预算补拉（10 颗/轮） ====================

    /// <summary>star+json 信封行（P-6A：/user/starred 假桩一律信封形）。</summary>
    private static string Envelope(long id, string fullName, bool fork) =>
        "{\"starred_at\":\"2024-05-01T12:00:00Z\",\"repo\":{\"id\":" + id
        + ",\"full_name\":\"" + fullName
        + "\",\"fork\":" + (fork ? "true" : "false") + "}}";

    private static GitHubSource SourceWith(ItemRepository repo, RoutingHandler handler)
        => new(Options(), repo, new GitHubClient(Options(), new HttpClient(handler)));

    [Fact]
    public async Task Fetch_ForkWithoutParent_FetchesParentViaReposEndpoint()
    {
        var handler = new RoutingHandler(req => req.RequestUri?.AbsolutePath switch
        {
            "/user/starred" => Json("[" + Envelope(101, "me/forked", fork: true) + "]"),
            "/repos/me/forked" => Json("""{"fork":true,"parent":{"full_name":"upstream/Real"}}"""),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });
        var repo = Repo();
        await using var source = SourceWith(repo, handler);

        var fetch = await source.FetchAsync(new SyncContext(), CancellationToken.None);

        // 补拉成功：上游全名进 meta——starred 腿断供的归并判据料，从这里接上。
        Assert.Contains("\"Fork\":true", fetch.Items.Single().ExtraJson);
        Assert.Contains("\"ParentFullName\":\"upstream/Real\"", fetch.Items.Single().ExtraJson);
        Assert.Contains("/repos/me/forked", handler.Paths);
    }

    [Fact]
    public async Task Fetch_ForkParentFetchFails_MetaKeepsUnknownNull()
    {
        // /repos 404（fork 被删/上游没了/这次问不成）：「不知道」语义不变——null 落库，
        // 归并判据跳过；⛔ 抛（补拉失败掀翻整轮同步比缺一颗上游更糟）。
        var handler = new RoutingHandler(req => req.RequestUri?.AbsolutePath switch
        {
            "/user/starred" => Json("[" + Envelope(101, "me/forked", fork: true) + "]"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });
        var repo = Repo();
        await using var source = SourceWith(repo, handler);

        var fetch = await source.FetchAsync(new SyncContext(), CancellationToken.None);

        Assert.Contains("\"Fork\":true", fetch.Items.Single().ExtraJson);
        Assert.Contains("\"ParentFullName\":null", fetch.Items.Single().ExtraJson);
    }

    [Fact]
    public async Task Fetch_PlainRepo_NoParentFetchCall()
    {
        // 非 fork 行（绝大多数）：一发单仓查询都不发——补拉只对「fork 且上游缺」的行。
        var handler = new RoutingHandler(req => req.RequestUri?.AbsolutePath switch
        {
            "/user/starred" => Json("[" + Envelope(101, "me/plain", fork: false) + "]"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });
        var repo = Repo();
        await using var source = SourceWith(repo, handler);

        var fetch = await source.FetchAsync(new SyncContext(), CancellationToken.None);

        Assert.Contains("\"ParentFullName\":null", fetch.Items.Single().ExtraJson);
        Assert.DoesNotContain(handler.Paths, p => p.StartsWith("/repos/"));
    }

    [Fact]
    public async Task Fetch_ParentFetchBudgetCappedAtTenPerRound()
    {
        // 「收藏全是 fork」的账号：starred 列表每变一次全量重拉，补拉若不设预算＝每轮几十上百发请求。
        // 10 颗/轮：fork 行按序补，超的静默跳过（「不知道」不变），下一轮列表再变时接着试。
        var handler = new RoutingHandler(req => req.RequestUri?.AbsolutePath switch
        {
            "/user/starred" => Json("[" + string.Join(",",
                Enumerable.Range(0, 12).Select(i => Envelope(200 + i, $"me/fork{i}", fork: true))) + "]"),
            var p when p is not null && p.StartsWith("/repos/") => Json("""{"fork":true,"parent":{"full_name":"upstream/Real"}}"""),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });
        var repo = Repo();
        await using var source = SourceWith(repo, handler);

        var fetch = await source.FetchAsync(new SyncContext(), CancellationToken.None);

        Assert.Equal(12, fetch.Items.Count);
        Assert.Equal(10, handler.Paths.Count(p => p.StartsWith("/repos/")));
        // 预算内 10 颗拿到了上游；超预算 2 颗保持「不知道」——渐进收敛，不丢整轮。
        Assert.Equal(10, fetch.Items.Count(i => (i.ExtraJson ?? "").Contains("\"ParentFullName\":\"upstream/Real\"")));
        Assert.Equal(2, fetch.Items.Count(i => (i.ExtraJson ?? "").Contains("\"ParentFullName\":null")));
    }
}
