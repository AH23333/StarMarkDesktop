#nullable enable
using System;
using System.IO;
using StarMark.Integrations.GitHub;
using Xunit;

namespace StarMark.Tests;

public sealed class GitHubOptionsRelativePathTests
{
    [Fact]
    public void Save_BareRelativeFileName_UsesCurrentDirectory()
    {
        var name = $"starmark_github_options_{Guid.NewGuid():N}.json";
        var full = Path.Combine(Environment.CurrentDirectory, name);
        try
        {
            var options = new GitHubOptions { Username = "relative-test" };

            options.Save(name);

            Assert.True(File.Exists(full));
            var loaded = GitHubOptions.Load(name);
            Assert.Equal("relative-test", loaded.Username);
        }
        finally
        {
            foreach (var path in new[] { full, full + ".tmp" })
                if (File.Exists(path)) File.Delete(path);
        }
    }
}