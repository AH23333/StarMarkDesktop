#nullable enable
using System;
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片357·P-311 第五刀（打标来源徽标）的词门。照 <c>RepoActivityUiGateTests</c> 的骨架：
/// 屏幕字只许住在文案表里、判据只许有一份、XAML 字全从绑定来。
/// <para>数据位＝<c>items.auto_tagged</c>（v15）：唯一置 1 者＝引擎写路径（<c>ApplyAutoTagsAsync</c>・
/// 与标签同事务・在 <c>TagItemsCoreAsync</c> 核心里按 <c>markAutoTagged</c> 置位），清 0＝一切手动
/// 标签写路径（编辑器 SetItemTagsAsync／chip 加 AddTagAsync／chip 摘 RemoveTagAsync／批量摘
/// UntagItemsAsync）——「动过一次就以用户为准」。同步 upsert 不碰这列（口径同 hidden/pinned）。</para>
/// <para>渲染 SELECT 第 21 号位八处齐带（Items 七处＋Search 一处）＋<c>MapItem</c> 防御式水合
/// （口径同 20 号位 release 信号）；⚠ 位的真库行为（置/清/免疫同步）由
/// <c>StarAutoTaggerTests</c> 与 <c>MigrationRunnerTests</c> 在真路径上钉，本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class AutoTagBadgeGateTests
{
    private const string CardVm = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string CardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string Runner = "src/StarMark.Data/MigrationRunner.cs";
    private const string Schema = "src/StarMark.Data/Schema.sql";
    private const string TagsSql = "src/StarMark.Data/ItemRepository.Tags.cs";
    private const string ItemsSql = "src/StarMark.Data/ItemRepository.Items.cs";
    private const string SearchSql = "src/StarMark.Data/ItemRepository.Search.cs";
    private const string Mapper = "src/StarMark.Data/ItemRepository.Activity.cs";

    /// <summary>徽标一族两颗键（逐颗点名——计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] BadgeKeys =
    [
        "card.badge.autoTag", "card.tip.autoTag",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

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

    // ────────── 节 A：键与卡面接线 ──────────

    [Fact]
    public void BadgeKeys_AreAllInTheTableInThreeLanguages()
        => AssertThreeLanguages(BadgeKeys);

    [Fact]
    public void Badge_AskedThroughTheCard_KeysNeverLiteralsInXaml()
    {
        var vm = CodeOf(CardVm);
        // 两颗键都从 VM 那两颗出口现取（卡片住在绑定行里，念的是当下语言）
        foreach (var key in BadgeKeys)
            Assert.Contains("\"" + key + "\"", vm);
        // XAML 里键与屏幕字都不许有（字全从绑定来）
        var xaml = ReadRepoFile(CardXaml);
        foreach (var key in BadgeKeys)
            Assert.DoesNotContain(key, xaml);
    }

    [Fact]
    public void Badge_ChipIsWiredInXaml_BindingsMatchViewModel()
    {
        var xaml = ReadRepoFile(CardXaml);
        // 那一枚徽标的三颗绑定：可见性、字、tooltip
        Assert.Contains("ViewModel.HasAutoTagBadge", xaml);
        Assert.Contains("ViewModel.AutoTagBadgeText", xaml);
        Assert.Contains("ViewModel.AutoTagBadgeTip", xaml);
    }

    [Fact]
    public void Badge_JudgedOnceFromTheItemColumn_NeverFromTombstones()
    {
        var vm = CodeOf(CardVm);
        // 判据只有一份：行上的来源位（v15 列）＋有标签才出面；写成两处就会分出两种「什么算自动打的」
        Assert.Contains("_item.AutoTagged && _item.Tags.Count > 0", vm);
        // 判据⛔ 抄墓碑表：墓碑只说「引擎打过」，用户清空后又手打的情况它分不出来——徽标会指鹿为马
        Assert.DoesNotContain("GetAutoTagTombstones", vm);
    }

    // ────────── 节 B：数据通路（列・迁移・渲染读） ──────────

    [Fact]
    public void Column_ShipsOnBothTracksBehindAColumnExistsGuard()
    {
        var runner = CodeOf(Runner);
        // 旧库轨：v15 迁移挂在链上，ALTER 只在列缺失时执行（幂等守卫：没有它第二次启动直接炸库）
        Assert.Contains("if (version < 15) MigrateV15(conn)", runner);
        var body = MethodBody(runner,
            "private static void MigrateV15(Microsoft.Data.Sqlite.SqliteConnection conn)");
        Assert.Contains("ColumnExists(conn, \"items\", \"auto_tagged\")", body);
        Assert.Contains("ALTER TABLE items ADD COLUMN auto_tagged INTEGER NOT NULL DEFAULT 0", body);
        // 新库轨：列随 Schema.sql 出生（两轨写同一句 DDL；空白归一后匹配——列对齐的空格数不是这条链要钉的）
        var schemaFlat = System.Text.RegularExpressions.Regex.Replace(ReadRepoFile(Schema), @"\s+", " ");
        Assert.Contains("auto_tagged INTEGER NOT NULL DEFAULT 0", schemaFlat);
    }

    [Fact]
    public void RenderingReads_CarryTheFlagColumn_DefensiveHydration()
    {
        // 渲染用的 SELECT（Items 八处＋Search 一处）都把第 21 号位带上：少一处，那一页的
        // 「自动」徽标就退回「没有」口径——同一颗仓两页念出两句话（分家）。
        // 片376·P-330 起 Items＝8：今日 star 摘要候选读（GetForgottenStarsAsync）也是渲染面。
        Assert.Equal(8, ReadRepoFile(ItemsSql).Split('\n').Count(l => l.Contains("i.auto_tagged")));
        Assert.Equal(1, ReadRepoFile(SearchSql).Split('\n').Count(l => l.Contains("i.auto_tagged")));
        // MapItem 防御式水合：没带第 21 列的读路径落 false 不炸（口径同 18/19/20 三列）
        var map = CodeOf(Mapper);
        Assert.Contains("reader.FieldCount > 21", map);
        Assert.Contains("AutoTagged = reader.FieldCount > 21", map);
    }

    // ────────── 节 C：写路径的置/清纪律（静态形状；真库行为在 StarAutoTaggerTests） ──────────

    [Fact]
    public void Writes_SetOnlyByTheEngineCore_ClearedByEveryManualPath()
    {
        var tags = CodeOf(TagsSql);
        // 置 1 只在核心里，且随 markAutoTagged 参数走（引擎路径 true／手动与规则路径 false——
        // 身份由开门接口说死，位跟着同一颗参数走就不会有第三种口径）
        var core = MethodBody(tags,
            "private async Task<TagItemsOutcome> TagItemsCoreAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct, bool logActivity, bool markAutoTagged)");
        Assert.Contains("markAutoTagged ? 1 : 0", core);
        // 手动路径各清各的位（同一事务）：编辑器保存、chip 加、chip 摘、批量清理单条目标签——四处同一句
        // 片380 起＝4：「清理单条目标签」（PruneSingleItemTagsAsync）也是手动路径——
        // 命中条目的标签被用户摘掉，来源位随之清 0，「自动」徽标不再冒充用户口径。
        Assert.Equal(4, Count(tags, "UPDATE items SET auto_tagged = 0 WHERE id = @id;"));
        Assert.Contains("auto_tagged = 0", MethodBody(tags,
            "public async Task<TagEditResult> SetItemTagsAsync(long itemId, IReadOnlyList<string> desired, CancellationToken ct = default)"));
        Assert.Contains("auto_tagged = 0", MethodBody(tags,
            "public async Task<bool> AddTagAsync(long itemId, string tagName, CancellationToken ct)"));
        Assert.Contains("auto_tagged = 0", MethodBody(tags,
            "public async Task<bool> RemoveTagAsync(long itemId, string tagName, CancellationToken ct)"));
        Assert.Contains("auto_tagged = 0", MethodBody(tags,
            "public async Task<IReadOnlyList<string>> PruneSingleItemTagsAsync(CancellationToken ct)"));
        // 批量摘：整批分块一句话（口径同核心的置位）
        var untag = MethodBody(tags,
            "public async Task<int> UntagItemsAsync(IReadOnlyList<ItemTagAssignment> removals, CancellationToken ct)");
        Assert.Contains("UPDATE items SET auto_tagged = 0 WHERE id IN", untag);
        Assert.Equal(1, Count(tags, "UPDATE items SET auto_tagged = 0 WHERE id IN"));
    }
}
