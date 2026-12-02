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
/// 片360·P-323 第一刀（㉝交换格式引擎）的真库行为：星族两型收录面（在册 star／纪念行／隐藏行）、
/// 非星行排除、坏 extra_json 容错、null 字段缺席形（WhenWritingNull）、信封头与 camelCase 契约。
/// 引擎只产 JSON 文本，本组全链不触文件系统与网络。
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
        // 头字段在文本侧也是 camelCase——格式契约钉在 JsonPropertyName 上，与仓内备份档（PascalCase）刻意区分。
        Assert.Contains("\"format\": \"starmark-exchange\"", json);
        Assert.Contains("\"version\": 1", json);
    }
}
