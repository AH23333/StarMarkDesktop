#nullable enable
namespace StarMark.Abstractions;

/// <summary>
/// 「README 离线快照」单次拉取的四态（片381·P-335 ㉖「离线快照资料馆」第一刀：引擎刀）。
/// 口径同 <see cref="RepoLatestReleaseStatus"/>：<see cref="NotFound"/> 与 <see cref="Unavailable"/>
/// 是两回事——<b>404 是合法答案</b>（这颗仓库没有 README，或仓库已经不在了——事实成立，
/// 值得记进快照表刷轮转）；<see cref="Unavailable"/>（403/429/5xx/网络异常/未配 Token）＝
/// 「这轮说不清」，<b>不写表</b>——写了就把「没问成」当成了「问过没有」。
/// </summary>
public enum ReadmeFetchStatus
{
    /// <summary>200：带回 README 原文（raw 形回执，body 就是文件字节）。</summary>
    Ok,
    /// <summary>404：仓库没有 README（或仓库已不在）——合法答案，值得记零长行刷轮转；
    /// 盘上已有的旧档<b>不抹</b>（「404 也不怕」正是这颗功能的名分：档攒下了就是用户的）。</summary>
    NotFound,
    /// <summary>其余（403/429/5xx/网络异常/未配 Token/空体 200）：本轮不认领，表不写，下一轮重查。</summary>
    Unavailable,
    /// <summary>304（If-None-Match 命中）：自上轮以来 README 没变——档按 ETag 语义原样有效，
    /// 零配额（GitHub 不计 304）；调用方只刷轮转锚（fetched_at）。</summary>
    NotModified,
}

/// <summary>
/// 一次「README 离线快照」拉取的回执（片381·P-335）。<see cref="Content"/>＝200 raw 回执的
/// 文件字节（原样落盘，不做解码重编码——README 可能带 BOM/非 UTF-8 编码，字节直存零损耗）；
/// 其余三态一律 null。<see cref="Etag"/>＝200/404 回执带的 ETag 原文（含引号，
/// <c>If-None-Match</c> 原样回传——口径同 <see cref="RepoLatestReleaseResult.Etag"/>）；
/// null＝回执没给或不认领，下一轮全量问。
/// </summary>
public readonly record struct ReadmeFetchResult(
    ReadmeFetchStatus Status,
    byte[]? Content,
    string? Etag = null);

/// <summary>
/// 按需单发（菜单「离线快照」点下去那一刻）的结果三态（片381·P-335）：与
/// <see cref="ReadmeFetchStatus"/> 的四态分开——菜单只关心「档现在开不开得了」，
/// 304 与 200 对它都是「档在」（Archived），坏 meta/未配 Token/网络挂与 5xx 都是「没拿到」（Failed）。
/// </summary>
public enum ReadmeFetchOutcome
{
    /// <summary>档已在盘上（原本就在，或这一发拉到了/304 命中）——可以开了。</summary>
    Archived,
    /// <summary>GitHub 答了 404：这颗没有 README（或仓库已不在）——没有可开的档。</summary>
    NoReadme,
    /// <summary>没拿到（坏 meta/未配 Token/配额/网络/5xx）——后台轮转会再试。</summary>
    Failed,
}

/// <summary>
/// README 离线快照要拉的一行（片381·P-335）：<see cref="IItemRepository.GetReadmeSnapshotRowsAsync"/>
/// 的读模型（口径同 <see cref="ReleaseWatchRow"/>）。LEFT JOIN 出的快照表三列：
/// <c>null</c>＝从没拉过（排候选最前）；有值＝问过的轮转锚与缓存锚。
/// </summary>
public sealed class ReadmeSnapshotRow
{
    public long ItemId { get; init; }
    /// <summary>形如 <c>repo-123456</c>（<c>GitHubSource.MapToItem</c> 的既有口径），仅日志念得出是哪颗。</summary>
    public string SourceId { get; init; } = string.Empty;
    /// <summary>仅日志用。</summary>
    public string Title { get; init; } = string.Empty;
    /// <summary>extra_json 原文：README 端点按 owner/repo 问，全名从这解
    /// （<see cref="GitHubStarExtra.TryReadJson"/>——唯一解析入口）；标题是「repo · 语言」不是全名，⛔ 借标题。</summary>
    public string? ExtraJson { get; init; }
    /// <summary>快照表里的上一轮 ETag 缓存锚：null＝没问过/上轮回执没给——下一轮全量问。</summary>
    public string? KnownEtag { get; init; }
    /// <summary>Unix 秒轮转锚：null＝从没拉过。快照器按「最久没拉的先拉」轮转。</summary>
    public long? FetchedAt { get; init; }
    /// <summary>盘上那份档的字节数：null＝从没拉过；0＝问过、当时没有 README（404）；&gt;0＝档在盘上。
    /// 「档在不在」最终以盘为准（File.Exists）——用户手删档后这列会短暂说谎，快照器发请求前
    /// 以盘上事实盖掉缓存锚（档不在＝不带 ETag 全量重拉），自愈。</summary>
    public long? KnownByteLength { get; init; }
}
