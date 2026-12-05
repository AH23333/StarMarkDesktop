#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// 总结缓存的读写面（片393·P-337 ㉜ 第四刀「总结缓存」）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// summary_caches 的读写全在这里：<see cref="GetItemSummaryCacheAsync"/>（读行——指纹对不对
/// 由调用方判，这一层只管端）与 <see cref="PutItemSummaryCacheAsync"/>（总结生成成功那一刻的
/// 整行 upsert）。两腿都是单语句，不开事务（<c>SetReadmeSnapshotAsync</c> 同款口径——一句
/// SQL 自带原子性，开事务只是白占一次 IMMEDIATE 写锁）。行住独立表而非 extra_json
/// （快照/墓碑同族口径——extra_json 每轮同步被 upsert 整体重写，放那儿活不过一轮）；
/// 无外键、同步 upsert 不碰；条目删除后残留行无害（读侧只对活条目查＋材料指纹对不上不认，
/// id 不复用）。缓存不进备份包（可再生物——换机/换模型/改提示词都该重生成，不该被还原）。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 读一颗条目的总结缓存行（片393·P-337 ㉜ 第四刀「总结缓存」）。没总结过（无行）返回
    /// null（诚实空）。行在但材料指纹对不上由调用方（AiSummaryService）判＝没缓存——
    /// 指纹的算法不在这一层（那是提示词侧的身份锚），这一层只管把行原样端出来。
    /// </summary>
    public async Task<ItemSummaryCache?> GetItemSummaryCacheAsync(long itemId, System.Threading.CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT item_id, summary, material_key, generated_at
            FROM summary_caches
            WHERE item_id = @itemId;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new ItemSummaryCache
        {
            ItemId = reader.GetInt64(0),
            Summary = reader.GetString(1),
            MaterialKey = reader.GetString(2),
            GeneratedAt = reader.GetInt64(3),
        };
    }

    /// <summary>
    /// 落/刷一颗条目的总结缓存（片393·P-337 ㉜ 第四刀「总结缓存」）：upsert 一行——一句话
    /// 总结生成成功那一刻就写。重复总结/重新总结＝整行覆盖：材料指纹与那句话永远成对
    /// （旧指纹配新句＝缓存说自己有效、端出来的却是按旧材料算的话）。
    /// </summary>
    public async Task PutItemSummaryCacheAsync(long itemId, string summary, string materialKey, long generatedAt,
        System.Threading.CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO summary_caches (item_id, summary, material_key, generated_at)
            VALUES (@itemId, @summary, @materialKey, @generatedAt)
            ON CONFLICT(item_id) DO UPDATE SET
                summary = excluded.summary,
                material_key = excluded.material_key,
                generated_at = excluded.generated_at";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@summary", summary);
        cmd.Parameters.AddWithValue("@materialKey", materialKey);
        cmd.Parameters.AddWithValue("@generatedAt", generatedAt);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
