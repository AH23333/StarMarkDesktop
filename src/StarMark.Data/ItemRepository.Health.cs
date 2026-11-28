#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// GitHub Star 巡检的读写面（片297·P-309 第一刀：死链/改名/归档巡检引擎）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// <c>items.health</c> 的<b>唯一写入者</b>在这里：<see cref="SetStarHealthBatchAsync"/>（巡检器
/// <c>StarHealthAuditor</c> 调用）。读侧 <see cref="GetGitHubStarHealthRowsAsync"/> 无行数窗口——
/// 巡检是全量对账那一族，窗口外的行会被当成「不用看」，该分型的永远轮不到。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 列出巡检要看的全部 GitHub Star 行（片297·P-309）。作用域写进 SQL：
    /// <c>source='github' AND type='githubstar'</c>——只认这一族，热榜收藏书签（source=local）、
    /// issue 收藏那类未来的 GitHub 行（另立 type 时）天然不进巡检。
    /// </summary>
    public async Task<IReadOnlyList<StarHealthRow>> GetGitHubStarHealthRowsAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // extra_json 带原文不解析：归档位（在册分型判据）与全名（改名比照）的解析归巡检器/
        // StarHealthPolicy，SQL 里不该出现 JSON 解析（多一个主人就多一处能各自改坏的口径）。
        cmd.CommandText = @"
            SELECT id, source_id, title, stale, health, extra_json
            FROM items
            WHERE source = 'github' AND type = 'githubstar';";
        var rows = new List<StarHealthRow>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new StarHealthRow
            {
                ItemId = reader.GetInt64(0),
                SourceId = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                Title = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                Stale = reader.GetInt64(3) != 0,
                Health = (StarHealth)reader.GetInt64(4),
                ExtraJson = reader.IsDBNull(5) ? null : reader.GetString(5),
            });
        }
        return rows;
    }

    /// <summary>
    /// 批量落巡检分型（片297·P-309）：逐行 <c>UPDATE items SET health</c>，返回真正落到的行数。
    /// 一批一个事务——巡检一轮的产出要么整体可见要么整体不见，不留「半轮分型」的中间态给下一轮读。
    /// <para>自卫同 <see cref="DeleteClipboardEntryAsync"/>：SQL 同时限定 Id 与
    /// (source='github', type='githubstar')——误传的 Id 不许连书签/待办的行一起改。</para>
    /// </summary>
    public async Task<int> SetStarHealthBatchAsync(IReadOnlyList<StarHealthUpdate> updates, CancellationToken ct = default)
    {
        if (updates is null || updates.Count == 0) return 0;
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        int changed;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                UPDATE items SET health = @h
                WHERE id = @id AND source = 'github' AND type = 'githubstar';";
            var pId = cmd.Parameters.Add("@id", SqliteType.Integer);
            var pH = cmd.Parameters.Add("@h", SqliteType.Integer);
            changed = 0;
            foreach (var u in updates)
            {
                pId.Value = u.ItemId;
                pH.Value = (int)u.Health;
                changed += await cmd.ExecuteNonQueryAsync(ct);
            }
        }
        await tx.CommitAsync(ct);
        if (changed > 0)
            DataChangeHub.Notify(DataChangeKind.Items);   // 徽标/过滤卡/巡检读数靠这一声刷新（片298 出面）
        return changed;
    }

    /// <summary>
    /// 数一遍巡检分型（片298·P-309 第二刀）：四桶计数一条 SELECT 拿全。分型值<b>不写死在 SQL 里</b>
    /// ——枚举经参数进去（<see cref="StarHealth"/> 是唯一出处），SQL 里写 2/3/4 就是第二份会各自改坏的口径。
    /// </summary>
    public async Task<StarHealthCounts> GetStarHealthCountsAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT
                COALESCE(SUM(CASE WHEN health = @archived THEN 1 ELSE 0 END), 0),
                COALESCE(SUM(CASE WHEN health = @unstarred THEN 1 ELSE 0 END), 0),
                COALESCE(SUM(CASE WHEN health = @dead THEN 1 ELSE 0 END), 0),
                COALESCE(SUM(CASE WHEN stale = 1 AND health NOT IN (@unstarred, @dead) THEN 1 ELSE 0 END), 0)
            FROM items
            WHERE source = 'github' AND type = 'githubstar';";
        cmd.Parameters.AddWithValue("@archived", (int)StarHealth.Archived);
        cmd.Parameters.AddWithValue("@unstarred", (int)StarHealth.Unstarred);
        cmd.Parameters.AddWithValue("@dead", (int)StarHealth.Dead);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        return new StarHealthCounts(
            Archived: Convert.ToInt32(reader.GetInt64(0)),
            Unstarred: Convert.ToInt32(reader.GetInt64(1)),
            Dead: Convert.ToInt32(reader.GetInt64(2)),
            StaleUnprobed: Convert.ToInt32(reader.GetInt64(3)));
    }

    /// <summary>
    /// 一键清掉「已探明的失联 Star 行」（片298·P-309 第二刀）：只删失联且探针确证（已取消星/已删除）
    /// 的行，待探明的失联行不动——成因没探清就删＝把「说不清」当「没问题」。
    /// 作用域自卫同 <see cref="SetStarHealthBatchAsync"/>：SQL 同时限定
    /// (source='github', type='githubstar') 与 stale=1，分型值经参数进去（枚举唯一出处）。
    /// </summary>
    public async Task<int> DeleteProbedStaleStarsAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        int removed;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                DELETE FROM items
                WHERE source = 'github' AND type = 'githubstar'
                  AND stale = 1 AND health IN (@unstarred, @dead);";
            cmd.Parameters.AddWithValue("@unstarred", (int)StarHealth.Unstarred);
            cmd.Parameters.AddWithValue("@dead", (int)StarHealth.Dead);
            removed = await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        if (removed > 0)
            DataChangeHub.Notify(DataChangeKind.Items);   // 列表里那些灰卡与巡检读数这一声之后刷新
        return removed;
    }
}
