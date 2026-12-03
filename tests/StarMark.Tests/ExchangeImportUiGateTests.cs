#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片365·P-323 第四刀（㉝交换格式·界面刀「导入交换档」）的接线门：
/// 设置页备份卡第六颗按钮 → FileOpenPicker（提权兜底输入框）
/// → <c>StarExchangeService.ImportAsync</c> → BackupStatus 回执（Imported/Skipped 双读数）。
/// 范式同 <see cref="ExchangeExportUiGateTests"/>（SourceGate 罩，测试工程 ⛔ 引用 StarMark.UI）。
/// </summary>
public sealed class ExchangeImportUiGateTests
{
    private const string SettingsPageXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string SettingsPageBackupCs = "src/StarMark.UI/Views/SettingsPage.Backup.cs";

    /// <summary>导入入口一族 4 键（按钮/tooltip/成功回执/意外回执），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "settings.data.exchangeImport",
        "settings.data.exchangeImportTip",
        "settings.data.exchangeImported",
        "settings.data.exchangeImportFailed",
    ];

    /// <summary>带占位的回执两键：条数与异常消息是数据 ⇒ 走实参（✅P-178 口径，⛔ 抄进句子）。</summary>
    private static readonly string[] PlaceholderKeys =
    [
        "settings.data.exchangeImported",
        "settings.data.exchangeImportFailed",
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
        // 成功回执带两颗占位（导入数＋跳过数——跳过＝「已有的不碰」要让用户看得见，不是静默吞掉）
        UiStrings.TryGet("settings.data.exchangeImported", out var ok);
        Assert.Equal(2, Regex.Matches(ok.Zh, @"\{[01]\}").Count);
        Assert.Equal(2, Regex.Matches(ok.En, @"\{[01]\}").Count);
        Assert.Equal(2, Regex.Matches(ok.Ja, @"\{[01]\}").Count);
        // 按钮键不带占位（短动词），tooltip 不带占位（整句说明）——混进 {0} 绑定层会把花括号原样上屏
        foreach (var key in new[] { "settings.data.exchangeImport", "settings.data.exchangeImportTip" })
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

    // ────────── 节 B：备份卡第六颗按钮接线（与导出成对相邻） ──────────

    [Fact]
    public void BackupCard_HasImportButton_PairedAfterExportButton()
    {
        var xaml = ReadRepoFile(SettingsPageXaml);
        // 按钮词/tooltip 各交各的键；Click 走 code-behind handler（同卡五颗既有按钮同款形）
        Assert.Contains("i18n:LocText.Key=\"settings.data.exchangeImport\"", xaml);
        Assert.Contains("i18n:LocText.ToolTipKey=\"settings.data.exchangeImportTip\"", xaml);
        Assert.Contains("Click=\"ImportExchange_Click\"", xaml);
        // 宿主钉在「数据备份与恢复」那张卡里；且长在导出按钮之后（同一颗业务的两向成对相邻）
        var cardStart = xaml.IndexOf("settings.data.backupTitle");
        var exportPos = xaml.IndexOf("Click=\"ExportExchange_Click\"");
        var importPos = xaml.IndexOf("Click=\"ImportExchange_Click\"");
        Assert.True(cardStart >= 0 && exportPos > cardStart && importPos > exportPos,
            "导入按钮不在备份卡里或没跟在导出按钮后面");
    }

    // ────────── 节 C：handler 形状（闩＋读档＋引擎＋双臂回执） ──────────

    [Fact]
    public void Handler_GuardsWithBusyLatch_ReadsFile_CallsEngine_ReportsByKeys()
    {
        var code = Code(ReadRepoFile(SettingsPageBackupCs));
        // 前闸＋finally 释放：同卡忙碌位（IsBackupBusy）——选择器阶段就要占住（同卡既有五颗同款纪律）
        Assert.Contains("if (ViewModel.IsBackupBusy) return;", code);
        Assert.Contains("finally { ViewModel.IsBackupBusy = false; }", code);
        // 读档→引擎：引擎吃 JSON 文本（片364 半刀的唯一消费点），读文件归 handler
        Assert.Contains("await File.ReadAllTextAsync(source)", code);
        Assert.Contains("await _exchange.ImportAsync(json)", code);
        // 成功回执带双读数（Imported/Skipped——「已有的不碰」要让用户看得见）
        Assert.Contains("\"settings.data.exchangeImported\", result.Imported, result.Skipped", code);
        // fail-fast 三张脸原样上屏（片364 的异常已是 LocMessage）⛔ 再包一层失败键
        Assert.Contains("catch (BackupFormatException ex)", code);
        Assert.Contains("ViewModel.BackupStatus = ex.Reason;", code);
        // 意外臂（读不到文件等）走 exchangeImportFailed 带异常消息——数据走实参
        Assert.Contains("\"settings.data.exchangeImportFailed\"", code);
    }

    // ────────── 节 D：打开框单格式＋提权兜底输入框 ──────────

    [Fact]
    public void Picker_OpenSideListsJsonOnly_FallsBackToPromptForElevatedSessions()
    {
        var code = Code(ReadRepoFile(SettingsPageBackupCs));
        // 打开侧只列 .json：交换档永远是纯 JSON（备份族的 .zip 容器不认——拿错档引擎第一道校验也会拒）
        Assert.Contains("open.FileTypeFilter.Add(\".json\")", code);
        // 提权兜底走同一张 PromptAsync 输入框，复用备份区导入侧两键
        // （⛔ 另立第二措辞：importFrom/import 各只此一义——与导出侧 exportTo/export 对称）
        Assert.Contains("Privilege.IsElevated()", code);
        Assert.Contains("CenteredDialog.PromptAsync", code);
        Assert.Contains("LocMessage.Of(\"settings.data.importFrom\")", code);
        Assert.Contains("LocMessage.Of(\"settings.data.import\")", code);
    }
}
