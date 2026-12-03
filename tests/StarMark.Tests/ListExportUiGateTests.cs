#nullable enable
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片363·P-324 第二刀（⑪清单导出·界面刀「导出清单」）的接线门：
/// 设置页备份卡第五颗按钮 → FileSavePicker（.md/.html 双格式下拉・提权兜底输入框）
/// → 按扩展名分流 <c>StarListExporter.ExportMarkdownAsync/ExportHtmlAsync</c> → 写盘 → BackupStatus 回执。
/// 范式同 <see cref="ExchangeExportUiGateTests"/>（SourceGate 罩，测试工程 ⛔ 引用 StarMark.UI）。
/// </summary>
public sealed class ListExportUiGateTests
{
    private const string AppXamlCs = "src/StarMark.UI/App.xaml.cs";
    private const string SettingsPageXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string SettingsPageCs = "src/StarMark.UI/Views/SettingsPage.xaml.cs";
    private const string SettingsPageBackupCs = "src/StarMark.UI/Views/SettingsPage.Backup.cs";

    /// <summary>清单导出一族 6 键（按钮/tooltip/picker 双标签/成功回执/失败回执），逐颗点名（计数型判据抓不到「换名」＝台架规则 #164）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "settings.data.list",
        "settings.data.listTip",
        "settings.data.listMarkdownLabel",
        "settings.data.listHtmlLabel",
        "settings.data.listExported",
        "settings.data.listExportFailed",
    ];

    /// <summary>带 {0} 的回执两键：路径/异常消息是数据 ⇒ 走实参（✅P-178 口径，⛔ 抄进句子）。</summary>
    private static readonly string[] PlaceholderKeys =
    [
        "settings.data.listExported",
        "settings.data.listExportFailed",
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
        // 四键若混进 {0}，绑定层按无参渲染会把花括号原样上屏。
        foreach (var key in new[]
                 {
                     "settings.data.list", "settings.data.listTip",
                     "settings.data.listMarkdownLabel", "settings.data.listHtmlLabel",
                 })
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

    // ────────── 节 B：备份卡第五颗按钮接线 ──────────

    [Fact]
    public void BackupCard_HasListButton_WiredToHandler()
    {
        var xaml = ReadRepoFile(SettingsPageXaml);
        // 按钮词/tooltip 各交各的键；Click 走 code-behind handler（同卡四颗既有按钮同款形）
        Assert.Contains("i18n:LocText.Key=\"settings.data.list\"", xaml);
        Assert.Contains("i18n:LocText.ToolTipKey=\"settings.data.listTip\"", xaml);
        Assert.Contains("Click=\"ExportList_Click\"", xaml);
        // 长在备份卡的按钮行（四颗既有按钮之后）：宿主钉在「数据备份与恢复」那张卡里——
        // 用户找「把数据拿出来」去的就是那里，清单与交换档同族「数据走出去」。
        var cardStart = xaml.IndexOf("settings.data.backupTitle");
        var buttonPos = xaml.IndexOf("Click=\"ExportList_Click\"");
        Assert.True(cardStart >= 0 && buttonPos > cardStart, "清单按钮不在备份卡里");
    }

    // ────────── 节 C：handler 形状（闩＋按扩展名分流双引擎＋写盘＋回执） ──────────

    [Fact]
    public void Handler_GuardsWithBusyLatch_RoutesByExtension_WritesFile_ReportsByKeys()
    {
        var code = Code(ReadRepoFile(SettingsPageBackupCs));
        // 前闸＋finally 释放：同卡忙碌位（IsBackupBusy）——选择器阶段就要占住，
        // 否则等待期间可重复点，叠出第二个 picker（备份/交换档导出同款纪律）。
        Assert.Contains("if (ViewModel.IsBackupBusy) return;", code);
        Assert.Contains("finally { ViewModel.IsBackupBusy = false; }", code);
        // 按扩展名分流：.html 走网页渲染，其余（.md 与补过 .md 的手输）走 markdown——
        // 两种格式是同一份读数的两种受众，分流点在 handler 一处（引擎各自独立）
        Assert.Contains("string.Equals(Path.GetExtension(target), \".html\", StringComparison.OrdinalIgnoreCase)", code);
        Assert.Contains("await _list.ExportHtmlAsync()", code);
        Assert.Contains("await _list.ExportMarkdownAsync()", code);
        Assert.Contains("await File.WriteAllTextAsync(target, text)", code);
        // 回执两键各走各的臂：成功带路径、失败带异常消息——都是数据走实参
        Assert.Contains("\"settings.data.listExported\"", code);
        Assert.Contains("\"settings.data.listExportFailed\"", code);
    }

    // ────────── 节 D：picker 双格式标签键＋提权兜底输入框 ──────────

    [Fact]
    public void Picker_UsesOwnLabelKeys_FallsBackToPromptForElevatedSessions()
    {
        var code = Code(ReadRepoFile(SettingsPageBackupCs));
        // picker 双格式下拉标签交自己的键（.Render() 是合规出口：FileTypeChoices 要字符串，即时消费的一次性 surface）
        Assert.Contains("\"settings.data.listMarkdownLabel\"", code);
        Assert.Contains("\"settings.data.listHtmlLabel\"", code);
        // 提权兜底走同一张 PromptAsync 输入框，复用备份区三键（⛔ 另立第二措辞：exportTo/pathExample/export 各只此一义）
        Assert.Contains("Privilege.IsElevated()", code);
        Assert.Contains("CenteredDialog.PromptAsync", code);
        // 手输路径没扩展名补 .md（默认格式是 markdown）：名字跟着内容走
        Assert.Contains("if (!Path.HasExtension(path)) path += \".md\";", code);
    }

    // ────────── 节 E：DI 注册＋页面取件 ──────────

    [Fact]
    public void Engine_IsRegisteredInDi_AndTakenByPage()
    {
        var app = Code(ReadRepoFile(AppXamlCs));
        Assert.Contains("AddSingleton<StarMark.Core.Exchange.StarListExporter>()", app);
        var page = Code(ReadRepoFile(SettingsPageCs));
        // 页面取件与 _backup/_exchange 同款形：构造里 GetRequiredService（DI 单例，与备份服务同生命周期）
        Assert.Contains("StarMark.Core.Exchange.StarListExporter _list", page);
        Assert.Contains("App.Services.GetRequiredService<StarMark.Core.Exchange.StarListExporter>()", page);
    }
}
