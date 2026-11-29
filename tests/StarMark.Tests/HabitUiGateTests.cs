#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片316·P-315 第二刀（⑯ 习惯统计出面：健康页「Star 习惯」卡）的词门。照
/// <c>RepoActivityUiGateTests</c> 的骨架：屏幕字只许住在<b>文案表</b>里。
/// 语料 [SettingsPageViewModel.Habit.cs, SettingsPageViewModel.Health.cs, SettingsPage.xaml,
/// SettingsPage.xaml.cs]＋<c>UiStrings</c> 表。
/// <para>节 A＝五颗键三语在表；节 B＝XAML 接线（零屏幕字・空态互斥两颗・缺口句有缺口才占位）；
/// 节 C＝VM 念法（零月格照录 ⛔ 再筛・条宽归一・话题前 10・缺口句＞0 才有）；节 D＝一次拉取
/// 两份报告（⛔ 第二遍整表读）＋换语言订阅成对；节 E＝语言分布仍住健康统计那行（习惯侧 ⛔ 长第二份）。</para>
/// <para>⚠ 曲线分桶/补零/三道体检/topic 序的<b>身份级</b>断言由 <c>HabitServiceTests</c> 在引擎
/// 真路径上钉；本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class HabitUiGateTests
{
    private const string HabitVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.Habit.cs";
    private const string HealthVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.Health.cs";
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string SettingsPageCs = "src/StarMark.UI/Views/SettingsPage.xaml.cs";

    /// <summary>习惯卡五颗键（逐颗点名——计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] HabitKeys =
    [
        "settings.habit.title", "settings.habit.note",
        "habit.monthly", "habit.topics", "habit.noTime",
    ];

    /// <summary>走 <c>LocText.Key</c> 的三颗（卡面静态句：标题/说明/曲线区标签——换语言由 LocText 名单重贴）。</summary>
    private static readonly string[] LocTextKeys =
    [
        "settings.habit.title", "settings.habit.note", "habit.monthly",
    ];

    /// <summary>VM 现念的两颗（数据有关的句子——键 ⛔ 散进 XAML）。</summary>
    private static readonly string[] VmRenderedKeys =
    [
        "habit.topics", "habit.noTime",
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

    // ────────── 节 A：五颗键三语在表 ──────────

    [Fact]
    public void HabitCard_KeysAreAllInTheTableInThreeLanguages()
        => AssertThreeLanguages(HabitKeys);

    // ────────── 节 B：XAML 接线 ──────────

    [Fact]
    public void HabitCard_WiredInXaml_LocTextKeysOnTheCard_VmKeysStayOutOfXaml()
    {
        var xaml = ReadRepoFile(SettingsXaml);
        // 静态三颗走 LocText（换语言由 LocText 那份名单重贴）；空态复用 health.stat.none
        // （⛔ 另立第二颗「（无）」——同一句话两个出处）。
        foreach (var key in LocTextKeys)
            Assert.Contains("LocText.Key=\"" + key + "\"", xaml);
        Assert.Contains("LocText.Key=\"health.stat.none\"", xaml);
        // VM 现念的两颗：键 ⛔ 散进 XAML（屏幕字全从绑定来）
        foreach (var key in VmRenderedKeys)
            Assert.DoesNotContain(key, xaml);
        // 六颗绑定全在：曲线行、空态互斥两颗（x:Bind 没有取反算子——两颗一颗真）、话题线、缺口句与其占位
        Assert.Contains("ViewModel.HabitMonthBars", xaml);
        Assert.Contains("ViewModel.HasNoHabitMonthBars", xaml);
        Assert.Contains("ViewModel.HasHabitMonthBars", xaml);
        Assert.Contains("ViewModel.HabitTopicLine", xaml);
        Assert.Contains("ViewModel.HabitNoTimeLine", xaml);
        Assert.Contains("ViewModel.HasHabitNoTime", xaml);
    }

    // ────────── 节 C：VM 念法 ──────────

    [Fact]
    public void HabitCard_ZeroMonthsStayOnTheList_TopicsTop10_NoTimeOnlyWhenPositive()
    {
        var vm = CodeOf(HabitVm);
        var refresh = MethodBody(vm, "public void RefreshHabitView");
        // 零值补齐是引擎算好的读数（哪个月没 star 本身就是习惯）：VM ⛔ 再筛掉零格
        // （筛了曲线谎报密度）；行全部照录、条宽按最大值归一。
        Assert.Contains("report.MonthlyStars", refresh);
        Assert.DoesNotContain("Where", refresh);
        Assert.Contains("Math.Max(4", refresh);
        // 话题：全量频次表在引擎（不截断是第一刀的裁决），这一层念前 10
        Assert.Contains("Take(10)", refresh);
        // 缺口诚实句：＞0 才有（0 缺口＝没有值得说的事——同「Δ≠0 才有话」的口径）
        Assert.Contains("StarsWithoutTime > 0", refresh);
        // 事实存「键＋实参」、取词推迟到 Paint 那一拍（⛔ 存成品字——换语言停在上一门，P-184 那一族）
        Assert.Contains("PaintHabitReadouts();", refresh);
        var paint = MethodBody(vm, "public void PaintHabitReadouts");
        Assert.Contains("Render()", paint);
    }

    // ────────── 节 D：一次拉取两份报告＋订阅成对 ──────────

    [Fact]
    public void HabitCard_OneFetchTwoReports_HabitBuiltInTheSameAggregateBeat()
    {
        var load = MethodBody(CodeOf(HealthVm), "public async Task LoadHealthAsync");
        // ⑯ 习惯报告与健康报告同一段里同一份 items 聚合：⛔ 第二遍整表读（一次拉取两份报告）
        Assert.Contains("InsightsService.BuildHealthReport", load);
        Assert.Contains("HabitService.BuildHabitReport", load);
        Assert.Equal(1, load.Split("GetAllAsync").Length - 1);
        Assert.Contains("RefreshHabitView(habit)", load);
    }

    [Fact]
    public void HabitCard_LocaleSubscriptionPaired_LoadedAndUnloadedSymmetric()
    {
        var page = CodeOf(SettingsPageCs);
        // 订阅与摘掉成对（同一颗成对块）：Loaded 那对（−=／＋=）＋Unloaded 那颗（−=）——
        // 挂着不摘就是每进一次设置页多一份订阅（这颗 VM 是 AddTransient，坑表 #386 同口径）。
        Assert.Equal(3, page.Split("ViewModel.PaintHabitReadouts").Length - 1);
    }

    // ────────── 节 E：语言分布仍住健康统计那行 ──────────

    [Fact]
    public void HabitCard_LanguageStaysInTheHealthStatsLine_NotRecomputedHere()
    {
        // 语言分布的界面出处仍是健康统计那行（LanguageTop——InsightsService 算的唯一一份）：
        // 习惯卡 ⛔ 长第二份语言口径（两处各改各的正是这门要防的）。
        // 去注释再查（/// 与 // 整行一并剥：注释里说设计、代码里落实现）。
        var vm = string.Join("\n", ReadRepoFile(HabitVm)
            .Split('\n').Where(line => !line.TrimStart().StartsWith("//")));
        Assert.DoesNotContain("Language", vm);
        // 习惯聚合也不在这一侧长第二份：解析/分桶住引擎（HabitService），VM 只念报告里的成品读数
        var refresh = MethodBody(CodeOf(HabitVm), "public void RefreshHabitView");
        Assert.DoesNotContain("TryRead", refresh);
        Assert.DoesNotContain("GroupBy", refresh);
    }
}
