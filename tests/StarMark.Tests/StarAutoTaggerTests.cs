#nullable enable
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Core.Sync;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片300·P-311 第一刀（④自动标签·本地启发式半刀）的真库行为：
/// <see cref="StarAutoTagger.TagsOf"/> 判据矩阵（纯函数）、<see cref="StarAutoTagger.RunAsync"/> 的
/// 零标签作用域/幂等重放，与 <see cref="ItemRepository.ApplyAutoTagsAsync"/> 的无活动口径
/// （#51：后台引擎不记活动事件——对照 <see cref="IItemRepository.TagItemsAsync"/> 同批写活动）。
/// </summary>
public sealed class StarAutoTaggerTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;
    private readonly StarAutoTagger _tagger;

    public StarAutoTaggerTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_autotag_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
        _tagger = new StarAutoTagger(_repo);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    // ============================================================
    // 判据矩阵（TagsOf，纯函数）
    // ============================================================

    [Fact]
    public void TagsOf_NullMeta_YieldsEmpty()
    {
        Assert.Empty(StarAutoTagger.TagsOf(null));
    }

    [Fact]
    public void TagsOf_LanguageLowercased()
    {
        var meta = new GitHubStarMeta { Language = "TypeScript" };
        Assert.Equal(new[] { "typescript" }, StarAutoTagger.TagsOf(meta));
    }

    [Fact]
    public void TagsOf_TopicsCappedAtFive_RegardlessOfLanguage()
    {
        // 没有语言：topics 仍只取前 5 颗（封顶与语言在不在无关）
        var noLang = new GitHubStarMeta { Topics = new() { "a", "b", "c", "d", "e", "f", "g" } };
        Assert.Equal(new[] { "a", "b", "c", "d", "e" }, StarAutoTagger.TagsOf(noLang));
        // 有语言：语言 1＋topics 5＝6 颗
        var withLang = new GitHubStarMeta { Language = "Go", Topics = new() { "a", "b", "c", "d", "e", "f" } };
        Assert.Equal(new[] { "go", "a", "b", "c", "d", "e" }, StarAutoTagger.TagsOf(withLang));
    }

    [Fact]
    public void TagsOf_LanguageTopicCollision_DedupedCaseInsensitive()
    {
        var meta = new GitHubStarMeta { Language = "Go", Topics = new() { "go", "cli" } };
        Assert.Equal(new[] { "go", "cli" }, StarAutoTagger.TagsOf(meta));
    }

    [Fact]
    public void TagsOf_BlankEntriesSkipped()
    {
        var meta = new GitHubStarMeta { Language = "  ", Topics = new() { " ", "", "cli" } };
        Assert.Equal(new[] { "cli" }, StarAutoTagger.TagsOf(meta));
    }

    // ============================================================
    // 引擎（RunAsync，真库）
    // ============================================================

    /// <summary>seed 一条零标签 star。language/topics 填进 GitHubStarMeta 序列化进 extra_json（同源口径）。</summary>
    private Item StarRow(long repoId, string? language = null, System.Collections.Generic.List<string>? topics = null)
        => new()
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = $"repo-{repoId}",
            Title = $"owner/repo-{repoId}",
            Subtitle = $"owner/repo-{repoId}",
            Uri = $"https://github.com/owner/repo-{repoId}",
            ExtraJson = JsonSerializer.Serialize(new GitHubStarMeta
            {
                FullName = $"owner/repo-{repoId}",
                Owner = "owner",
                Repo = $"repo-{repoId}",
                Language = language,
                Topics = topics ?? new(),
                Url = $"https://github.com/owner/repo-{repoId}",
            }),
            CreatedAt = 100,
            UpdatedAt = 100,
            SyncedAt = 100,
        };

    private async Task<long> ItemIdOfAsync(string sourceId)
        => (await _repo.GetBySourceAsync(ItemSources.GitHub, ItemType.GitHubStar, ct: CancellationToken.None))
            .Single(i => i.SourceId == sourceId).Id;

    /// <summary>活动表现存行数（无活动口径的断言尺：直读表，不走可能截断的读出面）。</summary>
    private long ActivityCount()
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM activity;";
        return (long)cmd.ExecuteScalar()!;
    }

    [Fact]
    public async Task RunAsync_ZeroTagStar_GetsLanguageAndTopicTags()
    {
        await _repo.UpsertAsync(new[] { StarRow(101, "TypeScript", new() { "Cli", "DevTools" }) }, CancellationToken.None);

        Assert.True(await _tagger.RunAsync(CancellationToken.None));

        var tags = await _repo.GetTagsForItemAsync(await ItemIdOfAsync("repo-101"), CancellationToken.None);
        Assert.Equal(new[] { "cli", "devtools", "typescript" }, tags.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task RunAsync_WritesNoActivity_WhileTagItemsAsyncDoes()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(201, "Rust"),          // 走自动打标（无活动）
            StarRow(202, "Python"),        // 走手动批量（有活动，对照组）
        }, CancellationToken.None);
        var id201 = await ItemIdOfAsync("repo-201");
        var id202 = await ItemIdOfAsync("repo-202");

        await _tagger.RunAsync(CancellationToken.None);
        Assert.Equal(0, ActivityCount());          // 自动打标：活动流一根毛都不落（#51）

        await _repo.TagItemsAsync(new[] { new ItemTagAssignment(id202, new[] { "manual" }) }, CancellationToken.None);
        Assert.Equal(1, ActivityCount());          // 对照组：同一核心的留痕路径确实在写——0 不是"断言没牙"
    }

    [Fact]
    public async Task RunAsync_AlreadyTaggedStar_Untouched()
    {
        await _repo.UpsertAsync(new[] { StarRow(301, "Go") }, CancellationToken.None);
        var id = await ItemIdOfAsync("repo-301");
        await _repo.AddTagAsync(id, "mine", CancellationToken.None);     // 用户手打一颗：这条从此不归引擎管

        Assert.True(await _tagger.RunAsync(CancellationToken.None));

        var tags = await _repo.GetTagsForItemAsync(id, CancellationToken.None);
        Assert.Equal(new[] { "mine" }, tags);      // 原样：自动标一颗都没加（零标签作用域）
    }

    [Fact]
    public async Task RunAsync_IdempotentRerun_NoDuplicatesNoActivity()
    {
        await _repo.UpsertAsync(new[] { StarRow(401, "Kotlin", new() { "android" }) }, CancellationToken.None);

        Assert.True(await _tagger.RunAsync(CancellationToken.None));
        var afterFirst = await _repo.GetTagsForItemAsync(await ItemIdOfAsync("repo-401"), CancellationToken.None);
        Assert.Equal(2, afterFirst.Count);

        Assert.True(await _tagger.RunAsync(CancellationToken.None));     // 重放：打过的已不在零标签读面
        var afterSecond = await _repo.GetTagsForItemAsync(await ItemIdOfAsync("repo-401"), CancellationToken.None);
        Assert.Equal(afterFirst.Order(StringComparer.Ordinal), afterSecond.Order(StringComparer.Ordinal));
        Assert.Equal(0, ActivityCount());
    }

    [Fact]
    public async Task RunAsync_CandidateWithoutMeta_SkippedQuietly()
    {
        var bare = StarRow(501);
        bare.ExtraJson = null;                                          // 元数据缺：TryRead 判 null，判据空表
        await _repo.UpsertAsync(new[] { bare }, CancellationToken.None);

        Assert.True(await _tagger.RunAsync(CancellationToken.None));

        Assert.Empty(await _repo.GetTagsForItemAsync(await ItemIdOfAsync("repo-501"), CancellationToken.None));
        Assert.Equal(0, ActivityCount());
    }

    [Fact]
    public async Task RunAsync_NonGitHubStarTypes_OutOfScope()
    {
        // 同库混入别的类型（零标签）：类型过滤把它们挡在候选外
        await _repo.UpsertAsync(new[]
        {
            StarRow(601, "C#"),
            new Item
            {
                Type = ItemType.Note,
                Source = ItemSources.Local,
                SourceId = "note-1",
                Title = "某随记",
                Uri = "local://note-1",
                CreatedAt = 100,
                UpdatedAt = 100,
                SyncedAt = 100,
            },
        }, CancellationToken.None);

        Assert.True(await _tagger.RunAsync(CancellationToken.None));

        Assert.Equal(new[] { "c#" }, await _repo.GetTagsForItemAsync(await ItemIdOfAsync("repo-601"), CancellationToken.None));
        var note = (await _repo.GetBySourceAsync(ItemSources.Local, ItemType.Note, ct: CancellationToken.None))
            .Single(i => i.SourceId == "note-1");
        Assert.Empty(await _repo.GetTagsForItemAsync(note.Id, CancellationToken.None));
    }

    [Fact]
    public async Task RunAsync_EmptyLibrary_ReturnsTrueQuietly()
    {
        Assert.True(await _tagger.RunAsync(CancellationToken.None));
        Assert.Equal(0, ActivityCount());
    }

    // ============================================================
    // 墓碑（片301·P-311 第二刀：auto_tag_tombstones，v9）
    // ============================================================

    [Fact]
    public async Task Tombstone_AutoTaggedThenCleared_NotRetagged()
    {
        await _repo.UpsertAsync(new[] { StarRow(701, "Rust", new() { "cli" }) }, CancellationToken.None);
        var id = await ItemIdOfAsync("repo-701");

        Assert.True(await _tagger.RunAsync(CancellationToken.None));            // 第一轮：打上
        Assert.Equal(2, (await _repo.GetTagsForItemAsync(id, CancellationToken.None)).Count);

        await _repo.SetItemTagsAsync(id, Array.Empty<string>(), CancellationToken.None);   // 用户删光
        Assert.Empty(await _repo.GetTagsForItemAsync(id, CancellationToken.None));
        var activityAfterClear = ActivityCount();                             // 删光那一下记一笔「修改」是 TagEdit 出口的本分

        Assert.True(await _tagger.RunAsync(CancellationToken.None));            // 第二轮：墓碑拦住，不打回
        Assert.Empty(await _repo.GetTagsForItemAsync(id, CancellationToken.None));
        Assert.Equal(activityAfterClear, ActivityCount());                     // 引擎那一轮零新增（#51）
    }

    [Fact]
    public async Task Tombstone_DoesNotBlockManualTagging()
    {
        await _repo.UpsertAsync(new[] { StarRow(801, "Go") }, CancellationToken.None);
        var id = await ItemIdOfAsync("repo-801");
        Assert.True(await _tagger.RunAsync(CancellationToken.None));            // 自动打过（墓碑记上）
        await _repo.SetItemTagsAsync(id, Array.Empty<string>(), CancellationToken.None);   // 删光（墓碑生效中）

        // 墓碑只拦引擎：手动整理入口照常——用户仍可给这条打任何标签
        Assert.True(await _repo.AddTagAsync(id, "mine", CancellationToken.None));
        Assert.Equal(new[] { "mine" }, await _repo.GetTagsForItemAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task ApplyAutoTags_RecordsTombstone_IdempotentOnRerun()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(901, "Python"),
            StarRow(902),                                     // 无元数据：不进 assignments，也就不记墓碑
        }, CancellationToken.None);

        Assert.True(await _tagger.RunAsync(CancellationToken.None));
        var tombstones = await _repo.GetAutoTagTombstonesAsync(CancellationToken.None);
        Assert.Contains(await ItemIdOfAsync("repo-901"), tombstones);
        Assert.DoesNotContain(await ItemIdOfAsync("repo-902"), tombstones);    // 没打过的条目不记墓碑

        Assert.True(await _tagger.RunAsync(CancellationToken.None));            // 幂等重放（这次墓碑筛掉 901）
        Assert.Single(await _repo.GetAutoTagTombstonesAsync(CancellationToken.None));   // INSERT OR IGNORE：仍一行
    }
}
