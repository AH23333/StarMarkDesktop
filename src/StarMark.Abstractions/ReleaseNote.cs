#nullable enable
using System;

namespace StarMark.Abstractions;

/// <summary>
/// 一条版本锚定笔记（片375·P-329 ㉙「版本锚定笔记」）：release_notes 表的一行——钉在
/// (条目, 版本 tag) 上的用户手写笔记（「v2.0 架构值得学」）。业务键 (ItemId, Tag)：同一颗
/// 条目同一版本一条，重钉＝更新笔记（updated_at 刷新——用户手写数据没有「首见语义」，
/// 改了就是改了，改的时刻就是这行的时刻）。
/// <para>
/// 锚是 <b>tag 字符串</b>而非基线行外键：star_release_baselines 一颗条目只有一行、随轮转
/// 被整写覆盖，而笔记要活过覆盖（v2.0 的笔记在基线轮到 v3.0 之后还得在——锚死基线行＝
/// 基线一转笔记就丢）。tag 与基线的 tag 同源（GitHub release 回执的 tag_name 原文），
/// 但两表互不引用：基线是巡检侧的现况（轮转覆盖），笔记是用户侧的沉淀（只增删于用户之手）。
/// </para>
/// </summary>
public sealed class ReleaseNote
{
    /// <summary>挂哪颗 repo 条目（items.id）。笔记是条目的资料纵深，不是主网格的条目。</summary>
    public long ItemId { get; set; }

    /// <summary>钉住的版本 tag（GitHub release 回执的 tag_name 原文，如 <c>v2.0</c>）。</summary>
    public string Tag { get; set; } = string.Empty;

    /// <summary>笔记正文（用户手写）。</summary>
    public string Note { get; set; } = string.Empty;

    /// <summary>最近一次钉/改的 Unix 秒。</summary>
    public long UpdatedAt { get; set; }
}
