#nullable enable
namespace StarMark.Abstractions;

/// <summary>
/// star 卫生体检的读模型一行（⑮卫生体检·P-319 第一刀）——「收藏清单里在着的这些颗之间」
/// 什么关系的判据输入。与 <see cref="StarHealth"/> 的分工：health 管「这颗 star 还在不在」
/// （死链/取消星/归档分型，巡检的事），卫生体检管「在着的这些颗之间」的关系——fork 链归并・
/// 功能重叠提示・重复清理（P-308 十强⑮，排序裁决定位＝「巡检数据上长出来的清理工具」）。
/// </summary>
public sealed record StarHygieneRow(long ItemId, string FullName, bool Fork, string? ParentFullName);

/// <summary>
/// 仓库读出的体检行（⑮卫生体检·P-319 第二刀：读出面）：<see cref="IItemRepository.GetStarHygieneRowsAsync"/>
/// 的读模型——id 与 extra_json <b>原文</b>。只交原文不解析：解析（meta 三腿）归
/// <see cref="StarHygienePolicy.FindForkMergesFromJson"/>，SQL 不解析 JSON（口径同巡检读）。
/// </summary>
public sealed record StarHygieneJsonRow(long ItemId, string? ExtraJson);

/// <summary>
/// fork 链归并候选（⑮卫生体检·P-319 第一刀）：fork 与其上游<b>都在收藏清单里</b>——
/// 「star 了 fork 又 star 上游」正是⑮立项句点名的那颗卫生问题。
/// 只报候选：处置（留哪颗/怎么归并）是界面刀的事，引擎⛔ 替用户扔东西。
/// </summary>
public sealed record ForkMergeFinding(long ForkItemId, string ForkFullName, long UpstreamItemId, string UpstreamFullName);

/// <summary>
/// 卫生体检判据（⑮卫生体检·P-319 第一刀）——纯函数，无 I/O，坏数据不许驱动崩报告（口径同巡检分型）。
/// </summary>
public static class StarHygienePolicy
{
    /// <summary>
    /// fork 链归并：fork 行按 <see cref="StarHygieneRow.ParentFullName"/> 在清单里找上游——
    /// 找到＝候选（都在收藏里才有的归并）；上游不在清单＝孤 fork，不是卫生问题；
    /// fork 而上游缺（数据不足——payload 没给 parent）＝按「不知道」跳过，⛔ 假装无上游。
    /// <para>
    /// 同名匹配按 <see cref="string.OrdinalIgnoreCase"/>：GitHub 的 owner/repo 名大小写不敏感，
    /// parent 引用与清单行的大小写可能不一致。同名多行（理论臂：坏数据）取首行——判据要答的是
    /// 「上游在不在收藏里」，一颗就够回答。fork 链 A→B→C（三层都在清单）出两颗候选：
    /// 每颗 fork 行独立对照自己的上游。自指（上游全名＝自己的全名，坏数据）跳过。
    /// </para>
    /// </summary>
    public static IReadOnlyList<ForkMergeFinding> FindForkMerges(IEnumerable<StarHygieneRow> rows)
    {
        var list = rows as IReadOnlyList<StarHygieneRow> ?? rows.ToList();
        var byName = new Dictionary<string, StarHygieneRow>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in list)
        {
            if (string.IsNullOrEmpty(row.FullName)) continue;   // 空全名（坏数据）不进对照表
            if (!byName.ContainsKey(row.FullName)) byName[row.FullName] = row;
        }

        var findings = new List<ForkMergeFinding>();
        foreach (var fork in list)
        {
            if (!fork.Fork || string.IsNullOrEmpty(fork.ParentFullName)) continue;
            if (string.Equals(fork.ParentFullName, fork.FullName, StringComparison.OrdinalIgnoreCase)) continue;
            if (!byName.TryGetValue(fork.ParentFullName, out var upstream)) continue;    // 上游不在收藏里：孤 fork
            if (upstream.ItemId == fork.ItemId) continue;    // 同一行（同名首行恰好是自己）不是候选
            findings.Add(new ForkMergeFinding(fork.ItemId, fork.FullName, upstream.ItemId, upstream.FullName));
        }
        return findings;
    }

    /// <summary>
    /// 仓库读出的 extra_json 原文现算归并候选（⑮卫生体检·P-319 第二刀：读出面）：
    /// meta 解析走 <see cref="GitHubStarExtra"/> 唯一入口的字符串版（<see cref="GitHubStarExtra.TryReadJson"/>），
    /// 坏 JSON/缺 meta 的行<b>跳过不带走报告</b>（数据不足不假装，也不许一条坏行崩掉整份体检），
    /// 其余委托 <see cref="FindForkMerges"/>——解析只此一处，判据只有一份。
    /// </summary>
    public static IReadOnlyList<ForkMergeFinding> FindForkMergesFromJson(IEnumerable<StarHygieneJsonRow> rows)
    {
        var list = rows as IReadOnlyList<StarHygieneJsonRow> ?? rows.ToList();
        var parsed = new List<StarHygieneRow>(list.Count);
        foreach (var row in list)
        {
            var meta = GitHubStarExtra.TryReadJson(row.ExtraJson);
            if (meta is null) continue;
            parsed.Add(new StarHygieneRow(row.ItemId, meta.FullName, meta.Fork, meta.ParentFullName));
        }
        return FindForkMerges(parsed);
    }
}
