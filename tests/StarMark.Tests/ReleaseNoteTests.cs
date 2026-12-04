#nullable enable
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片375·P-329 ㉙「版本锚定笔记」・引擎刀的真库行为：<c>release_notes</c> 读写面
/// （业务键 (item_id, tag) 幂等・清单序・删除幂等答案）＋基线 tag 读（预填候选的诚实空）
/// ＋<c>schema v18</c> 建表与版本号。仓储走真 SQLite temp 库（同 <c>IssueBookmarkTests</c> 形）。
/// </summary>
public sealed class ReleaseNoteTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public ReleaseNoteTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_releasenote_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    private static ReleaseNote Note(long itemId, string tag, string text, long updatedAt)
        => new() { ItemId = itemId, Tag = tag, Note = text, UpdatedAt = updatedAt };

    // ============================================================
    // 节 A・release_notes 读写面（业务键幂等・清单序・删除）
    // ============================================================

    [Fact]
    public async Task Upsert_FirstPin_ListsItBack()
    {
        await _repo.UpsertReleaseNoteAsync(Note(7, "v2.0", "架构值得学", 1000), CancellationToken.None);

        var rows = await _repo.GetReleaseNotesAsync(7, CancellationToken.None);
        var row = Assert.Single(rows);
        Assert.Equal("v2.0", row.Tag);
        Assert.Equal("架构值得学", row.Note);
        Assert.Equal(1000, row.UpdatedAt);
    }

    [Fact]
    public async Task Upsert_RepinSameTag_UpdatesNoteAndUpdatedAt_StillOneRow()
    {
        // 用户手写数据没有首见语义：重钉＝更新（note/updated_at 刷新），不是另起一行。
        await _repo.UpsertReleaseNoteAsync(Note(7, "v2.0", "架构值得学", 1000), CancellationToken.None);
        await _repo.UpsertReleaseNoteAsync(Note(7, "v2.0", "架构值得学，迁移指南也值得读", 2000), CancellationToken.None);

        var rows = await _repo.GetReleaseNotesAsync(7, CancellationToken.None);
        var row = Assert.Single(rows);
        Assert.Equal("架构值得学，迁移指南也值得读", row.Note);
        Assert.Equal(2000, row.UpdatedAt);
    }

    [Fact]
    public async Task Upsert_DifferentTagsCoexist_SameItem()
    {
        // v2.0 的笔记在基线轮到 v3.0 之后还得在——不同版本各钉各的，互不覆盖。
        await _repo.UpsertReleaseNoteAsync(Note(7, "v2.0", "架构值得学", 1000), CancellationToken.None);
        await _repo.UpsertReleaseNoteAsync(Note(7, "v3.0", "重写了调度器", 2000), CancellationToken.None);

        Assert.Equal(2, (await _repo.GetReleaseNotesAsync(7, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task Get_OrdersByUpdatedAtDesc_ThenTagAscForDeterminism()
    {
        await _repo.UpsertReleaseNoteAsync(Note(7, "v3.0", "新", 3000), CancellationToken.None);
        await _repo.UpsertReleaseNoteAsync(Note(7, "v1.0", "旧", 2000), CancellationToken.None);
        await _repo.UpsertReleaseNoteAsync(Note(7, "v2.0", "中", 2000), CancellationToken.None);

        var rows = await _repo.GetReleaseNotesAsync(7, CancellationToken.None);
        // 最近动的在最前（用户回来看自己刚写的那条不用翻）；同一拍钉的按 tag 兜底（ASC：v1.0 在
        // v2.0 前——确定性，不赌 SQLite 的存取顺序）。
        Assert.Equal(new[] { "v3.0", "v1.0", "v2.0" }, System.Linq.Enumerable.Select(rows, r => r.Tag));
    }

    [Fact]
    public async Task Get_EmptyForUnknownItem()
    {
        Assert.Empty(await _repo.GetReleaseNotesAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task Remove_ReallyDeletes_ThenIdempotentFalse()
    {
        await _repo.UpsertReleaseNoteAsync(Note(7, "v2.0", "架构值得学", 1000), CancellationToken.None);

        Assert.True(await _repo.RemoveReleaseNoteAsync(7, "v2.0", CancellationToken.None));
        Assert.False(await _repo.RemoveReleaseNoteAsync(7, "v2.0", CancellationToken.None), "没钉过就删＝false（幂等答案）");
        Assert.Empty(await _repo.GetReleaseNotesAsync(7, CancellationToken.None));
    }

    [Fact]
    public async Task Upsert_OnUnknownItemId_Succeeds_NoForeignKey()
    {
        // 无外键是这族表的口径（墓碑/基线/收藏同族）：残留行无害——读侧按活条目查不见。
        await _repo.UpsertReleaseNoteAsync(Note(12345, "v2.0", "孤儿行", 1000), CancellationToken.None);
        Assert.Single(await _repo.GetReleaseNotesAsync(12345, CancellationToken.None));
    }

    // ============================================================
    // 节 B・基线 tag 读（版本输入框的预填候选・诚实空）
    // ============================================================

    [Fact]
    public async Task BaselineTag_NullWhenNeverChecked()
    {
        // 没查过（基线无行）＝没有可预填的候选，不拿猜测值硬凑。
        Assert.Null(await _repo.GetReleaseBaselineTagAsync(7, CancellationToken.None));
    }

    [Fact]
    public async Task BaselineTag_EmptyStringWhenCheckedNoRelease_StillNull()
    {
        // tag=''＝查过但当时没有 release（基线既有语义）——没有可预填的候选，照样 null。
        await _repo.SetReleaseBaselineAsync(7, "", null, null, 1000, null, CancellationToken.None);
        Assert.Null(await _repo.GetReleaseBaselineTagAsync(7, CancellationToken.None));
    }

    [Fact]
    public async Task BaselineTag_ValueWhenChecked()
    {
        await _repo.SetReleaseBaselineAsync(7, "v3.1", "latest", "2026-01-01T00:00:00Z", 1000, "\"etag\"", CancellationToken.None);
        Assert.Equal("v3.1", await _repo.GetReleaseBaselineTagAsync(7, CancellationToken.None));
    }

    // ============================================================
    // 节 C・schema v18：建表与版本号
    // ============================================================

    [Fact]
    public async Task Schema_V18TableBirthsAndVersionNumberAdvances()
    {
        // 新库随 Schema.sql 出生即带 release_notes；schema_version 推进到 18
        // （CurrentVersion 是迁移链的公开口径——之前没有门钉它，这里补上：少写一步 v18 就红了）。
        using var conn = _factory.Open();
        using var table = conn.CreateCommand();
        table.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'release_notes';";
        Assert.Equal(1L, Convert.ToInt64(await table.ExecuteScalarAsync()));

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM sync_state WHERE key = 'schema_version';";
        // 片381·P-335 起 CurrentVersion＝19（star_readme_snapshots・㉖「离线快照资料馆」的表）——
        // 这颗钉子钉的是「新库出生时的 schema_version 必须等于迁移链的 CurrentVersion」，
        // 货币值随发版走（v18 的建表断言上一行不动）。
        Assert.Equal("19", (await cmd.ExecuteScalarAsync())?.ToString());
    }
}
