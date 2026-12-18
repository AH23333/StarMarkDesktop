#nullable enable
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Core.Exchange;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 片378·P-332 谱⑲「每周 digest」的真库行为：滚动七天窗口、三节结构（动态／新增／重温推荐）、
/// 事件名与证据行复用唯一主人、空态、转义。引擎只产 markdown 文本，本组全链不触文件系统与网络。
/// <para>期望串全部<b>现算</b>（<see cref="LocMessage"/>／<see cref="DateTimeText"/> 同一颗出口）——
/// ⛔ 抄成品句进断言：词面跟随 UI 语言（与清单导出的语言中性刻意分岔），抄了句子换语言测试就翻脸。</para>
/// </summary>
[Collection("LocaleGlobal")]
public sealed class WeeklyDigestExporterTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;
    private readonly WeeklyDigestExporter _exporter;

    public WeeklyDigestExporterTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_digest_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
        _exporter = new WeeklyDigestExporter(_repo);
    }

    public void Dispose() { try { System.IO.File.Delete(_dbPath); } catch { } }

    private Task LogAsync(ActivityKind kind, string title, string? uri = null)
        => _repo.LogActivityAsync(kind, null, title, uri, CancellationToken.None);

    /// <summary>测试里造不出任意时刻的活动（LogActivityAsync 一律 now）——直接 UPDATE 那一列（片376 同款）。</summary>
    private void RawUpdate(string sql, params (string Name, object Value)[] args)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args)
            cmd.Parameters.AddWithValue(name, value);
        cmd.ExecuteNonQuery();
    }

    private Task<long> AddStarAsync(string repo, string title)
        => _repo.RecordItemAsync(new Item
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = repo,
            Title = title,
            Uri = "https://github.com/" + repo,
        }, CancellationToken.None);

    [Fact]
    public async Task RollingWindow_CoversTheLastSevenDays_DropsOlderEvents()
    {
        await LogAsync(ActivityKind.StarAdd, "fresh/repo", "https://github.com/fresh/repo");
        await LogAsync(ActivityKind.ItemModify, "stale-event/repo", "https://github.com/stale-event/repo");
        // 把第二条拨到八天前：滚动窗口（生成那一刻往回七天）该把它留在门外——
        // ⛔ 日历周的坑就是它要躲的（周中生成只盖住两三天）
        RawUpdate("UPDATE activity SET at = @old WHERE title = @title;",
            ("@old", DateTimeOffset.UtcNow.AddDays(-8).ToUnixTimeSeconds()),
            ("@title", "stale-event/repo"));

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        Assert.Contains("fresh/repo", md);
        Assert.DoesNotContain("stale-event/repo", md);
        // 范围行：yyyy-MM-dd ~ yyyy-MM-dd（Day 那颗，纯数字 Invariant——日期格式唯一主人；
        // \r?$ 吞 CRLF 行尾——AppendLine 在 Windows 上落 \r\n）
        Assert.Matches(new Regex(@"^\d{4}-\d{2}-\d{2} ~ \d{4}-\d{2}-\d{2}\r?$", RegexOptions.Multiline), md);
    }

    [Fact]
    public async Task RollingWindow_DropsFutureEventsBeyondNow()
    {
        await LogAsync(ActivityKind.StarAdd, "future/repo", "https://github.com/future/repo");
        // 滚动窗是「生成那一刻往回 7×24 小时」的闭区间 [now-7d, now]——未来时刻在窗外
        RawUpdate("UPDATE activity SET at = @future WHERE title = @title;",
            ("@future", DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds()),
            ("@title", "future/repo"));

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        Assert.DoesNotContain("future/repo", md);
    }

    [Fact]
    public async Task ActivitySection_RendersMinuteKindLabelAndLinkedTitle()
    {
        await LogAsync(ActivityKind.StarAdd, "owner/repo", "https://github.com/owner/repo");
        var at = (await _repo.GetActivityAsync(10, CancellationToken.None)).Single().At;

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 行形：- {到分} {事件名} — [标题](uri)。时刻先换本地再走 Minute（列表里什么时辰值一律这一颗），
        // 事件名走唯一主人 ActivityKindText 那颗键
        var expected = "- " + DateTimeText.Minute(DateTimeOffset.FromUnixTimeSeconds(at).ToLocalTime())
            + " " + LocMessage.Of("activity.kind.starAdd").Render()
            + " — [owner/repo](https://github.com/owner/repo)";
        Assert.Contains(expected, md);
    }

    [Fact]
    public async Task NewStarsSection_ListsOnlyStarAddEventsOfTheWeek()
    {
        await LogAsync(ActivityKind.StarAdd, "new/repo", "https://github.com/new/repo");
        await LogAsync(ActivityKind.StarRemove, "gone/repo", "https://github.com/gone/repo");

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 新增节只收 StarAdd：同一颗标题在动态节（带时刻行）与新增节（裸链接）各一次
        Assert.Equal(2, md.Split("[new/repo]").Length - 1);
        // StarRemove 不是新增：gone/repo 只进动态节，不进新增节
        Assert.Equal(1, md.Split("[gone/repo]").Length - 1);
    }

    [Fact]
    public async Task RevisitSection_TakesForgottenStarsWithEvidenceLine()
    {
        var openedId = await AddStarAsync("repo-opened", "久未造访");
        RawUpdate("UPDATE items SET last_opened_at = @t WHERE id = @id;",
            ("@t", DateTimeOffset.UtcNow.AddDays(-90).ToUnixTimeSeconds()),
            ("@id", openedId));
        await AddStarAsync("repo-never", "从未打开的星");

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 证据行复用每日 star 卡那两颗句子（上次打开 {相对}／从未打开过）：同一事实同一句话
        var at = DateTimeOffset.UtcNow.AddDays(-90).ToUnixTimeSeconds();
        var expectedOpened = LocMessage.Of("widget.dailystar.lastOpenedAt",
            DateTimeText.Relative(at, DateTimeOffset.UtcNow, TimeZoneInfo.Local)).Render();
        Assert.Contains("久未造访", md);
        Assert.Contains(expectedOpened, md);
        Assert.Contains(LocMessage.Of("widget.dailystar.neverOpened").Render(), md);
    }

    [Fact]
    public async Task RevisitSection_CapsAtFiveSuggestions()
    {
        for (var i = 1; i <= 7; i++)
            await AddStarAsync($"repo-{i}", $"star-{i}");

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 纯遗忘序（从未打开并列时按 updated_at、id 兜底＝插入序）取前 5 颗：6、7 不进推荐——
        // 周报是「值得看的那几颗」，不是遗忘序全量清单
        foreach (var i in new[] { 1, 2, 3, 4, 5 })
            Assert.Contains($"star-{i}", md);
        foreach (var i in new[] { 6, 7 })
            Assert.DoesNotContain($"star-{i}", md);
    }

    [Fact]
    public async Task EmptyLibrary_AllThreeSectionsFallToTheirEmptyStates()
    {
        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // 空库不炸：三节结构恒定（空节照常落成念空态——如实说「没有」也是周报的一部分），
        // 标题/节名/空态/页脚全部现算（同一批出口）
        Assert.Contains("# " + LocMessage.Of("digest.weekly").Render(), md);
        Assert.Contains("## " + LocMessage.Of("digest.section.activity", 0).Render(), md);
        Assert.Contains("## " + LocMessage.Of("digest.section.new", 0).Render(), md);
        Assert.Contains("## " + LocMessage.Of("digest.section.revisit", 0).Render(), md);
        Assert.Contains("- " + LocMessage.Of("digest.empty.activity").Render(), md);
        Assert.Contains("- " + LocMessage.Of("digest.empty.new").Render(), md);
        Assert.Contains("- " + LocMessage.Of("digest.empty.revisit").Render(), md);
        Assert.Contains("*" + LocMessage.Of("digest.footer").Render() + "*", md);
    }

    [Fact]
    public async Task BracketsInTitles_AreEscapedInsideLinks()
    {
        await LogAsync(ActivityKind.StarAdd, "Use [v2] not [v1]", "https://github.com/owner/repo");

        var md = await _exporter.ExportMarkdownAsync(CancellationToken.None);

        // title 里的 ] 是 markdown 链接文本的结束符，不转义会把链接劈断（MarkdownText 唯一主人）
        Assert.Contains(@"[Use \[v2\] not \[v1\]](https://github.com/owner/repo)", md);
    }
}
