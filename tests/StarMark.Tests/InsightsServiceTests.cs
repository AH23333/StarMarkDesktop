#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using StarMark.Abstractions;
using StarMark.Abstractions.Insights;
using StarMark.Core.Insights;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// InsightsService.BuildHealthReport 的扣分制与聚合输出测试（移植自扩展 insights.test.ts）。
/// 每个用例通过显式控制 tags / updatedAt 来隔离单个因子，避免扣分相互叠加。
/// </summary>
public sealed class InsightsServiceTests
{
    private static readonly Func<DateTimeOffset> FixedNow =
        () => new DateTimeOffset(2026, 9, 16, 0, 0, 0, TimeSpan.Zero);

    private static Item MakeItem(
        string title,
        ItemType type = ItemType.Bookmark,
        long? createdAt = null,
        long? updatedAt = null,
        List<string>? tags = null,
        string? extraJson = null,
        string uri = "")
    {
        var now = FixedNow().ToUnixTimeSeconds();
        return new Item
        {
            Id = 0,
            Type = type,
            Source = "test",
            SourceId = "id-" + Guid.NewGuid(),
            Title = title,
            Uri = uri,
            CreatedAt = createdAt ?? now,
            UpdatedAt = updatedAt ?? now,
            Tags = tags ?? new List<string>(),
            ExtraJson = extraJson,
        };
    }

    private static long DaysAgo(int days) => FixedNow().AddDays(-days).ToUnixTimeSeconds();

    [Fact]
    public void EmptyCollection_Scores100_NoFactors()
    {
        var r = InsightsService.BuildHealthReport(Array.Empty<Item>(), now: FixedNow);
        Assert.Equal(100, r.Score);
        Assert.Empty(r.Factors);
        Assert.Equal(0, r.Total);
    }

    [Fact]
    public void Duplicates_OneGroup_Deducts10()
    {
        var items = new List<Item>
        {
            MakeItem("Hello World", tags: new() { "t" }),
            MakeItem("hello world", tags: new() { "t" }),
            MakeItem("HELLO WORLD", tags: new() { "t" }),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Equal(90, r.Score); // 1 组 → min(40, 10) = 10
        var f = Assert.Single(r.Factors);
        Assert.Equal("duplicates", f.Key);
        Assert.Equal(10, f.Deduction);
        Assert.Single(r.DuplicateTop);
        Assert.Equal(3, r.DuplicateTop[0].Count);
    }

    [Fact]
    public void Duplicates_EmptyOrPunctuationTitles_AreNotGrouped()
    {
        // 多条"无有效标题"（空 / 纯标点）条目归一化后都塌成 ""。旧实现把它们并成一个幽灵重复组误扣分；
        // 归一无意义者不应参与重复判定。
        var items = new List<Item>
        {
            MakeItem("", tags: new() { "t" }),
            MakeItem("!!!", tags: new() { "t" }),
            MakeItem("？？？", tags: new() { "t" }),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.DoesNotContain(r.Factors, f => f.Key == "duplicates");
        Assert.Empty(r.DuplicateTop);
        Assert.Equal(100, r.Score);
    }

    [Fact]
    public void Duplicates_ManyGroups_CappedAt40()
    {
        var items = new List<Item>();
        for (var i = 0; i < 6; i++)
        {
            items.Add(MakeItem($"dup {i}", tags: new() { "t" }));
            items.Add(MakeItem($"dup {i}", tags: new() { "t" })); // 6 组
        }
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Equal(60, r.Score); // min(40, 6*10) = 40
        Assert.Equal(6, r.DuplicateTop.Count);
    }

    [Fact]
    public void Untagged_HighRatio_Deducts()
    {
        var items = new List<Item>();
        for (var i = 0; i < 9; i++) items.Add(MakeItem($"no tag {i}")); // 9 未打标签（updatedAt 默认新鲜）
        items.Add(MakeItem("tagged", tags: new() { "ok" }));            // 1 已打标签
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        // ratio 0.9 → min(25, floor(45)) = 25
        Assert.Equal(75, r.Score);
        Assert.Contains(r.Factors, f => f.Key == "untagged" && f.Deduction == 25);
    }

    [Fact]
    public void Untagged_AtThreshold_NoPenalty()
    {
        // 1/5 = 0.2，未超过阈值 0.2 → 不罚
        var items = new List<Item>
        {
            MakeItem("only untagged"),
            MakeItem("t1", tags: new() { "a" }),
            MakeItem("t2", tags: new() { "b" }),
            MakeItem("t3", tags: new() { "c" }),
            MakeItem("t4", tags: new() { "d" }),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.DoesNotContain(r.Factors, f => f.Key == "untagged");
        Assert.Equal(100, r.Score);
    }

    [Fact]
    public void Stale_HighRatio_Deducts()
    {
        var items = new List<Item>();
        for (var i = 0; i < 5; i++)
            items.Add(MakeItem($"stale {i}", updatedAt: DaysAgo(200), tags: new() { "t" })); // 5 条陈旧、已打标签
        items.Add(MakeItem("fresh", updatedAt: DaysAgo(1), tags: new() { "t" }));            // 1 条新鲜
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        // ratio 5/6=0.83 > 0.4 → min(15, floor(0.83*30)=24) = 15
        Assert.Equal(85, r.Score);
        Assert.Contains(r.Factors, f => f.Key == "stale" && f.Deduction == 15);
    }

    [Fact]
    public void CombinedFactors_StackDeductions()
    {
        // 1 组重复（扣 10）+ 未打标签 9/9（扣 25）+ 陈旧 9/9（扣 15）= 50 → score 50
        var items = new List<Item>
        {
            MakeItem("same title", updatedAt: DaysAgo(200)),
            MakeItem("same title", updatedAt: DaysAgo(200)),
        };
        for (var i = 0; i < 7; i++)
            items.Add(MakeItem($"u {i}", updatedAt: DaysAgo(200)));
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Equal(50, r.Score);
        Assert.Equal(3, r.Factors.Count);
    }

    [Fact]
    public void LanguageTop_AggregatesGitHubLanguages()
    {
        string Meta(string lang) => JsonSerializer.Serialize(new GitHubStarMeta { Language = lang });
        var items = new List<Item>
        {
            MakeItem("r1", ItemType.GitHubStar, extraJson: Meta("C#")),
            MakeItem("r2", ItemType.GitHubStar, extraJson: Meta("C#")),
            MakeItem("r3", ItemType.GitHubStar, extraJson: Meta("Python")),
            MakeItem("b1", ItemType.Bookmark),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Equal(2, r.LanguageTop.Count);
        Assert.Equal("C#", r.LanguageTop[0].Language);
        Assert.Equal(2, r.LanguageTop[0].Count);
    }

    [Fact]
    public void DistinctDomains_CountsHttpHosts()
    {
        var items = new List<Item>
        {
            MakeItem("a", uri: "https://github.com/x"),
            MakeItem("b", uri: "https://github.com/y"),
            MakeItem("c", uri: "https://example.com/z"),
            MakeItem("d", uri: "file:///C:/tmp/a.txt"),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Equal(2, r.DistinctDomains); // github.com + example.com
    }

    [Fact]
    public void NewTrend_BucketsByAnchorDate()
    {
        var items = new List<Item>
        {
            MakeItem("today", createdAt: FixedNow().ToUnixTimeSeconds()),
            MakeItem("yesterday", createdAt: FixedNow().AddDays(-1).ToUnixTimeSeconds()),
            MakeItem("old", createdAt: FixedNow().AddDays(-30).ToUnixTimeSeconds()),
        };
        var r = InsightsService.BuildHealthReport(items, days: 14, now: FixedNow);
        Assert.Equal(14, r.NewTrend.Count);
        Assert.Equal(2, r.NewTrend.Sum(t => t.Count)); // 仅近 14 天内的 2 条
        Assert.Contains(r.NewTrend, t => t.Count == 1);
    }

    [Fact]
    public void NewTrend_StarCollectedToday_CountsToday_EvenForAncientRepo()
    {
        // P-34B（片210 拍板）主诉：今天收藏一个 2011 年建的老仓库，旧锚（StarredAt＝源侧 star 时刻、
        // CreatedAt＝仓库创建）把它落进历史桶、今日柱恒为 0；入库锚（SyncedAt 首见）让它落进今天。
        var ancient = new DateTimeOffset(2011, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        var items = new List<Item>
        {
            MakeItem("ancient repo", ItemType.GitHubStar, createdAt: ancient, updatedAt: ancient,
                extraJson: JsonSerializer.Serialize(new GitHubStarMeta { StarredAt = ancient })),
        };
        items[0].SyncedAt = FixedNow().ToUnixTimeSeconds();

        var r = InsightsService.BuildHealthReport(items, days: 14, now: FixedNow);

        Assert.Equal(1, r.NewTrend.Sum(t => t.Count));   // 旧锚下此值为 0（落 2011 年历史桶）
    }

    [Fact]
    public void Duplicates_CrossOwnerSameTitle_DifferentUri_AreNotGrouped()
    {
        // 两个不同 owner 的仓库，标题同为 "{Repo} · {Language}"（NormalizeTitle 后同为 "tool rust"），Uri 不同。
        // 旧实现仅按归一化标题分组 → 误判为疑似重复（−10）。加入 host+path 维度后各归各的，不再误判。
        var items = new List<Item>
        {
            MakeItem("Tool · Rust", ItemType.GitHubStar, tags: new() { "t" }, uri: "https://github.com/ownerA/tool"),
            MakeItem("Tool · Rust", ItemType.GitHubStar, tags: new() { "t" }, uri: "https://github.com/ownerB/tool"),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.DoesNotContain(r.Factors, f => f.Key == "duplicates");
        Assert.Empty(r.DuplicateTop);
        Assert.Equal(100, r.Score);
    }

    [Fact]
    public void Duplicates_SameTitleSameDestination_StillGrouped()
    {
        // 同一目的地（host+path 相同，仅尾斜杠差异）的两条书签仍应算重复——加 uri 维度不该放松真正的重复。
        var items = new List<Item>
        {
            MakeItem("My Page", tags: new() { "t" }, uri: "https://example.com/page"),
            MakeItem("My Page", tags: new() { "t" }, uri: "https://example.com/page/"),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        var f = Assert.Single(r.Factors, x => x.Key == "duplicates");
        Assert.Equal(10, f.Deduction);
        Assert.Single(r.DuplicateTop);
        Assert.Equal(2, r.DuplicateTop[0].Count);
        Assert.Equal(90, r.Score);
    }

    [Fact]
    public void NewTrend_NegativeDays_DoesNotThrow_ReturnsEmptyTrend()
    {
        // days 为负曾让 new List<>/new Dictionary<> 的负 capacity 抛 ArgumentOutOfRangeException。
        var items = new List<Item> { MakeItem("x", createdAt: FixedNow().ToUnixTimeSeconds()) };
        var r = InsightsService.BuildHealthReport(items, days: -5, now: FixedNow);
        Assert.Empty(r.NewTrend);
    }

    [Fact]
    public void NewTrend_CrossYearSameMonthDay_UsesDistinctBuckets()
    {
        // days>365 时旧的 "MM-dd" 内部键会跨年碰撞：2025-09-16 与 2026-09-16 都渲染 "09-16" → 塌进同一桶（旧计 2、另一桶空）。
        // 内部键改 "yyyy-MM-dd" 后各归各桶，显示标签仍是 "MM-dd"。
        var items = new List<Item>
        {
            MakeItem("this year", createdAt: FixedNow().ToUnixTimeSeconds()),               // 2026-09-16
            MakeItem("last year", createdAt: FixedNow().AddDays(-365).ToUnixTimeSeconds()), // 2025-09-16（同年非闰，恰隔 365 天）
        };
        var r = InsightsService.BuildHealthReport(items, days: 400, now: FixedNow);
        Assert.Equal(400, r.NewTrend.Count);
        Assert.Equal(2, r.NewTrend.Count(t => t.Count == 1)); // 两个不同桶各 1（旧实现此处会是 1 桶计 2）
        Assert.Equal(2, r.NewTrend.Sum(t => t.Count));
    }

    // ── DP：比例扣分公式的「线性区系数」与「刚过阈值边界」从未被断言 ──
    // 两个因子都是 Math.Min(夹顶, floor(ratio × 系数))。既有测试只喂能被夹顶钳住的高比例（untagged 0.9/1.0、
    // stale 0.83/1.0），floor 结果恒等于夹顶值 → 系数标量（×50 / ×30）从未被单独验证：把 50 改成 40、30 改成
    // 28 都能让全套测试继续绿，却会静默改变 20%~50% 区间的收藏扣分。再补 stale 缺失的 `> 0.4` 恰阈值边界
    // （untagged 侧早有对称的 AtThreshold_NoPenalty 钉住 `>`；stale 侧把 `>` 改成 `>=` 无从发现）。

    [Fact]
    public void Untagged_LinearBand_PinsDeductionCoefficient()
    {
        // 4/10 = 0.4 落在 0.2<r<0.5 的线性区（非夹顶）：floor(0.4×50)=20 → min(25,20)=20。
        // 只有 ×50 会让此比例得到 20（×40→16、×60→24），故本用例把系数钉死。
        var items = new List<Item>();
        for (var i = 0; i < 4; i++) items.Add(MakeItem($"u {i}"));                      // 4 未打标签（默认新鲜、标题互异）
        for (var i = 0; i < 6; i++) items.Add(MakeItem($"t {i}", tags: new() { "ok" }));  // 6 已打标签
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Equal(80, r.Score);                                                       // 仅扣 untagged 20
        Assert.DoesNotContain(r.Factors, f => f.Key == "duplicates");                    // 标题互异，无重复
        Assert.DoesNotContain(r.Factors, f => f.Key == "stale");                         // 全部新鲜
        Assert.Contains(r.Factors, f => f.Key == "untagged" && f.Deduction == 20);
    }

    [Fact]
    public void Stale_LinearBand_PinsDeductionCoefficient()
    {
        // 4/9 ≈ 0.444 落在 0.4<r<0.5 的线性区（非夹顶）：floor(0.444×30)=13 → min(15,13)=13。
        // 只有 ×30 得到 13（×28→12、×34 起触顶 15），系数被单独钉住。
        var items = new List<Item>();
        for (var i = 0; i < 4; i++) items.Add(MakeItem($"s {i}", updatedAt: DaysAgo(200), tags: new() { "t" })); // 4 陈旧
        for (var i = 0; i < 5; i++) items.Add(MakeItem($"f {i}", updatedAt: DaysAgo(1), tags: new() { "t" }));   // 5 新鲜
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Equal(87, r.Score);                                                       // 仅扣 stale 13
        Assert.DoesNotContain(r.Factors, f => f.Key == "untagged");                      // 全部已打标签
        Assert.DoesNotContain(r.Factors, f => f.Key == "duplicates");
        Assert.Contains(r.Factors, f => f.Key == "stale" && f.Deduction == 13);
    }

    [Fact]
    public void Stale_AtThreshold_NoPenalty()
    {
        // 2/5 = 0.4 恰在阈值 → `ratio > 0.4` 为假 → 不罚。补上 untagged 侧已有的对称边界：
        // 若把 `>` 误写成 `>=`，恰 40% 陈旧会误扣 floor(0.4×30)=12，本用例即失败。
        var items = new List<Item>
        {
            MakeItem("s1", updatedAt: DaysAgo(200), tags: new() { "t" }),
            MakeItem("s2", updatedAt: DaysAgo(200), tags: new() { "t" }),
            MakeItem("f1", updatedAt: DaysAgo(1), tags: new() { "t" }),
            MakeItem("f2", updatedAt: DaysAgo(1), tags: new() { "t" }),
            MakeItem("f3", updatedAt: DaysAgo(1), tags: new() { "t" }),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.DoesNotContain(r.Factors, f => f.Key == "stale");
        Assert.Equal(100, r.Score);                                                      // 全打标签、标题互异、非超阈
    }

    /// <summary>
    /// 坏备份／手改库可注入荒谬的 <c>updated_at</c>（同文件 AnchorDate 注释明说 long 越界值会来）：
    /// 判「老」不能写 <c>nowSec - UpdatedAt > StaleSeconds</c>——<c>long.MinValue</c> 让减法溢出回绕成负数，
    /// 把最老的条目当成未来新鲜货，整格 stale 因子静默消失。改成与阀值比大小（不减法）后，
    /// 极负值照样算陈旧，极端数据不许把报表的结论算反。
    /// </summary>
    [Fact]
    public void Stale_ExtremeNegativeUpdatedAt_StillCountedAsStale()
    {
        var items = new List<Item>
        {
            MakeItem("ancient a", updatedAt: long.MinValue, tags: new() { "t" }),
            MakeItem("ancient b", updatedAt: long.MinValue, tags: new() { "t" }),
            MakeItem("ancient c", updatedAt: long.MinValue, tags: new() { "t" }),
            MakeItem("ancient d", updatedAt: long.MinValue, tags: new() { "t" }),
            MakeItem("ancient e", updatedAt: long.MinValue, tags: new() { "t" }),
            MakeItem("fresh", updatedAt: DaysAgo(1), tags: new() { "t" }),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Contains(r.Factors, f => f.Key == "stale" && f.Deduction == 15);           // 5/6 > 0.4，顶格 15
        Assert.Equal(85, r.Score);                                                       // 仅扣 stale 15
    }

    // ── 片310·P-314 第三刀：Star 活跃度直方图 ──
    // 分型的身份级断言（哪一档是僵尸/边界逐秒）在 RepoActivityProfileTests；这里钉
    // 直方图这一层：只数 star 行、坏 JSON 归 Unknown、质量序排布、零档不出现。

    /// <summary>star 元信息 JSON（GitHubStarMeta 序列化口径，与同步面同款）。</summary>
    private static string StarMeta(bool archived = false, long? pushedAt = null, long? starredAt = null)
        => JsonSerializer.Serialize(new GitHubStarMeta
        {
            FullName = "o/r", Owner = "o", Repo = "r", Url = "https://github.com/o/r",
            Archived = archived, PushedAt = pushedAt, StarredAt = starredAt,
        });

    private static Item Star(string title, string extraJson)
        => MakeItem(title, type: ItemType.GitHubStar, tags: new() { "t" }, extraJson: extraJson,
            uri: "https://github.com/o/r");

    [Fact]
    public void ActivityHistogram_ClassifiesStars_QualityOrder_NonStarExcluded()
    {
        var items = new List<Item>
        {
            Star("active", StarMeta(pushedAt: DaysAgo(10), starredAt: DaysAgo(100))),
            Star("zombie", StarMeta(pushedAt: DaysAgo(100), starredAt: DaysAgo(100))),
            Star("dormant", StarMeta(pushedAt: DaysAgo(400), starredAt: DaysAgo(500))),
            // 书签不进直方图：书签的「活跃度」不是这颗读数要回答的问题（哪怕 extra_json 里有货）。
            MakeItem("bookmark", tags: new() { "t" }, extraJson: StarMeta(pushedAt: DaysAgo(10))),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        // 质量序：活跃→僵尸→沉寂按从好到坏排（枚举声明序 Unknown 打头，念出来是倒的）
        Assert.Equal(new[] { RepoActivity.Active, RepoActivity.Dormant, RepoActivity.Zombie },
            r.ActivityHistogram.Select(s => s.Activity).ToArray());
        Assert.All(r.ActivityHistogram, s => Assert.Equal(1, s.Count));
        Assert.Equal(3, r.ActivityHistogram.Sum(s => s.Count));   // 书签没数进去
    }

    [Fact]
    public void ActivityHistogram_BadJsonStarIsUnknown_ArchivedBeatsAllWindows()
    {
        var items = new List<Item>
        {
            Star("bad json", "{not json"),
            Star("slowing", StarMeta(pushedAt: DaysAgo(200), starredAt: DaysAgo(300))),
            // 归档盖一切：昨天还 push 也是归档档（分型器第一刀的裁决，直方图这边照单全收）
            Star("archived", StarMeta(archived: true, pushedAt: DaysAgo(1), starredAt: DaysAgo(2))),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Equal(new[] { RepoActivity.Slowing, RepoActivity.Archived, RepoActivity.Unknown },
            r.ActivityHistogram.Select(s => s.Activity).ToArray());
        Assert.All(r.ActivityHistogram, s => Assert.Equal(1, s.Count));
    }

    [Fact]
    public void ActivityHistogram_NoStars_Empty()
    {
        var items = new List<Item> { MakeItem("plain bookmark", tags: new() { "t" }) };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Empty(r.ActivityHistogram);   // 零档不出现——健康那一行由 VM 落「（无）」
    }

    [Fact]
    public void ActivityHistogram_ReleaseSignalRescuesZombie_CardAndHistogramSameInput()
    {
        // 第四刀（片311）：star 后主人回来发过版＝僵尸判据被证伪——直方图把它数进窗格档
        // （沉寂），与卡小签走同一分型器同一输入（Item.LatestReleaseAt），卡与直方图不分家。
        var rescued = Star("rescued", StarMeta(pushedAt: DaysAgo(430), starredAt: DaysAgo(400)));
        rescued.LatestReleaseAt = DaysAgo(30);   // star 后 370 天主人发了 v1.0（代码没动）
        var items = new List<Item>
        {
            rescued,
            // 无信号的同一颗：照判僵尸（没查过/没发过/坏行都归 null＝缺证据不救）
            Star("zombie", StarMeta(pushedAt: DaysAgo(430), starredAt: DaysAgo(400))),
            Star("active", StarMeta(pushedAt: DaysAgo(10), starredAt: DaysAgo(100))),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        Assert.Equal(new[] { RepoActivity.Active, RepoActivity.Dormant, RepoActivity.Zombie },
            r.ActivityHistogram.Select(s => s.Activity).ToArray());
        Assert.All(r.ActivityHistogram, s => Assert.Equal(1, s.Count));
    }

    // ── 片314·P-314 第七刀：活跃度清单（画像过滤入口——签点进那一档的名单） ──
    // 身份级断言的分界同上：这里钉清单这一层——单遍分型（读数与名单构造上相等）、
    // 行带原条目与 push 时间、档内排布确定性、坏数据不驱动崩清单。

    [Fact]
    public void ActivityGroups_SamePassAsHistogram_CountsMatch_RowsCarryItemAndPush()
    {
        var items = new List<Item>
        {
            Star("active", StarMeta(pushedAt: DaysAgo(10), starredAt: DaysAgo(100))),
            Star("zombie", StarMeta(pushedAt: DaysAgo(100), starredAt: DaysAgo(100))),
            Star("dormant", StarMeta(pushedAt: DaysAgo(400), starredAt: DaysAgo(500))),
            // 书签不进清单（同一趟循环的 if 门）：书签的「活跃度」不是这颗读数要回答的问题。
            MakeItem("bookmark", tags: new() { "t" }, extraJson: StarMeta(pushedAt: DaysAgo(10))),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        // 质量序照直方图那张表；清单长度与直方图读数逐档相等——两处各算一遍（或两只钟）
        // 就会出现「签上写 3 颗、点进去 4 颗」的跨秒分家，这里把它钉成构造上的相等。
        Assert.Equal(new[] { RepoActivity.Active, RepoActivity.Dormant, RepoActivity.Zombie },
            r.ActivityGroups.Select(g => g.Activity).ToArray());
        Assert.All(r.ActivityGroups, g =>
            Assert.Equal(r.ActivityHistogram.Single(s => s.Activity == g.Activity).Count, g.Repos.Count));
        // 行带着原条目与 push 时间：清单行那发「最后提交」直接读，⛔ 再解一遍 extra_json。
        var zombieRepo = Assert.Single(r.ActivityGroups.Single(g => g.Activity == RepoActivity.Zombie).Repos);
        Assert.Same(items[1], zombieRepo.Item);
        Assert.Equal(DaysAgo(100), zombieRepo.PushedAt);
    }

    [Fact]
    public void ActivityGroups_SortedByStarsDesc_StarsTieBreaksByTitleOrdinal()
    {
        Item ZombieStar(string title, long? stars)
        {
            var item = Star(title, StarMeta(pushedAt: DaysAgo(100), starredAt: DaysAgo(100)));
            item.StarsCount = stars;
            return item;
        }
        // 夹具刻意让「星多」的那颗标题排最末（zzz）、「星少」那颗排最前（aaa）：
        // 纯按标题序 aaa 会第一——只有「星数降序压过标题、同星才按标题」这一条排序能给出下面的序。
        var items = new List<Item>
        {
            ZombieStar("aaa low", 10),
            ZombieStar("zzz high", 500),
            ZombieStar("mike tie", 10),
            ZombieStar("nina tie", 10),
        };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        // 档内 star 多的排前、同星按标题字典序——排布确定性交给报告
        // （同一份名单两次点开顺序不一样＝「它在动」的假象），界面照单念。
        var repos = Assert.Single(r.ActivityGroups).Repos;
        Assert.Equal(new[] { "zzz high", "aaa low", "mike tie", "nina tie" },
            repos.Select(x => x.Item.Title).ToArray());
    }

    [Fact]
    public void ActivityGroups_CorruptPushedAtSanitizedToNull_BadJsonRowCarriesNullDate()
    {
        // 越界 pushed_at（毫秒错位/手改脏数据——FromUnixTimeSeconds 会抛的那种）在产出侧一次体检当没有；
        // 坏 JSON 的行本来就整条没有 meta。消费侧（清单行那发「最后提交」）从此只判 null，
        // ⛔ 各自再包一层 FromUnixTimeSeconds（AnchorDate 同一条铁律：坏数据不许驱动崩报告）。
        var future = Star("future pushed", JsonSerializer.Serialize(new GitHubStarMeta
        {
            FullName = "o/f", Owner = "o", Repo = "f", Url = "https://github.com/o/f",
            PushedAt = long.MaxValue, StarredAt = DaysAgo(100),
        }));
        var items = new List<Item> { future, Star("bad json", "{not json") };
        var r = InsightsService.BuildHealthReport(items, now: FixedNow);
        // 未来 pushed_at 的窗格判据把 age 算成负数 → Active 档（分型器既有裁决）；坏 JSON → Unknown 档。
        Assert.Equal(new[] { RepoActivity.Active, RepoActivity.Unknown },
            r.ActivityGroups.Select(g => g.Activity).ToArray());
        Assert.Null(r.ActivityGroups[0].Repos.Single().PushedAt);   // 越界已消毒
        Assert.Null(r.ActivityGroups[1].Repos.Single().PushedAt);   // 坏 JSON 整条没有
    }
}
