#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using StarMark.Abstractions.I18n;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 批次 WI-41（P-169 ① 最后一格 ＝ P-188 第四刀·AI 那一栏）的闸门：<b>整栏那 71 颗键只许住在表里</b>
/// （另有一颗 <c>settings.engine.sizeApprox</c> 住在 <c>settings.engine.*</c> 门下，由 ③ 那一格单独盯）。
/// <para>⚠ 名单在 ✅WI-63 加过一颗（<c>settings.ai.result.noneBecause</c>＝P-195 他裁"要补上屏出口"那一刀），故 70 → 71。</para>
/// <para>
/// 射程＝<b>落在 AI 那一屏上的每一行 UI 层屏幕字</b>，按屏幕宿主划⛔ 按我原先那份名单划：
/// 除 <c>SettingsPage.Ai.cs</c>／<c>SettingsPage.AiUsage.cs</c>／<c>SettingsPage.Engine.cs</c> 三档，
/// 还含 <c>Services/AiClassifyService.cs</c>（状态回调用 <c>onStatus</c> 直接递给 <c>AiStatusText</c> 那 8 行）
/// 与 <c>Helpers/SettingsStore.Ai.cs</c>（消毒原因那句回给 <c>AiTimeoutNoteText</c> 那 2 行）——
/// ⚠ 那两档从前⛔ 在这把尺里：<b>P-188 的名单只走了 Views＋ViewModels 两棵目录</b>（见
/// <c>bin/WI59/census_59a.py</c> 的 <c>for d in (...)</c>），本批按屏幕宿主补进来（登记在账本 P-188 补记）。
/// </para>
/// <para>
/// <b>本批刻意没动的两类</b>：<c>AiGroupRow.TagLine/ItemLine</c> 那 3 行是「数据项＋模板」，
/// 换语言那一刻没有东西会重贴绑定（✅P-175 缺口②，归 WI-40-3）；<c>NameOf</c> 那 4 行进的是<b>发给模型的提示词</b>，
/// ⛔ 上屏幕（与 <c>AiClassify.cs</c> 那 25 行提示词同一口径）。两者各由下面一格钉住"没被半搬"。
/// </para>
/// <para>
/// 机制⛔ 新东西：交「键＋实参」＋ <c>LocText.SetMessage</c> 是 ✅WI-61b/c 走通的门，
/// 组合句交可空槽是 ✅WI-61c 那颗 <c>settings.data.autoBackupSentence</c> 的门，
/// 跨层成品字走 <c>common.rawValue</c> 是 ✅WI-61d 那颗门的第二次使用。
/// 设置页仍⛔ 成为第十位 <c>Locale.Changed</c> 主人——重贴归 <c>LocText</c> 那唯一一处全局订阅。
/// </para>
/// <para>颗数一律现读（<c>bin/WI41/census_41.txt</c>／<c>bin/WI41/sites_41_after.txt</c>，2026-10-10 现场），⛔ 凭记忆（#159/#160）。</para>
/// </summary>
[Collection("LocaleGlobal")]
public sealed class AiWordGateTests : IDisposable
{
    private const string Ai = "src/StarMark.UI/Views/SettingsPage.Ai.cs";
    private const string Usage = "src/StarMark.UI/Views/SettingsPage.AiUsage.cs";
    private const string Engine = "src/StarMark.UI/Views/SettingsPage.Engine.cs";
    private const string Store = "src/StarMark.UI/Helpers/SettingsStore.Ai.cs";
    private const string Service = "src/StarMark.UI/Services/AiClassifyService.cs";
    private const string PageXaml = "src/StarMark.UI/Views/SettingsPage.xaml";

    /// <summary>本批交进表里的键，逐颗点名（计数型判据抓不到"换名"＝#164）。</summary>
    private static readonly string[] Keys =
    {
        "settings.ai.status.configBlocked",
        "settings.ai.status.whereHint",
        "settings.ai.status.cancellingProbe",
        "settings.ai.status.probing",
        "settings.ai.status.probeCancelled",
        "settings.ai.status.probeFailed",
        "settings.ai.status.organiseBlocked",
        "settings.ai.status.estimating",
        "settings.ai.status.preparing",
        "settings.ai.status.batchDone",
        "settings.ai.status.stoppedWithLeft",
        "settings.ai.status.organiseFailed",
        "settings.ai.status.stopping",
        "settings.ai.status.writeFailed",
        "settings.ai.status.usageReadFailed",
        "settings.ai.status.budgetSaveFailed",
        "settings.ai.status.unpauseFailed",
        "settings.ai.fillModel",
        "settings.ai.batchLimits",
        "settings.ai.timeoutNote",
        "settings.ai.timeoutBlank",
        "settings.ai.timeoutNotInt",
        "settings.ai.timeoutOutOfRange",
        "settings.ai.timeoutStoredOutOfRange",
        "settings.ai.confirm.title",
        "settings.ai.confirm.detailRuled",
        "settings.ai.confirm.detailPlain",
        "settings.ai.confirm.body",
        "settings.ai.confirm.go",
        "settings.ai.result.full",
        "settings.ai.result.none",
        "settings.ai.result.noneBecause",
        "settings.ai.result.count",
        "settings.ai.result.missing",
        "settings.ai.result.unknown",
        "settings.ai.result.dropped",
        "settings.ai.result.droppedWith",
        "settings.ai.result.stopped",
        "settings.ai.result.failed",
        "settings.ai.result.failedWith",
        "settings.ai.result.truncated",
        "settings.ai.result.tail",
        "settings.ai.resumeIdle",
        "settings.ai.resumeCount",
        "settings.ai.applyScopeAll",
        "settings.ai.applyScopeGroup",
        "settings.ai.tagJoin",
        "settings.ai.applyNothing",
        "settings.ai.applyDone",
        "settings.ai.applyNoop",
        "settings.ai.rejectedAll",
        "settings.ai.rejectedOne",
        // P-90「整批撤销」一族（片240）：确认框三颗＋两句读数。按钮那颗 settings.ai.undo 是静态键
        // （XAML 挂 LocText.Key，与 settings.ai.start 同族），由 AiUndoWiringGateTests ⑥ 对账，⛔ 进这份名单。
        "settings.ai.undoConfirm.title",
        "settings.ai.undoConfirm.body",
        "settings.ai.undoConfirm.go",
        "settings.ai.undoDone",
        "settings.ai.undoNone",
        "settings.ai.usage.warnNote",
        "settings.ai.usage.warnRejected",
        "settings.ai.usage.noLedger",
        "settings.ai.usage.noneThisMonth",
        "settings.ai.usage.window",
        "settings.ai.usage.estimated",
        "settings.ai.usage.featureJoin",
        "settings.ai.usage.featureBlock",
        "settings.ai.usage.full",
        "settings.ai.usage.warnTail",
        "settings.ai.usage.pausedWithButton",
        "settings.ai.usage.paused",
        "settings.ai.service.loadingCandidates",
        "settings.ai.service.nothingToOrganise",
        "settings.ai.service.customRulesIgnored",
        "settings.ai.service.deduped",
        "settings.ai.service.planRuled",
        "settings.ai.service.planPlain",
        "settings.ai.service.budgetTripped",
        "settings.ai.service.budgetBlocked",
        "settings.ai.service.channelBlocked",
        // 片356·P-311 第四刀：整理重入闸撞上时那句（手动整理 × star 自动 AI 分类腿并发，后来者原路返回）。
        "settings.ai.service.organiseBusy",
    };

    /// <summary>那五档里"这一格的话"⛔ 再由宿主或标记贴第二遍。</summary>
    private static readonly string[] Cells =
    {
        "AiStatusText", "AiUsageText", "AiWarnRatioNoteText", "AiTimeoutNoteText", "AiBatchLimitsText",
    };

    private readonly AppLanguage _before = Locale.Current;
    public void Dispose() => Locale.TrySet(_before);

    private static string CodeOf(string rel) => SourceGate.Code(SourceGate.ReadRepoFile(rel));

    /// <summary>五档合起来才是这一栏的语料：只数三档 Views 会漏掉本批补进来的那两档（＝射程那一课）。</summary>
    private static string AllSources() =>
        string.Join("\n", new[] { CodeOf(Ai), CodeOf(Usage), CodeOf(Engine), CodeOf(Store), CodeOf(Service) });

    /// <summary>点名形状：<b>名单里已是整颗键</b>（由 <c>table_41</c> 现生成，⛔ 手打也⛔ 在这里再补前缀——
    /// 补了就是 <c>settings.ai.settings.ai.…</c>，而"表里没有这一行"听起来像表漏了）。
    /// 整颗键连<b>收尾那颗引号</b>一起数——⛔ 只认 <c>LocMessage.Of(</c> 打头：两颗连接键是当<b>第一颗实参</b>
    /// 交给 <c>LocMessage.Fold(…)</c> 的（✅片116／P-196 那位折叠主人；它要的是键，不是成品句）。收尾引号也⛔ 省：省了 <c>result.dropped</c>
    /// 会把 <c>result.droppedWith</c> 也算成自己点的名。（34 就是双引号：⛔ 在本档再叠一层反斜杠转义，
    /// 生成器与 C# 两头都要数引号，本批已经在这里数错过两次。）</summary>
    private static string Of(string key) => (char)34 + key + (char)34;

    /// <summary>出现次数：整颗 needle 一起数（⛔ 按行或按字符类数＝#149 那一族假读数）。</summary>
    private static int Times(string haystack, string needle) =>
        haystack.Length == 0 || needle.Length == 0 ? 0 : haystack.Split(new[] { needle }, StringSplitOptions.None).Length - 1;

    /// <summary>①颗数：名单长度当场对平（这颗数的是<b>我自己抄进本档的那一串</b>，加一颗不登记就红）。
    /// 72（片234 后）→ 77：P-90「整批撤销」补入五颗（确认框三颗＋两句读数）。
    /// 77 → 78：P-298 丙补入 <c>result.truncated</c>——Ok 但被输出帽切过的批也要上状态行。
    /// 78 → 79：片356·P-311 第四刀补入 <c>organiseBusy</c>——重入闸撞上时后来者念的那句。</summary>
    [Fact]
    public void TheRosterHasExactlyTheKeysThisBatchHandedIn()
    {
        Assert.Equal(79, Keys.Length);
        Assert.Equal(79, Keys.Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>②双向对账：每颗在表里恰好一行、在五档里恰好被点名一次、在标记里一次都没有。</summary>
    [Fact]
    public void EveryKeyIsDeclaredOnceAndNamedExactlyOnce()
    {
        var all = AllSources();
        var xaml = SourceGate.ReadRepoFile(PageXaml);
        foreach (var key in Keys)
        {
            Assert.Single(UiStrings.All, entry => entry.Key == key);
            Assert.Equal(1, Times(all, Of(key)));
            Assert.Equal(0, Times(xaml, key));        // 句子⛔ 由标记挂：这一栏那几格全是代码当场算的
        }
    }

    /// <summary>③形状禁项：那五格⛔ 再直接写字，回型⛔ 悄悄退回 <c>string</c>。</summary>
    [Fact]
    public void ThoseFiveCellsHandIdentitiesAndNotSentences()
    {
        var all = AllSources();
        foreach (var cell in Cells)
        {
            Assert.Equal(0, Times(all, cell + ".Text = \""));
            Assert.Equal(0, Times(all, cell + ".Text = $\""));
        }
        Assert.Equal(0, Times(all, "AiFillModelButton.Content = \""));
        Assert.Equal(0, Times(all, "AiResumeButton.Content = \""));
        Assert.Contains("private async Task ApplyAsync(ClassifyPlan plan, LocMessage label)", CodeOf(Ai));
        Assert.Contains("public (int Seconds, LocMessage? Reason) LoadAiBatchTimeout", CodeOf(Store));
        // 片259 改口一处：OrganiseOutcome 的收尾从 FirstError 换成 FirstFailure（致命型分型随同一批带出——
        // 卡顶状态横幅靠它判"该不该上"，只有那句话没有分型时界面无从判起）。两行一起钉：收尾对、分型在。
        // P-298 丙再补一格：TruncatedBatches（Ok 但被帽切过的批数）排在 FirstFailure 之后收尾——
        // 「没答完」与「批坏了」是两句话，这一格钉的是它们也分属两颗键。
        Assert.Contains("    LocMessage? FirstError,", CodeOf(Service));
        Assert.Contains("    AiFailureKind FirstFailure = AiFailureKind.Unknown,", CodeOf(Service));
        Assert.Contains("    int TruncatedBatches = 0)", CodeOf(Service));
        Assert.Contains("int limit, Action<LocMessage> onStatus,", CodeOf(Service));
        Assert.Contains("private static LocMessage Describe(OrganiseOutcome outcome)", CodeOf(Ai));
        Assert.Contains("private static LocMessage DescribeFixedBatchLimits()", CodeOf(Ai));
        // ✅片116／P-196：这一档原先自己写的那颗私有 <c>Joined(parts, joinKey)</c> 退休了——"n 颗怎么折"只住 Abstractions 那位主人，
        // 两个调用点改为直接递键。这一格钉的是"这一档⛔ 再有本地折叠"：只问 Fold 在而⛔ 问旧那一形在不在，
        // 会把搬走一半的写法读成通过（坑表 #1020 那颗"撞对"）。
        Assert.DoesNotContain("Joined(", CodeOf(Ai), StringComparison.Ordinal);
        Assert.Contains("LocMessage.Fold(\"settings.ai.tagJoin\"", CodeOf(Ai), StringComparison.Ordinal);
        Assert.DoesNotContain("Joined(", CodeOf(Usage), StringComparison.Ordinal);
        Assert.Contains("LocMessage.Fold(\"settings.ai.usage.featureJoin\"", CodeOf(Usage), StringComparison.Ordinal);
        // 「约」那颗词从前坐在数据实参里（`（约 1.2 MB）` 整块交进 deleteBody 的槽）⇒ 换语言它还是中文。
        Assert.Contains("Of(\"settings.engine.sizeApprox\", FileSizeText.Human(bytes))", CodeOf(Engine));
    }

    /// <summary>
    /// ④组合句⛔ 退回"代码里拼一句"。
    /// <para>那两句长话（一轮整理的汇总、用量面板那一长行）从前是 <c>text +=</c> 一段一段接出来的：
    /// 交表时最容易做成"外层还是拼接、只把每段换成 <c>Locale.T</c>"——那样换语言那一刻仍然只有<b>外层那句</b>被重贴，
    /// 而外层早在算出来那一瞬定稿 ⇒ 屏幕上留的是上一次的语言（＝P-188 那个原始缺陷的换皮形状）。</para>
    /// </summary>
    [Fact]
    public void TheComposedSentencesJoinThroughKeysNotThePlusOperator()
    {
        var all = AllSources();
        // 禁的是"逐段拼接"那个形状：种句⛔ 再从一个字面量开出来（`var text = "` 是梯子头，
        // ⛔ 写裸的 `var text = `——本栏另有两处把输入框的当前文本读进局部，那不是梯子，误伤会把闸门拗成背字符串）。
        Assert.Equal(0, Times(CodeOf(Ai), "text += "));
        Assert.Equal(0, Times(CodeOf(Ai), "var text = " + (char)34));
        Assert.Equal(0, Times(CodeOf(Usage), "text += "));
        Assert.Equal(0, Times(CodeOf(Usage), "var text = " + (char)34));
        Assert.Equal(0, Times(CodeOf(Service), "status += "));
        Assert.DoesNotContain("string.Join(\"；\"", all, StringComparison.Ordinal);
        Assert.Contains("LocMessage.Of(\"settings.ai.result.full\"", CodeOf(Ai));
        Assert.Contains("LocMessage.Of(\"settings.ai.usage.full\"", CodeOf(Usage));
    }

    /// <summary>⑤那颗确认框改道收身份的工厂；裸 <c>ContentDialog</c>⛔ 再在这条路上出现。</summary>
    [Fact]
    public void TheEstimateDialogGoesThroughTheDialogFactory()
    {
        var confirm = SourceGate.MethodBody(CodeOf(Ai), "private async Task<bool> ConfirmOrganiseAsync");
        Assert.Contains("CenteredDialog.ConfirmAsync(", confirm);
        Assert.Contains("dedupeKey: \"aiorganiseconfirm\"", confirm);
        Assert.Equal(0, Times(confirm, "new ContentDialog"));
        Assert.Equal(0, Times(confirm, "ContentDialogButton."));
        //  ⚠ 改口（账本 P-188 补记）：那格从前指着「token 预算与用量」——那五个字只活在两份注释里，屏幕上从来没有它。
        Assert.DoesNotContain("token 预算与用量", CodeOf(Ai));
    }

    /// <summary>
    /// ⑥语言读数：每颗键三语都答话、槽数三列一致，实参⛔ 被吞也⛔ 露 <c>{0}</c>。
    /// <para>槽数由<b>那一行自己</b>报出来（⛔ 在这里再抄一份手打的数＝第二份事实源）；
    /// 真正独立的那一条是"三列给的槽必须一模一样"，它由 <see cref="I18nContractTests"/> 与本格一起守。</para>
    /// </summary>
    [Fact]
    public void TheSentencesAnswerInEveryLanguageAndCarryTheirReadouts()
    {
        var languages = new[] { AppLanguage.Chinese, AppLanguage.English, AppLanguage.Japanese };
        foreach (var key in Keys)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            var slots = Slots(entry.Zh);
            Assert.Equal(slots, Slots(entry.En));
            Assert.Equal(slots, Slots(entry.Ja));
            if (slots.Length == 0) continue;
            var args = slots.Select(i => (object)("M" + i)).ToArray();
            var said = new List<string>();
            foreach (var language in languages)
            {
                Locale.TrySet(language);
                Assert.Equal(language, Locale.Current);   // ⛔ 拿 TrySet 的返回值当"换没换到"（#112）
                var text = Locale.Fmt(key, args);
                Assert.DoesNotContain("{", text);
                Assert.DoesNotContain("}", text);
                Assert.Contains("M0", text);              // 实参进了槽，⛔ 被句子吞掉
                said.Add(text);
            }
            Assert.NotEmpty(said);
        }

        static int[] Slots(string text) =>
            System.Text.RegularExpressions.Regex.Matches(text, "\\{(\\d+)\\}")
                .Select(m => int.Parse(m.Groups[1].Value)).Distinct().OrderBy(i => i).ToArray();
    }

    /// <summary>
    /// ⑦这一族⛔ 半搬，两个方向各钉一条：<b>组行那两句整句走表</b>，而<b>发给模型的那四行⛔ 上屏幕</b>。
    /// <para>它们的失效方向是同一种"做了一半"：前者半搬＝同一行里两种语言（换语言那一刻还停在构造期拼好的成品字上），
    /// 后者半搬＝把提示词当成界面词，长出一堆⛔ 有人问的键（✅WI-61c 那颗
    /// <c>TheFourCrossLayerRowsAreNeitherHalfTranslatedNorPasted</c> 同一口径）。</para>
    /// <para><b>这一格的口径随批次改过</b>：批次 WI-41 立它时那两句"本批刻意没动"，钉的是旧形状；
    /// 批次 WI-40-3b 片2 把第二位宿主落完 ⇒ 判据换成"整句走＋⛔ 退回成品字"，⛔ 留着旧那句当"看着像有守门"（#195）。</para>
    /// </summary>
    [Fact]
    public void TheGroupRowsAreMovedWholesaleWhileThePromptDataStaysUntranslated()
    {
        var ai = CodeOf(Ai);
        var row = SourceGate.MethodBody(ai, "public AiGroupRow(TagGroup group, IReadOnlyList<TagProposal> proposals)");
        // 那两句交出的是「键＋实参」，两条编号句各一颗键（超过六颗那一档另有一颗，⛔ 在代码里拼那句尾巴）：
        Assert.Contains("LocMessage.Of(\"settings.ai.groupTagLine\"", row, StringComparison.Ordinal);
        Assert.Contains("LocMessage.Of(\"settings.ai.groupItemLine\"", row, StringComparison.Ordinal);
        Assert.Contains("LocMessage.Of(\"settings.ai.groupItemLineMore\"", row, StringComparison.Ordinal);
        // 旧写法⛔ 回来（在构造期把两句拼成成品字＝换语言那一刻整栏停在上一门）：
        Assert.DoesNotContain("string.Join(\"、\"", row, StringComparison.Ordinal);
        Assert.DoesNotContain("条目编号", ai, StringComparison.Ordinal);       // 字面只在表里一份
        Assert.DoesNotContain("…（共 ", ai, StringComparison.Ordinal);         // 同上：那句尾巴也⛔ 在代码里
        // 这一栏⛔ 自己长出第四位 Locale.Changed 主人——重贴归宿主那一拍（每位主人成对那颗闸门在 SettingsExtendWordGateTests 点名）
        Assert.Equal(0, Times(ai, "Locale.Changed +="));

        // 模板那两头仍由绑定递出去：它们⛔ 是 LocText 的注册槽（容器会被回收＝坑表 #447），靠行模型的 PropertyChanged 重贴
        var xaml = SourceGate.ReadRepoFile(PageXaml);
        Assert.Contains("Text=\"{Binding TagLine}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Text=\"{Binding ItemLine}\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("{x:Bind TagLine", xaml, StringComparison.Ordinal);   // ⛔ 换成 x:Bind（默认 OneTime＝又变回快照）
        Assert.DoesNotContain("{x:Bind ItemLine", xaml, StringComparison.Ordinal);

        var nameOf = SourceGate.MethodBody(CodeOf(Service), "private static string NameOf(Item item)");
        Assert.Contains("ItemType.File => \"本地文件\"", nameOf);   // 那是发给模型的提示词数据，⛔ 上屏幕
        Assert.Equal(0, Times(CodeOf(Service), "\"settings.ai.kind"));
    }

    /// <summary>
    /// ⑧跨层那扇门只此一道：本栏把别层念完的句子交回界面时，一律走 <c>common.rawValue</c>，
    /// 且⛔ 在这一栏里再长出第二道（那意味着有人开始把成品字往骨架上直接拼）。
    /// </summary>
    [Fact]
    public void CrossLayerSentencesAllComeThroughTheOneRawValueDoor()
    {
        var all = AllSources();
        const string door = "LocMessage.Of(\"common.rawValue\"";
        // 现场数（bin/WI403b/door_403b2.txt，2026-10-11 本批之后重跑同一颗尺）：Ai 9 ＋ AiUsage 4 ＋ Service 2 ＝ 15
        // 现场数（<b>片7 之后重跑同一颗尺</b>）：15 → 9。少掉那六处不是"门被拆了"，是<b>过门的不再是词</b>：
        // AiSettings.Problem()／DescribeWhere()、probe.Report、firstBad.Error 都改成交键（✅P-193 片7），
        // 留在门里的只剩异常正文、服务响应体、URL 这类<b>机器事实</b>——那才是这道门本来的用途。
        // 片240（P-90 整批撤销）：仍是 9——撤销的 catch 没有另开第二道门，「应用」与「撤销」
        // 的失败句收进同一颗 ShowWriteFailed（一颗键一个主人），过门的还是原来那一发。
        // 片425：9 → 10——AutoClassifyStarsAsync 整腿收编后，回口第一失败腿带的异常正文
        // 也走这道门（机器事实，正是它本来的用途），门仍只此一道。
        Assert.Equal(10, Times(all, door));
        // 每一处都必须在实参位上（⛔ 把成品字当整句贴：那正是 P-188 的确证形状）。
        Assert.Contains("LocText.SetMessage(AiStatusText, probe.Report)", CodeOf(Ai));
        // ⛔ 退回成品字：那三句再套一道数据门＝语言又被冻回产地（＝本条那一族的失效方向）⇒ 逐股钉住它们走的是键
        Assert.Contains("LocMessage.Of(\"settings.ai.status.configBlocked\", bad)", CodeOf(Ai));
        Assert.DoesNotContain("configBlocked\", LocMessage.Of(\"common.rawValue\"", CodeOf(Ai));
        Assert.Contains("LocMessage.Of(\"settings.ai.status.organiseBlocked\", bad)", CodeOf(Ai));
        Assert.DoesNotContain("LocMessage.Of(\"common.rawValue\", settings.DescribeWhere())", CodeOf(Ai));
        Assert.DoesNotContain("LocMessage.Of(\"common.rawValue\", bad)", CodeOf(Ai));
        Assert.Contains("LocMessage.Of(\"settings.ai.service.channelBlocked\", bad)", CodeOf(Service));
        Assert.DoesNotContain("LocMessage.Of(\"common.rawValue\", firstBad.Error)", CodeOf(Service));
    }

    /// <summary>⑨纯胶水那四颗⛔ 被"为了不同形"改掉：三列同形／中日同形是<b>事实</b>，不是没翻。</summary>
    [Fact]
    public void TheGlueKeysSayTheSameThingInAllThreeLanguages()
    {
        Row("settings.ai.result.full", "{0}{1}{2}{3}{4}{5}{6}{7}");   // P-298 丙：{6}＝没答完那半句，{7}＝尾巴
        Row("settings.ai.usage.full", "{0}{1}{2}{3}");
        Row("settings.ai.tagJoin", "{0}、{1}", "{0}, {1}", "{0}、{1}");
        Row("settings.ai.groupJoin", "、", ", ", "、");
        Row("ai.preview.join", "、", ", ", "、");       // 片7：模型名那一串的连接号（LocJoin 拿这颗键的值当分隔符）
        Row("ai.preview.list", "{0}{1}");              // 片7：纯骨架——"那一串"与"也许没有的后半句"并起来
        Row("settings.ai.usage.featureBlock", "。{0}。", ". {0}.", "。{0}。");

        static void Row(string key, string zh, string? en = null, string? ja = null)
        {
            Assert.True(UiStrings.TryGet(key, out var entry), "表里没有 " + key);
            Assert.Equal(zh, entry.Zh);
            Assert.Equal(en ?? zh, entry.En);
            Assert.Equal(ja ?? zh, entry.Ja);
        }
    }
    /// <summary>
    /// ⑩ 那三颗新键<b>真跑得念一遍</b>：三语各渲染一次，槽全填满、三语互不相同；期望⛔ 抄表里的措辞＝现取同一颗键（#130）。
    /// <para>形状尺只能说"代码交出的是键"，说不了"那句在屏幕上念得出来"——槽没填满、Ja 列漏一格，都由这一格先红。</para>
    /// </summary>
    [Fact]
    public void TheThreeNewGroupKeysRenderInAllThreeLanguages()
    {
        // 互异性⛔ 拼成一串比：三颗键各比一次——抄了中文列的那一颗会被另外两颗的差异掩掉（台架 A3 第一次跑读了绿＝坑表 #456）
        var tagsSaid = new HashSet<string>(StringComparer.Ordinal);
        var fewSaid = new HashSet<string>(StringComparer.Ordinal);
        var manySaid = new HashSet<string>(StringComparer.Ordinal);
        foreach (var lang in new[] { AppLanguage.Chinese, AppLanguage.English, AppLanguage.Japanese })
        {
            Locale.TrySet(lang);
            // TrySet 的返回值说的是"变没变"，⛔"换没换到"（当场就在那一门语言时它回 false）＝台架纪律规则 #112 ⇒ 判语言读当前状态
            Assert.Equal(lang, Locale.Current);
            var tags = Locale.Fmt("settings.ai.groupTagLine", "A、B", 3);
            var few = Locale.Fmt("settings.ai.groupItemLine", "1、2");
            var many = Locale.Fmt("settings.ai.groupItemLineMore", "1、2、3、4、5、6", 9);
            foreach (var text in new[] { tags, few, many })
            {
                Assert.DoesNotContain("{", text, StringComparison.Ordinal);   // 槽没填满＝屏幕上露 {0}
                Assert.DoesNotContain("}", text, StringComparison.Ordinal);
                Assert.NotEmpty(text);
            }
            Assert.Contains("3", tags, StringComparison.Ordinal);             // 实参进了槽，⛔ 被句子吞掉
            Assert.Contains("9", many, StringComparison.Ordinal);
            // 逐颗点名：哪一颗抄了哪一列，红字就说得出是哪一颗
            Assert.True(tagsSaid.Add(tags), "标签那一句有两门语言念出来一模一样：" + tags);
            Assert.True(fewSaid.Add(few), "编号那一句有两门语言念出来一模一样：" + few);
            Assert.True(manySaid.Add(many), "「共几条」那一句有两门语言念出来一模一样：" + many);
        }
    }

    /// <summary>
    /// ⑪ <b>同一颗 <c>LocMessage</c> 实例</b>在换语言前后各念一次：取词时机＝贴上去那一刻⛔ 算出它那一刻（坑表 #362 的第二个表面）。
    /// <para>这是本批唯一的运行时读数：形状尺看不见"外层重贴而连接号停在上一门"——而那半条约束正是
    /// ✅WI-40-3a2 那份 (A′) 定案里<b>活到 (C)</b> 的一条（<code>LocJoin</code> 就是它留下的）。</para>
    /// </summary>
    [Fact]
    public void TheJoinerWordIsTakenWhenTheRowIsPastedNotWhenItIsBuilt()
    {
        Locale.TrySet(AppLanguage.Chinese);
        Assert.Equal(AppLanguage.Chinese, Locale.Current);   // 同上：⛔ 拿 TrySet 的返回值当"换没换到"（规则 #112）
        var row = LocMessage.Of("settings.ai.groupTagLine",
            new LocJoin(new object?[] { LocMessage.Of("common.rawValue", "书签"), LocMessage.Of("common.rawValue", "待办") },
                "settings.ai.groupJoin"),
            2);
        var before = row.Render();
        Assert.Contains("书签、待办", before, StringComparison.Ordinal);

        Locale.TrySet(AppLanguage.English);
        Assert.Equal(AppLanguage.English, Locale.Current);
        var after = row.Render();
        Assert.DoesNotContain("、", after, StringComparison.Ordinal);   // 外层重贴了而连接号停在上一门＝屏幕上念出混搭
        Assert.NotEqual(before, after, StringComparer.Ordinal);
        Assert.Equal(Locale.Fmt("settings.ai.groupTagLine", "书签, 待办", 2), after, StringComparer.Ordinal);
    }

    /// <summary>
    /// ⑫ <b>那四发静默拒绝把"为什么"念到屏幕上</b>（✅WI-63·P-195 他裁"要补上屏出口"）。
    /// <para>形状尺（②③）只说得了"代码交出的是键"，说不了本批真发生的三件事：
    /// ① 登记时那句原话带结尾句号（「…没整理出可用的建议。」），而收尾那颗「。」归 <c>result.tail</c> 那一格——
    /// 照抄上去屏幕念成「建议。。点」，只有真拼一遍才看得见（坑表 #469）；
    /// ② 原因嵌在<b>第四层</b>交出去的槽里（full → noneBecause → budgetBlocked → unpause），⛔ 被外层吞掉；
    /// ③ "有坏批"那一支下面已经点过同一颗 <c>FirstError</c>（<c>result.failedWith</c>），两处都念就是同一句话说两遍
    /// ——这一条只有把那条排他臂一起钉住才守得住。</para>
    /// </summary>
    [Fact]
    public void TheSilentRefusalsSayWhyOnScreen()
    {
        var describe = SourceGate.MethodBody(CodeOf(Ai), "private static LocMessage Describe(OrganiseOutcome outcome)");
        // ①形状：补进来的这一臂必须连着"坏批那一支已经念过它"这条排他一起写；
        //    而旧形状（Plan.IsEmpty 直接落 result.none＝P-195 那个缺陷的复活形状）⛔ 回来。
        Assert.Contains("outcome.FailedBatches == 0 && outcome.FirstError is { } why", describe, StringComparison.Ordinal);
        Assert.Contains("LocMessage.Of(\"settings.ai.result.noneBecause\", why)", describe, StringComparison.Ordinal);
        Assert.DoesNotContain("Plan.IsEmpty ? LocMessage.Of(\"settings.ai.result.none\")", describe, StringComparison.Ordinal);

        // ②语言读数：四发原因（预算那两发嵌得最深）各自真拼一次上台词。
        //    期望⛔ 抄表里的措辞——内层那句由同一颗键当场 Render 出来现取（#130），红字才说得出是"没念"还是"念得不同"。
        foreach (var reason in new[]
        {
            LocMessage.Of("settings.ai.service.nothingToOrganise"),
            LocMessage.Of("settings.ai.service.budgetTripped", "40000"),
            LocMessage.Of("settings.ai.service.budgetBlocked", LocMessage.Of("settings.ai.unpause")),
            LocMessage.Of("settings.ai.service.channelBlocked", LocMessage.Of("common.rawValue", "no api key")),
        })
        {
            var line = LocMessage.Of("settings.ai.result.full",
                LocMessage.Of("settings.ai.result.noneBecause", reason),
                null, null, null, null, null, null,
                LocMessage.Of("settings.ai.result.tail", LocMessage.Of("settings.ai.applyGroup")));
            var said = new HashSet<string>(StringComparer.Ordinal);
            foreach (var language in new[] { AppLanguage.Chinese, AppLanguage.English, AppLanguage.Japanese })
            {
                Locale.TrySet(language);
                Assert.Equal(language, Locale.Current);       // ⛔ 拿 TrySet 的返回值当"换没换到"（#112）
                var text = line.Render();                     // 同一颗实例：取词＝贴上去这一刻，⛔ 造它那一刻
                Assert.Contains(reason.Render(), text, StringComparison.Ordinal);            // 原因⛔ 被外层吞掉
                Assert.Contains(Locale.T("settings.ai.applyGroup"), text, StringComparison.Ordinal);
                Assert.DoesNotContain("{", text, StringComparison.Ordinal);
                Assert.DoesNotContain("}", text, StringComparison.Ordinal);
                // 那颗收尾句号只有一个出处：槽⛔ 自带结尾标点，否则屏幕上就是「。。」这种双句号
                foreach (var clash in new[] { "。。", "，。", "、。", "..", ", ." })
                    Assert.False(text.Contains(clash, StringComparison.Ordinal),
                        $"{language} 那一句念出双标点「{clash}」：{text}");
                Assert.True(said.Add(text), "这一发拒绝有两门语言念出来一模一样：" + text);
            }
        }
    }

}
