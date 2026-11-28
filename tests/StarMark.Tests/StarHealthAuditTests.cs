#nullable enable
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Core.Sync;
using StarMark.Data;
using StarMark.Integrations.GitHub;

namespace StarMark.Tests;

/// <summary>
/// 片297·P-309 第一刀（死链/改名/归档巡检引擎）的真库行为：
/// <see cref="StarHealthPolicy"/> 判据矩阵、<see cref="StarHealthAuditor"/> 的在册本地分型/
/// 失联探针分型/预算封顶/重入跳过，与 <see cref="ItemRepository"/> 巡检读写面（作用域自卫）。
/// 探针走脚本化 <see cref="HttpMessageHandler"/>（按 repo id 应答），不触网。
/// </summary>
public sealed class StarHealthAuditTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public StarHealthAuditTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_starhealth_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    private static GitHubOptions ConfiguredOptions()
        => new() { Token = "ghp_testtoken", PageSize = 100 };

    /// <summary>star+json 同源口径的 <c>GitHubStarMeta</c> 序列化原文（GitHubSource.MapToItem 用默认选项写）。</summary>
    private static string MetaJson(bool archived, string fullName = "owner/repo")
        => JsonSerializer.Serialize(new GitHubStarMeta
        {
            FullName = fullName,
            Owner = "owner",
            Repo = fullName.Contains('/') ? fullName.Split('/', 2)[1] : fullName,
            Archived = archived,
            Url = $"https://github.com/{fullName}",
        });

    private static Item StarRow(long repoId, bool archived = false, string fullName = "owner/repo")
        => new()
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = $"repo-{repoId}",
            Title = fullName,
            Subtitle = fullName,
            Uri = $"https://github.com/{fullName}",
            ExtraJson = MetaJson(archived, fullName),
            CreatedAt = 100,
            UpdatedAt = 100,
            SyncedAt = 100,
        };

    /// <summary>把这批行从源清单里撤下（对账置 stale 位）——「失联」在测试里的造法。</summary>
    private Task MarkStaleAsync()
        => _repo.ReconcileStaleAsync(ItemSources.GitHub, ItemType.GitHubStar,
            System.Array.Empty<string>(), CancellationToken.None);

    /// <summary>按 repo id 应答 <c>GET /repositories/{id}</c> 的脚本 handler：200/404 由调用方按 id 定。</summary>
    private sealed class ProbeScriptHandler : HttpMessageHandler
    {
        private readonly Func<long, HttpResponseMessage> _respondById;
        public int Requests;
        public ProbeScriptHandler(Func<long, HttpResponseMessage> respondById) => _respondById = respondById;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Requests);
            var id = long.Parse(request.RequestUri!.AbsolutePath.Substring("/repositories/".Length));
            return Task.FromResult(_respondById(id));
        }
    }

    private static HttpResponseMessage Ok(long id)
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent(
                $"{{\"id\":{id},\"full_name\":\"owner/repo-{id}\"}}", Encoding.UTF8, "application/json"),
        };

    private async Task<StarHealth> HealthOfAsync(long repoId)
        => (await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None))
            .Single(r => r.SourceId == $"repo-{repoId}").Health;

    // ============================================================
    // 判据矩阵（StarHealthPolicy，纯函数）
    // ============================================================

    [Fact]
    public void Policy_InSyncClassification_FollowsArchivedFlag()
    {
        Assert.Equal(StarHealth.Archived, StarHealthPolicy.ClassifyInSync(archived: true));
        Assert.Equal(StarHealth.Alive, StarHealthPolicy.ClassifyInSync(archived: false));
    }

    [Fact]
    public void Policy_StaleClassification_ProbeThreeWay()
    {
        Assert.Equal(StarHealth.Unstarred, StarHealthPolicy.ClassifyStale(RepoProbeStatus.Ok));
        Assert.Equal(StarHealth.Dead, StarHealthPolicy.ClassifyStale(RepoProbeStatus.NotFound));
        Assert.Null(StarHealthPolicy.ClassifyStale(RepoProbeStatus.Unavailable));   // 不认领：调用方保留旧值
    }

    [Fact]
    public void ParseRepoId_OnlyAcceptsRepoNumericShape()
    {
        Assert.Equal(123, StarHealthAuditor.ParseRepoId("repo-123"));
        Assert.Null(StarHealthAuditor.ParseRepoId("repo-0"));
        Assert.Null(StarHealthAuditor.ParseRepoId("repo--5"));
        Assert.Null(StarHealthAuditor.ParseRepoId("repo-abc"));
        Assert.Null(StarHealthAuditor.ParseRepoId("https://github.com/foo/bar"));
        Assert.Null(StarHealthAuditor.ParseRepoId(""));
        Assert.Null(StarHealthAuditor.ParseRepoId("repo-"));
    }

    // ============================================================
    // 在册行：本地分型，零探针
    // ============================================================

    [Fact]
    public async Task InSyncRows_ClassifiedFromExtraJson_WithoutAnyProbe()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, archived: false),
            StarRow(102, archived: true),
        }, CancellationToken.None);

        var handler = new ProbeScriptHandler(_ => throw new Xunit.Sdk.XunitException("在册行不该发任何探针"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(0, handler.Requests);
        Assert.Equal(StarHealth.Alive, await HealthOfAsync(101));
        Assert.Equal(StarHealth.Archived, await HealthOfAsync(102));
    }

    [Fact]
    public async Task InSyncRow_HealthRefreshesWhenRepoGetsArchived()
    {
        await _repo.UpsertAsync(new[] { StarRow(101, archived: false) }, CancellationToken.None);
        var handler = new ProbeScriptHandler(_ => throw new Xunit.Sdk.XunitException("在册行不该发任何探针"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);
        Assert.True(await auditor.RunAsync(CancellationToken.None));
        Assert.Equal(StarHealth.Alive, await HealthOfAsync(101));

        // 下一轮同步带回了 archived=true（upsert 刷 extra_json），巡检跟着改判——不探针
        await _repo.UpsertAsync(new[] { StarRow(101, archived: true) }, CancellationToken.None);
        Assert.True(await auditor.RunAsync(CancellationToken.None));
        Assert.Equal(0, handler.Requests);
        Assert.Equal(StarHealth.Archived, await HealthOfAsync(101));
    }

    // ============================================================
    // 失联行：探针分型三态
    // ============================================================

    [Fact]
    public async Task StaleRow_Probe200_BecomesUnstarred()
    {
        await _repo.UpsertAsync(new[] { StarRow(101) }, CancellationToken.None);
        await MarkStaleAsync();
        var handler = new ProbeScriptHandler(id => Ok(id));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(1, handler.Requests);
        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(101));   // 仓库健在＝用户取消星，不是死了
    }

    [Fact]
    public async Task StaleRow_Probe404_BecomesDead()
    {
        await _repo.UpsertAsync(new[] { StarRow(101) }, CancellationToken.None);
        await MarkStaleAsync();
        var handler = new ProbeScriptHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(StarHealth.Dead, await HealthOfAsync(101));
    }

    [Fact]
    public async Task StaleRow_ProbeUnavailable_KeepsPriorHealthForNextRound()
    {
        await _repo.UpsertAsync(new[] { StarRow(101) }, CancellationToken.None);
        await MarkStaleAsync();
        var handler = new ProbeScriptHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));
        Assert.Equal(StarHealth.Unknown, await HealthOfAsync(101));   // 403＝不认领，留 Unknown

        // 下一轮探针通了（200）：积压的那颗补上
        var okHandler = new ProbeScriptHandler(id => Ok(id));
        using var okClient = new GitHubClient(ConfiguredOptions(), new HttpClient(okHandler));
        var auditor2 = new StarHealthAuditor(_repo, () => okClient);
        Assert.True(await auditor2.RunAsync(CancellationToken.None));
        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(101));
    }

    [Fact]
    public async Task StaleRow_NetworkException_BecomesUnavailableAndDoesNotKillTheRun()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101),
            StarRow(102),
        }, CancellationToken.None);
        await MarkStaleAsync();
        // 101 抛网络异常（HttpRequestException），102 正常 200——一颗坏不许连坐整轮
        var handler = new ProbeScriptHandler(id => id == 101
            ? throw new HttpRequestException("模拟断网")
            : Ok(id));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(StarHealth.Unknown, await HealthOfAsync(101));   // 网络异常＝不认领
        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(102)); // 但后面那颗照探照落
    }

    [Fact]
    public async Task StaleRow_BadSourceIdShape_SkippedWithoutProbe()
    {
        // 失联但 SourceId 不是 repo-{id} 形（历史脏行/未来别的写法）：不探不改，不许炸整轮
        await _repo.UpsertAsync(new[]
        {
            StarRow(101),
            new Item
            {
                Type = ItemType.GitHubStar, Source = ItemSources.GitHub,
                SourceId = "trending-bookmark:PowerShell/PowerShell",
                Title = "PowerShell/PowerShell", Subtitle = "PowerShell/PowerShell",
                Uri = "https://github.com/PowerShell/PowerShell",
                CreatedAt = 100, UpdatedAt = 100, SyncedAt = 100,
            },
        }, CancellationToken.None);
        await MarkStaleAsync();
        var handler = new ProbeScriptHandler(id => Ok(id));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(1, handler.Requests);   // 只有形状对的那颗发了探针
        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(101));
        var rows = await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None);
        Assert.Equal(StarHealth.Unknown,
            rows.Single(r => r.SourceId == "trending-bookmark:PowerShell/PowerShell").Health);
    }

    // ============================================================
    // 预算与重入
    // ============================================================

    [Fact]
    public async Task ProbeBudget_CapsAt50PerRun_RestCarriedToNextRun()
    {
        // 55 颗失联行：第一轮只许探 50（预算封顶），剩 5 颗留 Unknown；
        // 第二轮（前 50 颗已到终态不再探）补上余下 5 颗——两轮合计恰好 55 次请求。
        var seeds = new List<Item>();
        for (long i = 1; i <= 55; i++) seeds.Add(StarRow(i));
        await _repo.UpsertAsync(seeds, CancellationToken.None);
        await MarkStaleAsync();

        var handler = new ProbeScriptHandler(id => Ok(id));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));
        Assert.Equal(StarHealthAuditor.MaxProbesPerRun, handler.Requests);
        var unknownAfterFirst = (await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None))
            .Count(r => r.Health == StarHealth.Unknown);
        Assert.Equal(5, unknownAfterFirst);

        Assert.True(await auditor.RunAsync(CancellationToken.None));
        Assert.Equal(55, handler.Requests);   // 第二轮只补预算外那 5 颗，终态的不重探
        Assert.All(await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None),
            r => Assert.Equal(StarHealth.Unstarred, r.Health));
    }

    [Fact]
    public async Task RunAsync_WhilePreviousRunActive_SkipsInsteadOfQueueing()
    {
        await _repo.UpsertAsync(new[] { StarRow(101) }, CancellationToken.None);
        await MarkStaleAsync();

        var entered = new ManualResetEventSlim(false);
        var release = new ManualResetEventSlim(false);
        var handler = new ProbeScriptHandler(_ =>
        {
            entered.Set();
            release.Wait(TimeSpan.FromSeconds(10));
            return Ok(101);
        });
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        var first = Task.Run(() => auditor.RunAsync(CancellationToken.None));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(10)), "第一轮没进入探针");
        Assert.False(await auditor.RunAsync(CancellationToken.None), "重入该跳过而不是排队");
        release.Set();
        Assert.True(await first);

        Assert.Equal(1, handler.Requests);   // 跳过的那一发没有重复探针
        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(101));
    }

    // ============================================================
    // 仓储读写面：作用域自卫
    // ============================================================

    [Fact]
    public async Task GetRows_ScopedToGitHubStars_BookmarksExcluded()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101),
            new Item
            {
                Type = ItemType.Bookmark, Source = ItemSources.Chrome,
                SourceId = "https://example.com", Title = "书签", Uri = "https://example.com",
                CreatedAt = 100, UpdatedAt = 100, SyncedAt = 100,
            },
        }, CancellationToken.None);

        var rows = await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None);

        var row = Assert.Single(rows);
        Assert.Equal("repo-101", row.SourceId);
        Assert.False(row.Stale);
        Assert.Equal(StarHealth.Unknown, row.Health);
        Assert.Contains("\"FullName\":\"owner/repo\"", row.ExtraJson);   // extra_json 原文带回，判据归巡检器
    }

    [Fact]
    public async Task SetBatch_ScopeGuard_MismarkedIdsCannotTouchOtherRows()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101),
            new Item
            {
                Type = ItemType.Bookmark, Source = ItemSources.Chrome,
                SourceId = "https://example.com", Title = "书签", Uri = "https://example.com",
                CreatedAt = 100, UpdatedAt = 100, SyncedAt = 100,
            },
        }, CancellationToken.None);
        var bookmarkId = (await _repo.GetAllAsync(new BrowseFilter { Limit = 10 }, CancellationToken.None))
            .Single(i => i.Type == ItemType.Bookmark).Id;

        // 误传书签的 Id 进巡检写面：SQL 的 (source,type) 自卫必须把它挡下（0 行落地）
        var changed = await _repo.SetStarHealthBatchAsync(new[]
        {
            new StarHealthUpdate(bookmarkId, StarHealth.Dead),
        }, CancellationToken.None);

        Assert.Equal(0, changed);
    }

    [Fact]
    public async Task SetBatch_EmptyList_NoWriteNoThrow()
    {
        Assert.Equal(0, await _repo.SetStarHealthBatchAsync(
            System.Array.Empty<StarHealthUpdate>(), CancellationToken.None));
        Assert.Empty(await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None));
    }
}
