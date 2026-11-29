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
/// </summary>
public sealed class StarHygieneUiGateTests
{
    private const string SettingsVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.StarHygiene.cs";
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string CodeBehind = "src/StarMark.UI/Views/SettingsPage.xaml.cs";

    /// <summary>体检卡一族 2 颗（卡名＋读数），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] SettingsKeys =
    [
        "settings.extend.starHygieneTitle", "settings.extend.starHygieneCount",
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
        // 卡名走 i18n:LocText.Key；读数行的可见性归绑定，⛔ 在 XAML 里写死任何读数
        Assert.Contains("i18n:LocText.Key=\"settings.extend.starHygieneTitle\"", xaml);
        Assert.Contains("ViewModel.HasStarHygieneNotice", xaml);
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
        // 进设置页现读（fire-and-forget，不挡页面出来）——主 VM 挂的那一拍
        Assert.Contains("_ = RefreshStarHygieneAsync();", CodeOf("src/StarMark.UI/ViewModels/SettingsPageViewModel.cs"));
    }

    [Fact]
    public void SettingsCard_StatusLine_IsAppliedThroughTheSetMessageDoor()
    {
        // VM 交「键＋读数」，必须过 LocText.SetMessage 那颗门才跟语言走（换语言重贴也在那条门里）
        // ——⛔ 绑成品串，也⛔ 只有 x:Name 没人贴（片298 巡检卡漏的那半截，本档同族先例钉死）。
        var codeBehind = CodeOf(CodeBehind);
        Assert.Contains("LocText.SetMessage(StarHygieneStatusText, ViewModel.StarHygieneStatus)", codeBehind);
    }

    private static string Quoted(string text) => "\"" + text + "\"";
}
