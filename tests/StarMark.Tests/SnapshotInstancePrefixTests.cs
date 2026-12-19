#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;
using StarMark.Data;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 实例快照读写按 <c>instanceId + "|"</c> 精确圈定本实例（IItemRepository 契约）。
/// 旧实现把 instanceId 直接拼进 LIKE 模式，未转义 <c>%</c>/<c>_</c>/<c>\</c>：
/// 读会把兄弟实例行一起捞出来，整实例替换更会把兄弟实例的条目一起删掉。
/// </summary>
public sealed class SnapshotInstancePrefixTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"starmark_snapshot_prefix_{Guid.NewGuid():N}.db");
    private readonly ItemRepository _repo;

    public SnapshotInstancePrefixTests()
    {
        var factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(factory).EnsureSchema();
        _repo = new ItemRepository(factory);
    }

    public void Dispose()
    {
        try { SqliteConnection.ClearAllPools(); } catch { }
        foreach (var p in new[] { _dbPath, _dbPath + "-wal", _dbPath + "-shm" })
            try { if (File.Exists(p)) File.Delete(p); } catch { }
    }

    private Task AddAsync(string instanceId, long localId, string title)
        => _repo.UpsertLocalItemAsync(new Item
        {
            Type = ItemType.Todo,
            Source = ItemSources.Local,
            SourceId = LocalItemState.EncodeSourceId(instanceId, localId),
            Title = title,
        }, CancellationToken.None);

    [Fact]
    public async Task WildcardCharsInInstanceId_DoNotLeakOrDeleteSiblingInstance()
    {
        await AddAsync("a_b", 1, "本实例旧条");
        await AddAsync("axb", 1, "兄弟实例下划线");
        await AddAsync("p%q", 1, "本实例百分号");
        await AddAsync("pZZq", 1, "兄弟实例百分号");

        // 读：InstanceId 中的 '_'、'%' 必须按字面匹配，不能把兄弟实例的行一并捞出来。
        var under = await _repo.GetLocalItemsForInstanceAsync("a_b", CancellationToken.None);
        Assert.Equal("本实例旧条", Assert.Single(under).Title);
        var percent = await _repo.GetLocalItemsForInstanceAsync("p%q", CancellationToken.None);
        Assert.Equal("本实例百分号", Assert.Single(percent).Title);

        // 整实例替换："a_b" 只删自己的行，不能因 LIKE 通配把 "axb" 的行连带删掉。
        await _repo.ReplaceLocalItemsForInstanceAsync("a_b", new List<Item>
        {
            new()
            {
                Type = ItemType.Todo,
                Source = ItemSources.Local,
                SourceId = LocalItemState.EncodeSourceId("a_b", 2),
                Title = "本实例新条",
            },
        }, CancellationToken.None);

        Assert.Equal("本实例新条", Assert.Single(await _repo.GetLocalItemsForInstanceAsync("a_b", CancellationToken.None)).Title);
        Assert.Equal("兄弟实例下划线", Assert.Single(await _repo.GetLocalItemsForInstanceAsync("axb", CancellationToken.None)).Title);
    }
}