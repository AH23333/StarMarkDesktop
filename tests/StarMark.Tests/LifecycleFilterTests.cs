#nullable enable
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Core.Search;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片372·P-327（㉚）第二刀的真库行为：lifecycle 过滤腿——浏览腿（<see cref="ItemRepository.GetAllAsync"/>）
/// 与搜索腿（<see cref="ItemRepository.SearchAsync"/> FTS）的四值档／<see cref="LifecycleState.Unlabeled"/>
/// 哨兵档／无过滤三态，以及 <see cref="SearchService"/> 合并侧对实时源虚拟行的排除（Id&gt;0 钉一道）。
/// </summary>
public sealed class LifecycleFilterTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public LifecycleFilterTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_lcfilt_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    private static Item StarRow(long repoId, string title)
        => new()
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = $"repo-{repoId}",
            Title = title,
            Subtitle = title,
            Uri = $"https://github.com/owner/repo-{repoId}",
            CreatedAt = 1,
            UpdatedAt = 500,
            SyncedAt = 1,
        };

    // ────────── 浏览腿 ──────────

    [Fact]
    public async Task BrowseLeg_FourValueStage_ShowsOnlyThatStage()
    {
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha"), StarRow(2, "beta"), StarRow(3, "gamma") }, CancellationToken.None);
        var rows = await _repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        await _repo.SetLifecycleAsync(rows.Single(r => r.SourceId == "repo-1").Id, LifecycleState.Studied, CancellationToken.None);
        await _repo.SetLifecycleAsync(rows.Single(r => r.SourceId == "repo-2").Id, LifecycleState.Dropped, CancellationToken.None);

        var studied = await _repo.GetAllAsync(new BrowseFilter { Lifecycle = LifecycleState.Studied }, CancellationToken.None);
        Assert.Equal("repo-1", Assert.Single(studied).SourceId);

        var dropped = await _repo.GetAllAsync(new BrowseFilter { Lifecycle = LifecycleState.Dropped }, CancellationToken.None);
        Assert.Equal("repo-2", Assert.Single(dropped).SourceId);

        // 无过滤（null）＝三行全在——过滤腿不得把「没选」当「选了第一档」。
        var all = await _repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task BrowseLeg_UnlabeledSentinel_MatchesOnlyNullRows()
    {
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha"), StarRow(2, "beta"), StarRow(3, "gamma") }, CancellationToken.None);
        var rows = await _repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        var id1 = rows.Single(r => r.SourceId == "repo-1").Id;
        var id2 = rows.Single(r => r.SourceId == "repo-2").Id;
        await _repo.SetLifecycleAsync(id1, LifecycleState.Studied, CancellationToken.None);
        await _repo.SetLifecycleAsync(id2, LifecycleState.Using, CancellationToken.None);

        // 「全新（未标注）」档＝IS NULL：只有没标过的 repo-3。
        var fresh = await _repo.GetAllAsync(new BrowseFilter { Lifecycle = LifecycleState.Unlabeled }, CancellationToken.None);
        Assert.Equal("repo-3", Assert.Single(fresh).SourceId);

        // 清除标注＝回「全新」：清掉的行重新落进这一档（缺省即全新）。
        await _repo.SetLifecycleAsync(id2, null, CancellationToken.None);
        var freshAgain = await _repo.GetAllAsync(new BrowseFilter { Lifecycle = LifecycleState.Unlabeled }, CancellationToken.None);
        Assert.Equal(new[] { "repo-2", "repo-3" }, freshAgain.Select(r => r.SourceId).OrderBy(x => x).ToArray());
    }

    [Fact]
    public async Task BrowseLeg_NoTypeGate_FileRowsCarryLifecycleToo()
    {
        // ⛔ type 闸门（片371 裁决：lifecycle 面向所有真入库条目）：
        // 本地文件行标了「在用」，「全部来源」视图下选「在用」必须能看到它——
        // 若这条腿照抄语言/健康的 star 闸门，这一发当场红。
        var file = new Item
        {
            Type = ItemType.File,
            Source = "filesystem",
            SourceId = @"C:\docs\notes.md",
            Title = "notes.md",
            Uri = "file:///C:/docs/notes.md",
            CreatedAt = 1,
            UpdatedAt = 500,
            SyncedAt = 1,
        };
        await _repo.UpsertAsync(new[] { file, StarRow(1, "alpha") }, CancellationToken.None);
        var rows = await _repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        var fileId = rows.Single(r => r.SourceId == @"C:\docs\notes.md").Id;
        await _repo.SetLifecycleAsync(fileId, LifecycleState.Using, CancellationToken.None);

        var using_ = await _repo.GetAllAsync(new BrowseFilter { Lifecycle = LifecycleState.Using }, CancellationToken.None);
        Assert.Equal(@"C:\docs\notes.md", Assert.Single(using_).SourceId);
    }

    // ────────── 搜索腿（FTS）──────────

    [Fact]
    public async Task SearchLeg_FourValueStage_ShowsOnlyThatStage()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(1, "widget alpha"), StarRow(2, "widget beta"), StarRow(3, "widget gamma"),
        }, CancellationToken.None);
        var rows = await _repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        await _repo.SetLifecycleAsync(rows.Single(r => r.SourceId == "repo-1").Id, LifecycleState.Studied, CancellationToken.None);
        await _repo.SetLifecycleAsync(rows.Single(r => r.SourceId == "repo-3").Id, LifecycleState.Archived, CancellationToken.None);

        var studied = await _repo.SearchAsync("widget",
            new SearchFilter { Lifecycle = LifecycleState.Studied, MaxResults = 50 }, CancellationToken.None);
        Assert.Equal("repo-1", Assert.Single(studied.Items).SourceId);

        // 无过滤（null）＝三行全在。
        var all = await _repo.SearchAsync("widget", new SearchFilter { MaxResults = 50 }, CancellationToken.None);
        Assert.Equal(3, all.Items.Count);
    }

    [Fact]
    public async Task SearchLeg_UnlabeledSentinel_MatchesOnlyNullRows()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(1, "widget alpha"), StarRow(2, "widget beta"), StarRow(3, "widget gamma"),
        }, CancellationToken.None);
        var rows = await _repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        await _repo.SetLifecycleAsync(rows.Single(r => r.SourceId == "repo-1").Id, LifecycleState.Studied, CancellationToken.None);
        await _repo.SetLifecycleAsync(rows.Single(r => r.SourceId == "repo-3").Id, LifecycleState.Dropped, CancellationToken.None);

        // 「全新（未标注）」档走 @lc_unl＝1 臂（IS NULL）：只有没标过的 repo-2。
        var fresh = await _repo.SearchAsync("widget",
            new SearchFilter { Lifecycle = LifecycleState.Unlabeled, MaxResults = 50 }, CancellationToken.None);
        Assert.Equal("repo-2", Assert.Single(fresh.Items).SourceId);
    }

    // ────────── 合并侧（SearchService 兜底：实时源虚拟行）──────────

    /// <summary>实时源桩：始终可用，SearchAsync 原样返回给定条目——模拟 Everything 这类
    /// 返回 Id=0 虚拟行、不经 SQLite lifecycle 谓词的源。</summary>
    private sealed class StubSource : IItemSource
    {
        private readonly System.Collections.Generic.IReadOnlyList<Item> _items;
        public StubSource(System.Collections.Generic.IReadOnlyList<Item> items) => _items = items;
        public string SourceId => "stub";
        public string DisplayName => "stub";
        public bool IsAvailable => true;
        public Task<FetchResult> FetchAsync(SyncContext ctx, CancellationToken ct) => Task.FromResult(new FetchResult(_items, false));
        public Task<System.Collections.Generic.IReadOnlyList<Item>> SearchAsync(string query, SearchFilter filter, CancellationToken ct) => Task.FromResult(_items);
    }

    [Fact]
    public async Task MergeSide_VirtualRows_PinnedByPositiveId_OnUnlabeled()
    {
        // 库里：一条已标 studied、一条没标；实时源：一条 Id=0 虚拟行（不在库、无 lifecycle）。
        await _repo.UpsertAsync(new[] { StarRow(1, "widget studied"), StarRow(2, "widget fresh") }, CancellationToken.None);
        var rows = await _repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        await _repo.SetLifecycleAsync(rows.Single(r => r.SourceId == "repo-1").Id, LifecycleState.Studied, CancellationToken.None);
        var virtualRow = new Item
        {
            Id = 0,
            Type = ItemType.File,
            Source = "everything",
            SourceId = "virt",
            Title = "widget live",
            Uri = "file:///C:/live.txt",
        };
        var svc = new SearchService(_repo, new IItemSource[] { new StubSource(new[] { virtualRow }) });

        // Unlabeled 臂：虚拟行「确实没标过」本会被误放——Id>0 再钉一道；只有库里没标那条进来。
        var fresh = await svc.SearchAsync("widget",
            new SearchFilter { Lifecycle = LifecycleState.Unlabeled, MaxResults = 10 }, CancellationToken.None);
        Assert.Equal("repo-2", Assert.Single(fresh.Items).SourceId);

        // 四值臂：虚拟行 null 恒不匹配（自动排除）。
        var studied = await svc.SearchAsync("widget",
            new SearchFilter { Lifecycle = LifecycleState.Studied, MaxResults = 10 }, CancellationToken.None);
        Assert.Equal("repo-1", Assert.Single(studied.Items).SourceId);

        // 护栏：无过滤时虚拟行照旧出现——本刀不得误伤普通搜索。
        var all = await svc.SearchAsync("widget", new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Contains(all.Items, i => i.SourceId == "virt");
    }

    [Fact]
    public async Task DegradedTagBrowse_ForwardsLifecycleToo()
    {
        // 空关键词＋标签 → SearchService 退化为「按标签浏览」（BrowseFilter）：
        // lifecycle 是持久化全局工具栏控件，浏览态同样收窄（语言转发同款，此前漏转发就是静默失效）。
        await _repo.UpsertAsync(new[] { StarRow(1, "tagged studied"), StarRow(2, "tagged fresh") }, CancellationToken.None);
        var rows = await _repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        await _repo.SetLifecycleAsync(rows.Single(r => r.SourceId == "repo-1").Id, LifecycleState.Studied, CancellationToken.None);
        foreach (var it in rows)
            await _repo.AddTagAsync(it.Id, "shared", CancellationToken.None);

        var svc = new SearchService(_repo, System.Array.Empty<IItemSource>());
        var studied = await svc.SearchAsync("",
            new SearchFilter { Tags = new[] { "shared" }, Lifecycle = LifecycleState.Studied, MaxResults = 10 }, CancellationToken.None);
        Assert.Equal("repo-1", Assert.Single(studied.Items).SourceId);
    }
}
