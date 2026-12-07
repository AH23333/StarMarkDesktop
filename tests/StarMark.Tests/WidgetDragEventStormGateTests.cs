#nullable enable
using System;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片417 的形状门（坑 #1205）：真机拖动组件布局约 3 分钟后 coreclr AV 崩溃
/// （WER minidump 故障栈：DragBar_PointerMoved → AppWindow.MoveAndResize → WinUIEx
/// NewWindowProc 同步重入派发 AppWindow.Changed → AppWindowChangedEventArgs.FromAbi
/// → 新建 RCW → GC._AddMemoryPressure → AV；0xc0000005，exit 0x80131506）。
/// 每帧 PointerMoved 封送一次 × 每窗两个订阅 × 万帧级长手势＝崩溃现场。
/// 修法＝手势期「零订阅」：起手把两个 Changed 订阅整体摘掉（CsWinRT 随之撤掉原生事件登记，
/// 处理器内 early-return 挡不住——封送发生在进处理器之前），收手回挂；
/// 缩放手势内圆角重裁从重入事件改为显式直调；协同移动的每个 peer 招募即摘、收场同挂。
/// 本类钉住这套形状，防止后续重构把手势路径改回「裸 MoveAndResize + 活订阅」。
/// </summary>
public sealed class WidgetDragEventStormGateTests
{
    private const string DragCs = "src/StarMark.UI/Views/WidgetWindow.DragResize.cs";
    private const string WinCs = "src/StarMark.UI/Views/WidgetWindow.xaml.cs";
    private const string ChromeCs = "src/StarMark.UI/Views/WidgetWindow.Chrome.cs";

    /// <summary>拖动手势：起手摘净两个订阅（掐断封送链），松手/取消回挂——取消路径靠
    /// PointerCanceled 路由到 Released，无需额外收尾。</summary>
    [Fact]
    public void DragBarGestureRunsWithBothChangedSubscriptionsDetached()
    {
        var code = Code(ReadRepoFile(DragCs));
        var press = MethodBody(code, "private void DragBar_PointerPressed");
        Assert.Contains("SuspendAppWindowEventsForGesture()", press, StringComparison.Ordinal);
        Assert.Contains("ResumeAppWindowEventsAfterGesture", MethodBody(code, "private void DragBar_PointerReleased"), StringComparison.Ordinal);
        // 首帧 MoveAndResize 前必须已摘：摘净之后才准真拖（Moved 里那句 gated by _dragging）
        Assert.True(press.IndexOf("SuspendAppWindowEventsForGesture()", StringComparison.Ordinal)
                    < press.IndexOf("DragBar.CapturePointer", StringComparison.Ordinal));
    }

    /// <summary>缩放手势：起手同摘、收手同挂；且手势内圆角重裁改为 MoveAndResize 之后显式直调
    /// ApplyRoundedWindow——摘了 Changed 就不能再依赖重入事件保圆角。</summary>
    [Fact]
    public void ResizeGestureDetachesEventsAndRoundsTheWindowExplicitly()
    {
        var code = Code(ReadRepoFile(DragCs));
        var press = MethodBody(code, "private void ResizeGrip_PointerPressed");
        Assert.Contains("SuspendAppWindowEventsForGesture()", press, StringComparison.Ordinal);
        Assert.Contains("ResumeAppWindowEventsAfterGesture", MethodBody(code, "private void ResizeGrip_PointerReleased"), StringComparison.Ordinal);
        var moved = MethodBody(code, "private void ResizeGrip_PointerMoved");
        var iMove = moved.IndexOf("AppWindow.MoveAndResize(proposed)", StringComparison.Ordinal);
        var iRound = moved.IndexOf("ApplyRoundedWindow()", StringComparison.Ordinal);
        Assert.True(iMove >= 0 && iRound > iMove, "缩放手势内 ApplyRoundedWindow 必须紧跟 MoveAndResize 显式直调（坑 #1205：事件已摘，圆角不能再等重入）");
    }

    /// <summary>摘/挂方法本体：各自摘挂「恰好两个」订阅（可见性 + 尺寸夹取）、幂等标志成对翻转——
    /// 少一个是半条封送链，多一个是重复订阅。</summary>
    [Fact]
    public void SuspendAndResumeSwapExactlyBothSubscriptionsBehindAnIdempotentFlag()
    {
        var code = Code(ReadRepoFile(WinCs));
        var suspend = MethodBody(code, "private void SuspendAppWindowEventsForGesture");
        var resume = MethodBody(code, "private void ResumeAppWindowEventsAfterGesture");
        Assert.Equal(2, Count(suspend, "AppWindow.Changed -="));
        Assert.Equal(2, Count(resume, "AppWindow.Changed +="));
        Assert.Contains("if (_appWindowEventsSuspended) return;", suspend, StringComparison.Ordinal);
        Assert.Contains("if (!_appWindowEventsSuspended) return;", resume, StringComparison.Ordinal);
        Assert.Contains("_appWindowEventsSuspended = true;", suspend, StringComparison.Ordinal);
        Assert.Contains("_appWindowEventsSuspended = false;", resume, StringComparison.Ordinal);
        // 常态订阅仍住在构造器里（两颗都摘净过才会由 Resume 回挂到这里）
        Assert.Equal(2, Count(MethodBody(code, "public WidgetWindow(string instanceId"), "AppWindow.Changed +="));
    }

    /// <summary>协同移动（Ctrl+拖）：招募进 _coordPeers 的每个 peer 即刻摘掉自己的 Changed，
    /// 收场（ClearCoordinatedMove）逐一回挂——peer 跟随的每帧 MoveByCoordinated 封送的是
    /// peer 自己的 Changed，风暴同源。</summary>
    [Fact]
    public void CoordinatedPeersGetSuspendedOnRecruitAndResumedOnDisband()
    {
        var code = Code(ReadRepoFile(DragCs));
        var begin = MethodBody(code, "private void BeginCoordinatedMove");
        Assert.Contains("w.SuspendAppWindowEventsForGesture()", begin, StringComparison.Ordinal);
        Assert.Contains("w.ResumeAppWindowEventsAfterGesture()", MethodBody(code, "private void ClearCoordinatedMove"), StringComparison.Ordinal);
    }

    /// <summary>取消兜底接线必须保持：两路手势的 PointerCanceled 都路由到各自 Released——
    /// 挂起只能由这条收尾路径回挂，丢了它＝捕获丢失时订阅永久悬挂。</summary>
    [Fact]
    public void PointerCanceledStillRoutesToTheReleasedPathsThatResume()
    {
        var chrome = Code(ReadRepoFile(ChromeCs));
        Assert.Contains("DragBar.PointerCanceled += DragBar_PointerReleased;", chrome, StringComparison.Ordinal);
        var drag = Code(ReadRepoFile(DragCs));
        Assert.Contains("grip.PointerCanceled += ResizeGrip_PointerReleased;", drag, StringComparison.Ordinal);
    }
}
