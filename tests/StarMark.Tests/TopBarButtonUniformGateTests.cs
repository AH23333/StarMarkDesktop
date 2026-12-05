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
/// 「文件类型/过滤条件按钮太小不显眼」一改＝<c>FileKindButton</c> 14 号＋12,6 与工具栏齐平（片341）。</para>
/// <para>真机实测「还是不明显」→ 二改（用户裁决）：那颗钮的字面宿主搬进 chip 内容
/// （<c>FileKindLabel</c> 12 号＋右缘 ▾ E70D＋MinWidth 108＝「语言：全部」那排筛选下拉同规格），
/// 且主窗 ctor 必须<b>初贴</b>（<c>ApplyFileKinds()</c>）——一改正身有二：
/// 闭态字面从没人初贴（启动＝空白钮）＋平钮形态混在下拉 chip 排里。</para>
    /// <para>可访问名与悬停说明双挂键由 <c>MainBarNameKeyGateTests</c> 钉着（八颗）；
    /// 这里钉<b>视觉形状</b>那一半：五钮同形、emoji 退役、整排居中。</para>
    /// <para>六改（片391・用户实锤「又比『语言：全部』大了」）：三改的 <c>MinHeight</c> 40 对的是
    /// UIA <b>元素框</b>——WinAppSDK 2.4 的 ComboBox 元素 40 高但 chrome 只画中间 32（上下各 4px
    /// 透明边），Button 涂满整个元素 ⇒ 可见盒 40 vs 32 实差 8px（像素扫描实锤：钮 y=20..60・
    /// chip 四颗 y=24..56；片382 那次「像素终判」也是元素框口径，4px 透明边漏检）。六改＝
    /// <c>MinHeight</c> 40→32：钮可见盒缩到 32，Center 在 40 高的排里正好叠进 chip 的可见带。</para>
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
    /// ③FileKindButton 照筛选 chip 的形（用户裁决二改）：一改只抬字号（14 号＋12,6）真机实测
    /// 「还是不明显」——正身有二：闭态字面从没人初贴（启动＝一颗空白钮，只有勾选才有字）、
    /// 平钮形态混在「语言：全部」那排下拉 chip 里。这里钉四件事：chip 头部规格（MinWidth 108
    /// ＝健康/生命周期同号）、字面宿主＝内层 <c>FileKindLabel</c>（12 号）、右缘 ▾（E70D）、
    /// 主窗 ctor 初贴（<c>ApplyFileKinds()</c> 在 <c>RefreshCompareButton()</c> 之后）。
    /// </summary>
    [Fact]
    public void TheFileKindButtonMatchesTheFilterComboChips()
    {
        var xaml = SourceGate.ReadRepoFile(MainXaml);
        var at = xaml.IndexOf("x:Name=\"FileKindButton\"", StringComparison.Ordinal);
        Assert.True(at >= 0, "FileKindButton 不见了（改名或搬走，判据要跟上）");
        var open = xaml.LastIndexOf("<Button", at, StringComparison.Ordinal);
        // 头部＝按钮开标签那一截：chip 最小宽 108 与健康/生命周期下拉同号（真机「还是不明显」二改）；
        // 身高 32＝chip 模板实画的<b>可见盒</b>高（六改：三改的 MinHeight 40 对的是 UIA 元素框——
        // WinAppSDK 2.4 的 ComboBox 元素 40 但 chrome 只画中间 32〔上下各 4px 透明边〕，钮涂满
        // 整个元素 ⇒ 可见盒 40 vs 32 差 8px〔用户实锤「又比语言全部大了」〕；钮缩到 32＋Center
        // 在 40 高的排里正好叠进 chip 的可见带——像素复量五颗可见盒全等 y=24..56 H=32）；
        // 居中 Center（四改 Top 锚被真机证伪：加了纹丝不动——整排居中轴 Y≈120〔Sources/
        // Compare/Check 实测全在轴上〕，chip 却被它默认样式的 VerticalAlignment=Top
        // 〔WinUI generic.xaml:34605〕锚到 96 比轴线高 4px，chip 才是歪的。五改＝
        // chip 四颗＋本钮一律显式 Center）。
        var head = xaml[open..(xaml.IndexOf(">", open, StringComparison.Ordinal) + 1)];
        Assert.Contains("MinWidth=\"108\"", head);
        Assert.Contains("MinHeight=\"32\"", head);
        Assert.Contains("VerticalAlignment=\"Center\"", head);
        Assert.Contains("Padding=\"12,6\"", head);
        Assert.Contains("HorizontalContentAlignment=\"Stretch\"", head);

        // 内容区＝开标签到 <Button.Flyout> 之间：字面宿主必须是内层 FileKindLabel（12 号）＋右缘 ▾。
        var content = xaml[open..xaml.IndexOf("<Button.Flyout>", at, StringComparison.Ordinal)];
        Assert.Contains("x:Name=\"FileKindLabel\"", content);
        Assert.Contains("FontSize=\"12\"", content);
        Assert.Contains("&#xE70D;", content);   // ChevronDown：与「语言：全部」那排下拉同一颗展开箭头
                                                                // ⚠ 不是 E70E——那是 ChevronUp（真机像素实锤＋本仓
                                                                // WidgetWindow.Chrome/Menu 既有用法为证），码位记反会朝上。

        // 初贴：闭态字面「类型筛选」得有人贴——只靠勾选事件触发＝启动空白钮（一改的真机实锤）。
        var mainCs = SourceGate.ReadRepoFile("src/StarMark.UI/MainWindow.xaml.cs");
        var refreshAt = mainCs.IndexOf("RefreshCompareButton();", StringComparison.Ordinal);
        var applyAt = mainCs.IndexOf("ApplyFileKinds();", StringComparison.Ordinal);
        Assert.True(applyAt > refreshAt && refreshAt >= 0,
            "主窗 ctor 必须在 RefreshCompareButton() 之后补 ApplyFileKinds() 初贴，否则启动＝一颗空白钮");

        // 五改对偶面：chip 四颗也得显式 Center——它们套的默认样式自带 VerticalAlignment=Top
        // （WinUI generic.xaml:34605），不覆盖就把 40 高的盒锚到全排轴线外 4px
        // （真机 UIA 实测：chip Y=96 vs 轴 Y≈120，Sources/Compare/Check 全在轴上）。
        foreach (var chip in new[] { "SortCombo", "LanguageCombo", "HealthCombo", "LifecycleCombo" })
        {
            var cat = xaml.IndexOf("x:Name=\"" + chip + "\"", StringComparison.Ordinal);
            Assert.True(cat >= 0, chip + " 不见了（改名或搬走，判据要跟上）");
            var copen = xaml.LastIndexOf("<ComboBox", cat, StringComparison.Ordinal);
            var chead = xaml[copen..(xaml.IndexOf(">", copen, StringComparison.Ordinal) + 1)];
            Assert.Contains("VerticalAlignment=\"Center\"", chead);
        }
    }
}
