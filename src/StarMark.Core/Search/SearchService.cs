#nullable enable
using System.Diagnostics;
using StarMark.Abstractions;

namespace StarMark.Core.Search;

/// <summary>
/// 统一搜索编排服务。
/// 负责跨源搜索的混排、去重、相关性归并。
/// 对应技术文档 §2.2 统一搜索数据流：
///   1. SQLite FTS5 先缩小文本范围（已持久化的条目）
///   2. Everything 实时查询补充本地文件
///   3. 合并 + 排序 + 去重
/// </summary>
public sealed class SearchService
{
    private readonly IItemRepository _repository;
    private readonly IReadOnlyList<IItemSource> _realTimeSources;

    public SearchService(IItemRepository repository, IEnumerable<IItemSource> realTimeSources)
    {
        _repository = repository;
        _realTimeSources = realTimeSources.ToList();
    }

    /// <summary>
    /// 执行统一搜索。
    /// 空关键词时返回空结果（浏览器扩展的原行为：空查询进入浏览模式，桌面端 MVP 暂不实现浏览）。
    /// </summary>
    public async Task<SearchResult> SearchAsync(string keyword, SearchFilter filter, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            // 无关键词 + 有标签过滤 → 退化为「按标签浏览」，与扩展浏览态的 tagFilters 行为一致。
            if (filter.HasTags)
            {
                var tagPageFrom = Math.Max(0, filter.Offset);
                var take = Math.Max(0, filter.MaxResults);
                if (take == 0)
                    return new SearchResult { Items = Array.Empty<Item>(), Total = 0, ElapsedMs = 0 };
                // 多取 1 行用来精确判 HasMore；浏览侧没有 OFFSET，只能按窗口取回后再在合并侧切片。
                var fetch = (int)Math.Min(int.MaxValue, (long)tagPageFrom + take + 1);
                var browsed = await _repository.GetAllAsync(new BrowseFilter
                {
                    TagFilters = filter.Tags,
                    TypeFilter = filter.Type?.ToString().ToLowerInvariant(),
                    IncludeHidden = filter.IncludeHidden,
                    // 语言是持久化的全局工具栏控件，且在浏览态与关键词态都应收窄；此前只转发了
                    // Tag/Type/Hidden，漏了 Language → 「选了标签 + 选了语言」的空关键词浏览里语言静默失效
                    //（GetAllAsync 本就支持 BrowseFilter.Language，这里只是没把值传进去）。
                    Language = filter.Language,
                    // 生命周期同族（片372·P-327 第二刀）：持久化全局工具栏控件，浏览态同样收窄。
                    Lifecycle = filter.Lifecycle,
                    Sort = filter.Sort ?? "recent",
                    Limit = fetch,
                }, ct);
                var tagPage = browsed.Skip(tagPageFrom).Take(take).ToList();
                return new SearchResult
                {
                    Items = tagPage,
                    Total = tagPage.Count,
                    ElapsedMs = 0,
                    HasMore = browsed.Count > tagPageFrom + tagPage.Count,
                };
            }

            // 无关键词但勾了「类型」多选 → 不返回，继续往下查实时源：Everything 收到纯检索式
            // （ext:/size:/dm:）本身就是「浏览这个类型的所有文件」，这正是 B1 要给的能力
            //（FTS 侧空词本就返回 0 条，不会污染结果）。
            // 否则维持原语义：空查询不返回内容（桌面端浏览由文件夹/标签/动态/隐藏四个页面承担）。
            if (filter.FileQueryFragments is not { Count: > 0 })
                return new SearchResult { Items = Array.Empty<Item>(), Total = 0, ElapsedMs = 0 };
        }

        var sw = Stopwatch.StartNew();

        // 分页（P-42 路线 D）第一步：把两条腿的取数窗口加宽到"本页末"（offset+size），
        // 偏移不在腿内施加。反面做法（每腿各 OFFSET + 合并侧仍 Take(size)）会永久跳过条目：
        // 第 1 页里被 DB 行占掉的名额，Everything 那几十条从未展示过，第 2 页两腿各前进 size
        // 条就把它们整批跨过去了。
        var pageFrom = Math.Max(0, filter.Offset);
        var legFilter = pageFrom > 0 ? filter.WithFetchWindow(filter.MaxResults + pageFrom) : filter;

        // 并行：SQLite FTS5 查询 + 所有实时源（Everything 等）查询。
        // 两条腿都必须离开调用线程：调用方是搜索框（UI 线程），而 ItemRepository 在首个 await 之前
        // 就同步 Open 数据库并逐行 hydrate、Ditto/书签源同理是同步文件 I/O——留在 UI 线程上时，
        // 一次键入就是一次"整窗无响应"，与 Everything 的阻塞 IPC 叠加即成用户报的"高频卡死"。
        var ftsTask = Task.Run(() => _repository.SearchAsync(keyword, legFilter, ct), ct);

        // 标签过滤下必须跳过实时源：Everything 返回的本地文件是「虚拟条目」，未入库因而无标签，
        // 参与合并会让「带 ai 标签」的筛选结果里混进一堆无标签文件。
        var candidates = filter.HasTags ? new List<IItemSource>() : _realTimeSources.ToList();
        var usable = candidates.Where(s => s.IsAvailable).ToList();
        // 诊断埋点（V2）：实时源因 IsAvailable=false 被静默剔除是"开了 Everything 仍搜不到本地文件"的
        // 首要嫌疑（如 Everything 1.5 窗口类名变化使 FindWindow 探测失败）。只记日志，不改判定闸门。
        // 节流：这一句按"每次搜索 × 每个被剔源"放大（本机日志实测 ditto/chrome 各 185 行/日），
        // 60 s 窗口内同源自省一条并累计，保留"仍在被跳过"的证据而不刷没别的日志。
        foreach (var skipped in candidates.Except(usable))
            StarLog.WarnThrottled($"search-skip:{skipped.SourceId}",
                $"统一搜索：实时源「{skipped.SourceId}」IsAvailable=false，本次已跳过（未参与查询）");

        var realTimeTasks = usable
            .Select(s => (Source: s, Task: Task.Run(() => s.SearchAsync(keyword, legFilter, ct), ct)))
            .ToList();

        // 等所有源完成（即使部分失败也返回已成功部分）
        var ftsResult = await SafeAwait(ftsTask, ct);
        var realTimeResults = new List<Item>();
        foreach (var (source, task) in realTimeTasks)
        {
            var r = await SafeAwait(source.SourceId, task, ct);
            if (r.Count > 0) realTimeResults.AddRange(r);
        }

        // 合并 + 去重（按归一后的 URI 或 source+source_id）。
        // file:// 必须先归一到本地路径：DB 侧存 file:///D:/x、Everything 侧给 file://D:/x，
        // 二者作为原始串不等，会让同一文件在合并结果里出现两遍。
        // 键的比较器按分支定（P-22 (B)）：file 键是本地路径，Windows 不区分大小写，忽略大小写去重是对的；
        // http(s)/starmark 等其余 URI 与 source|source_id 回退键与存储层 UNIQUE(source,source_id) 的
        // BINARY 不变式对齐（Ordinal）——库里存两条仅路径大小写不同的行时，搜索吞掉一条
        // 就是「列表里有、搜不到」的自相矛盾。
        var seenFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenRest = new HashSet<string>(StringComparer.Ordinal);
        var merged = new List<Item>();
        foreach (var item in ftsResult.Items.Concat(realTimeResults))
        {
            bool added;
            if (string.IsNullOrEmpty(item.Uri))
            {
                added = seenRest.Add($"{item.Source}|{item.SourceId}");
            }
            else if (item.Uri.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            {
                added = seenFile.Add(CanonicalizeUri(item.Uri));
            }
            else
            {
                added = seenRest.Add(item.Uri);
            }
            if (added)
            {
                merged.Add(item);
            }
        }

        // 类型兜底：SQL 侧已按 filter.Type 过滤「已入库」条目（ItemRepository.SearchAsync 的 @type_filter），
        // 但实时源（Everything 文件 / Ditto 剪贴板）不经该 SQL，返回的是异构虚拟条目。缺这一步时，
        // 「来源=Star」标签页下 Ditto 的 Clipboard 行会混进本应只显示 star 的列表——与下方语言同类，
        // 合并后必须重新核对来自实时源、SQL 闸门管不到的那部分 filter 标量谓词。
        if (filter.Type.HasValue)
        {
            merged = merged.Where(i => i.Type == filter.Type.Value).ToList();
        }

        // 语言筛选（SQL 侧已过滤已入库条目；此处兜底过滤实时源返回的条目）。
        // 语言是 GitHubStar 的属性：本地文件没有语言概念，若一并套用会把 Everything 命中的
        // 文件行全部抹掉（GetLanguage 对非 star 恒 null），故 File 类型豁免。
        if (!string.IsNullOrEmpty(filter.Language))
        {
            merged = merged.Where(i => i.Type == ItemType.File
                                       || string.Equals(GetLanguage(i), filter.Language, StringComparison.OrdinalIgnoreCase))
                           .ToList();
        }

        // 生命周期筛选（片372·P-327 第二刀）：SQL 侧已过滤已入库条目；此处兜底核对实时源
        // （Everything/Ditto）返回的虚拟行——它们不在库、无 lifecycle。与语言不同（⛔ File 豁免）：
        // lifecycle 面向所有真入库条目，虚拟行一律不该进——四值臂它们恒不匹配（自动排除）；
        // Unlabeled 臂按「未标注」语义本会误放虚拟行（它们确实没标过），故 Id > 0 再钉一道：
        // 虚拟行 Id=0，永远进不来。
        if (!string.IsNullOrEmpty(filter.Lifecycle))
        {
            merged = merged.Where(i => filter.Lifecycle == LifecycleState.Unlabeled
                                       ? i.Id > 0 && i.Lifecycle is null
                                       : i.Lifecycle == filter.Lifecycle)
                           .ToList();
        }

        // 结果分段（对应扩展 selectors.ts:56-107 的 isStrong 规则）：
        //   精确匹配 = title 以关键词开头（不分大小写）或 URI 包含关键词。
        //   精确段在前、相关段在后，段内保持原排序（FTS 相关度 / 用户所选排序）。
        var keywordTrimmed = keyword.Trim();
        var exact = new List<Item>();
        var related = new List<Item>();
        foreach (var item in merged)
        {
            var isStrong = item.Title.StartsWith(keywordTrimmed, StringComparison.OrdinalIgnoreCase)
                           || (!string.IsNullOrEmpty(item.Uri) && item.Uri.Contains(keywordTrimmed, StringComparison.OrdinalIgnoreCase));
            (isStrong ? exact : related).Add(item);
        }
        var ordered = exact.Concat(related).ToList();

        // 分页（P-42 路线 D）第二步：**先合并去重、再分段、最后切片**。第 N 页就是"完整有序
        // 列表的第 N 段"——不重不漏（pageFrom 已在上面随腿侧窗口一起算好）。
        var page = ordered.Skip(pageFrom).Take(filter.MaxResults).ToList();

        sw.Stop();
        return new SearchResult
        {
            Items = page,
            Total = page.Count,
            ElapsedMs = sw.ElapsedMilliseconds,
            // 分段计数按"本页内"给：UI 用 i < ExactCount 把本页拆成精确/相关两段。
            ExactCount = Math.Clamp(exact.Count - pageFrom, 0, page.Count),
            HasMore = ordered.Count > pageFrom + page.Count,
        };
    }

    /// <summary>
    /// 去重用的 URI 归一：把 file:// 折叠到本地路径，使 DB 的 file:///D:/x 与
    /// Everything 的 file://D:/x 落到同一键；非文件 URI（http(s)/starmark）原样返回，
    /// 避免破坏其键。非法 file URI 退回原串（宁可漏合并也不误合并不同文件）。
    /// </summary>
    private static string CanonicalizeUri(string uri)
    {
        if (uri.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            // 用 LocalFileIdentity.TryPathFromUri 而非 new Uri().LocalPath：后者在 '#' 处截断，
            // 会让 C#1.txt 与 C#2.txt 归一到同一路径键而被误合并（不同文件塌成一条）。
            // TryPathFromUri 走纯字符串还原、保留 '#'/%；不识别（如 UNC/缺盘符）时退回原串。
            if (LocalFileIdentity.TryPathFromUri(uri, out var path)) return path;
            return uri;
        }
        return uri;
    }

    /// <summary>取条目主语言（仅 GitHubStar 有值）。供语言筛选兜底使用。</summary>
    private static string? GetLanguage(Item item) => GitHubStarExtra.LanguageOf(item);

    private static async Task<SearchResult> SafeAwait(Task<SearchResult> task, CancellationToken ct)
    {
        try
        {
            return await task.WaitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // 主查询（SQLite FTS）失败此前被空 catch 吞没，用户侧只表现为"搜索无结果"却无任何线索，
            // 与实时源重载（下方带源名日志）不一致。补日志，仍降级返回空以保证调用方不崩。
            StarLog.Error("统一搜索：主查询(FTS/SQLite)异常，本次已降级为空结果", ex);
            return new SearchResult { Items = Array.Empty<Item>(), Total = 0, ElapsedMs = 0 };
        }
    }

    private static async Task<IReadOnlyList<Item>> SafeAwait(string sourceName, Task<IReadOnlyList<Item>> task, CancellationToken ct)
    {
        try
        {
            return await task.WaitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // 诊断埋点（V2）：实时源查询抛异常此前被完全吞没，用户侧只表现为"本地文件一条不剩"却无任何线索。
            // 记源名 + 异常，仍降级返回空以保证其余源结果可用。
            StarLog.Error($"统一搜索：实时源「{sourceName}」查询异常，本次已降级为无该源结果", ex);
            return Array.Empty<Item>();
        }
    }
}
