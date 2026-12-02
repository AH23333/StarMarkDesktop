#nullable enable

namespace StarMark.Abstractions;

/// <summary>
/// 活动事件类型。对应浏览器扩展 <c>ActivityKind</c>（star_add / star_remove / ...）。
/// 存储时用 <see cref="Enum.ToString()"/> 的小写形式（如 <c>staradd</c>），读取时忽略大小写解析。
/// </summary>
public enum ActivityKind
{
    StarAdd,
    StarRemove,
    BookmarkAdd,
    BookmarkRemove,
    FileAdd,
    FileRemove,
    ClipAdd,
    ClipRemove,
    ItemDelete,

    // 用户主动操作的通用事件（#51）：与上面「来源专属」事件区分，只由用户交互路径写入
    // （待办/随记增删、快捷入口增删、改笔记、改标签），后台同步 / 种子 / 还原一律不写。
    // 最近活动格据此上三色：ItemAdd=绿(增)、ItemDelete=红(删)、ItemModify=黄(改)。
    /// <summary>用户新增内容条目（待办 / 随记 / 拖入快捷入口）→ 绿。</summary>
    ItemAdd,
    /// <summary>用户编辑内容（改笔记 / 增删标签）→ 黄。</summary>
    ItemModify,

    // 引擎发现的事件（片305·P-313 第二刀）：与上面两族都不同——不是用户点的，也不是同步
    // upsert 的增删，而是后台观察器「看见了一件值得记的事」。只由引擎观察器写入（ReleaseAuditor
    // 发现已 star 的项目发了新 release；StarHealthAuditor 的改名侦测发现失联行对应的仓库已改名——
    // 片353·P-309 第三刀），三色归类落中性灰（Neutral 兜底：不是增删改，
    // ⛔ 冒充——P-3 口径）。枚举只许追加、⛔ 改名重排（口径同 ItemType/StarHealth）。
    /// <summary>已 star 的项目发布了新 release（release 观察器发现，非用户操作）→ 中性。</summary>
    ReleaseSeen,
    /// <summary>失联行对应的仓库已改名（巡检探针按 repo id 带回当前全名、与库存名不一致＝改过名；
    /// 非用户操作，片353·P-309 第三刀）→ 中性。标题快照念「旧名→新名」，URI 指当前全名的仓库页。</summary>
    RepoRenamed,
}

/// <summary>
/// 一条活动记录。对应 <c>activity</c> 表的一行；不是条目本身，而是「发生了什么」的事件。
/// 已被同步移除/取消 Star 的主体在 <c>items</c> 里可能已不存在，但事件会保留，
/// 因此活动时间线能回答「这段时间我增删了什么」（见扩展对比方案 P1-3）。
/// </summary>
public sealed class ActivityRecord
{
    public long Id { get; set; }

    /// <summary>Unix 秒时间戳。</summary>
    public long At { get; set; }

    public ActivityKind Kind { get; set; }

    /// <summary>来源键 <c>source:source_id</c>，用于回查条目（若仍存在）。</summary>
    public string? ItemKey { get; set; }

    /// <summary>事件主体标题（取条目标题的快照，主体消失后仍可读）。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>可打开的 URI（取条目 URI 的快照）。</summary>
    public string? Uri { get; set; }
}
