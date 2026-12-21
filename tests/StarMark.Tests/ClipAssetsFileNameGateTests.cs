#nullable enable
using StarMark.Abstractions.Clipboard;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片861：图片文件名的名册必须与 drops 同一口径——Windows 文件名不许出现的字符
/// （<c>* " &lt; &gt; |</c> 与控制符）一律拒；<see cref="ClipAssets.FullPathOf"/> 随之返回 <c>null</c>，
/// 不让手改备份里的坏名字过第一道防线再交给文件系统。
/// </summary>
public sealed class ClipAssetsFileNameGateTests
{
    [Theory]
    [InlineData("2026-09-28_0915_9f2a3b8c*.png")]
    [InlineData("2026-09-28_0915_9f2a3b8c\".png")]
    [InlineData("2026-09-28_0915_9f2a3b8c<.png")]
    [InlineData("2026-09-28_0915_9f2a3b8c>.png")]
    [InlineData("2026-09-28_0915_9f2a3b8c|.png")]
    [InlineData("2026-09-28_0915_9f2a3b8c\t.png")]
    public void RosterRejectsWindowsIllegalCharacters(string name)
    {
        Assert.False(ClipAssets.IsSafeFileName(name));
        Assert.Null(ClipAssets.FullPathOf(name));
    }

    [Theory]
    [InlineData("CON.png")]
    [InlineData("nul.jpg")]
    [InlineData("PRN.png")]
    [InlineData("COM1.png")]
    [InlineData("lpt9.tmp")]
    [InlineData("CON.tar.png")]
    public void RosterRejectsWindowsReservedDeviceNames(string name)
    {
        Assert.False(ClipAssets.IsSafeFileName(name));
        Assert.Null(ClipAssets.FullPathOf(name));
    }
}