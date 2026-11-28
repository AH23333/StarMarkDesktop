#nullable enable
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Core.Widgets;
using StarMark.Data;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片302·P-312 第一刀（⑦研究队列·引擎）的行为面：
/// <see cref="ResearchQueueService"/> 的查重判据（纯函数）、真库入队（研究链/幂等/完成后再入队/非 star 拒）、
/// <see cref="ItemRepository.GetResearchTodosAsync"/> 的 SQL 下推口径（普通待办一条不进・含已完成），
/// 与 <see cref="LocalItemState"/> 研究链键的往返/清除/容错。
/// </summary>
public sealed class ResearchQueueTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;
    private readonly ResearchQueueService _queue;

    public ResearchQueueTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_research_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
        _queue = new ResearchQueueService(_repo);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    // ============================================================
    // 判据（IsQueued / InstanceId，纯函数）
    // ============================================================

    [Fact]
    public void InstanceId_IsTheVirtualInstanceName()
    {
        // 钉死：source_id 编码、查询面、将来的队列视图三处靠它对上——改名不是重构是断链。
        Assert.Equal("research", ResearchQueueService.InstanceId);
    }

    [Fact]
    public void IsQueued_EmptyQueue_False()
    {
        Assert.False(ResearchQueueService.IsQueued(Array.Empty<Item>(), 42));
    }

    [Fact]
    public void IsQueued_OpenResearchTodo_True()
    {
        var todo = new Item { Type = ItemType.Todo, Source = ItemSources.Local, SourceId = "research|1" };
        LocalItemState.SetResearchStarId(todo, 42);
        Assert.True(ResearchQueueService.IsQueued(new[] { todo }, 42));
    }

    [Fact]
    public void IsQueued_DoneResearchTodo_False()
    {
        // 完成的＝「研究过了」，那一轮结束了——完成态不算在队（于是可以再入队开新一轮）。
        var todo = new Item { Type = ItemType.Todo, Source = ItemSources.Local, SourceId = "research|1" };
        LocalItemState.SetResearchStarId(todo, 42);
        LocalItemState.SetDone(todo, true);
        Assert.False(ResearchQueueService.IsQueued(new[] { todo }, 42));
    }

    [Fact]
    public void IsQueued_DifferentStar_False()
    {
        var todo = new Item { Type = ItemType.Todo, Source = ItemSources.Local, SourceId = "research|1" };
        LocalItemState.SetResearchStarId(todo, 42);
        Assert.False(ResearchQueueService.IsQueued(new[] { todo }, 43));
    }

    // ============================================================
    // 研究链键（LocalItemState.research）
    // ============================================================

    [Fact]
    public void ResearchStarId_RoundTrip_PreservesDoneDueAttachments()
    {
        var item = new Item { Type = ItemType.Todo, Source = ItemSources.Local, SourceId = "research|9" };
        LocalItemState.SetDone(item, true);
        LocalItemState.SetDue(item, 1700000000);
        LocalItemState.SetResearchStarId(item, 77);
        LocalItemState.SetAttachments(item, new[] { new TodoAttachment("a.txt", @"C:\temp\a.txt") });

        Assert.Equal(77, LocalItemState.GetResearchStarId(item));
        Assert.True(LocalItemState.IsDone(item));                 // 研究链与既有状态键互不干扰
        Assert.Equal(1700000000, LocalItemState.GetDue(item));
        Assert.Single(LocalItemState.GetAttachments(item));
    }

    [Fact]
    public void ResearchStarId_Clear_RemovesKey_NoShell()
    {
        var item = new Item { Type = ItemType.Todo, Source = ItemSources.Local, SourceId = "research|9" };
        LocalItemState.SetResearchStarId(item, 77);
        LocalItemState.SetResearchStarId(item, null);
        Assert.Null(LocalItemState.GetResearchStarId(item));
        // 清除＝删键（与 SetDue 同口径）：不留 "research": null 的壳——旧版/别的读法天然回落「没有链」。
        Assert.DoesNotContain("research", item.ExtraJson!, StringComparison.Ordinal);
    }

    [Fact]
    public void ResearchStarId_CorruptExtra_ReturnsNull_NotThrow()
    {
        var item = new Item { Type = ItemType.Todo, Source = ItemSources.Local, SourceId = "research|9", ExtraJson = "{bad json" };
        Assert.Null(LocalItemState.GetResearchStarId(item));      // 坏数据不崩「打开队列」这条路（同 done/color/due 口径）
        // 清除写回时坏内容被丢弃重开一个对象（ParseObject 口径），不再抛 JsonException。
        LocalItemState.SetResearchStarId(item, null);
        Assert.Null(LocalItemState.GetResearchStarId(item));
    }

    // ============================================================
    // 入队（EnqueueAsync，真库）
    // ============================================================

    private Item StarRow(long repoId) => new()
    {
        Type = ItemType.GitHubStar,
        Source = ItemSources.GitHub,
        SourceId = $"repo-{repoId}",
        Title = $"owner/repo-{repoId}",
        Subtitle = $"owner/repo-{repoId}",
        Uri = $"https://github.com/owner/repo-{repoId}",
        Description = $"A test repo {repoId}",
        ExtraJson = JsonSerializer.Serialize(new GitHubStarMeta
        {
            FullName = $"owner/repo-{repoId}",
            Owner = "owner",
            Repo = $"repo-{repoId}",
            Url = $"https://github.com/owner/repo-{repoId}",
        }),
        CreatedAt = 100,
        UpdatedAt = 100,
        SyncedAt = 100,
    };

    private async Task<Item> SeedStarAsync(long repoId)
    {
        var star = StarRow(repoId);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        return (await _repo.GetBySourceAsync(ItemSources.GitHub, ItemType.GitHubStar, ct: CancellationToken.None))
            .Single(i => i.SourceId == $"repo-{repoId}");
    }

    /// <summary>活动表现存行数（直读表，不走可能截断的读出面——同 StarAutoTaggerTests 那把尺）。</summary>
    private long ActivityCount()
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM activity;";
        return (long)cmd.ExecuteScalar()!;
    }

    [Fact]
    public async Task Enqueue_CreatesResearchTodo_WithStarLink()
    {
        var star = await SeedStarAsync(501);

        var todo = await _queue.EnqueueAsync(star, CancellationToken.None);

        Assert.NotNull(todo);
        Assert.True(todo!.Id > 0);                                                     // RETURNING id 回填
        Assert.Equal(ItemType.Todo, todo.Type);
        Assert.Equal(ItemSources.Local, todo.Source);
        Assert.StartsWith("research|", todo.SourceId, StringComparison.Ordinal);       // 虚拟实例名下
        Assert.Equal(Locale.Fmt("widget.todo.researchTitleFmt", star.Title), todo.Title);
        Assert.Equal(star.Uri, todo.Uri);                                              // repo 地址原样带上
        Assert.Equal(star.Description, todo.Description);
        Assert.Equal(star.Id, LocalItemState.GetResearchStarId(todo));                 // 研究链指回 star
        Assert.Equal(1, ActivityCount());                                              // #51：用户主动动作＝一笔 ItemAdd

        var stored = await _repo.GetResearchTodosAsync(CancellationToken.None);
        var row = Assert.Single(stored);
        Assert.Equal(todo.Id, row.Id);
        Assert.Equal(star.Id, LocalItemState.GetResearchStarId(row));
    }

    [Fact]
    public async Task Enqueue_DuplicateWhileOpen_ReturnsNull_NoSecondRow()
    {
        var star = await SeedStarAsync(601);
        Assert.NotNull(await _queue.EnqueueAsync(star, CancellationToken.None));

        var again = await _queue.EnqueueAsync(star, CancellationToken.None);

        Assert.Null(again);                                                            // 已在队列：幂等跳过
        Assert.Equal(1, await _repo.GetResearchTodosAsync(CancellationToken.None).ContinueWith(t => t.Result.Count));
        Assert.Equal(1, ActivityCount());                                              // 不重复记活动
    }

    [Fact]
    public async Task Enqueue_AfterDone_CreatesNewTodo()
    {
        var star = await SeedStarAsync(701);
        var first = (await _queue.EnqueueAsync(star, CancellationToken.None))!;

        LocalItemState.SetDone(first, true);                                           // 研究完了
        first.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        await _repo.UpsertLocalItemAsync(first, CancellationToken.None);

        var second = await _queue.EnqueueAsync(star, CancellationToken.None);

        Assert.NotNull(second);                                                        // 完成的＝不在队，可再入队开新一轮
        Assert.NotEqual(first!.Id, second!.Id);
        var stored = await _repo.GetResearchTodosAsync(CancellationToken.None);
        Assert.Equal(2, stored.Count);                                                 // 读面含已完成（队列进度要数「研究过了」的）
    }

    [Fact]
    public async Task Enqueue_NonStarItem_ReturnsNull()
    {
        var bookmark = new Item
        {
            Type = ItemType.Bookmark,
            Source = ItemSources.Local,
            SourceId = "bk-1",
            Title = "just a bookmark",
            CreatedAt = 1,
            UpdatedAt = 1,
        };
        await _repo.UpsertLocalItemAsync(bookmark, CancellationToken.None);

        Assert.Null(await _queue.EnqueueAsync(bookmark, CancellationToken.None));      // 入队入口只有 star
        Assert.Empty(await _repo.GetResearchTodosAsync(CancellationToken.None));
    }

    [Fact]
    public async Task GetResearchTodos_ExcludesPlainTodos_IncludesDone()
    {
        var star = await SeedStarAsync(801);
        Assert.NotNull(await _queue.EnqueueAsync(star, CancellationToken.None));

        // 普通待办（无研究链）：查询面一条都不进——判据是链，不是类型。
        var plain = new Item
        {
            Type = ItemType.Todo,
            Source = ItemSources.Local,
            SourceId = "desk-1|1",
            Title = "买菜",
            CreatedAt = 1,
            UpdatedAt = 1,
        };
        await _repo.UpsertLocalItemAsync(plain, CancellationToken.None);

        var stored = await _repo.GetResearchTodosAsync(CancellationToken.None);
        var row = Assert.Single(stored);
        Assert.StartsWith("research|", row.SourceId, StringComparison.Ordinal);        // 普通待办没进，进的是研究待办
        Assert.NotEqual(plain.SourceId, row.SourceId);
    }

    // ============================================================
    // 词面（研究标题只走语言表）
    // ============================================================

    [Fact]
    public void ResearchTitleFmt_InTable_ThreeLanguages_WithPlaceholder()
    {
        Assert.True(UiStrings.TryGet("widget.todo.researchTitleFmt", out var entry));
        Assert.Contains("{0}", entry.Zh);
        Assert.Contains("{0}", entry.En);
        Assert.Contains("{0}", entry.Ja);
        Assert.False(string.IsNullOrWhiteSpace(entry.Zh.Replace("{0}", "")));
        Assert.False(string.IsNullOrWhiteSpace(entry.En.Replace("{0}", "")));
        Assert.False(string.IsNullOrWhiteSpace(entry.Ja.Replace("{0}", "")));
    }

    [Fact]
    public void Title_UsesLocaleFmt_KeyAskedOnlyThroughTable()
    {
        // 入队标题只从语言表走（✅P-210）：服务里出现键名（有人问），正文不产词面——「研究」二字只住在表里。
        var code = Code(ReadRepoFile("src/StarMark.Core/Widgets/ResearchQueueService.cs"));
        Assert.Contains("\"widget.todo.researchTitleFmt\"", code);
        Assert.DoesNotContain("研究", code);
    }
}
