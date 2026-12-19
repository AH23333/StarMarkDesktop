#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using StarMark.Abstractions.Clipboard;
using StarMark.Integrations.Clipboard;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片862：<see cref="ClipboardImageStore.WritePairAsync"/> 主图落盘失败时的残件口径——
/// 写失败留在 <c>*.tmp</c> 上的半件要当场清掉（与缩略图失败分支、启动对账同一口径），
/// 且只清临时件，不碰盘上同名目录/旧文件。
/// </summary>
public sealed class ClipboardImageWritePairTempGateTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"starmark_imgpair_{Guid.NewGuid():N}");

    public ClipboardImageWritePairTempGateTests() => ClipAssets.FolderOverride = _dir;

    public void Dispose()
    {
        ClipAssets.FolderOverride = null;
        try { Directory.Delete(_dir, true); } catch { /* 临时目录留给系统清 */ }
    }

    [Fact]
    public async Task WritePair_MainMoveFails_CleansMainTemp()
    {
        var main = "2026-09-27_1432_9f2a3b8c.png";
        var thumb = "2026-09-27_1432_9f2a3b8c_thumb.jpg";
        Assert.True(ClipAssets.IsSafeFileName(main));
        Assert.True(ClipAssets.IsSafeFileName(thumb));
        Directory.CreateDirectory(_dir);
        // 目标路径放一个同名目录，让 File.Move(temp, final, overwrite:true) 必然失败：模拟主图改名这一步失败。
        var finalDir = Path.Combine(_dir, main);
        Directory.CreateDirectory(finalDir);

        var (ok, error) = await ClipboardImageStore.WritePairAsync(
            main, thumb, new byte[] { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3 }, null);

        Assert.False(ok);
        Assert.False(string.IsNullOrEmpty(error));
        Assert.False(File.Exists(Path.Combine(_dir, ClipAssets.TempNameOf(main))));   // 半写 *.tmp 当场清，不等启动对账
        Assert.True(Directory.Exists(finalDir));                                      // 同名目录不是我们的件，不许被误删
    }
}