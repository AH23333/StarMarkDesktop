#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// README 离线快照的读写面（片381·P-335 ㉖「离线快照资料馆」第一刀：引擎刀）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，
/// 不是一个新抽象层。
/// <para>
/// <c>star_readme_snapshots</c> 的<b>写入者全在这里</b>：<see cref="SetReadmeSnapshotAsync"/>
/// （问到答案的整行 upsert——快照器调用）与 <see cref="TouchReadmeSnapshotFetchedAtAsync"/>
/// （304 命中/档在时的 404 只刷轮转锚，答案原样不动）。行住独立表而非 extra_json——
/// extra_json 每轮同步被 upsert 整体重写，放那儿活不过一轮同步（基线/墓碑同族口径）。
/// 行记的是<b>本地档的状态</b>（字节数/缓存锚/轮转锚）；README 内容本体在盘上
/// （<see cref="ReadmeArchive"/>——「行是账、档是货」，404 时货还在、账不抹货）。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 取一批快照候选（片381·P-335）。轮转公平写进 ORDER BY：没拉过的（快照表无行）先来、
    /// 按 id 稳定推进；拉过的按 fetched_at 最久优先——「最久没拉的先拉」，预算固定时全部
    /// 轮到只是时间问题。只取在册（stale=0）行：档库收「还 star 着的」，失联行由 ① 巡检管生死。
    /// </summary>
    public async Task<System.Collections.Generic.IReadOnlyList<ReadmeSnapshotRow>> GetReadmeSnapshotRowsAsync(int limit, System.Threading.CancellationToken ct = default)
    {
        if (limit <= 0) return [];
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.id, i.source_id, i.title, i.extra_json, s.etag, s.fetched_at, s.byte_length
            FROM items i
            LEFT JOIN star_readme_snapshots s ON s.item_id = i.id
            WHERE i.source = 'github' AND i.type = 'githubstar' AND i.stale = 0
            ORDER BY (s.item_id IS NULL) DESC, s.fetched_at ASC, i.id ASC
            LIMIT @limit";
        cmd.Parameters.AddWithValue("@limit", limit);

        var rows = new System.Collections.Generic.List<ReadmeSnapshotRow>();
        using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new ReadmeSnapshotRow
            {
                ItemId = reader.GetInt64(reader.GetOrdinal("id")),
                SourceId = reader.GetString(reader.GetOrdinal("source_id")),
                Title = reader.GetString(reader.GetOrdinal("title")),
                ExtraJson = reader.IsDBNull(reader.GetOrdinal("extra_json")) ? null : reader.GetString(reader.GetOrdinal("extra_json")),
                KnownEtag = reader.IsDBNull(reader.GetOrdinal("etag")) ? null : reader.GetString(reader.GetOrdinal("etag")),
                FetchedAt = reader.IsDBNull(reader.GetOrdinal("fetched_at")) ? null : reader.GetInt64(reader.GetOrdinal("fetched_at")),
                KnownByteLength = reader.IsDBNull(reader.GetOrdinal("byte_length")) ? null : reader.GetInt64(reader.GetOrdinal("byte_length")),
            });
        }
        return rows;
    }

    /// <summary>
    /// 取单颗的快照拉取读模型（片381·P-335）：菜单「离线快照」按需单发
    /// （<c>ReadmeArchiver.FetchOneAsync</c>）用——档不在时当场拉一发，走与轮转同一条
    /// per-row 路径（缓存锚/轮转锚共用）。行不在（刚被同步删掉/虚拟行）返回 null。
    /// </summary>
    public async Task<ReadmeSnapshotRow?> GetReadmeSnapshotRowAsync(long itemId, System.Threading.CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.id, i.source_id, i.title, i.extra_json, s.etag, s.fetched_at, s.byte_length
            FROM items i
            LEFT JOIN star_readme_snapshots s ON s.item_id = i.id
            WHERE i.id = @id";
        cmd.Parameters.AddWithValue("@id", itemId);

        using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new ReadmeSnapshotRow
        {
            ItemId = reader.GetInt64(reader.GetOrdinal("id")),
            SourceId = reader.GetString(reader.GetOrdinal("source_id")),
            Title = reader.GetString(reader.GetOrdinal("title")),
            ExtraJson = reader.IsDBNull(reader.GetOrdinal("extra_json")) ? null : reader.GetString(reader.GetOrdinal("extra_json")),
            KnownEtag = reader.IsDBNull(reader.GetOrdinal("etag")) ? null : reader.GetString(reader.GetOrdinal("etag")),
            FetchedAt = reader.IsDBNull(reader.GetOrdinal("fetched_at")) ? null : reader.GetInt64(reader.GetOrdinal("fetched_at")),
            KnownByteLength = reader.IsDBNull(reader.GetOrdinal("byte_length")) ? null : reader.GetInt64(reader.GetOrdinal("byte_length")),
        };
    }

    /// <summary>
    /// 落/刷一颗快照行（片381·P-335）：upsert <c>star_readme_snapshots</c> 一行——问到答案
    /// （200 档已落盘，或 404 当时没有 README）的那一刻就写（fetched_at 是轮转公平的锚，
    /// 不写＝这颗永远排最前面白吃预算）；「没问成」（Unavailable）由调用方不调这条来守住。
    /// </summary>
    public async Task SetReadmeSnapshotAsync(long itemId, long byteLength, string? etag, long fetchedAt, System.Threading.CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO star_readme_snapshots (item_id, byte_length, etag, fetched_at)
            VALUES (@itemId, @byteLength, @etag, @fetchedAt)
            ON CONFLICT(item_id) DO UPDATE SET
                byte_length = excluded.byte_length,
                etag = excluded.etag,
                fetched_at = excluded.fetched_at";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@byteLength", byteLength);
        cmd.Parameters.AddWithValue("@etag", (object?)etag ?? System.DBNull.Value);
        cmd.Parameters.AddWithValue("@fetchedAt", fetchedAt);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// 只刷一颗快照行的轮转锚（片381·P-335）：304 命中（档按 ETag 语义原样有效不动）与
    /// 「档在盘上时的 404」（旧档不抹、状态不动，只推进轮转）都走这条——SET 清单里只有
    /// fetched_at 一列（口径同 <c>TouchReleaseBaselineCheckedAtAsync</c>：多一列就是
    /// 把「没变」/「旧档还在」的语义写穿）。行不在时静默落一行（byte_length=0 的空账）：
    /// 能走到这里的调用前提是行刚被读过，竞赛窗口只有同步删除那一拍，落空账比抛错诚实。
    /// </summary>
    public async Task TouchReadmeSnapshotFetchedAtAsync(long itemId, long fetchedAt, System.Threading.CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO star_readme_snapshots (item_id, byte_length, fetched_at)
            VALUES (@itemId, 0, @fetchedAt)
            ON CONFLICT(item_id) DO UPDATE SET fetched_at = excluded.fetched_at";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@fetchedAt", fetchedAt);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
