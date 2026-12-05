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
/// ㉜AI 摘要/问答（片385·P-337 第一刀／片386 第二刀／片387 第三刀「摘抄面联动」／
/// 片393 第四刀「总结缓存」／片395 第五刀「问答历史跨会话」）的落地服务：
/// 预算闸 → 通道判定 → 读 README 快照摘录＋摘抄段 → <see cref="SummaryRunner"/>（一句话总结／问答一轮）
/// → 用量入账——两条腿走同一条路（<see cref="RunAsync"/>，三道闸一个主人）。
/// <para><b>问答历史跨会话（片395 第五刀）</b>：成了的问答轮落 ai_chat_turns（一问一答成对；
/// 失败轮不落库——与「只有成了的轮才进上下文」同一口径），开窗全量回放（id 升序＝时间序）
/// 并接回上下文；「清空对话」删行。落/读/清三腿全在本服务
/// （<see cref="SaveTurnAsync"/>／<see cref="LoadTurnsAsync"/>／<see cref="ClearTurnsAsync"/>），
/// 内部吞尽非取消异常——历史是顺风车，⛔ 把问答整个带翻。</para>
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
    /// 一起问——答得准全靠仓库自己写的第一手原文。
    /// <para><b>总结缓存（片393·P-337 ㉜ 第四刀）</b>：先对材料指纹（<see cref="SummaryPrompt.MaterialKey"/>
    /// ——System＋User 提示全文的 SHA-256）——指纹对得上＝材料没变，缓存里那句就是此刻的总结，
    /// 直接端（零 token 零预算：没发模型就没有「这一发烧多少」可言）；对不上＝照走生成路，
    /// 生成成功那一刻缓存已被写入（下一次开窗就命中）。<paramref name="bypassCache"/>＝「重新总结」
    /// 钮那条路：跳过命中判定照发模型，成了照写缓存（新句覆盖旧句）。</para>
    /// </summary>
    /// <param name="id">条目 id（快照按它落档、缓存按它成行）。</param>
    /// <param name="title">标题（主证据）。</param>
    /// <param name="uri">条目地址（repo 地址让「哪个项目」说得出处）。</param>
    /// <param name="description">描述（抓来的 README 首段，可为空）。</param>
    /// <param name="bypassCache">跳过缓存命中判定照发模型（对话面「重新总结」钮）。</param>
    public async Task<SummaryServing> SummarizeAsync(long id, string title, string? uri, string? description,
        CancellationToken ct = default, bool bypassCache = false)
    {
        var input = await BuildInputAsync(id, title, uri, description, ct);

        // 命中路在生成路之前（片393）：指纹对上直接端旧句——预算闸/通道判定/用量入账全在后面
        // 那条生成路上，命中一概不碰（重复开窗 0 token，直到材料变）。
        if (!bypassCache && await TryServeCachedAsync(input, ct) is { } cached)
            return cached;

        var outcome = await RunAsync(input, ct,
            (i, settings) => SummaryRunner.SummarizeAsync(i,
                request => _gateway.CompleteAsync(settings, request, ct),
                ct,
                // 与批量整理同一个档位（SettingsStore.Ai 那一格用户自己可调）：本地大模型冷启动慢的机器上，
                // 「等不到」不该只能等程序改默认值。
                timeoutSeconds: _store.LoadAiBatchTimeout().Seconds));
        if (outcome.Ok)
            await WriteCacheAsync(input, outcome.Text!, ct);
        return new SummaryServing(outcome, FromCache: false);
    }

    /// <summary>
    /// 问答一轮（片386·P-337 第二刀「README 问答」）：预算闸/通道判定/用量入账与总结同一条路
    /// （<see cref="RunAsync"/> 一处），提示词与韧性由 <see cref="SummaryRunner.AskAsync"/> 出。
    /// 同一颗 feature 进同一本账——问答与总结烧的是同一份月度额度。
    /// <para>问答不进缓存（片393 口径）：缓存是「这句材料配这句话」的账，问答每轮是新生成物，
    /// 缓存它＝把「问过什么」也当成了材料的一部分，账就对不上了。</para>
    /// </summary>
    /// <param name="summary">开场的一句话总结（没有＝null：提示词里那一行不发）。</param>
    /// <param name="turns">已成的往轮（<see cref="StarMark.Core.Ai.ChatTurn"/>——失败轮由调用方挡在门外）。</param>
    /// <param name="question">用户这一轮的问题（空白由调用方守住）。</param>
    public async Task<SummaryOutcome> AskAsync(long id, string title, string? uri, string? description,
        string? summary, IReadOnlyList<Core.Ai.ChatTurn> turns, string question, CancellationToken ct = default)
    {
        var input = await BuildInputAsync(id, title, uri, description, ct);
        return await RunAsync(input, ct,
            (i, settings) => SummaryRunner.AskAsync(i, summary, turns, question,
                request => _gateway.CompleteAsync(settings, request, ct),
                ct,
                timeoutSeconds: _store.LoadAiBatchTimeout().Seconds));
    }

    /// <summary>把材料收拢成 <see cref="SummaryInput"/>（片393 抽出）：总结与问答两条腿的同一份
    /// 事实面（字段＋README 摘录＋摘抄段＋界面语言）只拼一遍——各拼一遍就是「摘抄帽只有一处跟着动」
    /// 的起点。缓存指纹也按它算（指纹＝材料身份，材料收拢只此一份）。</summary>
    private async Task<SummaryInput> BuildInputAsync(long id, string title, string? uri, string? description,
        CancellationToken ct)
        => new SummaryInput(
            id, title,
            string.IsNullOrWhiteSpace(uri) ? null : uri.Trim(),
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            ReadReadmeExcerpt(id),
            // 摘抄面联动（㉗/㉜ 合流点）：条目挂着的摘抄段进材料——README 是仓库的自述，
            // 摘抄是用户为什么存这颗的第一手证据。读不动＝null（按没有摘抄处理）。
            await ReadExcerptsAsync(id, ct),
            // 答复语言跟界面走（谱丑㉜「这项目干嘛的」是念给人读的一句话，不是 P-210 那族数据词）
            Locale.Current);

    /// <summary>总结与问答共用的那条路：<b>预算闸 → 通道判定 → 喂模型 → 用量入账</b>。
    /// 三道闸收在这一个主人手里（片386）：问答那条腿要是各抄一份，「同一道闸两种说法」当场还魂。</summary>
    private async Task<SummaryOutcome> RunAsync(SummaryInput input,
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

        var outcome = await run(input, settings);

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
    /// 缓存命中那条路（片393·P-337 ㉜ 第四刀「总结缓存」）：读行、对材料指纹。指纹对不上＝
    /// 按没缓存处理（材料/语言/提示模板任一变了，旧句就旧了——重生成是唯一诚实答案）。
    /// 读不动＝null（与 README 快照同款顺风车，⛔ 把摘要整个带翻）。
    /// </summary>
    private async Task<SummaryServing?> TryServeCachedAsync(SummaryInput input, CancellationToken ct)
    {
        if (_items is null)
            return null;
        try
        {
            var row = await _items.GetItemSummaryCacheAsync(input.Id, ct);
            if (row is null || string.IsNullOrWhiteSpace(row.Summary)
                || row.MaterialKey != SummaryPrompt.MaterialKey(input))
                return null;
            return new SummaryServing(new SummaryOutcome(true, row.Summary, null), FromCache: true);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI 摘要] 条 {input.Id} 的总结缓存读不动（按没有缓存处理）：{ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 写缓存（片393·P-337 ㉜ 第四刀）：生成成功那一刻落行（材料指纹与那句话永远成对）。
    /// 写不动只记一句——与读侧同款顺风车：缓存是省 token 的顺风车，⛔ 让它把刚算出来的总结带翻。
    /// </summary>
    private async Task WriteCacheAsync(SummaryInput input, string summary, CancellationToken ct)
    {
        if (_items is null)
            return;
        try
        {
            await _items.PutItemSummaryCacheAsync(input.Id, summary, SummaryPrompt.MaterialKey(input),
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI 摘要] 条 {input.Id} 的总结缓存写不动（按没有缓存处理）：{ex.Message}");
        }
    }

    /// <summary>
    /// 读一颗条目的问答历史（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：成了的轮全量
    /// id 升序（时间序——对话从上往下读）。没问过＝空表（诚实空）。读不动＝空表并记一句
    /// （按没有历史处理——历史是顺风车，⛔ 把问答整个带翻）。
    /// </summary>
    public async Task<IReadOnlyList<AiChatTurn>> LoadTurnsAsync(long itemId, CancellationToken ct = default)
    {
        if (_items is null)
            return Array.Empty<AiChatTurn>();
        try
        {
            return await _items.GetItemChatTurnsAsync(itemId, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI 问答] 条 {itemId} 的问答历史读不动（按没有历史处理）：{ex.Message}");
            return Array.Empty<AiChatTurn>();
        }
    }

    /// <summary>
    /// 落一轮成了的问答（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：一问一答成对入库
    /// （失败轮不落库——与「只有成了的轮才进上下文」同一口径）。返回新行自增 id；
    /// 写不动＝0 并记一句（这轮只活在本会话里——历史是顺风车，⛔ 把刚答成的一轮带翻）。
    /// </summary>
    public async Task<long> SaveTurnAsync(long itemId, string question, string answer, CancellationToken ct = default)
    {
        if (_items is null)
            return 0;
        try
        {
            return await _items.AddItemChatTurnAsync(itemId, question, answer,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI 问答] 条 {itemId} 的问答历史写不动（这轮只活在本会话里）：{ex.Message}");
            return 0;
        }
    }

    /// <summary>
    /// 清空一颗条目的问答历史（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：「清空对话」钮
    /// 的服务腿——记录不能只进不出。返回删除行数；清不动＝0 并记一句（行还在库里，下次
    /// 开窗照回放——总比「按钮看着生效了、行却一个没少」诚实）。
    /// </summary>
    public async Task<int> ClearTurnsAsync(long itemId, CancellationToken ct = default)
    {
        if (_items is null)
            return 0;
        try
        {
            return await _items.ClearItemChatTurnsAsync(itemId, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI 问答] 条 {itemId} 的问答历史清不动（行还在库里，下次开窗照回放）：{ex.Message}");
            return 0;
        }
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
