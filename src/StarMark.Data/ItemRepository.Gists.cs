#nullable enable
using System.Text.Json;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// gist 收藏的读写面（片345·P-318 第一刀：gist 收藏·引擎刀）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// <c>gist_bookmarks</c> 的常规读写面在这里（<see cref="AddGistBookmarkAsync"/>/
/// <see cref="RemoveGistBookmarkAsync"/>）；业务收藏只走这两扇门，备份包还原另走
/// BackupRepository 的 Export/Import/Clear（片394 的 Replace 精确复原）——「唯一写入者」
/// 是业务面口径，不是全仓 SQL 垄断。收藏住独立表而非 extra_json——extra_json 每轮同步被
/// upsert 整体重写，收藏放那儿活不过一轮同步（用户状态归收藏侧，同 issue 收藏先例）。
/// gist 无 repo 挂靠也就无孤儿可扫（issue 收藏的 <c>SweepOrphanIssueBookmarksAsync</c> 在这没有对应物）。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 落/刷一条 gist 收藏（片345·P-318）：upsert 一行——业务键 gist_id 单列唯一（hash 就是全部身份）。
    /// 重复收藏＝幂等刷新：url/description/owner/is_public/file_names/updated_at 刷新（收藏那拍
    /// GitHub 应答的现况）、collected_at 首收那拍不刷（首见语义同 issue 收藏「写一次永不改」——
    /// 「第一次收进来」是这颗收藏的身世，不是现况读数）。
    /// </summary>
    public async Task AddGistBookmarkAsync(GistBookmark bookmark, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 冲突臂不碰 collected_at：首收那拍是身世不是现况——重复收藏只刷新「现在这颗 gist 长什么样」。
        cmd.CommandText = @"
            INSERT INTO gist_bookmarks (gist_id, url, description, owner, is_public, file_names, updated_at, collected_at)
            VALUES (@gistId, @url, @description, @owner, @isPublic, @fileNames, @updatedAt, @collectedAt)
            ON CONFLICT(gist_id) DO UPDATE SET
                url = excluded.url, description = excluded.description, owner = excluded.owner,
                is_public = excluded.is_public, file_names = excluded.file_names,
                updated_at = excluded.updated_at;";
        cmd.Parameters.AddWithValue("@gistId", bookmark.GistId);
        cmd.Parameters.AddWithValue("@url", bookmark.Url);
        // description/owner/updated_at 可空（无名 gist／回执没给＝诚实空）：Value=null 的参数
        // Microsoft.Data.Sqlite 会抛 "Value must be set."，必须显式传 DBNull.Value 表示 SQL NULL
        // （口径同 issue 收藏 author 臂・MigrationRunner 合并笔记那条）。
        cmd.Parameters.AddWithValue("@description", (object?)bookmark.Description ?? System.DBNull.Value);
        cmd.Parameters.AddWithValue("@owner", (object?)bookmark.Owner ?? System.DBNull.Value);
        cmd.Parameters.AddWithValue("@isPublic", bookmark.IsPublic ? 1 : 0);
        cmd.Parameters.AddWithValue("@fileNames", SerializeFileNames(bookmark.FileNames));
        cmd.Parameters.AddWithValue("@updatedAt", (object?)bookmark.UpdatedAtUnix ?? System.DBNull.Value);
        cmd.Parameters.AddWithValue("@collectedAt", bookmark.CollectedAt);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// 全部 gist 收藏清单（片345·P-318）：按首收时间降序（新收的在最前——设置页清单卡的自然叙事序）。
    /// 同一拍收的两颗按 gist_id 兜底排序（确定性：同一份输入两次同一个序）。
    /// </summary>
    public async Task<IReadOnlyList<GistBookmark>> GetGistBookmarksAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT gist_id, url, description, owner, is_public, file_names, updated_at, collected_at
            FROM gist_bookmarks
            ORDER BY collected_at DESC, gist_id ASC;";
        var rows = new List<GistBookmark>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new GistBookmark
            {
                GistId = reader.GetString(0),
                Url = reader.GetString(1),
                Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                Owner = reader.IsDBNull(3) ? null : reader.GetString(3),
                IsPublic = reader.GetInt64(4) != 0,
                FileNames = DeserializeFileNames(reader.GetString(5)),
                UpdatedAtUnix = reader.IsDBNull(6) ? null : reader.GetInt64(6),
                CollectedAt = reader.GetInt64(7),
            });
        }
        return rows;
    }

    /// <summary>
    /// 删一条 gist 收藏（片345·P-318）。返回是否真删掉一行：0 行只有一个解释——这条收藏本来就不在
    /// （业务键唯一，删过再删不会撞到别人的行），false 是幂等答案不是错误。
    /// </summary>
    public async Task<bool> RemoveGistBookmarkAsync(string gistId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM gist_bookmarks WHERE gist_id = @gistId;";
        cmd.Parameters.AddWithValue("@gistId", gistId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    /// <summary>
    /// 文件名集合 → file_names 列的 JSON 数组串（Data 层职责：列是 TEXT，序列化住在写入者身边）。
    /// 空集合＝<c>[]</c>（合法读数：回执 files 空的防御式收）。
    /// </summary>
    private static string SerializeFileNames(IReadOnlyList<string> fileNames)
        => JsonSerializer.Serialize(fileNames);

    /// <summary>
    /// file_names 列 → 文件名集合。坏 JSON＝空集合防御式收（⛔ 抛——清单渲染路上一段坏 JSON
    /// 不该掀翻整张收藏卡；空集合是「哪些文件」读数的诚实降级）。逐元素只收非空串（垃圾防御）。
    /// </summary>
    private static List<string> DeserializeFileNames(string json)
    {
        try
        {
            var parsed = JsonSerializer.Deserialize<List<string>>(json);
            if (parsed is null) return new List<string>();
            parsed.RemoveAll(string.IsNullOrEmpty);
            return parsed;
        }
        catch (JsonException)
        {
            return new List<string>();
        }
    }
}
