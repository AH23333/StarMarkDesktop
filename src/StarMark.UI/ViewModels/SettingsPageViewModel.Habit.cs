#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using StarMark.Abstractions.Insights;
using StarMark.Abstractions.I18n;
using StarMark.Core.Insights;

namespace StarMark.UI.ViewModels;

/// <summary>
/// SettingsPageViewModel 的这一段——⑯ star 习惯（P-315 第二刀・片316）：健康页「Star 习惯」卡
/// （月度 star 热力墙〔片344·P-321 起为 GitHub 式：行=年・列=12 月・色深=数〕＋话题词云
/// 〔片347·⑯：前 10 颗・字号=频次〕＋缺口诚实句）的读法。数据事实由 <see cref="LoadHealthAsync"/> 那一次
/// 拉取顺带算出（<see cref="HabitService"/> 纯函数，与健康报告同一份 items 同一段聚合——零多付一遍整表读），
/// 这里只做「事实 → 行/线」的念法与换语言那一拍的重贴。
/// <para>按访问面拆出来的 partial（同 Health 那段的口径）：习惯一族的显示属性与事实槽都住这里。</para>
/// </summary>
public partial class SettingsPageViewModel
{
    // 月度热力墙（片344·P-321）：引擎已零值补齐（哪个月没 star 本身就是读数），月格全部照录
    // （⛔ 在这里筛掉零格——筛了墙就谎报密度）；行=年、列=12 月、颜色深浅=数，
    // 色阶按最大值归一在进 UI 前定型。行与格不随语言变，一次成型。
    [ObservableProperty] private List<HabitHeatRow> _habitHeatRows = new();
    [ObservableProperty] private bool _hasHabitMonthBars;
    /// <summary>一颗月格都没有（没有 star 或全员缺时间）＝热力墙只念「（无）」（health.stat.none）；
    /// x:Bind 没有取反算子，与上一颗在 Refresh 同一拍互斥置位（两颗一颗真，⛔ 各自漂）。</summary>
    [ObservableProperty] private bool _hasNoHabitMonthBars = true;

    // 话题词云（片347·⑯）：前 10 颗词条一次成型（topic 名与 tooltip 语言中性——
    // 「topic · n」同热力墙 tooltip 口径），换语言那一拍 ⛔ 重建词云行（同热力墙的节拍）；
    // 字号按最大频次归一分档在进 UI 前定型（字号即权重——词云的「念」）。
    [ObservableProperty] private List<HabitTopicChip> _habitTopicRows = new();
    [ObservableProperty] private bool _hasHabitTopics;
    /// <summary>一颗词条都没有＝词云只念「（无）」（health.stat.none）；
    /// x:Bind 没有取反算子，与上一颗在 Refresh 同一拍互斥置位（两颗一颗真，⛔ 各自漂）。</summary>
    [ObservableProperty] private bool _hasNoHabitTopics = true;

    [ObservableProperty] private string _habitNoTimeLine = string.Empty;
    /// <summary>缺口句有没有话可说——有缺口才有那句（0 缺口＝没有值得说的事），控制那一行的占位。</summary>
    [ObservableProperty] private bool _hasHabitNoTime;

    // 换语言要重念的事实（键＋实参）：缺口诚实句。
    // ⛔ 存成品字：换语言那一刻没人回来重念，屏幕上就停在上一门的话（P-184 点名的那一族）。
    // 词云词条不进这张槽——topic 名不随语言变，行一次成型（同热力墙的口径）。
    private LocMessage? _habitNoTimeFact;

    /// <summary>把 LoadHealthAsync 算好的 <paramref name="report"/>（同一份 items 同一次聚合）
    /// 念成热力墙行与两条事实：行与色阶不随语言变（一次成型），句子存「键＋实参」，
    /// 取词推迟到 <see cref="PaintHabitReadouts"/> 那一拍。</summary>
    public void RefreshHabitView(HabitReport report)
    {
        // 热力墙（片344·P-321·GitHub 式）：行=年（GroupBy 分行是展示形状——月格事实仍全部
        // 来自引擎补齐的那份，这里不长第二份聚合）、列=12 月、色阶按最大值归一
        // （max=0 时全零档，格还在、数还是 0）。
        var max = report.MonthlyStars.Count == 0 ? 0 : report.MonthlyStars.Max(m => m.Count);
        HabitHeatRows = report.MonthlyStars
            .GroupBy(m => m.Year)
            .Select(g => new HabitHeatRow
            {
                YearLabel = g.Key.ToString("D4"),
                Cells = Enumerable.Range(1, 12)
                    .Select(month => g.FirstOrDefault(m => m.Month == month) is { } cell
                        ? BuildHeatCell(g.Key, month, cell.Count, max)
                        : BuildEmptyHeatCell())
                    .ToList(),
            })
            .ToList();
        HasHabitMonthBars = HabitHeatRows.Count > 0;
        HasNoHabitMonthBars = !HasHabitMonthBars;

        // 话题词云（片347·⑯）：全量频次表在引擎（不截断是第一刀的裁决），界面念前 10 颗
        // （Top N 是这一层切的，N=10 是裁决）；词条与 tooltip 一次成型（不随语言变——
        // 换语言那一拍 ⛔ 回来重建，同热力墙的节拍）；字号按最大频次归一分四档。
        var maxTopic = report.TopicCounts.Count == 0 ? 0 : report.TopicCounts.Max(t => t.Count);
        HabitTopicRows = report.TopicCounts
            .Take(10)
            .Select(t => new HabitTopicChip
            {
                Topic = t.Topic,
                ToolTip = $"{t.Topic} · {t.Count}",
                FontSize = TopicFontSize(t.Count, maxTopic),
            })
            .ToList();
        HasHabitTopics = HabitTopicRows.Count > 0;
        HasNoHabitTopics = !HasHabitTopics;

        // 缺口诚实句：有缺口才念（StarsWithoutTime=0 时那句话本身没有「值得说」的事——
        // 同「Δ≠0 才有话」的口径），让读的人知道曲线少了哪一部分。
        _habitNoTimeFact = report.StarsWithoutTime > 0
            ? LocMessage.Of("habit.noTime", report.StarsWithoutTime)
            : null;

        PaintHabitReadouts();
    }

    /// <summary>
    /// 把存着的事实按<b>此刻</b>的语言念成屏幕上那一句（缺口句）。
    /// <para>换语言那一拍由设置页的 <c>Locale.Changed</c> 订阅走到这里（订阅与摘掉成对，
    /// 同 Health 那一段的节拍）。这一拍<b>只重念已有</b>：⛔ 查库／重算报告／重建
    /// （热力墙行与词云词条不随语言变，一次成型）；没采过时事实槽是 null，
    /// 念出来是空串，⛔ 把「还没加载」刷成假读数。</para>
    /// </summary>
    public void PaintHabitReadouts()
    {
        HabitNoTimeLine = _habitNoTimeFact?.Render() ?? string.Empty;
        HasHabitNoTime = _habitNoTimeFact is not null;
    }

    /// <summary>有数据的那一格（片344·P-321）：tooltip「yyyy-MM · n」语言中性；零格（n=0）淡底照在场。</summary>
    private static HabitHeatCell BuildHeatCell(int year, int month, int count, int max) => new()
    {
        ToolTip = $"{year:D4}-{month:D2} · {count}",
        Opacity = count <= 0 ? 0.08 : HeatOpacity(count, max),
        HasData = true,
    };

    /// <summary>数据起点之前的那一格：隐去（还没开始用 ≠ 零 star）。</summary>
    private static HabitHeatCell BuildEmptyHeatCell() => new()
    {
        Opacity = 0,
        HasData = false,
    };

    /// <summary>色阶（片344·P-321）：按最大值归一分四档（0.3/0.5/0.75/1.0）——
    /// GitHub 式「同色不同深浅」，主题切换自动跟随 accent。</summary>
    private static double HeatOpacity(int count, int max)
    {
        if (count <= 0 || max <= 0) return 0;
        var ratio = count * 1.0 / max;
        return ratio > 0.6 ? 1.0 : ratio > 0.3 ? 0.75 : ratio > 0.1 ? 0.5 : 0.3;
    }

    /// <summary>词云字号（片347·⑯）：按最大频次归一分四档（12/14/16/18）——
    /// 字号即权重（词云的「念」），比例尺与热力墙色阶同一条（0.1/0.3/0.6）。</summary>
    private static double TopicFontSize(int count, int max)
    {
        if (count <= 0 || max <= 0) return 12;
        var ratio = count * 1.0 / max;
        return ratio > 0.6 ? 18 : ratio > 0.3 ? 16 : ratio > 0.1 ? 14 : 12;
    }
}

/// <summary>热力墙的一行（片344·P-321·GitHub 式）：一行=一年（年份标签语言中性格式），
/// 格固定 12 颗（1-12 月）。行不随语言变，⛔ 在这里挂 <see cref="LocMessage"/>／成品字。</summary>
public sealed class HabitHeatRow
{
    public string YearLabel { get; init; } = string.Empty;
    public List<HabitHeatCell> Cells { get; init; } = new();
}

/// <summary>热力墙的一格（片344·P-321）：色深按数分档（零格淡底在场＝哪个月没 star 本身是读数）；
/// <see cref="HasData"/>＝false 表示这一月落在数据起点之前（引擎补齐范围外），格隐去——
/// 「还没开始用」⛔ 念成「零 star」（谎报）。tooltip 语言中性（yyyy-MM · n），格一次成型。</summary>
public sealed class HabitHeatCell
{
    public string ToolTip { get; init; } = string.Empty;
    public double Opacity { get; init; }
    public bool HasData { get; init; }
}

/// <summary>词云的一颗词条（片347·⑯）：topic 名与 tooltip「topic · n」语言中性一次成型
/// （同热力墙格的口径——行不随语言变）；<see cref="FontSize"/> 按最大频次归一分四档
/// （12/14/16/18・字号即权重），进 UI 前定型。</summary>
public sealed class HabitTopicChip
{
    public string Topic { get; init; } = string.Empty;
    public string ToolTip { get; init; } = string.Empty;
    public double FontSize { get; init; }
}
