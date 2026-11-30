#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>一笔触发台账（<see cref="RuleRepository.AddRunsAsync"/> 的入参行）。</summary>
public sealed record RuleRunRecord(long RuleId, long ItemId, string Result, string? ErrorMessage = null);

/// <summary>编辑器清单的一行（⑭·片330）：条件/动作交<b>原文</b>——编辑器那一面要修的恰恰是
/// 那段 JSON 本身，先替它解开再递过去＝把要编辑的东西丢在路上（引擎那一面才要解开的形状）。</summary>
public sealed record RuleRowRecord(long Id, string Name, bool Enabled, string ConditionsJson, string ActionsJson, int Priority);

/// <summary>
/// 规则引擎（⑭·片329）的存储腿：rules 表的读面＋rule_runs 的记账/查重。
/// <para>rules 表自建库（v0 Schema）就在——「有表、有契约、无实现」是它三年的状态，
/// 本刀只补实现，<b>零 schema 改动</b>。规则体（conditions_json/actions_json）在这里
/// 反序列化成 <see cref="Rule"/>；坏 JSON 的规则<b>跳过不抛</b>（口径同体检的坏行：
/// 坏数据不许驱动崩引擎——一条手改坏的规则不该让其余规则跟着哑火）。</para>
/// <para>rule_runs 是防重的台账：<b>同一 (rule, item) 只成功触发一次</b>——
/// 引擎每轮全量评估，靠「result='ok' 的 run 已存在则跳过」拦住重复动作；
/// error 的行下轮重试（动作失败通常是暂态），成功后不再来（用户删掉动作产物＝表过态，
/// 想重来＝改规则——<see cref="UpdateRuleAsync"/> 在条件/动作变了时同事务清台账，⑭·片330 落地）。</para>
/// <para>⑭·片330 补的编辑器四条腿（<see cref="ListRulesAsync"/>／<see cref="AddRuleAsync"/>／
/// <see cref="UpdateRuleAsync"/>／<see cref="DeleteRuleAsync"/>）：清单读面交<b>原文</b>，
/// 坏 JSON 照列（引擎的腿上坏行跳过，编辑器的腿上坏行恰恰是<b>要修的那行</b>）；
/// 增删改的写事务与全仓写事务同一把 IMMEDIATE 锁语义。</para>
/// <para><b>为什么不是 IItemRepository 的一块</b>：rules 族不是 items 族——
/// 不走 items 的 upsert/通知/活动那套管线，独立小仓各管各表，互不把对方撑胖。</para>
/// </summary>
public sealed class RuleRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly DbConnectionFactory _factory;

    public RuleRepository(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    /// <summary>
    /// 取全部启用规则（enabled=1），按 priority 升序、同优先级按 id（先进先做）。
    /// 坏 JSON 的规则跳过并记一条日志，<b>不抛</b>——引擎绝不能被一条手改坏的规则整个带走。
    /// </summary>
    public async Task<IReadOnlyList<Rule>> GetEnabledRulesAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, name, conditions_json, actions_json, priority FROM rules WHERE enabled = 1 ORDER BY priority, id;";

        var rules = new List<Rule>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var id = reader.GetInt64(0);
            try
            {
                var condition = JsonSerializer.Deserialize<RuleCondition>(reader.GetString(2), JsonOptions);
                var actions = JsonSerializer.Deserialize<List<RuleActionDef>>(reader.GetString(3), JsonOptions);
                if (condition is null || actions is null) continue;
                rules.Add(new Rule
                {
                    Id = id,
                    Name = reader.GetString(1),
                    Condition = condition,
                    Actions = actions,
                    Priority = reader.GetInt32(4),
                });
            }
            catch (JsonException ex)
            {
                StarLog.Warn($"rules：规则 #{id} 的 JSON 解不开，本轮跳过（不带走其余规则）：" + ex.Message);
            }
        }
        return rules;
    }

    /// <summary>
    /// 编辑器的清单读面（⑭·片330）：<b>全部</b>规则（含停用行）按 priority、id 排，条件/动作交原文。
    /// 坏 JSON 的规则<b>照列不跳</b>——口径与 <see cref="GetEnabledRulesAsync"/> 相反：
    /// 引擎那侧跳过坏行是不被一条手改坏的规则带走；编辑器这侧坏行恰恰是要修的那行，
    /// 跳过它＝既看不见也修不好（引擎照旧跳过，修好之前它不跑）。
    /// </summary>
    public async Task<IReadOnlyList<RuleRowRecord>> ListRulesAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, name, enabled, conditions_json, actions_json, priority FROM rules ORDER BY priority, id;";
        var rows = new List<RuleRowRecord>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            rows.Add(new RuleRowRecord(
                reader.GetInt64(0), reader.GetString(1), reader.GetInt64(2) != 0,
                reader.GetString(3), reader.GetString(4), reader.GetInt32(5)));
        return rows;
    }

    /// <summary>
    /// 新增一条规则（编辑器「新增」那一按）：priority=0（默认档，与既有行同起跑）、
    /// enabled/创建时间由调用方现值落库。单条 INSERT <b>不开事务</b>——一笔要么整体可见要么没有，
    /// 没有半截可言（与既有单行 INSERT 同口径）。JSON 合法性由调用方（编辑器）先过门，这里只管落库。
    /// </summary>
    public async Task<long> AddRuleAsync(string name, bool enabled, string conditionsJson, string actionsJson, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        using var conn = _factory.Open();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO rules(name, enabled, conditions_json, actions_json, priority, created_at, updated_at) VALUES(@name, @en, @cond, @act, 0, @at, @at);";
            cmd.Parameters.AddWithValue("@name", name);
            cmd.Parameters.AddWithValue("@en", enabled ? 1 : 0);
            cmd.Parameters.AddWithValue("@cond", conditionsJson);
            cmd.Parameters.AddWithValue("@act", actionsJson);
            cmd.Parameters.AddWithValue("@at", now);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        // last_insert_rowid 只在同一条连接上有意义——这里与 INSERT 同一条 conn，⛔ 分两次 Open
        using var idCmd = conn.CreateCommand();
        idCmd.CommandText = "SELECT last_insert_rowid();";
        return (long)(await idCmd.ExecuteScalarAsync(ct))!;
    }

    /// <summary>
    /// 改一条规则（编辑器「保存」那一按）。<b>台账跟着规则走</b>：条件/动作的 JSON 变了＝「想重来」，
    /// 同一事务里把这条规则的 rule_runs 一并清掉——防重拦的是<b>同一份</b>规则的重复触发，
    /// ⛔ 拦用户改规则；只改名/启停<b>不清台账</b>（那些不是重来，之前触发过的事实照旧成立）。
    /// 读旧值、落 UPDATE、清台账三句同一把 IMMEDIATE 写锁：两连接一改一评的中途态
    /// （旧规则已错过、新规则没防重）不该被看见。缺 id 不抛——改一条不存在的规则＝无事发生。
    /// </summary>
    public async Task UpdateRuleAsync(long id, string name, bool enabled, string conditionsJson, string actionsJson, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        string oldCond, oldAct;
        using (var read = conn.CreateCommand())
        {
            read.CommandText = "SELECT conditions_json, actions_json FROM rules WHERE id = @id;";
            read.Parameters.AddWithValue("@id", id);
            await using var reader = await read.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
            {
                await tx.CommitAsync(ct);   // 缺 id：空事务照常收尾（不抛——编辑器不该为保存一条已被别处删掉的规则红脸）
                return;
            }
            oldCond = reader.GetString(0);
            oldAct = reader.GetString(1);
        }
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE rules SET name = @name, enabled = @en, conditions_json = @cond, actions_json = @act, updated_at = @at WHERE id = @id;";
            cmd.Parameters.AddWithValue("@name", name);
            cmd.Parameters.AddWithValue("@en", enabled ? 1 : 0);
            cmd.Parameters.AddWithValue("@cond", conditionsJson);
            cmd.Parameters.AddWithValue("@act", actionsJson);
            cmd.Parameters.AddWithValue("@at", now);
            cmd.Parameters.AddWithValue("@id", id);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        if (!string.Equals(oldCond, conditionsJson, StringComparison.Ordinal) ||
            !string.Equals(oldAct, actionsJson, StringComparison.Ordinal))
        {
            using var clear = conn.CreateCommand();
            clear.CommandText = "DELETE FROM rule_runs WHERE rule_id = @id;";
            clear.Parameters.AddWithValue("@id", id);
            await clear.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    /// <summary>
    /// 删一条规则（编辑器「删除」那一按）：先清它的 rule_runs 再删它本体，两句同一把 IMMEDIATE 事务。
    /// 外键每条连接都开着（DbConnectionFactory.Open 的 PRAGMA foreign_keys=ON），不清台账直接删
    /// 必撞外键；而「规则没了、台账还在」留下的那包行既说不清来路、也永远没人来收。
    /// </summary>
    public async Task DeleteRuleAsync(long id, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using (var runs = conn.CreateCommand())
        {
            runs.CommandText = "DELETE FROM rule_runs WHERE rule_id = @id;";
            runs.Parameters.AddWithValue("@id", id);
            await runs.ExecuteNonQueryAsync(ct);
        }
        using (var rule = conn.CreateCommand())
        {
            rule.CommandText = "DELETE FROM rules WHERE id = @id;";
            rule.Parameters.AddWithValue("@id", id);
            await rule.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    /// <summary>
    /// rule_runs 的防重读面：所有<b>成功触发</b>（result='ok'）的 (rule_id, item_id) 对集合。
    /// 引擎一轮读一次做减法；error 的行不在里面——失败下轮重试。
    /// </summary>
    public async Task<IReadOnlyCollection<(long RuleId, long ItemId)>> GetSucceededRunKeysAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT rule_id, item_id FROM rule_runs WHERE result = 'ok';";

        var keys = new HashSet<(long, long)>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) keys.Add((reader.GetInt64(0), reader.GetInt64(1)));
        return keys;
    }

    /// <summary>
    /// 批量记触发台账（引擎一轮收尾一次调用；不是逐命中逐连接——几百条命中逐条开连接，
    /// 光台账就把引擎拖成连接池杀手）。空 result 按 error 记——台账行不许说不清结果。
    /// </summary>
    public async Task AddRunsAsync(IReadOnlyList<RuleRunRecord> runs, CancellationToken ct = default)
    {
        if (runs is null || runs.Count == 0) return;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        foreach (var run in runs)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO rule_runs(rule_id, item_id, triggered_at, result, error_message) VALUES(@rule, @item, @at, @result, @err);";
            cmd.Parameters.AddWithValue("@rule", run.RuleId);
            cmd.Parameters.AddWithValue("@item", run.ItemId);
            cmd.Parameters.AddWithValue("@at", now);
            cmd.Parameters.AddWithValue("@result", string.IsNullOrEmpty(run.Result) ? "error" : run.Result);
            cmd.Parameters.AddWithValue("@err", run.ErrorMessage is null ? DBNull.Value : run.ErrorMessage);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }
}
