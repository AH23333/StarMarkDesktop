#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// 条目画板挂联的读写面（片397·P-336 ㉗ 第五刀「画板联动」）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>
/// item_boards 的全部读写都在这里：挂（INSERT OR IGNORE——UNIQUE(item_id, scene_id)
/// 幂等锚，同一块板重复挂同一颗条目不翻倍）、清单（挂上时间降序——新挂的在前）、
/// 解除（双键删，幂等答案）。三腿都是单语句，不开事务（问答历史同款口径——一句 SQL
/// 自带原子性，开事务只是白占一次 IMMEDIATE 写锁；FTS 不进＝没有重建那一步）。
/// 无自增 id（双键本身就是身份）；无外键、同步 upsert 不碰（墓碑/摘抄/问答历史同族
/// 口径）；条目删除后残留行无害（读侧只对活条目查）；板档删掉后残留行无害（面里照实
/// 说「盘上没有这块板」，只给解除不给打开）。
/// </para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 挂一块板到条目（片397·P-336 ㉗ 第五刀「画板联动」）：item_boards 插一行。
    /// UNIQUE(item_id, scene_id)＝幂等锚——同一块板重复挂同一颗条目被 INSERT OR
    /// IGNORE 挡下（清单不翻倍）。这一层只管存：scene_id 由起窗那条路交来时就已定好形状。
    /// </summary>
    public async Task AddItemBoardAsync(long itemId, string sceneId, long createdAt, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT OR IGNORE INTO item_boards (item_id, scene_id, created_at)
            VALUES (@itemId, @sceneId, @createdAt);";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@sceneId", sceneId);
        cmd.Parameters.AddWithValue("@createdAt", createdAt);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// 一颗条目挂着的板（片397·P-336 ㉗ 第五刀「画板联动」），按挂上时间降序——
    /// 新挂的在前（回来翻自己刚起的那块不用翻到底）。没挂过＝空清单（诚实空）。
    /// </summary>
    public async Task<IReadOnlyList<ItemBoard>> GetItemBoardsAsync(long itemId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT item_id, scene_id, created_at
            FROM item_boards
            WHERE item_id = @itemId
            ORDER BY created_at DESC, scene_id ASC;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        var rows = new List<ItemBoard>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new ItemBoard
            {
                ItemId = reader.GetInt64(0),
                SceneId = reader.GetString(1),
                CreatedAt = reader.GetInt64(2),
            });
        }
        return rows;
    }

    /// <summary>
    /// 解除一条挂联（片397·P-336 ㉗ 第五刀「画板联动」）。双键（item_id＋scene_id）——
    /// 只凭 scene_id 删会把别的条目对同一块板的挂联一起带走。返回是否真删掉一行——
    /// 没挂过就删＝false（幂等答案）。板档与板那颗 items 行都不动：解除的是「归属」，
    /// 不是板本身。
    /// </summary>
    public async Task<bool> RemoveItemBoardAsync(long itemId, string sceneId, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM item_boards WHERE item_id = @itemId AND scene_id = @sceneId;";
        cmd.Parameters.AddWithValue("@itemId", itemId);
        cmd.Parameters.AddWithValue("@sceneId", sceneId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }
}
