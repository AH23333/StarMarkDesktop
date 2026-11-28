#nullable enable
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片301·P-311 第二刀（④自动标签·设置开关＋墓碑）的接线门：
/// 设置页 Extend 栏自动标签卡的词面三语、XAML 接线、开关存取（缺省＝开）与
/// 挂线读开关——范式同 <see cref="StarHealthUiGateTests"/>（片298 的巡检卡门）。
/// </summary>
public sealed class StarAutoTagUiGateTests
{
    private const string SettingsXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string SettingsVmAutoTag = "src/StarMark.UI/ViewModels/SettingsPageViewModel.AutoTag.cs";
    private const string SettingsVmMain = "src/StarMark.UI/ViewModels/SettingsPageViewModel.cs";
    private const string StoreMain = "src/StarMark.UI/Helpers/SettingsStore.cs";
    private const string StoreAi = "src/StarMark.UI/Helpers/SettingsStore.Ai.cs";
    private const string AppXamlCs = "src/StarMark.UI/App.xaml.cs";

    /// <summary>自动标签卡一族 1 颗（标题），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] CardKeys =
    [
        "settings.extend.autoTagTitle",
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string XamlOf(string rel) => ReadRepoFile(rel);

    // ────────── 节 A：词面三语 ──────────

    [Fact]
    public void CardKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in CardKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
    }

    // ────────── 节 B：XAML 接线 ──────────

    [Fact]
    public void Card_XamlWiring_BindingsMatchViewModel()
    {
        var xaml = XamlOf(SettingsXaml);
        // 卡名走 i18n:LocText.Key；开关 TwoWay 绑 ViewModel，⛔ 在 XAML 里写死任何字
        Assert.Contains("i18n:LocText.Key=\"settings.extend.autoTagTitle\"", xaml);
        Assert.Contains("IsOn=\"{x:Bind ViewModel.AutoTagEnabled, Mode=TwoWay}\"", xaml);
        // 说明行按片298 先例<b>刻意没有</b>：整族 700 字预算不为新增留余量（说明门总账），
        // 这一钉防它日后顺着「想解释两句」长回去——想加先过 SettingsNoteTrimGateTests 的预算一问。
        Assert.DoesNotContain("autoTagNote", xaml);
        Assert.DoesNotContain("autoTagNote", CodeOf(SettingsVmAutoTag) + CodeOf(SettingsVmMain));
        // 屏幕字面量禁令：键不许散进代码（词只能从 UiStrings 表走）
        foreach (var key in CardKeys)
            Assert.DoesNotContain(Quoted(key), CodeOf(SettingsVmAutoTag) + CodeOf(SettingsVmMain));
    }

    // ────────── 节 C：开关存取与挂线 ──────────

    [Fact]
    public void Toggle_PersistsThroughStore_DefaultOn()
    {
        var store = CodeOf(StoreAi);
        // 缺省＝开：引擎在开关出现之前（片300）就是随同步自跑，加开关是为了让用户能关掉
        // （口径同自动备份开关）——读法刻意与 LoadAiInstantEnabled（== true 默认关）相反。
        Assert.Contains("public bool LoadAutoTagEnabled() => Load()?.AutoTagEnabled != false;", store);
        Assert.Contains("public void SaveAutoTagEnabled(bool enabled)", store);
        Assert.Contains("public bool? AutoTagEnabled { get; set; }", CodeOf(StoreMain));
    }

    [Fact]
    public void Toggle_RunsEngineOnOpen_SuppressedDuringLoad()
    {
        var vm = CodeOf(SettingsVmAutoTag);
        Assert.Contains("[ObservableProperty] private bool _autoTagEnabled = true;", vm);
        // 打开当场补跑一发（关掉不发——已打上的标签是数据不是开关状态）
        Assert.Contains("if (!value) return;", vm);
        Assert.Contains("tagger.RunAsync", vm);
        // 回灌期间抑制（进设置页≠用户表态）
        Assert.Contains("private bool _suppressAutoTagApply;", vm);
        var main = CodeOf(SettingsVmMain);
        Assert.Contains("_suppressAutoTagApply = true;", main);
        Assert.Contains("Safe(_settings.LoadAutoTagEnabled, true, \"自动标签\")", main);
        Assert.Contains("_suppressAutoTagApply = false;", main);
    }

    [Fact]
    public void EngineWiring_BothTriggersAskTheToggle()
    {
        var app = CodeOf(AppXamlCs);
        // 两处触发（SyncCompleted/启动延迟）都过开关——关掉就是两处都不发
        Assert.Equal(2, Count(app, "autoTagSettings.LoadAutoTagEnabled()"));
    }

    private static string Quoted(string text) => "\"" + text + "\"";
}
