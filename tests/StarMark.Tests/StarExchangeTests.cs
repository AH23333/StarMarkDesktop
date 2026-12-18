#nullable enable
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Core.Exchange;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片360·P-323 第一刀＋片364·第三刀（㉝交换格式引擎・导出与导入）的真库行为：
/// 导出面——星族两型收录面（在册 star／纪念行／隐藏行）、非星行排除、坏 extra_json 容错、
/// null 字段缺席形（WhenWritingNull）、信封头与 camelCase 契约；
/// 导入面——round-trip 换库保真、已有行跳过（本机活数据不被死照覆盖）、
/// 拿错档/版本太新/条目损坏 fail-fast（All-or-Nothing）。全链不触文件系统与网络。
/// </summary>
public sealed class StarExchangeTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;
    private readonly StarExchangeService _service;

    public StarExchangeTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_exchange_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
        _service = new StarExchangeService(_repo);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    /// <summary>star+json 同源口径的 <c>GitHubStarMeta</c> 序列化原文（GitHubSource.MapToItem 用默认选项写）。</summary>
    private static string MetaJson(string fullName, long? starredAt = null, string? language = null)
        => JsonSerializer.Serialize(new GitHubStarMeta
        {
            FullName = fullName,
            Owner = "owner",
            Repo = fullName.Contains('/') ? fullName.Split('/', 2)[1] : fullName,
            Archived = false,
            Url = $"https://github.com/{fullName}",
            StarredAt = starredAt,
            Language = language,
        });

    private static Item StarRow(long repoId, string fullName, string? extraJson, string? notes = null)
        => new()
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = $"repo-{repoId}",
            Title = fullName,
            Subtitle = fullName,
            Uri = $"https://github.com/{fullName}",
            ExtraJson = extraJson,
            Notes = notes,
            CreatedAt = 100,
            UpdatedAt = 200,
            SyncedAt = 100,
        };

    /// <summary>落种并按 SourceId 取回带库内 Id 的行（SetItemTagsAsync/SetHiddenAsync 都要库内 Id）。</summary>
    private async Task<Item> SeedAndGetAsync(Item item)
    {
        await _repo.UpsertAsync(new[] { item }, CancellationToken.None);
        var all = await _repo.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = int.MaxValue }, CancellationToken.None);
        return all.Single(i => i.SourceId == item.SourceId);
    }

    private static async Task<ExchangeEnvelope> RoundTripAsync(StarExchangeService service)
    {
        var json = await service.ExportAsync(CancellationToken.None);
        // 字段名已用 JsonPropertyName 钉死在模型上，默认选项即可反序列化——契约不随调用方选项走。
        return JsonSerializer.Deserialize<ExchangeEnvelope>(json)!;
    }

    [Fact]
    public async Task Export_StarRow_CarriesFullFace()
    {
        var seeded = await SeedAndGetAsync(StarRow(101, "owner/repo", MetaJson("owner/repo", starredAt: 1234, language: "C#"), notes: "我的笔记"));
        await _repo.SetItemTagsAsync(seeded.Id, new[] { "dotnet", "工具" }, CancellationToken.None);

        var env = await RoundTripAsync(_service);

        var row = Assert.Single(env.Items);
        Assert.Equal("githubstar", row.Type);
        Assert.Equal("github", row.Source);
        Assert.Equal("repo-101", row.SourceId);
        Assert.Equal("owner/repo", row.Title);
        Assert.Equal("https://github.com/owner/repo", row.Uri);
        Assert.Equal("我的笔记", row.Notes);
        Assert.Equal(new[] { "dotnet", "工具" }, row.Tags);
        Assert.Equal(100, row.CreatedAt);
        Assert.Equal(200, row.UpdatedAt);
        Assert.Equal(1234, row.StarredAt);
        Assert.Equal("C#", row.Language);
    }

    [Fact]
    public async Task Export_MemorialRow_IncludedWithNotes()
    {
        // 纪念行的笔记标签同样是用户数据——「不被锁死」对已散场的 star 一样成立。
        await _repo.UpsertAsync(new[]
        {
            new Item
            {
                Type = ItemType.StarMemorial,
                Source = ItemSources.GitHub,
                SourceId = "repo-900",
                Title = "gone/repo",
                Subtitle = "gone/repo",
                Uri = "https://github.com/gone/repo",
                ExtraJson = MetaJson("gone/repo", starredAt: 555),
                Notes = "墓志",
                CreatedAt = 10,
                UpdatedAt = 20,
                SyncedAt = 10,
            },
        }, CancellationToken.None);

        var env = await RoundTripAsync(_service);

        var row = Assert.Single(env.Items);
        Assert.Equal("starmemorial", row.Type);
        Assert.Equal("墓志", row.Notes);
        // StarredAt 走字符串版解析入口（TryRead 的 GitHubStar 类型门会挡掉纪念行），此处必须解得出。
        Assert.Equal(555, row.StarredAt);
    }

    [Fact]
    public async Task Export_NonStarRows_Excluded()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "owner/repo", MetaJson("owner/repo")),
            new Item
            {
                Type = ItemType.Bookmark, Source = ItemSources.Chrome, SourceId = "bm-1",
                Title = "书签", Uri = "https://example.com", CreatedAt = 1, UpdatedAt = 1, SyncedAt = 1,
            },
            new Item
            {
                Type = ItemType.Todo, Source = ItemSources.Local, SourceId = "todo-1",
                Title = "待办", CreatedAt = 1, UpdatedAt = 1, SyncedAt = 1,
            },
        }, CancellationToken.None);

        var env = await RoundTripAsync(_service);

        var row = Assert.Single(env.Items);
        Assert.Equal("repo-101", row.SourceId);
    }

    [Fact]
    public async Task Export_HiddenStar_Included()
    {
        var seeded = await SeedAndGetAsync(StarRow(101, "owner/repo", MetaJson("owner/repo")));
        await _repo.SetHiddenAsync(seeded.Id, true, CancellationToken.None);

        var env = await RoundTripAsync(_service);

        // 藏起来的是浏览面，不是数据本体——交换导出全量带走。
        Assert.Single(env.Items);
    }

    [Fact]
    public async Task Export_BrokenExtraJson_RowKeptWithoutStarFields()
    {
        await SeedAndGetAsync(StarRow(101, "owner/repo", "{bad json"));

        var env = await RoundTripAsync(_service);

        // 坏 extra_json 与没有元信息同义（GitHubStarExtra 口径），行照收、星字段缺席，不抛。
        var row = Assert.Single(env.Items);
        Assert.Equal("repo-101", row.SourceId);
        Assert.Null(row.StarredAt);
        Assert.Null(row.Language);
    }

    [Fact]
    public async Task Export_NullNotesOmitted_TagsAlwaysWritten()
    {
        await _repo.UpsertAsync(new[] { StarRow(101, "owner/repo", MetaJson("owner/repo"), notes: null) }, CancellationToken.None);

        var json = await _service.ExportAsync(CancellationToken.None);

        // null 字段缺席（WhenWritingNull）；空标签仍写 []——标签是交换面核心字段，缺席会被误读成「没有标签栏」。
        Assert.DoesNotContain("\"notes\"", json);
        Assert.Contains("\"tags\": []", json);
    }

    [Fact]
    public async Task Export_EnvelopeHeader_CamelCaseStable()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "a/b", MetaJson("a/b")),
            StarRow(102, "c/d", MetaJson("c/d")),
        }, CancellationToken.None);

        var json = await _service.ExportAsync(CancellationToken.None);
        var env = JsonSerializer.Deserialize<ExchangeEnvelope>(json)!;

        Assert.Equal("starmark-exchange", env.Format);
        Assert.Equal(1, env.Version);
        Assert.True(env.ExportedAt > 0);
        Assert.Equal(2, env.Items.Count);
        // 头字段在文本侧也是 camelCase——格式契约钉在 JsonPropertyName 上（备份档没有 format 字段，交换档没有校验和，两种格式互不可认）。
        Assert.Contains("\"format\": \"starmark-exchange\"", json);
        Assert.Contains("\"version\": 1", json);
    }

    // ───────────────────────────────────────────────────────────────
    // 片364·P-323 第三刀：导入（读侧）。导出是「拿得走」，导入是「放得回」——
    // 换机器场景（同应用新实例读回交换档）没有读侧就断头。
    // ───────────────────────────────────────────────────────────────

    /// <summary>round-trip 用第二座真库：导入的目标不是导出的源，「换机器」的最小仿真。</summary>
    private static async Task<(ItemRepository Repo, StarExchangeService Service)> SecondDbAsync(string dbPath)
    {
        var factory = new DbConnectionFactory(dbPath);
        new MigrationRunner(factory).EnsureSchema();
        var repo = new ItemRepository(factory);
        return (repo, new StarExchangeService(repo));
    }

    [Fact]
    public async Task Import_RoundTrip_IntoFreshDb_PreservesEverything()
    {
        // 源库：在册 star（标签/笔记/starredAt）＋纪念行——㉝ 的动机本体全带回来
        var seeded = await SeedAndGetAsync(StarRow(101, "owner/repo", MetaJson("owner/repo", starredAt: 100, language: "C#"), notes: "我的笔记"));
        await _repo.SetItemTagsAsync(seeded.Id, new[] { "dotnet", "工具" }, CancellationToken.None);
        await SeedAndGetAsync(StarRow(102, "new/repo", MetaJson("new/repo", starredAt: 999), notes: null));
        await _repo.UpsertAsync(new[]
        {
            new Item
            {
                Type = ItemType.StarMemorial, Source = ItemSources.GitHub, SourceId = "repo-900",
                Title = "gone/repo", Subtitle = "gone/repo", Uri = "https://github.com/gone/repo",
                ExtraJson = MetaJson("gone/repo", starredAt: 555), Notes = "墓志",
                CreatedAt = 10, UpdatedAt = 20, SyncedAt = 10,
            },
        }, CancellationToken.None);
        var json = await _service.ExportAsync(CancellationToken.None);

        var dbPath2 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_exchange2_{System.Guid.NewGuid():N}.db");
        try
        {
            var (repo2, service2) = await SecondDbAsync(dbPath2);
            var result = await service2.ImportAsync(json, CancellationToken.None);

            // 三行全新落库、零跳过（换机器场景：新库本来就一行都没有）
            Assert.Equal(new StarExchangeService.ExchangeImportResult(3, 0), result);
            var all = await repo2.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = int.MaxValue }, CancellationToken.None);
            Assert.Equal(3, all.Count);

            var star = all.Single(i => i.SourceId == "repo-101");
            Assert.Equal(ItemType.GitHubStar, star.Type);
            Assert.Equal("owner/repo", star.Title);
            Assert.Equal("https://github.com/owner/repo", star.Uri);
            Assert.Equal("我的笔记", star.Notes);
            Assert.Equal(new[] { "dotnet", "工具" }, star.Tags);   // 标签真落 tags 表（SetItemTagsAsync 那条腿）
            var meta = GitHubStarExtra.TryReadJson(star.ExtraJson)!;
            Assert.Equal(100, meta.StarredAt);                     // starredAt 放回 extra_json——「最近 star」排序才活着
            Assert.Equal("C#", meta.Language);
            Assert.Equal(100, star.CreatedAt);                     // 档里的时刻原样带回来（时间线是用户数据）
            Assert.Equal(200, star.UpdatedAt);

            var memorial = all.Single(i => i.SourceId == "repo-900");
            Assert.Equal(ItemType.StarMemorial, memorial.Type);    // 纪念行的 type 回来还是纪念行，不会被 GitHubStar 化
            Assert.Equal("墓志", memorial.Notes);

            // starredAt 重建后「最近 star」排序活着：new/repo（999）在 owner/repo（100）前
            var sorted = await repo2.GetAllAsync(new BrowseFilter { TypeFilter = "githubstar", IncludeHidden = true, Limit = int.MaxValue, Sort = "starred" }, CancellationToken.None);
            Assert.True(sorted[0].SourceId == "repo-102" && sorted[1].SourceId == "repo-101",
                "starredAt 没放回 extra_json 的话，这里全库退 updated_at 排序");
        }
        finally
        {
            try { System.IO.File.Delete(dbPath2); } catch { }
        }
    }

    [Fact]
    public async Task Import_ExistingRows_SkippedLocalIntact()
    {
        // 档源库：带着一行旧照（导出那拍的笔记与标签）
        var archiveSide = await SeedAndGetAsync(StarRow(101, "owner/repo", MetaJson("owner/repo"), notes: "档里旧照笔记"));
        await _repo.SetItemTagsAsync(archiveSide.Id, new[] { "档里旧标签" }, CancellationToken.None);
        var json = await _service.ExportAsync(CancellationToken.None);

        var dbPath2 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_exchange2_{System.Guid.NewGuid():N}.db");
        try
        {
            // 本机（目标库）：同一颗业务键已是活数据——笔记与标签都是导入前就有的
            var (repo2, service2) = await SecondDbAsync(dbPath2);
            await repo2.UpsertAsync(new[] { StarRow(101, "owner/repo", MetaJson("owner/repo"), notes: "本机活笔记") }, CancellationToken.None);
            var localRow = (await repo2.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = int.MaxValue }, CancellationToken.None))
                .Single(i => i.SourceId == "repo-101");
            await repo2.SetItemTagsAsync(localRow.Id, new[] { "本机活标签" }, CancellationToken.None);

            var result = await service2.ImportAsync(json, CancellationToken.None);

            // 已有行跳过（本机是活的，档是死照——覆盖＝活数据被旧值冲掉）、新行零条
            Assert.Equal(new StarExchangeService.ExchangeImportResult(0, 1), result);
            var star = (await repo2.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = int.MaxValue }, CancellationToken.None))
                .Single(i => i.SourceId == "repo-101");
            Assert.Equal("本机活笔记", star.Notes);       // 本机行没被死照覆盖
            Assert.Equal(new[] { "本机活标签" }, star.Tags);
        }
        finally
        {
            try { System.IO.File.Delete(dbPath2); } catch { }
        }
    }

    [Fact]
    public async Task Import_NotOurFormat_Rejected()
    {
        var json = "{\"format\": \"someone-elses\", \"version\": 1, \"exportedAt\": 1, \"items\": []}";

        var ex = await Assert.ThrowsAsync<StarMark.Core.Backup.BackupFormatException>(
            () => _service.ImportAsync(json, CancellationToken.None));

        // 先认这是不是我们的档，再谈其余字段——拿错档（备份档/别人的格式）一眼可辨
        Assert.Contains("不是", ex.Reason.Render());
    }

    [Fact]
    public async Task Import_FutureVersion_Rejected()
    {
        var json = await _service.ExportAsync(CancellationToken.None);
        var env = JsonSerializer.Deserialize<ExchangeEnvelope>(json)!;
        env.Version = 2;
        var future = JsonSerializer.Serialize(env);

        var ex = await Assert.ThrowsAsync<StarMark.Core.Backup.BackupFormatException>(
            () => _service.ImportAsync(future, CancellationToken.None));

        // 版本带进消息：用户看得到「档是 v2」而不是一句空话
        Assert.Contains("2", ex.Reason.Render());
    }

    [Fact]
    public async Task Import_CorruptRow_AllOrNothing()
    {
        // 档里一颗好行在前、一条坏行在后（type 越族）——坏行在校验圈就抛，连好行也不落
        await SeedAndGetAsync(StarRow(101, "owner/repo", MetaJson("owner/repo")));
        var json = await _service.ExportAsync(CancellationToken.None);
        var env = JsonSerializer.Deserialize<ExchangeEnvelope>(json)!;
        env.Items.Add(new ExchangeItem
        {
            Type = "bookmark",   // v1 只收星族两型——这行是坏的
            Source = "chrome", SourceId = "bm-1", Title = "x",
            Tags = new System.Collections.Generic.List<string>(),
        });
        var bad = JsonSerializer.Serialize(env);

        var dbPath2 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_exchange2_{System.Guid.NewGuid():N}.db");
        try
        {
            var (repo2, service2) = await SecondDbAsync(dbPath2);
            var ex = await Assert.ThrowsAsync<StarMark.Core.Backup.BackupFormatException>(
                () => service2.ImportAsync(bad, CancellationToken.None));

            // 序号带进消息（第几条坏说得出）；目标库一条都没写——半份导入会让人以为都回来了
            Assert.Contains("2", ex.Reason.Render());
            var count = (await repo2.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = int.MaxValue }, CancellationToken.None)).Count;
            Assert.Equal(0, count);
        }
        finally
        {
            try { System.IO.File.Delete(dbPath2); } catch { }
        }
    }

    /// <summary>交换档是给别的工具读写的对外契约，JSON null 是它们真会写出来的形状：
    /// 与导出侧 <c>WhenWritingNull</c> 的「字段缺席」按同一读法收——null 当缺席，不当崩溃。
    /// 从前这几种 null 形会一路穿到 foreach/Split/Tags 上变成 NRE（界面上只剩「导入失败：Object reference…」）。</summary>
    [Fact]
    public async Task Import_NullShapes_ReadAsAbsent_NotNre()
    {
        // ①items:null＝空档（0 条可导，不是坏档——档里没有条目与档坏了是两回事）
        var empty = await _service.ImportAsync(
            "{\"format\":\"starmark-exchange\",\"version\":1,\"exportedAt\":1,\"items\":null}", CancellationToken.None);
        Assert.Equal(new StarExchangeService.ExchangeImportResult(0, 0), empty);

        // ②行内字段 null＝缺席：title/subtitle/uri 归一空串、tags 归一空表，行照常落库
        var one = await _service.ImportAsync(
            "{\"format\":\"starmark-exchange\",\"version\":1,\"exportedAt\":1,\"items\":[{" +
            "\"type\":\"githubstar\",\"source\":\"github\",\"sourceId\":\"repo-7\"," +
            "\"title\":null,\"subtitle\":null,\"uri\":null,\"tags\":null,\"notes\":null}]}", CancellationToken.None);
        Assert.Equal(new StarExchangeService.ExchangeImportResult(1, 0), one);

        var row = (await _repo.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = int.MaxValue }, CancellationToken.None))
            .Single(i => i.SourceId == "repo-7");
        Assert.Equal(string.Empty, row.Title);
        Assert.Equal(string.Empty, row.Uri);
        Assert.Empty(row.Tags);
        Assert.Equal(string.Empty, GitHubStarExtra.TryReadJson(row.ExtraJson)!.FullName);
    }

    /// <summary>整行 null 是「第几条坏了」而不是 NRE：序号照旧带进消息，整档拒绝（与 type 越族同一臂）。</summary>
    [Fact]
    public async Task Import_NullRow_RejectedWithIndex()
    {
        var bad = "{\"format\":\"starmark-exchange\",\"version\":1,\"exportedAt\":1,\"items\":[null]}";

        var ex = await Assert.ThrowsAsync<StarMark.Core.Backup.BackupFormatException>(
            () => _service.ImportAsync(bad, CancellationToken.None));

        Assert.Contains("1", ex.Reason.Render());
    }

    [Fact]
    public async Task Import_BrokenJson_RejectedAsNotOurs()
    {
        // 坏 JSON 与「不是我们的格式」同一张脸：用户拿错档时不需要区分这两种成因
        var ex = await Assert.ThrowsAsync<StarMark.Core.Backup.BackupFormatException>(
            () => _service.ImportAsync("{bad json", CancellationToken.None));
        Assert.Contains("不是", ex.Reason.Render());
    }
}
