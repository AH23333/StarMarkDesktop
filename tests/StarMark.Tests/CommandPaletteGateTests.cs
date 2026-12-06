#nullable enable
using System;
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using StarMark.Core.Hotkeys;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片299·P-310（㉕ 命令面板第一刀）的门：Ctrl+K 面板的命令清单<b>唯一出处</b>、
/// 执行器唯一 switch、词表三语与接线。范式照 <c>StarHealthUiGateTests</c>：
/// 三节——节 A＝命令注册表（身份逐颗点名・命令名全复用现有键⛔ 另立）；
/// 节 B＝执行器与主题循环（路由交回已有出口・CycleTheme 单一出处）；
/// 节 C＝窗内唤起键与浮层形状（片339 起 Ctrl+K 可在设置页改绑・浮层无屏幕字面量）与面板自身三颗键；
/// 节 D＝片339：palette.toggle 进可改绑的热键表（目录/默认/词表＋窗内键滤出全局注册）；
/// 节 E＝片341·段二 E：面板背景不透明（Solid 基底刷・反半透明透字）＋键盘选中滚动跟随（ScrollIntoView 三处）；
/// 节 F＝片354·P-310 可配置化：每条面板命令一颗可改绑的窗内直达键（palette.run:＋命令键・动作族派生自注册表・
/// 执行交回唯一 switch・名字＝命令名零新词面键）。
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

    /// <summary>面板命令集逐颗点名：导航九页＋设置＋同步＋主题＋gist 收藏——计数型判据抓不住「换一颗」（台架规则）。
    /// 片346·P-318 第二刀起入列：gist.palette（顶层 gist 收藏——入口住命令面板，面在 GistBookmarkActions）；
    /// 片351·P-312 第三刀起入列：nav.research（研究队列页——与侧栏同一颗键与图标）；
    /// 片366·P-310 第三刀起入列：tray.boards/tray.boardsNew（画板续上/新开——托盘两入口的同一对面孔）＋
    /// widget.menuToggleAll（组件面板开关——键面自明，menuShowAll 那两颗在面板孤行上丢了语境）；
    /// 片378·P-332 谱⑲起入列：digest.weekly（每周 digest——本地生成周报导出 markdown，面在 WeeklyDigestActions）。</summary>
    private static readonly string[] CommandKeys =
    [
        "nav.tree", "nav.tags", "nav.activity", "nav.research", "nav.hidden", "nav.snapshot",
        "nav.clipboard", "nav.trending", "nav.rss",
        "tray.settings", "top.sync", "top.themeLabel",
        "gist.palette",
        "tray.boards", "tray.boardsNew", "widget.menuToggleAll",
        "digest.weekly",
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
        // 注册表里一颗多余命令也不许有：数 new( 那一族＝12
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
        var body = MethodBody(CodeOf(PalettePartial), "public void RunPaletteCommand(string key)");
        Assert.NotEqual(string.Empty, body);
        // 执行前先关面板（快进快出）：命令是「跳走」或「动作」，没有一条要面板留着
        Assert.Contains("ClosePalette();", body);
        // 四类路由全部交回已有出口，⛔ 在面板里另起第二份导航/同步/主题逻辑
        Assert.Contains("NavigateTo(", body);
        Assert.Contains("OpenSettingsPage();", body);
        Assert.Contains("_ = DoSyncAsync();", body);
        Assert.Contains("CycleTheme();", body);
        // 十七颗命令逐颗有 case：少一颗＝那颗命令点下去没反应（静默失败）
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
        // 片339：加速键不再写死在 XAML——palette.toggle 进了可改绑的热键表，
        // 挂/摘全在代码里按「此刻的合并表」动态做（XAML 那份静态声明已撤）；
        // 片354：单颗泛化成一族（palette.toggle＋palette.run:* 全部窗内键），同一副挂/摘。
        var palette = MethodBody(CodeOf(PalettePartial), "public void RefreshPaletteAccelerator()");
        Assert.NotEqual(string.Empty, palette);
        Assert.Contains("_settings.GetInWindowGestures()", palette);               // 窗内键手势只问 SettingsStore 那条命名出口
        Assert.Contains("InvokeAsync(captured);", palette);                       // 与全局热键同一条分派路（hub）——直达键与唤起键同走法
        Assert.Contains("SuspendPaletteAccelerator();", palette);                 // 重挂先摘旧：两颗并存＝同一手势翻两次面板/跑两次命令
        var xaml = ReadRepoFile(MainXaml);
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
        // 片339 起加速键由代码动态挂到整面 RootGrid 上＝主窗里随处悬停都会蹦出一颗多余的键组
        // （片334·段二 C 报障的正身——运行时框架生成，词表/源码里 grep 不到）。
        // Hidden＝框架自己的开关：只藏这颗自动 tooltip，动态挂的加速键照常工作。
        var rootTag = Between(xaml, "<Window", "<Grid.RowDefinitions");
        Assert.Contains("x:Name=\"RootGrid\"", rootTag);
        Assert.Contains("KeyboardAcceleratorPlacementMode=\"Hidden\"", rootTag);
    }

    // ────────── 节 D（片339）：窗内键进可改绑的热键表 ──────────

    [Fact]
    public void ThePaletteToggleIsARebindableActionWithDefaultAndWords()
    {
        // 目录三处＋出厂默认（Ctrl+K）＋词表三语：改键入口在设置页，与全局键同一张表
        var actions = CodeOf("src/StarMark.Core/Hotkeys/HotkeyActions.cs");
        Assert.Contains("public const string PaletteToggle = \"palette.toggle\";", actions);
        Assert.Contains("ClipboardSelector, PaletteToggle,", actions);   // All()：设置页逐行渲染的那份
        Assert.Contains("case PaletteToggle: return LocMessage.Of(\"hotkey.act.palette.toggle\");", actions);
        var bindings = CodeOf("src/StarMark.Core/Hotkeys/HotkeyBindings.cs");
        Assert.Contains("[HotkeyActions.PaletteToggle] = new HotkeyGesture(", bindings);
        Assert.True(UiStrings.TryGet("hotkey.act.palette.toggle", out var entry), "表里没有 hotkey.act.palette.toggle");
        Assert.False(string.IsNullOrWhiteSpace(entry.Zh), "hotkey.act.palette.toggle 的中文列是空的");
        Assert.False(string.IsNullOrWhiteSpace(entry.En), "hotkey.act.palette.toggle 的英文列是空的");
        Assert.False(string.IsNullOrWhiteSpace(entry.Ja), "hotkey.act.palette.toggle 的日文列是空的");
    }

    [Fact]
    public void TheInWindowKeyIsFilteredFromGlobalRegistrationAndHookedAtTheSites()
    {
        // 窗内键⛔ 不进系统注册表：判据在 Core，投影层按它滤；处理器与三处挂/摘钩都在场
        // 片354：一族（palette.toggle＋palette.run:*），仍一条判据——投影层不用知道族里添了谁
        var actions = CodeOf("src/StarMark.Core/Hotkeys/HotkeyActions.cs");
        Assert.Contains("public static bool IsInWindowOnly(string action)", actions);
        Assert.Contains("=> action == PaletteToggle || IsPaletteRunAction(action);", actions);
        var reg = MethodBody(CodeOf("src/StarMark.UI/Helpers/SettingsStore.Hotkeys.cs"),
            "public IReadOnlyDictionary<string, HotkeyGesture> GetRegisterableHotkeyBindings()");
        Assert.Contains("!HotkeyActions.IsInWindowOnly(kv.Key)", reg);   // 快路与慢路共用滤后那份
        var app = ReadRepoFile("src/StarMark.UI/App.xaml.cs");
        Assert.Contains("RegisterHandler(HotkeyActions.PaletteToggle", app);          // 窗内入口与全局热键同一条分派路
        Assert.Contains("MainWindow?.RefreshPaletteAccelerator();", app);             // 启动挂上（处理器登记完之后）
        var page = ReadRepoFile("src/StarMark.UI/Views/SettingsPage.Hotkeys.cs");
        Assert.Equal(1, Count(page, "SuspendPaletteAccelerator();"));   // 开始录制：先摘
        Assert.Equal(2, Count(page, "RefreshPaletteAccelerator();"));   // 录完恢复＋保存重挂：两拍各一次
    }

    // ────────── 节 E（片341·段二 E）：面板背景不透明＋键盘选中滚动跟随 ──────────

    [Fact]
    public void ThePanelBackdropIsOpaqueAndKeyboardSelectionFollowsTheViewport()
    {
        // ①面板背景：SolidBackgroundFillColorBaseBrush（不透明基底刷）。LayerFillColorDefaultBrush 是
        // 半透明层刷（TopBar 那颗用在窗口底上没问题），浮层直接盖在主窗内容上方时底下文字透出来——
        // 用户实测原话「命令面板背景纯色易被底部文字干扰」。反钉只在 PalettePanel 块内：
        // TopBar 那颗 Layer 刷是合法住户（窗口底・无下层），全档反钉会误伤。
        var xaml = ReadRepoFile(MainXaml);
        var panel = Between(xaml, "x:Name=\"PalettePanel\"", "</Border>");
        Assert.Contains("Background=\"{ThemeResource SolidBackgroundFillColorBaseBrush}\"", panel);
        Assert.DoesNotContain("LayerFillColorDefaultBrush", panel);
        // ②键盘选中滚动跟随：↑↓ 只改 SelectedIndex 不滚动＝选中行在视口外走（用户实测原话
        // 「方向键选到被遮挡项不自动滚动跟随」）。两臂各一颗 ScrollIntoView＋过滤收窄回顶一颗＝3。
        var keydown = MethodBody(CodeOf(PalettePartial), "private void PaletteInput_KeyDown");
        Assert.Equal(2, Count(keydown, "PaletteList.ScrollIntoView("));
        var filter = MethodBody(CodeOf(PalettePartial), "private void FilterPalette");
        Assert.Equal(1, Count(filter, "PaletteList.ScrollIntoView("));
    }

    // ────────── 节 F（片354·P-310）：命令直达键可配置化 ──────────

    /// <summary>
    /// palette.run 动作族从命令注册表派生（身份＝前缀＋命令键），目录三处（All/CategoryOf/DisplayName）齐登记：
    /// 命令键即词表键——热键栏那一行的名字由此零另立；分类归 Palette 组（片407 从 Main 分家：
    /// 唤起与命令直达在热键栏自成「命令面板直达」一节，不再寄居「主界面」）。
    /// </summary>
    [Fact]
    public void PaletteRunActionsAreDerivedFromTheCommandRegistry()
    {
        foreach (var key in CommandKeys)
        {
            var action = HotkeyActions.PaletteRun(key);
            Assert.Equal("palette.run:" + key, action);
            Assert.True(HotkeyActions.IsPaletteRunAction(action), action + " 没被认成 palette.run 族");
            Assert.Equal(key, HotkeyActions.PaletteCommandOf(action));
            // 目录三处：分类归 Palette（片407 分家——唤起与直达同一节）；名字＝命令名本身（三语现成——零新词面键的兑现）
            Assert.Equal(HotkeyActions.Category.Palette, HotkeyActions.CategoryOf(action));
            Assert.Equal(Locale.T(key), HotkeyActions.DisplayName(action));
        }
        // All() 只在递了命令清单时长出这一族（Core ⛔ 引 UI：清单由调用方递进来）
        var bare = HotkeyActions.All();
        Assert.DoesNotContain(HotkeyActions.PaletteRun("nav.tree"), bare);
        var withPalette = HotkeyActions.All(paletteCommands: CommandKeys);
        foreach (var key in CommandKeys)
            Assert.Contains(HotkeyActions.PaletteRun(key), withPalette);
        Assert.Equal(withPalette.Count, withPalette.Distinct(StringComparer.Ordinal).Count());
        // 前缀尾随空命令键的畸形 id 解析成空串（理论不可达：动作族从注册表键生成，键皆非空）
        Assert.Equal("", HotkeyActions.PaletteCommandOf("palette.run:"));
        Assert.False(HotkeyActions.IsPaletteRunAction("palette.run"));
        Assert.False(HotkeyActions.IsPaletteRunAction("nav.tree"));
    }

    /// <summary>
    /// 窗内手势的唯一命名出口是 GetInWindowGestures（一族全量・空手势剔除）；单颗旧面 GetPaletteGesture 已撤——
    /// 留着它＝窗内键第二处出处，泛化后的重建读不到命令直达键。
    /// </summary>
    [Fact]
    public void TheInWindowGesturesComeFromTheSingleNamedExit()
    {
        var store = CodeOf("src/StarMark.UI/Helpers/SettingsStore.Hotkeys.cs");
        Assert.Contains("public IReadOnlyDictionary<string, HotkeyGesture> GetInWindowGestures()", store);
        Assert.Contains("HotkeyActions.IsInWindowOnly(action) && !gesture.IsEmpty", store);   // 只收窗内键、空手势剔除
        Assert.DoesNotContain("GetPaletteGesture", store);   // 单颗旧面撤干净：两处出处＝重建读漏一族
    }

    /// <summary>
    /// 每条命令的直达执行都交回唯一 switch：App 按注册表逐颗登记 handler（窗内入口与全局热键同一条分派路），
    /// MainWindow 那头 RunPaletteCommand 是 public（加速键经 handler 进得来）且执行前过可见性闸——
    /// 入口藏起来的命令（热榜/RSS 未开启）直达键按下也不执行（P-54：入口与内容同进退）。
    /// </summary>
    [Fact]
    public void EveryPaletteCommandHasAHotkeyHandlerAndAnExecutableRoute()
    {
        var app = ReadRepoFile("src/StarMark.UI/App.xaml.cs");
        Assert.Contains("foreach (var cmd in CommandPaletteCommands.All)", app);
        Assert.Contains("RegisterHandler(HotkeyActions.PaletteRun(commandKey),", app);
        Assert.Contains("MainWindow?.RunPaletteCommand(commandKey);", app);
        var palette = CodeOf(PalettePartial);
        // 执行器 public（节 B 钉着唯一 switch）；可见性闸按键判——面板路径与直达路径共用同一颗
        Assert.Contains("public void RunPaletteCommand(string key)", palette);
        Assert.Contains("private bool IsPaletteCommandKeyVisible(string key)", palette);
        var run = MethodBody(palette, "public void RunPaletteCommand(string key)");
        Assert.Contains("if (!IsPaletteCommandKeyVisible(key)) return;", run);
        var filter = MethodBody(palette, "private void FilterPalette");
        Assert.Contains("if (!IsPaletteCommandKeyVisible(cmd.Key)) continue;", filter);
        // 加速键族按 List 挂/摘：单颗字段那形状挂不下一族
        Assert.Contains("List<KeyboardAccelerator> _paletteAccelerators = new();", palette);
        var suspend = MethodBody(palette, "public void SuspendPaletteAccelerator()");
        Assert.Contains("_paletteAccelerators.Clear();", suspend);
    }

    /// <summary>
    /// 热键栏的 palette.run 行来自注册表投影：设置页递 CommandPaletteCommands.Keys——命令清单唯一出处的键面
    /// （<c>All.Select(cmd =&gt; Key)</c> 的源码形状自证「Keys 就是注册表那批键按原序的投影」；
    /// ⛔ 测试工程引用 StarMark.UI，运行时逐位对照做不了，也不必做——注册表逐颗点名在节 A 钉着）。
    /// 清单加一条命令，热键栏自动多一行可绑动作，热键行不会长出注册表外的命令。
    /// </summary>
    [Fact]
    public void TheSettingsPageRendersPaletteRunRowsFromTheRegistryKeys()
    {
        var page = ReadRepoFile("src/StarMark.UI/Views/SettingsPage.Hotkeys.cs");
        Assert.Contains("HotkeyActions.All(_layouts, CommandPaletteCommands.Keys)", page);
        var reg = CodeOf(Registry);
        Assert.Contains("public static IReadOnlyList<string> Keys { get; } = All.Select(cmd => cmd.Key).ToList();", reg);
    }

    // ────────── 节 G（片366·P-310 第三刀）：命令集扩充——画板双入口与组件面板开关 ──────────

    /// <summary>
    /// 画板两颗命令的可见性跟着设置开关走（托盘「假入口」裁决同款：开关关掉时托盘整条消失，
    /// 面板里留着就是「点得出却没板可开」）；执行交回托盘那两颗入口共用的同一条起窗路
    /// （续上/新开两臂实参分明，⛔ 面板里另起第二份 BoardsWindows.OpenSceneAsync）；
    /// 组件面板那颗交回顶栏组件菜单的同一动作 ToggleAllAsync——键面「显示/隐藏全部组件」自明。
    /// </summary>
    [Fact]
    public void BoardsAndWidgetToggleCommandsFollowTheExistingExitsAndTheSwitchGate()
    {
        var palette = CodeOf(PalettePartial);
        // 可见性闸：画板开关关掉时两颗命令一起藏——面板路径（FilterPalette）与直达键路径（RunPaletteCommand）都问这一颗
        var visible = MethodBody(palette, "private bool IsPaletteCommandKeyVisible(string key)");
        Assert.Contains("\"tray.boards\" or \"tray.boardsNew\" => _settings.LoadBoardsEnabled()", visible);
        // 执行交回唯一主人：托盘续上/新开两入口共用的那条 OpenBoardsWindowAsync（片146 起就是唯一主人）
        var run = MethodBody(palette, "public void RunPaletteCommand(string key)");
        Assert.Contains("case \"tray.boards\": _ = OpenBoardsWindowAsync(resumeLast: true);", run);
        Assert.Contains("case \"tray.boardsNew\": _ = OpenBoardsWindowAsync(resumeLast: false);", run);
        // 组件面板开关：与顶栏组件菜单那颗（MainWindow.Menu.cs）同一动作同一键——面板行名不依赖菜单语境
        Assert.Contains("case \"widget.menuToggleAll\": _ = _widgetManager.ToggleAllAsync();", run);
    }
}
