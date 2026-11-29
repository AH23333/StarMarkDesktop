#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片318·P-317 第二刀（㉘ issue 收藏・界面刀）＋片319·第三刀（PR merged 追问）＋片321·第五刀
/// （discussion 收藏・GraphQL 单管）的词门。照 <c>RepoActivityUiGateTests</c> 的骨架：
/// 屏幕字只许住在<b>文案表</b>里。语料 [ItemCardViewModel, ItemCard.xaml, ItemCard.xaml.cs,
/// IssueBookmarkActions]＋<c>UiStrings</c> 表。
/// <para>节 A＝十七颗键三语在表（入口一颗＋管理面十颗＋状态签四颗〔片319 起 merged・片321 起
/// answered 入列〕＋kind 徽标两颗〔片321 起：PR/讨论〕）；节 B＝卡片接线
/// （菜单项・判据镜像・handler 直呼 Helper）；节 C＝Helper 念法（CenteredDialog 宿主・dedupeKey・归属检查・
/// 三态分句・开链走 LauncherEx）；节 D＝一次性界面（⛔ Locale.Changed）与状态签四臂映射；
/// 节 E（片319）＝PR merged 追问接线（只问 closed 的 PR・fail-open・先问后落）；
/// 节 F（片321）＝discussion 接线（GraphQL 单管分发・kind 徽标・issue 主族不标）。</para>
/// <para>⚠ 解析/三态/幂等/真库 CRUD 的<b>身份级</b>断言由 <c>IssueBookmarkTests</c> 在引擎真路径上钉
/// （片317・19 例）；本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class IssueBookmarkUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string CardCs = "src/StarMark.UI/Controls/ItemCard.xaml.cs";
    private const string ActionsSource = "src/StarMark.UI/Helpers/IssueBookmarkActions.cs";

    /// <summary>节 A：入口一颗（走 LocText，换语言由 LocText 名单重贴）。</summary>
    private static readonly string[] MenuKeys =
    [
        "card.menu.issueBookmarks",
    ];

    /// <summary>节 A：管理面与六臂回执＋状态签四颗＋kind 徽标两颗（逐颗点名——计数型判据抓不到
    /// 「换名」＝台架规则 #164）。片319 起 merged 签入列（closed 的 PR「合并关的还是被拒关的」
    /// 两句话——只念 closed 是半句真话）；片321 起 answered 签入列（GraphQL isAnswered:true 的规范形
    /// ——已选定答案比 closed 更具体的结局）＋kind 徽标两颗（清单三族视觉不可分的诚实修）。</summary>
    private static readonly string[] ManagerKeys =
    [
        "issue.list.title", "issue.list.empty", "issue.list.hint", "issue.list.add",
        "issue.list.added", "issue.list.refreshed", "issue.list.badUrl",
        "issue.list.notFound", "issue.list.unavailable", "issue.list.foreign",
        "issue.state.open", "issue.state.closed", "issue.state.merged",
        "issue.state.answered", "issue.kind.pr", "issue.kind.discussion",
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

    // ────────── 节 A：十七颗键三语在表 ──────────

    [Fact]
    public void Keys_AllSeventeenInTheTableInThreeLanguages()
        => AssertThreeLanguages(MenuKeys.Concat(ManagerKeys).ToArray());

    [Fact]
    public void Keys_ForeignFamilyUsesIssueNamespace_MenuKeyStaysOnTheCard()
    {
        // 收藏是 repo 的资料纵深：issue.* 键名不挂 card.*（将来详情页/命令面板复用同一面不必搬键名）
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
    public void Card_MenuItemWired_CanBookmarkIssuesMirrorsResearchGate()
    {
        var xaml = ReadRepoFile(CardXaml);
        // 菜单项三件套：键、handler、判据绑定（BoolToVis 同研究队列那颗）
        Assert.Contains("Click=\"Menu_IssueBookmarks\"", xaml);
        Assert.Contains("ViewModel.CanBookmarkIssues, Mode=OneWay", xaml);

        var vm = CodeOf(CardVm);
        // 判据＝CanEnqueueResearch 的镜像：只有真入库的 star 行给这个入口（虚拟行 Id=0 没有
        // 主库行可挂收藏；启动器模式不写主库）——三段判据逐段点名，少一段就是放宽。
        var gate = MethodBody(vm, "public bool CanBookmarkIssues");
        Assert.Contains("Id > 0", gate);
        Assert.Contains("Type == ItemType.GitHubStar", gate);
        Assert.Contains("!IsLauncherMode", gate);
    }

    [Fact]
    public void Card_HandlerCallsTheSelfContainedHelper_GuardRepeatedInside()
    {
        var cardCs = CodeOf(CardCs);
        // 自包含规矩：卡片十余处复用，走页面事件必有「某处菜单里有、点了没反应」——直呼 Helper
        Assert.Contains("IssueBookmarkActions.ManageAsync(XamlRoot, vm)", cardCs);

        var actions = CodeOf(ActionsSource);
        // 入口多一条，判据不许少一道：Helper 里再问一次（将来的快捷键/命令面板入口的护栏）
        var guard = MethodBody(actions, "public static async Task ManageAsync");
        Assert.Contains("vm.Id <= 0", guard);
        Assert.Contains("vm.Type != ItemType.GitHubStar", guard);
        // 坏数据/坏网络不许驱动崩报告（AnchorDate 铁律）：管理面打不开说一句，库里的收藏不动
        Assert.Contains("StarLog.Error", guard);
    }

    // ────────── 节 C：Helper 念法 ──────────

    [Fact]
    public void Manager_HostIsTheCenteredDialog_DedupeKeyPreventsTwins()
    {
        var actions = CodeOf(ActionsSource);
        // 宿主＝CenteredDialog（卡片发的弹窗一律外部居中窗口：EditNote/EditTags/Preview 先例）
        // ——⛔ ContentDialog（那是设置页上下文的宿主，卡片在组件窗复用会被窗口边界裁）
        Assert.Contains("CenteredDialog.ShowContentAsync", actions);
        Assert.DoesNotContain("ContentDialog", actions);
        // 同一颗条目只许一个管理面（同 key 已开则置顶已有窗口并退出）
        Assert.Contains(Quoted("issue-bookmarks:"), actions);
        // 关闭钮走表（dialog.close 是既有键——同一句话 ⛔ 第二颗出处）
        Assert.Contains("LocMessage.Of(\"dialog.close\")", actions);
    }

    [Fact]
    public void Manager_ForeignCheckBeforeTheApiCall_IdentityComparedCaseBlind()
    {
        var add = MethodBody(CodeOf(ActionsSource), "async Task AddFromBoxAsync");
        // 归属检查在问 GitHub 之前（不浪费 API 配额问别人家的 issue）：
        // owner/repo 与条目身份比对走 GitHubRepoId.Comparer（OrdinalIgnoreCase——GitHub 大小写不敏感）
        Assert.Contains("GitHubRepoId.Comparer.Equals", add);
        // 条目身份从副标题 Normalize 收口；比不出的回落放行（护栏不是闸门——身份数据坏 ⛔ 拦收藏）：
        // foreign 只在「身份已知且对不上」时说，身份未知那一臂整条跳过＝放行
        Assert.Contains("GitHubRepoId.Normalize(vm.Subtitle)", CodeOf(ActionsSource));
        Assert.Contains("repoFullName is not null", add);
    }

    [Fact]
    public void Manager_ThreeWayReceiptsNotFoundAndUnavailableNeverLand()
    {
        var add = MethodBody(CodeOf(ActionsSource), "async Task AddFromBoxAsync");
        // 404 是合法答案（编号贴错/已删/不可见）与「没问成」（403/429/5xx/坏回执）两句话分开——
        // 把「没问成」当「问过没有」收进去，用户拿到的是一条打不开的假收藏（引擎刀的裁决）。
        Assert.Contains("IssueApiStatus.NotFound", add);
        Assert.Contains(Quoted("issue.list.notFound"), add);
        Assert.Contains("IssueApiStatus.Ok", add);
        Assert.Contains(Quoted("issue.list.unavailable"), add);
        // 只有 Ok 才落库：三态先问、AddIssueBookmarkAsync 后行（幂等在引擎 upsert，这一层 ⛔ 自写 SQL）
        Assert.True(add.IndexOf("GetIssueAsync") < add.IndexOf("AddIssueBookmarkAsync"),
            "先问 GitHub 再落库——顺序反过来就是先收藏后验尸");
        Assert.DoesNotContain("INSERT", CodeOf(ActionsSource));
        Assert.DoesNotContain("ON CONFLICT", CodeOf(ActionsSource));
        // added/refreshed 两句按「已在不在」分：先记内存清单再问（收藏本身幂等，句子分新旧）
        Assert.Contains("wasThere", add);
        Assert.Contains(Quoted("issue.list.added"), add);
        Assert.Contains(Quoted("issue.list.refreshed"), add);
        // url 存规范形（CanonicalUrl 定型——原始粘贴串带查询串锚点，存它＝同一颗 issue 十种长相）
        Assert.Contains("issue.CanonicalUrl", add);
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

    // ────────── 节 D：一次性界面与状态签 ──────────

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
    public void Manager_StateSignMapsFourArms_ClosedMergedAnsweredOpen_EmptyNeverLies()
    {
        var row = MethodBody(CodeOf(ActionsSource), "private static FrameworkElement BuildRow");
        // 状态签四臂（片321 起）：closed→已关闭・merged→已合并・answered→已解决・其余→开放——
        // switch 四臂逐臂点名，少一臂那一档就退回「开放」（answered 的讨论被念成开放＝真话倒着说）。
        Assert.Contains("\"closed\" => \"issue.state.closed\"", row);
        Assert.Contains("\"merged\" => \"issue.state.merged\"", row);
        Assert.Contains("\"answered\" => \"issue.state.answered\"", row);
        // open 是弃元臂：closed/merged/answered 之外的非空值按开放念（GitHub 状态值域——防御式近亲收）
        Assert.Contains("_ => \"issue.state.open\"", row);
        // 空状态不占这格（诚实空：没读到就不虚报「开放」）
        Assert.Contains("string.IsNullOrEmpty(bookmark.State)", row);
    }

    // ────────── 节 E（片319）：PR merged 追问接线 ──────────

    [Fact]
    public void Manager_MergedFollowUp_OnlyClosedPrs_AskedBeforeLanding_FailOpen()
    {
        var add = MethodBody(CodeOf(ActionsSource), "async Task AddFromBoxAsync");
        // 追问只对 closed 的 PR：open 必未合并（问也是白付配额），issue 不问（issues 端点的
        // closed 就是终局）——两道闸门逐道点名，少一道就把配额花在白问上。
        Assert.Contains("issue.Kind == IssueBookmarkKind.PullRequest", add);
        Assert.Contains("state == \"closed\"", add);
        // 追问走 pulls 端点那颗方法（GitHubClient.GetPullMergeAsync）——⛔ 自己拼第二条 HTTP
        Assert.Contains("GetPullMergeAsync", add);
        // fail-open 形：只有 Ok 且 merged 才改写 state——追问失败（NotFound/Unavailable）
        // 没有第二分支、没有 return：收藏照落、State 存 issues 端点原值（主体信息已到手）。
        Assert.Contains("merge.Status == IssueApiStatus.Ok && merge.Merged", add);
        // 追问在落库之前：改写过的 state 递进 AddIssueBookmarkAsync（先问后落——
        // 顺序反过来落的是没问过 merged 的旧值）。
        Assert.True(add.IndexOf("GetPullMergeAsync") < add.IndexOf("AddIssueBookmarkAsync"),
            "追问要在落库前——merged 改写进的是这拍的收藏行");
    }

    // ────────── 节 F（片321）：discussion 接线（GraphQL 单管・kind 徽标） ──────────

    [Fact]
    public void Manager_DiscussionDispatch_GraphQlSinglePipe_KindDecidesTheDoor()
    {
        var add = MethodBody(CodeOf(ActionsSource), "async Task AddFromBoxAsync");
        // 主查询按门分发：discussion 走 GraphQL 单管（discussions 没有 REST 端点——实测 404），
        // 其余（issue/PR）照旧 issues 端点——kind 以 URL 入口为准的钉子不动。
        Assert.Contains("issue.Kind == IssueBookmarkKind.Discussion", add);
        Assert.Contains("GetDiscussionAsync", add);
        Assert.Contains("GetIssueAsync", add);
        // 分发在落库之前：GraphQL 的答案也递进 AddIssueBookmarkAsync（先问后落——GraphQL 不是免检通道；
        // 六臂回执复用：NotFound/Ok/Unavailable 三态句子不因换门而换话）。
        Assert.True(add.IndexOf("GetDiscussionAsync") < add.IndexOf("AddIssueBookmarkAsync"),
            "discussion 也要先问 GitHub 再落库——先问后落的钉子不因 GraphQL 而松");
    }

    [Fact]
    public void Manager_KindBadge_NonPrimaryFamiliesMarked_IssueStaysUnmarked()
    {
        var row = MethodBody(CodeOf(ActionsSource), "private static FrameworkElement BuildRow");
        // kind 徽标（片321 起）：清单三族（issue/PR/讨论）视觉不可分的既有缺口诚实修——
        // 非主族标出身，两颗徽标键逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。
        Assert.Contains(Quoted("issue.kind.pr"), row);
        Assert.Contains(Quoted("issue.kind.discussion"), row);
        // 徽标只挂非主族：PR 与 Discussion 在判据里并列点名——issue 主族不标（主族默认，
        // 同 GitHub 自家 UI 的简化形），⛔ 倒过来给 issue 也造一颗键。
        Assert.Contains("IssueBookmarkKind.PullRequest || bookmark.Kind == IssueBookmarkKind.Discussion", row);
    }
}
