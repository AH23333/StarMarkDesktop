#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片340（段二·用户裁决）的闸门：组件窗标题栏 ✕ 改<b>临时隐藏</b>——
/// 顺手点一下 ✕ 不再就是「这一整颗组件连内容从 widgets.json 蒸发」。
/// <para>实锤：✕ 走 <c>RemoveAsync</c> 与右键「移除本组件」同一条真删路，零确认零提示；
/// 待办／随记挂实例上随删随没。用户拍板形状＝✕ 改隐藏（原眼睛按钮撤掉，✕ 兼任），
/// 真删入口只剩右键「移除本组件」与设置页（那边各有确认框钉着）。</para>
/// <para>隐藏走 <c>HideTemporaryAsync</c>：实例保留、几何落盘、宽限期后可回收——
/// 与「全部隐藏」同一套机制，⛔ 给 ✕ 另起一条隐藏出口。</para>
/// </summary>
public sealed class WidgetCloseToHideGateTests
{
    private const string ChromeCs = "src/StarMark.UI/Views/WidgetWindow.Chrome.cs";
    private const string MenuCs = "src/StarMark.UI/Views/WidgetWindow.Menu.cs";
    private const string WindowXaml = "src/StarMark.UI/Views/WidgetWindow.xaml";
    private const string StringsCs = "src/StarMark.Abstractions/I18n/UiStrings.cs";

    private static string CodeOf(string rel) => SourceGate.Code(SourceGate.ReadRepoFile(rel));

    /// <summary>
    /// ①✕ 改隐藏：CloseButton_Click 走 HideTemporaryAsync，⛔ RemoveAsync 从这颗按钮回去——
    /// 回去了就等于把「误删」这颗风险原样搬回标题栏最顺手的那颗钮上。
    /// </summary>
    [Fact]
    public void TheCloseButtonHidesInsteadOfRemoving()
    {
        var close = SourceGate.MethodBody(CodeOf(ChromeCs), "private void CloseButton_Click");

        Assert.Contains("HideTemporaryAsync(_instanceId)", close);
        Assert.DoesNotContain("RemoveAsync", close);
    }

    /// <summary>
    /// ②系统关闭路（AppWindow.Closing）同改：非代码主动关闭按隐藏处理、e.Cancel 挡真关；
    /// _shuttingDown 直通必须仍在 Cancel 之前——退出链（ShutdownAll）不被这一扇门截住。
    /// </summary>
    [Fact]
    public void TheSystemClosePathHidesTooAndTheExitChainStaysOpen()
    {
        var closing = SourceGate.MethodBody(CodeOf(ChromeCs), "private void OnAppWindowClosing");

        Assert.True(closing.IndexOf("if (_shuttingDown) return;", StringComparison.Ordinal)
                    < closing.IndexOf("e.Cancel = true;", StringComparison.Ordinal),
            "退出直通必须排在取消之前，否则应用退出被这扇门截住");
        Assert.Contains("e.Cancel = true;", closing);
        Assert.Contains("HideTemporaryAsync(_instanceId)", closing);
        Assert.DoesNotContain("RemoveAsync", closing);
    }

    /// <summary>
    /// ③眼睛按钮撤干净：✕ 兼任隐藏后它就是第二颗同功能按钮（用户裁决撤掉）。
    /// 按钮位或事件处理器残一颗，标题栏就还摆着「隐藏×2、真删×0」的假读数。
    /// </summary>
    [Fact]
    public void TheOldEyeButtonIsGoneNotJustWiredOff()
    {
        var chrome = CodeOf(ChromeCs);
        var xaml = SourceGate.ReadRepoFile(WindowXaml);

        Assert.DoesNotContain("HideButton", chrome);
        Assert.DoesNotContain("HideButton_Click", chrome);
        Assert.DoesNotContain("HideButton", xaml);
    }

    /// <summary>
    /// ④真删入口维持：右键「移除本组件」仍走 RemoveAsync（同族的设置页单实例移除
    /// 由 <c>WidgetDisableConfirmGateTests</c> 钉着先问后删）——✕ 改隐藏⛔ 顺手把真删也藏没了。
    /// </summary>
    [Fact]
    public void TheRightClickMenuStaysTheRealRemoval()
    {
        var populate = SourceGate.MethodBody(CodeOf(MenuCs), "private void PopulateMenu");

        Assert.Contains("widget.menu.removeOne", populate);
        Assert.Contains("_manager.RemoveAsync(_instanceId)", populate);
    }

    /// <summary>
    /// ⑤✕ 的提示条换 hideTip、旧 removeTip 键摘除：眼睛按钮撤掉后 hideTip 只剩 ✕ 一颗读者，
    /// 文案改说「右键菜单可移除」；removeTip 留在表里就是一颗永远念不出来的孤儿键。
    /// </summary>
    [Fact]
    public void TheCloseTooltipUsesHideTipAndTheOldRemoveKeyIsRetired()
    {
        var xaml = SourceGate.ReadRepoFile(WindowXaml);
        var closeNode = SourceGate.Between(xaml, "x:Name=\"CloseButton\"", "</Button>");

        Assert.Contains("widget.win.hideTip", closeNode);
        Assert.DoesNotContain("widget.win.removeTip", xaml);
        Assert.DoesNotContain("widget.win.removeTip", SourceGate.ReadRepoFile(StringsCs));

        // 运行时口径同表：hideTip 读得到、removeTip 读不到（摘键成功不是只在文本上成立）。
        Assert.True(StarMark.Abstractions.I18n.UiStrings.TryGet("widget.win.hideTip", out _),
            "表里没有这颗键：widget.win.hideTip");
        Assert.False(StarMark.Abstractions.I18n.UiStrings.TryGet("widget.win.removeTip", out _),
            "widget.win.removeTip 还在表里——它已无读者，留着就是孤儿键");
    }
}
