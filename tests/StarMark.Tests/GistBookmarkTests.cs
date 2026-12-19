#nullable enable
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Data;
using StarMark.Integrations.GitHub;

namespace StarMark.Tests;

/// <summary>
/// 片345·P-318 第一刀（gist 收藏·引擎刀）的三面行为：
/// <see cref="GistUrlParser"/>（纯函数：入口定门・user 段丢弃・拒绝族）・
/// <see cref="GitHubClient.GetGistAsync"/>（探针族三态：Ok/NotFound/Unavailable・半截回执不认领・
/// description 可空是合法未知）・<see cref="ItemRepository"/> 收藏读写面（业务键幂等・首收身世不刷・
/// file_names JSON 往返）。API 查询走脚本化 <see cref="HttpMessageHandler"/>（不触网）；仓储走真 SQLite temp 库。
/// </summary>
public sealed class GistBookmarkTests : IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public GistBookmarkTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_gistbookmark_{Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    private static GitHubOptions ConfiguredOptions()
        => new() { Token = "ghp_testtoken", PageSize = 100 };

    // ============================================================
    // 节 A・GistUrlParser：入口定门・user 段丢弃・拒绝族（纯函数）
    // ============================================================

    [Fact]
    public void Parse_BareHash_OldShortFormat_BothLegible()
    {
        // 实测 octocat 的老 gist 是 20 位 hex（账本「32/8」口径按实探修正：8–40 位都收）。
        var parsed = GistUrlParser.TryParse("https://gist.github.com/6cad326836d38bd3a7ae");

        Assert.True(parsed is not null, "裸 hash 网址必须解析成功");
        Assert.Equal("6cad326836d38bd3a7ae", parsed!.Value.GistId);
    }

    [Fact]
    public void Parse_UserSegment_Dropped_SameStar()
    {
        // /{user}/{hash} 的 user 段被消费丢弃——hash 才是身份（user 会改名、会贴错，
        // owner 正身以 GitHub 回执为准），两种长相收进同一个 GistRef。
        var bare = GistUrlParser.TryParse("https://gist.github.com/6cad326836d38bd3a7ae");
        var withUser = GistUrlParser.TryParse("https://gist.github.com/octocat/6cad326836d38bd3a7ae");
        var wrongUser = GistUrlParser.TryParse("https://gist.github.com/somebodyelse/6cad326836d38bd3a7ae");

        Assert.True(bare is not null && withUser is not null && wrongUser is not null);
        Assert.Equal(bare!.Value, withUser!.Value);
        // user 段贴错也收——解析器不拿 user 段说话，404 同 arm 兜底。
        Assert.Equal(bare.Value, wrongUser!.Value);
    }

    [Fact]
    public void Parse_Variants_QueryFragment_Slash_Www_UpperHost_UpperHash_AllSameStar()
    {
        // 同一颗 gist 的几种真实长相（查询串/锚点/末尾斜杠/www/大写 host/大写粘贴串）都得收进同一个 GistRef。
        var variants = new[]
        {
            "https://gist.github.com/6cad326836d38bd3a7ae#file-hello-rb",
            "https://gist.github.com/6cad326836d38bd3a7ae/",
            "https://www.gist.github.com/6cad326836d38bd3a7ae",
            "https://GIST.GITHUB.COM/6cad326836d38bd3a7ae",
            "https://gist.github.com/6CAD326836D38BD3A7AE",       // 大写粘贴串→规范小写，同一颗
            "http://gist.github.com/6cad326836d38bd3a7ae",        // 手打 http 也收（善意门，301 归 https）
        };
        foreach (var v in variants)
        {
            var parsed = GistUrlParser.TryParse(v);
            Assert.True(parsed is not null, $"该长相必须解析成功：{v}");
            Assert.Equal("6cad326836d38bd3a7ae", parsed!.Value.GistId);
        }
    }

    [Fact]
    public void Parse_HashLengthBounds_8To40Hex()
    {
        // 8 位（旧短链下限）收、40 位（SHA-1 上限）收；7 位太短拒（容易误收别的路径段）、41 位拒。
        Assert.True(GistUrlParser.TryParse("https://gist.github.com/01234567") is not null);
        Assert.True(GistUrlParser.TryParse($"https://gist.github.com/{new string('a', 40)}") is not null);
        Assert.True(GistUrlParser.TryParse("https://gist.github.com/0123456") is null);
        Assert.True(GistUrlParser.TryParse($"https://gist.github.com/{new string('a', 41)}") is null);
    }

    [Fact]
    public void Parse_Rejects_NonGistShapes()
    {
        // 拒绝族：不是「gist.github.com 上 1–2 段且末段是 8–40 位 hex」一律 null——不猜近亲
        // （把 repo 网址猜成 gist 收进去，用户下次点开是 404；repo 宇宙归 IssueUrlParser 的地盘）。
        var rejects = new[]
        {
            "https://github.com/dotnet/runtime",                                  // repo 域（不是 gist 域）
            "https://github.com/dotnet/runtime/issues/1",                         // issue 网址
            "https://gist.github.com/octocat",                                    // 纯 user 无 hash
            "https://gist.github.com/discover",                                   // gist 站内页（非 hex）
            "https://gist.github.com/octocat/6cad326836d38bd3a7ae/anotherseg",    // 三段：不是 gist 面
            "https://example.com/6cad326836d38bd3a7ae",                           // 非 gist 域
            "ftp://gist.github.com/6cad326836d38bd3a7ae",                         // 非 http(s) 协议
            "", "   ", "not a url", "gist.github.com/6cad326836d38bd3a7ae",       // 空白/纯文本/裸域
        };
        foreach (var r in rejects)
        {
            Assert.True(GistUrlParser.TryParse(r) is null, $"不该收的收了：「{r}」");
        }
    }

    [Fact]
    public void Parse_Rejects_NonDefaultPort()
    {
        Assert.NotNull(GistUrlParser.TryParse("https://gist.github.com:443/6cad326836d38bd3a7ae"));
        foreach (var r in new[]
        {
            "https://gist.github.com:8443/6cad326836d38bd3a7ae",
            "http://gist.github.com:8080/octocat/6cad326836d38bd3a7ae",
        })
        {
            Assert.True(GistUrlParser.TryParse(r) is null, $"非默认端口不该收：「{r}」");
        }
    }

    [Fact]
    public void Parse_Rejects_EmptyPathSegmentsBetweenSlashes()
    {
        foreach (var r in new[]
        {
            "https://gist.github.com//6cad326836d38bd3a7ae",
            "https://gist.github.com/octocat//6cad326836d38bd3a7ae",
            "https://gist.github.com/octocat/6cad326836d38bd3a7ae//",
        })
        {
            Assert.True(GistUrlParser.TryParse(r) is null, $"空路径段不该收：「{r}」");
        }
    }

    // ============================================================
    // 节 B・GitHubClient.GetGistAsync：探针族三态（脚本 handler・不触网）
    // ============================================================

    private sealed class ScriptedHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;
        public int Requests;
        public string? LastPath;
        public ScriptedHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Requests);
            LastPath = request.RequestUri!.AbsolutePath;
            return Task.FromResult(_respond(request));
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string json)
        => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task GetGist_Ok_ParsesAllLegs_FilesSortedByName()
    {
        // 200 完整回执：id（正身）/description/public/owner.login/files（字典・filename 腿）/updated_at。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"id\":\"6cad326836d38bd3a7ae\",\"description\":\"Hello World examples\",\"public\":true,"
            + "\"owner\":{\"login\":\"octocat\"},"
            + "\"files\":{\"z notes\":{\"filename\":\"z notes.txt\",\"language\":\"Text\"},"
            + "\"hello\":{\"filename\":\"hello.rb\",\"language\":\"Ruby\"},"
            + "\"c\":{\"filename\":\"readme.md\",\"language\":\"Markdown\"}},"
            + "\"updated_at\":\"2026-11-01T10:00:00Z\",\"user\":null}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetGistAsync(new GistRef("6cad326836d38bd3a7ae"), CancellationToken.None);

        Assert.Equal(GistApiStatus.Ok, result.Status);
        Assert.Equal("Hello World examples", result.Description);
        Assert.Equal("octocat", result.Owner);
        Assert.True(result.IsPublic);
        // 文件名读 filename 腿（字典 key 是收藏前的原名，filename 才是现在的名）；
        // 排序确定（同一份输入两次同一个序）：hello.rb < readme.md < z notes.txt（Ordinal）。
        Assert.Equal(new[] { "hello.rb", "readme.md", "z notes.txt" }, result.FileNames);
        Assert.Equal(DateTimeOffset.Parse("2026-11-01T10:00:00Z").ToUnixTimeSeconds(), result.UpdatedAtUnix);
        // REST 端点（GET /gists/{id}——匿名可查 public gist，但项目口径：配了 Token 才发）。
        Assert.Equal("/gists/6cad326836d38bd3a7ae", handler.LastPath);
    }

    [Fact]
    public async Task GetGist_DescriptionNull_IsOk_NotHalfReceipt()
    {
        // description 可空＝合法未知（无名 gist 常见——GitHub 文档明说可空）：⛔ 当半截回执，
        // 它不是回执坏了，是这颗 gist 没起名（清单念「（无名）」是第二刀的事）。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"id\":\"6cad326836d38bd3a7ae\",\"description\":null,\"public\":true,"
            + "\"owner\":{\"login\":\"octocat\"},\"files\":{\"hello.rb\":{\"filename\":\"hello.rb\"}},"
            + "\"updated_at\":\"2026-11-01T10:00:00Z\"}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetGistAsync(new GistRef("6cad326836d38bd3a7ae"), CancellationToken.None);

        Assert.Equal(GistApiStatus.Ok, result.Status);
        Assert.Null(result.Description);
    }

    [Fact]
    public async Task GetGist_OwnerAndUpdatedAtMissing_HonestNulls_StillOk()
    {
        // owner/updated_at 缺＝诚实空 null（⛔ 假名/假时刻填充）——id 在就是 Ok，这两腿是读数不是正身。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"id\":\"6cad326836d38bd3a7ae\",\"public\":false,\"files\":{}}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetGistAsync(new GistRef("6cad326836d38bd3a7ae"), CancellationToken.None);

        Assert.Equal(GistApiStatus.Ok, result.Status);
        Assert.Null(result.Owner);
        Assert.Null(result.UpdatedAtUnix);
        Assert.False(result.IsPublic);       // secret gist（收藏 secret 的是自己那颗——public:false 合法读数）
        Assert.Empty(result.FileNames);      // files 空字典＝「哪些文件」读数的诚实空
    }

    [Fact]
    public async Task GetGist_404_IsNotFound_SecretInvisibleSameArm()
    {
        // 404 是合法答案（贴错 hash/已删/**别人的 secret gist**——只有 owner 带凭证可见，
        // 与「不存在」同 arm，调用方分不清也不需要分清）——与「问失败」分开。
        var handler = new ScriptedHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetGistAsync(new GistRef("00000000000000000000"), CancellationToken.None);

        Assert.Equal(GistApiStatus.NotFound, result.Status);
        Assert.Null(result.Description);
    }

    [Fact]
    public async Task GetGist_5xx_IsUnavailable()
    {
        var handler = new ScriptedHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetGistAsync(new GistRef("6cad326836d38bd3a7ae"), CancellationToken.None);

        Assert.Equal(GistApiStatus.Unavailable, result.Status);
        Assert.Null(result.Description);
    }

    [Fact]
    public async Task GetGist_NotConfigured_Unavailable_NoRequestSent()
    {
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "{\"id\":\"x\"}"));
        using var client = new GitHubClient(new GitHubOptions { Token = "", PageSize = 100 }, new HttpClient(handler));

        var result = await client.GetGistAsync(new GistRef("6cad326836d38bd3a7ae"), CancellationToken.None);

        // 未配 Token＝「这次说不清」：不认领、也 ⛔ 白白发请求（口径同 GetIssueAsync——收藏动作的前提是同步已在跑）。
        Assert.Equal(GistApiStatus.Unavailable, result.Status);
        Assert.Equal(0, handler.Requests);
    }

    [Fact]
    public async Task GetGist_HalfReceipt_MissingId_Unavailable()
    {
        // 200 但缺 id 的半截回执不认领——id 是正身腿（IssueBookmark 拿 title 当正身守卫，
        // gist 的守卫是 id：description 可空不能当正身），拿半截当「问到了」收藏进去是给用户一条假收藏。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK,
            "{\"description\":\"no id here\",\"public\":true}"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetGistAsync(new GistRef("6cad326836d38bd3a7ae"), CancellationToken.None);

        Assert.Equal(GistApiStatus.Unavailable, result.Status);
    }

    [Fact]
    public async Task GetGist_BadJson_Unavailable_NoThrow()
    {
        // 坏 JSON 是半截回执的一种：不崩（收藏路上一颗坏回执不该掀翻调用方）、不认领。
        var handler = new ScriptedHandler(_ => Json(HttpStatusCode.OK, "this is not json at all"));
        using var client = new GitHubClient(ConfiguredOptions(), new HttpClient(handler));

        var result = await client.GetGistAsync(new GistRef("6cad326836d38bd3a7ae"), CancellationToken.None);

        Assert.Equal(GistApiStatus.Unavailable, result.Status);
    }

    // ============================================================
    // 节 C・仓储真库：业务键幂等・首收身世不刷・file_names JSON 往返（temp 库）
    // ============================================================

    private static GistBookmark Row(string gistId, string? description = "D", string? owner = "alice",
        bool isPublic = true, string[]? fileNames = null, long? updatedAtUnix = 1000, long collectedAt = 100)
        => new()
        {
            GistId = gistId,
            Url = $"https://gist.github.com/{gistId}",
            Description = description,
            Owner = owner,
            IsPublic = isPublic,
            FileNames = (fileNames ?? new[] { "a.txt" }).ToList(),
            UpdatedAtUnix = updatedAtUnix,
            CollectedAt = collectedAt,
        };

    [Fact]
    public async Task Bookmark_AddGet_Roundtrip_NewestFirst_AllLegsSurvive()
    {
        await _repo.AddGistBookmarkAsync(Row("bbbb", description: "Second", collectedAt: 200));
        await _repo.AddGistBookmarkAsync(Row("aaaa", description: "First", owner: null,
            isPublic: false, fileNames: new[] { "x.md", "y.py" }, updatedAtUnix: null, collectedAt: 300));
        await _repo.AddGistBookmarkAsync(Row("cccc", description: "Third", collectedAt: 100));

        var rows = await _repo.GetGistBookmarksAsync();

        // 首收时间降序＝新收的在最前（设置页清单卡的自然叙事序）；同拍收的两颗按 gist_id 兜底（确定性）。
        Assert.Equal(new[] { "aaaa", "bbbb", "cccc" }, System.Linq.Enumerable.Select(rows, r => r.GistId));
        // 各腿往返：可空腿 null 是诚实空（owner/updated_at），⛔ 假值填充。
        Assert.Equal("First", rows[0].Description);
        Assert.Null(rows[0].Owner);
        Assert.False(rows[0].IsPublic);
        Assert.Equal(new[] { "x.md", "y.py" }, rows[0].FileNames);      // JSON 数组往返保序
        Assert.Null(rows[0].UpdatedAtUnix);
        Assert.Equal("https://gist.github.com/aaaa", rows[0].Url);
        Assert.Equal(300, rows[0].CollectedAt);
        Assert.Equal("alice", rows[1].Owner);
        Assert.Equal(1000, rows[1].UpdatedAtUnix);
        Assert.Equal(new[] { "a.txt" }, rows[1].FileNames);
    }

    [Fact]
    public async Task Bookmark_ReAdd_RefreshesReads_KeepsFirstCollectedAt()
    {
        await _repo.AddGistBookmarkAsync(Row("6cad326836d38bd3a7ae", description: "Old",
            owner: "alice", fileNames: new[] { "old.rb" }, collectedAt: 100));

        // 重复收藏＝幂等刷新：现况读数（description/owner/is_public/file_names/updated_at）
        // 换成这拍的，首收那拍（身世）不刷。
        await _repo.AddGistBookmarkAsync(Row("6cad326836d38bd3a7ae", description: "New",
            owner: "octocat", isPublic: false, fileNames: new[] { "new.rb", "extra.md" },
            updatedAtUnix: 999, collectedAt: 999));

        var rows = await _repo.GetGistBookmarksAsync();
        Assert.Single(rows);
        Assert.Equal("New", rows[0].Description);
        Assert.Equal("octocat", rows[0].Owner);
        Assert.False(rows[0].IsPublic);
        Assert.Equal(new[] { "new.rb", "extra.md" }, rows[0].FileNames);
        Assert.Equal(999, rows[0].UpdatedAtUnix);
        Assert.Equal(100, rows[0].CollectedAt);      // 首见语义：写一次永不改
    }

    [Fact]
    public async Task Bookmark_Remove_TrueThenFalse_GetEmpty()
    {
        await _repo.AddGistBookmarkAsync(Row("6cad326836d38bd3a7ae"));

        Assert.True(await _repo.RemoveGistBookmarkAsync("6cad326836d38bd3a7ae"));   // 真删掉一行
        Assert.False(await _repo.RemoveGistBookmarkAsync("6cad326836d38bd3a7ae"));  // 本来就不在＝幂等答案
        Assert.Empty(await _repo.GetGistBookmarksAsync());
    }

    [Fact]
    public async Task Bookmark_Remove_DoesNotTouchOtherGists()
    {
        // 业务键单列（gist_id）：删一颗不动另一颗——「取消收藏这颗」不是「清场」。
        await _repo.AddGistBookmarkAsync(Row("aaaa", description: "Keep me"));
        await _repo.AddGistBookmarkAsync(Row("bbbb", description: "Bye"));

        Assert.True(await _repo.RemoveGistBookmarkAsync("bbbb"));

        var left = await _repo.GetGistBookmarksAsync();
        Assert.Single(left);
        Assert.Equal("Keep me", left[0].Description);
    }

    [Fact]
    public async Task Bookmark_DescriptionRefresh_BackToNullIsHonest()
    {
        // 刷新臂整写 description：这拍 GitHub 没给（null，比如改名成无名）就写回 NULL——
        // 「现在没起名」不许被上一拍的旧值顶替。
        await _repo.AddGistBookmarkAsync(Row("aaaa", description: "had a name"));
        await _repo.AddGistBookmarkAsync(Row("aaaa", description: null));

        var rows = await _repo.GetGistBookmarksAsync();
        Assert.Single(rows);
        Assert.Null(rows[0].Description);
    }

    [Fact]
    public async Task Bookmark_EmptyFileNames_RoundtripAsEmpty()
    {
        // 空文件集合（回执 files 空/缺的防御式收）＝'[]' 落库、读回空集合——不是 null 不是缺腿。
        await _repo.AddGistBookmarkAsync(Row("aaaa", fileNames: Array.Empty<string>()));

        var rows = await _repo.GetGistBookmarksAsync();
        Assert.Single(rows);
        Assert.Empty(rows[0].FileNames);
    }

    [Fact]
    public async Task Bookmark_CorruptOrJunkFileNamesJson_ReadsBackDefensively()
    {
        // 注释承诺：坏 JSON＝空集合防御式收（⛔ 掀翻整张收藏卡）；逐元素只收非空串。
        await _repo.AddGistBookmarkAsync(Row("aaaa"));

        using (var conn = _factory.Open())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE gist_bookmarks SET file_names = 'not-json' WHERE gist_id = 'aaaa';";
            cmd.ExecuteNonQuery();
        }
        var corrupt = await _repo.GetGistBookmarksAsync();
        Assert.Empty(corrupt[0].FileNames);

        using (var conn = _factory.Open())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE gist_bookmarks SET file_names = '[\"a.txt\",\"\",null,\"b.md\"]' WHERE gist_id = 'aaaa';";
            cmd.ExecuteNonQuery();
        }
        var junk = await _repo.GetGistBookmarksAsync();
        Assert.Equal(new[] { "a.txt", "b.md" }, junk[0].FileNames);
    }
}
