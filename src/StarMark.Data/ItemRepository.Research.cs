#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// 研究队列（P-312）——带 <c>extra_json.research</c> 链的本地待办那一小节读写。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 研究队列读面：全部研究待办（含已完成）。判据用 <c>json_extract</c> 在 SQL 里下推——
    /// <see cref="ExtraJsonGuard.Safe"/> 先把坏 JSON 变 NULL，坏数据那一行只是「不算研究待办」，
    /// 不会让整条查询失败（同剪贴板分桶判据那一族的两层兜底）。
    /// </summary>
    public async Task<IReadOnlyList<Item>> GetResearchTodosAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $@"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes,
                   (SELECT GROUP_CONCAT(t.name, char(31)) FROM item_tags it
                    JOIN tags t ON t.id = it.tag_id
                    WHERE it.item_id = i.id) AS tag_names
            FROM items i
            WHERE i.source = @source AND i.type = @type
              AND json_extract({ExtraJsonGuard.Safe("i.extra_json")}, '$.research') IS NOT NULL
            ORDER BY i.created_at DESC, i.id DESC;";
        cmd.Parameters.AddWithValue("@source", ItemSources.Local);
        cmd.Parameters.AddWithValue("@type", ItemType.Todo.ToString().ToLowerInvariant());
        var items = new List<Item>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            items.Add(MapItem(reader));
        return items;
    }
}
