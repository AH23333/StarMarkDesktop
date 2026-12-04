#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Core.Widgets;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片377·P-331 谱⑱「研究队列进度」的接线门：
/// <c>WidgetKind.ResearchProgress=19</c>（只许追加）→ 注册表描述符 → 回收表点名 → 工厂委托
/// （自定义纯进度摘要卡——研究页是工作台，组件只报进度，⛔ 不走 ItemGridMode）→
/// VM 计数（读腿零新增：<c>GetResearchTodosAsync</c> 含已完成・<c>LocalItemState.IsDone</c> 现算）→
/// 进度行/空态<b>复用</b> <c>page.research.*</c>（同一句话同一语义）＋去研究页按钮。
/// 范式同 <see cref="DailyStarUiGateTests"/>（片376 的组件门）。
/// </summary>
public sealed class ResearchProgressUiGateTests
{
    private const string StoragePath = "src/StarMark.Core/Widgets/WidgetStorage.cs";
    private const string DescriptorPath = "src/StarMark.Core/Widgets/WidgetDescriptor.cs";
    private const string ReclaimPath = "src/StarMark.Core/Widgets/WidgetReclaimPolicy.cs";
    private const string FactoryPath = "src/StarMark.UI/Services/WidgetContentFactory.cs";
    private const string VmPath = "src/StarMark.UI/ViewModels/ResearchProgressWidgetViewModel.cs";
    private const string HostPath = "src/StarMark.UI/Views/ResearchProgressWidget.xaml.cs";
    private const string HostXamlPath = "src/StarMark.UI/Views/ResearchProgressWidget.xaml";

    /// <summary>本组件 2 新键（组件名＋去研究页按钮），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。
    /// 进度行/空态 ⛔ 不在此列——复用 <c>page.research.*</c>（研究页那句就是这一句，第二主人）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "widget.kind.researchProgress",
        "widget.researchprogress.open",
    ];

    // ────────── 节 A：wire 值只许追加＋注册表/回收表点名 ──────────

    [Fact]
    public void ResearchProgressKind_IsAppendedAsWire19_AndNamedInBothTables()
    {
        Assert.Equal(19, (int)WidgetKind.ResearchProgress);
        Assert.True(WidgetRegistry.Default.TryGet(WidgetKind.ResearchProgress, out var d), "注册表里没有 ResearchProgress 的描述符");
        Assert.Equal("widget.kind.researchProgress", d.TitleKey);
        // 回收表必须点名且落 Reclaimable（只读进度从库现算、无 per-instance 状态——widgets.json 零新字段）；
        // 「每一类都点名」由形状闸门 TheVerdictTableNamesEveryKind 兜底，这里钉它点的是哪一档
        var verdict = MethodBody(Code(ReadRepoFile(ReclaimPath)), "public static WidgetReclaimVerdict Verdict(WidgetKind kind)");
        Assert.Contains("WidgetKind.ResearchProgress => WidgetReclaimVerdict.Reclaimable,", verdict);
        // 枚举档真带着 19（防止两处漂移：测试常量与源码各写一份）
        Assert.Contains("ResearchProgress = 19,", Code(ReadRepoFile(StoragePath)));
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
        Assert.True(UiStrings.TryGet("widget.kind.researchProgress", out var name));
        Assert.DoesNotContain("格", name.Zh);
    }

    // ────────── 节 C：工厂/VM/宿主三处接线 ──────────

    [Fact]
    public void Factory_RegistersTheProgressSummaryControl()
    {
        var factory = Code(ReadRepoFile(FactoryPath));
        // 纯进度摘要卡：自定义控件（研究页是工作台，组件只报进度），⛔ 不走格族/ItemGridMode
        Assert.Contains("factory.Register(WidgetKind.ResearchProgress, w => new ResearchProgressWidget(w));", factory);
    }

    [Fact]
    public void ViewModel_CountsThroughTheEngineReadSurfaceWithoutNewLegs()
    {
        var vm = Code(ReadRepoFile(VmPath));
        // 读面＝研究页那条引擎腿（含已完成——「队列进度要数『研究过了』的」，P-312 拍板），零新读腿
        var load = MethodBody(vm, "public async Task LoadAsync()");
        Assert.Contains("GetResearchTodosAsync(CancellationToken.None)", load);
        Assert.Contains("todos.Count(LocalItemState.IsDone)", load);
        // VM 里 ⛔ 自己写查询（新读腿＝第二份真值，与浏览/研究页漂移）
        Assert.DoesNotContain("SELECT", vm);
        // 进度行/空态复用研究页那两颗（同一句话同一语义——键＋实参交宿主重贴，⛔ 成品字）
        Assert.Matches(new Regex(@"ProgressLine => LocMessage\.Of\(""page\.research\.progress"""), vm);
        Assert.Matches(new Regex(@"EmptyState => LocMessage\.Of\(""page\.research\.empty""\)"), vm);
    }

    [Fact]
    public void Host_PastesTheCardAndSummonsTheResearchPage()
    {
        var host = Code(ReadRepoFile(HostPath));

        // 宿主 ctor：整卡重贴挂 Locale.Changed（显示串是现算读出口，换语言重贴即换好）、卸载退订
        Assert.Contains("Locale.Changed += PasteCard;", host);
        Assert.Contains("ViewModel.Dispose(); Locale.Changed -= PasteCard;", host);
        // 去研究页＝唤起主窗并落在研究页：Present 先把主窗带回眼前（组件窗在主窗之外），
        // 再 NavigateTo 走侧栏同一条路由——组件不自己渲染工作台
        var open = MethodBody(host, "private void Open_Click(object sender, RoutedEventArgs e)");
        Assert.Contains("App.MainWindow?.Present(false);", open);
        Assert.Contains("App.MainWindow?.NavigateTo(\"research\");", open);

        // 标记：进度条那颗控件在（Value 由 code-behind 按计数现摆——两颗数不是静态键挂得住的）
        var xaml = ReadRepoFile(HostXamlPath);
        Assert.Contains("<ProgressBar x:Name=\"QueueBar\"", xaml);
    }

    // ────────── 节 D：一颗键一个主人 ──────────
    // 两把尺（闹钟门先例）：.cs 问的键量 .cs 语料（表自己不算——否则「这一行没人问」会被表里那一行
    // 自己满足＝仪器骗人，规则 #95/#102）；XAML 问的键量那一颗 XAML 文件（语料只收 .cs，量不到它）。
    // page.research.* 是共享键（研究页＋本组件各问一次），对账在 ResearchPageUiGate 那侧（恰两次）。

    [Fact]
    public void CodeAskedKeys_AskedExactlyOnceInTheSourceCorpus()
    {
        var corpus = string.Join("\n", ReadRepoUnder("src")
            .Where(f => !f.RelativePath.EndsWith("UiStrings.cs", StringComparison.Ordinal))
            .Select(f => f.Text));
        foreach (var key in new[]
                 {
                     "widget.kind.researchProgress", // WidgetDescriptor 描述符行
                 })
            Assert.Equal(1, Count(corpus, "\"" + key + "\""));
    }

    [Fact]
    public void XamlAskedKeys_AskedExactlyOnceInTheWidgetMarkup()
    {
        var xaml = ReadRepoFile(HostXamlPath);
        foreach (var key in new[] { "widget.researchprogress.open" })
            Assert.Equal(1, Count(xaml, "\"" + key + "\""));
    }
}
