#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions.Clipboard;
using StarMark.Integrations.Clipboard;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 剪贴板图片备份写回的取消口径：与 drops 写回同一课（片859）——取消是正当收手，
/// 不能吞成"写失败 false"后继续恢复，也不能把半写临时件留在 clip 目录里。
/// </summary>
public sealed class ClipboardImageBackupCancelGateTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"starmark_imgcancel_{Guid.NewGuid():N}");

    public ClipboardImageBackupCancelGateTests() => ClipAssets.FolderOverride = _dir;

    public void Dispose()
    {
        ClipAssets.FolderOverride = null;
        try { Directory.Delete(_dir, true); } catch { /* 临时目录留给系统清 */ }
    }

    [Fact]
    public async Task WriteBackFromBackupAsync_CancelledToken_ThrowsAndCleansTemp()
    {
        var name = "2026-09-27_1432_9f2a3b8c.png";
        Assert.True(ClipAssets.IsSafeFileName(name));
        var claimed = new HashSet<string> { name };
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ClipboardImageStore.WriteBackFromBackupAsync(
                name, new MemoryStream(new byte[] { 1, 2, 3 }), claimed, cts.Token));

        Assert.Empty(ClipboardImageStore.ListFiles());               // 半写的 *.tmp 同拍收回，不留残货
        Assert.False(File.Exists(Path.Combine(_dir, name)));
    }
}