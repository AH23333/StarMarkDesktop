#nullable enable
using Xunit;
using StarMark.Abstractions;
using StarMark.Integrations.Everything;

namespace StarMark.Tests;

/// <summary>
/// Everything CLI CSV 解析单元测试（EverythingInterop.ParseCsvLine，internal，经 InternalsVisibleTo 暴露）。
/// CSV 格式：name,path[,size][,date_modified]，以逗号分隔。
/// </summary>
public sealed class EverythingCsvParseTests
{
    private static readonly EverythingInterop.RequestFlags Flags =
        EverythingInterop.RequestFlags.FileName | EverythingInterop.RequestFlags.Path |
        EverythingInterop.RequestFlags.Size | EverythingInterop.RequestFlags.DateModified;

    [Fact]
    public void ParseCsvLine_NamePathSizeDate()
    {
        var item = EverythingInterop.ParseCsvLine("readme.md,C:\\Data\\demo,1024,2024-05-01 12:00:00", Flags);
        Assert.NotNull(item);
        Assert.Equal(ItemType.File, item!.Type);
        Assert.Equal("readme.md", item.Title);
        Assert.Equal("C:\\Data\\demo", item.Subtitle);
        Assert.Equal(1024, item.FileSize);
        Assert.Equal("file://C:/Data/demo/readme.md", item.Uri);
    }

    [Fact]
    public void ParseCsvLine_QuotedFilenameWithComma()
    {
        var item = EverythingInterop.ParseCsvLine("\"my, file.txt\",C:\\Data,0", Flags);
        Assert.NotNull(item);
        Assert.Equal("my, file.txt", item!.Title);
        Assert.Equal("C:\\Data", item.Subtitle);
        Assert.Equal("file://C:/Data/my, file.txt", item.Uri);
    }

    [Fact]
    public void ParseCsvLine_QuotesAreStrippedFromField()
    {
        var item = EverythingInterop.ParseCsvLine("\"a simple name\",C:\\Data,0", Flags);
        Assert.NotNull(item);
        Assert.Equal("a simple name", item!.Title);
    }

    [Fact]
    public void ParseCsvLine_PathAndNameCombined()
    {
        var item = EverythingInterop.ParseCsvLine("report.pdf,D:\\Docs,0", Flags);
        Assert.NotNull(item);
        Assert.Equal("file://D:/Docs/report.pdf", item!.Uri);
    }

    [Fact]
    public void ParseCsvLine_WithoutSizeFlag_LeavesSizeNull()
    {
        var flags = EverythingInterop.RequestFlags.FileName | EverythingInterop.RequestFlags.Path;
        var item = EverythingInterop.ParseCsvLine("a.txt,C:\\x", flags);
        Assert.NotNull(item);
        Assert.Null(item!.FileSize);
    }

    [Fact]
    public void ParseCsvLine_DateParsesToUnixSeconds()
    {
        var localDt = DateTime.Parse("2024-05-01 12:00:00");
        var expected = new DateTimeOffset(localDt).ToUniversalTime().ToUnixTimeSeconds();

        var item = EverythingInterop.ParseCsvLine("x.exe,C:\\x,0,2024-05-01 12:00:00", Flags);
        Assert.NotNull(item);
        Assert.Equal(expected, item!.CreatedAt);
        Assert.Equal(expected, item.UpdatedAt);
    }

    [Fact]
    public void ParseCsvLine_EmptyLine_ReturnsNull()
    {
        Assert.Null(EverythingInterop.ParseCsvLine("", Flags));
    }

    // ---- 片425：日期列的两把尺与一个出声的兜底（此前垃圾日期静默回落「现在」）----

    [Fact]
    public void ParseCsvLine_GarbageDate_FallsBackToImportMoment()
    {
        // 两把尺（本机文化＋Invariant）都解不动 ⇒ 按导入时刻落 CreatedAt/UpdatedAt，
        // 并落一行 Warn——「日期错」与「没日期」在日志里分得清。⛔ 硬解成 1970 年代的假时刻。
        var before = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var item = EverythingInterop.ParseCsvLine("x.exe,C:\\x,0,garbage-date", Flags);
        Assert.NotNull(item);
        Assert.InRange(item!.CreatedAt, before, long.MaxValue);
        Assert.InRange(item.UpdatedAt, before, long.MaxValue);
    }

    [Fact]
    public void ParseCsvLine_IsoDateWithTAndZ_ParsesToUtcUnixSeconds()
    {
        // Everything 的 date_format 配成 ISO 那一支（带 T/Z 的机器形状）：按 UTC 落 Unix 秒，
        // 读数与机器时区无关（Z 结尾＝Kind.Utc，ToUniversalTime 无操作）。
        var item = EverythingInterop.ParseCsvLine("y.exe,C:\\y,0,2024-05-01T12:00:00Z", Flags);
        Assert.NotNull(item);
        Assert.Equal(1714564800L, item!.CreatedAt);   // 2024-05-01T12:00:00Z
        Assert.Equal(1714564800L, item.UpdatedAt);
    }
}