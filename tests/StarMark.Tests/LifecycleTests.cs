#nullable enable
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Abstractions.Backup;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片371·P-327（㉚「生命周期状态机」第一刀）的真库行为：lifecycle 列（v17）写面白名单收口、
/// 同步 upsert 不冲（用户状态口径同 hidden/pinned）、水合 22 号位防御式读、
/// 备份用户状态通道往返（UpsertOne 合并臂不带它——全量条目导出导不回这颗，只有 UserStateRecord 能带）。
/// </summary>
public sealed class LifecycleTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public LifecycleTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_lifecycle_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    private static Item StarRow(long repoId, string title)
        => new()
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = $"repo-{repoId}",
            Title = title,
            Subtitle = title,
            Uri = $"https://github.com/owner/repo-{repoId}",
            CreatedAt = 1,
            UpdatedAt = 500,
            SyncedAt = 1,
        };

    private object? Scalar(string sql)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }

    [Fact]
    public async Task SetLifecycle_ValidValue_WritesColumn_AndLeavesUpdatedAtAlone()
    {
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha") }, CancellationToken.None);

        var hit = await _repo.SetLifecycleAsync(1, LifecycleState.Using, CancellationToken.None);

        Assert.True(hit);                                                                    // 行在＝真改到
        Assert.Equal(LifecycleState.Using, Scalar("SELECT lifecycle FROM items WHERE id = 1;"));
        Assert.Equal(500L, Scalar("SELECT updated_at FROM items WHERE id = 1;"));            // 「内容变过」不许被「我改了标注」搅动
    }

    [Fact]
    public async Task SetLifecycle_ValueOutsideWhitelist_ClearsToNull()
    {
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha") }, CancellationToken.None);
        await _repo.SetLifecycleAsync(1, LifecycleState.Studied, CancellationToken.None);

        // 白名单外＝清 NULL（清态与非法值同臂：未知值＝没标过，防脏值入库后徽标/过滤两头指鹿为马）。
        var hit = await _repo.SetLifecycleAsync(1, "zombie", CancellationToken.None);

        Assert.True(hit);
        Assert.Equal(System.DBNull.Value, Scalar("SELECT lifecycle FROM items WHERE id = 1;"));
    }

    [Fact]
    public async Task SetLifecycle_NullClears_AndMissingRowReturnsFalse()
    {
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha") }, CancellationToken.None);
        await _repo.SetLifecycleAsync(1, LifecycleState.Archived, CancellationToken.None);

        var cleared = await _repo.SetLifecycleAsync(1, null, CancellationToken.None);
        Assert.True(cleared);
        Assert.Equal(System.DBNull.Value, Scalar("SELECT lifecycle FROM items WHERE id = 1;"));

        // 行刚被同步删掉：false＝调用方据此别给假反馈（P-40「点了一下没反应」防线）。
        Assert.False(await _repo.SetLifecycleAsync(999999, LifecycleState.Using, CancellationToken.None));
    }

    [Fact]
    public async Task UpsertSync_DoesNotTouchLifecycleColumn()
    {
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha") }, CancellationToken.None);
        await _repo.SetLifecycleAsync(1, LifecycleState.Dropped, CancellationToken.None);

        // 同步冲突臂整写（upsert）：lifecycle 是用户状态，同步不碰——标过的不被冲掉。
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha-renamed") }, CancellationToken.None);

        Assert.Equal(LifecycleState.Dropped, Scalar("SELECT lifecycle FROM items WHERE id = 1;"));
    }

    [Fact]
    public async Task Hydration_Position22_CarriesLifecycleThroughReadPaths()
    {
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha") }, CancellationToken.None);
        await _repo.SetLifecycleAsync(1, LifecycleState.Studied, CancellationToken.None);

        var byId = await _repo.GetByIdAsync(1, CancellationToken.None);
        Assert.Equal(LifecycleState.Studied, byId?.Lifecycle);                     // GetById 渲染 SELECT 带 22 号位

        var browsed = await _repo.GetAllAsync(new BrowseFilter(), CancellationToken.None);
        Assert.Equal(LifecycleState.Studied, browsed.Single(r => r.Id == 1).Lifecycle);   // 浏览腿同带

        var searched = await _repo.SearchAsync("alpha", new SearchFilter(), CancellationToken.None);
        Assert.Equal(LifecycleState.Studied, searched.Items.Single(r => r.Id == 1).Lifecycle);   // 搜索腿同带
    }

    [Fact]
    public async Task BackupUserStateChannel_RoundTripsLifecycle()
    {
        await _repo.UpsertAsync(new[] { StarRow(1, "alpha") }, CancellationToken.None);
        await _repo.SetLifecycleAsync(1, LifecycleState.Using, CancellationToken.None);

        // 导出：lifecycle 非 NULL 的行进用户状态通道（hidden/pinned/notes 同族——UpsertOne 合并臂不带它）。
        // 没标过的行不进 WHERE（导出只带「有用户状态可丢」的行）。
        var backup = new BackupRepository(_factory);
        var states = await backup.ExportUserStateAsync(CancellationToken.None);
        var row = System.Linq.Enumerable.Single(states);
        Assert.Equal("repo-1", row.SourceId);
        Assert.Equal(LifecycleState.Using, row.Lifecycle);

        // 改库后恢复：UPDATE 把 lifecycle 写回——用户标注丢了能靠备份找回。
        await _repo.SetLifecycleAsync(1, null, CancellationToken.None);
        var hit = await backup.ImportUserStateAsync(states, CancellationToken.None);
        Assert.Equal(1L, hit);
        Assert.Equal(LifecycleState.Using, Scalar("SELECT lifecycle FROM items WHERE id = 1;"));
    }
}
