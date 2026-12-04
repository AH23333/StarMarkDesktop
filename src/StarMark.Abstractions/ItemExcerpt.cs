#nullable enable

namespace StarMark.Abstractions;

/// <summary>
/// 一条摘抄（片384·P-336 ㉗「摘抄关联」）：item_excerpts 表的一行——研究某项目时复制的
/// 关键代码片段，挂到条目上（「这段就是当时想抄下来的那句」）。一颗条目可以挂多段
/// （无 UNIQUE——重复拦截是摘抄面的判据，这一层只管存），按 id 降序念（新挂的在前）。
/// <para>
/// id 是 <b>AUTOINCREMENT</b> 自增主键：删除后不复用——清单序靠它（id 复用会让删过的位置
/// 看起来倒插）。挂哪颗条目由 <see cref="ItemId"/> 说；条目删除后残留行无害（读侧只对活条目
/// 查，id 不复用——墓碑/基线/收藏/release_notes 同族口径）。无外键、同步 upsert 不碰这张表。
/// </para>
/// </summary>
public sealed class ItemExcerpt
{
    /// <summary>自增主键（AUTOINCREMENT——删除后不复用，清单按「新挂的在前」排）。</summary>
    public long Id { get; set; }

    /// <summary>挂哪颗条目（items.id）。摘抄是条目的资料纵深，不是主网格的条目。</summary>
    public long ItemId { get; set; }

    /// <summary>摘抄正文（贴入的代码片段原文——不裁不改，存的就是用户复制时的那句）。</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>挂上那一刻的 Unix 秒（用户贴的动作时刻）。</summary>
    public long CreatedAt { get; set; }
}
