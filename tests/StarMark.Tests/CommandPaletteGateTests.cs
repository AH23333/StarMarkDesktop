#nullable enable
using System;
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片299·P-310（㉕ 命令面板第一刀）的门：Ctrl+K 面板的命令清单<b>唯一出处</b>、
/// 执行器唯一 switch、词表三语与接线。范式照 <c>StarHealthUiGateTests</c>：
/// 三节——节 A＝命令注册表（身份逐颗点名・命令名全复用现有键⛔ 另立）；
/// 节 B＝执行器与主题循环（路由交回已有出口・CycleTheme 单一出处）；
/// 节 C＝XAML 形状（Ctrl+K 加速键・浮层无屏幕字面量）与面板自身三颗键。
/// <para>⚠ 行为测试（开面板/过滤/Enter 执行）是 UI 线程的活，门测钉不了运行时——
/// 这里钉的是「清单不会悄悄长出第二处声明、命令名不会分家、执行不会绕开已有路由」这三件
/// 静态可证的事。</para>
/// </summary>
public sealed class CommandPaletteGateTests
{
    private const string Registry = "src/StarMark.UI/CommandPaletteCommands.cs";
    private const string PalettePartial = "src/StarMark.UI/MainWindow.CommandPalette.cs";
    private const string MainXaml = "src/StarMark.UI/MainWindow.xaml";
    private const string ThemePartial = "src/StarMark.UI/MainWindow.Theme.cs";

    /// <summary>面板命令集逐颗点名：导航八页＋设置＋同步＋主题——计数型判据抓不住「换一颗」（台架规则）。</summary>
    private static readonly string[] CommandKeys =
    [
        "nav.tree", "nav.tags", "nav.activity", "nav.hidden", "nav.snapshot",
        "nav.clipboard", "nav.trending", "nav.rss",
        "tray.settings", "top.sync", "top.themeLabel",
    ];

    /// <summary>面板自身那三颗键（占位/空结果/提示行）。</summary>
    private static readonly string[] PaletteKeys =
    [
        "palette.placeholder", "palette.empty", "palette.hint",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    // ────────── 节 A：命令注册表 ──────────

    [Fact]
    public void TheRegistryIsTheSingleDeclarationOfTheCommandList()
    {
        var reg = CodeOf(Registry);
        // 唯一声明：src 全仓恰好一颗 static class CommandPaletteCommands
        Assert.Equal(1, ReadRepoUnder("src").Count(t => t.Text.Contains("static class CommandPaletteCommands")));
        // 注册表是纯数据：不含执行谓词（执行住在 MainWindow 分部）
        Assert.DoesNotContain("Action<", reg);
        Assert.DoesNotContain("RunPalette", reg);
    }

    [Fact]
    public void EveryCommandKeyIsNamedInTheRegistryAndLivesInTheTableInThreeLanguages()
    {
        var reg = CodeOf(Registry);
        foreach (var key in CommandKeys)
        {
            Assert.Contains("new(\"" + key + "\"", reg);
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
        // 注册表里一颗多余命令也不许有：数 new( 那一族＝11
        Assert.Equal(CommandKeys.Length, Count(reg, "new(\""));
    }

    [Fact]
    public void CommandNamesReuseExistingKeysInsteadOfGrowingSynonyms()
    {
        var reg = CodeOf(Registry);
        // 命令名⛔ 另立同义词：面板自己的 palette.* 那族是「面板的句子」，不是命令名——
        // 出现在注册表里就是「同一颗命令两个名字，改一个漏一个」
        Assert.DoesNotContain("\"palette.", reg);
        // 导航八颗的身份＝键名：键名即身份（本项目一贯「身份住键里」），不许另立 Id 列
        Assert.DoesNotContain("string Id", reg);
    }

    // ────────── 节 B：执行器与主题循环 ──────────

    [Fact]
    public void TheExecutorIsTheSingleSwitchAndRoutesBackToExistingExits()
    {
        var body = MethodBody(CodeOf(PalettePartial), "private void RunPaletteCommand(string key)");
        Assert.NotEqual(string.Empty, body);
        // 执行前先关面板（快进快出）：命令是「跳走」或「动作」，没有一条要面板留着
        Assert.Contains("ClosePalette();", body);
        // 四类路由全部交回已有出口，⛔ 在面板里另起第二份导航/同步/主题逻辑
        Assert.Contains("NavigateTo(", body);
        Assert.Contains("OpenSettingsPage();", body);
        Assert.Contains("_ = DoSyncAsync();", body);
        Assert.Contains("CycleTheme();", body);
        // 十一颗命令逐颗有 case：少一颗＝那颗命令点下去没反应（静默失败）
        foreach (var key in CommandKeys)
            Assert.Contains("case \"" + key + "\":", body);
        // 执行器里没有 default 兜底动作：认不出的键就该什么都不做（注册表唯一出处保证不会发生）
        Assert.DoesNotContain("default:", body);
    }

    [Fact]
    public void ThemeCyclingHasOneOwnerSharedByButtonAndPalette()
    {
        var theme = CodeOf(ThemePartial);
        // 循环体只此一份：顶栏按钮与命令面板两个入口共用
        Assert.Contains("private void CycleTheme()", theme);
        Assert.Contains("ThemeButton_Click(object sender, RoutedEventArgs e) => CycleTheme();", theme);
        // 主题三态那张表（Default→Light→Dark）只住在 CycleTheme 里：按钮处理器里再出现就是分家
        var clickBody = MethodBody(theme, "private void ThemeButton_Click");
        Assert.DoesNotContain("ThemePreference.Light => ThemePreference.Dark", clickBody);
        // 面板执行器走同一颗（节 B 上面那格已钉调用；这里钉的是全仓循环体唯一）
        Assert.Equal(1, Count(theme, "ThemePreference.Light => ThemePreference.Dark"));
    }

    // ────────── 节 C：XAML 形状与面板自身的键 ──────────

    [Fact]
    public void PaletteKeysAreInTheTableAndWiredThroughI18n()
    {
        foreach (var key in PaletteKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
        var xaml = ReadRepoFile(MainXaml);
        // 三颗键各归各的 asker：占位/空结果/提示行——都挂 i18n 出口，⛔ 在 XAML 里写字面量
        Assert.Contains("i18n:LocText.PlaceholderKey=\"palette.placeholder\"", xaml);
        Assert.Contains("i18n:LocText.Key=\"palette.empty\"", xaml);
        Assert.Contains("i18n:LocText.Key=\"palette.hint\"", xaml);
    }

    [Fact]
    public void TheAcceleratorAndOverlayAreShapedRight()
    {
        var xaml = ReadRepoFile(MainXaml);
        // Ctrl+K：窗口内加速键挂在 RootGrid 上（Window 不是 UIElement 挂不上）
        Assert.Contains("<Grid.KeyboardAccelerators>", xaml);
        Assert.Contains("Modifiers=\"Control\" Key=\"K\" Invoked=\"PaletteAccelerator_Invoked\"", xaml);
        // 浮层盖满六行、默认收起、点外面关闭
        Assert.Contains("x:Name=\"PaletteOverlay\" Grid.RowSpan=\"6\" Visibility=\"Collapsed\"", xaml);
        Assert.Contains("PaletteBackdrop", xaml);
        Assert.Contains("Click=\"PaletteBackdrop_Click\"", xaml);
        // 列表绑行集（数据驱动・过滤不重排）、行模板两颗绑定走 x:Bind
        Assert.Contains("ItemsSource=\"{x:Bind _paletteRows, Mode=OneWay}\"", xaml);
        Assert.Contains("{x:Bind Cmd.Glyph}", xaml);
        Assert.Contains("{x:Bind Title}", xaml);
        // 面板那块没有任何屏幕字面量：↑↓ 提示/空结果都从键来（字面量在词表里）
        var overlay = Between(xaml, "x:Name=\"PaletteOverlay\"", "</Window>");
        Assert.DoesNotContain("选择", overlay);
        Assert.DoesNotContain("Select ·", overlay);
        Assert.DoesNotContain("没有匹配", overlay);
    }

    [Fact]
    public void TheRootGridAcceleratorSuppressesTheAutoTooltipTheFrameworkPopsOnHover()
    {
        var xaml = ReadRepoFile(MainXaml);
        // 框架默认：挂了加速键的控件悬停时自动亮出键组 tooltip（微软文档「Usability affordances」节）。
        // 加速键挂在整面 RootGrid 上＝主窗里随处悬停都会蹦出一颗多余的「Ctrl+K」（片334·段二 C
        // 报障的正身——运行时框架生成，词表/源码里 grep 不到）。Hidden＝框架自己的开关：只藏这颗
        // 自动 tooltip，加速键照常工作。
        var rootTag = Between(xaml, "<Window", "<Grid.KeyboardAccelerators>");
        Assert.Contains("x:Name=\"RootGrid\"", rootTag);
        Assert.Contains("KeyboardAcceleratorPlacementMode=\"Hidden\"", rootTag);
    }
}
