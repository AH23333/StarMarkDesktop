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
/// 片355·第三刀：description 关键词启发式（<see cref="AutoTagKeywords"/> 判据词表）的
/// 判据矩阵与行上 description 列全链。
/// 片357·第五刀：打标来源位（items.auto_tagged，v15）的真库行为——引擎置 1（与标签同事务）、
/// 一切手动标签写路径清 0（「动过一次就以用户为准」）、同步 upsert 不覆盖（条目卡「自动」徽标的判据）。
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

    [Fact]
    public void TagsOf_TopicsNullFromJson_SkipsTopicsWithoutCrashing()
    {
        // extra_json 手改成 "Topics":null 时反序列化会把非空默认列表覆盖成 null：
        // 元信息入口承诺「坏/缺都不抛」，TagsOf 不该让整轮自动打标崩在 foreach 上。
        var meta = JsonSerializer.Deserialize<GitHubStarMeta>("""{"Language":"Go","Topics":null}""")!;
        Assert.Null(meta.Topics);
        Assert.Equal(new[] { "go" }, StarAutoTagger.TagsOf(meta));
    }

    // ============================================================
    // 第三刀（片355·P-311）：description 关键词启发式
    // ============================================================

    [Fact]
    public void TagsOf_DescriptionKeywords_AppendedAfterMetaSignals()
    {
        // 词表词追加在 meta 两路之后：语言、topics、description 各判各的
        var meta = new GitHubStarMeta { Language = "Rust", Topics = new() { "gpu" } };
        var tags = StarAutoTagger.TagsOf(meta, "A GPU-accelerated terminal playground built with OpenGL");
        Assert.Equal(new[] { "rust", "gpu", "terminal" }, tags);
    }

    [Fact]
    public void TagsOf_DescriptionWordBoundary_PluralNotFolded_ClientNotCli()
    {
        // 词边界＋复数不折算：client 不是 cli、databases 不是 database——宁可漏一条，不可错一片
        var tags = StarAutoTagger.TagsOf(
            new GitHubStarMeta(), "A graphical client for managing databases");
        Assert.Empty(tags);
    }

    [Fact]
    public void TagsOf_DescriptionCappedAtTwo_InLexiconOrder()
    {
        // 封顶 2 颗（MaxDescriptionTags 唯一出处）且按词表置信序取前：terminal 在 cli 前
        Assert.Equal(2, StarAutoTagger.MaxDescriptionTags);
        var tags = StarAutoTagger.TagsOf(
            new GitHubStarMeta(), "A terminal-based cli and database tool for monitoring");
        Assert.Equal(new[] { "terminal", "cli" }, tags);
    }

    [Fact]
    public void TagsOf_DescriptionDuplicatesMetaTags_DedupedNoBackfill()
    {
        // topics 已带 terminal：description 里的 terminal 撞名跳过，database 照判；
        // 额度不因撞名续借（monitoring 不会补位进来）
        var meta = new GitHubStarMeta { Topics = new() { "terminal" } };
        var tags = StarAutoTagger.TagsOf(meta, "A terminal emulator and database tool with monitoring");
        Assert.Equal(new[] { "terminal", "database" }, tags);
    }

    [Fact]
    public void TagsOf_DescriptionPhrases_HyphenMatchesSpace()
    {
        // 连字符当分隔符：command-line 命中「command line」、两个词组各判一颗
        var tags = StarAutoTagger.TagsOf(
            new GitHubStarMeta(), "A command-line tool with static analysis");
        Assert.Equal(new[] { "cli", "static-analysis" }, tags);
    }

    /// <summary>
    /// 中文简介里紧贴的英文词照样判：词表全是英文，而 CJK 在旧切词里被当成「字母」，
    /// 「轻量级terminal模拟器」整段并成一个词元、terminal 永远等不到词边界——中文优先的产品里
    /// 这是一条真实的漏召回（与 CjkTokenizer 那颗 a15c6b9 的跨界口径同源）。全角括号同理。
    /// </summary>
    [Theory]
    [InlineData("轻量级terminal模拟器", "terminal")]
    [InlineData("命令行cli工具", "cli")]
    [InlineData("带雪花屏的终端emulator", "emulator")]
    public void TagsOf_DescriptionCjkGluedLatin_StillJudged(string description, string expected)
    {
        var tags = StarAutoTagger.TagsOf(new GitHubStarMeta(), description);
        Assert.Contains(expected, tags);
    }

    [Fact]
    public void TagsOf_MetaNull_DescriptionStillJudged()
    {
        // meta 缺/坏（TryRead null）不压 description：两路独立信号各判各的
        var tags = StarAutoTagger.TagsOf(null, "A fast vpn and ssh tool");
        Assert.Equal(new[] { "vpn", "ssh" }, tags);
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
    public async Task RunAsync_DescriptionColumnFeedsTags_NoLanguageNoTopics()
    {
        // 第三刀全链：无 language、无 topics 的零标签 star，靠行上 description 列打上词表标签
        // （terminal 与 emulator 两颗都在词表，正好钉死「词表序封顶 2」在真库里的形状）；
        // 引擎从 item.Description 现读（不在 extra_json），无活动口径照旧
        var row = StarRow(1001);
        row.Description = "A fast and simple terminal emulator";
        await _repo.UpsertAsync(new[] { row }, CancellationToken.None);

        Assert.True(await _tagger.RunAsync(CancellationToken.None));

        var tags = await _repo.GetTagsForItemAsync(await ItemIdOfAsync("repo-1001"), CancellationToken.None);
        Assert.Equal(new[] { "emulator", "terminal" }, tags.Order(StringComparer.Ordinal));
        Assert.Equal(0, ActivityCount());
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

    [Fact]
    public async Task RunAsync_NullTopicsRow_DoesNotAbortOtherCandidates()
    {
        var nullTopics = StarRow(1002);
        nullTopics.ExtraJson = """{"Language":"Go","Topics":null}""";
        var healthy = StarRow(1003, "Rust");
        await _repo.UpsertAsync(new[] { nullTopics, healthy }, CancellationToken.None);

        Assert.True(await _tagger.RunAsync(CancellationToken.None));

        Assert.Equal(new[] { "go" },
            await _repo.GetTagsForItemAsync(await ItemIdOfAsync("repo-1002"), CancellationToken.None));
        Assert.Equal(new[] { "rust" },
            await _repo.GetTagsForItemAsync(await ItemIdOfAsync("repo-1003"), CancellationToken.None));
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

    // ============================================================
    // 打标来源位（items.auto_tagged，v15·片357·P-311 第五刀：「自动」徽标的判据）
    // ============================================================

    /// <summary>读位走 <c>GetByIdAsync</c>（渲染 SELECT 第 21 号位带出）；<c>ItemIdOfAsync</c> 用的
    /// <c>GetBySourceAsync</c> 只到 tag_names（17 号位）不带位——别用它断言位，防御式读会恒 false。</summary>
    private async Task<Item> ItemByIdAsync(long id)
        => (await _repo.GetByIdAsync(id, CancellationToken.None))!;

    [Fact]
    public async Task AutoTagBadge_EnginePathSetsFlag_RenderingReadsCarryIt()
    {
        await _repo.UpsertAsync(new[] { StarRow(1501, "Rust") }, CancellationToken.None);
        var id = await ItemIdOfAsync("repo-1501");

        Assert.False((await ItemByIdAsync(id)).AutoTagged);            // 打标前：没有引擎动过

        Assert.True(await _tagger.RunAsync(CancellationToken.None));    // 引擎那一轮＝唯一置 1 者

        var byId = await ItemByIdAsync(id);
        Assert.True(byId.AutoTagged);                                  // 置位：标签还是引擎放的那套
        Assert.True(byId.Tags.Count > 0);
        // 浏览页（GetAllAsync）同一颗位带出——卡上那枚「自动」徽标读的就是这条读路径
        var browsed = (await _repo.GetAllAsync(new BrowseFilter(), CancellationToken.None))
            .Single(i => i.Id == id);
        Assert.True(browsed.AutoTagged);
    }

    [Fact]
    public async Task AutoTagBadge_EditorSaveClearsFlag()
    {
        await _repo.UpsertAsync(new[] { StarRow(1502, "Rust") }, CancellationToken.None);
        var id = await ItemIdOfAsync("repo-1502");
        Assert.True(await _tagger.RunAsync(CancellationToken.None));
        Assert.True((await ItemByIdAsync(id)).AutoTagged);

        // 标签编辑器保存（哪怕保留引擎那颗、只多加一颗用户自己的）：从这一刻起以用户为准
        await _repo.SetItemTagsAsync(id, new[] { "rust", "mine" }, CancellationToken.None);

        var after = await ItemByIdAsync(id);
        Assert.False(after.AutoTagged);                                // 位清了
        Assert.Equal(new[] { "mine", "rust" }, after.Tags.Order(StringComparer.Ordinal));   // 标签还在
    }

    [Fact]
    public async Task AutoTagBadge_SingleAddAndChipRemoveClearFlag()
    {
        await _repo.UpsertAsync(new[] { StarRow(1503, "Rust", new() { "cli" }) }, CancellationToken.None);
        var id = await ItemIdOfAsync("repo-1503");
        Assert.True(await _tagger.RunAsync(CancellationToken.None));       // 引擎打上 rust＋cli，位置 1
        Assert.True((await ItemByIdAsync(id)).AutoTagged);

        // chip 上的 ＋（单颗加）：动过一颗就清——「动过一次就以用户为准」
        Assert.True(await _repo.AddTagAsync(id, "mine", CancellationToken.None));
        Assert.False((await ItemByIdAsync(id)).AutoTagged);

        // chip 上的 ✕（单颗摘）：位保持清 0——哪怕摘的是用户自己那颗、引擎那套原样挂着
        Assert.True(await _repo.RemoveTagAsync(id, "mine", CancellationToken.None));
        Assert.False((await ItemByIdAsync(id)).AutoTagged);
        Assert.Equal(new[] { "cli", "rust" }, (await ItemByIdAsync(id)).Tags.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task AutoTagBadge_BulkUntagClearsFlag()
    {
        await _repo.UpsertAsync(new[] { StarRow(1504, "Rust", new() { "cli" }) }, CancellationToken.None);
        var id = await ItemIdOfAsync("repo-1504");
        Assert.True(await _tagger.RunAsync(CancellationToken.None));
        Assert.True((await ItemByIdAsync(id)).AutoTagged);

        // P-90 整批撤销的摘半边：批量摘＝用户动过，位随摘除同事务清 0
        await _repo.UntagItemsAsync(new[] { new ItemTagAssignment(id, new[] { "cli" }) }, CancellationToken.None);

        var after = await ItemByIdAsync(id);
        Assert.False(after.AutoTagged);
        Assert.Equal(new[] { "rust" }, after.Tags);                    // 只摘列出来的：rust 还挂着
    }

    [Fact]
    public async Task AutoTagBadge_SyncUpsertDoesNotOverrideFlag()
    {
        await _repo.UpsertAsync(new[] { StarRow(1505, "Rust") }, CancellationToken.None);
        var id = await ItemIdOfAsync("repo-1505");
        Assert.True(await _tagger.RunAsync(CancellationToken.None));
        Assert.True((await ItemByIdAsync(id)).AutoTagged);

        // 下一轮同步（同一颗 star 又 upsert 一遍，title 都换了）：ON CONFLICT UPDATE SET
        // 不含 auto_tagged——新列天然免疫同步覆盖（口径同 hidden/pinned）
        var resynced = StarRow(1505, "Rust");
        resynced.Title = "owner/repo-1505-renamed";
        resynced.UpdatedAt = 999;
        await _repo.UpsertAsync(new[] { resynced }, CancellationToken.None);

        var after = await ItemByIdAsync(id);
        Assert.True(after.AutoTagged);                                 // 位没被同步冲掉
        Assert.Equal("owner/repo-1505-renamed", after.Title);          // 同步该覆盖的照常覆盖
        Assert.Contains("rust", after.Tags);                              // 标签也没被冲掉（既有口径）
    }
}
