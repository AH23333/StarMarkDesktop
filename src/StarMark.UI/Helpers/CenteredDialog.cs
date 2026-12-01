#nullable enable
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.UI;
using WinRT.Interop;
using StarMark.Abstractions.I18n;
using StarMark.UI;
using StarMark.UI.Views;

namespace StarMark.UI.Helpers;

/// <summary>
/// 屏幕中央的独立顶层对话框窗口。
/// <para>
/// 为什么不用 <c>ContentDialog</c>：组件窗口往往只有 200×150 这么大，
/// 挂在组件 <c>XamlRoot</c> 上的 ContentDialog 会被窗口边界裁掉——用户点「保存当前组件布局…」
/// 时看到的是一个几乎看不见的弹窗（DeskBox 在小组件里同样刻意避开 ContentDialog）。
/// 这里改为新建一个无边框小窗口：居中于屏幕、置顶显示、尺寸足够，永远看得见。
/// </para>
/// <para>
/// 所有窗口都「整窗可拖拽」且支持「按 key 去重（不可重复打开同一功能弹窗）」——
/// 这是统一把主界面/组件内的 ContentDialog 迁出来的硬性要求（参考组件外观编辑器）。
/// 主题统一按用户「设置里存的偏好」套用（<see cref="ThemeManager.Apply"/>），
/// 而非继承宿主窗口的主题，从根本上消除「弹窗始终为深色」的问题。
/// </para>
/// </summary>
public static class CenteredDialog
{
    private const double DialogWidth = 440;

    /// <summary>通用内容弹窗的返回结果：Committed=主按钮；Secondary=次按钮；Cancelled=取消/关闭。</summary>
    public enum HostedDialogResult
    {
        Committed,
        Secondary,
        Cancelled,
    }

    // 去重注册表：同一个 dedupeKey 只允许一个窗口存在，重复打开时置顶已有窗口。
    private static readonly Dictionary<string, Window> _openByKey = new();
    private static readonly object _keyLock = new();

    private static bool IsOpen(string key, out Window? win)
    {
        lock (_keyLock) return _openByKey.TryGetValue(key, out win);
    }
    private static void RegisterOpen(string key, Window win)
    {
        lock (_keyLock) _openByKey[key] = win;
    }
    private static void RemoveOpen(string key)
    {
        lock (_keyLock) _openByKey.Remove(key);
    }

    /// <summary>
    /// 居中顶层输入对话框。返回用户输入（取消 / 关闭返回 null）。
    /// </summary>
    public static Task<string?> PromptAsync(
        LocMessage title,
        LocMessage? message = null,
        LocMessage? placeholder = null,
        // ⚠ 这一颗⛔ 换成 LocMessage：它是输入框里那个**用户会改的值**（数据），不是标签——
        //   贴进重贴名单会在换语言那一刻盖掉他正在打的字（LocText 类注释第②条）。
        string? defaultText = null,
        LocMessage? primaryText = null,
        LocMessage? cancelText = null,
        Window? owner = null)
    {
        var tcs = new TaskCompletionSource<string?>();
        var box = new TextBox
        {
            Text = defaultText ?? string.Empty,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 8, 0, 0),
        };
        box.Select(box.Text.Length, 0);
        if (placeholder != null) LocText.SetPlaceholderKey(box, placeholder.Key, placeholder.Args ?? Array.Empty<object?>());

        double height = 150 + (message is null ? 0 : 48) + 62;
        var win = BuildWindow(title, message, height, owner);

        void Finish(string? result)
        {
            if (tcs.Task.IsCompleted) return;
            tcs.TrySetResult(result);
            SafeClose(win);
        }

        // 没点名就交表里那颗动词（批次 WI-52·P-183）：这颗工厂曾把「确定／取消」各抄两份，
        // 而工厂里的字⛔ 在任何一颗屏幕尺的射程内（它既不调取词出口、也不是宿主档自己的字面量——坑表 #387）。
        var primary = MakeButton(primaryText ?? LocMessage.Of("dialog.ok"), true);
        var cancel = MakeButton(cancelText ?? LocMessage.Of("dialog.cancel"), false);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 14, 0, 0),
            Children = { cancel, primary },
        };

        var content = new StackPanel
        {
            Children =
            {
                MakeTitle(title),
                MakeMessage(message),
                box,
                buttons,
            },
        };

        primary.Click += (_, _) => Finish(string.IsNullOrWhiteSpace(box.Text) ? null : box.Text.Trim());
        cancel.Click += (_, _) => Finish(null);
        // Esc 关窗走 Mount→MountCore 的根级隧道（点11·段二：挂输入框上焦点一 Tab 走就够不着）。
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Enter) { e.Handled = true; Finish(string.IsNullOrWhiteSpace(box.Text) ? null : box.Text.Trim()); }
        };

        Mount(win, content, height, owner, () => Finish(null), () => Finish(null));
        DispatcherHelper(() => box.Focus(FocusState.Programmatic));
        return tcs.Task;
    }

    /// <summary>居中顶层确认对话框（确认返回 true）。</summary>
    public static Task<bool> ConfirmAsync(
        LocMessage title,
        LocMessage message,
        LocMessage? primaryText = null,
        LocMessage? cancelText = null,
        Window? owner = null,
        string? dedupeKey = null)
    {
        // 不可重复：同一 key 已开则置顶并返回 false（重复调用方据此不执行破坏性动作）
        if (dedupeKey != null && IsOpen(dedupeKey, out var existing) && existing is not null)
        {
            try { WindowInterop.SetForegroundWindow(WindowInterop.GetHwnd(existing)); } catch { }
            return Task.FromResult(false);
        }

        var tcs = new TaskCompletionSource<bool>();
        double height = 150 + (string.IsNullOrWhiteSpace(message.Key) ? 0 : 60);
        var win = BuildWindow(title, message, height, owner);
        if (dedupeKey != null) RegisterOpen(dedupeKey, win);

        void Finish(bool result)
        {
            if (tcs.Task.IsCompleted) return;
            tcs.TrySetResult(result);
            if (dedupeKey != null) RemoveOpen(dedupeKey);
            SafeClose(win);
        }

        var primary = MakeButton(primaryText ?? LocMessage.Of("dialog.ok"), true);
        var cancel = MakeButton(cancelText ?? LocMessage.Of("dialog.cancel"), false);
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 14, 0, 0),
            Children = { cancel, primary },
        };

        var content = new StackPanel { Children = { MakeTitle(title), MakeMessage(message), buttons } };
        primary.Click += (_, _) => Finish(true);
        cancel.Click += (_, _) => Finish(false);

        // Esc 关窗走根级隧道（点11·段二实锤：旧版把 Esc 绑在 primary、初始焦点却在 cancel——刚开就按 Esc 是哑的）。
        Mount(win, content, height, owner, () => { if (dedupeKey != null) RemoveOpen(dedupeKey); Finish(false); }, () => Finish(false));
        DispatcherHelper(() => cancel.Focus(FocusState.Programmatic));
        return tcs.Task;
    }

    /// <summary>
    /// 居中顶层三选一确认对话框（P-322·片338）：主按钮＝危险的「删」、次按钮＝温和替代（如「只隐藏不删除」）、
    /// 取消／Esc＝什么都不做。返回 <see cref="HostedDialogResult"/>：Committed＝真删、Secondary＝温和替代、Cancelled＝不动。
    /// 焦点纪律同确认框：先聚焦取消（危险动作的安全默认）。
    /// </summary>
    public static Task<HostedDialogResult> ConfirmThreeWayAsync(
        LocMessage title,
        LocMessage message,
        LocMessage secondaryText,
        LocMessage? primaryText = null,
        LocMessage? cancelText = null,
        Window? owner = null,
        string? dedupeKey = null)
    {
        // 不可重复：同一 key 已开则置顶并返回 Cancelled（调用方据此不执行破坏性动作）
        if (dedupeKey != null && IsOpen(dedupeKey, out var existing) && existing is not null)
        {
            try { WindowInterop.SetForegroundWindow(WindowInterop.GetHwnd(existing)); } catch { }
            return Task.FromResult(HostedDialogResult.Cancelled);
        }

        var tcs = new TaskCompletionSource<HostedDialogResult>();
        double height = 150 + (string.IsNullOrWhiteSpace(message.Key) ? 0 : 60);
        var win = BuildWindow(title, message, height, owner);
        if (dedupeKey != null) RegisterOpen(dedupeKey, win);

        void Finish(HostedDialogResult result)
        {
            if (tcs.Task.IsCompleted) return;
            tcs.TrySetResult(result);
            if (dedupeKey != null) RemoveOpen(dedupeKey);
            SafeClose(win);
        }

        var primary = MakeButton(primaryText ?? LocMessage.Of("dialog.ok"), true);
        var secondary = MakeButton(secondaryText, false);
        var cancel = MakeButton(cancelText ?? LocMessage.Of("dialog.cancel"), false);
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 14, 0, 0),
            Children = { cancel, secondary, primary },
        };

        var content = new StackPanel { Children = { MakeTitle(title), MakeMessage(message), buttons } };
        primary.Click += (_, _) => Finish(HostedDialogResult.Committed);
        secondary.Click += (_, _) => Finish(HostedDialogResult.Secondary);
        cancel.Click += (_, _) => Finish(HostedDialogResult.Cancelled);

        // Esc 关窗走根级隧道（点11·段二那条腿）：取消＝什么都不做。
        Mount(win, content, height, owner, () => { if (dedupeKey != null) RemoveOpen(dedupeKey); Finish(HostedDialogResult.Cancelled); }, () => Finish(HostedDialogResult.Cancelled));
        DispatcherHelper(() => cancel.Focus(FocusState.Programmatic));
        return tcs.Task;
    }

    /// <summary>居中顶层提示框。</summary>
    public static Task MessageAsync(LocMessage title, LocMessage message, Window? owner = null)
    {
        var tcs = new TaskCompletionSource<bool>();
        double height = 150 + (string.IsNullOrWhiteSpace(message.Key) ? 0 : 60);
        var win = BuildWindow(title, message, height, owner);

        void Finish()
        {
            if (tcs.Task.IsCompleted) return;
            tcs.TrySetResult(true);
            SafeClose(win);
        }

        var ok = MakeButton(LocMessage.Of("dialog.gotIt"), true);
        var content = new StackPanel
        {
            Children =
            {
                MakeTitle(title),
                MakeMessage(message),
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 14, 0, 0),
                    Children = { ok },
                },
            },
        };
        ok.Click += (_, _) => Finish();
        ok.KeyDown += (_, e) => { if (e.Key is Windows.System.VirtualKey.Enter) { e.Handled = true; Finish(); } };

        Mount(win, content, height, owner, Finish, Finish);
        DispatcherHelper(() => ok.Focus(FocusState.Programmatic));
        return tcs.Task;
    }

    /// <summary>
    /// 居中顶层「通用内容」弹窗：承载任意 <see cref="FrameworkElement"/>（编辑框 / 标签编辑器 / 预览宿主等），
    /// 主界面与组件的所有功能弹窗统一走这里，从而变成外部、以屏幕为中心、可拖动、不可重复的窗口。
    /// <para>
    /// 返回 <see cref="HostedDialogResult"/>：调用方在 <see cref="HostedDialogResult.Committed"/> 时读取
    /// 自己传入的 <paramref name="content"/> 引用（弹窗关闭后该引用仍有效）拿到用户输入。
    /// </para>
    /// </summary>
    /// <param name="title">标题。</param>
    /// <param name="content">承载的内容元素（调用方持有引用，提交后自行读取其值）。</param>
    /// <param name="owner">发起窗口（用于决定居中显示器）；null 取主显示器。</param>
    /// <param name="dedupeKey">去重键；非空时同 key 只允许一个窗口，重复调用置顶已有窗口并返回 Cancelled。</param>
    /// <param name="width">窗口逻辑宽（px，不含 DPI）。</param>
    /// <param name="height">窗口逻辑高（px，不含 DPI）。</param>
    /// <param name="primaryText">主按钮文字（null=不显示；<b>默认不显示</b>——要那颗按钮就自己点名那颗词）。</param>
    /// <param name="secondaryText">次按钮文字（null=不显示，用于三选一场景如导入备份）。</param>
    /// <param name="cancelText">取消/关闭按钮文字（null=不显示；默认同 primaryText，不显示）。</param>
    public static Task<HostedDialogResult> ShowContentAsync(
        LocMessage title,
        FrameworkElement content,
        Window? owner = null,
        string? dedupeKey = null,
        double width = 440,
        double height = 360,
        // ⚠ 这三颗的 null 说的是"这颗按钮不出现"，所以⛔ 再让 null 兼作"用默认那两个字"（一颗哨兵两义＝迟早贴错）。
        //   工厂原先把「确定／取消」写成默认值，而那是四把屏幕尺都看不见的一处措辞（批次 WI-52·坑表 #387）：
        //   它既不调取词出口，也不是某个宿主档自己的字面量——要默认字的那颗调用方现在自己点名表里的键。
        LocMessage? primaryText = null,
        LocMessage? secondaryText = null,
        LocMessage? cancelText = null)
    {
        // 不可重复：同一 key 已开则置顶已有窗口，丢弃本次重复请求（返回 Cancelled，调用方据此不落库）
        if (dedupeKey != null && IsOpen(dedupeKey, out var existing) && existing is not null)
        {
            try { WindowInterop.SetForegroundWindow(WindowInterop.GetHwnd(existing)); } catch { }
            return Task.FromResult(HostedDialogResult.Cancelled);
        }

        var tcs = new TaskCompletionSource<HostedDialogResult>();
        var win = BuildWindow(title, null, height, owner);
        if (dedupeKey != null) RegisterOpen(dedupeKey, win);

        void Finish(HostedDialogResult r)
        {
            if (tcs.Task.IsCompleted) return;
            tcs.TrySetResult(r);
            if (dedupeKey != null) RemoveOpen(dedupeKey);
            SafeClose(win);
        }

        // 三段式网格：标题(上) / 内容(中间 * 占满、被窗口尺寸夹住) / 按钮(下)。
        // 用 Grid 而非 StackPanel：内容再大也不会把按钮挤出固定尺寸的窗外，保证按钮始终可见。
        var layout = new Grid { Margin = new Thickness(4) };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var titleBlock = MakeTitle(title);
        Grid.SetRow(titleBlock, 0);
        layout.Children.Add(titleBlock);

        // 内容单元格：占满中间 * 行并被窗口夹住；内容随单元格拉伸填充，不会溢出盖住按钮。
        var contentCell = new Border
        {
            Child = content,
            Margin = new Thickness(0, 12, 0, 0),
        };
        Grid.SetRow(contentCell, 1);
        layout.Children.Add(contentCell);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 12, 0, 0),
        };
        Button? primary = null, secondary = null, cancel = null;
        if (cancelText != null) { cancel = MakeButton(cancelText, false); buttons.Children.Add(cancel); }
        if (secondaryText != null) { secondary = MakeButton(secondaryText, false); buttons.Children.Add(secondary); }
        if (primaryText != null) { primary = MakeButton(primaryText, true); buttons.Children.Add(primary); }
        Grid.SetRow(buttons, 2);
        layout.Children.Add(buttons);

        if (cancel != null) cancel.Click += (_, _) => Finish(HostedDialogResult.Cancelled);
        if (secondary != null) secondary.Click += (_, _) => Finish(HostedDialogResult.Secondary);
        if (primary != null) primary.Click += (_, _) => Finish(HostedDialogResult.Committed);

        var grid = BuildCard(layout);
        // Esc 关闭（无主按钮时也允许关闭）：走 MountCore 挂在窗根的 PreviewKeyDown 隧道——
        // 旧冒泡版会被先拿到焦点的子元素截在半路，隧道版从根先收（点11·段二）。
        MountCore(win, grid, width, height, owner, () =>
        {
            if (dedupeKey != null) RemoveOpen(dedupeKey);
            Finish(HostedDialogResult.Cancelled);
        }, () => Finish(HostedDialogResult.Cancelled));
        DispatcherHelper(() => (primary ?? cancel ?? content as Control)?.Focus(FocusState.Programmatic));
        return tcs.Task;
    }

    // ───────────────────────── 弹窗主题同步 ─────────────────────────

    /// <summary>一处"按主题资源上色"的属性：切主题时用它把画刷按新主题重解析并写回。</summary>
    private sealed record BrushSlot(DependencyObject Target, DependencyProperty Prop, string Key, Color Fallback);

    /// <summary>
    /// 仍打开的顶层弹窗 → 该弹窗里代码上色的属性清单。
    /// <para>
    /// 为什么必须自己管：弹窗是独立 Window，应用级主题在首个窗口创建时即冻结，运行期切深浅色
    /// 只是显式盖各窗口根的 RequestedTheme（<see cref="ThemeManager.Apply"/>），既不会传导到别的
    /// 窗口，也不会重解析<b>代码</b>里赋给标题/正文/主按钮的画刷——于是"切换主题时所有弹窗都不跟随"。
    /// WinUI 3 又没给代码侧留 <c>SetResourceReference</c>（只有 XAML 的 {ThemeResource} 会动态重解析），
    /// 所以构建期把这些属性登记成清单，切换时统一按新主题重放。
    /// </para>
    /// </summary>
    private static readonly Dictionary<Window, IReadOnlyList<BrushSlot>> _openDialogs = new();

    private static readonly List<BrushSlot> _buildSlots = new();

    /// <summary>登记一个仍打开的顶层弹窗（其 Closed 时自动注销）；构建期攒下的上色属性归到它名下。</summary>
    public static void TrackForThemeSync(Window win)
    {
        IReadOnlyList<BrushSlot> slots;
        lock (_buildSlots)
        {
            slots = _buildSlots.ToArray();
            _buildSlots.Clear();
        }
        lock (_openDialogs) _openDialogs[win] = slots;
        win.Closed += (_, _) => { lock (_openDialogs) _openDialogs.Remove(win); };
    }

    /// <summary>主题切换后重刷所有仍打开的弹窗（主窗口 <c>RefreshAppearance</c> 调用）。</summary>
    public static void ApplyThemeToOpenDialogs(ThemePreference pref)
    {
        var theme = ThemeManager.ResolveEffectiveTheme(pref);
        Window[] snapshot;
        IReadOnlyList<BrushSlot>[] slots;
        lock (_openDialogs)
        {
            snapshot = _openDialogs.Keys.ToArray();
            slots = _openDialogs.Values.ToArray();
        }
        for (var i = 0; i < snapshot.Length; i++)
        {
            var win = snapshot[i];
            // 弹窗可能正在关闭过程中（Closed 尚未摘除登记），单个失败不该影响其余窗口。
            try
            {
                ThemeManager.Apply(win, pref);   // 卡片背景/边框等 {ThemeResource} 部分随根主题重解析
                foreach (var slot in slots[i])
                    slot.Target.SetValue(slot.Prop,
                        ThemeBrush.For(theme, slot.Key) ?? new SolidColorBrush(slot.Fallback));
            }
            catch (Exception ex) { StarMark.Abstractions.StarLog.Error("弹窗主题同步失败", ex); }
        }
    }

    private static Window BuildWindow(LocMessage title, LocMessage? message, double height, Window? owner)
    {
        // Alt+Tab／任务栏那颗标题也交身份：窗口标题⛔ 写死成品字（✅WI-36 那张名单，订阅点仍只有 LocText 一处）
        var win = new Window();
        LocText.SetWindowTitle(win, title.Key, title.Args);
        return win;
    }

    private static void Mount(Window win, StackPanel content, double height, Window? owner, System.Action onClosed, System.Action? onEsc = null)
    {
        var grid = BuildCard(content);
        MountCore(win, grid, DialogWidth, height, owner, onClosed, onEsc);
    }

    /// <summary>把卡片（Border 套内容）放进整窗可拖拽的容器，并居中、置顶、去默认边框、圆角。</summary>
    private static void MountCore(Window win, FrameworkElement root, double width, double height, Window? owner, System.Action onClosed, System.Action? onEsc = null)
    {
        win.Content = root;
        // Esc 从窗根截获（点11·段二）：PreviewKeyDown 是隧道事件——焦点在窗内任意子元素都先到根，
        // 子元素（含打开的下拉）吞不掉；四颗工厂共用这一条关窗腿（onEsc=null＝调用方自己管）。
        if (onEsc != null) root.PreviewKeyDown += (_, e) => { if (e.Key == Windows.System.VirtualKey.Escape) { e.Handled = true; onEsc(); } };
        // 第一件事就是把窗口登记进主题同步表：它顺带取走本次构建登记的 BrushSlot。
        // 放在最前而不是最后，是为了让"中途原生调用抛异常"时这些槽不会滞留在全局暂存里、
        // 被下一个弹窗的 TrackForThemeSync 误当成自己的（跨弹窗串色）。
        TrackForThemeSync(win);
        // 必须显式把窗口根 RequestedTheme 套成「用户存储主题」：新建窗口默认继承已冻结的应用级主题，
        // 用户运行期切换深浅色后应用级主题不变、且窗口 Content 在 BuildWindow 时尚为 null（Apply 会落空），
        // 不在这里补设就会让弹窗停留在旧主题——这正是「弹窗始终为深色」的根因之一。
        try { ThemeManager.Apply(win, new SettingsStore().LoadTheme()); } catch { }
        try
        {
            WindowInterop.RemoveDefaultWindowFrame(win);
            MakeWindowDraggable(win, root);   // 整窗可拖动（避开输入控件）
            var scale = WindowInterop.GetScale(win);
            var w = (int)(width * scale);
            var h = (int)(height * scale);
            // 以「发起弹窗的窗口所在显示器」为基准居中；无 owner 时取主显示器
            var work = owner is null ? WindowInterop.GetWorkArea(win) : WindowInterop.GetWorkArea(owner);
            var x = work.X + Math.Max(0, (work.Width - w) / 2);
            var y = work.Y + Math.Max(0, (work.Height - h) / 2);
            win.AppWindow.MoveAndResize(new RectInt32(x, y, w, h));

            // 必须在 MoveAndResize 之后按真实物理尺寸裁圆角：先裁再缩放会让区域与窗口不符。
            // SetWindowRgn 真正物理裁切无黑角，取代 DWM 仅靠视觉圆角（无边框窗口会留下四角黑块）。
            WindowInterop.SetRoundedWindowRegion(win, 10);

            win.Closed += (_, _) => onClosed();
            win.Activate();
            WindowInterop.SetTopmost(win, true);
            try { WindowInterop.SetForegroundWindow(WindowInterop.GetHwnd(win)); } catch { }
            // 拿到输入焦点后再取消置顶，避免它永远压住其它窗口
            WindowInterop.SetTopmost(win, false);
        }
        catch (Exception ex)
        {
            // dedupe key 在进 MountCore 之前就登记了，而摘除它的 Closed 处理要等 win.Closed 挂上才有。
            // 装配途中抛异常若不收这个尾，该 key 会永久占位 ⇒ 用户之后每次点同一个弹窗都"没反应、无日志"。
            StarMark.Abstractions.StarLog.Error("弹窗装配失败（已回收去重登记并关闭窗口）", ex);
            onClosed();
            SafeClose(win);
        }
    }

    /// <summary>卡片：单张圆角 Border 外壳（背景/边框走 XAML ThemeResource，跟随窗口根 RequestedTheme），
    /// 直接作为窗口根内容——整窗按同一半径裁成圆角矩形，避免双层叠加的灰色观感。</summary>
    private static PopupCard BuildCard(UIElement content)
    {
        return new PopupCard { CardContent = content };
    }

    private static TextBlock MakeTitle(LocMessage title)
    {
        var tb = new TextBlock
        {
            FontSize = 16,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
        };
        LocText.SetMessage(tb, title);        // 贴上屏幕那一刻取词，换语言由 LocText 重贴
        Paint(tb, TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush", Colors.Black);
        return tb;
    }

    /// <summary>把用户「设置里存的」主题偏好折算成窗口实际渲染的 <see cref="ElementTheme"/>，
    /// 让代码侧解析的画笔与窗口根元素的 RequestedTheme 完全一致（消除弹窗主题错乱）。</summary>
    private static ElementTheme EffectiveTheme()
        => ThemeManager.ResolveEffectiveTheme(Store.LoadTheme());

    /// <summary>同一个 SettingsStore 单例（DI 里已注册）：本类的上色路径每个弹窗要走 4~5 次，
    /// 每次 new 一个实例等于绕开它的实例级缓存、重新读盘并反序列化整个 settings.json。</summary>
    private static SettingsStore Store =>
        App.Services is { } sp
            ? Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
                .GetService<SettingsStore>(sp) ?? new SettingsStore()
            : new SettingsStore();

    private static Brush Brush(string key, Color fallback)
        => ThemeBrush.For(EffectiveTheme(), key) ?? new SolidColorBrush(fallback);

    /// <summary>
    /// 按当前主题给某个属性上一次色，并把它登记进 <see cref="_buildSlots"/>：
    /// 代码赋的画刷不会随主题自动重解析（WinUI 3 无代码侧 SetResourceReference），
    /// 切主题时由 <see cref="ApplyThemeToOpenDialogs"/> 按新主题重放一遍。
    /// </summary>
    private static void Paint(DependencyObject target, DependencyProperty prop, string key, Color fallback)
    {
        target.SetValue(prop, Brush(key, fallback));
        lock (_buildSlots) _buildSlots.Add(new BrushSlot(target, prop, key, fallback));
    }

    private static UIElement MakeMessage(LocMessage? message)
    {
        if (message is null) return new Grid { Height = 0 };
        var tb = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
            Opacity = 0.85,
            FontSize = 13,
        };
        LocText.SetMessage(tb, message);
        Paint(tb, TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush", Colors.Gray);
        return tb;
    }

    private static Button MakeButton(LocMessage text, bool accent)
    {
        var btn = new Button
        {
            MinWidth = 92,
            Padding = new Thickness(12, 5, 12, 5),
            CornerRadius = new CornerRadius(6),
        };
        LocText.SetMessage(btn, text);        // Button 没有 Header ⇒ 名单挑中的是 Content
        if (accent)
        {
            Paint(btn, Control.BackgroundProperty, "AccentFillColorDefaultBrush", Colors.RoyalBlue);
            Paint(btn, Control.ForegroundProperty, "TextOnAccentFillColorPrimaryBrush", Colors.White);
        }
        return btn;
    }

    private static void SafeClose(Window win)
    {
        try { win.Close(); }
        catch { /* 已经关了 */ }
    }

    private static void DispatcherHelper(System.Action action)
    {
        try { Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() => action()); }
        catch { try { action(); } catch { } }
    }

    // ───────────────────────── 拖拽 ─────────────────────────
    // 与组件外观编辑器同一套「整窗可拖拽」实现：落在输入控件上放行，落在留白/展示区则可拖动窗口。

    private static void MakeWindowDraggable(Window owner, FrameworkElement surface)
    {
        WindowInterop.POINT start = default;
        RectInt32 rect = default;
        bool dragging = false;

        surface.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(surface).Properties.IsRightButtonPressed) return;  // 右键留给菜单/取色
            if (IsInputControl(e.OriginalSource as DependencyObject)) return;        // 输入控件优先，不劫持
            dragging = true;
            WindowInterop.GetCursorPos(out start);
            rect = WindowInterop.GetWindowRect(owner);
            try { surface.CapturePointer(e.Pointer); } catch { }
            e.Handled = true;
        };
        surface.PointerMoved += (_, e) =>
        {
            if (!dragging) return;
            WindowInterop.GetCursorPos(out var p);
            owner.AppWindow.MoveAndResize(new RectInt32(
                rect.X + p.X - start.X, rect.Y + p.Y - start.Y, rect.Width, rect.Height));
            e.Handled = true;
        };
        surface.PointerReleased += (_, e) =>
        {
            if (!dragging) return;
            dragging = false;
            try { surface.ReleasePointerCapture(e.Pointer); } catch { }
        };
        surface.PointerCanceled += (_, e) =>
        {
            if (!dragging) return;
            dragging = false;
            try { surface.ReleasePointerCapture(e.Pointer); } catch { }
        };
    }

    private static bool IsInputControl(DependencyObject? d)
    {
        while (d is not null)
        {
            if (d is Button or RepeatButton or ToggleButton or ToggleSwitch
                or Slider or Thumb or ScrollBar
                or TextBox or RichEditBox or PasswordBox or AutoSuggestBox
                or ComboBox or NumberBox or CheckBox or RadioButton
                or Canvas or ListViewBase or ItemsRepeater or MenuFlyoutPresenter
                or ComboBoxItem or GridViewItem or ListViewItem)
                return true;
            d = VisualTreeHelper.GetParent(d);
        }
        return false;
    }
}
