#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// 问答历史的读写面（片395·P-337 ㉜ 第五刀「问答历史跨会话」）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// ai_chat_turns 的全部读写都在这里：落轮（INSERT 返回自增 id——AUTOINCREMENT 删除后
/// 不复用）、回放（id 升序＝时间序，全量——「跨会话」就是全量，截断喂模型是提示词侧
/// 的帽，这一层不截）、清空（DELETE WHERE item_id——「清空对话」钮的库侧）。三腿都是
/// 单语句，不开事务（<c>SetReadmeSnapshotAsync</c>/<c>PutItemSummaryCacheAsync</c> 同款
/// 口径——一句 SQL 自带原子性；摘抄腿开 <c>BeginImmediate</c> 是因 FTS 重建，对话轮无
/// FTS，开事务只是白占一次 IMMEDIATE 写锁）。失败轮不落库（与「只有成了的轮才进上下文」
/// 同一口径）；无 UNIQUE（同一问可以再问——追问不是重复拦截面）；无外键、同步 upsert
/// 不碰（墓碑/基线/摘抄同族口径）；条目删除后残留行无害（读侧只对活条目查，id 不复用）。
/// FTS 不进（对话不是检索面）；总结缓存另一张表（开场白不是对话轮）。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 落一轮成了的问答（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：一问一答成对入库，
    /// 返回新行自增 id。空问/空答由调用方守住（成了的轮两半都在——这一层只管存）。
    /// </summary>
    public async Task<long> AddItemChatTurnAsync(long itemId, string question, string answer, long createdAt,
        CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO ai_chat_turns (item_id, question, answer, created_at)
            VALUES (@itemId, @question, @answer, @createdAt);
            SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@question", question);
        cmd.Parameters.AddWithValue("@answer", answer);
        cmd.Parameters.AddWithValue("@createdAt", createdAt);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    /// <summary>
    /// 一颗条目的问答历史（片395·P-337 ㉜ 第五刀「问答历史跨会话」），按 id 升序＝时间序
    /// （对话从上往下读）。没问过＝空表（诚实空）。全量端——截断是提示词侧的帽，这一层不截。
    /// </summary>
    public async Task<IReadOnlyList<AiChatTurn>> GetItemChatTurnsAsync(long itemId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT id, item_id, question, answer, created_at
            FROM ai_chat_turns
            WHERE item_id = @itemId
            ORDER BY id ASC;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        var rows = new List<AiChatTurn>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new AiChatTurn
            {
                Id = reader.GetInt64(0),
                ItemId = reader.GetInt64(1),
                Question = reader.GetString(2),
                Answer = reader.GetString(3),
                CreatedAt = reader.GetInt64(4),
            });
        }
        return rows;
    }

    /// <summary>
    /// 清空一颗条目的问答历史（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：
    /// 「清空对话」钮的库侧——只删这颗条目的行。返回删除行数（没问过＝0，幂等答案）。
    /// </summary>
    public async Task<int> ClearItemChatTurnsAsync(long itemId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ai_chat_turns WHERE item_id = @itemId;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        return await cmd.ExecuteNonQueryAsync(ct);
    }
}
