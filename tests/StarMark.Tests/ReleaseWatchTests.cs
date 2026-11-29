#nullable enable
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Core.Sync;
using StarMark.Data;
using StarMark.Integrations.GitHub;

namespace StarMark.Tests;

/// <summary>
/// 片304·P-313 第一刀（③变化提醒·release 观察引擎）的真库行为：
/// <see cref="ReleaseAuditor"/> 的首见不发/tag 变＝新事件/404 合法答案/Unavailable 不认领/
/// 预算轮转（checked_at 锚）/重入跳过，与 <see cref="ItemRepository"/> 观察读写面（轮转序/作用域）。
/// release 查询走脚本化 <see cref="HttpMessageHandler"/>（按 repo id 应答），不触网。
/// <para>片305·第二刀：tag 变＝活动流一行（<see cref="ActivityKind.ReleaseSeen"/>·快照列），
/// 首见/没变/没发过＝零活动；枚举末位钉死（只许追加）。</para>
/// </summary>
public sealed class ReleaseWatchTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public ReleaseWatchTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_releasewatch_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    private static GitHubOptions ConfiguredOptions()
        => new() { Token = "ghp_testtoken", PageSize = 100 };

    private static Item StarRow(long repoId)
        => new()
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = $"repo-{repoId}",
            Title = $"owner/repo-{repoId}",
            Subtitle = $"owner/repo-{repoId}",
            Uri = $"https://github.com/owner/repo-{repoId}",
            CreatedAt = 100,
            UpdatedAt = 100,
            SyncedAt = 100,
        };

    /// <summary>按 repo id 应答 <c>GET /repositories/{id}/releases/latest</c> 的脚本 handler。</summary>
    private sealed class ReleaseScriptHandler : HttpMessageHandler
    {
        private readonly Func<long, HttpResponseMessage> _respondById;
        public int Requests;
        public ReleaseScriptHandler(Func<long, HttpResponseMessage> respondById) => _respondById = respondById;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Requests);
            var tail = request.RequestUri!.AbsolutePath;   // /repositories/{id}/releases/latest
            var id = long.Parse(tail.Substring("/repositories/".Length).Split('/')[0]);
            return Task.FromResult(_respondById(id));
        }
    }

    private static HttpResponseMessage Release(string tag, string? name = null, string? publishedAt = null)
    {
        var json = $"{{\"tag_name\":\"{tag}\"" +
                   (name is null ? "" : $",\"name\":\"{name}\"") +
                   (publishedAt is null ? "" : $",\"published_at\":\"{publishedAt}\"") + "}";
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }

    private static HttpResponseMessage NoReleases() => new(HttpStatusCode.NotFound);

    private static HttpResponseMessage ServerError() => new(HttpStatusCode.InternalServerError);

    // ============================================================
    // 观察器：首见/变化/合法答案/不认领
    // ============================================================

    [Fact]
    public async Task FirstSeen_RecordsBaseline_WithoutReleaseEvent()
    {
        await _repo.UpsertAsync(new[] { StarRow(101), StarRow(102) }, CancellationToken.None);
        using var handler = new ReleaseScriptHandler(id => Release("v1.0.0", "首个版本"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new ReleaseAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        // 首见只记基线：tag 落库、轮转锚（checked_at）刷过——下一轮它就不再是「没查过」。
        var rows = await _repo.GetReleaseWatchRowsAsync(10, CancellationToken.None);
        Assert.All(rows, r => Assert.False(r.KnownTag is null));   // 两行都问过、都带 v1.0.0
        Assert.Equal(2, handler.Requests);
    }

    [Fact]
    public async Task ChangedTag_IsNewRelease_UnchangedTag_IsNot()
    {
        await _repo.UpsertAsync(new[] { StarRow(201), StarRow(202) }, CancellationToken.None);
        using var handler1 = new ReleaseScriptHandler(id => Release("v1.0.0"));
        using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
        var auditor1 = new ReleaseAuditor(_repo, () => client1);
        await auditor1.RunAsync(CancellationToken.None);   // 首见：基线 v1.0.0

        // 第二轮：201 发了 v2.0.0（变化），202 还是 v1.0.0（没变）——两行基线各自刷新。
        using var handler2 = new ReleaseScriptHandler(id => id == 201 ? Release("v2.0.0", "二号版本", "2026-11-01T00:00:00Z") : Release("v1.0.0"));
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        var auditor2 = new ReleaseAuditor(_repo, () => client2);
        Assert.True(await auditor2.RunAsync(CancellationToken.None));

        var rows = await _repo.GetReleaseWatchRowsAsync(10, CancellationToken.None);
        Assert.Equal("v2.0.0", rows.Single(r => r.ItemId != 0 && r.SourceId == "repo-201").KnownTag);
        Assert.Equal("v1.0.0", rows.Single(r => r.SourceId == "repo-202").KnownTag);
    }

    [Fact]
    public async Task NoReleases_IsLegalAnswer_BaselineWrittenEmptyTag()
    {
        await _repo.UpsertAsync(new[] { StarRow(301) }, CancellationToken.None);
        using var handler = new ReleaseScriptHandler(_ => NoReleases());
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new ReleaseAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        // 404＝查过、当时没有 release：基线行在（空串 tag），不是「没查过」（null）。
        var rows = await _repo.GetReleaseWatchRowsAsync(10, CancellationToken.None);
        Assert.Equal(string.Empty, rows.Single(r => r.SourceId == "repo-301").KnownTag);
    }

    [Fact]
    public async Task FirstRelease_AfterEmptyBaseline_IsNewRelease()
    {
        await _repo.UpsertAsync(new[] { StarRow(401) }, CancellationToken.None);
        using var handler1 = new ReleaseScriptHandler(_ => NoReleases());
        using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
        await new ReleaseAuditor(_repo, () => client1).RunAsync(CancellationToken.None);   // 基线空串

        // 第二轮查到 v1.0.0：从「没发过」到「发了第一个」＝新事件（基线照刷）。
        using var handler2 = new ReleaseScriptHandler(_ => Release("v1.0.0"));
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        Assert.True(await new ReleaseAuditor(_repo, () => client2).RunAsync(CancellationToken.None));

        var rows = await _repo.GetReleaseWatchRowsAsync(10, CancellationToken.None);
        Assert.Equal("v1.0.0", rows.Single(r => r.SourceId == "repo-401").KnownTag);
    }

    [Fact]
    public async Task Unavailable_DoesNotClaim_NoBaselineWritten()
    {
        await _repo.UpsertAsync(new[] { StarRow(501) }, CancellationToken.None);
        using var handler = new ReleaseScriptHandler(_ => ServerError());
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new ReleaseAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        // 5xx＝没问成：基线一行不写（写了就把「没问成」当成了「问过没有」，它还白占下轮预算头部）。
        var rows = await _repo.GetReleaseWatchRowsAsync(10, CancellationToken.None);
        Assert.Null(rows.Single(r => r.SourceId == "repo-501").KnownTag);
    }

    [Fact]
    public async Task StaleRows_Excluded_WatchSeesOnlyInSyncStars()
    {
        await _repo.UpsertAsync(new[] { StarRow(601) }, CancellationToken.None);
        // 失联位由对账独占写（UpsertAsync 不落 stale 列）：把源清单清空对账＝这颗从在册变失联。
        await _repo.ReconcileStaleAsync(ItemSources.GitHub, ItemType.GitHubStar,
            System.Array.Empty<string>(), CancellationToken.None);
        using var handler = new ReleaseScriptHandler(_ => Release("v1.0.0"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new ReleaseAuditor(_repo, () => client);

        await auditor.RunAsync(CancellationToken.None);

        // 失联行不进候选（① 巡检管生死，release 提醒对已取消星的行没有收件人）——一颗都没问。
        Assert.Equal(0, handler.Requests);
        Assert.Empty(await _repo.GetReleaseWatchRowsAsync(10, CancellationToken.None));
    }

    [Fact]
    public async Task Budget_CapsAt50PerRun_CarriedByRotation()
    {
        // 101~160：160 颗在册 star，预算 50/轮——首轮只问前 50（id 序稳定），
        // 其余的等下一轮（checked_at 没动过，天然还排前面）。
        var stars = new Item[160];
        for (var i = 0; i < 160; i++)
            stars[i] = StarRow(101 + i);
        await _repo.UpsertAsync(stars, CancellationToken.None);

        using var handler = new ReleaseScriptHandler(id => Release("v1.0.0"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new ReleaseAuditor(_repo, () => client);
        Assert.True(await auditor.RunAsync(CancellationToken.None));
        Assert.Equal(ReleaseAuditor.MaxChecksPerRun, handler.Requests);

        // 第二轮：接着问下一批（轮转公平——没查过的还排在查过的前面）。
        var before = handler.Requests;
        Assert.True(await auditor.RunAsync(CancellationToken.None));
        Assert.Equal(before + ReleaseAuditor.MaxChecksPerRun, handler.Requests);
    }

    [Fact]
    public async Task RunAsync_WhilePreviousRunActive_SkipsInsteadOfQueueing()
    {
        await _repo.UpsertAsync(new[] { StarRow(701) }, CancellationToken.None);
        using var gate = new SemaphoreSlim(0, 1);
        // 第一问挂在门上不放行：第一轮占着闸，第二轮必须跳过而不是排队。
        using var handler = new GatedReleaseHandler(gate, _ => Release("v1.0.0"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new ReleaseAuditor(_repo, () => client);

        var first = auditor.RunAsync(CancellationToken.None);
        Assert.False(await auditor.RunAsync(CancellationToken.None));   // 重入＝跳过（不是失败）
        gate.Release();
        Assert.True(await first);
    }

    /// <summary>把每问挂在一道门上的脚本 handler（重入测试专用：第一轮扣在问上，观察器闸被占住）。</summary>
    private sealed class GatedReleaseHandler : HttpMessageHandler
    {
        private readonly SemaphoreSlim _gate;
        private readonly Func<long, HttpResponseMessage> _respondById;
        public GatedReleaseHandler(SemaphoreSlim gate, Func<long, HttpResponseMessage> respondById)
        { _gate = gate; _respondById = respondById; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            await _gate.WaitAsync(ct);
            var tail = request.RequestUri!.AbsolutePath;
            var id = long.Parse(tail.Substring("/repositories/".Length).Split('/')[0]);
            return _respondById(id);
        }
    }

    /// <summary>只对指定 id 扣门、其余 id 立刻应答的脚本 handler（中途取消测试专用：前一颗落完账，后一颗扣住收编）。</summary>
    private sealed class GatedForIdHandler : HttpMessageHandler
    {
        private readonly SemaphoreSlim _gate;
        private readonly long _gatedId;
        private readonly Func<long, HttpResponseMessage> _respondById;
        public GatedForIdHandler(SemaphoreSlim gate, long gatedId, Func<long, HttpResponseMessage> respondById)
        { _gate = gate; _gatedId = gatedId; _respondById = respondById; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var tail = request.RequestUri!.AbsolutePath;
            var id = long.Parse(tail.Substring("/repositories/".Length).Split('/')[0]);
            if (id == _gatedId) await _gate.WaitAsync(ct);
            return _respondById(id);
        }
    }

    [Fact]
    public async Task UnconfiguredClient_AsksNothing()
    {
        await _repo.UpsertAsync(new[] { StarRow(801) }, CancellationToken.None);
        using var handler = new ReleaseScriptHandler(_ => Release("v1.0.0"));
        using var client = new GitHubClient(new GitHubOptions { Token = "" }, new HttpClient(handler));
        var auditor = new ReleaseAuditor(_repo, () => client);

        await auditor.RunAsync(CancellationToken.None);
        Assert.Equal(0, handler.Requests);   // 未配 Token：一颗不问、基线不写
    }

    // ============================================================
    // 读写面：轮转序与作用域（ItemRepository.Releases）
    // ============================================================

    [Fact]
    public async Task WatchRows_OrderByNeverCheckedFirstThenOldestChecked()
    {
        await _repo.UpsertAsync(new[] { StarRow(901), StarRow(902), StarRow(903) }, CancellationToken.None);
        // 902 先查（基线 checked_at=100），903 后查（checked_at=200）：下一批候选序＝
        // 901（没查过）→ 902（最久）→ 903（最近）。
        await _repo.SetReleaseBaselineAsync(
            (await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None)).Single(r => r.SourceId == "repo-902").ItemId,
            "v1", null, null, 100, CancellationToken.None);
        await _repo.SetReleaseBaselineAsync(
            (await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None)).Single(r => r.SourceId == "repo-903").ItemId,
            "v1", null, null, 200, CancellationToken.None);

        var rows = await _repo.GetReleaseWatchRowsAsync(3, CancellationToken.None);
        Assert.Equal(new[] { "repo-901", "repo-902", "repo-903" }, rows.Select(r => r.SourceId).ToArray());
    }

    [Fact]
    public async Task WatchRows_ScopedToGitHubStars_BookmarksAndTodosExcluded()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(1001),
            new Item
            {
                Type = ItemType.Bookmark,
                Source = ItemSources.GitHub,          // 同源不同型：不进候选
                SourceId = "repo-1002",
                Title = "owner/repo-1002",
                CreatedAt = 100, UpdatedAt = 100, SyncedAt = 100,
            },
            new Item
            {
                Type = ItemType.Todo,                  // 本地待办：更不进
                Source = ItemSources.Local,
                SourceId = "todo-1",
                Title = "随便一件待办",
                CreatedAt = 100, UpdatedAt = 100,
            },
        }, CancellationToken.None);

        var rows = await _repo.GetReleaseWatchRowsAsync(10, CancellationToken.None);
        Assert.Equal("repo-1001", Assert.Single(rows).SourceId);
    }

    // ============================================================
    // 片305·P-313 第二刀：tag 变＝活动流一行（ActivityKind.ReleaseSeen）
    // ============================================================

    [Fact]
    public async Task ChangedTag_BooksReleaseSeenActivity_WithSnapshotColumns()
    {
        await _repo.UpsertAsync(new[] { StarRow(201), StarRow(202) }, CancellationToken.None);
        using var handler1 = new ReleaseScriptHandler(_ => Release("v1.0.0"));
        using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
        await new ReleaseAuditor(_repo, () => client1).RunAsync(CancellationToken.None);   // 首见：基线 v1.0.0
        Assert.Empty(await _repo.GetActivityAsync(10, CancellationToken.None));            // 首见不发

        // 第二轮：201 发了 v2.0.0（变化），202 还是 v1.0.0（没变）。
        using var handler2 = new ReleaseScriptHandler(id => id == 201 ? Release("v2.0.0", "二号版本") : Release("v1.0.0"));
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        Assert.True(await new ReleaseAuditor(_repo, () => client2).RunAsync(CancellationToken.None));

        // 一行、只有一行：身份/来源键/标题快照/URI 快照都要对——
        // 标题与 URI 是「事件那一刻」的快照（主体将来消失仍念得出、点得开，ActivityRecord 口径）。
        var activity = Assert.Single(await _repo.GetActivityAsync(10, CancellationToken.None));
        Assert.Equal(ActivityKind.ReleaseSeen, activity.Kind);
        Assert.Equal("github:repo-201", activity.ItemKey);
        Assert.Equal("owner/repo-201", activity.Title);
        Assert.Equal("https://github.com/owner/repo-201", activity.Uri);
    }

    [Fact]
    public async Task FirstSeen_NoReleases_Unchanged_BookNoActivity()
    {
        await _repo.UpsertAsync(new[] { StarRow(401), StarRow(301) }, CancellationToken.None);
        // 第一轮：401 首见（200 有 release）、301 是 404（没发过）——都不是「它变了」。
        using var handler1 = new ReleaseScriptHandler(id => id == 401 ? Release("v1.0.0") : NoReleases());
        using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
        await new ReleaseAuditor(_repo, () => client1).RunAsync(CancellationToken.None);
        Assert.Empty(await _repo.GetActivityAsync(10, CancellationToken.None));

        // 第二轮：401 还是 v1.0.0（没变）、301 还是 404（还是没发过）——依旧零活动。
        using var handler2 = new ReleaseScriptHandler(id => id == 401 ? Release("v1.0.0") : NoReleases());
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        Assert.True(await new ReleaseAuditor(_repo, () => client2).RunAsync(CancellationToken.None));
        Assert.Empty(await _repo.GetActivityAsync(10, CancellationToken.None));
    }

    /// <summary>
    /// 枚举只许追加、⛔ 重排（口径同 ItemType/StarHealth）：ReleaseSeen 钉死末位＝11。
    /// 活动表存的是 ToString().ToLowerInvariant()，重排/改号会让历史行换身份（绿变红那类静默误读）。
    /// </summary>
    [Fact]
    public void ReleaseSeen_IsPinnedAtEnumTailPosition()
    {
        Assert.Equal(11, (int)ActivityKind.ReleaseSeen);
        Assert.Equal("releaseseen", ActivityKind.ReleaseSeen.ToString().ToLowerInvariant());
        Assert.Equal(ActivityKind.ItemModify, (ActivityKind)10);   // 前一档钉在 10：不许往中间插
    }

    // ============================================================
    // 片306·P-313 第三刀：通知事件（NewReleasesSeen·整轮聚合一发）
    // ============================================================

    [Fact]
    public async Task NewReleasesSeen_RaisedOncePerRun_ChangedTitlesOnly()
    {
        await _repo.UpsertAsync(new[] { StarRow(201), StarRow(202) }, CancellationToken.None);
        int raises = 0;
        System.Collections.Generic.IReadOnlyList<string>? seen = null;

        // 首见轮：只记基线，不发通知。
        using var handler1 = new ReleaseScriptHandler(_ => Release("v1.0.0"));
        using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
        var auditor1 = new ReleaseAuditor(_repo, () => client1);
        auditor1.NewReleasesSeen += t => { raises++; seen = t; };
        await auditor1.RunAsync(CancellationToken.None);
        Assert.Equal(0, raises);

        // 第二轮：201 发了 v2.0.0（变化）、202 还是 v1.0.0（没变）——聚合一发，清单只带变了的那颗。
        using var handler2 = new ReleaseScriptHandler(id => id == 201 ? Release("v2.0.0") : Release("v1.0.0"));
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        var auditor2 = new ReleaseAuditor(_repo, () => client2);
        auditor2.NewReleasesSeen += t => { raises++; seen = t; };
        Assert.True(await auditor2.RunAsync(CancellationToken.None));
        Assert.Equal(1, raises);
        Assert.NotNull(seen);
        Assert.Equal(new[] { "owner/repo-201" }, seen);
    }

    [Fact]
    public async Task NewReleasesSeen_NotRaised_ForNoReleases_OrUnavailable()
    {
        await _repo.UpsertAsync(new[] { StarRow(301), StarRow(501) }, CancellationToken.None);
        int raises = 0;
        // 301 是 404（没发过＝合法答案不是事件）、501 是 5xx（不认领）——整轮零通知。
        using var handler = new ReleaseScriptHandler(id => id == 301 ? NoReleases() : ServerError());
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new ReleaseAuditor(_repo, () => client);
        auditor.NewReleasesSeen += _ => raises++;
        await auditor.RunAsync(CancellationToken.None);
        Assert.Equal(0, raises);
    }

    // ============================================================
    // 深度测试（片308 前夜）：中途取消半轮耐久、空标题入账、重入与事件交织
    // ============================================================

    [Fact]
    public async Task CancelledMidRun_BookedRowsDurable_NoEventRaised()
    {
        // 201 先应答（变化・入账），202 扣在门上等取消：半轮收编≠回滚——
        // 已落的基线与活动行是真问到的答案，保留；通知事件整轮没收尾不发。
        await _repo.UpsertAsync(new[] { StarRow(201), StarRow(202) }, CancellationToken.None);
        using var handler1 = new ReleaseScriptHandler(_ => Release("v1.0.0"));
        using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
        await new ReleaseAuditor(_repo, () => client1).RunAsync(CancellationToken.None);   // 双基线 v1.0.0

        using var gate = new SemaphoreSlim(0, 1);
        int raises = 0;
        // 只对 202 扣门：201 的那一问（变化・入账）必须先落完，半轮耐久才有得验
        using var handler2 = new GatedForIdHandler(gate, 202,
            id => id == 201 ? Release("v2.0.0") : Release("v1.0.0"));
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        var auditor = new ReleaseAuditor(_repo, () => client2);
        auditor.NewReleasesSeen += _ => raises++;

        using var cts = new CancellationTokenSource();
        var running = auditor.RunAsync(cts.Token);
        await Task.Delay(150, CancellationToken.None);   // 让 201 那一问落完（SQLite 写入是同步可等的）
        cts.Cancel();                                     // 202 还扣在门上：整轮就此收编
        Assert.True(await running);                       // 收编≠失败：RunAsync 吞掉取消回 true

        // 半轮耐久：201 的活动行（ReleaseSeen）与基线 v2.0.0 已落、保留；202 基线没刷还是 v1.0.0
        var activity = await _repo.GetActivityAsync(10, CancellationToken.None);
        Assert.Equal(ActivityKind.ReleaseSeen, Assert.Single(activity).Kind);
        var rows = await _repo.GetReleaseWatchRowsAsync(10, CancellationToken.None);
        Assert.Equal("v2.0.0", rows.Single(r => r.SourceId == "repo-201").KnownTag);
        Assert.Equal("v1.0.0", rows.Single(r => r.SourceId == "repo-202").KnownTag);
        // 整轮没收尾：聚合一发的事件不发（活动流是正账已落，通知这轮欠着——下轮 201 不再算「变」）
        Assert.Equal(0, raises);
        gate.Release();   // 放行残局（handler 的等待者退出，不出 unobserved 异常）
    }

    [Fact]
    public async Task EmptyTitleRepo_StillBooksActivity_EventCarriesBlank()
    {
        // 坏行（标题空串——同步映射层缺 title 的垃圾行）：入账照落（快照列允许空）、
        // 事件清单带空串——通知侧「单发念 repo 名」那路对空标题落回报颗数（App 挂线的
        // IsNullOrWhiteSpace 分流），这里钉住清单形状：count=1・title=""。
        var blank = StarRow(203);
        blank.Title = string.Empty;
        await _repo.UpsertAsync(new[] { blank }, CancellationToken.None);
        using var handler1 = new ReleaseScriptHandler(_ => Release("v1.0.0"));
        using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
        await new ReleaseAuditor(_repo, () => client1).RunAsync(CancellationToken.None);

        System.Collections.Generic.IReadOnlyList<string>? seen = null;
        using var handler2 = new ReleaseScriptHandler(_ => Release("v2.0.0"));
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        var auditor = new ReleaseAuditor(_repo, () => client2);
        auditor.NewReleasesSeen += t => seen = t;
        Assert.True(await auditor.RunAsync(CancellationToken.None));

        var activity = await _repo.GetActivityAsync(10, CancellationToken.None);
        Assert.Equal(ActivityKind.ReleaseSeen, Assert.Single(activity).Kind);
        Assert.Equal(string.Empty, activity[0].Title);
        Assert.NotNull(seen);
        Assert.Equal(new[] { string.Empty }, seen);
    }

    [Fact]
    public async Task ReentrySkip_RaisesNoEvent_CompletingRunRaisesExactlyOnce()
    {
        await _repo.UpsertAsync(new[] { StarRow(204) }, CancellationToken.None);
        using var handler1 = new ReleaseScriptHandler(_ => Release("v1.0.0"));
        using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
        await new ReleaseAuditor(_repo, () => client1).RunAsync(CancellationToken.None);

        using var gate = new SemaphoreSlim(0, 1);
        int raises = 0;
        using var handler2 = new GatedReleaseHandler(gate, _ => Release("v2.0.0"));
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        var auditor = new ReleaseAuditor(_repo, () => client2);
        auditor.NewReleasesSeen += _ => raises++;

        var first = auditor.RunAsync(CancellationToken.None);
        Assert.False(await auditor.RunAsync(CancellationToken.None));   // 重入＝跳过（不会多发一份通知）
        gate.Release();
        Assert.True(await first);
        Assert.Equal(1, raises);   // 只有真正跑完的那一轮发：恰好一次
    }
}
