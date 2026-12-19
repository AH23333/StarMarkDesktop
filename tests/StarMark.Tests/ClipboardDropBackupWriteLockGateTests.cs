#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions.Clipboard;
using StarMark.Integrations.Clipboard;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片865 门测：拖入文件的写盘串行锁只被 <see cref="ClipboardDropFileStore.TryWriteAsync"/> 拿着，
/// 备份恢复侧的 <see cref="ClipboardDropFileStore.WriteBackFromBackupAsync"/> 写的是同一个临时名
/// （<see cref="ClipDropAssets.TempNameOf"/>），却完全绕过这把锁——两条腿并发时会把对方写了一半的
/// .tmp 抢先改名成正式件。这里拿住共享锁再发起恢复写，旧码会立刻落盘（不等待），新码必须等锁放行。
/// </summary>
public sealed class ClipboardDropBackupWriteLockGateTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"starmark_droplock_{Guid.NewGuid():N}");

    public ClipboardDropBackupWriteLockGateTests() => ClipDropAssets.FolderOverride = _dir;

    public void Dispose()
    {
        ClipDropAssets.FolderOverride = null;
        try { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); } catch { }
    }

    [Fact]
    public async Task WriteBackFromBackup_WaitsForTheSharedWriteLockBeforeTouchingTheTempFile()
    {
        var field = typeof(ClipboardDropFileStore).GetField("WriteLock", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        var gate = (SemaphoreSlim)field.GetValue(null)!;
        await gate.WaitAsync();
        var released = false;
        try
        {
            var name = "0123456789ab_并发恢复件.bin";
            var claimed = new HashSet<string> { name };
            var task = ClipboardDropFileStore.WriteBackFromBackupAsync(
                name, new MemoryStream(new byte[] { 1, 2, 3 }), claimed, CancellationToken.None);

            var winner = await Task.WhenAny(task, Task.Delay(200));
            Assert.NotSame(task, winner);                       // 旧码：不等锁直接写完，200ms 前任务已完成
            Assert.Empty(ClipboardDropFileStore.ListFiles());   // 锁未放行期间一个临时件都不许落盘

            gate.Release();
            released = true;
            Assert.True(await task.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.Single(ClipboardDropFileStore.ListFiles());
        }
        finally
        {
            if (!released) gate.Release();
        }
    }
}