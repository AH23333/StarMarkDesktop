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
            DataChangeHub.Notify(DataChangeKind.Items);   // 未来的徽标/过滤卡靠这一声刷新（片298 出面）
        return changed;
    }
}
