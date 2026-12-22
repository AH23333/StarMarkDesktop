#nullable enable
using System;
using System.Text;
using StarMark.Abstractions.Updates;
using StarMark.Core.Updates;
using Xunit;

namespace StarMark.Tests;

public sealed class UpdateManifestGeneratedAtOffsetTests
{
    [Fact]
    public void NonZeroOffsetGeneratedAt_IsRejectedAsNotUtc()
    {
        var when = new DateTimeOffset(2026, 10, 4, 5, 6, 7, TimeSpan.Zero);
        var bytes = UpdateManifestCodec.Write(new ReleaseManifest(
            UpdateAssets.SupportedSchema,
            "1.2.3",
            "StarMark-1.2.3-win-x64.zip",
            new string('a', 64),
            100,
            new[] { new ReleaseManifestFile(UpdateAssets.EntryExeName, new string('b', 64), 50) },
            when));

        Assert.True(UpdateManifestCodec.TryRead(bytes, out _, out _));

        var json = Encoding.UTF8.GetString(bytes);
        Assert.Contains("\\u002B00:00", json, StringComparison.Ordinal);
        var shifted = Encoding.UTF8.GetBytes(
            json.Replace("\\u002B00:00", "+08:00", StringComparison.Ordinal));
        Assert.False(UpdateManifestCodec.TryRead(shifted, out var manifest, out var reject));
        Assert.Null(manifest);
        Assert.Equal(ManifestRejectKind.FieldRejected, reject.Kind);
    }
}