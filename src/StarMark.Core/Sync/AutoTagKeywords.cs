#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace StarMark.Core.Sync;

/// <summary>判据词表的一行：<paramref name="Words"/> 在简介里按词边界出现＝判给 <paramref name="Tag"/>。</summary>
/// <param name="Words">判据词（单词条或空格分隔的词组；小写；连字符不当词的一部分）。</param>
/// <param name="Tag">判给的标签（英文小写，✅P-210）。</param>
public sealed record AutoTagKeyword(string Words, string Tag);

/// <summary>
/// GitHub Star 自动打标的第三路信号（片355·P-311 第三刀）：description 关键词启发式。
/// <para>
/// <b>判据词表，不是自由分词</b>：把简介切词后按词频取 top，产出的会是 fast、simple、lightweight
/// 这类形容词——对筛选无用、对收纳是噪音，还把第一刀「零猜测」的招牌砸了。这一路与
/// language/topics 同一精度级：只认 <see cref="Defaults"/> 这张表，每行都是
/// 「这词出现＝这颗标签成立」的类别词。词表窄是特性不是缺陷（ClassifyRules 同一哲学：
/// 宁可漏一条，不可错一片）。
/// </para>
/// <para>
/// <b>收词判据</b>：类别词收（terminal、cli、database…）；形容词不收；生态词不收——
/// git、docker、kubernetes 这类被高频顺带提及的词打上去等于全库一片同色；
/// browser 这类歧义词不收（browser extension 会假阳）。复数与时态<b>刻意不折算</b>：
/// databases 不当 database——归一每多走一步就多一颗猜。词组按整组词边界匹配，
/// 连字符与 CJK 都当分隔符：<c>command-line</c> 与 <c>command line</c> 同命中 <c>command line</c> 那条，
/// 中文简介里紧贴的英文词（<c>轻量级terminal模拟器</c>）照样判得出 <c>terminal</c>。
/// </para>
/// <para>词表序＝置信度序：命中按序取前若干颗，颗数由调用方封顶
/// （<see cref="StarAutoTagger.MaxDescriptionTags"/>）。两行同指一颗标签只留一颗。</para>
/// </summary>
public static class AutoTagKeywords
{
    /// <summary>内置判据词表（<b>唯一出处</b>）。序＝置信度序，<see cref="Match"/> 按序取前。</summary>
    public static readonly IReadOnlyList<AutoTagKeyword> Defaults = new List<AutoTagKeyword>
    {
        new("terminal", "terminal"),
        new("cli", "cli"),
        new("command line", "cli"),
        new("database", "database"),
        new("proxy", "proxy"),
        new("compiler", "compiler"),
        new("interpreter", "interpreter"),
        new("emulator", "emulator"),
        new("editor", "editor"),
        new("linter", "linter"),
        new("formatter", "formatter"),
        new("vpn", "vpn"),
        new("markdown", "markdown"),
        new("static analysis", "static-analysis"),
        new("package manager", "package-manager"),
        new("password manager", "password-manager"),
        new("game engine", "game-engine"),
        new("operating system", "operating-system"),
        new("window manager", "window-manager"),
        new("web server", "web-server"),
        new("http server", "web-server"),
        new("monitoring", "monitoring"),
        new("machine learning", "machine-learning"),
        new("deep learning", "deep-learning"),
        new("regex", "regex"),
        new("regular expression", "regex"),
        new("static site", "static-site"),
        new("ssh", "ssh"),
    };

    /// <summary>
    /// 在一段简介里按词表判标签：词边界匹配（大小写不敏感），命中按词表序取前
    /// <paramref name="maxTags"/> 颗（两行同指一颗标签只留一颗）。空白简介、或
    /// <paramref name="maxTags"/> 非正，回空表。
    /// </summary>
    public static IReadOnlyList<string> Match(string? description, int maxTags)
    {
        if (string.IsNullOrWhiteSpace(description) || maxTags <= 0) return Array.Empty<string>();
        var words = Tokenize(description);
        if (words.Count == 0) return Array.Empty<string>();

        var tags = new List<string>(maxTags);
        foreach (var rule in Defaults)
        {
            if (tags.Count >= maxTags) break;                                   // 封顶的是这一路的产出
            if (!MatchesPhrase(words, rule.Words)) continue;
            if (tags.Any(has => string.Equals(has, rule.Tag, StringComparison.OrdinalIgnoreCase))) continue;
            tags.Add(rule.Tag);
        }
        return tags;
    }

    /// <summary>
    /// 切词：<b>ASCII 字母数字成词</b>，其余一律当分隔符（空格、标点、连字符、CJK、全角字符、
    /// 带音标字母同族），切成小写词。
    /// <para>连字符当分隔符是刻意的：<c>command-line</c> 切成两颗词，与 <c>command line</c> 同形，
    /// 词组判据两条同命中。</para>
    /// <para><b>CJK 也是词边界</b>：词表全是英文，而 <see cref="char.IsLetterOrDigit(char)"/> 把汉字/假名/韩文
    /// 也算「字母」——旧写法下「轻量级terminal模拟器」整段并成一个词元，terminal 永远等不到词边界
    /// （中文简介里紧贴的英文词全部漏判）。与 <c>CjkTokenizer</c> 那颗「数字/字母紧贴中文的跨界漏召回」
    /// （a15c6b9）同一条口径；带音标字母同理不并词。切完的表只进内存判据用，不落库不进 extra_json。</para>
    /// </summary>
    private static List<string> Tokenize(string text)
    {
        var words = new List<string>();
        var sb = new StringBuilder();
        foreach (var ch in text)
        {
            if (ch is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
            else if (sb.Length > 0)
            {
                words.Add(sb.ToString());
                sb.Clear();
            }
        }
        if (sb.Length > 0) words.Add(sb.ToString());
        return words;
    }

    /// <summary>词组整组匹配：<paramref name="phrase"/> 按空格切开后在 <paramref name="words"/> 里找连续段（Ordinal 等值）。</summary>
    private static bool MatchesPhrase(List<string> words, string phrase)
    {
        var parts = phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return false;
        for (var i = 0; i + parts.Length <= words.Count; i++)
        {
            var hit = true;
            for (var j = 0; j < parts.Length; j++)
            {
                if (!string.Equals(words[i + j], parts[j], StringComparison.Ordinal)) { hit = false; break; }
            }
            if (hit) return true;
        }
        return false;
    }
}
