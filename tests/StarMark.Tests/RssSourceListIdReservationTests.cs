#nullable enable
using System.Linq;
using StarMark.Abstractions.Feed;
using StarMark.Core.Feed;
using Xunit;

namespace StarMark.Tests;

/// <summary>重编号只该改冲突/非正的行，不能抢走后面本来唯一且合法的原 id。</summary>
public sealed class RssSourceListIdReservationTests
{
    [Fact]
    public void RenumberingDoesNotStealLaterRowsOriginalId()
    {
        var result = RssSourceList.Normalize(new[]
        {
            new RssSourceConfig(1, "A", "https://a/feed", true),
            new RssSourceConfig(1, "B", "https://b/feed", true),
            new RssSourceConfig(2, "C", "https://c/feed", true),
        });

        Assert.Equal(new[] { "A", "B", "C" }, result.Select(r => r.Name));
        Assert.Equal(1, result[0].Id);
        Assert.NotEqual(1, result[1].Id);
        Assert.NotEqual(2, result[1].Id);
        Assert.Equal(2, result[2].Id);
    }
}