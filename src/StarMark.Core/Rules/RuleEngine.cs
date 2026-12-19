#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Core.Widgets;
using StarMark.Data;

namespace StarMark.Core.Rules;

/// <summary>
/// 规则引擎（⑭·片329·P-320 第一刀：引擎半刀）。P-308 十强收官位——「巡检＋提醒＋待办
/// 全齐后的串场核心」：把前九位攒下的数据面（items/extra_json/标签/研究待办）交给用户
/// 自己写的规则使唤。本刀只做引擎：<b>加载→评估→动作→台账</b>；规则编辑器（RuleEditorView）
/// ＝下一刀，本刀规则只能靠手改库（引擎半刀照 P-309/P-313/P-319 先例：内核与管线先钉死）。
/// <para><b>每轮全量评估</b>：候选＝在册可见条目（<see cref="IItemRepository.GetRuleScopeItemsAsync"/>
/// ——hidden/stale 不在作用域），几千条纯内存评估毫秒级；<b>防重靠台账不靠增量</b>——
/// rule_runs 里 (rule, item) 已 ok 的跳过，「同步后跑」与「手动全量跑」因此是同一发
/// <see cref="RunAsync"/>，漏掉的命中下轮自然补上（对账语义，同巡检）。</para>
/// <para><b>动作集首版两枚</b>（用户拍板）：<c>add_tag</c>（<see cref="IItemRepository.ApplyRuleTagsAsync"/>
/// 免墓碑批量・已挂跳过）与 <c>add_todo</c>（<see cref="ResearchQueueService.EnqueueAsync"/>
/// 建研究待办・幂等现成）。<c>move_file</c>/<c>set_note</c>/<c>mark_duplicate</c> 留后续刀
/// （v1 审计已把 move_file 下调「远期设计约束」——动用户真实文件不进首版）。</para>
/// <para><b>一条命中＝一条 run</b>：规则动作集全部成功才记 ok（部分成功整条记 error 下轮重试——
/// add_todo 幂等空转、add_tag 重收集，重试收敛不重复建）；ok 过的不再触发（用户删掉动作产物＝
/// 表过态，想重来＝删 runs 或改规则——编辑器刀的事）。</para>
/// <para><b>重入＝跳过</b>（同巡检/打标器口径）：全量评估幂等且下轮同步/手动都会再触发，
/// 排队白付一段等待。<b>除入口取消外不抛</b>：两个触发点都是 fire-and-forget，
/// 异常在这里收编成日志，绝不许把进程里别的活带走。</para>
/// </summary>
public sealed class RuleEngine
{
    /// <summary>一轮最多评估这么多条候选（<b>唯一出处</b>）。纯内存评估本无 API 顾虑，
    /// 上限防的是单轮规模：超过的下一轮自然续上（台账防重，全量重放不重复触发）。</summary>
    public const int MaxScopeItems = 5000;

    private readonly IItemRepository _repository;
    private readonly RuleRepository _rules;
    private readonly ResearchQueueService _researchQueue;
    /// <summary>重入闸：Wait(0) 抢不到＝上一轮还在跑，本轮跳过（幂等重放语义，见类注）。</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    public RuleEngine(IItemRepository repository, RuleRepository rules, ResearchQueueService researchQueue)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        _researchQueue = researchQueue ?? throw new ArgumentNullException(nameof(researchQueue));
    }

    /// <summary>
    /// 跑一轮全部启用规则（同步后自动与手动全量共用此发）。返回 <c>false</c>＝上一轮没收尾、
    /// 本轮被跳过（不是失败——见类注「重入＝跳过」）。
    /// </summary>
    public async Task<bool> RunAsync(CancellationToken ct)
    {
        if (!await _gate.WaitAsync(0, ct))
        {
            StarLog.Info("rules：上一轮还没收尾，本轮跳过（下一轮同步/手动会再触发）");
            return false;
        }
        try
        {
            await RunCoreAsync(ct);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task RunCoreAsync(CancellationToken ct)
    {
        try
        {
            var rules = await _rules.GetEnabledRulesAsync(ct);
            if (rules.Count == 0) return;                        // 零规则＝安静收工：引擎随库自跑，没规则的库不该有日志噪音

            // 台账减法：ok 过的 (rule, item) 不再触发；error 的不在里面——失败下轮重试。
            var done = (await _rules.GetSucceededRunKeysAsync(ct)).ToHashSet();
            var items = await _repository.GetRuleScopeItemsAsync(MaxScopeItems, ct);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            // 动作收集与台账：add_tag 先收集后批量落（省往返），add_todo 即时建（幂等现成）；
            // 一条命中只有动作集全成才算 ok（见类注「一条命中＝一条 run」）。
            var pendingTags = new Dictionary<long, List<string>>();
            // 等这批标签落库的 ok 命中下标：批量失败时只降级它们（同轮 add_todo 等无关 ok 不连坐）。
            var tagRunIndices = new List<int>();
            var runs = new List<RuleRunRecord>();
            var todosCreated = 0;
            foreach (var rule in rules)
            {
                int matched = 0, okCount = 0;
                foreach (var item in items)
                {
                    if (done.Contains((rule.Id, item.Id))) continue;
                    if (!RuleEvaluator.Matches(rule.Condition, item, now)) continue;
                    matched++;

                    // 这条命中的标签先收在本地：动作集中途失败＝整条 error，半套收集⛔ 并进 pendingTags
                    // （否则失败的规则照样把前面 add_tag 的标签落库，改完数据还留 error 账）。
                    var collectedTags = new List<string>();
                    var error = await ExecuteActionsAsync(rule, item, collectedTags, () => todosCreated++, ct);
                    runs.Add(new RuleRunRecord(rule.Id, item.Id, error is null ? "ok" : "error", error));
                    if (error is null)
                    {
                        okCount++;
                        done.Add((rule.Id, item.Id));
                        if (collectedTags.Count > 0)
                        {
                            tagRunIndices.Add(runs.Count - 1);
                            if (!pendingTags.TryGetValue(item.Id, out var list)) pendingTags[item.Id] = list = new List<string>();
                            foreach (var tag in collectedTags)
                                if (!list.Any(has => string.Equals(has, tag, StringComparison.OrdinalIgnoreCase))) list.Add(tag);
                        }
                    }
                }
                if (matched > 0)
                    StarLog.Info($"rules：规则「{rule.Name}」本轮命中 {matched} 条（成功 {okCount}）");
            }

            // add_tag 批量落库：落失败＝这一轮所有含 add_tag 的 ok 降级 error（标签没打不许记成功账）；
            // 台账照记（error 下轮重试——add_todo 幂等空转、add_tag 重收集，收敛不重复建）。
            if (pendingTags.Count > 0)
            {
                try
                {
                    var applied = await _repository.ApplyRuleTagsAsync(
                        pendingTags.Select(p => new ItemTagAssignment(p.Key, p.Value)).ToList(), ct);
                    StarLog.Info($"rules：规则动作 add_tag 本轮挂上 {applied} 条（已挂跳过＝幂等差集）");
                }
                catch (Exception ex)
                {
                    StarLog.Warn("rules：add_tag 批量落库失败，本轮相关命中记 error 下轮重试：" + ex.Message);
                    // record 不可变——按下标换新实例（with），标签没打不许记成功账；只降级等标签的命中
                    foreach (var index in tagRunIndices)
                        if (runs[index].Result == "ok")
                            runs[index] = runs[index] with { Result = "error", ErrorMessage = "add_tag batch failed: " + ex.Message };
                }
            }

            await _rules.AddRunsAsync(runs, ct);
            if (runs.Count > 0)
                StarLog.Info($"rules：本轮台账 {runs.Count} 行（命中即记・ok 不再触发・error 下轮重试）；研究待办新建 {todosCreated} 条");
        }
        catch (OperationCanceledException) { throw; }            // 入口取消照原样上抛（闸在 finally 里放行）
        catch (Exception ex)
        {
            StarLog.Warn("rules：本轮规则引擎失败（下一轮同步/手动会再触发，不带走其它活）：" + ex.Message);
        }
    }

    /// <summary>
    /// 执行一条规则的动作集。返回 <see langword="null"/>＝全部成功；返回字符串＝第一条失败的错因
    /// （后面的不再执行——半套动作比没做更难对账）。<c>add_tag</c> 只收集进本次调用的
    /// <paramref name="collectedTags"/>（全成才由调用方并进批量表），空转也是成功：标签已挂＝目标状态已达成，
    /// 研究待办已在队（<see cref="ResearchQueueService.EnqueueAsync"/> 幂等回 null）＝同。
    /// </summary>
    private async Task<string?> ExecuteActionsAsync(Rule rule, Item item, List<string> collectedTags,
        Action onTodoCreated, CancellationToken ct)
    {
        foreach (var action in rule.Actions)
        {
            if (action is null || string.IsNullOrEmpty(action.ActionType)) return "action missing type";
            switch (action.ActionType.Trim().ToLowerInvariant())
            {
                case "add_tag":
                {
                    var tag = RuleEvaluator.Normalize(action.Params?.GetValueOrDefault("tag")) as string;
                    if (string.IsNullOrWhiteSpace(tag)) return "add_tag: Params.tag missing";
                    tag = tag.Trim();
                    // 已挂跳过：目标状态已达成＝空转成功（真正的幂等差集在 ApplyRuleTagsAsync 那层还有一道）。
                    if (item.Tags.Any(has => string.Equals(has, tag, StringComparison.OrdinalIgnoreCase))) break;
                    if (!collectedTags.Any(has => string.Equals(has, tag, StringComparison.OrdinalIgnoreCase))) collectedTags.Add(tag);
                    break;
                }
                case "add_todo":
                {
                    // 研究待办的入口只有 star（ResearchQueueService 的裁定原样生效）：非 star 条目上
                    // 这枚动作空转＝成功——「把 bookmark 建成研究待办」不是本引擎的语义，也不是错——
                    // 规则条件自己筛 type，引擎不替规则补条件。
                    if (item.Type != ItemType.GitHubStar) break;
                    var todo = await _researchQueue.EnqueueAsync(item, ct);   // 幂等：已在队回 null＝成功
                    if (todo is not null) onTodoCreated();
                    break;
                }
                default:
                    return "unknown action type: " + action.ActionType;
            }
        }
        return null;
    }
}
