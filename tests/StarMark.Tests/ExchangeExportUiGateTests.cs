#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片361·P-323 第二刀（㉝交换格式·界面刀「导出交换档」）的接线门：
/// 设置页备份卡第四颗按钮 → FileSavePicker（提权兜底输入框）→ <c>StarExchangeService.ExportAsync</c>
/// → 写盘 → BackupStatus 回执。范式同 <see cref="ReleaseNoticeUiGateTests"/>（SourceGate 罩，
/// 测试工程 ⛔ 引用 StarMark.UI）。
/// </summary>
public sealed class ExchangeExportUiGateTests
{
    private const string AppXamlCs = "src/StarMark.UI/App.xaml.cs";
    private const string SettingsPageXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string SettingsPageCs = "src/StarMark.UI/Views/SettingsPage.xaml.cs";
    private const string SettingsPageBackupCs = "src/StarMark.UI/Views/SettingsPage.Backup.cs";

    /// <summary>交换档导出一族 5 键（按钮/tooltip/picker 标签/成功回执/失败回执），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "settings.data.exchange",
        "settings.data.exchangeTip",
        "settings.data.exchangeFileLabel",
        "settings.data.exchangeExported",
        "settings.data.exchangeExportFailed",
    ];

    /// <summary>带 {0} 的回执两键：路径/异常消息是数据 ⇒ 走实参（✅P-178 口径，⛔ 抄进句子）。</summary>
    private static readonly string[] PlaceholderKeys =
    [
        "settings.data.exchangeExported",
        "settings.data.exchangeExportFailed",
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
        }
        // 按钮键不带占位（短动词），tooltip 不带占位（整句说明），picker 标签不带占位（名词）：
        // 三键若混进 {0}，绑定层按无参渲染会把花括号原样上屏。
        foreach (var key in new[] { "settings.data.exchange", "settings.data.exchangeTip", "settings.data.exchangeFileLabel" })
        {
            UiStrings.TryGet(key, out var entry);
            Assert.DoesNotContain("{0}", entry.Zh);
            Assert.DoesNotContain("{0}", entry.En);
            Assert.DoesNotContain("{0}", entry.Ja);
        }
        foreach (var key in PlaceholderKeys)
        {
            UiStrings.TryGet(key, out var entry);
            Assert.Contains("{0}", entry.Zh);
            Assert.Contains("{0}", entry.En);
            Assert.Contains("{0}", entry.Ja);
            // 英文列 ⛔ 混进汉字（「没翻」看着像翻了＝坑表 #526 那一族）
            Assert.Empty(Regex.Matches(entry.En, @"[\u4e00-\u9fff]"));
        }
    }

    // ────────── 节 B：备份卡第四颗按钮接线 ──────────

    [Fact]
    public void BackupCard_HasExchangeButton_WiredToHandler()
    {
        var xaml = ReadRepoFile(SettingsPageXaml);
        // 按钮词/tooltip 各交各的键；Click 走 code-behind handler（同卡三颗既有按钮同款形）
        Assert.Contains("i18n:LocText.Key=\"settings.data.exchange\"", xaml);
        Assert.Contains("i18n:LocText.ToolTipKey=\"settings.data.exchangeTip\"", xaml);
        Assert.Contains("Click=\"ExportExchange_Click\"", xaml);
        // 长在备份卡的按钮行（三颗既有按钮之后）：宿主钉在「数据备份与恢复」那张卡里——
        // 用户找「把数据拿出来」去的就是那里。
        var cardStart = xaml.IndexOf("settings.data.backupTitle");
        var buttonPos = xaml.IndexOf("Click=\"ExportExchange_Click\"");
        Assert.True(cardStart >= 0 && buttonPos > cardStart, "交换档按钮不在备份卡里");
    }

    // ────────── 节 C：handler 形状（闩＋引擎调用＋写盘＋回执） ──────────

    [Fact]
    public void Handler_GuardsWithBusyLatch_CallsEngine_WritesFile_ReportsByKeys()
    {
        var code = Code(ReadRepoFile(SettingsPageBackupCs));
        // 前闸＋finally 释放：同卡忙碌位（IsBackupBusy）——选择器阶段就要占住，
        // 否则等待期间可重复点，叠出第二个 picker（备份导出同款纪律）。
        Assert.Contains("if (ViewModel.IsBackupBusy) return;", code);
        Assert.Contains("finally { ViewModel.IsBackupBusy = false; }", code);
        // 引擎半刀的唯一消费点：产 JSON 文本（引擎止于产文本，写盘归 handler）
        Assert.Contains("await _exchange.ExportAsync()", code);
        Assert.Contains("await File.WriteAllTextAsync(target, json)", code);
        // 回执两键各走各的臂：成功带路径、失败带异常消息——都是数据走实参
        Assert.Contains("\"settings.data.exchangeExported\"", code);
        Assert.Contains("\"settings.data.exchangeExportFailed\"", code);
    }

    // ────────── 节 D：picker 标签键＋提权兜底输入框 ──────────

    [Fact]
    public void Picker_UsesOwnLabelKey_FallsBackToPromptForElevatedSessions()
    {
        var code = Code(ReadRepoFile(SettingsPageBackupCs));
        // picker 下拉标签交自己的键（.Render() 是合规出口：FileTypeChoices 要字符串，即时消费的一次性 surface）
        Assert.Contains("\"settings.data.exchangeFileLabel\"", code);
        // 提权兜底走同一张 PromptAsync 输入框，复用备份区三键（⛔ 另立第二措辞：exportTo/pathExample/export 各只此一义）
        Assert.Contains("Privilege.IsElevated()", code);
        Assert.Contains("CenteredDialog.PromptAsync", code);
        // 手输路径没扩展名补 .json：名字跟着内容走——没有扩展名的 JSON 到了别的工具那里没人认
        Assert.Contains("if (!Path.HasExtension(path)) path += \".json\";", code);
    }

    // ────────── 节 E：DI 注册＋页面取件 ──────────

    [Fact]
    public void Engine_IsRegisteredInDi_AndTakenByPage()
    {
        var app = Code(ReadRepoFile(AppXamlCs));
        Assert.Contains("AddSingleton<StarMark.Core.Exchange.StarExchangeService>()", app);
        var page = Code(ReadRepoFile(SettingsPageCs));
        // 页面取件与 _backup 同款形：构造里 GetRequiredService（DI 单例，与备份服务同生命周期）
        Assert.Contains("StarMark.Core.Exchange.StarExchangeService _exchange", page);
        Assert.Contains("App.Services.GetRequiredService<StarMark.Core.Exchange.StarExchangeService>()", page);
    }
}
