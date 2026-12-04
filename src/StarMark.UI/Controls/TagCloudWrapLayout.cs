#nullable enable
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace StarMark.UI.Controls;

/// <summary>
/// 标签云流式布局（片380）：每颗 chip 按<b>内容自适应宽</b>，排满一行自动换行——取代
/// <c>UniformGridLayout</c> 钉死的四列等宽格（<c>MaximumRowsOrColumns="4"</c> 让一颗三四个字的
/// 标签也占四分之一行宽，几百颗标签把页面拖成巨长）。横向间隔与纵向行距共用一颗 <see cref="Spacing"/>。
/// <para>为什么自写而不是继续用 <c>UniformGridLayout</c>：那把尺是「格子等宽」——列数再怎么动态，
/// 短标签与长标签同宽，横向空间照样浪费；标签云要的是「按内容流」。<c>ItemsRepeater</c> 没有
/// 内建的 wrap 布局（工具箱也没引 WinUI 那颗 <c>WrapPanel</c>），所以落一颗最小的
/// <see cref="NonVirtualizingLayout"/>：标签云量级（几百颗）下非虚拟化没有实际代价，
/// 换来的是一颗能被门测试钉住的、无第三方依赖的正身。</para>
/// </summary>
public sealed class TagCloudWrapLayout : NonVirtualizingLayout
{
    /// <summary>横向间隔与纵向行距（逻辑像素，默认 6——与旧 UniformGridLayout 的 Min 列/行距同值）。</summary>
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(TagCloudWrapLayout),
        new PropertyMetadata(6.0, OnSpacingChanged));

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    private static void OnSpacingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((TagCloudWrapLayout)d).InvalidateMeasure();

    protected override Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize)
    {
        for (var i = 0; i < context.Children.Count; i++)
            context.Children[i].Measure(availableSize);
        return Compute(context, availableSize).Extent;
    }

    protected override Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize)
    {
        // 排布阶段只消费 Measure 已算好的 DesiredSize（不重复 Measure），换行断点按 finalSize 重算——
        // 宿主拉伸/收缩时断点跟着走，位置永远对得上。
        var rects = Compute(context, finalSize).Rects;
        for (var i = 0; i < rects.Count; i++)
            context.Children[i].Arrange(rects[i]);
        return finalSize;
    }

    /// <summary>
    /// 同一套算法两遍共用：逐颗向当前行尾放，行宽超过约束就换行（行首那颗永不换——防孤儿死循环）。
    /// Measure 与 Arrange 各自从头跑一遍，行内位置只依赖「本行已放多宽」，结果天然一致。
    /// </summary>
    private (List<Rect> Rects, Size Extent) Compute(NonVirtualizingLayoutContext context, Size constraint)
    {
        var children = context.Children;
        var rects = new List<Rect>(children.Count);
        var spacing = Spacing;
        var limit = double.IsInfinity(constraint.Width) ? double.MaxValue : constraint.Width;

        double x = 0, y = 0, rowHeight = 0, maxRowWidth = 0;
        for (var i = 0; i < children.Count; i++)
        {
            var size = children[i].DesiredSize;
            if (x > 0 && x + size.Width > limit)
            {
                maxRowWidth = Math.Max(maxRowWidth, x - spacing);   // 定格上一行净宽（去掉尾随那颗间隔）
                x = 0;
                y += rowHeight + spacing;
                rowHeight = 0;
            }
            rects.Add(new Rect(x, y, size.Width, size.Height));
            x += size.Width + spacing;
            rowHeight = Math.Max(rowHeight, size.Height);
        }
        maxRowWidth = Math.Max(maxRowWidth, children.Count == 0 ? 0 : x - spacing);

        var extent = new Size(
            double.IsInfinity(constraint.Width) ? maxRowWidth : Math.Min(constraint.Width, maxRowWidth),
            children.Count == 0 ? 0 : y + rowHeight);
        return (rects, extent);
    }
}
