#nullable enable
using System.Text.RegularExpressions;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片374·P-328 第二刀（㉛「对比研究」）的接线门：卡片菜单 toggle → 选择篮
/// （<c>MainViewModel.Compare</c> 唯一一份）→ 工具栏「对比」→ 并排对比卡
/// （<c>CenteredDialog</c> 宿主，⛔ ContentDialog）。
/// 范式同 <see cref="LicenseGateTests"/>（SourceGate 罩，测试工程 ⛔ 引用 StarMark.UI）；
/// 行为面（三态/上限/顺序）由 <see cref="CompareBasketTests"/> 真单测罩——本门只钉接线与分层。
/// </summary>
public sealed class CompareGateTests
{
    private const string BasketCs = "src/StarMark.Abstractions/CompareBasket.cs";
    private const string MainVmCs = "src/StarMark.UI/ViewModels/MainViewModel.cs";
    private const string ActionsCs = "src/StarMark.UI/Helpers/CompareActions.cs";
    private const string CardVmCs = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string ItemCardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string ItemCardCs = "src/StarMark.UI/Controls/ItemCard.xaml.cs";
    private const string MainXaml = "src/StarMark.UI/MainWindow.xaml";
    private const string MainCs = "src/StarMark.UI/MainWindow.xaml.cs";
    private const string MainSearchCs = "src/StarMark.UI/MainWindow.Search.cs";
    private const string StatusCs = "src/StarMark.UI/MainWindow.Status.cs";
    private const string Table = "src/StarMark.Abstractions/I18n/UiStrings.cs";

    // ────────── 节 A：篮住 Abstractions＋选择态唯一一份 ──────────

    [Fact]
    public void Basket_PureLogic_CapAndTriStateLiveInAbstractions()
    {
        var basket = Code(ReadRepoFile(BasketCs));
        // 上限常量＋三态枚举：选型场景「两三候选带一颗备胎」；Full 是「拒绝」不是「假装成功」
        Assert.Contains("public const int MaxEntries = 4;", basket);
        Assert.Contains("if (_ids.Count >= MaxEntries) return CompareToggleResult.Full;", basket);
        // 纯逻辑（Abstractions）：UI 类型零引用——把篮搬进 UI 层当场红（篮要 UI 外可测）
        Assert.DoesNotContain("Microsoft.UI", basket);
    }

    [Fact]
    public void MainViewModel_HoldsTheOnlySelectionState_AndRaisesOnlyThroughMethods()
    {
        var vm = Code(ReadRepoFile(MainVmCs));
        // 唯一一份选择态（对比面/菜单/工具栏都读它，⛔ 各存一份）
        Assert.Contains("public CompareBasket Compare { get; } = new();", vm);
        // 事件只能在声明类内触发 → 三个包装方法出口（Toggle/Remove/Clear），事件恰发三次
        Assert.Contains("public event Action? CompareSelectionChanged;", vm);
        Assert.Equal(3, Count(vm, "CompareSelectionChanged?.Invoke();"));
        // 空转护栏：不在篮的移除/空篮的清空不空发事件
        var remove = MethodBody(vm, "public void RemoveCompare");
        Assert.Contains("if (!Compare.Contains(id)) return;", remove);
        var clear = MethodBody(vm, "public void ClearCompare");
        Assert.Contains("if (Compare.Count == 0) return;", clear);
    }

    // ────────── 节 B：卡片菜单接线（Opening 现贴 toggle 字＋Click 转发） ──────────

    [Fact]
    public void CardMenu_CompareItem_GatedByCanCompare_TextAppliedOnOpening()
    {
        var xaml = ReadRepoFile(ItemCardXaml);
        // 菜单项在场：具名（Opening 里贴字要点名）＋判据绑 CanCompare＋Click 转发
        Assert.Contains("x:Name=\"CompareMenuItem\"", xaml);
        Assert.Contains("Click=\"Menu_Compare\"", xaml);
        Assert.Contains("x:Bind ViewModel.CanCompare", xaml);
        // Flyout 开场钩子：toggle 字在开菜单那一刻按在篮状态现贴
        Assert.Contains("Opening=\"MenuFlyout_Opening\"", xaml);

        var cs = Code(ReadRepoFile(ItemCardCs));
        // 现贴的两颗键都在 Opening 那一拍里（静态字＝「现在点会发生什么」不可发现）
        var opening = MethodBody(cs, "private void MenuFlyout_Opening");
        Assert.Contains("\"compare.remove\"", opening);
        Assert.Contains("\"compare.add\"", opening);
        // 在篮判据读的是篮本体（MainViewModel 那一份），⛔ 在卡片 VM 上养镜像
        Assert.Contains("Compare.Contains(vm.Id)", opening);
        // Click 只转发：业务与回执全在 CompareActions（自包含规矩）
        Assert.Contains("Helpers.CompareActions.Toggle(vm)", cs);
    }

    [Fact]
    public void CardViewModel_CanCompare_MirrorsTheResearchFamilyGate()
    {
        var vm = Code(ReadRepoFile(CardVmCs));
        // 判据镜像 CanEnqueueResearch/CanBookmarkIssues 一族：只认真入库的 GitHub star 行
        Assert.Contains("public bool CanCompare => Id > 0 && Type == ItemType.GitHubStar && !IsLauncherMode", vm);
    }

    // ────────── 节 C：工具栏接线（双键字面随在篮数走＋订阅） ──────────

    [Fact]
    public void Toolbar_CompareButton_CarriesClickToolTipAndNameKey()
    {
        var xaml = ReadRepoFile(MainXaml);
        Assert.Contains("x:Name=\"CompareButton\"", xaml);
        Assert.Contains("Click=\"CompareButton_Click\"", xaml);
        Assert.Contains("i18n:LocText.ToolTipKey=\"compare.tip\"", xaml);
        Assert.Contains("i18n:LocText.NameKey=\"top.compareLabel\"", xaml);
    }

    [Fact]
    public void Toolbar_LabelFollowsBasketCount_FileKindDualKeyPattern()
    {
        var refresh = MethodBody(Code(ReadRepoFile(MainSearchCs)), "private void RefreshCompareButton");
        // 双键（FileKindButton 先例 kind.button/kind.buttonCount）：0→「对比」、>0→「对比 · (N)」
        Assert.Contains("\"compare.button\"", refresh);
        Assert.Contains("\"compare.buttonCount\"", refresh);
        Assert.Contains("count", refresh);

        // 主窗构造订阅＋初贴：翻转/移除/清空都经 CompareSelectionChanged 汇到字面这一拍
        var main = Code(ReadRepoFile(MainCs));
        Assert.Contains("ViewModel.CompareSelectionChanged += RefreshCompareButton;", main);
        Assert.Contains("RefreshCompareButton();", main);
    }

    [Fact]
    public void Status_CompareNoticeIsAThinWrapperOverShowInfoBar()
    {
        var body = MethodBody(Code(ReadRepoFile(StatusCs)), "public void ShowCompareNotice");
        // 回执落点＝主窗全局通知栏（卡片跨页面复用，回执必须全局可见）；薄包装纪律同 ShowResearchNotice
        Assert.Contains("ShowInfoBar(severity, title, null, autoCloseMs)", body);
    }

    // ────────── 节 D：对比面结构（CenteredDialog 宿主・dedupe・<2 提示） ──────────

    [Fact]
    public void Dialog_ComparePane_HostedByCenteredDialog_WithDedupeAndButtons()
    {
        var actions = Code(ReadRepoFile(ActionsCs));
        // 宿主＝CenteredDialog（EditNote/issue 收藏先例），⛔ ContentDialog
        Assert.Contains("CenteredDialog.ShowContentAsync", actions);
        Assert.DoesNotContain("ContentDialog", actions);
        // dedupeKey：连点工具栏只开一扇
        Assert.Contains("dedupeKey: \"compare\"", actions);
        // 三颗键的账：标题/hint（<2 项不摆单列「对比卡」）/primary（清空）/cancel（关）
        Assert.Contains("\"compare.title\"", actions);
        Assert.Contains("\"compare.hint\"", actions);
        Assert.Contains("\"compare.clear\"", actions);
        Assert.Contains("\"dialog.close\"", actions);
        // 「清空对比」＝Committed 才清（⛔ 开窗即清）
        Assert.Contains("HostedDialogResult.Committed) main.ClearCompare();", actions);
        // 删库行静默清篮：行没了不摆空列
        Assert.Contains("main.RemoveCompare(id);", actions);
    }

    [Fact]
    public void Actions_ToggleReceipts_ThreeBranchesWithOwnSeverities()
    {
        var toggle = MethodBody(Code(ReadRepoFile(ActionsCs)), "public static void Toggle");
        // 三态回执各配各的 severity：加入=Success（带在篮数）／移出=Informational／满=Warning
        Assert.Contains("InfoBarSeverity.Success", toggle);
        Assert.Contains("InfoBarSeverity.Informational", toggle);
        Assert.Contains("InfoBarSeverity.Warning", toggle);
        Assert.Contains("\"compare.added\"", toggle);
        Assert.Contains("\"compare.removed\"", toggle);
        Assert.Contains("\"compare.full\"", toggle);
        // 护栏同 CanCompare（快捷键/命令面板将来接进来，判据不许少一道）
        Assert.Contains("vm.Id <= 0 || vm.Type != ItemType.GitHubStar", toggle);
        // 回执走全局通知栏那颗公开入口
        Assert.Contains("ShowCompareNotice", toggle);
    }

    // ────────── 节 E：键三语（一颗都不少） ──────────

    [Fact]
    public void CompareKeys_AreTrilingual()
    {
        var table = ReadRepoFile(Table);
        string[] keys =
        {
            "compare.add", "compare.remove", "compare.button", "compare.buttonCount",
            "compare.tip", "compare.title", "compare.added", "compare.removed",
            "compare.full", "compare.hint", "compare.row.language", "compare.row.activity",
            "compare.row.license", "compare.row.stars", "compare.clear", "top.compareLabel",
        };
        foreach (var key in keys)
        {
            var at = table.IndexOf("new Entry(\"" + key + "\",", StringComparison.Ordinal);
            Assert.True(at >= 0, "表里找不到 " + key);
            var end = table.IndexOf("),", at, StringComparison.Ordinal);
            var row = table.Substring(at, end - at + 1);
            Assert.Equal(4, Regex.Matches(row, "\"(?:[^\"\\\\]|\\\\.)*\"").Count);
        }
    }
}
