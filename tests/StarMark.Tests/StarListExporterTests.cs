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
/// 片362·P-324 第一刀（⑪清单导出·markdown 引擎半刀）的真库行为：
/// 行形与排序、stale/隐藏/纪念行排除、空描述行形、方括号转义、语言中性标题。
/// 引擎只产 markdown 文本，本组全链不触文件系统与网络。
/// </summary>
public sealed class StarListExporterTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;
    private readonly StarListExporter _exporter;

    public StarListExporterTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_listexport_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
        _exporter = new StarListExporter(_repo);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    private static string MetaJson(string fullName, long? starredAt = null)
        => JsonSerializer.Serialize(new GitHubStarMeta
        {
            FullName = fullName,
            Owner = "owner",
            Repo = fullName.Contains('/') ? fullName.Split('/', 2)[1] : fullName,
            Archived = false,
            Url = $"https://github.com/{fullName}",
            StarredAt = starredAt,
        });

    private static Item StarRow(long repoId, string fullName, string subtitle = "", long? starredAt = null, string? notes = null)
        => new()
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = $"repo-{repoId}",
            Title = fullName,
            Subtitle = subtitle,
            Uri = $"https://github.com/{fullName}",
            ExtraJson = MetaJson(fullName, starredAt),
            Notes = notes,
            CreatedAt = 100,
            UpdatedAt = 100,
            SyncedAt = 100,
        };

    [Fact]
    public async Task Export_RowShape_TitleLinkAndDescription()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "owner/repo", "A cool repo", starredAt: 1234),
        }, CancellationToken.None);

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 行形：- [title](uri) — description；标题行语言中性带计数
        Assert.Contains("# GitHub Stars (1)", md);
        Assert.Contains("- [owner/repo](https://github.com/owner/repo) — A cool repo", md);
        // 语言中性＝零 i18n 键：标题不随界面语言变（清单读者语言不可知）
    }

    [Fact]
    public async Task Export_RecentStarsFirst_SameOrderAsMainView()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "old/repo", starredAt: 100),
            StarRow(102, "new/repo", starredAt: 999),
        }, CancellationToken.None);

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 「最近 star」排：new 在前——与主界面「最近 Star」同口径（Sort="starred" 那条现成腿）
        Assert.True(md.IndexOf("new/repo", System.StringComparison.Ordinal)
                    < md.IndexOf("old/repo", System.StringComparison.Ordinal));
    }

    [Fact]
    public async Task Export_StaleRows_Excluded()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "live/repo", starredAt: 100),
            StarRow(102, "dead/repo", starredAt: 200),
        }, CancellationToken.None);
        // 对账把 dead/repo 撤下（stale 位）——「失联」在测试里的造法
        await _repo.ReconcileStaleAsync(ItemSources.GitHub, ItemType.GitHubStar,
            new[] { "repo-101" }, CancellationToken.None);

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 分享清单分享的是「值得看的」：死链发出去读者点开是 404——清单的信誉比全量更重要
        Assert.Contains("live/repo", md);
        Assert.DoesNotContain("dead/repo", md);
        Assert.Contains("# GitHub Stars (1)", md);
    }

    [Fact]
    public async Task Export_HiddenAndMemorialRows_Excluded()
    {
        await _repo.UpsertAsync(new[] { StarRow(101, "hidden/repo", starredAt: 100) }, CancellationToken.None);
        var all = await _repo.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = int.MaxValue }, CancellationToken.None);
        await _repo.SetHiddenAsync(all.Single(i => i.SourceId == "repo-101").Id, true, CancellationToken.None);
        await _repo.UpsertAsync(new[]
        {
            new Item
            {
                Type = ItemType.StarMemorial, Source = ItemSources.GitHub, SourceId = "repo-900",
                Title = "gone/repo", Subtitle = "gone/repo", Uri = "https://github.com/gone/repo",
                ExtraJson = MetaJson("gone/repo"), CreatedAt = 1, UpdatedAt = 1, SyncedAt = 1,
            },
        }, CancellationToken.None);

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 隐藏行＝用户自己的浏览面，不该替他公开；纪念行＝type 过滤天然排除（分享的是「在着的」清单，不是墓园名录）
        Assert.Contains("# GitHub Stars (0)", md);
        Assert.DoesNotContain("hidden/repo", md);
        Assert.DoesNotContain("gone/repo", md);
    }

    [Fact]
    public async Task Export_EmptyDescription_OmitsDashTail()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "plain/repo", subtitle: ""),
        }, CancellationToken.None);

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 空描述不带破折号尾巴（行尾挂一个孤零零的「—」比没有还难看）
        Assert.Contains("- [plain/repo](https://github.com/plain/repo)", md);
        Assert.DoesNotContain("—", md);
    }

    [Fact]
    public async Task Export_BracketsInTitleAndDescription_Escaped()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "owner/repo", "Use [v2] not [v1]"),
        }, CancellationToken.None);

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // title 里的 ] 是 markdown 链接文本的结束符，不转义会把链接劈断；描述里的 [v2] 不转义会变成真链接
        Assert.Contains(@"- [owner/repo](https://github.com/owner/repo) — Use \[v2\] not \[v1\]", md);
    }

    [Fact]
    public async Task Export_EmptyLibrary_HeaderOnlyNoCrash()
    {
        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 空库不炸：标题带 0 计数——导出这件事本身不该因「没有 star」失败
        Assert.Equal("# GitHub Stars (0)" + System.Environment.NewLine, md);
    }

    // ───────────────────────────────────────────────────────────────
    // 片363·P-324 第二刀：HTML 渲染。读数口径（stale/隐藏/纪念行排除・「最近 star」排）
    // 与 markdown 共用 GetLiveStarsAsync——上面那组例已罩；本组只罩渲染层独有面：
    // 行形、自包含、HTML 转义、空库骨架。
    // ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task ExportHtml_RowShape_AnchorAndDescription()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "owner/repo", "A cool repo", starredAt: 1234),
        }, CancellationToken.None);

        var html = await _exporter.ExportHtmlAsync(CancellationToken.None);

        // 行形：<li><a href="uri">title</a> <span class="desc">— description</span></li>；标题带计数
        Assert.Contains("<h1>GitHub Stars (1)</h1>", html);
        Assert.Contains("<li><a href=\"https://github.com/owner/repo\">owner/repo</a> <span class=\"desc\">— A cool repo</span></li>", html);
    }

    [Fact]
    public async Task ExportHtml_SelfContained_NoExternalDependencies()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "owner/repo", "desc"),
        }, CancellationToken.None);

        var html = await _exporter.ExportHtmlAsync(CancellationToken.None);

        // 单文件自包含：零 <link>/<script>/@import——依赖外网字体/样式表的清单在离线/被墙环境打开是另一副惨样
        Assert.DoesNotContain("<link", html);
        Assert.DoesNotContain("<script", html);
        Assert.DoesNotContain("@import", html);
        // 骨架齐全：doctype＋viewport（手机上打开不至于字缩成蚂蚁）
        Assert.StartsWith("<!DOCTYPE html>", html);
        Assert.Contains("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">", html);
    }

    [Fact]
    public async Task ExportHtml_HtmlSpecials_EscapedEverywhere()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "owner/repo", "a & b <script>alert(1)</script> \"q\""),
        }, CancellationToken.None);

        var html = await _exporter.ExportHtmlAsync(CancellationToken.None);

        // 清单是发出去给人打开的文件：description 里的 <script> 不转义＝注入；
        // &amp; 必须第一个换（先换别的会把它造出来）；引号不换会劈断 href/text 属性
        Assert.Contains("a &amp; b &lt;script&gt;alert(1)&lt;/script&gt; &quot;q&quot;", html);
        Assert.DoesNotContain("<script>alert", html);
    }

    [Fact]
    public async Task ExportHtml_DescriptionWithBracketsAndBackslashes_IsNotMarkdownEscaped()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "owner/repo", "Use [v2] C:\\Tools\nnext"),
        }, CancellationToken.None);

        var html = await _exporter.ExportHtmlAsync(CancellationToken.None);

        // HTML 文本不需要 Markdown 方括号/反斜杠转义：SanitizeDescription 会把 [ ] 和 \ 加上可见反斜杠
        Assert.Contains("<span class=\"desc\">— Use [v2] C:\\Tools next</span>", html);
        Assert.DoesNotContain(@"\[v2\]", html);
        Assert.DoesNotContain(@"C:\\Tools", html);
    }

    [Fact]
    public async Task ExportHtml_EmptyDescription_OmitsDashTail()
    {
        await _repo.UpsertAsync(new[]
        {
            StarRow(101, "plain/repo", subtitle: ""),
        }, CancellationToken.None);

        var html = await _exporter.ExportHtmlAsync(CancellationToken.None);

        // 与 markdown 同规：空描述不带破折号尾巴（孤零零的「—」挂着比没有还难看）
        Assert.Contains("<li><a href=\"https://github.com/plain/repo\">plain/repo</a></li>", html);
    }

    [Fact]
    public async Task ExportHtml_EmptyLibrary_SkeletonNoCrash()
    {
        var html = await _exporter.ExportHtmlAsync(CancellationToken.None);

        // 空库不炸：完整骨架带 0 计数——与 markdown 同规，导出这件事本身不该因「没有 star」失败
        Assert.Contains("<h1>GitHub Stars (0)</h1>", html);
        Assert.Contains("<ul>" + System.Environment.NewLine + "</ul>", html);
        Assert.EndsWith("</html>" + System.Environment.NewLine, html);
    }
}
