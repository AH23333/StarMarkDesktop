#nullable enable
using StarMark.Abstractions;
using StarMark.Integrations.GitHub;

namespace StarMark.Core.Sync;

/// <summary>
/// GitHub Star 存活巡检器（片297·P-309 第一刀：死链/改名/归档巡检引擎）。
/// P-308 十强开发序①的引擎半刀：<b>分型落库，不出界面</b>（徽标/过滤/通知＝下一刀）。
/// <para>
/// 三件事：
/// <list type="number">
/// <item><b>在册行本地分型</b>（零探针）：归档位每轮同步都被 <c>UpsertOne</c> 刷进 extra_json，
/// <see cref="StarHealthPolicy.ClassifyInSync"/> 现读现判 Alive/Archived——一次 HTTP 都不发。</item>
/// <item><b>失联行探针分型</b>（预算内）：<see cref="StarHealthPolicy.ClassifyStale"/> 按
/// <c>ProbeRepoAsync</c> 三态分 Unstarred（200：用户取消星，仓库健在）/Dead（404：已删或转私有）；
/// Unavailable（403/429/5xx/网络层）<b>不认领</b>，旧值原样保留，下一轮再探。</item>
    /// <item><b>改名侦测</b>（活动流入账）：按 repo id 探，200 带回<b>当前</b>全名，与库里 extra_json 停在
    /// 最后一次同步时刻的全名不一致＝改过名。第三刀（片353·P-309）起照 <c>ReleaseSeen</c> 先例立
    /// <see cref="ActivityKind.RepoRenamed"/> 活动一行（「最近活动」浮面），日志与汇总照记。</item>
/// </list>
/// </para>
/// <para>
/// <b>触发时机</b>＝同步完成后（<c>SyncCompleted</c>）与启动延迟一发。stale 行本来就是同步对账
/// （<c>ReconcileStaleAsync</c>）标出来的——对账刚说完「这几条失联了」，下一拍就探它们，时机天然对齐；
/// 启动那一发覆盖「上一版二进制留下的、还没被本引擎分过型」的存量失联行。
/// </para>
/// <para><b>重入＝跳过</b>（与 <see cref="SyncCoordinator"/> 的排队闸不同口径）：巡检幂等且下一轮
/// 同步/下一次启动都会再触发，排队白付一段等待；跳过的一发不丢任何东西。</para>
/// <para><b>配额让路</b>（片359·第六刀）：预算裁剪后先问 <see cref="GitHubRateLimitPolicy"/>——
/// 客户端遥测说这轮窗口剩的配额少于「想花的＋底仓」就整轮让路一颗不发（同步分页是正主，
/// 探针是后台自己排的班）；失联行保留 Unknown（不认领），下一轮同步后再来。</para>
/// </summary>
public sealed class StarHealthAuditor
{
    /// <summary>
    /// 一轮最多发这么多颗探针（<b>唯一出处</b>：预算封顶与日志里那句「预算外」都读它）。
    /// 防的是「失联几千条的老库升级后第一次启动把限额一口气打穿」（横切注记·GitHub API 限额治理的
    /// 第一颗闸）；500/轮以内 60 分钟窗限额（5000 认证）烧不完，剩给同步/热榜那些正主。
    /// </summary>
    public const int MaxProbesPerRun = 50;

    private readonly IItemRepository _repository;
    private readonly Func<GitHubClient> _clientFactory;
    /// <summary>重入闸：TryWait(0) 抢不到＝上一轮还在跑，本轮跳过（幂等重放语义，见类注）。</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    public StarHealthAuditor(IItemRepository repository, Func<GitHubClient> clientFactory)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _clientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
    }

    /// <summary>
    /// 跑一轮巡检。返回 <c>false</c>＝上一轮没收尾、这一轮被跳过（不是失败——分型幂等，下一轮
    /// 同步/下一次启动都会再触发）。<b>除入口取消外不抛</b>：两个触发点都是 fire-and-forget，
    /// 异常在这里收编成日志，绝不许把进程里别的活带走。
    /// </summary>
    public async Task<bool> RunAsync(CancellationToken ct)
    {
        if (!await _gate.WaitAsync(0, ct))
        {
            StarLog.Info("star.health.audit：上一轮巡检尚未收尾，本轮跳过（下一轮同步会再触发）");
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
            var rows = await _repository.GetGitHubStarHealthRowsAsync(ct);
            var updates = new List<StarHealthUpdate>();
            // 失联行里还没分出终态（Unknown，或失联前留下的 Alive/Archived——失联那一刻起旧值
            // 只描述「还在册时的它」）的那些，才有资格吃探针；Unstarred/Dead 是终态，不重探
            // （预算优先给没分过型的）。
            var toProbe = new List<(StarHealthRow Row, long RepoId)>();
            int inSyncSeen = 0;

            foreach (var row in rows)
            {
                if (!row.Stale)
                {
                    inSyncSeen++;
                    if (TryReadMeta(row.ExtraJson, out var meta))
                    {
                        var health = StarHealthPolicy.ClassifyInSync(meta.Archived);
                        if (health != row.Health)
                            updates.Add(new StarHealthUpdate(row.ItemId, health));
                    }
                    // extra_json 解析不动（缺/坏）：保留旧值。在册行每轮同步都会重写 extra_json，
                    // 坏的下一轮自然修好，巡检不越俎代庖。
                }
                else if (row.Health != StarHealth.Unstarred && row.Health != StarHealth.Dead)
                {
                    var repoId = ParseRepoId(row.SourceId);
                    if (repoId is null)
                    {
                        // 形状不对的 SourceId：不探不改，日志留个案底（哪一行、长什么样）。
                        // 在预算裁剪之前剔掉：它一颗请求都不会发，不许占掉「每轮 50 颗」的预算槽位，
                        // 否则排在前面的脏行会把后面的合法行永远挤在预算外（片842）。
                        StarLog.Warn($"star.health.audit：SourceId 形状不合（期望 repo-{{id}}）：「{row.SourceId}」（item {row.ItemId}），本轮跳过");
                    }
                    else
                    {
                        toProbe.Add((row, repoId.Value));
                    }
                }
            }

            // 预算裁剪：这一轮探不完的留 Unknown，下一轮同步后再来（顺序按读出序，天然稳定）。
            var budgetSkipped = Math.Max(0, toProbe.Count - MaxProbesPerRun);
            if (toProbe.Count > MaxProbesPerRun)
                toProbe.RemoveRange(MaxProbesPerRun, toProbe.Count - MaxProbesPerRun);

            int probed = 0, unstarred = 0, dead = 0, renamed = 0;
            if (toProbe.Count > 0)
            {
                var client = _clientFactory();
                if (!client.IsConfigured)
                {
                    // 未配 Token：一颗都不探，全部留待（budgetSkipped 不掺这批——那是预算问题，
                    // 这是「没有探针可用」，汇总里分开念）。
                    StarLog.Info("star.health.audit：未配置 GitHub Token，本轮跳过探针（在册分型照常）");
                    toProbe.Clear();
                }
                else if (client.RateLimit.Snapshot is { } quota
                    && !GitHubRateLimitPolicy.ShouldRun(quota, toProbe.Count, DateTimeOffset.UtcNow))
                {
                    // 配额让路（片359·P-309 第六刀·预算调度）：这轮窗口剩的配额少于「想花的＋底仓」
                    // ——整轮让路一颗不发，失联行保留 Unknown（不认领），下一轮同步后再来。
                    // 底仓（GitHubRateLimitPolicy.MinQuotaFloor）留给同步分页那些正主。
                    StarLog.Info($"star.health.audit：GitHub 配额紧张（剩 {quota.Remaining}，重置于 "
                        + $"{DateTimeText.MonthDayClock(DateTimeOffset.FromUnixTimeSeconds(quota.ResetUnixUtc))}），"
                        + "本轮探针让路（失联行留待，下一轮同步后再来）");
                    toProbe.Clear();
                }
                else
                {
                    foreach (var (row, repoId) in toProbe)
                    {
                        ct.ThrowIfCancellationRequested();
                        RepoProbeResult probe;
                        try
                        {
                            probe = await client.ProbeRepoAsync(repoId, ct);
                        }
                        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                        {
                            // 单颗探针超时（HttpClient 抛的 TaskCanceledException 是其子类）＝这颗
                            // 说不清，不认领、不连坐其余行——口径同 SyncCoordinator 对单源超时的那条。
                            probe = new RepoProbeResult(RepoProbeStatus.Unavailable, null);
                        }
                        catch (OperationCanceledException)
                        {
                            throw;   // 调用方真的取消了整轮巡检 → 上抛（外层收编成日志，闸在 finally 放）
                        }
                        catch (Exception ex)
                        {
                            // 网络层异常（DNS、连接拒绝那族）：这颗不认领，其余行照探。
                            StarLog.Warn($"star.health.audit：探针 item {row.ItemId}（repo {repoId}）网络异常，本轮不认领：{ex.GetType().Name} {ex.Message}");
                            probe = new RepoProbeResult(RepoProbeStatus.Unavailable, null);
                        }

                        probed++;
                        var health = StarHealthPolicy.ClassifyStale(probe.Status);
                        if (health is { } classified)
                        {
                            if (classified == StarHealth.Unstarred) unstarred++; else dead++;
                            if (classified != row.Health)
                                updates.Add(new StarHealthUpdate(row.ItemId, classified));
                        }

                        // 改名侦测：200 且带回的当前全名与库内（最后一次同步时刻的）不一致。第三刀起活动流入账（片353）。
                        if (probe.Status == RepoProbeStatus.Ok
                            && !string.IsNullOrEmpty(probe.FullName)
                            && TryReadMeta(row.ExtraJson, out var meta)
                            && !string.IsNullOrEmpty(meta.FullName)
                            && !string.Equals(meta.FullName, probe.FullName, StringComparison.OrdinalIgnoreCase))
                        {
                            renamed++;
                            // 活动流入账（片353·P-309 第三刀）：照 ReleaseSeen 先例（引擎发现事件族）——
                            // itemKey 用活动族的「source:source_id」口径；标题/URI 是快照：标题念
                            // 「旧名→新名」（自名不翻），URI 指当前全名的仓库页（按 id 探出来的当前地址，
                            // 行不在了也念得出、点得开）。行的存名不回写：失联行的 extra_json 停在
                            // 取消星时刻是设计（同步不再刷它），巡检不抢同步的列。
                            await _repository.LogActivityAsync(
                                ActivityKind.RepoRenamed, $"github:{row.SourceId}",
                                $"「{meta.FullName}」→「{probe.FullName}」",
                                $"https://github.com/{probe.FullName}", ct);
                            StarLog.Info($"star.health.audit：仓库已改名（item {row.ItemId}）：「{meta.FullName}」→「{probe.FullName}」");
                        }
                    }
                }
            }

            var changed = updates.Count == 0 ? 0 : await _repository.SetStarHealthBatchAsync(updates, ct);
            StarLog.Info($"star.health.audit：行 {rows.Count}（在册 {inSyncSeen}·失联 {rows.Count - inSyncSeen}），"
                         + $"探针 {probed}（unstarred {unstarred}·dead {dead}·改名 {renamed}），"
                         + $"预算外 {budgetSkipped}，落库 {changed}");
        }
        catch (OperationCanceledException)
        {
            StarLog.Info("star.health.audit：本轮巡检被取消（已探的分型下轮重放，无损）");
        }
        catch (Exception ex)
        {
            // 两个触发点都是 fire-and-forget：这里收编一切，绝不许把进程里别的活带走。
            // 半轮的分型已经落过一批批（SetStarHealthBatchAsync 一批一事务），收编≠回滚——
            // 已落的分型是真探出来的事实，保留。
            StarLog.Error("star.health.audit.failed（巡检中断，不影响同步；下一轮同步/启动会再试）", ex);
        }
    }

    /// <summary>
    /// 解析 <c>repo-{id}</c> 形状的 SourceId（<c>GitHubSource.MapToItem</c> 的既有口径）。
    /// 非 <c>repo-</c> 前缀、id 非正数都返回 null——探针不值得为它们发请求。
    /// </summary>
    internal static long? ParseRepoId(string sourceId)
    {
        if (string.IsNullOrEmpty(sourceId) || !sourceId.StartsWith("repo-", StringComparison.Ordinal))
            return null;
        return long.TryParse(sourceId.AsSpan("repo-".Length), out var id) && id > 0 ? id : null;
    }

    /// <summary>
    /// 解析 extra_json（<c>GitHubSource.MapToItem</c> 用默认序列化选项写的 <c>GitHubStarMeta</c>）。
    /// 缺/坏返回 false，调用方保留旧值——巡检不修数（每轮同步会重写它）。
    /// 解析本体走 <see cref="GitHubStarExtra.TryReadJson"/>（唯一入口）：这里只补 out/bool 形状。
    /// </summary>
    private static bool TryReadMeta(string? extraJson, out GitHubStarMeta meta)
    {
        var parsed = GitHubStarExtra.TryReadJson(extraJson);
        if (parsed is null)
        {
            meta = new GitHubStarMeta();
            return false;
        }
        meta = parsed;
        return true;
    }
}
