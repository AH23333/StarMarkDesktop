#nullable enable
using System;
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片309·P-314 第二刀（小签）＋片310·P-314 第三刀（活跃度直方图入健康度报告）＋片311·第四刀
/// （release 信号联读）的词门。照 <c>StarHealthUiGateTests</c> 的骨架：屏幕字只许住在<b>文案表</b>里。
/// <para>节 A＝条目卡小签那一族：档名词两颗（经 <c>ActivityNames</c>——六键共用，见节 B）＋
/// 成因 tooltip 两颗（归卡片族）；语料 [ItemCardViewModel, ItemCard.xaml]。</para>
/// <para>节 B＝档名词一族与健康报告那一行：<c>activity.name.*</c> 六键（唯一主人 <c>ActivityNames</c>——
/// 小签与健康度直方图念同一批词）＋健康行两颗（外壳＋「档名 数量」格）＋接线。</para>
/// <para>节 C（片311）＝release 信号的数据通路：渲染 SELECT 第 20 号位七处齐带＋MapItem 防御式水合＋
/// 直方图与卡同一输入（<c>Item.LatestReleaseAt</c> 交分型器第 5 参——两处不分家）。</para>
/// <para>节 D（片313）＝快照对比读出面：星数行 tooltip 的句键在表＋判据与句子住快照主人
/// （<c>StarFirstSeen.DescribeDelta</c>）＋卡面接线（构造时解一次 extra_json）。</para>
/// <para>⚠ 分档的<b>身份级</b>断言（哪一档是僵尸/沉寂、未来锚护栏、直方图排布）由
/// <c>RepoActivityProfileTests</c> 与 <c>InsightsServiceTests</c> 在真路径上钉；本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class RepoActivityUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string Classifier = "src/StarMark.Abstractions/RepoActivity.cs";
    private const string NamesSource = "src/StarMark.Abstractions/I18n/ActivityNames.cs";
    private const string InsightsSource = "src/StarMark.Core/Insights/InsightsService.cs";
    private const string HealthVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.Health.cs";
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";

    /// <summary>节 A：小签的成因 tooltip 两颗（逐颗点名——计数型判据抓不到「换名」＝台架规则 #164）。
    /// 档名词两颗不在这份里：它们经 ActivityNames 取（节 B 钉全六颗）。</summary>
    private static readonly string[] BadgeTipKeys =
    [
        "card.tip.activityZombie", "card.tip.activityDormant",
    ];

    /// <summary>节 B：档名词一族六颗（枚举每档一颗，ActivityNames 那颗 switch 逐臂点名）。</summary>
    private static readonly string[] ActivityNameKeys =
    [
        "activity.name.active", "activity.name.slowing", "activity.name.dormant",
        "activity.name.zombie", "activity.name.archived", "activity.name.unknown",
    ];

    /// <summary>节 B：健康报告那一行两颗（外壳＋「档名 数量」格）。</summary>
    private static readonly string[] HealthLineKeys =
    [
        "health.stat.activity", "health.activity.item",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string Quoted(string text) => "\"" + text + "\"";

    private static void AssertThreeLanguages(params string[] keys)
    {
        foreach (var key in keys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    // ────────── 节 A：条目卡小签 ──────────

    [Fact]
    public void BadgeTipKeys_AreAllInTheTableInThreeLanguages()
        => AssertThreeLanguages(BadgeTipKeys);

    [Fact]
    public void Badge_TipsAskedThroughTheCardSwitch_NamesAskedThroughActivityNames()
    {
        var vm = CodeOf(CardVm);
        // 成因 tooltip 只从 ActivityBadgeTip 那颗出口现取；可见性判据只有一份（HasActivityBadge）。
        foreach (var key in BadgeTipKeys)
            Assert.Contains(Quoted(key), vm);
        // 档名词走 ActivityNames（唯一主人）：小签与直方图念同一批词，卡片里⛔ 第二份 switch。
        Assert.Contains("ActivityNames.NameOf(Activity)", vm);
        // 小签的门：值得说的两档才出（活跃/放缓是几百张列表里的常态・全员挂签＝噪音；
        // 归档由巡检徽标那枚说——同一句话不出两个出处）。写成 if 链就会漏掉一档。
        Assert.Contains("Activity is RepoActivity.Zombie or RepoActivity.Dormant", vm);
        // XAML 里一颗屏幕字都不许有（字全从绑定来）；键也不许散进 XAML。
        var xaml = ReadRepoFile(CardXaml);
        foreach (var key in BadgeTipKeys)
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

    // ────────── 节 B：档名词一族＋健康报告那一行 ──────────

    [Fact]
    public void ActivityNameKeys_AllSixInTheTableInThreeLanguages()
        => AssertThreeLanguages(ActivityNameKeys);

    [Fact]
    public void ActivityNames_IsTheSingleOwner_CardKeysAreRetired()
    {
        var names = CodeOf(NamesSource);
        // 六臂逐颗点名（枚举每档一颗——少一臂那一档就念不出名）。
        foreach (var key in ActivityNameKeys)
            Assert.Contains(Quoted(key), names);
        // 反分家钉：小签在片309 曾立过 card.activity.zombie/dormant 两颗，片310 收进 activity.name.*
        // （直方图要念同一批词）——旧键回来就是同一句话两个出处。
        Assert.False(UiStrings.All.Any(e => e.Key == "card.activity.zombie" || e.Key == "card.activity.dormant"),
            "档名词的唯一主人是 activity.name.*（ActivityNames），小签族⛔ 另立 card.activity.*");
    }

    [Fact]
    public void HealthLine_KeysInTable_ViewModelAssemblesFromFacts()
    {
        AssertThreeLanguages(HealthLineKeys);
        var vm = CodeOf(HealthVm);
        foreach (var key in HealthLineKeys)
            Assert.Contains(Quoted(key), vm);
        // 档名经 ActivityNames、连接号经 health.join.list（⛔ string.Join 把「、」钉在算报告那一刻）
        Assert.Contains("ActivityNames.NameOf(s.Activity)", vm);
        Assert.Contains("health.join.list", vm);
        // 取词推迟到 Paint 那一拍：屏幕行 ⛔ 存成品字
        Assert.Contains("ActivityLine = _activityLineFact?.Render()", vm);
    }

    [Fact]
    public void HealthLine_XamlWired_InsightsClassifyThroughTheProfile()
    {
        var xaml = ReadRepoFile(SettingsXaml);
        Assert.Contains("ViewModel.ActivityLine", xaml);
        var insights = CodeOf(InsightsSource);
        // 直方图的分型也走分型器（唯一出处）：InsightsService ⛔ 自写阈值・⛔ 第二份解析 extra_json
        Assert.Contains("RepoActivityProfile.Classify(", insights);
        Assert.DoesNotContain("ActiveWindowDays", insights);
        Assert.DoesNotContain("ZombieGraceDays", insights);
        // 只数 GitHubStar 行（书签的「活跃度」不是这颗读数要回答的问题）
        Assert.Contains("item.Type != ItemType.GitHubStar", insights);
    }

    // ────────── 节 C（片311）：release 信号的数据通路 ──────────

    [Fact]
    public void RenderingReads_CarryTheReleaseSignalColumn_DefensiveHydration()
    {
        // 渲染用的七处 SELECT（Items 六处＋Search 一处）都把第 20 号位带上：少一处，
        // 那一页的僵尸小签就退回「无信号」口径——同一颗仓两页念出两句话（分家）。
        var itemsSql = ReadRepoFile("src/StarMark.Data/ItemRepository.Items.cs");
        Assert.Equal(6, itemsSql.Split('\n').Count(l => l.Contains("AS latest_release_at")));
        var searchSql = ReadRepoFile("src/StarMark.Data/ItemRepository.Search.cs");
        Assert.Equal(1, searchSql.Split('\n').Count(l => l.Contains("AS latest_release_at")));
        // MapItem 防御式水合：没带第 20 列的读路径落 null 不炸（口径同 18/19 两列）
        var map = Code(ReadRepoFile("src/StarMark.Data/ItemRepository.Activity.cs"));
        Assert.Contains("reader.FieldCount > 20", map);
        // 直方图把信号交给分型器（第 5 参）——卡与直方图同一输入，不分家
        var insights = CodeOf(InsightsSource);
        Assert.Contains("item.LatestReleaseAt", insights);
    }

    // ────────── 节 D（片313）：快照对比读出面（星数行 tooltip） ──────────

    /// <summary>节 D：快照对比那一句（逐颗点名——计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] StarsFirstSeenTipKeys =
    [
        "card.tip.starsFirstSeen",
    ];

    [Fact]
    public void StarsFirstSeenTip_KeyInTheTableInThreeLanguages()
        => AssertThreeLanguages(StarsFirstSeenTipKeys);

    [Fact]
    public void StarsFirstSeenTip_SentenceAndVerdictLiveInTheSnapshotOwner()
    {
        // 判据与句子的唯一出处＝StarFirstSeen.DescribeDelta（快照的主人自己说对比句）：
        // 卡里抄一份「Δ 算不算值得说」或「涨跌怎么拼」就是两个会各自改坏的口径。
        var owner = Code(ReadRepoFile("src/StarMark.Abstractions/StarFirstSeen.cs"));
        foreach (var key in StarsFirstSeenTipKeys)
            Assert.Contains(Quoted(key), owner);
        // 带符号涨跌在这里拼：符号不是语言，读数分组全应用只有一个口径
        Assert.Contains("NumberText.Grouped", owner);
    }

    [Fact]
    public void StarsFirstSeenTip_WiredThroughTheCard_ExtraJsonParsedOnce()
    {
        var vm = CodeOf(CardVm);
        // VM 只消费：构造时解一次 extra_json（绑定路径上反复反序列化是 P-199 那颗病），句子经 DescribeDelta
        Assert.Contains("StarFirstSeen.DescribeDelta(", vm);
        Assert.Contains("_firstSeenStars", vm);
        var xaml = ReadRepoFile(CardXaml);
        // 星数行那颗 tooltip 绑上；键与屏幕字 ⛔ 散进 XAML（全从绑定来）
        Assert.Contains("ViewModel.StarsFirstSeenTip", xaml);
        foreach (var key in StarsFirstSeenTipKeys)
            Assert.DoesNotContain(key, xaml);
        // 本刀只添 tooltip：星数行既有的字与可见性两颗绑定还在
        Assert.Contains("ViewModel.StarsText", xaml);
        Assert.Contains("ViewModel.HasStars", xaml);
    }
}
