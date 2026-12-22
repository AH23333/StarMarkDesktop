#nullable enable
using System;
using System.Collections.Generic;
using StarMark.Abstractions;
using StarMark.Core.Insights;
using Xunit;

namespace StarMark.Tests;

public sealed class InsightsSingleClockTests
{
    [Fact]
    public void OneReportSamplesInjectedClockOnce_SoTrendAndCutoffsShareOneNow()
    {
        var first = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        var second = first.AddDays(1);
        var calls = 0;
        DateTimeOffset Clock() => calls++ == 0 ? first : second;

        var item = new Item
        {
            Id = 0,
            Type = ItemType.Bookmark,
            Source = "test",
            SourceId = "id-single-clock",
            Title = "single clock item",
            Uri = "https://example.com/a",
            CreatedAt = first.ToUnixTimeSeconds(),
            UpdatedAt = first.ToUnixTimeSeconds(),
            Tags = new List<string> { "t" },
        };

        var report = InsightsService.BuildHealthReport(new List<Item> { item }, days: 1, now: Clock);

        Assert.Equal(1, calls);
        Assert.Single(report.NewTrend);
        Assert.Equal(1, report.NewTrend[0].Count);
    }
}