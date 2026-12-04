#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片375·P-329 ㉙「版本锚定笔记」的词门。照 <c>IssueBookmarkUiGateTests</c> 的骨架：
/// 屏幕字只许住在<b>文案表</b>里。语料 [ItemCardViewModel, ItemCard.xaml, ItemCard.xaml.cs,
/// VersionNoteActions]＋<c>UiStrings</c> 表＋迁移链（MigrationRunner/Schema.sql）。
/// <para>节 A＝九颗键三语在表（入口一颗＋管理面八颗）；节 B＝卡片接线
/// （菜单项・判据镜像・handler 直呼 Helper・Helper 里判据复读）；节 C＝Helper 念法
/// （CenteredDialog 宿主・dedupeKey・一次性界面・⛔ 自写 SQL・纯本地数据不问 GitHub）；
/// 节 D＝基线 tag 预填（诚实空）；节 E＝迁移链（v18 注册・版本号・Schema.sql 出生 DDL）。</para>
/// <para>⚠ 幂等/清单序/删除答案/真库 CRUD 的<b>身份级</b>断言由 <c>ReleaseNoteTests</c> 在引擎真路径上钉
/// （片375・11 例）；本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class VersionNoteUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string CardCs = "src/StarMark.UI/Controls/ItemCard.xaml.cs";
    private const string ActionsSource = "src/StarMark.UI/Helpers/VersionNoteActions.cs";
    private const string MigrationSource = "src/StarMark.Data/MigrationRunner.cs";
    private const string SchemaSource = "src/StarMark.Data/Schema.sql";

    /// <summary>节 A：入口一颗（走 LocText，换语言由 LocText 名单重贴）。</summary>
    private static readonly string[] MenuKeys =
    [
        "card.menu.versionNotes",
    ];

    /// <summary>节 A：管理面八颗（逐颗点名——计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] ManagerKeys =
    [
        "vnote.list.title", "vnote.list.empty", "vnote.list.tagHint", "vnote.list.noteHint",
        "vnote.list.add", "vnote.list.added", "vnote.list.refreshed", "vnote.list.badInput",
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

    // ────────── 节 A：九颗键三语在表 ──────────

    [Fact]
    public void Keys_AllNineInTheTableInThreeLanguages()
        => AssertThreeLanguages(MenuKeys.Concat(ManagerKeys).ToArray());

    [Fact]
    public void Keys_ForeignFamilyUsesVnoteNamespace_MenuKeyStaysOnTheCard()
    {
        // 笔记是 repo 的资料纵深：vnote.* 键名不挂 card.*（将来详情页/命令面板复用同一面不必搬键名）
        var actions = CodeOf(ActionsSource);
        foreach (var key in ManagerKeys)
            Assert.Contains(Quoted(key), actions);
        // 管理面那些键 ⛔ 散进 XAML（全在 Helper 现取念）；入口那颗走 LocText
        var xaml = ReadRepoFile(CardXaml);
        Assert.Contains("LocText.Key=\"" + MenuKeys[0] + "\"", xaml);
        foreach (var key in ManagerKeys)
            Assert.DoesNotContain(key, xaml);
    }

    // ────────── 节 B：卡片接线 ──────────

    [Fact]
    public void Card_MenuItemWired_CanVersionNotesMirrorsResearchGate()
    {
        var xaml = ReadRepoFile(CardXaml);
        // 菜单项三件套：键、handler、判据绑定（BoolToVis 同研究队列那颗）
        Assert.Contains("Click=\"Menu_VersionNotes\"", xaml);
        Assert.Contains("ViewModel.CanVersionNotes, Mode=OneWay", xaml);

        var vm = CodeOf(CardVm);
        // 判据＝CanEnqueueResearch 的镜像：只有真入库的 star 行给这个入口（虚拟行 Id=0 没有
        // 主库行可挂笔记；启动器模式不写主库）——三段判据逐段点名，少一段就是放宽。
        var gate = MethodBody(vm, "public bool CanVersionNotes");
        Assert.Contains("Id > 0", gate);
        Assert.Contains("Type == ItemType.GitHubStar", gate);
        Assert.Contains("!IsLauncherMode", gate);
    }

    [Fact]
    public void Card_HandlerCallsTheSelfContainedHelper_GuardRepeatedInside()
    {
        var cardCs = CodeOf(CardCs);
        // 自包含规矩：卡片十余处复用，走页面事件必有「某处菜单里有、点了没反应」——直呼 Helper
        Assert.Contains("VersionNoteActions.ManageAsync(XamlRoot, vm)", cardCs);

        var actions = CodeOf(ActionsSource);
        // 入口多一条，判据不许少一道：Helper 里再问一次（将来的快捷键/命令面板入口的护栏）
        var guard = MethodBody(actions, "public static async Task ManageAsync");
        Assert.Contains("vm.Id <= 0", guard);
        Assert.Contains("vm.Type != ItemType.GitHubStar", guard);
        // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：管理面打不开说一句，库里的笔记不动
        Assert.Contains("StarLog.Error", guard);
    }

    // ────────── 节 C：Helper 念法 ──────────

    [Fact]
    public void Manager_HostIsTheCenteredDialog_DedupeKeyPreventsTwins()
    {
        var actions = CodeOf(ActionsSource);
        // 宿主＝CenteredDialog（卡片发的弹窗一律外部居中窗口：EditNote/EditTags/issue 收藏先例）
        // ——⛔ ContentDialog（那是设置页上下文的宿主，卡片在组件窗复用会被窗口边界裁）
        Assert.Contains("CenteredDialog.ShowContentAsync", actions);
        Assert.DoesNotContain("ContentDialog", actions);
        // 同一颗条目只许一个管理面（同 key 已开则置顶已有窗口并退出）
        Assert.Contains(Quoted("version-notes:"), actions);
        // 关闭钮走表（dialog.close 是既有键——同一句话 ⛔ 第二颗出处）
        Assert.Contains("LocMessage.Of(\"dialog.close\")", actions);
    }

    [Fact]
    public void Manager_PureLocalData_NoGitHubCall_NoSqlLeak()
    {
        var actions = CodeOf(ActionsSource);
        // 版本笔记是纯本地用户数据：不问 GitHub（tag 是用户钉的锚，验证「这个版本存不存在」
        // 不在钉笔记这件事的必经之路上——用户钉的版本可以比 GitHub 还早），也就没有
        // notFound/unavailable 臂。
        Assert.DoesNotContain("GitHubClient", actions);
        // 业务在引擎层（ItemRepository.ReleaseNotes.cs）：这一层 ⛔ 自写 SQL
        Assert.DoesNotContain("INSERT", actions);
        Assert.DoesNotContain("ON CONFLICT", actions);
        // 拿 repository 走 App.Services（统一容器，⛔ new 一份自己的）
        Assert.Contains("GetRequiredService<IItemRepository>()", actions);
    }

    [Fact]
    public void Manager_TwoVoiceReceipts_BadInputFirst_RefreshAfterEveryMutation()
    {
        var add = MethodBody(CodeOf(ActionsSource), "async Task AddFromBoxAsync");
        // 空版本/空笔记先拦（「什么算一条值得钉的笔记」是 UI 面的判据——引擎只管存）
        Assert.Contains(Quoted("vnote.list.badInput"), add);
        // added/refreshed 两句按「已在不在」分：全清单 Any 判（重钉的不一定是最近动的那条）
        Assert.Contains("wasThere", add);
        Assert.Contains("existing.Any(n => n.Tag == tag)", add);
        Assert.Contains(Quoted("vnote.list.added"), add);
        Assert.Contains(Quoted("vnote.list.refreshed"), add);
        // 清单在删之后也重建（管理面开着窗反馈在眼前）
        var remove = MethodBody(CodeOf(ActionsSource), "async Task RemoveAsync");
        Assert.Contains("RefreshAsync()", remove);
    }

    [Fact]
    public void Manager_OneShotDialog_SwallowsTheLocaleChangedDenominator()
    {
        var actions = CodeOf(ActionsSource);
        // 一次性界面 ⛔ Locale.Changed：开窗那一刻念成品字（关掉重开即新语言句）——
        // 不碰 LocaleSubscriptionPair 分母，换语言不出半旧半新的管理面。
        Assert.DoesNotContain("Locale.Changed", actions);
        Assert.DoesNotContain("LocaleSubscriptionPair", actions);
        // 念的是成品字（Locale.T/LocMessage.Render），⛔ 把 LocMessage 交给自己排版的控件再二次翻译
        Assert.Contains("Locale.T(", actions);
    }

    // ────────── 节 D：基线 tag 预填（诚实空） ──────────

    [Fact]
    public void Manager_PrefillsKnownBaselineTag_EmptyStaysEmpty()
    {
        var actions = CodeOf(ActionsSource);
        // 预填走基线读腿（巡检已问过「现在最新是哪个」——用户不必手打）；
        // 没查过/没有 release＝null＝空着（诚实空，不拿猜测值硬凑）。
        Assert.Contains("GetReleaseBaselineTagAsync", actions);
        Assert.Contains("knownTag ?? string.Empty", actions);
    }

    // ────────── 节 E：迁移链（v18 注册・版本号・出生 DDL） ──────────

    [Fact]
    public void Migration_V18Registered_VersionAdvanced_SchemaBirthsTheTable()
    {
        var migration = CodeOf(MigrationSource);
        // 注册行与版本号：少写一步 v18，旧库升级就少这张表（EnsureSchema 之后第一条笔记 SQL 就崩）。
        // 片381·P-335 起 CurrentVersion＝19（star_readme_snapshots・㉖「离线快照资料馆」的表；
        // v18 双轨断言不动，货币值随发版走）。
        Assert.Contains("if (version < 18) MigrateV18(conn);", migration);
        Assert.Contains("public const int CurrentVersion = 19;", migration);

        // Schema.sql 出生 DDL 与 MigrateV18 两处正文同句（业务键 UNIQUE(item_id, tag)）——
        // 新库走 Schema.sql、旧库走 MigrateV18，两处的口径必须是同一句。
        var schema = ReadRepoFile(SchemaSource);
        Assert.Contains("CREATE TABLE IF NOT EXISTS release_notes", schema);
        Assert.Contains("UNIQUE(item_id, tag)", schema);
        var body = MethodBody(migration, "private static void MigrateV18");
        Assert.Contains("CREATE TABLE IF NOT EXISTS release_notes", body);
        Assert.Contains("UNIQUE(item_id, tag)", body);
    }
}
