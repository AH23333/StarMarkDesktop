#nullable enable
using System.Runtime.InteropServices;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using static StarMark.Integrations.SystemTray.NativeMethods;

namespace StarMark.Integrations.SystemTray;

/// <summary>
/// 系统托盘宿主（对标 DeskBox 的 TrayIconService）：
/// 运行时创建一个仅消息窗口承载 NotifyIcon，无需 XAML 窗口或 ApplicationIcon 资源。
/// 左键 / 双击 → 显示主窗口；右键 → 菜单（主窗口、桌面组件增减、设置、退出）。
/// 全局快捷键已迁移到 HotkeyService（注册在 MainWindow 句柄上，支持多动作与冲突允许），此处不再注册。
/// 必须在 UI 线程创建（消息泵分发回调）。
/// </summary>
public sealed class TrayHost : IDisposable
{
    /// <summary>
    /// 托盘「桌面组件」子菜单要列出的行，<b>由宿主从组件注册表注入</b>。
    /// <para>
    /// 这里原先是一份手写的 5 条标题数组，而注册表已长出到 12 种组件 ⇒ 7 种在托盘里既看不到也关不掉
    /// （P-62b）。第二份清单必然漂移，所以直接删掉它、只接受注入。没注入时子菜单只剩"全部显示/隐藏"。
    /// </para>
    /// </summary>
    public IReadOnlyList<TrayWidgetItem> WidgetMenuItems { get; set; } = Array.Empty<TrayWidgetItem>();

    public event Action? ShowRequested;
    public event Action? ExitRequested;
    /// <summary>托盘“显示/隐藏全部组件”总开关。</summary>
    public event Action? WidgetsToggleRequested;
    /// <summary>勾选/取消某组件（参数为注入行携带的 WidgetKind 整数值，<b>不是</b>菜单序号）。</summary>
    public event Action<int>? WidgetToggleRequested;
    public event Action? ShowAllWidgetsRequested;
    public event Action? HideAllWidgetsRequested;
    public event Action? SettingsRequested;

    /// <summary>
    /// 宿主在右键那一刻提供的附加命令（渲染在「桌面组件」之后、设置之前）。
    /// <b>用回调而不是属性快照</b>：勾选态（主题、性能模式、开机自启、热键开关）随时在变，
    /// 存成属性就等于"托盘显示的是上一次右键时的状态"——点错了还看不出为什么。
    /// </summary>
    public Func<IReadOnlyList<TrayCommandItem>>? CommandProvider { get; set; }

    /// <summary>附加命令被点击，参数是该条目自带的 Tag（宿主自己的语义编号）。</summary>
    public event Action<int>? CommandInvoked;

    /// <summary>宿主附加命令的号段起点。与 TrayHost 自带的 1001–1004、组件子菜单号段都不重叠。</summary>
    public const int HostCommandBase = 5000;

    /// <summary>
    /// 一条附加命令。<see cref="Tag"/> 交给宿主解释；<b>TrayHost 只按"渲染顺序 + 起始号"发号</b>，
    /// 不让宿主直接给命令号——那样两个来源可能撞号（组件子菜单那次"序号≠kind"的教训同一族）。
    /// <para><paramref name="Children"/> 非空 ⇒ 这一行渲染成子菜单（贴图组用的就是这层）。
    /// 父行自己不发号也不响应点击，但<b>照样占一个号位</b>，否则它后面每一行整体错位一格。</para>
    /// </summary>
    public sealed record TrayCommandItem(
        string Label,
        int Tag,
        bool Checked = false,
        bool SeparatorBefore = false,
        bool Enabled = true,
        IReadOnlyList<TrayCommandItem>? Children = null);

    /// <summary>菜单打开时查询某组件是否已启用（勾选态）；参数同样是 WidgetKind 整数值。</summary>
    public Func<int, bool>? IsWidgetEnabled { get; set; }

    private IntPtr _hwnd;
    private IntPtr _hIcon;
    private bool _added;

    /// <summary>托盘那颗消息-only 窗口的类名（全进程一个，注册见 <see cref="EnsureClassRegistered"/>）。</summary>
    private const string ClassName = "StarMarkTrayMessageWindow";

    /// <summary><c>ERROR_CLASS_ALREADY_EXISTS</c>：第二次注册同名类时唯一的"不是失败"分支（复用，⛔ 抢）。</summary>
    private const int ERROR_CLASS_ALREADY_EXISTS = 1410;

    /// <summary>类只注册一次；委托由静态字段保活——非托管侧只持函数指针，委托一旦被 GC 就是野指针回调。</summary>
    private static WndProcDelegate? _sharedProc;
    private static ushort _classAtom;

    /// <summary>
    /// 当前唯一的派发目标。<b>刻意不走 <c>GWL_USERDATA</c></b>：那颗原生偏移在 SDK 头文件里有两种并存写法，
    /// 取错了既不编译报错也不抛异常，只会让 WndProc 永远读到 0（<c>ClipboardWatcher</c> 卷首那条同一族）。
    /// <para>为什么这一格非静态不可：类名固定，第二次 <c>RegisterClassExW</c> 一律以
    /// <c>ERROR_CLASS_ALREADY_EXISTS</c> 失败，类里留着的仍是<b>第一颗</b>委托——于是第二轮新建的托盘窗口
    /// 把消息全发给上一轮那个实例（托盘「关→开」之后右键就没菜单，而屏幕上看不出任何异常）。
    /// 现在类只注册一次、派发只看 <see cref="_current"/>，每次 <see cref="Initialize"/> 只是换目标。</para>
    /// </summary>
    private static TrayHost? _current;

    public bool Initialize()
    {
        try
        {
            EnsureClassRegistered();
            var hInstance = GetModuleHandleW(null);
            _current = this;

            _hwnd = CreateWindowExW(
                0, ClassName, "StarMark Tray Host", 0,
                0, 0, 0, 0, HWND_MESSAGE, IntPtr.Zero, hInstance, IntPtr.Zero);

            _hIcon = LoadTrayIcon();
            var data = new NOTIFYICONDATA

            {
                cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
                hWnd = _hwnd,
                uID = 1,
                // 取不到图标时宁可少一颗 NIF_ICON，也不交一颗空白句柄过去（下面那行 Error 会把它报出来）。
                uFlags = NIF_MESSAGE | NIF_TIP | (_hIcon != IntPtr.Zero ? NIF_ICON : 0u),
                uCallbackMessage = TRAY_CALLBACK,
                hIcon = _hIcon,
                szTip = Locale.T("tray.tip"),
            };
            _added = Shell_NotifyIconW(NIM_ADD, ref data);
            if (!_added)
            {
                StarLog.Error("[TrayHost] Shell_NotifyIcon NIM_ADD 失败");
                // 半成品收尸（片425）：走到这里时窗口/图标/静态派发目标都已建好，而挂线方
                // （MainWindow.CreateTray）只看得到返回值——不自清就是「托盘没挂上但隐窗+图标
                // 留到进程退出」，静态目标还指着这具半成品。三段清理与 Dispose 同款（那边再走一遍
                // 也安全：全部有 IntPtr.Zero/位标记守卫）。
                if (_hIcon != IntPtr.Zero) { DestroyIcon(_hIcon); _hIcon = IntPtr.Zero; }
                if (_hwnd != IntPtr.Zero) { DestroyWindow(_hwnd); _hwnd = IntPtr.Zero; }
                if (ReferenceEquals(_current, this)) _current = null;
                return false;
            }
            data.uVersion = NOTIFYICON_VERSION_4;
            Shell_NotifyIconW(NIM_SETVERSION, ref data);

            // 全局快捷键不在这里注册：它统一由 HotkeyService 挂在 MainWindow 句柄上
            // （支持多动作 / 允许冲突），TrayHost 曾经也有一个 RegisterHotKey，两边会抢同一手势。
            Locale.Changed += OnLocaleChanged;   // 第二颗订阅（LocText 是第一颗）：tooltip 是 Win32 资源，进不了附带属性那棵树，只能在这里重发
            return true;
        }
        catch (Exception ex)
        {
            StarLog.Error("[TrayHost] 初始化失败", ex);
            return false;
        }
    }

    /// <summary>
    /// 这里<b>不再有"发一条通知"的出口</b>（批次 RV）。原先那一发走系统的"改图标并附一条通知"：
    /// 它在 Windows 11 上<b>返回 TRUE 而屏幕上什么都不显示</b>，而调用方一律把返回值读成"已经提醒过了"
    /// ——于是"提醒了"与"什么都没发生"在日志里长得一模一样，各条兜底分支按构造永不触发。
    /// 提醒统一由 StarMark.UI 的右下角提示卡承担，判据是窗口的实际矩形（可见 + 有尺寸 + 落在某块屏的工作区内）。
    /// </summary>

    /// <summary>本次右键实际渲染出来的宿主命令（点击时用行号回查其 Tag）。</summary>
    private readonly List<TrayCommandItem> _hostCommands = new();

    /// <summary>
    /// 托盘窗口类<b>全进程只注册一次</b>（批次 P-32 ①：以前每次 <c>Initialize</c> 都重注册一次同名类，
    /// 而第二次一律以 <c>ERROR_CLASS_ALREADY_EXISTS</c> 静默失败——类里留着的是<b>第一颗</b>委托，
    /// 于是第二轮的托盘窗口把消息全发给上一轮那个实例）。沿用 <c>ClipboardWatcher</c> 那颗已修好的形状。
    /// </summary>
    private static void EnsureClassRegistered()
    {
        if (_classAtom != 0) return;

        _sharedProc ??= WndProcStatic;
        var wndClass = new WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEX>(),
            lpfnWndProc = _sharedProc,
            hInstance = GetModuleHandleW(null),
            lpszClassName = ClassName,
            hCursor = LoadCursorW(IntPtr.Zero, IDC_ARROW),
        };
        _classAtom = RegisterClassExW(ref wndClass);
        if (_classAtom != 0) return;

        // 1410：本轮之前已有别处注册过（同一进程内"托盘关→开"就是这一支）——复用即可，
        // 因为类里那份委托是静态派发入口，⛔ 绑某个实例。别的失败码说实话：宁可抛，也不带着没注册的类去建窗口。
        var err = Marshal.GetLastWin32Error();
        if (err != ERROR_CLASS_ALREADY_EXISTS)
            throw new System.ComponentModel.Win32Exception(err, "注册托盘消息窗口类失败");
        StarLog.Info("[TrayHost] 托盘窗口类已在场（1410）：复用现有类，派发目标换成本轮实例");
    }

    /// <summary>类里唯一那份入口：按 <see cref="_current"/> 派发给本轮实例；没有实例时交回默认处理。</summary>
    private static IntPtr WndProcStatic(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        => _current is { } host ? host.WndProc(hWnd, msg, wParam, lParam)
                                : DefWindowProcW(hWnd, msg, wParam, lParam);

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        // 原生 WNDPROC 反调托管代码：异常从这儿穿出去既不经 UI 调度器、也不经 DispatcherQueue，
        // Application.UnhandledException 结构上够不到，只能落到 AppDomain（IsTerminating=true）
        // 或直接 fail-fast ⇒ 托盘右键一次就能把常驻应用带走。同类钩子站点都做了包裹，这里补齐。
        try
        {
            if (msg == WM_DESTROY)
            {
                // 只摘自己那颗目标：两轮实例交叠时（旧的还没摘、新的已挂上）这条守卫是唯一防线。
                // ⛔ 在这里再调 DestroyWindow——对同一个句柄二次销毁 Win32 直接返回失败（同一族先例见剪贴板监听窗）。
                if (ReferenceEquals(_current, this)) _current = null;
                return IntPtr.Zero;
            }

            if (msg == TRAY_CALLBACK)
            {
                var mouseMsg = (uint)(lParam.ToInt64() & 0xFFFF);
                switch (mouseMsg)
                {
                    case WM_LBUTTONUP:
                    case WM_LBUTTONDBLCLK:
                        ShowRequested?.Invoke();
                        break;
                    case WM_RBUTTONUP:
                        ShowContextMenu();
                        break;
                }
            }
        }
        catch (Exception ex) { StarLog.Error($"[TrayHost] 窗口过程异常（已吞，避免穿越原生边界杀进程）：msg=0x{msg:x}", ex); }

        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    /// <summary>
    /// 换语言那一刻把 tooltip 重发一遍（NIM_MODIFY）。
    /// <para>语言变更事件全库只有两颗订阅：<c>LocText</c>（XAML 那棵树的重贴）与本类——
    /// tooltip 是 Win32 资源，元素不在任何 XAML 树里，附带属性那套机制够不到它，只能在这里重发。</para>
    /// </summary>
    public void SetTip(string tip)
    {
        if (!_added) return;
        var data = new NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
            hWnd = _hwnd,
            uID = 1,
            uFlags = NIF_TIP,
            szTip = tip,
        };
        Shell_NotifyIconW(NIM_MODIFY, ref data);
    }

    private void OnLocaleChanged() => SetTip(Locale.T("tray.tip"));

    private void ShowContextMenu()
    {
        var menu = CreatePopupMenu();
        int cmd;
        try
        {
            AppendMenuW(menu, MF_STRING, (IntPtr)IDM_SHOW, Locale.T("tray.show"));
            AppendMenuW(menu, MF_SEPARATOR, IntPtr.Zero, null!);
            AppendMenuW(menu, MF_STRING, (IntPtr)IDM_WIDGETS, Locale.T("widget.menuToggleAll"));

            // 桌面组件子菜单：逐项勾选 + 全部显示/隐藏。行由宿主注入（注册表为唯一事实来源）。
            // 勾选态问在子菜单句柄建出来之前：IsWidgetEnabled 是宿主注入的托管回调、会抛，
            // 抛点落在 sub 创建之后、挂进父菜单之前，收尾那一段的 DestroyMenu(父) 就收不回它——
            // 「收尾覆盖全部出路」的前提是子菜单已挂进父菜单，先问完再建，前提恒成立。
            // 取词顺带同一循环前置（Locale.T 缺键不抛，前置只为让 sub 建出来之后的循环纯 Win32）。
            var items = WidgetMenuItems;
            var rows = new (int Flags, string Label)[items.Count];
            for (var i = 0; i < items.Count; i++)
                rows[i] = (MF_STRING | ((IsWidgetEnabled?.Invoke(items[i].Kind) ?? false) ? MF_CHECKED : 0),
                    Locale.T(items[i].TitleKey));
            var sub = CreatePopupMenu();
            for (var i = 0; i < items.Count; i++)
                AppendMenuW(sub, (uint)rows[i].Flags, (IntPtr)(TrayWidgetMenu.Base + i), rows[i].Label);
            AppendMenuW(sub, MF_SEPARATOR, IntPtr.Zero, null!);
            AppendMenuW(sub, MF_STRING, (IntPtr)TrayWidgetMenu.ShowAll, Locale.T("widget.menuShowAll"));
            AppendMenuW(sub, MF_STRING, (IntPtr)TrayWidgetMenu.HideAll, Locale.T("widget.menuHideAll"));
            AppendMenuW(menu, MF_POPUP, sub, Locale.T("tray.widgetsMenu"));

            // 宿主附加命令：按渲染顺序发号（HostCommandBase + 行号），点击后回传该行的 Tag。
            _hostCommands.Clear();
            if (CommandProvider?.Invoke() is { Count: > 0 } provided) AppendCommands(menu, provided);

            AppendMenuW(menu, MF_SEPARATOR, IntPtr.Zero, null!);
            AppendMenuW(menu, MF_STRING, (IntPtr)IDM_SETTINGS, Locale.T("tray.settings"));
            AppendMenuW(menu, MF_STRING, (IntPtr)IDM_EXIT, Locale.T("tray.exit"));

            GetCursorPos(out var pt);

            // 必须前台窗口一次，否则部分系统上菜单点击后不消失
            SetForegroundWindow(_hwnd);
            cmd = TrackPopupMenuEx(
                menu,
                TPM_LEFTALIGN | TPM_RIGHTBUTTON | TPM_RETURNCMD,
                pt.X, pt.Y, _hwnd, IntPtr.Zero);
        }
        finally
        {
            // 菜单句柄只有这一处出口（片425）：宿主命令回调（CommandProvider）是托管代码、会抛，
            // 抛点落在 Create 与 Destroy 之间就是一次 HMENU 泄漏——finally 覆盖全部出路。
            // 子菜单挂在父菜单下，DestroyMenu(父) 一并回收（AppendCommands 注释同一口径）。
            if (menu != IntPtr.Zero) DestroyMenu(menu);
        }

        if (cmd == 0) return;
        switch (cmd)
        {
            case IDM_SHOW: ShowRequested?.Invoke(); break;
            case IDM_EXIT: ExitRequested?.Invoke(); break;
            case IDM_WIDGETS: WidgetsToggleRequested?.Invoke(); break;
            case TrayWidgetMenu.ShowAll: ShowAllWidgetsRequested?.Invoke(); break;
            case TrayWidgetMenu.HideAll: HideAllWidgetsRequested?.Invoke(); break;
            case IDM_SETTINGS: SettingsRequested?.Invoke(); break;
            default:
                if (cmd >= HostCommandBase)
                {
                    var hostIndex = cmd - HostCommandBase;
                    if (hostIndex >= 0 && hostIndex < _hostCommands.Count)
                        CommandInvoked?.Invoke(_hostCommands[hostIndex].Tag);
                    break;
                }
                // 逐组件项：把命令号换算回菜单序号后，交回该行携带的 kind 值（不是序号）——
                // 序号与枚举值相等只是"注册表按枚举顺序声明"的巧合，拿它当 kind 用会在两者分叉时静默点错组件。
                var offset = cmd - TrayWidgetMenu.Base;
                if (offset >= 0 && offset < WidgetMenuItems.Count)
                    WidgetToggleRequested?.Invoke(WidgetMenuItems[offset].Kind);
                break;
        }
    }

    /// <summary>
    /// 递归渲染宿主命令：带 <see cref="TrayCommandItem.Children"/> 的那一行渲染成一棵子菜单（贴图组用）。
    /// <para><b>父行也占一个号位</b>：发号是"渲染顺序 + 起始号"，跳过父行会让后面每一行整体挪一格，
    /// 后果是"点『收起这组』点到了『关闭这组』"——比点不动严重得多，而且只在加了子菜单之后才会出现。</para>
    /// <para>子菜单句柄不用单独 Destroy：它挂进父菜单后由 <c>DestroyMenu(父)</c> 一并回收。</para>
    /// </summary>
    private void AppendCommands(IntPtr parent, IReadOnlyList<TrayCommandItem> items)
    {
        foreach (var item in items)
        {
            if (item.SeparatorBefore) AppendMenuW(parent, MF_SEPARATOR, IntPtr.Zero, null!);
            var index = _hostCommands.Count;
            _hostCommands.Add(item);                     // 父行也占位，号位才与渲染顺序对得上

            if (item.Children is { Count: > 0 } children)
            {
                var sub = CreatePopupMenu();
                AppendCommands(sub, children);
                AppendMenuW(parent, MF_POPUP, sub, item.Label);
                continue;
            }

            var flags = MF_STRING | (item.Enabled ? 0 : MF_GRAYED) | (item.Checked ? MF_CHECKED : 0);
            AppendMenuW(parent, (uint)flags, (IntPtr)(HostCommandBase + index), item.Label);
        }
    }

    public void Dispose()
    {
        // 全局热键由 HotkeyService.Dispose 统一注销：TrayHost 从不注册热键，所以这里也没有对应操作。
        try
        {
            Locale.Changed -= OnLocaleChanged;   // 与 Initialize 那颗订阅配对，防泄漏
            if (_added)
            {
                var data = new NOTIFYICONDATA
                {
                    cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
                    hWnd = _hwnd,
                    uID = 1,
                };
                Shell_NotifyIconW(NIM_DELETE, ref data);
                _added = false;
            }
            if (_hIcon != IntPtr.Zero)
            {
                DestroyIcon(_hIcon);
                _hIcon = IntPtr.Zero;
            }
            if (_hwnd != IntPtr.Zero)
            {
                DestroyWindow(_hwnd);
                _hwnd = IntPtr.Zero;
            }
            // 派发目标也要摘：WM_DESTROY 那一支已经摘过一次，这里兜的是 Initialize 中途失败、
            // 窗口压根没建成（于是永远不会有 WM_DESTROY）那一支——不摘就是"静态目标指着一个已 Dispose 的实例"。
            if (ReferenceEquals(_current, this)) _current = null;
        }
        catch (Exception ex) { StarLog.Warn($"[TrayHost] Dispose 异常: {ex.Message}"); }
    }

    /// <summary>
    /// 托盘图标从<b>随包那份 <c>StarMarkTray.ico</c></b> 里取（批次 VC）。
    /// <para>原来这里逐像素画一颗金色五角星——那是"同一颗星有两个出处"的第二处：
    /// 应用图标在 <c>scripts/make-app-icon.mjs</c> 里算，托盘在这里算，两边迟早分岔（#123 那一族）。
    /// 现在几何只在生成器一处，运行时只负责<b>按系统小图标尺寸取一档</b>（<c>SM_CXSMICON</c>），
    /// 所以 100% 与 200% 缩放下拿到的都是清晰的那一颗，而不是把 16px 拉糊。</para>
    /// <para>取不到就返回 <see cref="IntPtr.Zero"/>，调用方据此<b>少交一颗 <c>NIF_ICON</c></b>，
    /// 并在这里留一行 Error：托盘没图标是用户立刻看得见的退化，不许静默（P-53 那一族）。</para>
    /// </summary>
    private static IntPtr LoadTrayIcon()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "StarMarkTray.ico");
        var size = GetSystemMetrics(SM_CXSMICON);
        if (size <= 0) size = 16;
        var hIcon = LoadImageW(IntPtr.Zero, path, IMAGE_ICON, size, size, LR_LOADFROMFILE);
        if (hIcon == IntPtr.Zero)
            StarLog.Error($"[TrayHost] 取不到托盘图标 {path}（Win32Error={Marshal.GetLastWin32Error()}）" +
                          "——托盘仍可点，只是没有我们那颗星");
        return hIcon;
    }
}