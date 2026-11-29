#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片324·P-319 第二刀（读出面）的词门：设置页「Star 卫生体检」那一卡的屏幕字只许住在<b>文案表</b>里
/// ——照 <c>StarHealthUiGateTests</c> 的骨架，同一颗范式的下一位住户。
/// <para>两颗裁决一并钉死：<b>只报数不处置</b>（这一卡没有按钮——归并候选的处置是后续刀与用户的裁决）；
/// 数失败的句子<b>刻意复用</b>巡检卡的 <c>staleCountFailed</c>（同一句话、同一语义，
/// 分家就是两颗各自会改坏的口径）——本档反向钉死这颗复用：体检族 ⛔ 另立 CountFailed。</para>
/// <para>片326·第四刀（重叠提示界面出面）追加钉死三件事：<b>滤噪</b>（hacktoberfest 黑名单住 VM 界面侧，
/// 引擎中立不裁 key——片325 钉过，名单塞回引擎就是改裁决）；<b>定序</b>（簇大小降序、同大小 key 字母序——
/// 引擎不排序，序住界面）；<b>折行</b>（多行走 common.rawValue＋LocLines 那道门，照拖放回执先例，
/// ⛔ 另立透传折行键——那颗 "{0}" 骨架全仓只有一颗）。</para>
/// </summary>
public sealed class StarHygieneUiGateTests
{
    private const string SettingsVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.StarHygiene.cs";
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string CodeBehind = "src/StarMark.UI/Views/SettingsPage.xaml.cs";

    /// <summary>体检卡一族 4 颗（卡名＋归并读数＋重叠 topic 行＋重叠语言行），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] SettingsKeys =
    [
        "settings.extend.starHygieneTitle", "settings.extend.starHygieneCount",
        "settings.extend.starOverlapTopic", "settings.extend.starOverlapLanguage",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string XamlOf(string rel) => ReadRepoFile(rel);

    [Fact]
    public void SettingsCardKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in SettingsKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    [Fact]
    public void SettingsCard_XamlWiring_BindingsMatchViewModel_NoActionButtons()
    {
        var xaml = XamlOf(SettingsXaml);
        // 卡名走 i18n:LocText.Key；两行读数的可见性归绑定，⛔ 在 XAML 里写死任何读数
        Assert.Contains("i18n:LocText.Key=\"settings.extend.starHygieneTitle\"", xaml);
        Assert.Contains("ViewModel.HasStarHygieneNotice", xaml);
        Assert.Contains("ViewModel.HasStarOverlapNotice", xaml);
        Assert.DoesNotContain("starHygieneCount\"", xaml);   // 读数从 VM 的 SetMessage 来，XAML 里没有这颗键
        // 只报数不处置（第二刀裁决）：体检卡那块 Border 里没有按钮——「归并」的处置是后续刀与用户的裁决。
        // 卡块有界截取（title 起到第一颗闭合 Border 止——卡内无嵌套 Border），不连累后面卡片的按钮。
        var start = xaml.IndexOf("starHygieneTitle", System.StringComparison.Ordinal);
        Assert.True(start >= 0, "XAML 里找不到体检卡标题键");
        var end = xaml.IndexOf("</Border>", start, System.StringComparison.Ordinal);
        Assert.True(end > start, "体检卡的闭合 Border 找不到");
        Assert.DoesNotContain("<Button", xaml.Substring(start, end - start));
        // VM 侧同一颗裁决：体检分部里没有命令
        Assert.DoesNotContain("[RelayCommand]", CodeOf(SettingsVm));
    }

    [Fact]
    public void SettingsCard_ViewModelAsksTheKeys_CountFailedIsReusedNotDuplicated()
    {
        var vm = CodeOf(SettingsVm);
        foreach (var key in SettingsKeys.Where(k => k != "settings.extend.starHygieneTitle"))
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

    private static string Quoted(string text) => "\"" + text + "\"";
}
