#nullable enable
using StarMark.Abstractions;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片374·P-328 第二刀（㉛「对比研究」）的行为面：选择篮的三态翻转／上限／移除／清空／顺序。
/// 纯逻辑住 Abstractions（<see cref="CompareBasket"/>），这里真单测直测；
/// UI 接线（卡片菜单/工具栏/对比面）由 <c>CompareGateTests</c> 的 SourceGate 罩。
/// </summary>
public sealed class CompareBasketTests
{
    /// <summary>翻转对称：不在篮→Added（进篮）、在篮→Removed（出篮）。</summary>
    [Fact]
    public void Toggle_AddsWhenAbsent_RemovesWhenPresent()
    {
        var basket = new CompareBasket();
        Assert.Equal(CompareToggleResult.Added, basket.Toggle(7));
        Assert.True(basket.Contains(7));
        Assert.Equal(1, basket.Count);
        Assert.Equal(CompareToggleResult.Removed, basket.Toggle(7));
        Assert.False(basket.Contains(7));
        Assert.Equal(0, basket.Count);
    }

    /// <summary>上限 4：满篮再加＝Full（篮不动，⛔ 假装成功）；腾出位子后新候选能进，
    /// 且 Full 那一发不许留下「拉黑名单」之类的副作用。</summary>
    [Fact]
    public void Toggle_FullRefusesExtra_WithoutTouchingBasket()
    {
        var basket = new CompareBasket();
        for (var id = 1L; id <= CompareBasket.MaxEntries; id++)
            Assert.Equal(CompareToggleResult.Added, basket.Toggle(id));
        Assert.Equal(CompareBasket.MaxEntries, basket.Count);

        // 满了：第 5 颗吃 Full，篮一根毫毛不动
        Assert.Equal(CompareToggleResult.Full, basket.Toggle(99));
        Assert.Equal(CompareBasket.MaxEntries, basket.Count);
        Assert.False(basket.Contains(99));

        // 腾出一个位子后，同一颗候选再进＝Added
        Assert.Equal(CompareToggleResult.Removed, basket.Toggle(2));
        Assert.Equal(CompareToggleResult.Added, basket.Toggle(99));
        Assert.True(basket.Contains(99));
    }

    /// <summary>顺序＝加入顺序（对比面的列按它摆）。</summary>
    [Fact]
    public void Ids_PreserveInsertionOrder()
    {
        var basket = new CompareBasket();
        basket.Toggle(3);
        basket.Toggle(1);
        basket.Toggle(2);
        Assert.Equal(new long[] { 3, 1, 2 }, basket.Ids);
    }

    /// <summary>移除不在篮的 id＝无操作（对比面重建后的迟到点击不该抛）。</summary>
    [Fact]
    public void Remove_AbsentIdIsNoOp()
    {
        var basket = new CompareBasket();
        basket.Toggle(1);
        basket.Remove(99);
        Assert.Equal(1, basket.Count);
        Assert.True(basket.Contains(1));
    }

    /// <summary>清空＝全拿走；空篮再清一次也不抛。</summary>
    [Fact]
    public void Clear_EmptiesBasket_AndIsSafeOnEmpty()
    {
        var basket = new CompareBasket();
        basket.Toggle(1);
        basket.Toggle(2);
        basket.Clear();
        Assert.Equal(0, basket.Count);
        Assert.Empty(basket.Ids);
        basket.Clear();
        Assert.Equal(0, basket.Count);
    }
}
