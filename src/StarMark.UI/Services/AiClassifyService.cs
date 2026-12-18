#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.Ai;
using StarMark.Abstractions.I18n;
using StarMark.Core.Ai;
using StarMark.UI.Helpers;

namespace StarMark.UI.Services;

/// <summary>一轮整理的结果汇总（界面上那一行就靠它）。</summary>
/// <param name="Plan">整理出来、还没应用的方案（<b>已经过"不成类标签"这一刀</b>）。</param>
/// <param name="MissingItems">模型答了但漏掉的条目数——<b>"整理完了"这句话要把缺的报出来</b>。</param>
/// <param name="DroppedTags">被砍掉的"整个方案里只挂了一条条目"的标签数。<b>砍了多少必须报</b>：
/// 建议条数变少了，用户有权知道是程序替他砍的，而不是模型少答了。</param>
/// <param name="DroppedItems">因为这些标签被砍而一个标签都不剩、于是整条不提的条目数。</param>
/// <param name="FirstError">这一轮<b>为什么没跑成</b>。两种脸：跑起来之后＝第一个坏批的原因（<b>只报第一个</b>：
/// 六个批各自超时，用户要处理的是同一件事），一发都没出去时＝那道闸自己的话（预算／通道／没候选）。
/// 两种都要上屏，出口只有一处＝<c>SettingsPage.Ai.cs</c> 的 <c>Describe</c>（✅WI-63·P-195）。</param>
/// <param name="FirstFailure"><see cref="FirstError"/> 败在哪一型上（片259·用户点名）：与那句话出自同一批，
/// 闸自己拦下（预算／通道／没候选）＝<see cref="AiFailureKind.Unknown"/>——那是"没发出去"而不是"发了没成"，
/// 配不上"通道撞了哪堵墙"的分型。界面靠它决定致命型失败要不要上卡顶状态横幅。</param>
/// <param name="TruncatedBatches">答复被输出帽切过但仍算 Ok 的批数（P-298 丙）：整理出来的提案照留，
/// 但"没答完"要上状态行——坏批与半答批是两句话（见 <c>ClassifyRunReport.TruncatedBatches</c>）。</param>
public sealed record OrganiseOutcome(
    ClassifyPlan Plan,
    int AskedItems,
    int Batches,
    int FailedBatches,
    int StoppedBatches,
    int MissingItems,
    int UnknownOrdinals,
    int DroppedTags,
    int DroppedItems,
    LocMessage? FirstError,
    AiFailureKind FirstFailure = AiFailureKind.Unknown,
    int TruncatedBatches = 0)
{
    public bool NothingOrganised => Plan.IsEmpty && FailedBatches > 0;
}

/// <summary>
/// AI 批量整理标签的落地服务：选候选 → 交给 <see cref="ClassifyRunner"/> → 方案落盘 → 按组应用。
/// <para>
/// <b>剪贴板条目不参与整理</b>：它有自己的历史生命周期（会轮转、会被一键清空），
/// 给它打上的标签既进不了日常检索，又会跟着清空一起消失——那是纯写入没有回报。
/// </para>
/// </summary>
public sealed class AiClassifyService
{
    /// <summary>一次最多问多少条。本地小模型 500 条要十几批、耗时以分钟计，再多就该分批做而不是硬扛。</summary>
    public const int MaxCandidates = 500;
    public const int DefaultCandidates = 100;

    // 类型范围下沉 Core（ClassifyRules.InScope）——测试覆盖得到、批量与即时两处永远读同一份。
    private static readonly ItemType[] InScope = ClassifyRules.InScope;

    /// <summary>star 自动 AI 分类腿的候选范围（片356·P-311 第四刀）：只挑 GitHubStar——
    /// SQL 下推，库里其他类型的零标签条目不占这发后台腿的候选额度。</summary>
    private static readonly ItemType[] StarsOnly = { ItemType.GitHubStar };

    private readonly IItemRepository _repo;
    private readonly SettingsStore _store;
    private readonly StarMark.Integrations.Ai.AiGateway _gateway;
    private readonly IAiUsageRepository? _usage;

    /// <summary>整理重入闸（片356）：0＝没人跑，1＝有一轮在跑。<see cref="OrganiseAsync"/> 入口
    /// <c>Interlocked</c> 占位，任何出路上放回——「待应用方案」存档是整档写的，两轮并发＝后写的
    /// 把先写的整档盖掉，用户花掉的 token 悄悄消失。</summary>
    private int _organising;

    public AiClassifyService(IItemRepository repo, SettingsStore store, StarMark.Integrations.Ai.AiGateway gateway,
        IAiUsageRepository? usage = null)
    {
        _repo = repo;
        _store = store;
        _gateway = gateway;
        _usage = usage;
    }

    /// <summary>
    /// 候选：库里<b>还没有任何标签</b>的条目，按最近优先取前 limit 条。
    /// <para>筛选整个交给 <see cref="IItemRepository.GetUntaggedAsync"/> 在 SQL 里做。
    /// 先前这里写法是"取最近 2000 条再在内存里挑没标签的"，那有一个窗口：
    /// 库里最近两千条都打了标签时，早期真正待整理的一条都进不来，
    /// 而界面会老老实实报告"没有待整理的条目"——<b>少报比报错难发现得多</b>。</para>
    /// </summary>
    public async Task<IReadOnlyList<ClassifyItem>> LoadCandidatesAsync(int limit, CancellationToken ct,
        ItemType[]? scope = null)
    {
        var wanted = Math.Clamp(limit, 1, MaxCandidates);
        var rows = await _repo.GetUntaggedAsync(scope ?? InScope, wanted, ct);
        return rows
            .Select(item => new ClassifyItem(item.Id, item.Title,
                string.IsNullOrWhiteSpace(item.Subtitle) ? null : item.Subtitle,
                string.IsNullOrWhiteSpace(item.Description) ? null : item.Description,
                NameOf(item), item.Tags ?? new List<string>()))
            .ToList();
    }

    private static string NameOf(Item item) => item.Type switch
    {
        ItemType.File => "本地文件",
        ItemType.Bookmark => "书签",
        ItemType.GitHubStar => "GitHub",
        ItemType.Todo => "待办",
        ItemType.Note => "随记",
        _ => item.Source,
    };

    /// <summary>参考类别：库里用得最多的那些标签。<b>锚定它是为了避免同一件事出现三个近义词</b>——
    /// 而那正是用户要整理的起因。</summary>
    public async Task<IReadOnlyList<string>> ReferenceTagsAsync(CancellationToken ct)
    {
        var tags = await _repo.GetAllTagsAsync(ct);
        return tags.Where(row => !string.IsNullOrWhiteSpace(row.Name))
            .OrderByDescending(row => row.Count)
            .Select(row => row.Name)
            .Take(ClassifyPrompt.MaxReferenceTags)
            .ToList();
    }

    /// <summary>
    /// 预算裁决（§20.2 闸门唯一入口）。<b>窗口以账本最大 at 为"现在"往回推 30 天</b>（§20.5 防改墙钟），
    /// 判出的越线就地落熔断位——"谁发现超了谁负责拉闸"只在这一处发生，界面只读结论。
    /// 无账本（老库第一次跑、或写入一直没发生）＝没有消耗可谈，放行。
    /// </summary>
    public async Task<AiBudgetVerdict> BudgetVerdictAsync(CancellationToken ct)
    {
        var budget = _store.LoadAiBudget();
        if (_usage is null) return budget.Judge(0);
        var max = await _usage.MaxRecordedAtAsync(ct);
        var totals = max is null ? new AiUsageTotals(0, 0, 0, 0)
                                 : await _usage.TotalsSinceAsync(AiBudget.MonthlyFrom(max.Value), ct);
        var verdict = budget.Judge(totals.TotalTokens);
        if (verdict.State == AiBudgetState.Tripping)
            _store.SaveAiBudget(budget with { PausedByBudget = true });   // 拉闸必须持久（跨会话）
        return verdict;
    }

    /// <summary>
    /// 预算闸拦下时给用户的那句话（§20.2）。Tripping＝刚越线（要能解释「为什么突然不行了」），
    /// Blocked＝熔断位亮着（等用户手动恢复）。批量整理与 AI 摘要（片385·P-337）共用同一道闸，
    /// 这句话也只许有这一份——两处各写一遍就是「同一道闸两种说法」的起点（WI-61b2 那颗分岔的形状）。
    /// </summary>
    public static LocMessage BudgetBlockMessage(AiBudgetVerdict verdict)
        => verdict.State == AiBudgetState.Tripping
            ? LocMessage.Of("settings.ai.service.budgetTripped", NumberText.Grouped(verdict.Used))
            : LocMessage.Of("settings.ai.service.budgetBlocked", LocMessage.Of("settings.ai.unpause"));

    /// <summary>面板的一次完整读（窗口合计 + 功能/模型分布）。null＝账本没接线（老调用方没注入仓储）。</summary>
    public async Task<AiUsageSnapshot?> UsageSnapshotAsync(CancellationToken ct = default)
    {
        if (_usage is null) return null;
        var max = await _usage.MaxRecordedAtAsync(ct);
        if (max is null)
            return new AiUsageSnapshot(null, new AiUsageTotals(0, 0, 0, 0), Array.Empty<AiUsageSlice>(), Array.Empty<AiUsageSlice>());
        var from = AiBudget.MonthlyFrom(max.Value);
        return new AiUsageSnapshot(max,
            await _usage.TotalsSinceAsync(from, ct),
            await _usage.ByFeatureSinceAsync(from, ct),
            await _usage.ByModelSinceAsync(from, ct));
    }

    /// <summary>跑一轮整理。<b>不写库</b>：整理出来的东西要用户在预览里点头才算数。
    /// <para>每批边界把"目前为止的方案"落一次盘——用户中途关窗口、进程被杀，
    /// 已经整理出来的部分都还在，回来还能看见「继续应用上次的整理结果」。</para>
    /// <para><b>入口先过预算闸</b>（§20.2）：熔断亮着就不发一个包，原因原样带在 FirstError 里。</para>
    /// <para>片356·P-311 第四刀：①<b>同一时刻只许一轮在跑</b>（重入闸）——手动整理与 star 自动
    /// AI 分类腿并发时会各自拿旧种子写「待应用方案」存档，后写的把先写的整档盖掉＝用户花掉的
    /// token 悄悄消失；撞上时后来者拿「还没结束」那句原路返回，下轮再收。②可选
    /// <paramref name="scope"/>（只在给定类型里挑候选，SQL 下推）与
    /// <paramref name="skipItemsWithPendingProposals"/>（已进「待应用方案」的条目不再问——
    /// 那批 token 已经花过，方案还躺在预览里，再问一遍就是同一份建议烧两遍钱）。</para>
    /// </summary>
    public async Task<OrganiseOutcome> OrganiseAsync(
        int limit, Action<LocMessage> onStatus, Action<int, int> onProgress, CancellationToken ct,
        ItemType[]? scope = null, bool skipItemsWithPendingProposals = false)
    {
        // 重入闸：占住才许跑。手动入口的连点由页面自己的忙碌位拦着，这道闸拦的是「后台腿 × 手动」
        // 与「后台腿 × 后台腿」——存档是整档写的，两轮并发＝后写的盖掉先写的。
        if (Interlocked.CompareExchange(ref _organising, 1, 0) != 0)
            return new OrganiseOutcome(ClassifyPlan.Empty, 0, 0, 0, 0, 0, 0, 0, 0,
                LocMessage.Of("settings.ai.service.organiseBusy"));
        try
        {
            return await OrganiseCoreAsync(limit, onStatus, onProgress, ct, scope, skipItemsWithPendingProposals);
        }
        finally
        {
            Volatile.Write(ref _organising, 0);   // 任何一条出路上都要放开（含异常）——闸锁死比没闸更糟
        }
    }

    private async Task<OrganiseOutcome> OrganiseCoreAsync(
        int limit, Action<LocMessage> onStatus, Action<int, int> onProgress, CancellationToken ct,
        ItemType[]? scope, bool skipItemsWithPendingProposals)
    {
        var budget = await BudgetVerdictAsync(ct);
        if (!budget.AllowsCall)
            return new OrganiseOutcome(ClassifyPlan.Empty, 0, 0, 0, 0, 0, 0, 0, 0, BudgetBlockMessage(budget));

        var settings = _store.LoadAiSettings();
        if (settings.Problem() is { } bad)
            // 那句"为什么不能用"由 Abstractions 交键（✅片7），槽里嵌的就是还没取词的那一句 ⇒ 换语言重贴跟得上
            return new OrganiseOutcome(ClassifyPlan.Empty, 0, 0, 0, 0, 0, 0, 0, 0,
                LocMessage.Of("settings.ai.service.channelBlocked", bad));

        onStatus(LocMessage.Of("settings.ai.service.loadingCandidates"));
        var candidates = await LoadCandidatesAsync(limit, ct, scope);
        // 已进「待应用方案」的条目不重烧（片356）：方案还在预览里等用户点头，
        // 再问一遍＝同一份建议花两遍钱——auto 腿开着时每一轮同步都会路过这里，没有这道收口
        // 上一轮没应用的方案会被原样再买一次单。
        if (skipItemsWithPendingProposals && candidates.Count > 0)
        {
            var askedAlready = LoadPending().Proposals.Select(proposal => proposal.Id).ToHashSet();
            candidates = candidates.Where(item => !askedAlready.Contains(item.Id)).ToList();
        }
        if (candidates.Count == 0)
            return new OrganiseOutcome(ClassifyPlan.Empty, 0, 0, 0, 0, 0, 0, 0, 0,
                LocMessage.Of("settings.ai.service.nothingToOrganise"));

        // O2 规则预分类：命中的折算成提案、不进 AI 批次，但照常进预览确认（规则错了用户还是那一刀）。
        // 自定义 JSON 坏了整份按"只有内置"生效，并随状态行出声——"加了规则没生效"必须当场可见，不能静默。
        var (forAiRaw, ruled) = ClassifyRules.Split(candidates,
            ClassifyRules.Merged(_store.LoadAiClassifyRulesJson()));
        var customRulesJson = _store.LoadAiClassifyRulesJson();
        var customRulesBroken = customRulesJson is not null && ClassifyRules.Parse(customRulesJson).Count == 0
            && !customRulesJson.Trim().StartsWith("[]", StringComparison.Ordinal);

        // P-296 行级去重：发给模型的行（ItemLine）完全相同的条目只问一遍，标签扇出给全体同款——
        // 模型看得见的载荷一字不差，扇出是恒等式而不是近似；批数、token 与状态行读数都跟着去重后的行数走。
        var dedup = ClassifyPrompt.DistinctByLine(forAiRaw);
        var forAi = dedup.Representatives;

        var catalog = await ReferenceTagsAsync(ct);
        var total = ClassifyPrompt.Batches(forAi).Count;
        // "有没有那半句警告"是数据，"这一句怎么排"是语言 ⇒ 两句各留一颗可空槽（⛔ `status +=` 拼）。
        // 警告那颗键⛔ 在两条臂里各点一次：两处各写一遍就是第二个出处（✅WI-61b2 那颗分岔同一形状）。
        var warning = customRulesBroken ? LocMessage.Of("settings.ai.service.customRulesIgnored") : null;
        // 去重那半句同样可空：零重复时一个字都不多念（判据 ③ 零差）。
        var dedupedNote = forAiRaw.Count > forAi.Count
            ? LocMessage.Of("settings.ai.service.deduped", forAiRaw.Count - forAi.Count)
            : null;
        var status = ruled.Count > 0
            ? LocMessage.Of("settings.ai.service.planRuled", candidates.Count, ruled.Count, forAi.Count, total, warning, dedupedNote)
            : LocMessage.Of("settings.ai.service.planPlain", candidates.Count, total, warning, dedupedNote);
        onStatus(status);

        // 从"上次整理好但还没应用"的方案接着写：<b>不种子就会让这一轮把旧结果整档覆盖掉</b>——
        // 用户上一次花掉的那次整理会在毫无提示的情况下消失（存档是整档写的，没有"追加"这回事）。
        // 同一条目若这轮又问了一遍，Merge 以新的一份为准，不会把两次的标签并起来。
        var proposals = LoadPending().Proposals.ToList();
        Merge(proposals, ruled);                                  // 规则的份先垫上：即使后面一批 AI 都没问成，它也已经在方案里
        var report = await ClassifyRunner.RunAsync(
            forAi, catalog,
            // O6 模型分级：分类这一路用 EffectiveClassifyModel（没单配就沿用主模型）——
            // 降级的判定住在 AiSettings.ForClassify()，这里只负责"这一发确实是分类"。
            request => _gateway.CompleteAsync(settings.ForClassify(), request, ct),
            async done =>
            {
                // §20.1 计量：只记"服务真的答过"的批（失败批的 Usage 多为 null，不猜消耗）。
                // P-298 丁的改口：空正文被帽切断的批（Truncated 失败）带<b>真 usage</b>——那批 token
                // 服务已经计费，账随 Fail 一起带出，这一格照 `Usage is {}` 原样入账，不另开一条路。
                // P-300 升帽重试救回的批带<b>两发的总账</b>（撞墙那一发的真 usage 已被并进 Usage）——一行账不缺段。
                // 在检查点同一批边界落账——进度、方案、用量三件事共享同一个"批"的时间戳，
                // 用户停掉时看到的三张表永远互相能对得上。写侧吞异常（账本不拦功能，见 AiUsageRepository）。
                if (done.Usage is { } used && _usage is { } ledger)
                    await ledger.LogAsync(new AiUsageEntry(
                        DateTimeOffset.UtcNow, "classify",
                        settings.Provider.ToString().ToLowerInvariant(),
                        string.IsNullOrWhiteSpace(settings.EffectiveClassifyModel) ? null : settings.EffectiveClassifyModel.Trim(), used),
                        CancellationToken.None);   // <b>记账不跟叫停走</b>：这一批 token 已经花掉，
                                                   // 若账随 ct 取消，停在检查点上的那一批会"花了钱没留账"，
                                                   // 还会连累后面的方案落盘——账本必须比取消更硬。
                Merge(proposals, ClassifyPrompt.FanOut(done.Proposals, dedup.Groups));   // P-296：检查点存的方案已含同款全体——中途被杀回来孪生条目也不丢标签
                SavePending(new ClassifyPlan(proposals.ToList(), DateTimeOffset.UtcNow));
                onProgress(done.Index + 1, total);
            },
            ct,
            // 单批超时这一格从存档读（判据住在 ClassifyRunner，界面不写第二份）：
            // 本地大模型冷启动慢的机器上，"等不到"是能被用户自己调的，不该只能等程序改默认值。
            timeoutSeconds: _store.LoadAiBatchTimeout().Seconds);

        Merge(proposals, ClassifyPrompt.FanOut(report.Proposals, dedup.Groups));   // P-296：编排层给的汇总为准（含回调没覆盖到的情况）；扇出后才算全体拿到标签
        // 最后再砍一刀：整个方案里只挂上一条条目的标签不叫分类（用户要的正是"别再一条一个词"）。
        // 计数按<b>整个方案</b>而不是按批：同一个词在两批里各出现一次，合起来是两条，它够格留下。
        var pruned = new ClassifyPlan(proposals, DateTimeOffset.UtcNow).WithoutSingletonTags();
        var plan = pruned.Plan;
        if (plan.IsEmpty) ClearPending(); else SavePending(plan);

        return new OrganiseOutcome(
            plan,
            candidates.Count,
            report.Batches.Count,
            report.FailedBatches,
            report.StoppedBatches,
            report.Batches.Sum(batch => batch.MissingCount),
            report.Batches.Sum(batch => batch.UnknownCount),
            pruned.DroppedTags.Count,
            pruned.DroppedItems,
            // 熔断那半句优先（P-297）：「第 N 批起没有再问：原因」比单批那句多说了"后面没再烧"这件事；
            // 没熔断时照旧只报第一个坏批（六个批各自超时，用户要处理的是同一件事）。
            report.AbortReason
            ?? (report.Batches.FirstOrDefault(batch => !batch.Ok) is { } firstBad
                ? firstBad.Error
                : null),
            report.FirstFailure,
            report.TruncatedBatches);
    }

    /// <summary>
    /// GitHub Star 自动打标的 AI 升级腿（片356·P-311 第四刀）：本地启发式腿跑完后<b>还零标签</b>的 star
    /// 交给 AI 语义分类兜底（语言／topics 判不出的那批——AI 能读标题与描述）。<b>复用批量整理同一条
    /// 管线</b>：预算闸→候选→O2 规则→跑→进「待应用方案」，<b>照旧不写库</b>——建议等用户在设置页
    /// AI 栏的预览里点头才应用。用量记 <c>feature="classify"</c>（同一管线同一本账）。
    /// <para>收口三件：只挑 star（<see cref="StarsOnly"/> SQL 下推）＋跳过已进方案的条目（不重烧）
    /// ＋默认 <see cref="DefaultCandidates"/> 条（后台腿不与手动整理抢大批量）。回调全静默——
    /// 后台腿没有状态行可写，结果只有日志；手动整理正在跑时这一发撞上 <see cref="OrganiseAsync"/>
    /// 的重入闸，回「还没结束」，下一轮同步再收。</para>
    /// <para>片425：整腿收编一切异常只记日志——挂线的两臂分别是 async void 事件订阅（同步完成那一拍，
    /// 任何一穿出去就是崩）与无观察的 Task.Run（启动延迟那一拍，穿了就是整腿静默死）。
    /// 预算读（<see cref="BudgetVerdictAsync"/>）／候选装载／参考标签任何一路抛（库被占、账本坏）
    /// 都不许越过本方法：回空方案＋原因，等下一轮同步再收。手动入口（<see cref="OrganiseAsync"/>
    /// 直调）不受影响——设置页要的就是异常上抛给它的 catch 去说话。</para>
    /// </summary>
    public async Task<OrganiseOutcome> AutoClassifyStarsAsync(CancellationToken ct)
    {
        try
        {
            var outcome = await OrganiseAsync(DefaultCandidates, _ => { }, (_, _) => { }, ct,
                StarsOnly, skipItemsWithPendingProposals: true);
            StarLog.Info(outcome.Plan.IsEmpty
                ? $"[Star AI 分类腿] 这轮没有新建议进预览（{outcome.FirstError?.Render() ?? "没有零标签 star 或候选都已有方案"}）"
                : $"[Star AI 分类腿] {outcome.Plan.ItemCount} 条 star 的分类建议已进待应用预览");
            return outcome;
        }
        catch (Exception ex)
        {
            StarLog.Error("[Star AI 分类腿] 后台腿没跑完（等下一轮同步再收）", ex);
            return new OrganiseOutcome(ClassifyPlan.Empty, 0, 0, 0, 0, 0, 0, 0, 0,
                LocMessage.Of("common.rawValue", ex.Message));
        }
    }

    /// <summary>把一批的结果并进"目前为止"。<b>同一条目再出现时以新的那份为准而不是合并标签</b>：
    /// 分批只按候选顺序切，重复说明上层传错了列表——取后者比"两批标签并一起"更可预期。</summary>
    private static void Merge(List<TagProposal> into, IReadOnlyList<TagProposal> incoming)
    {
        foreach (var proposal in incoming)
        {
            var at = into.FindIndex(existing => existing.Id == proposal.Id);
            if (at >= 0) into[at] = proposal;
            else into.Add(proposal);
        }
    }

    // ────────── 收藏即时分类（§19 O5，口径裁定见 §20.4） ──────────

    /// <summary>
    /// 收藏即时分类：一条收藏动作派生的<b>异步</b>单条分类——用户按的是"收藏"，
    /// 分类是这次动作的后续，符合 §20.4 的裁定口径（"能指出用户按了哪颗键"）。
    /// <para><b>整方法吞掉一切异常只记日志</b>：收藏是主动作，AI 是顺风车——
    /// 网络断了、模型回了垃圾，都不许变成"收藏失败"或弹任何窗。</para>
    /// <para>规则先判（零 AI 零 token），没命中才单条问答。用量记 <c>feature="instant"</c>，
    /// 与批量整理分开看得可见。</para>
    /// </summary>
    public async Task TryInstantClassifyAsync(Item item, CancellationToken ct = default)
    {
        try
        {
            var settings = _store.LoadAiSettings();
            // 四关判据住在 ClassifyRules.ShouldInstant（Core，测试钉住）：这里只负责"取设置来问"
            if (!ClassifyRules.ShouldInstant(item, settings, _store.LoadAiInstantEnabled())) return;

            var (forAi, ruled) = ClassifyRules.Split(new[] { ToClassify(item) },
                ClassifyRules.Merged(_store.LoadAiClassifyRulesJson()));
            IReadOnlyList<string>? tags = ruled.Count > 0 ? ruled[0].Tags : null;

            if (tags is null)
            {
                if (forAi.Count == 0) return;   // 理论到不了这儿；防御一句，别拿空条目发请求
                var catalog = await ReferenceTagsAsync(ct);
                var report = await ClassifyRunner.RunAsync(
                    forAi, catalog,
                    request => _gateway.CompleteAsync(settings.ForClassify(), request, ct),
                    null, ct,
                    timeoutSeconds: _store.LoadAiBatchTimeout().Seconds);   // 与批量那一路同一个档位：一条也是一批
                tags = report.Proposals.FirstOrDefault(p => p.Id == item.Id)?.Tags
                       ?? Array.Empty<string>();
                if (report.Batches.FirstOrDefault()?.Usage is { } used && _usage is { } ledger)
                    await ledger.LogAsync(new AiUsageEntry(DateTimeOffset.UtcNow, "instant",
                        settings.Provider.ToString().ToLowerInvariant(),
                        string.IsNullOrWhiteSpace(settings.EffectiveClassifyModel) ? null : settings.EffectiveClassifyModel.Trim(),
                        used), CancellationToken.None);   // 记账不跟取消走，同批量处的注释
            }

            if (tags.Count == 0) return;
            // 与批量同一个应用口：一次事务、重建一次、通知一次——绝不逐条转圈
            await _repo.TagItemsAsync(new[] { new ItemTagAssignment(item.Id, tags) }, ct);
            StarLog.Info($"[AI 即时分类] {item.Id} → {string.Join("、", tags)}");
        }
        catch (OperationCanceledException) { /* 退出路上：本就没义务分完 */ }
        catch (Exception ex)
        {
            StarLog.Warn($"[AI 即时分类] 条 {item.Id} 分类没成（收藏本身不受影响）：{ex.Message}");
        }
    }

    private ClassifyItem ToClassify(Item item)
        => new(item.Id, item.Title,
            string.IsNullOrWhiteSpace(item.Subtitle) ? null : item.Subtitle,
            string.IsNullOrWhiteSpace(item.Description) ? null : item.Description,
            NameOf(item), item.Tags ?? new List<string>());

    // ────────── 未应用方案的落盘 ──────────

    /// <summary>读"还没应用的方案"。<b>读侧也要砍一次不成类的标签</b>：每批边界的检查点存的是
    /// 汇总前的原始结果（那样中途被杀不丢信息），而这一刀必须在交给界面之前落——
    /// 这条规则之前整理出来的旧档里那些"一条一个词"的标签，否则又会原样摆回预览。</summary>
    public ClassifyPlan LoadPending() => _store.LoadAiPlan().WithoutSingletonTags().Plan;
    public void SavePending(ClassifyPlan plan) => _store.SaveAiPlan(plan);
    public void ClearPending() => _store.ClearAiPlan();

    /// <summary>
    /// 应用方案（整份或某一组）。返回真正加上标签的条目数。
    /// <para>写库全部交给 <see cref="IItemRepository.TagItemsRecordedAsync"/>：一次事务、每条目一次索引重建、
    /// 整批一次通知。<b>不要在界面上自己转圈逐条 AddTagAsync</b>——那正是这个方法要避免的形状。</para>
    /// <para>P-90「整批撤销」：每次应用把<b>真的新挂上的差集</b>并进撤销记录（按组应用会点好几次，
    /// 记录跟着累加——「这次整理」的边界是这一轮预览时代，不是其中某一组）。
    /// 应用前就挂着的同名标签不进记录，撤销时才摘得掉 AI 加的而保得住用户手打的。
    /// 即时分类（<see cref="TryInstantClassifyAsync"/>）<b>刻意不记</b>：那是收藏动作的顺风车，
    /// 用户没对它点过「应用」，单条不满意手删即可——混进记录会把「这次整理」的边界搅浑。</para>
    /// </summary>
    public async Task<int> ApplyAsync(ClassifyPlan plan, CancellationToken ct)
    {
        if (plan.IsEmpty) return 0;
        var outcome = await _repo.TagItemsRecordedAsync(
            plan.Proposals.Select(proposal => new ItemTagAssignment(proposal.Id, proposal.Tags)).ToList(), ct);
        if (outcome.Additions.Count > 0) SaveUndoAdditions(outcome.Additions);
        return outcome.ChangedItems;
    }

    /// <summary>把这次应用真的新挂上的差集并进撤销记录。<b>同一条目再出现时标签取并集</b>：
    /// 撤销要摘掉的是 AI 应用路径加过的全部，少并一次就有一条标签摘不掉。</summary>
    private void SaveUndoAdditions(IReadOnlyList<ItemTagAssignment> additions)
    {
        var record = _store.LoadAiUndoRecord();
        var merged = new Dictionary<long, List<string>>();
        foreach (var proposal in record.Proposals) merged[proposal.Id] = proposal.Tags.ToList();
        foreach (var addition in additions)
        {
            if (!merged.TryGetValue(addition.ItemId, out var names)) merged[addition.ItemId] = names = new List<string>();
            foreach (var tag in addition.Tags)
                if (!names.Any(has => string.Equals(has, tag, StringComparison.OrdinalIgnoreCase))) names.Add(tag);
        }
        _store.SaveAiUndoRecord(new ClassifyPlan(
            merged.Select(pair => new TagProposal(pair.Key, pair.Value)).ToList(),
            record.IsEmpty ? DateTimeOffset.UtcNow : record.CreatedAt));
    }

    /// <summary>撤销记录里记着几条条目。0＝没有可撤销的整理（按钮据此不现身）。</summary>
    public int UndoRecordCount() => _store.LoadAiUndoRecord().ItemCount;

    /// <summary>
    /// 整批撤销最近这轮整理（P-90）：把撤销记录在案的挂接一次事务摘掉，撤完记录清空——
    /// 撤销是单程票，再应用会重新记录。返回真正摘掉标签的条目数
    /// （条目已删、挂接已被手删的跳过，不抛：撤销面对的是"应用之后库又动过"的常态）。
    /// </summary>
    public async Task<int> UndoLastOrganiseAsync(CancellationToken ct)
    {
        var record = _store.LoadAiUndoRecord();
        if (record.IsEmpty) return 0;
        var removed = await _repo.UntagItemsAsync(
            record.Proposals.Select(proposal => new ItemTagAssignment(proposal.Id, proposal.Tags)).ToList(), ct);
        _store.ClearAiUndoRecord();
        return removed;
    }

    /// <summary>
    /// AI 仪表盘（P-294）的一次完整读：全部合计＋最近明细＋按天趋势。null＝账本没接线
    /// （与 <see cref="UsageSnapshotAsync"/> 同一口径：面板只把这一格亮出来，⛔ 拦设置页）。
    /// <para>趋势窗从<b>账本最后一条</b>往回铺（§20.5 同一哲学：不以墙钟为基准），
    /// 多拉一天再由 <see cref="AiUsageTrend.LastDays"/> 修剪——起切那一日常常不满一天，
    /// 把半天的量与整天摆一样高，读图的人会误判"今天特别少"。</para>
    /// </summary>
    public async Task<AiDashboardSnapshot?> DashboardSnapshotAsync(int recentTake, int trendDays, CancellationToken ct = default)
    {
        if (_usage is null) return null;
        var max = await _usage.MaxRecordedAtAsync(ct);
        if (max is null)
            return new AiDashboardSnapshot(null, new AiUsageTotals(0, 0, 0, 0),
                Array.Empty<AiUsageEntry>(), Array.Empty<AiUsageDay>());
        var latest = DateTimeOffset.FromUnixTimeSeconds(max.Value);
        var allTime = await _usage.TotalsSinceAsync(0, ct);
        var recent = await _usage.RecentAsync(recentTake, ct);
        var rawDays = await _usage.ByDaySinceAsync(max.Value - (trendDays + 1L) * 86_400, ct);
        return new AiDashboardSnapshot(latest, allTime, recent,
            AiUsageTrend.LastDays(rawDays, latest, trendDays));
    }
}
