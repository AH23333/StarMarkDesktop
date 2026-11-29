#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// Release 观察的读写面（片304·P-313 第一刀：③变化提醒·引擎刀）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// <c>star_release_baselines</c> 的<b>唯一写入者</b>在这里：<see cref="SetReleaseBaselineAsync"/>
/// （观察器 <c>ReleaseAuditor</c> 调用）。基线住独立表而非 extra_json——extra_json 每轮同步被
/// upsert 整体重写，基线放那儿活不过一轮同步（巡检侧数据归巡检，同 v9 墓碑先例）。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 取一批 release 观察候选（片304·P-313）。轮转公平写进 ORDER BY：
    /// 没查过的（基线无行）先来、按 id 稳定推进；查过的按 checked_at 最久优先——
    /// 「最久没问的先问」，预算固定时全部轮到只是时间问题。只取在册（stale=0）行：
    /// 失联行由 ① 存活巡检管生死，release 提醒对已取消星的行没有收件人。
    /// </summary>
    public async Task<IReadOnlyList<ReleaseWatchRow>> GetReleaseWatchRowsAsync(int limit, CancellationToken ct = default)
    {
        if (limit <= 0) return [];
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.id, i.source_id, i.title, i.uri, b.tag
            FROM items i
            LEFT JOIN star_release_baselines b ON b.item_id = i.id
            WHERE i.source = 'github' AND i.type = 'githubstar' AND i.stale = 0
            ORDER BY (b.item_id IS NULL) DESC, b.checked_at ASC, i.id ASC
            LIMIT @limit;";
        cmd.Parameters.AddWithValue("@limit", limit);
        var rows = new List<ReleaseWatchRow>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new ReleaseWatchRow
            {
                ItemId = reader.GetInt64(0),
                SourceId = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                Title = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                // 条目自身的 URI：活动入账的「可打开的 URI 快照」那一栏（片305·P-313 第二刀）。
                Uri = reader.IsDBNull(3) ? null : reader.GetString(3),
                // tag 列 NOT NULL：有基线行必有值（''＝查过但当时没有 release）；
                // 无基线行（没查过）LEFT JOIN 出 NULL——KnownTag 的 null/空串两义就在这条边上。
                KnownTag = reader.IsDBNull(4) ? null : reader.GetString(4),
            });
        }
        return rows;
    }

    /// <summary>
    /// 落/刷一颗 release 基线（片304·P-313）：upsert 一行（问到答案的那一刻就写——
    /// checked_at 是轮转锚，不写＝这颗永远排最前白吃预算）。「没问成」不落这条
    /// （调用方守住），写了就把「没问成」当成了「问过没有」。
    /// </summary>
    public async Task SetReleaseBaselineAsync(long itemId, string tag, string? name, string? publishedAt, long checkedAt, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO star_release_baselines (item_id, tag, name, published_at, checked_at)
            VALUES (@itemId, @tag, @name, @publishedAt, @checkedAt)
            ON CONFLICT(item_id) DO UPDATE SET
                tag = excluded.tag, name = excluded.name,
                published_at = excluded.published_at, checked_at = excluded.checked_at;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@tag", tag ?? string.Empty);
        cmd.Parameters.AddWithValue("@name", (object?)name ?? System.DBNull.Value);
        cmd.Parameters.AddWithValue("@publishedAt", (object?)publishedAt ?? System.DBNull.Value);
        cmd.Parameters.AddWithValue("@checkedAt", checkedAt);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
