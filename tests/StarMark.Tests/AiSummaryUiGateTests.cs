#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using StarMark.Core.Ai;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片385·P-337 ㉜「AI 摘要」的词门。照 <c>ExcerptUiGateTests</c> 的骨架：屏幕字只许住在
/// <b>文案表</b>里。语料 [ItemCardViewModel, ItemCard.xaml, ItemCard.xaml.cs, AiSummaryActions,
/// AiSummaryService, SummaryRunner, SummaryPrompt, AiClassifyService, App.xaml.cs]＋<c>UiStrings</c> 表。
/// <para>节 A＝六颗键三语在表（入口一颗＋面五颗）；节 B＝卡片接线（菜单项・判据「全真入库行」
/// 钉死・handler 直呼 Helper・Helper 里判据复读）；节 C＝服务面（预算闸复用 AiClassifyService 那一道
/// ・拦截句单一出处・通道判定唯一入口・主模型不降级・用量 feature="summary" 同一本账・
/// README 快照经 ReadmeArchive 落点读・答复语言跟界面走）；节 D＝编排面（帽的地板与天花板引用
/// ClassifyRunner 的定值・韧性分界引用 AiFailures）；节 E＝对话框宿主（外部居中窗・dedupeKey・
/// 进度→结果两段式・一次性界面）；节 F＝DI 注册；节 G＝问答面（片386·P-337 第二刀「README 问答」：
/// 三颗新键・提示词帽钉・服务三闸一处・输入行接线・失败轮不进上下文）；节 H＝摘抄面联动
/// （片387·P-337 第三刀＝㉗/㉜ 合流点：摘抄帽钉・仓储读腿・顺风车纪律・两条腿同一条 SummaryInput）；
/// 节 I＝总结缓存（片393·P-337 ㉜ 第四刀：指纹＝System＋User 提示全文 SHA-256・命中零 token
/// 零预算・「重新总结」钮只跟命中开场）；节 J＝问答历史跨会话（片395·P-337 ㉜ 第五刀：
/// 成了的轮落 ai_chat_turns・开窗全量回放接回上下文・「清空对话」删行・失败轮不落库）。</para>
/// <para>⚠ 提示词/升帽/退避/空正文的<b>行为级</b>断言由 <c>AiSummaryTests</c> 在假通道上钉
/// （片385・11 例＋片386・6 例＋片387・3 例）；本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class AiSummaryUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string CardCs = "src/StarMark.UI/Controls/ItemCard.xaml.cs";
    private const string ActionsSource = "src/StarMark.UI/Helpers/AiSummaryActions.cs";
    private const string ServiceSource = "src/StarMark.UI/Services/AiSummaryService.cs";
    private const string RunnerSource = "src/StarMark.Core/Ai/SummaryRunner.cs";
    private const string PromptSource = "src/StarMark.Core/Ai/SummaryPrompt.cs";
    private const string ClassifyServiceSource = "src/StarMark.UI/Services/AiClassifyService.cs";
    private const string AppCs = "src/StarMark.UI/App.xaml.cs";

    /// <summary>节 A：入口一颗（走 LocText，换语言由 LocText 名单重贴）。</summary>
    private static readonly string[] MenuKeys =
    [
        "card.menu.aiSummary",
    ];

    /// <summary>节 A：面五颗（标题/进度/没配好/失败/空正文——逐颗点名，计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FaceKeys =
    [
        "ai.summary.title", "ai.summary.working", "ai.summary.blocked",
        "ai.summary.failed", "ai.summary.blank",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string Quoted(string text) => "\"" + text + "\"";

    private static void AssertThreeLanguages(params string[] keys)
    {
        foreach (var key in keys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    // ────────── 节 A：六颗键三语在表 ──────────

    [Fact]
    public void Keys_AllSixInTheTableInThreeLanguages()
        => AssertThreeLanguages(MenuKeys.Concat(FaceKeys).ToArray());

    [Fact]
    public void Keys_MenuKeyViaLocText_FaceKeysLiveInTheCodeNotTheXaml()
    {
        // 入口那颗走 LocText（换语言由 LocText 名单重贴）
        var xaml = ReadRepoFile(CardXaml);
        Assert.Contains("LocText.Key=\"" + MenuKeys[0] + "\"", xaml);
        // 面上那些键 ⛔ 散进 XAML（全在 Actions/Service/Runner 现取念）
        foreach (var key in FaceKeys)
            Assert.DoesNotContain(key, xaml);
    }

    // ────────── 节 B：卡片接线 ──────────

    [Fact]
    public void Card_MenuItemWired_CanAiSummaryAllowsAllRealRowsNotOnlyStars()
    {
        var xaml = ReadRepoFile(CardXaml);
        // 菜单项三件套：键、handler、判据绑定（BoolToVis 同摘抄那颗）
        Assert.Contains("Click=\"Menu_AiSummary\"", xaml);
        Assert.Contains("ViewModel.CanAiSummary, Mode=OneWay", xaml);

        var vm = CodeOf(CardVm);
        // 判据＝「所有真入库行」：Id>0 且非启动器模式，⛔ 限 star——书签/文件的「这干嘛的」
        // 同样问得通。三段逐段点名：少一段就是放宽，多出 GitHubStar 那一段就是本片裁决被收回。
        var gate = MethodBody(vm, "public bool CanAiSummary");
        Assert.Contains("Id > 0", gate);
        Assert.Contains("!IsLauncherMode", gate);
        Assert.DoesNotContain("GitHubStar", gate);
    }

    [Fact]
    public void Card_HandlerCallsTheSelfContainedHelper_GuardRepeatedInside()
    {
        var cardCs = CodeOf(CardCs);
        // 自包含规矩：卡片十余处复用，走页面事件必有「某处菜单里有、点了没反应」——直呼 Helper
        Assert.Contains("AiSummaryActions.SummarizeAsync(XamlRoot, vm)", cardCs);

        var actions = CodeOf(ActionsSource);
        // 入口多一条，判据不许少一道：Helper 里再问一次（将来的快捷键/命令面板入口的护栏）
        var guard = MethodBody(actions, "public static async Task SummarizeAsync");
        Assert.Contains("vm.Id <= 0", guard);
        Assert.Contains("IsLauncherMode", guard);
        // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：说一句「打不开」，库里的东西一根毫毛不动
        Assert.Contains("StarLog.Error", guard);
    }

    // ────────── 节 C：服务面（闸・通道・用量・快照） ──────────

    [Fact]
    public void Service_BudgetGateReused_BlockMessageHasASingleSource()
    {
        var service = CodeOf(ServiceSource);
        // 预算闸复用 AiClassifyService 那一道（§20.2 唯一入口）：摘要与整理烧的是同一份月度额度，
        // ⛔ 在这里另开第二道闸（判额两处各算就是「显示没超却被拦下」的诞生方式）
        Assert.Contains("BudgetVerdictAsync", service);
        // 拦下那句话也只许有这一份（BudgetBlockMessage）：同一道闸两种说法是 WI-61b2 那颗分岔的形状
        Assert.Contains("BudgetBlockMessage(budget)", service);
        Assert.DoesNotContain("budgetTripped", service);
        Assert.DoesNotContain("budgetBlocked", service);

        var classify = CodeOf(ClassifyServiceSource);
        Assert.Contains("public static LocMessage BudgetBlockMessage", classify);
        // Tripping 那颗键的字面在整个 AiClassifyService 里只许出现一次（在 BudgetBlockMessage 里）——
        // 批量整理那处改走同一颗帮手之后，再冒出一处就是闸句分岔回潮
        Assert.Equal(1, Count(classify, "settings.ai.service.budgetTripped"));
        var organise = MethodBody(classify, "private async Task<OrganiseOutcome> OrganiseCoreAsync");
        Assert.Contains("BudgetBlockMessage(budget)", organise);
    }

    [Fact]
    public void Service_SettingsGateIsTheOnlyProblemEntrance_MainModelNotDowngraded()
    {
        var service = CodeOf(ServiceSource);
        // 「能不能用」只问 AiSettings.Problem()（含 Ollama 免 Key——唯一入口，⛔ 散写第二份判据）
        Assert.Contains("Problem() is { } bad", service);
        // 没配好把那句「为什么不能用」嵌进回执（嵌的是还没取词的那句 ⇒ 换语言跟得上）
        Assert.Contains(Quoted("ai.summary.blocked"), service);
        // 主模型直发（O6 的另一半：摘要是生成类任务不降级）——for 系列的降级口子 ⛔ 出现在这条路上
        Assert.Contains("CompleteAsync(settings, request, ct)", service);
        Assert.DoesNotContain("ForClassify", service);
    }

    [Fact]
    public void Service_UsageGoesIntoTheSameLedgerUnderTheSummaryFeature()
    {
        var service = CodeOf(ServiceSource);
        // §20.1 同一本账：feature="summary" 与 classify/instant 并列，面板/预算/仪表盘三面读同一份
        Assert.Contains(Quoted("summary"), service);
        Assert.Contains("AiUsageEntry(", service);
        Assert.Contains("LogAsync", service);
    }

    [Fact]
    public void Service_ReadmeSnapshotFeedsThePrompt_LanguageFollowsTheUi()
    {
        var service = CodeOf(ServiceSource);
        // P-335 兑现点：快照存在就摘一段喂给模型——落点/命名只许问 ReadmeArchive（PathFor 唯一出处）
        Assert.Contains("ReadmeArchive.PathFor", service);
        Assert.Contains("File.Exists", service);
        // 摘录的切法只此一份（SummaryPrompt.TrimReadme）：服务侧不许自己再切一遍
        Assert.Contains("SummaryPrompt.TrimReadme", service);
        // 答复语言跟界面走（摘要是念给人读的一句话，不是 P-210 那族数据词）
        Assert.Contains("Locale.Current", service);
    }

    // ────────── 节 D：编排面（定值引用・韧性分界） ──────────

    [Fact]
    public void Runner_CapFloorAndCeilingPinnedOnClassifyRunner_FailureSplitOnAiFailures()
    {
        var runner = CodeOf(RunnerSource);
        // 帽的地板（P-298 甲）与天花板（P-300 升帽）引用 ClassifyRunner 的定值——数字只有一份，
        // 改分类那侧的帽，摘要这侧跟着动（两处各写一遍就是探针白做）
        Assert.Contains("ClassifyRunner.MinBatchMaxTokens", runner);
        Assert.Contains("ClassifyRunner.MaxBatchMaxTokens", runner);
        // 重试额度/退避档/Retry-After 上限同样引用（P-297 的定值只有一份）
        Assert.Contains("ClassifyRunner.MaxAttemptsPerBatch", runner);
        Assert.Contains("AiFailures.IsRetryable", runner);
        // 失败那句与分类同一张脸（Explain 带上「上哪儿」）
        Assert.Contains(Quoted("ai.where.channel"), runner);
        // 异常收口与空正文：⛔ 把弹窗晾在「正在总结…」上
        Assert.Contains(Quoted("ai.summary.failed"), runner);
        Assert.Contains(Quoted("ai.summary.blank"), runner);
    }

    [Fact]
    public void Prompt_AnswerLanguageUsesSelfName_ReadmeCapPinned()
    {
        // 6000 字符：一句话总结用不着整篇 README（快照可达 20 MB）——「是什么/干嘛用」写在开头。
        // 这颗数是身份级裁决，挪动要先过账本。
        Assert.Equal(6000, SummaryPrompt.MaxReadmeChars);
        var prompt = CodeOf(PromptSource);
        // 语言用它自己的写法点名（AppLanguages.SelfName）：模型认得「简体中文」远胜 "Chinese"
        Assert.Contains("AppLanguages.SelfName", prompt);
    }

    // ────────── 节 E：对话框宿主（外部居中窗・dedupeKey・两段式・一次性界面） ──────────

    [Fact]
    public void Dialog_CenteredHost_DedupeKey_TwoPhaseReceipt_OneShotLocale()
    {
        var actions = CodeOf(ActionsSource);
        // 卡片发的弹窗一律外部居中窗（摘抄/版本笔记先例）：按主题着色・可拖动・dedupeKey 防重；
        // ⛔ ContentDialog（那是设置页上下文的宿主）
        Assert.Contains("CenteredDialog.ShowContentAsync", actions);
        Assert.Contains("dedupeKey: \"aiSummary:\"", actions);
        Assert.DoesNotContain("ContentDialog", actions);
        // 进度→结果两段式：content 引用由调用方持有，窗口开着就能从进度翻成结果
        Assert.Contains("ProgressRing", actions);
        Assert.Contains(Quoted("ai.summary.working"), actions);
        Assert.Contains(Quoted("ai.summary.title"), actions);
        // 总结是拿来贴去别处的：可选中可复制
        Assert.Contains("IsTextSelectionEnabled = true", actions);
        // 一次性界面 ⛔ Locale.Changed：开窗那一刻念成品字（关掉重开即新语言句），
        // 不碰 LocaleSubscriptionPair 分母
        Assert.DoesNotContain("Locale.Changed", actions);
    }

    // ────────── 节 F：DI 注册 ──────────

    [Fact]
    public void App_ServiceRegisteredAsASingleton()
    {
        var appCs = CodeOf(AppCs);
        // 预算闸（BudgetVerdictAsync）会按 Tripping 落熔断位：两次摘要之间共享同一个服务实例
        // 才共享同一道闸——瞬态注册会让每一发各判各的额
        Assert.Contains("AiSummaryService>()", appCs);
    }

    // ────────── 节 G：问答面（片386·P-337 第二刀「README 问答」） ──────────

    /// <summary>节 G：问答面三颗（占位提示/发送/正在想——逐颗点名）。</summary>
    private static readonly string[] AskKeys =
    [
        "ai.summary.askHint", "ai.summary.send", "ai.summary.thinking",
    ];

    [Fact]
    public void Ask_ThreeNewKeysInTheTableInThreeLanguages()
        => AssertThreeLanguages(AskKeys);

    [Fact]
    public void Ask_PromptCapsPinned_HistoryFlattenedIntoTheSingleShotPrompt()
    {
        // 三颗帽是身份级裁决（与 AiRequest.MaxPromptChars 24000 那道窗合预算），挪动要先过账本
        Assert.Equal(2000, SummaryPrompt.MaxQuestionChars);
        Assert.Equal(4, SummaryPrompt.MaxHistoryTurns);
        Assert.Equal(1200, SummaryPrompt.MaxHistoryChars);
        var prompt = CodeOf(PromptSource);
        // 历史扁平化进单发提示（AiRequest 只有 System+User 两格）：⛔ 为问答发明第三种消息形状
        Assert.Contains("AskSystem", prompt);
        Assert.Contains("AskUser", prompt);
        // 诚实纪律钉进系统提示：材料里没有的就直说没有（README 问答的答案全靠快照原文）
        Assert.Contains("say so honestly", prompt);
    }

    [Fact]
    public void Ask_ServiceSharesTheThreeGatesWithSummary_OneRoadOneMaster()
    {
        var service = CodeOf(ServiceSource);
        // 问与总结同一条路：预算闸/通道判定/用量入账收在 RunAsync 一处（两条腿各抄一份，
        // 「同一道闸两种说法」当场还魂）
        Assert.Contains("RunAsync", service);
        Assert.Contains("SummaryRunner.AskAsync", service);
        // 用量走同一颗 feature 常量：第二刀不另开第二本账（面板/预算/仪表盘三面读同一份）
        Assert.Contains("UsageFeature", service);
    }

    [Fact]
    public void Ask_DialogWiresTheInputRow_EnterToSend_BusyGate_FailedTurnsStayOutOfContext()
    {
        var actions = CodeOf(ActionsSource);
        // 输入行三件：占位提示走 LocText 名单（它是标签不是值——名单重贴的射程内）、发送按钮、回车发送
        Assert.Contains("LocText.SetPlaceholderKey", actions);
        Assert.Contains(Quoted("ai.summary.askHint"), actions);
        Assert.Contains(Quoted("ai.summary.send"), actions);
        Assert.Contains("VirtualKey.Enter", actions);
        // 重入闸（busy）：首发总结没落地/上一问没答完不许再问
        Assert.Contains("busy", actions);
        // 只有成了的轮才进上下文：失败轮的半截对话喂回模型只会教它接着编
        Assert.Contains("turns.Add", actions);
        Assert.Contains("if (outcome.Ok)", actions);
        // 对话流随新消息滚到底（新答话落在视口外＝白答）
        Assert.Contains("ChangeView", actions);
        // 「正在想…」是问答那一侧的进度字（与开场白的「正在总结…」分工）
        Assert.Contains(Quoted("ai.summary.thinking"), actions);
    }

    // ────────── 节 H：摘抄面联动（片387·P-337 第三刀＝㉗/㉜ 合流点） ──────────

    [Fact]
    public void ExcerptLink_PromptCapsPinned_ExcerptSectionLivesInFields()
    {
        // 两颗帽是身份级裁决（与 MaxPromptChars 24000 那道窗合预算 ≈ 23 600），挪动要先过账本
        Assert.Equal(3, SummaryPrompt.MaxExcerpts);
        Assert.Equal(1000, SummaryPrompt.MaxExcerptChars);
        var prompt = CodeOf(PromptSource);
        // 摘抄节长在 Fields 里（总结与问答共用那块）：两处各拼一遍就是「帽只有一处跟着动」的起点
        Assert.Contains("AddExcerpts(lines, input.Excerpts)", prompt);
        Assert.Contains("Saved excerpts (user clippings)", prompt);
        Assert.Contains("MaxExcerpts", prompt);
        Assert.Contains("MaxExcerptChars", prompt);
    }

    [Fact]
    public void ExcerptLink_ServiceReadsClippingsViaRepository_FailureIsAFreeRide()
    {
        var service = CodeOf(ServiceSource);
        // ㉗/㉜ 合流：摘抄经仓储读腿进材料（IItemRepository.GetItemExcerptsAsync——新挂的在前）
        Assert.Contains("GetItemExcerptsAsync", service);
        Assert.Contains("IItemRepository? items", service);
        // 读不动＝按没有摘抄处理：摘抄与 README 快照同款顺风车，⛔ 把摘要整个带翻
        Assert.Contains("按没有摘抄处理", service);
    }

    [Fact]
    public void ExcerptLink_BothLegsCarryTheClippingsThroughTheSharedSummaryInput()
    {
        var runner = CodeOf(RunnerSource);
        var service = CodeOf(ServiceSource);
        // Excerpts 是 SummaryInput 的一格（喂给模型的最小事实面扩一格——不是第三种消息形状）
        Assert.Contains("IReadOnlyList<string>? Excerpts = null", runner);
        // 两条腿（总结/问答）走同一条 RunAsync：摘抄喂进 SummaryInput 只此一处
        Assert.Contains("ReadExcerptsAsync(id, ct)", service);
        // 每段截断只此一份（TextTrim.Ellipsize＋MaxExcerptChars 同一处——帽是身份级裁决）
        Assert.Contains("TextTrim.Ellipsize(piece, MaxExcerptChars)", CodeOf(PromptSource));
    }

    // ────────── 节 I：总结缓存（片393·P-337 ㉜ 第四刀） ──────────

    [Fact]
    public void Cache_RegenerateKeyInTheTableInThreeLanguages()
        => AssertThreeLanguages("ai.summary.regenerate");

    [Fact]
    public void Cache_MaterialKeyIsTheSystemPlusUserSha256()
    {
        var prompt = CodeOf(PromptSource);
        // 指纹＝System＋User 提示全文的 SHA-256：材料/语言/提示模板任一变即失效——切法只此一份
        Assert.Contains("public static string MaterialKey", prompt);
        Assert.Contains("SHA256", prompt);
    }

    [Fact]
    public void Cache_ServiceChecksFingerprintBeforeSpending_WritesOnSuccess_OnlySummaryCaches()
    {
        var service = CodeOf(ServiceSource);
        // 命中路在生成路之前：指纹对上直接端旧句（零 token 零预算——BudgetVerdictAsync 在后面那条路上）
        Assert.Contains("TryServeCachedAsync(input, ct)", service);
        Assert.Contains("GetItemSummaryCacheAsync", service);
        Assert.Contains("PutItemSummaryCacheAsync", service);
        Assert.Contains("SummaryPrompt.MaterialKey(input)", service);
        // 顺风车纪律：读/写缓存都按没有缓存处理，⛔ 把摘要整个带翻
        Assert.Contains("按没有缓存处理", service);
        // 「重新总结」那条路（跳过命中判定照发模型，成了照写缓存）
        Assert.Contains("bypassCache", service);
    }

    [Fact]
    public void Cache_DialogServesTheHitInstantly_RegenerateWiredAfterACacheHit()
    {
        var actions = CodeOf(ActionsSource);
        // 命中即显（零等待零 token）；「重新总结」钮只跟缓存命中的那次开场
        Assert.Contains(Quoted("ai.summary.regenerate"), actions);
        Assert.Contains("serving.FromCache", actions);
        Assert.Contains("bypassCache: true", actions);
        Assert.Contains("serving.Outcome.Ok", actions);
    }

    // ────────── 节 J：问答历史跨会话（片395·P-337 ㉜ 第五刀） ──────────

    [Fact]
    public void History_ClearChatKeyInTheTableInThreeLanguages()
        => AssertThreeLanguages("ai.summary.clearChat");

    [Fact]
    public void History_ServiceThreeLegsSwallowTheirOwnFailures()
    {
        var service = CodeOf(ServiceSource);
        // 三腿全在服务（落/读/清一处一个主人）：仓储腿点名＋服务腿点名都在
        Assert.Contains("LoadTurnsAsync", service);
        Assert.Contains("SaveTurnAsync", service);
        Assert.Contains("ClearTurnsAsync", service);
        Assert.Contains("GetItemChatTurnsAsync", service);
        Assert.Contains("AddItemChatTurnAsync", service);
        Assert.Contains("ClearItemChatTurnsAsync", service);
        // 顺风车纪律（短语活在 Warn 代码字符串里）：读不动＝按没有历史处理、写不动＝这轮
        // 只活在本会话里、清不动＝行还在库里下次开窗照回放——历史 ⛔ 把问答整个带翻
        Assert.Contains("按没有历史处理", service);
        Assert.Contains("这轮只活在本会话里", service);
        Assert.Contains("行还在库里，下次开窗照回放", service);
    }

    [Fact]
    public void History_DialogReplaysSavedTurnsBackIntoTheContext()
    {
        var actions = CodeOf(ActionsSource);
        // 开窗全量回放：成了的轮上次已落库，回放轮同时进 turns＝跨会话的上下文自动接上
        // （帽在提示词侧，这一层不截）
        Assert.Contains("LoadTurnsAsync(vm.Id", actions);
        Assert.Contains("turns.Add(new ChatTurn(turn.Question, turn.Answer))", actions);
        // 新轮成了才落库（失败轮不落库——与「只有成了的轮才进上下文」同一口径）
        Assert.Contains("SaveTurnAsync(vm.Id", actions);
    }

    [Fact]
    public void History_ClearChatWiredAsThirdColumn_BusyGate_BubblesTrackedForTheSweep()
    {
        var actions = CodeOf(ActionsSource);
        // 「清空对话」第三列：记录不能只进不出——删库行＋移除轮气泡＋清上下文
        Assert.Contains(Quoted("ai.summary.clearChat"), actions);
        Assert.Contains("ClearTurnsAsync(vm.Id", actions);
        Assert.Contains("turnBubbles", actions);
        // clear 的 enabled 据轮气泡判（没轮可清＝按了也是空转）
        Assert.Contains("clear.IsEnabled = enabled && turnBubbles.Count > 0", actions);
        // busy 闸挡清空中途再清（与提问共用同一道闸）
        Assert.Contains("if (busy || turnBubbles.Count == 0) return;", actions);
    }
}
