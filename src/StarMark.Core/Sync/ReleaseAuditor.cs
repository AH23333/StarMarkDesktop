#nullable enable
using System.Collections.Generic;
using StarMark.Abstractions;
using StarMark.Integrations.GitHub;

namespace StarMark.Core.Sync;

/// <summary>
/// GitHub Star 的 release 观察器（片304·P-313 第一刀立骨；片305·第二刀接入活动流）。
/// P-308 十强开发序第五位③的引擎刀：<b>变化落日志＋活动流入账</b>（通知/组件提醒＝再下一刀）。
/// <para>
/// 一轮三件事：取一批在册 star 候选（「最久没查的先查」轮转）→ 逐颗问
/// <c>GET /repositories/{id}/releases/latest</c>（按 repo id，改名不失联——与 ① 巡检探针同前缀）
/// → 与基线比 tag：<b>首见不发</b>（刚认识不是它变了，只记基线）；tag 变了＝发了新 release，
/// 记进日志与汇总，并立 <see cref="ActivityKind.ReleaseSeen"/> 活动一行（最近活动格即时跟上）；
/// <b>404 是合法答案</b>（仓库没发过 release，基线记空串刷轮转），
/// Unavailable（403/429/5xx/断网）不认领、不写基线。
/// </para>
/// <para>
/// <b>基线住独立表</b> star_release_baselines（v10）：extra_json 每轮同步被 upsert 整体重写，
/// 基线放那儿活不过一轮同步（同 v9 墓碑先例——巡检侧数据归巡检）。
/// </para>
/// <para>
/// <b>条件请求缓存</b>（片352·P-309 错峰缓存小刀）：每颗的 ETag 缓存锚与基线同表（v14 加列），
/// 问之前带上（If-None-Match）问「变没变」——命中 304 零配额（GitHub 不计 304）。「没变化」
/// 是 release 观察的常态，这臂是轮转轮询的省配额主力；304 只刷轮转锚（基线内容按 ETag 语义
/// 原样有效），回执带新锚就换新（tag 变了那轮的 200 照采）。
/// </para>
/// <para>
/// <b>触发时机</b>＝同步完成后与启动延迟一发（同 <see cref="StarHealthAuditor"/> 的双触发挂线），
/// 但两臂都比同步/巡检<b>错开 <see cref="StaggerDelay"/></b>（片352）：同步收尾那一拍＝同步分页
/// 本体＋①巡检探针在同一段时间里烧配额，观察器再叠上去就是三家挤同一拍；错开把峰值拉平
/// （观察是耐心轮转，晚几分钟零损失）。
/// <b>重入＝跳过</b>（TryWait(0)——观察幂等可重放，排队白付）。未配 Token 一颗不问。
/// </para>
/// <para>
/// <b>配额让路</b>（片359·第六刀）：候选取出后先问 <see cref="GitHubRateLimitPolicy"/>——窗口剩的
/// 配额少于「想花的＋底仓」就整轮让路一颗不问；checked_at 不刷＝候选照旧排最前，配额回满后一个不落。
/// </para>
/// </summary>
public sealed class ReleaseAuditor
{
    /// <summary>
    /// 一轮最多问这么多颗（<b>唯一出处</b>：预算封顶、读候选的 limit、日志里「预算外」都读它）。
    /// 几千颗 star 每轮 50 颗，60 分钟窗限额（5000 认证）烧不完——与 ① 巡检的探针预算
    /// <see cref="StarHealthAuditor.MaxProbesPerRun"/> 同量级，横切注记（GitHub API 限额治理）的第二颗闸；
    /// 轮转公平在 SQL（checked_at 最久优先），预算固定时全部轮到只是时间问题。
    /// </summary>
    public const int MaxChecksPerRun = 50;

    /// <summary>
    /// 与同步/巡检错开的触发延迟（片352·P-309 错峰缓存小刀；挂线两臂都读它——策略归引擎，
    /// 挂线只引用）。同步收尾那一拍＝同步分页本体＋①巡检探针在同一段时间里烧配额，观察器
    /// 再同拍叠上去就是三家挤尖；错开这几分钟把峰值拉平（5000/时是全窗预算，拉平比挤尖省心）。
    /// 观察是耐心轮转：晚几分钟零损失（首见不发、tag 变才是事件，事件时效由通知栏兜底）。
    /// </summary>
    public static readonly TimeSpan StaggerDelay = TimeSpan.FromMinutes(3);

    private readonly IItemRepository _repository;
    private readonly Func<GitHubClient> _clientFactory;
    /// <summary>重入闸：TryWait(0) 抢不到＝上一轮还在跑，本轮跳过（幂等重放语义，见类注）。</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// 一轮观察收尾时「这轮看见了哪些 repo 发了新 release」的标题清单（片306·P-313 第三刀：通知半刀）。
    /// <para>观察器住 Core 零 UI 依赖——通知的「念出来／挂在哪」归订阅方（App 挂线转主窗全局通知栏）；
    /// 一轮聚合成一发（⛔ 逐颗轰炸通知栏），整轮跑完才发（中途收编不发：活动流是正账，通知是易失提醒）。
    /// 事件在后台线程触发，订阅方自己负责回主线程。</para>
    /// </summary>
    public event System.Action<IReadOnlyList<string>>? NewReleasesSeen;

    public ReleaseAuditor(IItemRepository repository, Func<GitHubClient> clientFactory)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _clientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
    }

    /// <summary>
    /// 跑一轮观察。返回 <c>false</c>＝上一轮没收尾、这一轮被跳过（不是失败——观察幂等，
    /// 下一轮同步/下一次启动都会再触发）。<b>除入口取消外不抛</b>：触发点都是 fire-and-forget，
    /// 异常在这里收编成日志，绝不许把进程里别的活带走。
    /// </summary>
    public async Task<bool> RunAsync(CancellationToken ct)
    {
        if (!await _gate.WaitAsync(0, ct))
        {
            StarLog.Info("release.watch：上一轮观察尚未收尾，本轮跳过（下一轮同步会再触发）");
            return false;
        }
        try
        {
            await RunCoreAsync(ct);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task RunCoreAsync(CancellationToken ct)
    {
        try
        {
            // 预算裁进读面（limit）：候选按「最久没查的先查」排好，取满即止——
            // 这轮没轮到的下一轮自然排前面（checked_at 没动过），不需要在观察器里再数「预算外」。
            var rows = await _repository.GetReleaseWatchRowsAsync(MaxChecksPerRun, ct);
            if (rows.Count == 0) return;

            var client = _clientFactory();
            if (!client.IsConfigured)
            {
                StarLog.Info("release.watch：未配置 GitHub Token，本轮跳过（候选留待，不刷基线）");
                return;
            }

            // 配额让路（片359·P-309 第六刀·预算调度）：候选取出后先问配额判据——这轮窗口剩的
            // 配额少于「想花的＋底仓」就整轮让路一颗不问（同步分页是正主，观察是耐心轮转）；
            // checked_at 不刷＝候选照旧排最前，配额回满后一个不落。
            if (client.RateLimit.Snapshot is { } quota
                && !GitHubRateLimitPolicy.ShouldRun(quota, rows.Count, DateTimeOffset.UtcNow))
            {
                StarLog.Info($"release.watch：GitHub 配额紧张（剩 {quota.Remaining}，重置于 "
                    + $"{DateTimeText.MonthDayClock(DateTimeOffset.FromUnixTimeSeconds(quota.ResetUnixUtc))}），"
                    + "本轮观察让路（候选留待，不刷轮转——下一轮它们还排前面）");
                return;
            }

            int firstSeen = 0, unchanged = 0, released = 0, noReleases = 0, unavailable = 0, badShape = 0, etagHits = 0;
            // 这轮「看见了新 release」的标题清单：整轮聚合成一发通知（片306·P-313 第三刀）。
            var releasedTitles = new List<string>();
            foreach (var row in rows)
            {
                ct.ThrowIfCancellationRequested();
                var repoId = StarHealthAuditor.ParseRepoId(row.SourceId);
                if (repoId is null)
                {
                    // 形状不对的 SourceId：不问不写，日志留个案底（口径同 ① 巡检对坏 SourceId 的处理）。
                    badShape++;
                    StarLog.Warn($"release.watch：SourceId 形状不合（期望 repo-{{id}}）：「{row.SourceId}」（item {row.ItemId}），本轮跳过");
                    continue;
                }

                RepoLatestReleaseResult result;
                try
                {
                    // 基线里的 ETag 缓存锚一起递进去（片352·P-309）：带上它＝条件请求
                    // （If-None-Match），命中 304 零配额——「没变化」是常态，这臂是省配额主力。
                    result = await client.GetLatestReleaseAsync(repoId.Value, row.KnownEtag, ct);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    // 单颗查询超时＝这颗说不清，不认领、不连坐其余行——口径同 ① 巡检对单颗探针超时的那条。
                    result = new RepoLatestReleaseResult(RepoLatestReleaseStatus.Unavailable, null, null, null);
                }
                catch (OperationCanceledException)
                {
                    throw;   // 调用方真的取消了整轮观察 → 上抛（外层收编成日志，闸在 finally 放）
                }
                catch (Exception ex)
                {
                    // 网络层异常（DNS、连接拒绝那族）：这颗不认领，其余行照问。
                    StarLog.Warn($"release.watch：查询 item {row.ItemId}（repo {repoId}）网络异常，本轮不认领：{ex.GetType().Name} {ex.Message}");
                    result = new RepoLatestReleaseResult(RepoLatestReleaseStatus.Unavailable, null, null, null);
                }

                switch (result.Status)
                {
                    case RepoLatestReleaseStatus.Ok:
                        if (row.KnownTag is null)
                        {
                            // 首见：只记基线不发「新 release」——引擎刚认识它，它此刻的最新版
                            // 是「一直如此」不是「刚刚变了」（否则上线第一天几千颗全是「新版本」）。
                            firstSeen++;
                        }
                        else if (string.Equals(row.KnownTag, result.Tag, StringComparison.OrdinalIgnoreCase))
                        {
                            unchanged++;
                        }
                        else
                        {
                            // tag 变了（含基线空串「从没发过」→「发了第一个」）＝真正的新事件。
                            // 活动流入账（片305·P-313 第二刀）：引擎发现事件立 <see cref="ActivityKind.ReleaseSeen"/>
                            // 一行——itemKey 用 ActivityRecord 的「source:source_id」口径（github:repo-{id}），
                            // 标题/URI 是快照（行还在不在都念得出、点得开）；三色由显示侧归中性，这里不掺和。
                            released++;
                            releasedTitles.Add(row.Title);
                            await _repository.LogActivityAsync(
                                ActivityKind.ReleaseSeen, $"github:{row.SourceId}",
                                row.Title, row.Uri, ct);
                            StarLog.Info($"release.watch：发布了新版本（item {row.ItemId}）：「{row.Title}」→ {result.Tag}"
                                         + (string.IsNullOrEmpty(result.Name) ? "" : $"（{result.Name}）"));
                        }
                        await _repository.SetReleaseBaselineAsync(
                            row.ItemId, result.Tag!, result.Name, result.PublishedAt,
                            DateTimeOffset.UtcNow.ToUnixTimeSeconds(), result.Etag, ct);
                        break;

                    case RepoLatestReleaseStatus.NoReleases:
                        // 404＝合法答案（仓库没发过 release）：基线记空串刷轮转。
                        // 「没发过」与「问失败」是两回事——后者不写基线（写了＝白吃下轮预算头部）。
                        noReleases++;
                        await _repository.SetReleaseBaselineAsync(
                            row.ItemId, string.Empty, null, null,
                            DateTimeOffset.UtcNow.ToUnixTimeSeconds(), result.Etag, ct);
                        break;

                    case RepoLatestReleaseStatus.NotModified:
                        // 304 命中（片352·P-309）：If-None-Match 说「自上轮以来没变」——零配额，
                        // 基线内容按 ETag 语义原样有效（tag/name/published_at/etag 一概不动），
                        // 只刷轮转锚：不刷＝这颗永远排最前白吃每一轮的预算头部。
                        etagHits++;
                        await _repository.TouchReleaseBaselineCheckedAtAsync(
                            row.ItemId, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), ct);
                        break;

                    default:
                        // Unavailable：不认领不写基线，下一轮它自然还排在前面。
                        unavailable++;
                        break;
                }
            }

            StarLog.Info($"release.watch：候选 {rows.Count}（首见 {firstSeen}·无变化 {unchanged}·"
                         + $"新版本 {released}·没发过 {noReleases}·ETag 省发 {etagHits}·"
                         + $"不认领 {unavailable}·形状不合 {badShape}）");

            // 整轮收尾、账已落，才把「看见了哪些新 release」交出去（订阅方念通知）；
            // 半轮收编路径不发（catch 里没有这行）：活动流那一行已落库是正账，通知是易失的锦上添花。
            if (releasedTitles.Count > 0)
                NewReleasesSeen?.Invoke(releasedTitles);
        }
        catch (OperationCanceledException)
        {
            StarLog.Info("release.watch：本轮观察被取消（没问成的下轮重查，无损）");
        }
        catch (Exception ex)
        {
            // 触发点都是 fire-and-forget：这里收编一切，绝不许把进程里别的活带走。
            // 半轮的基线已经一颗一颗落过（SetReleaseBaselineAsync 单行即落），收编≠回滚——
            // 已落的基线是真问到的答案，保留。
            StarLog.Error("release.watch.failed（观察中断，不影响同步；下一轮同步/启动会再试）", ex);
        }
    }
}
