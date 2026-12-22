#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Integrations.Bookmarks;
using Xunit;

namespace StarMark.Tests;

public sealed class BrowserBookmarksSourceDefaultCaseTests : IDisposable
{
    private readonly List<string> _roots = new();

    public void Dispose()
    {
        foreach (var root in _roots)
            try { Directory.Delete(root, recursive: true); } catch { }
    }

    private string WriteProfile(string profileDir, string json)
    {
        var root = Path.Combine(Path.GetTempPath(), "starmark-case-" + Guid.NewGuid().ToString("N"));
        var dir = Path.Combine(root, "User Data", profileDir);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "Bookmarks");
        File.WriteAllText(path, json);
        _roots.Add(root);
        return path;
    }

    private const string DefaultJson =
        @"{""roots"":{""bookmark_bar"":{""type"":""folder"",""name"":""Bar"",""children"":[" +
        @"{""type"":""url"",""name"":""GitHub"",""url"":""https://github.com/""}]}}}";

    private const string SecondJson =
        @"{""roots"":{""bookmark_bar"":{""type"":""folder"",""name"":""Bar"",""children"":[" +
        @"{""type"":""url"",""name"":""Work"",""url"":""https://work.example/intranet""}]}}}";

    [Fact]
    public async Task LowercaseDefaultFolder_StillDiscoversSiblingProfiles()
    {
        var defaultPath = WriteProfile("default", DefaultJson);
        var userData = Path.GetDirectoryName(Path.GetDirectoryName(defaultPath))!;
        var secondDir = Path.Combine(userData, "Profile 1");
        Directory.CreateDirectory(secondDir);
        File.WriteAllText(Path.Combine(secondDir, "Bookmarks"), SecondJson);

        var items = (await new EdgeBookmarksSource(defaultPath)
            .FetchAsync(new SyncContext(), CancellationToken.None)).Items;

        Assert.Equal(2, items.Count);
        Assert.Contains(items, i => i.Uri == "https://work.example/intranet");
    }
}