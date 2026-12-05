#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Core.Ai;
using StarMark.UI.Services;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「AI 摘要/问答」的宿主与回执（片385·P-337 ㉜ 第一刀／片386 第二刀／片393 第四刀「总结缓存」／
/// 片395 第五刀「问答历史跨会话」）：条目卡右键 →
/// 一句话「这项目/条目是干嘛的」（开场白）＋输入行追问（README 问答・多轮）。
/// <para>开场白带缓存（片393）：材料指纹对上直接端旧句（零 token），附「重新总结」钮；
/// 对不上照走生成路，句脸不变。</para>
/// <para><b>问答历史跨会话（片395 第五刀）</b>：成了的轮落库（ai_chat_turns），开窗全量回放
/// （id 升序＝时间序）并接回上下文——关窗不再是研究脉络的断点；「清空对话」删行（记录
/// 不能只进不出）。开场白总结不是对话轮：缓存是另一张表，清空对话不动它。</para>
/// <para>宿主＝<see cref="CenteredDialog.ShowContentAsync"/>（摘抄/版本笔记先例：卡片发的弹窗一律
/// 外部居中窗口——按主题着色・可拖动・dedupeKey 防重；⛔ ContentDialog，那是设置页上下文的宿主）。
/// 对话流（问题半粗一行＋答话可选中可复制）随新消息滚到底——新答话落在视口外＝白答。</para>
/// <para><b>上下文口径</b>：只有成了的轮才进 <see cref="ChatTurn"/> 上下文（失败轮的半截对话喂回模型
/// 只会教它接着编）；重入闸（busy）挡住「首发没落地/上一问没答完就再问」。</para>
/// <para><b>一次性界面 ⛔ <see cref="Locale.Changed"/></b>：开窗那一刻念成品字（关掉重开即新语言句），
/// 不碰 LocaleSubscriptionPair 分母。未配 AI 时点开给「还没配好」回执（判据只在
/// <see cref="Abstractions.Ai.AiSettings.Problem"/>，⛔ 在菜单里判配置把入口藏起来——
/// 发现「有这个功能」比「配好了才能见」重要）。</para>
/// </summary>
public static class AiSummaryActions
{
    /// <summary>
    /// 打开这颗条目的 AI 摘要/问答。入口判据（CanAiSummary）已挡住常规入口，这里再问一次是给
    /// 将来的快捷键/命令面板入口留的护栏——入口多一条，判据不许少一道
    /// （<see cref="ExcerptActions.ManageAsync"/> 同款口径）。
    /// </summary>
    public static async Task SummarizeAsync(XamlRoot? xamlRoot, ItemCardViewModel? vm)
    {
        if (xamlRoot is null) return;
        if (vm is null || vm.Id <= 0 || vm.IsLauncherMode) return;

        var service = App.Services.GetRequiredService<AiSummaryService>();
        try
        {
            await ShowAsync(xamlRoot, vm, service);
        }
        catch (Exception ex)
        {
            // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：打不开说一句，库里的东西一根毫毛不动。
            StarLog.Error($"打开 AI 摘要失败 (id={vm.Id})", ex);
        }
    }

    private static async Task ShowAsync(XamlRoot xamlRoot, ItemCardViewModel vm, AiSummaryService service)
    {
        // 对话流：一轮＝问（半粗）＋答（可选中可复制——答话是拿来贴去别处的）。
        var transcript = new StackPanel { Spacing = 10 };
        var scroller = new ScrollViewer
        {
            Content = transcript,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalAlignment = VerticalAlignment.Stretch,
        };

        // 输入行：问框＋「提问」＋「清空对话」。占位提示走 LocText 名单（它是标签不是值——名单重贴的射程内）。
        var box = new TextBox { IsEnabled = false, HorizontalAlignment = HorizontalAlignment.Stretch };
        LocText.SetPlaceholderKey(box, "ai.summary.askHint", Array.Empty<object?>());
        var send = new Button { IsEnabled = false, MinWidth = 68, CornerRadius = new CornerRadius(6) };
        LocText.SetMessage(send, LocMessage.Of("ai.summary.send"));
        // 「清空对话」（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：记录不能只进不出——
        // 删库里的轮＋移除已显示的轮气泡＋清上下文。开场白不是对话轮，总结缓存另一张表不动。
        var clear = new Button { IsEnabled = false, MinWidth = 68, CornerRadius = new CornerRadius(6) };
        LocText.SetMessage(clear, LocMessage.Of("ai.summary.clearChat"));
        var inputRow = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 10, 0, 0) };
        inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        inputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(box, 0);
        Grid.SetColumn(send, 1);
        Grid.SetColumn(clear, 2);
        inputRow.Children.Add(box);
        inputRow.Children.Add(send);
        inputRow.Children.Add(clear);

        // 两行布局：对话流占满中间（被窗口尺寸夹住），输入行钉底——问再长也挤不掉输入行。
        var content = new Grid();
        content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(scroller, 0);
        Grid.SetRow(inputRow, 1);
        content.Children.Add(scroller);
        content.Children.Add(inputRow);

        // 先开窗再算（dedupeKey 防同条目双开）：用户点下去立刻有回响，总结在开着窗的这一路上算完。
        var dialogTask = CenteredDialog.ShowContentAsync(
            LocMessage.Of("ai.summary.title", vm.Title),
            content,
            owner: WindowInterop.ResolveWindow(xamlRoot, App.MainWindow),
            dedupeKey: "aiSummary:" + vm.Id.ToString(),
            width: 560, height: 480,
            cancelText: LocMessage.Of("dialog.close"));

        var busy = true;                    // 重入闸：首发总结没落地前不许问（总结是这轮对话的开场白）
        var summaryText = (string?)null;
        var turns = new List<ChatTurn>();
        // 轮气泡（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：问＋答成对入列，含失败轮的
        // 气泡——「清空对话」是「把这段对话收走」，成没成都收；只有成了的轮才进 turns/落库。
        // clear 的 enabled 也据此判（没轮可清＝按了也是空转）。
        var turnBubbles = new List<UIElement>();

        TextBlock Bubble(string text, bool question)
        {
            var bubble = new TextBlock
            {
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = true,            // 答话/问题是拿来贴去别处的：可选中可复制
                FontWeight = question
                    ? Microsoft.UI.Text.FontWeights.SemiBold
                    : Microsoft.UI.Text.FontWeights.Normal,
                Opacity = question ? 0.9 : 1.0,
                Text = text,
            };
            return bubble;
        }

        StackPanel PendingRow(string labelKey)
        {
            var ring = new ProgressRing
            {
                IsActive = true, Width = 18, Height = 18,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var label = new TextBlock
            {
                FontSize = 12, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center,
                Text = Locale.T(labelKey),
            };
            return new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { ring, label } };
        }

        void ScrollToEnd()
        {
            transcript.UpdateLayout();
            scroller.ChangeView(null, scroller.ExtentHeight, null);
        }

        void SetInputEnabled(bool enabled)
        {
            busy = !enabled;
            box.IsEnabled = enabled;
            send.IsEnabled = enabled;
            clear.IsEnabled = enabled && turnBubbles.Count > 0;
            if (enabled) box.Focus(FocusState.Programmatic);
        }

        // 「重新总结」钮（片393·P-337 ㉜ 第四刀「总结缓存」）：只跟缓存命中的那次开场——
        // 命中端的是旧句（省 token），「不想要旧的」要有出口：一按按 bypassCache 重生成，
        // 成了照写缓存（下一次开窗命中那句新的）。生成路的开场（指纹对不上）不带这颗钮：
        // 那句本来就是刚算的。
        void AddRegenerateRow()
        {
            var regenerate = new Button
            {
                MinWidth = 96,
                CornerRadius = new CornerRadius(6),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 2),
            };
            LocText.SetMessage(regenerate, LocMessage.Of("ai.summary.regenerate"));
            regenerate.Click += async (_, _) =>
            {
                if (busy) return;
                SetInputEnabled(false);
                transcript.Children.Remove(regenerate);
                var pending = PendingRow("ai.summary.working");
                transcript.Children.Add(pending);
                ScrollToEnd();

                SummaryServing fresh;
                try
                {
                    fresh = await service.SummarizeAsync(vm.Id, vm.Title, vm.Uri, vm.Description,
                        CancellationToken.None, bypassCache: true);
                }
                catch (Exception ex)
                {
                    // 没料到的异常收成一句话：⛔ 把窗口晾在「正在总结…」上，也⛔ 崩掉整个程序。
                    StarLog.Error($"重新总结失败 (id={vm.Id})", ex);
                    fresh = new SummaryServing(
                        new SummaryOutcome(false, null, LocMessage.Of("ai.summary.failed", ex.Message)),
                        FromCache: false);
                }

                transcript.Children.Remove(pending);
                transcript.Children.Add(Bubble(
                    fresh.Outcome.Ok ? fresh.Outcome.Text! : fresh.Outcome.Error?.Render() ?? Locale.T("ai.summary.blank"),
                    question: false));
                if (fresh.Outcome.Ok)
                    summaryText = fresh.Outcome.Text;
                ScrollToEnd();
                SetInputEnabled(true);
            };
            transcript.Children.Add(regenerate);
        }

        async Task AskAsync()
        {
            if (busy) return;
            var question = box.Text.Trim();
            if (question.Length == 0) return;
            SetInputEnabled(false);
            box.Text = string.Empty;

            var qBubble = Bubble(question, question: true);
            transcript.Children.Add(qBubble);
            var pending = PendingRow("ai.summary.thinking");
            transcript.Children.Add(pending);
            ScrollToEnd();

            SummaryOutcome outcome;
            try
            {
                outcome = await service.AskAsync(vm.Id, vm.Title, vm.Uri, vm.Description,
                    summaryText, turns, question, CancellationToken.None);
            }
            catch (Exception ex)
            {
                // 没料到的异常收成一句话：⛔ 把窗口晾在「正在想…」上，也⛔ 崩掉整个程序（事件处理器里冒泡＝闪退）。
                StarLog.Error($"AI 问答失败 (id={vm.Id})", ex);
                outcome = new SummaryOutcome(false, null, LocMessage.Of("ai.summary.failed", ex.Message));
            }

            // 窗口中途被关掉也只是更新一块已离线的元素，无害。
            transcript.Children.Remove(pending);
            var aBubble = Bubble(
                outcome.Ok ? outcome.Text! : outcome.Error?.Render() ?? Locale.T("ai.summary.blank"),
                question: false);
            transcript.Children.Add(aBubble);
            turnBubbles.Add(qBubble);
            turnBubbles.Add(aBubble);
            // 只有成了的轮才进上下文：失败轮的半截对话喂回模型只会教它接着编。
            // 成了＝落库（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：问答历史跨会话——
            // 服务腿吞尽非取消异常，写不动也只是这轮活不到下次开窗，⛔ 把刚答成的一轮带翻。
            if (outcome.Ok)
            {
                turns.Add(new ChatTurn(question, outcome.Text!));
                await service.SaveTurnAsync(vm.Id, question, outcome.Text!, CancellationToken.None);
            }
            ScrollToEnd();
            SetInputEnabled(true);
        }

        send.Click += async (_, _) => await AskAsync();
        box.KeyDown += async (_, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Enter) { e.Handled = true; await AskAsync(); }
        };

        // 「清空对话」（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：删库行（服务腿吞尽非取消
        // 异常）＋移除轮气泡＋清上下文。busy 闸挡清空中途再清；开场白总结不是对话轮——
        // 它的气泡不在 turnBubbles 里，总结缓存那张表也不动。
        clear.Click += async (_, _) =>
        {
            if (busy || turnBubbles.Count == 0) return;
            SetInputEnabled(false);
            foreach (var bubble in turnBubbles)
                transcript.Children.Remove(bubble);
            turnBubbles.Clear();
            turns.Clear();
            await service.ClearTurnsAsync(vm.Id, CancellationToken.None);
            SetInputEnabled(true);
        };

        // 开场白＝一句话总结（进度→结果两段式）。缓存命中（片393·P-337 ㉜ 第四刀「总结缓存」）
        // 则零等待零 token：指纹对上＝材料没变，缓存里那句就是这句材料此刻的总结——直接念，
        // 附「重新总结」钮。指纹对不上照走生成路（生成成功那一刻缓存已被服务侧写入）。
        var opening = PendingRow("ai.summary.working");
        transcript.Children.Add(opening);
        ScrollToEnd();

        var serving = await service.SummarizeAsync(vm.Id, vm.Title, vm.Uri, vm.Description,
            CancellationToken.None);
        transcript.Children.Remove(opening);
        transcript.Children.Add(Bubble(
            serving.Outcome.Ok ? serving.Outcome.Text! : serving.Outcome.Error?.Render() ?? Locale.T("ai.summary.blank"),
            question: false));
        if (serving.Outcome.Ok)
            summaryText = serving.Outcome.Text;
        if (serving.FromCache)
            AddRegenerateRow();

        // 问答历史回放（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：成了的轮上次已落库，
        // 开窗全量回放（服务腿按 id 升序端＝时间序，对话从上往下读）；回放轮同时进 turns
        // ＝跨会话的上下文自动接上（喂给模型的那部分由提示词侧的帽管，这一层不截）。
        var history = await service.LoadTurnsAsync(vm.Id, CancellationToken.None);
        foreach (var turn in history)
        {
            var q = Bubble(turn.Question, question: true);
            var a = Bubble(turn.Answer, question: false);
            transcript.Children.Add(q);
            transcript.Children.Add(a);
            turnBubbles.Add(q);
            turnBubbles.Add(a);
            turns.Add(new ChatTurn(turn.Question, turn.Answer));
        }
        ScrollToEnd();
        SetInputEnabled(true);

        await dialogTask;
    }
}
