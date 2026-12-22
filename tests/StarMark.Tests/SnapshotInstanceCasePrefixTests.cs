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
/// 实例前缀读写必须区分 ASCII 大小写：SQLite LIKE 默认不区分，会让 "Ab" 读出或删掉 "ab" 的兄弟行。
/// </summary>
public sealed class SnapshotInstanceCasePrefixTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"starmark_snapshot_prefix_{Guid.NewGuid():N}.db");
    private readonly ItemRepository _repo;

    public SnapshotInstanceCasePrefixTests()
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
    public async Task CaseVariantInstanceIds_DoNotLeakOrDeleteSiblingInstance()
    {
        await AddAsync("Ab", 1, "大写实例");
        await AddAsync("ab", 1, "小写实例");

        Assert.Equal("大写实例", Assert.Single(await _repo.GetLocalItemsForInstanceAsync("Ab", CancellationToken.None)).Title);
        Assert.Equal("小写实例", Assert.Single(await _repo.GetLocalItemsForInstanceAsync("ab", CancellationToken.None)).Title);

        await _repo.ReplaceLocalItemsForInstanceAsync("Ab", new List<Item>
        {
            new()
            {
                Type = ItemType.Todo,
                Source = ItemSources.Local,
                SourceId = LocalItemState.EncodeSourceId("Ab", 2),
                Title = "大写实例新条",
            },
        }, CancellationToken.None);

        Assert.Equal("大写实例新条", Assert.Single(await _repo.GetLocalItemsForInstanceAsync("Ab", CancellationToken.None)).Title);
        Assert.Equal("小写实例", Assert.Single(await _repo.GetLocalItemsForInstanceAsync("ab", CancellationToken.None)).Title);
    }
}