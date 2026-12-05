#nullable enable
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.Core.Ai;

/// <summary>
/// ㉜AI 摘要的提示词（片385·P-337）：一句话「这项目/条目是干嘛的」。
/// <para><b>纯函数，不碰网络也不碰文件</b>（<see cref="ClassifyPrompt"/> 同款分工）：怎么问只在这里
/// 各写一遍，编排（<see cref="SummaryRunner"/>）与落地（AiSummaryService）都调它，测试逐值断言。</para>
/// <para>协议用英文、<b>答复语言跟界面走</b>：P-210 裁的是「标签词（数据）始终为英文」——摘要是
/// 念给人读的一句话，不是数据，跟着界面语言走才读得顺；语言在系统提示里点名
/// （<see cref="AppLanguages.SelfName"/> 用它自己的写法——模型认得「简体中文」远胜 "Chinese"）。</para>
/// <para>README 离线快照（片381·P-335）在这一刀兑现：快照存在就摘一段喂给模型——
/// 「这项目干嘛的」答得准不准，全靠仓库自己写的第一手原文。</para>
/// <para>摘抄面联动（片387·P-337 第三刀＝㉗/㉜ 合流点）：条目挂着的摘抄段
/// （item_excerpts——用户研究这颗时自己抄下来的那句）也进材料——README 是仓库的自述，
/// 摘抄是<b>用户为什么存这颗</b>的第一手证据，两句合起来「干嘛的」才答得全。</para>
/// </summary>
public static class SummaryPrompt
{
    /// <summary>README 摘录进提示词的字符上限。一句话总结用不着整篇 README（快照可达 20 MB）：
    /// 「是什么/干嘛用」写在开头，6000 字符盖得住；再长是把 token 烧在模型读不完的尾部上。</summary>
    public const int MaxReadmeChars = 6000;

    /// <summary>标题上限。标题是主证据但也是用户手滑的输入面（粘贴了一整段），超长的截断。</summary>
    public const int MaxTitleChars = 500;

    /// <summary>描述上限。描述常是抓来的 README 首段，与摘录重复的那部分留给摘录本身。</summary>
    public const int MaxDescriptionChars = 1200;

    /// <summary>进提示词的摘抄段数上限（片387·P-337 第三刀「摘抄面联动」）：item_excerpts 新挂的在前，
    /// 只取最近的几段——老摘抄让位给新摘抄（与往轮同一取舍：再长是把 token 烧在模型读不完的旧账上）。</summary>
    public const int MaxExcerpts = 3;

    /// <summary>单段摘抄进提示词的字符上限（片387·P-337 第三刀）：摘抄面存时可到 1 万字符
    /// （ExcerptPolicy.MaxChars——存的是用户复制的原文，不裁不改），进提示词再截一层并补省略号。</summary>
    public const int MaxExcerptChars = 1000;

    /// <summary>问题上限（片386·P-337 第二刀「README 问答」）：用户手滑粘一整段进问框，超长截断。</summary>
    public const int MaxQuestionChars = 2000;

    /// <summary>进提示词的往轮上限：老问题让位给新问题——再长是把 token 烧在模型读不完的旧账上。</summary>
    public const int MaxHistoryTurns = 4;

    /// <summary>单轮问/答（以及开场总结）进提示词的字符上限。合预算（片387 收口后）：字段（≈500+1200）
    /// ＋摘抄 3×1000＋README 6000＋总结 1200＋往轮 4×(1200+1200)＋问题 2000 ≈ 23 600，
    /// 稳在 <see cref="AiRequest.MaxPromptChars"/> 24000 的窗内——本地小模型窗口有限，
    /// 超窗的表现是「它开始编」，比报错更难发现。</summary>
    public const int MaxHistoryChars = 1200;

    /// <summary>
    /// 系统提示。<b>要钉住三件事</b>：一两句话（「一句话总结」的纪律不写进提示词，模型就爱铺陈）；
    /// 只输出总结本身（⛔「好的，这是您要的总结：」那类开场白）；用 <paramref name="language"/> 答复。
    /// </summary>
    public static string System(AppLanguage language)
        => "You summarize one saved library entry (often a GitHub repository) so the user can recall what it is about.\n"
           + "Answer in one or two plain sentences: what this is and what it is for. No preamble, no lists, no markdown.\n"
           + "Use only the material given; do not invent details.\n"
           + "Reply in " + AppLanguages.SelfName(language) + ".";

    /// <summary>
    /// 用户提示：结构化字段（<c>标签: 值</c> 一行一段——比自然语言拼段更抗长文换行）。
    /// 空白字段整段不发：占一行「Description:」只会教模型把空槽当「没有描述」这件事本身答出来。
    /// </summary>
    public static string User(SummaryInput input) => string.Join("\n", Fields(input));

    /// <summary>字段那一块：总结与问答共用（两处各拼一遍就是「Uri 涨了帽只有一处跟着动」的起点）。</summary>
    private static List<string> Fields(SummaryInput input)
    {
        var lines = new List<string>
        {
            "Title: " + TextTrim.Ellipsize(input.Title.Trim(), MaxTitleChars),
        };
        if (!string.IsNullOrWhiteSpace(input.Uri))
            lines.Add("Uri: " + input.Uri.Trim());
        if (!string.IsNullOrWhiteSpace(input.Description))
            lines.Add("Description: " + TextTrim.Ellipsize(input.Description.Trim(), MaxDescriptionChars));
        AddExcerpts(lines, input.Excerpts);
        if (input.ReadmeExcerpt is { } readme)
            lines.Add("README excerpt (offline snapshot):\n" + readme);
        return lines;
    }

    /// <summary>摘抄那一节（片387·P-337 第三刀「摘抄面联动」＝㉗/㉜ 合流点）：条目挂着的摘抄段
    /// （新挂的在前）按 <see cref="MaxExcerpts"/> 取最近几段、每段截到 <see cref="MaxExcerptChars"/>。
    /// 空白段跳过、一段不剩整节不发——空节只占一行教模型把「没有摘抄」当答案的一部分念出来。</summary>
    private static void AddExcerpts(List<string> lines, IReadOnlyList<string>? excerpts)
    {
        if (excerpts is null || excerpts.Count == 0)
            return;
        var pieces = new List<string>();
        for (var i = 0; i < excerpts.Count && i < MaxExcerpts; i++)
        {
            var piece = (excerpts[i] ?? string.Empty).Trim();
            if (piece.Length > 0)
                pieces.Add(TextTrim.Ellipsize(piece, MaxExcerptChars));
        }
        if (pieces.Count == 0)
            return;
        lines.Add("Saved excerpts (user clippings):");
        for (var i = 0; i < pieces.Count; i++)
            lines.Add("Excerpt " + (i + 1).ToString() + ": " + pieces[i]);
    }

    /// <summary>
    /// 问答（追问）的系统提示（片386·P-337 第二刀）。与总结同一张脸：⛔ 开场白・⛔ markdown・
    /// 语言用自己的写法点名。多钉一条<b>诚实纪律</b>：材料里没有的就直说没有——README 问答的答案
    /// 全靠快照原文，模型编一个「它支持 X」比一句「材料里没写」糟糕得多。
    /// </summary>
    public static string AskSystem(AppLanguage language)
        => "You answer follow-up questions about one saved library entry (often a GitHub repository).\n"
           + "Use the material given: entry fields, the README excerpt, the earlier summary and answers.\n"
           + "Answer plainly and to the point. No preamble, no markdown.\n"
           + "If the material does not contain the answer, say so honestly instead of inventing details.\n"
           + "Reply in " + AppLanguages.SelfName(language) + ".";

    /// <summary>
    /// 问答的用户提示：<b>历史扁平化进单发提示</b>（<see cref="AiRequest"/> 只有 System＋User 两格，
    /// ⛔ 为问答发明第三种消息形状——那要动分类共用的 wire）。字段块＋开场总结＋往轮（超
    /// <see cref="MaxHistoryTurns"/> 只留最近的）＋当前问题；空段整段不发的纪律与 <see cref="User"/> 同款。
    /// </summary>
    public static string AskUser(SummaryInput input, string? summary, IReadOnlyList<ChatTurn> turns, string question)
    {
        var lines = Fields(input);
        var trimmedSummary = TrimHistoryPiece(summary);
        if (trimmedSummary.Length > 0)
            lines.Add("Summary: " + trimmedSummary);
        if (turns.Count > 0)
        {
            lines.Add("Earlier questions and answers:");
            for (var i = Math.Max(0, turns.Count - MaxHistoryTurns); i < turns.Count; i++)
            {
                lines.Add("Q: " + TrimHistoryPiece(turns[i].Question));
                lines.Add("A: " + TrimHistoryPiece(turns[i].Answer));
            }
        }
        lines.Add("Question: " + TextTrim.Ellipsize(question.Trim(), MaxQuestionChars));
        return string.Join("\n", lines);
    }

    /// <summary>往轮问/答与开场总结进提示词的收口：空白→空串（那一行只剩标签，不占上下文）、超长截到
    /// <see cref="MaxHistoryChars"/> 并补省略号（省略号是给模型看的诚实——「后面还有」，不截是把它当全文）。</summary>
    private static string TrimHistoryPiece(string? text)
        => string.IsNullOrWhiteSpace(text) ? string.Empty : TextTrim.Ellipsize(text.Trim(), MaxHistoryChars);

    /// <summary>
    /// README 摘录的收口：空白（含纯空格）→ <c>null</c>（＝「没有快照」那条路，提示词里不出现这一段）；
    /// 超长截到 <see cref="MaxReadmeChars"/> 并补省略号（省略号是给模型看的诚实——「后面还有」，
    /// 不截是把它当成全文）。读档侧（AiSummaryService）与测试都调它，切法只此一份。
    /// </summary>
    public static string? TrimReadme(string? readme)
    {
        var text = readme?.Trim();
        return string.IsNullOrEmpty(text) ? null : TextTrim.Ellipsize(text, MaxReadmeChars);
    }

    /// <summary>
    /// 材料指纹（片393·P-337 ㉜ 第四刀「总结缓存」）：这份材料此刻该配哪句总结的身份锚——
    /// <see cref="System(AppLanguage)"/>＋<see cref="User(SummaryInput)"/> 提示全文的
    /// SHA-256（小写十六进制 64 字符）。
    /// 指纹覆盖「会换答案」的全集：字段/摘抄/README 摘录（材料本体）、答复语言（同一材料
    /// 换语言是两句不同的总结）、提示模板本身（改提示词＝旧总结按新口径已不可信，全量失效
    /// 一次是诚实代价）。纯函数：同一份材料两次算必同值（指纹不稳定＝缓存永远命不中）。
    /// </summary>
    public static string MaterialKey(SummaryInput input)
    {
        var bytes = Encoding.UTF8.GetBytes(System(input.Language) + "\u0000" + User(input));
        var hash = SHA256.HashData(bytes);
        var hex = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
            hex.Append(b.ToString("x2"));
        return hex.ToString();
    }
}
