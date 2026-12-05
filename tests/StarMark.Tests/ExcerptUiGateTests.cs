#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片384·P-336 ㉗「摘抄关联」的词门。照 <c>ReadmeSnapshotUiGateTests</c> 的骨架：屏幕字只许
/// 住在<b>文案表</b>里。语料 [ItemCardViewModel, ItemCard.xaml, ItemCard.xaml.cs, ExcerptActions]
/// ＋<c>UiStrings</c> 表＋仓储面（IItemRepository/ItemRepository.Excerpts）＋迁移链
/// （MigrationRunner/Schema.sql）。
/// <para>节 A＝九颗键三语在表（入口一颗＋面八颗）；节 B＝卡片接线（菜单项・判据「全真入库行」
/// 钉死・handler 直呼 Helper・Helper 里判据复读）；节 C＝Helper 念法（WinRT 前台读剪贴板——
/// ⛔ 后台监听那条 Win32 管道・空/超线/重复三道闸・复制回先登记回声再写・双键删）；节 D＝
/// 仓储三腿住接口与 partial、SQL ⛔ 漏进 UI；节 E＝迁移链（v20 注册・版本号・Schema.sql 出生
/// DDL＋索引）＋上限钉；节 F＝对话框宿主（外部居中窗・dedupeKey・一次性界面）。</para>
/// <para>⚠ 读写/序/双键删除幂等/id 不复用的<b>身份级</b>断言由 <c>ExcerptTests</c> 在真库路径上钉
/// （片384・8 例）；本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class ExcerptUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string CardCs = "src/StarMark.UI/Controls/ItemCard.xaml.cs";
    private const string ActionsSource = "src/StarMark.UI/Helpers/ExcerptActions.cs";
    private const string InterfaceSource = "src/StarMark.Abstractions/IItemRepository.cs";
    private const string RepoSource = "src/StarMark.Data/ItemRepository.Excerpts.cs";
    private const string MigrationSource = "src/StarMark.Data/MigrationRunner.cs";
    private const string SchemaSource = "src/StarMark.Data/Schema.sql";

    /// <summary>节 A：入口一颗（走 LocText，换语言由 LocText 名单重贴）。</summary>
    private static readonly string[] MenuKeys =
    [
        "card.menu.excerpt",
    ];

    /// <summary>节 A：摘抄面八颗（标题/空清单/贴入/回执五颗——逐颗点名，计数型判据抓不到
    /// 「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FaceKeys =
    [
        "excerpt.list.title", "excerpt.list.empty", "excerpt.list.paste",
        "excerpt.list.added", "excerpt.list.duplicate", "excerpt.list.tooLong",
        "excerpt.list.clipboardEmpty", "excerpt.list.copied",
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
        => AssertThreeLanguages(MenuKeys.Concat(FaceKeys).ToArray());

    [Fact]
    public void Keys_FamilyUsesExcerptNamespace_MenuKeyStaysOnTheCard()
    {
        // 摘抄是条目的资料纵深：excerpt.* 键名不挂 card.*（将来详情页/命令面板复用同一面
        // 不必搬键名——vnote.*/readme.* 同款裁决）。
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
    public void Card_MenuItemWired_CanExcerptsAllowsAllRealRowsNotOnlyStars()
    {
        var xaml = ReadRepoFile(CardXaml);
        // 菜单项三件套：键、handler、判据绑定（BoolToVis 同研究队列那颗）
        Assert.Contains("Click=\"Menu_Excerpt\"", xaml);
        Assert.Contains("ViewModel.CanExcerpts, Mode=OneWay", xaml);

        var vm = CodeOf(CardVm);
        // 判据＝「所有真入库行」：Id>0 且非启动器模式，⛔ 限 star——书签/文件同样值得挂摘抄
        // （谱丑㉗原文「研究时复制的关键代码片段」，研究对象不只是 repo）。三段逐段点名：
        // 少一段就是放宽，多出 GitHubStar 那一段就是本片裁决被收回。
        var gate = MethodBody(vm, "public bool CanExcerpts");
        Assert.Contains("Id > 0", gate);
        Assert.Contains("!IsLauncherMode", gate);
        Assert.DoesNotContain("GitHubStar", gate);
    }

    [Fact]
    public void Card_HandlerCallsTheSelfContainedHelper_GuardRepeatedInside()
    {
        var cardCs = CodeOf(CardCs);
        // 自包含规矩：卡片十余处复用，走页面事件必有「某处菜单里有、点了没反应」——直呼 Helper
        Assert.Contains("ExcerptActions.ManageAsync(XamlRoot, vm)", cardCs);

        var actions = CodeOf(ActionsSource);
        // 入口多一条，判据不许少一道：Helper 里再问一次（将来的快捷键/命令面板入口的护栏）
        var guard = MethodBody(actions, "public static async Task ManageAsync");
        Assert.Contains("vm.Id <= 0", guard);
        Assert.Contains("IsLauncherMode", guard);
        // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：说一句「打不开」，库里的摘抄一根毫毛不动
        Assert.Contains("StarLog.Error", guard);
    }

    // ────────── 节 C：Helper 念法（贴入/复制回/删除） ──────────

    [Fact]
    public void Paste_ReadsWinrtClipboardByUserCommand_NotTheWatcherPipe()
    {
        var actions = CodeOf(ActionsSource);
        // WinRT 前台读（用户点「贴入」令读一次）：全仓第一颗 GetContent 读点——复制回/复制链接
        // 那三颗是写点，读与写不走同一条腿。
        Assert.Contains("Clipboard.GetContent()", actions);
        Assert.Contains("StandardDataFormats.Text", actions);
        Assert.Contains("GetTextAsync()", actions);
        // 分口径钉死（片390 改口）：贴入仍是用户令的 WinRT 前台读——watcher 管道（读帧/落历史）
        // ⛔ 出现在贴入法体。「自动摘抄」开关（片390·P-336 余刀落地）是另一件事：那条路收/放的是
        // watcher 上的臂（long），引用 ClipboardWatcher 正当——闸门收窄到贴入法体＝两条口径各守各的门。
        var pasteBody = MethodBody(actions, "async Task PasteFromClipboardAsync");
        Assert.DoesNotContain("ClipboardWatcher", pasteBody);
        Assert.DoesNotContain("ClipboardNative", pasteBody);
        // Win32 原生监听那两样在整份 Helper 里仍然一颗都不许有：开关路收臂不是自己开监听窗。
        Assert.DoesNotContain("AddClipboardFormatListener", actions);
        Assert.DoesNotContain("ClipboardNative", actions);
    }

    [Fact]
    public void Paste_Guards_EmptyTooLongDuplicate_BeforeTouchingTheStore()
    {
        var actions = CodeOf(ActionsSource);
        // 空文本＝说「剪贴板里没有」（⛔ 静默没反应）
        Assert.Contains(Quoted("excerpt.list.clipboardEmpty"), actions);
        // 超线拒收：判据与回执都念同一颗 ExcerptPolicy.MaxChars（两处都在——少一处就是上限
        // 与回执各说各话），⛔ 静默截断（用户以为存全了，翻出来只有半句）
        Assert.True(Count(actions, "ExcerptPolicy.MaxChars") >= 2, "上限判据与回执都得念 ExcerptPolicy.MaxChars");
        Assert.Contains(Quoted("excerpt.list.tooLong"), actions);
        // 重复段不另起一行：全清单 Any 判（Ordinal——存的就是原文）
        Assert.Contains("existing.Any", actions);
        Assert.Contains("e.Content == content", actions);
        Assert.Contains(Quoted("excerpt.list.duplicate"), actions);
    }

    [Fact]
    public void CopyBack_EchoRegisteredBeforeSetContent_Flushed_KeyQuoted()
    {
        var actions = CodeOf(ActionsSource);
        var body = MethodBody(actions, "async Task CopyBackAsync");
        // 先登记回声再写剪贴板（ItemCardActions 复制链接同款）：不登记的话，开着剪贴板历史时
        // 「复制回一次」会被自己再记一条。顺序不能反——写入是同步的，登记慢了就可能已被采集读到。
        var echoAt = body.IndexOf("App.NoteClipboardOwnWrite(excerpt.Content)", System.StringComparison.Ordinal);
        var setAt = body.IndexOf("Clipboard.SetContent", System.StringComparison.Ordinal);
        Assert.True(echoAt >= 0 && setAt >= 0 && echoAt < setAt, "回声登记必须在 SetContent 之前（顺序不能反）");
        // Flush 不省：用户点了「复制」就该在剪贴板里，不靠应用还活着
        Assert.Contains("Clipboard.Flush()", body);
        Assert.Contains(Quoted("excerpt.list.copied"), actions);
    }

    [Fact]
    public void Delete_GoesThroughTheBothKeysRepoLeg()
    {
        var actions = CodeOf(ActionsSource);
        // 双键删——只凭 id 删会把别的条目的同名段一起带走（防线的形状就在调用实参上）
        Assert.Contains("RemoveItemExcerptAsync(excerpt.ItemId, excerpt.Id", actions);
    }

    // ────────── 节 D：仓储三腿（接口＋partial），SQL ⛔ 漏进 UI ──────────

    [Fact]
    public void Repo_ThreeLegsLiveInInterfaceAndPartial_NoSqlLeakInUi()
    {
        var iface = CodeOf(InterfaceSource);
        Assert.Contains("Task<long> AddItemExcerptAsync", iface);
        Assert.Contains("Task<IReadOnlyList<ItemExcerpt>> GetItemExcerptsAsync", iface);
        Assert.Contains("Task<bool> RemoveItemExcerptAsync", iface);

        var repo = CodeOf(RepoSource);
        Assert.Contains("INSERT INTO item_excerpts", repo);
        // 清单序＝id 降序（新挂的在前）——仓储腿上钉住，防改成 created_at（调用方传的钟会同拍）
        Assert.Contains("ORDER BY id DESC", repo);
        // 双键删的形状在 SQL 上再钉一次
        Assert.Contains("DELETE FROM item_excerpts WHERE item_id = @itemId AND id = @excerptId", repo);

        // SQL 只住仓储层：UI 那份（抹注释后）里出现这张表的 DDL 就是越层
        var actions = CodeOf(ActionsSource);
        Assert.DoesNotContain("INSERT INTO item_excerpts", actions);
        Assert.DoesNotContain("DELETE FROM item_excerpts", actions);
    }

    // ────────── 节 E：迁移链（v20）＋上限钉 ──────────

    [Fact]
    public void Migration_V20Registered_VersionAdvanced_SchemaBirthsTheTableAndIndex()
    {
        var migration = CodeOf(MigrationSource);
        // 注册行与版本号：少写一步 v20，旧库升级就少这张表（EnsureSchema 之后第一条摘抄 SQL 就崩）。
        Assert.Contains("if (version < 20) MigrateV20(conn);", migration);
        // 片395·P-337 起 CurrentVersion＝22（ai_chat_turns・㉜「问答历史跨会话」的表）——
        // 货币值随发版走（v20 双轨断言不动）。
        Assert.Contains("public const int CurrentVersion = 22;", migration);

        // Schema.sql 出生 DDL 与 MigrateV20 两处正文同句（AUTOINCREMENT——id 删除后不复用，
        // 清单序靠它）＋(item_id, id DESC) 索引——新库走 Schema.sql、旧库走 MigrateV20，
        // 两处的口径必须是同一句。
        var schema = ReadRepoFile(SchemaSource);
        Assert.Contains("CREATE TABLE IF NOT EXISTS item_excerpts", schema);
        Assert.Contains("CREATE INDEX IF NOT EXISTS idx_item_excerpts_item", schema);
        var body = MethodBody(migration, "private static void MigrateV20");
        Assert.Contains("CREATE TABLE IF NOT EXISTS item_excerpts", body);
        Assert.Contains("AUTOINCREMENT", body);
        Assert.Contains("CREATE INDEX IF NOT EXISTS idx_item_excerpts_item", body);
    }

    [Fact]
    public void ExcerptPolicy_MaxCharsPinnedAtTenThousand()
    {
        // 10 000 字：摘抄是「关键代码片段」不是「整档搬运」——整篇 README 有离线快照（片381），
        // 整份代码有附件。这颗数是身份级裁决，挪动要先过账本。
        Assert.Equal(10_000, ExcerptPolicy.MaxChars);
    }

    // ────────── 节 F：对话框宿主（外部居中窗・dedupeKey・一次性界面） ──────────

    [Fact]
    public void Dialog_CenteredHost_DedupeKey_OneShotLocale()
    {
        var actions = CodeOf(ActionsSource);
        // 卡片发的弹窗一律外部居中窗（VersionNote/EditNote 先例）：按主题着色・可拖动・
        // dedupeKey 防重；⛔ ContentDialog（那是设置页上下文的宿主）。
        Assert.Contains("CenteredDialog.ShowContentAsync", actions);
        Assert.Contains("dedupeKey: \"excerpts:\"", actions);
        Assert.DoesNotContain("ContentDialog", actions);
        // 一次性界面 ⛔ Locale.Changed：开窗那一刻念成品字（关掉重开即新语言句），
        // 不碰 LocaleSubscriptionPair 分母。
        Assert.DoesNotContain("Locale.Changed", actions);
    }
}
