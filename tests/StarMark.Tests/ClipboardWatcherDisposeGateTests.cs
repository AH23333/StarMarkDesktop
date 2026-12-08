#nullable enable
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片428 形状门：ClipboardWatcher.Dispose ⛔ 释放 _writeGate。
/// <para>
/// ReadLoopAsync 是 fire-and-forget，Dispose 这一刻可能仍有整轮在途（正要 WaitAsync、或在 Capture 的
/// 半路上）；SemaphoreSlim 的 Dispose 要求已无任何等待者，强释放＝在途那轮撞上 ObjectDisposedException，
/// 被外层 catch 记成一条「剪贴板采集轮次失败」ERROR——停用/退出瞬间的正常收尾被说成了故障。
/// 闸只有 ReadLoopAsync 一个消费者，不释放不构成争用泄漏；本类是 DI 单例，闸与进程同寿命。
/// </para>
/// <para>将来若有人看见「字段是 IDisposable 却没释放」想把它补回去，这里当着面红一次再动手。</para>
/// </summary>
public class ClipboardWatcherDisposeGateTests
{
    private const string WatcherCs = "src/StarMark.Integrations/Clipboard/ClipboardWatcher.cs";

    [Fact]
    public void Dispose_KeepsTheWriteGateAlive_ForTheInFlightLoop()
    {
        var code = SourceGate.ReadRepoFile(WatcherCs);
        Assert.DoesNotContain("_writeGate.Dispose()",
            SourceGate.MethodBody(code, "public void Dispose()"));
    }
}
