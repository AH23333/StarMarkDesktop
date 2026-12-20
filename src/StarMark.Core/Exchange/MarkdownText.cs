#nullable enable
namespace StarMark.Core.Exchange;

/// <summary>
/// markdown／HTML 导出族的公共格式规则（片378·P-332 谱⑲收成一处）：链接文本转义、描述清洗、
/// HTML 特殊字符转义。从前这三颗住 <see cref="StarListExporter"/> 的 private 面，每周 digest
/// （<see cref="WeeklyDigestExporter"/>）要转义同一批符号——格式规则是「markdown 这门格式」的规矩，
/// 不是哪个导出器的私事：两处各写一份就会改一份漏一份（同一个 <c>]</c> 两套转义法）。
/// <para>行为与原三颗逐字相同（片362/片363 的转义语义原样搬进来），StarListExporter 的测试罩着这次搬家。</para>
/// </summary>
public static class MarkdownText
{
    /// <summary>HTML 文本转义：description/title 里的 <c>&lt;script&gt;</c> 不转义＝注入与渲染破坏（清单是发出去给人打开的文件）；<c>&amp;</c> 必须第一个换（先换别的会把它造出来）。</summary>
    public static string EscapeHtml(string text)
        => text.Replace("&", "&amp;").Replace("<", "&lt;")
               .Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>链接文本转义：title 里的 <c>[</c>/<c>]</c> 会截断 markdown 链接文本（<c>]</c> 是文本段的结束符）——前置反斜杠挡掉；<c>\</c> 必须先转义，否则会吞掉挡括号的那枚反斜杠或把收尾 <c>]</c> 一起逃掉。</summary>
    public static string EscapeLinkText(string text)
        => text.Replace("\\", "\\\\").Replace("[", "\\[").Replace("]", "\\]");

    /// <summary>描述折行（markdown 与 HTML 导出共用，只做首尾 Trim＋CR/LF 折空格，⛔ 做 Markdown 转义——HTML 文本不需要反斜杠转义，套了会让读者看见多出来的 \）。</summary>
    public static string NormalizeDescription(string subtitle)
        => subtitle.Trim().Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ");

    /// <summary>描述清洗（Markdown 用）：先 <see cref="NormalizeDescription"/> 折行，再把反斜杠翻倍并挡方括号，避免 Markdown 链接形文本变成真链接或吞掉挡括号反斜杠。</summary>
    public static string SanitizeDescription(string subtitle)
        => NormalizeDescription(subtitle)
            .Replace("\\", "\\\\").Replace("[", "\\[").Replace("]", "\\]");
}
