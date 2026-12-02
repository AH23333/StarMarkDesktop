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

    /// <summary>自动标签卡一族 2 颗（标题＋AI 腿行名），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] CardKeys =
    [
        "settings.extend.autoTagTitle",
        "settings.extend.autoTagAiTitle",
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
        // 片356·第四刀：同卡第二行＝AI 语义分类腿（行名键＋TwoWay 绑 ViewModel 的第二颗开关）
        Assert.Contains("i18n:LocText.Key=\"settings.extend.autoTagAiTitle\"", xaml);
        Assert.Contains("IsOn=\"{x:Bind ViewModel.AutoTagAiEnabled, Mode=TwoWay}\"", xaml);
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

    // ────────── 节 D：AI 语义分类腿（片356·P-311 第四刀） ──────────

    /// <summary>AI 腿的开关存取：<b>默认关</b>（<c>== true</c>）——一发就是 token，口径与本地腿（缺省开）刻意相反。</summary>
    [Fact]
    public void AiLeg_TogglePersistsThroughStore_DefaultOff()
    {
        var store = CodeOf(StoreAi);
        Assert.Contains("public bool LoadAiStarClassifyEnabled() => Load()?.AiStarClassify == true;", store);
        Assert.Contains("public void SaveAiStarClassifyEnabled(bool enabled)", store);
        Assert.Contains("public bool? AiStarClassify { get; set; }", CodeOf(StoreMain));
    }

    /// <summary>VM 那一颗：回灌抑制共用本地腿那把闸；打开<b>不补跑</b>（与本地腿的当场补跑刻意相反——
    /// AI 腿那一发要花钱，静默烧 token 的补跑配不上「用户没看着」）。</summary>
    [Fact]
    public void AiLeg_ToggleSavesOnFlip_ButNeverFiresAiFromTheToggle()
    {
        var vm = CodeOf(SettingsVmAutoTag);
        Assert.Contains("[ObservableProperty] private bool _autoTagAiEnabled = false;", vm);
        Assert.Contains("_settings.SaveAiStarClassifyEnabled(value);", vm);
        // VM 里⛔ 出现任何「触发 AI 分类」的调用：AI 腿只随同步/启动走（App 挂线那一拍），
        // 开关只表态——本地腿的补跑形状（tagger.RunAsync）在这颗上不复制。
        Assert.DoesNotContain("AutoClassifyStars", vm);
        var main = CodeOf(SettingsVmMain);
        Assert.Contains("Safe(_settings.LoadAiStarClassifyEnabled, false, \"Star AI 分类\")", main);
    }

    /// <summary>服务那一发：只挑 star（SQL 下推）＋跳过已进方案的条目（不重烧）＋默认 100 条＋重入闸。</summary>
    [Fact]
    public void AiLeg_ServiceReusesTheOrganisePipelineWithStarsScopeAndNoReburn()
    {
        const string service = "src/StarMark.UI/Services/AiClassifyService.cs";
        var code = CodeOf(service);
        var auto = SourceGate.MethodBody(code, "public async Task<OrganiseOutcome> AutoClassifyStarsAsync");
        // 复用同一条管线（同一预算闸、同一预览确认、同一本 usage 账）——⛔ 在这里另起一条单发请求的路
        Assert.Contains("OrganiseAsync(DefaultCandidates", auto);
        Assert.Contains("StarsOnly", auto);
        Assert.Contains("skipItemsWithPendingProposals: true", auto);
        // 候选范围真的只挑 star：StarsOnly 定义点名 GitHubStar（少这一钉，scope 传了空数组也会一路静默零候选）
        Assert.Contains("private static readonly ItemType[] StarsOnly = { ItemType.GitHubStar };", code);
        // 重入闸：存档整档写，两轮并发＝后写的盖掉先写的；闸放必须在 finally（任何出路都放开）
        var organise = SourceGate.MethodBody(code, "public async Task<OrganiseOutcome> OrganiseAsync");
        Assert.Contains("Interlocked.CompareExchange(ref _organising, 1, 0) != 0", organise);
        Assert.Contains("Volatile.Write(ref _organising, 0);", organise);
        // 已进方案的条目不重烧的收口在候选装载之后、分批之前（漏了＝上一轮没应用的方案被再买一次单）
        var core = SourceGate.MethodBody(code, "private async Task<OrganiseOutcome> OrganiseCoreAsync");
        Assert.Contains("skipItemsWithPendingProposals && candidates.Count > 0", core);
        Assert.Contains("askedAlready.Contains(item.Id)", core);
    }

    /// <summary>挂线：两处触发都在本地腿<b>之后</b>顺发 AI 腿——顺序即裁决（本地零成本先判，AI 只收剩下的）。</summary>
    [Fact]
    public void AiLeg_WiringFiresAfterLocalLegBehindItsOwnToggle()
    {
        var app = CodeOf(AppXamlCs);
        Assert.Equal(2, Count(app, "autoTagSettings.LoadAiStarClassifyEnabled()"));
        Assert.Equal(2, Count(app, "aiStarClassifier.AutoClassifyStarsAsync(CancellationToken.None)"));
        // 顺序即裁决（先本地后 AI）：AI 腿的调用只许出现在本地腿调用之后——IndexOf 比第一对即可，
        // 两个触发臂是同一段代码复制出来的形状，第一对红＝两对都红了。
        var localAt = app.IndexOf("starAutoTagger.RunAsync", StringComparison.Ordinal);
        var aiAt = app.IndexOf("aiStarClassifier.AutoClassifyStarsAsync", StringComparison.Ordinal);
        Assert.True(localAt >= 0 && aiAt > localAt,
            "AI 腿跑在本地腿前面了：本地零成本能判的先判完，AI 只收剩下的（省 token 的顺序裁决）");
    }

    private static string Quoted(string text) => "\"" + text + "\"";
}
