#nullable enable
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片343・坑 #1161 族样本=2 的缓解门：主题重刷防抖（ScheduleAppearanceReapply）。
/// <para>崩溃链在案（坑 #1161/#1162・runtime#93059）：设置页 1.1 秒内连切 Light→Dark，
/// 每次 <c>RequestedTheme</c> 变更都是一整棵可视化树的解绑/重建大潮，两场大潮叠加时
/// GC 终结器释放悬空 WinRT 引用（<c>WinRT.IObjectReference.Finalize</c> 的 AccessViolation・
/// 样本=2・2026-12-01・try/catch 兜不住・.NET 9→10 两代 runtime 都在）。
/// 重建无法避免（主题切换的本质），防抖做的是<b>别把两场大潮叠在同几秒里</b>：
/// 轻活（落盘/图标/tooltip）立即跟手，重活（全树重建）按 400ms 续期窗合并成最后一场。</para>
/// <para>三节：节 A＝防抖三件套在场（字段＋续期＋Tick 真刷）；节 B＝主题两臂全走防抖
/// （⛔ 体内残留直调）；节 C＝设置页保存链不给防抖开洞＋启动路径保持同步直调。
/// 行为测试（连切后进程存活）钉不了运行时——这里钉的是静态可证的三件事。</para>
/// </summary>
public sealed class ThemeReapplyDebounceGateTests
{
    private const string ThemePartial = "src/StarMark.UI/MainWindow.Theme.cs";
    private const string MainPartial = "src/StarMark.UI/MainWindow.xaml.cs";
    private const string SettingsVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.cs";

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    // ────────── 节 A：防抖三件套 ──────────

    [Fact]
    public void TheDebounceTrinityIsInPlaceAndTheTickDoesTheHeavyWork()
    {
        var theme = CodeOf(ThemePartial);
        // ①字段：单实例计时器（null 起・按需建）
        Assert.Contains("private DispatcherTimer? _appearanceReapplyTimer;", theme);
        // ②续期式调度：Stop/Start——连续变更只在最后一次之后跑一场（新开不续期＝大潮照旧连发）
        var schedule = MethodBody(theme, "public void ScheduleAppearanceReapply()");
        Assert.NotEqual(string.Empty, schedule);
        Assert.Contains("_appearanceReapplyTimer ??= BuildAppearanceReapplyTimer();", schedule);
        Assert.Contains("timer.Stop();", schedule);
        Assert.Contains("timer.Start();", schedule);
        // ③Tick 承担全部重活：全树重建＋标题栏按钮＋组件主题传导——少一件＝防抖把它丢了
        var build = MethodBody(theme, "private DispatcherTimer BuildAppearanceReapplyTimer()");
        Assert.NotEqual(string.Empty, build);
        Assert.Contains("FromMilliseconds(400)", build);      // 续期窗：比 350ms 保存去抖再宽一拍
        Assert.Contains("RefreshAppearance();", build);
        Assert.Contains("ApplyTitleBarButtonColors();", build);
        Assert.Contains("ApplyThemeToAllAsync(_themePref)", build);
    }

    // ────────── 节 B：主题两臂全走防抖 ──────────

    [Fact]
    public void BothThemeArmsDebounceTheHeavyRefreshAndKeepTheLightWorkImmediate()
    {
        var theme = CodeOf(ThemePartial);
        // 顶栏一键循环那臂（CycleTheme 的下游）：落盘＋图标立即，重刷交防抖
        var apply = MethodBody(theme, "private void ApplyThemePreference(ThemePreference pref)");
        Assert.NotEqual(string.Empty, apply);
        Assert.Contains("_settings.SaveTheme(pref);", apply);        // 轻活立即：落盘不等防抖
        Assert.Contains("UpdateThemeIcon();", apply);                 // 轻活立即：钮图标跟手
        Assert.Contains("ScheduleAppearanceReapply();", apply);      // 重活合并
        Assert.DoesNotContain("RefreshAppearance();", apply);        // ⛔ 体内直调＝绕过防抖
        Assert.DoesNotContain("ApplyThemeToAllAsync(pref)", apply);  // ⛔ 组件传导已搬进 Tick
        // 设置页/托盘那臂：同一颗防抖（两臂各写一份计时器＝两窗各续各的，合并失效）
        var icon = MethodBody(theme, "public void RefreshThemeIcon(ThemePreference pref)");
        Assert.NotEqual(string.Empty, icon);
        Assert.Contains("UpdateThemeIcon();", icon);
        Assert.Contains("ScheduleAppearanceReapply();", icon);
        Assert.DoesNotContain("RefreshAppearance();", icon);
    }

    // ────────── 节 C：保存链不开洞＋启动路径不防抖 ──────────

    [Fact]
    public void TheSavePathGoesThroughTheDebounceAndTheStartupPathStaysSynchronous()
    {
        // 设置页保存链的半透明外观即时应用那臂：主窗重刷走防抖。
        // 这里直调 RefreshAppearance 会给防抖开洞——保存链每次都跑，
        // 主题连切时照样每档一场全树重建，防抖白做。
        var vm = CodeOf(SettingsVm);
        Assert.Contains("ScheduleAppearanceReapply();", vm);
        Assert.DoesNotContain("RefreshAppearance();", vm);
        // 启动路径必须保持同步直调（⛔ 防抖）：首帧主题同步定，
        // 改成防抖就是「先闪旧主题 400ms 再变」。
        var main = CodeOf(MainPartial);
        Assert.Equal(3, Count(main, "RefreshAppearance();"));   // 构造链两处＋ActualThemeChanged 一处
    }
}
