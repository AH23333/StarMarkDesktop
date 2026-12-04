#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Core.Widgets;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片376·P-330 谱⑱头牌「今日 star 摘要」的接线门：
/// <c>WidgetKind.DailyStar=18</c>（只许追加）→ 注册表描述符 → 回收表点名 → 工厂委托
/// （自定义单卡控件——格族是列表形，这里是「今天这一颗」，⛔ 不走 ItemGridMode）→
/// VM 翻牌（候选＝<c>GetForgottenStarsAsync</c> 纯遗忘序・「第 N 天取第 N 颗」・日锚钉
/// <c>widgets.json</c>）→ 证据行/空态/打开三腿。范式同 <see cref="ReleaseWidgetUiGateTests"/>（片350 的组件门）。
/// </summary>
public sealed class DailyStarUiGateTests
{
    private const string StoragePath = "src/StarMark.Core/Widgets/WidgetStorage.cs";
    private const string DescriptorPath = "src/StarMark.Core/Widgets/WidgetDescriptor.cs";
    private const string ReclaimPath = "src/StarMark.Core/Widgets/WidgetReclaimPolicy.cs";
    private const string FactoryPath = "src/StarMark.UI/Services/WidgetContentFactory.cs";
    private const string VmPath = "src/StarMark.UI/ViewModels/DailyStarWidgetViewModel.cs";
    private const string HostPath = "src/StarMark.UI/Views/DailyStarWidget.xaml.cs";
    private const string RepoIfacePath = "src/StarMark.Abstractions/IItemRepository.cs";
    private const string RepoImplPath = "src/StarMark.Data/ItemRepository.Items.cs";

    /// <summary>本组件 6 键（组件名＋顶签＋空态＋两档证据行＋打开钮），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "widget.kind.dailyStar",
        "widget.dailystar.flipTagline",
        "widget.dailystar.empty",
        "widget.dailystar.neverOpened",
        "widget.dailystar.lastOpenedAt",
        "widget.dailystar.open",
    ];

    // ────────── 节 A：wire 值只许追加＋注册表/回收表点名＋日锚字段 ──────────

    [Fact]
    public void DailyStarKind_IsAppendedAsWire18_AndNamedInBothTables()
    {
        Assert.Equal(18, (int)WidgetKind.DailyStar);
        Assert.True(WidgetRegistry.Default.TryGet(WidgetKind.DailyStar, out var d), "注册表里没有 DailyStar 的描述符");
        Assert.Equal("widget.kind.dailyStar", d.TitleKey);
        // 回收表必须点名且落 Reclaimable（只读单卡从库现算、日锚落 widgets.json——重建后还是同一颗）；
        // 「每一类都点名」由形状闸门 TheVerdictTableNamesEveryKind 兜底，这里钉它点的是哪一档
        var verdict = MethodBody(Code(ReadRepoFile(ReclaimPath)), "public static WidgetReclaimVerdict Verdict(WidgetKind kind)");
        Assert.Contains("WidgetKind.DailyStar => WidgetReclaimVerdict.Reclaimable,", verdict);
        // 枚举档真带着 18（防止两处漂移：测试常量与源码各写一份）
        Assert.Contains("DailyStar = 18,", Code(ReadRepoFile(StoragePath)));

        // 日锚字段（每实例「今天翻到哪颗」）：可空向后兼容——旧 widgets.json 缺它照常反序列化
        var storage = Code(ReadRepoFile(StoragePath));
        Assert.Contains("public DailyStarPick? DailyStar { get; set; }", storage);
        Assert.Contains("public sealed class DailyStarPick", storage);
    }

    [Fact]
    public void DailyStarPick_PersistsDayNumberAndItemId()
    {
        // 日锚的两颗字段：Day＝DateOnly.DayNumber（本地日键），ItemId＝行 id。
        // 「每天翻一颗」的「每天」由它保证：当天内装载/广播复用同一颗，不随重排序翻走。
        var storage = Code(ReadRepoFile(StoragePath));
        Assert.Contains("public int Day { get; set; }", storage);
        Assert.Contains("public long ItemId { get; set; }", storage);
    }

    // ────────── 节 B：词面三语 ──────────

    [Fact]
    public void FamilyKeys_AllInTableInThreeLanguages()
    {
        foreach (var key in FamilyKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
            Assert.NotEqual(entry.Zh, entry.Ja);
            Assert.NotEqual(entry.Zh, entry.En);
            // 英文列 ⛔ 混进汉字（「没翻」看着像翻了＝坑表 #526 那一族）
            Assert.Empty(Regex.Matches(entry.En, @"[\u4e00-\u9fff]"));
        }
        // 组件名照用户口径不带「格」（WidgetRegistryTests.DisplayTitles 那把尺这颗也量得到）
        Assert.True(UiStrings.TryGet("widget.kind.dailyStar", out var name));
        Assert.DoesNotContain("格", name.Zh);
    }

    // ────────── 节 C：工厂/VM/宿主三处接线 ──────────

    [Fact]
    public void FactoryAndHost_WireTheSingleCardControl()
    {
        var factory = Code(ReadRepoFile(FactoryPath));
        // 单卡摘要形：自定义控件（与今日速览同判据），⛔ 不走格族/ItemGridMode——列表形的增量对齐装不下「今天这一颗」
        Assert.Contains("factory.Register(WidgetKind.DailyStar, w => new DailyStarWidget(w));", factory);
    }

    [Fact]
    public void ViewModel_FlipsDeterministicallyAndAnchorsTheDay()
    {
        var vm = Code(ReadRepoFile(VmPath));

        // 读面＝纯遗忘序候选清单（引擎腿），翻牌只翻 star（谱⑱「star 流」原文）
        var load = MethodBody(vm, "public async Task LoadAsync()");
        Assert.Contains("GetForgottenStarsAsync(CancellationToken.None)", load);
        // 「第 N 天取第 N 颗」：确定性轮转——沿遗忘序每天走一格，⛔ 每查询洗牌（P-325 裁决原文）
        Assert.Contains("candidates[today % candidates.Count]", load);
        // 日键＝本地日（DateOnly.DayNumber）：「每天」按墙上日算
        Assert.Contains("DateOnly.FromDateTime(DateTime.Now).DayNumber", load);
        // 日锚：今天翻过且那颗还在 → 复用（「每天翻一颗」＝当天不许翻第二颗）
        Assert.Contains("saved.Day == today", load);
        Assert.Contains("FirstOrDefault(c => c.Item.Id == saved.ItemId)", load);
        // 选完钉日锚落盘（换天/行删才重选）
        var save = MethodBody(vm, "private void SavePick(int day, long itemId)");
        Assert.Contains("new DailyStarPick { Day = day, ItemId = itemId }", save);
        // 空库空态交键（⛔ 成品字——EnglishLeftoverGate 那一族量的是这个格）
        Assert.Matches(new Regex(@"EmptyState => LocMessage\.Of\(""widget\.dailystar\.empty""\)"), vm);
    }

    [Fact]
    public void ViewModel_EvidenceLineSplitsNeverOpenedFromLastOpened()
    {
        var vm = Code(ReadRepoFile(VmPath));
        // 从未打开单独立键（空值是值得单独说的那类事实，不是「0 分钟前」）；
        // 打开过给「上次打开 {相对时间}」——相对时间走 DateTimeText.Relative（日期格式唯一主人的现成四档）
        Assert.Contains("LocMessage.Of(\"widget.dailystar.lastOpenedAt\",", vm);
        Assert.Contains("DateTimeText.Relative(at, DateTimeOffset.UtcNow, TimeZoneInfo.Local)", vm);
        Assert.Contains("LocMessage.Of(\"widget.dailystar.neverOpened\")", vm);
    }

    [Fact]
    public void Host_PastesWholeCardAndOpensViaTheFullCardPath()
    {
        var host = Code(ReadRepoFile(HostPath));

        // 宿主 ctor：整卡重贴挂 Locale.Changed（显示串是现算读出口，换语言重贴即换好）、卸载退订
        Assert.Contains("Locale.Changed += PasteCard;", host);
        Assert.Contains("ViewModel.Dispose(); Locale.Changed -= PasteCard;", host);
        // 打开＝条目卡完整路径（ItemCardActions 分流＋last_opened_at 埋点内建），⛔ 裸 LauncherEx
        var open = MethodBody(host, "private void Open_Click(object sender, RoutedEventArgs e)");
        Assert.Contains("ItemCardActions.Open(this.XamlRoot, new ItemCardViewModel(ViewModel.Card[0].GetItem()))", open);
        // 点完就地重载一次：埋点刻意不发广播（P-325 三个「不」），不重载证据行不刷新；
        // 日锚钉着，重载不翻牌
        Assert.Contains("_ = ViewModel.LoadAsync();", open);
    }

    // ────────── 节 D：读面声明与实现（SQL 形状＝纯遗忘序＋last_opened_at 随行带出） ──────────

    [Fact]
    public void TheForgottenReadSurface_KeepsThePureForgottenOrder()
    {
        var iface = Code(ReadRepoFile(RepoIfacePath));
        Assert.Contains("Task<IReadOnlyList<ForgottenStar>> GetForgottenStarsAsync(CancellationToken ct = default);", iface);
        Assert.Contains("public sealed record ForgottenStar(Item Item, long? LastOpenedAt)", iface);

        var impl = Code(ReadRepoFile(RepoImplPath));
        var body = MethodBody(impl, "public async Task<IReadOnlyList<ForgottenStar>> GetForgottenStarsAsync(CancellationToken ct = default)");
        // 纯遗忘序：从未打开（NULL 归 0）最前、最久未打开次之、同刻 updated_at 久者优先、id 兜底
        Assert.Contains("ORDER BY COALESCE(i.last_opened_at, 0) ASC, i.updated_at ASC, i.id ASC;", body);
        // 只翻 star、不翻藏起来的（口径同规则作用域）
        Assert.Contains("WHERE i.hidden = 0 AND i.type = 'githubstar'", body);
        // last_opened_at 在渲染列面之后（第 23 号位），原值随行带出（Item 不水合那一列）
        Assert.Contains("reader.IsDBNull(23) ? null : reader.GetInt64(23)", body);
        // 与浏览 forgotten 档的刻意分岔写在档首注释里（Code() 抹注释，用原文件量它）：
        // 翻牌序不带 pinned DESC——置顶且刚打开过的照旧沉底
        Assert.Contains("刻意分岔", ReadRepoFile(RepoImplPath));
    }

    // ────────── 节 E：一颗键一个主人 ──────────
    // 两把尺（闹钟门先例）：.cs 问的键量 .cs 语料（表自己不算——否则「这一行没人问」会被表里那一行
    // 自己满足＝仪器骗人，规则 #95/#102）；XAML 问的键量那一颗 XAML 文件（语料只收 .cs，量不到它）。

    [Fact]
    public void CodeAskedKeys_AskedExactlyOnceInTheSourceCorpus()
    {
        var corpus = string.Join("\n", ReadRepoUnder("src")
            .Where(f => !f.RelativePath.EndsWith("UiStrings.cs", StringComparison.Ordinal))
            .Select(f => f.Text));
        foreach (var key in new[]
                 {
                     "widget.kind.dailyStar",       // WidgetDescriptor 描述符行
                     "widget.dailystar.empty",      // VM 空态
                 })
            Assert.Equal(1, Count(corpus, "\"" + key + "\""));
        // 证据行两颗（片378·P-332 谱⑲起恰两次）：卡 VM 那一处＋每周 digest 重温推荐那一处——
        // 「上次打开 {相对}／从未打开过」是关于 star 的通用事实句（同一事实同一句话，⛔ 另立 digest 版措辞），
        // 两处消费一颗键，改一处两处齐换正是收成一颗的用处
        foreach (var key in new[]
                 {
                     "widget.dailystar.lastOpenedAt", // 证据行·上次打开档（卡 VM＋digest 重温推荐）
                     "widget.dailystar.neverOpened",  // 证据行·从未打开档（卡 VM＋digest 重温推荐）
                 })
            Assert.Equal(2, Count(corpus, "\"" + key + "\""));
    }

    [Fact]
    public void XamlAskedKeys_AskedExactlyOnceInTheWidgetMarkup()
    {
        var xaml = ReadRepoFile("src/StarMark.UI/Views/DailyStarWidget.xaml");
        foreach (var key in new[] { "widget.dailystar.flipTagline", "widget.dailystar.open" })
            Assert.Equal(1, Count(xaml, "\"" + key + "\""));
    }
}
