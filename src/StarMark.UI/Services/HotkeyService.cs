#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Core.Hotkeys;
using StarMark.UI.Helpers;

namespace StarMark.UI.Services;

/// <summary>
/// 全局快捷键服务（Win32 <c>RegisterHotKey</c> + 窗口子类化接收 <c>WM_HOTKEY</c>）。
/// 移植并简化自 DeskBox <c>GlobalHotkeyService</c>（DeskBox 自 v1.2.0 起以 GPL-3.0 授权，本档为其 GPL-3.0 派生）：手势模型 + 动作映射 + 冲突允许。
/// <list type="bullet">
///   <item>同一手势可绑定多个动作，触发时全部执行（用户可借此一次完成多个操作）。</item>
///   <item>冲突不阻止保存：<see cref="HotkeyBindings.GetConflicts"/> 仅用于 UI 提示。</item>
///   <item>注册失败（被其它程序占用）→ 该手势本轮不生效，其余手势照常；绑定<b>已经保存</b>，
///     并且程序每隔 <see cref="OccupancyRetrySeconds"/> 秒<b>自己再试一次</b>，占用者一退出就生效。
///     界面只把这件事当<strong>提示</strong>（<see cref="RegistrationFailures"/>），不当"注册被拒绝"。</item>
/// </list>
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private readonly Dictionary<string, Func<Task>> _handlers = new();
    private readonly Dictionary<int, HotkeyGesture> _idToGesture = new();
    private readonly Dictionary<string, IReadOnlyList<string>> _gestureToActions = new();
    private IntPtr _hwnd;
    /// <summary>
    /// 已记过"注册失败"的手势键 → 当时那条原因。占用重试每 10 秒跑一轮，
    /// 这张表让同一个失败只在状态变化时落一行日志（并让恢复也落一行）。
    /// </summary>
    private readonly Dictionary<string, string> _warnedFailures = new();

    private readonly Dictionary<IntPtr, Win32Hotkey.SubclassProc> _procKeepAlive = new();
    private Win32Hotkey.SubclassProc? _proc;
    private bool _disposed;

    /// <summary>最近一次应用的绑定（Resume 时据此恢复）。</summary>
    private IReadOnlyDictionary<string, HotkeyGesture> _lastBindings
        = new Dictionary<string, HotkeyGesture>();

    /// <summary>是否处于挂起态（录制快捷键时临时停用，避免按下的键命中已生效的热键而误触发动作）。</summary>
    private bool _suspended;

    /// <summary>
    /// 最近一次注册<b>失败</b>的手势及其 Win32 错误码。
    /// <para>
    /// 暴露它是因为"只写日志"等于没说：设置页那一行照样显示着用户刚录的组合、保存也算成功，
    /// 用户看到的却是"设了但永远不生效"，且没有任何地方解释原因（P-54 口径：失败要看得见、点得动）。
    /// </para>
    /// <para>挂起（录制中）不清空——录制不改变注册结果；<see cref="Resume"/> 与下一次应用绑定会刷新。</para>
    /// </summary>
    public IReadOnlyList<HotkeyRegistrationFailure> RegistrationFailures { get; private set; }
        = Array.Empty<HotkeyRegistrationFailure>();

    /// <summary>占用中的组合键的自动重试间隔（秒）。<b>公开</b>给设置页的提示文案引用——同一个数不许有两个书写点。</summary>
    public const int OccupancyRetrySeconds = 10;

    /// <summary>
    /// 每次真正向系统重新注册之后广播当前占用清单（可能为空＝全部已生效）。
    /// <para>为什么要有这个事件：自动重试会把提示悄悄治好，而页面上那行"被占用"若不再刷新，
    /// 就从"看得见失败"变成"撒谎的旧提示"。可见状态必须跟着事实走。</para>
    /// </summary>
    public event Action<IReadOnlyList<HotkeyRegistrationFailure>>? RegistrationStateFlushed;

    private Microsoft.UI.Dispatching.DispatcherQueueTimer? _occupancyRetry;

    /// <summary>
    /// 挂起所有已注册热键（仅注销 OS 层注册，不丢弃绑定）。
    /// 录入快捷键时必须先挂起：否则用户按下的组合键若命中某个已生效的热键
    /// （例如正在重录「隐藏主界面」却按下了它的旧键），会当场执行该动作并打断录制。
    /// </summary>
    public void Suspend()
    {
        if (_hwnd == IntPtr.Zero) { _suspended = true; return; }
        foreach (var regId in _idToGesture.Keys.ToList()) Win32Hotkey.UnregisterHotKey(_hwnd, regId);
        _idToGesture.Clear();
        _gestureToActions.Clear();
        _suspended = true;
    }

    /// <summary>恢复热键（按最近一次应用的绑定重新注册）。</summary>
    public void Resume()
    {
        _suspended = false;
        ApplyBindings(_lastBindings);
    }

    /// <summary>注册动作处理器（动作 id → 执行逻辑）。</summary>
    public void RegisterHandler(string actionId, Func<Task> handler) => _handlers[actionId] = handler;

    /// <summary>
    /// 兜底处理器：未在 <see cref="_handlers"/> 中登记的动作（如用户事后新增的布局方案动作）
    /// 走这里，因此布局增删后无需逐个重新注册。
    /// </summary>
    public Func<string, Task>? FallbackHandler { get; set; }

    /// <summary>子类化主窗口以接收 WM_HOTKEY。主窗口常驻（最小化到托盘时句柄仍有效）。</summary>
    public void Initialize(IntPtr hwnd)
    {
        _hwnd = hwnd;
        _proc = OnSubclassProc;
        _procKeepAlive[hwnd] = _proc;
        Win32Hotkey.SetWindowSubclass(hwnd, _proc, UIntPtr.Zero, UIntPtr.Zero);
    }

    /// <summary>应用一组绑定：先按手势归并（<see cref="HotkeyBindings.GroupByGesture"/>），再逐个 RegisterHotKey。</summary>
    public void ApplyBindings(IReadOnlyDictionary<string, HotkeyGesture> bindings)
    {
        _lastBindings = bindings;
        // 挂起期间只记录最新绑定，不真正注册；等 Resume() 再落地，避免录制中途热键反复挂摘。
        if (_suspended) return;
        if (_hwnd == IntPtr.Zero) return;
        foreach (var regId in _idToGesture.Keys.ToList()) Win32Hotkey.UnregisterHotKey(_hwnd, regId);
        _idToGesture.Clear();
        _gestureToActions.Clear();

        var id = 1;
        var failed = new List<HotkeyRegistrationFailure>();
        var failingKeys = new HashSet<string>();
        List<int>? siblings = null;
        foreach (var group in HotkeyBindings.GroupByGesture(bindings))
        {
            var g = group.Gesture;
            if (Win32Hotkey.RegisterHotKey(_hwnd, id, (uint)g.Modifiers, g.VirtualKey))
            {
                _idToGesture[id] = g;
                _gestureToActions[group.Key] = group.Actions;
                id++;
            }
            else
            {
                // 必须紧跟着取： SetLastError 只保留"最近一次 Win32 调用"的错误码，隔一次调用就脏了
                var err = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                // 一轮里只在第一个 1409 上探一次：枚举进程不便宜，而同一轮的所有失败共用同一个答案
                if (err == HotkeyErrorText.ErrorHotkeyAlreadyRegistered && siblings is null)
                    siblings = OtherInstancesOfThisProgram();
                var f = new HotkeyRegistrationFailure(g, err, siblings);
                failed.Add(f);
                failingKeys.Add(group.Key);
                // 只在"这次和上次记的不一样"时落一行：占用重试每 10 秒跑一轮（那是自愈设计，不能停），
                // 每个周期都记一遍会让一条被别的产品长期占用的组合刷掉整本日志（一天 ~8600 行），
                // 真正该被看见的那行反而被埋掉。
                var note = $"{f.Reason}，Win32 错误 {err}";
                if (_warnedFailures.TryGetValue(group.Key, out var last) && last == note) continue;
                _warnedFailures[group.Key] = note;
                // 带上"哪条动作"：只写组合键的话，用户还得自己回设置页反查这条键是给谁用的
                StarLog.Warn($"[Hotkey] 注册失败: {HotkeyDisplay.Display(g)}" +
                             $"（动作：{string.Join("、", group.Actions.Select(a => HotkeyActions.DisplayName(a)))}；{note}）");
            }
        }
        // 之前记过失败、这一轮不再失败的：说明占用方退出了，重试注册成功 —— 这条同样值得记一次
        foreach (var recovered in _warnedFailures.Keys.Where(k => !failingKeys.Contains(k)).ToList())
        {
            _warnedFailures.Remove(recovered);
            StarLog.Info($"[Hotkey] 曾注册失败的手势已恢复注册: {recovered}");
        }
        RegistrationFailures = failed;
        RegistrationStateFlushed?.Invoke(failed);
        if (failed.Count > 0) StartOccupancyRetry(); else StopOccupancyRetry();
    }

    /// <summary>
    /// 本机还活着的<b>本程序其它实例</b>的 pid（升序）。<b>这只用于把"1409 是谁占的"说准</b>：
    /// Win32 不回答归属，所以退而求其次——我们自己的另一个实例是唯一能确定的常见占用方
    /// （开发期同时开几份、或留着一个提权实例）。认"自己人"沿用既有口径：<b>进程名取自
    /// <see cref="Environment.ProcessPath"/>，不写死</b>；拿不到就交回"其它程序"那句通用措辞，绝不瞎指。
    /// </summary>
    private static List<int> OtherInstancesOfThisProgram()
    {
        var found = new List<int>();
        var path = Environment.ProcessPath;
        if (string.IsNullOrEmpty(path)) return found;
        try
        {
            foreach (var p in System.Diagnostics.Process.GetProcessesByName(
                         System.IO.Path.GetFileNameWithoutExtension(path)))
                try
                {
                    if (p.Id != Environment.ProcessId) found.Add(p.Id);
                }
                finally { p.Dispose(); }
        }
        catch (Exception ex) { StarLog.Warn($"[Hotkey] 想报出占用方，但枚举进程失败：{ex.Message}"); }
        found.Sort();
        return found;
    }

    /// <summary>
    /// 起（或复用）一个占用重试表。<b>只留一个</b>：反复注册失败每次新建一个表＝按失败次数叠加定时源。
    /// </summary>
    private void StartOccupancyRetry()
    {
        if (_hwnd == IntPtr.Zero || _suspended || _occupancyRetry is not null) return;
        var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        if (queue is null) return;          // 非 UI 线程调用（理论上不该发生）：手动「重试注册」仍然可用
        var timer = queue.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(OccupancyRetrySeconds);
        timer.Tick += (_, _) => { if (!_suspended && !_disposed) ApplyBindings(_lastBindings); };
        _occupancyRetry = timer;
        timer.Start();
    }

    private void StopOccupancyRetry()
    {
        if (_occupancyRetry is not { } timer) return;
        timer.Stop();
        _occupancyRetry = null;
    }

    private IntPtr OnSubclassProc(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam, UIntPtr uIdSubclass, UIntPtr dwRefData)
    {
        if (uMsg == Win32Hotkey.WM_HOTKEY)
            _ = DispatchAsync((int)wParam);
        return Win32Hotkey.DefSubclassProc(hWnd, uMsg, wParam, lParam, uIdSubclass, dwRefData);
    }

    private async Task DispatchAsync(int id)
    {
        if (!_idToGesture.TryGetValue(id, out var g)) return;
        var key = HotkeyGesture.GestureKey(g);
        if (!_gestureToActions.TryGetValue(key, out var actions)) return;
        foreach (var action in actions)
            await RunActionAsync(action);
    }

    /// <summary>
    /// 窗内入口（片339）：命令面板的 Ctrl+K 不走系统注册，主窗口的键盘加速键直接调这里。
    /// 与全局热键走<b>同一条分派路</b>（<see cref="RunActionAsync"/>）：处理器、兜底、异常口径只此一份。
    /// </summary>
    public Task InvokeAsync(string actionId) => RunActionAsync(actionId);

    /// <summary>按动作 id 分派一次执行：登记的处理器 → 兜底 → 未登记告警。三段口径与全局热键完全一致。</summary>
    private async Task RunActionAsync(string action)
    {
        if (_handlers.TryGetValue(action, out var handler))
        {
            try { await handler(); }
            catch (Exception ex) { StarLog.Error($"[Hotkey] 动作执行失败: {action}", ex); }
        }
        else if (FallbackHandler is not null)
        {
            try { await FallbackHandler(action); }
            catch (Exception ex) { StarLog.Error($"[Hotkey] 动作执行失败: {action}", ex); }
        }
        else
        {
            StarLog.Warn($"[Hotkey] 未登记的动作: {action}");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        StopOccupancyRetry();
        if (_hwnd != IntPtr.Zero)
        {
            foreach (var id in _idToGesture.Keys.ToList()) Win32Hotkey.UnregisterHotKey(_hwnd, id);
            if (_proc is not null) Win32Hotkey.RemoveWindowSubclass(_hwnd, _proc, UIntPtr.Zero);
            _procKeepAlive.Remove(_hwnd);
        }
        _idToGesture.Clear();
        _gestureToActions.Clear();
    }
}

/// <summary>
/// 一次未能注册的手势及其 Win32 错误码（外加"此刻本机还有没有本程序的其它实例"这条现场线索）。
/// <para>
/// 带上错误码而不是统称"可能被占用"：1409（ERROR_HOTKEY_ALREADY_REGISTERED）才是"这条键已被注册"，
/// 还有句柄无效/参数非法等可能。已知事实时说模糊话会让用户去关本不相干的程序；
/// 真因未知时至少给了能查的编号。
/// </para>
/// </summary>
public sealed record HotkeyRegistrationFailure(HotkeyGesture Gesture, int ErrorCode,
    IReadOnlyList<int>? SiblingInstancePids = null)
{
    /// <summary>
    /// 给用户看的原因（不含组合键本身——界面自己拼 <c>HotkeyDisplay.Display</c>）。措辞在 Core 的纯函数里，可单测。
    /// <para>交回的是<b>「键＋实参」</b>（批次 WI-40-3b）：注册是<b>自动重试</b>的，这一句可能在换语言之前几分钟就算好了，
    /// 而它坐在设置页那一行的模板里——取词时刻必须归界面那一拍，否则屏幕上留的就是上一次语言的那句。</para>
    /// </summary>
    public LocMessage Reason => HotkeyErrorText.RegisterFailure(ErrorCode, SiblingInstancePids);
}
