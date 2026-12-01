#nullable enable
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Windowing;
using Microsoft.UI;
using Windows.Foundation;
using Windows.Graphics;
using WinRT.Interop;
using StarMark.Abstractions;
using StarMark.Abstractions.Language;
using StarMark.Core.Capture;
using StarMark.Core.Hotkeys;
using StarMark.Core.Widgets;
using StarMark.Integrations.SystemTray;
using StarMark.UI.Helpers;
using StarMark.UI.Services;
using StarMark.UI.ViewModels;
using StarMark.UI.Views;

namespace StarMark.UI;

/// <summary>MainWindow 的主题切换、材质与图标刷新。</summary>
public sealed partial class MainWindow
{
    private bool _refreshingAppearance;

    /// <summary>按主题偏好刷新主窗口主题与材质，自定义颜色仅作用于背景。</summary>
    public void RefreshAppearance()
    {
        // RequestedTheme 会触发 ActualThemeChanged，阻止递归刷新。
        if (_refreshingAppearance) return;
        _refreshingAppearance = true;
        try
        {
            var baseTheme = TargetTheme(_themePref);
            var kind = _settings.LoadMainWindowBackdrop();
            var opacity = _settings.LoadMainWindowOpacity();
            var translucent = kind != WidgetBackdropKind.None;
            var customTint = ThemeAccent.Custom;
            // 自定义颜色只修改背景，按钮和选项区域仍由主题偏好控制。
            if (RootGrid.RequestedTheme != baseTheme)
                RootGrid.RequestedTheme = baseTheme;

            WidgetAppearance.ApplyBackdrop(this, kind, opacity, baseTheme, customTint);
            // 背衬生效时只铺一层；实色和背衬失效时由根背景接管。
            var backdropActive = translucent && WidgetAppearance.IsBackdropSurfaceActive(this);
            if (backdropActive)
            {
                RootGrid.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            }
            else if (kind == WidgetBackdropKind.None)
            {
                // 实色显式取色，避免框架背景画笔命中冻结的应用主题。
                var lightSurface = baseTheme != ElementTheme.Dark;
                if (customTint is { } tint)
                {
                    RootGrid.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0xFF, tint.R, tint.G, tint.B));
                }
                else
                {
                    RootGrid.Background = new SolidColorBrush(lightSurface
                        ? Windows.UI.Color.FromArgb(0xFF, 0xF3, 0xF3, 0xF3)
                        : Windows.UI.Color.FromArgb(0xFF, 0x20, 0x20, 0x20));
                }
                StarLog.InfoThrottled($"main-solid:{_themePref}",
                    $"[材质诊断] 实色(None) 主窗底色：baseTheme={baseTheme} pref={_themePref} customTint={customTint}",
                    windowMs: 5000);
            }
            else
            {
                RootGrid.Background = WidgetAppearance.MainWindowSurfaceBrush(baseTheme, kind, translucent, opacity, customTint);
            }
            ApplyTitleBarButtonColors();
            SetSourceButtonsHighlight(_currentSource);
            SetStatusDot(_statusKind);
            // 独立弹窗不会继承主窗口主题，需显式同步主题偏好。
            CenteredDialog.ApplyThemeToOpenDialogs(_themePref);
            // 画板那几扇不再由这一拍推（片273 起画板主题与主窗主题分家）：板内深浅读画板自己那颗
            // 设置档（LoadBoardTheme），换主窗主题⛔ 再连带换板——那一拍搬到设置页「画板主题」那一格
            // （SettingsPageViewModel.Boards 的 OnBoardThemeIndexChanged 自己经名册推）。
        }
        catch (Exception ex)
        {
            StarLog.Error("应用主窗口半透明材质失败", ex);
        }
        finally
        {
            _refreshingAppearance = false;
        }
    }

    /// <summary>把主题偏好推导为可用于 <see cref="ThemeBrush.For"/> 的元素主题（Default 跟随系统）。</summary>
    private static ElementTheme TargetTheme(ThemePreference pref) => pref switch
    {
        ThemePreference.Light => ElementTheme.Light,
        ThemePreference.Dark => ElementTheme.Dark,
        _ => ThemeManager.IsSystemDark() ? ElementTheme.Dark : ElementTheme.Light,
    };

    private void ThemeButton_Click(object sender, RoutedEventArgs e) => CycleTheme();

    /// <summary>
    /// 主题三态循环（跟随系统 → 浅色 → 深色）。<b>顶栏按钮与命令面板共用同一出处</b>
    /// （Ctrl+K 的「切换主题」）——命令面板起这条循环有两个入口，各写一份就是
    /// 「同一颗动作两套循环，改一个漏一个」。
    /// </summary>
    private void CycleTheme()
    {
        _themePref = _themePref switch
        {
            ThemePreference.Default => ThemePreference.Light,
            ThemePreference.Light => ThemePreference.Dark,
            _ => ThemePreference.Default,
        };
        ApplyThemePreference(_themePref);
    }

    /// <summary>
    /// 套用一个主题偏好并把它传导到所有该知道的地方：主窗、标题栏按钮、组件、设置页。
    /// <b>标题栏一键循环与托盘直接指定都走这里</b>。
    /// <para>重刷（全树重建）自片343 起交 <see cref="ScheduleAppearanceReapply"/> 防抖合并：
    /// 连续切主题时每次 <c>RequestedTheme</c> 变更都是一整棵可视化树的解绑/重建大潮，
    /// 两场大潮叠加正是坑 #1161 族（GC ↔ WinRT 追踪器竞态・runtime#93059・样本=2：
    /// 设置页 1.1 秒内 Light→Dark 连切后崩在 <c>WinRT.IObjectReference.Finalize</c>）的引爆窗口。
    /// 落盘与按钮图标立即跟手，重的全树重建按 400ms 续期窗合并成一场。</para>
    /// </summary>
    private void ApplyThemePreference(ThemePreference pref)
    {
        _themePref = pref;
        _settings.SaveTheme(pref);
        UpdateThemeIcon();
        ScheduleAppearanceReapply();
        // 通知设置页同步主题选择（设置页已打开时尤其关键）
        ThemePreferenceQuickSwitched?.Invoke(pref);
    }

    private void UpdateThemeIcon()
    {
        ThemeIcon.Glyph = _themePref switch
        {
            ThemePreference.Light => "\uE706", // 太阳
            ThemePreference.Dark => "\uE708",  // 月亮
            _ => "\uE895",                     // 自动/同步
        };
        // 悬停说明交键（片333·P-320 F-2）：SetToolTipKey 挂进重贴名单——换语言那一刻跟着换，⛔ 写死一句。
        LocText.SetToolTipKey(ThemeButton, _themePref switch
        {
            ThemePreference.Light => "theme.tip.light",
            ThemePreference.Dark => "theme.tip.dark",
            _ => "theme.tip.follow",
        });
    }

    public void RefreshThemeIcon(ThemePreference pref)
    {
        _themePref = pref;
        UpdateThemeIcon();
        // 设置页切换主题后同步刷新主界面背景——重刷同样走防抖（片343）：
        // 这里是保存链（350ms 去抖落盘）的尾拍，直调等于每次保存一场全树重建大潮
        ScheduleAppearanceReapply();
    }

    // ── 重刷防抖（片343・坑 #1161 族样本=2）──
    // 崩溃链：设置页连切主题 → 每次 RequestedTheme 变更一整棵树解绑/重建 →
    // 大潮叠加时 GC 终结器释放悬空 WinRT 引用（WinRT.IObjectReference.Finalize 的
    // AccessViolation・try/catch 兜不住）。重建无法避免（主题切换的本质），
    // 能做的是别把两场大潮叠在同几秒里：轻活（落盘/图标/tooltip）立即，
    // 重活（全树重建）按 400ms 续期窗合并成最后一场。
    private DispatcherTimer? _appearanceReapplyTimer;

    /// <summary>
    /// 把主题重刷（主窗外观＋标题栏按钮＋组件主题）交防抖合并：续期式（Stop/Start），
    /// 连续变更只在最后一次之后 400ms 跑一场。设置页保存链也走这里（片343）——
    /// 保存链里直调 <see cref="RefreshAppearance"/> 等于给防抖开洞：主题连切时
    /// 那颗直调照样每次跑一场全树重建。启动路径（MainWindow.xaml.cs 构造链）
    /// ⛔ 不走这里——首帧主题必须同步定，迟 400ms 就是「先闪旧主题再变」。
    /// </summary>
    public void ScheduleAppearanceReapply()
    {
        var timer = _appearanceReapplyTimer ??= BuildAppearanceReapplyTimer();
        timer.Stop();
        timer.Start();
    }

    private DispatcherTimer BuildAppearanceReapplyTimer()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            RefreshAppearance();                          // 全树重建（RequestedTheme 变更时）＋材质
            ApplyTitleBarButtonColors();                  // 标题栏按钮高亮随主题
            _ = _widgetManager.ApplyThemeToAllAsync(_themePref); // 组件是独立窗口，不会自动传导
        };
        return timer;
    }
}
