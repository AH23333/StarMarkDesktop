#nullable enable
using StarMark.Core.Updates;
using Xunit;

namespace StarMark.Tests;

/// <summary>Markdown 角括号自动链接是可读内容，不能被 HTML 标签清理正则整段吞掉。</summary>
public sealed class ReleaseNotesAutolinkTests
{
    [Fact]
    public void AutolinkAngleBracketsSurviveHtmlTagCleanup()
    {
        const string markdown = "详见 <https://github.com/a/b/releases> 那一页，联系 <user@example.com>，标签 <b>粗体</b> 照剥";

        Assert.Equal(
            "详见 <https://github.com/a/b/releases> 那一页，联系 <user@example.com>，标签 粗体 照剥",
            ReleaseNotes.Clean(markdown));
    }
}