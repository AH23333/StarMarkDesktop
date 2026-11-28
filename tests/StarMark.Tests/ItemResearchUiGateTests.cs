#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片303·P-312 第二刀（⑦研究队列·star 卡入队入口）的接线门：
/// 右键菜单项、判据（只有真入库的 star 行）、动作链（取 star→入队→全局通知栏回执）与词面三语
/// ——范式同 <see cref="StarAutoTagUiGateTests"/>（片301 的自动标签卡门）。
/// </summary>
public sealed class ItemResearchUiGateTests
{
    private const string ItemCardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string ItemCardCs = "src/StarMark.UI/Controls/ItemCard.xaml.cs";
    private const string VmPath = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string ActionsPath = "src/StarMark.UI/Helpers/ItemResearchActions.cs";
    private const string MainWindowStatusPath = "src/StarMark.UI/MainWindow.Status.cs";

    /// <summary>研究队列入队一族 4 键（入口 1＋回执 3），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "card.menu.toResearch",
        "card.research.queued",
        "card.research.alreadyQueued",
        "card.research.failed",
    ];

    private static string XamlOf(string rel)
        => Regex.Replace(ReadRepoFile(rel), "<!--.*?-->", " ", RegexOptions.Singleline);

    // ────────── 节 A：词面三语 ──────────

    [Fact]
    public void FamilyKeys_AllInTableInThreeLanguages_WithPlaceholders()
    {
        foreach (var key in FamilyKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
        // 带参回执占位必须三语齐全，缺 {0}＝那一句念出来只剩前半句
        Assert.Contains("{0}", UiStrings.TryGet("card.research.queued", out var queued) ? queued.Zh : "");
        Assert.Contains("{0}", UiStrings.TryGet("card.research.alreadyQueued", out var already) ? already.Zh : "");
        Assert.Contains("{0}", UiStrings.TryGet("card.research.queued", out var queuedEn) ? queuedEn.En : "");
        Assert.Contains("{0}", UiStrings.TryGet("card.research.alreadyQueued", out var alreadyEn) ? alreadyEn.En : "");
    }

    // ────────── 节 B：卡面接线 ──────────

    [Fact]
    public void Xaml_MenuItemWired_KeyOnly_NoScreenLiteral()
    {
        var xaml = XamlOf(ItemCardXaml);
        Assert.Contains("local:LocText.Key=\"card.menu.toResearch\"", xaml);
        Assert.Contains("Click=\"Menu_EnqueueResearch\"", xaml);
        Assert.Contains("Visibility=\"{x:Bind ViewModel.CanEnqueueResearch, Mode=OneWay, Converter={StaticResource BoolToVis}}\"", xaml);
        // 屏幕字面量禁令：入口只挂键，⛔ 把成品字写死在标记里（抹注释后那行仍不许出现）
        Assert.DoesNotContain("加入研究队列", xaml);

        var cs = Code(ReadRepoFile(ItemCardCs));
        Assert.Contains("ItemResearchActions.EnqueueAsync", cs);      // handler 只转发，业务不进 code-behind
    }

    // ────────── 节 C：判据与动作链 ──────────

    [Fact]
    public void VM_CanEnqueueResearch_OnlyRealStarRows()
    {
        var vm = Code(ReadRepoFile(VmPath));
        // 判据逐字：真入库（Id>0）＋star 类型＋非启动器模式——虚拟行（热榜候选）入队会把没落库的候选当 star 研究一遍
        Assert.Contains("public bool CanEnqueueResearch => Id > 0 && Type == ItemType.GitHubStar && !IsLauncherMode;", vm);
    }

    [Fact]
    public void Action_ChainIsGetStar_Enqueue_GlobalNotice()
    {
        var action = Code(ReadRepoFile(ActionsPath));
        // 链路三环：真入库的 star（GetByIdAsync）→ 服务入队（幂等在服务层）→ 主窗全局通知栏（跨页面复用的卡只有全局行永远可见）
        Assert.Contains("GetByIdAsync(vm.Id, CancellationToken.None)", action);
        Assert.Contains("ResearchQueueService>()", action);
        Assert.Contains(".EnqueueAsync(star)", action);
        Assert.Contains("ShowResearchNotice(", action);
        // 三种回执各自的键都要有人问（回执键由 Action 消费，入口键 card.menu.toResearch 由卡面 XAML 消费——
        // 分工在 Xaml_MenuItemWired 一例里断言，这里只点名回执三键）
        string[] receiptKeys = ["card.research.queued", "card.research.alreadyQueued", "card.research.failed"];
        foreach (var key in receiptKeys)
            Assert.Contains(Quoted(key), action);
        // 护栏再问一次判据：入口将来多一条（快捷键/命令面板），判据不许少一道
        Assert.Contains("vm.Id <= 0 || vm.Type != ItemType.GitHubStar", action);
    }

    [Fact]
    public void MainWindow_NoticeEntrance_IsPublicThinWrapper()
    {
        var status = Code(ReadRepoFile(MainWindowStatusPath));
        Assert.Contains("public void ShowResearchNotice(InfoBarSeverity severity, LocMessage title, int autoCloseMs)", status);
        // 薄包装：内容照旧走 ShowInfoBar（「键＋实参进注册项」的纪律在那一条路上，这里不另开第二条）
        Assert.Contains("=> ShowInfoBar(severity, title, null, autoCloseMs);", status);
    }

    private static string Quoted(string text) => "\"" + text + "\"";
}
