#nullable enable
namespace StarMark.Abstractions;

/// <summary>
/// GitHub Star 条目的「存活健康度」分型（片297·P-309 第一刀：死链/改名/归档巡检引擎）。
/// 落库于 <c>items.health</c>（v8 迁移列），存枚举数值，默认 <see cref="Unknown"/>（一个不认领）。
/// <para>
/// 与 <c>items.stale</c> 的分工：stale 只说「来源清单里已经没有它」这一件事实（未分型——
/// 用户取消星与仓库已死是两种命运，标灰是同一张脸）；health 把失联的<b>成因</b>探出来分型，
/// 顺带把在册行的「归档」从 extra_json 里提出来常驻成列，供过滤/统计/体检（P-308 十强开发序
/// ①的元数据底座——②活跃度画像、⑮卫生体检、㉔规则引擎都要读它）。
/// </para>
/// <para>数值即落库值，<b>只许追加、⛔ 改名重排</b>（口径同 <see cref="ItemType"/>）。</para>
/// </summary>
public enum StarHealth
{
    /// <summary>未分型（默认）。新行、探针没轮到、或探针不认领（Unavailable）时留在这档。</summary>
    Unknown = 0,
    /// <summary>在册且未归档：本轮同步清单里还在，extra_json 说它没归档。</summary>
    Alive = 1,
    /// <summary>在册但已归档：仓库作者把它设为 archived（只读封存）。每轮同步从 extra_json 本地判定，零探针。</summary>
    Archived = 2,
    /// <summary>失联但仓库健在：探针 <c>GET /repositories/{id}</c> 回 200——是用户取消星了它，不是它死了。</summary>
    Unstarred = 3,
    /// <summary>失联且探针 404：仓库已删除或转私有（按 repo id 探，改名不算死——id 永远解析到当前名）。</summary>
    Dead = 4,
}

/// <summary>单次仓库探针的三态结果（片297·P-309）。<see cref="Unavailable"/>＝「这轮说不清」而非「坏了」：探针不认领，旧值保留。</summary>
public enum RepoProbeStatus
{
    /// <summary>200：仓库健在（可能已改名——按 id 探，改名也回 200 且带回当前全名）。</summary>
    Ok,
    /// <summary>404：仓库已删除或转私有。</summary>
    NotFound,
    /// <summary>其余（403/429/5xx/网络异常/未配 Token/超时）：本轮不认领，<c>items.health</c> 保留旧值，下一轮再探。</summary>
    Unavailable,
}

/// <summary>
/// 一次探针的回执（片297·P-309）：<see cref="Status"/> 三态之外，200 时顺带带回仓库<b>当前</b>全名
/// ——改名侦测的真值腿（库里 extra_json 存的是上一轮同步时刻的全名，两者不一致＝改过名）。
/// </summary>
public readonly record struct RepoProbeResult(RepoProbeStatus Status, string? FullName);

/// <summary>
/// 巡检判据（片297·P-309）——纯函数，无 I/O：<b>在册行</b>按 extra_json 的归档位本地分型（零探针），
/// <b>失联行</b>按探针三态分型。探针 <see cref="RepoProbeStatus.Unavailable"/> 返回 null＝不认领，
/// 调用方（<c>StarHealthAuditor</c>）保留旧值。
/// </summary>
public static class StarHealthPolicy
{
    /// <summary>在册行分型：归档位每轮同步都被 <c>UpsertOne</c> 刷进 extra_json，本地现读现判，零探针。</summary>
    public static StarHealth ClassifyInSync(bool archived)
        => archived ? StarHealth.Archived : StarHealth.Alive;

    /// <summary>
    /// 失联行分型：200＝用户取消星（仓库健在）→ <see cref="StarHealth.Unstarred"/>；
    /// 404＝仓库已死/转私有 → <see cref="StarHealth.Dead"/>；Unavailable＝不认领（null）。
    /// </summary>
    public static StarHealth? ClassifyStale(RepoProbeStatus probe) => probe switch
    {
        RepoProbeStatus.Ok => StarHealth.Unstarred,
        RepoProbeStatus.NotFound => StarHealth.Dead,
        _ => null,
    };
}

/// <summary>
/// 巡检要看的<b>一行</b>（片297·P-309）：<see cref="IItemRepository.GetGitHubStarHealthRowsAsync"/> 的读模型。
/// 只交巡检要用的那几列——<c>extra_json</c> 带原文（归档位与全名都在里面，判据归
/// <see cref="StarHealthPolicy"/>/巡检器，SQL 里不该出现 JSON 解析）。
/// </summary>
public sealed class StarHealthRow
{
    public long ItemId { get; init; }
    /// <summary>形如 <c>repo-123456</c>（<c>GitHubSource.MapToItem</c> 的既有口径），探针的 repo id 从这里解析。</summary>
    public string SourceId { get; init; } = string.Empty;
    /// <summary>仅日志用（巡检汇总里念得出是哪个仓库）。</summary>
    public string Title { get; init; } = string.Empty;
    /// <summary>来源清单里已没有它（对账置位）。失联行才有资格吃探针。</summary>
    public bool Stale { get; init; }
    /// <summary>当前落库分型（<see cref="StarHealth.Unknown"/>＝未分型）。</summary>
    public StarHealth Health { get; init; }
    /// <summary><c>GitHubStarMeta</c> 序列化原文：归档位（在册分型判据）与全名（改名侦测比照）都在里面。</summary>
    public string? ExtraJson { get; init; }
}

/// <summary>一次分型落库（片297·P-309）：<see cref="IItemRepository.SetStarHealthBatchAsync"/> 的写模型。</summary>
public sealed record StarHealthUpdate(long ItemId, StarHealth Health);

/// <summary>
/// 巡检读数（片298·P-309 第二刀：界面出面）：<see cref="IItemRepository.GetStarHealthCountsAsync"/> 的读模型，
/// 设置页「GitHub Star 巡检」卡的那一句与按钮可见性都从这份读数来。
/// <para><see cref="StaleUnprobed"/>＝失联但还没探出终态的行（探针没轮到/不认领）——它们<b>不进</b>
/// 一键清的口径：处置只动探针确证过的行（<see cref="Unstarred"/>＋<see cref="Dead"/>），保守半步。</para>
/// </summary>
public sealed record StarHealthCounts(int Archived, int Unstarred, int Dead, int StaleUnprobed);
