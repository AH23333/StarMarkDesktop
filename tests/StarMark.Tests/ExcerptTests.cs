#nullable enable
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片384·P-336 ㉗「摘抄关联」・引擎刀的真库行为：<c>item_excerpts</c> 读写面（多段共存・
/// id 降序・双键删除幂等・id 不复用）＋<c>schema v20</c> 建表与版本号。仓储走真 SQLite
/// temp 库（同 <c>ReleaseNoteTests</c> 形）。
/// </summary>
public sealed class ExcerptTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public ExcerptTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_excerpt_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    // ============================================================
    // 节 A・item_excerpts 读写面（多段共存・清单序・双键删除・id 不复用）
    // ============================================================

    [Fact]
    public async Task Add_AndGetBack_RoundTrips()
    {
        var id = await _repo.AddItemExcerptAsync(7, "SELECT id FROM items;", 1000, CancellationToken.None);

        var rows = await _repo.GetItemExcerptsAsync(7, CancellationToken.None);
        var row = Assert.Single(rows);
        Assert.Equal(id, row.Id);
        Assert.Equal(7, row.ItemId);
        Assert.Equal("SELECT id FROM items;", row.Content);
        Assert.Equal(1000, row.CreatedAt);
    }

    [Fact]
    public async Task Get_OrdersByIdDesc_NewestFirst()
    {
        await _repo.AddItemExcerptAsync(7, "第一段", 1000, CancellationToken.None);
        await _repo.AddItemExcerptAsync(7, "第二段", 2000, CancellationToken.None);
        await _repo.AddItemExcerptAsync(7, "第三段", 3000, CancellationToken.None);

        var rows = await _repo.GetItemExcerptsAsync(7, CancellationToken.None);
        // 新挂的在前（用户回来翻自己刚贴的那段不用翻到底）——序靠 id（挂入顺序），
        // 不靠 created_at（调用方传的钟，同拍不该打乱序）。
        Assert.Equal(new[] { "第三段", "第二段", "第一段" }, System.Linq.Enumerable.Select(rows, r => r.Content));
    }

    [Fact]
    public async Task Add_SameContentTwice_TwoRows_NoUniqueAtThisLayer()
    {
        // 无 UNIQUE 是这张表的口径：同条目几段像的就几段（重复拦截是摘抄面的判据——
        // ExcerptActions 的 existing.Any 那道；这一层只管存）。
        await _repo.AddItemExcerptAsync(7, "一样的片段", 1000, CancellationToken.None);
        await _repo.AddItemExcerptAsync(7, "一样的片段", 2000, CancellationToken.None);

        Assert.Equal(2, (await _repo.GetItemExcerptsAsync(7, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task Add_ReturnsFreshIds_NeverReused_EvenAfterDelete()
    {
        // AUTOINCREMENT：删除后 id 不复用——清单序靠 id，复用会让删过的位置看起来倒插。
        var id1 = await _repo.AddItemExcerptAsync(7, "a", 1000, CancellationToken.None);
        var id2 = await _repo.AddItemExcerptAsync(7, "b", 2000, CancellationToken.None);
        Assert.True(id2 > id1, "同条目后挂的 id 必须更大（清单「新挂的在前」靠它）");

        Assert.True(await _repo.RemoveItemExcerptAsync(7, id2, CancellationToken.None));
        var id3 = await _repo.AddItemExcerptAsync(7, "c", 3000, CancellationToken.None);
        Assert.True(id3 > id2, "删过的 id 不许复用（AUTOINCREMENT——复用会让清单看起来倒插）");
    }

    [Fact]
    public async Task Remove_UsesBothKeys_WrongItemDoesNotDelete_ThenIdempotentFalse()
    {
        var id = await _repo.AddItemExcerptAsync(7, "只属于条目 7 的片段", 1000, CancellationToken.None);

        // 双键防线：只凭 id 删会把别的条目的同名段一起带走——item_id 对不上＝false，行不动。
        Assert.False(await _repo.RemoveItemExcerptAsync(8, id, CancellationToken.None), "别人的 id 删不得");
        Assert.Single(await _repo.GetItemExcerptsAsync(7, CancellationToken.None));

        Assert.True(await _repo.RemoveItemExcerptAsync(7, id, CancellationToken.None));
        Assert.False(await _repo.RemoveItemExcerptAsync(7, id, CancellationToken.None), "没挂过就删＝false（幂等答案）");
        Assert.Empty(await _repo.GetItemExcerptsAsync(7, CancellationToken.None));
    }

    [Fact]
    public async Task Get_EmptyForUnknownItem()
    {
        Assert.Empty(await _repo.GetItemExcerptsAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task Add_OnUnknownItemId_Succeeds_NoForeignKey()
    {
        // 无外键是这族表的口径（墓碑/基线/收藏/release_notes 同族）：残留行无害——
        // 读侧按活条目查不见，id 不复用。
        await _repo.AddItemExcerptAsync(12345, "孤儿行", 1000, CancellationToken.None);
        Assert.Single(await _repo.GetItemExcerptsAsync(12345, CancellationToken.None));
    }

    // ============================================================
    // 节 B・schema v20：建表、索引与版本号
    // ============================================================

    [Fact]
    public async Task Schema_V20TableIndexBirthAndVersionNumberAdvances()
    {
        // 新库随 Schema.sql 出生即带 item_excerpts 与 (item_id, id DESC) 索引；
        // schema_version 推进到 20。
        using var conn = _factory.Open();
        using var table = conn.CreateCommand();
        table.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'item_excerpts';";
        Assert.Equal(1L, Convert.ToInt64(await table.ExecuteScalarAsync()));

        using var index = conn.CreateCommand();
        index.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'idx_item_excerpts_item';";
        Assert.Equal(1L, Convert.ToInt64(await index.ExecuteScalarAsync()));

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM sync_state WHERE key = 'schema_version';";
        // 片395·P-337 起 CurrentVersion＝22（ai_chat_turns・㉜「问答历史跨会话」的表）——
        // 这颗钉子钉的是「新库出生时的 schema_version 必须等于迁移链的 CurrentVersion」，
        // 货币值随发版走（v20 的建表/索引断言上一行不动）。
        Assert.Equal("22", (await cmd.ExecuteScalarAsync())?.ToString());
    }

    // ============================================================
    // 节 C·摘抄进 FTS（片392·P-336 余刀）：挂上即搜得到（含中文子串）、
    // 删掉即搜不到、再同步/加标签/批量打标不把摘抄 token 从索引抹掉
    // ============================================================

    private async Task<Item> UpsertBookmarkAsync(string sourceId, string title)
    {
        var item = new Item
        {
            Type = ItemType.Bookmark,
            Source = "test",
            SourceId = sourceId,
            Title = title,
            Uri = "https://example.com/" + sourceId,
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        };
        await _repo.UpsertAsync(new[] { item }, CancellationToken.None);
        return item;
    }

    [Fact]
    public async Task ExcerptEntersFts_OnAdd_CjkSubstringHits()
    {
        var item = await UpsertBookmarkAsync("c1", "标题不含关键词");
        var decoy = await UpsertBookmarkAsync("c2", "对照条目");
        await _repo.AddItemExcerptAsync(item.Id, "研究时贴的：异步取消令牌传播", 1000, CancellationToken.None);

        // 挂上即进索引：中文摘抄子串可搜（ExpandForIndex 生效），且只命中挂了摘抄的那条
        var hit = await _repo.SearchAsync("取消令牌", new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Equal(item.Id, Assert.Single(hit.Items).Id);
        Assert.NotEqual(decoy.Id, item.Id);
    }

    [Fact]
    public async Task ExcerptLeavesFts_OnRemove()
    {
        var item = await UpsertBookmarkAsync("r1", "标题");
        var id = await _repo.AddItemExcerptAsync(item.Id, "orphankiller 独有词", 1000, CancellationToken.None);

        Assert.Single((await _repo.SearchAsync("orphankiller", new SearchFilter { MaxResults = 10 }, CancellationToken.None)).Items);
        Assert.True(await _repo.RemoveItemExcerptAsync(item.Id, id, CancellationToken.None));
        Assert.Empty((await _repo.SearchAsync("orphankiller", new SearchFilter { MaxResults = 10 }, CancellationToken.None)).Items);
    }

    [Fact]
    public async Task ExcerptSurvivesResync_UpsertKeepsExcerptTokens()
    {
        // D4 同款回归：UpsertOne 的 search_text 是整写——不带既有摘抄的话每轮同步
        // 把摘抄 token 从索引抹掉，而摘抄没有自愈臂（手动/书签条目不同步，抹了永不回来）。
        var item = await UpsertBookmarkAsync("u1", "初版标题");
        await _repo.AddItemExcerptAsync(item.Id, "resyncproof 独有词", 1000, CancellationToken.None);

        var synced = new Item
        {
            Type = ItemType.Bookmark,
            Source = "test",
            SourceId = "u1",
            Title = "二版标题",
            Uri = "https://example.com/u1",
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        };
        await _repo.UpsertAsync(new[] { synced }, CancellationToken.None);

        var hit = await _repo.SearchAsync("resyncproof", new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Equal(item.Id, Assert.Single(hit.Items).Id);
    }

    [Fact]
    public async Task ExcerptSurvivesTagAndNoteEdits_RebuildKeepsExcerptTokens()
    {
        // 单行重建（RebuildSearchTextAsync→WriteSearchTextAsync）被加标签/改笔记共用——
        // 片392 起摘抄段在 WriteSearchTextAsync 内部自读，任何走重建的路径都不许抹掉它。
        var item = await UpsertBookmarkAsync("t1", "标题");
        await _repo.AddItemExcerptAsync(item.Id, "tagaddproof 独有词", 1000, CancellationToken.None);

        await _repo.AddTagAsync(item.Id, "新标签", CancellationToken.None);
        Assert.Single((await _repo.SearchAsync("tagaddproof", new SearchFilter { MaxResults = 10 }, CancellationToken.None)).Items);

        await _repo.SetNoteAsync(item.Id, "改一记", CancellationToken.None);
        Assert.Single((await _repo.SearchAsync("tagaddproof", new SearchFilter { MaxResults = 10 }, CancellationToken.None)).Items);
    }

    [Fact]
    public async Task ExcerptSurvivesBulkTagging_BatchPathKeepsExcerptTokens()
    {
        // 批量打标（TagItemsAsync）「算与写拆半」直调 WriteSearchTextAsync——摘抄若由
        // 调用方传参，批量路径漏传就会静默抹掉；写口内部自读后此处钉死批量路径。
        var item = await UpsertBookmarkAsync("b1", "标题");
        await _repo.AddItemExcerptAsync(item.Id, "bulkproof 独有词", 1000, CancellationToken.None);

        var changed = await _repo.TagItemsAsync(new[]
        {
            new ItemTagAssignment(item.Id, new[] { "批量标签" }),
        }, CancellationToken.None);
        Assert.Equal(1, changed);

        Assert.Single((await _repo.SearchAsync("bulkproof", new SearchFilter { MaxResults = 10 }, CancellationToken.None)).Items);
    }

    [Fact]
    public async Task ExcerptSurvivesLocalItemReSave_UpsertLocalItemKeepsExcerptTokens()
    {
        // 待办/随记 re-save（UpsertLocalItemAsync）冲突臂整写 search_text——不带既有摘抄的话
        // 挂在本地条目上的摘抄 token 每次保存被抹一次；本地条目不同步，永不自愈（片392 钉）。
        var item = new Item
        {
            Type = ItemType.Note,
            Source = ItemSources.Local,
            SourceId = "todo1",
            Title = "本地随记",
            CreatedAt = 1,
        };
        await _repo.UpsertLocalItemAsync(item, CancellationToken.None);
        await _repo.AddItemExcerptAsync(item.Id, "localresaveproof 独有词", 1000, CancellationToken.None);

        var reSaved = new Item
        {
            Type = ItemType.Note,
            Source = ItemSources.Local,
            SourceId = "todo1",
            Title = "本地随记改",
            CreatedAt = 1,
            UpdatedAt = 2,
        };
        await _repo.UpsertLocalItemAsync(reSaved, CancellationToken.None);

        Assert.Single((await _repo.SearchAsync("localresaveproof", new SearchFilter { MaxResults = 10 }, CancellationToken.None)).Items);
    }
}
