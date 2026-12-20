#nullable enable
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Integrations.GitHub;

namespace StarMark.Tests;

/// <summary>
/// 片359·P-309 第六刀（预算调度）的行为：<see cref="GitHubRateLimit"/> 的头解析（缺/坏头＝旧读数
/// 不动）与读数状态、<see cref="GitHubRateLimitPolicy"/> 判据矩阵（纯函数）、<see cref="GitHubClient"/>
/// 咽喉遥测（每条响应喂一口——绕过咽喉的腿不产遥测），以及「_http 三动词各恰一处＝全在咽喉里」
/// 的形状门。请求走脚本化 <see cref="HttpMessageHandler"/>，不触网。
/// </summary>
public sealed class GitHubRateLimitTests
{
    private static GitHubOptions Options()
        => new() { Token = "ghp_testtoken", PageSize = 100 };

    /// <summary>不问路径、按脚本应答的 handler（本文件只喂遥测/数请求，不关心 URL）。</summary>
    private sealed class ScriptHandler : HttpMessageHandler
    {
        private readonly Func<HttpResponseMessage> _respond;
        public int Requests;
        public ScriptHandler(Func<HttpResponseMessage> respond) => _respond = respond;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Requests);
            return Task.FromResult(_respond());
        }
    }

    /// <summary>给响应挂上 GitHub 配额头（与真回执同一拼写：X-RateLimit-Remaining/Reset）。</summary>
    private static HttpResponseMessage WithQuota(HttpResponseMessage response, long remaining, long reset)
    {
        response.Headers.Add("X-RateLimit-Remaining", remaining.ToString());
        response.Headers.Add("X-RateLimit-Reset", reset.ToString());
        return response;
    }

    /// <summary>探针形状的 200 回执（ProbeRepoAsync 认的那种）。</summary>
    private static HttpResponseMessage ProbeOk()
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"id\":1,\"full_name\":\"owner/repo\"}", Encoding.UTF8, "application/json"),
        };

    // ============================================================
    // 判据矩阵（GitHubRateLimitPolicy，纯函数）
    // ============================================================

    [Theory]
    [InlineData(4000, 3600, 50, true)]    // 充裕：照跑
    [InlineData(250, 3600, 50, true)]     // 边界：恰等 wanted+底仓（200）→ 跑
    [InlineData(249, 3600, 50, false)]    // 差一颗底仓 → 整轮让路
    [InlineData(10, 3600, 0, true)]       // wanted 0：没有要花的，不需要让
    [InlineData(0, -1, 50, true)]         // 窗口已过 Reset：配额已回满，旧读数过期
    public void Policy_Matrix(long remaining, long resetOffsetSeconds, int wanted, bool expected)
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_000_000);
        var snapshot = new GitHubRateLimitSnapshot(remaining,
            now.ToUnixTimeSeconds() + resetOffsetSeconds, now);

        Assert.Equal(expected, GitHubRateLimitPolicy.ShouldRun(snapshot, wanted, now));
    }

    [Fact]
    public void Policy_NoTelemetryYet_RunsWithoutGate()
    {
        // 没遥测不设卡：测试注入裸客户端照跑，冷启动第一次同步也不因「没读数」瘫痪
        Assert.True(GitHubRateLimitPolicy.ShouldRun(null, 50, DateTimeOffset.UtcNow));
        // 底仓钉死：调度判据给同步正主留的保命钱
        Assert.Equal(200, GitHubRateLimitPolicy.MinQuotaFloor);
    }

    // ============================================================
    // 头解析（GitHubRateLimit.Parse）
    // ============================================================

    [Fact]
    public void Parse_BothHeaders_ProducesSnapshot()
    {
        var resp = new HttpResponseMessage(HttpStatusCode.OK);
        resp.Headers.Add("X-RateLimit-Remaining", "4999");
        resp.Headers.Add("X-RateLimit-Reset", "1800000000");
        var now = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);

        var snapshot = GitHubRateLimit.Parse(resp.Headers, now);

        Assert.NotNull(snapshot);
        Assert.Equal(4999, snapshot!.Value.Remaining);
        Assert.Equal(1800000000, snapshot.Value.ResetUnixUtc);
        Assert.Equal(now, snapshot.Value.RecordedAtUtc);
    }

    [Theory]
    [InlineData(null, "1800000000")]   // 缺 Remaining
    [InlineData("4999", null)]         // 缺 Reset
    [InlineData("abc", "1800000000")]  // Remaining 非整数
    [InlineData("4999", "abc")]        // Reset 非整数
    [InlineData("-3", "1800000000")]   // Remaining 负＝中间盒改写，不认
    public void Parse_MissingOrBadHeaders_Null(string? remaining, string? reset)
    {
        var resp = new HttpResponseMessage(HttpStatusCode.OK);
        if (remaining is not null) resp.Headers.Add("X-RateLimit-Remaining", remaining);
        if (reset is not null) resp.Headers.Add("X-RateLimit-Reset", reset);

        Assert.Null(GitHubRateLimit.Parse(resp.Headers, DateTimeOffset.UtcNow));
    }

    // ============================================================
    // 读数状态（GitHubRateLimit）
    // ============================================================

    [Fact]
    public void State_FedFromHeaders_KeepsOldOnHeaderlessOrBad()
    {
        var limit = new GitHubRateLimit();
        Assert.Null(limit.Snapshot);   // 还没读到过带配额头的响应＝没读数（调度不设卡）

        var fed = new HttpResponseMessage(HttpStatusCode.OK);
        fed.Headers.Add("X-RateLimit-Remaining", "4999");
        fed.Headers.Add("X-RateLimit-Reset", "1800000000");
        limit.UpdateFrom(fed.Headers, DateTimeOffset.FromUnixTimeSeconds(1_700_000_000));
        Assert.True(limit.Snapshot is { Remaining: 4999, ResetUnixUtc: 1800000000 });

        // 头缺席（304 不计配额也常不带配额头；中间盒剥头也是实况）：旧读数原样
        var bare = new HttpResponseMessage(HttpStatusCode.NotModified);
        limit.UpdateFrom(bare.Headers, DateTimeOffset.FromUnixTimeSeconds(1_700_000_100));
        Assert.True(limit.Snapshot is { Remaining: 4999, ResetUnixUtc: 1800000000 });

        // 后到的好读数顶旧读数
        var fresh = new HttpResponseMessage(HttpStatusCode.OK);
        fresh.Headers.Add("X-RateLimit-Remaining", "4000");
        fresh.Headers.Add("X-RateLimit-Reset", "1800003600");
        limit.UpdateFrom(fresh.Headers, DateTimeOffset.FromUnixTimeSeconds(1_700_000_200));
        Assert.True(limit.Snapshot is { Remaining: 4000, ResetUnixUtc: 1800003600 });

        // 测试预载腿：不经响应直接摆读数
        limit.Update(new GitHubRateLimitSnapshot(3000, 1800003600, DateTimeOffset.UtcNow));
        Assert.True(limit.Snapshot is { Remaining: 3000 });
    }

    // ============================================================
    // 客户端咽喉：每条响应喂一口
    // ============================================================

    [Fact]
    public async Task Client_EveryResponseFeedsTelemetry()
    {
        var handler = new ScriptHandler(() => WithQuota(ProbeOk(), 4321, 1800000000));
        using var client = new GitHubClient(Options(), new HttpClient(handler));

        await client.ProbeRepoAsync(42, CancellationToken.None);

        Assert.Equal(1, handler.Requests);
        Assert.True(client.RateLimit.Snapshot is { Remaining: 4321, ResetUnixUtc: 1800000000 });
    }

    [Fact]
    public async Task Client_Headerless304_KeepsPriorSnapshot()
    {
        var withQuota = true;
        var handler = new ScriptHandler(() => withQuota
            ? WithQuota(ProbeOk(), 1000, 1800000000)
            : new HttpResponseMessage(HttpStatusCode.NotModified));
        using var client = new GitHubClient(Options(), new HttpClient(handler));

        await client.ProbeRepoAsync(1, CancellationToken.None);   // 带配额头的 200：读数进账
        withQuota = false;
        var result = await client.GetLatestReleaseAsync(2, "\"etag\"", CancellationToken.None);

        Assert.Equal(RepoLatestReleaseStatus.NotModified, result.Status);
        Assert.True(client.RateLimit.Snapshot is { Remaining: 1000 });   // 「这拍没读到」⛔ 清旧读数
    }

    // ============================================================
    // 形状门：_http 三动词各恰一处＝全在咽喉里
    // ============================================================

    [Fact]
    public void ClientShape_HttpVerbsAllGoThroughTheRateLimitChoke()
    {
        var code = SourceGate.Code(SourceGate.ReadRepoFile("src/StarMark.Integrations/GitHub/GitHubClient.cs"));

        // 三颗咽喉包装里各恰一处直发；别处再冒出一处＝有腿绕过遥测（调度方看不见它花的配额）
        Assert.Equal(1, Count(code, "_http.SendAsync("));
        Assert.Equal(1, Count(code, "_http.GetAsync("));
        Assert.Equal(1, Count(code, "_http.PostAsync("));
        Assert.Equal(3, Count(code, "RateLimit.UpdateFrom("));
    }

    [Fact]
    public void BothAuditors_ConsultQuotaPolicyBeforeSpending()
    {
        // 两台后台引擎开跑前都先问配额判据（片359 挂接点）：巡检在预算裁剪后、观察在候选取出后
        Assert.Contains("GitHubRateLimitPolicy.ShouldRun",
            SourceGate.Code(SourceGate.ReadRepoFile("src/StarMark.Core/Sync/StarHealthAuditor.cs")),
            StringComparison.Ordinal);
        Assert.Contains("GitHubRateLimitPolicy.ShouldRun",
            SourceGate.Code(SourceGate.ReadRepoFile("src/StarMark.Core/Sync/ReleaseAuditor.cs")),
            StringComparison.Ordinal);
    }

    private static int Count(string code, string needle)
    {
        var count = 0;
        var at = 0;
        while ((at = code.IndexOf(needle, at, StringComparison.Ordinal)) >= 0)
        {
            count++;
            at += needle.Length;
        }
        return count;
    }

    [Fact]
    public void Parse_OutOfRangeResetUnixSeconds_IsRejectedLikeOtherBadHeaders()
    {
        foreach (var reset in new[] { long.MaxValue.ToString(), long.MinValue.ToString() })
        {
            var resp = new HttpResponseMessage(HttpStatusCode.OK);
            resp.Headers.Add("X-RateLimit-Remaining", "10");
            resp.Headers.Add("X-RateLimit-Reset", reset);

            Assert.Null(GitHubRateLimit.Parse(resp.Headers, DateTimeOffset.FromUnixTimeSeconds(1_700_000_000)));
        }
    }
}
