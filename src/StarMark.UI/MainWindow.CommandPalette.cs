#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.Extensions.DependencyInjection;
using StarMark.Abstractions.I18n;
using StarMark.Core.Hotkeys;
using StarMark.UI.Helpers;
using StarMark.UI.Services;

namespace StarMark.UI;

/// <summary>
/// MainWindow 的这一段——命令面板（Ctrl+K）：开关、过滤与执行。
/// <para>按访问面拆出来的 partial：<b>不持有跨段状态</b>——命令清单住在
/// <see cref="CommandPaletteCommands"/>（纯数据・唯一出处），这里的 <c>RunPaletteCommand</c>
/// 是执行的唯一 switch（导航 → <see cref="NavigateTo"/>・设置 → <see cref="OpenSettingsPage"/>・
/// 同步 → <c>DoSyncAsync</c>・主题 → <c>CycleTheme</c>——全部交回已有路由，零第二条路）。</para>
/// <para>面板是主窗内浮层而⛔ 独立窗口：主题自动继承、开关即焦点切换，命令面板的价值在
/// 「快进快出」，建窗就是把它做重。条目搜索⛔ 进面板：搜索框常驻主窗第二行，一格之遥；
/// 面板的差异化价值在<b>命令</b>（跳页/动作），掺条目搜索反而稀释。</para>
/// </summary>
public sealed partial class MainWindow
{
    // 面板打开那一刻按可见命令现取的行集（命令本体＋当前语言显示名）；
    // 过滤只收窄不重排——注册表顺序即默认顺序。
    private readonly ObservableCollection<PaletteRow> _paletteRows = new();
    private bool _paletteOpen;

    /// <summary>Ctrl+K 的开关：开着就关（再按一次回主界面），关着就开。处理器登记在 App（经 HotkeyService 分派）。</summary>
    public void TogglePalette()
    {
        if (_paletteOpen) ClosePalette();
        else OpenPalette();
    }

    private void OpenPalette()
    {
        _paletteOpen = true;
        PaletteInput.Text = string.Empty;
        FilterPalette(string.Empty);   // 空查询＝全部可见命令，选中第一行
        PaletteOverlay.Visibility = Visibility.Visible;
        PaletteInput.Focus(FocusState.Programmatic);
    }

    private void ClosePalette()
    {
        if (!_paletteOpen) return;
        _paletteOpen = false;
        PaletteOverlay.Visibility = Visibility.Collapsed;
    }

    /// <summary>
    /// 面板打开/输入变化时重建行集：先过「入口可见性」再过「文字匹配」。
    /// 「热榜/RSS」是可选浏览面——导航项整个藏起来时命令也藏（入口没了还出现在命令面板里，
    /// 点进去只会说「未开启」，是 P-54 口径的反面：入口与内容必须同进退）。
    /// </summary>
    private void FilterPalette(string text)
    {
        var needle = (text ?? string.Empty).Trim();
        _paletteRows.Clear();
        foreach (var cmd in CommandPaletteCommands.All)
        {
            if (!IsPaletteCommandKeyVisible(cmd.Key)) continue;
            var title = Locale.T(cmd.Key);
            if (needle.Length > 0 && !title.Contains(needle, StringComparison.OrdinalIgnoreCase)) continue;
            _paletteRows.Add(new PaletteRow(cmd, title));
        }
        PaletteEmpty.Visibility = _paletteRows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        // 收窄后回到第一行：上一轮选中第 5 行、这一轮只剩 2 行时，留着旧号＝Enter 扑空
        PaletteList.SelectedIndex = _paletteRows.Count > 0 ? 0 : -1;
        // 视口跟着回顶（片341·段二 E）：选中号回到 0 不代表视口回到 0——
        // 上一轮把列表滚到第 8 行、这一轮收窄到 3 行，视口仍停在滚动底部，第一行在视口外＝看不见的选中
        if (_paletteRows.Count > 0) PaletteList.ScrollIntoView(_paletteRows[0]);
    }

    /// <summary>
    /// 这条命令此刻进不进得来（P-54 口径：入口与内容同进退）。按键判——片354 起两颗入口共用一道闸：
    /// 面板路径（FilterPalette 过滤行集）与直达路径（RunPaletteCommand 的加速键）都问它，
    /// 收对象还是收键会在第二颗入口面前被迫拆一份对象出来。
    /// </summary>
    private bool IsPaletteCommandKeyVisible(string key) => key switch
    {
        "nav.trending" => NavTrendingItem.Visibility == Visibility.Visible,
        "nav.rss" => NavRssItem.Visibility == Visibility.Visible,
        // 画板两颗与设置开关同进退（片366）：开关关掉时托盘整条消失（「假入口」裁决），
        // 面板里留着就是「点得出却没板可开」——面板与直达键两条路都过这一道。
        "tray.boards" or "tray.boardsNew" => _settings.LoadBoardsEnabled(),
        _ => true,
    };

    /// <summary>
    /// 面板执行的唯一 switch：按命令身份（＝词表键）分派到已有路由。执行后必关面板（快进快出）。
    /// 片354 起 public：热键直达（<c>palette.run:</c> 加速键）经 App 的 handler 走进同一颗 switch——
    /// 两颗入口一条执行路，面板 Enter 与直达键做的事不可能分家。
    /// </summary>
    public void RunPaletteCommand(string key)
    {
        ClosePalette();
        // 可见性同进退：入口藏起来的命令（热榜/RSS 未开启时）直达键按下也不执行。
        // 面板路径在 FilterPalette 已滤过一遍，这里再判一次对它是幂等；直达路径只有这一道闸。
        if (!IsPaletteCommandKeyVisible(key)) return;
        switch (key)
        {
            case "nav.tree": NavigateTo("tree"); break;
            case "nav.tags": NavigateTo("tags"); break;
            case "nav.activity": NavigateTo("activity"); break;
            case "nav.research": NavigateTo("research"); break;
            case "nav.hidden": NavigateTo("hidden"); break;
            case "nav.snapshot": NavigateTo("snapshot"); break;
            case "nav.clipboard": NavigateTo("clipboard"); break;
            case "nav.trending": NavigateTo("trending"); break;
            case "nav.rss": NavigateTo("rss"); break;
            case "tray.settings": OpenSettingsPage(); break;
            case "top.sync": _ = DoSyncAsync(); break;
            case "top.themeLabel": CycleTheme(); break;
            // gist 收藏管理面（片346·P-318 第二刀）：交回 Helper 那条唯一路——
            // 与设置页清单卡按钮同一颗面（GistBookmarkActions.ManageAsync），入口两颗面一颗。
            case "gist.palette": _ = GistBookmarkActions.ManageAsync(RootGrid.XamlRoot); break;
            // 画板两颗（片366·P-310 第三刀）：交回托盘那两颗入口共用的同一条起窗路——
            // 续上（最近动过的那块板）与新开各一颗，⛔ 面板里另起第二份 BoardsWindows.OpenSceneAsync。
            case "tray.boards": _ = OpenBoardsWindowAsync(resumeLast: true); break;
            case "tray.boardsNew": _ = OpenBoardsWindowAsync(resumeLast: false); break;
            // 组件面板开关（片366）：与顶栏组件菜单那颗同一动作同一键——面板行名自明（「显示/隐藏全部组件」）。
            case "widget.menuToggleAll": _ = _widgetManager.ToggleAllAsync(); break;
            // 每周 digest（片378·P-332·谱⑲）：交回 Helper 那条唯一路（预览＋导出同一扇窗）——
            // 命令面板行名与窗标题同一颗键（digest.weekly），入口一颗面一颗。
            case "digest.weekly": _ = WeeklyDigestActions.ShowAsync(RootGrid.XamlRoot); break;
        }
    }

    // ── 面板 UI 事件 ──

    private void PaletteInput_TextChanged(object sender, TextChangedEventArgs e)
        => FilterPalette(PaletteInput.Text);

    private void PaletteInput_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        switch (e.Key)
        {
            case Windows.System.VirtualKey.Up:
                e.Handled = true;
                if (PaletteList.SelectedIndex > 0) PaletteList.SelectedIndex--;
                // 选中项滚进视口（片341·段二 E）：只改号不滚动＝按 ↓ 按到视口外，
                // 选中行在屏幕底下走，Enter 执行的是一行用户看不见的命令
                PaletteList.ScrollIntoView(PaletteList.SelectedItem);
                break;
            case Windows.System.VirtualKey.Down:
                e.Handled = true;
                if (PaletteList.SelectedIndex < _paletteRows.Count - 1) PaletteList.SelectedIndex++;
                PaletteList.ScrollIntoView(PaletteList.SelectedItem);
                break;
            case Windows.System.VirtualKey.Enter:
                e.Handled = true;
                if (PaletteList.SelectedItem is PaletteRow row) RunPaletteCommand(row.Cmd.Key);
                break;
            case Windows.System.VirtualKey.Escape:
                e.Handled = true;
                ClosePalette();
                break;
        }
    }

    private void PaletteList_ItemClick(object sender, ItemClickEventArgs e)
    {
        // 鼠标用户的直觉：点那行就是执行那行（键盘用户走 Enter）
        if (e.ClickedItem is PaletteRow row) RunPaletteCommand(row.Cmd.Key);
    }

    private void PaletteBackdrop_Click(object sender, RoutedEventArgs e)
        => ClosePalette();

    // ── 窗内唤起键（片339：动态加速键・片354：单颗泛化成一族）──
    // Ctrl+K 不写死在 XAML 里：palette.toggle 与每条面板命令的 palette.run 直达键都进了设置页可改绑的
    // 热键表（⛔ 不走全局注册），这里按「此刻的合并表」把窗内键一族全部重建到 RootGrid 上——
    // 设置页录制中先摘（SuspendPaletteAccelerator），录完/保存后重挂（RefreshPaletteAccelerator），
    // 键位永远与设置页那几行一致。直达键的处理器也走 InvokeAsync（App 里登记）——与全局热键同一条分派路。
    private readonly List<KeyboardAccelerator> _paletteAccelerators = new();

    /// <summary>按合并表里窗内键那一族（palette.toggle＋palette.run:*）重建 RootGrid 上的加速键（没绑的＝不挂）。</summary>
    public void RefreshPaletteAccelerator()
    {
        SuspendPaletteAccelerator();
        foreach (var (action, g) in _settings.GetInWindowGestures())
        {
            var accelerator = new KeyboardAccelerator
            {
                Key = (Windows.System.VirtualKey)g.VirtualKey,
                Modifiers = MapInWindowModifiers(g.Modifiers),
            };
            var captured = action;
            accelerator.Invoked += (sender, args) =>
            {
                args.Handled = true;
                _ = App.Services.GetRequiredService<HotkeyService>().InvokeAsync(captured);
            };
            RootGrid.KeyboardAccelerators.Add(accelerator);
            _paletteAccelerators.Add(accelerator);
        }
    }

    /// <summary>摘掉全部窗内加速键（设置页开始录制前调）：录键时按下的组合不该顺手把面板开了、命令跑了。</summary>
    public void SuspendPaletteAccelerator()
    {
        foreach (var accelerator in _paletteAccelerators)
            RootGrid.KeyboardAccelerators.Remove(accelerator);
        _paletteAccelerators.Clear();
    }

    /// <summary>
    /// 全局热键的修饰键位 → 加速键的 <see cref="Windows.System.VirtualKeyModifiers"/>。
    /// NoRepeat 是 RegisterHotKey 的「按住不连发」记号，加速键没有这一位，剥掉。
    /// </summary>
    private static Windows.System.VirtualKeyModifiers MapInWindowModifiers(HotkeyModifiers modifiers)
    {
        var mapped = Windows.System.VirtualKeyModifiers.None;
        if ((modifiers & HotkeyModifiers.Alt) != 0) mapped |= Windows.System.VirtualKeyModifiers.Menu;
        if ((modifiers & HotkeyModifiers.Control) != 0) mapped |= Windows.System.VirtualKeyModifiers.Control;
        if ((modifiers & HotkeyModifiers.Shift) != 0) mapped |= Windows.System.VirtualKeyModifiers.Shift;
        if ((modifiers & HotkeyModifiers.Windows) != 0) mapped |= Windows.System.VirtualKeyModifiers.Windows;
        return mapped;
    }
}
