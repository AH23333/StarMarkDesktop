#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.Ai;
using StarMark.Abstractions.I18n;

namespace StarMark.Core.Ai;

/// <summary>
/// 一次摘要的输入。<b>喂给模型的最小事实面</b>：标题（主证据）＋Uri＋描述＋摘抄段
/// （片387·P-337 第三刀「摘抄面联动」＝㉗/㉜ 合流点：item_excerpts 新挂的在前，用户为什么存这颗
/// 的第一手证据）＋README 离线快照摘录（片381·P-335 的兑现点——快照在就带着问，答得准全靠
/// 第一手原文）＋界面语言（答复跟界面走）。
/// </summary>
/// <param name="Id">条目 id。不进提示词——只用于日志与回执里指认是哪一条。</param>
public sealed record SummaryInput(
    long Id,
    string Title,
    string? Uri = null,
    string? Description = null,
    string? ReadmeExcerpt = null,
    IReadOnlyList<string>? Excerpts = null,
    AppLanguage Language = AppLanguage.Chinese);

/// <summary>问答面（片386·P-337 第二刀）已完成的一轮对话：问题＋答话。只有成了的轮才进上下文
/// （失败轮的半截对话喂回模型只会教它接着编）。</summary>
public sealed record ChatTurn(string Question, string Answer);

/// <summary>一次摘要的结果。</summary>
/// <param name="Ok">是否拿到了可念的一句话。</param>
/// <param name="Text">那句话（已 <c>Trim</c>；不 Ok＝null）。</param>
/// <param name="Error">不 Ok 的原因（预算/通道闸自己那句话，或答复失败那句 <see cref="AiReply.Explain"/>，
/// 或「模型没给正文」那句）。Ok＝null。</param>
/// <param name="Usage">这一次（含升帽重试）的总 token 账（P-300：撞墙那一发已花的真账不许在救回后消失）。
/// null＝服务没回过 usage（§20.1：失败不猜消耗）。</param>
/// <param name="Failure">败在哪一型上。闸自己拦下（预算/没配好）＝<see cref="AiFailureKind.Unknown"/>
/// （「没发出去」而不是「发了没成」——<see cref="ClassifyRunReport.FirstFailure"/> 同一口径）；
/// 没配好＝<see cref="AiFailureKind.NotConfigured"/>。</param>
/// <param name="Attempts">实际发了几次（含升帽重试；一次成＝1）。</param>
public sealed record SummaryOutcome(
    bool Ok,
    string? Text,
    LocMessage? Error,
    AiUsage? Usage = null,
    AiFailureKind Failure = AiFailureKind.Unknown,
    int Attempts = 0);

/// <summary>
/// ㉜AI 摘要的编排（片385·P-337）。<b>本类不碰网络也不碰文件</b>：调用以委托注入
/// （界面给 <see cref="StarMark.Integrations.Ai.AiGateway"/>，单测给假答复——<see cref="ClassifyRunner"/>
/// 同一条缝），「截断升帽」「可重试型退避重试」「空正文算失败」全能在 no-network 下断言。
/// <para>韧性规则与 <see cref="ClassifyRunner"/> 同款（数字全部引用那边，一处不改两处跟着动）：
/// <b>截断升帽</b>（P-300——空正文被帽切断且帽没到天花板 ⇒ 帽推到 <see cref="ClassifyRunner.MaxBatchMaxTokens"/>
/// 立即重发一发，同帽再发是再撞同一堵墙）；<b>可重试型退避重试</b>（P-297——断联/限流/超时/服务错
/// 最多 <see cref="ClassifyRunner.MaxAttemptsPerBatch"/> 发，退避先看服务的 <c>Retry-After</c>）；
/// <b>其他致命型即停</b>（额度耗尽/Key 拒/模型名不对——重试只是把同一堵墙再撞两遍）。</para>
/// <para>首发的输出帽就站在 <see cref="ClassifyRunner.MinBatchMaxTokens"/> 地板上（P-298 甲：
/// 思考型模型把帽全花在推理上正文零字——帽是天花板不是成本，非思考模型零影响）。</para>
/// </summary>
public static class SummaryRunner
{
    public static async Task<SummaryOutcome> SummarizeAsync(
        SummaryInput input,
        Func<AiRequest, Task<AiReply>> call,
        CancellationToken ct,
        int timeoutSeconds = ClassifyRunner.DefaultTimeoutSeconds,
        Func<TimeSpan, CancellationToken, Task>? wait = null)
    {
        var request = new AiRequest(
            SummaryPrompt.System(input.Language),
            SummaryPrompt.User(input),
            TimeoutSeconds: timeoutSeconds,
            MaxTokens: ClassifyRunner.MinBatchMaxTokens);
        return await SendAsync(input.Id, request, call, ct, wait);
    }

    /// <summary>
    /// 问答一轮（片386·P-337 第二刀「README 问答」）：开场总结＋往轮＋当前问题扁平化进单发提示
    /// （<see cref="SummaryPrompt.AskUser"/>），韧性规则与总结同一条发回路（<see cref="SendAsync"/>）——
    /// 升帽/退避/即停的分界只此一份，问答侧另抄一遍就是第二颗分岔。
    /// </summary>
    /// <param name="summary">开场的一句话总结（没有＝null：那一行不发，问答照走）。</param>
    /// <param name="turns">已成的往轮（超 <see cref="SummaryPrompt.MaxHistoryTurns"/> 只留最近的）。</param>
    /// <param name="question">用户这一轮的问题（空白由调用方守住）。</param>
    public static async Task<SummaryOutcome> AskAsync(
        SummaryInput input,
        string? summary,
        IReadOnlyList<ChatTurn> turns,
        string question,
        Func<AiRequest, Task<AiReply>> call,
        CancellationToken ct,
        int timeoutSeconds = ClassifyRunner.DefaultTimeoutSeconds,
        Func<TimeSpan, CancellationToken, Task>? wait = null)
    {
        var request = new AiRequest(
            SummaryPrompt.AskSystem(input.Language),
            SummaryPrompt.AskUser(input, summary, turns, question),
            TimeoutSeconds: timeoutSeconds,
            MaxTokens: ClassifyRunner.MinBatchMaxTokens);
        return await SendAsync(input.Id, request, call, ct, wait);
    }

    /// <summary>总结与问答共用的发回路：升帽・退避・即停・空正文・异常收口全在这一个主人手里。</summary>
    private static async Task<SummaryOutcome> SendAsync(
        long id,
        AiRequest request,
        Func<AiRequest, Task<AiReply>> call,
        CancellationToken ct,
        Func<TimeSpan, CancellationToken, Task>? wait)
    {
        var attempts = 0;
        AiReply reply;
        AiUsage? spent = null;
        while (true)
        {
            // 入口与每轮重发前都先看令牌：已叫停的轮不许再打一次模型/再等一轮退避。
            ct.ThrowIfCancellationRequested();
            attempts++;
            try
            {
                reply = await call(request);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // 网关那一层已把协议失败折成 AiReply.Fail；到这里的是没料到的异常——
                // 收成一句话而不是把弹窗晾在「正在总结…」上（AnchorDate 铁律：说不清结果的那步要出声）。
                return new SummaryOutcome(false, null, LocMessage.Of("ai.summary.failed", ex.Message), spent,
                    AiFailureKind.Unknown, attempts);
            }

            // 每一发已花的账都攒着（P-300）：救回的那次带总账——§20.1 的那一行不缺撞墙那一发。
            spent = AiUsage.Combine(spent, reply.Usage);
            if (reply.Ok)
            {
                var text = reply.Text?.Trim() ?? string.Empty;
                if (text.Length == 0)
                    // 答了但正文一个字不剩（帽全花在推理上的另一种落法）：算失败不算成功——
                    // 「总结：」吊着一个空回执比一句「没给出内容」更让人摸不着头脑。
                    return new SummaryOutcome(false, null, LocMessage.Of("ai.summary.blank"), spent,
                        AiFailureKind.BadResponse, attempts);
                return new SummaryOutcome(true, text, null, spent, AiFailureKind.Unknown, attempts);
            }

            if (ct.IsCancellationRequested) break;
            if (reply.Failure == AiFailureKind.Truncated && request.MaxTokens < ClassifyRunner.MaxBatchMaxTokens)
            {
                // 升帽不退避（P-300 同款）：这不是「来得太快」，是「帽子太小」，隔几秒再发帽子不会自己变高。
                StarLog.Info($"[AI 摘要] 条 {id} 被 {request.MaxTokens} 输出帽切断零正文，"
                    + $"升帽到 {ClassifyRunner.MaxBatchMaxTokens} 重发");
                request = request with { MaxTokens = ClassifyRunner.MaxBatchMaxTokens };
                continue;
            }
            if (AiFailures.IsRetryable(reply.Failure) && attempts < ClassifyRunner.MaxAttemptsPerBatch)
            {
                var delaySeconds = reply.RetryAfterSeconds is { } asked && asked > 0
                    ? Math.Min(asked, ClassifyRunner.MaxRetryAfterSeconds)
                    : (attempts == 1
                        ? ClassifyRunner.FirstRetryDelaySeconds
                        : ClassifyRunner.SecondRetryDelaySeconds);
                StarLog.Info($"[AI 摘要] 条 {id} 第 {attempts} 次失败（{reply.Failure}），{delaySeconds} 秒后重试");
                var delay = TimeSpan.FromSeconds(delaySeconds);
                if (wait is null) await Task.Delay(delay, ct);
                else await wait(delay, ct);
                continue;
            }
            break;   // 致命型或重试额度用尽：重试只是把同一堵墙再撞两遍
        }

        // 走到这里＝最后一发失败（或叫停）：原因与分型出自同一发（「横幅说额度、状态行说超时」
        // 那张脸就是两处各取一发长出来的——ClassifyRunReport.FirstFailure 同一约定）。
        return new SummaryOutcome(false, null, reply.Explain(LocMessage.Of("ai.where.channel")),
            spent, reply.Failure, attempts);
    }
}
