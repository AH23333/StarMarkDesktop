#nullable enable
using System.Collections.Generic;

namespace StarMark.Abstractions.Insights;

/// <summary>
/// 习惯统计月度曲线的一格（⑯·P-315 第一刀・片315）：哪年哪月 star 了几颗。
/// 月份按<b>本机时区</b>的年月分桶（口径同健康报告趋势的本地日），零值月份照样在场——
/// 「哪几个月没 star」本身就是习惯读数，缺了零格曲线会谎报密度。
/// </summary>
public sealed class MonthCount
{
    public int Year { get; init; }
    public int Month { get; init; }
    public int Count { get; init; }
}

/// <summary>topic 频次表的一行（⑯·P-315 第一刀・片315）：词云的数据源。</summary>
public sealed class TopicStat
{
    public string Topic { get; init; } = string.Empty;
    public int Count { get; init; }
}

/// <summary>
/// star 习惯统计报告（⑯·P-315）。由 <see cref="StarMark.Core.Insights.HabitService"/> 纯函数产出，
/// 输入 <see cref="Item"/> 列表，零外部依赖、零网络。
/// <para>语言分布 ⛔ 在这里：<see cref="HealthReport.LanguageTop"/>（InsightsService 同一份解析
/// 同一份口径）已是唯一出处，⑯ 的界面将来直接读那份——在这里长第二份口径＝两处各改各的，
/// 正是这门要防的事。</para>
/// </summary>
public sealed class HabitReport
{
    /// <summary>参与统计的 GitHubStar 行数（stale/hidden 行进不进来由调用方定，引擎零政策——
    /// 与健康报告同一输入同一口径；书签/文件/待办那一族不进，习惯读数只答 star 的问题）。</summary>
    public int TotalStars { get; init; }

    /// <summary>没进曲线的 star 行数：starred_at 缺／坏（早于 GitHub 上线、毫秒错位、越界 long、
    /// 荒谬的未来）。界面将来拿它说真话「X 颗没有 star 时间，未计入曲线」——
    /// 缺口可见比曲线看起来完整更诚实（口径同画像「不知道 ≠ 发生过」）。</summary>
    public int StarsWithoutTime { get; init; }

    /// <summary>月度 star 曲线：从首颗有效 star 的月份起零值补齐到今月（或最晚数据月，取更晚者），
    /// 时间升序。空曲线＝没有任何一行有可用的 starred_at（本就没 star 过 ≠ 坏数据，
    /// 两种空由 <see cref="TotalStars"/> 区分）。</summary>
    public List<MonthCount> MonthlyStars { get; init; } = new();

    /// <summary>topic 频次表：频次降序、同频按 topic 字典序（排布确定性交报告——同一份输入两次
    /// 算出两种序＝「它在动」的假象，口径同活跃度清单）；<b>不截断</b>——Top N 是界面念的时候切，
    /// 引擎交全量（词云要多少颗词是下一刀的布局问题，⛔ 在这一层替它做主）。</summary>
    public List<TopicStat> TopicCounts { get; init; } = new();
}
