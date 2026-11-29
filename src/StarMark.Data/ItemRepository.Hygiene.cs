#nullable enable
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;

namespace StarMark.Data;

/// <summary>
/// GitHub Star 卫生体检的读面（片324·P-319 第二刀：读出面）。
/// <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>（partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// <para>只读不写：体检判据（fork 归并候选）是现算的纯函数（<see cref="StarHygienePolicy"/>），
/// 没有「体检分型落库」那一说——「在着的这些颗之间」的关系每轮现读现算，
/// 不像巡检分型（<c>items.health</c>）那样要锚进行里给徽标/过滤/统计读。</para>
/// </summary>
public sealed partial class ItemRepository
{
    /// <summary>
    /// 列出体检要看的在册 GitHub Star 行（片324·P-319）：只交 id 与 extra_json 原文——
    /// FullName/Fork/ParentFullName 全在 meta 里，解析归 <see cref="StarHygienePolicy"/> 那一侧，
    /// SQL 里不该出现 JSON 解析（口径同巡检读：多一个主人就多一处能各自改坏的口径）。
    /// <b>只取在册行</b>（stale=0）：体检管「在着的这些颗之间」，失联行是巡检的事，不进体检清单。
    /// 作用域写进 SQL：<c>source='github' AND type='githubstar'</c>——issue 收藏、热榜书签那族天然不进。
    /// </summary>
    public async Task<IReadOnlyList<StarHygieneJsonRow>> GetStarHygieneRowsAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT id, extra_json
            FROM items
            WHERE source = 'github' AND type = 'githubstar' AND stale = 0;";
        var rows = new List<StarHygieneJsonRow>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new StarHygieneJsonRow(
                reader.GetInt64(0),
                reader.IsDBNull(1) ? null : reader.GetString(1)));
        }
        return rows;
    }
}
