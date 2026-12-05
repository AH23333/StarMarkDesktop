#nullable enable
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片397·P-336 ㉗「画板联动」・引擎刀的真库行为：<c>item_boards</c> 读写面（挂联・
/// created_at 降序・双键解除幂等・UNIQUE 幂等锚）＋<c>schema v23</c> 建表与版本号。
/// 仓储走真 SQLite temp 库（同 <c>ExcerptTests</c> 形）。
/// </summary>
public sealed class ItemBoardTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public ItemBoardTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_itemboard_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    // ============================================================
    // 节 A・item_boards 读写面（挂联・清单序・UNIQUE 幂等锚・双键解除）
    // ============================================================

    [Fact]
    public async Task Add_AndGetBack_RoundTrips()
    {
        await _repo.AddItemBoardAsync(7, "20261206-a1b2c3d4", 1000, CancellationToken.None);

        var rows = await _repo.GetItemBoardsAsync(7, CancellationToken.None);
        var row = Assert.Single(rows);
        Assert.Equal(7, row.ItemId);
        Assert.Equal("20261206-a1b2c3d4", row.SceneId);
        Assert.Equal(1000, row.CreatedAt);
    }

    [Fact]
    public async Task Add_SameBoardTwice_UniqueAnchorKeepsOneRow()
    {
        // UNIQUE(item_id, scene_id)＝幂等锚：同一块板重复挂同一颗条目被 INSERT OR IGNORE
        // 挡下——清单不翻倍（「新起一块」每一拍都是新 id，但手动补挂/回放路要有这道锚）。
        await _repo.AddItemBoardAsync(7, "20261206-a1b2c3d4", 1000, CancellationToken.None);
        await _repo.AddItemBoardAsync(7, "20261206-a1b2c3d4", 2000, CancellationToken.None);

        var rows = await _repo.GetItemBoardsAsync(7, CancellationToken.None);
        var row = Assert.Single(rows);
        Assert.Equal(1000, row.CreatedAt);   // IGNORE 挡下的是第二发：首发那行的钟不动
    }

    [Fact]
    public async Task Get_OrdersByCreatedDesc_NewestFirst_SceneIdTiebreak()
    {
        await _repo.AddItemBoardAsync(7, "20261206-a1b2c3d4", 1000, CancellationToken.None);
        await _repo.AddItemBoardAsync(7, "20261206-b2c3d4e5", 3000, CancellationToken.None);
        await _repo.AddItemBoardAsync(7, "20261206-c3d4e5f6", 2000, CancellationToken.None);

        var rows = await _repo.GetItemBoardsAsync(7, CancellationToken.None);
        // 新挂的在前（用户回来翻自己刚起的那块不用翻到底）——序靠 created_at（挂上那一刻），
        // 同拍（同一秒挂两块）按 scene_id 升序排平局（⛔ 枚举顺序当判据——可复算）。
        Assert.Equal(
            new[] { "20261206-b2c3d4e5", "20261206-c3d4e5f6", "20261206-a1b2c3d4" },
            System.Linq.Enumerable.Select(rows, r => r.SceneId));
    }

    [Fact]
    public async Task Get_OnlyOwnRows_SameSceneMayHangOnSeveralItems()
    {
        // 同一块板可以挂多颗条目（双键的身份是「条目×板」，不是板单独）：清单各回各的，
        // 互不串门。
        await _repo.AddItemBoardAsync(7, "20261206-a1b2c3d4", 1000, CancellationToken.None);
        await _repo.AddItemBoardAsync(8, "20261206-a1b2c3d4", 1000, CancellationToken.None);
        await _repo.AddItemBoardAsync(7, "20261206-b2c3d4e5", 2000, CancellationToken.None);

        var rows7 = await _repo.GetItemBoardsAsync(7, CancellationToken.None);
        Assert.Equal(2, rows7.Count);
        var rows8 = await _repo.GetItemBoardsAsync(8, CancellationToken.None);
        Assert.Single(rows8);
        Assert.Equal("20261206-a1b2c3d4", rows8[0].SceneId);
    }

    [Fact]
    public async Task Remove_UsesBothKeys_WrongItemDoesNotDelete_ThenIdempotentFalse()
    {
        await _repo.AddItemBoardAsync(7, "20261206-a1b2c3d4", 1000, CancellationToken.None);
        await _repo.AddItemBoardAsync(8, "20261206-a1b2c3d4", 1000, CancellationToken.None);

        // 双键防线：只凭 scene_id 删会把别的条目对同一块板的挂联一起带走——item_id 对不上＝false，行不动。
        Assert.False(await _repo.RemoveItemBoardAsync(8, "20261206-b2c3d4e5", CancellationToken.None), "没挂过就删＝false");
        Assert.False(await _repo.RemoveItemBoardAsync(6, "20261206-a1b2c3d4", CancellationToken.None), "别人的挂联删不得");
        Assert.Equal(2, (await _repo.GetItemBoardsAsync(7, CancellationToken.None)).Count
            + (await _repo.GetItemBoardsAsync(8, CancellationToken.None)).Count);

        Assert.True(await _repo.RemoveItemBoardAsync(7, "20261206-a1b2c3d4", CancellationToken.None));
        Assert.False(await _repo.RemoveItemBoardAsync(7, "20261206-a1b2c3d4", CancellationToken.None), "删过了再删＝false（幂等答案）");
        Assert.Empty(await _repo.GetItemBoardsAsync(7, CancellationToken.None));
        // 只解除这一条：条目 8 对同一块板的挂联原封不动（解除的是「归属」，不是板本身）
        Assert.Single(await _repo.GetItemBoardsAsync(8, CancellationToken.None));
    }

    [Fact]
    public async Task Add_OnUnknownItemId_Succeeds_NoForeignKey()
    {
        // 无外键是这族表的口径（墓碑/摘抄/问答历史同族）：残留行无害——
        // 读侧按活条目查不见，id 不复用。
        await _repo.AddItemBoardAsync(12345, "20261206-a1b2c3d4", 1000, CancellationToken.None);
        Assert.Single(await _repo.GetItemBoardsAsync(12345, CancellationToken.None));
    }

    // ============================================================
    // 节 B・schema v23：建表、索引与版本号
    // ============================================================

    [Fact]
    public async Task Schema_V23TableIndexBirthAndVersionNumberAdvances()
    {
        // 新库随 Schema.sql 出生即带 item_boards 与 (item_id, created_at) 索引；
        // schema_version 推进到 23。
        using var conn = _factory.Open();
        using var table = conn.CreateCommand();
        table.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'item_boards';";
        Assert.Equal(1L, Convert.ToInt64(await table.ExecuteScalarAsync()));

        using var index = conn.CreateCommand();
        index.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'idx_item_boards_item';";
        Assert.Equal(1L, Convert.ToInt64(await index.ExecuteScalarAsync()));

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM sync_state WHERE key = 'schema_version';";
        // 片397·P-336 起 CurrentVersion＝23（item_boards・㉗「画板联动」的表）——
        // 这颗钉子钉的是「新库出生时的 schema_version 必须等于迁移链的 CurrentVersion」，
        // 货币值随发版走（v23 的建表/索引断言上一行不动）。
        Assert.Equal("23", (await cmd.ExecuteScalarAsync())?.ToString());
    }
}
