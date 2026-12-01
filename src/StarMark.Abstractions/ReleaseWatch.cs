#nullable enable
namespace StarMark.Abstractions;

/// <summary>
/// 「最新 release」查询的三态结果（片304·P-313 第一刀：③变化提醒·引擎刀）。
/// <see cref="NoReleases"/> 与 <see cref="Unavailable"/> 是两回事：<b>404 是合法答案</b>
/// （这个仓库从来没发过 release——事实成立，值得记进基线刷轮转）；Unavailable（403/429/5xx/
/// 网络异常/未配 Token）＝「这轮说不清」，<b>不写基线</b>——写了就把「没问成」当成了「问过没有」。
/// <para>
/// 片352·P-309 错峰缓存小刀加了 <see cref="NotModified"/>（304 条件请求命中）：带上一轮的
/// ETag 问「变没变」，GitHub 回 304＝「自上轮以来没变」——答案本身原样有效（基线不动），
/// 且 <b>304 不计入 API 限额</b>（GitHub 官方口径）。「没变化」是 release 观察的常态，
/// 这条臂是轮转轮询的省配额主力。三态由此变四态：304 与 Unavailable 千万不能混——
/// 前者要刷轮转锚，后者不认领。
/// </para>
/// </summary>
public enum RepoLatestReleaseStatus
{
    /// <summary>200：带回最新 release 的 tag/名称/发布时刻。</summary>
    Ok,
    /// <summary>404：仓库存在但一个 release 都没发过（GitHub 对无 release 仓库的 <c>/releases/latest</c> 回 404）。</summary>
    NoReleases,
    /// <summary>其余（403/429/5xx/网络异常/未配 Token）：本轮不认领，基线不写，下一轮重查。</summary>
    Unavailable,
    /// <summary>304（片352·P-309）：If-None-Match 命中——自上轮以来没变，基线按 ETag 语义原样有效，
    /// 零配额（GitHub 不计 304）；调用方只刷轮转锚（checked_at），<b>⛔ 整写基线</b>（304 回执不带
    /// name/published_at，整写＝把 200 那轮的快照抹掉）。</summary>
    NotModified,
}

/// <summary>
/// 一次「最新 release」查询的回执（片304·P-313）。<see cref="Tag"/> 是变化判据的唯一锚
/// （GitHub 上 tag 唯一标识一个 release；名称与发布时刻只是日志里念得出人话的那两栏）。
/// <para><see cref="Etag"/>（片352·P-309 错峰缓存小刀）＝这轮 200/404 回执带的 ETag 原文
/// （含引号，<c>If-None-Match</c> 原样回传——口径同同步首页 <c>CachedETag</c>・P1-4）；
/// null＝回执没给或没认领（Unavailable）——没有锚就全量问，不许拿旧锚硬凑。</para>
/// </summary>
public readonly record struct RepoLatestReleaseResult(
    RepoLatestReleaseStatus Status,
    string? Tag,
    string? Name,
    string? PublishedAt,
    string? Etag = null);

/// <summary>
/// Release 观察要看的<b>一行</b>（片304·P-313）：<see cref="IItemRepository.GetReleaseWatchRowsAsync"/> 的读模型。
/// <see cref="KnownTag"/> 是基线表 LEFT JOIN 出的「上次见到的最新 tag」：<c>null</c>＝从没查过
/// （首见，不发「新 release」事件——刚认识不是它变了）；空串＝查过但那时还没发过 release
/// （之后再查到有 tag，从无到有＝真正的新事件）；非空＝与本次查询结果对 tag 比大小。
/// </summary>
public sealed class ReleaseWatchRow
{
    public long ItemId { get; init; }
    /// <summary>形如 <c>repo-123456</c>（<c>GitHubSource.MapToItem</c> 的既有口径），release 查询的 repo id 从这里解析。</summary>
    public string SourceId { get; init; } = string.Empty;
    /// <summary>仅日志用（汇总里念得出是哪个仓库）。</summary>
    public string Title { get; init; } = string.Empty;
    /// <summary>条目自身的 URI（片305·P-313 第二刀）：活动入账「可打开的 URI 快照」那一栏从这里带。</summary>
    public string? Uri { get; init; }
    /// <summary>基线里的已知最新 tag：<c>null</c>＝没查过；空串＝查过、当时没有 release；非空＝比对锚。</summary>
    public string? KnownTag { get; init; }
    /// <summary>基线里的上一轮 ETag 缓存锚（片352·P-309 错峰缓存小刀）：<c>null</c>＝没问过/上轮回执没给
    /// ——下一轮不带条件头全量问；非空＝<c>If-None-Match</c> 原文（含引号），命中 304 零配额。
    /// 有锚必有基线行（锚只在问到答案那轮与基线同写），有基线行未必有锚（回执没给）。</summary>
    public string? KnownEtag { get; init; }
}
