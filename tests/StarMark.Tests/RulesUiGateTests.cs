#nullable enable
using System;
using System.Linq;
using StarMark.Abstractions.I18n;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// ⑭·片329·P-320 第一刀（引擎半刀）的词门：设置页「跨源规则引擎」那一卡的屏幕字
/// 只许住在文案表里——照 <c>StarHygieneUiGateTests</c> 的骨架，同一颗范式的下一位住户。
/// <para>这一卡三条腿各有各的门：<b>静态行</b>（标题/说明/按钮名）走 <c>i18n:LocText.Key</c>；
/// <b>回执行</b>（RuleEngineStatus）由 VM 交「键＋实参」、宿主 <c>LocText.SetMessage</c> 贴
/// ——引擎在后台跑，回执那句必须是换语言那刻重念的，⛔ 绑成品串（✅WI-61b 那道门）；
/// <b>挂线</b>（App.xaml.cs 3.2g）照巡检/打标器/观察器三先例钉。</para>
/// <para>⑭·片330（P-320 第二刀）起这一卡多一颗「管理规则…」按钮（rulesManage→
/// OpenRuleEditorCommand）——编辑器窗本体的门在 <see cref="RuleEditorViewGateTests"/>。</para>
/// </summary>
public sealed class RulesUiGateTests
{
    private const string RulesVm = "src/StarMark.UI/ViewModels/SettingsPageViewModel.Rules.cs";
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string CodeBehind = "src/StarMark.UI/Views/SettingsPage.xaml.cs";
    private const string AppXamlCs = "src/StarMark.UI/App.xaml.cs";

    /// <summary>这一卡的 8 颗键（XAML 静态 3＋VM 回执 5），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。
    /// <para>说明行按片301 自动标签卡先例<b>刻意没有</b>：整族 700 字预算不为新增留余量
    /// （<c>SettingsNoteTrimGateTests</c> 钉着）——这一族⛔ 长出 rulesNote 这颗键。</para>
    /// <para>⑭·片330 起 rulesManage 进前三位：编辑器入口的门把手（窗内的字在
    /// <see cref="RuleEditorViewGateTests"/> 那一门，⛔ 混进这一卡的账）。</para></summary>
    private static readonly string[] Keys =
    [
        "settings.extend.rulesTitle", "settings.extend.rulesRunNow", "settings.extend.rulesManage",
        "settings.extend.rulesRunDone", "settings.extend.rulesSkipped", "settings.extend.rulesNone",
        "settings.extend.rulesUnavailable", "settings.extend.rulesFailed",
    ];

    /// <summary>带机器事实的那两颗（启用颗数/异常原文）：槽数＝实参数，读数⛔ 抄进句子。</summary>
    private static readonly (string Key, int Slots)[] ArgKeys =
    [
        ("settings.extend.rulesRunDone", 1), ("settings.extend.rulesFailed", 1),
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string Quoted(string text) => "\"" + text + "\"";

    [Fact]
    public void CardKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in Keys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
        // 键名单双向对账：⛔ 死键（在表里没人点名）
        var sources = CodeOf(RulesVm) + ReadRepoFile(SettingsXaml);
        foreach (var key in Keys)
            Assert.True(sources.Contains(Quoted(key)) || sources.Contains("i18n:LocText.Key=\"" + key + "\""),
                "键 " + key + " 在表里，却没人点名");
    }

    [Fact]
    public void MachineFactKeys_AnswerInEveryLanguageWithExactSlots()
    {
        foreach (var (key, slots) in ArgKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            foreach (var text in new[] { entry.Zh, entry.En, entry.Ja })
                Assert.Equal(slots, text.Split(new[] { "{0}" }, System.StringSplitOptions.None).Length - 1);
            // 三语互异：同一颗键三行读数若相同，说明有一列是抄的（#165 那族假三语）
            Assert.Equal(3, new[] { entry.Zh, entry.En, entry.Ja }.Distinct().Count());
        }
    }

    [Fact]
    public void XamlWiring_StaticKeysAndOneButtonAndStatusRow()
    {
        var xaml = ReadRepoFile(SettingsXaml);
        // 卡块有界截取（标题那颗完整属性起、闭合 Border 止），不连累邻卡
        var start = xaml.IndexOf("i18n:LocText.Key=\"settings.extend.rulesTitle\"", System.StringComparison.Ordinal);
        Assert.True(start >= 0, "XAML 里找不到规则引擎卡标题键");
        var end = xaml.IndexOf("</Border>", start, System.StringComparison.Ordinal);
        Assert.True(end > start, "规则引擎卡的闭合 Border 找不到");
        var card = xaml.Substring(start, end - start);

        Assert.Contains("i18n:LocText.Key=\"settings.extend.rulesTitle\"", card);
        // 说明行⛔ 长回来（片301 自动标签卡同款裁决：700 字预算不为新增留余量）
        Assert.DoesNotContain("settings.extend.rulesNote", card);
        Assert.False(UiStrings.All.Any(e => e.Key == "settings.extend.rulesNote"), "rulesNote 是被预算裁决挤掉的，不许长回表里");
        // 两条腿恰两颗按钮：手动全量（RunRulesCommand）＋编辑器入口（OpenRuleEditorCommand，⑭·片330）；
        // 「多了第三颗」就是「另一条没走 RunAsync 的腿」——绕过台账防重的直跑口
        Assert.Equal(2, card.Split(new[] { "<Button" }, System.StringSplitOptions.None).Length - 1);
        Assert.Contains("i18n:LocText.Key=\"settings.extend.rulesRunNow\"", card);
        Assert.Contains("ViewModel.RunRulesCommand", card);
        Assert.Contains("i18n:LocText.Key=\"settings.extend.rulesManage\"", card);
        Assert.Contains("ViewModel.OpenRuleEditorCommand", card);
        // 回执行：x:Name 路由＋可见性只绑「有没有话要说」（⛔ 拿句子做字符串判空）
        Assert.Contains("x:Name=\"RuleEngineStatusText\"", card);
        Assert.Contains("ViewModel.HasRuleEngineNotice", card);
        Assert.DoesNotContain("{x:Bind ViewModel.RuleEngineStatus", card);   // ⛔ 绑成品串（停在旧语言的字）
    }

    [Fact]
    public void ViewModelAsksTheKeys_ExactlyTwoCommands_StatusIsLocMessageNotString()
    {
        var vm = CodeOf(RulesVm);
        foreach (var key in Keys.Skip(3))                                 // 后 5 颗由 VM 递
            Assert.Contains(Quoted(key), vm);
        // 恰两条命令：手动全量（RunRules）＋编辑器入口（OpenRuleEditor，⑭·片330）；
        // 回执属性是 LocMessage?——收 string 就退回了停在旧语言那一族
        Assert.Equal(2, vm.Split(new[] { "[RelayCommand" }, System.StringSplitOptions.None).Length - 1);
        Assert.Contains("private async Task RunRulesAsync()", vm);
        Assert.Contains("private void OpenRuleEditor()", vm);
        Assert.Contains("[ObservableProperty] private LocMessage? _ruleEngineStatus;", vm);
        Assert.Contains("HasRuleEngineNotice => RuleEngineStatus is not null;", vm);
    }

    [Fact]
    public void StatusLine_IsAppliedThroughTheSetMessageDoor()
    {
        // 回执行必须过 LocText.SetMessage 那颗门才跟语言走——⛔ 只有 x:Name 没人贴（片298 巡检卡漏的那半截，同族先例钉死）
        var codeBehind = CodeOf(CodeBehind);
        Assert.Contains("LocText.SetMessage(RuleEngineStatusText, ViewModel.RuleEngineStatus)", codeBehind);
    }

    /// <summary>
    /// 挂线门（App.xaml.cs 3.2g）：引擎随同步自跑＋启动延迟一发——照 3.2d/e/f 三先例的形钉。
    /// <para>手动全量与自动是同一发 <c>RunAsync</c>（台账防重对账），所以这里⛔ 出现第二个
    /// <c>RuleEngine</c> 入口或「手动专用跑法」——多一条腿就是两份防重口径。</para>
    /// </summary>
    [Fact]
    public void EngineWiring_FollowsTheThreePrecedents_ExactlyOneRunEntry()
    {
        var app = CodeOf(AppXamlCs);
        Assert.Contains("services.AddSingleton<StarMark.Data.RuleRepository>();", app);
        Assert.Contains("services.AddSingleton<StarMark.Core.Rules.RuleEngine>();", app);
        Assert.Contains("SyncCompleted", app);
        // RunAsync 入口恰两处（同步完成回调＋启动延迟），都指向同一颗单例
        Assert.Equal(2, app.Split(new[] { "ruleEngine.RunAsync" }, System.StringSplitOptions.None).Length - 1);
    }
}
