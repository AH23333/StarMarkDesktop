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
/// 片381·P-335 ㉖「离线快照资料馆」第一刀（引擎＋卡片菜单）的真库行为：
/// <see cref="ReadmeArchiver"/> 的首见入档/404 合法答案（零长行・有档只触摸）/
/// Unavailable 不认领/预算轮转（fetched_at 锚）/重入跳过/手删档自愈（档不在＝不带锚全量重拉），
/// 与 <see cref="ItemRepository"/> 快照读写面（轮转序/作用域/按需单发三态）。
/// README 拉取走脚本化 <see cref="HttpMessageHandler"/>（按 owner/repo 应答），不触网；
/// 档库经 <see cref="ReadmeArchive.FolderOverride"/> 改道临时目录（写读两侧共用同一字段——
/// 各留一份 override 的那类漂移，档库注释里钉着）。
/// </summary>
public sealed class ReadmeSnapshotTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;
    private readonly string _archiveDir;

    public ReadmeSnapshotTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_readmesnap_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
        _archiveDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_readmearchive_{System.Guid.NewGuid():N}");
        System.IO.Directory.CreateDirectory(_archiveDir);
        ReadmeArchive.FolderOverride = _archiveDir;
    }

    public void Dispose()
    {
        ReadmeArchive.FolderOverride = null;
        try { System.IO.Directory.Delete(_archiveDir, true); } catch { }
        try { System.IO.File.Delete(_dbPath); } catch { }
    }

    private static GitHubOptions ConfiguredOptions()
        => new() { Token = "ghp_testtoken", PageSize = 100 };

    /// <summary>
    /// 在册 star 行。标题刻意写成「repo · 语言」形——README 端点要的 owner/repo 全名
    /// 只从 extra_json 解（GitHubStarExtra.TryReadJson），⛔ 借标题（标题不是全名，这是
    /// 快照器那颗「错把标题当全名」的坑，语料形状先钉在这）。
    /// </summary>
    private static Item StarRow(long repoId, string? extraJson = null)
        => new()
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = $"repo-{repoId}",
            Title = $"repo-{repoId} · C#",
            Subtitle = $"owner/repo-{repoId}",
            Uri = $"https://github.com/owner/repo-{repoId}",
            ExtraJson = extraJson ?? $"{{\"FullName\":\"owner/repo-{repoId}\",\"Owner\":\"owner\",\"Repo\":\"repo-{repoId}\",\"Language\":\"C#\"}}",
            CreatedAt = 100,
            UpdatedAt = 100,
            SyncedAt = 100,
        };

    /// <summary>按 owner/repo 全名应答 <c>GET /repos/{owner}/{repo}/readme</c> 的脚本 handler。</summary>
    private sealed class ReadmeScriptHandler : HttpMessageHandler
    {
        private readonly Func<string, HttpResponseMessage> _respondByFullName;
        /// <summary>配额预载等 <c>/repositories/…</c> 探针的应答（不设＝探针路径是测试 bug，抛出来）。</summary>
        private readonly Func<HttpResponseMessage>? _probeResponse;
        public int Requests;
        /// <summary>每问的 If-None-Match 原文：空串＝这问没带条件头（手删档自愈那例的判据）。</summary>
        public readonly System.Collections.Generic.List<string> IfNoneMatchSent = new();
        public readonly System.Collections.Generic.List<string> AcceptSent = new();
        public ReadmeScriptHandler(Func<string, HttpResponseMessage> respondByFullName, Func<HttpResponseMessage>? probeResponse = null)
        { _respondByFullName = respondByFullName; _probeResponse = probeResponse; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Requests);
            IfNoneMatchSent.Add(string.Join(",", request.Headers.IfNoneMatch));
            AcceptSent.Add(string.Join(",", request.Headers.Accept));
            var path = request.RequestUri!.AbsolutePath;
            if (path.StartsWith("/repositories/"))
            {
                Assert.NotNull(_probeResponse);
                return Task.FromResult(_probeResponse!());
            }
            // /repos/{owner}/{repo}/readme
            Assert.StartsWith("/repos/", path);
            Assert.EndsWith("/readme", path);
            var fullName = path.Substring("/repos/".Length, path.Length - "/repos/".Length - "/readme".Length);
            return Task.FromResult(_respondByFullName(fullName));
        }
    }

    private static HttpResponseMessage Readme(string content, string? etag = null)
    {
        var resp = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes(content)),
        };
        if (etag is not null)
            resp.Headers.ETag = new System.Net.Http.Headers.EntityTagHeaderValue(etag);
        return resp;
    }

    /// <summary>空体 200＝半截回执（README 至少一字节）：按 Unavailable 收，不认领。</summary>
    private static HttpResponseMessage EmptyBody() => new(HttpStatusCode.OK) { Content = new ByteArrayContent([]) };

    private static HttpResponseMessage NoReadme(string? etag = null)
    {
        var resp = new HttpResponseMessage(HttpStatusCode.NotFound);
        if (etag is not null)
            resp.Headers.ETag = new System.Net.Http.Headers.EntityTagHeaderValue(etag);
        return resp;
    }

    private static HttpResponseMessage NotModified() => new(HttpStatusCode.NotModified);

    /// <summary>直接抛异常的脚本 handler（模拟 HttpClient 超时 / 真取消在 SendAsync 处的形状）：片836。</summary>
    private sealed class ThrowingHandler : HttpMessageHandler
    {
        private readonly Func<Exception> _make;
        public ThrowingHandler(Func<Exception> make) { _make = make; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromException<HttpResponseMessage>(_make());
    }

    private static HttpResponseMessage ServerError() => new(HttpStatusCode.InternalServerError);

    private static async Task<long> ItemIdOf(ItemRepository repo, string sourceId)
        => (await repo.GetReadmeSnapshotRowsAsync(1000, CancellationToken.None)).Single(r => r.SourceId == sourceId).ItemId;

    // ============================================================
    // 首见/合法答案/不认领：行是账、档是货
    // ============================================================

    [Fact]
    public async Task FirstSeen_ArchivesFileAndRow()
    {
        var star = StarRow(101);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using var handler = new ReadmeScriptHandler(_ => Readme("# Hello\n", "\"etag-a\""));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);

        Assert.True(await archiver.RunAsync(CancellationToken.None));
        Assert.Equal(1, handler.Requests);

        // 档是货：盘上 {条目id}.md，字节原样（raw 回执直存，不加工）。
        var path = ReadmeArchive.PathFor(star.Id);
        Assert.True(System.IO.File.Exists(path));
        Assert.Equal("# Hello\n", await System.IO.File.ReadAllTextAsync(path, CancellationToken.None));

        // 行是账：字节数/缓存锚（含引号原文）/轮转锚各就位。
        var row = await _repo.GetReadmeSnapshotRowAsync(star.Id, CancellationToken.None);
        Assert.NotNull(row);
        Assert.NotNull(row!.KnownByteLength);
        Assert.Equal("# Hello\n".Length, row.KnownByteLength);
        Assert.Equal("\"etag-a\"", row.KnownEtag);
        Assert.NotNull(row.FetchedAt);
    }

    [Fact]
    public async Task NotFound_NoArchive_WritesZeroLengthRow_AdvancesRotation()
    {
        var star = StarRow(201);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using var handler = new ReadmeScriptHandler(_ => NoReadme("\"etag-404\""));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);

        Assert.True(await archiver.RunAsync(CancellationToken.None));

        // 404＝合法答案：记零长行（这颗没有 README）、刷轮转——不是「没问过」（null）。
        Assert.False(System.IO.File.Exists(ReadmeArchive.PathFor(star.Id)));
        var row = await _repo.GetReadmeSnapshotRowAsync(star.Id, CancellationToken.None);
        Assert.NotNull(row);
        Assert.Equal(0, row!.KnownByteLength);
        Assert.Equal("\"etag-404\"", row.KnownEtag);
        Assert.NotNull(row.FetchedAt);
    }

    [Fact]
    public async Task NotFound_WithArchiveOnDisk_TouchesOnly_OldFileKept()
    {
        var star = StarRow(301);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        // 第一轮：200 落档「AAA」（3 字节、锚 etag-a）。
        using (var handler1 = new ReadmeScriptHandler(_ => Readme("AAA", "\"etag-a\"")))
        {
            using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
            await new ReadmeArchiver(_repo, () => client1).RunAsync(CancellationToken.None);
        }

        // 第二轮：404（仓库没了/README 删了）——盘上的旧档不抹（「404 也不怕」正是这颗的名分），
        // 只刷轮转锚：字节数/缓存锚/档内容全原样。
        using (var handler2 = new ReadmeScriptHandler(_ => NoReadme()))
        {
            using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
            Assert.True(await new ReadmeArchiver(_repo, () => client2).RunAsync(CancellationToken.None));
        }

        var path = ReadmeArchive.PathFor(star.Id);
        Assert.True(System.IO.File.Exists(path));
        Assert.Equal("AAA", await System.IO.File.ReadAllTextAsync(path, CancellationToken.None));
        var row = await _repo.GetReadmeSnapshotRowAsync(star.Id, CancellationToken.None);
        Assert.NotNull(row);
        Assert.Equal(3, row!.KnownByteLength);
        Assert.Equal("\"etag-a\"", row.KnownEtag);
    }

    [Fact]
    public async Task Unavailable_DoesNotClaim_NothingWritten()
    {
        var star = StarRow(401);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using var handler = new ReadmeScriptHandler(_ => ServerError());
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);

        Assert.True(await archiver.RunAsync(CancellationToken.None));

        // 5xx＝没问成：一行不写（写了就把「没问成」当成了「问过没有」）、一档不落。
        Assert.False(System.IO.File.Exists(ReadmeArchive.PathFor(star.Id)));
        var row = await _repo.GetReadmeSnapshotRowAsync(star.Id, CancellationToken.None);
        Assert.NotNull(row);                                    // items 行还在（LEFT JOIN 出的读模型）
        Assert.Null(row!.KnownEtag);                            // 快照账一格没动＝仍是「没问过」
        Assert.Null(row.KnownByteLength);
        Assert.Null(row.FetchedAt);
    }

    [Fact]
    public async Task EmptyBody200_IsHalfReceipt_NotClaimed()
    {
        var star = StarRow(501);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using var handler = new ReadmeScriptHandler(_ => EmptyBody());
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);

        Assert.True(await archiver.RunAsync(CancellationToken.None));
        Assert.Equal(1, handler.Requests);

        // 空体 200＝半截回执（README 至少一字节）：按「说不清」收，不认领。
        Assert.False(System.IO.File.Exists(ReadmeArchive.PathFor(star.Id)));
        var row = await _repo.GetReadmeSnapshotRowAsync(star.Id, CancellationToken.None);
        Assert.Null(row!.KnownByteLength);
    }

    // ============================================================
    // 304 条件请求：省配额主力・只刷轮转锚
    // ============================================================

    [Fact]
    public async Task NotModified_SendsEtagQuotaFree_OnlyTouchesRotation()
    {
        var star = StarRow(601);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using (var handler1 = new ReadmeScriptHandler(_ => Readme("AAA", "\"etag-a\"")))
        {
            using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
            await new ReadmeArchiver(_repo, () => client1).RunAsync(CancellationToken.None);
            Assert.Equal(new[] { "" }, handler1.IfNoneMatchSent);   // 首问没锚可带＝不带条件头
        }

        // 第二轮：锚原样回传（含引号）、命中 304——档与账的答案面原样不动，只刷轮转锚。
        using var handler2 = new ReadmeScriptHandler(_ => NotModified());
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        Assert.True(await new ReadmeArchiver(_repo, () => client2).RunAsync(CancellationToken.None));
        Assert.Equal(new[] { "\"etag-a\"" }, handler2.IfNoneMatchSent);

        var path = ReadmeArchive.PathFor(star.Id);
        Assert.Equal("AAA", await System.IO.File.ReadAllTextAsync(path, CancellationToken.None));
        var row = await _repo.GetReadmeSnapshotRowAsync(star.Id, CancellationToken.None);
        Assert.Equal(3, row!.KnownByteLength);
        Assert.Equal("\"etag-a\"", row.KnownEtag);
    }

    // ============================================================
    // 「档在不在」以盘为准：手删档自愈
    // ============================================================

    [Fact]
    public async Task HandDeletedArchive_RefetchesWithoutEtag_SelfHeals()
    {
        var star = StarRow(701);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using (var handler1 = new ReadmeScriptHandler(_ => Readme("AAA", "\"etag-a\"")))
        {
            using var client1 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler1));
            await new ReadmeArchiver(_repo, () => client1).RunAsync(CancellationToken.None);
        }

        // 用户手删档：行还说「档在（3 字节）」，盘上已经没有——行短暂说谎。
        System.IO.File.Delete(ReadmeArchive.PathFor(star.Id));

        // 下一轮：盘上事实盖掉行缓存锚——不带 ETag 全量问（带着旧锚问会 304「没变」，
        // 可货已经不在了，304 救不回它），200 把货重新买回来。
        using var handler2 = new ReadmeScriptHandler(_ => Readme("BBB", "\"etag-b\""));
        using var client2 = new GitHubClient(ConfiguredOptions(), new HttpClient(handler2));
        Assert.True(await new ReadmeArchiver(_repo, () => client2).RunAsync(CancellationToken.None));
        Assert.Equal(new[] { "" }, handler2.IfNoneMatchSent);   // 自愈的判据：这一问没带条件头

        var path = ReadmeArchive.PathFor(star.Id);
        Assert.Equal("BBB", await System.IO.File.ReadAllTextAsync(path, CancellationToken.None));
        var row = await _repo.GetReadmeSnapshotRowAsync(star.Id, CancellationToken.None);
        Assert.Equal(3, row!.KnownByteLength);
        Assert.Equal("\"etag-b\"", row.KnownEtag);
    }

    // ============================================================
    // 读写面：轮转序与作用域
    // ============================================================

    [Fact]
    public async Task WatchRows_OrderByNeverFetchedFirstThenOldestFetched()
    {
        var stars = new[] { StarRow(801), StarRow(802), StarRow(803) };
        await _repo.UpsertAsync(stars, CancellationToken.None);
        // 802 先拉（fetched_at=100），803 后拉（fetched_at=200）：下一批候选序＝
        // 801（没拉过）→ 802（最久）→ 803（最近）。
        await _repo.SetReadmeSnapshotAsync(stars[1].Id, 3, null, 100, CancellationToken.None);
        await _repo.SetReadmeSnapshotAsync(stars[2].Id, 3, null, 200, CancellationToken.None);

        var rows = await _repo.GetReadmeSnapshotRowsAsync(3, CancellationToken.None);
        Assert.Equal(new[] { "repo-801", "repo-802", "repo-803" }, rows.Select(r => r.SourceId).ToArray());
    }

    [Fact]
    public async Task WatchRows_ScopedToInSyncGitHubStars()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(901),
            new Item
            {
                Type = ItemType.Bookmark,
                Source = ItemSources.GitHub,          // 同源不同型：不进候选
                SourceId = "repo-902",
                Title = "owner/repo-902",
                CreatedAt = 100, UpdatedAt = 100, SyncedAt = 100,
            },
        }, CancellationToken.None);
        // 903 同型但失联（对账标 stale）：档库收「还 star 着的」，失联行归 ① 巡检管生死。
        var stale = StarRow(903);
        await _repo.UpsertAsync(new[] { stale }, CancellationToken.None);
        await _repo.ReconcileStaleAsync(ItemSources.GitHub, ItemType.GitHubStar,
            new[] { "repo-901", "repo-902" }, CancellationToken.None);

        var rows = await _repo.GetReadmeSnapshotRowsAsync(10, CancellationToken.None);
        Assert.Equal("repo-901", Assert.Single(rows).SourceId);
    }

    // ============================================================
    // 预算/重入/未配 Token/配额让路
    // ============================================================

    [Fact]
    public async Task Budget_CapsAt50PerRun_CarriedByRotation()
    {
        // 101~260：160 颗在册 star，预算 50/轮——首轮只拉前 50（id 序稳定），
        // 其余的等下一轮（fetched_at 没动过，天然还排前面）。
        var stars = new Item[160];
        for (var i = 0; i < 160; i++)
            stars[i] = StarRow(101 + i);
        await _repo.UpsertAsync(stars, CancellationToken.None);

        using var handler = new ReadmeScriptHandler(_ => Readme("R"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);
        Assert.True(await archiver.RunAsync(CancellationToken.None));
        Assert.Equal(ReadmeArchiver.MaxFetchesPerRun, handler.Requests);

        // 第二轮：接着拉下一批（轮转公平——没拉过的还排在拉过的前面）。
        var before = handler.Requests;
        Assert.True(await archiver.RunAsync(CancellationToken.None));
        Assert.Equal(before + ReadmeArchiver.MaxFetchesPerRun, handler.Requests);
    }

    [Fact]
    public async Task UnconfiguredClient_AsksNothing()
    {
        await _repo.UpsertAsync(new[] { StarRow(1101) }, CancellationToken.None);
        using var handler = new ReadmeScriptHandler(_ => Readme("R"));
        using var client = new GitHubClient(new GitHubOptions { Token = "" }, new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);

        Assert.True(await archiver.RunAsync(CancellationToken.None));
        Assert.Equal(0, handler.Requests);   // 未配 Token：一颗不问、账不写
    }

    [Fact]
    public async Task RunAsync_WhilePreviousRunActive_SkipsInsteadOfQueueing()
    {
        await _repo.UpsertAsync(new[] { StarRow(1201) }, CancellationToken.None);
        using var gate = new SemaphoreSlim(0, 1);
        // 第一问挂在门上不放行：第一轮占着闸，第二轮必须跳过而不是排队。
        using var handler = new GatedReadmeHandler(gate, _ => Readme("R"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);

        var first = archiver.RunAsync(CancellationToken.None);
        Assert.False(await archiver.RunAsync(CancellationToken.None));   // 重入＝跳过（不是失败）
        gate.Release();
        Assert.True(await first);
    }

    /// <summary>把每问挂在一道门上的脚本 handler（重入测试专用）。</summary>
    private sealed class GatedReadmeHandler : HttpMessageHandler
    {
        private readonly SemaphoreSlim _gate;
        private readonly Func<string, HttpResponseMessage> _respondByFullName;
        public GatedReadmeHandler(SemaphoreSlim gate, Func<string, HttpResponseMessage> respondByFullName)
        { _gate = gate; _respondByFullName = respondByFullName; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            await _gate.WaitAsync(ct);
            var path = request.RequestUri!.AbsolutePath;
            var fullName = path.Substring("/repos/".Length, path.Length - "/repos/".Length - "/readme".Length);
            return _respondByFullName(fullName);
        }
    }

    /// <summary>给响应挂上 GitHub 配额头（配额让路测试用）：重置时刻定在一小时外＝窗口活着。</summary>
    private static HttpResponseMessage WithQuota(HttpResponseMessage response, long remaining)
    {
        response.Headers.Add("X-RateLimit-Remaining", remaining.ToString());
        response.Headers.Add("X-RateLimit-Reset",
            (DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600).ToString());
        return response;
    }

    [Fact]
    public async Task QuotaTight_RoundYields_NothingClaimed()
    {
        await _repo.UpsertAsync(new[] { StarRow(1301), StarRow(1302) }, CancellationToken.None);

        // 预载「紧张」遥测（剩 10 ＜ 2+底仓 200）：探一颗库外的 repo（999）——探针与
        // README 端点同一颗 handler，/repositories/ 前缀由探针应答器接走（探针要解 JSON，给空对象体）。
        using var handler = new ReadmeScriptHandler(
            _ => Readme("R"),
            probeResponse: () => WithQuota(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            }, 10));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        await client.ProbeRepoAsync(999, CancellationToken.None);

        var archiver = new ReadmeArchiver(_repo, () => client);
        Assert.True(await archiver.RunAsync(CancellationToken.None));

        // 预载那一发之外零请求：整轮让路（同步分页是正主，快照是耐心轮转）。
        Assert.Equal(1, handler.Requests);
        var rows = await _repo.GetReadmeSnapshotRowsAsync(ReadmeArchiver.MaxFetchesPerRun, CancellationToken.None);
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Null(r.FetchedAt));   // 账一格没动＝候选照旧排最前
    }

    // ============================================================
    // 坏 meta：解不出全名（⛔ 借标题）＝不问不写
    // ============================================================

    [Fact]
    public async Task BadMeta_NoFullName_SkippedQuietly_NoRequest()
    {
        // extra_json 有效但 FullName 空——标题「repo-1401 · C#」看着像名字，⛔ 借它拼端点
        // （README 端点按 owner/repo 问，标题不是全名）：这颗不问不写，下一轮同步刷了 meta 再来。
        var star = StarRow(1401, "{\"FullName\":\"\",\"Owner\":\"owner\",\"Repo\":\"repo-1401\"}");
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using var handler = new ReadmeScriptHandler(_ => Readme("R"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);

        Assert.True(await archiver.RunAsync(CancellationToken.None));
        Assert.Equal(0, handler.Requests);
        var row = await _repo.GetReadmeSnapshotRowAsync(star.Id, CancellationToken.None);
        Assert.Null(row!.FetchedAt);
    }

    // ============================================================
    // raw 形请求头：body 即文件字节
    // ============================================================

    [Fact]
    public async Task RequestsAskForRawReadme_AcceptHeaderPinned()
    {
        await _repo.UpsertAsync(new[] { StarRow(1501) }, CancellationToken.None);
        using var handler = new ReadmeScriptHandler(_ => Readme("R"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        await new ReadmeArchiver(_repo, () => client).RunAsync(CancellationToken.None);

        // raw 形回执：body 就是 README 文件字节（base64 JSON 信封那形多一跳解码且配额同价）。
        Assert.Contains("application/vnd.github.raw+json", Assert.Single(handler.AcceptSent));
    }

    // ============================================================
    // 按需单发（菜单「离线快照」）：FetchOneAsync 三态
    // ============================================================

    [Fact]
    public async Task FetchOne_NoArchive_FetchesOnDemand_Archived()
    {
        var star = StarRow(1601);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using var handler = new ReadmeScriptHandler(_ => Readme("CCC", "\"etag-c\""));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);

        // 档不在（后台轮转还没轮到它）：菜单点下去那一刻当场拉一发，不等轮转。
        Assert.Equal(ReadmeFetchOutcome.Archived, await archiver.FetchOneAsync(star.Id, CancellationToken.None));
        Assert.Equal(1, handler.Requests);
        Assert.Equal("CCC", await System.IO.File.ReadAllTextAsync(ReadmeArchive.PathFor(star.Id), CancellationToken.None));

        // 再点一次：档已在盘上（这层由调用方 File.Exists 先挡，这里钉的引擎侧——
        // 引擎自己也与轮转同一条路径，问完照账）。
        Assert.Equal(ReadmeFetchOutcome.Archived, await archiver.FetchOneAsync(star.Id, CancellationToken.None));
    }

    [Fact]
    public async Task FetchOne_NoReadme_Failed_RowMissingOrUnconfigured()
    {
        var star = StarRow(1701);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);

        // 404：这颗没有 README（或仓库已不在）——不是「没拿到」。
        using (var handler = new ReadmeScriptHandler(_ => NoReadme()))
        {
            using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
            var archiver = new ReadmeArchiver(_repo, () => client);
            Assert.Equal(ReadmeFetchOutcome.NoReadme, await archiver.FetchOneAsync(star.Id, CancellationToken.None));
            var row = await _repo.GetReadmeSnapshotRowAsync(star.Id, CancellationToken.None);
            Assert.Equal(0, row!.KnownByteLength);   // 零长行照记（后台轮转同一条路径）
        }

        // 5xx：没拿到（后台轮转会再试）——用同一颗已入库的行（上面 404 臂已记零长行，
        // 档不在＝不带锚全量问，撞 500）。
        using (var handler = new ReadmeScriptHandler(_ => ServerError()))
        {
            using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
            var archiver = new ReadmeArchiver(_repo, () => client);
            Assert.Equal(ReadmeFetchOutcome.Failed, await archiver.FetchOneAsync(star.Id, CancellationToken.None));
        }

        // 未配 Token：没拿到、一颗不问。
        using (var handler = new ReadmeScriptHandler(_ => Readme("R")))
        {
            using var client = new GitHubClient(new GitHubOptions { Token = "" }, new HttpClient(handler));
            var archiver = new ReadmeArchiver(_repo, () => client);
            Assert.Equal(ReadmeFetchOutcome.Failed, await archiver.FetchOneAsync(star.Id, CancellationToken.None));
            Assert.Equal(0, handler.Requests);
        }

        // 行不在（刚被同步删掉/虚拟行）：没有可拉的。
        using (var handler = new ReadmeScriptHandler(_ => Readme("R")))
        {
            using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
            var archiver = new ReadmeArchiver(_repo, () => client);
            Assert.Equal(ReadmeFetchOutcome.Failed, await archiver.FetchOneAsync(999999, CancellationToken.None));
        }
    }

    [Fact]
    public async Task FetchOne_HttpTimeout_ReturnsFailedInsteadOfThrowing()
    {
        // 「不抛（菜单路径）：坏 meta/行不在/未配 Token/网络挂一律 Failed」——HttpClient 超时抛的是
        // TaskCanceledException（OperationCanceledException 的子类），而菜单传的是 CancellationToken.None：
        // 旧实现无条件的 catch (OperationCanceledException) { throw; } 把它当成「调用方取消」照扔，
        // 超时从 FetchOneAsync 穿出去（后台轮转 RunCoreAsync 有 when (!ct.IsCancellationRequested) 兜住，
        // 同一形状的按需单发这腿漏了）——片836。
        var star = StarRow(1801);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using var handler = new ThrowingHandler(() => new TaskCanceledException("模拟：HttpClient 超时"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);

        Assert.Equal(ReadmeFetchOutcome.Failed, await archiver.FetchOneAsync(star.Id, CancellationToken.None));
        Assert.False(System.IO.File.Exists(ReadmeArchive.PathFor(star.Id)));   // 超时没拿到货，不落盘
    }

    [Fact]
    public async Task FetchOne_RealCancellation_StillThrows()
    {
        // 真取消（调用方 ct 翻了）照旧按异常语义上抛——别为了兜超时把真取消也吞成 Failed。
        var star = StarRow(1802);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        using var handler = new ThrowingHandler(() => new OperationCanceledException("模拟：真取消"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));
        var archiver = new ReadmeArchiver(_repo, () => client);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => archiver.FetchOneAsync(star.Id, cts.Token));
    }
}
