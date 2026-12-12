#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// 摘抄的读写面（片384·P-336 ㉗「摘抄关联」）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// item_excerpts 的读写面：挂（INSERT 返回自增 id——AUTOINCREMENT 删除后不复用）、
/// 清单（id 降序——新挂的在前）、删除（双键 item_id＋id，幂等答案）都在这里；随备份包走的
/// 读写（导出/导入/清库）在 BackupRepository（片388）。无 UNIQUE（同条目多段
/// 摘抄按时间排，重复拦截是摘抄面的判据，这一层只管存）；无外键、同步 upsert 不碰
/// （墓碑/基线/收藏/release_notes 同族口径）；条目删除后残留行无害（读侧只对活条目查，
/// id 不复用）。摘抄全文进 FTS（片392·P-336 余刀收口）：挂/删同事务重建该条目
/// search_text，再同步（UpsertOne）与全表重算（RebuildSearchTextAndIndex）两路都带既有
/// 摘抄——摘抄没有同步自愈臂（手动/书签条目不同步，抹了永不回来），三路必须全带。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 挂一段摘抄（片384·P-336 ㉗）：插入一行，返回新行的自增 id。⓪ 空内容/超线
    /// （ExcerptPolicy.MaxChars）由摘抄面守住，这一层只管存；无 UNIQUE——同条目几段像的
    /// 就几段（重复拦截是摘抄面的判据）。
    /// <para>
    /// 片392·P-336 余刀：挂上即进 FTS——同一事务内重建该条目 search_text。条目不存在
    /// （无外键的孤儿行口径）时重建内部查无行直接返回，事务照常提交——存面不因 FTS 面收窄。
    /// </para>
    /// </summary>
    public async Task<long> AddItemExcerptAsync(long itemId, string content, long createdAt, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        long id;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
            INSERT INTO item_excerpts (item_id, content, created_at)
            VALUES (@itemId, @content, @createdAt);
            SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@itemId", itemId);
            cmd.Parameters.AddWithValue("@content", content);
            cmd.Parameters.AddWithValue("@createdAt", createdAt);
            id = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
        }
        await RebuildSearchTextAsync(conn, itemId, ct);
        await tx.CommitAsync(ct);
        return id;
    }

    /// <summary>
    /// 一颗条目的摘抄清单（片384·P-336 ㉗），按 id 降序——新挂的在前（用户回来翻自己刚贴的
    /// 那段不用翻到底）。
    /// </summary>
    public async Task<IReadOnlyList<ItemExcerpt>> GetItemExcerptsAsync(long itemId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT id, item_id, content, created_at
            FROM item_excerpts
            WHERE item_id = @itemId
            ORDER BY id DESC;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        var rows = new List<ItemExcerpt>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new ItemExcerpt
            {
                Id = reader.GetInt64(0),
                ItemId = reader.GetInt64(1),
                Content = reader.GetString(2),
                CreatedAt = reader.GetInt64(3),
            });
        }
        return rows;
    }

    /// <summary>
    /// 删一段摘抄（片384·P-336 ㉗）。双键（item_id＋id）——只凭 id 删会把别的条目的同名段
    /// 一起带走。返回是否真删掉一行——没挂过就删＝false（幂等答案）。
    /// <para>
    /// 片392·P-336 余刀：真删掉才同事务重建 search_text（该段随即退出全文检索）；
    /// 没删掉不动索引——幂等答案与索引面同口径。
    /// </para>
    /// </summary>
    public async Task<bool> RemoveItemExcerptAsync(long itemId, long excerptId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        bool removed;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "DELETE FROM item_excerpts WHERE item_id = @itemId AND id = @excerptId;";
            cmd.Parameters.AddWithValue("@itemId", itemId);
            cmd.Parameters.AddWithValue("@excerptId", excerptId);
            removed = await cmd.ExecuteNonQueryAsync(ct) > 0;
        }
        if (!removed)
        {
            await tx.RollbackAsync(ct);
            return false;
        }
        await RebuildSearchTextAsync(conn, itemId, ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
