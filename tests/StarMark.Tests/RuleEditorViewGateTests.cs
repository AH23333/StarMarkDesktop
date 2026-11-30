#nullable enable
using System;
using System.Linq;
using StarMark.Abstractions.I18n;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// ⑭·片330·P-320 第二刀（规则编辑器）的词门＋形状门：编辑器那扇独立窗（RuleEditorView）的
/// 屏幕字只许住在文案表里；坏 JSON ⛔ 落库（保存前过解析门）；订阅成对；窗名册去重；
/// 脏关窗/删行两处确认。测试工程引用不到 UI 层，结构按源码钉（坑表 #1020）。
/// <para>与 <see cref="RulesUiGateTests"/> 的分工：那一门钉<b>设置页那一卡</b>（两颗按钮＋回执行），
/// 这一门钉<b>编辑器窗本体</b>（rules.editor.* 那一族）。</para>
/// </summary>
public sealed class RuleEditorViewGateTests
{
    private const string View = "src/StarMark.UI/Views/RuleEditorView.cs";
    private const string Repo = "src/StarMark.Data/RuleRepository.cs";

    /// <summary>编辑器窗的 19 颗键（⑭·片330 立 18＋片331 补 discard）：标题复用
    /// settings.extend.rulesTitle ⛔ 在此列（同一件东西一个名字）；窗内的字逐颗点名——
    /// 计数型判据抓不到「换名」（台架规则 #164）。</summary>
    private static readonly string[] Keys =
    [
        "rules.editor.add", "rules.editor.name", "rules.editor.enabled",
        "rules.editor.conditions", "rules.editor.actions", "rules.editor.save", "rules.editor.delete",
        "rules.editor.discard", "rules.editor.saved", "rules.editor.nameMissing", "rules.editor.badJson",
        "rules.editor.saveFailed", "rules.editor.deleteFailed", "rules.editor.deleteConfirmTitle",
        "rules.editor.deleteConfirmBody", "rules.editor.loadFailed", "rules.editor.empty",
        "rules.editor.dirtyTitle", "rules.editor.dirtyBody",
    ];

    /// <summary>带机器事实的那四颗（JSON 原因/异常原文）：槽数＝实参数，读数⛔ 抄进句子。</summary>
    private static readonly (string Key, int Slots)[] ArgKeys =
    [
        ("rules.editor.badJson", 1), ("rules.editor.saveFailed", 1),
        ("rules.editor.deleteFailed", 1), ("rules.editor.loadFailed", 1),
    ];

    private static string CodeOf(string rel) => Code(ReadRepoFile(rel));

    private static string Quoted(string text) => "\"" + text + "\"";

    [Fact]
    public void EditorKeys_AreAllInTheTableInThreeLanguages()
    {
        foreach (var key in Keys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.False(string.IsNullOrWhiteSpace(entry.Zh), key + " 的中文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.En), key + " 的英文列是空的");
            Assert.False(string.IsNullOrWhiteSpace(entry.Ja), key + " 的日文列是空的");
        }
        // 键名单双向对账：⛔ 死键（在表里没人点名）
        var view = CodeOf(View);
        foreach (var key in Keys)
            Assert.Contains(Quoted(key), view);
    }

    [Fact]
    public void MachineFactKeys_AnswerInEveryLanguageWithExactSlots()
    {
        foreach (var (key, slots) in ArgKeys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            foreach (var text in new[] { entry.Zh, entry.En, entry.Ja })
                Assert.Equal(slots, text.Split(new[] { "{0}" }, StringSplitOptions.None).Length - 1);
            // 三语互异：同一颗键三行读数若相同，说明有一列是抄的（#165 那族假三语）
            Assert.Equal(3, new[] { entry.Zh, entry.En, entry.Ja }.Distinct().Count());
        }
    }

    [Fact]
    public void WindowTitleReusesTheCardKey_NoSecondWording()
    {
        var view = CodeOf(View);
        Assert.Contains("LocText.SetWindowTitle(win, \"settings.extend.rulesTitle\")", view);
        // ⛔ 另立第二份窗口标题键：同一件东西一个名字（表里也不许有那颗键）
        Assert.DoesNotContain("rules.editor.windowTitle", view);
        Assert.False(UiStrings.All.Any(e => e.Key == "rules.editor.windowTitle"), "窗口标题复用设置页那颗键，不许另立");
    }

    /// <summary>仓储四条腿点名：编辑器的增删改查全走 <see cref="StarMark.Data.RuleRepository"/>——
    /// 与引擎同一颗单例，⛔ 第二份仓储口径（另一份＝同一张表两套防重/清账语义）。</summary>
    [Fact]
    public void RepositoryExposesAllFourEditorLegs()
    {
        var repo = CodeOf(Repo);
        Assert.Contains("Task<IReadOnlyList<RuleRowRecord>> ListRulesAsync", repo);
        Assert.Contains("Task<long> AddRuleAsync", repo);
        Assert.Contains("Task UpdateRuleAsync", repo);
        Assert.Contains("Task DeleteRuleAsync", repo);
        // 清单读面交原文（RuleRowRecord 的字段名就是证据：ConditionsJson/ActionsJson 是 string）
        Assert.Contains("record RuleRowRecord(long Id, string Name, bool Enabled, string ConditionsJson, string ActionsJson, int Priority)", ReadRepoFile(Repo));
    }

    /// <summary>台账跟着规则走——改条件/动作才清（仓储那一臂的行为证人在
    /// <see cref="RuleRepositoryCrudTests"/>；这里钉的是「清的判据＝JSON 变了」那一行源码形状）。</summary>
    [Fact]
    public void UpdateClearsTheLedgerOnlyWhenJsonChanged()
    {
        var update = MethodBody(CodeOf(Repo), "public async Task UpdateRuleAsync");
        Assert.Contains("string.Equals(oldCond, conditionsJson, StringComparison.Ordinal)", update);
        Assert.Contains("string.Equals(oldAct, actionsJson, StringComparison.Ordinal)", update);
        Assert.Contains("DELETE FROM rule_runs WHERE rule_id = @id", update);

        var delete = MethodBody(CodeOf(Repo), "public async Task DeleteRuleAsync");
        Assert.Contains("DELETE FROM rule_runs WHERE rule_id = @id", delete);   // 删规则先清台账（外键开着不清必撞）
        Assert.Contains("DELETE FROM rules WHERE id = @id", delete);
    }

    /// <summary>坏 JSON ⛔ 落库：保存那一按先过解析门，且解析配置与仓储同一套
    /// （大小写不敏感/跳注释/容尾逗号——两边的「合法」必须说得通同一句话）。</summary>
    [Fact]
    public void EditorValidatesJsonBeforeSavingWithTheRepositoryOptions()
    {
        var view = CodeOf(View);
        Assert.Contains("JsonSerializer.Deserialize<RuleCondition>(conditionsJson, JsonOpts)", view);
        Assert.Contains("JsonSerializer.Deserialize<List<RuleActionDef>>(actionsJson, JsonOpts)", view);
        Assert.Contains("PropertyNameCaseInsensitive = true", view);
        Assert.Contains("ReadCommentHandling = JsonCommentHandling.Skip", view);
        Assert.Contains("AllowTrailingCommas = true", view);
        // 坏 JSON 的回执走 badJson 那颗键（⛔ 静默吞掉——用户点了保存而句子没变脸＝按钮白点）
        Assert.Contains("LocMessage.Of(\"rules.editor.badJson\", bad)", view);
    }

    /// <summary>订阅成对＋重贴的禁项：换语言只许按信箱重贴「键＋实参」的回执——
    /// ⛔ 回库重读（语言变了，数据没变）、⛔ 重建可视树（与八扇窗同一条口径）。</summary>
    [Fact]
    public void LocaleSubscriptionIsPairedAndRepaintOnly()
    {
        var view = CodeOf(View);
        Assert.Contains("Locale.Changed += RebuildWords;", view);
        Assert.Contains("Locale.Changed -= RebuildWords;", view);
        var rebuild = MethodBody(view, "void RebuildWords");
        Assert.Contains("foreach (var paste in wordRefreshers) paste();", rebuild);
        Assert.DoesNotContain("ListRulesAsync", rebuild);          // ⛔ 借换语言之名回库再捞一遍
        Assert.DoesNotContain("new ", rebuild);                    // ⛔ 顺手重建可视树
        Assert.DoesNotContain("InitializeComponent", rebuild);
    }

    /// <summary>窗名册去重＋脏关窗确认：编辑器只此一扇（已开→唤到前台）；
    /// 有没保存的改动时关窗先拦后问（ConfirmAsync），确认丢弃才真关。</summary>
    [Fact]
    public void SingleWindowRosterAndDirtyCloseConfirmation()
    {
        var view = CodeOf(View);
        Assert.Contains("private static Window? _open;", view);
        Assert.Contains("_open.Activate();", view);
        Assert.Contains("e.Cancel = true;", view);                                  // 先拦住
        Assert.Contains("LocMessage.Of(\"rules.editor.dirtyTitle\")", view);
        Assert.Contains("LocMessage.Of(\"rules.editor.dirtyBody\")", view);
        Assert.Contains("LocMessage.Of(\"rules.editor.deleteConfirmTitle\")", view); // 删行也问
        Assert.Contains("LocMessage.Of(\"rules.editor.deleteConfirmBody\")", view);
        Assert.Contains("CenteredDialog.ConfirmAsync(", view);
        // Esc 与关闭钮走同一条脏确认路（⛔ 各写各的＝两套口径）
        Assert.Contains("VirtualKey.Escape", view);
    }

    /// <summary>新卡模板＝安全空组：空条件组（匹配零条＝false）＋空动作表——
    /// 「新增」那一按 ⛔ 生成一段能误伤的示例条件。</summary>
    [Fact]
    public void NewCardTemplateIsASafeEmptyGroup()
    {
        var view = CodeOf(View);
        Assert.Contains("\"{\\\"logic\\\":\\\"AND\\\",\\\"conditions\\\":[]}\"", view);
        Assert.Contains("\"[]\"", view);
    }

    /// <summary><b>真伤反钉（片331）</b>：空态行此前建了、RefreshEmptyHint 也切了它的可见性，
    /// 却从没挂进可视树——清单空时用户看见的是一片空白，「点新增建第一条」那句指路话永远出不了屏。
    /// 挂树那一行必须真在源里；只切可见性不挂树＝切的是一棵不在屏上的树。</summary>
    [Fact]
    public void EmptyHintRowIsActuallyMountedInTheListHost()
    {
        var view = CodeOf(View);
        Assert.Contains("listHost.Children.Add(emptyHint)", view);
        // 空态行的开关还是那颗 RefreshEmptyHint（清单真空才见），挂树与显隐两清
        var refresh = MethodBody(view, "void RefreshEmptyHint");
        Assert.Contains("emptyHint.Visibility", refresh);
    }

    /// <summary>未落库那张卡的「删除」钮读作「丢弃这张」（丢的是草稿，不是库里的行）；
    /// 保存成功（INSERT 拿到真 id）那一刻改口「删除」——同一颗钮，词跟着语义走（片331）。</summary>
    [Fact]
    public void NewCardDiscardButtonSemanticsUntilPersisted()
    {
        var view = CodeOf(View);
        Assert.Contains("LocText.SetKey(deleteBtn, id == 0 ? \"rules.editor.discard\" : \"rules.editor.delete\")", view);
        Assert.Contains("LocText.SetKey(c.DeleteBtn, \"rules.editor.delete\")", view);
    }

    /// <summary>键盘两只手（片331）：Ctrl＋S 保存的是<b>焦点所在</b>那张卡——沿可视树上溯认卡根，
    /// ⛔ 猜「最后一张」（清单一长，焦点与清单尾各有各的主）；JSON 框 Tab＝缩进两空格，
    /// 但 Ctrl/Shift＋Tab 不拦——仍走焦点路（⛔ 把打字的人锁死在框里）。</summary>
    [Fact]
    public void KeyboardShortcutsServeTheFocusedCard()
    {
        var view = CodeOf(View);
        // Ctrl＋S 的落点：FocusedCard 认的是卡根，⛔ 拿索引猜
        Assert.Contains("ReferenceEquals(c.Root, focused)", view);
        var save = MethodBody(view, "async Task SaveAsync");
        Assert.DoesNotContain("cards[^1]", save);                    // ⛔ 保存「最后一张」的猜测路
        // Tab 缩进与逃生门：改字进框、Ctrl/Shift＋Tab 出框
        var jsonBox = MethodBody(view, "static TextBox MakeJsonBox");
        Assert.Contains("VirtualKey.Tab", jsonBox);
        Assert.Contains("IsCtrlDown() || IsShiftDown()", jsonBox);
        Assert.Contains("box.Text[..start] + \"  \" + box.Text[(start + len)..]", jsonBox);
    }

    /// <summary>回执三件事（片331）：分色（错误＝Critical 红・成功＝Success 绿——
    /// 全灰分不出成败）；出错回执把焦点带给出错的框（缺名→名称框・坏 JSON→出错那段）；
    /// 保存进行中按钮禁用（双击＝新卡两行 INSERT）；用户一改字，成功族的旧回执退场
    /// （「已保存」停在屏上＝谎报现状），错误族留着指路。</summary>
    [Fact]
    public void ReceiptsAreColoredFocusFollowsTheErrorAndDoubleClickIsGuarded()
    {
        var view = CodeOf(View);
        Assert.Contains("SystemFillColorCriticalBrush", view);
        Assert.Contains("SystemFillColorSuccessBrush", view);
        // 焦点跟着错走：坏 JSON 的回执交出出错的那颗框
        Assert.Contains("badBox?.Focus(FocusState.Keyboard)", view);
        // 防双击双写：保存进行中那颗钮禁到 finally
        Assert.Contains("c.SaveBtn.IsEnabled = false;", view);
        // 旧回执退场：只退成功族
        var clear = MethodBody(view, "public void ClearTransientStatus");
        Assert.Contains("if (StatusIsError) return;", clear);
    }

    /// <summary>窗口地板（片331）：AppWindow 没有原生最小尺寸一说，缩穿 560×420（按缩放折算）
    /// 由 Changed 钳回——780×640 是开窗尺不是枷锁，但缩成 unusable 那一路必须有人拦。</summary>
    [Fact]
    public void WindowNeverShrinksBelowTheUsableFloor()
    {
        var view = CodeOf(View);
        Assert.Contains("win.AppWindow.Changed", view);
        Assert.Contains("if (!e.DidSizeChange) return;", view);
        Assert.Contains("win.AppWindow.Resize(new SizeInt32(Math.Max(sz.Width, minW), Math.Max(sz.Height, minH)))", view);
    }
}
