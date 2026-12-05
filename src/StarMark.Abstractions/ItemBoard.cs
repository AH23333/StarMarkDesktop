#nullable enable

namespace StarMark.Abstractions;

/// <summary>
/// 一条条目画板挂联（片397·P-336 ㉗「画板联动」第五刀）：item_boards 表的一行——
/// 「这块板是研究那颗条目时画的」。UNIQUE(item_id, scene_id)＝幂等锚：同一块板重复
/// 挂同一颗条目不翻倍（INSERT OR IGNORE 挡下）；无自增 id——双键
/// (item_id, scene_id) 本身就是身份，解除按双键删，清单序靠 <see cref="CreatedAt"/>。
/// <para>
/// 无外键、同步 upsert 不碰这张表（墓碑/摘抄/问答历史同族口径）；条目删除后残留行
/// 无害（读侧只对活条目查）；板档删掉后残留行也无害（面里照实说「盘上没有这块板」，
/// 只给解除不给打开）。FTS 不进：板自己的字已在板那颗 items 行里（BoardSceneIndex
/// 那条路），这张表只管归属导航。
/// </para>
/// </summary>
public sealed class ItemBoard
{
    /// <summary>挂哪颗条目（items.id）。画板是条目的研究纵深，不是主网格的条目。</summary>
    public long ItemId { get; set; }

    /// <summary>哪块板（板 id——BoardPolicy.NewSceneId 的形状，同时就是板档档名与板那颗
    /// items 行的 Title：用户在文件那边看到的与在这里看到的是同一个东西）。</summary>
    public string SceneId { get; set; } = string.Empty;

    /// <summary>挂上那一刻的 Unix 秒（「这块板开始跟着这颗条目」的时刻）。</summary>
    public long CreatedAt { get; set; }
}
