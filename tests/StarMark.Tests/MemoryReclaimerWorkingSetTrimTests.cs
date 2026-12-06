#nullable enable
using System;
using System.Threading;
using StarMark.Core.Performance;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 工作集修剪（片402·内存优化专项）的<b>行为</b>与<b>接线</b>闸门。
/// <para>背景读数（114 会话真机画像）：稳态工作集 342 MB／私有 242 MB／托管堆 6 MB——大头是原生侧的
/// 框架账单（首帧→让出之间 +164 MB，每会话都在＝WinUI3 成帧链），StarMark 自家逻辑没肉；
/// 强制 GC 已按坑 #1161/#1162 移除。剩下的唯一杠杆＝EmptyWorkingSet 一族的一次性修剪，
/// 这一组测试钉它的四条边界：①执行体由宿主注线（Core 零 Win32 互操作）；②只许一次性调用——
/// 轮询回路与预算回收永不落这把刀（周期刀＝软缺页抖动）；③启动一刀有静默期且幂等（不叠刀）；
/// ④没接线时静默跳过、失败不记账、重入不叠刀、绝不冒泡。</para>
/// </summary>
public sealed class MemoryReclaimerWorkingSetTrimTests
{
    private const string ReclaimerCs = "src/StarMark.Core/Performance/MemoryReclaimer.cs";
    private const string AppCs = "src/StarMark.UI/App.xaml.cs";
    private const string MainWindowCs = "src/StarMark.UI/MainWindow.xaml.cs";
    private const string WindowInteropCs = "src/StarMark.UI/Helpers/WindowInterop.cs";

    private sealed class CountingTrimmer
    {
        private int _calls;
        public int Calls => Volatile.Read(ref _calls);
        public Func<bool> AsFunc() => () => { Interlocked.Increment(ref _calls); return true; };
    }

    private static bool WaitFor(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition()) return true;
            Thread.Sleep(10);
        }
        return condition();
    }

    // ────────── 行为：执行体注线 ──────────

    [Fact]
    public void AWiredExecutorRunsOnceAndStampsTheTrimTime()
    {
        var reclaimer = new MemoryReclaimer();
        var trimmer = new CountingTrimmer();
        reclaimer.WorkingSetTrimmer = trimmer.AsFunc();
        Assert.Null(reclaimer.LastWorkingSetTrimAt);
        reclaimer.TrimWorkingSetOnce("测试");
        Assert.Equal(1, trimmer.Calls);
        Assert.NotNull(reclaimer.LastWorkingSetTrimAt);
    }

    [Fact]
    public void AnUnwiredExecutorSkipsQuietlyWithoutStampingAnything()
    {
        var reclaimer = new MemoryReclaimer();
        reclaimer.TrimWorkingSetOnce("测试");
        reclaimer.TrimWorkingSetOnce("测试");    // 第二次也不许抛：「没接线」那行只说第一回
        Assert.Null(reclaimer.LastWorkingSetTrimAt);
    }

    [Fact]
    public void AFailedExecutorRunIsNotRecordedAsATrim()
    {
        var reclaimer = new MemoryReclaimer();
        reclaimer.WorkingSetTrimmer = () => false;
        reclaimer.TrimWorkingSetOnce("测试");
        Assert.Null(reclaimer.LastWorkingSetTrimAt);
    }

    [Fact]
    public void ASecondTrimWhileOneIsInFlightDoesNotStack()
    {
        var reclaimer = new MemoryReclaimer();
        var entered = new ManualResetEventSlim(false);
        var release = new ManualResetEventSlim(false);
        var calls = 0;
        reclaimer.WorkingSetTrimmer = () =>
        {
            Interlocked.Increment(ref calls);
            entered.Set();
            release.Wait(TimeSpan.FromSeconds(10));
            return true;
        };
        var queued = ThreadPool.UnsafeQueueUserWorkItem(_ => reclaimer.TrimWorkingSetOnce("测试"), null);
        Assert.True(queued);
        Assert.True(entered.Wait(TimeSpan.FromSeconds(10)), "第一把刀没进去");
        reclaimer.TrimWorkingSetOnce("测试");    // 第一把还悬着：这一把必须直接让路
        release.Set();
        Assert.True(WaitFor(() => reclaimer.LastWorkingSetTrimAt is not null, TimeSpan.FromSeconds(10)),
            "第一把刀没收尾");
        Assert.Equal(1, Volatile.Read(ref calls));
    }

    [Fact]
    public void TheStartupCutFiresExactlyOnceAfterItsQuietDelay()
    {
        var reclaimer = new MemoryReclaimer();
        var trimmer = new CountingTrimmer();
        reclaimer.WorkingSetTrimmer = trimmer.AsFunc();
        reclaimer.ScheduleStartupWorkingSetTrim(TimeSpan.FromMilliseconds(30));
        reclaimer.ScheduleStartupWorkingSetTrim(TimeSpan.FromMilliseconds(30));   // 幂等：不叠第二刀
        Assert.True(WaitFor(() => trimmer.Calls > 0, TimeSpan.FromSeconds(10)), "静默期之后那一刀没落");
        Thread.Sleep(150);    // 若排上了两把，第二把会在这段里露出马脚
        Assert.Equal(1, trimmer.Calls);
        Assert.NotNull(reclaimer.LastWorkingSetTrimAt);
    }

    // ────────── 接线（扫源码） ──────────

    [Fact]
    public void TheHostWiresTheExecutor_AndSchedulesExactlyOneStartupCut()
    {
        var app = SourceGate.ReadRepoFile(AppCs);
        Assert.Contains("WorkingSetTrimmer = WindowInterop.EmptyWorkingSetForCurrentProcess;", app);
        Assert.Contains("ScheduleStartupWorkingSetTrim(TimeSpan.FromSeconds(90));", app);
        Assert.Equal(1, SourceGate.Count(app, "ScheduleStartupWorkingSetTrim("));
    }

    /// <summary>周期刀＝软缺页抖动：轮询回路与预算回收里出现这把刀，等于把「一次性」的边界拆了。</summary>
    [Fact]
    public void ThePollingLoopAndTheBudgetReclaimNeverSwingThisKnife()
    {
        var cs = SourceGate.ReadRepoFile(ReclaimerCs);
        foreach (var forbidden in new[] { "private void OnTick", "public void Trim()" })
        {
            var body = SourceGate.MethodBody(cs, forbidden);
            Assert.DoesNotContain("TrimWorkingSetOnce", body);
        }
    }

    [Fact]
    public void TheReclaimerStillOwnsNoWin32Interop()
    {
        var code = SourceGate.Code(SourceGate.ReadRepoFile(ReclaimerCs));
        Assert.DoesNotContain("DllImport", code);
        Assert.DoesNotContain("LibraryImport", code);
    }

    [Fact]
    public void HidingTheMainWindowToTheTraySwingsTheKnifeAfterTheHide()
    {
        var body = SourceGate.MethodBody(SourceGate.ReadRepoFile(MainWindowCs), "private void OnAppWindowClosing");
        Assert.Equal(1, SourceGate.Count(body, "TrimWorkingSetOnce(\"主窗隐藏到托盘\")"));
        Assert.True(body.IndexOf("AppWindow.Hide();", StringComparison.Ordinal)
            < body.IndexOf("TrimWorkingSetOnce(", StringComparison.Ordinal),
            "先藏窗再落刀：反过来会把马上还要用的页裁掉再立刻摸回来");
    }

    [Fact]
    public void TheNativeExecutorLivesInWindowInterop_AndEmptiesOnlyTheCurrentProcess()
    {
        var cs = SourceGate.ReadRepoFile(WindowInteropCs);
        Assert.Contains("K32EmptyWorkingSet", cs);
        var body = SourceGate.MethodBody(cs, "public static bool EmptyWorkingSetForCurrentProcess()");
        Assert.Contains("Process.GetCurrentProcess()", body);
        Assert.Contains("K32EmptyWorkingSet(proc.Handle)", body);
    }
}
