#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// 版本锚定笔记的读写面（片375·P-329 ㉙「版本锚定笔记」）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// release_notes 的读写面在这里：upsert（业务键 (item_id, tag)——重钉＝更新，用户手写数据没有
/// 首见语义）、清单（updated_at 降序——最近动的在最前）、删除（幂等答案）；随备份包走的
/// 读写在 BackupRepository。锚是 tag 字符串而非
/// 基线行外键：基线一颗条目一行、随轮转被整写覆盖，笔记要活过覆盖（v2.0 的笔记在基线轮到
/// v3.0 之后还得在）。无外键、同步 upsert 不碰（墓碑/基线/收藏同族口径）。
/// </para>
/// <para>
/// <see cref="GetReleaseBaselineTagAsync"/> 是唯一读基线表的腿：给管理面的版本输入框预填
/// 「巡检已知的最新 tag」（用户不必手打），基线的写入者仍是 ItemRepository.Releases.cs 那两条。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 落/改一条版本锚定笔记（片375·P-329）：upsert 一行——业务键 (item_id, tag)，
    /// 重钉＝更新（note/updated_at 刷新）。⓪ 空笔记/空 tag 由调用方守住（这一层只管存，
    /// 「什么算一条值得钉的笔记」是 UI 面的判据）。
    /// </summary>
    public async Task UpsertReleaseNoteAsync(ReleaseNote note, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO release_notes (item_id, tag, note, updated_at)
            VALUES (@itemId, @tag, @note, @updatedAt)
            ON CONFLICT(item_id, tag) DO UPDATE SET
                note = excluded.note, updated_at = excluded.updated_at;";
        cmd.Parameters.AddWithValue("@itemId", note.ItemId);
        cmd.Parameters.AddWithValue("@tag", note.Tag);
        cmd.Parameters.AddWithValue("@note", note.Note);
        cmd.Parameters.AddWithValue("@updatedAt", note.UpdatedAt);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// 一颗条目的版本锚定笔记清单（片375·P-329），按 updated_at 降序——最近动的在最前。
    /// 同一拍钉的两条按 tag 兜底排序（确定性）。
    /// </summary>
    public async Task<IReadOnlyList<ReleaseNote>> GetReleaseNotesAsync(long itemId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT item_id, tag, note, updated_at
            FROM release_notes
            WHERE item_id = @itemId
            ORDER BY updated_at DESC, tag ASC;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        var rows = new List<ReleaseNote>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new ReleaseNote
            {
                ItemId = reader.GetInt64(0),
                Tag = reader.GetString(1),
                Note = reader.GetString(2),
                UpdatedAt = reader.GetInt64(3),
            });
        }
        return rows;
    }

    /// <summary>
    /// 删一条版本锚定笔记（片375·P-329）。返回是否真删掉一行——没钉过就删＝false（幂等答案）。
    /// </summary>
    public async Task<bool> RemoveReleaseNoteAsync(long itemId, string tag, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM release_notes WHERE item_id = @itemId AND tag = @tag;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@tag", tag);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    /// <summary>
    /// 读一颗条目的 release 基线 tag（片375·P-329）：版本笔记输入框的预填候选。
    /// 没查过（无行）或查过但当时没有 release（tag 空串）都返回 null＝没有可预填的候选
    /// （诚实空——tag 列 NOT NULL，''＝查过没 release 的既有语义照读）。
    /// </summary>
    public async Task<string?> GetReleaseBaselineTagAsync(long itemId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT tag FROM star_release_baselines WHERE item_id = @itemId;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        var obj = await cmd.ExecuteScalarAsync(ct);
        // 无行（没查过）＝ExecuteScalar 返回 null；有行必有 tag（NOT NULL），''＝查过没 release。
        var tag = obj as string;
        return string.IsNullOrEmpty(tag) ? null : tag;
    }
}
