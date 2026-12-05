#nullable enable
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// summary_caches（片393·P-337 ㉜ 第四刀「总结缓存」）的仓储腿与 schema 面行为：读/写
/// 往返、重复写整行覆盖、缺行＝null（诚实空）、无外键残留行存得住。指纹本身是纯函数
/// （<c>AiSummaryTests</c> 那一侧钉），这里只钉「行」这一层。
/// <para>CurrentVersion 货币钉另有七处门（片395 抬 21→22），本档只钉表自己。</para>
/// </summary>
public sealed class SummaryCacheTests : IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;

    public SummaryCacheTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"starmark_summarycache_{Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
    }

    public void Dispose()
    {
        try { SqliteConnection.ClearAllPools(); File.Delete(_dbPath); } catch { }
    }

    private long SeedItem()
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO items (type, source, source_id, title, subtitle, uri, search_text,
                               description, created_at, updated_at, hidden, pinned, stale, health)
            VALUES ('githubstar', 'github', 'a/b', 'cache probe', '', 'https://github.com/a/b', '',
                    NULL, 1, 1, 0, 0, 0, 0);
            SELECT last_insert_rowid();";
        return (long)cmd.ExecuteScalar()!;
    }

    [Fact]
    public async Task PutThenGetRoundtripsTheRow_MissingIsNull()
    {
        var id = SeedItem();
        var repo = new ItemRepository(_factory);
        // 没总结过＝null（诚实空，不拿猜测值硬凑）
        Assert.Null(await repo.GetItemSummaryCacheAsync(id));

        await repo.PutItemSummaryCacheAsync(id, "一句话总结。", "key-1", 1000, CancellationToken.None);
        var row = await repo.GetItemSummaryCacheAsync(id);
        Assert.NotNull(row);
        Assert.Equal(id, row!.ItemId);
        Assert.Equal("一句话总结。", row.Summary);
        Assert.Equal("key-1", row.MaterialKey);
        Assert.Equal(1000, row.GeneratedAt);
    }

    [Fact]
    public async Task SecondPutOverwritesTheWholeRow_FingerprintAndSentenceStayPaired()
    {
        var id = SeedItem();
        var repo = new ItemRepository(_factory);
        await repo.PutItemSummaryCacheAsync(id, "旧句", "key-1", 1000, CancellationToken.None);
        await repo.PutItemSummaryCacheAsync(id, "新句", "key-2", 2000, CancellationToken.None);
        var row = await repo.GetItemSummaryCacheAsync(id);
        // 重复/重新总结＝整行覆盖：材料指纹与那句话永远成对（旧指纹配新句＝缓存自欺）
        Assert.Equal("新句", row!.Summary);
        Assert.Equal("key-2", row.MaterialKey);
        Assert.Equal(2000, row.GeneratedAt);
    }

    [Fact]
    public async Task OrphanRowSurvivesWithoutTheItem_RowsDoNotLeakAcrossItems()
    {
        var repo = new ItemRepository(_factory);
        // 无外键：条目不存在的行照样存得住（残留行口径——读侧只对活条目查＋指纹对不上不认）
        await repo.PutItemSummaryCacheAsync(999999, "孤行", "key-x", 1, CancellationToken.None);
        var orphan = await repo.GetItemSummaryCacheAsync(999999);
        Assert.Equal("孤行", orphan!.Summary);

        // 一颗条目一行：别的条目查不见这行（id 是唯一键，互不串门）
        var id = SeedItem();
        Assert.Null(await repo.GetItemSummaryCacheAsync(id));
    }

    [Fact]
    public async Task FreshDbBirthsTheTableAndVersionAdvancesTo22()
    {
        using var conn = _factory.Open();
        using var table = conn.CreateCommand();
        table.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'summary_caches';";
        Assert.Equal(1L, Convert.ToInt64(await table.ExecuteScalarAsync()));

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM sync_state WHERE key = 'schema_version';";
        // 片395·P-337 起 CurrentVersion＝22（ai_chat_turns・㉜「问答历史跨会话」的表）
        Assert.Equal("22", (await cmd.ExecuteScalarAsync())?.ToString());
    }
}
