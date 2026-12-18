#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;
using StarMark.Integrations.GitHub;

namespace StarMark.Tests;

/// <summary>
/// ⑮卫生体检（P-319）契约钉测：fork/parent 两腿的 meta 往返（<see cref="GitHubStarExtra"/>
/// 唯一入口）＋fork 链归并判据（<see cref="StarHygienePolicy.FindForkMerges"/> 纯函数）
/// ＋仓库读面与端到端现算（<see cref="StarHygienePolicy.FindForkMergesFromJson"/>，真库）。
/// </summary>
public sealed class StarHygieneTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public StarHygieneTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_starhygiene_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }
    // ==================== 节 A：fork/parent 两腿过 GitHubStarExtra 唯一入口的往返 ====================

    [Fact]
    public void MetaRoundTrip_ForkAndParentSurvive()
    {
        // 映射层写进 extra_json 的两颗新腿，必须能从唯一读入口原样读回——
        // 读路径（界面刀将来的体检读数）全走 GitHubStarExtra，这里钉的是那条路。
        var item = GitHubSource.MapToItem(new GitHubStarApiModel
        {
            Id = 7,
            FullName = "someone/forked-repo",
            HtmlUrl = "https://github.com/someone/forked-repo",
            Fork = true,
            Parent = new GitHubRepoParentApiModel { FullName = "original/repo" },
        }, Now);
        var meta = GitHubStarExtra.TryRead(item);
        Assert.NotNull(meta);
        Assert.True(meta!.Fork);
        Assert.Equal("original/repo", meta.ParentFullName);
    }

    [Fact]
    public void MetaRoundTrip_ForkWithoutParent_UnknownStaysNull()
    {
        // 数据不足臂的往返：fork=true 而 parent 缺——读回来还是 null，不会变成空串或别的假装值。
        var item = GitHubSource.MapToItem(new GitHubStarApiModel
        {
            Id = 8,
            FullName = "someone/lonely-fork",
            HtmlUrl = "https://github.com/someone/lonely-fork",
            Fork = true,
        }, Now);
        var meta = GitHubStarExtra.TryRead(item);
        Assert.NotNull(meta);
        Assert.True(meta!.Fork);
        Assert.Null(meta.ParentFullName);
    }

    // ==================== 节 B：fork 链归并判据（纯函数） ====================

    private static StarHygieneRow Row(long id, string fullName, bool fork = false, string? parent = null)
        => new(id, fullName, fork, parent);

    private const long Now = 1_700_000_000;

    [Fact]
    public void FindForkMerges_ForkAndUpstreamBothStarred_IsCandidate()
    {
        // ⑮立项句点名的本体：「star 了 fork 又 star 上游」——两颗都在清单里＝一颗归并候选。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "someone/forked", fork: true, parent: "original/upstream"),
            Row(2, "original/upstream"),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(1, finding.ForkItemId);
        Assert.Equal("someone/forked", finding.ForkFullName);
        Assert.Equal(2, finding.UpstreamItemId);
        Assert.Equal("original/upstream", finding.UpstreamFullName);
    }

    [Fact]
    public void FindForkMerges_UpstreamNotStarred_OrphanFork_NoFinding()
    {
        // 上游不在收藏里＝孤 fork：只是收藏了一颗 fork，不是「又 fork 又上游」的卫生问题。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "someone/forked", fork: true, parent: "original/not-starred"),
            Row(2, "other/repo"),
        });
        Assert.Empty(findings);
    }

    [Fact]
    public void FindForkMerges_ForkWithoutParent_UnknownSkipped()
    {
        // 数据不足臂（payload 没给 parent）：按「不知道」跳过——⛔ 假装无上游去报「没问题」，
        // 也不假装有上游去报候选。同清单里一颗真候选照常出（跳过≠吞掉整批）。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "someone/unknown-fork", fork: true, parent: null),
            Row(2, "other/fork", fork: true, parent: "other/origin"),
            Row(3, "other/origin"),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(2, finding.ForkItemId);
        Assert.Equal(3, finding.UpstreamItemId);
    }

    [Fact]
    public void FindForkMerges_NotFork_Ignored()
    {
        // 非 fork 的行（绝大多数）不产生候选，也不吃对照表。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "a/plain"),
            Row(2, "b/plain"),
        });
        Assert.Empty(findings);
    }

    [Fact]
    public void FindForkMerges_MatchIsCaseInsensitive()
    {
        // GitHub 的 owner/repo 名大小写不敏感：parent 引用与清单行大小写不一致也要对上。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "Someone/Forked", fork: true, parent: "ORIGINAL/Upstream"),
            Row(2, "original/upstream"),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(1, finding.ForkItemId);
        Assert.Equal(2, finding.UpstreamItemId);
    }

    [Fact]
    public void FindForkMerges_ThreeLevelChain_TwoFindings()
    {
        // fork 链 A→B→C 三层都在清单：每颗 fork 行独立对照自己的上游，出两颗候选
        // （A 对 B、B 对 C）——链怎么归并（留顶层还是留根）是界面刀与用户的裁决，引擎只报事实。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "a/top", fork: true, parent: "b/middle"),
            Row(2, "b/middle", fork: true, parent: "c/root"),
            Row(3, "c/root"),
        });
        Assert.Equal(2, findings.Count);
        Assert.Contains(findings, f => f.ForkItemId == 1 && f.UpstreamItemId == 2);    // 集合判据——次序不是承诺面
        Assert.Contains(findings, f => f.ForkItemId == 2 && f.UpstreamItemId == 3);
    }

    [Fact]
    public void FindForkMerges_SelfParentGuarded()
    {
        // 坏数据臂：上游全名＝自己的全名（自指）不是候选——「fork 自己」不存在。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "weird/self", fork: true, parent: "weird/self"),
        });
        Assert.Empty(findings);
    }

    [Fact]
    public void FindForkMerges_EmptyRows_NoCrash()
    {
        // 空清单（刚装机/没配 Token）不抛——体检报告不许被「没数据」驱动崩掉。
        Assert.Empty(StarHygienePolicy.FindForkMerges(Enumerable.Empty<StarHygieneRow>()));
    }

    // ==================== 节 C：字符串版入口（TryReadJson）与 FromJson 现算 ====================

    /// <summary>同源口径的 meta 序列化原文（GitHubSource.MapToItem 用默认选项写）——fork/上游两腿直填；第三刀起 topics/language 两腿可选。</summary>
    private static string MetaJson(string fullName, bool fork = false, string? parent = null,
        string? language = null, string[]? topics = null)
        => System.Text.Json.JsonSerializer.Serialize(new GitHubStarMeta
        {
            FullName = fullName,
            Owner = fullName.Contains('/') ? fullName.Split('/', 2)[0] : fullName,
            Repo = fullName.Contains('/') ? fullName.Split('/', 2)[1] : fullName,
            Fork = fork,
            ParentFullName = parent,
            Language = language,
            Topics = topics?.ToList() ?? new List<string>(),
            Url = $"https://github.com/{fullName}",
        });

    [Fact]
    public void TryReadJson_GoodMeta_ParsesAllLegs()
    {
        var meta = GitHubStarExtra.TryReadJson(MetaJson("some/forked", fork: true, parent: "orig/up"));
        Assert.NotNull(meta);
        Assert.Equal("some/forked", meta!.FullName);
        Assert.True(meta.Fork);
        Assert.Equal("orig/up", meta.ParentFullName);
    }

    [Theory]
    [InlineData("{ not json")]   // 坏 JSON：安静回 null，不抛——调用点在统计循环里
    [InlineData("")]             // 空串
    [InlineData(null)]           // 库里 extra_json 为 NULL 的行
    public void TryReadJson_BadOrEmpty_ReturnsNull(string? extraJson)
    {
        Assert.Null(GitHubStarExtra.TryReadJson(extraJson));
    }

    [Fact]
    public void FindForkMergesFromJson_CandidatesComputedFromRawRows()
    {
        // 仓库只交原文（id＋extra_json），解析与判据都在 policy 那一侧——这条链就是设置页读数走的路。
        var findings = StarHygienePolicy.FindForkMergesFromJson(new[]
        {
            new StarHygieneJsonRow(1, MetaJson("some/forked", fork: true, parent: "orig/up")),
            new StarHygieneJsonRow(2, MetaJson("orig/up")),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(1, finding.ForkItemId);
        Assert.Equal(2, finding.UpstreamItemId);
    }

    [Fact]
    public void FindForkMergesFromJson_BadJsonRowSkipped_NotKillingReport()
    {
        // 一条坏行不许带走整份体检（口径同巡检：坏数据不许驱动崩报告）；
        // 同批里真候选照常出（跳过＝跳那一条，不是吞掉整批）。
        var findings = StarHygienePolicy.FindForkMergesFromJson(new[]
        {
            new StarHygieneJsonRow(1, "{ 手改坏的 extra_json"),
            new StarHygieneJsonRow(2, MetaJson("some/forked", fork: true, parent: "orig/up")),
            new StarHygieneJsonRow(3, MetaJson("orig/up")),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(2, finding.ForkItemId);
        Assert.Equal(3, finding.UpstreamItemId);
    }

    [Fact]
    public void FindForkMergesFromJson_EmptyRows_NoCrash()
    {
        Assert.Empty(StarHygienePolicy.FindForkMergesFromJson(Enumerable.Empty<StarHygieneJsonRow>()));
    }

    // ==================== 节 D：仓库读面（真库）——作用域自卫与端到端 ====================

    private static Item StarRow(long repoId, string fullName, bool fork = false, string? parent = null) => new()
    {
        Type = ItemType.GitHubStar,
        Source = ItemSources.GitHub,
        SourceId = $"repo-{repoId}",
        Title = fullName,
        Subtitle = fullName,
        Uri = $"https://github.com/{fullName}",
        ExtraJson = MetaJson(fullName, fork, parent),
        CreatedAt = 100,
        UpdatedAt = 100,
        SyncedAt = 100,
    };

    /// <summary>种子：在册 fork（repo-10）＋在册上游（repo-11）＋失联 fork（repo-12）＋作用域外的书签行。</summary>
    private async Task SeedHygieneFixtureAsync()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(10, "some/forked", fork: true, parent: "orig/up"),
            StarRow(11, "orig/up"),
            StarRow(12, "other/forked", fork: true, parent: "orig/up"),
            new Item
            {
                Type = ItemType.Bookmark, Source = ItemSources.Chrome,
                SourceId = "https://example.com", Title = "书签", Uri = "https://example.com",
                CreatedAt = 100, UpdatedAt = 100, SyncedAt = 100,
            },
        }, CancellationToken.None);
        // repo-10/11 在册留下；repo-12 失联（源清单里没了）——失联行是巡检的事，不进体检清单。
        await _repo.ReconcileStaleAsync(ItemSources.GitHub, ItemType.GitHubStar,
            new[] { "repo-10", "repo-11" }, CancellationToken.None);
    }

    [Fact]
    public async Task Repo_Scope_OnlyRegisteredGitHubStars_NoStaleNoOtherTypes()
    {
        await SeedHygieneFixtureAsync();

        var rows = await _repo.GetStarHygieneRowsAsync(CancellationToken.None);

        // 只回在册的 GitHub Star 行（repo-10/11）；失联 fork（repo-12）与作用域外的书签不进体检清单。
        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, r => r.ExtraJson is { } json && json.Contains("\"Fork\":true"));
        Assert.Contains(rows, r => r.ExtraJson is { } json && json.Contains("\"orig/up\"") && !json.Contains("\"Fork\":true"));
    }

    [Fact]
    public async Task Repo_EndToEnd_FindingThroughRealDb()
    {
        await SeedHygieneFixtureAsync();

        var rows = await _repo.GetStarHygieneRowsAsync(CancellationToken.None);
        var findings = StarHygienePolicy.FindForkMergesFromJson(rows);

        // 端到端＝设置页读数走的整条链：真库原文 → meta 解析 → 归并判据 → 一颗候选（fork 对上游）。
        // 失联 fork（repo-12）不进清单，所以只有 repo-10 → repo-11 这一对。
        var finding = Assert.Single(findings);
        Assert.Contains("\"some/forked\"", rows.Single(r => r.ItemId == finding.ForkItemId).ExtraJson);
        Assert.Contains("\"orig/up\"", rows.Single(r => r.ItemId == finding.UpstreamItemId).ExtraJson);
    }

    // ==================== 节 E：功能重叠聚簇（⑮第三刀·内核）——「已 star 五个终端模拟器」 ====================

    /// <summary>重叠判据输入行助手：id＋topics＋language 直填。</summary>
    private static StarOverlapRow OverlapRow(long itemId, string[]? topics = null, string? language = null)
        => new(itemId, topics, language);

    [Fact]
    public void FindOverlaps_TopicClusterReachingThreshold_Reported()
    {
        // 三颗同挂 "terminal-emulator"（阈值 3）＝一簇——⑮立项句「已 star 五个终端模拟器」的判据核。
        var findings = StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "terminal-emulator" }),
            OverlapRow(2, topics: new[] { "terminal-emulator" }),
            OverlapRow(3, topics: new[] { "terminal-emulator" }),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(StarHygieneOverlapKind.Topic, finding.Kind);
        Assert.Equal("terminal-emulator", finding.Key);
        Assert.Equal(new[] { 1L, 2L, 3L }, finding.ItemIds.Order().ToArray());   // 集合判据：次序不是承诺面
    }

    [Fact]
    public void FindOverlaps_TopicClusterBelowThreshold_Silent()
    {
        // 两颗同 topic（阈值 3）差一颗不算堆积——泛 topic 撞车太常见，提示会变成噪音。
        Assert.Empty(StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "cli" }),
            OverlapRow(2, topics: new[] { "cli" }),
        }));
    }

    [Fact]
    public void FindOverlaps_OneStarTwoTopics_ClustersIndependent()
    {
        // 一颗 star 挂两个 topic，各自独立聚簇——topic 是「功能」信号，互不掺和。
        var findings = StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "cli", "rust" }),
            OverlapRow(2, topics: new[] { "cli", "rust" }),
            OverlapRow(3, topics: new[] { "cli", "rust" }),
        });
        Assert.Equal(2, findings.Count);
        Assert.Contains(findings, f => f.Kind == StarHygieneOverlapKind.Topic && f.Key == "cli" && f.ItemIds.Count == 3);
        Assert.Contains(findings, f => f.Kind == StarHygieneOverlapKind.Topic && f.Key == "rust" && f.ItemIds.Count == 3);
    }

    [Fact]
    public void FindOverlaps_LanguageCluster_Reported()
    {
        // 语言堆积是辅助信号：三颗同语言（阈值 3）也报——界面刀再裁怎么亮。
        var findings = StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, language: "C#"),
            OverlapRow(2, language: "C#"),
            OverlapRow(3, language: "C#"),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(StarHygieneOverlapKind.Language, finding.Kind);
        Assert.Equal("C#", finding.Key);
    }

    [Fact]
    public void FindOverlaps_MatchingIsCaseInsensitive()
    {
        // GitHub 名大小写不敏感（同 fork 归并先例）：大小写混写同属一簇，不各起炉灶。
        var findings = StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "Terminal" }, language: "c#"),
            OverlapRow(2, topics: new[] { "terminal" }, language: "C#"),
            OverlapRow(3, topics: new[] { "TERMINAL" }, language: "C#"),
        });
        Assert.Equal(2, findings.Count);
        Assert.Contains(findings, f => f.Kind == StarHygieneOverlapKind.Topic && f.ItemIds.Count == 3);
        Assert.Contains(findings, f => f.Kind == StarHygieneOverlapKind.Language && f.ItemIds.Count == 3);
    }

    [Fact]
    public void FindOverlaps_EmptyOrBlankLegs_SkippedNotCrashing()
    {
        // 数据不足不假装：白空 topic、null topics、null 语言全跳过——不崩、不产出空键簇。
        Assert.Empty(StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "  ", "" }, language: null),
            OverlapRow(2, topics: null, language: "  "),
            OverlapRow(3, topics: new[] { "real-thing" }, language: "Rust"),
        }));
    }

    [Fact]
    public void FindOverlaps_DuplicatedTopicOnOneRow_CountedOnce()
    {
        // 坏数据臂：同一行把 "cli" 挂两次（重复 topic）只计一次——簇数不许被脏行虚增。
        var findings = StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "cli", "cli" }),
            OverlapRow(2, topics: new[] { "cli" }),
            OverlapRow(3, topics: new[] { "cli" }),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(3, finding.ItemIds.Count);   // 3 颗行，不是 4 次挂载
    }

    /// <summary>
    /// 坏数据臂（片829）：同一行把 "cli" 写成 "cli" 和 " cli "（只差首尾空白）——旧码 Distinct 在 Trim
    /// 之前按原文比，两枚都过关；Trim 完却撞同一颗键，同一行被塞进簇两回 ⇒ 两颗真的同 topic 的 star
    /// 被数成「3 颗」假报一簇，簇里还挂着同一 id 两遍。口径同重复 topic：一行一颗只算一次。
    /// </summary>
    [Fact]
    public void FindOverlaps_WhitespaceVariantOfSameTopicOnOneRow_StillCountedOnce()
    {
        // 两颗真的同 topic（下面这颗带一枚空白变体）→ 低于阈值 3，不许出簇。
        Assert.Empty(StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "cli", " cli " }),
            OverlapRow(2, topics: new[] { "cli" }),
        }));

        // 三颗真的同 topic、首行带空白变体 → 一簇，id 列表恰三颗行、不重样。
        var finding = Assert.Single(StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "cli", " CLI " }),
            OverlapRow(2, topics: new[] { "Cli" }),
            OverlapRow(3, topics: new[] { "cli" }),
        }));
        Assert.Equal(new[] { 1L, 2L, 3L }, finding.ItemIds.Order().ToArray());
    }

    [Fact]
    public void FindOverlaps_DefaultThresholdIsThree()
    {
        // 不传阈值＝DefaultOverlapThreshold（3）：三颗成簇、两颗沉默。
        var three = StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "t" }),
            OverlapRow(2, topics: new[] { "t" }),
            OverlapRow(3, topics: new[] { "t" }),
        });
        Assert.Single(three);
        var two = StarHygienePolicy.FindOverlaps(new[]
        {
            OverlapRow(1, topics: new[] { "t" }),
            OverlapRow(2, topics: new[] { "t" }),
        });
        Assert.Empty(two);
    }

    [Fact]
    public void FindOverlaps_EmptyRows_NoCrash()
    {
        // 空清单（刚装机/没配 Token）不抛——口径同 fork 归并。
        Assert.Empty(StarHygienePolicy.FindOverlaps(Enumerable.Empty<StarOverlapRow>()));
    }

    // ==================== 节 F：重叠聚簇的 FromJson 现算（⑮第三刀·读出面复用第二刀那条） ====================

    [Fact]
    public void FindOverlapsFromJson_ClustersComputedFromRawRows()
    {
        // 仓库只交原文（id＋extra_json），topics/language 两腿随 meta 落库——解析与聚簇都在 policy 那一侧。
        var findings = StarHygienePolicy.FindOverlapsFromJson(new[]
        {
            new StarHygieneJsonRow(1, MetaJson("a/one", language: "Rust", topics: new[] { "terminal" })),
            new StarHygieneJsonRow(2, MetaJson("b/two", language: "Rust", topics: new[] { "terminal" })),
            new StarHygieneJsonRow(3, MetaJson("c/three", language: "Rust", topics: new[] { "terminal" })),
        });
        Assert.Equal(2, findings.Count);
        Assert.Contains(findings, f => f.Kind == StarHygieneOverlapKind.Topic && f.Key == "terminal" && f.ItemIds.Count == 3);
        Assert.Contains(findings, f => f.Kind == StarHygieneOverlapKind.Language && f.Key == "Rust" && f.ItemIds.Count == 3);
    }

    [Fact]
    public void FindOverlapsFromJson_BadJsonRowSkipped_NotKillingReport()
    {
        // 一条坏行不许带走整份体检（口径同 fork 归并的 FromJson）。
        var findings = StarHygienePolicy.FindOverlapsFromJson(new[]
        {
            new StarHygieneJsonRow(1, "{ 手改坏的 extra_json"),
            new StarHygieneJsonRow(2, MetaJson("a/one", topics: new[] { "terminal" })),
            new StarHygieneJsonRow(3, MetaJson("b/two", topics: new[] { "terminal" })),
            new StarHygieneJsonRow(4, MetaJson("c/three", topics: new[] { "terminal" })),
        });
        var finding = Assert.Single(findings);
        Assert.Equal("terminal", finding.Key);
        Assert.Equal(new[] { 2L, 3L, 4L }, finding.ItemIds.Order().ToArray());
    }

    [Fact]
    public void FindOverlapsFromJson_EmptyRows_NoCrash()
    {
        Assert.Empty(StarHygienePolicy.FindOverlapsFromJson(Enumerable.Empty<StarHygieneJsonRow>()));
    }
}
