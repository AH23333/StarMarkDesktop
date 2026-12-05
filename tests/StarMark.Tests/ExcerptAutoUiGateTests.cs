#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片390·P-336 余刀「自动挂」（剪贴板监听联动）的词门。照 <c>ExcerptUiGateTests</c> 的骨架：
/// 屏幕字只许住在<b>文案表</b>里。语料 [ExcerptActions, ClipboardWatcher, ClipboardExcerpt,
/// App.xaml.cs]＋<c>UiStrings</c> 表。
/// <para>节 A＝六颗键三语在表（开关/提示/回执三态/通知）；节 B＝管理面开关接线（初始态照臂现值贴・
/// Checked 收臂・Unchecked 只收自己那颗）；节 C＝口径诚实（剪贴板历史没开照实说・⛔ 静默替用户开
/// 隐私开关）；节 D＝监听管道挂钩（只在历史记上那一帧之后问臂・目标没了收臂・Stop 收臂・事件带标题）；
/// 节 E＝主窗通知订阅（线程池发、DispatcherQueue 回 UI 线程・通知键逐颗点名）；节 F＝裁决链闸门
/// 与手贴面同源（策略门/上限/重复 Ordinal 判・目标在不在・Win32 零依赖・SQL 零越层）。</para>
/// <para>⚠ 七臂互斥与落库形状的<b>身份级</b>断言由 <c>ExcerptAutoTests</c> 在真库路径上钉（片390）；
/// 本档钉词表与接线这一侧。</para>
/// </summary>
public sealed class ExcerptAutoUiGateTests
{
    private const string ActionsSource = "src/StarMark.UI/Helpers/ExcerptActions.cs";
    private const string WatcherSource = "src/StarMark.Integrations/Clipboard/ClipboardWatcher.cs";
    private const string ChainSource = "src/StarMark.Integrations/Clipboard/ClipboardExcerpt.cs";
    private const string AppSource = "src/StarMark.UI/App.xaml.cs";

    /// <summary>节 A：自动摘抄六颗（开关本体/提示长句/回执三态/主窗通知）——逐颗点名，计数型判据
    /// 抓不到「换名」（台架规则 #164）。</summary>
    private static readonly string[] AutoKeys =
    [
        "excerpt.auto.label", "excerpt.auto.hint",
        "excerpt.auto.armed", "excerpt.auto.historyOff",
        "excerpt.auto.disarmed", "excerpt.auto.attached",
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

    // ────────── 节 A：六颗键三语在表 ──────────

    [Fact]
    public void Keys_AllSixInTheTableInThreeLanguages()
        => AssertThreeLanguages(AutoKeys);

    [Fact]
    public void Keys_FamilyUsesExcerptAutoNamespace_QuotedAtTheirCallSites()
    {
        // 摘抄的资料纵深：excerpt.auto.* 不挂 card.*（键族将来详情页/命令面板复用不必搬键名）。
        foreach (var key in AutoKeys)
            Assert.StartsWith("excerpt.auto.", key);

        // 面上五颗（开关本体/提示/回执三态）住 Helper；通知那颗住 App——各在各的接线处被点名。
        var actions = CodeOf(ActionsSource);
        foreach (var key in AutoKeys.Where(k => k != "excerpt.auto.attached"))
            Assert.Contains(Quoted(key), actions);
        var app = CodeOf(AppSource);
        Assert.Contains(Quoted("excerpt.auto.attached"), app);
    }

    // ────────── 节 B：管理面开关接线（初始态/收臂/放臂） ──────────

    [Fact]
    public void Toggle_WiredInManagerPanel_InitialFromArm_CheckedArmsUncheckedClearsOwn()
    {
        var actions = CodeOf(ActionsSource);

        // 初始态照臂现值贴（另一颗条目的面板开着也能对得上——单焦点换人时旧面板不撒谎）。
        Assert.Contains("IsChecked = watcher.AutoExcerptItemId == vm.Id", actions);
        // Checked＝收臂到这颗（「正在研究谁」的上下文就是这颗开关）。
        Assert.Contains("watcher.AutoExcerptItemId = vm.Id", actions);
        // Unchecked＝只收自己那颗的臂（臂在别的条目上时不动它——单焦点换人是 Checked 那边的事）。
        var disarmBody = MethodBody(actions, "void DisarmAutoExcerpt()");
        Assert.Contains("if (watcher.AutoExcerptItemId == vm.Id) watcher.AutoExcerptItemId = 0", disarmBody);
        // 开关与提示行真的进了面板（content.Children.Add——少一行＝开关造出来没上屏）。
        Assert.Contains("content.Children.Add(autoToggle)", actions);
        Assert.Contains("content.Children.Add(autoHint)", actions);
    }

    // ────────── 节 C：口径诚实——历史没开照实说，⛔ 静默替用户开隐私开关 ──────────

    [Fact]
    public void Toggle_HistoryOffReceiptHonest_NeverSilentlyStartsHistory()
    {
        var actions = CodeOf(ActionsSource);

        // 剪贴板历史没开＝臂收拢了但这一轮挂不上（监听窗口不存在）。回执两态分流照 IsRunning，
        // 「没开」那半句点名（⛔ 吞掉）。
        var checkedBody = MethodBody(actions, "void ArmAutoExcerpt()");
        Assert.Contains("watcher.IsRunning", checkedBody);
        Assert.Contains(Quoted("excerpt.auto.historyOff"), checkedBody);
        // ⛔ 静默替用户开历史：那是隐私功能的开关，只能用户自己在设置页开——
        // Helper 里出现 ApplyClipboardHistory/TryStart 就是越权代开。
        Assert.DoesNotContain("ApplyClipboardHistory", actions);
        Assert.DoesNotContain(".TryStart()", actions);
    }

    // ────────── 节 D：监听管道挂钩（历史记上那一帧之后才问臂） ──────────

    [Fact]
    public void Hook_RidesHistoryRecordedFrame_OnlyAfterCaptureSucceeded()
    {
        var watcher = CodeOf(WatcherSource);
        var loop = MethodBody(watcher, "private async Task ReadLoopAsync");

        // 臂是搭车客：历史记上那一帧之后才问（回声/突发重复/过短/敏感形状/暂停全由历史路先挡——
        // 「历史没记上的，摘抄也不挂」，一道闸门两本账共用）。顺序钉死：CaptureAsync 在前。
        var captureAt = loop.IndexOf("ClipboardCapture.CaptureAsync", System.StringComparison.Ordinal);
        var attachAt = loop.IndexOf("ClipboardExcerpt.AttachAsync", System.StringComparison.Ordinal);
        Assert.True(captureAt >= 0 && attachAt > captureAt, "自动摘抄必须挂在历史记录成功之后（顺序不能反）");
        // 文本帧才问（image is null——图片/文件帧不挂）。
        Assert.Contains("excerptTarget > 0 && image is null && raw is not null", loop);
        // 臂现读现用（UI 线程收拢、线程池读——volatile long）。
        Assert.Contains("var excerptTarget = AutoExcerptItemId;", loop);
    }

    [Fact]
    public void Hook_TargetMissingDisarms_StopClearsArm_EventFiresWithTitle()
    {
        var watcher = CodeOf(WatcherSource);
        var loop = MethodBody(watcher, "private async Task ReadLoopAsync");

        // 研究对象没了＝臂收回（下一次不再问；管理面那颗开关下次打开会照实显示没收拢）。
        var missingBranch = MethodBody(loop, "case ExcerptAttachOutcome.SkippedTargetMissing");
        Assert.Contains("AutoExcerptItemId = 0", missingBranch);
        // 关剪贴板历史＝臂跟着收回：Stop 里清零（臂是监听管道的搭车客，管道停了臂没有独立存在的意义）。
        var stopBody = MethodBody(watcher, "public void Stop()");
        Assert.Contains("AutoExcerptItemId = 0", stopBody);
        // 事件签名（线程池上发）与实参形状（条目 id＋条目标题——通知那句「已自动摘抄 → {标题}」用）。
        Assert.Contains("event System.Action<long, string>? AutoExcerptAttached", watcher);
        Assert.Contains("AutoExcerptAttached?.Invoke(excerptTarget", loop);
    }

    // ────────── 节 E：主窗通知订阅（回 UI 线程） ──────────

    [Fact]
    public void Notice_AppSubscribes_MarshalsToUiThread_ShortLivedInfoBar()
    {
        var app = CodeOf(AppSource);

        // 事件在线程池上发（ReadLoopAsync 的轮次），回 UI 线程靠 DispatcherQueue——
        // 订阅处必须有那次 Enqueue（少它＝后台线程碰 UI 对象，WinUI 必崩）。
        Assert.Contains("AutoExcerptAttached +=", app);
        Assert.Contains("DispatcherQueue.TryEnqueue", app);
        // 通知走主窗那条短通知路（ShowSnapshotNotice——readme 快照先例），Severity.Success、短寿。
        Assert.Contains("ShowSnapshotNotice", app);
        Assert.Contains("InfoBarSeverity.Success", app);
    }

    // ────────── 节 F：裁决链闸门与手贴面同源（策略/上限/重复/目标） ──────────

    [Fact]
    public void Chain_GatesMirrorManualFace_SamePolicies_TargetCheck_NoSqlNoWin32()
    {
        var chain = CodeOf(ChainSource);

        // 策略门纵深复判（ClipboardPolicy.ShouldRecord——空/过短/敏感形状那道，与历史路同一道门）。
        Assert.Contains("ClipboardPolicy.ShouldRecord(rawText, null, out var text)", chain);
        // 上限判据与手贴面念同一颗 ExcerptPolicy.MaxChars（⛔ 第二套数字），拒收 ⛔ 截断。
        Assert.Contains("ExcerptPolicy.MaxChars", chain);
        Assert.DoesNotContain("Substring(", chain);
        // 重复 Ordinal 判（与手贴面同一判：存的就是原文）。
        Assert.Contains("e.Content == text", chain);
        // 文本帧才挂（format 比对 ClipboardEntry.FormatText）。
        Assert.Contains("ClipboardEntry.FormatText", chain);
        // 目标在不在（GetByIdAsync——孤儿臂不挂孤儿摘抄：无外键是表的宽容，不是这条路的许可）。
        Assert.Contains("GetByIdAsync(itemId, ct)", chain);
        // Win32 零依赖（与 Win32 解耦＝能在单机上被完整单测——ClipboardCapture 同一拆法）。
        Assert.DoesNotContain("ClipboardNative", chain);
        Assert.DoesNotContain("AddClipboardFormatListener", chain);
        // SQL 零越层：这条链只走仓储腿，出现裸 SQL 就是越层。
        Assert.DoesNotContain("INSERT INTO", chain);
        Assert.DoesNotContain("DELETE FROM", chain);
    }
}
