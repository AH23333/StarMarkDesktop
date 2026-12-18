#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using StarMark.Abstractions;
using StarMark.Abstractions.Insights;

namespace StarMark.Core.Insights;

/// <summary>
/// star 习惯统计引擎（⑯·P-315 第一刀・片315 立项）。纯函数：输入 <see cref="Item"/> 列表，
/// 输出 <see cref="HabitReport"/>，零外部依赖、零网络。<b>本刀不出界面</b>（P-309/P-313 第一刀
/// 先例）——语言分布/topic 词云/月度曲线的面板是下一刀，这一刀先把「算得出・坏数据不崩」钉死。
/// <para>月度曲线按 GitHub 的 <c>starred_at</c>（<b>真 star 时刻</b>）分桶——与健康报告
/// <c>NewTrend</c> 的入库锚（synced_at/created_at，P-34B 拍板）是两回事：那颗答「什么时候进的
/// 本工具的库」，这颗答「什么时候在 GitHub 上 star 的」。月轴本机时区年月、零值补齐到今月
/// （若容许的未来钟差落到下月，则补到 max(今月, 最晚数据月)）。</para>
/// <para>topic 频次表按 <see cref="GitHubStarMeta.Topics"/> 现算（Ordinal・不截断）；
/// 语言分布 ⛔ 在这里——<c>InsightsService.BuildHealthReport</c> 的 LanguageTop 已是唯一出处。</para>
/// </summary>
public static class HabitService
{
    /// <summary>GitHub 上线时刻（2008-01-01T00:00:00Z）。世上没有比这更早的 star——
    /// 更早的 starred_at＝毫秒错位/手改脏数据，按数据不足计缺口，⛔ 让它把月轴拉出两千年的垃圾格。</summary>
    private const long EarliestStarredAtSec = 1_199_145_600L;

    /// <summary>starred_at 容许的钟差上限（48 小时）：GitHub 服务器时刻比本机钟略超前不奇怪；
    /// 超过这个量的「未来 star」是坏数据（毫秒错位/手改），按没有处理——star 是已发生的事件，
    /// 与分型器里「未来 pushed_at 仍算活着」是两种语义，⛔ 互相照抄。</summary>
    private const long FutureGraceSec = 48L * 3600;

    public static HabitReport BuildHabitReport(IReadOnlyList<Item> items, Func<DateTimeOffset>? now = null)
    {
        var clock = now ?? (() => DateTimeOffset.UtcNow);
        // 一次报告只采一次「现在」：时间体检的截点与月轴补齐基准必须来自同一拍，
        // 不能让可注入的钟在一次计算里走两格（跨月时会出现截点与今月基准错位）。
        var nowValue = clock();
        var nowSec = nowValue.ToUnixTimeSeconds();

        var totalStars = 0;
        var starsWithoutTime = 0;
        var monthCounts = new Dictionary<(int Year, int Month), int>();
        var topicCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        // 单遍：一条条目在一次报告里只解析一次 extra_json（GitHubStarExtra.TryRead 是唯一解析入口，
        // 坏 JSON 与没有同义、绝不抛——口径同 InsightsService 的 parsed 收口，⛔ 在这一层再抄一份解析）。
        foreach (var item in items)
        {
            if (item.Type != ItemType.GitHubStar) continue;
            totalStars++;

            var meta = GitHubStarExtra.TryRead(item);

            if (meta?.StarredAt is { } starred && IsValidStarredAt(starred, nowSec))
            {
                // IsValidStarredAt 的界保证 FromUnixTimeSeconds 落在合法区间，这里不会再抛。
                var local = DateTimeOffset.FromUnixTimeSeconds(starred).LocalDateTime;
                var key = (local.Year, local.Month);
                monthCounts[key] = monthCounts.TryGetValue(key, out var c) ? c + 1 : 1;
            }
            else
            {
                starsWithoutTime++;
            }

            // topic 表与时间体检互相独立：没有 star 时间的行 topic 照数（两颗读数各答各的问题，
            // 一颗缺料⛔ 连带另一颗闭嘴）。
            if (meta?.Topics is { } topics)
                foreach (var raw in topics)
                {
                    var topic = raw?.Trim();
                    if (string.IsNullOrEmpty(topic)) continue;
                    topicCounts[topic] = topicCounts.TryGetValue(topic, out var tc) ? tc + 1 : 1;
                }
        }

        // 零值补齐：首颗有效 star 的月份 → max(今月, 最晚数据月)。补到今月让「最近几个月没 star」
        // 照样看得见；没有可用数据时整条曲线为空（本就没 star 过，⛔ 平白画一条全零轴充场面）。
        var monthlyStars = new List<MonthCount>();
        if (monthCounts.Count > 0)
        {
            var first = monthCounts.Keys.Min();
            var last = monthCounts.Keys.Max();
            var nowLocal = nowValue.LocalDateTime;
            var nowKey = (nowLocal.Year, nowLocal.Month);
            if (nowKey.CompareTo(last) > 0) last = nowKey;
            var (year, month) = first;
            while (true)
            {
                var key = (year, month);
                monthlyStars.Add(new MonthCount
                {
                    Year = year,
                    Month = month,
                    Count = monthCounts.TryGetValue(key, out var c) ? c : 0,
                });
                if (key == last) break;
                month++;
                if (month > 12)
                {
                    month = 1;
                    year++;
                }
            }
        }

        return new HabitReport
        {
            TotalStars = totalStars,
            StarsWithoutTime = starsWithoutTime,
            MonthlyStars = monthlyStars,
            TopicCounts = topicCounts
                .OrderByDescending(kv => kv.Value)
                .ThenBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => new TopicStat { Topic = kv.Key, Count = kv.Value })
                .ToList(),
        };
    }

    /// <summary>
    /// starred_at 三道体检：①早于 GitHub 上线＝不可能的过去（毫秒错位/脏数据）；
    /// ②晚于 <see cref="DateTimeOffset"/> 可表示上限＝越界 long；③「未来」只容
    /// <see cref="FutureGraceSec"/> 的钟差。三道都过才进曲线，否则计进缺口
    /// （<see cref="HabitReport.StarsWithoutTime"/>）——按数据不足处理，⛔ 借别的时刻填充
    /// （「不知道」与「那个月 star 过」是两回事，口径同画像）。
    /// </summary>
    private static bool IsValidStarredAt(long sec, long nowSec) =>
        sec >= EarliestStarredAtSec
        && sec <= DateTimeOffset.MaxValue.ToUnixTimeSeconds()
        && sec <= nowSec + FutureGraceSec;
}
