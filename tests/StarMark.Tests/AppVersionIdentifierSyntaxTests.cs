#nullable enable
using System;
using System.Text;
using StarMark.Abstractions.Updates;
using StarMark.Core.Updates;
using Xunit;

namespace StarMark.Tests;

public sealed class AppVersionIdentifierSyntaxTests
{
    [Fact]
    public void MalformedPreAndBuildIdentifiersAreRejected()
    {
        var bad = new[]
        {
            "1.2.3-../../outside",
            "1.2.3-beta..1",
            "1.2.3-beta.",
            "1.2.3-.beta",
            "1.2.3-beta/1",
            "1.2.3+../../outside",
            "1.2.3+build+again",
            "1.2.3+build..1",
            "1.2.3+build.",
        };
        Assert.All(bad, text => Assert.False(AppVersion.TryParse(text, out _), text));

        var good = new[]
        {
            "1.2.3-beta-1.2",
            "1.2.3-rc.1-2+build.7-8",
            "1.2.3+build-7",
        };
        Assert.All(good, text => Assert.True(AppVersion.TryParse(text, out _), text));

        var bytes = UpdateManifestCodec.Write(new ReleaseManifest(
            UpdateAssets.SupportedSchema,
            "1.2.3",
            "StarMark-1.2.3-win-x64.zip",
            new string('a', 64),
            100,
            new[] { new ReleaseManifestFile(UpdateAssets.EntryExeName, new string('b', 64), 50) },
            null));
        var json = Encoding.UTF8.GetString(bytes);
        var malicious = Encoding.UTF8.GetBytes(
            json.Replace("\"1.2.3\"", "\"1.2.3-../../outside\"", StringComparison.Ordinal));
        Assert.False(UpdateManifestCodec.TryRead(malicious, out _, out var reject));
        Assert.Equal(ManifestRejectKind.Unreadable, reject.Kind);
    }
}