#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Core.Widgets;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片350·P-313 第五刀（③变化提醒·桌面组件那一刀·⑰）的接线门：
/// <c>WidgetKind.Release=17</c>（只许追加）→ 注册表描述符 → 回收表点名 → 工厂委托
/// （复用条目格控件·<see cref="ItemGridMode.Release"/> 模式——家族原文「共用一个控件按模式分查询」）
/// → VM 走 <c>GetActivityByKindAsync(ReleaseSeen)</c> 读面 → 空态/行点开两条腿。
/// 范式同 <see cref="ReleaseNoticeUiGateTests"/>（片306 的通知门）。
/// </summary>
public sealed class ReleaseWidgetUiGateTests
{
    private const string StoragePath = "src/StarMark.Core/Widgets/WidgetStorage.cs";
    private const string DescriptorPath = "src/StarMark.Core/Widgets/WidgetDescriptor.cs";
    private const string ReclaimPath = "src/StarMark.Core/Widgets/WidgetReclaimPolicy.cs";
    private const string FactoryPath = "src/StarMark.UI/Services/WidgetContentFactory.cs";
    private const string VmPath = "src/StarMark.UI/ViewModels/ItemGridWidgetViewModel.cs";
    private const string HostPath = "src/StarMark.UI/Views/ItemGridWidget.xaml.cs";
    private const string RepoIfacePath = "src/StarMark.Abstractions/IItemRepository.cs";
    private const string RepoImplPath = "src/StarMark.Data/ItemRepository.Activity.cs";

    /// <summary>本格 2 键（组件名＋空态），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "widget.kind.release",
        "widget.release.empty",
    ];

    // ────────── 节 A：wire 值只许追加＋注册表/回收表点名 ──────────

    [Fact]
    public void ReleaseKind_IsAppendedAsWire17_AndNamedInBothTables()
    {
        Assert.Equal(17, (int)WidgetKind.Release);
        Assert.True(WidgetRegistry.Default.TryGet(WidgetKind.Release, out var d), "注册表里没有 Release 的描述符");
        Assert.Equal("widget.kind.release", d.TitleKey);
        // 回收表必须点名且落 Reclaimable（只读清单从库现算，窗口里没有独有输入——与活动格同判据）；
        // 「每一类都点名」由形状闸门 TheVerdictTableNamesEveryKind 兜底，这里钉它点的是哪一档
        var verdict = MethodBody(Code(ReadRepoFile(ReclaimPath)), "public static WidgetReclaimVerdict Verdict(WidgetKind kind)");
        Assert.Contains("WidgetKind.Release => WidgetReclaimVerdict.Reclaimable,", verdict);
        // 枚举档真带着 17（防止两处漂移：测试常量与源码各写一份）
        Assert.Contains("Release = 17,", Code(ReadRepoFile(StoragePath)));
    }

    // ────────── 节 B：词面三语 ──────────

    [Fact]
    public void FamilyKeys_AllInTableInThreeLanguages()
    {
        foreach (var key in FamilyKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
            Assert.NotEqual(entry.Zh, entry.Ja);
            Assert.NotEqual(entry.Zh, entry.En);
            // 英文列 ⛔ 混进汉字（「没翻」看着像翻了＝坑表 #526 那一族）
            Assert.Empty(Regex.Matches(entry.En, @"[\u4e00-\u9fff]"));
        }
        // 组件名照用户口径不带「格」（WidgetRegistryTests.DisplayTitles 那把尺这格也量得到）
        Assert.True(UiStrings.TryGet("widget.kind.release", out var name));
        Assert.DoesNotContain("格", name.Zh);
    }

    // ────────── 节 C：工厂/VM/宿主三处接线 ──────────

    [Fact]
    public void FactoryAndHost_ReuseTheItemGridControlInReleaseMode()
    {
        var factory = Code(ReadRepoFile(FactoryPath));
        // 复用条目格控件（Option A：家族原文「共用一个控件按 ItemGridMode 决定查询策略」——
        // 零新 Locale.Changed 订阅⇒I18nWiringGate 名册与 LocaleSubscriptionPairGate 全不动）
        Assert.Contains("factory.Register(WidgetKind.Release, w => new ItemGridWidget(ItemGridMode.Release, w));", factory);

        var vm = Code(ReadRepoFile(VmPath));
        // 读面按 kind 过滤（WHERE kind）——活动流那一族的事件面，非条目面
        var load = MethodBody(vm, "public async Task LoadAsync()");
        Assert.Contains("GetActivityByKindAsync(ActivityKind.ReleaseSeen, 200, CancellationToken.None)", load);
        Assert.Contains("ApplyEvents(recs);", load);
        // 空态交键＋实参，⛔ 成品字（EnglishLeftoverGate 那一族量的是这个格）
        Assert.Matches(new Regex(@"ItemGridMode\.Release\s*=>\s*LocMessage\.Of\(""widget\.release\.empty""\)"), vm);

        var host = Code(ReadRepoFile(HostPath));
        // Release 模式与活动格共用事件流那一面（EventsRepeater 可见性，宿主 ctor 判据是并集）
        Assert.Contains("mode is ItemGridMode.Activity or ItemGridMode.Release", host);
        Assert.Contains("ViewModel.Mode is ItemGridMode.Activity or ItemGridMode.Release", host);
        // 行点开只在 Release 模式（最近活动格照旧仅展示·#51 口径），开的是 URI 快照
        var tap = MethodBody(host, "private async void EventRow_Tapped(object sender, TappedRoutedEventArgs e)");
        Assert.Contains("ViewModel.Mode != ItemGridMode.Release", tap);
        Assert.Contains("LauncherEx.TryOpenAsync(row.Uri)", tap);
    }

    // ────────── 节 D：读面声明与实现（SQL 形状与活动读面同判据） ──────────

    [Fact]
    public void TheKindFilteredReadSurface_KeepsTheActivityReadContract()
    {
        var iface = Code(ReadRepoFile(RepoIfacePath));
        Assert.Contains("Task<IReadOnlyList<ActivityRecord>> GetActivityByKindAsync(ActivityKind kind, int limit, CancellationToken ct);", iface);

        var impl = Code(ReadRepoFile(RepoImplPath));
        var body = MethodBody(impl, "public async Task<IReadOnlyList<ActivityRecord>> GetActivityByKindAsync(ActivityKind kind, int limit, CancellationToken ct)");
        Assert.Contains("WHERE kind = @kind", body);
        Assert.Contains("ORDER BY at DESC, id DESC", body);
        Assert.Contains("LIMIT @limit;", body);
        // kind 参数沿用写入侧小写口径（LogActivityOnConnection 同款），⛔ 另起一套
        Assert.Contains("AddWithValue(\"@kind\", kind.ToString().ToLowerInvariant())", body);
        // 读取解析与 GetActivityAsync 同口径（忽略大小写＋ItemDelete 兜底）
        Assert.Contains("Enum.TryParse<ActivityKind>(reader.GetString(2), ignoreCase: true, out var k)", body);
    }

    // ────────── 节 E：一颗键一个主人（语料里恰好问一次，表自己不算） ──────────

    [Fact]
    public void FamilyKeys_AskedExactlyOnceInTheSourceCorpus()
    {
        // 语料⛔ 把表自己算进来（否则「这一行没人问」会被表里那一行自己满足＝仪器骗人，规则 #95/#102）
        var corpus = string.Join("\n", ReadRepoUnder("src")
            .Where(f => !f.RelativePath.EndsWith("UiStrings.cs", StringComparison.Ordinal))
            .Select(f => f.Text));
        foreach (var key in FamilyKeys)
            Assert.Equal(1, Count(corpus, "\"" + key + "\""));
    }
}
