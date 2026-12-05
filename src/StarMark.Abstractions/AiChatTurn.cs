#nullable enable

namespace StarMark.Abstractions;

/// <summary>
/// 一轮成了的问答（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：ai_chat_turns 表的一行——
/// AI 问答窗口里一问一答成对存着（失败轮不落库：半截对话存下来只会教模型接着编——与
/// 「只有成了的轮才进上下文」同一口径）。一颗条目可以有多轮，按 id 升序念（时间序——
/// 对话从上往下读）；无 UNIQUE（同一问可以再问——追问不是重复拦截面）。
/// <para>
/// id 是 <b>AUTOINCREMENT</b> 自增主键：删除后不复用——回放序靠它（id 复用会让清空后
/// 再问的轮看起来倒插回旧位置）。挂哪颗条目由 <see cref="ItemId"/> 说；条目删除后残留行
/// 无害（读侧只对活条目查，id 不复用——墓碑/基线/摘抄同族口径）。无外键、同步 upsert
/// 不碰这张表；不进 FTS（对话不是检索面）。总结缓存是另一张表（summary_caches——
/// 开场白不是对话轮，「清空对话」不动它）。
/// </para>
/// </summary>
public sealed class AiChatTurn
{
    /// <summary>自增主键（AUTOINCREMENT——删除后不复用，回放按 id 升序＝时间序）。</summary>
    public long Id { get; set; }

    /// <summary>哪颗条目（items.id）。</summary>
    public long ItemId { get; set; }

    /// <summary>用户那一问（原文——问的是什么，存的就是发出去的那句）。</summary>
    public string Question { get; set; } = string.Empty;

    /// <summary>模型那一答（成了的那句原文——念给人读，也是回放进上下文的答案半边）。</summary>
    public string Answer { get; set; } = string.Empty;

    /// <summary>落轮那一刻的 Unix 秒。</summary>
    public long CreatedAt { get; set; }
}
