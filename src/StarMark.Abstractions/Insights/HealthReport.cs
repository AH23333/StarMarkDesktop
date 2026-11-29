#nullable enable
using System.Collections.Generic;
using StarMark.Abstractions.I18n;

namespace StarMark.Abstractions.Insights;

/// <summary>单个扣分因子（P2-6 健康度报告）。起点 100，按因子扣分得到总分。
/// </summary>
public sealed class HealthFactor
{
    public string Key { get; init; } = string.Empty;
    // 措辞交"键＋实参"（批次 WI-33）：Core 不再生产成品句——界面重算那一刻才按当前语言渲染。
    public LocMessage Label { get; init; } = LocMessage.Of("health.factor.duplicates");
    public int Deduction { get; init; }
    public LocMessage Detail { get; init; } = LocMessage.Of("health.detail.duplicates", 0, "");
}

/// <summary>语言分布条目。</summary>
public sealed class LanguageStat
{
    public string Language { get; init; } = string.Empty;
    public int Count { get; init; }
}

/// <summary>标签直方图条目。</summary>
public sealed class TagStat
{
    public string Tag { get; init; } = string.Empty;
    public int Count { get; init; }
}

/// <summary>按日期分桶的计数（趋势图数据点）。</summary>
public sealed class DateCount
{
    public string Date { get; init; } = string.Empty;
    public int Count { get; init; }
}

/// <summary>疑似重复组（按归一化标题分组，size >= 2）。</summary>
public sealed class DuplicateGroup
{
    public string Title { get; init; } = string.Empty;
    public int Count { get; init; }
}

/// <summary>
/// 活跃度直方图的一格（片310·P-314 第三刀）：一档＋这一档的 star 颗数。
/// 分型由 <see cref="RepoActivityProfile"/> 现算（画像不落库），只统计 GitHubStar 行。
/// </summary>
public sealed class ActivityStat
{
    public RepoActivity Activity { get; init; }
    public int Count { get; init; }
}

/// <summary>
/// 活跃度清单的一行（片314·P-314 第七刀：画像过滤入口）：那一档里的一颗 star。
/// <para><see cref="PushedAt"/> 在产出侧就完成「可表示性」体检（<c>FromUnixTimeSeconds</c> 的合法区间），
/// 越界值（毫秒错位/手改脏数据）当没有处理——清单行那发「最后提交」少一截日期 ⛔ 比整份报告抛出去好。
/// null＝没有可念的日期（坏 JSON 或本就没 push 过），行里只念仓库名。</para>
/// </summary>
public sealed class ActivityRepo
{
    public Item Item { get; init; } = new();
    public long? PushedAt { get; init; }
}

/// <summary>
/// 活跃度清单的一档（片314·P-314 第七刀）：直方图那一格点进去看见的那份名单。
/// 与 <see cref="ActivityStat"/> 同一趟分型循环产出（单遍・同一只钟）：清单长度与直方图读数
/// <b>构造上相等</b>——两处各算一遍就会出现「行里写 3 颗、点进去 4 颗」的跨秒分家。
/// </summary>
public sealed class ActivityGroup
{
    public RepoActivity Activity { get; init; }
    public List<ActivityRepo> Repos { get; init; } = new();
}

/// <summary>
/// 收藏健康度报告（P2-6）。由 <see cref="StarMark.Core.Insights.InsightsService.BuildHealthReport"/> 纯函数产出，
/// 输入 <see cref="Item"/> 列表，零外部依赖、零网络。
/// </summary>
public sealed class HealthReport
{
    /// <summary>健康度总分（0–100，扣分制）。</summary>
    public int Score { get; init; }

    /// <summary>参与评估的条目总数。</summary>
    public int Total { get; init; }

    /// <summary>扣分因子明细。</summary>
    public List<HealthFactor> Factors { get; init; } = new();

    /// <summary>语言分布 Top8。</summary>
    public List<LanguageStat> LanguageTop { get; init; } = new();

    /// <summary>近 N 天新增趋势（按 anchor 日期分桶，含 0 值以保持连续）。</summary>
    public List<DateCount> NewTrend { get; init; } = new();

    /// <summary>独立域名数（http/https）。</summary>
    public int DistinctDomains { get; init; }

    /// <summary>标签直方图 Top20。</summary>
    public List<TagStat> TagHistogram { get; init; } = new();

    /// <summary>疑似重复 Top10。</summary>
    public List<DuplicateGroup> DuplicateTop { get; init; } = new();

    /// <summary>
    /// Star 活跃度直方图（片310·P-314 第三刀）：只统计 GitHubStar 行・只含非零档、
    /// 按档的<b>质量序</b>排（活跃→放缓→沉寂→僵尸→归档→未知）——「僵尸几颗」排在「活跃几颗」
    /// 后面读起来才是一句从好到坏的话，枚举声明序（Unknown 打头）念出来是倒的。
    /// </summary>
    public List<ActivityStat> ActivityHistogram { get; init; } = new();

    /// <summary>
    /// Star 活跃度清单（片314·P-314 第七刀：画像过滤入口）：每档一行名单，排布同直方图的质量序、
    /// 只含非零档。与 <see cref="ActivityHistogram"/> 同一趟循环产出——直方图管「几颗」，
    /// 这张管「哪几颗」；档内按 star 数降序（星多的排前），同星按标题字典序钉死排布的确定性。
    /// </summary>
    public List<ActivityGroup> ActivityGroups { get; init; } = new();
}
