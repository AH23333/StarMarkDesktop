#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片381·P-335 ㉖「离线快照资料馆」的词门。照 <c>VersionNoteUiGateTests</c> 的骨架：
/// 屏幕字只许住在<b>文案表</b>里。语料 [ItemCardViewModel, ItemCard.xaml, ItemCard.xaml.cs,
/// ReadmeSnapshotActions, MainWindow.Status, App.xaml.cs]＋<c>UiStrings</c> 表＋迁移链
/// （MigrationRunner/Schema.sql）＋引擎节拍（ReadmeArchiver——预算/错峰/重入闸）。
/// <para>节 A＝四颗键三语在表（入口一颗＋回执三颗）；节 B＝卡片接线（菜单项・判据镜像・
/// handler 直呼 Helper・Helper 里判据复读）；节 C＝Helper 念法（回执走主窗全局通知栏・
/// 开档先拼 URI 再递（P-236：裸路径 ⛔ 在 LauncherEx 射程）・按需单发走引擎单例・⛔ 自写 SQL）；
/// 节 D＝主窗公开入口＋App 双触发挂线（同步后错峰＋启动延迟一发）；节 E＝迁移链
/// （v19 注册・版本号・Schema.sql 出生 DDL）＋引擎节拍锚（预算 50・错峰 6 分・四态枚举末位钉死）。</para>
/// <para>⚠ 首见入档/404 两臂/自愈重拉/轮转序/预算/配额让路/按需三态的<b>身份级</b>断言由
/// <c>ReadmeSnapshotTests</c> 在引擎真路径上钉（片381・16 例）；本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class ReadmeSnapshotUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string CardCs = "src/StarMark.UI/Controls/ItemCard.xaml.cs";
    private const string ActionsSource = "src/StarMark.UI/Helpers/ReadmeSnapshotActions.cs";
    private const string StatusSource = "src/StarMark.UI/MainWindow.Status.cs";
    private const string AppSource = "src/StarMark.UI/App.xaml.cs";
    private const string ArchiverSource = "src/StarMark.Core/Sync/ReadmeArchiver.cs";
    private const string MigrationSource = "src/StarMark.Data/MigrationRunner.cs";
    private const string SchemaSource = "src/StarMark.Data/Schema.sql";

    /// <summary>节 A：入口一颗（走 LocText，换语言由 LocText 名单重贴）。</summary>
    private static readonly string[] MenuKeys =
    [
        "card.menu.readmeSnapshot",
    ];

    /// <summary>节 A：回执三颗（逐颗点名——计数型判据抓不到「换名」＝台架规则 #164）。
    /// noReadme＝Informational（404 是合法答案不是错）；failed＝Warning（这次没拿到）；
    /// openFailed＝Warning（快照已存好但这次没打开成——「存好」与「打开」是两件事，各一句）。</summary>
    private static readonly string[] ReceiptKeys =
    [
        "readme.snapshot.noReadme", "readme.snapshot.failed", "readme.snapshot.openFailed",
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

    // ────────── 节 A：四颗键三语在表 ──────────

    [Fact]
    public void Keys_AllFourInTheTableInThreeLanguages()
        => AssertThreeLanguages(MenuKeys.Concat(ReceiptKeys).ToArray());

    [Fact]
    public void Keys_ReceiptFamilyUsesReadmeNamespace_MenuKeyStaysOnTheCard()
    {
        // 快照是 repo 的资料纵深：readme.* 键名不挂 card.*（将来详情页/命令面板复用同一面不必搬键名——
        // vnote.* 同款裁决）。
        var actions = CodeOf(ActionsSource);
        foreach (var key in ReceiptKeys)
            Assert.Contains(Quoted(key), actions);
        // 回执那些键 ⛔ 散进 XAML（全在 Helper 现取念）；入口那颗走 LocText
        var xaml = ReadRepoFile(CardXaml);
        Assert.Contains("LocText.Key=\"" + MenuKeys[0] + "\"", xaml);
        foreach (var key in ReceiptKeys)
            Assert.DoesNotContain(key, xaml);
    }

    // ────────── 节 B：卡片接线 ──────────

    [Fact]
    public void Card_MenuItemWired_CanReadmeSnapshotMirrorsResearchGate()
    {
        var xaml = ReadRepoFile(CardXaml);
        // 菜单项三件套：键、handler、判据绑定（BoolToVis 同研究队列那颗）
        Assert.Contains("Click=\"Menu_ReadmeSnapshot\"", xaml);
        Assert.Contains("ViewModel.CanReadmeSnapshot, Mode=OneWay", xaml);

        var vm = CodeOf(CardVm);
        // 判据＝CanEnqueueResearch 的镜像：只有真入库的 star 行给这个入口（虚拟行 Id=0 没有
        // 行可落档；启动器模式不写主库）——三段判据逐段点名，少一段就是放宽。
        var gate = MethodBody(vm, "public bool CanReadmeSnapshot");
        Assert.Contains("Id > 0", gate);
        Assert.Contains("Type == ItemType.GitHubStar", gate);
        Assert.Contains("!IsLauncherMode", gate);
    }

    [Fact]
    public void Card_HandlerCallsTheSelfContainedHelper_GuardRepeatedInside()
    {
        var cardCs = CodeOf(CardCs);
        // 自包含规矩：卡片十余处复用，走页面事件必有「某处菜单里有、点了没反应」——直呼 Helper
        Assert.Contains("ReadmeSnapshotActions.OpenOrFetchAsync(vm)", cardCs);

        var actions = CodeOf(ActionsSource);
        // 入口多一条，判据不许少一道：Helper 里再问一次（将来的快捷键/命令面板入口的护栏）
        var guard = MethodBody(actions, "public static async Task OpenOrFetchAsync");
        Assert.Contains("vm.Id <= 0", guard);
        Assert.Contains("vm.Type != ItemType.GitHubStar", guard);
        // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：说一句「这次没拿到」，库和盘上的档不动
        Assert.Contains("StarLog.Error", guard);
    }

    // ────────── 节 C：Helper 念法（回执与开档） ──────────

    [Fact]
    public void Receipts_GoToTheGlobalNoticeBar_SeveritySplitByAnswer()
    {
        var actions = CodeOf(ActionsSource);
        // star 卡跨页面复用，回执挂在任何一页都会「在别的页点了看不见」——主窗全局通知栏是
        // 唯一永远可见的落点（ItemResearchActions 同款）。
        Assert.Contains("ShowSnapshotNotice", actions);
        // 404 是合法答案不是错：Informational（「这颗没有可存的资料」），⛔ Warning 吓人
        Assert.Contains("InfoBarSeverity.Informational", actions);
        Assert.Contains(Quoted("readme.snapshot.noReadme"), actions);
        // 没拿到/没打开成：Warning（「这次没拿到，稍后同步会再试」）
        Assert.Contains("InfoBarSeverity.Warning", actions);
        Assert.Contains(Quoted("readme.snapshot.failed"), actions);
        Assert.Contains(Quoted("readme.snapshot.openFailed"), actions);
        // 开成的那一发 ⛔ 另报一句——档在编辑器里自己打开就是回执（回执只收「说不清结果」的那几步）
        Assert.DoesNotContain("readme.snapshot.archived", actions);
    }

    [Fact]
    public void OpensTheArchive_UriFirst_RawPathNeverReachesLauncherEx()
    {
        var actions = CodeOf(ActionsSource);
        // P-236：手上只有磁盘路径的宿主先经 UriForPath 拼成 file:// URI 再递——
        // 裸路径过得去协议闸门却进不了 TryExistingPath，最后落在「文件已不在」那句坏话上。
        Assert.Contains("LocalFileIdentity.UriForPath(path)", actions);
        Assert.Contains("LauncherEx.TryOpenDetailedAsync", actions);
        // 只退化不回报，就是点了没反应：开档失败的成因进日志，回执槽只收表里的键
        Assert.Contains("StarLog.Warn", actions);
    }

    [Fact]
    public void OnDemandFetch_RunsOnTheEngineSingleton_NoSqlLeak_NoDirectClient()
    {
        var actions = CodeOf(ActionsSource);
        // 按需单发走引擎那颗单例（菜单与轮转同一条 per-row 路径，不另养一套）
        Assert.Contains("GetRequiredService<ReadmeArchiver>()", actions);
        Assert.Contains("FetchOneAsync(vm.Id", actions);
        // 业务在引擎层（ReadmeArchiver/GitHubClient）：这一层 ⛔ 自写 SQL、⛔ 直问 GitHub
        Assert.DoesNotContain("INSERT", actions);
        Assert.DoesNotContain("ON CONFLICT", actions);
        Assert.DoesNotContain("GitHubClient", actions);
        // 档在＝直接开档（后台轮转攒的、上次菜单拉的，全是同一颗档）——盘上事实先行
        Assert.Contains("File.Exists(path)", actions);
    }

    [Fact]
    public void NoticeEntry_IsPublicThinWrapperOnMainWindowStatus()
    {
        var status = CodeOf(StatusSource);
        // 公开薄包装（severity/标题/自动关闭），内容照旧走「键＋实参进注册项」那一条路
        // （ShowInfoBar 的纪律——常驻元素 ⛔ 直接赋成品字）。
        var body = MethodBody(status, "public void ShowSnapshotNotice");
        Assert.Contains("ShowInfoBar(severity, title, null, autoCloseMs)", body);
    }

    // ────────── 节 D：App 挂线（DI＋双触发错峰） ──────────

    [Fact]
    public void App_RegistersArchiverInDi_FactorySharesTheContainerClient()
    {
        var app = CodeOf(AppSource);
        // 客户端经工厂取容器里那唯一一颗（口径同巡检器/观察器那条：设置页换 Token 推的是容器那颗）
        Assert.Contains("new StarMark.Core.Sync.ReadmeArchiver(", app);
    }

    [Fact]
    public void App_DoubleTrigger_BothArmsStaggeredBehindRelease()
    {
        var app = CodeOf(AppSource);
        // 双触发同观察器（3.2f）同构：①同步完成后——同步面最鲜，新 star 当轮就进候选；
        // ②启动延迟一发——覆盖上一版二进制留下的存量。两臂都比 release 观察再错开一档
        // （StaggerDelay＝6 分：同步/巡检同拍、release +3、README +6——四家不挤同一拍）。
        Assert.Equal(2, Count(app, "await readmeArchiver.RunAsync(CancellationToken.None)"));
        Assert.Equal(2, Count(app, "StarMark.Core.Sync.ReadmeArchiver.StaggerDelay"));
        // 启动臂＝30 秒底子＋错峰（与观察器的 30 秒底子同拍出发，错峰只叠在后面）
        Assert.Contains("TimeSpan.FromSeconds(30) + StarMark.Core.Sync.ReadmeArchiver.StaggerDelay", app);
    }

    // ────────── 节 E：迁移链（v19）＋引擎节拍锚 ──────────

    [Fact]
    public void Migration_V19Registered_VersionAdvanced_SchemaBirthsTheTable()
    {
        var migration = CodeOf(MigrationSource);
        // 注册行与版本号：少写一步 v19，旧库升级就少这张表（EnsureSchema 之后第一条快照 SQL 就崩）。
        Assert.Contains("if (version < 19) MigrateV19(conn);", migration);
        // 片395·P-337 起 CurrentVersion＝22（ai_chat_turns・㉜「问答历史跨会话」的表）——
        // 货币值随发版走（v19 双轨断言不动）。
        Assert.Contains("public const int CurrentVersion = 22;", migration);

        // Schema.sql 出生 DDL 与 MigrateV19 两处正文同句（item_id 主键＝幂等锚）——
        // 新库走 Schema.sql、旧库走 MigrateV19，两处的口径必须是同一句。
        var schema = ReadRepoFile(SchemaSource);
        Assert.Contains("CREATE TABLE IF NOT EXISTS star_readme_snapshots", schema);
        var body = MethodBody(migration, "private static void MigrateV19");
        Assert.Contains("CREATE TABLE IF NOT EXISTS star_readme_snapshots", body);
        Assert.Contains("item_id      INTEGER PRIMARY KEY", body);
    }

    [Fact]
    public void Engine_BudgetAndStaggerPinned()
    {
        var archiver = ReadRepoFile(ArchiverSource);
        // 预算 50/轮（API 限额治理的第三颗闸：探针 50、观察 50、快照 50 同量级——
        // 几千颗 star 每轮 50，60 分钟窗烧不完，轮转公平在 SQL）。
        Assert.Contains("public const int MaxFetchesPerRun = 50;", archiver);
        // 错峰 6 分（release +3、README +6——四家不挤尖；快照是耐心轮转，晚几分钟零损失）。
        Assert.Contains("public static readonly TimeSpan StaggerDelay = TimeSpan.FromMinutes(6);", archiver);
    }

    /// <summary>
    /// 枚举只许追加、⛔ 重排（口径同 RepoLatestReleaseStatus）：NotModified 钉死末位＝3。
    /// 状态不落库（快照表只存答案不存四态），但「快照器 switch 的臂接谁」依赖成员次序直觉——
    /// NotModified 掉进 Unavailable 的臂＝304 被当「没问成」：轮转锚不刷，这颗永远排最前，
    /// 配额省了个寂寞（每轮重问永 304）。
    /// </summary>
    [Fact]
    public void NotModified_IsPinnedAtEnumTailPosition()
    {
        Assert.Equal(3, (int)StarMark.Abstractions.ReadmeFetchStatus.NotModified);
        Assert.Equal(2, (int)StarMark.Abstractions.ReadmeFetchStatus.Unavailable);   // 前一档钉在 2：不许往中间插
        Assert.Equal(0, (int)StarMark.Abstractions.ReadmeFetchStatus.Ok);            // Ok 钉死首位：历史更不许动
    }
}
