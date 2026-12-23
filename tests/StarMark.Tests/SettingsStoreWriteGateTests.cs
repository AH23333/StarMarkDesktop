#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 设置写盘闸门：多个 <c>SettingsStore</c> 实例各自 new、共用同一颗 <c>settings.json.tmp</c>；
/// 只靠实例级 <c>_cacheGate</c> 挡不住并发写，首开设置页时真机日志出现过
/// “settings.json.tmp is being used by another process”。这里钉住进程级 <c>_fileGate</c>
/// 同时包住 WriteAllText 与 Move，防止以后重构把锁弄丢。
/// </summary>
public sealed class SettingsStoreWriteGateTests
{
    [Fact]
    public void SettingsWritesAreSerializedAcrossStoreInstances()
    {
        var code = SourceGate.Code(SourceGate.ReadRepoFile("src/StarMark.UI/Helpers/SettingsStore.cs"));
        Assert.Contains("private static readonly object _fileGate", code, StringComparison.Ordinal);
        var body = SourceGate.MethodBody(code, "private void SaveCore(SettingsData data)");
        var lockAt = body.IndexOf("lock (_fileGate)", StringComparison.Ordinal);
        var writeAt = body.IndexOf("File.WriteAllText", StringComparison.Ordinal);
        var moveAt = body.IndexOf("File.Move", StringComparison.Ordinal);
        Assert.True(lockAt >= 0, "SaveCore 必须在进程级 _fileGate 里写盘");
        Assert.True(writeAt > lockAt, "File.WriteAllText 必须在 _fileGate 锁内");
        Assert.True(moveAt > writeAt, "File.Move 必须在 _fileGate 锁内且排在 WriteAllText 之后");
    }
}