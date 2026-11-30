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

/// <summary>
/// 规则引擎（⑭·片329）的存储腿：rules 表的读面＋rule_runs 的记账/查重。
/// <para>rules 表自建库（v0 Schema）就在——「有表、有契约、无实现」是它三年的状态，
/// 本刀只补实现，<b>零 schema 改动</b>。规则体（conditions_json/actions_json）在这里
/// 反序列化成 <see cref="Rule"/>；坏 JSON 的规则<b>跳过不抛</b>（口径同体检的坏行：
/// 坏数据不许驱动崩引擎——一条手改坏的规则不该让其余规则跟着哑火）。</para>
/// <para>rule_runs 是防重的台账：<b>同一 (rule, item) 只成功触发一次</b>——
/// 引擎每轮全量评估，靠「result='ok' 的 run 已存在则跳过」拦住重复动作；
/// error 的行下轮重试（动作失败通常是暂态），成功后不再来（用户删掉动作产物＝表过态，
/// 想重来＝删 runs 或改规则——编辑器刀的事）。</para>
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
