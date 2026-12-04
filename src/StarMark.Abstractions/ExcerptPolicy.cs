#nullable enable

namespace StarMark.Abstractions;

/// <summary>
/// 摘抄的判据常量（片384·P-336 ㉗「摘抄关联」）。仓储只管存（⓪ 空内容/超线由摘抄面守住——
/// 同 release_notes 的「空笔记/空 tag 由调用方守住」口径），这里放的是摘抄面要念的那几颗数。
/// </summary>
public static class ExcerptPolicy
{
    /// <summary>
    /// 一段摘抄的字符上限：10 000。摘抄是「关键代码片段」不是「整档搬运」——真想存整篇
    /// README 有离线快照（片381），真想存整份代码有附件。超线拒收（回执告诉上限），⛔ 静默
    /// 截断——用户以为存全了，翻出来只有半句，那比拒收糟糕得多。
    /// </summary>
    public const int MaxChars = 10_000;
}
