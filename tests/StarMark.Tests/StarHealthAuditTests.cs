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

    /// <param name="fullName">探针带回的<b>当前</b>全名。默认 <c>owner/repo-{id}</c>——与 StarRow 的默认库存名
    /// 「owner/repo」必不一致＝现有例会顺带写一条改名活动（各例只断 health，无害）。</param>
    private static HttpResponseMessage Ok(long id, string? fullName = null)
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent(
                $"{{\"id\":{id},\"full_name\":{JsonSerializer.Serialize(fullName ?? $"owner/repo-{id}")}}}",
                Encoding.UTF8, "application/json"),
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

    [Fact]
    public async Task ProbeBudget_BadSourceIdsDoNotConsumeSlots_ValidRowsBehindStillGetProbed()
    {
        // 50 颗形状不合的失联行排在前面：它们不发请求、不该占「每轮 50 颗」的预算槽位，
        // 否则后面的合法行每轮都被裁在预算外、永远轮不到分型（片842）。
        var seeds = new List<Item>();
        for (var i = 0; i < StarHealthAuditor.MaxProbesPerRun; i++)
            seeds.Add(new Item
            {
                Type = ItemType.GitHubStar, Source = ItemSources.GitHub,
                SourceId = $"trending-bookmark:bad-{i}",
                Title = $"bad-{i}", Subtitle = $"bad-{i}",
                Uri = $"https://github.com/bad/{i}",
                CreatedAt = 100, UpdatedAt = 100, SyncedAt = 100,
            });
        seeds.Add(StarRow(101));
        await _repo.UpsertAsync(seeds, CancellationToken.None);
        await MarkStaleAsync();

        var handler = new ProbeScriptHandler(id => Ok(id));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(1, handler.Requests);
        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(101));
    }

    // ============================================================
    // 片353·P-309 第三刀：改名侦测 → 活动流入账
    // ============================================================

    [Fact]
    public async Task StaleRow_Probe200_RenamedRepo_WritesRepoRenamedActivity()
    {
        // 失联行的 extra_json 停在旧名（最后一次同步时刻），探针按 id 带回当前全名＝改过名
        await _repo.UpsertAsync(new[] { StarRow(101, fullName: "owner/old-name") }, CancellationToken.None);
        await MarkStaleAsync();
        var handler = new ProbeScriptHandler(id => Ok(id, "owner/new-name"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(101));
        // 活动一行（照 ReleaseSeen 先例）：itemKey 用「source:source_id」口径；标题快照「旧→新」；
        // URI 指当前全名的仓库页——行不在了也念得出、点得开。
        var activity = Assert.Single(await _repo.GetActivityAsync(50, CancellationToken.None),
            a => a.Kind == ActivityKind.RepoRenamed);
        Assert.Equal("github:repo-101", activity.ItemKey);
        Assert.Equal("「owner/old-name」→「owner/new-name」", activity.Title);
        Assert.Equal("https://github.com/owner/new-name", activity.Uri);
    }

    [Fact]
    public async Task StaleRow_Probe200_SameFullName_NoRenameActivity()
    {
        await _repo.UpsertAsync(new[] { StarRow(101, fullName: "owner/same-name") }, CancellationToken.None);
        await MarkStaleAsync();
        var handler = new ProbeScriptHandler(id => Ok(id, "owner/same-name"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(101));
        Assert.DoesNotContain(await _repo.GetActivityAsync(50, CancellationToken.None),
            a => a.Kind == ActivityKind.RepoRenamed);
    }

    [Fact]
    public async Task StaleRow_Probe404_NoRenameActivity()
    {
        await _repo.UpsertAsync(new[] { StarRow(101, fullName: "owner/old-name") }, CancellationToken.None);
        await MarkStaleAsync();
        var handler = new ProbeScriptHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);

        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(StarHealth.Dead, await HealthOfAsync(101));
        // 404 没有当前全名可比，改名腿压根不进——只许分型，不许瞎写活动
        Assert.DoesNotContain(await _repo.GetActivityAsync(50, CancellationToken.None),
            a => a.Kind == ActivityKind.RepoRenamed);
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
    // 片359·P-309 第六刀：配额让路（预算调度）
    // ============================================================

    /// <summary>给响应挂上 GitHub 配额头（片359 测试用）：重置时刻定在一小时外＝窗口活着。</summary>
    private static HttpResponseMessage WithQuota(HttpResponseMessage response, long remaining)
    {
        response.Headers.Add("X-RateLimit-Remaining", remaining.ToString());
        response.Headers.Add("X-RateLimit-Reset",
            (DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600).ToString());
        return response;
    }

    [Fact]
    public async Task QuotaTight_ProbesYieldWholeRun_ResumeWhenReplenished()
    {
        await _repo.UpsertAsync(new[] { StarRow(101), StarRow(102) }, CancellationToken.None);
        await MarkStaleAsync();

        // 遥测随响应走（客户端咽喉喂的）：先探一颗库外的 repo（999）预载「紧张」读数（剩 10
        // ＜ 2+底仓 200）——handler 按 id 应答，库外 id 无害
        long remaining = 10;
        var handler = new ProbeScriptHandler(id => WithQuota(Ok(id), remaining));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        await client.ProbeRepoAsync(999, CancellationToken.None);

        var auditor = new StarHealthAuditor(_repo, () => client);
        Assert.True(await auditor.RunAsync(CancellationToken.None));

        // 预载那一发之外零探针：整轮让路，失联行留 Unknown、留待下轮
        Assert.Equal(1, handler.Requests);
        Assert.Equal(StarHealth.Unknown, await HealthOfAsync(101));
        Assert.Equal(StarHealth.Unknown, await HealthOfAsync(102));

        // 配额回满（同一 handler 的下一发响应带回充裕读数，再预载一次让咽喉吃进新读数）：
        // 探针照常出发，失联行补上分型
        remaining = 4000;
        await client.ProbeRepoAsync(998, CancellationToken.None);
        Assert.True(await auditor.RunAsync(CancellationToken.None));

        Assert.Equal(4, handler.Requests);   // 预载 999×1＋让路轮零发＋预载 998×1＋回满轮探 101/102×2
        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(101));
        Assert.Equal(StarHealth.Unstarred, await HealthOfAsync(102));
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

    // ============================================================
    // 片298·P-309 第二刀：读数/一键清/读出面
    // ============================================================

    /// <summary>四桶读数的种子：star1 在册归档、star2 失联已取消星、star3 失联已删除、
    /// star4 失联待探明，外加一颗失联书签（作用域外，哪桶都不进）。</summary>
    private async Task SeedCountsFixtureAsync()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(1), StarRow(2), StarRow(3), StarRow(4),
            new Item
            {
                Type = ItemType.Bookmark, Source = ItemSources.Chrome,
                SourceId = "https://example.com", Title = "书签", Uri = "https://example.com",
                CreatedAt = 100, UpdatedAt = 100, SyncedAt = 100,
            },
        }, CancellationToken.None);
        // star1 留在册；2/3/4 失联；书签族单独对账全部置失联
        await _repo.ReconcileStaleAsync(ItemSources.GitHub, ItemType.GitHubStar,
            new[] { "repo-1" }, CancellationToken.None);
        await _repo.ReconcileStaleAsync(ItemSources.Chrome, ItemType.Bookmark,
            System.Array.Empty<string>(), CancellationToken.None);
        await _repo.SetStarHealthBatchAsync(new[]
        {
            new StarHealthUpdate(await ItemIdOf("repo-1"), StarHealth.Archived),
            new StarHealthUpdate(await ItemIdOf("repo-2"), StarHealth.Unstarred),
            new StarHealthUpdate(await ItemIdOf("repo-3"), StarHealth.Dead),
        }, CancellationToken.None);
    }

    private async Task<long> ItemIdOf(string sourceId)
        => (await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None))
            .Single(r => r.SourceId == sourceId).ItemId;

    [Fact]
    public async Task Counts_FourBuckets_ScopedToGitHubStars()
    {
        await SeedCountsFixtureAsync();

        var counts = await _repo.GetStarHealthCountsAsync(CancellationToken.None);

        Assert.Equal(new StarHealthCounts(Archived: 1, Unstarred: 1, Dead: 1, StaleUnprobed: 1), counts);
    }

    [Fact]
    public async Task DeleteProbedStaleStars_TakesOnlyProbedStaleStarRows()
    {
        await SeedCountsFixtureAsync();

        var removed = await _repo.DeleteProbedStaleStarsAsync(CancellationToken.None);

        Assert.Equal(2, removed);   // 只带走已取消星（repo-2）与已删除（repo-3）那两颗
        var left = await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None);
        Assert.Equal(new[] { "repo-1", "repo-4" },
            left.Select(r => r.SourceId).OrderBy(x => x, StringComparer.Ordinal).ToArray());
        // 在册归档与失联待探明的 Star 留下；作用域外的失联书签也一根毫毛不动
        var bookmarks = await _repo.GetAllAsync(new BrowseFilter { Limit = 10 }, CancellationToken.None);
        Assert.Contains(bookmarks, i => i.Type == ItemType.Bookmark && i.Stale);
    }

    [Fact]
    public async Task ReadPaths_CarryHealthIntoItems()
    {
        await SeedCountsFixtureAsync();

        // 渲染 SELECT 的 19 号位（GetAll）：卡片徽标读的就是这一腿
        var all = await _repo.GetAllAsync(new BrowseFilter { Limit = 20 }, CancellationToken.None);
        Assert.Equal(StarHealth.Archived, all.Single(i => i.SourceId == "repo-1").Health);
        Assert.Equal(StarHealth.Unstarred, all.Single(i => i.SourceId == "repo-2").Health);
        Assert.Equal(StarHealth.Dead, all.Single(i => i.SourceId == "repo-3").Health);
        Assert.Equal(StarHealth.Unknown, all.Single(i => i.SourceId == "repo-4").Health);
        // 书签行不在巡检作用域：health 永远 Unknown（防御式读的缺列臂不触发——它带列，值就是 0）
        Assert.Equal(StarHealth.Unknown, all.Single(i => i.Type == ItemType.Bookmark).Health);

        // 搜索腿（SearchAsync 的 SELECT 同样带列）
        var searched = await _repo.SearchAsync("owner", new SearchFilter(), CancellationToken.None);
        Assert.Equal(StarHealth.Archived, searched.Items.Single(i => i.SourceId == "repo-1").Health);
        Assert.Equal(StarHealth.Dead, searched.Items.Single(i => i.SourceId == "repo-3").Health);
    }

    // ============================================================
    // 软删除㉞（片358·P-309 第五刀）：类型翻转，非删行
    // ============================================================

    /// <summary>软删除例的种子：计数种子的形，另在「已取消星」那颗（repo-2）上挂用户的笔记与标签——
    /// 软删除的卖点就是这些不丢，得先有东西可丢。</summary>
    private async Task SeedMemorialFixtureAsync()
    {
        var annotated = StarRow(2);
        annotated.Notes = "当年参考过的实现";
        annotated.Tags.Add("dotnet");
        await _repo.UpsertAsync(new[]
        {
            StarRow(1), annotated, StarRow(3), StarRow(4),
            new Item
            {
                Type = ItemType.Bookmark, Source = ItemSources.Chrome,
                SourceId = "https://example.com", Title = "书签", Uri = "https://example.com",
                CreatedAt = 100, UpdatedAt = 100, SyncedAt = 100,
            },
        }, CancellationToken.None);
        await _repo.ReconcileStaleAsync(ItemSources.GitHub, ItemType.GitHubStar,
            new[] { "repo-1" }, CancellationToken.None);
        await _repo.ReconcileStaleAsync(ItemSources.Chrome, ItemType.Bookmark,
            System.Array.Empty<string>(), CancellationToken.None);
        await _repo.SetStarHealthBatchAsync(new[]
        {
            new StarHealthUpdate(await ItemIdOf("repo-1"), StarHealth.Archived),
            new StarHealthUpdate(await ItemIdOf("repo-2"), StarHealth.Unstarred),
            new StarHealthUpdate(await ItemIdOf("repo-3"), StarHealth.Dead),
        }, CancellationToken.None);
    }

    [Fact]
    public async Task SoftDelete_TypeFlip_RowStaysWithNotesAndTags()
    {
        await SeedMemorialFixtureAsync();

        var memorialized = await _repo.SoftDeleteProbedStaleStarsAsync(CancellationToken.None);

        Assert.Equal(2, memorialized);   // 已取消星（repo-2）与已删除（repo-3）转纪念；在册/待探明不掺
        var all = await _repo.GetAllAsync(new BrowseFilter { Limit = 20 }, CancellationToken.None);
        // 行一根毫毛不删：类型翻成纪念条目，笔记标签原样在
        var memorial2 = all.Single(i => i.SourceId == "repo-2");
        Assert.Equal(ItemType.StarMemorial, memorial2.Type);
        Assert.Equal("当年参考过的实现", memorial2.Notes);
        Assert.Contains("dotnet", memorial2.Tags);
        Assert.Equal(ItemType.StarMemorial, all.Single(i => i.SourceId == "repo-3").Type);
        // 在册（repo-1）与失联待探明（repo-4）仍是 star，作用域外的失联书签也一根毫毛不动
        Assert.Equal(ItemType.GitHubStar, all.Single(i => i.SourceId == "repo-1").Type);
        Assert.Equal(ItemType.GitHubStar, all.Single(i => i.SourceId == "repo-4").Type);
        Assert.Equal(ItemType.Bookmark, all.Single(i => i.Type == ItemType.Bookmark).Type);
    }

    [Fact]
    public async Task SoftDelete_StarScopesExcludeMemorialRows()
    {
        await SeedMemorialFixtureAsync();
        await _repo.SoftDeleteProbedStaleStarsAsync(CancellationToken.None);

        // 巡检查询（对账的失联判定与探针取材都从这一腿来）：纪念行不在
        var rows = await _repo.GetGitHubStarHealthRowsAsync(CancellationToken.None);
        Assert.Equal(new[] { "repo-1", "repo-4" },
            rows.Select(r => r.SourceId).OrderBy(x => x, StringComparer.Ordinal).ToArray());

        // 计数：已取消星/已删除两桶归零（在册归档与待探明还在——它们没被转）
        var counts = await _repo.GetStarHealthCountsAsync(CancellationToken.None);
        Assert.Equal(new StarHealthCounts(Archived: 1, Unstarred: 0, Dead: 0, StaleUnprobed: 1), counts);

        // 浏览「全部」视图：纪念行照常出面（GetAllAsync 不滤 stale——灰卡即故事）
        var all = await _repo.GetAllAsync(new BrowseFilter { Limit = 20 }, CancellationToken.None);
        Assert.Equal(2, all.Count(i => i.Type == ItemType.StarMemorial));
        // 浏览 star 视图：出域
        var starView = await _repo.GetAllAsync(
            new BrowseFilter { TypeFilter = ItemType.GitHubStar.ToString().ToLowerInvariant(), Limit = 20 },
            CancellationToken.None);
        Assert.Equal(new[] { "repo-1", "repo-4" },
            starView.Select(i => i.SourceId).OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task SoftDelete_ReconcileDoesNotTouchMemorialRows()
    {
        await SeedMemorialFixtureAsync();
        await _repo.SoftDeleteProbedStaleStarsAsync(CancellationToken.None);

        // star 一侧整轮对账（源里依旧没有它们）：纪念行不被置 stale、不被翻型、不被清 health——
        // 类型出域就是「对账口径单列」的本钱，这一例钉的是它真的成立
        await MarkStaleAsync();

        var all = await _repo.GetAllAsync(new BrowseFilter { Limit = 20 }, CancellationToken.None);
        var memorial2 = all.Single(i => i.SourceId == "repo-2");
        Assert.Equal(ItemType.StarMemorial, memorial2.Type);
        Assert.True(memorial2.Stale);
        Assert.Equal(StarHealth.Unstarred, memorial2.Health);
    }

    [Fact]
    public async Task Resurrection_ReStarFlipsBackFullChainWithoutNewCode()
    {
        await SeedMemorialFixtureAsync();
        await _repo.SoftDeleteProbedStaleStarsAsync(CancellationToken.None);

        // 用户重新 star repo-2：同步那一轮的 UpsertOne conflict 臂（type = excluded.type）翻回
        await _repo.UpsertAsync(new[] { StarRow(2, archived: false) }, CancellationToken.None);
        // 同一轮对账：源清单里有它了，stale 清位
        await _repo.ReconcileStaleAsync(ItemSources.GitHub, ItemType.GitHubStar,
            new[] { "repo-2" }, CancellationToken.None);
        // 同一轮 SyncCompleted 巡检：在册分型现读现判，不探针
        var handler = new ProbeScriptHandler(_ => throw new Xunit.Sdk.XunitException("复活的在册行不该发任何探针"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var auditor = new StarHealthAuditor(_repo, () => client);
        Assert.True(await auditor.RunAsync(CancellationToken.None));

        var all = await _repo.GetAllAsync(new BrowseFilter { Limit = 20 }, CancellationToken.None);
        // 一颗行没多出来：复活＝同一行翻回，不是新插一行（source+source_id 唯一）
        var revived = all.Single(i => i.SourceId == "repo-2");
        Assert.Equal(ItemType.GitHubStar, revived.Type);
        Assert.False(revived.Stale);
        Assert.Equal(StarHealth.Alive, revived.Health);
        // 用户的笔记与标签全程没丢
        Assert.Equal("当年参考过的实现", revived.Notes);
        Assert.Contains("dotnet", revived.Tags);

        // 另一颗纪念行（repo-3）不为所动：还是纪念条目
        Assert.Equal(ItemType.StarMemorial, all.Single(i => i.SourceId == "repo-3").Type);

        // 计数收官：已取消星/已删除两桶为 0（一颗复活成 Alive、一颗转纪念出域）
        var counts = await _repo.GetStarHealthCountsAsync(CancellationToken.None);
        Assert.Equal(0, counts.Unstarred);
        Assert.Equal(0, counts.Dead);
    }
}
