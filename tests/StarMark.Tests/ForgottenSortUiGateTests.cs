#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片368·P-325 第一刀（⑥「被遗忘的 star」·最久未打开排序）的接线门：
/// 排序下拉第 6 档 → <c>sort.forgotten</c>（NULL＝从未打开排最前）
/// → 打开路径埋点 <c>TouchOpenedAsync</c>（fire-and-forget）
/// → 浏览/搜索两腿 <c>forgotten</c> 同名臂同序。
/// 范式同 <see cref="ExchangeImportUiGateTests"/>（SourceGate 罩，测试工程 ⛔ 引用 StarMark.UI）。
/// </summary>
public sealed class ForgottenSortUiGateTests
{
    private const string MainWindowSearchCs = "src/StarMark.UI/MainWindow.Search.cs";
    private const string ItemCardActionsCs = "src/StarMark.UI/Helpers/ItemCardActions.cs";
    private const string ItemsRepoCs = "src/StarMark.Data/ItemRepository.Items.cs";
    private const string SearchRepoCs = "src/StarMark.Data/ItemRepository.Search.cs";

    // ────────── 节 A：词面三语 ──────────

    /// <summary>排序档一族 2 键（档名/tooltip），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "sort.forgotten",
        "sort.forgottenTip",
    ];

    [Fact]
    public void FamilyKeys_AllInTableInThreeLanguages_NoPlaceholders()
    {
        foreach (var key in FamilyKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
            // 下拉选项/tooltip 都不带占位：档名是短标签，混进 {0} 绑定层会把花括号原样上屏
            Assert.DoesNotContain("{0}", entry.Zh);
            Assert.DoesNotContain("{0}", entry.En);
            Assert.DoesNotContain("{0}", entry.Ja);
            // 英文列 ⛔ 混进汉字（「没翻」看着像翻了＝坑表 #526 那一族）
            Assert.Empty(Regex.Matches(entry.En, @"[\u4e00-\u9fff]"));
        }
    }

    // ────────── 节 B：排序下拉第 6 档接线 ──────────

    [Fact]
    public void SortOptions_HasForgottenArm_WithNamedTipKey()
    {
        var code = Code(ReadRepoFile(MainWindowSearchCs));
        // 档名键/排序键配对：显示文字与数据层键不许分岔（I18nWiringGate 的对账门兜另一头）
        Assert.Contains("\"sort.forgotten\", \"forgotten\"", code);
        // tipKey 必须具名实参——这一族第 2 位是普通字符串（排序键），按位置认字面量迟早把 "forgotten" 当键查表
        Assert.Contains("LocOption.T(\"sort.forgotten\", \"forgotten\", tipKey: \"sort.forgottenTip\")", code);
    }

    // ────────── 节 C：打开路径埋点形状（fire-and-forget・不炸开条目） ──────────

    [Fact]
    public void OpenPath_TouchesLastOpened_BeforeLaunch_FailuresCollected()
    {
        var code = Code(ReadRepoFile(ItemCardActionsCs));
        // 真 URI 臂才有埋点：剪贴板（复制回剪贴板）/板（请回画布）不是「打开外部目标」的访问
        var arm = Between(code, "if (!string.IsNullOrEmpty(item.Uri))", "ReportOpenFailure(item.Id, await LauncherEx.TryOpenDetailedAsync(item.Uri));");
        Assert.Contains("_ = repo.TouchOpenedAsync(item.Id, DateTimeOffset.UtcNow.ToUnixTimeSeconds()", arm);
        // fire-and-forget 必须配 catch 收编——埋点失败炸开条目＝本末倒置
        Assert.Contains("catch (Exception touchEx)", arm);
        Assert.Contains("StarLog.Warn", arm);
    }

    // ────────── 节 D：浏览/搜索两腿同名臂同序 ──────────

    [Fact]
    public void BothLegs_HaveForgottenArm_WithSameCoalesceShape()
    {
        var browse = Code(ReadRepoFile(ItemsRepoCs));
        var search = Code(ReadRepoFile(SearchRepoCs));
        // 两腿都认 forgotten（缺一边＝那一腿静默落默认档，同档不同序）
        Assert.Contains("\"forgotten\"", browse);
        Assert.Contains("\"forgotten\"", search);
        // NULL 归 0 的口径同一句：COALESCE(i.last_opened_at, 0) ASC——「从未打开」在两腿都是最前
        Assert.Contains("COALESCE(i.last_opened_at, 0) ASC", browse);
        Assert.Contains("COALESCE(i.last_opened_at, 0) ASC", search);
        // 浏览腿置顶永远最前（与其余档 pinned DESC 口径一致）
        Assert.Contains("\"forgotten\" => \"i.pinned DESC, COALESCE(i.last_opened_at, 0) ASC, i.updated_at ASC\"", browse);
    }

    // ────────── 节 E：键恰问一次 ──────────

    [Fact]
    public void FamilyKeys_AskedExactlyOnce_InUiSide()
    {
        var code = Code(ReadRepoFile(MainWindowSearchCs));
        foreach (var key in FamilyKeys)
        {
            Assert.Single(Regex.Matches(code, "\"" + key + "\""));
            Assert.Single(UiStrings.All, e => e.Key == key);
        }    }
}
