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
/// （月度 star 曲线＋高频话题＋缺口诚实句）的读法。数据事实由 <see cref="LoadHealthAsync"/> 那一次
/// 拉取顺带算出（<see cref="HabitService"/> 纯函数，与健康报告同一份 items 同一段聚合——零多付一遍整表读），
/// 这里只做「事实 → 行/线」的念法与换语言那一拍的重贴。
/// <para>按访问面拆出来的 partial（同 Health 那段的口径）：习惯一族的显示属性与事实槽都住这里。</para>
/// </summary>
public partial class SettingsPageViewModel
{
    // 月度曲线：引擎已零值补齐（哪个月没 star 本身就是读数），行全部照录（⛔ 在这里筛掉零格——
    // 筛了曲线就谎报密度）；条宽按最大值归一，进 UI 前定型。行不随语言变，一次成型。
    [ObservableProperty] private List<HabitMonthBar> _habitMonthBars = new();
    [ObservableProperty] private bool _hasHabitMonthBars;
    /// <summary>一颗月格都没有（没有 star 或全员缺时间）＝曲线区只念「（无）」（health.stat.none）；
    /// x:Bind 没有取反算子，与上一颗在 Refresh 同一拍互斥置位（两颗一颗真，⛔ 各自漂）。</summary>
    [ObservableProperty] private bool _hasNoHabitMonthBars = true;

    [ObservableProperty] private string _habitTopicLine = string.Empty;
    [ObservableProperty] private string _habitNoTimeLine = string.Empty;
    /// <summary>缺口句有没有话可说——有缺口才有那句（0 缺口＝没有值得说的事），控制那一行的占位。</summary>
    [ObservableProperty] private bool _hasHabitNoTime;

    // 换语言要重念的事实（键＋实参）：话题整句（含空态那句「（无）」）＋缺口诚实句。
    // ⛔ 存成品字：换语言那一刻没人回来重念，屏幕上就停在上一门的话（P-184 点名的那一族）。
    private LocMessage? _habitTopicFact;
    private LocMessage? _habitNoTimeFact;

    /// <summary>把 LoadHealthAsync 算好的 <paramref name="report"/>（同一份 items 同一次聚合）
    /// 念成曲线行与两条事实：行与条宽不随语言变（一次成型），句子存「键＋实参」，
    /// 取词推迟到 <see cref="PaintHabitReadouts"/> 那一拍。</summary>
    public void RefreshHabitView(HabitReport report)
    {
        // 曲线行：全部月格照录（零格也是读数）；条宽按最大值归一（max=0 时全零宽，行还在、数还是 0）。
        var max = report.MonthlyStars.Count == 0 ? 0 : report.MonthlyStars.Max(m => m.Count);
        HabitMonthBars = report.MonthlyStars
            .Select(m => new HabitMonthBar
            {
                MonthLabel = $"{m.Year:D4}-{m.Month:D2}",
                CountLabel = m.Count.ToString(),
                Width = m.Count == 0 || max == 0 ? 0 : Math.Max(4, m.Count * 180.0 / max),
            })
            .ToList();
        HasHabitMonthBars = HabitMonthBars.Count > 0;
        HasNoHabitMonthBars = !HasHabitMonthBars;

        // 话题整句：全量频次表在引擎（不截断是第一刀的裁决），界面念前 10（词云的「念」，
        // Top N 是这一层切）；「 · 」是语言中性的分隔——同 LanguageTop 那串的口径，
        // ⛔ 为它再立第三颗分隔符键（账本定死的口径）。
        _habitTopicFact = report.TopicCounts.Count == 0
            ? LocMessage.Of("health.stat.none")
            : LocMessage.Of("habit.topics",
                string.Join(" · ", report.TopicCounts.Take(10).Select(t => $"{t.Topic} {t.Count}")));

        // 缺口诚实句：有缺口才念（StarsWithoutTime=0 时那句话本身没有「值得说」的事——
        // 同「Δ≠0 才有话」的口径），让读的人知道曲线少了哪一部分。
        _habitNoTimeFact = report.StarsWithoutTime > 0
            ? LocMessage.Of("habit.noTime", report.StarsWithoutTime)
            : null;

        PaintHabitReadouts();
    }

    /// <summary>
    /// 把存着的事实按<b>此刻</b>的语言念成屏幕上那两条（话题线＋缺口句）。
    /// <para>换语言那一拍由设置页的 <c>Locale.Changed</c> 订阅走到这里（订阅与摘掉成对，
    /// 同 Health 那一段的节拍）。这一拍<b>只重念已有</b>：⛔ 查库／重算报告／重建曲线行
    /// （行不随语言变）；没采过时事实槽是 null，念出来是空串，⛔ 把「还没加载」刷成假读数。</para>
    /// </summary>
    public void PaintHabitReadouts()
    {
        HabitTopicLine = _habitTopicFact?.Render() ?? string.Empty;
        HabitNoTimeLine = _habitNoTimeFact?.Render() ?? string.Empty;
        HasHabitNoTime = _habitNoTimeFact is not null;
    }
}

/// <summary>月度 star 曲线的一行（片316·P-315 第二刀）：月格（yyyy-MM・语言中性格式）＋
/// 计数＋条宽（按最大值归一，进 UI 前定型——零宽也是一行：哪个月没 star 本身就是读数）。
/// 行不随语言变，⛔ 在这里挂 <see cref="LocMessage"/>／成品字。</summary>
public sealed class HabitMonthBar
{
    public string MonthLabel { get; init; } = string.Empty;
    public string CountLabel { get; init; } = string.Empty;
    public double Width { get; init; }
}
