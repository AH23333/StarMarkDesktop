#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.Ai;
using StarMark.Abstractions.I18n;
using StarMark.Core.Ai;
using StarMark.UI.Helpers;

namespace StarMark.UI.Services;

/// <summary>
/// ㉜AI 摘要/问答（片385·P-337 第一刀／片386 第二刀／片387 第三刀「摘抄面联动」）的落地服务：
/// 预算闸 → 通道判定 → 读 README 快照摘录＋摘抄段 → <see cref="SummaryRunner"/>（一句话总结／问答一轮）
/// → 用量入账——两条腿走同一条路（<see cref="RunAsync"/>，三道闸一个主人）。
/// <para><b>摘抄面联动（㉗/㉜ 合流点）</b>：条目挂着的摘抄段（item_excerpts——用户研究这颗时
/// 自己抄下来的那句）经 <see cref="IItemRepository.GetItemExcerptsAsync"/> 读出来进材料——
/// README 是仓库的自述，摘抄是<b>用户为什么存这颗</b>的第一手证据。读不动＝按没有处理
/// （与 README 快照同款顺风车，⛔ 把摘要整个带翻）。</para>
/// <para><b>预算闸复用 <see cref="AiClassifyService.BudgetVerdictAsync"/></b>（§20.2 唯一入口：
/// 判额与拉闸只许发生在一处，摘要与整理共用同一本预算，不另开第二道闸）；拦截那句话也出自
/// 同一份（<see cref="AiClassifyService.BudgetBlockMessage"/>——两处各写一遍就是
/// 「同一道闸两种说法」的起点）。</para>
/// <para><b>用主模型，不走 <see cref="AiSettings.ForClassify"/></b>（§19 O6 的另一半：降级判据是
/// 给「封闭集分配」的分类开的口子；摘要是生成类任务，主模型多好摘要就多好——为了分类把主模型
/// 换小，摘要跟着变蠢，正是 O6 要防的互相绑架）。</para>
/// <para>用量记 <c>feature="summary"</c>（§20.1 同一本账：面板/预算/仪表盘三面读同一份，
/// 摘要与整理分开看得可见）；「能不能用」只问 <see cref="AiSettings.Problem"/>
/// （含 Ollama 免 Key——唯一入口，⛔ 在菜单里散写第二份判据）。</para>
/// </summary>
public sealed class AiSummaryService
{
    /// <summary>用量入账的功能名（§20.1）：与 classify/instant 并列，面板「按功能」那一格看得见。</summary>
    public const string UsageFeature = "summary";

    private readonly AiClassifyService _classify;
    private readonly SettingsStore _store;
    private readonly StarMark.Integrations.Ai.AiGateway _gateway;
    private readonly IAiUsageRepository? _usage;
    private readonly IItemRepository? _items;

    public AiSummaryService(AiClassifyService classify, SettingsStore store,
        StarMark.Integrations.Ai.AiGateway gateway, IAiUsageRepository? usage = null,
        IItemRepository? items = null)
    {
        _classify = classify;
        _store = store;
        _gateway = gateway;
        _usage = usage;
        _items = items;
    }

    /// <summary>
    /// 总结一颗条目：一句话「这项目/条目是干嘛的」。README 离线快照（片381·P-335）存在就摘一段
    /// 一起问——答得准全靠仓库自己写的第一手原文。不写库：摘要是即时生成物，重生成即新句
    /// （要缓存是将来另一颗刀）。
    /// </summary>
    /// <param name="id">条目 id（快照按它落档）。</param>
    /// <param name="title">标题（主证据）。</param>
    /// <param name="uri">条目地址（repo 地址让「哪个项目」说得出处）。</param>
    /// <param name="description">描述（抓来的 README 首段，可为空）。</param>
    public async Task<SummaryOutcome> SummarizeAsync(long id, string title, string? uri, string? description,
        CancellationToken ct = default)
        => await RunAsync(id, title, uri, description, ct,
            (input, settings) => SummaryRunner.SummarizeAsync(input,
                request => _gateway.CompleteAsync(settings, request, ct),
                ct,
                // 与批量整理同一个档位（SettingsStore.Ai 那一格用户自己可调）：本地大模型冷启动慢的机器上，
                // 「等不到」不该只能等程序改默认值。
                timeoutSeconds: _store.LoadAiBatchTimeout().Seconds));

    /// <summary>
    /// 问答一轮（片386·P-337 第二刀「README 问答」）：预算闸/通道判定/用量入账与总结同一条路
    /// （<see cref="RunAsync"/> 一处），提示词与韧性由 <see cref="SummaryRunner.AskAsync"/> 出。
    /// 同一颗 feature 进同一本账——问答与总结烧的是同一份月度额度。
    /// </summary>
    /// <param name="summary">开场的一句话总结（没有＝null：提示词里那一行不发）。</param>
    /// <param name="turns">已成的往轮（<see cref="StarMark.Core.Ai.ChatTurn"/>——失败轮由调用方挡在门外）。</param>
    /// <param name="question">用户这一轮的问题（空白由调用方守住）。</param>
    public async Task<SummaryOutcome> AskAsync(long id, string title, string? uri, string? description,
        string? summary, IReadOnlyList<Core.Ai.ChatTurn> turns, string question, CancellationToken ct = default)
        => await RunAsync(id, title, uri, description, ct,
            (input, settings) => SummaryRunner.AskAsync(input, summary, turns, question,
                request => _gateway.CompleteAsync(settings, request, ct),
                ct,
                timeoutSeconds: _store.LoadAiBatchTimeout().Seconds));

    /// <summary>总结与问答共用的那条路：<b>预算闸 → 通道判定 → 喂模型 → 用量入账</b>。
    /// 三道闸收在这一个主人手里（片386）：问答那条腿要是各抄一份，「同一道闸两种说法」当场还魂。</summary>
    private async Task<SummaryOutcome> RunAsync(long id, string title, string? uri, string? description,
        CancellationToken ct, Func<SummaryInput, AiSettings, Task<SummaryOutcome>> run)
    {
        // 预算闸（§20.2）：熔断亮着就不发一个包——摘要与整理烧的是同一份月度额度。
        var budget = await _classify.BudgetVerdictAsync(ct);
        if (!budget.AllowsCall)
            return new SummaryOutcome(false, null, AiClassifyService.BudgetBlockMessage(budget));

        // 通道判定唯一入口：没配好把那句「为什么不能用」嵌进回执（嵌的是还没取词的那句 ⇒ 换语言跟得上）。
        var settings = _store.LoadAiSettings();
        if (settings.Problem() is { } bad)
            return new SummaryOutcome(false, null, LocMessage.Of("ai.summary.blocked", bad),
                Failure: AiFailureKind.NotConfigured);

        var outcome = await run(new SummaryInput(
            id, title,
            string.IsNullOrWhiteSpace(uri) ? null : uri.Trim(),
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            ReadReadmeExcerpt(id),
            // 摘抄面联动（㉗/㉜ 合流点）：条目挂着的摘抄段进材料——README 是仓库的自述，
            // 摘抄是用户为什么存这颗的第一手证据。读不动＝null（按没有摘抄处理）。
            await ReadExcerptsAsync(id, ct),
            // 答复语言跟界面走（谱丑㉜「这项目干嘛的」是念给人读的一句话，不是 P-210 那族数据词）
            Locale.Current), settings);

        // §20.1 计量：与批量整理同一口径——只记"服务真的答过"的（Usage null＝没成行不猜消耗）；
        // 记账不跟取消走（这一发 token 已经花掉，账随 ct 取消就是"花了钱没留账"）。
        if (outcome.Usage is { } used && _usage is { } ledger)
            await ledger.LogAsync(new AiUsageEntry(
                DateTimeOffset.UtcNow, UsageFeature,
                settings.Provider.ToString().ToLowerInvariant(),
                string.IsNullOrWhiteSpace(settings.Model) ? null : settings.Model.Trim(), used),
                CancellationToken.None);
        return outcome;
    }

    /// <summary>
    /// 读 README 离线快照的摘录（P-335 兑现点）：档在就摘 <see cref="SummaryPrompt.MaxReadmeChars"/>
    /// 一段喂给模型；档不在＝null（没有快照那条路照走——标题/描述/Uri 也够答个大概）。
    /// 读不动（被占/编码怪）＝null 并记一句：快照是顺风车，⛔ 让它把摘要整个带翻。
    /// </summary>
    internal static string? ReadReadmeExcerpt(long id)
    {
        try
        {
            var path = ReadmeArchive.PathFor(id);
            return File.Exists(path) ? SummaryPrompt.TrimReadme(File.ReadAllText(path)) : null;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI 摘要] 条 {id} 的 README 快照读不动（按没有快照处理）：{ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 读这颗条目挂着的摘抄段（片387·P-337 第三刀「摘抄面联动」＝㉗/㉜ 合流点）：
    /// <see cref="IItemRepository.GetItemExcerptsAsync"/> 新挂的在前，提示词侧
    /// （<see cref="SummaryPrompt.MaxExcerpts"/>）只取最近几段。没挂＝null、读不动＝null 并记一句——
    /// 与 README 快照同款顺风车：摘抄带不进来就按没有摘抄答，⛔ 让它把摘要整个带翻。
    /// </summary>
    private async Task<IReadOnlyList<string>?> ReadExcerptsAsync(long id, CancellationToken ct)
    {
        if (_items is null)
            return null;
        try
        {
            var rows = await _items.GetItemExcerptsAsync(id, ct);
            if (rows.Count == 0)
                return null;
            var contents = new List<string>(rows.Count);
            foreach (var row in rows)
                contents.Add(row.Content);
            return contents;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI 摘要] 条 {id} 的摘抄读不动（按没有摘抄处理）：{ex.Message}");
            return null;
        }
    }
}
