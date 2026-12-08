#nullable enable
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片370·P-326（⑤「描述/topics 进全文索引」收尾）的真库行为：GitHubStar 的 topics
/// <b>全量</b>进 FTS——展示面标签 Take(10)（条目卡不爆）与索引面全量（第 11+ 个也要搜得到）
/// 两面分离；description 进索引的既有口径回归钉（⑤的另一半早已落地，本档守住不许退）。
/// </summary>
public sealed class TopicIndexTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public TopicIndexTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_topics_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    /// <summary>20 颗 topics 的 star（GitHub topics 上限 20）——映射层展示面只给前 10 颗标签。</summary>
    private static Item StarWithTopics(int count)
    {
        var topics = System.Linq.Enumerable.Range(1, count).Select(i => "topic" + i).ToList();
        return new Item
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = "repo-1",
            Title = "owner/repo-1",
            Subtitle = "owner/repo-1",
            Uri = "https://github.com/owner/repo-1",
            Description = "a repo about terminals",
            // 映射层形状：展示标签只带前 10 颗（GitHubSource 的 Topics.Take(10)）
            Tags = topics.Take(10).ToList(),
            // extra_json 里的 Topics 是全量（MetaJson 序列化 PascalCase 口径）
            ExtraJson = JsonSerializer.Serialize(new GitHubStarMeta
            {
                Owner = "owner",
                Repo = "repo-1",
                Topics = topics,
            }),
            CreatedAt = 1,
            UpdatedAt = 1,
            SyncedAt = 1,
        };
    }

    [Fact]
    public async Task TopicsBeyondTheDisplayTen_AreStillSearchable()
    {
        // ⑤的本体断言：第 15 颗 topic 不在任何展示标签里，但必须在 FTS 里——搜得到才算「进全文索引」。
        await _repo.UpsertAsync(new[] { StarWithTopics(20) }, CancellationToken.None);

        var hit = await _repo.SearchAsync("topic15", new SearchFilter(), CancellationToken.None);

        Assert.Single(hit.Items);
        Assert.Equal("owner/repo-1", hit.Items[0].Title);
    }

    [Fact]
    public async Task DisplayTopics_RemainSearchable_TagsPathKeptWorking()
    {
        // 前 10 颗走标签路径的既有口径不许退（拼接重排别把标签那一段挤丢）。
        await _repo.UpsertAsync(new[] { StarWithTopics(20) }, CancellationToken.None);

        var hit = await _repo.SearchAsync("topic3", new SearchFilter(), CancellationToken.None);

        Assert.Single(hit.Items);
    }

    [Fact]
    public async Task Description_IsStillIndexed_RegressionPin()
    {
        // ⑤的另一半（description 进索引）早已落地——本档守住不许退。
        await _repo.UpsertAsync(new[] { StarWithTopics(20) }, CancellationToken.None);

        var hit = await _repo.SearchAsync("terminals", new SearchFilter(), CancellationToken.None);

        Assert.Single(hit.Items);
    }

    // ── 片424：重建臂不许把 topics 全量段冲出索引 ──
    // WriteSearchTextAsync 旧形状只拼 title/description/notes/tags/摘抄，于是加标签/改笔记/批量重设
    // 走重建臂重算 search_text 时，把 UpsertOne 才写的 topics 全量段抹掉——前 10 颗经标签路径
    // （映射层 Take(10)）还在，第 11+ 颗<b>静默</b>消失，只能等下一轮 GitHub 同步整写才自愈；
    // 手动改名/隐藏这类不同步的路径则永不回来。下面三颗各按一条重建入口钉住。

    private async Task<long> UpsertStarWithTopicsAsync(int count)
    {
        var star = StarWithTopics(count);
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        return star.Id;
    }

    [Fact]
    public async Task TopicsBeyondTheDisplayTen_SurviveNoteEdit()
    {
        // SetNoteAsync → RebuildSearchTextAsync：单行重建那条腿。
        var id = await UpsertStarWithTopicsAsync(20);

        await _repo.SetNoteAsync(id, "my note", CancellationToken.None);
        var hit = await _repo.SearchAsync("topic15", new SearchFilter(), CancellationToken.None);

        Assert.Single(hit.Items);
    }

    [Fact]
    public async Task TopicsBeyondTheDisplayTen_SurviveTagAdd()
    {
        // AddTagAsync → RebuildSearchTextAsync：加标签触发重建的那条腿。
        var id = await UpsertStarWithTopicsAsync(20);

        Assert.True(await _repo.AddTagAsync(id, "extra-tag", CancellationToken.None));
        var hit = await _repo.SearchAsync("topic15", new SearchFilter(), CancellationToken.None);

        Assert.Single(hit.Items);
    }

    [Fact]
    public async Task TopicsBeyondTheDisplayTen_SurviveSetItemTags()
    {
        // SetItemTagsAsync：批量那条腿（调用方自己整批读回 title/标签，再直调 WriteSearchTextAsync
        // ——正是「改成参数就会有调用方漏传」的那条入口，必须单独钉）。
        var id = await UpsertStarWithTopicsAsync(20);

        await _repo.SetItemTagsAsync(id, new[] { "t1", "t2" });
        var hit = await _repo.SearchAsync("topic15", new SearchFilter(), CancellationToken.None);

        Assert.Single(hit.Items);
    }
}
