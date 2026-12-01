#nullable enable
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片352·P-309 错峰缓存小刀（（横切）GitHub API 限额治理：错峰＋缓存）的接线门。
/// 三面各钉一段：①客户端条件请求臂（If-None-Match 回传・304 第三态・ETag 采集）；
/// ②观察器把基线里的锚递给客户端、304 只触摸轮转锚（⛔ 整写基线＝抹掉 200 那轮的
/// name/published_at 快照）；③App 挂线两臂错峰（同步分页＋巡检探针＋观察器三家
/// 不挤同一拍）。行为面（304 省配额・锚照刷・换锚・无锚全量问・迁移双轨）在
/// <see cref="ReleaseWatchTests"/> 与 <see cref="MigrationRunnerTests"/> 的真库行为里钉死；
/// 这里管「接线有没有被改回裸奔」——范式同 <see cref="ReleaseNoticeUiGateTests"/>（片306 的接线门）。
/// </summary>
public sealed class ReleaseEtagGateTests
{
    private const string ClientPath = "src/StarMark.Integrations/GitHub/GitHubClient.cs";
    private const string AuditorPath = "src/StarMark.Core/Sync/ReleaseAuditor.cs";
    private const string AppPath = "src/StarMark.UI/App.xaml.cs";
    private const string ReleasesRepoPath = "src/StarMark.Data/ItemRepository.Releases.cs";

    // ────────── 节 A：客户端条件请求臂 ──────────

    [Fact]
    public void Client_SendsIfNoneMatch_CapturesEtag_AndAnswersNotModifiedOn304()
    {
        var client = Code(ReadRepoFile(ClientPath));
        var body = MethodBody(client,
            "public async Task<RepoLatestReleaseResult> GetLatestReleaseAsync(long repoId, string? ifNoneMatch, CancellationToken ct)");
        // 条件头回传（先例＝同步首页 CachedETag・P1-4）：带的是基线表的持久锚，不是客户端内存
        Assert.Contains("req.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(ifNoneMatch))", body);
        // 304 是第三态（≠Unavailable）：零配额命中，调用方据此只触摸轮转锚
        Assert.Contains("HttpStatusCode.NotModified", body);
        Assert.Contains("RepoLatestReleaseStatus.NotModified", body);
        // 锚的采集：200/404 回执给了才记（Unavailable 不记——「没问成」没有可复用的回执）
        Assert.Contains("resp.Headers.ETag?.Tag", body);
    }

    // ────────── 节 B：观察器接线（锚进锚出） ──────────

    [Fact]
    public void Auditor_PassesKnownEtag_AndNotModifiedOnlyTouchesTheAnchor()
    {
        var auditor = Code(ReadRepoFile(AuditorPath));
        // 基线里的锚递给客户端（行读模型带着 KnownEtag——没锚＝null＝不带条件头全量问）
        Assert.Contains("client.GetLatestReleaseAsync(repoId.Value, row.KnownEtag, ct)", auditor);
        // 304 只触摸轮转锚——⛔ 整写基线：name/published_at 是 200 那轮的快照，304 回执不带它们
        Assert.Contains("case RepoLatestReleaseStatus.NotModified:", auditor);
        Assert.Contains("TouchReleaseBaselineCheckedAtAsync(", auditor);
        // 问到答案的两态（Ok/NoReleases）都把新锚落库：下一轮条件请求才有得带
        Assert.Contains("result.Etag", auditor);
        // 省配额计数进汇总日志：「省了多少」念得出来才可信
        Assert.Contains("ETag 省发", auditor);
    }

    // ────────── 节 C：App 挂线两臂错峰 ──────────

    [Fact]
    public void App_StaggersReleaseWatch_AwayFromSyncAndProbes()
    {
        // 错峰常量的唯一出处是引擎（策略归引擎，挂线只引用）
        Assert.Contains("public static readonly TimeSpan StaggerDelay = TimeSpan.FromMinutes(3)",
            Code(ReadRepoFile(AuditorPath)));
        var app = Code(ReadRepoFile(AppPath));
        // 两处触发臂都带错峰：同步收尾那一拍＝同步分页＋巡检探针已经烧着配额，观察器错开
        Assert.Contains("await Task.Delay(StarMark.Core.Sync.ReleaseAuditor.StaggerDelay)", app);
        Assert.Contains("TimeSpan.FromSeconds(30) + StarMark.Core.Sync.ReleaseAuditor.StaggerDelay", app);
    }

    // ────────── 节 D：触摸不许整写（读写面的分工钉死） ──────────

    [Fact]
    public void Touch_UpdatesCheckedAtOnly_NeverRewritesTheAnswer()
    {
        var repo = Code(ReadRepoFile(ReleasesRepoPath));
        var body = MethodBody(repo,
            "public async Task TouchReleaseBaselineCheckedAtAsync(long itemId, long checkedAt, CancellationToken ct = default)");
        // 只动轮转锚：SET 清单里只有 checked_at——多一列就是把 304 的「没变」语义写穿
        Assert.Contains("SET checked_at = @checkedAt WHERE item_id = @itemId", body);
    }
}
