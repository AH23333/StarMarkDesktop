#nullable enable
using Windows.Graphics;
using Xunit;
using StarMark.Core.Widgets;

namespace StarMark.Tests;

/// <summary>
/// 桌面组件边缘吸附算法测试。
/// 前 8 个用例为 DeskBox <c>WidgetSnapCalculatorTests</c> 的等价移植（权威行为契约），
/// 后 9 个为 StarMark 补充用例（物理像素尺度下的贴合/对齐/屏幕边缘）。
/// 全部坐标为物理像素。
/// </summary>
public sealed class WidgetSnapCalculatorTests
{
    private static readonly WidgetSnapTarget s_target = new(
        new RectInt32(202, 202, 100, 100),
        new IntPtr(42));

    private static readonly RectInt32 s_work = new(0, 0, 1920, 1040);

    // ───────── DeskBox 移植用例（spacing 5 / engage 8 / release 12）─────────

    [Fact]
    public void Move_RightEdgeKeepsConfiguredGapBeforeTarget()
    {
        WidgetMoveSnapResult result = Move(new RectInt32(96, 220, 100, 60));

        Assert.Equal(97, result.Bounds.X);
        WidgetSnapMatch match = AssertSnap(result.HorizontalMatch);
        Assert.Equal(WidgetSnapEdge.Right, match.SourceEdge);
        Assert.Equal(WidgetSnapEdge.Left, match.TargetEdge);
        Assert.True(match.UsesSpacing);
        Assert.Equal(197, match.Coordinate);
    }

    [Fact]
    public void Move_LeftEdgeKeepsConfiguredGapAfterTarget()
    {
        var target = new WidgetSnapTarget(new RectInt32(0, 20, 100, 100), new IntPtr(43));

        WidgetMoveSnapResult result = WidgetSnapCalculator.ResolveMove(
            new RectInt32(104, 40, 100, 60),
            [target],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12);

        Assert.Equal(105, result.Bounds.X);
        WidgetSnapMatch match = AssertSnap(result.HorizontalMatch);
        Assert.Equal(WidgetSnapEdge.Left, match.SourceEdge);
        Assert.Equal(WidgetSnapEdge.Right, match.TargetEdge);
        Assert.True(match.UsesSpacing);
    }

    [Fact]
    public void Move_BottomEdgeKeepsConfiguredGapAboveTarget()
    {
        WidgetMoveSnapResult result = Move(new RectInt32(220, 96, 60, 100));

        Assert.Equal(97, result.Bounds.Y);
        WidgetSnapMatch match = AssertSnap(result.VerticalMatch);
        Assert.Equal(WidgetSnapEdge.Bottom, match.SourceEdge);
        Assert.Equal(WidgetSnapEdge.Top, match.TargetEdge);
        Assert.True(match.UsesSpacing);
    }

    [Fact]
    public void Move_TopEdgeKeepsConfiguredGapBelowTarget()
    {
        var target = new WidgetSnapTarget(new RectInt32(20, 0, 100, 100), new IntPtr(44));

        WidgetMoveSnapResult result = WidgetSnapCalculator.ResolveMove(
            new RectInt32(40, 104, 60, 100),
            [target],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12);

        Assert.Equal(105, result.Bounds.Y);
        WidgetSnapMatch match = AssertSnap(result.VerticalMatch);
        Assert.Equal(WidgetSnapEdge.Top, match.SourceEdge);
        Assert.Equal(WidgetSnapEdge.Bottom, match.TargetEdge);
        Assert.True(match.UsesSpacing);
    }

    [Fact]
    public void Move_SameEdgeAlignmentDoesNotAddSpacing()
    {
        WidgetMoveSnapResult result = Move(new RectInt32(205, 220, 80, 60));

        Assert.Equal(202, result.Bounds.X);
        WidgetSnapMatch match = AssertSnap(result.HorizontalMatch);
        Assert.Equal(WidgetSnapEdge.Left, match.SourceEdge);
        Assert.Equal(WidgetSnapEdge.Left, match.TargetEdge);
        Assert.False(match.UsesSpacing);
    }

    [Fact]
    public void Move_WorkAreaRightAndBottomEdgesUseZeroGap()
    {
        WidgetMoveSnapResult result = WidgetSnapCalculator.ResolveMove(
            new RectInt32(901, 701, 100, 100),
            [],
            new RectInt32(0, 0, 1000, 800),
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12);

        Assert.Equal(900, result.Bounds.X);
        Assert.Equal(700, result.Bounds.Y);
        Assert.Equal(IntPtr.Zero, AssertSnap(result.HorizontalMatch).TargetWindowHandle);
        Assert.Equal(IntPtr.Zero, AssertSnap(result.VerticalMatch).TargetWindowHandle);
    }

    [Fact]
    public void Move_StickyMatchHoldsUntilReleaseThreshold()
    {
        WidgetMoveSnapResult engaged = Move(new RectInt32(96, 220, 100, 60));
        WidgetSnapMatch sticky = AssertSnap(engaged.HorizontalMatch);

        WidgetMoveSnapResult held = WidgetSnapCalculator.ResolveMove(
            new RectInt32(108, 220, 100, 60),
            [s_target],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12,
            stickyHorizontal: sticky);
        WidgetMoveSnapResult released = WidgetSnapCalculator.ResolveMove(
            new RectInt32(110, 220, 100, 60),
            [s_target],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12,
            stickyHorizontal: sticky);

        Assert.Equal(97, held.Bounds.X);
        Assert.NotNull(held.HorizontalMatch);
        Assert.Equal(110, released.Bounds.X);
        Assert.Null(released.HorizontalMatch);
    }

    [Fact]
    public void Resize_RightEdgeUsesConfiguredGap()
    {
        WidgetSnapMatch? match = WidgetSnapCalculator.ResolveResizeEdge(
            new RectInt32(96, 220, 100, 60),
            WidgetSnapEdge.Right,
            [s_target],
            workArea: null,
            spacing: 5,
            threshold: 8);

        WidgetSnapMatch snap = AssertSnap(match);
        Assert.Equal(197, snap.Coordinate);
        Assert.True(snap.UsesSpacing);
    }

    // ───────── StarMark 补充用例（spacing 8 / engage 24，1920×1040）─────────

    [Fact]
    public void LeftEdge_AbutsToTargetRight_WithSpacing()
    {
        // 目标右缘 500 → 贴合位 508；候选左缘 530（偏差 22 ≤ 24）吸到 508。
        // 同时候选顶缘 120 与目标顶缘 100 相差 20，属真实的顶边对齐，纵向也吸附到 100。
        // 两个轴都基于原始 proposed 求解，互不影响。
        var target = new RectInt32(300, 100, 200, 300);
        var snapped = Snap(new RectInt32(530, 120, 200, 200), target);
        Assert.Equal(508, snapped.X);
        Assert.Equal(100, snapped.Y);
    }

    [Fact]
    public void LeftEdge_AlignsWithTargetLeft_WhenOverlapping()
    {
        var target = new RectInt32(300, 100, 200, 300);
        var snapped = Snap(new RectInt32(305, 350, 200, 200), target);
        Assert.Equal(300, snapped.X);
    }

    [Fact]
    public void PerpendicularDistanceIsTiebreakerNotGate()
    {
        // DeskBox 语义：垂直距离只作同 delta 时的打散条件，不作门槛。
        // 纵向相距 100px 时，左缘偏差 5 依然对齐（与 Figma 智能参考线一致）。
        var target = new RectInt32(300, 100, 200, 300);
        var snapped = Snap(new RectInt32(305, 500, 200, 200), target);
        Assert.Equal(300, snapped.X);
    }

    [Fact]
    public void Snaps_ToMonitorLeftEdge()
    {
        // 计算器按零间隙吸附屏幕边，留白由 InsetWorkArea 完成
        var snapped = SnapInset(new RectInt32(4, 100, 200, 200));
        Assert.Equal(8, snapped.X);
    }

    [Fact]
    public void Snaps_ToMonitorTopEdge()
    {
        var snapped = SnapInset(new RectInt32(300, 3, 200, 200));
        Assert.Equal(8, snapped.Y);
    }

    [Fact]
    public void NoSnap_WhenDeltaExceedsThreshold()
    {
        // 目标右缘 500 → 贴合位 508；候选左缘 560，偏差 52 > 24
        var target = new RectInt32(300, 100, 200, 300);
        var snapped = Snap(new RectInt32(560, 120, 200, 200), target);
        Assert.Equal(560, snapped.X);
    }

    [Fact]
    public void TopEdge_AbutsToTargetBottom_WithSpacing()
    {
        // 目标底缘 400 → 贴合位 408；候选顶缘 414（偏差 6）
        var target = new RectInt32(100, 100, 300, 300);
        var snapped = Snap(new RectInt32(140, 414, 200, 200), target);
        Assert.Equal(408, snapped.Y);
        Assert.Equal(140, snapped.X);
    }

    [Fact]
    public void RightEdge_AlignsWithTargetRight()
    {
        var target = new RectInt32(300, 100, 200, 300);
        var snapped = Snap(new RectInt32(306, 150, 200, 200), target);
        Assert.Equal(300, snapped.X);
    }

    [Fact]
    public void EmptyTargets_OnlyMonitorSnaps()
    {
        var snapped = Snap(new RectInt32(900, 500, 200, 200));
        Assert.Equal(900, snapped.X);
        Assert.Equal(500, snapped.Y);
    }

    [Fact]
    public void InsetWorkArea_KeepsCenterAndClamps()
    {
        var inset = WidgetSnapCalculator.InsetWorkArea(new RectInt32(0, 0, 1000, 800), 8);
        Assert.Equal(new RectInt32(8, 8, 984, 784), inset);
        Assert.Equal(new RectInt32(0, 0, 1000, 800), WidgetSnapCalculator.InsetWorkArea(new RectInt32(0, 0, 1000, 800), 0));
    }

    /// <summary>
    /// 契约护栏（DI）：<see cref="WidgetSnapCalculator.IntervalGap"/> 是 public 纯函数，
    /// 也是吸附打散项 <c>PerpendicularGap</c> 的唯一生产者（<c>WidgetSnapCalculator.cs:246-247</c>），
    /// 但此前无任何用例名或断言触及其三臂与 <c>&lt;</c> 严格边界——现有 Snap 测仅在候选 delta 相等时
    /// 才间接依赖它，且从不校验其返回值。两离区臂分别返回 <c>secondStart - firstEnd</c> 与
    /// <c>firstStart - secondEnd</c>，若符号写反或两臂互换，离区 gap 会变负/错值，导致 delta 相等时
    /// <c>IsBetter</c> 选中错误候选（用户看到的贴合边静默错位），而现有断言全部照过。
    /// 离区用例刻意取**非对称**数字（0/10↔25/28），故一次即钉死「方向 + 符号」；相切两端点验证
    /// 边界为严格 <c>&lt;</c>（相接判 0 间隙，非负 gap）。纯确定性算术，无需探针。
    /// </summary>
    [Theory]
    [InlineData(0, 10, 25, 28, 15)]  // first 整体在左 → secondStart-firstEnd（非对称，锁死方向与符号）
    [InlineData(25, 28, 0, 10, 15)]  // second 整体在左 → firstStart-secondEnd
    [InlineData(0, 10, 20, 30, 10)]  // 左离（对称复核）
    [InlineData(20, 30, 0, 10, 10)]  // 右离（对称复核）
    [InlineData(0, 20, 10, 30, 0)]   // 部分重叠 → 0
    [InlineData(0, 100, 20, 30, 0)]  // 包含 → 0
    [InlineData(0, 10, 10, 20, 0)]   // 端点相切（first 在左）：严格 < → 判 0 间隙
    [InlineData(10, 20, 0, 10, 0)]   // 端点相切（second 在左）：严格 < → 判 0 间隙
    public void IntervalGap_DisjointOverlapAndTouching_AreSignedCorrectly(
        int firstStart, int firstEnd, int secondStart, int secondEnd, int expected)
    {
        Assert.Equal(expected, WidgetSnapCalculator.IntervalGap(firstStart, firstEnd, secondStart, secondEnd));
    }

    // ───────── 迟滞（sticky）求解两臂：跨轴守卫 + 释放闭区间边界 ─────────

    /// <summary>
    /// 契约护栏（DU-1a）：<see cref="WidgetSnapCalculator.ResolveMove"/> 的水平轴必须拒绝
    /// 一条竖边（Top/Bottom）sticky。守卫条件 <c>horizontal != (SourceEdge is Left or Right)</c>
    /// （<c>WidgetSnapCalculator.cs:205</c>）此前从未被任何用例进入——<c>stickyVertical</c> 形参
    /// 全程未被使用，<c>stickyHorizontal</c> 也只喂过真正的横边匹配。若守卫缺失或判反，
    /// 误传到水平槽的竖边匹配会把窗口 X 拉到那条竖边匹配的 ResolvedOrigin，
    /// 造成「拖水平却纵向跳档」的跨轴污染。这里刻意把 proposedX 放进 release 半径内
    /// （|505−500|=5 ≤ 12），使唯一能阻止吸附的只剩轴守卫本身，从而把守卫与阈值区分开。
    /// </summary>
    [Fact]
    public void ResolveMove_HorizontalAxis_RejectsVerticalEdgeSticky()
    {
        var wrongAxisSticky = new WidgetSnapMatch(
            WidgetSnapEdge.Top, WidgetSnapEdge.Bottom, 500, 500, IntPtr.Zero, UsesSpacing: false, Delta: 0);

        WidgetMoveSnapResult result = WidgetSnapCalculator.ResolveMove(
            new RectInt32(505, 600, 100, 100),
            [],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12,
            stickyHorizontal: wrongAxisSticky);

        Assert.Null(result.HorizontalMatch);
        Assert.Equal(505, result.Bounds.X);   // 未吸附到 500：证明守卫生效，而非阈值巧合
    }

    /// <summary>
    /// 契约护栏（DU-1b）：与 DU-1a 镜像——垂直轴必须拒绝误传进 <c>stickyVertical</c> 的横边
    /// （Left/Right）匹配。同样把 proposedY 放进 release 半径（|505−500|=5），锁定轴守卫。
    /// </summary>
    [Fact]
    public void ResolveMove_VerticalAxis_RejectsHorizontalEdgeSticky()
    {
        var wrongAxisSticky = new WidgetSnapMatch(
            WidgetSnapEdge.Left, WidgetSnapEdge.Right, 500, 500, IntPtr.Zero, UsesSpacing: false, Delta: 0);

        WidgetMoveSnapResult result = WidgetSnapCalculator.ResolveMove(
            new RectInt32(600, 505, 100, 100),
            [],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12,
            stickyVertical: wrongAxisSticky);

        Assert.Null(result.VerticalMatch);
        Assert.Equal(505, result.Bounds.Y);
    }

    /// <summary>
    /// 契约护栏（DU-2）：迟滞脱离用 <c>delta &lt;= releaseThreshold</c>（含等号，
    /// <c>WidgetSnapCalculator.cs:211</c>）。既有 <c>Move_StickyMatchHoldsUntilReleaseThreshold</c>
    /// 只喂 delta=11（保持）与 13（脱离），恰好跳过 ==12 的闭区间临界；若误写成严格 <c>&lt;</c>，
    /// 恰好停在 release 边上的窗口会提前脱附，用户拖过该像素瞬间界面抖动。
    /// 全为整数算术，无浮点临界陷阱。
    /// </summary>
    [Fact]
    public void ResolveMove_StickyReleaseBoundary_IsInclusiveAtThreshold()
    {
        var sticky = new WidgetSnapMatch(
            WidgetSnapEdge.Right, WidgetSnapEdge.Left, 197, 97, new IntPtr(42), UsesSpacing: true, Delta: 0);

        // |109−97| = 12 == release → 仍保持吸附，X 解析回 97，Delta 记为 12
        WidgetMoveSnapResult atBoundary = WidgetSnapCalculator.ResolveMove(
            new RectInt32(109, 220, 100, 60),
            [s_target],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12,
            stickyHorizontal: sticky);
        Assert.Equal(97, atBoundary.Bounds.X);
        Assert.Equal(12, AssertSnap(atBoundary.HorizontalMatch).Delta);

        // |110−97| = 13 > release → 脱离，回落自由求解（该位无候选命中，X 保持 110）
        WidgetMoveSnapResult pastBoundary = WidgetSnapCalculator.ResolveMove(
            new RectInt32(110, 220, 100, 60),
            [s_target],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12,
            stickyHorizontal: sticky);
        Assert.Null(pastBoundary.HorizontalMatch);
        Assert.Equal(110, pastBoundary.Bounds.X);
    }

    // ───────── 极端坐标整型溢出（片881）：差值/Math.Abs 先扩 long，避免回绕或抛穿 ─────────

    /// <summary>
    /// 契约护栏（DV-1）：<see cref="WidgetSnapCalculator.IntervalGap"/> 的两条离区臂此前直接以 int
    /// 相减（<c>secondStart - firstEnd</c> / <c>firstStart - secondEnd</c>）。两端跨度跨满 int 范围时
    /// 结果回绕成负值（-1），而间距是非负距离；负 gap 会在候选 delta 相等时让 <c>IsBetter</c>
    /// 选中错误候选边（用户看到的贴合边静默错位）。修复后差值先扩 long 再夹到 <see cref="int.MaxValue"/>。
    /// 下列对称极值两臂各覆盖一次。
    /// </summary>
    [Theory]
    [InlineData(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue, int.MaxValue)]
    [InlineData(int.MaxValue, int.MaxValue, int.MinValue, int.MinValue, int.MaxValue)]
    public void IntervalGap_ExtremeDisjoint_ClampsInsteadOfWrapping(
        int firstStart, int firstEnd, int secondStart, int secondEnd, int expected)
    {
        Assert.Equal(expected, WidgetSnapCalculator.IntervalGap(firstStart, firstEnd, secondStart, secondEnd));
    }

    /// <summary>
    /// 契约护栏（DV-2）：迟滞求解 <c>ResolveStickyMoveMatch</c> 用
    /// <c>Math.Abs(proposedOrigin - ResolvedOrigin)</c> 算 delta（<c>WidgetSnapCalculator.cs:219</c>）。
    /// 差值恰为 <see cref="int.MinValue"/> 时 <c>Math.Abs(int.MinValue)</c> 抛 <see cref="OverflowException"/>，
    /// 让一次普通拖动直接崩。修复后差值先扩 long：极值 delta 夹到 int.MaxValue → 远超 release → 正常脱附。
    /// </summary>
    [Fact]
    public void ResolveMove_StickyDeltaExtreme_ClampsAndReleasesWithoutThrowing()
    {
        var sticky = new WidgetSnapMatch(
            WidgetSnapEdge.Left, WidgetSnapEdge.Left, 0, 0, IntPtr.Zero, UsesSpacing: false, Delta: 0);

        WidgetMoveSnapResult result = WidgetSnapCalculator.ResolveMove(
            new RectInt32(int.MinValue, 0, 100, 100),
            [],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12,
            stickyHorizontal: sticky);

        Assert.Null(result.HorizontalMatch);
        Assert.Equal(int.MinValue, result.Bounds.X);
    }

    /// <summary>
    /// 契约护栏（DV-3）：候选管线里另两处 <c>Math.Abs</c>——<c>CreateCandidate</c> 的
    /// <c>Math.Abs(currentCoordinate - coordinate)</c>（<c>WidgetSnapCalculator.cs:354</c>）与
    /// <c>EvaluateWidgetCandidates</c> 的轴心距 <c>Math.Abs(source.X + source.Width/2 - ...)</c>
    /// （<c>WidgetSnapCalculator.cs:258-259</c>）——在极值坐标下都会抛 OverflowException。
    /// 这里 source 左缘取 <see cref="int.MinValue"/>、目标左缘取 0：横向候选 delta 与纵向轴心距
    /// 的差值均恰为 int.MinValue。修复后二者都夹到 int.MaxValue → 超阈值不收候选，返回未吸附且不抛异常。
    /// </summary>
    [Fact]
    public void ResolveMove_CandidateDeltaExtreme_ClampsWithoutThrowing()
    {
        var target = new WidgetSnapTarget(new RectInt32(0, 0, 100, 100), IntPtr.Zero);

        WidgetMoveSnapResult result = WidgetSnapCalculator.ResolveMove(
            new RectInt32(int.MinValue, 0, 100, 100),
            [target],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12);

        Assert.Null(result.HorizontalMatch);
        Assert.Equal(int.MinValue, result.Bounds.X);
    }

    // ───────── 辅助 ─────────

    private static WidgetMoveSnapResult Move(RectInt32 proposedBounds) =>
        WidgetSnapCalculator.ResolveMove(
            proposedBounds,
            [s_target],
            workArea: null,
            spacing: 5,
            engageThreshold: 8,
            releaseThreshold: 12);

    private static RectInt32 Snap(RectInt32 proposed, params RectInt32[] targets) =>
        WidgetSnapCalculator.SnapMove(proposed, targets, s_work, spacing: 8, engageThreshold: 24);

    private static RectInt32 SnapInset(RectInt32 proposed, params RectInt32[] targets) =>
        WidgetSnapCalculator.SnapMove(
            proposed,
            targets,
            WidgetSnapCalculator.InsetWorkArea(s_work, WidgetSnapCalculator.DefaultScreenMargin),
            spacing: 8,
            engageThreshold: 24);

    private static WidgetSnapMatch AssertSnap(WidgetSnapMatch? match)
    {
        Assert.True(match.HasValue);
        return match.GetValueOrDefault();
    }
}
