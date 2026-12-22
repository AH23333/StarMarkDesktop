#nullable enable
using System;
using System.Linq;
using StarMark.Core.Boards;
using Xunit;

namespace StarMark.Tests;

public sealed class BridgeExportNameSurrogateTests
{
    private static bool HasUnpairedSurrogate(string s)
    {
        for (var i = 0; i < s.Length; i++)
        {
            if (char.IsHighSurrogate(s[i]) && (i + 1 >= s.Length || !char.IsLowSurrogate(s[i + 1]))) return true;
            if (char.IsLowSurrogate(s[i]) && (i == 0 || !char.IsHighSurrogate(s[i - 1]))) return true;
        }
        return false;
    }

    [Fact]
    public void CollisionSuffix_DoesNotSplitEmojiAtStemLimit()
    {
        var stem = new string('a', 93) + "🐱" + "b";
        Assert.Equal(BridgeProtocol.MaxStemLength, stem.Length);
        var name = BridgeProtocol.SanitizeExportName(stem + ".png", "fallback", "png");
        Assert.Equal(stem + ".png", name);

        var candidates = BridgeProtocol.ExportNameCandidates(name, "fallback").ToList();
        Assert.True(candidates.Count >= 2);
        var second = candidates[1];
        Assert.False(HasUnpairedSurrogate(second));
        Assert.Equal(new string('a', 93) + "-2.png", second);
    }
}