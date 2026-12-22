#nullable enable
using System;
using System.Globalization;
using System.IO;
using StarMark.Abstractions.Updates;
using StarMark.Core.Updates;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 启动侧的“安装目录之外”边界：落点与安装目录重合（或落在其子目录）必须拒绝，
/// 不能因为前缀比较漏掉相等这一格，就把安装树当旧副本递归删掉再塞进更新器。
/// </summary>
public sealed class UpdaterLauncherInstallBoundaryTests
{
    [Fact]
    public void HomeEqualInstallDir_IsRejectedWithoutWipingInstallTree()
    {
        var root = Path.Combine(Path.GetTempPath(), "StarMarkUpdaterBoundary", Guid.NewGuid().ToString("N"));
        var pid = Environment.ProcessId;
        var homes = Path.Combine(root, "homes");
        var install = Path.Combine(homes, pid.ToString(CultureInfo.InvariantCulture));
        var staged = Path.Combine(root, "payload.new");
        var source = Path.Combine(root, "runner");
        var marker = Path.Combine(install, "keep.txt");
        var started = false;
        try
        {
            Directory.CreateDirectory(install);
            Directory.CreateDirectory(staged);
            Directory.CreateDirectory(source);
            File.WriteAllText(marker, "original");
            File.WriteAllText(Path.Combine(source, UpdaterPaths.UpdaterExeName), "exe");
            var request = new UpdaterRequest(pid, staged, install);

            var result = UpdaterLauncher.PrepareAndStart(request, new UpdaterLauncher.Options
            {
                StartRunner = (_, _) => started = true,
                RunnerSourceOverride = source,
                RunnerHomeOverride = homes,
                Attempts = 1,
                RetryDelay = TimeSpan.Zero,
            });

            Assert.Equal(LaunchStatus.NotStarted, result.Status);
            Assert.False(started);
            Assert.True(File.Exists(marker), "安装树在拒绝之前被动过");
        }
        finally
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
            catch (IOException) { /* 测试尾巴，不因为它把结论改掉 */ }
        }
    }
}