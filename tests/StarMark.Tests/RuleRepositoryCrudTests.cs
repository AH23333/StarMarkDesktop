#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using StarMark.Data;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// ⑭·片330·P-320 第二刀（规则编辑器）的存储腿证人：<see cref="RuleRepository"/> 的四条 CRUD 腿
/// 在真 SQLite 库上逐条钉——清单读面（含停用/坏 JSON 行照列）、增（新 id）、
/// <b>改（台账跟着规则走：改条件/动作才清 rule_runs，改名/启停不清）</b>、删（连台账一起删，
/// 外键开着不清必撞）。
/// <para>口径与 <see cref="RuleEngineTests"/> 同一 fixture 形状：临时库＋Dispose 删三件套。</para>
/// </summary>
public sealed class RuleRepositoryCrudTests : IDisposable
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"starmark_rulescrud_{Guid.NewGuid():N}.db");
    private readonly DbConnectionFactory _factory;

    public RuleRepositoryCrudTests()
    {
        _factory = new DbConnectionFactory(_db);
        new MigrationRunner(_factory).EnsureSchema();
    }

    public void Dispose()
    {
        try { SqliteConnection.ClearAllPools(); } catch { /* 池里还挂着连接也照删 */ }
        foreach (var p in new[] { _db, _db + "-wal", _db + "-shm" })
            try { File.Delete(p); } catch { /* 临时库清理失败不影响断言 */ }
    }

    private RuleRepository New() => new(_factory);

    /// <summary>引擎那侧的直插样板（规则靠 SQL 进库，与本仓 RuleEngineTests 同一形状）。</summary>
    private static long InsertRule(DbConnectionFactory factory, string name, bool enabled, string conditionsJson,
        string actionsJson, long priority = 0)
    {
        using var conn = factory.Open();
        using var cmd = conn.CreateCommand();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        cmd.CommandText = "INSERT INTO rules(name, enabled, conditions_json, actions_json, priority, created_at, updated_at) VALUES(@name, @en, @cond, @act, @prio, @at, @at);";
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@en", enabled ? 1 : 0);
        cmd.Parameters.AddWithValue("@cond", conditionsJson);
        cmd.Parameters.AddWithValue("@act", actionsJson);
        cmd.Parameters.AddWithValue("@prio", priority);
        cmd.Parameters.AddWithValue("@at", now);
        cmd.ExecuteNonQuery();
        using var idCmd = conn.CreateCommand();
        idCmd.CommandText = "SELECT last_insert_rowid();";
        return (long)idCmd.ExecuteScalar()!;
    }

    private static void InsertRun(DbConnectionFactory factory, long ruleId, long itemId, string result = "ok")
    {
        using var conn = factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO rule_runs(rule_id, item_id, triggered_at, result) VALUES(@rule, @item, @at, @result);";
        cmd.Parameters.AddWithValue("@rule", ruleId);
        cmd.Parameters.AddWithValue("@item", itemId);
        cmd.Parameters.AddWithValue("@at", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        cmd.Parameters.AddWithValue("@result", result);
        cmd.ExecuteNonQuery();
    }

    private static long CountRuns(DbConnectionFactory factory, long ruleId)
    {
        using var conn = factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM rule_runs WHERE rule_id = @id;";
        cmd.Parameters.AddWithValue("@id", ruleId);
        return (long)cmd.ExecuteScalar()!;
    }

    private const string Cond = "{\"logic\":\"AND\",\"conditions\":[]}";
    private const string Act = "[]";

    [Fact]
    public async Task AddThenListRoundTripsTheRawText()
    {
        var repo = New();
        var id = await repo.AddRuleAsync("星标过千", true, Cond, Act);
        Assert.True(id > 0);

        var rows = await repo.ListRulesAsync();
        var row = Assert.Single(rows);
        Assert.Equal(id, row.Id);
        Assert.Equal("星标过千", row.Name);
        Assert.True(row.Enabled);
        Assert.Equal(Cond, row.ConditionsJson);      // 原文往返：编辑器那一面要修的就是这段 JSON 本身
        Assert.Equal(Act, row.ActionsJson);
        Assert.Equal(0, row.Priority);
    }

    [Fact]
    public async Task ListOrdersByPriorityThenId()
    {
        var repo = New();
        await repo.AddRuleAsync("a", true, Cond, Act);
        var b = await repo.AddRuleAsync("b", true, Cond, Act);
        await repo.AddRuleAsync("c", true, Cond, Act);
        using (var conn = _factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE rules SET priority = 5 WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", b);
            cmd.ExecuteNonQuery();
        }

        var names = (await repo.ListRulesAsync()).Select(r => r.Name).ToArray();
        // 与引擎读面（GetEnabledRulesAsync）同一排序：priority 升序、同优先级按 id——
        // 编辑器清单里的次序＝执行次序，⛔ 两套排序
        Assert.Equal(new[] { "a", "c", "b" }, names);
    }

    [Fact]
    public async Task ListStillShowsDisabledAndBadJsonRows()
    {
        var repo = New();
        await repo.AddRuleAsync("好的", true, Cond, Act);
        var off = InsertRule(_factory, "停用的", enabled: false, "{not json", "]]");

        // 引擎读面会跳过这两行；编辑器读面必须照列——
        // 停用行是要能重新启用的，坏 JSON 行恰恰是要修的那行
        var rows = await repo.ListRulesAsync();
        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, r => r.Id == off && !r.Enabled && r.ConditionsJson == "{not json");
    }

    [Fact]
    public async Task AddReturnsFreshIds()
    {
        var repo = New();
        var first = await repo.AddRuleAsync("一", true, Cond, Act);
        var second = await repo.AddRuleAsync("二", true, Cond, Act);
        Assert.NotEqual(first, second);
        Assert.Equal(2, (await repo.ListRulesAsync()).Count);
    }

    [Fact]
    public async Task UpdateJsonClearsOnlyThatRulesLedger()
    {
        var repo = New();
        var mine = await repo.AddRuleAsync("我的", true, Cond, Act);
        var other = await repo.AddRuleAsync("别人的", true, Cond, Act);
        InsertRun(_factory, mine, 11);
        InsertRun(_factory, other, 22);

        await repo.UpdateRuleAsync(mine, "我的", true, Cond, "[{\"type\":\"add_todo\"}]");

        Assert.Equal(0, CountRuns(_factory, mine));   // 改了动作 JSON＝想重来：这条的台账被清
        Assert.Equal(1, CountRuns(_factory, other));  // 只清这条——别处的台账⛔ 连坐
    }

    [Fact]
    public async Task UpdateNameOrToggleKeepsTheLedger()
    {
        var repo = New();
        var id = await repo.AddRuleAsync("旧名", true, Cond, Act);
        InsertRun(_factory, id, 11);

        await repo.UpdateRuleAsync(id, "新名", true, Cond, Act);    // 只改名
        Assert.Equal(1, CountRuns(_factory, id));
        await repo.UpdateRuleAsync(id, "新名", false, Cond, Act);   // 只停用
        Assert.Equal(1, CountRuns(_factory, id));
        // 那些不是「重来」：之前触发过的事实照旧成立，重新启用也不许把旧动作再打一遍
    }

    [Fact]
    public async Task DeleteRemovesTheRuleAndItsLedgerTogether()
    {
        var repo = New();
        var id = await repo.AddRuleAsync("要删的", true, Cond, Act);
        InsertRun(_factory, id, 11, result: "ok");
        InsertRun(_factory, id, 12, result: "error");

        await repo.DeleteRuleAsync(id);

        Assert.Empty(await repo.ListRulesAsync());
        Assert.Equal(0, CountRuns(_factory, id));    // 台账连坐删净：外键开着不清必撞，留着＝一包说不清来路的行
    }

    [Fact]
    public async Task UpdateOrDeleteOfAMissingIdIsSilent()
    {
        var repo = New();
        // 改/删一条不存在的规则＝无事发生——编辑器不该为「别处刚删掉的规则」红脸
        await repo.UpdateRuleAsync(999, "没有的", true, Cond, Act);
        await repo.DeleteRuleAsync(999);
        Assert.Empty(await repo.ListRulesAsync());
    }
}
