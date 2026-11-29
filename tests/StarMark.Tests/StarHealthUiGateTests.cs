#nullable enable
using System;
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片298·P-309 第二刀（界面出面）的词门：巡检分型徽标（条目卡标题行那一枚）与
/// 设置页「GitHub Star 巡检」那一卡的屏幕字只许住在<b>文案表</b>里——照
/// <c>ClipboardDropWordGateTests</c> 的骨架，同一颗范式的下一位住户。
/// <para>两节：<b>节 A</b>＝条目卡徽标那一族 6 颗（三档签＋归档 tooltip＋两颗确证失联 tooltip），
/// 语料 [ItemCardViewModel, ItemCard.xaml]；<b>节 B</b>＝设置页巡检卡那一族 4 颗
/// （卡名＋四桶读数＋确认框正文＋删完回执），语料 [SettingsPageViewModel.StarHealth, SettingsPage.xaml]。</para>
/// <para>⚠ 徽标那三档的<b>身份级</b>断言（哪一档说话、Alive/Unknown 闭嘴）由
/// <c>StarHealthAuditTests</c> 在真库路径上钉；本档钉词表与接线这一侧。
/// ⚠ 数失败的句子<b>刻意复用</b>失联书签卡的 <c>staleCountFailed</c>（同一句话、同一语义，
/// 分家就是两颗各自会改坏的口径）——节 B 反向钉死这颗复用：巡检族⛔ 另立 CountFailed。</para>
/// </summary>
public sealed class StarHealthUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string SettingsVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.StarHealth.cs";
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";

    /// <summary>节 A：徽标一族 6 颗，逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] CardKeys =
    [
        "card.health.archived", "card.health.unstarred", "card.health.dead",
        "card.tip.healthArchived", "card.tip.staleUnstarred", "card.tip.staleDead",
    ];

    /// <summary>节 B：设置页巡检卡一族 4 颗。</summary>
    private static readonly string[] SettingsKeys =
    [
        "settings.extend.starHealthTitle", "settings.extend.starHealthCount",
        "settings.extend.starHealthCleanBody", "settings.extend.starHealthClearedBody",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string XamlOf(string rel) => ReadRepoFile(rel);

    // ────────── 节 A：条目卡徽标 ──────────

    [Fact]
    public void CardBadgeKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in CardKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    [Fact]
    public void CardBadge_AskedOnlyThroughTheViewModelSwitch_NotInlineAnywhere()
    {
        var vm = CodeOf(CardVm);
        // 三档签与两颗确证 tooltip 都从 StaleTip/HealthBadgeText/HealthBadgeTip 那三颗出口现取——
        // 徽标可见性判据只有一份（HasHealthBadge），Alive/Unknown 永不取词。
        foreach (var key in CardKeys)
            Assert.Contains(Quoted(key), vm);
        // 徽标三档的门：说得出事的三档才出（Alive/Unknown 闭嘴）——写成 if 链就会漏掉一档。
        Assert.Contains("Health is StarHealth.Archived or StarHealth.Unstarred or StarHealth.Dead", vm);
        // XAML 里一颗屏幕字都不许有（字全从绑定来）；键也不许散进 XAML。
        var xaml = XamlOf(CardXaml);
        foreach (var key in CardKeys)
            Assert.DoesNotContain(key, xaml);
    }

    [Fact]
    public void CardBadge_ChipIsWiredInXaml_BindingsMatchViewModel()
    {
        var xaml = XamlOf(CardXaml);
        // 那一枚签的三颗绑定：可见性、字、tooltip（归档档才有——失联两档由整卡 tooltip 说成因）
        Assert.Contains("ViewModel.HasHealthBadge", xaml);
        Assert.Contains("ViewModel.HealthBadgeText", xaml);
        Assert.Contains("ViewModel.HealthBadgeTip", xaml);
        // 徽标读的是 Item.Health（巡检落库列），不是 extra_json 的第二份解析
        Assert.Contains("public StarHealth Health => _item.Health", CodeOf(CardVm));
    }

    // ────────── 节 B：设置页巡检卡 ──────────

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
    public void SettingsCard_XamlWiring_BindingsMatchViewModel()
    {
        var xaml = XamlOf(SettingsXaml);
        // 卡名走 i18n:LocText.Key；读数/按钮可见性/一键各归各的绑定，⛔ 在 XAML 里写死任何读数
        Assert.Contains("i18n:LocText.Key=\"settings.extend.starHealthTitle\"", xaml);
        Assert.Contains("ViewModel.HasStarHealthNotice", xaml);
        Assert.Contains("ViewModel.CleanStarHealthCommand", xaml);
        Assert.Contains("ViewModel.HasProbedStaleStars", xaml);
        // 按钮字复用失联书签卡那颗（同一动作、同一句话）：三卡共用，⛔ 另立
        Assert.Contains("i18n:LocText.Key=\"settings.extend.cleanMissing\"", xaml);
    }

    [Fact]
    public void SettingsCard_ViewModelAsksTheKeys_CountFailedIsReusedNotDuplicated()
    {
        var vm = CodeOf(SettingsVm);
        foreach (var key in new[] { "settings.extend.starHealthCount", "settings.extend.starHealthCleanBody", "settings.extend.starHealthClearedBody" })
            Assert.Contains(Quoted(key), vm);
        // 数失败的句子复用书签卡那颗：同一句话、同一语义。反向钉——巡检族另立 CountFailed 就是分家。
        Assert.Contains(Quoted("settings.extend.staleCountFailed"), vm);
        Assert.False(UiStrings.All.Any(e => e.Key == "settings.extend.starHealthCountFailed"),
            "数失败那颗刻意复用 staleCountFailed，巡检族⛔ 另立一颗");
        // 一键清只动探针确证的行（待探明不掺）：按钮可见性与删除口径同一份判据
        Assert.Contains("counts.Unstarred + counts.Dead > 0", vm);
        // 进设置页现读（fire-and-forget，不挡页面出来）——主 VM 挂的那一拍
        Assert.Contains("_ = RefreshStarHealthAsync();", CodeOf("src/StarMark.UI/ViewModels/SettingsPageViewModel.cs"));
    }

    [Fact]
    public void SettingsCard_StatusLine_IsAppliedThroughTheSetMessageDoor()
    {
        // 片298 落卡时漏的半截（片324 修）：XAML 里那行 x:Name 有了、可见性绑了，
        // 却没有任何人把 VM 那句「键＋读数」贴上去——状态行从片298 起就没上过屏。
        // 这里钉死那条门：VM 交键＋读数，必须过 LocText.SetMessage（换语言重贴也在那条门里），
        // ⛔ 绑成品串，也⛔ 只有 x:Name 没人贴。
        var codeBehind = Code(ReadRepoFile("src/StarMark.UI/Views/SettingsPage.xaml.cs"));
        Assert.Contains("LocText.SetMessage(StarHealthStatusText, ViewModel.StarHealthStatus)", codeBehind);
    }

    private static string Quoted(string text) => "\"" + text + "\"";
}
