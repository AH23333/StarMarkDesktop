#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片351·P-312 第三刀（⑦研究队列·视图那一刀）的接线门：
/// 侧栏入口（<c>NavResearchItem</c>·常驻）→ <c>NavigateToPage</c> 那张 switch 表加 research 臂
/// → DI（transient·页面族同款）→ VM 读面走引擎刀备好的 <c>GetResearchTodosAsync</c>（含已完成——
/// 「队列进度要数『研究过了』的」）→ 完成/取消走待办家族同一条写路（SetDone＋Upsert，现取库行再写）。
/// 说明表那份由 <see cref="GuideGateTests"/> 按「可导航页数＝说明条数」对总账，这里钉 research 那一行删不掉。
/// 范式同 <see cref="ReleaseWidgetUiGateTests"/>（片350 的组件门）。
/// </summary>
public sealed class ResearchPageUiGateTests
{
    private const string NavCode = "src/StarMark.UI/MainWindow.Nav.cs";
    private const string NavXaml = "src/StarMark.UI/MainWindow.xaml";
    private const string PaletteCode = "src/StarMark.UI/MainWindow.CommandPalette.cs";
    private const string AppDi = "src/StarMark.UI/App.xaml.cs";
    private const string GuideTable = "src/StarMark.Core/Guide/PageGuides.cs";
    private const string VmPath = "src/StarMark.UI/ViewModels/ResearchPageViewModel.cs";
    private const string PageXaml = "src/StarMark.UI/Views/ResearchPage.xaml";
    private const string PageCode = "src/StarMark.UI/Views/ResearchPage.xaml.cs";

    /// <summary>本刀新语料 2 键（空态＋进度行），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。
    /// <c>nav.research</c> 是共享键（侧栏＋命令面板＋面板路由三处问），不进「恰好问一次」那格。</summary>
    private static readonly string[] FamilyKeys =
    [
        "page.research.empty",
        "page.research.progress",
    ];

    // ────────── 节 A：入口三接线＋说明行 ──────────

    [Fact]
    public void ResearchPageIsReachableFromSidebarPaletteAndGuide()
    {
        var xaml = ReadRepoFile(NavXaml);
        // 侧栏入口常驻（⛔ 学热榜/RSS 开关藏入口）：键后缀＝Tag＝路由名，三处同一颗字面
        Assert.Contains("NavigationViewItem x:Name=\"NavResearchItem\" i18n:LocText.Key=\"nav.research\" Tag=\"research\"", xaml);

        var nav = Code(ReadRepoFile(NavCode));
        Assert.Contains("\"research\" => typeof(ResearchPage),", nav);

        var palette = Code(ReadRepoFile(PaletteCode));
        Assert.Contains("case \"nav.research\": NavigateTo(\"research\"); break;", palette);

        var di = Code(ReadRepoFile(AppDi));
        Assert.Contains("services.AddTransient<ResearchPageViewModel>();", di);

        // 说明表那一行（GuideGate 按总数对账；这里钉 research 行本身——两头同时删才不红的形状不许发生）
        var guides = Code(ReadRepoFile(GuideTable));
        Assert.Contains("(\"research\", \"guide.page.research\", new[] { \"guide.page.research.1\", \"guide.page.research.2\" })", guides);
    }

    // ────────── 节 B：词面三语 ──────────

    [Fact]
    public void FamilyKeys_AllInTableInThreeLanguages()
    {
        var keys = FamilyKeys.Append("nav.research");
        foreach (var key in keys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
            // 英文列 ⛔ 混进汉字（「没翻」看着像翻了＝坑表 #526 那一族）
            Assert.Empty(Regex.Matches(entry.En, @"[\u4e00-\u9fff]"));
        }
        // ja 术语统一「研究キュー」（card.menu.toResearch 同族，片351 拍板）
        Assert.EndsWith("研究キュー", UiStrings.TryGet("nav.research", out var nav) ? nav.Ja : "");
        // 进度行两颗占位都在（少一颗＝运行期念出「{1}」原文）
        Assert.True(UiStrings.TryGet("page.research.progress", out var progress));
        Assert.Contains("{0}", progress.Zh, System.StringComparison.Ordinal);
        Assert.Contains("{1}", progress.Zh, System.StringComparison.Ordinal);
    }

    // ────────── 节 C：页面三接线（ctor 取 VM・导航拍刷新・摘订阅） ──────────

    [Fact]
    public void ThePageFollowsThePageFamilyShape()
    {
        var page = Code(ReadRepoFile(PageCode));
        // ctor 取 VM（DI transient——页面族同款），不是自己 new
        Assert.Contains("App.Services.GetRequiredService<ResearchPageViewModel>();", page);
        // 每次进页现读：入队入口长在别的页，按导航拍刷新是页面族的既有形状（活动页同款）
        var to = MethodBody(page, "protected override void OnNavigatedTo(NavigationEventArgs e)");
        Assert.Contains("ViewModel.LoadCommand.Execute(null);", to);
        // 离页摘订阅（⛔ 让 PropertyChanged 挂在已离页的实例上——页面族同款收尾）
        var from = MethodBody(page, "protected override void OnNavigatedFrom(NavigationEventArgs e)");
        Assert.Contains("ViewModel.PropertyChanged -= OnEmptyHintChanged;", from);
        Assert.Contains("ViewModel.PropertyChanged -= OnProgressChanged;", from);
        // 两条行内动作都交回 VM/Helper：勾选→Toggle，链接→OpenUriAndReport（异常兜底与回执统一在那一侧）
        var toggle = MethodBody(page, "private void Toggle_Click(object sender, RoutedEventArgs e)");
        Assert.Contains("ViewModel.ToggleCommand.ExecuteAsync(row)", toggle);
        var link = MethodBody(page, "private void RowLink_Click(object sender, RoutedEventArgs e)");
        Assert.Contains("ItemCardActions.OpenUriAndReport(uri);", link);
        // 空态/进度「没话了」也走 SetMessage 那颗门（换语言重贴名单才摘得干净）
        Assert.Contains("LocText.SetMessage(EmptyHintText, ViewModel.EmptyHint)", page);
        Assert.Contains("LocText.SetMessage(ProgressText, ViewModel.ProgressLine)", page);

        var xaml = ReadRepoFile(PageXaml);
        Assert.Contains("ItemsSource=\"{x:Bind ViewModel.Queue, Mode=OneWay}\"", xaml);
        // 勾选框单向：视觉翻在点击那一拍，真值等库写完再回填（⛔ 双向把库外状态当真值）
        Assert.Contains("IsChecked=\"{x:Bind IsDone, Mode=OneWay}\"", xaml);
    }

    // ────────── 节 D：VM 读写两路（读面含已完成・写路现取整行） ──────────

    [Fact]
    public void TheViewModelReadsTheEngineSurfaceAndWritesThroughTheTodoPath()
    {
        var vm = Code(ReadRepoFile(VmPath));
        // 读面＝引擎刀唯一读出（含已完成——进度行数的是「研究过了」的颗数）
        var load = MethodBody(vm, "private async Task LoadAsync()");
        Assert.Contains("GetResearchTodosAsync(CancellationToken.None)", load);
        // 空队列不念进度行（0/0 叠空态＝同一件事说两遍）
        var progress = MethodBody(vm, "private void UpdateProgress()");
        Assert.Contains("Queue.Count == 0", progress);
        Assert.Contains("LocMessage.Of(\"page.research.progress\"", progress);

        // 写路径＝待办家族同一条（TodoWidget.ToggleAsync 同款）：现取库行→SetDone→Upsert；
        // ⛔ 按页面影子整行写回（会把别处对同一行的改动盖掉）
        var toggle = MethodBody(vm, "public async Task ToggleAsync(ResearchRowViewModel row)");
        Assert.Contains("GetByIdAsync(row.Id, CancellationToken.None)", toggle);
        Assert.Contains("LocalItemState.SetDone(todo, !row.IsDone);", toggle);
        Assert.Contains("UpsertLocalItemAsync(todo, CancellationToken.None)", toggle);
        // Upsert 默认 activity=null＝不记活动（研究页的自读自写不是「活动」，与待办组件同口径）
        Assert.DoesNotContain("activity:", toggle);
        // 失败那拍重装载：勾选框视觉已翻，装载是拽回库真值的唯一办法
        Assert.Contains("await LoadAsync();", toggle);
    }

    // ────────── 节 E：一颗键一个主人，共享有几处就问几处（语料里恰两次，表自己不算） ──────────

    [Fact]
    public void FamilyKeys_AreSharedByThePageAndTheProgressWidgetInTheCorpus()
    {
        // 语料⛔ 把表自己算进来（否则「这一行没人问」会被表里那一行自己满足＝仪器骗人，规则 #95/#102）。
        // 片351 立门时恰一次（只有研究页问）；片377·P-331 起是共享键——研究队列进度组件
        // （ResearchProgressWidgetViewModel）复用同一句（同一句话同一语义，组件是第二主人，
        // 同 nav.research 三处问的先例）⇒ 每颗恰两次。
        var corpus = string.Join("\n", ReadRepoUnder("src")
            .Where(f => !f.RelativePath.EndsWith("UiStrings.cs", StringComparison.Ordinal))
            .Select(f => f.Text));
        foreach (var key in FamilyKeys)
            Assert.Equal(2, Count(corpus, "\"" + key + "\""));
    }
}
