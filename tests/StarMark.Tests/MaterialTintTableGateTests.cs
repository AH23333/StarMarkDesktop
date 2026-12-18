#nullable enable
using System;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 材质取色的「一张表」闸门（片815）：<see cref="StarMark.Core.Appearance.MaterialTint"/> 的类注两处声称
/// 各档的 (Alpha 下限, Alpha 上限, 强调色偏向) 同表、加一档材质时只改一处。
/// <para>
/// 旧实现把同一对上下限在 <c>BackdropAlpha</c> 的 Lerp 里又抄了一遍，<c>RangeFor</c> 的前两格没人读——
/// 表一改就两处漂，「换了颜色顺手换了材质」正是这么来的。纯算术那一半住在
/// <see cref="MaterialTintTests"/>（逐位对拍旧算式），这一档只管形状：区间只许有一份。
/// </para>
/// </summary>
public sealed class MaterialTintTableGateTests
{
    private const string Source = "src/StarMark.Core/Appearance/MaterialTint.cs";

    /// <summary>① 四对上下限在<b>抹掉注释后的源码</b>里各只出现一次（把注释里复述的旧话排除在外）。</summary>
    [Fact]
    public void EachTierAlphaRangeAppearsExactlyOnce()
    {
        var code = Code(ReadRepoFile(Source));
        foreach (var pair in new[] { "0.12, 0.92", "0.30, 0.98", "0.38, 0.99", "0.06, 0.80" })
            Assert.Equal(1, Count(code, pair));
    }

    /// <summary>② alpha 性格必须从那张共用的表里取，不许在 <c>BackdropAlpha</c> 里另写一份数字。</summary>
    [Fact]
    public void TheAlphaCharacterReadsTheSharedTable()
    {
        var alpha = MethodBody(Code(ReadRepoFile(Source)), "public static byte BackdropAlpha(");
        Assert.Contains("RangeFor(kind)", alpha, StringComparison.Ordinal);
        Assert.DoesNotContain("0.12, 0.92", alpha, StringComparison.Ordinal);
        Assert.DoesNotContain("0.30, 0.98", alpha, StringComparison.Ordinal);
        Assert.DoesNotContain("0.38, 0.99", alpha, StringComparison.Ordinal);
        Assert.DoesNotContain("0.06, 0.80", alpha, StringComparison.Ordinal);
    }
}