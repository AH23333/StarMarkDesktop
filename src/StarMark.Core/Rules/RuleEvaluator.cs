#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using StarMark.Abstractions;

namespace StarMark.Core.Rules;

/// <summary>
/// 规则引擎（⑭·片329）的评估器内核：<b>纯函数、零 IO</b>——条件 DSL（<see cref="RuleCondition"/>
/// AND/OR＋<see cref="ConditionLeaf"/> 九算符）对着一条 <see cref="Item"/> 现判，
/// 测试直测、引擎循环里每次同步后可无顾虑地全量重放。
/// <para><b>九算符</b>（占位契约原样实现，一字不加）：<c>eq/ne/gt/lt/ge/le/contains/startswith/in</c>。
/// 字符串比较一律 <see cref="StringComparison.OrdinalIgnoreCase"/>——GitHub owner/repo/语言/标签
/// 大小写不敏感是全库既定口径（<see cref="StarAutoTagger"/> 小写归一、tags NOCASE 同源）。</para>
/// <para><b>数据不足＝不匹配</b>：字段缺失（条目没有那根腿）或类型对不上（拿字符串比数字）的叶子
/// 一律 <c>false</c> 且<b>不抛</b>——口径同归并判据的「fork 而 parent 缺＝不知道，跳过」：
/// 缺证据不许假装匹配，更不许把整轮评估带走。</para>
/// <para><b>空条件组＝false</b>（安全优先，反数学惯例）：数学上空合取是 true，但「没写条件的规则」
/// 更可能是配置事故——恒真规则会对全库每条触发一次动作。宁可哑火（用户补上条件就恢复），
/// 不可全库触发（打几百个标签/待办才知道错在哪）。</para>
/// <para><b>时间锚</b>：比较值支持 <c>now</c> 与 <c>now-Nd</c>（N 天前）两种字符串形——
/// 「连续半年零动静→打僵尸标签」这类判据不可能在 JSON 里写死 Unix 秒，锚在评估时现算。</para>
/// </summary>
public static class RuleEvaluator
{
    /// <summary>
    /// 评估一组条件（AND/OR 根，词形前后空白容忍）。空组/空逻辑/未知逻辑＝<c>false</c>（见类注：安全优先）。
    /// </summary>
    public static bool Matches(RuleCondition? condition, Item item, long nowUnix)
    {
        if (condition?.Conditions is null || condition.Conditions.Count == 0) return false;
        // 认的只有那两个词：未知逻辑⛔ 落成 AND——编辑器只是一个 JSON 框（只过解析门、不校验词形），
        // 打错一个字母的组若按 AND 走，全中时就是一条恒真规则（安全口径要防的正是它）。
        var logic = condition.Logic?.Trim();
        bool isOr;
        if (string.Equals(logic, "AND", StringComparison.OrdinalIgnoreCase)) isOr = false;
        else if (string.Equals(logic, "OR", StringComparison.OrdinalIgnoreCase)) isOr = true;
        else return false;
        foreach (var leaf in condition.Conditions)
        {
            // 坏叶子＝条件不成立（数据不足口径）：OR 里只算这一片没中，⛔ 把后面还能中的叶子一起判死
            if (leaf is null)
            {
                if (isOr) continue;
                return false;
            }
            var hit = Matches(leaf, item, nowUnix);
            if (isOr && hit) return true;
            if (!isOr && !hit) return false;
        }
        return !isOr;                                          // AND 全过＝true；OR 全没中＝false
    }

    /// <summary>
    /// 评估一片叶子：取字段值→展开时间锚→按算符比较。字段缺失/算符未知/类型对不上＝<c>false</c> 不抛。
    /// </summary>
    public static bool Matches(ConditionLeaf leaf, Item item, long nowUnix)
    {
        if (leaf is null || string.IsNullOrEmpty(leaf.Field)) return false;
        var fieldValue = FieldValue(leaf.Field, item);
        if (fieldValue is null) return false;                  // 字段缺＝数据不足＝不匹配
        var ruleValue = ResolveNowAnchor(Normalize(leaf.Value), nowUnix);
        return Compare(fieldValue, leaf.Op, ruleValue);
    }

    /// <summary>
    /// 字段提取（<paramref name="field"/> 大小写不敏感）。基础字段直名，GitHub Star 元信息走
    /// <c>extra.</c> 前缀（照占位契约 <c>extra.topic</c> 的形）。未知字段＝<see langword="null"/>。
    /// <para>条目腿（<c>type/source/title/description/tags/stars_count/updated_at/created_at/file_size</c>）
    /// 覆盖四类条目；<c>extra.*</c> 腿（<c>language/topics/archived/fork/pushed_at/parent</c>）
    /// 只在 GitHub Star 上有值——其余条目上这些字段恒 null＝「数据不足不匹配」，规则自会把
    /// <c>type=githubstar</c> 写进条件。</para>
    /// </summary>
    public static object? FieldValue(string field, Item item)
    {
        if (item is null) return null;
        switch (field.Trim().ToLowerInvariant())
        {
            case "type": return item.Type.ToString().ToLowerInvariant();
            case "source": return item.Source;
            case "title": return item.Title;
            case "description": return item.Description;
            case "tags": return item.Tags;
            case "stars_count": return item.StarsCount;
            case "updated_at": return item.UpdatedAt;
            case "created_at": return item.CreatedAt;
            case "file_size": return item.FileSize;
            case "extra.language": return GitHubStarExtra.TryRead(item)?.Language;
            case "extra.topics": return GitHubStarExtra.TryRead(item)?.Topics;
            case "extra.archived": return GitHubStarExtra.TryRead(item)?.Archived;
            case "extra.fork": return GitHubStarExtra.TryRead(item)?.Fork;
            case "extra.pushed_at": return GitHubStarExtra.TryRead(item)?.PushedAt;
            case "extra.parent": return GitHubStarExtra.TryRead(item)?.ParentFullName;
            default: return null;
        }
    }

    /// <summary>规则值归一：conditions_json 反序列化出的 <see cref="JsonElement"/>（object? 目标）
    /// 转成 string/double/bool/List 词形；非 JsonElement 的原生值原样过。</summary>
    internal static object? Normalize(object? value) => value switch
    {
        JsonElement { ValueKind: JsonValueKind.Number } n => n.TryGetInt64(out var l) ? l : n.GetDouble(),
        JsonElement { ValueKind: JsonValueKind.String } s => s.GetString(),
        JsonElement { ValueKind: JsonValueKind.True } => true,
        JsonElement { ValueKind: JsonValueKind.False } => false,
        JsonElement { ValueKind: JsonValueKind.Array } a => a.EnumerateArray().Select(e => Normalize(e)).ToList(),
        _ => value is JsonElement { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined } ? null : value,
    };

    /// <summary>
    /// 时间锚展开：<c>now</c>→<paramref name="nowUnix"/>；<c>now-Nd</c>（N 正整数・天）→
    /// <paramref name="nowUnix"/>−N×86400。其余值原样过。锚与字段类型无关地先展开——
    /// 拿 <c>now</c> 去比 stars_count 会得到一个荒谬的 false，那是写错规则，不是评估器的错。
    /// </summary>
    internal static object? ResolveNowAnchor(object? value, long nowUnix)
    {
        if (value is not string text) return value;
        if (string.Equals(text, "now", StringComparison.OrdinalIgnoreCase)) return nowUnix;
        if (text.Length > 4 && text.StartsWith("now-", StringComparison.OrdinalIgnoreCase) && text.EndsWith('d'))
        {
            var daysText = text.Substring(4, text.Length - 5);
            if (int.TryParse(daysText, NumberStyles.None, CultureInfo.InvariantCulture, out var days) && days >= 0)
                return nowUnix - (long)days * 86400;
        }
        return value;
    }

    private static bool Compare(object? fieldValue, string? op, object? ruleValue)
    {
        switch (op?.Trim().ToLowerInvariant())
        {
            case "eq": return EqualsValue(fieldValue, ruleValue);
            // 「不等」与「比不了」是两回事：ne 的类型对齐门——比不了＝false（数据不足口径）。
            // 若只写 !EqualsValue，「title ne 123」这类写错值的叶子会对全库每条判 true——
            // 与空条件组同一族的配置事故（恒真触发），门口先拦一道。
            case "ne": return Comparable(fieldValue, ruleValue) && !EqualsValue(fieldValue, ruleValue);
            case "gt": return TryNumbers(fieldValue, ruleValue, out var gtA, out var gtB) && gtA > gtB;
            case "lt": return TryNumbers(fieldValue, ruleValue, out var ltA, out var ltB) && ltA < ltB;
            case "ge": return TryNumbers(fieldValue, ruleValue, out var geA, out var geB) && geA >= geB;
            case "le": return TryNumbers(fieldValue, ruleValue, out var leA, out var leB) && leA <= leB;
            case "contains":
                if (fieldValue is string text) return ruleValue is string sub && text.Contains(sub, StringComparison.OrdinalIgnoreCase);
                if (fieldValue is IReadOnlyList<string> list)
                    return ruleValue is string needle && list.Any(t => string.Equals(t, needle, StringComparison.OrdinalIgnoreCase));
                return false;
            case "startswith":
                return fieldValue is string s && ruleValue is string prefix && s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
            case "in":
                return ruleValue is System.Collections.IEnumerable options and not string && options.Cast<object?>().Any(o => EqualsValue(fieldValue, o));
            default: return false;                              // 未知算符＝条件不成立（占位契约九种之外没有暗门）
        }
    }

    /// <summary>相等比较：字符串 OrdinalIgnoreCase／数字数值比（long 与 double 互通）／布尔。
    /// 类型对不上（字符串比数字）＝<c>false</c>——数据不足口径。</summary>
    private static bool EqualsValue(object? a, object? b)
    {
        if (TryNumbers(a, b, out var na, out var nb)) return na == nb;
        if (a is bool ba && b is bool bb) return ba == bb;
        return a is string sa && b is string sb && string.Equals(sa, sb, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>两侧在 <see cref="EqualsValue"/> 的口径下<b>有可能相等</b>：数字族（含数字形字符串）成对、
    /// 布尔成对、字符串成对。ne 只在可比时才允许说「不等」——比不了≠不等。</summary>
    private static bool Comparable(object? a, object? b) =>
        TryNumbers(a, b, out _, out _) || (a is bool && b is bool) || (a is string && b is string);

    /// <summary>数值归一：long/double/数字形字符串→double。任一侧不是数字＝<c>false</c>
    /// （gt/lt/ge/le 只对数字有意义；数字形字符串放行是为了 JSON 里 "500" 这类手写形）。</summary>
    private static bool TryNumbers(object? a, object? b, out double x, out double y)
    {
        x = y = 0;
        return TryNumber(a, out x) && TryNumber(b, out y);
    }

    private static bool TryNumber(object? v, out double d)
    {
        switch (v)
        {
            case long l: d = l; return true;
            case int i: d = i; return true;
            case double dl: d = dl; return true;
            case string s when double.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out d): return true;
            default: d = 0; return false;
        }
    }
}
