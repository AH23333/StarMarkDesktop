#nullable enable
using StarMark.Abstractions.Clipboard;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片863 门测：拖入文件占用那句话的空档判据是「一个件都没有」，
/// 不是「总字节为 0」。零字节的 .tmp 也是真实存在的临时件（崩溃时刚建完文件就断了），
/// 不能因为它没占字节就报成「空的」。
/// </summary>
public sealed class ClipboardDropZeroByteTempUsageGateTests
{
    [Fact]
    public void ZeroByteTempFileIsNotEmptyUsage()
    {
        var msg = ClipDropAssets.DescribeUsage(new ClipDropAssets.DropFootprint(0, 0), tempBytes: 0, tempCount: 1);

        Assert.Equal("drop.usage.full", LocAssert.KeyOf(msg));
        var files = LocAssert.Arm(msg, 0);
        Assert.Equal("drop.usage.files", LocAssert.KeyOf(files));
        Assert.Equal(0, LocAssert.Arg(files, 0));
        var temps = LocAssert.Arm(msg, 1);
        Assert.Equal("drop.usage.temps", LocAssert.KeyOf(temps));
        Assert.Equal(1, LocAssert.Arg(temps, 0));
        Assert.Equal(ClipAssets.DescribeBytes(0), LocAssert.Arg(temps, 1));
    }
}