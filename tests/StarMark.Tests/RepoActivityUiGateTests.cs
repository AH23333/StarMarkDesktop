#nullable enable
using System;
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片309·P-314 第二刀（界面出面）的词门：活跃度画像小签（条目卡标题行第二枚）的屏幕字
/// 只许住在<b>文案表</b>里——照 <c>StarHealthUiGateTests</c> 的骨架，同一颗范式的下一位住户。
/// <para>四节：键三语在表／VM 只经 switch 出口取词＋XAML 零屏幕字／XAML 三颗绑定接线／
/// 分型唯一出处（VM 构造时调一次 <c>RepoActivityProfile.Classify</c>，阈值⛔ 抄进 VM・
/// 分型器自身⛔ 碰库）。</para>
/// <para>⚠ 分档的<b>身份级</b>断言（哪一档是僵尸/沉寂、未来锚护栏）由 <c>RepoActivityProfileTests</c>
/// 在纯函数路径上钉；本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class RepoActivityUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string Classifier = "src/StarMark.Abstractions/RepoActivity.cs";

    /// <summary>小签一族 4 颗，逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] BadgeKeys =
    [
        "card.activity.zombie", "card.activity.dormant",
        "card.tip.activityZombie", "card.tip.activityDormant",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    [Fact]
    public void BadgeKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in BadgeKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    [Fact]
    public void Badge_AskedOnlyThroughTheViewModelSwitch_NotInlineAnywhere()
    {
        var vm = CodeOf(CardVm);
        // 两档签与两颗 tooltip 都从 ActivityBadgeText/ActivityBadgeTip 那两颗出口现取——
        // 小签可见性判据只有一份（HasActivityBadge），活跃/放缓/归档/Unknown 永不取词。
        foreach (var key in BadgeKeys)
            Assert.Contains(Quoted(key), vm);
        // 小签的门：值得说的两档才出（活跃/放缓是几百张列表里的常态・全员挂签＝噪音；
        // 归档由巡检徽标那枚说——同一句话不出两个出处）。写成 if 链就会漏掉一档。
        Assert.Contains("Activity is RepoActivity.Zombie or RepoActivity.Dormant", vm);
        // XAML 里一颗屏幕字都不许有（字全从绑定来）；键也不许散进 XAML。
        var xaml = ReadRepoFile(CardXaml);
        foreach (var key in BadgeKeys)
            Assert.DoesNotContain(key, xaml);
    }

    [Fact]
    public void Badge_ChipIsWiredInXaml_BindingsMatchViewModel()
    {
        var xaml = ReadRepoFile(CardXaml);
        // 那一枚签的三颗绑定：可见性、字、tooltip（两档都给——这一枚就是成因的唯一解释）
        Assert.Contains("ViewModel.HasActivityBadge", xaml);
        Assert.Contains("ViewModel.ActivityBadgeText", xaml);
        Assert.Contains("ViewModel.ActivityBadgeTip", xaml);
    }

    [Fact]
    public void Badge_ClassifierIsTheSingleSourceOfTruth_ComputedOnceInConstructor()
    {
        var vm = CodeOf(CardVm);
        // 分型与阈值的唯一出处是 RepoActivityProfile：VM 只许在构造时调一次 Classify
        // （每张卡一次 extra_json 解析，口径同 IsClipboardImageRow——绑定路径上反复付钱是 P-199 那颗病）。
        Assert.Contains("RepoActivityProfile.Classify(item,", vm);
        // 阈值/宽限抄进 VM 就是第二份会各自改坏的口径
        Assert.DoesNotContain("ActiveWindowDays", vm);
        Assert.DoesNotContain("ZombieGraceDays", vm);
        // 画像现算不落库：分型器是纯函数，⛔ 碰库（落一档派生值反而 stale——第一刀的裁决）
        var classifier = CodeOf(Classifier);
        Assert.DoesNotContain("UpsertAsync", classifier);
        Assert.DoesNotContain("LogActivityAsync", classifier);
    }

    private static string Quoted(string text) => "\"" + text + "\"";
}
