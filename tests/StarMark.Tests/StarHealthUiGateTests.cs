#nullable enable
using System;
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片298·P-309 第二刀（界面出面）的词门：巡检分型徽标（条目卡标题行那一枚）与
/// 设置页「GitHub Star 巡检」那一卡的屏幕字只许住在<b>文案表</b>里——照
/// <c>ClipboardDropWordGateTests</c> 的骨架，同一颗范式的下一位住户。
/// <para>两节：<b>节 A</b>＝条目卡徽标那一族 6 颗（三档签＋归档 tooltip＋两颗确证失联 tooltip），
/// 语料 [ItemCardViewModel, ItemCard.xaml]；<b>节 B</b>＝设置页巡检卡那一族 4 颗
/// （卡名＋四桶读数＋确认框正文＋删完回执），语料 [SettingsPageViewModel.StarHealth, SettingsPage.xaml]。</para>
/// <para>⚠ 徽标那三档的<b>身份级</b>断言（哪一档说话、Alive/Unknown 闭嘴）由
/// <c>StarHealthAuditTests</c> 在真库路径上钉；本档钉词表与接线这一侧。
/// ⚠ 数失败的句子<b>刻意复用</b>失联书签卡的 <c>staleCountFailed</c>（同一句话、同一语义，
/// 分家就是两颗各自会改坏的口径）——节 B 反向钉死这颗复用：巡检族⛔ 另立 CountFailed。</para>
/// <para><b>节 C</b>（片353·P-309 第三刀）：主窗健康过滤卡＋改名浮面。健康下拉五档的
/// 身份是 <c>StarHealth</c> 枚举值（「全部」无身份＝不过滤），三档 tier 名<b>刻意复用</b>
/// 徽标那三颗 <c>card.health.*</c>——节 C 反向钉死这颗复用：下拉族⛔ 另立 tier 键。
/// SQL 闸门（type='githubstar'）与「同号书签挡在闸外」的真库行为由
/// <c>ItemRepositoryTests</c> 钉；改名活动的入账/显示映射由 <c>StarHealthAuditTests</c> 钉。</para>
/// <para><b>节 D</b>（片358·P-309 第五刀·软删除㉞）：「留作纪念」那一键。词门三道：新键 6 颗三语；
/// XAML 双键接线（纪念键在前、清除键殿后，同一可见性判据）；纪律门——「先留着」<b>刻意复用</b>
/// <c>cleanRowsKeep</c>（反向钉另立），类型翻转而非新列（schema 里⛔ 出现 memorial），仓储类型值
/// 经参数（⛔ SQL 字面量）。软删除的真库行为（翻型保行/出域/复活全链）由
/// <c>StarHealthAuditTests</c> 节「软删除㉞」钉。</para>
/// </summary>
public sealed class StarHealthUiGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string SettingsVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.StarHealth.cs";
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";

    /// <summary>节 A：徽标一族 6 颗，逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] CardKeys =
    [
        "card.health.archived", "card.health.unstarred", "card.health.dead",
        "card.tip.healthArchived", "card.tip.staleUnstarred", "card.tip.staleDead",
    ];

    /// <summary>节 B：设置页巡检卡一族 4 颗。</summary>
    private static readonly string[] SettingsKeys =
    [
        "settings.extend.starHealthTitle", "settings.extend.starHealthCount",
        "settings.extend.starHealthCleanBody", "settings.extend.starHealthClearedBody",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string XamlOf(string rel) => ReadRepoFile(rel);

    // ────────── 节 A：条目卡徽标 ──────────

    [Fact]
    public void CardBadgeKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in CardKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    [Fact]
    public void CardBadge_AskedOnlyThroughTheViewModelSwitch_NotInlineAnywhere()
    {
        var vm = CodeOf(CardVm);
        // 三档签与两颗确证 tooltip 都从 StaleTip/HealthBadgeText/HealthBadgeTip 那三颗出口现取——
        // 徽标可见性判据只有一份（HasHealthBadge），Alive/Unknown 永不取词。
        foreach (var key in CardKeys)
            Assert.Contains(Quoted(key), vm);
        // 徽标三档的门：说得出事的三档才出（Alive/Unknown 闭嘴）——写成 if 链就会漏掉一档。
        Assert.Contains("Health is StarHealth.Archived or StarHealth.Unstarred or StarHealth.Dead", vm);
        // XAML 里一颗屏幕字都不许有（字全从绑定来）；键也不许散进 XAML。
        var xaml = XamlOf(CardXaml);
        foreach (var key in CardKeys)
            Assert.DoesNotContain(key, xaml);
    }

    [Fact]
    public void CardBadge_ChipIsWiredInXaml_BindingsMatchViewModel()
    {
        var xaml = XamlOf(CardXaml);
        // 那一枚签的三颗绑定：可见性、字、tooltip（归档档才有——失联两档由整卡 tooltip 说成因）
        Assert.Contains("ViewModel.HasHealthBadge", xaml);
        Assert.Contains("ViewModel.HealthBadgeText", xaml);
        Assert.Contains("ViewModel.HealthBadgeTip", xaml);
        // 徽标读的是 Item.Health（巡检落库列），不是 extra_json 的第二份解析
        Assert.Contains("public StarHealth Health => _item.Health", CodeOf(CardVm));
    }

    // ────────── 节 B：设置页巡检卡 ──────────

    [Fact]
    public void SettingsCardKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in SettingsKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    [Fact]
    public void SettingsCard_XamlWiring_BindingsMatchViewModel()
    {
        var xaml = XamlOf(SettingsXaml);
        // 卡名走 i18n:LocText.Key；读数/按钮可见性/一键各归各的绑定，⛔ 在 XAML 里写死任何读数
        Assert.Contains("i18n:LocText.Key=\"settings.extend.starHealthTitle\"", xaml);
        Assert.Contains("ViewModel.HasStarHealthNotice", xaml);
        Assert.Contains("ViewModel.CleanStarHealthCommand", xaml);
        Assert.Contains("ViewModel.HasProbedStaleStars", xaml);
        // 按钮字复用失联书签卡那颗（同一动作、同一句话）：三卡共用，⛔ 另立
        Assert.Contains("i18n:LocText.Key=\"settings.extend.cleanMissing\"", xaml);
    }

    [Fact]
    public void SettingsCard_ViewModelAsksTheKeys_CountFailedIsReusedNotDuplicated()
    {
        var vm = CodeOf(SettingsVm);
        foreach (var key in new[] { "settings.extend.starHealthCount", "settings.extend.starHealthCleanBody", "settings.extend.starHealthClearedBody" })
            Assert.Contains(Quoted(key), vm);
        // 数失败的句子复用书签卡那颗：同一句话、同一语义。反向钉——巡检族另立 CountFailed 就是分家。
        Assert.Contains(Quoted("settings.extend.staleCountFailed"), vm);
        Assert.False(UiStrings.All.Any(e => e.Key == "settings.extend.starHealthCountFailed"),
            "数失败那颗刻意复用 staleCountFailed，巡检族⛔ 另立一颗");
        // 一键清只动探针确证的行（待探明不掺）：按钮可见性与删除口径同一份判据
        Assert.Contains("counts.Unstarred + counts.Dead > 0", vm);
        // 进设置页现读（fire-and-forget，不挡页面出来）——主 VM 挂的那一拍
        Assert.Contains("_ = RefreshStarHealthAsync();", CodeOf("src/StarMark.UI/ViewModels/SettingsPageViewModel.cs"));
    }

    [Fact]
    public void SettingsCard_StatusLine_IsAppliedThroughTheSetMessageDoor()
    {
        // 片298 落卡时漏的半截（片324 修）：XAML 里那行 x:Name 有了、可见性绑了，
        // 却没有任何人把 VM 那句「键＋读数」贴上去——状态行从片298 起就没上过屏。
        // 这里钉死那条门：VM 交键＋读数，必须过 LocText.SetMessage（换语言重贴也在那条门里），
        // ⛔ 绑成品串，也⛔ 只有 x:Name 没人贴。
        var codeBehind = Code(ReadRepoFile("src/StarMark.UI/Views/SettingsPage.xaml.cs"));
        Assert.Contains("LocText.SetMessage(StarHealthStatusText, ViewModel.StarHealthStatus)", codeBehind);
    }

    // ────────── 节 C（片353·P-309 第三刀）：主窗健康过滤卡＋改名浮面 ──────────

    private const string MainXaml = "src/StarMark.UI/MainWindow.xaml";
    private const string MainSearch = "src/StarMark.UI/MainWindow.Search.cs";
    private const string MainVm = "src/StarMark.UI/ViewModels/MainViewModel.cs";
    private const string TreeVm = "src/StarMark.UI/ViewModels/FolderTreePageViewModel.cs";
    private const string ItemsCs = "src/StarMark.Data/ItemRepository.Items.cs";
    private const string AuditorCs = "src/StarMark.Core/Sync/StarHealthAuditor.cs";
    private const string ActivityVm = "src/StarMark.UI/ViewModels/ActivityItemViewModel.cs";

    [Fact]
    public void HealthFilterKeys_ExistInThreeLanguages_TierNamesReuseTheCardKeys()
    {
        // 健康下拉一族 4 颗新键：占位（「健康：全部」）、存活档、tooltip、AutomationName
        foreach (var key in new[] { "health.filter.all", "health.filter.alive", "health.filter.tip", "top.healthFilterLabel" })
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
        // 三档 tier 名刻意复用徽标那三颗（同一档、同一句话）：下拉族另立 tier 键就是分家。
        foreach (var banned in new[] { "health.filter.archived", "health.filter.unstarred", "health.filter.dead" })
            Assert.False(UiStrings.All.Any(e => e.Key == banned), banned + " 不许另立——复用 card.health.* 那三颗");
    }

    [Fact]
    public void HealthFilter_ComboIsWiredInTheToolbar_OptionsCarryEnumIdentity()
    {
        var xaml = XamlOf(MainXaml);
        // 工具栏那颗下拉的六件套：名、占位、提示、模板（数据项＋模板——闭着的格子换语言才轮得到重贴）、
        // OneTime 数据源、选择事件；SelectedIndex=0 照 SortCombo（初始就落在「全部」）。
        Assert.Contains("x:Name=\"HealthCombo\"", xaml);
        Assert.Contains("i18n:LocText.PlaceholderKey=\"health.filter.all\"", xaml);
        Assert.Contains("i18n:LocText.ToolTipKey=\"health.filter.tip\"", xaml);
        Assert.Contains("i18n:LocText.NameKey=\"top.healthFilterLabel\"", xaml);
        Assert.Contains("ItemsSource=\"{x:Bind HealthOptions, Mode=OneTime}\"", xaml);
        Assert.Contains("ItemTemplate=\"{StaticResource LocOptionTemplate}\"", xaml);
        Assert.Contains("SelectionChanged=\"HealthCombo_SelectionChanged\"", xaml);

        var search = CodeOf(MainSearch);
        // 五档全点名：全部（无身份）＋存活＋复用徽标键的三档——「全部」那行没有 Value＝不过滤。
        foreach (var key in new[] { "health.filter.all", "health.filter.alive", "card.health.archived", "card.health.unstarred", "card.health.dead" })
            Assert.Contains(Quoted(key), search);
        // 身份是枚举值（装箱进 Value），⛔ 显示文字当身份；Unknown 不进选项——「还没探」不是可浏览的档
        Assert.Contains("LocOption.T(\"health.filter.alive\", StarHealth.Alive)", search);
        Assert.DoesNotContain("StarHealth.Unknown", search);
        // 选中即下推：过 null 守卫（XAML 解析期先于 ViewModel 赋值跑进来），模式匹配取枚举身份
        Assert.Contains("if (ViewModel is null) return;", search);
        Assert.Contains("HealthCombo.SelectedItem is LocOption { Value: StarHealth h } ? h : null", search);
        // 来源切到本地文件时禁用（同语言下拉那颗开关）：health 是 star 的维度
        Assert.Contains("HealthCombo.IsEnabled = tag != \"file\";", search);
    }

    [Fact]
    public void HealthFilter_BrowseChainSubscribesAndAsksMain_WithStarGateInSql()
    {
        // 主 VM 那份全局态：语言段的平行件（observable 状态＋变化事件），null＝不过滤
        var mainVm = CodeOf(MainVm);
        Assert.Contains("private StarHealth? _currentHealthFilter", mainVm);
        Assert.Contains("public event Action? HealthFilterChanged", mainVm);
        // 文件夹页订阅（ctor）＋ BrowseFilter 递值——浏览链的唯一消费臂（搜索页浏览腿不带，同语言）
        var treeVm = CodeOf(TreeVm);
        Assert.Contains("Main.HealthFilterChanged += OnHealthFilterChanged;", treeVm);
        Assert.Contains("HealthFilter = Main.CurrentHealthFilter,", treeVm);
        // SQL 闸门：type='githubstar' 挡同号非 star 行；枚举经参数落库（⛔ SQL 字面量）
        var items = CodeOf(ItemsCs);
        Assert.Contains("\"(i.type = 'githubstar' AND i.health = @health)\"", items);
        Assert.Contains("(int)filter.HealthFilter.Value", items);
    }

    [Fact]
    public void RenameSurfacing_AuditorWritesTheActivityRow_DisplayMapsItNeutral()
    {
        // 改名侦测入活动流（照 ReleaseSeen 先例）：引擎侧照日志多写一行活动
        var auditor = CodeOf(AuditorCs);
        Assert.Contains("ActivityKind.RepoRenamed", auditor);
        Assert.Contains("await _repository.LogActivityAsync(", auditor);
        // 显示侧两臂都点名：三色归类仍在行模型（本页面的职务）；
        // 事件名那臂片378 起搬进 ActivityKindText（映射唯一主人——周报与活动页念同一批事件名），
        // RepoRenamed 显式交键不落兜底，指针跟着指新家
        var activityVm = CodeOf(ActivityVm);
        Assert.Contains("ActivityKind.RepoRenamed => ActivityChange.Neutral", activityVm);
        var kindText = Code(ReadRepoFile("src/StarMark.Abstractions/I18n/ActivityKindText.cs"));
        Assert.Contains("ActivityKind.RepoRenamed => LocMessage.Of(\"activity.kind.repoRenamed\")", kindText);
        // 事件名那颗键三语都在
        Assert.True(UiStrings.TryGet("activity.kind.repoRenamed", out var entry), "表里没有 activity.kind.repoRenamed");
        Assert.False(string.IsNullOrWhiteSpace(entry.Zh), "activity.kind.repoRenamed 的中文列是空的");
        Assert.False(string.IsNullOrWhiteSpace(entry.En), "activity.kind.repoRenamed 的英文列是空的");
        Assert.False(string.IsNullOrWhiteSpace(entry.Ja), "activity.kind.repoRenamed 的日文列是空的");
    }

    // ────────── 节 D（片358·P-309 第五刀·软删除㉞）：「留作纪念」那一键 ──────────

    private const string HealthRepo = "src/StarMark.Data/ItemRepository.Health.cs";
    private const string ModelCs = "src/StarMark.Abstractions/ItemModel.cs";
    private const string SchemaSql = "src/StarMark.Data/Schema.sql";

    /// <summary>节 D：软删除一族 6 颗（按钮词＋确认框标题/正文/行动键＋回执标题/正文），逐颗点名。</summary>
    private static readonly string[] SoftDeleteKeys =
    [
        "settings.extend.starHealthSoftDelete", "settings.extend.starHealthSoftDeleteTitle",
        "settings.extend.starHealthSoftDeleteBody", "settings.extend.starHealthSoftDeleteGo",
        "settings.extend.starHealthSoftDeletedTitle", "settings.extend.starHealthSoftDeletedBody",
    ];

    [Fact]
    public void SoftDeleteKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in SoftDeleteKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    [Fact]
    public void SoftDelete_TwoButtonsWiredInXaml_SoftDeleteLeadsTheRow()
    {
        var xaml = XamlOf(SettingsXaml);
        // 「留作纪念」在前、「清掉这些行」殿后（软删除是更保守的那条路，排前不怂恿直删）；
        // 两键同一可见性判据（都有可处置的已探明失联行才出面）
        Assert.Contains("i18n:LocText.Key=\"settings.extend.starHealthSoftDelete\"", xaml);
        Assert.Contains("ViewModel.SoftDeleteStarHealthCommand", xaml);
        Assert.Contains("ViewModel.CleanStarHealthCommand", xaml);
        Assert.Contains("i18n:LocText.Key=\"settings.extend.cleanMissing\"", xaml);
        Assert.Contains("ViewModel.HasProbedStaleStars", xaml);
        // 三列 Grid（读数行 + 纪念键 + 清除键）：软删除那颗绑 Grid.Column="1"
        Assert.Contains("ColumnDefinitions=\"*,Auto,Auto\"", xaml);
        Assert.Contains("Grid.Column=\"1\" i18n:LocText.Key=\"settings.extend.starHealthSoftDelete\"", xaml);
    }

    [Fact]
    public void SoftDelete_ViewModelAsksTheKeys_KeepKeyIsReusedNotDuplicated()
    {
        var vm = CodeOf(SettingsVm);
        // 确认框四颗＋回执两颗都从 VM 现取（按钮词那颗走 XAML 的 LocText.Key，不进 VM）
        foreach (var key in new[]
                 {
                     "settings.extend.starHealthSoftDeleteTitle", "settings.extend.starHealthSoftDeleteBody",
                     "settings.extend.starHealthSoftDeleteGo", "settings.extend.starHealthSoftDeletedTitle",
                     "settings.extend.starHealthSoftDeletedBody",
                 })
            Assert.Contains(Quoted(key), vm);
        // 「先留着」刻意复用清除键那颗（同一句话、同一语义）：反向钉——软删除族⛔ 另立 Keep。
        Assert.Contains(Quoted("settings.local.cleanRowsKeep"), vm);
        Assert.False(UiStrings.All.Any(e => e.Key == "settings.extend.starHealthSoftDeleteKeep"),
            "「先留着」那颗刻意复用 cleanRowsKeep，软删除族⛔ 另立一颗");
        // 确认框去重键与仓储调用面各归各：与清除键同一编排（先报条数再确认、转完重数）
        Assert.Contains("dedupeKey: \"softdelete-star-health\"", vm);
        Assert.Contains("await repo.SoftDeleteProbedStaleStarsAsync(CancellationToken.None)", vm);
        // 取材判据与清除键同一份：只动探针确证的行（待探明不掺）
        Assert.Contains("counts.Unstarred + counts.Dead", vm);
    }

    [Fact]
    public void SoftDelete_TypeFlipNotANewColumn_ScopeGuardsInSql()
    {
        // 枚举追加在固定号位（只许追加⛔ 重排），⛔ 手动创建写进 XML doc——复活链靠 conflict 臂翻回
        // （XML doc 不在 Code() 的口径里——它剥注释——这里读原文钉那两粒字）
        var modelRaw = ReadRepoFile(ModelCs);
        Assert.Contains("StarMemorial = 7", CodeOf(ModelCs));
        Assert.Contains("⛔ 手动创建", modelRaw);
        // 仓储：类型值经参数进去（枚举唯一出处），⛔ SQL 字面量；作用域自卫三件套齐全
        var repo = CodeOf(HealthRepo);
        Assert.Contains("ItemType.StarMemorial.ToString().ToLowerInvariant()", repo);
        Assert.DoesNotContain("'starmemorial'", repo);
        Assert.Contains("WHERE source = 'github' AND type = 'githubstar'", repo);
        Assert.Contains("AND stale = 1 AND health IN (@unstarred, @dead)", repo);
        // 零迁移刀：软删除不进 schema——类型翻转就是全部，新列/新表都是走样
        Assert.DoesNotContain("memorial", XamlOf(SchemaSql));
    }

    private static string Quoted(string text) => "\"" + text + "\"";
}
