#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Core.Search;
using StarMark.Data;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// SearchService 跨源合并后的兜底过滤：SQL 闸门只覆盖「已入库」条目，实时源
/// （Everything 文件 / Ditto 剪贴板）返回的异构虚拟条目必须按 filter 标量谓词重新核对。
/// </summary>
public sealed class SearchServiceTests : IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;

    public SearchServiceTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"starmark_search_{Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
    }

    public void Dispose() { try { File.Delete(_dbPath); } catch { } }

    // 实时源桩：始终可用，SearchAsync 原样返回给定条目——模拟 Ditto/Everything 这类只认
    // MaxResults、返回异构 Type、不经 SQLite SQL 类型闸门的源。
    private sealed class StubSource : IItemSource
    {
        private readonly IReadOnlyList<Item> _items;
        public StubSource(IReadOnlyList<Item> items) => _items = items;
        public string SourceId => "stub";
        public string DisplayName => "stub";
        public bool IsAvailable => true;
        public Task<FetchResult> FetchAsync(SyncContext ctx, CancellationToken ct) => Task.FromResult(new FetchResult(_items, false));
        public Task<IReadOnlyList<Item>> SearchAsync(string query, SearchFilter filter, CancellationToken ct) => Task.FromResult(_items);
    }

    [Fact]
    public async Task KeywordSearch_RealTimeSourceItems_RespectTypeFilter()
    {
        // 回归 R-AS-1：来源=Star(Type=GitHubStar) 时，实时源返回的 Clipboard 行必须被剔除。
        // 旧实现合并后只兜底过滤了 Language，漏了 Type → stars-only 列表被剪贴板行污染。
        var repo = new ItemRepository(_factory);
        await repo.UpsertAsync(new[]
        {
            new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "a/b",
                       Title = "widget", Uri = "https://github.com/a/b" },
        }, CancellationToken.None);

        var clipboard = new Item
        {
            Type = ItemType.Clipboard, Source = ItemSources.Ditto, SourceId = "ditto:9",
            Title = "widget clipboard note", Uri = string.Empty,
        };
        var svc = new SearchService(repo, new IItemSource[] { new StubSource(new[] { clipboard }) });

        var onlyStar = await svc.SearchAsync("widget",
            new SearchFilter { Type = ItemType.GitHubStar, MaxResults = 10 }, CancellationToken.None);
        Assert.DoesNotContain(onlyStar.Items, i => i.Type == ItemType.Clipboard);
        Assert.Contains(onlyStar.Items, i => i.Type == ItemType.GitHubStar);

        // 护栏：无类型过滤时实时源条目仍应出现（修复不得误伤普通搜索）。
        var all = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Contains(all.Items, i => i.Type == ItemType.Clipboard);
    }

    [Fact]
    public async Task TagBrowse_AppliesLanguageFilter()
    {
        // 回归 R-AS-2：空关键词 + 标签浏览此前只转发 Tag/Type/Hidden，漏了 Language →
        // 「选了标签 + 选了语言」的浏览态里语言静默失效（语言是持久化的全局工具栏控件）。
        var repo = new ItemRepository(_factory);
        await repo.UpsertAsync(new[]
        {
            new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "x/cs",
                       Title = "csharp repo", ExtraJson = """{"Language":"C#"}""" },
            new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "x/rust",
                       Title = "rust repo", ExtraJson = """{"Language":"Rust"}""" },
        }, CancellationToken.None);

        var stored = await repo.GetAllAsync(new BrowseFilter { Limit = 100 }, CancellationToken.None);
        foreach (var it in stored)
            await repo.AddTagAsync(it.Id, "shared", CancellationToken.None);   // 两条同挂一标签

        var svc = new SearchService(repo, Array.Empty<IItemSource>());

        // 语言="C#" 应把共同标签下的两条收窄到一条。
        var filtered = await svc.SearchAsync("",
            new SearchFilter { Tags = new[] { "shared" }, Language = "C#", MaxResults = 10 }, CancellationToken.None);
        Assert.Single(filtered.Items);
        Assert.Equal("x/cs", filtered.Items[0].SourceId);

        // 护栏：不设语言时两条都在（修复不得误伤无语言浏览）。
        var both = await svc.SearchAsync("",
            new SearchFilter { Tags = new[] { "shared" }, MaxResults = 10 }, CancellationToken.None);
        Assert.Equal(2, both.Items.Count);
    }

    [Fact]
    public async Task TagBrowse_HonoursOffsetAndReportsHasMore()
    {
        // 空关键词 + 标签浏览此前只把 MaxResults 转成 BrowseFilter.Limit；Offset 被丢掉、
        // HasMore 恒 false。带标签的列表第一页之后永远翻不动（UI 的加载更多按钮也永远不出现）。
        var repo = new ItemRepository(_factory);
        await repo.UpsertAsync(Enumerable.Range(1, 5).Select(i => new Item
        {
            Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = $"t/x{i}",
            Title = $"tagged {i:00}",
        }).ToList(), CancellationToken.None);
        var stored = await repo.GetAllAsync(new BrowseFilter { Limit = 100, Sort = "name" }, CancellationToken.None);
        foreach (var it in stored)
            await repo.AddTagAsync(it.Id, "shared", CancellationToken.None);

        var svc = new SearchService(repo, Array.Empty<IItemSource>());
        var first = await svc.SearchAsync("",
            new SearchFilter { Tags = new[] { "shared" }, Sort = "name", MaxResults = 2 }, CancellationToken.None);
        Assert.Equal(new[] { "tagged 01", "tagged 02" }, first.Items.Select(i => i.Title));
        Assert.True(first.HasMore);

        var second = await svc.SearchAsync("",
            new SearchFilter { Tags = new[] { "shared" }, Sort = "name", MaxResults = 2, Offset = 2 }, CancellationToken.None);
        Assert.Equal(new[] { "tagged 03", "tagged 04" }, second.Items.Select(i => i.Title));
        Assert.True(second.HasMore);

        var third = await svc.SearchAsync("",
            new SearchFilter { Tags = new[] { "shared" }, Sort = "name", MaxResults = 2, Offset = 4 }, CancellationToken.None);
        Assert.Equal(new[] { "tagged 05" }, third.Items.Select(i => i.Title));
        Assert.False(third.HasMore);
    }

    [Fact]
    public async Task KeywordSearch_AppliesLanguageFilterToRealTimeItems()
    {
        // 关键词路径下的「语言兜底过滤」臂（SearchService.cs:105-109）：SQL 只过滤已入库条目，
        // 实时源（Everything/Ditto）返回的异构虚拟条目须在此按 filter.Language 重核。
        // 既有 KeywordSearch_..._RespectTypeFilter 覆盖了 Type 臂、TagBrowse 覆盖了浏览路径语言臂，
        // 此臂此前从未被任一测在「非空关键词」下进入。
        var repo = new ItemRepository(_factory);   // 空库 → FTS 返回 0，全实时源
        var rustStar = new Item
        {
            Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/rust",
            Title = "widget rust repo", Uri = "https://github.com/o/rust",
            ExtraJson = """{"Language":"Rust"}""",
        };
        var clipboard = new Item
        {
            Type = ItemType.Clipboard, Source = ItemSources.Ditto, SourceId = "ditto:9",
            Title = "widget clipboard note", Uri = string.Empty,
        };
        var svc = new SearchService(repo, new IItemSource[] { new StubSource(new[] { rustStar, clipboard }) });

        // 语言=Rust：无语言的实时剪贴板行应被兜底剔除（GetLanguage 对非 star 恒 null）。
        var filtered = await svc.SearchAsync("widget",
            new SearchFilter { Language = "Rust", MaxResults = 10 }, CancellationToken.None);
        Assert.Contains(filtered.Items, i => i.SourceId == "o/rust");
        Assert.DoesNotContain(filtered.Items, i => i.Type == ItemType.Clipboard);

        // 护栏：不设语言时实时剪贴板行仍保留（兜底过滤不得误伤普通关键词搜索）。
        var all = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Contains(all.Items, i => i.Type == ItemType.Clipboard);
    }

    [Fact]
    public async Task KeywordSearch_LanguageFilter_DoesNotAffectLocalFiles()
    {
        // 产品口径：「语言」是 GitHubStar 的属性，对本地文件筛选无效。GetLanguage 对 File 恒 null，
        // 少这一条豁免时，选了语言的「全部 / 本地文件」搜索会把 Everything 命中的文件全抹掉。
        var repo = new ItemRepository(_factory);   // 空库 → 结果全来自实时源
        var rustStar = new Item
        {
            Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/rust",
            Title = "widget rust repo", Uri = "https://github.com/o/rust",
            ExtraJson = """{"Language":"Rust"}""",
        };
        var pythonStar = new Item
        {
            Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/py",
            Title = "widget py repo", Uri = "https://github.com/o/py",
            ExtraJson = """{"Language":"Python"}""",
        };
        var file = new Item
        {
            Type = ItemType.File, Source = ItemSources.FileSystem, SourceId = "deadbeef",
            Title = "widget 报告.docx", Subtitle = @"D:\docs", Uri = "file://D:/docs/widget 报告.docx",
        };
        var svc = new SearchService(repo, new IItemSource[] { new StubSource(new[] { rustStar, pythonStar, file }) });

        var filtered = await svc.SearchAsync("widget",
            new SearchFilter { Language = "Rust", MaxResults = 10 }, CancellationToken.None);

        Assert.Contains(filtered.Items, i => i.Type == ItemType.File);   // 文件不受语言影响
        Assert.Contains(filtered.Items, i => i.SourceId == "o/rust");
        Assert.DoesNotContain(filtered.Items, i => i.SourceId == "o/py"); // 语言仍约束 star
    }

    [Fact]
    public async Task KeywordSearch_LanguageFilter_KeepsIndexedFileRowsFromSql()
    {
        // SQL 侧同一口径（ItemRepository 的 @lang 子句加 i.type='file' 豁免）：
        // 已入库的本地文件行经 LanguageDetector 兜底打过 Language，不豁免时会被别的语言挤掉。
        var repo = new ItemRepository(_factory);
        await repo.UpsertAsync(new[]
        {
            new Item { Type = ItemType.File, Source = ItemSources.FileSystem, SourceId = "cafe0001",
                       Title = "budget 表格.mp3", Subtitle = @"D:\music",
                       Uri = "file://D:/music/budget 表格.mp3" },
            new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/go",
                       Title = "budget repo", Uri = "https://github.com/o/go",
                       ExtraJson = """{"Language":"Go"}""" },
        }, CancellationToken.None);

        var svc = new SearchService(repo, Array.Empty<IItemSource>());
        var filtered = await svc.SearchAsync("budget",
            new SearchFilter { Language = "Go", MaxResults = 10 }, CancellationToken.None);

        Assert.Contains(filtered.Items, i => i.Type == ItemType.File);
        Assert.Contains(filtered.Items, i => i.SourceId == "o/go");

        // 护栏：语言依然筛掉别的语言的 star（豁免只开给 File，不能变成「语言失效」）。
        var rust = await svc.SearchAsync("budget",
            new SearchFilter { Language = "Rust", MaxResults = 10 }, CancellationToken.None);
        Assert.DoesNotContain(rust.Items, i => i.SourceId == "o/go");
        Assert.Contains(rust.Items, i => i.Type == ItemType.File);
    }

    // 记录「源实际看到的查询词」的桩：用来证明「类型」片段真的进了实时源，而不是被空关键词闸门吞掉。
    private sealed class EchoSource : IItemSource
    {
        public string? LastQuery { get; private set; }
        public string SourceId => "echo";
        public string DisplayName => "echo";
        public bool IsAvailable => true;
        public Task<FetchResult> FetchAsync(SyncContext ctx, CancellationToken ct) => Task.FromResult(new FetchResult(Array.Empty<Item>(), false));
        public Task<IReadOnlyList<Item>> SearchAsync(string query, SearchFilter filter, CancellationToken ct)
        {
            LastQuery = StarMark.Abstractions.FileKindQuery.Compose(query, filter.FileQueryFragments);
            IReadOnlyList<Item> hits = new[]
            {
                new Item { Type = ItemType.File, Source = ItemSources.FileSystem, SourceId = "aa11",
                           Title = "photo.png", Subtitle = @"D:\pic", Uri = "file://D:/pic/photo.png" },
            };
            return Task.FromResult(hits);
        }
    }

    [Fact]
    public async Task EmptyKeyword_WithFileQueryFragments_StillQueriesRealTimeSources()
    {
        // 「只勾类型、不打字」＝浏览该类型的文件：空关键词闸门不得把实时源一并关掉，
        // 且片段必须原样抵达源（Everything 收到纯检索式才会返回文件）。
        var repo = new ItemRepository(_factory);
        var echo = new EchoSource();
        var svc = new SearchService(repo, new IItemSource[] { echo });

        var result = await svc.SearchAsync(string.Empty,
            new SearchFilter
            {
                FileQueryFragments = new[] { "ext:png;jpg" },
                MaxResults = 10,
            }, CancellationToken.None);

        Assert.Equal("ext:png;jpg", echo.LastQuery);
        Assert.Contains(result.Items, i => i.Type == ItemType.File);
    }

    [Fact]
    public async Task EmptyKeyword_WithoutFragments_QueriesNoRealTimeSource()
    {
        // 护栏：上述豁免只开给「带类型片段」的空查询；普通空查询仍须静默（浏览由专门页面承担）。
        var repo = new ItemRepository(_factory);
        var echo = new EchoSource();
        var svc = new SearchService(repo, new IItemSource[] { echo });

        var result = await svc.SearchAsync("   ", new SearchFilter { MaxResults = 10 }, CancellationToken.None);

        Assert.Null(echo.LastQuery);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task ExactCount_ClampedToTruncatedItems_WhenMaxResultsSplitsExactSegment()
    {
        // 钉死 SearchService.cs:137 `ExactCount = Math.Min(exact.Count, ordered.Count)` 的取小侧。
        // MaxResults 截断切进「精确匹配」段时，ExactCount 必须跟着降到实际展示条数——否则
        // UI「精确匹配 (N)」表头会比渲染出的列表虚高（SearchPageViewModel 用 i<ExactCount 分段）。
        var repo = new ItemRepository(_factory);   // 空库 → 结果全来自实时源
        var a = new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/aa",
                           Title = "widget one", Uri = "https://github.com/o/aa" };
        var b = new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/bb",
                           Title = "widget two", Uri = "https://github.com/o/bb" };
        var svc = new SearchService(repo, new IItemSource[] { new StubSource(new[] { a, b }) });

        // 两条 title 均以 "widget" 开头 → 全落精确段（exact.Count=2），但 MaxResults=1 只展示 1 条。
        var result = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 1 }, CancellationToken.None);
        Assert.Single(result.Items);
        Assert.Equal(1, result.ExactCount);        // 被 Math.Min 夹到展示数；去掉 Min 会变 2 → 断言失败
    }

    // ===== 分页（P-42 路线 D：合并去重后再切片）=====

    /// <summary>
    /// 实时源桩：按 <see cref="SearchFilter.MaxResults"/> 从 0 起给 N 条稳定的文件行。
    /// 刻意<b>不认识</b> Offset——这正是 Everything 那条腿在路线 D 下的真实形态（腿内不偏移，
    /// 每页都"从 0 取到本页末"，偏移只在合并之后施加）。
    /// </summary>
    private sealed class PagedFileSource : IItemSource
    {
        private readonly int _total;
        public PagedFileSource(int total) => _total = total;
        public string SourceId => "filesystem";
        public string DisplayName => "paged";
        public bool IsAvailable => true;
        public Task<FetchResult> FetchAsync(SyncContext ctx, CancellationToken ct)
            => Task.FromResult(new FetchResult(Array.Empty<Item>(), false));
        public Task<IReadOnlyList<Item>> SearchAsync(string query, SearchFilter filter, CancellationToken ct)
        {
            IReadOnlyList<Item> hits = Enumerable.Range(0, Math.Min(_total, filter.MaxResults))
                .Select(i => new Item
                {
                    Type = ItemType.File, Source = ItemSources.FileSystem, SourceId = $"f{i:D4}",
                    Title = $"doc {i:D4}.txt", Subtitle = @"D:\docs",
                    Uri = $@"file://D:/docs/doc {i:D4}.txt",
                })
                .ToList();
            return Task.FromResult(hits);
        }
    }

    private static Item StarRow(int i) => new()
    {
        Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = $"o/w{i:D4}",
        Title = $"widget {i:D4}", Uri = $"https://github.com/o/w{i:D4}",
    };

    private static string KeyOf(Item i) => $"{i.Source}|{i.SourceId}";

    [Fact]
    public async Task Paging_SecondPageRecoversFilesThatFirstPageTruncated()
    {
        // 这条就是 P-42 里"翻一页少一批文件"的反回归：库里 60 行 + 磁盘 100 行，页宽 50。
        // 第 1 页被 60 条库行占满名额 → 磁盘那 100 条**一条都没展示过**；第 2 页必须把它们
        // 从头接上。若按"每腿各 OFFSET + 合并侧仍 Take"的朴素做法，第 2 页拿的是磁盘第
        // 50..99 条，前 50 条永久不可达。
        var repo = new ItemRepository(_factory);
        await repo.UpsertAsync(Enumerable.Range(0, 60).Select(StarRow).ToList(), CancellationToken.None);
        var svc = new SearchService(repo, new IItemSource[] { new PagedFileSource(100) });

        var page1 = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 50, Offset = 0 }, CancellationToken.None);
        Assert.Equal(50, page1.Items.Count);
        Assert.All(page1.Items, i => Assert.Equal(ItemType.GitHubStar, i.Type));   // 首页全是库行
        Assert.Equal(50, page1.ExactCount);
        Assert.True(page1.HasMore);

        var page2 = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 50, Offset = 50 }, CancellationToken.None);
        Assert.Equal(50, page2.Items.Count);
        Assert.Equal(10, page2.ExactCount);                     // 库行剩 10 条落在本页开头
        Assert.Equal(40, page2.Items.Count(i => i.Type == ItemType.File));
        Assert.Contains(page2.Items, i => i.SourceId == "f0000");   // 朴素翻页会跳掉的第一条
    }

    [Fact]
    public async Task Paging_AllPagesCoverEveryHitExactlyOnce()
    {
        // "不重不漏"的总量口径：4 页 × 50 = 160 条，正好等于合并去重后的命中数（60 库行 + 100 磁盘行）。
        var repo = new ItemRepository(_factory);
        await repo.UpsertAsync(Enumerable.Range(0, 60).Select(StarRow).ToList(), CancellationToken.None);
        var svc = new SearchService(repo, new IItemSource[] { new PagedFileSource(100) });

        var seen = new List<string>();
        var hasMore = true;
        for (var offset = 0; hasMore && offset < 10_000; offset += 50)
        {
            var page = await svc.SearchAsync("widget",
                new SearchFilter { MaxResults = 50, Offset = offset }, CancellationToken.None);
            hasMore = page.HasMore;
            seen.AddRange(page.Items.Select(KeyOf));
        }

        Assert.Equal(160, seen.Count);                          // 不漏：页数取满全部命中
        Assert.Equal(160, seen.Distinct().Count());             // 不重：跨页无重复
    }

    [Fact]
    public async Task Paging_OffsetBeyondLastHit_ReturnsEmptyAndStops()
    {
        var repo = new ItemRepository(_factory);
        await repo.UpsertAsync(Enumerable.Range(0, 3).Select(StarRow).ToList(), CancellationToken.None);
        var svc = new SearchService(repo, Array.Empty<IItemSource>());

        var beyond = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 50, Offset = 500 }, CancellationToken.None);
        Assert.Empty(beyond.Items);
        Assert.False(beyond.HasMore);
        Assert.Equal(0, beyond.ExactCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task Paging_NegativeOffset_BehavesAsFirstPage(int offset)
    {
        // 偏移只夹不抛：非法值退回首屏，而不是把 Skip 的 ArgumentOutOfRangeException 抛给 UI。
        var repo = new ItemRepository(_factory);
        await repo.UpsertAsync(Enumerable.Range(0, 4).Select(StarRow).ToList(), CancellationToken.None);
        var svc = new SearchService(repo, Array.Empty<IItemSource>());

        var page = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 50, Offset = offset }, CancellationToken.None);
        Assert.Equal(4, page.Items.Count);
        Assert.False(page.HasMore);
    }

    // ===== P-22 (B)：搜索去重键对齐存储层 BINARY 不变式 =====

    [Fact]
    public async Task Dedup_HttpUrisDifferingOnlyInPathCase_BothSurvive()
    {
        // 存储层 UNIQUE(source,source_id) 是 BINARY：仅路径大小写不同的两个 http URI 在库里
        // 是两条、浏览可见。旧实现用单一 OrdinalIgnoreCase 去重 ⇒ 搜索里吞掉一条
        // （「列表里有、搜不到」的自相矛盾）。(B) 把 http 分支收到 Ordinal 后两条都必须活着。
        var repo = new ItemRepository(_factory);   // 空库 → 结果全来自实时源
        var upper = new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/Docs",
                               Title = "widget docs repo", Uri = "https://github.com/o/Docs" };
        var lower = new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/docs",
                               Title = "widget docs repo", Uri = "https://github.com/o/docs" };
        var svc = new SearchService(repo, new IItemSource[] { new StubSource(new[] { upper, lower }) });

        var result = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Equal(2, result.Items.Count);       // 两条都在：与存储层 BINARY 不变式一致
        Assert.Contains(result.Items, i => i.Uri == "https://github.com/o/Docs");
        Assert.Contains(result.Items, i => i.Uri == "https://github.com/o/docs");
    }

    [Fact]
    public async Task Dedup_FileUrisDifferingOnlyInCase_CollapseToOne()
    {
        // file 键仍是忽略大小写：DB 的 file:///D:/x 与 Everything 的 file://D:/x（同一文件、
        // 串面不同）必须塌成一条——这是当年用 OrdinalIgnoreCase 唯一正确的分支，
        // 收紧 http 分支不得误伤它。
        var repo = new ItemRepository(_factory);
        var fromDb = new Item { Type = ItemType.File, Source = ItemSources.FileSystem, SourceId = "f1",
                                Title = "widget 报告.docx", Subtitle = @"D:\docs",
                                Uri = "file:///D:/docs/widget 报告.docx" };
        var fromEverything = new Item { Type = ItemType.File, Source = ItemSources.FileSystem, SourceId = "f2",
                                        Title = "widget 报告.docx", Subtitle = @"D:\docs",
                                        Uri = "file://D:/DOCS/widget 报告.docx" };
        var svc = new SearchService(repo, new IItemSource[] { new StubSource(new[] { fromDb, fromEverything }) });

        var result = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Single(result.Items);               // 同一文件只出现一次
    }

    [Fact]
    public async Task Dedup_IdenticalHttpUriStillCollapses()
    {
        // 护栏：(B) 只是把 http 分支的比较器对齐到 BINARY，不是关掉去重——
        // 真同一条 http URI（库行 + 实时源行各回一次）仍须塌成一条。
        var repo = new ItemRepository(_factory);
        var fromDb = new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/x",
                                Title = "widget repo", Uri = "https://github.com/o/x" };
        var fromLive = new Item { Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "o/x",
                                  Title = "widget repo", Uri = "https://github.com/o/x" };
        var svc = new SearchService(repo, new IItemSource[] { new StubSource(new[] { fromDb, fromLive }) });

        var result = await svc.SearchAsync("widget",
            new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Single(result.Items);
    }
}
