#nullable enable
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// issue 收藏的读写面（片317·P-317 第一刀：㉘ issue 收藏·引擎刀）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// <c>issue_bookmarks</c> 的<b>唯一写入者</b>在这里（<see cref="AddIssueBookmarkAsync"/>/
/// <see cref="RemoveIssueBookmarkAsync"/>/<see cref="SweepOrphanIssueBookmarksAsync"/>）。收藏住独立表而非
/// extra_json——extra_json 每轮同步被 upsert 整体重写，收藏放那儿活不过一轮同步（用户状态归收藏侧，同 v9 墓碑先例）。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 落/刷一条 issue 收藏（片317·P-317）：upsert 一行——业务键 (item_id, kind, number)。
    /// 重复收藏＝幂等刷新：url/title/state/author 刷新（收藏那拍 GitHub 应答的现况）、
    /// collected_at 首收那拍不刷（首见语义同 StarFirstSeen「写一次永不改」——「第一次收进来」
    /// 是这颗收藏的身世，不是现况读数）。
    /// </summary>
    public async Task AddIssueBookmarkAsync(IssueBookmark bookmark, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 冲突臂不碰 collected_at：首收那拍是身世不是现况——重复收藏只刷新「现在这颗 issue 长什么样」。
        cmd.CommandText = @"
            INSERT INTO issue_bookmarks (item_id, kind, number, url, title, state, author, collected_at)
            VALUES (@itemId, @kind, @number, @url, @title, @state, @author, @collectedAt)
            ON CONFLICT(item_id, kind, number) DO UPDATE SET
                url = excluded.url, title = excluded.title,
                state = excluded.state, author = excluded.author;";
        cmd.Parameters.AddWithValue("@itemId", bookmark.ItemId);
        cmd.Parameters.AddWithValue("@kind", IssueBookmarkKinds.ToStorage(bookmark.Kind));
        cmd.Parameters.AddWithValue("@number", bookmark.Number);
        cmd.Parameters.AddWithValue("@url", bookmark.Url ?? string.Empty);
        cmd.Parameters.AddWithValue("@title", bookmark.Title ?? string.Empty);
        cmd.Parameters.AddWithValue("@state", bookmark.State ?? string.Empty);
        // author 可为 null（GitHub 没给＝诚实空）：Value=null 的参数 Microsoft.Data.Sqlite 会抛
        // "Value must be set."，必须显式传 DBNull.Value 表示 SQL NULL（口径同 MigrationRunner 合并笔记那条）。
        cmd.Parameters.AddWithValue("@author", (object?)bookmark.Author ?? System.DBNull.Value);
        cmd.Parameters.AddWithValue("@collectedAt", bookmark.CollectedAt);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// 一颗条目的 issue 收藏清单（片317·P-317）：按编号升序（GitHub 上的自然叙事序）。
    /// 挂空的 item_id 天然空清单——残留行按活条目查（id 不复用），⛔ 专门清扫。
    /// </summary>
    public async Task<IReadOnlyList<IssueBookmark>> GetIssueBookmarksAsync(long itemId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT kind, number, url, title, state, author, collected_at
            FROM issue_bookmarks
            WHERE item_id = @itemId
            ORDER BY number ASC;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        var rows = new List<IssueBookmark>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new IssueBookmark
            {
                ItemId = itemId,
                Kind = IssueBookmarkKinds.FromStorage(reader.GetString(0)),
                Number = reader.GetInt64(1),
                Url = reader.GetString(2),
                Title = reader.GetString(3),
                State = reader.GetString(4),
                Author = reader.IsDBNull(5) ? null : reader.GetString(5),
                CollectedAt = reader.GetInt64(6),
            });
        }
        return rows;
    }

    /// <summary>
    /// 删一条 issue 收藏（片317·P-317）。返回是否真删掉一行：0 行只有一个解释——这条收藏本来就不在
    /// （业务键三元组唯一，删过再删不会撞到别人的行），false 是幂等答案不是错误。
    /// </summary>
    public async Task<bool> RemoveIssueBookmarkAsync(long itemId, IssueBookmarkKind kind, long number, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 按业务键三元组删：只动这一条收藏，⛔ 按 item_id 清场（那是「取消收藏这颗 repo 的全部」——
        // 另一颗动作，将来要也是它自己的方法）。
        cmd.CommandText = @"
            DELETE FROM issue_bookmarks
            WHERE item_id = @itemId AND kind = @kind AND number = @number;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@kind", IssueBookmarkKinds.ToStorage(kind));
        cmd.Parameters.AddWithValue("@number", number);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    /// <summary>
    /// 孤儿清扫（片320·P-317 第四刀）：删掉挂靠条目已不在 items 的收藏行，返回清掉的行数。
    /// 判据＝item_id 查无此行（条目硬删后的残留）；stale 条目仍在 items（标灰≠删除）不陪绑。
    /// 一条 DELETE 整批原子完成；0 行＝没有孤儿（幂等答案，⛔ 当错误）。
    /// </summary>
    public async Task<int> SweepOrphanIssueBookmarksAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // NOT IN (SELECT id FROM items)：items.id 是主键永不为 NULL——NOT IN 的 NULL 陷阱
        // （子查询出 NULL 时 NOT IN 恒 false、一行都删不掉）在这张表上不存在。
        cmd.CommandText = @"
            DELETE FROM issue_bookmarks
            WHERE item_id NOT IN (SELECT id FROM items);";
        return await cmd.ExecuteNonQueryAsync(ct);
    }
}
