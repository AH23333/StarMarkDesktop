#nullable enable
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片248（坑 #1172）护栏：**播放器退出的那一拍是生命周期瞬态，不是读取故障**。
/// <para>现场：Music 组件轮询 SMTC，播放器关闭/切换瞬间会话对象还在手上、底层已没了，
/// <c>TryGetMediaPropertiesAsync</c> 抛 <c>COMException 0x80070015</c>（ERROR_NOT_READY）；
/// 会话拆除的 SMTC 事件风暴又置脏位立刻补跑一轮——每关一次播放器就**两连发 ERROR＋整段堆栈**
/// （实测全天 7 条，双发间隔 4~34ms）。</para>
/// <para>刀法：catch 里对 0x80070015 专项降级——节流 INFO（首条留痕、窗口内重试合并计数，
/// 节流契约由 <see cref="StarLogThrottleTests"/> 另测），快照保持上一次的；
/// 其余异常照旧 ERROR＋堆栈（那才是故障）。脏位补跑机制（双发的来源）<b>不许顺手拆</b>——
/// 它是「切歌不刷新」那课（丢弃事件导致旧曲目）的修复，砍日志只砍日志级别。</para>
/// </summary>
public sealed class MediaSessionNotReadyGateTests
{
    private const string MediaCs = "src/StarMark.UI/Services/MediaSessionService.cs";

    private static string SnapshotBody() => SourceGate.MethodBody(
        SourceGate.ReadRepoFile(MediaCs), "private async Task ReadSnapshotAsync()");

    /// <summary>护栏：0x80070015（ERROR_NOT_READY）必须按 HRESULT 精确匹配专项降级——不许把所有 COMException 一律吞掉。</summary>
    [Fact]
    public void NotReadyComException_IsMatchedExactly_ByHresult()
    {
        Assert.Contains("ex is COMException && ex.HResult == unchecked((int)0x80070015)", SnapshotBody());
    }

    /// <summary>护栏：瞬态降级走节流 INFO，key 必须是有界字面量（节流字典禁拿运行期值当 key）。</summary>
    [Fact]
    public void NotReadyIsDowngraded_ToThrottledInfo_WithBoundedKey()
    {
        Assert.Contains("StarLog.InfoThrottled(\"media.session.notready\"", SnapshotBody());
    }

    /// <summary>护栏：真正的读取故障照旧 ERROR＋异常——本刀只降级瞬态，不许把整个 catch 吞成静默。</summary>
    [Fact]
    public void RealReadErrors_KeepTheFullErrorLog()
    {
        Assert.Contains("StarLog.Error(\"读取媒体会话失败\", ex)", SnapshotBody());
    }

    /// <summary>护栏：瞬态分支必须在 ERROR 之前 return——0x80070015 不许再走到 ERROR 那行。</summary>
    [Fact]
    public void TransientBranch_ReturnsBefore_ReachingTheErrorLog()
    {
        var body = SnapshotBody();
        var transient = body.IndexOf("ex is COMException && ex.HResult == unchecked((int)0x80070015)", StringComparison.Ordinal);
        var error = body.IndexOf("StarLog.Error(\"读取媒体会话失败\"", StringComparison.Ordinal);
        Assert.True(transient >= 0 && error > transient, "瞬态判定与 ERROR 日志都必须在 catch 里");
        var branchReturn = body.IndexOf("return;", transient, StringComparison.Ordinal);
        Assert.True(branchReturn >= 0 && branchReturn < error, "瞬态分支命中后先 return，不许落到 ERROR");
    }

    /// <summary>
    /// 护栏：双发的来源——<c>RefreshCoreAsync</c> 的脏位补跑（do/while）必须原样保留：
    /// 它修的是「闸门期间事件被丢弃、切了歌组件还显示旧曲目」。砍的只是日志级别，不是补跑本身。
    /// </summary>
    [Fact]
    public void PendingRequeue_ThatCausedTheDoubleFire_StaysIntact()
    {
        var body = SourceGate.MethodBody(
            SourceGate.ReadRepoFile(MediaCs), "private async Task RefreshCoreAsync()");
        Assert.Contains("_refreshPending = true", body);
        Assert.Contains("while (_refreshPending && IsAvailable && !_disposed)", body);
    }

    /// <summary>
    /// 片427 护栏：读「系统当前会话」的 <c>GetCurrentSession</c> 在播放器退出/切换那一拍同样会抛
    /// 0x80070015——同一颗调用在 RefreshSessionOptions 里兜过，却在事件入口与切换音源路径上裸奔
    /// （Task 被 <c>_ =</c> 丢弃，抛了就是无人观察的静默失败，还会跳过本轮刷新）。
    /// 收口形状：统一走 <c>TryGetCurrentSession</c> 助手——失败留痕、返回 null。
    /// </summary>
    [Fact]
    public void CurrentSessionReads_GoThroughTheGuardedHelper()
    {
        var code = SourceGate.ReadRepoFile(MediaCs);
        Assert.Contains("private static GlobalSystemMediaTransportControlsSession? TryGetCurrentSession(", code);
        var helper = SourceGate.MethodBody(
            code, "private static GlobalSystemMediaTransportControlsSession? TryGetCurrentSession(");
        Assert.Contains("manager.GetCurrentSession()", helper);
        Assert.Contains("catch (Exception ex)", helper);
        Assert.Contains("StarLog.Error(\"读取系统当前媒体会话失败\", ex)", helper);
    }

    /// <summary>护栏：裸的 <c>.GetCurrentSession()</c> 只许住在助手与 ResolveSession 两颗方法体内——
    /// 其余出口全部收编后，这一族在任何别处再冒头就是又开了一条裸奔口子。</summary>
    [Fact]
    public void BareCurrentSessionReads_ExistOnlyInside_ResolverOrHelper()
    {
        var code = SourceGate.ReadRepoFile(MediaCs);
        var rest = SourceGate.WithoutMethod(
            code, "private static GlobalSystemMediaTransportControlsSession? TryGetCurrentSession(");
        rest = SourceGate.WithoutMethod(rest, "private GlobalSystemMediaTransportControlsSession? ResolveSession()");
        Assert.DoesNotContain(".GetCurrentSession()", rest);
    }

    /// <summary>护栏：ResolveSession 体内那颗裸 GetCurrentSession 只服务已被 ReadSnapshotAsync 兜底的读路径；
    /// 控制命令（跳转进度/切播放模式）调用它必须落在各自的 try 之内——在 try 外会把 0x80070015
    /// 顺着被 UI 事件链 await 的 Task 甩出去（片427）。</summary>
    [Fact]
    public void ControlCommands_ResolveTheSession_InsideTheirOwnTry()
    {
        var code = SourceGate.ReadRepoFile(MediaCs);
        foreach (var signature in new[]
        {
            "private async Task<bool> SeekCoreAsync(",
            "private async Task<bool> CyclePlaybackModeCoreAsync()",
        })
        {
            var body = SourceGate.MethodBody(code, signature);
            var guard = body.IndexOf("try", StringComparison.Ordinal);
            var resolve = body.IndexOf("ResolveSession()", StringComparison.Ordinal);
            Assert.True(guard >= 0 && resolve > guard,
                $"{signature}…) 里 ResolveSession 必须在 try 之后——在 try 外就是裸奔");
        }
    }
}
