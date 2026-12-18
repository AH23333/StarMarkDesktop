#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 备份导出的确定性顺序：ExportExcerptsAsync 的契约写明「序＝rowid（挂抄先后）：恢复侧按载荷序重建行 id，
/// 挂抄顺序跨机存续」。SQL 不带 ORDER BY 时行序由查询计划决定；覆盖索引让计划从 items 外侧探针并按
/// (item_id, id DESC) 读摘抄时，旧实现会把同一颗条目的摘抄倒序导出、恢复后 id 顺序也倒过来。
/// </summary>
public sealed class BackupExportOrderGateTests : IDisposable
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"starmark_bkorder_{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        foreach (var p in new[] { _db, _db + "-wal", _db + "-shm" })
        {
            try { File.Delete(p); } catch { }
        }
    }

    [Fact]
    public async Task ExportExcerpts_KeepsInsertionOrder_EvenWhenPlannerScansCoveringIndexInReverse()
    {
        var factory = new DbConnectionFactory(_db);
        new MigrationRunner(factory).EnsureSchema();
        var items = new ItemRepository(factory);
        var seeded = Enumerable.Range(0, 10).Select(i => new Item
        {
            Type = ItemType.Bookmark,
            Source = "test",
            SourceId = $"bk-order-855-{i}",
            Title = $"顺序门测 {i}",
            Uri = $"https://example.com/bk-order-855/{i}",
            CreatedAt = 1_700_000_000,
        }).ToArray();
        await items.UpsertAsync(seeded, CancellationToken.None);
        var expected = new List<string>();
        for (var i = 0; i < 30; i++)
        {
            var content = $"第{i:D2}段";
            expected.Add(content);
            await items.AddItemExcerptAsync(seeded[i % seeded.Length].Id, content, 1_700_000_001 + i, CancellationToken.None);
        }

        // 模拟真实库里可能出现的覆盖索引＋统计信息：规划器选 items 为外循环、按 (item_id, id DESC)
        // 探 item_excerpts；无 ORDER BY 时导出会按条目分组再倒序，而不是挂抄先后（全局 rowid）。
        using (var conn = factory.Open())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "CREATE INDEX idx_test_excerpt_cover ON item_excerpts(item_id, id DESC, content, created_at); ANALYZE;";
            cmd.ExecuteNonQuery();
        }

        var repo = new BackupRepository(factory);
        var rows = await repo.ExportExcerptsAsync(CancellationToken.None);

        Assert.Equal(expected.ToArray(), rows.Select(r => r.Content).ToArray());
    }
}