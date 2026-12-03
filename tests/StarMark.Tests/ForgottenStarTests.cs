#nullable enable
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片368·P-325 第一刀（⑥「被遗忘的 star」）的真库行为：
/// <see cref="ItemRepository.TouchOpenedAsync"/> 埋点写面（只刷 last_opened_at・不碰 updated_at・
/// 零行命中静默），与浏览/搜索两腿的 <c>forgotten</c> 排序同名臂（NULL＝从未打开排最前→
/// 最久未打开优先；置顶永远在前；两腿同档必须同序）。
/// <para>last_opened_at 刻意不进 <see cref="Item"/> 水合面：它是排序侧数据（排序档现读现用），
/// 读列用裸 SQL——不为一颗排序锚给全库读写面添一列搬运。</para>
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

    private object? Scalar(string sql)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }

    /// <summary>三兄弟：A 从未打开、B 打开得早（100）、C 打开得晚（900）。</summary>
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
}
