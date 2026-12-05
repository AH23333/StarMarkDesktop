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
/// ai_chat_turns（片395·P-337 ㉜ 第五刀「问答历史跨会话」）的仓储腿与 schema 面行为：
/// 一问一答成对往返（id 升序＝时间序）、跨条目互不串门、清空只清本条目（幂等答案）、
/// 无外键残留行存得住、新库出生即带表。
/// <para>CurrentVersion 货币钉另有八处门（本片抬 21→22），本档只钉表自己。</para>
/// </summary>
public sealed class AiChatTurnTests : IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;

    public AiChatTurnTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"starmark_aichatturns_{Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
    }

    public void Dispose()
    {
        try { SqliteConnection.ClearAllPools(); File.Delete(_dbPath); } catch { }
    }

    private long SeedItem(string marker)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $@"
            INSERT INTO items (type, source, source_id, title, subtitle, uri, search_text,
                               description, created_at, updated_at, hidden, pinned, stale, health)
            VALUES ('githubstar', 'github', 'chat/{marker}', 'chat probe {marker}', '',
                    'https://github.com/chat/{marker}', '', NULL, 1, 1, 0, 0, 0, 0);
            SELECT last_insert_rowid();";
        return (long)cmd.ExecuteScalar()!;
    }

    [Fact]
    public async Task AddThenGetRoundtripsPairsInIdOrder_UnknownItemStaysEmpty()
    {
        var id = SeedItem("a");
        var repo = new ItemRepository(_factory);
        // 没问过＝空表（诚实空，不拿猜测值硬凑）
        Assert.Empty(await repo.GetItemChatTurnsAsync(id, CancellationToken.None));

        var first = await repo.AddItemChatTurnAsync(id, "这个项目是干嘛的？", "一句话：示例仓库。", 1000, CancellationToken.None);
        var second = await repo.AddItemChatTurnAsync(id, "怎么装？", "照 README 装。", 2000, CancellationToken.None);
        // AUTOINCREMENT 严格递增：回放序＝时间序（后落的轮排在后，对话从上往下读）
        Assert.True(second > first);

        var rows = await repo.GetItemChatTurnsAsync(id, CancellationToken.None);
        Assert.Equal(2, rows.Count);
        Assert.Equal(first, rows[0].Id);
        Assert.Equal(second, rows[1].Id);
        Assert.Equal(id, rows[0].ItemId);
        Assert.Equal("这个项目是干嘛的？", rows[0].Question);
        Assert.Equal("一句话：示例仓库。", rows[0].Answer);
        Assert.Equal(1000, rows[0].CreatedAt);
        Assert.Equal("怎么装？", rows[1].Question);
        Assert.Equal("照 README 装。", rows[1].Answer);
        // 同一问可以再问（无 UNIQUE——追问不是重复拦截面）
        var third = await repo.AddItemChatTurnAsync(id, "怎么装？", "先装依赖再 build。", 3000, CancellationToken.None);
        Assert.True(third > second);
        Assert.Equal(3, (await repo.GetItemChatTurnsAsync(id, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task RowsDoNotLeakAcrossItems()
    {
        var a = SeedItem("a");
        var b = SeedItem("b");
        var repo = new ItemRepository(_factory);
        await repo.AddItemChatTurnAsync(a, "问甲", "答甲", 1, CancellationToken.None);
        // 条目隔离：乙的问答历史里查不见甲的轮
        Assert.Empty(await repo.GetItemChatTurnsAsync(b, CancellationToken.None));
    }

    [Fact]
    public async Task ClearSweepsOnlyItsOwnRows_AndStaysIdempotent()
    {
        var a = SeedItem("a");
        var b = SeedItem("b");
        var repo = new ItemRepository(_factory);
        await repo.AddItemChatTurnAsync(a, "问甲", "答甲", 1, CancellationToken.None);
        await repo.AddItemChatTurnAsync(a, "再问", "再答", 2, CancellationToken.None);
        await repo.AddItemChatTurnAsync(b, "问乙", "答乙", 3, CancellationToken.None);

        // 清空只清本条目：删两行、乙的一行原封不动
        Assert.Equal(2, await repo.ClearItemChatTurnsAsync(a, CancellationToken.None));
        Assert.Empty(await repo.GetItemChatTurnsAsync(a, CancellationToken.None));
        var left = await repo.GetItemChatTurnsAsync(b, CancellationToken.None);
        Assert.Single(left);
        Assert.Equal("问乙", left[0].Question);

        // 幂等答案：没轮可清再清＝0
        Assert.Equal(0, await repo.ClearItemChatTurnsAsync(a, CancellationToken.None));
    }

    [Fact]
    public async Task OrphanRowsSurviveWithoutTheItem_NoForeignKey()
    {
        var repo = new ItemRepository(_factory);
        // 无外键：条目不存在的轮照样存得住（残留行口径——读侧只对活条目查，id 不复用）
        var orphanId = await repo.AddItemChatTurnAsync(999999, "孤问", "孤答", 1, CancellationToken.None);
        Assert.True(orphanId > 0);
        var rows = await repo.GetItemChatTurnsAsync(999999, CancellationToken.None);
        Assert.Single(rows);
        Assert.Equal("孤问", rows[0].Question);
        Assert.Equal("孤答", rows[0].Answer);
    }

    [Fact]
    public async Task FreshDbBirthsTheTableAndVersionAdvancesTo23()
    {
        using var conn = _factory.Open();
        using var table = conn.CreateCommand();
        table.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'ai_chat_turns';";
        Assert.Equal(1L, Convert.ToInt64(await table.ExecuteScalarAsync()));

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM sync_state WHERE key = 'schema_version';";
        // 片397·P-336 起 CurrentVersion＝23（item_boards・㉗「画板联动」的表）——
        // 这颗钉子钉的是「新库出生时的 schema_version 必须等于迁移链的 CurrentVersion」，
        // 货币值随发版走（ai_chat_turns 的建表断言上一行不动）。
        Assert.Equal("23", (await cmd.ExecuteScalarAsync())?.ToString());
    }
}
