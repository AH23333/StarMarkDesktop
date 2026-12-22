#nullable enable
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading.Tasks;
using StarMark.Abstractions.Updates;
using StarMark.Core.Updates;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 暂存层的目录名兜底：就算可信判决里的版本串绕过了清单编解码（例如旧版本或手造判决），
/// 也不许把 <c>manifest.Version</c> 原样拼进暂存根去创建／递归删除根外目录。
/// </summary>
public sealed class UpdateStagingVersionSegmentTests
{
    [Fact]
    public async Task UnsafeVersionSegment_IsRejectedBeforeTouchingDisk()
    {
        var root = Path.Combine(Path.GetTempPath(), "StarMarkStagingGuard", Guid.NewGuid().ToString("N"));
        var stagingRoot = Path.Combine(root, "stage");
        var zipPath = Path.Combine(root, "payload.zip");
        var escape = Path.Combine(root, "escape.new");
        Directory.CreateDirectory(stagingRoot);
        try
        {
            var payload = new byte[] { 7, 31, 63 };
            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                using var stream = archive.CreateEntry(UpdateAssets.EntryExeName).Open();
                await stream.WriteAsync(payload);
            }
            var body = await File.ReadAllBytesAsync(zipPath);
            var bodyHash = UpdateHashHex.ToHex(SHA256.HashData(body));
            var manifest = new ReleaseManifest(
                UpdateAssets.SupportedSchema,
                "../escape",
                Path.GetFileName(zipPath),
                bodyHash,
                body.LongLength,
                new[] { new ReleaseManifestFile(UpdateAssets.EntryExeName,
                    UpdateHashHex.ToHex(SHA256.HashData(payload)), payload.LongLength) });
            var package = new FetchedPackage(Array.Empty<byte>(), Array.Empty<byte>(), zipPath, bodyHash, body.LongLength);
            var verdict = new UpdateIntegrity.Result(UpdateIntegrity.Outcome.Trusted, manifest);

            var result = await UpdateStaging.PrepareAsync(verdict, package, stagingRoot);

            Assert.Equal(StageStatus.DiskWriteFailed, result.Status);
            Assert.False(result.IsStaged);
            Assert.False(Directory.Exists(escape));
        }
        finally
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
            catch (IOException) { /* 测试尾巴，不因为它把结论改掉 */ }
        }
    }
}