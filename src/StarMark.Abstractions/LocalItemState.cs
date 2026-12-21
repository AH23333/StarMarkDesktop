#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using StarMark.Abstractions.I18n;

namespace StarMark.Abstractions;

/// <summary>
/// 本地条目（待办/随记）辅助。本地内容统一存入 <c>items</c> 表（source = <see cref="ItemSources.Local"/>），
/// 多实例隔离靠 <see cref="EncodeSourceId"/> 把 instanceId 编码进 source_id；完成态等状态存于 <c>extra_json</c>，
/// 避免为待办/随记单独建表——这是相比 DeskBox（TodoWidgetStore 独立 JSON）更优的统一模型。
/// </summary>
public static class LocalItemState
{
    private const string DoneKey = "done";

    /// <summary>把组件实例 ID 与本地条目 ID 编码为 source_id（格式 <c>instanceId|localId</c>）。</summary>
    public static string EncodeSourceId(string instanceId, long localId) => $"{instanceId}|{localId}";

    /// <summary>从 source_id 解出组件实例 ID；非本地编码返回 null。</summary>
    public static string? DecodeInstanceId(string sourceId)
    {
        var idx = sourceId.IndexOf('|');
        return idx < 0 ? null : sourceId[..idx];
    }

    /// <summary>该待办是否已完成（读 extra_json.done）。</summary>
    public static bool IsDone(Item item)
    {
        if (string.IsNullOrEmpty(item.ExtraJson)) return false;
        try
        {
            return JsonNode.Parse(item.ExtraJson)?[DoneKey]?.GetValue<bool>() ?? false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>写入待办完成态到 extra_json（保留其它字段）。</summary>
    public static void SetDone(Item item, bool done)
    {
        // 与 SetColor/SetDue/SetOrder 一致走 ParseObject：corrupt extra_json 时丢弃坏内容重开一个对象，
        // 而不是让 JsonNode.Parse 抛未处理 JsonException——否则「勾选完成」这条日常路径遇到坏数据即崩。
        var node = ParseObject(item);
        node[DoneKey] = done;
        item.ExtraJson = node.ToJsonString();
    }

    // ── 待办增强：颜色标记与截止日期（同一套 extra_json 键，旧数据零迁移）──

    /// <summary>待办颜色标记在 extra_json 的键。0 = 无颜色（默认）。</summary>
    private const string ColorKey = "color";
    /// <summary>待办截止时间在 extra_json 的键（Unix 秒，对齐到当日 0 点）。</summary>
    private const string DueKey = "due";
    /// <summary>手动排序序号在 extra_json 的键（拖拽排序后写入）。缺失 = 未手动排过。</summary>
    private const string OrderKey = "order";

    /// <summary>颜色标记的可选数量（不含「无」）。</summary>
    public const int ColorCount = 6;

    /// <summary>读待办颜色索引（0 = 无）。旧数据没有该字段时返回 0。</summary>
    public static int GetColor(Item item)
    {
        if (string.IsNullOrEmpty(item.ExtraJson)) return 0;
        try
        {
            var raw = JsonNode.Parse(item.ExtraJson)?[ColorKey]?.GetValue<int>();
            return raw is >= 0 and <= ColorCount ? raw.Value : 0;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>写待办颜色索引（0 = 清除颜色）。</summary>
    public static void SetColor(Item item, int color)
    {
        if (color < 0 || color > ColorCount) color = 0;
        var node = ParseObject(item);
        node[ColorKey] = color;   // 0 也写进去，让「取消颜色」能落盘覆盖旧值
        item.ExtraJson = node.ToJsonString();
    }

    /// <summary>读待办截止时间（Unix 秒，当日 0 点）；未设置返回 null。</summary>
    public static long? GetDue(Item item)
    {
        if (string.IsNullOrEmpty(item.ExtraJson)) return null;
        try
        {
            var raw = JsonNode.Parse(item.ExtraJson)?[DueKey]?.GetValue<long>();
            return raw is > 0 ? raw : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>写待办截止时间（null = 清除）。</summary>
    public static void SetDue(Item item, long? dueUnixSeconds)
    {
        var node = ParseObject(item);
        if (dueUnixSeconds is > 0) node[DueKey] = dueUnixSeconds.Value;
        else node.Remove(DueKey);   // 清除：直接删键，比写 JSON null 干净，旧版读取也天然回落 null
        item.ExtraJson = node.ToJsonString();
    }

    /// <summary>读手动排序序号；未手动排过返回 null。</summary>
    public static int? GetOrder(Item item)
    {
        if (string.IsNullOrEmpty(item.ExtraJson)) return null;
        try
        {
            var raw = JsonNode.Parse(item.ExtraJson)?[OrderKey]?.GetValue<int>();
            return raw;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>写手动排序序号。</summary>
    public static void SetOrder(Item item, int order)
    {
        var node = ParseObject(item);
        node[OrderKey] = order;
        item.ExtraJson = node.ToJsonString();
    }

    // ── 待办附件（P-305）：extra_json 的 attachments 数组，每行 { "n": 名字, "p": 路径 } ──

    /// <summary>附件清单在 extra_json 的键。数组为空＝没有附件（键整个删掉，不留 "[]"）。</summary>
    private const string AttachmentsKey = "attachments";

    /// <summary>
    /// 读待办附件清单。extra_json 没有该键、值不是数组、某一行缺 <c>p</c>（路径）时<b>跳过那一行</b>；
    /// 整档解析失败返回空清单——corrupt 容错与 done/color/due 同一口径（坏数据不崩「打开组件」这条路）。
    /// </summary>
    public static IReadOnlyList<TodoAttachment> GetAttachments(Item item)
    {
        if (string.IsNullOrEmpty(item.ExtraJson)) return Array.Empty<TodoAttachment>();
        try
        {
            if (JsonNode.Parse(item.ExtraJson)?[AttachmentsKey] is not JsonArray raw) return Array.Empty<TodoAttachment>();
            var list = new List<TodoAttachment>(raw.Count);
            foreach (var node in raw)
            {
                if (node is not JsonObject o) continue;
                // 逐行读字符串要经 StringField：⛔ o["p"]?.GetValue<string>() —— p/n 被手改成数字/布尔时
                // 它抛 InvalidOperationException，被整档那层 catch 接走⇒一颗坏行把整份好附件清单藏没。
                var path = StringField(o, "p");
                if (string.IsNullOrWhiteSpace(path)) continue;
                var name = StringField(o, "n");
                list.Add(new TodoAttachment(string.IsNullOrWhiteSpace(name) ? path : name!, path!));
            }
            return list;
        }
        catch
        {
            return Array.Empty<TodoAttachment>();
        }
    }

    /// <summary>
    /// 写待办附件清单（整表替换）。空清单＝删键：比写 "[]" 干净，旧版读取也天然回落「没有附件」，
    /// 与 <see cref="SetDue"/> 清除那一臂同一口径。
    /// </summary>
    public static void SetAttachments(Item item, IReadOnlyList<TodoAttachment> attachments)
    {
        var node = ParseObject(item);
        if (attachments.Count == 0)
        {
            node.Remove(AttachmentsKey);
        }
        else
        {
            var array = new JsonArray();
            foreach (var a in attachments)
                array.Add(new JsonObject { ["n"] = a.Name, ["p"] = a.Path });
            node[AttachmentsKey] = array;
        }
        item.ExtraJson = node.ToJsonString();
    }

    // ── 研究队列链（P-312）：extra_json 的 research 键，值为被研究 star 的条目 id ──

    /// <summary>研究链在 extra_json 的键。待办带着它＝由「一键变待办」从某颗 star 生成的研究项。</summary>
    private const string ResearchKey = "research";

    /// <summary>
    /// 读研究链指向的 star 条目 id；不是研究待办（或坏数据）返回 null。
    /// corrupt 容错与 done/color/due 同一口径：坏 extra_json 不崩「打开队列」这条路。
    /// </summary>
    public static long? GetResearchStarId(Item item)
    {
        if (string.IsNullOrEmpty(item.ExtraJson)) return null;
        try
        {
            var raw = JsonNode.Parse(item.ExtraJson)?[ResearchKey]?.GetValue<long>();
            return raw is > 0 ? raw : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 写研究链（null 或非正数＝删键清除，与 <see cref="SetDue"/> 同一口径——键整个拿掉，不留 JSON null 壳）。
    /// </summary>
    public static void SetResearchStarId(Item item, long? starId)
    {
        var node = ParseObject(item);
        if (starId is > 0) node[ResearchKey] = starId.Value;
        else node.Remove(ResearchKey);
        item.ExtraJson = node.ToJsonString();
    }

    /// <summary>取某时刻所在「当日 0 点」的 Unix 秒（本地时区）——截止日期按天比较，必须抹掉时分秒。</summary>
    public static long DayStartUnix(DateTimeOffset t)
    {
        var local = t.ToLocalTime();
        // DateTimeOffset(DateTime) 对 Kind=Unspecified 按**本地时区**解释 —— 截止按「本地当天 0 点」比较
        return StartOfDayUnix(local.Date, TimeZoneInfo.Local);
    }

    /// <summary>
    /// 取「相对<paramref name="now"/> 所在<b>日历日</b>第 <paramref name="dayOffset"/> 天」那天的 0 点（Unix 秒）。
    /// <para>
    /// <b>为什么不用 <c>now.AddDays(n)</c> 再取当日 0 点</b>（P-37）：<c>DateTimeOffset.AddDays</c> 加的是
    /// <b>定长 24 绝对小时</b>并保留当下偏移，而夏令时回拨那天的本地长有 25 小时——
    /// 例：标准偏移 +1、夏令 +2，回拨发生在当地 03:00→02:00 那天 D 的 00:30@+2 点「明天」，
    /// +24 小时落回 <b>同一个日历日 D</b> 的 21:30（已换成 +1 偏移）⇒ 存成 D 的 0 点，"明天"当场变成"今天到期"。
    /// 这里先取该时区的日历日、<b>在日期上</b>加减天数、再按<b>目标那天</b>的偏移还原 0 点，
    /// 23/25 小时那种日子也只会跳到正确的邻居日。
    /// </para>
    /// </summary>
    /// <param name="zone">按哪个时区过日历日；默认本机。<b>测试必须注入自己的时区</b>，
    /// 否则这条判据的成败随构建机的系统设置而变（与"不许靠本机状态活着"同一条纪律）。</param>
    public static long DayOffsetStartUnix(DateTimeOffset now, int dayOffset, TimeZoneInfo? zone = null)
    {
        var z = zone ?? TimeZoneInfo.Local;
        var day = TimeZoneInfo.ConvertTime(now, z).Date.AddDays(dayOffset);
        return StartOfDayUnix(day, z);
    }

    /// <summary>
    /// 某个日历日 0 点在 <paramref name="zone"/> 里的最早瞬间。午夜回拨会让 0 点出现两次，
    /// <see cref="TimeZoneInfo.GetUtcOffset(DateTime)"/> 对模糊时间固定回标准偏移（较晚那一颗），
    /// 会把整天的起点推迟一小时；这里在模糊时挑最大偏移（东侧/DST 偏移）＝最早的那颗 0 点。
    /// 春令跳过的午夜（invalid）仍沿用标准偏移：它换算出的 UTC 恰是跳变后的首个合法瞬间。
    /// </summary>
    private static long StartOfDayUnix(DateTime day, TimeZoneInfo zone)
    {
        var offset = zone.GetUtcOffset(day);
        if (zone.IsAmbiguousTime(day))
            foreach (var candidate in zone.GetAmbiguousTimeOffsets(day))
                if (candidate > offset) offset = candidate;
        return new DateTimeOffset(day, offset).ToUnixTimeSeconds();
    }

    /// <summary>
    /// 截止时间的短描述（组件列表显示用）。
    /// 逾期 / 今天 / 明天 / 本周内星期X / 具体月日 —— 按这个优先级，远的才显示日期。
    /// <para>那五颗字<b>只住在语言表里</b>（<c>time.day.*</c>）：批次 WI-76 之前这一档自己写着
    /// "昨天／今天／明天／逾期 N 天／N月N日"，而世界时钟那一格日签另写一份"明天／昨天／±N 天"——
    /// 同一个词两个主人、其中一份还⛔ 随语言（✅P-210 名下的"确证上屏"那一族）。</para>
    /// <para>取词时机＝每次装载那一列表时（调用方在贴上去那一刻才念，⛔ 提前念完再冻住＝✅P-184）。</para>
    /// </summary>
    public static string DescribeDue(long? dueUnixSeconds, DateTimeOffset now)
    {
        if (dueUnixSeconds is not > 0) return string.Empty;
        try
        {
            var due = DateTimeOffset.FromUnixTimeSeconds(dueUnixSeconds.Value).ToLocalTime().Date;
            var today = now.ToLocalTime().Date;
            var days = (due - today).Days;

            if (days < 0) return days == -1 ? Locale.T("time.day.yesterday") : Locale.Fmt("time.day.overdue", -days);
            if (days == 0) return Locale.T("time.day.today");
            if (days == 1) return Locale.T("time.day.tomorrow");
            if (days < 7) return DateTimeText.WeekdayShort(due.DayOfWeek);
            return Locale.Fmt("time.day.monthDay", due.Month, due.Day);
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>该待办是否逾期（未完成且已过截止日）。</summary>
    public static bool IsOverdue(Item item, DateTimeOffset? now = null)
    {
        if (IsDone(item)) return false;
        var due = GetDue(item);
        if (due is not > 0) return false;
        var todayUnix = DayStartUnix(now ?? DateTimeOffset.Now);
        return due.Value < todayUnix;
    }

    /// <summary>附件行里某个字符串字段：缺键／不是字符串都当没有（不抛），调用方按「缺」的口径逐行处置。</summary>
    private static string? StringField(JsonObject row, string key)
        => row[key] is JsonValue cell && cell.TryGetValue<string>(out var text) ? text : null;

    private static JsonObject ParseObject(Item item)
    {
        if (string.IsNullOrEmpty(item.ExtraJson)) return new JsonObject();
        try
        {
            return JsonNode.Parse(item.ExtraJson) as JsonObject ?? new JsonObject();
        }
        catch
        {
            return new JsonObject();
        }
    }
}
