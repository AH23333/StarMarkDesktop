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

/// <summary>重叠簇的信号腿（⑮卫生体检·P-319 第三刀）：topic 是「功能」信号，language 是辅助信号——两 kind 各自聚簇。</summary>
public enum StarHygieneOverlapKind
{
    Topic,
    Language,
}

/// <summary>
/// 功能重叠提示的判据输入一行（⑮卫生体检·P-319 第三刀）——只收聚簇要用的两根腿
/// （同 <see cref="StarHygieneRow"/> 先例：判据收窄输入面，⛔ 把整个 meta 递进判据）。
/// </summary>
public sealed record StarOverlapRow(long ItemId, IReadOnlyList<string>? Topics, string? Language);

/// <summary>
/// 功能重叠簇（⑮卫生体检·P-319 第三刀）：同一 key（topic 或语言）挂了<b>达到阈值</b>颗在册 star——
/// 「已 star 五个终端模拟器」正是⑮立项句点名的第二颗卫生问题。只报簇（key＋涉及行），
/// ⛔ 排序、⛔ 处置：哪个簇值得亮出来、亮成什么话，是界面刀与用户的事。
/// </summary>
public sealed record OverlapFinding(StarHygieneOverlapKind Kind, string Key, IReadOnlyList<long> ItemIds);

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
        var parsed = ParseHygieneRows(rows);
        var hygieneRows = new List<StarHygieneRow>(parsed.Count);
        foreach (var (itemId, meta) in parsed)
            hygieneRows.Add(new StarHygieneRow(itemId, meta.FullName, meta.Fork, meta.ParentFullName));
        return FindForkMerges(hygieneRows);
    }

    /// <summary>重叠簇的默认阈值（⑮卫生体检·P-319 第三刀）：3 颗同 key 才算「堆积」。⑮立项句「已 star 五个终端模拟器」的「五个」是修辞不是阈值——2 颗同 topic 太常见（泛 topic 撞车），3 颗起才值得一句提示。界面刀可另行传参。</summary>
    public const int DefaultOverlapThreshold = 3;

    /// <summary>
    /// 功能重叠聚簇（⑮卫生体检·P-319 第三刀）：同一 topic（或语言）挂到 <paramref name="threshold"/> 颗在册 star＝一簇。
    /// <para>
    /// 匹配按 <see cref="string.OrdinalIgnoreCase"/>（GitHub 名大小写不敏感，同 fork 归并先例）；
    /// 同一行里重复出现的 topic 只计一次（坏数据不许虚增簇数）；白空 topic、null/白空语言跳过
    /// （数据不足不假装）。topic 与语言两 kind 各自独立聚簇，互不掺和。
    /// </para>
    /// <para>阈值归调用方：引擎不设下限、不裁「哪些 key 值得报」（hacktoberfest 这类泛滥 topic 的取舍是界面刀的事）。返回⛔ 不排序——次序不是承诺面。</para>
    /// </summary>
    public static IReadOnlyList<OverlapFinding> FindOverlaps(IEnumerable<StarOverlapRow> rows, int threshold = DefaultOverlapThreshold)
    {
        var topicIds = new Dictionary<string, List<long>>(StringComparer.OrdinalIgnoreCase);
        var languageIds = new Dictionary<string, List<long>>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            if (row.Topics is not null)
            {
                // 逐行去重必须落在裁好的键上：Distinct 按原文比，只差首尾空白的 "cli" 与 " cli " 都过关，
                // 裁完却撞同一颗键 ⇒ 同一行被塞进簇两回，两颗真的同 topic 的 star 被数成「3 颗」假报一簇。
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var topic in row.Topics)
                {
                    if (string.IsNullOrWhiteSpace(topic)) continue;
                    var key = topic.Trim();
                    if (!seen.Add(key)) continue;
                    if (!topicIds.TryGetValue(key, out var ids)) topicIds[key] = ids = new List<long>();
                    ids.Add(row.ItemId);
                }
            }
            if (!string.IsNullOrWhiteSpace(row.Language))
            {
                var key = row.Language!.Trim();
                if (!languageIds.TryGetValue(key, out var ids)) languageIds[key] = ids = new List<long>();
                ids.Add(row.ItemId);
            }
        }

        var findings = new List<OverlapFinding>();
        foreach (var (key, ids) in topicIds)
            if (ids.Count >= threshold) findings.Add(new OverlapFinding(StarHygieneOverlapKind.Topic, key, ids));
        foreach (var (key, ids) in languageIds)
            if (ids.Count >= threshold) findings.Add(new OverlapFinding(StarHygieneOverlapKind.Language, key, ids));
        return findings;
    }

    /// <summary>
    /// 仓库读出的 extra_json 原文现算功能重叠簇（⑮卫生体检·P-319 第三刀：读出面复用第二刀那条）：
    /// 坏行跳过不带走报告（同 <see cref="FindForkMergesFromJson"/> 口径），解析同走唯一入口，判据只有一份。
    /// </summary>
    public static IReadOnlyList<OverlapFinding> FindOverlapsFromJson(IEnumerable<StarHygieneJsonRow> rows, int threshold = DefaultOverlapThreshold)
    {
        var parsed = ParseHygieneRows(rows);
        var overlapRows = new List<StarOverlapRow>(parsed.Count);
        foreach (var (itemId, meta) in parsed)
            overlapRows.Add(new StarOverlapRow(itemId, meta.Topics, meta.Language));
        return FindOverlaps(overlapRows, threshold);
    }

    /// <summary>把仓库原文行解析成 (id, meta)——两个 FromJson 的共用解析段，<see cref="GitHubStarExtra.TryReadJson"/> 唯一入口，坏行跳过。</summary>
    private static List<(long ItemId, GitHubStarMeta Meta)> ParseHygieneRows(IEnumerable<StarHygieneJsonRow> rows)
    {
        var list = rows as IReadOnlyList<StarHygieneJsonRow> ?? rows.ToList();
        var parsed = new List<(long ItemId, GitHubStarMeta Meta)>(list.Count);
        foreach (var row in list)
        {
            var meta = GitHubStarExtra.TryReadJson(row.ExtraJson);
            if (meta is null) continue;
            parsed.Add((row.ItemId, meta));
        }
        return parsed;
    }
}
