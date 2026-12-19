#nullable enable
using System;
using StarMark.Integrations.Capture;
using Xunit;

namespace StarMark.Tests;

public sealed class TextGeometryTests
{
    [Fact]
    public void NormaliseNeverReturns360AndNonFiniteAnglesFallBackToZero()
    {
        // 极小负数加回 360 时双精度舍入成 360.0，越过「0 ≤ a < 360」的上界。
        Assert.Equal(0d, TextGeometry.Normalise(-1e-15));

        // NaN/∞ 没有可旋转的角度：按「弄坏了就回落 0」的既有口径，别让 NaN 传进外接框取整。
        Assert.Equal(0d, TextGeometry.Normalise(double.PositiveInfinity));
        Assert.Equal(0d, TextGeometry.Normalise(double.NaN));
        Assert.Equal((1d, 0d), TextGeometry.RotationOf(double.PositiveInfinity));
        Assert.Equal((10, 20, 110, 50), TextGeometry.RotatedBox(10, 20, 100, 30, double.PositiveInfinity));
    }
}