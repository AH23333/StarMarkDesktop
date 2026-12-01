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
/// <para>节 A＝五颗键三语在表；节 B＝XAML 接线（零屏幕字・空态互斥两对・缺口句有缺口才占位）；
/// 节 C＝VM 念法（零月格照录 ⛔ 再筛・话题前 10・缺口句＞0 才有）；节 D＝一次拉取
/// 两份报告（⛔ 第二遍整表读）＋换语言订阅成对；节 E＝语言分布仍住健康统计那行（习惯侧 ⛔ 长第二份）；
/// 节 F＝热力墙形状（片344·P-321：行=年・列=12 月・色阶归一・起点前格隐去）；
/// 节 G＝话题词云形状（片347·⑯：前 10 颗・字号=频次四档・词条一次成型・旧整行形退役）。</para>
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

    /// <summary>走 <c>LocText.Key</c> 的四颗（卡面静态句：标题/说明/曲线区标签/词云区标签——
    /// 换语言由 LocText 名单重贴；片347 起 habit.topics 值改「高频话题」无实参形，词云词条另有数据）。</summary>
    private static readonly string[] LocTextKeys =
    [
        "settings.habit.title", "settings.habit.note", "habit.monthly", "habit.topics",
    ];

    /// <summary>VM 现念的一颗（数据有关的句子——键 ⛔ 散进 XAML；话题词云词条不进这张名单：
    /// topic 名与 tooltip 语言中性，一次成型，现念的只剩缺口句）。</summary>
    private static readonly string[] VmRenderedKeys =
    [
        "habit.noTime",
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
        // VM 现念的一颗：键 ⛔ 散进 XAML（屏幕字全从绑定来）
        foreach (var key in VmRenderedKeys)
            Assert.DoesNotContain(key, xaml);
        // 八颗绑定全在：热力墙行、空态互斥两颗（x:Bind 没有取反算子——两颗一颗真）、
        // 词云词条行、词云空态互斥两颗（同一拍置位）、缺口句与其占位
        Assert.Contains("ViewModel.HabitHeatRows", xaml);
        Assert.Contains("ViewModel.HasNoHabitMonthBars", xaml);
        Assert.Contains("ViewModel.HasHabitMonthBars", xaml);
        Assert.Contains("ViewModel.HabitTopicRows", xaml);
        Assert.Contains("ViewModel.HasHabitTopics", xaml);
        Assert.Contains("ViewModel.HasNoHabitTopics", xaml);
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
        // （筛了墙谎报密度）；月格全部照录、色阶按最大值归一（热力墙形状细节在节 F）。
        Assert.Contains("report.MonthlyStars", refresh);
        Assert.DoesNotContain("Where", refresh);
        // 话题词云：全量频次表在引擎（不截断是第一刀的裁决），这一层念前 10 颗
        // （片347·⑯：词条与字号形状在节 G，这里钉 N=10 与分档进 UI 那一拍）
        Assert.Contains("Take(10)", refresh);
        Assert.Contains("TopicFontSize(t.Count, maxTopic)", refresh);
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
        // 习惯聚合也不在这一侧长第二份：解析/月度分桶住引擎（HabitService），VM 只念报告里的成品读数。
        // 片344 起热力墙按年分行的 GroupBy(m => m.Year) 是<b>展示形状</b>不是数据聚合
        // （月格事实仍全部来自引擎补齐的那份 MonthlyStars）——放行，解析反钉保留。
        var refresh = MethodBody(CodeOf(HabitVm), "public void RefreshHabitView");
        Assert.DoesNotContain("TryRead", refresh);
    }

    // ────────── 节 F：热力墙形状（片344·P-321・行=年・列=12 月・色阶=数） ──────────

    [Fact]
    public void HabitCard_HeatWallRowsAreYears_CellsAreTwelveMonths_ShadesEncodeCounts()
    {
        var vm = CodeOf(HabitVm);
        var refresh = MethodBody(vm, "public void RefreshHabitView");
        // 行=年：按年分行的展示形状（月格全部来自引擎补齐那份，数据聚合仍住引擎）
        Assert.Contains("GroupBy(m => m.Year)", refresh);
        // 每行固定 12 格：1-12 月缺格（数据起点之前）显式补「无数据」格——隐去而不是念成零
        Assert.Contains("Enumerable.Range(1, 12)", refresh);
        Assert.Contains("BuildEmptyHeatCell()", refresh);
        // 有数据的月格：tooltip「yyyy-MM · n」语言中性（格一次成型，行不随语言变）
        Assert.Contains("BuildHeatCell(g.Key, month, cell.Count, max)", refresh);
        // 色阶按最大值归一分档：零格淡底在场（0.08＝「零也是读数」），正格 0.3-1.0 四档
        var opacity = MethodBody(vm, "private static double HeatOpacity(int count, int max)");
        Assert.Contains("count <= 0 || max <= 0", opacity);
        Assert.Contains("ratio > 0.6 ? 1.0 : ratio > 0.3 ? 0.75 : ratio > 0.1 ? 0.5 : 0.3", opacity);
        Assert.Contains("Opacity = count <= 0 ? 0.08 : HeatOpacity(count, max)", vm);
        // XAML：行模板（年标签+12 格嵌套）＋格模板（accent 填充・圆角小方・tooltip・HasData 控显隐）
        var xaml = ReadRepoFile(SettingsXaml);
        Assert.Contains("x:DataType=\"viewModels:HabitHeatRow\"", xaml);
        Assert.Contains("x:DataType=\"viewModels:HabitHeatCell\"", xaml);
        Assert.Contains("ItemsSource=\"{x:Bind Cells}\"", xaml);
        Assert.Contains("Fill=\"{ThemeResource AccentFillColorDefaultBrush}\"", xaml);
        Assert.Contains("ToolTipService.ToolTip=\"{x:Bind ToolTip}\"", xaml);
        Assert.Contains("Opacity=\"{x:Bind Opacity}\"", xaml);
        // 旧条形列表退役：模板与模型名 ⛔ 残留（同名两套＝改一个漏一个）。
        // 注意精确形：HasHabitMonthBars 那两颗布尔含 HabitMonthBar 子串，宽反钉会误伤。
        Assert.DoesNotContain("x:DataType=\"viewModels:HabitMonthBar\"", xaml);
        Assert.DoesNotContain("class HabitMonthBar", vm);
        Assert.DoesNotContain("List<HabitMonthBar>", vm);
    }

    // ────────── 节 G：话题词云形状（片347·⑯：前 10 颗・字号=频次・词条一次成型） ──────────

    [Fact]
    public void HabitCard_TopicCloudChipsAreSizedByCount_FormedOnce_OldJoinedLineRetired()
    {
        var vm = CodeOf(HabitVm);
        var refresh = MethodBody(vm, "public void RefreshHabitView");
        // 字号即权重：按最大频次归一分四档（12/14/16/18）——比例尺与热力墙色阶同一条
        // （0.1/0.3/0.6），max=0 时全兜底档；词条 tooltip「topic · n」语言中性一次成型
        var size = MethodBody(vm, "private static double TopicFontSize(int count, int max)");
        Assert.Contains("count <= 0 || max <= 0", size);
        Assert.Contains("ratio > 0.6 ? 18 : ratio > 0.3 ? 16 : ratio > 0.1 ? 14 : 12", size);
        Assert.Contains("return 12;", size);
        Assert.Contains("FontSize = TopicFontSize(t.Count, maxTopic)", refresh);
        Assert.Contains("var maxTopic = report.TopicCounts.Count == 0 ? 0 : report.TopicCounts.Max(t => t.Count)", refresh);
        // 词条模型：topic 名＋中性 tooltip＋字号三腿（一次成型——词条 ⛔ 随语言重念）
        Assert.Contains("class HabitTopicChip", vm);
        Assert.Contains("ToolTip = $\"{t.Topic} · {t.Count}\"", refresh);
        var paint = MethodBody(vm, "public void PaintHabitReadouts");
        Assert.DoesNotContain("HabitTopicRows", paint);
        // XAML：词条模板（TextBlock・字号绑定・tooltip）＋WrapPanel 流式换行＋空态互斥
        var xaml = ReadRepoFile(SettingsXaml);
        Assert.Contains("x:DataType=\"viewModels:HabitTopicChip\"", xaml);
        Assert.Contains("FontSize=\"{x:Bind FontSize}\"", xaml);
        Assert.Contains("Text=\"{x:Bind Topic}\"", xaml);
        Assert.Contains("local:WrapPanel", xaml);
        // 旧整行形退役：话题整句那一条线与它的 VM 槽 ⛔ 残留（同名两套＝改一个漏一个）
        Assert.DoesNotContain("HabitTopicLine", vm);
        Assert.DoesNotContain("HabitTopicLine", xaml);
        Assert.DoesNotContain("_habitTopicFact", vm);
        Assert.DoesNotContain("LocMessage.Of(\"habit.topics\"", vm);
    }
}
