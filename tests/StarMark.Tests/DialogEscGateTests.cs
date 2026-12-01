#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 点11（片336·段二）的闸门：弹窗 Esc 关窗只许住<b>窗根的隧道事件</b>——<c>CenteredDialog.MountCore</c>
/// 挂在窗口根元素上的 <c>PreviewKeyDown</c>，⛔ 挂在某颗子元素（按钮／输入框）的 <c>KeyDown</c> 上。
/// <para>实锤现场（用户实测原话点11「测试点太多，但大部分都不能esc关弹窗」）：<c>ConfirmAsync</c> 把 Esc 绑在
/// primary 按钮的 KeyDown 上，而初始焦点程序化给了 cancel——弹窗刚开（最常见按键时刻）按 Esc 是哑的；
/// <c>PromptAsync</c> 同族（Esc 只挂输入框，Tab 进按钮就哑）。五颗工厂现在统一把 Esc 交给
/// <c>MountCore</c> 那一条腿：PreviewKeyDown 是隧道事件，焦点在窗内任意子元素都先到根，子元素吞不掉。</para>
/// <para>普查里 Esc 原本就通的几位不在本门钉子范围：ContentDialog 两处（GuideUi／SettingsPage.Health，
/// <c>DefaultButton=Close</c> 原生可关）、组件外观编辑器（窗根 KeyDown）、命令面板（输入框 Esc）——
/// 普查记录见报告 §七百二十四。</para>
/// </summary>
public sealed class DialogEscGateTests
{
    private const string Dialog = "src/StarMark.UI/Helpers/CenteredDialog.cs";

    private static string CodeOf(string rel) => SourceGate.Code(SourceGate.ReadRepoFile(rel));

    private static int Times(string haystack, string needle) =>
        haystack.Length == 0 || needle.Length == 0 ? 0 : haystack.Split(new[] { needle }, StringSplitOptions.None).Length - 1;

    /// <summary>
    /// ①那条关窗腿只有一份：住在 <c>MountCore</c>，形参 <c>onEsc</c> 从 <c>Mount</c> 透传、从四颗工厂进来；
    /// 整档 <c>VirtualKey.Escape</c> 字面恰一颗＝那条隧道钩（再冒出一颗＝又有谁在子元素上单挂 Esc）。
    /// </summary>
    [Fact]
    public void TheEscLegLivesOnceOnTheWindowRootTunnel()
    {
        var code = CodeOf(Dialog);

        Assert.Contains("Mount(Window win, StackPanel content, double height, Window? owner, System.Action onClosed, System.Action? onEsc = null)", code);
        Assert.Contains("MountCore(win, grid, DialogWidth, height, owner, onClosed, onEsc)", code);
        Assert.Contains("FrameworkElement root, double width, double height, Window? owner, System.Action onClosed, System.Action? onEsc = null", code);

        var core = SourceGate.MethodBody(code, "private static void MountCore");
        Assert.Contains("if (onEsc != null) root.PreviewKeyDown += (_, e) => { if (e.Key == Windows.System.VirtualKey.Escape) { e.Handled = true; onEsc(); } };", core);

        // 整档 Escape 字面恰一颗：多了＝某颗子元素又自己挂了一份（焦点不在它身上就是哑键，点11 回潮）。
        Assert.Equal(1, Times(code, "Windows.System.VirtualKey.Escape"));
    }

    /// <summary>
    /// ②五颗工厂都把 Esc 交给那条腿（各自的 Mount／MountCore 调用带 onEsc 实参），且旧挂法清零：
    /// ⛔ 再有 grid.KeyDown／primary.KeyDown 上的 Esc——冒泡版会被先拿到焦点的子元素截在半路。
    /// 初始焦点纪律同批钉住：确认框仍先聚焦 cancel（危险动作的安全默认），内容弹窗无按钮时退回焦点到内容。
    /// </summary>
    [Fact]
    public void AllFiveFactoriesHandEscToTheRootLeg()
    {
        var code = CodeOf(Dialog);

        Assert.Contains("Mount(win, content, height, owner, () => Finish(null), () => Finish(null));", code);                                                     // PromptAsync
        Assert.Contains("Mount(win, content, height, owner, () => { if (dedupeKey != null) RemoveOpen(dedupeKey); Finish(false); }, () => Finish(false));", code); // ConfirmAsync
        Assert.Contains("Mount(win, content, height, owner, Finish, Finish);", code);                                                                            // MessageAsync
        Assert.Contains("}, () => Finish(HostedDialogResult.Cancelled));", code);                                                                                // ShowContentAsync
        Assert.Contains("Mount(win, content, height, owner, () => { if (dedupeKey != null) RemoveOpen(dedupeKey); Finish(HostedDialogResult.Cancelled); }, () => Finish(HostedDialogResult.Cancelled));", code); // ConfirmThreeWayAsync（P-322·片338）

        // 旧挂法清零（点11 的病灶形状）：Esc 不许再绑在任何单颗子元素的 KeyDown 上。
        Assert.Equal(0, Times(code, "grid.KeyDown"));
        Assert.Equal(0, Times(code, "primary.KeyDown"));

        // 初始焦点纪律：确认框先聚焦 cancel（Esc 走根级隧道后这颗默认仍是危险动作的安全位）；
        // 内容弹窗三颗按钮全空时退回聚焦内容本身——无焦点的窗收不到键盘事件，隧道钩也会哑。
        Assert.Contains("DispatcherHelper(() => cancel.Focus(FocusState.Programmatic));", code);
        Assert.Contains("DispatcherHelper(() => (primary ?? cancel ?? content as Control)?.Focus(FocusState.Programmatic));", code);
    }
}
