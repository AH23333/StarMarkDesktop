#nullable enable
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片368·P-325 第一刀（⑥「被遗忘的 star」）的真库行为：
/// <see cref="ItemRepository.TouchOpenedAsync"/> 埋点写面（只刷 last_opened_at・不碰 updated_at・
/// 零行命中静默），与浏览/搜索两腿的 <c>forgotten</c> 排序同名臂（NULL＝从未打开排最前→
/// 最久未打开优先；置顶永远在前；两腿同档必须同序）。
/// <para>片376·P-330 谱⑱头牌「今日 star 摘要」・引擎刀同舱：新增
/// <see cref="ItemRepository.GetForgottenStarsAsync"/> 候选清单——纯遗忘序（同刻 updated_at
/// 久者优先・id 兜底）、非 star 行与隐藏行不在候选、翻牌序刻意不带置顶、
/// <c>last_opened_at</c> 原值随行带出（Item 刻意不水合那一列——排序侧数据不进读写面）。</para>
/// </summary>
public sealed class ForgottenStarTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public ForgottenStarTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_forgotten_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    /// <summary>三兄弟：A 从未打开、B 打开得早（100）、C 打开得晚（900）——P-325 排序臂的老班底。</summary>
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

    private Task<long> AddStarAsync(string repo, string title = "仓库")
        => _repo.RecordItemAsync(new Item
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = repo,
            Title = title,
            Uri = "https://github.com/" + repo,
        }, CancellationToken.None);

    /// <summary>测试里造不出任意 updated_at（RecordItemAsync 一律 now）——直接 UPDATE 那一列。</summary>
    private void RawUpdate(string sql, params (string Name, object Value)[] args)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args)
            cmd.Parameters.AddWithValue(name, value);
        cmd.ExecuteNonQuery();
    }

    private object? Scalar(string sql)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }

    // ============================================================
    // 节 A・P-325 埋点写面（TouchOpenedAsync——只刷列・零行静默）
    // ============================================================

    [Fact]
    public async Task TouchOpened_WritesColumn_AndLeavesUpdatedAtAlone()
    {
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha") }, CancellationToken.None);

        await _repo.TouchOpenedAsync(1, 4242, CancellationToken.None);

        Assert.Equal(4242L, Scalar("SELECT last_opened_at FROM items WHERE id = 1;"));        // 写面：打开时刻落列
        Assert.Equal(500L, Scalar("SELECT updated_at FROM items WHERE id = 1;"));             // 「内容变过」不许被「被看过」搅动
    }

    [Fact]
    public async Task TouchOpened_MissingRow_IsSilentlyZeroRows()
    {
        // 打开路径 fire-and-forget：行刚被同步删掉时埋点不许抛——零行命中是常态不是错。
        await _repo.TouchOpenedAsync(999999, 4242, CancellationToken.None);
    }

    // ============================================================
    // 节 B・P-325 浏览/搜索两腿的 forgotten 同名臂（置顶照旧最硬・两腿同序）
    // ============================================================

    [Fact]
    public async Task ForgottenSort_NeverOpenedFirst_ThenLongestUnopened()
    {
        // A 从未打开（沉得最深）、B 打开于 100（次深）、C 打开于 900（最近看过）。
        await _repo.UpsertAsync(new[]
        {
            StarRow(1, "alpha"), StarRow(2, "bravo"), StarRow(3, "charlie"),
        }, CancellationToken.None);
        await _repo.TouchOpenedAsync(2, 100, CancellationToken.None);
        await _repo.TouchOpenedAsync(3, 900, CancellationToken.None);

        var rows = await _repo.GetAllAsync(new BrowseFilter { Sort = "forgotten" }, CancellationToken.None);

        Assert.Equal(new[] { "alpha", "bravo", "charlie" },
            System.Linq.Enumerable.Select(rows, r => r.Title));
    }

    [Fact]
    public async Task ForgottenSort_PinnedStillWins()
    {
        // 置顶是用户手动表达的「这一条要总在眼前」——比任何排序档都硬（口径同其余档的 pinned DESC）。
        await _repo.UpsertAsync(new[]
        {
            StarRow(1, "alpha"), StarRow(2, "bravo"),
        }, CancellationToken.None);
        await _repo.TouchOpenedAsync(2, 100, CancellationToken.None);   // bravo 打开过但被置顶
        await _repo.SetPinnedAsync(2, true, CancellationToken.None);

        var rows = await _repo.GetAllAsync(new BrowseFilter { Sort = "forgotten" }, CancellationToken.None);

        Assert.Equal(new[] { "bravo", "alpha" },
            System.Linq.Enumerable.Select(rows, r => r.Title));
    }

    [Fact]
    public async Task SearchSortForgotten_MatchesBrowseOrdering()
    {
        // 搜索腿的同名臂必须与浏览腿同序（两腿同档不许分岔）：三行都含 "widget" 一词，
        // 命中 FTS 后按 forgotten 同口径排。
        await _repo.UpsertAsync(new[]
        {
            StarRow(1, "widget-alpha"), StarRow(2, "widget-bravo"), StarRow(3, "widget-charlie"),
        }, CancellationToken.None);
        await _repo.TouchOpenedAsync(2, 100, CancellationToken.None);
        await _repo.TouchOpenedAsync(3, 900, CancellationToken.None);

        var browse = await _repo.GetAllAsync(new BrowseFilter { Sort = "forgotten" }, CancellationToken.None);
        var search = await _repo.SearchAsync("widget", new SearchFilter { Sort = "forgotten" }, CancellationToken.None);

        Assert.Equal(
            System.Linq.Enumerable.Select(browse, r => r.Title),
            System.Linq.Enumerable.Select(search.Items, r => r.Title));
    }

    // ============================================================
    // 节 C・P-330 候选序（纯遗忘序——从未打开最前，与浏览 forgotten 档同判据）
    // ============================================================

    [Fact]
    public async Task EmptyLibrary_YieldsNoCandidates()
    {
        Assert.Empty(await _repo.GetForgottenStarsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task NeverOpened_SortsFirst_AndCarriesRawNull()
    {
        var opened = await AddStarAsync("a/opened");
        await AddStarAsync("b/fresh");
        await _repo.TouchOpenedAsync(opened, 5000, CancellationToken.None);

        var stars = await _repo.GetForgottenStarsAsync(CancellationToken.None);
        Assert.Equal(2, stars.Count);
        // 从未打开（NULL）＝最被遗忘，排最前；last_opened_at 原值随行带出（Item 不水合那一列）
        Assert.Equal("b/fresh", stars[0].Item.SourceId);
        Assert.Null(stars[0].LastOpenedAt);
        Assert.Equal("a/opened", stars[1].Item.SourceId);
        Assert.Equal(5000L, stars[1].LastOpenedAt);
    }

    [Fact]
    public async Task AmongOpened_OldestOpensFirst()
    {
        var older = await AddStarAsync("a/older");
        var newer = await AddStarAsync("b/newer");
        await _repo.TouchOpenedAsync(older, 1000, CancellationToken.None);
        await _repo.TouchOpenedAsync(newer, 9000, CancellationToken.None);

        var stars = await _repo.GetForgottenStarsAsync(CancellationToken.None);
        Assert.Equal("a/older", stars[0].Item.SourceId);
        Assert.Equal("b/newer", stars[1].Item.SourceId);
    }

    [Fact]
    public async Task SameOpenedAt_OlderUpdatedAtFirst()
    {
        // 同刻（含「都是从未打开」）按 updated_at 久者优先——沉得越深捞得越先（口径与浏览档一致）。
        var deep = await AddStarAsync("a/deep");
        var shallow = await AddStarAsync("b/shallow");
        RawUpdate("UPDATE items SET updated_at = @deep WHERE id = @deepId;",
            ("@deep", 100L), ("@deepId", deep));
        RawUpdate("UPDATE items SET updated_at = @shallow WHERE id = @shallowId;",
            ("@shallow", 900L), ("@shallowId", shallow));

        var stars = await _repo.GetForgottenStarsAsync(CancellationToken.None);
        Assert.Equal("a/deep", stars[0].Item.SourceId);
        Assert.Equal("b/shallow", stars[1].Item.SourceId);
    }

    // ============================================================
    // 节 D・候选边界（只翻 star・不翻藏起来的・翻牌序不带置顶）
    // ============================================================

    [Fact]
    public async Task NonStarRows_AreNotCandidates()
    {
        // 翻牌只翻 star（谱⑱原文「star 流」）——书签/文件/剪贴板行不该被翻出来。
        await AddStarAsync("a/star");
        await _repo.RecordItemAsync(new Item
        {
            Type = ItemType.Bookmark, Source = "browser", SourceId = "bm1",
            Title = "书签", Uri = "https://example.com",
        }, CancellationToken.None);

        var stars = await _repo.GetForgottenStarsAsync(CancellationToken.None);
        var row = Assert.Single(stars);
        Assert.Equal("a/star", row.Item.SourceId);
    }

    [Fact]
    public async Task HiddenRows_AreNotCandidates()
    {
        // 用户藏了就是不想被翻牌（口径同规则作用域 GetRuleScopeItemsAsync）。
        var id = await AddStarAsync("a/star");
        RawUpdate("UPDATE items SET hidden = 1 WHERE id = @id;", ("@id", id));

        Assert.Empty(await _repo.GetForgottenStarsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task PinnedStar_DoesNotJumpAhead()
    {
        // 翻牌序与浏览 forgotten 档的刻意分岔：浏览档带 pinned DESC（置顶排前是浏览语境），
        // 翻牌语境里常来常往恰恰是「被遗忘」的反证——置顶且刚打开过的照旧沉底。
        var pinned = await AddStarAsync("a/pinned");
        var forgotten = await AddStarAsync("b/forgotten");
        await _repo.TouchOpenedAsync(pinned, 9000, CancellationToken.None);
        RawUpdate("UPDATE items SET pinned = 1 WHERE id = @id;", ("@id", pinned));

        var stars = await _repo.GetForgottenStarsAsync(CancellationToken.None);
        Assert.Equal("b/forgotten", stars[0].Item.SourceId);
        Assert.Equal("a/pinned", stars[1].Item.SourceId);
    }

    // ============================================================
    // 节 E・与打开埋点的联动（翻过即沉底——轮转的引擎）
    // ============================================================

    [Fact]
    public async Task TouchOpened_MovesThatStarToTheBack()
    {
        var first = await AddStarAsync("a/first");
        var second = await AddStarAsync("b/second");
        await _repo.TouchOpenedAsync(first, 1000, CancellationToken.None);
        await _repo.TouchOpenedAsync(second, 2000, CancellationToken.None);

        var before = await _repo.GetForgottenStarsAsync(CancellationToken.None);
        Assert.Equal("a/first", before[0].Item.SourceId);

        // 打开 a/first：它成了「刚打开过的」＝最不被遗忘，沉底；b/second 顶上。
        await _repo.TouchOpenedAsync(first, 9500, CancellationToken.None);
        var after = await _repo.GetForgottenStarsAsync(CancellationToken.None);
        Assert.Equal("b/second", after[0].Item.SourceId);
        Assert.Equal("a/first", after[1].Item.SourceId);
        Assert.Equal(9500L, after[1].LastOpenedAt);
    }
}
