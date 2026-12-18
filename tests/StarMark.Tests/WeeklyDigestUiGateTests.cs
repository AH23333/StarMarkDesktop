#nullable enable
using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using StarMark.Abstractions.I18n;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片378·P-332 谱⑲（每周 digest·界面刀）的接线门：
/// 命令面板「每周 digest」（digest.weekly）→ <c>WeeklyDigestActions</c>（CenteredDialog 预览＋导出＋回执）
/// → FileSavePicker（.md・提权兜底输入框）→ 写盘 → 回执内联在对话框。
/// 范式同 <see cref="ListExportUiGateTests"/>（SourceGate 罩，测试工程 ⛔ 引用 StarMark.UI）。
/// </summary>
public sealed class WeeklyDigestUiGateTests
{
    private const string AppXamlCs = "src/StarMark.UI/App.xaml.cs";
    private const string Registry = "src/StarMark.UI/CommandPaletteCommands.cs";
    private const string PalettePartial = "src/StarMark.UI/MainWindow.CommandPalette.cs";
    private const string ActionsCs = "src/StarMark.UI/Helpers/WeeklyDigestActions.cs";
    private const string ExporterCs = "src/StarMark.Core/Exchange/WeeklyDigestExporter.cs";
    private const string KindTextCs = "src/StarMark.Abstractions/I18n/ActivityKindText.cs";
    private const string ActVm = "src/StarMark.UI/ViewModels/ActivityItemViewModel.cs";
    private const string ListExporterCs = "src/StarMark.Core/Exchange/StarListExporter.cs";
    private const string MarkdownTextCs = "src/StarMark.Core/Exchange/MarkdownText.cs";

    /// <summary>digest 一族 11 键（命令名/三节标题/三空态/导出按钮/回执两键/页脚），逐颗点名（台架规则）。</summary>
    private static readonly string[] FamilyKeys =
    [
        "digest.weekly",
        "digest.section.activity", "digest.section.new", "digest.section.revisit",
        "digest.empty.activity", "digest.empty.new", "digest.empty.revisit",
        "digest.export", "digest.exported", "digest.exportFailed",
        "digest.footer",
    ];

    /// <summary>带 {0} 的键：节标题三颗（行数）＋回执两颗（路径/异常消息是数据 ⇒ 走实参，✅P-178 口径）。</summary>
    private static readonly string[] PlaceholderKeys =
    [
        "digest.section.activity", "digest.section.new", "digest.section.revisit",
        "digest.exported", "digest.exportFailed",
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
        foreach (var key in PlaceholderKeys)
        {
            UiStrings.TryGet(key, out var entry);
            Assert.Contains("{0}", entry.Zh);
            Assert.Contains("{0}", entry.En);
            Assert.Contains("{0}", entry.Ja);
            // 英文列 ⛔ 混进汉字（「没翻」看着像翻了＝坑表 #526 那一族）
            Assert.Empty(Regex.Matches(entry.En, @"[\u4e00-\u9fff]"));
        }
        // 不带占位的键（命令名/空态/按钮/页脚）：混进 {0}，绑定层按无参渲染会把花括号原样上屏
        foreach (var key in new[]
                 {
                     "digest.weekly", "digest.empty.activity", "digest.empty.new",
                     "digest.empty.revisit", "digest.export", "digest.footer",
                 })
        {
            UiStrings.TryGet(key, out var entry);
            Assert.DoesNotContain("{0}", entry.Zh);
            Assert.DoesNotContain("{0}", entry.En);
            Assert.DoesNotContain("{0}", entry.Ja);
        }
    }

    // ────────── 节 B：命令面板入口（注册表＋执行器＋DI） ──────────

    [Fact]
    public void PaletteCommand_RegisteredNamedAndExecuted()
    {
        var reg = Code(ReadRepoFile(Registry));
        // 注册表行：键名即身份，图标跟着走
        Assert.Contains("new(\"digest.weekly\"", reg);
        var body = MethodBody(Code(ReadRepoFile(PalettePartial)), "public void RunPaletteCommand(string key)");
        // 执行器逐颗有 case：交回 Helper 那条唯一路（gist.palette 同款形——面板行名＝窗标题同一颗键）
        Assert.Contains("case \"digest.weekly\":", body);
        Assert.Contains("WeeklyDigestActions.ShowAsync(RootGrid.XamlRoot)", body);
        // 引擎进容器（DI 单例，与 StarListExporter 同生命周期）
        var app = Code(ReadRepoFile(AppXamlCs));
        Assert.Contains("AddSingleton<StarMark.Core.Exchange.WeeklyDigestExporter>()", app);
    }

    // ────────── 节 C：窗体形状（预览＋导出＋回执都在对话框里・一次性界面） ──────────

    [Fact]
    public void Window_PreviewExportReceiptInsideDialog_OneShotSurface()
    {
        var code = Code(ReadRepoFile(ActionsCs));
        // 宿主＝外部居中窗口（gist 收藏先例）：dedupeKey 防重、⛔ ContentDialog
        Assert.Contains("CenteredDialog.ShowContentAsync", code);
        Assert.Contains("dedupeKey: \"weekly-digest\"", code);
        Assert.Contains("cancelText: LocMessage.Of(\"dialog.close\")", code);
        // 预览念的就是将要导出的那一份：开窗前先 ExportMarkdownAsync，同一份真值递给预览与写盘
        Assert.Contains("await exporter.ExportMarkdownAsync(CancellationToken.None)", code);
        Assert.Contains("await File.WriteAllTextAsync(target, markdown)", code);
        // 回执两键各走各的臂：成功带路径、失败带异常消息——反馈内联（导出完窗还开着，结果要在眼前）
        Assert.Contains("\"digest.exported\"", code);
        Assert.Contains("\"digest.exportFailed\"", code);
        // 一次性界面 ⛔ Locale.Changed：开窗那一刻念成品字（关掉重开即新语言句），不碰订阅分母
        Assert.DoesNotContain("Locale.Changed", code);
        // 入口判据：xamlRoot null 直接回（gist 收藏同款口径——入口多一条，判据不许少一道）
        Assert.Contains("if (xamlRoot is null) return;", code);
    }

    // ────────── 节 D：导出路径（原生保存框＋提权兜底・复用备份区四句） ──────────

    [Fact]
    public void ExportPath_NativePickerWithElevatedFallback_ReusesBackupAreaWording()
    {
        var code = Code(ReadRepoFile(ActionsCs));
        // 普通权限走系统保存框：类型标签＝命令名那颗键（同一颗动作同一句话，.Render() 是合规出口——
        // FileTypeChoices 要字符串，即时消费的一次性 surface）
        Assert.Contains("new FileSavePicker()", code);
        Assert.Contains("LocMessage.Of(\"digest.weekly\").Render(), new[] { \".md\" }", code);
        // 建议名带时间戳（BackupStamp 那颗：文件名不是文案）
        Assert.Contains("starmark-digest-{DateTimeText.BackupStamp(DateTimeOffset.UtcNow)}.md", code);
        // 提权/宿主不可用退回应用内输入框：四句复用备份区现成键（⛔ 另立第二措辞——同一句话只许一颗键）
        Assert.Contains("Privilege.IsElevated()", code);
        Assert.Contains("CenteredDialog.PromptAsync", code);
        Assert.Contains("\"settings.data.exportTo\"", code);
        Assert.Contains("\"settings.data.pickerBlocked\"", code);
        Assert.Contains("\"settings.data.pathExample\"", code);
        Assert.Contains("\"settings.data.export\"", code);
        // 手输路径没扩展名补 .md：名字跟着内容走（清单导出同规）
        Assert.Contains("if (!Path.HasExtension(path)) path += \".md\";", code);
    }

    [Fact]
    public void FallbackPrompt_BlankInputNeverOverwritesDefaultPath()
    {
        var code = Code(ReadRepoFile(ActionsCs));
        // 空白输入只是"再来一次"：text 是带建议文件名的默认路径，若在空白分支写回 text = input，
        // 下一次输入框的占位与预填会被清空，用户失去可直接改一个字符的默认路径。
        Assert.Contains("var text = Path.Combine(BackupService.SnapshotDirectory, suggestedName);", code);
        Assert.Contains("defaultText: text", code);
        Assert.DoesNotContain("text = input", code);
    }

    // ────────── 节 E：一颗键一个主人（.cs 问的键量 .cs 语料，表不算） ──────────

    [Fact]
    public void CodeAskedKeys_AskedByTheirOwnersExactlyOnceInTheCorpus()
    {
        var corpus = string.Join("\n", ReadRepoUnder("src")
            .Where(f => !f.RelativePath.EndsWith("UiStrings.cs", StringComparison.Ordinal))
            .Select(f => f.Text));
        // digest.weekly 一键五用（同一颗动作同一句话）：注册表行名＋执行 case＋窗标题＋
        // 保存框类型标签＋markdown 大标题——键的五个面孔一颗心
        Assert.Equal(5, Count(corpus, "\"digest.weekly\""));
        // 其余十颗各只此一义一主人
        foreach (var key in new[]
                 {
                     "digest.section.activity", "digest.section.new", "digest.section.revisit",
                     "digest.empty.activity", "digest.empty.new", "digest.empty.revisit",
                     "digest.export", "digest.exported", "digest.exportFailed", "digest.footer",
                 })
            Assert.Equal(1, Count(corpus, "\"" + key + "\""));
    }

    // ────────── 节 F：事件名映射与转义的唯一主人 ──────────

    [Fact]
    public void KindMappingAndEscaping_HaveSingleOwners()
    {
        // 事件名映射收成一处（片378）：那张 13 臂 switch 只住在 ActivityKindText，
        // 活动页行模型与周报生成器都从它取件——同一颗事件两个名字（页里「收藏 Star」周报里「新增 Star」）从此无处发生
        Assert.Equal(1, ReadRepoUnder("src").Count(t => t.Text.Contains("static class ActivityKindText")));
        var map = Code(ReadRepoFile(KindTextCs));
        Assert.Equal(13, Count(map, "=> LocMessage.Of(\"activity.kind."));
        var vm = Code(ReadRepoFile(ActVm));
        Assert.Contains("ActivityKindText.MessageOf(k)", vm);
        var exporter = Code(ReadRepoFile(ExporterCs));
        Assert.Contains("ActivityKindText.MessageOf(e.Kind).Render()", exporter);
        // 证据行复用每日 star 卡那两颗句子（上次打开/从未打开过）：同一事实同一句话，⛔ 另立 digest 版措辞
        Assert.Contains("\"widget.dailystar.lastOpenedAt\"", exporter);
        Assert.Contains("\"widget.dailystar.neverOpened\"", exporter);
        // 转义收成一处（片378）：MarkdownText 是导出族公共格式规则的唯一主人，
        // StarListExporter 不再留 private 副本（改一份漏一份的漂移口子）
        Assert.Equal(1, ReadRepoUnder("src").Count(t => t.Text.Contains("static class MarkdownText")));
        var list = Code(ReadRepoFile(ListExporterCs));
        Assert.Contains("MarkdownText.EscapeLinkText(star.Title)", list);
        Assert.Contains("MarkdownText.SanitizeDescription(star.Subtitle)", list);
        Assert.DoesNotContain("private static string EscapeLinkText", list);
        Assert.Contains("MarkdownText.EscapeLinkText(title)", exporter);
    }
}
