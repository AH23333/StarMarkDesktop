#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Integrations.GitHub;

namespace StarMark.Core.Sync;

/// <summary>
/// GitHub Star 的 README 离线快照器（片381·P-335 ㉖「离线快照资料馆」第一刀：引擎刀）。
/// 「star 变成攒下的资料库」的引擎半边：每颗在册 star 的 README 拉一份离线档存本地
/// （<see cref="ReadmeArchive"/> 档库），定期刷新——GitHub 挂了/仓库没了也翻得到
/// （<b>404 也不怕</b>：盘上的旧档不抹，这正是这颗功能的名分）。
/// <para>
/// 一轮三件事：取一批候选（「最久没拉的先拉」轮转，fetched_at 锚）→ 逐颗问
/// <c>GET /repos/{owner}/{repo}/readme</c>（raw 形；全名从 extra_json 的 meta 解——标题是
/// 「repo · 语言」不是全名，⛔ 借标题）→ 200＝档落盘＋行记账（字节数/ETag/轮转锚）；
/// <b>404 是合法答案</b>（没有 README，或仓库已不在）：盘上有旧档＝只刷轮转（旧档是用户的，
/// 不抹），没有＝记零长行刷轮转；304＝零配额只刷轮转；Unavailable（403/429/5xx/断网）
/// 不认领、不写行。
/// </para>
/// <para>
/// <b>行是账、档是货</b>：行（star_readme_snapshots，v19）记货的状态，货（.md 文件）在档库。
/// 「档在不在」最终以盘为准：用户手删档后行会短暂说谎，这里发请求前以盘上事实盖掉缓存锚
/// ——<b>档不在＝不带 ETag 全量重拉</b>（带着旧锚问会 304「没变」，可货已经不在了，
/// 304 救不回它；不带锚全量问才把货重新买回来，自愈）。
/// </para>
/// <para>
/// <b>触发时机</b>＝同步完成后与启动延迟一发（同 <see cref="ReleaseAuditor"/> 的双触发挂线），
/// 但比 release 观察器再错开一档（<see cref="StaggerDelay"/>＝6 分钟：同步/巡检同拍、
/// release +3、README +6——四家不挤同一拍，5000/时是全窗预算，拉平比挤尖省心）。
/// <b>重入＝跳过</b>（TryWait(0)——快照幂等可重放）。未配 Token 一颗不问。
/// </para>
/// <para>
/// <b>配额让路</b>（口径同 <see cref="ReleaseAuditor"/>）：候选取出后先问
/// <see cref="GitHubRateLimitPolicy"/>——窗口剩的配额少于「想花的＋底仓」就整轮让路一颗不问；
/// fetched_at 不刷＝候选照旧排最前，配额回满后一个不落。
/// </para>
/// <para>
/// <b>按需单发</b>（<see cref="FetchOneAsync"/>）：菜单「离线快照」点下去那一刻档不在时
/// 当场拉一发——后台轮转按预算走，首轮全量攒齐要几十轮，用户点的那颗不该等轮转；
/// 与轮转同一条 per-row 路径（缓存锚/轮转锚/落盘共用，不另养一套）。
/// </para>
/// </summary>
public sealed class ReadmeArchiver
{
    /// <summary>
    /// 一轮最多拉这么多颗（<b>唯一出处</b>：预算封顶、读候选的 limit、日志里「预算外」都读它）。
    /// 几千颗 star 每轮 50 颗，60 分钟窗限额（5000 认证）烧不完——与 ① 巡检的探针预算
    /// （<see cref="StarHealthAuditor.MaxProbesPerRun"/>）・③ 观察预算
    /// （<see cref="ReleaseAuditor.MaxChecksPerRun"/>）同量级，横切注记
    /// （GitHub API 限额治理）的第三颗闸；轮转公平在 SQL（fetched_at 最久优先），
    /// 预算固定时全部轮到只是时间问题。
    /// </summary>
    public const int MaxFetchesPerRun = 50;

    /// <summary>
    /// 与同步/巡检/release 观察错开的触发延迟（挂线两臂都读它——策略归引擎，挂线只引用）。
    /// release 观察器错开 3 分钟（<see cref="ReleaseAuditor.StaggerDelay"/>），本器再错开
    /// 一档到 6 分钟：同步收尾那一拍＝同步分页本体＋①巡检探针在同一段拍里烧配额，
    /// release +3 再叠一家，README 再同拍叠上去就是四家挤尖——错开把峰值拉平。
    /// 快照是耐心轮转：晚几分钟零损失（README 的时效以同步节拍为底）。
    /// </summary>
    public static readonly TimeSpan StaggerDelay = TimeSpan.FromMinutes(6);

    private readonly IItemRepository _repository;
    private readonly Func<GitHubClient> _clientFactory;
    /// <summary>重入闸：TryWait(0) 抢不到＝上一轮还在跑，本轮跳过（幂等重放语义，见类注）。</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    public ReadmeArchiver(IItemRepository repository, Func<GitHubClient> clientFactory)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _clientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
    }

    /// <summary>
    /// 跑一轮快照。返回 <c>false</c>＝上一轮没收尾、这一轮被跳过（不是失败——快照幂等，
    /// 下一轮同步/下一次启动都会再触发）。<b>除入口取消外不抛</b>：触发点都是 fire-and-forget，
    /// 异常在这里收编成日志，绝不许把进程里别的活带走。
    /// </summary>
    public async Task<bool> RunAsync(CancellationToken ct)
    {
        if (!await _gate.WaitAsync(0, ct))
        {
            StarLog.Info("readme.archive：上一轮快照尚未收尾，本轮跳过（下一轮同步会再触发）");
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
            // 预算裁进读面（limit）：候选按「最久没拉的先拉」排好，取满即止——
            // 这轮没轮到的下一轮自然排前面（fetched_at 没动过）。
            var rows = await _repository.GetReadmeSnapshotRowsAsync(MaxFetchesPerRun, ct);
            if (rows.Count == 0) return;

            var client = _clientFactory();
            if (!client.IsConfigured)
            {
                StarLog.Info("readme.archive：未配置 GitHub Token，本轮跳过（候选留待，不刷行）");
                return;
            }

            // 配额让路（口径同 release 观察）：窗口剩的配额少于「想花的＋底仓」就整轮让路
            // 一颗不问（同步分页是正主，快照是耐心轮转）；fetched_at 不刷＝候选照旧排最前。
            if (client.RateLimit.Snapshot is { } quota
                && !GitHubRateLimitPolicy.ShouldRun(quota, rows.Count, DateTimeOffset.UtcNow))
            {
                StarLog.Info($"readme.archive：GitHub 配额紧张（剩 {quota.Remaining}，重置于 "
                    + $"{DateTimeText.MonthDayClock(DateTimeOffset.FromUnixTimeSeconds(quota.ResetUnixUtc))}），"
                    + "本轮快照让路（候选留待，不刷轮转——下一轮它们还排前面）");
                return;
            }

            int archived = 0, etagHits = 0, noReadme = 0, unavailable = 0, badMeta = 0;
            foreach (var row in rows)
            {
                ct.ThrowIfCancellationRequested();
                ReadmeFetchStatus? status;
                try
                {
                    status = await ArchiveRowAsync(row, client, DateTimeOffset.UtcNow, ct);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    // 单颗超时＝这颗说不清，不认领、不连坐其余行——口径同 ① 巡检对单颗探针超时的那条。
                    status = ReadmeFetchStatus.Unavailable;
                }
                catch (OperationCanceledException)
                {
                    throw;   // 调用方真的取消了整轮 → 上抛（外层收编成日志，闸在 finally 放）
                }
                catch (Exception ex)
                {
                    // 网络层异常（DNS、连接拒绝那族）：这颗不认领，其余行照拉。
                    StarLog.Warn($"readme.archive：拉取 item {row.ItemId}（{row.SourceId}）网络异常，本轮不认领：{ex.GetType().Name} {ex.Message}");
                    status = ReadmeFetchStatus.Unavailable;
                }

                switch (status)
                {
                    case ReadmeFetchStatus.Ok:
                        archived++;
                        break;
                    case ReadmeFetchStatus.NotModified:
                        etagHits++;
                        break;
                    case ReadmeFetchStatus.NotFound:
                        noReadme++;
                        break;
                    case ReadmeFetchStatus.Unavailable:
                        unavailable++;
                        break;
                    default:
                        // null＝坏 meta（解不出全名）：不问不写，日志留个案底
                        // （口径同 release 观察对坏 SourceId 的处理）。
                        badMeta++;
                        break;
                }
            }

            StarLog.Info($"readme.archive：候选 {rows.Count}（入档 {archived}·ETag 省发 {etagHits}"
                         + $"·没有 README {noReadme}·不认领 {unavailable}·形状不合 {badMeta}）");
        }
        catch (OperationCanceledException)
        {
            StarLog.Info("readme.archive：本轮快照被取消（没拉成的下轮重拉，无损）");
        }
        catch (Exception ex)
        {
            // 触发点都是 fire-and-forget：这里收编一切，绝不许把进程里别的活带走。
            // 半轮的行已经一颗一颗落过（SetReadmeSnapshotAsync 单行即落），收编≠回滚——
            // 已落的行是真问到的答案，保留。
            StarLog.Error("readme.archive.failed（快照中断，不影响同步；下一轮同步/启动会再试）", ex);
        }
    }

    /// <summary>
    /// 按需单发（菜单「离线快照」点下去那一刻，片381·P-335）：档不在时当场拉这颗一发。
    /// 与轮转同一条 per-row 路径（<see cref="ArchiveRowAsync"/>——缓存锚/轮转锚/落盘共用，
    /// 不另养一套）。<b>不抛</b>（菜单路径）：坏 meta/行不在/未配 Token/网络挂一律
    /// <see cref="ReadmeFetchOutcome.Failed"/>，说清「这次没拿到」是菜单的义务，掀翻调用方不是。
    /// </summary>
    public async Task<ReadmeFetchOutcome> FetchOneAsync(long itemId, CancellationToken ct)
    {
        try
        {
            var row = await _repository.GetReadmeSnapshotRowAsync(itemId, ct);
            if (row is null) return ReadmeFetchOutcome.Failed;   // 行刚被同步删掉/虚拟行：没有可拉的

            var client = _clientFactory();
            if (!client.IsConfigured) return ReadmeFetchOutcome.Failed;

            return OutcomeOf(await ArchiveRowAsync(row, client, DateTimeOffset.UtcNow, ct));
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // 单发超时＝「这次没拿到」（片836）：HttpClient 超时抛的 TaskCanceledException 是 OCE 的
            // 子类，而菜单传的是 CancellationToken.None——旧实现下面那条无条件 rethrow 把它当成了
            // 「调用方取消」照扔出去，与 doc「网络挂一律 Failed」相反（后台轮转 RunCoreAsync 早有
            // 同款 when 守卫，同一形状的按需单发这腿漏了）。
            StarLog.Warn($"readme.archive.fetchOne：按需快照超时 (item {itemId})，本次没拿到");
            return ReadmeFetchOutcome.Failed;
        }
        catch (OperationCanceledException)
        {
            throw;   // 菜单路径不取消（CancellationToken.None），真被取消按异常语义上抛
        }
        catch (Exception ex)
        {
            StarLog.Warn($"readme.archive.fetchOne：按需快照失败 (item {itemId})：{ex.GetType().Name} {ex.Message}");
            return ReadmeFetchOutcome.Failed;
        }
    }

    /// <summary>四态（null＝坏 meta）→ 菜单三态：304 与 200 对菜单都是「档在」，都归 Archived。</summary>
    private static ReadmeFetchOutcome OutcomeOf(ReadmeFetchStatus? status) => status switch
    {
        ReadmeFetchStatus.Ok => ReadmeFetchOutcome.Archived,
        ReadmeFetchStatus.NotModified => ReadmeFetchOutcome.Archived,
        ReadmeFetchStatus.NotFound => ReadmeFetchOutcome.NoReadme,
        _ => ReadmeFetchOutcome.Failed,
    };

    /// <summary>
    /// 单颗的完整快照路径（轮转循环与按需单发共用）：解全名（extra_json 的 meta——标题是
    /// 「repo · 语言」不是全名，⛔ 借标题；<see cref="GitHubStarExtra.TryReadJson"/> 唯一入口）
    /// → 以盘上事实定缓存锚（<b>档不在＝不带 ETag 全量重拉</b>——用户手删档后行说谎，
    /// 带旧锚问会 304「没变」可货已不在，304 救不回它）→ 拉取 → 按四态落账。
    /// 返回原始四态（null＝坏 meta，没发请求）；轮转按它分桶计数、菜单按 <see cref="OutcomeOf"/> 收口。
    /// </summary>
    private async Task<ReadmeFetchStatus?> ArchiveRowAsync(
        ReadmeSnapshotRow row, GitHubClient client, DateTimeOffset now, CancellationToken ct)
    {
        var fullName = GitHubStarExtra.TryReadJson(row.ExtraJson)?.FullName;
        if (string.IsNullOrEmpty(fullName))
        {
            StarLog.Warn($"readme.archive：extra_json 里解不出全名（item {row.ItemId}，{row.SourceId}），本轮跳过");
            return null;
        }

        // 缓存锚以盘上事实收口：档在＝行里的锚可用（304 零配额）；档不在＝清空锚全量问
        // （重买货，自愈「行说档在、盘上没有」的短暂谎言）。
        var archivePath = ReadmeArchive.PathFor(row.ItemId);
        var ifNoneMatch = File.Exists(archivePath) ? row.KnownEtag : null;

        var result = await client.GetReadmeAsync(fullName, ifNoneMatch, ct);
        switch (result.Status)
        {
            case ReadmeFetchStatus.Ok:
                // 200：档落盘（先写临时名再原子改名——半写残由构造消灭，口径同 clip 采集）＋行记账。
                Directory.CreateDirectory(ReadmeArchive.Folder);
                var tempPath = archivePath + ".tmp";
                await File.WriteAllBytesAsync(tempPath, result.Content!, ct);
                File.Move(tempPath, archivePath, overwrite: true);
                await _repository.SetReadmeSnapshotAsync(
                    row.ItemId, result.Content!.Length, result.Etag, now.ToUnixTimeSeconds(), ct);
                return ReadmeFetchStatus.Ok;

            case ReadmeFetchStatus.NotModified:
                // 304：档按 ETag 语义原样有效不动（能走到 304 必然是档在才带的锚），只刷轮转锚：
                // 不刷＝这颗永远排最前白吃每一轮的预算头部。
                await _repository.TouchReadmeSnapshotFetchedAtAsync(row.ItemId, now.ToUnixTimeSeconds(), ct);
                return ReadmeFetchStatus.NotModified;

            case ReadmeFetchStatus.NotFound:
                // 404＝合法答案（没有 README，或仓库已不在）：盘上有旧档＝只刷轮转（旧档是用户的，
                // 「404 也不怕」）；没有旧档＝记零长行（README 之后补上来的那轮会被 200 接住）。
                if (row.KnownByteLength is > 0 || File.Exists(archivePath))
                    await _repository.TouchReadmeSnapshotFetchedAtAsync(row.ItemId, now.ToUnixTimeSeconds(), ct);
                else
                    await _repository.SetReadmeSnapshotAsync(
                        row.ItemId, 0, result.Etag, now.ToUnixTimeSeconds(), ct);
                return ReadmeFetchStatus.NotFound;

            default:
                // Unavailable（403/429/5xx/空体 200/未配 Token）：不认领不写行，下一轮它自然还排前面。
                return ReadmeFetchStatus.Unavailable;
        }
    }
}
