#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片346·P-318 第二刀（gist 收藏・界面刀）的词门。照 <c>IssueBookmarkUiGateTests</c> 的骨架：
/// 屏幕字只许住在<b>文案表</b>里。语料 [GistBookmarkActions, SettingsPage.xaml, SettingsPage.xaml.cs,
/// CommandPaletteCommands, MainWindow.CommandPalette]＋<c>UiStrings</c> 表。
/// <para>节 A＝十三颗键三语在表（命令面板/设置页入口一颗＋管理面十颗＋无名占位一颗＋secret 徽标一颗
/// ＋设置页说明一颗）；节 B＝两入口接线（命令面板命令＋设置页清单卡按钮——同一颗面）；
/// 节 C＝Helper 念法（CenteredDialog 宿主・dedupeKey・三态分句・先问后落・开链走 LauncherEx）；
/// 节 D＝一次性界面（⛔ Locale.Changed）与无名占位/secret 徽标。</para>
/// <para>⚠ 解析/三态/幂等/真库 CRUD 的<b>身份级</b>断言由 <c>GistBookmarkTests</c> 在引擎真路径上钉
/// （片345・19 例）；本档钉词表与接线这一侧。命令面板注册表/执行器那一侧由
/// <c>CommandPaletteGateTests</c> 的 CommandKeys 名单钉（gist.palette 在列）。</para>
/// </summary>
public sealed class GistBookmarkUiGateTests
{
    private const string ActionsSource = "src/StarMark.UI/Helpers/GistBookmarkActions.cs";
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string SettingsCs = "src/StarMark.UI/Views/SettingsPage.xaml.cs";
    private const string Registry = "src/StarMark.UI/CommandPaletteCommands.cs";
    private const string PalettePartial = "src/StarMark.UI/MainWindow.CommandPalette.cs";

    /// <summary>节 A：管理面与六臂回执＋占位/徽标/说明（逐颗点名——计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] ManagerKeys =
    [
        "gist.list.title", "gist.list.empty", "gist.list.hint", "gist.list.add",
        "gist.list.added", "gist.list.refreshed", "gist.list.badUrl",
        "gist.list.notFound", "gist.list.unavailable",
        "gist.unnamed", "gist.sign.secret", "gist.card.note",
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

    // ────────── 节 A：十三颗键三语在表 ──────────

    [Fact]
    public void Keys_AllThirteenInTheTableInThreeLanguages()
        => AssertThreeLanguages(new[] { "gist.palette" }.Concat(ManagerKeys).ToArray());

    [Fact]
    public void Keys_GistNamespaceStaysItsOwn_ForeignFamilyUntouched()
    {
        // gist 是顶层实体的独立宇宙：键名 gist.*（与 issue.* 无挂靠关系——P-317 挂靠模型三处不成立的
        // 那三处在这里落地为命名分家）；管理面那些键全在 Helper 现取念，
        // 设置页只挂入口/标题/说明三颗静态键（走 LocText，换语言由 LocText 名单重贴）。
        var actions = CodeOf(ActionsSource);
        foreach (var key in ManagerKeys.Where(k => k != "gist.card.note"))
            Assert.Contains(Quoted(key), actions);
        var xaml = ReadRepoFile(SettingsXaml);
        // 卡上三颗静态键：标题、入口句与入口说明（gist.card.note 是设置页卡的句子——住 XAML 不住 Helper）。
        Assert.Contains("LocText.Key=\"gist.list.title\"", xaml);
        Assert.Contains("LocText.Key=\"gist.card.note\"", xaml);
        Assert.Contains("LocText.Key=\"gist.palette\"", xaml);
        // 管理面回执/占位/徽标键 ⛔ 进设置页 XAML（那些句子开窗那一刻才念）。
        foreach (var key in new[] { "gist.list.empty", "gist.list.hint", "gist.list.add",
             "gist.list.added", "gist.list.badUrl", "gist.list.notFound", "gist.list.unavailable",
             "gist.unnamed", "gist.sign.secret" })
            Assert.DoesNotContain(key, xaml);
    }

    // ────────── 节 B：两入口接线（同一颗面） ──────────

    [Fact]
    public void Entry_CommandPalette_KeyInRegistry_CaseRoutesToTheSameFace()
    {
        var reg = CodeOf(Registry);
        // 命令面板那颗：身份＝词表键（键名即身份——本项目一贯「身份住键里」）
        Assert.Contains("new(\"gist.palette\"", reg);
        var body = MethodBody(CodeOf(PalettePartial), "private void RunPaletteCommand(string key)");
        Assert.Contains("case \"gist.palette\":", body);
        // 执行交回 Helper 那条唯一路（⛔ 在面板里自建第二份清单/收藏逻辑）
        Assert.Contains("GistBookmarkActions.ManageAsync(RootGrid.XamlRoot)", body);
    }

    [Fact]
    public void Entry_SettingsCard_ButtonClicksIntoTheSameHelper_GuardInside()
    {
        var xaml = ReadRepoFile(SettingsXaml);
        // 设置页清单卡按钮：handler＋入口句（gist.palette——与命令面板行名同一句话同一动作）
        Assert.Contains("x:Name=\"GistManageButton\"", xaml);
        Assert.Contains("Click=\"GistManageButton_Click\"", xaml);
        Assert.Contains("LocText.Key=\"gist.palette\"", xaml);

        var cs = CodeOf(SettingsCs);
        // 自包含规矩：两颗入口都直呼 Helper——面板那边若哪天改成走页面事件，就是「某处菜单里有、
        // 点了没反应」的旧病复发（issue 收藏卡片接线同款口径）。
        Assert.Contains("GistBookmarkActions.ManageAsync(Content.XamlRoot)", cs);

        var actions = CodeOf(ActionsSource);
        // 入口多一条，判据不许少一道：Helper 里 xamlRoot 护栏再问一次（null＝调用方还没挂进树，什么都不做）
        var guard = MethodBody(actions, "public static async Task ManageAsync");
        Assert.Contains("xamlRoot is null", guard);
        // 坏数据/坏网络不许驱动崩报告（AnchorDate 铁律）：管理面打不开说一句，库里的收藏不动
        Assert.Contains("StarLog.Error", guard);
    }

    // ────────── 节 C：Helper 念法 ──────────

    [Fact]
    public void Manager_HostIsTheCenteredDialog_DedupeKeyPreventsTwins()
    {
        var actions = CodeOf(ActionsSource);
        // 宿主＝CenteredDialog（issue 收藏管理面先例）——⛔ ContentDialog
        Assert.Contains("CenteredDialog.ShowContentAsync", actions);
        Assert.DoesNotContain("ContentDialog", actions);
        // 管理面只此一扇窗（同 key 已开则置顶已有窗口并退出）——gist 是全局清单，键不带条目号
        Assert.Contains(Quoted("gist-bookmarks"), actions);
        // 关闭钮走表（dialog.close 是既有键——同一句话 ⛔ 第二颗出处）
        Assert.Contains("LocMessage.Of(\"dialog.close\")", actions);
    }

    [Fact]
    public void Manager_ThreeWayReceiptsNotFoundAndUnavailableNeverLand()
    {
        var add = MethodBody(CodeOf(ActionsSource), "async Task AddFromBoxAsync");
        // 404 是合法答案（贴错/已删/别人的 secret gist 同 arm——调用方分不清也不需要分清）与
        // 「没问成」（403/429/5xx/坏回执）两句话分开——把「没问成」当「问过没有」收进去，
        // 用户拿到的是一条打不开的假收藏（引擎刀的裁决）。
        Assert.Contains("GistApiStatus.NotFound", add);
        Assert.Contains(Quoted("gist.list.notFound"), add);
        Assert.Contains("GistApiStatus.Ok", add);
        Assert.Contains(Quoted("gist.list.unavailable"), add);
        // 只有 Ok 才落库：三态先问、AddGistBookmarkAsync 后行（幂等在引擎 upsert，这一层 ⛔ 自写 SQL）
        Assert.True(add.IndexOf("GetGistAsync") < add.IndexOf("AddGistBookmarkAsync"),
            "先问 GitHub 再落库——顺序反过来就是先收藏后验尸");
        Assert.DoesNotContain("INSERT", CodeOf(ActionsSource));
        Assert.DoesNotContain("ON CONFLICT", CodeOf(ActionsSource));
        // added/refreshed 两句按「已在不在」分：先记内存清单再问（收藏本身幂等，句子分新旧）
        Assert.Contains("wasThere", add);
        Assert.Contains(Quoted("gist.list.added"), add);
        Assert.Contains(Quoted("gist.list.refreshed"), add);
        // url 存规范形 hash 形（owner 改名不受牵连——user 段早被解析器消费丢弃）
        Assert.Contains("https://gist.github.com/{gist.GistId}", add);
        // 首收那拍 Unix 秒（重复收藏的 collected_at 由引擎 upsert 保住，这一层只递首收候选）
        Assert.Contains("ToUnixTimeSeconds()", add);
    }

    [Fact]
    public void Manager_RowsOpenThroughLauncherEx_ListRefreshesAfterEveryMutation()
    {
        var actions = CodeOf(ActionsSource);
        // 开链走 LauncherEx（带协议闸门与失败话——NavigateUri 裸开＝绕过 LaunchGuard 的那条捷径 ⛔）
        Assert.Contains("LauncherEx.TryOpenAsync", actions);
        // 清单在加/删之后都重建（管理面开着窗反馈在眼前）
        var remove = MethodBody(actions, "async Task RemoveAsync");
        Assert.Contains("RefreshAsync()", remove);
        // 拿 client/repository 走 App.Services（统一容器，⛔ new 一份自己的）
        Assert.Contains("GetRequiredService<GitHubClient>()", actions);
        Assert.Contains("GetRequiredService<IItemRepository>()", actions);
    }

    // ────────── 节 D：一次性界面、无名占位与 secret 徽标 ──────────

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

    [Fact]
    public void Manager_UnnamedPlaceholderAndSecretBadge_NeverLie()
    {
        var row = MethodBody(CodeOf(ActionsSource), "private static FrameworkElement BuildRow");
        // 无名 gist 占位：description 可空＝合法未知（GitHub 文档明说），⛔ 当坏数据——
        // 清单念「（无名）」（占位句也是词表键，三语各一句，⛔ 硬编码）。
        Assert.Contains("string.IsNullOrEmpty(bookmark.Description)", row);
        Assert.Contains(Quoted("gist.unnamed"), row);
        // secret 徽标：public 是默认形态不标（主族默认，同 issue kind 徽标口径）；
        // secret 标出身——「这条链接别人打不开」是用户该一眼知道的事。
        Assert.Contains("bookmark.IsPublic ? null", row);
        Assert.Contains(Quoted("gist.sign.secret"), row);
    }
}
