#nullable enable
using System;
using System.Linq;
using System.Net.Http.Headers;

namespace StarMark.Integrations.GitHub;

/// <summary>
/// 一拍 GitHub 配额遥测快照（片359·P-309 第六刀：预算调度）：
/// <c>X-RateLimit-Remaining</c>／<c>X-RateLimit-Reset</c> 两粒值＋记录时刻。
/// readonly record struct——值拷贝出去那一刻就不再被后续更新追着改（调度判据读到的是稳定的过去）。
/// </summary>
public readonly record struct GitHubRateLimitSnapshot(long Remaining, long ResetUnixUtc, DateTimeOffset RecordedAtUtc);

/// <summary>
/// GitHub 配额遥测的共享读数（片359·P-309 第六刀）：DI 单例 <see cref="GitHubClient"/> 的挂件，
/// 每条响应在咽喉处喂它一口（<see cref="UpdateFrom"/>），调度方（巡检探针/release 观察）开跑前读
/// <see cref="Snapshot"/> 问「这轮窗口还够不够」。
/// <para><b>线程安全</b>：同步分页／巡检探针／release 观察三家共用同一颗客户端，遥测写入与
/// 调度读取可能跨线程交错——一把 lock 保读写原子。</para>
/// <para><b>头缺席/坏值＝不动旧读数</b>：304 不计配额也常不带配额头（GitHub 官方口径），中间盒
/// 剥头也是实况——把「这拍没读到」写成「配额回满」会让让路引擎瞬间失明。</para>
/// </summary>
public sealed class GitHubRateLimit
{
    private readonly object _gate = new();
    private GitHubRateLimitSnapshot? _snapshot;

    /// <summary>当前遥测读数；null＝还从没读到过带配额头的响应（调度不设卡，见 Policy 类注）。</summary>
    public GitHubRateLimitSnapshot? Snapshot
    {
        get { lock (_gate) return _snapshot; }
    }

    /// <summary>从响应头喂一口（<see cref="GitHubClient"/> 的三颗咽喉包装各调一次）；头缺/坏＝旧读数原样。</summary>
    public void UpdateFrom(HttpResponseHeaders headers, DateTimeOffset nowUtc)
    {
        if (Parse(headers, nowUtc) is { } parsed)
            Update(parsed);
    }

    /// <summary>不经响应直接摆一拍读数（测试预载用：探一颗库外 repo 把遥测摆到想要的位置）。</summary>
    public void Update(GitHubRateLimitSnapshot snapshot)
    {
        lock (_gate) _snapshot = snapshot;
    }

    /// <summary>
    /// 解析 <c>X-RateLimit-Remaining</c>／<c>X-RateLimit-Reset</c> 两粒头（片359·P-309 第六刀）。
    /// 缺任一粒／非整数／Remaining 为负（上限读数不会是负的——负值＝中间盒改写，不认）→ null。
    /// Reset 按 GitHub 口径是 Unix 秒。
    /// </summary>
    public static GitHubRateLimitSnapshot? Parse(HttpResponseHeaders headers, DateTimeOffset nowUtc)
    {
        if (!headers.TryGetValues("X-RateLimit-Remaining", out var remainingValues))
            return null;
        if (!headers.TryGetValues("X-RateLimit-Reset", out var resetValues))
            return null;
        if (!long.TryParse(remainingValues.FirstOrDefault() ?? "", out var remaining) || remaining < 0)
            return null;
        if (!long.TryParse(resetValues.FirstOrDefault() ?? "", out var reset) || reset < DateTimeOffset.MinValue.ToUnixTimeSeconds() || reset > DateTimeOffset.MaxValue.ToUnixTimeSeconds())
            return null;
        return new GitHubRateLimitSnapshot(remaining, reset, nowUtc);
    }
}

/// <summary>
/// 配额感知调度判据（片359·P-309 第六刀）：后台巡检/release 观察开跑前问一句「这轮窗口还够不够」
/// ——纯函数（同输入同判），读数喂 <see cref="GitHubRateLimitSnapshot"/>。
/// <para>判据矩阵：<c>snapshot == null</c>→跑（没遥测不设卡：测试注入裸客户端照跑，冷启动第一次
/// 同步也不因「没读数」瘫痪）；<c>wanted &lt;= 0</c>→跑（没有要花的就不需要让）；窗口已过 Reset→跑
/// （GitHub 按小时窗重置，过了那条线配额已回满，旧读数过期）；<c>Remaining &gt;= wanted + 底仓</c>→跑；
/// 其余→让路（这轮一颗不发）。</para>
/// <para><b>底仓</b> <see cref="MinQuotaFloor"/>：留给同步分页那些正主的保命钱——后台巡检宁可
/// 整轮让路也不把窗口打到贴墙；同步是用户点出来的动作，探针/观察是后台自己排的班。</para>
/// </summary>
public static class GitHubRateLimitPolicy
{
    /// <summary>配额底仓：调度判据给同步/用户动作留的保命钱（5000 认证窗的 4%）。</summary>
    public const long MinQuotaFloor = 200;

    /// <summary>这轮该不该跑：见类注判据矩阵。true＝照跑，false＝让路（这轮一颗不发）。</summary>
    public static bool ShouldRun(GitHubRateLimitSnapshot? snapshot, int wanted, DateTimeOffset nowUtc)
    {
        if (wanted <= 0) return true;
        if (snapshot is not { } s) return true;
        if (nowUtc.ToUnixTimeSeconds() >= s.ResetUnixUtc) return true;   // 窗口已重置：旧读数过期
        return s.Remaining >= wanted + MinQuotaFloor;
    }
}
