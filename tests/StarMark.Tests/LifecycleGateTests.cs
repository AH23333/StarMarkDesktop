#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片371·P-327 第一刀（㉚「生命周期状态机」）的接线门：
/// 「标记为」子菜单（五项）→ <c>SetLifecycleAsync</c>（值域白名单在写面收口）
/// → 条目卡第四枚徽标（档名词唯一主人＝词表四键，菜单项与徽标同词）
/// → <c>lifecycle</c> 列（v17）随 Schema.sql 与 MigrateV17 双轨出生。
/// 范式同 <see cref="ForgottenSortUiGateTests"/>（SourceGate 罩，测试工程 ⛔ 引用 StarMark.UI）。
/// </summary>
public sealed class LifecycleGateTests
{
    private const string ItemCardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string ItemCardXamlCs = "src/StarMark.UI/Controls/ItemCard.xaml.cs";
    private const string ViewModelCs = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string ActionsCs = "src/StarMark.UI/Helpers/ItemCardActions.cs";
    private const string ItemsRepoCs = "src/StarMark.Data/ItemRepository.Items.cs";
    private const string SchemaSql = "src/StarMark.Data/Schema.sql";
    private const string RunnerCs = "src/StarMark.Data/MigrationRunner.cs";

    // ────────── 节 A：词面三语（菜单题词＋四值档名＋清除，逐颗点名） ──────────

    private static readonly string[] FamilyKeys =
    [
        "lifecycle.mark",
        "lifecycle.studied",
        "lifecycle.using",
        "lifecycle.archived",
        "lifecycle.dropped",
        "lifecycle.clear",
    ];

    [Fact]
    public void FamilyKeys_AllInTableInThreeLanguages_NoPlaceholders_NoHanInEnglish()
    {
        foreach (var key in FamilyKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
            // 菜单项/徽标都是短标签：混进 {0} 绑定层会把花括号原样上屏
            Assert.DoesNotContain("{0}", entry.Zh);
            Assert.DoesNotContain("{0}", entry.En);
            Assert.DoesNotContain("{0}", entry.Ja);
            // 英文列 ⛔ 混进汉字（「没翻」看着像翻了＝坑表 #526 那一族）
            Assert.Empty(Regex.Matches(entry.En, @"[\u4e00-\u9fff]"));
        }
    }

    // ────────── 节 B：值域白名单冻结（四值只许追加，⛔ 改名重排） ──────────

    [Fact]
    public void LifecycleState_FourValues_Frozen_VoidOutsideWhitelist()
    {
        Assert.Equal(new[] { "studied", "using", "archived", "dropped" }, LifecycleState.All);
        Assert.True(LifecycleState.IsValid("studied"));
        Assert.True(LifecycleState.IsValid("using"));
        Assert.True(LifecycleState.IsValid("archived"));
        Assert.True(LifecycleState.IsValid("dropped"));
        // 白名单外/null/空一律 false——写面据此清 NULL，防脏值入库后徽标/过滤两头指鹿为马
        Assert.False(LifecycleState.IsValid("zombie"));
        Assert.False(LifecycleState.IsValid(""));
        Assert.False(LifecycleState.IsValid(null));
    }

    // ────────── 节 C：菜单五项接线（Click 全挂着・显隐判据同置顶档） ──────────

    [Fact]
    public void ContextMenu_MarkSubmenu_FiveItemsAllWired()
    {
        var xaml = ReadRepoFile(ItemCardXaml);
        // 子菜单题词＋四值项＋清除项，键逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）
        Assert.Contains("local:LocText.Key=\"lifecycle.mark\"", xaml);
        Assert.Contains("local:LocText.Key=\"lifecycle.studied\" Click=\"Menu_LifecycleStudied\"", xaml);
        Assert.Contains("local:LocText.Key=\"lifecycle.using\" Click=\"Menu_LifecycleUsing\"", xaml);
        Assert.Contains("local:LocText.Key=\"lifecycle.archived\" Click=\"Menu_LifecycleArchived\"", xaml);
        Assert.Contains("local:LocText.Key=\"lifecycle.dropped\" Click=\"Menu_LifecycleDropped\"", xaml);
        Assert.Contains("local:LocText.Key=\"lifecycle.clear\" Click=\"Menu_LifecycleClear\"", xaml);
        // 显隐判据＝ShowsLibraryActions（真入库行，同置顶/笔记档）——虚拟行（热榜/RSS/画板）不能标
        Assert.Contains("MenuFlyoutSubItem local:LocText.Key=\"lifecycle.mark\"", xaml);

        // handler 侧：五项都进 ItemCardActions.SetLifecycleAsync（值只从 LifecycleState 常量来，⛔ 裸串）
        var code = Code(ReadRepoFile(ItemCardXamlCs));
        Assert.Contains("LifecycleState.Studied", code);
        Assert.Contains("LifecycleState.Using", code);
        Assert.Contains("LifecycleState.Archived", code);
        Assert.Contains("LifecycleState.Dropped", code);
        Assert.Contains("SetLifecycleAsync(vm, null)", code);   // 清除项：null＝回「全新」缺省
    }

    // ────────── 节 D：徽标接线（第四枚・四值词与菜单项同一批键） ──────────

    [Fact]
    public void Badge_WiredThroughViewModel_UsesSameKeysAsMenu()
    {
        var xaml = ReadRepoFile(ItemCardXaml);
        Assert.Contains("ViewModel.HasLifecycleBadge, Mode=OneWay", xaml);
        Assert.Contains("ViewModel.LifecycleBadgeText, Mode=OneWay", xaml);

        // 徽标字＝档名词唯一主人在词表四键（与菜单项同词）；写后即时出/收（ApplyLifecycle 触发刷新）
        var vm = Code(ReadRepoFile(ViewModelCs));
        foreach (var key in new[] { "lifecycle.studied", "lifecycle.using", "lifecycle.archived", "lifecycle.dropped" })
            Assert.Contains("Locale.T(\"" + key + "\")", vm);
        Assert.Contains("public void ApplyLifecycle(string? lifecycle)", vm);
        Assert.Contains("OnPropertyChanged(nameof(HasLifecycleBadge))", vm);
    }

    // ────────── 节 E：写面形状（白名单收口・P-40 假反馈防线・活动归交互路径） ──────────

    [Fact]
    public void WriteFace_WhitelistInside_NoUpdatedAtNoActivityInside()
    {
        var code = Code(ReadRepoFile(ItemsRepoCs));
        var body = MethodBody(code, "public async Task<bool> SetLifecycleAsync(long id, string? lifecycle, CancellationToken ct = default)");
        // 白名单在写面收口（LifecycleState.IsValid）＋清态与非法值同臂
        Assert.Contains("LifecycleState.IsValid(lifecycle)", body);
        // 只刷这一列：不碰 updated_at・不记活动（仓储只管状态，事件归交互路径）
        Assert.DoesNotContain("updated_at", body);
        Assert.DoesNotContain("LogActivity", body);
        // P-40 防线：回传行是否真被改到（行刚被同步删掉＝false）
        Assert.Contains("ExecuteNonQueryAsync(ct) > 0", body);

        // 动作面：活动 ItemModify 由交互路径记（口径同改笔记/标签）＋徽标即时反馈
        var actions = Code(ReadRepoFile(ActionsCs));
        var arm = MethodBody(actions, "public static async Task SetLifecycleAsync(ItemCardViewModel vm, string? lifecycle)");
        Assert.Contains("LogModify(vm)", arm);
        Assert.Contains("vm.ApplyLifecycle(lifecycle)", arm);
        Assert.Contains("StateWriteNotice.RowGone", arm);   // 行没了不给假反馈（口径同置顶）
    }

    // ────────── 节 F：v17 双轨（Schema.sql 建表尾＋MigrateV17 ColumnExists 幂等守卫） ──────────

    [Fact]
    public void V17ShipsOnBothTracks_BehindAColumnExistsGuard()
    {
        var schema = ReadRepoFile(SchemaSql);
        Assert.Contains("lifecycle       TEXT", schema);   // 建表尾带列（新库轨道）

        var runner = Code(ReadRepoFile(RunnerCs));
        Assert.Contains("public const int CurrentVersion = 17", runner);
        Assert.Contains("if (version < 17) MigrateV17(conn)", runner);   // 调度行（退库轨道）
        var body = MethodBody(runner, "private static void MigrateV17(Microsoft.Data.Sqlite.SqliteConnection conn)");
        Assert.Contains("ColumnExists(conn, \"items\", \"lifecycle\")", body);   // 幂等守卫：没它第二次启动直接炸库
        Assert.Contains("ALTER TABLE items ADD COLUMN lifecycle TEXT", body);
    }
}
