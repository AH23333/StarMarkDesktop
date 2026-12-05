#nullable enable
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Abstractions.Clipboard;
using StarMark.Data;
using StarMark.Integrations.Clipboard;

namespace StarMark.Tests;

/// <summary>
/// 片390·P-336 余刀「自动挂」的<b>裁决链身份断言</b>（真库）：<see cref="ClipboardExcerpt.AttachAsync"/>
/// 的七臂互斥与落库形状——闸门口径＝手贴面（ExcerptActions）的自动化，不是第二套：Trim・
/// 空跳过・<see cref="ExcerptPolicy.MaxChars"/> 拒收 ⛔ 截断・重复 Ordinal 判・目标条目在不在。
/// <para>watcher 那侧只测臂的易失语义（收/放/Stop 收回）——真实 WM_CLIPBOARDUPDATE 轮次是真机验收的事，
/// 单测冒充不了（<see cref="ClipboardWatcher.IsRunning"/> 的自述明言这一点）。</para>
/// <para>词与接线那一侧由 <c>ExcerptAutoUiGateTests</c> 钉（片390）。</para>
/// </summary>
public sealed class ExcerptAutoTests : System.IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;

    public ExcerptAutoTests()
    {
        _dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"starmark_excerpt_auto_{System.Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
    }

    public void Dispose()
    {
        try { System.IO.File.Delete(_dbPath); } catch { }
        try { System.IO.File.Delete(_dbPath + "-wal"); } catch { }
        try { System.IO.File.Delete(_dbPath + "-shm"); } catch { }
    }

    /// <summary>种一颗真条目（裁决链里有 GetByIdAsync 在不在那道门——孤儿臂不挂孤儿摘抄）。</summary>
    private async Task<long> SeedItemAsync(string title)
    {
        var item = new Item
        {
            Type = ItemType.Bookmark,
            Source = "test",
            SourceId = "auto-" + System.Guid.NewGuid().ToString("N"),
            Title = title,
            Uri = "https://example.com/x",
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        };
        await _repo.UpsertAsync(new[] { item }, CancellationToken.None);
        return item.Id;
    }

    // ============================================================
    // 节 A・裁决链七臂互斥（真库落不落得住）
    // ============================================================

    [Fact]
    public async Task Attach_TextFrame_AddsRowWithGivenNowSeconds()
    {
        var id = await SeedItemAsync("研究对象");

        var outcome = await ClipboardExcerpt.AttachAsync(
            _repo, id, "SELECT id FROM items;", ClipboardEntry.FormatText, 5000, CancellationToken.None);

        Assert.Equal(ExcerptAttachOutcome.Attached, outcome);
        var rows = await _repo.GetItemExcerptsAsync(id, CancellationToken.None);
        var row = Assert.Single(rows);
        Assert.Equal("SELECT id FROM items;", row.Content);
        Assert.Equal(5000, row.CreatedAt);   // 钟是调用方给的——测试才能钉 created_at
    }

    [Fact]
    public async Task Attach_FilesFrame_SkippedNotText_NoRow()
    {
        var id = await SeedItemAsync("研究对象");

        // 文件清单帧（历史路 raw 非空、format=files）不挂：摘抄是「关键代码片段」文本。
        var outcome = await ClipboardExcerpt.AttachAsync(
            _repo, id, "C:\\a.cs\nC:\\b.cs", ClipboardEntry.FormatFiles, 5000, CancellationToken.None);

        Assert.Equal(ExcerptAttachOutcome.SkippedNotText, outcome);
        Assert.Empty(await _repo.GetItemExcerptsAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task Attach_BelowMinCharsOrWhitespace_SkippedByPolicy()
    {
        var id = await SeedItemAsync("研究对象");

        // 过短（< MinStoredChars=2）与全空白：ClipboardPolicy.ShouldRecord 那道先挡——
        // 这条腿复判同一道门，不是第二套口径。
        Assert.Equal(ExcerptAttachOutcome.SkippedByPolicy, await ClipboardExcerpt.AttachAsync(
            _repo, id, "a", ClipboardEntry.FormatText, 5000, CancellationToken.None));
        Assert.Equal(ExcerptAttachOutcome.SkippedByPolicy, await ClipboardExcerpt.AttachAsync(
            _repo, id, "   ", ClipboardEntry.FormatText, 5000, CancellationToken.None));
        Assert.Empty(await _repo.GetItemExcerptsAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task Attach_OverMaxChars_RejectedNotTruncated()
    {
        var id = await SeedItemAsync("研究对象");

        // 超线拒收 ⛔ 截断：用户以为存全了、翻出来只有半句，比拒收糟糕得多（手贴面同一句回执逻辑）。
        var tooLong = new string('x', ExcerptPolicy.MaxChars + 1);
        Assert.Equal(ExcerptAttachOutcome.SkippedTooLong, await ClipboardExcerpt.AttachAsync(
            _repo, id, tooLong, ClipboardEntry.FormatText, 5000, CancellationToken.None));
        Assert.Empty(await _repo.GetItemExcerptsAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task Attach_DuplicateOrdinal_SecondSkipped_SingleRow()
    {
        var id = await SeedItemAsync("研究对象");

        Assert.Equal(ExcerptAttachOutcome.Attached, await ClipboardExcerpt.AttachAsync(
            _repo, id, "同一段关键代码", ClipboardEntry.FormatText, 5000, CancellationToken.None));
        // 同一帧再来（另一天复制同一段）：一段挂过就够——Ordinal 判，不另起一行。
        Assert.Equal(ExcerptAttachOutcome.SkippedDuplicate, await ClipboardExcerpt.AttachAsync(
            _repo, id, "同一段关键代码", ClipboardEntry.FormatText, 9000, CancellationToken.None));
        Assert.Single(await _repo.GetItemExcerptsAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task Attach_Duplicate_CatchesManualPasteRow_CrossPathSameVerdict()
    {
        var id = await SeedItemAsync("研究对象");

        // 跨路同判：手贴面先挂的那段，自动路再来同一帧也得认——闸门是同一套，
        // 两条路各存各的形状就互相看不见了。
        await _repo.AddItemExcerptAsync(id, "手贴先挂的", 1000, CancellationToken.None);
        Assert.Equal(ExcerptAttachOutcome.SkippedDuplicate, await ClipboardExcerpt.AttachAsync(
            _repo, id, "手贴先挂的", ClipboardEntry.FormatText, 5000, CancellationToken.None));
        Assert.Single(await _repo.GetItemExcerptsAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task Attach_CrlfFoldedToLf_Trimmed_StorageShapeMatchesPolicy()
    {
        var id = await SeedItemAsync("研究对象");

        // 归一口径＝历史路同款（NormalizeText：CRLF 折 LF＋Trim）——落库形状钉死，
        // 防某天有人把这条腿改成存原文（与手贴形状岔开＝跨路重复判失效）。
        Assert.Equal(ExcerptAttachOutcome.Attached, await ClipboardExcerpt.AttachAsync(
            _repo, id, "  line1\r\nline2  ", ClipboardEntry.FormatText, 5000, CancellationToken.None));
        var row = Assert.Single(await _repo.GetItemExcerptsAsync(id, CancellationToken.None));
        Assert.Equal("line1\nline2", row.Content);
    }

    [Fact]
    public async Task Attach_TargetItemMissing_SkippedTargetMissing_NoOrphanRow()
    {
        // 研究对象中途被删：不挂（无外键是这族表的宽容，不是这条路的许可——挂上去就是
        // 一行读侧永远查不见的孤儿）；臂收回由 watcher 裁决（它才知道臂是谁开的）。
        Assert.Equal(ExcerptAttachOutcome.SkippedTargetMissing, await ClipboardExcerpt.AttachAsync(
            _repo, 987_654, "孤儿目标不该挂上", ClipboardEntry.FormatText, 5000, CancellationToken.None));
        Assert.Empty(await _repo.GetItemExcerptsAsync(987_654, CancellationToken.None));
    }

    [Fact]
    public async Task Attach_ZeroOrNegativeTarget_SkippedNoTarget()
    {
        // 臂没收拢（0）与负值（防御）：连目标都没有，谈不上挂。
        Assert.Equal(ExcerptAttachOutcome.SkippedNoTarget, await ClipboardExcerpt.AttachAsync(
            _repo, 0, "没有目标", ClipboardEntry.FormatText, 5000, CancellationToken.None));
        Assert.Equal(ExcerptAttachOutcome.SkippedNoTarget, await ClipboardExcerpt.AttachAsync(
            _repo, -1, "负目标", ClipboardEntry.FormatText, 5000, CancellationToken.None));
    }

    // ============================================================
    // 节 B・watcher 臂的易失语义（收/放/Stop 收回）
    // ============================================================

    [Fact]
    public void Watcher_ArmDefaultsToZero_SetGetRoundTrip_StopClearsIt()
    {
        // 不 TryStart（不建 Win32 监听窗）也能测臂的易失语义——臂是 long 字段，与窗口无关。
        using var watcher = new ClipboardWatcher(_repo);
        Assert.Equal(0, watcher.AutoExcerptItemId);   // 默认没收拢

        watcher.AutoExcerptItemId = 42;
        Assert.Equal(42, watcher.AutoExcerptItemId);  // UI 线程收拢、线程池读（volatile long）

        watcher.Stop();
        Assert.Equal(0, watcher.AutoExcerptItemId);   // 关剪贴板历史＝臂跟着收回（最保守的关法）
    }
}
