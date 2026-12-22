#nullable enable
using System;
using StarMark.Core.Performance;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 内存门禁的启动幂等位只在计时器真正装好之后才应占住：一次非法 interval 的失败 Start
/// 不能把 <c>_running</c> 永久留在 1，让后续合法 Start 静默变成空操作。
/// </summary>
public sealed class MemoryReclaimerStartTests
{
    [Fact]
    public void FailedStart_DoesNotPoisonRunningFlag_ForNextValidStart()
    {
        var reclaimer = new MemoryReclaimer();

        Assert.ThrowsAny<ArgumentException>(() => reclaimer.Start(TimeSpan.Zero));

        reclaimer.Start(TimeSpan.FromHours(1));
        try
        {
            Assert.True(reclaimer.LastWorkingSetMb > 0, "非法启动失败后，下一次合法 Start 应当真正启动监控");
        }
        finally
        {
            reclaimer.Stop();
        }
    }
}