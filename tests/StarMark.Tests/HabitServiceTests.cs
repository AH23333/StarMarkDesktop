#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using StarMark.Abstractions;
using StarMark.Abstractions.Insights;
using StarMark.Core.Insights;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// <see cref="HabitService.BuildHabitReport"/> 深度测试（⑯·P-315 第一刀・片315）：
/// 月度曲线的本机时区分桶/月界逐秒/零值补齐到今月、starred_at 三道体检（早于 GitHub 上线・
/// 毫秒错位・越界 long・荒谬未来）、topic 频次表（同频字典序・空与 null 词条・不截断）、
/// 诚实计数与构造性对账、坏数据不崩报告，加两颗源门（单遍解析・语言分布不重算）。
/// 期望桶一律在测试里用同一换算现算——时区无关（本机在哪个时区跑都是同一套断言）。
/// </summary>
public sealed class HabitServiceTests
{
    private static readonly Func<DateTimeOffset> FixedNow =
        () => new DateTimeOffset(2026, 9, 16, 0, 0, 0, TimeSpan.Zero);

    /// <summary>本机墙上那面钟的年月日时 → Unix 秒（挑正午避开夏令时换挡的深夜窗口）。
    /// 引擎按本机时区把 Unix 秒换算回墙上年月——一来一回同一时区，期望桶恒等于构造参数。</summary>
    private static long LocalSec(int year, int month, int day, int hour = 12) =>
        new DateTimeOffset(new DateTime(year, month, day, hour, 0, 0)).ToUnixTimeSeconds();

    private static long DaysAgo(int days) => FixedNow().AddDays(-days).ToUnixTimeSeconds();

    /// <summary>star 元信息 JSON（GitHubStarMeta 序列化口径，与同步面同款）。</summary>
    private static string StarMeta(long? starredAt = null, List<string>? topics = null)
        => JsonSerializer.Serialize(new GitHubStarMeta
        {
            FullName = "o/r", Owner = "o", Repo = "r", Url = "https://github.com/o/r",
            StarredAt = starredAt, Topics = topics ?? new List<string>(),
        });

    private static Item Star(string title, string extraJson)
        => new()
        {
            Type = ItemType.GitHubStar, Source = "test", SourceId = "id-" + title,
            Title = title, Subtitle = "o/" + title, Uri = "https://github.com/o/" + title,
            CreatedAt = DaysAgo(30), UpdatedAt = DaysAgo(30), ExtraJson = extraJson,
        };

    /// <summary>非 star 行（书签）：哪怕 extra_json 装着 star 形状的货也不许进习惯读数。</summary>
    private static Item NonStar(string title, string extraJson)
        => new()
        {
            Type = ItemType.Bookmark, Source = "test", SourceId = "id-" + title,
            Title = title, Uri = "https://x.com/" + title,
            CreatedAt = DaysAgo(30), UpdatedAt = DaysAgo(30), ExtraJson = extraJson,
        };

    [Fact]
    public void MonthlyCurve_BucketsByLocalMonth_ZeroFillsGaps_ExtendsToNowMonth()
    {
        var items = new List<Item>
        {
            Star("mar-a", StarMeta(starredAt: LocalSec(2026, 3, 10))),
            Star("mar-b", StarMeta(starredAt: LocalSec(2026, 3, 20))),
            Star("jun", StarMeta(starredAt: LocalSec(2026, 6, 1))),
            Star("aug", StarMeta(starredAt: LocalSec(2026, 8, 15))),
        };
        var r = HabitService.BuildHabitReport(items, now: FixedNow);
        Assert.Equal(4, r.TotalStars);
        Assert.Equal(0, r.StarsWithoutTime);
        // 零值补齐：3 月→今月（FixedNow＝2026-09：±14 时区下都还落在九月）升序连排，缺月有零格——
        // 「哪几个月没 star」本身就是习惯读数，缺了零格曲线会谎报密度。
        Assert.Equal(new[]
        {
            (2026, 3, 2), (2026, 4, 0), (2026, 5, 0), (2026, 6, 1),
            (2026, 7, 0), (2026, 8, 1), (2026, 9, 0),
        }, r.MonthlyStars.Select(m => (m.Year, m.Month, m.Count)).ToArray());
    }

    [Fact]
    public void MonthlyCurve_LocalMonthBoundary_OneSecondApart_TwoBuckets()
    {
        // 本机时区的七月一号零点＝本地月界那一秒：前一秒落六月、这一秒落七月——
        // 月界逐秒是「分桶按本地墙钟」这颗口径的最小可分辨证据。
        var boundary = new DateTimeOffset(new DateTime(2026, 7, 1)).ToUnixTimeSeconds();
        var items = new List<Item>
        {
            Star("before", StarMeta(starredAt: boundary - 1)),
            Star("after", StarMeta(starredAt: boundary)),
        };
        var r = HabitService.BuildHabitReport(items, now: FixedNow);
        Assert.Equal(2, r.TotalStars);
        Assert.Equal(0, r.StarsWithoutTime);
        Assert.Equal(4, r.MonthlyStars.Count);   // 六月(1)・七月(1)・八月(0)・九月(0)
        Assert.Equal(6, r.MonthlyStars[0].Month);
        Assert.Equal(1, r.MonthlyStars[0].Count);
        Assert.Equal(7, r.MonthlyStars[1].Month);
        Assert.Equal(1, r.MonthlyStars[1].Count);
    }

    [Fact]
    public void MonthlyCurve_FutureBeyondGraceExcluded_ClockSkewWithinGraceKept()
    {
        var nowSec = FixedNow().ToUnixTimeSeconds();
        var items = new List<Item>
        {
            Star("far-future", StarMeta(starredAt: nowSec + 3 * 86400)),   // 荒谬未来：坏数据出局
            Star("clock-skew", StarMeta(starredAt: nowSec + 24 * 3600)),   // ±48h 钟差：GitHub 服务器时刻略超前不奇怪，照进
            Star("normal", StarMeta(starredAt: DaysAgo(5))),
        };
        var r = HabitService.BuildHabitReport(items, now: FixedNow);
        Assert.Equal(3, r.TotalStars);
        Assert.Equal(1, r.StarsWithoutTime);
        // 构造性对账：曲线计数总和＝总量−缺口（两颗数各记各的，合起来必须咬合）
        Assert.Equal(r.TotalStars - r.StarsWithoutTime, r.MonthlyStars.Sum(m => m.Count));
        // 钟差那颗与 normal 颗任何时区下都同落九月这一桶（相隔 6 天·月中）：桶值＝2，时区无关现算核对
        var skewLocal = DateTimeOffset.FromUnixTimeSeconds(nowSec + 24 * 3600).LocalDateTime;
        Assert.Contains(r.MonthlyStars,
            m => m.Year == skewLocal.Year && m.Month == skewLocal.Month && m.Count == 2);
    }

    [Fact]
    public void MonthlyCurve_ImpossibleAndCorruptTimes_AllCountedAsGap_CurveStaysEmpty()
    {
        var items = new List<Item>
        {
            // 早于 GitHub 上线（2008-01-01Z）：世上没有比这更早的 star＝毫秒错位/脏数据
            Star("pre-github", StarMeta(starredAt: new DateTimeOffset(2007, 12, 30, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds())),
            Star("millis-misplaced", StarMeta(starredAt: 1_800_000_000_000)),   // 毫秒当秒：越 DateTimeOffset 上界
            Star("long-max", StarMeta(starredAt: long.MaxValue)),
            Star("long-min", StarMeta(starredAt: long.MinValue)),
            Star("no-time", StarMeta(starredAt: null)),
        };
        var r = HabitService.BuildHabitReport(items, now: FixedNow);
        Assert.Equal(5, r.TotalStars);
        Assert.Equal(5, r.StarsWithoutTime);
        // 全员缺料：曲线整体为空（⛔ 平白画一条全零轴充场面）；行还是 star、计数还是诚实
        Assert.Empty(r.MonthlyStars);
    }

    [Fact]
    public void EmptyInput_EmptyReport_NoPhantomAxis()
    {
        var r = HabitService.BuildHabitReport(Array.Empty<Item>(), now: FixedNow);
        Assert.Equal(0, r.TotalStars);
        Assert.Equal(0, r.StarsWithoutTime);
        Assert.Empty(r.MonthlyStars);
        Assert.Empty(r.TopicCounts);
    }

    [Fact]
    public void Topics_CountedPerStar_SortedByFrequencyThenOrdinal()
    {
        var items = new List<Item>
        {
            Star("a", StarMeta(starredAt: DaysAgo(10), topics: new() { "rust", "cli" })),
            Star("b", StarMeta(starredAt: DaysAgo(20), topics: new() { "rust" })),
            Star("c", StarMeta(starredAt: DaysAgo(30), topics: new() { "async" })),
            Star("d", StarMeta(starredAt: DaysAgo(40), topics: new() { "rust", "cli" })),
        };
        var r = HabitService.BuildHabitReport(items, now: FixedNow);
        // 频次降序、同频按字典序（async < cli）——排布确定性交报告，同一份输入两次算出两种序＝「它在动」的假象
        Assert.Equal(new[] { ("rust", 3), ("cli", 2), ("async", 1) },
            r.TopicCounts.Select(t => (t.Topic, t.Count)).ToArray());
    }

    [Fact]
    public void Topics_BlankAndNullEntriesSkipped_UncappedFullList()
    {
        var many = Enumerable.Range(0, 25).Select(i => "topic-" + i).ToList();
        var items = new List<Item>
        {
            Star("blanks", StarMeta(starredAt: DaysAgo(10), topics: new() { "", "   ", "machine-learning" })),
            Star("null-entry", StarMeta(starredAt: DaysAgo(15), topics: new List<string> { "a", null! })),
            Star("many", StarMeta(starredAt: DaysAgo(20), topics: many)),
        };
        var r = HabitService.BuildHabitReport(items, now: FixedNow);
        // 空串/纯空白/null 词条不进表；引擎交全量不截断——Top N 是界面念词云的时候切
        Assert.Equal(27, r.TopicCounts.Count);
        Assert.Contains(r.TopicCounts, t => t.Topic == "machine-learning" && t.Count == 1);
        Assert.Contains(r.TopicCounts, t => t.Topic == "a" && t.Count == 1);
    }

    [Fact]
    public void OnlyStarsConsidered_NonStarRowsIgnoredEverywhere()
    {
        var items = new List<Item>
        {
            NonStar("bookmark", StarMeta(starredAt: DaysAgo(10), topics: new() { "rust" })),
            new Item { Type = ItemType.File, Title = "file", CreatedAt = DaysAgo(10), UpdatedAt = DaysAgo(10) },
            new Item { Type = ItemType.Todo, Title = "todo", CreatedAt = DaysAgo(10), UpdatedAt = DaysAgo(10) },
        };
        var r = HabitService.BuildHabitReport(items, now: FixedNow);
        // 书签/文件/待办哪怕带着 star 形状的 extra_json 也不进（GitHubStarExtra.TryRead 自带 Type 门，同款口径）
        Assert.Equal(0, r.TotalStars);
        Assert.Empty(r.MonthlyStars);
        Assert.Empty(r.TopicCounts);
    }

    [Fact]
    public void BadJson_CountedAsStarWithoutTime_TopicsSilent_ReportSurvives()
    {
        var items = new List<Item> { Star("corrupt", "{oops not json") };
        var r = HabitService.BuildHabitReport(items, now: FixedNow);
        // 坏数据不崩报告（AnchorDate 铁律同款）：行还在、计数诚实（没时间没话题），曲线照常为空
        Assert.Equal(1, r.TotalStars);
        Assert.Equal(1, r.StarsWithoutTime);
        Assert.Empty(r.MonthlyStars);
        Assert.Empty(r.TopicCounts);
    }

    [Fact]
    public void TopicsIndependentOfTime_TopicsCountedEvenWhenTimeMissing()
    {
        var items = new List<Item>
        {
            Star("no-time-but-topics", StarMeta(starredAt: null, topics: new() { "rust" })),
            Star("bad-time-but-topics", StarMeta(starredAt: long.MaxValue, topics: new() { "rust", "cli" })),
        };
        var r = HabitService.BuildHabitReport(items, now: FixedNow);
        Assert.Equal(2, r.StarsWithoutTime);
        Assert.Empty(r.MonthlyStars);
        // 两颗读数各答各的问题：时间缺料 ⛔ 连带 topic 表闭嘴
        Assert.Equal(new[] { ("rust", 2), ("cli", 1) },
            r.TopicCounts.Select(t => (t.Topic, t.Count)).ToArray());
    }

    [Fact]
    public void Determinism_SameInputTwice_IdenticalOutput_TiesByOrdinal()
    {
        var items = new List<Item>
        {
            Star("a", StarMeta(starredAt: LocalSec(2026, 1, 5), topics: new() { "b", "a" })),
            Star("b", StarMeta(starredAt: LocalSec(2026, 5, 5), topics: new() { "a", "b" })),
            Star("c", StarMeta(starredAt: DaysAgo(9), topics: new() { "a" })),
        };
        var r1 = HabitService.BuildHabitReport(items, now: FixedNow);
        var r2 = HabitService.BuildHabitReport(items, now: FixedNow);
        Assert.Equal(r1.MonthlyStars.Select(m => (m.Year, m.Month, m.Count)),
            r2.MonthlyStars.Select(m => (m.Year, m.Month, m.Count)));
        Assert.Equal(r1.TopicCounts.Select(t => (t.Topic, t.Count)),
            r2.TopicCounts.Select(t => (t.Topic, t.Count)));
        Assert.Equal(r1.TotalStars, r2.TotalStars);
        Assert.Equal(r1.StarsWithoutTime, r2.StarsWithoutTime);
        // 同频字典序钉死：a(3) → b(2)，两次算同一序
        Assert.Equal(new[] { ("a", 3), ("b", 2) },
            r1.TopicCounts.Select(t => (t.Topic, t.Count)).ToArray());
    }

    [Fact]
    public void NowProvider_IsSampledOncePerReport_ValidityAndAxisShareSameInstant()
    {
        // 注入的钟在一次报告里只能被采一次：截点（48h 钟差体检）与月轴补齐基准必须是同一拍；
        // 若实现调两次，第二次走到 2030 会把 2026-09 的曲线一路零值补到 2030。
        var calls = 0;
        Func<DateTimeOffset> ticking = () =>
        {
            calls++;
            return calls == 1
                ? new DateTimeOffset(2026, 9, 16, 0, 0, 0, TimeSpan.Zero)
                : new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
        };
        var items = new List<Item>
        {
            Star("sep", StarMeta(starredAt: LocalSec(2026, 9, 10))),
        };

        var r = HabitService.BuildHabitReport(items, ticking);

        Assert.Equal(1, calls);
        Assert.Equal(1, r.TotalStars);
        Assert.Equal(0, r.StarsWithoutTime);
        var month = Assert.Single(r.MonthlyStars);
        Assert.Equal((2026, 9, 1), (month.Year, month.Month, month.Count));
    }

    /// <summary>源门①：一条条目在一次报告里只解析一次 extra_json——
    /// <c>GitHubStarExtra.TryRead</c> 在源文里恰出现一次（口径同 InsightsService 的 parsed 收口）。</summary>
    [Fact]
    public void OneParsePerRow_TryReadAppearsOnceInTheSource()
    {
        // 去整行注释再数：注释里提设计、代码里落实现，门只数实现处（/// 与 // 一并剥）
        var code = string.Join("\n", SourceGate.ReadRepoFile("src/StarMark.Core/Insights/HabitService.cs")
            .Split('\n').Where(line => !line.TrimStart().StartsWith("//")));
        Assert.Equal(1, code.Split("GitHubStarExtra.TryRead").Length - 1);
    }

    /// <summary>源门②：语言分布不重算——<c>InsightsService.BuildHealthReport</c> 的 LanguageTop
    /// 已是唯一出处，习惯侧 ⛔ 长第二份口径（两处各改各的正是这门要防的事）。
    /// 代码（去 XML 注释后）里 ⛔ 出现「Language」；注释里说清出处反而该留。</summary>
    [Fact]
    public void LanguageHasItsSingleHome_NoSecondOpinionInHabitCode()
    {
        foreach (var rel in new[]
                 {
                     "src/StarMark.Core/Insights/HabitService.cs",
                     "src/StarMark.Abstractions/Insights/HabitReport.cs",
                 })
        {
            var code = string.Join("\n", SourceGate.ReadRepoFile(rel)
                .Split('\n').Where(line => !line.TrimStart().StartsWith("///")));
            Assert.DoesNotContain("Language", code);
        }
    }
}
