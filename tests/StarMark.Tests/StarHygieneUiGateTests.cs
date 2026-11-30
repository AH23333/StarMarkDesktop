#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片324·P-319 第二刀（读出面）的词门：设置页「Star 卫生体检」那一卡的屏幕字只许住在<b>文案表</b>里
/// ——照 <c>StarHealthUiGateTests</c> 的骨架，同一颗范式的下一位住户。
/// <para>数失败的句子<b>刻意复用</b>巡检卡的 <c>staleCountFailed</c>（同一句话、同一语义，
/// 分家就是两颗各自会改坏的口径）——本档反向钉死这颗复用：体检族 ⛔ 另立 CountFailed。</para>
/// <para>片326·第四刀（重叠提示界面出面）追加钉死三件事：<b>滤噪</b>（hacktoberfest 黑名单住 VM 界面侧，
/// 引擎中立不裁 key——片325 钉过，名单塞回引擎就是改裁决）；<b>定序</b>（簇大小降序、同大小 key 字母序——
/// 引擎不排序，序住界面）；<b>折行</b>（多行走 common.rawValue＋LocLines 那道门，照拖放回执先例，
/// ⛔ 另立透传折行键——那颗 "{0}" 骨架全仓只有一颗）。</para>
/// <para>片327·第五刀（重复清理报告＋一键清理）把片324「只报数不处置」的反钉按新裁决<b>重钉</b>：
/// 那一卡现在有一颗清理入口按钮——用户拍板「报告＋一键清理・每对人工选」「一次列表全呈上」。
/// 新口径：<b>⭕ 恰一颗入口按钮</b>（有候选才显示）＋<b>⛔ 一键全清</b>（候选对必须逐对过
/// <c>RadioButton</c> 勾选，未勾＝不动）；执行只有一条腿（<c>GitHubClient.SetStarredAsync</c> 取消 star）；
/// <b>单对失败不带走整批</b>；unstar 后<b>本地行不动</b>（巡检闭环收尾，会话内名单只垫报告）。</para>
/// </summary>
public sealed class StarHygieneUiGateTests
{
    private const string SettingsVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.StarHygiene.cs";
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string CodeBehind = "src/StarMark.UI/Views/SettingsPage.xaml.cs";
    private const string MergeDialog = "src/StarMark.UI/Helpers/StarMergeCleanDialog.cs";

    /// <summary>体检卡状态行一族 4 颗（卡名＋归并读数＋重叠 topic 行＋重叠语言行），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] StatusKeys =
    [
        "settings.extend.starHygieneTitle", "settings.extend.starHygieneCount",
        "settings.extend.starOverlapTopic", "settings.extend.starOverlapLanguage",
    ];

    /// <summary>重复清理那一弹的族键 8 颗（片327·第五刀：入口＋弹窗标题/正文/三选两键/跳过/主键/回执），逐颗点名。</summary>
    private static readonly string[] MergeCleanKeys =
    [
        "settings.extend.mergeCleanOpen", "settings.extend.mergeCleanTitle", "settings.extend.mergeCleanBody",
        "settings.extend.mergeKeepFork", "settings.extend.mergeKeepUpstream", "settings.extend.mergeSkip",
        "settings.extend.mergeCleanGo", "settings.extend.mergeCleanDone",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string XamlOf(string rel) => ReadRepoFile(rel);

    [Fact]
    public void SettingsCardKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in StatusKeys.Concat(MergeCleanKeys))
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    [Fact]
    public void SettingsCard_XamlWiring_BindingsMatchViewModel_ExactlyOneCleanEntryButton()
    {
        var xaml = XamlOf(SettingsXaml);
        // 卡名走 i18n:LocText.Key；三行读数/按钮的可见性归绑定，⛔ 在 XAML 里写死任何读数
        Assert.Contains("i18n:LocText.Key=\"settings.extend.starHygieneTitle\"", xaml);
        Assert.Contains("ViewModel.HasStarHygieneNotice", xaml);
        Assert.Contains("ViewModel.HasStarOverlapNotice", xaml);
        Assert.DoesNotContain("starHygieneCount\"", xaml);   // 读数从 VM 的 SetMessage 来，XAML 里没有这颗键
        // 卡块有界截取（title 起到第一颗闭合 Border 止——卡内无嵌套 Border），不连累后面卡片的按钮。
        var start = xaml.IndexOf("starHygieneTitle", System.StringComparison.Ordinal);
        Assert.True(start >= 0, "XAML 里找不到体检卡标题键");
        var end = xaml.IndexOf("</Border>", start, System.StringComparison.Ordinal);
        Assert.True(end > start, "体检卡的闭合 Border 找不到");
        var card = xaml.Substring(start, end - start);
        // 片327 新裁决：⭕ 恰一颗清理入口按钮（i18n 贴词＋Command＋可见性三条绑线都在），
        // ⛔ 第二颗按钮（一键全清/批量直清的长进来处）——「每对人工选」的入口只此一个。
        Assert.Contains("<Button", card);
        Assert.Equal(1, card.Split(new[] { "<Button" }, System.StringSplitOptions.None).Length - 1);
        Assert.Contains("i18n:LocText.Key=\"settings.extend.mergeCleanOpen\"", card);
        Assert.Contains("ViewModel.CleanStarMergesCommand", card);
        Assert.Contains("ViewModel.HasMergePairs", card);
        // VM 侧同一颗裁决的另一半：恰一条命令（多了就是「另一条没走弹窗的腿」——绕过逐对选择直动 GitHub）。
        // 片328：attribute 长出了 AllowConcurrentExecutions——真机走查抓到的 UX 缺陷修复
        // （弹窗被主窗盖住后命令挂在 await ShowAsync 上，默认 CanExecute=false 把按钮灰死锁，
        // CenteredDialog「置顶已有窗口」的找回通道被灰挡死）；重入那一发被 dedupe 顶回并返回
        // Cancelled ⇒ 干净退出，命令仍只此一条。
        var vm = CodeOf(SettingsVm);
        Assert.Equal(1, vm.Split(new[] { "[RelayCommand" }, System.StringSplitOptions.None).Length - 1);
        Assert.Contains("[RelayCommand(AllowConcurrentExecutions = true)]", vm);
    }

    [Fact]
    public void SettingsCard_ViewModelAsksTheKeys_CountFailedIsReusedNotDuplicated()
    {
        var vm = CodeOf(SettingsVm);
        foreach (var key in StatusKeys.Where(k => k != "settings.extend.starHygieneTitle"))
            Assert.Contains(Quoted(key), vm);
        // 数失败的句子复用巡检卡那颗：同一句话、同一语义。反向钉——体检族另立 CountFailed 就是分家。
        Assert.Contains(Quoted("settings.extend.staleCountFailed"), vm);
        Assert.False(UiStrings.All.Any(e => e.Key == "settings.extend.starHygieneCountFailed"),
            "数失败那颗刻意复用 staleCountFailed，体检族⛔ 另立一颗");
        // 判据归 policy：VM 只数 findings.Count，不另写解析/判据（第二份会各自改坏的口径）
        Assert.Contains("StarHygienePolicy.FindForkMergesFromJson(rows)", vm);
        Assert.Contains("StarHygienePolicy.FindOverlapsFromJson(rows)", vm);
        // 进设置页现读（fire-and-forget，不挡页面出来）——主 VM 挂的那一拍
        Assert.Contains("_ = RefreshStarHygieneAsync();", CodeOf("src/StarMark.UI/ViewModels/SettingsPageViewModel.cs"));
    }

    [Fact]
    public void SettingsCard_StatusLines_AreAppliedThroughTheSetMessageDoor()
    {
        // VM 交「键＋读数」，必须过 LocText.SetMessage 那颗门才跟语言走（换语言重贴也在那条门里）
        // ——⛔ 绑成品串，也⛔ 只有 x:Name 没人贴（片298 巡检卡漏的那半截，本档同族先例钉死）。
        var codeBehind = CodeOf(CodeBehind);
        Assert.Contains("LocText.SetMessage(StarHygieneStatusText, ViewModel.StarHygieneStatus)", codeBehind);
        Assert.Contains("LocText.SetMessage(StarOverlapStatusText, ViewModel.StarOverlapStatus)", codeBehind);
    }

    /// <summary>
    /// 片326·第四刀的三颗界面裁决逐颗钉死（全住 VM 源码这一侧——测试工程⛔ 引用 UI，
    /// 这些是界面裁量不是引擎判据，引擎那侧一颗都不动）：
    /// 滤噪（hacktoberfest 黑名单在场）、定序（大小降序＋同大小字母序）、折行（common.rawValue 复用，反钉另立）。
    /// </summary>
    [Fact]
    public void OverlapRows_FilterOrderFold_AllThreeLiveInTheViewModelSide()
    {
        var vm = CodeOf(SettingsVm);
        // 滤噪：黑名单在场（片326 用户拍板——引擎中立，取舍住界面这一侧）
        Assert.Contains("\"hacktoberfest\"", vm);
        // 定序：簇大小降序（堆积越重越靠前）＋同大小 key 字母序（两次进页同一个序）——引擎不排序（片325 钉过）
        Assert.Contains("OrderByDescending(f => f.ItemIds.Count)", vm);
        Assert.Contains("ThenBy(f => f.Key, StringComparer.OrdinalIgnoreCase)", vm);
        // 折行：多行走 common.rawValue（那颗 "{0}" 透传骨架全仓只有一颗）＋LocLines（换行是布局不是语言——规则 #100）
        Assert.Contains(Quoted("common.rawValue"), vm);
        Assert.Contains("new LocLines(lines)", vm);
        // 反钉：⛔ 另立透传折行键——第二颗 "{0}" 就是把同一颗骨架抄了一份
        Assert.False(UiStrings.All.Any(e => e.Key == "settings.extend.starOverlapLines"),
            "多行折法复用 common.rawValue，⛔ 另立一颗透传折行键");
        // 反钉：⛔ 把黑名单塞回引擎——StarHygienePolicy 那一侧不许出现裁 key 的名单
        Assert.DoesNotContain("hacktoberfest", CodeOf("src/StarMark.Abstractions/StarHygiene.cs"));
    }

    /// <summary>
    /// 片327·第五刀（重复清理）的裁决逐颗钉死：<b>一次列表全呈上</b>（每对过 RadioButton 勾选，
    /// ⛔ 一键全清）；默认全跳过（没勾＝一项不动）；执行只有 SetStarredAsync 一条腿；
    /// 单对失败不带走整批（try 在循环内）；本地行不动（巡检闭环收尾）＋会话内名单垫窗口期。
    /// </summary>
    [Fact]
    public void MergeClean_ListAllPairs_EachPairHandPicked_LocalRowsUntouched()
    {
        var dialog = CodeOf(MergeDialog);
        // 一次列表全呈上：候选对逐对 RadioButton 勾选在场——没有勾选控件就没有「每对人工选」
        Assert.Contains("RadioButton", dialog);
        // 承载走 CenteredDialog.ShowContentAsync（去重/主题/Esc 那一套只有一份）＋dedupeKey
        Assert.Contains("CenteredDialog.ShowContentAsync", dialog);
        Assert.Contains("dedupeKey:", dialog);
        // 默认全跳过：没勾＝一项不动；取消/关闭返回 null，调用方据此一项不动
        Assert.Contains("PairChoice.Skip", dialog);
        Assert.Contains("return null", dialog);
        // 反钉：⛔ 一键全清——「全部清理」那颗键不许存在（每对去留必须过人工勾选）
        Assert.False(UiStrings.All.Any(e => e.Key.StartsWith("settings.extend.mergeCleanAll")),
            "每对人工选（片327 拍板），⛔ 另立一颗一键全清键");

        var vm = CodeOf(SettingsVm);
        // 弹窗族键的落点：三选两键＋跳过＋正文住弹窗档；入口键住 XAML；回执住 VM（用户看得见的那一页）
        foreach (var key in new[]
                 {
                     "settings.extend.mergeCleanBody", "settings.extend.mergeKeepFork",
                     "settings.extend.mergeKeepUpstream", "settings.extend.mergeSkip",
                 })
            Assert.Contains(Quoted(key), dialog);
        Assert.Contains(Quoted("settings.extend.mergeCleanDone"), vm);
        // 执行只有一条腿：GitHub 取消 star 走 SetStarredAsync（热榜 Star 同一 API，⛔ 第二条腿）
        Assert.Contains("SetStarredAsync(victim, starred: false", vm);
        // 单对失败不带走整批：失败记账在循环内（failed++ 在场＝那一对记完账继续下一对）
        Assert.Contains("failed++", vm);
        // 会话内过滤名单在场（unstar 完报告立即干净的那层垫）；取消一项不动
        Assert.Contains("_mergeUnstarredNames", vm);
        Assert.Contains("choices is null", vm);
        // 本地行不动（巡检闭环收尾）：清理命令⛔ 任何直接删本地行的腿——删了就绕过「已取消星」分型，
        // 下轮同步前那条行成了说不清来路的洞
        Assert.DoesNotContain("DeleteBySourceIdAsync", vm);
        Assert.DoesNotContain("DeleteProbedStaleStarsAsync", vm);
        Assert.DoesNotContain("DeleteLocalItemAsync", vm);
    }

    private static string Quoted(string text) => "\"" + text + "\"";
}
