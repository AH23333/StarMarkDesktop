#nullable enable
using StarMark.Core.Exchange;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片767 实锤回归：MarkdownText 的方括号转义必须先把原文里的反斜杠翻倍，
/// 否则 <c>\]</c>／行尾 <c>\</c> 会吞掉挡括号的那枚反斜杠或逃掉收尾 <c>]</c>，把链接劈断；
/// 描述清洗同一形状（先转义反斜杠再挡方括号）。
/// </summary>
public sealed class MarkdownTextTests
{
    [Fact]
    public void EscapeLinkText_BackslashBeforeClosingBracket_DoesNotSwallowEscape()
    {
        // 原样把 a\]b 放进 [..]：先把 \ 变 \\，再把 ] 挡成 \]，得到 \\\]（\\＝字面反斜杠，\]＝字面 ]）
        Assert.Equal(@"a\\\]b", MarkdownText.EscapeLinkText(@"a\]b"));
    }

    [Fact]
    public void EscapeLinkText_TrailingBackslash_DoesNotEscapeTheClosingBracket()
    {
        // 标题以 \ 收尾时，若不翻倍，写入 [tail\](url) 会把收尾 ] 逃掉导致不再是链接
        Assert.Equal("tail\\\\", MarkdownText.EscapeLinkText("tail\\"));
    }

    [Fact]
    public void SanitizeDescription_BackslashBeforeBracket_IsEscapedAndTrimmed()
    {
        Assert.Equal(@"path \\\[x\]", MarkdownText.SanitizeDescription("  path \\[x]  "));
    }

    [Fact]
    public void NormalizeDescription_TrimsAndFoldsLines_WithoutMarkdownEscapes()
    {
        Assert.Equal("Use [v2] C:\\Tools next", MarkdownText.NormalizeDescription("  Use [v2] C:\\Tools\nnext  "));
    }

    [Fact]
    public void NormalizeDescription_CrLfLineBreak_FoldsToSingleSpace()
    {
        Assert.Equal("line1 line2", MarkdownText.NormalizeDescription("  line1\r\nline2  "));
        Assert.Equal("a b c", MarkdownText.NormalizeDescription("a\rb\nc"));
    }
}
