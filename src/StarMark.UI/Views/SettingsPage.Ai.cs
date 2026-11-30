#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.Ai;
using StarMark.Abstractions.I18n;
using StarMark.Core.Ai;
using StarMark.Integrations.Ai;
using StarMark.UI.Helpers;
using StarMark.UI.Services;

namespace StarMark.UI.Views;

/// <summary>
/// 设置页的「AI 助手」这一栏（批次 A）。<b>这一批只做到"通道能不能用"</b>：
/// 批量整理标签的界面与编排在批次 B，那里会从这里读同一份 <see cref="AiSettings"/> 与同一个
/// <see cref="AiGateway"/>，而不是再建一套配置。
/// <para>
/// 默认关闭且不发任何请求（§15.5）：这一栏在用户亲手打开开关之前，程序不会把库里的标题摘要发给任何进程。
/// </para>
/// </summary>
public sealed partial class SettingsPage
{
    private bool _aiLoading;
    private bool _aiBusy;
    private CancellationTokenSource? _aiProbeCts;
    private IReadOnlyList<string> _aiModels = Array.Empty<string>();

    private void InitAiSection()
    {
        // 通道下拉由枚举生成：加了新通道就自动多一项，不会出现"枚举里有、界面没有"
        _aiLoading = true;
        try
        {
            // 通道名走「数据项＋模板」（批次 WI-67 片7）：闭着的那格显示的是选中那一刻从 Content 抄走的快照，
            // 把词塞进 ComboBoxItem.Content 就等于让那一格永远念旧语言（坑表 #272／#275）。
            // 键的主人＝<c>AiSettings.NameKeyOf</c>（枚举里加了新值而那里没跟上时交 null ⇒ 念自名，⛔ 在界面编一句没进表的话）。
            AiProviderBox.Items.Clear();
            // 下面那颗是应用级资源里的<b>模板</b>而非画笔（非画笔）：画笔一律走 ThemeBrush.For，那颗闸门管的就是画笔。
            AiProviderBox.ItemTemplate = (DataTemplate)Application.Current.Resources["LocOptionTemplate"];
            foreach (var kind in Enum.GetValues<AiProviderKind>())
                AiProviderBox.Items.Add(AiSettings.NameKeyOf(kind) is { } nameKey
                    ? LocOption.T(nameKey, kind)
                    : LocOption.SelfName(kind.ToString(), kind));

            var stored = App.Services.GetRequiredService<SettingsStore>().LoadAiSettings();
            AiEnabledToggle.IsOn = stored.Enabled;
            AiProviderBox.SelectedIndex = Array.IndexOf(
                Enum.GetValues<AiProviderKind>(), stored.Provider);
            AiModelBox.Text = stored.Model ?? string.Empty;
            AiClassifyModelBox.Text = stored.ClassifyModel ?? string.Empty;
            AiOllamaUrlBox.Text = stored.OllamaBaseUrl ?? string.Empty;
            AiBaseUrlBox.Text = stored.BaseUrl ?? string.Empty;
            AiKeyBox.Password = stored.ApiKey ?? string.Empty;
        }
        finally
        {
            _aiLoading = false;
        }
        ShowAiProblem();
        InitAiOrganiseSection();
        InitAiUsagePanel();     // §20.1 用量面板：读一次账本，失败只留一行解释不拦设置页
        InitAiDashboard();      // P-294 仪表盘卡：同一份账本的另一只读面（明细＋汇总＋按天趋势）
    }

    /// <summary>把界面上这一组控件读成一份配置。<b>只有这一个地方读控件</b>：
    /// 分散着读就会出现"某一格改了但没进保存"的漏。</summary>
    private AiSettings ReadAiSettings() => new(
        Enabled: AiEnabledToggle.IsOn,
        Provider: AiProviderBox.SelectedItem is LocOption { Value: AiProviderKind kind }
            ? kind : AiProviderKind.Ollama,
        Model: AiModelBox.Text,
        ApiKey: AiKeyBox.Password,
        OllamaBaseUrl: AiOllamaUrlBox.Text,
        BaseUrl: AiBaseUrlBox.Text,
        ClassifyModel: AiClassifyModelBox.Text);

    private void AiEnabled_Toggled(object sender, RoutedEventArgs e) => PersistAiAndShow();

    private void AiProvider_SelectionChanged(object sender, SelectionChangedEventArgs e) => PersistAiAndShow();

    private void AiField_TextChanged(object sender, RoutedEventArgs e) => PersistAiAndShow();

    private void PersistAiAndShow()
    {
        if (_aiLoading) return;           // 装载时控件逐个置位，不能每一步都写盘一次
        var settings = ReadAiSettings();
        App.Services.GetRequiredService<SettingsStore>().SaveAiSettings(settings);
        ShowAiProblem(settings);
        // 横幅念的是"对刚才那套配置的一次观察"：通道/模型/Key/地址任何一格一改，旧观察就不再描述
        // 眼前这套配置（换通道之后还挂着旧通道的"额度用完"＝指着别人念旧账），就地收起，
        // 下一次整理/自检撞出什么再亮什么。
        HideAiChannelProblem();
    }

    /// <summary>
    /// 卡顶那道状态横幅的升/降（片259·用户点名：额度耗尽这类致命型失败从前只有状态行小字，
    /// 用户在满屏说明里找不到一句"现在到底怎么了"）。<b>只在致命型失败上升起</b>——
    /// 重试救不回的那堵墙（额度耗尽/Key 被拒/模型名不对/协议不认）才配常驻卡顶；
    /// 限流/超时是"再试可能就过"的瞬时态，挂上去只会教人无视横幅。
    /// </summary>
    private void ShowAiChannelProblem(OrganiseOutcome outcome)
    {
        if (outcome.FirstFailure is AiFailureKind.ModelNotFound or AiFailureKind.Unauthorized
                or AiFailureKind.QuotaExhausted or AiFailureKind.BadResponse or AiFailureKind.Truncated
            && outcome.FirstError is { } why)
            ShowAiChannelProblem(why);
        else
            HideAiChannelProblem();
    }

    private void ShowAiChannelProblem(LocMessage why)
    {
        AiChannelProblemBanner.Visibility = Visibility.Visible;
        // 走 SetMessage 交「键＋实参」：换语言那一刻由 LocText 拿存下的实参重贴（与状态行同一机制），
        // 那句"请到服务商控制台充值"跟着界面语言走。
        LocText.SetMessage(AiChannelProblemText, why);
    }

    private void HideAiChannelProblem() => AiChannelProblemBanner.Visibility = Visibility.Collapsed;

    /// <summary>未测试过就把"能不能用"的判据显示出来：<b>配置不成立时不该让用户去点「测试连接」才发现</b>。</summary>
    private void ShowAiProblem(AiSettings? settings = null)
    {
        settings ??= ReadAiSettings();
        // 那一格里混着两家的话：骨架（"配置还不能用／可以点…"）与 `Problem()`／`DescribeWhere()`
        // 那两句都进表，槽里交的是<b>还没取词的 LocMessage</b>（✅P-193 片7 收的就是这半搬）。
        // ⚠ 槽里⛔ 交成品串：`LocText.SetMessage` 存的是「键＋实参」，换语言那一刻由 `ReapplyAll` 拿<b>存的实参</b>
        //   再 `Fmt` 一次——实参是 LocMessage 时 `ToString()==Render()` 正好按<b>新</b>语言重念，
        //   是字符串时就把上一次那门语言冻在信箱里（坑表 #393／P-196 那一族的"第二时刻"）。
        LocText.SetMessage(AiStatusText, settings.Problem() is { } bad
            ? LocMessage.Of("settings.ai.status.configBlocked", bad)
            : LocMessage.Of("settings.ai.status.whereHint",
                settings.DescribeWhere(),
                LocMessage.Of("settings.ai.testConnection")));
    }

    /// <summary>这两句字<b>走键不走字</b>（坑表 #276）：直接写 <c>Content = "…"</c> 的话，
    /// 换语言那一刻 <c>LocText</c> 会按标记里那颗"空闲"键把话重贴回去——界面替一件还在跑的事改了口。</summary>
    private const string ProbeIdleKey = "settings.ai.testConnection";
    private const string ProbeCancelKey = "dialog.cancel";

    /// <summary>
    /// 「测试连接」：问服务有哪些模型，并核对模型名在不在。
    /// <para>抓取期间同一个按钮变成「取消」：本机模型冷启动时这一下可能要十几秒，
    /// 只把按钮置灰让人干等，等于把唯一入口变成一个不能中断的黑盒。</para>
    /// </summary>
    private async void AiProbe_Click(object sender, RoutedEventArgs e)
    {
        if (_aiBusy)
        {
            _aiProbeCts?.Cancel();
            LocText.SetMessage(AiStatusText, LocMessage.Of("settings.ai.status.cancellingProbe"));
            return;
        }

        var settings = ReadAiSettings();
        _aiBusy = true;
        LocText.SetKey(AiProbeButton, ProbeCancelKey);
        AiFillModelButton.Visibility = Visibility.Collapsed;
        LocText.SetMessage(AiStatusText, LocMessage.Of("settings.ai.status.probing"));
        var cts = new CancellationTokenSource();
        _aiProbeCts = cts;
        try
        {
            var probe = await App.Services.GetRequiredService<AiGateway>().ProbeAsync(settings, cts.Token);
            LocText.SetMessage(AiStatusText, probe.Report);   // 报告那句由 Gateway 交键（✅片7），这里⛔ 再套一道数据门
            // 自检也是一次对通道的观察（片259）：败了（含"通了但模型名不对"）横幅大字说，
            // 通了就地收起——刚验过能用，横幅再挂就是旧话。
            if (probe.Ok) HideAiChannelProblem();
            else ShowAiChannelProblem(probe.Report);

            // "通了但模型名不对"要能一步修好：把服务侧的名字直接递过去，而不是让用户自己抄一遍
            _aiModels = probe.Models;
            if (!probe.Ok && _aiModels.Count > 0)
            {
                LocText.SetMessage(AiFillModelButton, LocMessage.Of("settings.ai.fillModel", _aiModels[0]));
                AiFillModelButton.Visibility = Visibility.Visible;
            }
        }
        catch (OperationCanceledException)
        {
            LocText.SetMessage(AiStatusText, LocMessage.Of("settings.ai.status.probeCancelled"));
        }
        catch (Exception ex)
        {
            StarLog.Error("[AI] 连接自检失败", ex);
            LocText.SetMessage(AiStatusText,
                LocMessage.Of("settings.ai.status.probeFailed", LocMessage.Of("common.rawValue", ex.Message)));
        }
        finally
        {
            _aiBusy = false;
            _aiProbeCts = null;
            LocText.SetKey(AiProbeButton, ProbeIdleKey);
            cts.Dispose();
        }
    }

    private void AiFillModel_Click(object sender, RoutedEventArgs e)
    {
        if (_aiModels.Count == 0) return;
        AiModelBox.Text = _aiModels[0];       // TextChanged 会顺手保存并刷新状态
    }

    // ───────────────────── 批量整理（批次 B）─────────────────────

    private readonly ObservableCollection<AiGroupRow> _aiGroups = new();
    private ClassifyPlan _aiPlan = ClassifyPlan.Empty;
    private bool _aiOrganising;
    private CancellationTokenSource? _aiOrganiseCts;
    private bool _aiApplying;

    /// <summary>装载时把"上次整理好但还没应用"的方案递出来。<b>它必须看得见</b>：
    /// 用户中途关了设置页（甚至重启了程序），已经花掉的那次整理不该凭空消失。</summary>
    private void InitAiOrganiseSection()
    {
        AiGroupList.ItemsSource = _aiGroups;
        ShowPlan(PendingPlan());
        if (_aiPlan.IsEmpty) AiResumeButton.Visibility = Visibility.Collapsed;
        LocText.SetMessage(AiBatchLimitsText, DescribeFixedBatchLimits());
        // 置位这一格要压住 TextChanged：否则"打开设置页"这件事本身就是一次写盘（整档读写一遍）。
        _aiLoading = true;
        try
        {
            var seconds = App.Services.GetRequiredService<SettingsStore>().LoadAiBatchTimeout().Seconds;
            // 存档里显式写着默认值与"留空"是同一件事，界面上就同一个样子——不许出现两处看着不同、行为相同。
            AiTimeoutBox.Text = seconds == ClassifyRunner.DefaultTimeoutSeconds
                ? string.Empty
                : seconds.ToString(CultureInfo.InvariantCulture);
        }
        finally
        {
            _aiLoading = false;
        }
        RefreshAiTimeoutNote();
        RefreshAiUndoButton();      // P-90：应用之后重开设置页（甚至重启程序），撤销这颗还得在——记录是跨会话的
    }

    /// <summary>撤销那颗按不现身由记录说话：有记录才亮。败走时不收起（记录还在，还该让人再试）。</summary>
    private void RefreshAiUndoButton()
    {
        AiUndoButton.Visibility = App.Services.GetRequiredService<AiClassifyService>().UndoRecordCount() > 0
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>三格只读展示。<b>数字全部取自代码里的常数</b>：写死在界面里就会和常数分岔（同一份预算两处各说一次）。
    /// 不开放填写的理由也同批写出来——只留一句"这格不做"，用户无法判断这条决定对不对。</summary>
    private static LocMessage DescribeFixedBatchLimits()
        => LocMessage.Of("settings.ai.batchLimits", ClassifyPrompt.MaxItemsPerBatch,
            ClassifyPrompt.UserBudgetChars, ClassifyPrompt.MaxReferenceTags, AiRequest.MaxPromptChars);

    /// <summary>超时那一格的可设范围。<b>坏值必须当场说原因</b>：这一格用户可以手改存档，
    /// 静默回默认等于"改了没落盘"里最难自查的一种。当前值⛔ 在这句里再念一遍——框里就显示着它
    /// （等于默认时框是空的，那时由 <c>timeoutBlank</c> 那句接手）。</summary>
    private void RefreshAiTimeoutNote()
    {
        var (_, reason) = App.Services.GetRequiredService<SettingsStore>().LoadAiBatchTimeout();
        LocText.SetMessage(AiTimeoutNoteText, reason
            ?? LocMessage.Of("settings.ai.timeoutNote", ClassifyRunner.MinTimeoutSeconds,
                ClassifyRunner.MaxTimeoutSeconds, ClassifyRunner.DefaultTimeoutSeconds));
    }

    private void AiTimeoutBox_TextChanged(object sender, RoutedEventArgs e)
    {
        if (_aiLoading) return;               // 同 PersistAiAndShow：装载时的置位不写盘
        var text = AiTimeoutBox.Text.Trim();
        var defaultSeconds = ClassifyRunner.DefaultTimeoutSeconds;
        // 只认不分组、不带文化的整数写法：「1,000」这类字符串按当前区域可能 parses，那不是用户想说的数。
        int? asked = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
        var store = App.Services.GetRequiredService<SettingsStore>();
        store.SaveAiBatchTimeout(asked);
        if (text.Length == 0)
            LocText.SetMessage(AiTimeoutNoteText, LocMessage.Of("settings.ai.timeoutBlank", defaultSeconds,
                ClassifyRunner.MinTimeoutSeconds, ClassifyRunner.MaxTimeoutSeconds));
        else if (asked is null)
            LocText.SetMessage(AiTimeoutNoteText,
                LocMessage.Of("settings.ai.timeoutNotInt", text, defaultSeconds));
        else if (ClassifyRunner.NormalizeTimeoutSeconds(asked) != asked)
            LocText.SetMessage(AiTimeoutNoteText, LocMessage.Of("settings.ai.timeoutOutOfRange", asked,
                ClassifyRunner.MinTimeoutSeconds, ClassifyRunner.MaxTimeoutSeconds, defaultSeconds));
        else
            RefreshAiTimeoutNote();   // 与装载那一拍同一颗键⛔ 这一格两处各写一遍（✅WI-61b2 那颗分岔）
    }


    /// <summary>"还没应用的方案"只从一个入口读（那条"砍掉不成类标签"的规则住在服务里）。
    /// 界面上再开一条直读存档的口子就是第二个事实源：旧档里的专有词会绕过那一刀又摆回预览。</summary>
    private ClassifyPlan PendingPlan() => App.Services.GetRequiredService<AiClassifyService>().LoadPending();

    private async void AiOrganise_Click(object sender, RoutedEventArgs e)
    {
        if (_aiOrganising) return;              // 忙的时候"开始"是灰的；这一道只防重入（连点 / 快捷键）

        var settings = ReadAiSettings();
        if (settings.Problem() is { } bad)
        {
            // 就地给原因，不让人对着一个灰按钮猜：通道没通是"点了没反应"最常见的原因
            LocText.SetMessage(AiStatusText, LocMessage.Of("settings.ai.status.organiseBlocked", bad));
            return;
        }

        _aiOrganising = true;
        AiOrganiseButton.IsEnabled = false;      // 忙的时候"开始"让位给「停止」：一次点击只管一件事
        AiStopButton.Visibility = Visibility.Visible;
        AiApplyAllButton.IsEnabled = false;
        var cts = new CancellationTokenSource();
        _aiOrganiseCts = cts;
        try
        {
            var classifier = App.Services.GetRequiredService<AiClassifyService>();
            var limit = (int)Math.Round(AiScopeBox.Value);

            // §20.3 预估前置：发第一发之前把"N 批 ≈ X token"算给用户看，确认了才动手。
            // 口径与 service 内部一致（LoadCandidates + ClassifyRules.Split + Estimate）——
            // "弹窗说 15K 实际花 40K"比不报更伤信任，宁可多读一次候选也不许两处各算各的。
            LocText.SetMessage(AiStatusText, LocMessage.Of("settings.ai.status.estimating"));
            var candidates = await classifier.LoadCandidatesAsync(limit, CancellationToken.None);
            if (candidates.Count > 0)
            {
                var rulesJson = App.Services.GetRequiredService<SettingsStore>().LoadAiClassifyRulesJson();
                var (forAi, ruled) = ClassifyRules.Split(candidates, ClassifyRules.Merged(rulesJson));
                var catalog = await classifier.ReferenceTagsAsync(CancellationToken.None);
                // P-296：预估与执行同一把去重刀——弹窗报的批数/token 就是去重后的真实开销（省的量在确认前可见），
                // 与 service 内部 DistinctByLine 同源；漏了这一处＝"弹窗说 15K 实际花 40K"换一件马甲回来。
                var (batchCount, approxTokens) = ClassifyPrompt.Estimate(
                    ClassifyPrompt.DistinctByLine(forAi).Representatives, catalog);
                if (batchCount > 0 && !await ConfirmOrganiseAsync(candidates.Count, ruled.Count, batchCount, approxTokens))
                    return;    // finally 把忙碌态收回去，什么都没发
            }

            LocText.SetMessage(AiStatusText, LocMessage.Of("settings.ai.status.preparing"));
            var outcome = await classifier
                .OrganiseAsync(limit, status => LocText.SetMessage(AiStatusText, status),
                    (done, total) => LocText.SetMessage(AiStatusText,
                        LocMessage.Of("settings.ai.status.batchDone", done, total)), cts.Token);

            ShowPlan(outcome.Plan);
            LocText.SetMessage(AiStatusText, Describe(outcome));
            ShowAiChannelProblem(outcome);    // 致命型（额度耗尽/Key 拒…）另上卡顶横幅（片259），状态行照旧念全账
        }
        catch (OperationCanceledException)
        {
            LocText.SetMessage(AiStatusText, LocMessage.Of("settings.ai.status.stoppedWithLeft"));
            ShowPlan(PendingPlan());
        }
        catch (Exception ex)
        {
            StarLog.Error("[AI] 批量整理失败", ex);
            LocText.SetMessage(AiStatusText,
                LocMessage.Of("settings.ai.status.organiseFailed", LocMessage.Of("common.rawValue", ex.Message)));
        }
        finally
        {
            _aiOrganising = false;
            _aiOrganiseCts = null;
            AiOrganiseButton.IsEnabled = true;
            AiStopButton.IsEnabled = true;
            AiStopButton.Visibility = Visibility.Collapsed;
            AiApplyAllButton.IsEnabled = !_aiPlan.IsEmpty;
            cts.Dispose();
            _ = RefreshAiUsageAsync();          // 这一轮烧了多少，面板当场跟上
            _ = RefreshAiDashboardAsync();      // 仪表盘那只读面同一拍跟上（P-294）：明细与趋势多出的正是刚跑完的这几发
        }
    }

    /// <summary>确认那一下（§20.3 预估前置）。<b>默认按钮是"取消"</b>：一个会花用户 token 的动作，
    /// 顺手回车等于没确认。</summary>
    private async Task<bool> ConfirmOrganiseAsync(int total, int ruled, int batches, long approxTokens)
    {
        var detail = ruled > 0
            ? LocMessage.Of("settings.ai.confirm.detailRuled", total, ruled, batches,
                NumberText.Grouped(approxTokens))
            : LocMessage.Of("settings.ai.confirm.detailPlain", total, batches, NumberText.Grouped(approxTokens));
        // 改道 ✅WI-61d 片1 那颗收身份的工厂：默认焦点在「取消」那一侧这件事它已经做了，⛔ 在这里再摆一次。
        // ⚠ 改口：原先那句指着「token 预算与用量」这颗抬头，而那五个字只活在两份注释里——屏幕上从来没有它。
        return await CenteredDialog.ConfirmAsync(
            LocMessage.Of("settings.ai.confirm.title"),
            LocMessage.Of("settings.ai.confirm.body", detail),
            LocMessage.Of("settings.ai.confirm.go"), LocMessage.Of("dialog.cancel"),
            owner: App.MainWindow, dedupeKey: "aiorganiseconfirm");
    }

    /// <summary>
    /// 停下这一轮。<b>停止不是"取消整场"</b>：按下去之后断的是正在飞的那一次请求（不再等它把
    /// 剩下的 token 吐完），后面的批次一个都不问，而停之前整理出来的那些照旧留在下面可以挑几组应用。
    /// </summary>
    private void AiStop_Click(object sender, RoutedEventArgs e)
    {
        if (!_aiOrganising) return;
        AiStopButton.IsEnabled = false;         // 按过一次就够了：正在停下这件事不需要第二次指令
        _aiOrganiseCts?.Cancel();
        LocText.SetMessage(AiStatusText, LocMessage.Of("settings.ai.status.stopping"));
    }

    /// <summary>一句话交代这一轮：<b>整理出多少、缺多少、坏了几批、以及"还没写进库"</b>。
    /// 只报"完成"会漏掉三种真话：模型答漏了条目、某些批次根本没成功、以及<b>一发都没发出去</b>（✅WI-63 补的第三种）。</summary>
    private static LocMessage Describe(OrganiseOutcome outcome) => LocMessage.Of("settings.ai.result.full",
        // ✅WI-63（P-195）：预算熔断／通道没配好／没东西可整理那三发把原因装在同一个对象里，
        // 屏幕上却只有"没有可用的建议"——看着像模型没想到东西，真原因是根本没发出去。
        // ⚠ 只在 FailedBatches＝0 时才由这一格念：批失败那一支下面已经点过同一颗 FirstError（result.failedWith），
        // 两处都念就是同一句话在屏幕上说两遍。
        outcome.Plan.IsEmpty
            ? outcome.FailedBatches == 0 && outcome.FirstError is { } why
                ? LocMessage.Of("settings.ai.result.noneBecause", why)
                : LocMessage.Of("settings.ai.result.none")
            : LocMessage.Of("settings.ai.result.count", outcome.Plan.ItemCount, outcome.AskedItems),
        outcome.MissingItems > 0 ? LocMessage.Of("settings.ai.result.missing", outcome.MissingItems) : null,
        outcome.UnknownOrdinals > 0 ? LocMessage.Of("settings.ai.result.unknown", outcome.UnknownOrdinals) : null,
        outcome.DroppedTags > 0
            ? outcome.DroppedItems > 0
                ? LocMessage.Of("settings.ai.result.droppedWith", outcome.DroppedTags, outcome.DroppedItems)
                : LocMessage.Of("settings.ai.result.dropped", outcome.DroppedTags)
            : null,
        outcome.StoppedBatches > 0 ? LocMessage.Of("settings.ai.result.stopped", outcome.StoppedBatches) : null,
        outcome.FailedBatches > 0
            ? outcome.FirstError is { } err
                ? LocMessage.Of("settings.ai.result.failedWith", outcome.FailedBatches, err)
                : LocMessage.Of("settings.ai.result.failed", outcome.FailedBatches)
            : null,
        // P-298 丙：Ok 但被帽切过的批也要出声——静默就是让"整理完了"吞掉"有几批答了一半"。
        outcome.TruncatedBatches > 0
            ? LocMessage.Of("settings.ai.result.truncated", outcome.TruncatedBatches)
            : null,
        // 那句尾巴里点名的那颗按钮⛔ 把名字抄进句子：改了它的说法，这句还在教人点一个不存在的名字。
        LocMessage.Of("settings.ai.result.tail", LocMessage.Of("settings.ai.applyGroup")));

    private void ShowPlan(ClassifyPlan plan)
    {
        _aiPlan = plan;
        _aiGroups.Clear();
        foreach (var group in plan.Groups())
        {
            if (group.Ids.Count == 0) continue;
            var ids = new HashSet<long>(group.Ids);
            _aiGroups.Add(new AiGroupRow(group, plan.Proposals.Where(proposal => ids.Contains(proposal.Id)).ToList()));
        }
        AiApplyAllButton.IsEnabled = !plan.IsEmpty;
        AiResumeButton.Visibility = plan.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
        LocText.SetMessage(AiResumeButton, plan.IsEmpty ? LocMessage.Of("settings.ai.resumeIdle")
            : LocMessage.Of("settings.ai.resumeCount", plan.ItemCount));
    }

    private void AiResume_Click(object sender, RoutedEventArgs e)
        => ShowPlan(PendingPlan());

    /// <summary>换语言那一拍：预览里每一组的两行都只把<b>已经存着的那两颗「键＋实参」</b>重新通知一遍。
    /// <para>⛔ 在这里重算句子（那等于把词钉回这一拍），也⛔ 借这一拍叫 <c>ShowPlan</c> 重建整份预览——
    /// 那颗会 <c>_aiGroups.Clear()</c> 再重切一遍方案，而换语言⛔ 需要重切方案（更⛔ 把用户已经应用掉的那几组再列回来）。
    /// 挂在主文件里那颗<b>已有</b>的订阅旁、与摘掉成对（坑表 #386）。</para></summary>
    private void RepasteAiGroupRows()
    {
        foreach (var row in _aiGroups) row.Repaste();
    }

    private async void AiApplyAll_Click(object sender, RoutedEventArgs e)
        => await ApplyAsync(_aiPlan, LocMessage.Of("settings.ai.applyScopeAll"));

    private async void AiApplyGroup_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: AiGroupRow row }) return;
        // 只切这一组的条目出去应用；"这一组"是用户点头的单位，不能顺手把别的组也写了
        // 组里那些标签名连成一句：标点归表（`settings.ai.tagJoin`），n 颗怎么折归 ✅片116／P-196 那位主人。
        await ApplyAsync(new ClassifyPlan(row.Proposals, _aiPlan.CreatedAt),
            LocMessage.Of("settings.ai.applyScopeGroup",
                LocMessage.Fold("settings.ai.tagJoin",
                    row.Group.Tags.Select(tag => LocMessage.Of("common.rawValue", tag)))!));
    }

    /// <summary>
    /// 整批撤销最近这轮整理（P-90）。确认框默认「取消」——一次摘掉几百条身上的标签，
    /// 顺手回车不该等于撤了；撤的是整轮（按组应用过几次都记在同一份记录里），没有"只撤某一组"。
    /// </summary>
    private async void AiUndo_Click(object sender, RoutedEventArgs e)
    {
        var classifier = App.Services.GetRequiredService<AiClassifyService>();
        // 一颗键一个主人："没记录"与"撤完发现没摘到"念同一句，字面量只出现这一次
        var none = LocMessage.Of("settings.ai.undoNone");
        var recorded = classifier.UndoRecordCount();
        if (recorded == 0)
        {
            LocText.SetMessage(AiStatusText, none);   // 按钮此刻本就不现身（可见⟺记录非空），不用再刷一次
            return;
        }
        if (!await CenteredDialog.ConfirmAsync(
                LocMessage.Of("settings.ai.undoConfirm.title"),
                LocMessage.Of("settings.ai.undoConfirm.body", recorded),
                LocMessage.Of("settings.ai.undoConfirm.go"), LocMessage.Of("dialog.cancel"),
                owner: App.MainWindow, dedupeKey: "aiundoconfirm"))
            return;
        try
        {
            var removed = await classifier.UndoLastOrganiseAsync(CancellationToken.None);
            LocText.SetMessage(AiStatusText, removed > 0
                ? LocMessage.Of("settings.ai.undoDone", removed)
                : none);
        }
        catch (Exception ex)
        {
            StarLog.Error("[AI] 整批撤销失败", ex);
            ShowWriteFailed(ex);
        }
        finally
        {
            RefreshAiUndoButton();      // 撤完记录清空→收起；没撤成记录还在→留着再试
        }
    }

    /// <summary>「写入没能完成」那句只有一个主人（P-90 起「应用」与「撤销」两条路共用同一句）：
    /// 键在两处各点一遍就是两个事实源——哪天这句要改口，改了一处漏一处。</summary>
    private void ShowWriteFailed(Exception ex)
        => LocText.SetMessage(AiStatusText,
            LocMessage.Of("settings.ai.status.writeFailed", LocMessage.Of("common.rawValue", ex.Message)));

    /// <summary>只应用这一组：把组内条目从总方案里切出来交给服务，应用完再从预览里摘掉。</summary>
    private async Task ApplyAsync(ClassifyPlan plan, LocMessage label)
    {
        if (plan.IsEmpty)
        {
            LocText.SetMessage(AiStatusText, LocMessage.Of("settings.ai.applyNothing", label));
            return;
        }
        // D-1（片333·P-320 走读实锤）：「全部应用」与组级「应用」共用这一把闩——两个 ApplyAsync 并发跑，
        // 后完成的那次会拿旧方案覆盖 _aiPlan 与待处理存档（连点同一颗组级钮还会把同一组写两遍）。
        // 预览列表整张一起禁用：飞行中「忽略」也在改 _aiPlan，同属并发覆盖这一族。
        if (_aiApplying) return;
        _aiApplying = true;
        AiApplyAllButton.IsEnabled = false;
        AiGroupList.IsEnabled = false;
        try
        {
            var applied = await App.Services.GetRequiredService<AiClassifyService>()
                .ApplyAsync(plan, CancellationToken.None);
            // 应用过的从待处理方案里剔除，剩下的（用户还没点的那些）继续留在预览与存档里
            var appliedIds = plan.Proposals.Select(proposal => proposal.Id).ToHashSet();
            ShowPlan(new ClassifyPlan(
                _aiPlan.Proposals.Where(proposal => !appliedIds.Contains(proposal.Id)).ToList(), _aiPlan.CreatedAt));
            App.Services.GetRequiredService<AiClassifyService>().SavePending(_aiPlan);
            RefreshAiUndoButton();      // P-90：应用攒了撤销记录，这颗当场现身——不用重开设置页
            LocText.SetMessage(AiStatusText, applied > 0
                ? LocMessage.Of("settings.ai.applyDone", label, applied)
                : LocMessage.Of("settings.ai.applyNoop", label));
        }
        catch (Exception ex)
        {
            StarLog.Error("[AI] 应用整理结果失败", ex);
            ShowWriteFailed(ex);
        }
        finally
        {
            _aiApplying = false;
            AiGroupList.IsEnabled = true;
            // 飞行中的批量整理仍握着「全部应用」的禁用权（它自己的 finally 会再放）——这里不许抢先放。
            AiApplyAllButton.IsEnabled = !_aiOrganising && !_aiPlan.IsEmpty;
        }
    }

    private void AiIgnoreGroup_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: AiGroupRow row }) return;
        ShowPlan(_aiPlan.WithoutGroup(row.Group));
        App.Services.GetRequiredService<AiClassifyService>().SavePending(_aiPlan);
        LocText.SetMessage(AiStatusText, _aiPlan.IsEmpty
            ? LocMessage.Of("settings.ai.rejectedAll")
            : LocMessage.Of("settings.ai.rejectedOne", row.Group.Ids.Count, _aiPlan.ItemCount));
    }
}

/// <summary>预览里"一组标签一样的条目"那一行。<b>标签集合与条目 id 都用字符串显示出来</b>：
/// 用户在应用之前要能看见"到底给哪几条打哪几个标签"，看不见就等于让人盲签。
/// <para>两句都存<b>「键＋实参」</b>⛔ 存成品字——这一行由 <c>DataTemplate</c> 里的 <c>{Binding}</c> 递出去，
/// 而模板上挂的键只能是一颗固定键、带不了"这一行自己的那颗"（✅P-175 缺口②·机制 (C) 的第二位宿主，
/// 第一位＝<c>HotkeyRow</c>）。屏幕上那两句由显示侧 getter 现算，换语言那一刻由 <see cref="Repaste"/> 回来重念。</para></summary>
public sealed class AiGroupRow : INotifyPropertyChanged
{
    private readonly LocMessage _tagLine;
    private readonly LocMessage _itemLine;

    public AiGroupRow(TagGroup group, IReadOnlyList<TagProposal> proposals)
    {
        Group = group;
        Proposals = proposals;
        // 标签名是用户自己起的＝数据，走 common.rawValue 那道门交出去；句子与连接号都在表里，贴上去那一刻才取词。
        _tagLine = LocMessage.Of("settings.ai.groupTagLine",
            new LocJoin(group.Tags.Select(tag => (object?)LocMessage.Of("common.rawValue", tag)).ToList(), "settings.ai.groupJoin"),
            group.Ids.Count);
        _itemLine = group.Ids.Count > 6
            ? LocMessage.Of("settings.ai.groupItemLineMore",
                new LocJoin(group.Ids.Take(6).Select(id => (object?)id.ToString()).ToList(), "settings.ai.groupJoin"),
                group.Ids.Count)
            : LocMessage.Of("settings.ai.groupItemLine",
                new LocJoin(group.Ids.Select(id => (object?)id.ToString()).ToList(), "settings.ai.groupJoin"));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public TagGroup Group { get; }
    public IReadOnlyList<TagProposal> Proposals { get; }

    /// <summary>这一组要打的那几个标签＋条数（<c>{Binding}</c> 的落点；⛔ 在这里存下渲染结果＝换语言那一刻停在上一门）。</summary>
    public string TagLine => _tagLine.Render();

    /// <summary>这一组涉及的条目编号（超过六颗只列前六颗，尾巴那句"共几条"另由一颗键管）。</summary>
    public string ItemLine => _itemLine.Render();

    /// <summary>换语言那一拍：只把两颗显示属性重新通知一遍，⛔ 在这里算任何句子。</summary>
    public void Repaste()
    {
        PropertyChanged?.Invoke(this, new(nameof(TagLine)));
        PropertyChanged?.Invoke(this, new(nameof(ItemLine)));
    }
}
