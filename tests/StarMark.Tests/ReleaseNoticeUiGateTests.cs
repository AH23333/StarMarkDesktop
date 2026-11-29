#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片306·P-313 第三刀（③变化提醒·通知半刀）的接线门：
/// 观察器（Core 零 UI）整轮聚合发 <c>NewReleasesSeen</c> 标题清单 → App 挂线转主线程 →
/// 主窗全局通知栏（<see cref="MainWindow.ShowReleaseNotice"/> 薄包装）；
/// 单发念得出是哪颗 repo、多发只报颗数——范式同 <see cref="ItemResearchUiGateTests"/>（片303 的入口门）。
/// </summary>
public sealed class ReleaseNoticeUiGateTests
{
    private const string AppXamlCs = "src/StarMark.UI/App.xaml.cs";
    private const string MainWindowStatusPath = "src/StarMark.UI/MainWindow.Status.cs";
    private const string AuditorPath = "src/StarMark.Core/Sync/ReleaseAuditor.cs";

    /// <summary>release 通知一族 2 键（单发/多发），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "release.notice.single",
        "release.notice.multi",
    ];

    // ────────── 节 A：词面三语 ──────────

    [Fact]
    public void FamilyKeys_AllInTableInThreeLanguages_WithPlaceholders()
    {
        foreach (var key in FamilyKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
            Assert.NotEqual(entry.Zh, entry.Ja);
            Assert.NotEqual(entry.Zh, entry.En);
            // 带颗数/名字的句子三语都要有 {0}：缺了＝念出来只剩前半句
            Assert.Contains("{0}", entry.Zh);
            Assert.Contains("{0}", entry.En);
            Assert.Contains("{0}", entry.Ja);
            // 英文列 ⛔ 混进汉字（「没翻」看着像翻了＝坑表 #526 那一族）
            Assert.Empty(Regex.Matches(entry.En, @"[\u4e00-\u9fff]"));
        }
    }

    // ────────── 节 B：观察器只交清单，不念句子 ──────────

    [Fact]
    public void Auditor_RaisesTitleList_OnceAfterTheWholeRun()
    {
        var auditor = Code(ReadRepoFile(AuditorPath));
        // 事件签名钉死：标题清单（IReadOnlyList<string>）——观察器住 Core 零 UI，「挂在哪/念什么」归订阅方
        Assert.Contains("public event System.Action<IReadOnlyList<string>>? NewReleasesSeen;", auditor);
        // 整轮收尾才发（汇总日志之后、try 尾部）：⛔ 在 released++ 那一拍逐颗轰炸通知栏
        Assert.Contains("if (releasedTitles.Count > 0)", auditor);
        Assert.Contains("NewReleasesSeen?.Invoke(releasedTitles);", auditor);
        // 屏幕词面的唯一出处是表（release.notice.* 只在 App 挂线那里被问）；观察器自己的
        // 汉字全是 StarLog 日志行（片304 落的），「零屏幕汉字」这把尺不量日志——语料门已钉死
        // 两颗通知键全仓只被 App.xaml.cs 问过，观察器念不出屏幕句子。
    }

    // ────────── 节 C：App 挂线转主线程＋主窗公开薄包装 ──────────

    [Fact]
    public void Wiring_MarshalsToUiThread_AndFallsIntoGlobalNoticeBar()
    {
        var app = Code(ReadRepoFile(AppXamlCs));
        // 订阅＋回主线程：事件在后台线程触发（同步收尾/启动延迟都在线程池上），UI 必须回主线程再碰
        Assert.Contains("releaseAuditor.NewReleasesSeen += titles =>", app);
        Assert.Contains("MainWindow?.DispatcherQueue.TryEnqueue(() =>", app);
        // 单发念得出是哪颗 repo、多发只报颗数——两颗键都有人问
        Assert.Contains("LocMessage.Of(\"release.notice.single\", titles[0])", app);
        Assert.Contains("LocMessage.Of(\"release.notice.multi\", titles.Count.ToString())", app);
        Assert.Contains("ShowReleaseNotice(", app);
    }

    [Fact]
    public void MainWindow_NoticeEntrance_IsPublicThinWrapper()
    {
        var status = Code(ReadRepoFile(MainWindowStatusPath));
        Assert.Contains("public void ShowReleaseNotice(InfoBarSeverity severity, LocMessage title, int autoCloseMs)", status);
        // 薄包装：内容照旧走 ShowInfoBar（「键＋实参进注册项」的纪律在那一条路上，这里不另开第二条）
        Assert.Contains("=> ShowInfoBar(severity, title, null, autoCloseMs);", status);
    }

    // ────────── 节 D：一颗键一个主人（语料里恰好问一次，表自己不算） ──────────

    [Fact]
    public void FamilyKeys_AskedExactlyOnceInTheSourceCorpus()
    {
        // 语料⛔ 把表自己算进来（否则「这一行没人问」会被表里那一行自己满足＝仪器骗人，规则 #95/#102）
        var corpus = string.Join("\n", ReadRepoUnder("src")
            .Where(f => !f.RelativePath.EndsWith("UiStrings.cs", StringComparison.Ordinal))
            .Select(f => f.Text));
        foreach (var key in FamilyKeys)
            Assert.Equal(1, Count(corpus, "\"" + key + "\""));
    }
}
