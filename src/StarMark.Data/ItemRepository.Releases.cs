#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// Release 观察的读写面（片304·P-313 第一刀：③变化提醒·引擎刀）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// <c>star_release_baselines</c> 的<b>写入者全在这里</b>：<see cref="SetReleaseBaselineAsync"/>
/// （问到答案的整行 upsert——观察器 <c>ReleaseAuditor</c> 调用）与
/// <see cref="TouchReleaseBaselineCheckedAtAsync"/>（片352·P-309：304 命中只刷轮转锚，答案原样不动）。
/// 基线住独立表而非 extra_json——extra_json 每轮同步被 upsert 整体重写，基线放那儿活不过
/// 一轮同步（巡检侧数据归巡检，同 v9 墓碑先例）。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 取一批 release 观察候选（片304·P-313）。轮转公平写进 ORDER BY：
    /// 没查过的（基线无行）先来、按 id 稳定推进；查过的按 checked_at 最久优先——
    /// 「最久没问的先问」，预算固定时全部轮到只是时间问题。只取在册（stale=0）行：
    /// 失联行由 ① 存活巡检管生死，release 提醒对已取消星的行没有收件人。
    /// <para>形状不合的 SourceId（不是 <c>repo-{正 int64}</c>）在 SQL 里就滤掉：观察器对它们只能
    /// <c>continue</c>，永远写不了基线/checked_at；若混进 <c>LIMIT 50</c> 队首会每轮反复占槽，
    /// 把后面的合法行永久挤出轮转（片843）。</para>
    /// </summary>
    public async Task<IReadOnlyList<ReleaseWatchRow>> GetReleaseWatchRowsAsync(int limit, CancellationToken ct = default)
    {
        if (limit <= 0) return [];
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.id, i.source_id, i.title, i.uri, b.tag, b.etag
            FROM items i
            LEFT JOIN star_release_baselines b ON b.item_id = i.id
            WHERE i.source = 'github' AND i.type = 'githubstar' AND i.stale = 0
              AND i.source_id GLOB 'repo-[0-9]*'
              AND substr(i.source_id, 6) NOT GLOB '*[^0-9]*'
              AND (length(ltrim(substr(i.source_id, 6), '0')) < 19
                   OR (length(ltrim(substr(i.source_id, 6), '0')) = 19
                       AND ltrim(substr(i.source_id, 6), '0') <= '9223372036854775807'))
              AND CAST(substr(i.source_id, 6) AS INTEGER) > 0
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
                // ETag 缓存锚（片352·P-309）：有基线行未必有锚（那轮回执没给）——null＝下一轮全量问。
                KnownEtag = reader.IsDBNull(5) ? null : reader.GetString(5),
            });
        }
        return rows;
    }

    /// <summary>
    /// 落/刷一颗 release 基线（片304·P-313）：upsert 一行（问到答案的那一刻就写——
    /// checked_at 是轮转锚，不写＝这颗永远排最前白吃预算）。「没问成」不落这条
    /// （调用方守住），写了就把「没问成」当成了「问过没有」。
    /// <paramref name="etag"/>（片352·P-309 错峰缓存小刀）＝这轮回执的 ETag 缓存锚，
    /// 与答案同写同刷（200 的换新/404 的照带）——下一轮条件请求（304 零配额）才有得带。
    /// </summary>
    public async Task SetReleaseBaselineAsync(long itemId, string tag, string? name, string? publishedAt, long checkedAt, string? etag, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO star_release_baselines (item_id, tag, name, published_at, checked_at, etag)
            VALUES (@itemId, @tag, @name, @publishedAt, @checkedAt, @etag)
            ON CONFLICT(item_id) DO UPDATE SET
                tag = excluded.tag, name = excluded.name,
                published_at = excluded.published_at, checked_at = excluded.checked_at, etag = excluded.etag;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@tag", tag ?? string.Empty);
        cmd.Parameters.AddWithValue("@name", (object?)name ?? System.DBNull.Value);
        cmd.Parameters.AddWithValue("@publishedAt", (object?)publishedAt ?? System.DBNull.Value);
        cmd.Parameters.AddWithValue("@checkedAt", checkedAt);
        cmd.Parameters.AddWithValue("@etag", (object?)etag ?? System.DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// 只刷一颗基线的轮转锚（片352·P-309 错峰缓存小刀）：304 命中（If-None-Match 说「自上轮
    /// 以来没变」）时调这条——tag/name/published_at/etag 按 ETag 语义<b>原样有效不动</b>，
    /// 只把 checked_at 推进；不刷＝这颗永远排候选最前面白吃每一轮的预算头部。
    /// SET 清单里只有 checked_at 一列——多一列就是把 304 的「没变」语义写穿（比如拿
    /// <see cref="SetReleaseBaselineAsync"/> 整写来代替触摸＝把 200 那轮的 name/published_at
    /// 快照抹掉，304 回执不带它们）。
    /// </summary>
    public async Task TouchReleaseBaselineCheckedAtAsync(long itemId, long checkedAt, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE star_release_baselines SET checked_at = @checkedAt WHERE item_id = @itemId;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@checkedAt", checkedAt);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
