#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片397·P-336 ㉗「画板联动」的词门。照 <c>ExcerptUiGateTests</c> 的骨架：屏幕字只许
/// 住在<b>文案表</b>里。语料 [ItemCardViewModel, ItemCard.xaml, ItemCard.xaml.cs,
/// ItemBoardActions, BoardsWindows]＋<c>UiStrings</c> 表＋仓储面（IItemRepository/
/// ItemRepository.Boards）＋迁移链（MigrationRunner/Schema.sql）。
/// <para>节 A＝七颗键三语在表（入口一颗＋面六颗）；节 B＝卡片接线（菜单项・判据「全真
/// 入库行」钉死・handler 直呼 Helper・Helper 里判据复读）；节 C＝Helper 念法（「新起一块」
/// 先拿真开窗的 id 再落库・「打开」走名册那颗唯一主人・缺档只给解除不给打开）；节 D＝
/// 仓储三腿住接口与 partial、SQL ⛔ 漏进 UI；节 E＝迁移链（v23 注册・版本号・Schema.sql 出生
/// DDL＋索引）；节 F＝对话框宿主（外部居中窗・dedupeKey・一次性界面）。</para>
/// <para>⚠ 挂联/序/双键解除幂等/UNIQUE 幂等锚的<b>身份级</b>断言由 <c>ItemBoardTests</c>
/// 在真库路径上钉（片397・7 例）；本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class ItemBoardUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string CardCs = "src/StarMark.UI/Controls/ItemCard.xaml.cs";
    private const string ActionsSource = "src/StarMark.UI/Helpers/ItemBoardActions.cs";
    private const string BoardsWindowsSource = "src/StarMark.UI/Boards/BoardsWindows.cs";
    private const string InterfaceSource = "src/StarMark.Abstractions/IItemRepository.cs";
    private const string RepoSource = "src/StarMark.Data/ItemRepository.Boards.cs";
    private const string MigrationSource = "src/StarMark.Data/MigrationRunner.cs";
    private const string SchemaSource = "src/StarMark.Data/Schema.sql";

    /// <summary>节 A：入口一颗（走 LocText，换语言由 LocText 名单重贴）。</summary>
    private static readonly string[] MenuKeys =
    [
        "card.menu.boards",
    ];

    /// <summary>节 A：挂联面六颗（标题/空清单/新起/回执/打开/缺档——逐颗点名，计数型判据
    /// 抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FaceKeys =
    [
        "board.list.title", "board.list.empty", "board.list.new",
        "board.list.added", "board.row.open", "board.row.missing",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string Quoted(string text) => "\"" + text + "\"";

    private static void AssertThreeLanguages(params string[] keys)
    {
        foreach (var key in keys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    // ────────── 节 A：七颗键三语在表 ──────────

    [Fact]
    public void Keys_AllSevenInTheTableInThreeLanguages()
        => AssertThreeLanguages(MenuKeys.Concat(FaceKeys).ToArray());

    [Fact]
    public void Keys_FamilyUsesBoardNamespace_MenuKeyStaysOnTheCard()
    {
        // 挂联是条目的资料纵深：board.* 键名不挂 card.*（将来详情页/命令面板复用同一面
        // 不必搬键名——excerpt.*/vnote.* 同款裁决）。
        var actions = CodeOf(ActionsSource);
        foreach (var key in FaceKeys)
            Assert.Contains(Quoted(key), actions);
        // 面上那些键 ⛔ 散进 XAML（全在 Helper 现取念）；入口那颗走 LocText
        var xaml = ReadRepoFile(CardXaml);
        Assert.Contains("LocText.Key=\"" + MenuKeys[0] + "\"", xaml);
        foreach (var key in FaceKeys)
            Assert.DoesNotContain(key, xaml);
    }

    // ────────── 节 B：卡片接线 ──────────

    [Fact]
    public void Card_MenuItemWired_CanBoardsAllowsAllRealRowsNotOnlyStars()
    {
        var xaml = ReadRepoFile(CardXaml);
        // 菜单项三件套：键、handler、判据绑定（BoolToVis 同研究队列那颗）
        Assert.Contains("Click=\"Menu_Boards\"", xaml);
        Assert.Contains("ViewModel.CanBoards, Mode=OneWay", xaml);

        var vm = CodeOf(CardVm);
        // 判据＝「所有真入库行」：Id>0 且非启动器模式，⛔ 限 star——书签/文件研究时画的板
        // 同样有处可挂（板自己的 items 行由 BoardSceneIndex 那条路负责）。三段逐段点名：
        // 少一段就是放宽，多出 GitHubStar 那一段就是本片裁决被收回。
        var gate = MethodBody(vm, "public bool CanBoards");
        Assert.Contains("Id > 0", gate);
        Assert.Contains("!IsLauncherMode", gate);
        Assert.DoesNotContain("GitHubStar", gate);
    }

    [Fact]
    public void Card_HandlerCallsTheSelfContainedHelper_GuardRepeatedInside()
    {
        var cardCs = CodeOf(CardCs);
        // 自包含规矩：卡片十余处复用，走页面事件必有「某处菜单里有、点了没反应」——直呼 Helper
        Assert.Contains("ItemBoardActions.ManageAsync(XamlRoot, vm)", cardCs);

        var actions = CodeOf(ActionsSource);
        // 入口多一条，判据不许少一道：Helper 里再问一次（将来的快捷键/命令面板入口的护栏）
        var guard = MethodBody(actions, "public static async Task ManageAsync");
        Assert.Contains("vm.Id <= 0", guard);
        Assert.Contains("IsLauncherMode", guard);
        // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：说一句「打不开」，库里的挂联一根毫毛不动
        Assert.Contains("StarLog.Error", guard);
    }

    // ────────── 节 C：Helper 念法（新起一块/打开/缺档） ──────────

    [Fact]
    public void StartNew_TakesTheReallyOpenedIdFirst_ThenStoresIt()
    {
        var actions = CodeOf(ActionsSource);
        var body = MethodBody(actions, "async Task StartNewAsync");
        // 顺序铁律：先 OpenNewSceneAsync 拿真开窗的那颗 id，再 AddItemBoardAsync 落库——
        // 预造一颗 id 传开窗＝映射与画布各说各话（窗缺档静默新起时用的是它自己构造里那颗 id）。
        var openAt = body.IndexOf("BoardsWindows.OpenNewSceneAsync()", System.StringComparison.Ordinal);
        var storeAt = body.IndexOf("AddItemBoardAsync", System.StringComparison.Ordinal);
        Assert.True(openAt >= 0 && storeAt >= 0 && openAt < storeAt, "必须先拿真开窗的 id 再落库（顺序不能反）");
        // 回执念清单现数（board.list.added 的 {0} 槽），⛔ 拍脑袋写死一颗数
        Assert.Contains(Quoted("board.list.added"), actions);
    }

    [Fact]
    public void BoardsWindows_NewSceneIsTheOnlyMaster_NullBranchGoesThroughIt()
    {
        var windows = CodeOf(BoardsWindowsSource);
        // 「起一块新板并知道它是谁」的唯一入口：交回 Task<string>（真开窗的 BoardId）——
        // 调用方手里那颗 id 与画布上那块板必须是同一个。
        var openNew = MethodBody(windows, "public static async Task<string> OpenNewSceneAsync");
        Assert.Contains("return win.BoardId;", openNew);
        // OpenSceneAsync 的 null 分支走同一颗（两份「new BoardWindow＋OpenNewAsync＋Activate」
        // ＝第二个主人）：托盘/命令面板那一档的新起与条目挂联那一档的新起，起窗代码只有一份。
        var openScene = MethodBody(windows, "public static async Task OpenSceneAsync");
        Assert.Contains("await OpenNewSceneAsync();", openScene);
    }

    [Fact]
    public void OpenRow_GoesThroughTheRosterMaster_MissingBoardOnlyUnlink()
    {
        var actions = CodeOf(ActionsSource);
        // 「打开」走名册那颗唯一主人（同一块板只开一扇的 dedupe 在那一头）；
        // 行里那颗按钮的实参就是挂联行的 SceneId（交别的＝打开的不是清单里那块）。
        Assert.Contains("BoardsWindows.OpenSceneAsync(board.SceneId)", actions);

        // 缺档只给解除不给打开：钮的亮灭由 TryLoad 的实话给（⛔ File.Exists 自己另判一遍
        // ——.bak 退路/占位档那族形状住在那一头）；照实说一句 board.row.missing。
        Assert.Contains("BoardSceneStore.TryLoad(board.SceneId, out _, out _, out _)", actions);
        Assert.Contains("IsEnabled = onDisk", actions);
        Assert.Contains(Quoted("board.row.missing"), actions);
    }

    // ────────── 节 D：仓储三腿（接口＋partial），SQL ⛔ 漏进 UI ──────────

    [Fact]
    public void Repo_ThreeLegsLiveInInterfaceAndPartial_NoSqlLeakInUi()
    {
        var iface = CodeOf(InterfaceSource);
        Assert.Contains("Task AddItemBoardAsync", iface);
        Assert.Contains("Task<IReadOnlyList<ItemBoard>> GetItemBoardsAsync", iface);
        Assert.Contains("Task<bool> RemoveItemBoardAsync", iface);

        var repo = CodeOf(RepoSource);
        Assert.Contains("INSERT OR IGNORE INTO item_boards", repo);
        // 清单序＝created_at 降序（新挂的在前）＋scene_id 升序平局——仓储腿上钉住，
        // 防改成枚举序（⛔ 枚举顺序当判据——可复算）。
        Assert.Contains("ORDER BY created_at DESC, scene_id ASC", repo);
        // 双键删的形状在 SQL 上再钉一次（只凭 scene_id 删会把别的条目对同一块板的挂联一起带走）
        Assert.Contains("DELETE FROM item_boards WHERE item_id = @itemId AND scene_id = @sceneId", repo);

        // SQL 只住仓储层：UI 那份（抹注释后）里出现这张表的 DDL 就是越层
        var actions = CodeOf(ActionsSource);
        Assert.DoesNotContain("INSERT INTO item_boards", actions);
        Assert.DoesNotContain("DELETE FROM item_boards", actions);
    }

    // ────────── 节 E：迁移链（v23） ──────────

    [Fact]
    public void Migration_V23Registered_VersionAdvanced_SchemaBirthsTheTableAndIndex()
    {
        var migration = CodeOf(MigrationSource);
        // 注册行与版本号：少写一步 v23，旧库升级就少这张表（EnsureSchema 之后第一条挂联 SQL 就崩）。
        Assert.Contains("if (version < 23) MigrateV23(conn);", migration);
        // 片397·P-336 起 CurrentVersion＝23（item_boards・㉗「画板联动」的表）——
        // 货币值随发版走（v23 双轨断言不动）。
        Assert.Contains("public const int CurrentVersion = 23;", migration);

        // Schema.sql 出生 DDL 与 MigrateV23 两处正文同句（UNIQUE(item_id, scene_id)＝幂等锚，
        // 无自增 id——双键本身就是身份）＋(item_id, created_at) 索引——新库走 Schema.sql、
        // 旧库走 MigrateV23，两处的口径必须是同一句。
        var schema = ReadRepoFile(SchemaSource);
        Assert.Contains("CREATE TABLE IF NOT EXISTS item_boards", schema);
        Assert.Contains("CREATE INDEX IF NOT EXISTS idx_item_boards_item", schema);
        var body = MethodBody(migration, "private static void MigrateV23");
        Assert.Contains("CREATE TABLE IF NOT EXISTS item_boards", body);
        Assert.Contains("UNIQUE(item_id, scene_id)", body);
        Assert.Contains("CREATE INDEX IF NOT EXISTS idx_item_boards_item", body);
    }

    // ────────── 节 F：对话框宿主（外部居中窗・dedupeKey・一次性界面） ──────────

    [Fact]
    public void Dialog_CenteredHost_DedupeKey_OneShotLocale()
    {
        var actions = CodeOf(ActionsSource);
        // 卡片发的弹窗一律外部居中窗（ExcerptActions 先例）：按主题着色・可拖动・
        // dedupeKey 防重；⛔ ContentDialog（那是设置页上下文的宿主）。
        Assert.Contains("CenteredDialog.ShowContentAsync", actions);
        Assert.Contains("dedupeKey: \"itemboards:\"", actions);
        Assert.DoesNotContain("ContentDialog", actions);
        // 一次性界面 ⛔ Locale.Changed：开窗那一刻念成品字（关掉重开即新语言句），
        // 不碰 LocaleSubscriptionPair 分母。
        Assert.DoesNotContain("Locale.Changed", actions);
    }
}
