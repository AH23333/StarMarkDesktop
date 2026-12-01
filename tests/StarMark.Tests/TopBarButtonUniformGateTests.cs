#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片341（段二·样式批第一刀・用户裁决）的闸门：主窗顶栏五钮统一<b>图标钮</b>。
/// <para>实锤（用户实测原话）：「主窗口顶部的『同步』『+』『？』『齿轮』『主题』等按钮
/// 样式不一致，大小不一致，位置不居中，设置按钮甚至是emoji」——五钮三种形态混搭
/// （同步＝文字钮・主题/组件＝FontIcon・？/⚙＝裸字符），⚙ 在不同系统/字体渲染大小不一，
/// <c>TopBarButtons</c> 又缺垂直居中。</para>
/// <para>用户拍板形状＝全部统一为图标钮（FontIcon 14 号＋SecondaryButton＋tooltip 补语义）；
/// 「文件类型/过滤条件按钮太小不显眼」＝<c>FileKindButton</c> 完全同规格（14 号＋12,6 边距）。</para>
/// <para>可访问名与悬停说明双挂键由 <c>MainBarNameKeyGateTests</c> 钉着（八颗）；
/// 这里钉<b>视觉形状</b>那一半：五钮同形、emoji 退役、整排居中。</para>
/// </summary>
public sealed class TopBarButtonUniformGateTests
{
    private const string MainXaml = "src/StarMark.UI/MainWindow.xaml";

    /// <summary>五钮逐颗点名（台架规则：计数型判据抓不住「换一颗」）。</summary>
    private static readonly string[] FiveButtons =
    {
        "SyncButton", "ThemeButton", "WidgetsButton", "GuideButton", "SettingsButton",
    };

    /// <summary>
    /// ①五钮统一图标形：每颗都是 SecondaryButton＋FontIcon 14 号——任何一颗退回文字钮或
    /// 裸字符（Content="？"／Content="⚙"），「大小不一致・设置按钮是 emoji」当场回潮。
    /// </summary>
    [Fact]
    public void TheFiveTopBarButtonsAreUniformIconButtons()
    {
        var xaml = SourceGate.ReadRepoFile(MainXaml);

        foreach (var name in FiveButtons)
        {
            var at = xaml.IndexOf("x:Name=\"" + name + "\"", StringComparison.Ordinal);
            Assert.True(at >= 0, name + " 这颗顶栏按钮不见了（改名或搬走，判据要跟上）");
            // 块从按钮开标签前一行取起：Style 挂在 <Button 那一行、x:Name 在续行——从 x:Name 起切会漏掉 Style。
            var open = xaml.LastIndexOf("<Button", at, StringComparison.Ordinal);
            var close = xaml.IndexOf("</Button>", at, StringComparison.Ordinal);
            Assert.True(open >= 0 && close > at, name + " 的块没能切出来");
            var block = xaml[open..(close + "</Button>".Length)];

            Assert.Contains("Style=\"{StaticResource SecondaryButton}\"", block);
            Assert.Contains("<FontIcon", block);
            Assert.Contains("FontSize=\"14\"", block);
            Assert.Contains("i18n:LocText.ToolTipKey=\"", block);
        }

        // emoji 退役：？/⚙ 两颗裸字符从前是「大小不一致」的正身（不同字体渲染尺寸不一）。
        Assert.DoesNotContain("Content=\"？\"", xaml);
        Assert.DoesNotContain("Content=\"⚙\"", xaml);
    }

    /// <summary>
    /// ②整排垂直居中：缺这一行时五颗按钮在顶栏 Grid 里被拉伸对不齐——用户原话「位置不居中」的正身。
    /// </summary>
    [Fact]
    public void TheTopBarButtonsRowIsVerticallyCentered()
    {
        var xaml = SourceGate.ReadRepoFile(MainXaml);
        var open = xaml.IndexOf("x:Name=\"TopBarButtons\"", StringComparison.Ordinal);
        Assert.True(open >= 0, "TopBarButtons 那一排不见了");
        var tag = xaml[xaml.LastIndexOf("<StackPanel", open, StringComparison.Ordinal)
                        ..(xaml.IndexOf(">", open, StringComparison.Ordinal) + 1)];

        Assert.Contains("VerticalAlignment=\"Center\"", tag);
    }

    /// <summary>
    /// ③FileKindButton 完全同规格（用户裁决）：从前 12 号字＋8,4 边距混在 14 号工具栏里
    /// （「文件类型/过滤条件按钮太小不显眼」）——14 号＋12,6 边距与整排齐平。
    /// </summary>
    [Fact]
    public void TheFileKindButtonMatchesTheToolbarScale()
    {
        var xaml = SourceGate.ReadRepoFile(MainXaml);
        var at = xaml.IndexOf("x:Name=\"FileKindButton\"", StringComparison.Ordinal);
        Assert.True(at >= 0, "FileKindButton 不见了（改名或搬走，判据要跟上）");
        var open = xaml.LastIndexOf("<Button", at, StringComparison.Ordinal);
        var head = xaml[open..(xaml.IndexOf(">", open, StringComparison.Ordinal) + 1)];

        Assert.Contains("FontSize=\"14\"", head);
        Assert.Contains("Padding=\"12,6\"", head);
    }
}
