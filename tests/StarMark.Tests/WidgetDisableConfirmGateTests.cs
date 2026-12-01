#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// P-322（片338·段二）的闸门：取消勾选一种组件＝删掉它全部实例连内容——这一下必须先过确认。
/// <para>
/// 实锤（片335 排查顺藤摸到的真风险）：托盘／顶栏菜单取消勾选直接走
/// <c>SetEnabledAsync(kind,false)</c> 把该类型实例整族从 widgets.json 抹掉，
/// 待办／随记／快捷入口全挂实例上随删随没，零确认零提示。用户拍板形状＝三选一
/// （删除／只隐藏不删除／取消）。</para>
/// <para>「只隐藏不删除」走 <c>HideKindAsync</c>：实例与内容全保留——这是把「误删」和
/// 「我就是想收起来」两种意图分开的那颗钮，⛔ 退化回两选一。设置页单实例「移除」同族同批
/// （走 ConfirmAsync 两选一；单实例没有「隐藏」按钮位，删就是删，问一句就够）。</para>
/// </summary>
public sealed class WidgetDisableConfirmGateTests
{
    private const string MenuCs = "src/StarMark.UI/MainWindow.Menu.cs";
    private const string TrayCs = "src/StarMark.UI/MainWindow.Tray.cs";
    private const string Dialog = "src/StarMark.UI/Helpers/CenteredDialog.cs";
    private const string WidgetsCs = "src/StarMark.UI/Views/SettingsPage.Widgets.cs";

    private static string CodeOf(string rel) => SourceGate.Code(SourceGate.ReadRepoFile(rel));

    /// <summary>
    /// ①取消勾选先过三选一：删除（主钮）／只隐藏不删除（次钮）／取消——意图分账各归各路：
    /// Committed＝真删（SetEnabledAsync false）；Secondary＝HideKindAsync（内容保留）；Cancelled＝不动。
    /// </summary>
    [Fact]
    public void UncheckingAKindAsksThreeWayBeforeItDeletesTheFamily()
    {
        var toggle = SourceGate.MethodBody(CodeOf(MenuCs), "private async Task ToggleWidgetsKindAsync");

        Assert.Contains("CenteredDialog.ConfirmThreeWayAsync(", toggle);
        Assert.Contains("widget.disableConfirmTitle", toggle);
        Assert.Contains("widget.disableConfirmBody", toggle);
        Assert.Contains("widget.disableHideInstead", toggle);

        // 意图分账：真删／只隐藏／不动，三条路各归各键各归各法——⛔ 把「隐藏」折进「取消」＝意图少一格。
        Assert.Contains("if (choice == CenteredDialog.HostedDialogResult.Committed) await mgr.SetEnabledAsync(kind, false);", toggle);
        Assert.Contains("else if (choice == CenteredDialog.HostedDialogResult.Secondary) await mgr.HideKindAsync(kind);", toggle);

        // 顺序＝先问后删：把 SetEnabledAsync(kind,false) 挪到 await 之前＝确认框还没答话整族就没了。
        Assert.True(toggle.IndexOf("ConfirmThreeWayAsync(", StringComparison.Ordinal)
                    < toggle.IndexOf("SetEnabledAsync(kind, false)", StringComparison.Ordinal),
            "取消勾选的确认必须发生在删除之前");
    }

    /// <summary>
    /// ②两路勾选（顶栏菜单＋托盘子菜单）走同一扇门：各自再抄一份确认＝两处假读数。
    /// 托盘那路的旧直通（SetEnabledAsync 取反）⛔ 回来；启用方向不经确认（启用不删东西）。
    /// </summary>
    [Fact]
    public void BothCheckboxesGoThroughTheSameDoor()
    {
        var menu = CodeOf(MenuCs);
        var tray = CodeOf(TrayCs);

        Assert.Contains("ToggleWidgetsKindAsync(captured, item)", menu);
        Assert.Contains("ToggleWidgetsKindAsync(k, null)", tray);
        // 托盘那路的旧直通删除⛔ 回来
        Assert.DoesNotContain("_widgetManager.SetEnabledAsync(k, !_widgetManager.IsEnabled(k))", tray);
        // BuildWidgetsMenu 里⛔ 再绕过确认门直呼 SetEnabledAsync
        var build = SourceGate.MethodBody(menu, "private MenuFlyout BuildWidgetsMenu()");
        Assert.DoesNotContain("SetEnabledAsync", build);
    }

    /// <summary>
    /// ③设置页单实例「移除」同族同批：先问后删，dedupeKey 按实例去重（连点防重）。
    /// BuildWidgetRows 里的旧直通（RemoveAsync 不经确认）⛔ 回来。
    /// </summary>
    [Fact]
    public void SettingsRemoveButtonAsksBeforeTheInstanceEvaporates()
    {
        var widgets = CodeOf(WidgetsCs);
        var confirm = SourceGate.MethodBody(widgets, "private async Task ConfirmRemoveInstanceAsync");

        Assert.Contains("CenteredDialog.ConfirmAsync(", confirm);
        Assert.Contains("settings.widgets.removeConfirmTitle", confirm);
        Assert.Contains("settings.widgets.removeConfirmBody", confirm);
        Assert.Contains("if (!confirm) return;", confirm);
        Assert.Contains("dedupeKey: $\"widget-remove:{id}\"", confirm);

        // 顺序＝先问后删
        Assert.True(confirm.IndexOf("ConfirmAsync(", StringComparison.Ordinal)
                    < confirm.IndexOf("mgr.RemoveAsync(id)", StringComparison.Ordinal),
            "单实例移除的确认必须发生在移除之前");

        var build = SourceGate.MethodBody(widgets, "private void BuildWidgetRows()");
        Assert.DoesNotContain("_ = mgr.RemoveAsync(id);", build);
    }

    /// <summary>
    /// ④第五颗工厂自己的纪律：次钮必点名（三选一中间那颗不许有「默认字」——那是一颗屏幕尺看不见的措辞）；
    /// 焦点先落取消（危险动作的安全默认）；Esc 那条腿仍只有窗根隧道一颗。
    /// </summary>
    [Fact]
    public void TheThreeWayFactoryKeepsTheDangerDefaults()
    {
        var code = CodeOf(Dialog);
        var factory = SourceGate.MethodBody(code, "public static Task<HostedDialogResult> ConfirmThreeWayAsync(");

        Assert.Contains("Task<HostedDialogResult> ConfirmThreeWayAsync(", code);
        // 次钮是「把两种意图分开」的那颗：必点名、⛔ 可选——缺了它三选一就塌回两选一。
        // （反钉只圈第五工厂体内：ShowContentAsync 的 secondaryText 合法可选＝「不显示那颗钮」的哨兵，另一颗语义。）
        Assert.Contains("LocMessage secondaryText,", factory);
        Assert.DoesNotContain("LocMessage? secondaryText = null,", factory);
        // 焦点纪律：先聚焦取消（与 ConfirmAsync 同一纪律）
        Assert.Contains("DispatcherHelper(() => cancel.Focus(FocusState.Programmatic));", code);
        // Esc 仍只许那条根级隧道一颗（点11 回潮探针）
        Assert.Equal(1, SourceGate.Count(code, "Windows.System.VirtualKey.Escape"));
    }
}
