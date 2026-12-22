#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using StarMark.Abstractions;

namespace StarMark.Core.Performance;

/// <summary>可被 <see cref="MemoryReclaimer"/> 回收的缓存 / 资源参与者。</summary>
public interface IMemoryReclaimParticipant
{
    /// <summary>主动丢弃最不常用的条目，把占用压到预算内（由 Reclaimer 在超预算时调用）。</summary>
    void Trim();
}

/// <summary>
/// 内存门禁（DeskBox 的 <c>MemoryReclaimer</c> 同款思路）：常驻应用的进程工作集监控器。
/// <para>
/// 按 <see cref="PerformanceSettingsPolicy.EffectiveBudgetMb"/> 的预算，每隔一段时间检查进程工作集，
/// 超预算即触发回收——通知所有注册的参与者（有界缓存等）<see cref="IMemoryReclaimParticipant.Trim"/>（⛔ 强制 GC 已移除——坑 #1161/#1162）。
/// 任意一步异常都静默吞掉，绝不冒泡到 UI 线程（否则可能演变成未处理异常致应用崩溃）。
/// </para>
/// <para>
/// 片402 起另有一族<b>一次性工作集修剪</b>（<see cref="TrimWorkingSetOnce"/>／<see cref="ScheduleStartupWorkingSetTrim"/>），
/// 与预算回收互不相干：真机读数（114 会话）稳态工作集 342 MB／托管堆 6 MB，大头是原生侧的框架账单，
/// 修剪只动物理驻留、只由调用方<b>显式选定</b>的时刻落刀（启动收尾／隐藏到托盘），轮询回路永不触发它。
/// </para>
/// </summary>
public sealed class MemoryReclaimer
{
    /// <summary>全局单例。</summary>
    public static MemoryReclaimer Default { get; } = new();

    private readonly List<WeakReference<IMemoryReclaimParticipant>> _participants = new();
    private readonly object _lock = new();
    private System.Timers.Timer? _timer;
    private int _running;
    private volatile System.Timers.Timer? _startupTrimTimer;
    private int _trimmingWorkingSet;
    private bool _workingSetTrimmerMissingReported;

    /// <summary>最近一次测量的进程工作集（MB），供诊断页展示。</summary>
    public double LastWorkingSetMb { get; private set; }

    /// <summary>上次回收发生的时间；未发生过为 null。</summary>
    public DateTimeOffset? LastReclaimAt { get; private set; }

    /// <summary>最近一次工作集修剪发生的时间；从未修剪为 null。诊断读数：分得清「从未修过」与「修过但已隔很久」。</summary>
    public DateTimeOffset? LastWorkingSetTrimAt { get; private set; }

    /// <summary>
    /// 工作集修剪的<b>执行体</b>（宿主接进来：StarMark.UI 的 <c>WindowInterop.EmptyWorkingSetForCurrentProcess</c>）。
    /// <para>为什么不自己 P/Invoke：Core 层保持零 Win32 互操作（与 <c>StartupProfile.ThreadCpuMsReader</c> 同款注线）。
    /// null＝宿主没接线，修剪静默跳过（「没接」只说一次，不刷屏）——测试与诊断据此分得清「没有这一刀」与「这一刀没效果」。</para>
    /// </summary>
    public Func<bool>? WorkingSetTrimmer { get; set; }

    /// <summary>回收发生时触发（诊断用），参数为触发时的工作集 MB。</summary>
    public event Action<double>? Reclaiming;

    /// <summary>
    /// 构造器不公开（internal）：DI 照样 new 不出来（激活只认 public 构造器，单例注册不受影响），
    /// 单测却能直接造实例做状态隔离（Default 单例上的时间戳会跨用例串台）。
    /// </summary>
    internal MemoryReclaimer() { }

    /// <summary>启动后台监控（幂等）。</summary>
    public void Start(TimeSpan? interval = null)
    {
        if (Volatile.Read(ref _running) == 1) return;
        var timer = new System.Timers.Timer(interval?.TotalMilliseconds ?? 15000) { AutoReset = true };
        timer.Elapsed += OnTick;
        if (Interlocked.Exchange(ref _running, 1) == 1) { try { timer.Dispose(); } catch { } return; }
        _timer = timer;
        try { timer.Start(); }
        catch { _timer = null; Interlocked.Exchange(ref _running, 0); try { timer.Dispose(); } catch { } throw; }
        // 启动即测一次，更新诊断读数（不强制回收）
        try { LastWorkingSetMb = ReadWorkingSetMb(); } catch { }
    }

    /// <summary>停止后台监控（幂等）。</summary>
    public void Stop()
    {
        if (Interlocked.Exchange(ref _running, 0) == 0) return;
        try { _timer?.Stop(); _timer?.Dispose(); } catch { }
        _timer = null;
    }

    /// <summary>注册一个可被回收的参与者（弱引用，参与者销毁后自动失效，不会阻止 GC）。</summary>
    public void Register(IMemoryReclaimParticipant participant)
    {
        if (participant is null) return;
        lock (_lock)
        {
            _participants.Add(new WeakReference<IMemoryReclaimParticipant>(participant));
            // 顺手清掉已死亡的弱引用，避免无限增长
            _participants.RemoveAll(w => !w.TryGetTarget(out _));
        }
    }

    /// <summary>立即执行一次回收（无论是否超预算）。供「诊断 → 立即清理」等入口调用。</summary>
    public void Trim()
    {
        try
        {
            var mb = ReadWorkingSetMb();
            LastWorkingSetMb = mb;
            LastReclaimAt = DateTimeOffset.Now;
            Reclaiming?.Invoke(mb);

            // ⛔ 这里曾有一对强制 GC.Collect(2)＋WaitForPendingFinalizers——整对拿掉（2026-11-08・坑 #1161/#1162）。
            // 两个机检读数把它钉死：①本应用托管堆全天 3-7 MB（工作集 366-776 MB 几乎全是 WebView2/WinUI
            // 原生内存），强制 Gen2 恒零回收——原生内存 GC 一步压不动；②预算（省资源 160／均衡 384／自定义
            // 任意值）恒低于原生基线 ⇒ 门禁每 15 s 必走到这里：blocking:false 版与 XAML 线程竞态整进程
            // 崩过一次（coreclr!WalkExternalTrackerObjects・dotnet/runtime#93059 同族）；blocking:true 版把
            // 「每 15 s 一发 STW」递到用户手上成「点啥都卡」。托管堆交给 GC 自己管；门禁的正事是下面的
            // 参与者通知与诊断读数。

            // 通知参与者各自丢弃最不常用的条目
            List<IMemoryReclaimParticipant> alive;
            lock (_lock)
            {
                alive = new List<IMemoryReclaimParticipant>();
                _participants.RemoveAll(w =>
                {
                    if (w.TryGetTarget(out var p)) { alive.Add(p); return false; }
                    return true;
                });
            }
            foreach (var p in alive)
            {
                try { p.Trim(); } catch (Exception ex) { StarLog.Error("内存参与者回收失败", ex); }
            }
        }
        catch (Exception ex)
        {
            StarLog.Error("内存回收失败", ex);
        }
    }

    /// <summary>
    /// 一次性工作集修剪：把进程驻留的物理页尽量交还系统（<c>EmptyWorkingSet</c> 一族）。
    /// <para>片402 的真机读数把这一刀的边界钉死：稳态工作集 342 MB／私有 242 MB／托管堆 6 MB，
    /// 大头全在原生侧（首帧→让出之间 +164 MB、114 会话全在＝WinUI3 成帧链的框架账单），强制 GC 已按坑
    /// #1161/#1162 移除；这把刀<b>只动物理驻留、不动 commit、不碰托管堆</b>，砍掉的是任务管理器里用户看见的那个数。</para>
    /// <para>⛔ 只许在调用方<b>显式选定</b>的时刻一次性调用（启动收尾／主窗隐藏到托盘）：
    /// 「每 15 s 修一次」那种周期刀会把进程推进软缺页抖动（被裁掉的页下一拍又被摸回来），
    /// 轮询回路（<c>OnTick</c>）与预算回收（<c>Trim</c>）都不许接进来——接线闸门在测试里钉着。</para>
    /// </summary>
    /// <param name="reason">进日志的原因刻（「启动收尾」「主窗隐藏到托盘」…），只作记账。</param>
    public void TrimWorkingSetOnce(string reason)
    {
        if (Interlocked.Exchange(ref _trimmingWorkingSet, 1) == 1) return;
        try
        {
            var trimmer = WorkingSetTrimmer;
            if (trimmer is null)
            {
                if (!_workingSetTrimmerMissingReported)
                {
                    _workingSetTrimmerMissingReported = true;
                    StarLog.Info("[内存门禁] 工作集修剪跳过：宿主未接执行体（Core 层不许自带 Win32 互操作）");
                }
                return;
            }
            var before = ReadWorkingSetMb();
            if (!trimmer())
            {
                StarLog.Warn($"[内存门禁] 工作集修剪未完成（{reason}）");
                return;
            }
            var after = ReadWorkingSetMb();
            LastWorkingSetMb = after;
            LastWorkingSetTrimAt = DateTimeOffset.Now;
            StarLog.Info($"[内存门禁] 工作集修剪（{reason}）：工作集 {NumberText.Fixed1(before)} → {NumberText.Fixed1(after)} MB");
        }
        catch (Exception ex)
        {
            StarLog.Error("工作集修剪失败", ex);
        }
        finally
        {
            Interlocked.Exchange(ref _trimmingWorkingSet, 0);
        }
    }

    /// <summary>
    /// 启动收尾的一次性修剪：启动翻腾（XAML 解析、JIT、各初始化路径）跑完之后，
    /// 再等 <paramref name="delay"/> 的静默期落这一刀——启动专用的冷页从此交还系统。
    /// 幂等：已排上的一刀未落之前，再排不叠第二刀（两把刀只会让任务管理器的数字来回跳）。
    /// </summary>
    public void ScheduleStartupWorkingSetTrim(TimeSpan delay)
    {
        if (_startupTrimTimer is not null) return;
        var timer = new System.Timers.Timer(delay.TotalMilliseconds) { AutoReset = false };
        if (Interlocked.CompareExchange(ref _startupTrimTimer, timer, null) is not null)
        {
            // 别人抢先排上了：这把作废，不叠刀。
            try { timer.Dispose(); } catch { }
            return;
        }
        timer.Elapsed += OnStartupTrimTick;
        timer.Start();
    }

    private void OnStartupTrimTick(object? sender, System.Timers.ElapsedEventArgs e)
    {
        var timer = _startupTrimTimer;
        _startupTrimTimer = null;
        try { timer?.Stop(); timer?.Dispose(); } catch { }
        TrimWorkingSetOnce("启动收尾");
    }

    private void OnTick(object? sender, System.Timers.ElapsedEventArgs e)
    {
        try
        {
            var mb = ReadWorkingSetMb();
            LastWorkingSetMb = mb;
            var budget = PerformanceSettingsPolicy.EffectiveBudgetMb();
            if (mb > budget) Trim();
        }
        catch (Exception ex)
        {
            StarLog.Error("内存门禁轮询失败", ex);
        }
    }

    private static double ReadWorkingSetMb()
    {
        using var proc = Process.GetCurrentProcess();
        return proc.WorkingSet64 / (1024.0 * 1024.0);
    }
}
