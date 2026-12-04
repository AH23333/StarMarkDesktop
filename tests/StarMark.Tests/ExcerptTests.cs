#nullable enable
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片384·P-336 ㉗「摘抄关联」・引擎刀的真库行为：<c>item_excerpts</c> 读写面（多段共存・
/// id 降序・双键删除幂等・id 不复用）＋<c>schema v20</c> 建表与版本号。仓储走真 SQLite
/// temp 库（同 <c>ReleaseNoteTests</c> 形）。
/// </summary>
public sealed class ExcerptTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public ExcerptTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_excerpt_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    // ============================================================
    // 节 A・item_excerpts 读写面（多段共存・清单序・双键删除・id 不复用）
    // ============================================================

    [Fact]
    public async Task Add_AndGetBack_RoundTrips()
    {
        var id = await _repo.AddItemExcerptAsync(7, "SELECT id FROM items;", 1000, CancellationToken.None);

        var rows = await _repo.GetItemExcerptsAsync(7, CancellationToken.None);
        var row = Assert.Single(rows);
        Assert.Equal(id, row.Id);
        Assert.Equal(7, row.ItemId);
        Assert.Equal("SELECT id FROM items;", row.Content);
        Assert.Equal(1000, row.CreatedAt);
    }

    [Fact]
    public async Task Get_OrdersByIdDesc_NewestFirst()
    {
        await _repo.AddItemExcerptAsync(7, "第一段", 1000, CancellationToken.None);
        await _repo.AddItemExcerptAsync(7, "第二段", 2000, CancellationToken.None);
        await _repo.AddItemExcerptAsync(7, "第三段", 3000, CancellationToken.None);

        var rows = await _repo.GetItemExcerptsAsync(7, CancellationToken.None);
        // 新挂的在前（用户回来翻自己刚贴的那段不用翻到底）——序靠 id（挂入顺序），
        // 不靠 created_at（调用方传的钟，同拍不该打乱序）。
        Assert.Equal(new[] { "第三段", "第二段", "第一段" }, System.Linq.Enumerable.Select(rows, r => r.Content));
    }

    [Fact]
    public async Task Add_SameContentTwice_TwoRows_NoUniqueAtThisLayer()
    {
        // 无 UNIQUE 是这张表的口径：同条目几段像的就几段（重复拦截是摘抄面的判据——
        // ExcerptActions 的 existing.Any 那道；这一层只管存）。
        await _repo.AddItemExcerptAsync(7, "一样的片段", 1000, CancellationToken.None);
        await _repo.AddItemExcerptAsync(7, "一样的片段", 2000, CancellationToken.None);

        Assert.Equal(2, (await _repo.GetItemExcerptsAsync(7, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task Add_ReturnsFreshIds_NeverReused_EvenAfterDelete()
    {
        // AUTOINCREMENT：删除后 id 不复用——清单序靠 id，复用会让删过的位置看起来倒插。
        var id1 = await _repo.AddItemExcerptAsync(7, "a", 1000, CancellationToken.None);
        var id2 = await _repo.AddItemExcerptAsync(7, "b", 2000, CancellationToken.None);
        Assert.True(id2 > id1, "同条目后挂的 id 必须更大（清单「新挂的在前」靠它）");

        Assert.True(await _repo.RemoveItemExcerptAsync(7, id2, CancellationToken.None));
        var id3 = await _repo.AddItemExcerptAsync(7, "c", 3000, CancellationToken.None);
        Assert.True(id3 > id2, "删过的 id 不许复用（AUTOINCREMENT——复用会让清单看起来倒插）");
    }

    [Fact]
    public async Task Remove_UsesBothKeys_WrongItemDoesNotDelete_ThenIdempotentFalse()
    {
        var id = await _repo.AddItemExcerptAsync(7, "只属于条目 7 的片段", 1000, CancellationToken.None);

        // 双键防线：只凭 id 删会把别的条目的同名段一起带走——item_id 对不上＝false，行不动。
        Assert.False(await _repo.RemoveItemExcerptAsync(8, id, CancellationToken.None), "别人的 id 删不得");
        Assert.Single(await _repo.GetItemExcerptsAsync(7, CancellationToken.None));

        Assert.True(await _repo.RemoveItemExcerptAsync(7, id, CancellationToken.None));
        Assert.False(await _repo.RemoveItemExcerptAsync(7, id, CancellationToken.None), "没挂过就删＝false（幂等答案）");
        Assert.Empty(await _repo.GetItemExcerptsAsync(7, CancellationToken.None));
    }

    [Fact]
    public async Task Get_EmptyForUnknownItem()
    {
        Assert.Empty(await _repo.GetItemExcerptsAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task Add_OnUnknownItemId_Succeeds_NoForeignKey()
    {
        // 无外键是这族表的口径（墓碑/基线/收藏/release_notes 同族）：残留行无害——
        // 读侧按活条目查不见，id 不复用。
        await _repo.AddItemExcerptAsync(12345, "孤儿行", 1000, CancellationToken.None);
        Assert.Single(await _repo.GetItemExcerptsAsync(12345, CancellationToken.None));
    }

    // ============================================================
    // 节 B・schema v20：建表、索引与版本号
    // ============================================================

    [Fact]
    public async Task Schema_V20TableIndexBirthAndVersionNumberAdvances()
    {
        // 新库随 Schema.sql 出生即带 item_excerpts 与 (item_id, id DESC) 索引；
        // schema_version 推进到 20。
        using var conn = _factory.Open();
        using var table = conn.CreateCommand();
        table.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'item_excerpts';";
        Assert.Equal(1L, Convert.ToInt64(await table.ExecuteScalarAsync()));

        using var index = conn.CreateCommand();
        index.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'idx_item_excerpts_item';";
        Assert.Equal(1L, Convert.ToInt64(await index.ExecuteScalarAsync()));

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM sync_state WHERE key = 'schema_version';";
        // 片384·P-336 起 CurrentVersion＝20（item_excerpts・㉗「摘抄关联」的表）——
        // 这颗钉子钉的是「新库出生时的 schema_version 必须等于迁移链的 CurrentVersion」，
        // 货币值随发版走（v18 的建表断言上一行不动）。
        Assert.Equal("20", (await cmd.ExecuteScalarAsync())?.ToString());
    }
}
