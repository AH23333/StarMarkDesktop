#nullable enable
using System;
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
    public static string User(SummaryInput input)
    {
        var lines = new System.Collections.Generic.List<string>
        {
            "Title: " + TextTrim.Ellipsize(input.Title.Trim(), MaxTitleChars),
        };
        if (!string.IsNullOrWhiteSpace(input.Uri))
            lines.Add("Uri: " + input.Uri.Trim());
        if (!string.IsNullOrWhiteSpace(input.Description))
            lines.Add("Description: " + TextTrim.Ellipsize(input.Description.Trim(), MaxDescriptionChars));
        if (input.ReadmeExcerpt is { } readme)
            lines.Add("README excerpt (offline snapshot):\n" + readme);
        return string.Join("\n", lines);
    }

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
}
