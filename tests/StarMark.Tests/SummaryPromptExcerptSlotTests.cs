#nullable enable
using StarMark.Core.Ai;
using Xunit;

namespace StarMark.Tests;

/// <summary>MaxExcerpts 是有效摘抄段的上限；空白段不该占掉名额，否则更早的有效摘抄被挤出提示词。</summary>
public sealed class SummaryPromptExcerptSlotTests
{
    [Fact]
    public void BlankExcerptsDoNotConsumeTheThreeSlots()
    {
        var input = new SummaryInput(1, "t", Excerpts: new[] { "  ", "第一段", "", "第二段", "第三段" });

        var prompt = SummaryPrompt.User(input);

        Assert.Contains("Excerpt 1: 第一段", prompt);
        Assert.Contains("Excerpt 2: 第二段", prompt);
        Assert.Contains("Excerpt 3: 第三段", prompt);
    }
}