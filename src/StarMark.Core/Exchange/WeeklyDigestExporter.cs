#nullable enable
using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.Core.Exchange;

/// <summary>
/// ⑲每周 digest（P-332·片378·谱⑲）——本地生成周报（本周动态＋本周新增＋重温推荐）的 markdown 渲染。
/// <para>
/// 与 <see cref="StarListExporter"/>（⑪清单导出）同族「数据走出去」同目录，但受众分岔：清单是<b>分享物</b>
/// （读者语言不可知 ⇒ 语言中性零 i18n 键——P-324 裁决），周报是<b>私人读物</b>（读者＝作者自己 ⇒
/// 词面跟随 UI 语言）。同一份「拿出去」两个受众，两种语言策略各自成立。
/// </para>
/// <para>
/// <b>窗口＝滚动七天</b>（生成那一刻往回 7×24 小时）：⛔ 日历周——周三生成「本周」只盖住两天，
/// 滚动窗口任何时候生成都恰好盖满七天，「每周」＝每次生成覆盖最近七天。
/// </para>
/// <para>
/// <b>零新读腿</b>：动态与新增同出一次 <see cref="IItemRepository.GetActivityAsync"/>（环形缓冲 500 条
/// 与 LIMIT 同数＝一次取回全量，内存滤窗口）；重温推荐走 <see cref="IItemRepository.GetForgottenStarsAsync"/>
/// （⑱·P-330 现成纯遗忘序）前 5 颗。事件名复用 <see cref="ActivityKindText"/>（唯一主人），
/// 「上次打开」证据行复用 widget.dailystar 两键（同一句话同一语义——每日 star 卡与周报念的是同一颗事实）。
/// </para>
/// </summary>
public sealed class WeeklyDigestExporter
{
    private const int RevisitCount = 5;

    private readonly IItemRepository _repo;

    public WeeklyDigestExporter(IItemRepository repo)
    {
        _repo = repo;
    }

    /// <summary>
    /// 生成周报 markdown。三节结构恒定（动态／新增／重温推荐）：空节照常落成念空态——
    /// 导出这件事不该因「这周没动静」失败，空态句也是周报的一部分（如实说「没有」）。
    /// <para>本周动态含全部事件（新增 star 也是动态）；本周新增只列 <see cref="ActivityKind.StarAdd"/>
    /// 事件——同一颗周内反复 star 的照事件流逐条列（活动流是真值，周报不擅自去重）。</para>
    /// </summary>
    public async Task<string> ExportMarkdownAsync(CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var nowUnix = now.ToUnixTimeSeconds();
        var windowStart = now.AddDays(-7).ToUnixTimeSeconds();

        // 一次读回环形缓冲全量（500＝缓冲容量），内存滤窗口 [windowStart, now]（未来时刻在窗外：
        // 时钟回拨/脏行留下的未来时间戳不该混进本周）；动态与新增同一份真值
        var week = (await _repo.GetActivityAsync(500, ct))
            .Where(e => e.At >= windowStart && e.At <= nowUnix)
            .ToList();
        var newStars = week.Where(e => e.Kind == ActivityKind.StarAdd).ToList();
        var forgotten = (await _repo.GetForgottenStarsAsync(ct)).Take(RevisitCount).ToList();

        var sb = new StringBuilder();
        sb.Append("# ").Append(LocMessage.Of("digest.weekly").Render()).AppendLine();
        var localNow = now.ToLocalTime();
        sb.Append(DateTimeText.Day(localNow.AddDays(-7))).Append(" ~ ")
          .Append(DateTimeText.Day(localNow)).AppendLine();

        sb.AppendLine();
        sb.Append("## ").Append(LocMessage.Of("digest.section.activity", week.Count).Render()).AppendLine();
        if (week.Count == 0)
            sb.Append("- ").Append(LocMessage.Of("digest.empty.activity").Render()).AppendLine();
        foreach (var e in week)
        {
            // 时刻先换本地（列表里"什么时辰值一律这一颗"——调用方负责换，SnapshotPage 同款），
            // 事件名走唯一主人 ActivityKindText，标题有 Uri 链接化（无 Uri 裸标题——活动的本职是快照）
            sb.Append("- ").Append(DateTimeText.Minute(DateTimeOffset.FromUnixTimeSeconds(e.At).ToLocalTime()))
              .Append(' ').Append(ActivityKindText.MessageOf(e.Kind).Render()).Append(" — ");
            AppendTitle(sb, e.Title, e.Uri);
            sb.AppendLine();
        }

        sb.AppendLine();
        sb.Append("## ").Append(LocMessage.Of("digest.section.new", newStars.Count).Render()).AppendLine();
        if (newStars.Count == 0)
            sb.Append("- ").Append(LocMessage.Of("digest.empty.new").Render()).AppendLine();
        foreach (var e in newStars)
        {
            sb.Append("- ");
            AppendTitle(sb, e.Title, e.Uri);
            sb.AppendLine();
        }

        sb.AppendLine();
        sb.Append("## ").Append(LocMessage.Of("digest.section.revisit", forgotten.Count).Render()).AppendLine();
        if (forgotten.Count == 0)
            sb.Append("- ").Append(LocMessage.Of("digest.empty.revisit").Render()).AppendLine();
        foreach (var star in forgotten)
        {
            // 证据行与每日 star 卡同一颗句子（上次打开 {相对}／从未打开过）：相对时间走 DateTimeText.Relative
            // （日期格式唯一主人的四档＋落日期兜底臂），从未打开单独立键（空值是值得单独说的事实）
            var evidence = star.LastOpenedAt is long at
                ? LocMessage.Of("widget.dailystar.lastOpenedAt",
                    DateTimeText.Relative(at, now, TimeZoneInfo.Local)).Render()
                : LocMessage.Of("widget.dailystar.neverOpened").Render();
            sb.Append("- ");
            AppendTitle(sb, star.Item.Title, star.Item.Uri);
            sb.Append(" — ").Append(evidence).AppendLine();
        }

        sb.AppendLine();
        sb.Append('*').Append(LocMessage.Of("digest.footer").Render()).Append('*').AppendLine();
        return sb.ToString();
    }

    /// <summary>标题行：有 Uri 走 markdown 链接（链接文本转义——MarkdownText 唯一主人），无 Uri 裸标题。</summary>
    private static void AppendTitle(StringBuilder sb, string title, string? uri)
    {
        if (string.IsNullOrEmpty(uri))
        {
            sb.Append(title);
            return;
        }
        sb.Append('[').Append(MarkdownText.EscapeLinkText(title)).Append("](").Append(uri).Append(')');
    }
}
