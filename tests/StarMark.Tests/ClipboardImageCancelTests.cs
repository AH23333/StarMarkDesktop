#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Integrations.Clipboard;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片887：<see cref="ClipboardImageStore"/> 两条异步编码入口的取消口径——传进来的 ct 被叫停时
/// 取消就是取消，不许被兜底 catch 吞成"没有缩略图/读不出来"。
/// </summary>
public sealed class ClipboardImageCancelTests
{
    [Fact]
    public async Task EncodingHonorsCancellationInsteadOfTurningItIntoAFailure()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ClipboardImageStore.EncodeThumbnailAsync(new byte[4 * 2 * 2], 2, 2, cts.Token));

        // 非 PNG 字节会落到转码那一支；取消必须原样递出，不许被吞成 undecodable。
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ClipboardImageStore.TryReadBytesAsPngAsync(new byte[] { 1, 2, 3, 4 }, cts.Token));
    }
}