#nullable enable
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using StarMark.Abstractions;
using StarMark.Abstractions.Backup;
using StarMark.Core.Backup;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// 备份与恢复（P0-2）的核心契约：
/// 1) 导出→导入在标准库之间完整往返（条目 / 用户元数据 / 标签 / 关联）；
/// 2) 合并不丢现有条目、覆盖清空后仅留备份内容；
/// 3) 校验和前置——损坏或被篡改直接拒绝。
/// </summary>
public sealed class BackupServiceTests : IDisposable
{
    private readonly string _db1;
    private readonly string _db2;
    private readonly string _snapshotDir;
    private readonly string _widgetsPath;

    public BackupServiceTests()
    {
        _db1 = Path.Combine(Path.GetTempPath(), $"starmark_bk1_{Guid.NewGuid():N}.db");
        _db2 = Path.Combine(Path.GetTempPath(), $"starmark_bk2_{Guid.NewGuid():N}.db");
        _snapshotDir = Path.Combine(Path.GetTempPath(), $"starmark_snap_{Guid.NewGuid():N}");
        _widgetsPath = Path.Combine(Path.GetTempPath(), $"starmark_wg_{Guid.NewGuid():N}.json");
        Directory.CreateDirectory(_snapshotDir);
        // 把恢复前快照重定向到临时目录，避免污染真实 %LOCALAPPDATA%
        BackupService.SnapshotDirectoryOverride = _snapshotDir;
    }

    public void Dispose()
    {
        BackupService.SnapshotDirectoryOverride = null;
        foreach (var p in new[] { _db1, _db2 })
        {
            try { File.Delete(p); } catch { }
            try { File.Delete(p + "-wal"); } catch { }
            try { File.Delete(p + "-shm"); } catch { }
        }
        foreach (var suffix in new[] { "", ".bak", ".tmp" })
        {
            try { File.Delete(_widgetsPath + suffix); } catch { }
        }
        try { Directory.Delete(_snapshotDir, recursive: true); } catch { }
    }

    private sealed record Ctx(DbConnectionFactory Factory, ItemRepository Items, BackupService Backup);

    private static Ctx Seed(string dbPath)
    {
        var factory = new DbConnectionFactory(dbPath);
        new MigrationRunner(factory).EnsureSchema();
        var items = new ItemRepository(factory);
        var backup = new BackupService(new BackupRepository(factory));
        return new Ctx(factory, items, backup);
    }

    private static async Task<Item> UpsertAsync(ItemRepository repo, string source, string sourceId, string title)
    {
        var item = new Item
        {
            Type = ItemType.Bookmark,
            Source = source,
            SourceId = sourceId,
            Title = title,
            Uri = "https://example.com/" + sourceId,
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        };
        await repo.UpsertAsync(new[] { item }, CancellationToken.None);
        return item;
    }

    [Fact]
    public async Task ExportAndRestore_RoundTripsItemsUserStateTagsAndLinks()
    {
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "a1", "笔记标题");
        await src.Items.SetNoteAsync(item.Id, "我的笔记", CancellationToken.None);
        await src.Items.SetPinnedAsync(item.Id, true, CancellationToken.None);
        await src.Items.AddTagAsync(item.Id, "重要", CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        // 恢复到全新空库：行 id 会变，必须靠 (source, source_id) 关联
        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.ItemsRestored);
        Assert.Equal(1, rr.UserStatesRestored); // 隐藏/置顶/笔记
        Assert.Equal(1, rr.TagsRestored);
        Assert.Equal(1, rr.LinksRestored);

        var all = await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        var restored = Assert.Single(all);
        Assert.Equal("我的笔记", restored.Notes);
        Assert.True(restored.Pinned);
        var tags = await dst.Items.GetTagsForItemAsync(restored.Id, CancellationToken.None);
        Assert.Contains("重要", tags);
    }

    /// <summary>
    /// 片392·P-336 余刀「摘抄进 FTS」：还原收尾走 ReindexAllSearchTextAsync 全表重算——
    /// 摘抄 token 必须在重算口径里，否则还原后摘抄永远搜不到（摘抄无同步自愈臂：
    /// 手动/书签条目不同步，抹了永不回来）。导出→还原端到端钉死这条链。
    /// </summary>
    [Fact]
    public async Task RestoreKeepsExcerptsSearchable_FullRebuildIncludesExcerptTokens()
    {
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "ex1", "摘抄还原标题");
        await src.Items.AddItemExcerptAsync(item.Id, "rebuildproof 独有词", 1000, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        Assert.True(rr.Success);

        var hit = await dst.Items.SearchAsync("rebuildproof", new SearchFilter { MaxResults = 10 }, CancellationToken.None);
        Assert.Single(hit.Items);
    }

    [Fact]
    public async Task ImportItems_SlicesAcross200BatchBoundary()
    {
        // 钉死 BackupRepository.ImportItemsAsync 的 200 条分批（私有 Slice）在批边界处不重不漏：
        // 250 = 首批满 200 + 尾批 50。Slice 若少切/越界/尾批 off-by-one/负容量，本测以总数+跨边界抽样显形。
        // （Slice 的负容量路径在当前唯一调用方 for(i=0;i<items.Count;i+=batch) 下不可达——offset 恒 < Count、
        //  count 恒为常量 200 故 n∈[1,200]；本测固化该批边界契约以防将来改循环/批大小悄悄破坏切分。）
        var ctx = Seed(_db1);
        const int total = 250;
        var items = new System.Collections.Generic.List<Item>();
        for (int i = 1; i <= total; i++)
        {
            items.Add(new Item
            {
                Type = ItemType.Bookmark,
                Source = "test",
                SourceId = "bulk" + i,
                Title = "条" + i,
                Uri = "https://example.com/bulk" + i,
                CreatedAt = 1000 + i,
            });
        }

        var repo = new BackupRepository(ctx.Factory);
        await repo.ImportItemsAsync(items, CancellationToken.None);

        var all = await ctx.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        Assert.Equal(total, all.Count);

        // 无重复：Slice 切分不得重漏（配合 items UNIQUE(source,source_id)）
        var seen = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        foreach (var it in all) Assert.True(seen.Add(it.SourceId), $"重复 source_id: {it.SourceId}");
        Assert.Contains("bulk200", seen); // 首批末
        Assert.Contains("bulk201", seen); // 次批首（跨 200 边界）
        Assert.Contains("bulk250", seen); // 尾批末（部分批的收尾）
    }

    [Fact]
    public async Task Restore_PreservesCjkTagWordSearch()
    {
        // D5 回归：导出条目不带 Tags 集合，还原只补 item_tags 关联行不足以把标签词烘进 search_text。
        // 若不收尾重建，还原后按标签词（标题/笔记里都没有它）做中文全文检索会失灵。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "t1", "季度报告");   // 标题不含标签词
        await src.Items.AddTagAsync(item.Id, "重要资料", CancellationToken.None);
        // 前提：源库本身可按标签词搜到
        Assert.Contains((await src.Items.SearchAsync("重要", new SearchFilter { MaxResults = 20 }, CancellationToken.None)).Items,
                        i => i.Title == "季度报告");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        Assert.True(rr.Success);

        // 关键断言：还原后目标库仍能按标签词「重要」全文召回
        var hits = await dst.Items.SearchAsync("重要", new SearchFilter { MaxResults = 20 }, CancellationToken.None);
        Assert.Contains(hits.Items, i => i.Title == "季度报告");
    }

    [Fact]
    public async Task Restore_PreservesCjkNoteSearch_OnUntaggedItem()
    {
        // AE-2 回归：ImportUserStateAsync 用裸 UPDATE SET notes 改正文却不重算 search_text，
        // 旧的还原收尾只重建「带标签的行」→ 未打标签条目还原进来的笔记永远搜不到。
        // 全表重算后应能按笔记词召回。笔记词刻意与标题/标签都不同，确保命中的确是笔记贡献。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "n1", "普通标题");   // 不打标签
        await src.Items.SetNoteAsync(item.Id, "紫水晶收藏笔记", CancellationToken.None);
        // 前提：源库本身可按笔记词搜到
        Assert.Contains((await src.Items.SearchAsync("紫水晶", new SearchFilter { MaxResults = 20 }, CancellationToken.None)).Items,
                        i => i.Title == "普通标题");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        Assert.True(rr.Success);

        // 关键断言：还原后目标库仍能按笔记词「紫水晶」全文召回（未打标签行）
        var hits = await dst.Items.SearchAsync("紫水晶", new SearchFilter { MaxResults = 20 }, CancellationToken.None);
        Assert.Contains(hits.Items, i => i.Title == "普通标题");
    }

    [Fact]
    public async Task Restore_Replace_ClearsExistingItems()
    {
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "src", "a1", "来自备份");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        await UpsertAsync(dst.Items, "dst", "b1", "现有条目");

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None);

        Assert.True(rr.Success);
        var all = await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        var only = Assert.Single(all);
        Assert.Equal("src", only.Source);
        Assert.Equal("a1", only.SourceId);
    }

    [Fact]
    public async Task Restore_Merge_KeepsExistingItems()
    {
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "src", "a1", "来自备份");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        await UpsertAsync(dst.Items, "dst", "b1", "现有条目");

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        var all = await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        Assert.Equal(2, all.Count);
        Assert.Contains(all, i => i.Source == "src" && i.SourceId == "a1");
        Assert.Contains(all, i => i.Source == "dst" && i.SourceId == "b1");
    }

    [Fact]
    public async Task ReadAsync_RejectsTamperedPayload()
    {
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "test", "a1", "原始标题");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        // 篡改载荷但保留原校验和——读入时必须被拒绝
        var text = await File.ReadAllTextAsync(file);
        text = text.Replace("原始标题", "篡改标题");
        await File.WriteAllTextAsync(file, text);

        await Assert.ThrowsAsync<BackupFormatException>(
            () => BackupService.ReadAsync(file, CancellationToken.None));
    }

    [Fact]
    public async Task ReadAsync_RejectsWrongAppId()
    {
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(file,
            "{\"app\":\"some-other-app\",\"version\":1,\"exportedAt\":0,\"checksum\":\"\",\"payload\":{}}");

        await Assert.ThrowsAsync<BackupFormatException>(
            () => BackupService.ReadAsync(file, CancellationToken.None));
    }

    [Fact]
    public async Task ReadAsync_RejectsFutureVersion()
    {
        // 契约护栏：前向兼容闸门（BackupService.ReadAsync:106）——高于当前支持版本的备份必须被拒，
        // 否则旧版会用自己不认识的 schema 半导入未来备份、静默丢弃其新增字段（比"直接失败"更坏）。
        // 版本校验(:106)在校验和校验(:110)之前，故用正确 app 段 + 空 checksum 即命中版本分支；
        // 再断言抛出的<b>是那一句拒绝</b>（键名），以防该断言实际是被校验和不匹配那一支抛出的（那样等于没钉住版本闸门）。
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(file,
            $"{{\"app\":\"{BackupEnvelope.AppId}\",\"version\":{BackupEnvelope.CurrentVersion + 1},\"exportedAt\":0,\"checksum\":\"\",\"payload\":{{}}}}");

        var ex = await Assert.ThrowsAsync<BackupFormatException>(
            () => BackupService.ReadAsync(file, CancellationToken.None));
        Assert.Equal("settings.data.backup.tooNew", ex.Reason.Key);
        // 两个版本号都从实参进槽：句子⛔ 写死数字（那才是"旧版不认识未来"这句话的两个主角）。
        Assert.Equal(BackupEnvelope.CurrentVersion + 1, Convert.ToInt32(LocAssert.Arg(ex.Reason, 0)!));
        Assert.Equal(BackupEnvelope.CurrentVersion, Convert.ToInt32(LocAssert.Arg(ex.Reason, 1)!));
    }

    /// <summary>
    /// payload 显式为 null 且校验和恰好等于「null」规范序列化的哈希：读取闸必须按载荷缺失拒绝，
    /// ⛔ 放行成 Payload=null 的信封——UI 在读取后立刻调 <see cref="BackupService.Summarize"/> 取确认框计数，
    /// 那一格会当场 NRE，轮不到 RestoreAsync 的 ValidatePayload。
    /// </summary>
    [Fact]
    public async Task ReadAsync_RejectsNullPayloadEvenWhenChecksumMatchesItsHash()
    {
        var checksum = BackupService.ComputeChecksum(null!);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(file,
                $"{{\"app\":\"{BackupEnvelope.AppId}\",\"version\":{BackupEnvelope.CurrentVersion},\"exportedAt\":0,\"checksum\":\"{checksum}\",\"payload\":null}}");

            var ex = await Assert.ThrowsAsync<BackupFormatException>(
                () => BackupService.ReadAsync(file, CancellationToken.None));
            Assert.Equal("settings.data.backup.payloadMissing", ex.Reason.Key);
        }
        finally
        {
            try { File.Delete(file); } catch { /* 临时件清理失败不影响断言 */ }
        }
    }

    [Fact]
    public async Task Summarize_CountsMatchExportedPayload()
    {
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "a1", "标题");
        await src.Items.AddTagAsync(item.Id, "标签X", CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        // 与 UI 同一条路径：先按校验过的 ReadAsync 解析，再由已解析的信封算摘要。
        // （旧 BackupService.Peek(path) 会为看个计数把整份备份再读盘+反序列化一次，已删。）
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var summary = BackupService.Summarize(env);
        Assert.Equal(1, summary.ItemCount);
        Assert.Equal(1, summary.TagCount);
    }

    [Fact]
    public async Task Restore_AlwaysWritesPreRestoreSnapshot()
    {
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "test", "a1", "标题");
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.NotNull(rr.SnapshotPath);
        Assert.True(File.Exists(rr.SnapshotPath));
        Assert.StartsWith(_snapshotDir, rr.SnapshotPath);
    }

    [Fact]
    public async Task Restore_WidgetsWriteFails_ReportsSuccessWithWarning()
    {
        // 回归 R1#2：备份含组件数据但组件写盘失败时，旧实现返回纯成功文案（调用方只看 Message、
        // 不单独看 WidgetsRestored），构成「假成功」。修复后 Success 仍 true（条目本体确还原），
        // 但 Message 必须点出组件恢复失败。
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "test", "a1", "标题");
        var env = await src.Backup.ExportAsync(CancellationToken.None);
        env.Payload.WidgetsJson = "[]";   // 触发组件写盘分支

        // 让组件写盘必失败：目标父级指向一个「文件」→ Directory.CreateDirectory 抛异常。
        var blocker = Path.Combine(Path.GetTempPath(), $"blk_{Guid.NewGuid():N}.bin");
        await File.WriteAllTextAsync(blocker, "x");
        var badWidgetsPath = Path.Combine(blocker, "widgets.json");

        try
        {
            var dst = Seed(_db2);
            var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, badWidgetsPath, CancellationToken.None);

            Assert.True(rr.Success);
            Assert.False(rr.WidgetsRestored);
            // 外层那句"已合并恢复 N 条"必须把组件那一半<b>并进实参</b>（交身份，不是拼字符串）：
            // Success 仍为 true 而组件没写成＝不报这一半就是假成功（✅WI-40-4 那一族"一句不许盖过去"）。
            var note = LocAssert.Arm(rr.Message, 1);
            Assert.Equal("settings.data.backup.widgetsNotWritten", note.Key);

            // P-54：失败原因必须一路带到状态栏。旧文案只写"请稍后重试或检查 %APPDATA% 是否被占用"，
            // 让用户去猜一个日志里早已写明的事——真正的错因（这里是往"文件"下建目录）被丢进了日志。
            var reason = Assert.IsType<string>(LocAssert.Arg(note, 0));
            Assert.NotEmpty(reason!.Trim());
            Assert.Contains(reason, note.Render());     // 那句"为什么"确实贴在这一行里，⛔ 只留在日志
        }
        finally { try { File.Delete(blocker); } catch { } }
    }

    /// <summary>
    /// 回归 AT（备份破坏性顺序）：Replace 先清库再导入，若导入途中崩（缺业务键触发 NOT NULL / 半截事务），
    /// 已提交的清空不回滚 → 库被毁却只报「恢复失败」。校验和只保证字节完整、不保证载荷语义合法。
    /// 修后 RestoreAsync 在快照与清库之前先做语义校验并拒绝，现有数据原样保留、绝不清空。
    /// </summary>
    [Fact]
    public async Task Restore_Replace_BadBusinessKey_DoesNotWipeExistingItems()
    {
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "src", "a1", "来自备份");
        var env = await src.Backup.ExportAsync(CancellationToken.None);
        // 追加一条缺业务键（Source 空白）的条目：直接改内存 env 走 RestoreAsync（不经 ReadAsync 校验和复查），
        // 模拟一份校验和自洽但载荷语义非法的构造备份。
        env.Payload.Items.Add(new Item { Source = "  ", SourceId = "x", Title = "坏条目", Uri = "https://evil" });

        var dst = Seed(_db2);
        await UpsertAsync(dst.Items, "dst", "b1", "现有条目");

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None);

        Assert.False(rr.Success);
        Assert.Equal("settings.data.backup.itemKeyMissing", LocAssert.KeyOf(rr.Message));   // 那句说的是"缺业务键"，⛔ 一句泛泛"载荷非法"
        // 关键：拒绝发生在清库之前 → dst 原有条目仍在，未被抹掉（旧实现此处已清空、Assert.Empty）。
        var all = await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        var only = Assert.Single(all);
        Assert.Equal("dst", only.Source);
        Assert.Equal("b1", only.SourceId);
    }

    /// <summary>
    /// 回归 BC-#3（RestoreAsync 契约）：方法约定"对非法载荷返回 RestoreResult 而非抛异常"，
    /// 但 ValidatePayload 在 try 之外被调用，且对 p.Items/UserState/Tags/ItemTags 直接 RemoveAll，
    /// 未判空。STJ 会把 JSON 显式 null 覆盖到 `= new()` 初始值之上，故"校验和自洽但集合为 null"
    /// （甚至 payload 整体为 null）的构造备份会以 NullReferenceException 逃出 RestoreAsync，
    /// 而非返回失败——破坏"挡在清库之前、现有数据原样保留"的既有契约。
    /// </summary>
    [Fact]
    public async Task Restore_NullPayload_ReturnsFailureNoThrowAndKeepsData()
    {
        var dst = Seed(_db2);
        await UpsertAsync(dst.Items, "dst", "b1", "现有条目");

        var rr = await dst.Backup.RestoreAsync(
            new BackupEnvelope { Payload = null! }, RestoreMode.Replace, null, CancellationToken.None);

        Assert.False(rr.Success);
        var all = await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        Assert.Equal("dst", Assert.Single(all).Source);   // 拒绝发生在清库之前，数据未被抹
    }

    [Fact]
    public async Task Restore_NullItemsCollection_ReturnsFailureNoThrowAndKeepsData()
    {
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "src", "a1", "来自备份");
        var env = await src.Backup.ExportAsync(CancellationToken.None);
        // 模拟校验和自洽、但 items 字段被显式置 null 的语义非法备份（不经 ReadAsync 校验和复查）。
        env.Payload.Items = null!;

        var dst = Seed(_db2);
        await UpsertAsync(dst.Items, "dst", "b1", "现有条目");

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None);

        Assert.False(rr.Success);
        var all = await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        Assert.Equal("dst", Assert.Single(all).Source);   // 未 NRE 逃出、也未清空现有库
    }

    /// <summary>
    /// 回归 AU（组件写盘原子性）：WriteWidgetsJson 此前用裸 File.WriteAllText 覆盖线上 widgets.json，
    /// 是本仓**唯一**未走 tmp+move 的用户数据写站点（WidgetStorage.Save / SettingsStore.Save / GitHubOptions.Save 皆原子）。
    /// 写一半崩溃/磁盘满即把整份组件配置截断成非法 JSON，而 .bak 无任何代码自动回滚 → 下次启动整块组件全丢。
    /// 修后先写 .tmp 再 File.Move(overwrite)：还原成功的组件文件内容须逐字节忠实，且不得残留 .tmp。
    /// </summary>
    [Fact]
    public async Task Restore_WritesWidgetsJson_Atomically_AndFaithfully()
    {
        const string widgets = """{"Instances":[{"Kind":1}]}""";
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "test", "a1", "标题");
        var env = await src.Backup.ExportAsync(CancellationToken.None);
        env.Payload.WidgetsJson = widgets;   // 触发组件写盘（成功）分支

        var dst = Seed(_db2);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, _widgetsPath, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.True(rr.WidgetsRestored);
        Assert.True(File.Exists(_widgetsPath));
        Assert.Equal(widgets, await File.ReadAllTextAsync(_widgetsPath));
        Assert.False(File.Exists(_widgetsPath + ".tmp"));   // 原子写不得留下半截临时文件
    }

    /// <summary>
    /// 契约护栏（AW）：跨库还原时，即使备份里的标签名与目标库既有标签仅大小写不同，链接仍应重挂到同一标签身份。
    /// tags.name 声明为 UNIQUE COLLATE NOCASE，SQLite 会把列自身的 collation 用于 `t.name = @tag` 比较，
    /// 故 ImportItemTagLinksAsync 的裸 '=' 本就大小写无关（已实测：去掉显式 COLLATE 仍通过）。此测锁死该不变式——
    /// 若未来 tags.name 被改成 BINARY，链接会静默丢失而 RestoreResult.LinksRestored 仍按载荷条数报 1，无人察觉。
    /// </summary>
    [Fact]
    public async Task Restore_Merge_ReattachesTagLinkAcrossDivergentCasing()
    {
        // 源库：条目打小写标签 "work"
        var src = Seed(_db1);
        var srcItem = await UpsertAsync(src.Items, "test", "x1", "跨机还原条目");
        await src.Items.AddTagAsync(srcItem.Id, "work", CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        // 目标库：另一条目先把同名标签以不同大小写 "Work" 落库（决定 tags 行的实际大小写）
        var dst = Seed(_db2);
        var seedItem = await UpsertAsync(dst.Items, "test", "u9", "目标库既有条目");
        await dst.Items.AddTagAsync(seedItem.Id, "Work", CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        Assert.True(rr.Success);

        // 关键：还原进来的条目必须重新挂上目标库里大小写不同的 "Work"（同一 NOCASE 标签身份），且不新增 "work" 行
        var restored = Assert.Single(
            await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None),
            i => i.SourceId == "x1");
        var tags = await dst.Items.GetTagsForItemAsync(restored.Id, CancellationToken.None);
        Assert.Equal("Work", Assert.Single(tags));
    }

    [Fact]
    public async Task ImportTags_ExistingColorWins_BlankColorFilledFromBackup()
    {
        // EG：ImportTagsAsync:155 的 `color = COALESCE(tags.color, excluded.color)`（extra_json 同理）——
        // 主键 name 冲突时【已存在行的值胜出】，备份仅填目标库的空缺。这是合并式还原(RestoreMode.Merge)的
        // 承重取向：用户在目标库亲手挑的标签颜色，绝不能被一份旧备份静默覆盖；反之目标库该标签本无色时
        // 才用备份颜色补上。若有人把 COALESCE 参数写反(excluded, tags)或改成 excluded 直取(后写覆盖)，
        // 用户本地配色会在每次合并还原后被旧备份悄然改掉、RestoreResult 照常报成功——无人察觉。
        var ctx = Seed(_db1);
        var repo = new BackupRepository(ctx.Factory);

        // 预置：A 带用户色 #111111 + extra；B 无色无 extra（模拟用户新建尚未配色的标签）。
        await repo.ImportTagsAsync(new[]
        {
            new TagRecord("A", "#111111", """{"u":1}"""),
            new TagRecord("B", null, null),
        }, CancellationToken.None);

        // 再导入一份同名、但颜色/extra 皆不同的备份载荷 → COALESCE：A 原样保留，B 空缺被填。
        await repo.ImportTagsAsync(new[]
        {
            new TagRecord("A", "#222222", """{"u":2}"""),
            new TagRecord("B", "#333333", """{"v":9}"""),
        }, CancellationToken.None);

        var (aColor, aExtra, bColor) = ReadTagColors(ctx.Factory);
        Assert.Equal("#111111", aColor);              // 已存在色胜出，未被备份 #222222 覆盖
        Assert.Equal("""{"u":1}""", aExtra);          // extra 同理保留原值
        Assert.Equal("#333333", bColor);              // 原本无色 → 用备份色填上（COALESCE 另一臂）
    }

    [Fact]
    public async Task ImportItemTagLinks_ReapplyExistingLink_IsIdempotentNoThrow()
    {
        // EG：ImportItemTagLinksAsync:189 的 `AND NOT EXISTS (…item_tags x WHERE x.item_id=i.id AND x.tag_id=t.id)`。
        // item_tags 主键 = (item_id, tag_id)：闸门缺失时，对已存在的 (条目,标签) 关联再执行 INSERT…SELECT
        // 会撞主键抛 "PRIMARY KEY constraint failed"，把整个导入事务在还原中途打断（合并式还原本就常在
        // 已有相同关联的库上重跑）。闸门把撞键变成静默跳过——幂等、不抛、行数恒 1。
        var ctx = Seed(_db1);
        var item = await UpsertAsync(ctx.Items, "test", "l1", "带标签条目");
        await ctx.Items.AddTagAsync(item.Id, "重要", CancellationToken.None);   // 该关联此时已存在

        var repo = new BackupRepository(ctx.Factory);
        var link = new[] { new ItemTagLink("test", "l1", "重要") };
        await repo.ImportItemTagLinksAsync(link, CancellationToken.None);   // 无闸门则此处即撞主键抛
        await repo.ImportItemTagLinksAsync(link, CancellationToken.None);   // 再重跑一次仍应静默无操作

        Assert.Equal(1, CountItemTagLinks(ctx.Factory, "l1", "重要"));
    }

    private static (string? AColor, string? AExtra, string? BColor) ReadTagColors(DbConnectionFactory factory)
    {
        using var conn = factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT name, color, extra_json FROM tags;";
        string? aColor = null, aExtra = null, bColor = null;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var name = reader.GetString(0);
            var color = reader.IsDBNull(1) ? null : reader.GetString(1);
            var extra = reader.IsDBNull(2) ? null : reader.GetString(2);
            if (name == "A") { aColor = color; aExtra = extra; }
            else if (name == "B") { bColor = color; }
        }
        return (aColor, aExtra, bColor);
    }

    private static int CountItemTagLinks(DbConnectionFactory factory, string sourceId, string tagName)
    {
        using var conn = factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT COUNT(*) FROM item_tags it
              JOIN items i ON i.id = it.item_id
              JOIN tags  t ON t.id = it.tag_id
             WHERE i.source = @s AND i.source_id = @sid AND t.name = @tag;";
        cmd.Parameters.AddWithValue("@s", "test");
        cmd.Parameters.AddWithValue("@sid", sourceId);
        cmd.Parameters.AddWithValue("@tag", tagName);
        return System.Convert.ToInt32(cmd.ExecuteScalar());
    }

    [Fact]
    public async Task ExportUserState_OnlyTouchedRows_EmptyNoteAndCleanExcluded()
    {
        // EH：ExportUserStateAsync:50-52 的门 `WHERE hidden<>0 OR pinned<>0 OR (notes IS NOT NULL AND notes<>'')`——
        // 仅"用户动过"的行进入用户态导出。三析取臂各须生效、两条排除臂（全默认 / notes 空串）亦须生效。
        // 承重且不可见：漏任一整臂→该维度用户态不导出、还原后静默丢失；`notes<>''` 尤为隐蔽——
        // SetNoteAsync 原样存 content（:318 无空串早退），故用户"清空笔记"会留下 notes=''，若去掉 `<>''`
        // 空笔记行将冒充"有笔记"混入导出、还原时对目标真实笔记徒生扰动。
        var ctx = Seed(_db1);
        var clean  = await UpsertAsync(ctx.Items, "test", "u_clean", "全默认");
        var noted  = await UpsertAsync(ctx.Items, "test", "u_note",  "有笔记");
        var empty  = await UpsertAsync(ctx.Items, "test", "u_empty", "空笔记");
        var pinned = await UpsertAsync(ctx.Items, "test", "u_pin",   "置顶");
        var hidden = await UpsertAsync(ctx.Items, "test", "u_hide",  "隐藏");
        _ = clean;   // clean 不加任何状态，仅用于验证排除

        await ctx.Items.SetNoteAsync(noted.Id, "正文笔记", CancellationToken.None);
        await ctx.Items.SetNoteAsync(empty.Id, string.Empty, CancellationToken.None);   // notes='' → 应被 `<>''` 剔
        await ctx.Items.SetPinnedAsync(pinned.Id, true, CancellationToken.None);
        await ctx.Items.SetHiddenAsync(hidden.Id, true, CancellationToken.None);

        var repo = new BackupRepository(ctx.Factory);
        var ids = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        foreach (var s in await repo.ExportUserStateAsync(CancellationToken.None)) ids.Add(s.SourceId);

        Assert.Equal(3, ids.Count);                 // 不多不少：恰三条被用户动过
        Assert.Contains("u_note", ids);             // notes 臂
        Assert.Contains("u_pin", ids);              // pinned 臂
        Assert.Contains("u_hide", ids);             // hidden 臂
        Assert.DoesNotContain("u_clean", ids);      // 三臂全 0 → 排除
        Assert.DoesNotContain("u_empty", ids);      // notes 空串 → `<>''` 排除（隐蔽承重臂）
    }

    [Fact]
    public async Task ExportUserState_ProjectsFieldValuesFaithfully_HiddenOnlyNoteStaysNull()
    {
        // EH②：ExportUserStateAsync:57-62 的 reader 值投影——Hidden/Pinned 由 `int != 0`、Notes 由
        // `IsDBNull(4) ? null : GetString(4)`。承重：hidden-only 行（无笔记）须投为 Notes==null；
        // 若误把 null 读成 ""（或 hidden/pinned/notes 列序错位），ImportUserStateAsync 的
        // `(object?)s.Notes ?? DBNull.Value` 会因拿到 ""（非 null）而在还原时把目标库该条真实笔记静默洗成空。
        // 逐字段钉死，防列序/判定翻转（列序错位会把 Pinned 的 1 当 Notes 之类，导出即腐）。
        var ctx = Seed(_db1);
        var hide = await UpsertAsync(ctx.Items, "test", "h", "隐藏无笔记");
        var both = await UpsertAsync(ctx.Items, "test", "b", "又置顶又有笔记");
        await ctx.Items.SetHiddenAsync(hide.Id, true, CancellationToken.None);
        await ctx.Items.SetPinnedAsync(both.Id, true, CancellationToken.None);
        await ctx.Items.SetNoteAsync(both.Id, "备注B", CancellationToken.None);

        var repo = new BackupRepository(ctx.Factory);
        var recs = await repo.ExportUserStateAsync(CancellationToken.None);

        var h = Assert.Single(recs, r => r.SourceId == "h");
        Assert.True(h.Hidden);
        Assert.False(h.Pinned);
        Assert.Null(h.Notes);                       // 无笔记 → null（非 ""），否则还原会洗掉目标笔记
        var b = Assert.Single(recs, r => r.SourceId == "b");
        Assert.False(b.Hidden);
        Assert.True(b.Pinned);
        Assert.Equal("备注B", b.Notes);
    }

    [Fact]
    public async Task Restore_BlankKeyAuxRows_AreSilentlyPruned_RestoreSucceedsWithFaithfulCounts()
    {
        // EJ：ValidatePayload 的软剔除臂（BackupService.cs:281-283）与条目硬失败臂（:285-288）刻意不对称——
        // 用户态/标签/关联里的「空白业务键行」静默剔除、还原照旧成功；而条目缺 source/source_id 硬拒整份备份。
        // 既有 Restore_Replace_BadBusinessKey 只钉了条目那一侧的硬失败，辅助集合的软剔除侧此前零测。
        // 承重且不可见：RestoreResult 的 UserStatesRestored/TagsRestored/LinksRestored（:226-228）取的是
        // 「剔除后」计数——若 ValidatePayload 漏剔，计数会按载荷原长虚报（ImportTags 自身虽跳空白名，
        // 但还原计数仍会谎报），故断言 ==1 精确钉住「验证层的剔除」而非仅靠导入层兜底。
        var dst = Seed(_db2);
        var env = new BackupEnvelope();
        env.Payload.Items.Add(new Item { Type = ItemType.Bookmark, Source = "test", SourceId = "k1", Title = "真条目", Uri = "https://example.com/k1", CreatedAt = 1000 });
        env.Payload.UserState.Add(new UserStateRecord("test", "k1", false, true, null));   // 有效：置顶
        env.Payload.UserState.Add(new UserStateRecord("  ", "k1", true, false, "x"));      // 空白 Source → 剔
        env.Payload.UserState.Add(new UserStateRecord("test", " ", false, false, "y"));    // 空白 SourceId → 剔
        env.Payload.Tags.Add(new TagRecord("重要", null, null));                            // 有效
        env.Payload.Tags.Add(new TagRecord("  ", "red", null));                             // 空白 Name → 剔
        env.Payload.ItemTags.Add(new ItemTagLink("test", "k1", "重要"));                     // 有效关联
        env.Payload.ItemTags.Add(new ItemTagLink("test", "k1", "  "));                       // 空白 TagName → 剔
        env.Payload.ItemTags.Add(new ItemTagLink(" ", "k1", "重要"));                        // 空白 Source → 剔

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);                       // 不对称：辅助空白键不致命（对比条目空白键 → Success=false）
        Assert.Equal(1, rr.UserStatesRestored);        // 计数忠实于剔除后集合（虚报即暴露漏剔）
        Assert.Equal(1, rr.TagsRestored);
        Assert.Equal(1, rr.LinksRestored);
        var item = Assert.Single(await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        Assert.Equal("k1", item.SourceId);
        Assert.True(item.Pinned);                      // 有效 userstate 照常生效
        var tags = await dst.Items.GetTagsForItemAsync(item.Id, CancellationToken.None);
        Assert.Equal("重要", Assert.Single(tags));      // 恰有效标签，空白幽灵标签从未生成
    }

    [Fact]
    public async Task Restore_NullElementAuxRows_ArePrunedWithoutThrowing()
    {
        // EJ②：剔除的另一独立条件臂——`x is null`（BackupService.cs:280-283 各 RemoveAll 的首项合取），
        // 与空白键是不同的谓词分支。STJ 把 `[null, {...}]` 反序列化成含 null 元素的 List，四集合皆可现。
        // :272-273 注释明确点出「null 元素若不先剔、下游 Import*/Reindex 遍历 s.Source/t.Name 直接 NRE，
        // 且 RemoveAll 在 try 之外会逃出本应『返回失败』的方法」。此臂（含 Items 的 `it is null`）此前零测。
        var dst = Seed(_db2);
        var env = new BackupEnvelope();
        env.Payload.Items.Add(new Item { Type = ItemType.Bookmark, Source = "test", SourceId = "k2", Title = "另一条目", Uri = "https://example.com/k2", CreatedAt = 1000 });
        env.Payload.Items.Add(null!);
        env.Payload.UserState.Add(new UserStateRecord("test", "k2", false, false, "备注")); // 有效：笔记
        env.Payload.UserState.Add(null!);
        env.Payload.Tags.Add(new TagRecord("标签Z", null, null));                            // 有效
        env.Payload.Tags.Add(null!);
        env.Payload.ItemTags.Add(new ItemTagLink("test", "k2", "标签Z"));                     // 有效
        env.Payload.ItemTags.Add(null!);

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);                       // null 元素被剔，未以 NRE 逃出
        Assert.Equal(1, rr.ItemsRestored);
        Assert.Equal(1, rr.UserStatesRestored);
        Assert.Equal(1, rr.TagsRestored);
        Assert.Equal(1, rr.LinksRestored);
        var item = Assert.Single(await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        Assert.Equal("k2", item.SourceId);
        Assert.Equal("备注", item.Notes);              // 有效 userstate 照常生效
        var tags = await dst.Items.GetTagsForItemAsync(item.Id, CancellationToken.None);
        Assert.Equal("标签Z", Assert.Single(tags));    // 有效关联仍在
    }

    /// <summary>
    /// P-9（计数诚实性）证人测①：两个 Import 方法回传实命中数——UPDATE 0 行 / INSERT…SELECT 0 行
    /// 都得如实回，调用方（BackupService）据此告警；键漂移的那颗不许混进「已恢复」。
    /// </summary>
    [Fact]
    public async Task ImportUserStateAndLinks_ReturnActualHits_NotProvidedCounts()
    {
        var ctx = Seed(_db1);
        var item = await UpsertAsync(ctx.Items, "test", "s1", "带状态条目");
        await ctx.Items.AddTagAsync(item.Id, "重要", CancellationToken.None);
        var repo = new BackupRepository(ctx.Factory);

        // 用户状态：一条命中、一条键漂移（条目导入侧会 Normalize source_id，老备份的原始键可能 0 命中）
        var states = new[]
        {
            new UserStateRecord("test", "s1", true, false, "命中笔记"),
            new UserStateRecord("test", "no-such-key", false, true, "漂移键笔记"),
        };
        Assert.Equal(1, await repo.ImportUserStateAsync(states, CancellationToken.None));

        // 关联：一条对上（新插入）、一条条目对不上
        var links = new[]
        {
            new ItemTagLink("test", "s1", "重要"),
            new ItemTagLink("test", "no-such-key", "重要"),
        };
        Assert.Equal(1, await repo.ImportItemTagLinksAsync(links, CancellationToken.None));

        // 幂等重跑：已在的关联由 NOT EXISTS 挡下，仍算「对上了」——按插入行数回传会满盘假 0
        Assert.Equal(1, await repo.ImportItemTagLinksAsync(links, CancellationToken.None));
    }

    /// <summary>
    /// P-9 证人测②：RestoreAsync 的 UserStatesRestored 按<b>实命中</b>汇报——备份里两条用户状态一条命中、
    /// 一条键没对上任何条目时，旧口径虚报 2；修后报 1，命中那条照常生效。
    /// </summary>
    [Fact]
    public async Task Restore_UserStateKeyDrift_CountsActualHits_NotProvidedCount()
    {
        var dst = Seed(_db2);
        var env = new BackupEnvelope();
        env.Payload.Items.Add(new Item { Type = ItemType.Bookmark, Source = "test", SourceId = "k1", Title = "对得上的条目", Uri = "https://example.com/k1", CreatedAt = 1000 });
        env.Payload.UserState.Add(new UserStateRecord("test", "k1", false, true, "命中笔记"));
        env.Payload.UserState.Add(new UserStateRecord("test", "drifted-key", true, false, "漂移键笔记"));   // 库里没有这条条目

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.UserStatesRestored);   // 实命中 1，不是提供数 2（旧口径在此虚报）
        var item = Assert.Single(await dst.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        Assert.Equal("命中笔记", item.Notes);
        Assert.True(item.Pinned);                 // 命中那条照常生效
    }

    /// <summary>
    /// P-9 证人测③：LinksRestored 按「对上了（含已在）」汇报——键漂移的关联如实少报；
    /// 而同一份备份在 Merge 下整档重跑（文档口径的常规操作）不许因 NOT EXISTS 幂等挡下插入
    /// 就把「已在」数成失配（按插入行数回传会满盘假 0＋假告警）。
    /// </summary>
    [Fact]
    public async Task Restore_LinkKeyDrift_CountsResolved_AlreadyLinkedRerunStaysHonest()
    {
        var dst = Seed(_db2);
        var env = new BackupEnvelope();
        env.Payload.Items.Add(new Item { Type = ItemType.Bookmark, Source = "test", SourceId = "k1", Title = "带标签条目", Uri = "https://example.com/k1", CreatedAt = 1000 });
        env.Payload.Tags.Add(new TagRecord("重要", null, null));
        env.Payload.ItemTags.Add(new ItemTagLink("test", "k1", "重要"));
        env.Payload.ItemTags.Add(new ItemTagLink("test", "drifted-key", "重要"));   // 条目对不上

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        Assert.True(rr.Success);
        Assert.Equal(1, rr.LinksRestored);          // 对上 1、漂移 1——如实，不虚报 2

        // 整档幂等重跑：那条已在的关联不许变成「0 恢复」
        var rr2 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        Assert.True(rr2.Success);
        Assert.Equal(1, rr2.LinksRestored);
    }

    /// <summary>
    /// P-9 证人测④（(B) 根因修，片199）：跨归一规则的老备份——用户状态带的是**旧规则下导出的键**
    /// （RW www 折叠前的 `https://www.github.com/owner/repo`），条目导入侧 UpsertOne 会把它归一成
    /// 新键 `https://github.com/owner/repo` 落库；用户状态查找若按原始键裸匹配（修前）即 0 命中、
    /// hidden/置顶/笔记静默丢。修后还原侧对 @sid 跑同一个 <see cref="UriNormalizer.Normalize"/> 再匹配——
    /// 老键照常命中新键行。
    /// </summary>
    [Fact]
    public async Task ImportUserState_OldBackupKey_HitsAcrossNormalizeRuleChange()
    {
        var ctx = Seed(_db1);
        // 条目按当前规则导入：www 形老键被 UpsertOne 归一成主域形落库（写侧归一在位＝本测前提自证）
        var item = await UpsertAsync(ctx.Items, "github", "https://www.github.com/owner/repo", "跨规则条目");
        Assert.Equal("https://github.com/owner/repo", item.SourceId);

        var repo = new BackupRepository(ctx.Factory);
        // 老备份导出的用户状态仍是老键（导出侧只 IFNULL、不归一）
        var states = new[] { new UserStateRecord("github", "https://www.github.com/owner/repo", true, false, "跨规则笔记") };
        Assert.Equal(1, await repo.ImportUserStateAsync(states, CancellationToken.None));   // 修前这里 0 命中

        var rows = await ctx.Items.GetAllAsync(new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        var row = Assert.Single(rows);
        Assert.True(row.Hidden);
        Assert.False(row.Pinned);
        Assert.Equal("跨规则笔记", row.Notes);
    }

    /// <summary>
    /// P-9 证人测⑤（(B) 根因修，片199）：同款漂移键走条目-标签关联——INSERT…SELECT 与 probe
    /// 必须用<b>同一颗</b>归一键：INSERT 侧归一、probe 侧仍裸键的话，老备份的关联会被误判成
    /// 「没对上」而少报；两侧都归一才与条目写入口径一致。
    /// </summary>
    [Fact]
    public async Task ImportItemTagLinks_OldBackupKey_HitsAcrossNormalizeRuleChange()
    {
        var ctx = Seed(_db1);
        var item = await UpsertAsync(ctx.Items, "github", "https://www.github.com/owner/repo", "跨规则条目");
        Assert.Equal("https://github.com/owner/repo", item.SourceId);

        var repo = new BackupRepository(ctx.Factory);
        await repo.ImportTagsAsync(new[] { new TagRecord("重要", null, null) }, CancellationToken.None);

        var links = new[] { new ItemTagLink("github", "https://www.github.com/owner/repo", "重要") };
        Assert.Equal(1, await repo.ImportItemTagLinksAsync(links, CancellationToken.None));   // 修前 0（条目对不上）

        // 幂等重跑：probe 用同一颗归一键，「已在」不许被数成失配
        Assert.Equal(1, await repo.ImportItemTagLinksAsync(links, CancellationToken.None));

        var tags = await ctx.Items.GetTagsForItemAsync(item.Id, CancellationToken.None);
        Assert.Equal("重要", Assert.Single(tags));
    }

    // ===== 取消（片212·P-36）：大库的导出/恢复是几秒到几十秒的长跑，跑起来必须真的能喊停 =====

    /// <summary>
    /// 取消测试专用桩：四颗导出默认交回空集合、导入默认空操作；
    /// 想钉「取消发生在哪一步」就在对应钩子上换成抛 OCE 或交回数据。
    /// <b>刻意忽略令牌</b>——取消的时机由测试自己定（桩只负责不抢戏）。
    /// </summary>
    private sealed class CancelStubRepo : IBackupRepository
    {
        public Func<IReadOnlyList<Item>>? ExportItemsImpl { get; set; }
        public Func<Task>? ImportItemsImpl { get; set; }
        public Action? ReindexImpl { get; set; }

        public Task<IReadOnlyList<Item>> ExportItemsAsync(CancellationToken ct)
            => Task.FromResult(ExportItemsImpl is null ? Array.Empty<Item>() : ExportItemsImpl());

        public Task<IReadOnlyList<UserStateRecord>> ExportUserStateAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<UserStateRecord>>(Array.Empty<UserStateRecord>());

        public Task<IReadOnlyList<TagRecord>> ExportTagsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TagRecord>>(Array.Empty<TagRecord>());

        public Task<IReadOnlyList<ItemTagLink>> ExportItemTagLinksAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ItemTagLink>>(Array.Empty<ItemTagLink>());

        public Task ImportItemsAsync(IReadOnlyList<Item> items, CancellationToken ct)
            => ImportItemsImpl is null ? Task.CompletedTask : ImportItemsImpl();

        public Task<long> ImportUserStateAsync(IReadOnlyList<UserStateRecord> states, CancellationToken ct)
            => Task.FromResult(0L);

        public Task ImportTagsAsync(IReadOnlyList<TagRecord> tags, CancellationToken ct)
            => Task.CompletedTask;

        public Task<long> ImportItemTagLinksAsync(IReadOnlyList<ItemTagLink> links, CancellationToken ct)
            => Task.FromResult(0L);

        public Task<IReadOnlyList<ExcerptRecord>> ExportExcerptsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ExcerptRecord>>(Array.Empty<ExcerptRecord>());

        public Task<long> ImportExcerptsAsync(IReadOnlyList<ExcerptRecord> excerpts, CancellationToken ct)
            => Task.FromResult(0L);

        public Task ClearItemExcerptsAsync(CancellationToken ct) => Task.CompletedTask;

        public Task<IReadOnlyList<ReleaseNoteRecord>> ExportReleaseNotesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ReleaseNoteRecord>>(Array.Empty<ReleaseNoteRecord>());

        public Task<long> ImportReleaseNotesAsync(IReadOnlyList<ReleaseNoteRecord> notes, CancellationToken ct)
            => Task.FromResult(0L);

        public Task ClearReleaseNotesAsync(CancellationToken ct) => Task.CompletedTask;

        public Task<IReadOnlyList<IssueBookmarkRecord>> ExportIssueBookmarksAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<IssueBookmarkRecord>>(Array.Empty<IssueBookmarkRecord>());

        public Task<long> ImportIssueBookmarksAsync(IReadOnlyList<IssueBookmarkRecord> bookmarks, CancellationToken ct)
            => Task.FromResult(0L);

        public Task ClearIssueBookmarksAsync(CancellationToken ct) => Task.CompletedTask;

        public Task<IReadOnlyList<GistBookmarkRecord>> ExportGistBookmarksAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<GistBookmarkRecord>>(Array.Empty<GistBookmarkRecord>());

        public Task<long> ImportGistBookmarksAsync(IReadOnlyList<GistBookmarkRecord> bookmarks, CancellationToken ct)
            => Task.FromResult(0L);

        public Task ClearGistBookmarksAsync(CancellationToken ct) => Task.CompletedTask;

        public Task<IReadOnlyList<AiChatTurnRecord>> ExportAiChatTurnsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AiChatTurnRecord>>(Array.Empty<AiChatTurnRecord>());

        public Task<long> ImportAiChatTurnsAsync(IReadOnlyList<AiChatTurnRecord> turns, CancellationToken ct)
            => Task.FromResult(0L);

        public Task ClearAiChatTurnsAsync(CancellationToken ct) => Task.CompletedTask;

        public Task<IReadOnlyList<ItemBoardRecord>> ExportItemBoardsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ItemBoardRecord>>(Array.Empty<ItemBoardRecord>());

        public Task<long> ImportItemBoardsAsync(IReadOnlyList<ItemBoardRecord> boards, CancellationToken ct)
            => Task.FromResult(0L);

        public Task ClearItemBoardsAsync(CancellationToken ct) => Task.CompletedTask;

        public Task ReindexAllSearchTextAsync(CancellationToken ct)
        {
            ReindexImpl?.Invoke();
            return Task.CompletedTask;
        }
        public Task ClearItemsAsync(CancellationToken ct) => Task.CompletedTask;
        public Task ClearItemTagLinksAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private static BackupEnvelope OneItemEnvelope()
    {
        var env = new BackupEnvelope();
        env.Payload.Items.Add(new Item
        {
            Type = ItemType.Bookmark, Source = "test", SourceId = "c1",
            Title = "取消测试条目", Uri = "https://example.com/c1", CreatedAt = 1000,
        });
        return env;
    }

    [Fact]
    public async Task ExportToFile_CancelledBeforeTheWrite_KeepsTheOldFileIntact()
    {
        // 写还没开始就取消：目标位置原有的档一个字节都不能动。
        // 「清半截」只在写确实开始过之后才合法（FileMode.Create 已把旧档截断的那条路）——
        // 先查再写那道闸就是为这颗不变量立的，本测钉住它。
        var old = Path.Combine(_snapshotDir, $"old_{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(old, "原有内容");
        var svc = new BackupService(new CancelStubRepo());   // 桩忽略令牌：数据收集照常走完，取消只落在写盘那道闸前
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => svc.ExportToFileAsync(old, cts.Token));

        Assert.True(File.Exists(old));
        Assert.Equal("原有内容", await File.ReadAllTextAsync(old));
    }

    [Fact]
    public async Task Restore_CancelledDuringSnapshot_ReportsCleanCancel_NothingChanged()
    {
        // 取消发生在快照阶段＝库还没被碰过：回执必须是「未改动任何数据」那颗键，
        // ⛔ 套「快照失败」或「导入失败」的口吻——用户自己按的停，不是事故。
        var repo = new CancelStubRepo
        {
            ExportItemsImpl = () => throw new OperationCanceledException(),
        };
        var svc = new BackupService(repo);

        var rr = await svc.RestoreAsync(OneItemEnvelope(), RestoreMode.Merge, null, CancellationToken.None);

        Assert.False(rr.Success);
        Assert.True(rr.Cancelled);
        Assert.Null(rr.SnapshotPath);
        Assert.Equal("settings.data.backup.cancelledBefore", rr.Message!.Key);
    }

    [Fact]
    public async Task Restore_CancelledMidImport_ReportsTheSnapshotAsTheWayBack()
    {
        // 取消发生在快照之后＝导入停在半路：回执必须把「停在半路」与「快照路径」一起交出，
        // ⛔ 假装原子（Replace 已清库、ImportItems 每 200 条一批各自提交）。
        // 快照必须真实落盘——它就是回滚入口，嘴上有、盘上无等于让用户照着一条死路回滚。
        var repo = new CancelStubRepo
        {
            ImportItemsImpl = () => Task.FromException(new OperationCanceledException()),
        };
        var svc = new BackupService(repo);

        var rr = await svc.RestoreAsync(OneItemEnvelope(), RestoreMode.Merge, null, CancellationToken.None);

        Assert.False(rr.Success);
        Assert.True(rr.Cancelled);
        Assert.NotNull(rr.SnapshotPath);
        Assert.True(File.Exists(rr.SnapshotPath!));
        Assert.Equal("settings.data.backup.cancelledMid", rr.Message!.Key);
        Assert.Equal(rr.SnapshotPath, rr.Message.Args![0]);   // 句子里递的就是那颗回滚入口
    }

    /// <summary>
    /// 取消落在收尾阶段（最后一步 Reindex 返回后、广播与成功回执前）：令牌已取消就必须按
    /// 「停在半路＋快照」交回执，⛔ 一路滑到 Success=true（接口刚落库、界面却当整次恢复成功）。
    /// </summary>
    [Fact]
    public async Task Restore_CancelledRightAfterReindex_ReportsMidCancelInsteadOfSuccess()
    {
        using var cts = new CancellationTokenSource();
        var repo = new CancelStubRepo { ReindexImpl = () => cts.Cancel() };
        var svc = new BackupService(repo);

        var rr = await svc.RestoreAsync(OneItemEnvelope(), RestoreMode.Merge, null, cts.Token);

        Assert.False(rr.Success);
        Assert.True(rr.Cancelled);
        Assert.NotNull(rr.SnapshotPath);
        Assert.Equal("settings.data.backup.cancelledMid", rr.Message!.Key);
    }

    // ── 摘抄进备份包（片388·P-336 ㉗ 余刀）────────────────────────────────
    // 判据：Excerpts 节可空（没挂摘抄＝null＝序列化整节不出现，老档形状不动）；
    // 关联走 (source, source_id) 业务键（行 id 跨机不保真）；Merge 重跑幂等；
    // Replace 显式清表（item_excerpts 无外键，ClearItemsAsync 不级联清它）。

    [Fact]
    public async Task ExportAndRestore_RoundTripsExcerptsAndSkipsOrphanRows()
    {
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "e1", "摘抄宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddItemExcerptAsync(item.Id, "var x = 1;", now, CancellationToken.None);
        await src.Items.AddItemExcerptAsync(item.Id, "第二段摘抄", now + 5, CancellationToken.None);
        // 孤儿行（主人 id 不存在）：JOIN items 不上——主人不跟着走就别带（README 快照认领同口径）
        using (var conn = src.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO item_excerpts(item_id, content, created_at) VALUES (999999, '孤儿摘抄', 1)";
            cmd.ExecuteNonQuery();
        }

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        Assert.NotNull(env.Payload.Excerpts);                        // 有摘抄＝节在
        Assert.Equal(2, env.Payload.Excerpts!.Count);                // 孤儿行没进载荷

        var dst = Seed(_db2);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(2, rr.ExcerptsRestored);
        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        var excerpts = await dst.Items.GetItemExcerptsAsync(restored.Id, CancellationToken.None);
        Assert.Equal(2, excerpts.Count);
        Assert.Equal("第二段摘抄", excerpts[0].Content);              // 新挂的在前（载荷序→行 id 序跨机存续）
        Assert.Equal("var x = 1;", excerpts[1].Content);
        Assert.Equal(now + 5, excerpts[0].CreatedAt);                // 挂抄时刻跨机存续
    }

    [Fact]
    public async Task Restore_Merge_SameBackupTwice_DoesNotDuplicateExcerpts()
    {
        // 同一份备份 Merge 重跑是文档口径的常规操作：NOT EXISTS 同条目同正文挡下——摘抄不翻倍，
        // 第二遍 ExcerptsRestored 仍报 1（幂等挡下的也算「对上了」——P-9 含幂等命中）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "e2", "幂等宿主");
        await src.Items.AddItemExcerptAsync(item.Id, "重跑不翻倍", 1_800_000_000L, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr1 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        var rr2 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr1.Success);
        Assert.True(rr2.Success);
        Assert.Equal(1, rr1.ExcerptsRestored);
        Assert.Equal(1, rr2.ExcerptsRestored);

        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        Assert.Single(await dst.Items.GetItemExcerptsAsync(restored.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Restore_Replace_ClearsExistingExcerptsBeforeImport()
    {
        // Replace＝精确还原：本机旧摘抄必须清掉。item_excerpts 无外键——ClearItemsAsync 不级联清它，
        // 不显式走 ClearItemExcerptsAsync 的话旧摘抄以孤儿行留库、导入后新旧两代并存。
        // 活条目查询看不出孤儿行，数表才钉得住这颗。
        var src = Seed(_db1);
        var s = await UpsertAsync(src.Items, "test", "s1", "备份条目");
        await src.Items.AddItemExcerptAsync(s.Id, "备份摘抄", 1_800_000_000L, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var d = await UpsertAsync(dst.Items, "test", "d1", "本机条目");
        await dst.Items.AddItemExcerptAsync(d.Id, "本机旧摘抄", 1_700_000_000L, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.ExcerptsRestored);
        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        Assert.Equal("s1", restored.SourceId);                       // 只剩备份那份
        var excerpts = await dst.Items.GetItemExcerptsAsync(restored.Id, CancellationToken.None);
        Assert.Single(excerpts);
        Assert.Equal("备份摘抄", excerpts[0].Content);
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM item_excerpts";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));  // 旧摘抄的行不在表里（⛔ 孤儿残留）
        }
    }

    [Fact]
    public async Task Export_WithoutExcerpts_OmitsSection_OldEnvelopeShapeIntact()
    {
        // 没挂摘抄：Excerpts=null＋WhenWritingNull——整节不出现在档里，与老版本（没有这一节）
        // 的序列化形状一致，老档校验和照验照过（Lifecycle 同一条兼容路，⛔ 空表形状）。
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "test", "n1", "没挂摘抄的条目");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        Assert.DoesNotContain("\"excerpts\"", await File.ReadAllTextAsync(file));

        var env = await BackupService.ReadAsync(file, CancellationToken.None);   // 校验和照验照过
        Assert.Null(env.Payload.Excerpts);
    }

    [Fact]
    public async Task Restore_CountsOnlyMatchedExcerpts_AndDropsMalformedRows()
    {
        // P-9 计数诚实性：载荷里混进「没主人」的摘抄（另一套归一规则版本的备份常态）——
        // 对不上条目的不计入 ExcerptsRestored（0 命中不冒充「已恢复」）；空正文的行在
        // 校验节就被剔除（挂回去了也只是一行看不见的行）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "p9", "计数宿主");
        await src.Items.AddItemExcerptAsync(item.Id, "对得上的摘抄", 1_800_000_000L, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        env.Payload.Excerpts!.Add(new ExcerptRecord("test", "ghost", "没主人的摘抄", 1L));
        env.Payload.Excerpts.Add(new ExcerptRecord("test", "p9", "   ", 1L));   // 空正文：校验节剔除
        env.Checksum = BackupService.ComputeChecksum(env.Payload);               // 手改载荷要重算（internal 可调）

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.ExcerptsRestored);                       // 2 条业务键有效，1 条对上
        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        var excerpts = await dst.Items.GetItemExcerptsAsync(restored.Id, CancellationToken.None);
        Assert.Single(excerpts);
        Assert.Equal("对得上的摘抄", excerpts[0].Content);           // 空正文那行没被挂上
    }

    // ── 版本笔记进备份包（片389·P-329 ㉙ 余刀）────────────────────────────
    // 判据：ReleaseNotes 节可空（同摘抄——老档形状不动）；关联走 (source, source_id, tag)
    // 业务键；冲突裁决＝较新者胜（旧备份不盖本地新笔记・重跑同份备份幂等不抖动）；
    // Replace 显式清表（release_notes 无外键，ClearItemsAsync 不级联清它）。

    [Fact]
    public async Task ExportAndRestore_RoundTripsReleaseNotesAndSkipsOrphanRows()
    {
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "rn1", "版本笔记宿主");
        const long now = 1_800_000_000L;
        await src.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = item.Id, Tag = "v1.0", Note = "首版笔记", UpdatedAt = now }, CancellationToken.None);
        await src.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = item.Id, Tag = "v2.0", Note = "架构值得学", UpdatedAt = now + 10 }, CancellationToken.None);
        // 孤儿行（主人 id 不存在）：JOIN items 不上——主人不跟着走就别带
        using (var conn = src.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO release_notes (item_id, tag, note, updated_at) VALUES (999999, 'vX', '孤儿笔记', 1)";
            cmd.ExecuteNonQuery();
        }

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        Assert.NotNull(env.Payload.ReleaseNotes);                       // 有笔记＝节在
        Assert.Equal(2, env.Payload.ReleaseNotes!.Count);               // 孤儿行没进载荷

        var dst = Seed(_db2);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(2, rr.ReleaseNotesRestored);
        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        var notes = await dst.Items.GetReleaseNotesAsync(restored.Id, CancellationToken.None);
        Assert.Equal(2, notes.Count);
        Assert.Equal("v2.0", notes[0].Tag);                             // updated_at 降序（最近动的在最前）
        Assert.Equal("架构值得学", notes[0].Note);
        Assert.Equal(now + 10, notes[0].UpdatedAt);                     // 钉/改时刻跨机存续
        Assert.Equal("v1.0", notes[1].Tag);
        Assert.Equal("首版笔记", notes[1].Note);
    }

    [Fact]
    public async Task Restore_Merge_NewerSideWinsOnReleaseNoteConflicts()
    {
        // Merge 冲突裁决＝较新者胜：本地比备份新的笔记留下（旧备份不盖本地后来的手写——
        // 盖掉＝一次「找回旧笔记」顺手弄丢今天刚写的那条）；备份比本地新的才覆盖。
        // 两个方向各一颗条目钉死，第三颗条目＝备份带本地没有的笔记（纯增量腿）。
        var src = Seed(_db1);
        var keepLocal = await UpsertAsync(src.Items, "test", "keep", "本地较新宿主");
        var takeBackup = await UpsertAsync(src.Items, "test", "take", "备份较新宿主");
        var freshRow = await UpsertAsync(src.Items, "test", "fresh", "本地没有宿主");
        // 源库（备份）：keep＝1000（旧）・take＝2000（新）・fresh＝1500（本地没有）
        await src.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = keepLocal.Id, Tag = "v1", Note = "备份旧文", UpdatedAt = 1000 }, CancellationToken.None);
        await src.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = takeBackup.Id, Tag = "v1", Note = "备份新文", UpdatedAt = 2000 }, CancellationToken.None);
        await src.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = freshRow.Id, Tag = "v1", Note = "增量笔记", UpdatedAt = 1500 }, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var dKeep = await UpsertAsync(dst.Items, "test", "keep", "本地较新宿主");
        var dTake = await UpsertAsync(dst.Items, "test", "take", "备份较新宿主");
        // 本地既有笔记：keep＝3000（比备份新・要留下）・take＝1000（比备份旧・要被覆盖）
        await dst.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = dKeep.Id, Tag = "v1", Note = "本地今天刚写", UpdatedAt = 3000 }, CancellationToken.None);
        await dst.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = dTake.Id, Tag = "v1", Note = "本地旧文", UpdatedAt = 1000 }, CancellationToken.None);

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(3, rr.ReleaseNotesRestored);                       // 三条全对上（含被本地较新挡下的）
        var kept = await dst.Items.GetReleaseNotesAsync(dKeep.Id, CancellationToken.None);
        Assert.Single(kept);
        Assert.Equal("本地今天刚写", kept[0].Note);                     // 本地较新留下——旧备份没盖掉
        Assert.Equal(3000, kept[0].UpdatedAt);
        var taken = await dst.Items.GetReleaseNotesAsync(dTake.Id, CancellationToken.None);
        Assert.Single(taken);
        Assert.Equal("备份新文", taken[0].Note);                        // 备份较新覆盖本地旧文
        Assert.Equal(2000, taken[0].UpdatedAt);
        var all = await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        Assert.Equal(3, all.Count);
        var fresh = Assert.Single(all, i => i.SourceId == "fresh");
        var added = await dst.Items.GetReleaseNotesAsync(fresh.Id, CancellationToken.None);
        Assert.Single(added);
        Assert.Equal("增量笔记", added[0].Note);                        // 本地没有的笔记纯增量进账
    }

    [Fact]
    public async Task Restore_Merge_SameBackupTwice_IsStableForReleaseNotes()
    {
        // 同一份备份 Merge 重跑：upsert 幂等不抖动（条数不变・内容不变），命中两遍都报
        // （被本地同刻笔记挡下的也算「对上了」——P-9 含挡下命中）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "rn2", "重跑宿主");
        await src.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = item.Id, Tag = "v3.0", Note = "重跑不翻倍", UpdatedAt = 1_800_000_000L }, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr1 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        var rr2 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr1.Success);
        Assert.True(rr2.Success);
        Assert.Equal(1, rr1.ReleaseNotesRestored);
        Assert.Equal(1, rr2.ReleaseNotesRestored);                     // 重跑仍报命中（挡下＝对上了）

        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        var notes = await dst.Items.GetReleaseNotesAsync(restored.Id, CancellationToken.None);
        Assert.Single(notes);                                          // UNIQUE(item_id, tag)＋upsert：不翻倍
        Assert.Equal("重跑不翻倍", notes[0].Note);
    }

    [Fact]
    public async Task Restore_Replace_ClearsExistingReleaseNotesBeforeImport()
    {
        // Replace＝精确还原：本机旧笔记必须清掉。release_notes 无外键——ClearItemsAsync 不级联清它，
        // 不显式走 ClearReleaseNotesAsync 的话旧笔记以孤儿行留库、导入后新旧两代并存。
        // 活条目查询看不出孤儿行，数表才钉得住这颗。
        var src = Seed(_db1);
        var s = await UpsertAsync(src.Items, "test", "s2", "备份条目");
        await src.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = s.Id, Tag = "v5.0", Note = "备份笔记", UpdatedAt = 1_800_000_000L }, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var d = await UpsertAsync(dst.Items, "test", "d2", "本机条目");
        await dst.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = d.Id, Tag = "v9.9", Note = "本机旧笔记", UpdatedAt = 1_700_000_000L }, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.ReleaseNotesRestored);
        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        Assert.Equal("s2", restored.SourceId);                         // 只剩备份那份
        var notes = await dst.Items.GetReleaseNotesAsync(restored.Id, CancellationToken.None);
        Assert.Single(notes);
        Assert.Equal("备份笔记", notes[0].Note);
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM release_notes";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));    // 旧笔记的行不在表里（⛔ 孤儿残留）
        }
    }

    [Fact]
    public async Task Export_WithoutReleaseNotes_OmitsSection_OldEnvelopeShapeIntact()
    {
        // 没钉笔记：ReleaseNotes=null＋WhenWritingNull——整节不出现在档里，与老版本（没有这一节）
        // 的序列化形状一致，老档校验和照验照过（与摘抄同一条兼容路，⛔ 空表形状）。
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "test", "n2", "没钉笔记的条目");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        Assert.DoesNotContain("\"releaseNotes\"", await File.ReadAllTextAsync(file));

        var env = await BackupService.ReadAsync(file, CancellationToken.None);   // 校验和照验照过
        Assert.Null(env.Payload.ReleaseNotes);
    }

    [Fact]
    public async Task Restore_CountsOnlyReleaseNotesMatchingAnItem_AndDropsMalformedRows()
    {
        // P-9 计数诚实性：载荷里混进「没主人」的笔记（另一套归一规则版本的备份常态）——
        // 对不上条目的不计入 ReleaseNotesRestored（0 命中不冒充「已恢复」）；空正文/空 tag
        // 的行在校验节就被剔除（空壳钉回去了也是一行看不见的行）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "p9n", "计数宿主");
        await src.Items.UpsertReleaseNoteAsync(new ReleaseNote { ItemId = item.Id, Tag = "v7.0", Note = "对得上的笔记", UpdatedAt = 1_800_000_000L }, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        env.Payload.ReleaseNotes!.Add(new ReleaseNoteRecord("test", "ghost", "v1.0", "没主人的笔记", 1L));
        env.Payload.ReleaseNotes.Add(new ReleaseNoteRecord("test", "p9n", "v8.0", "   ", 1L));   // 空正文：校验节剔除
        env.Payload.ReleaseNotes.Add(new ReleaseNoteRecord("test", "p9n", "  ", "空 tag 也剔", 1L));   // 空 tag：校验节剔除
        env.Checksum = BackupService.ComputeChecksum(env.Payload);       // 手改载荷要重算（internal 可调）

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.ReleaseNotesRestored);                     // 4 条手改后只剩 1 条业务键有效且对上
        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        var notes = await dst.Items.GetReleaseNotesAsync(restored.Id, CancellationToken.None);
        Assert.Single(notes);
        Assert.Equal("对得上的笔记", notes[0].Note);                    // 空壳行没被钉上
    }

    // ── issue/gist 收藏进备份包（片394·㉘族余刀：P-317 ㉘ issue 收藏・P-318 gist 收藏）──
    // 判据：两节可空（同摘抄——老档形状不动）；issue 关联走 (source, source_id) 业务键＋
    // kind 存库短名＋编号四元组（行 id 跨机不保真），gist 业务键 gist_id 单列（顶层实体）；
    // 冲突裁决＝本地已在挡下（快照不刷现况——要刷新走「再收一次」）；Merge 重跑幂等；
    // Replace 显式清两表（issue_bookmarks 无外键不级联・gist 不清则「还原到备份时刻」不精确）。

    [Fact]
    public async Task ExportAndRestore_RoundTripsIssueAndGistBookmarksAndSkipsOrphanRows()
    {
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "ib1", "收藏宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddIssueBookmarkAsync(new IssueBookmark
        {
            ItemId = item.Id, Kind = IssueBookmarkKind.Issue, Number = 101,
            Url = "https://github.com/o/r/issues/101", Title = "收藏的 issue",
            State = "open", Author = "someone", CollectedAt = now,
        }, CancellationToken.None);
        await src.Items.AddIssueBookmarkAsync(new IssueBookmark
        {
            ItemId = item.Id, Kind = IssueBookmarkKind.PullRequest, Number = 7,
            Url = "https://github.com/o/r/pull/7", Title = "收藏的 PR",
            State = "merged", Author = null, CollectedAt = now + 5,
        }, CancellationToken.None);
        // 孤儿行（主人 id 不存在）：JOIN items 不上——主人不跟着走就别带（同摘抄/版本笔记口径）
        using (var conn = src.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO issue_bookmarks (item_id, kind, number, url, title, state, author, collected_at) VALUES (999999, 'issue', 1, 'https://github.com/o/r/issues/1', '孤儿收藏', 'open', NULL, 1)";
            cmd.ExecuteNonQuery();
        }
        await src.Items.AddGistBookmarkAsync(new GistBookmark
        {
            GistId = "abc123def456", Url = "https://gist.github.com/abc123def456",
            Description = "常用脚本", Owner = "someone", IsPublic = true,
            FileNames = new List<string> { "a.cs", "b.md" }, UpdatedAtUnix = now + 2, CollectedAt = now + 10,
        }, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        Assert.NotNull(env.Payload.IssueBookmarks);                        // 有收藏＝节在
        Assert.Equal(2, env.Payload.IssueBookmarks!.Count);                // 孤儿行没进载荷
        Assert.Equal("issue", env.Payload.IssueBookmarks[0].Kind);         // 载荷序确定性：kind 升序在前
        Assert.Equal(101L, env.Payload.IssueBookmarks[0].Number);
        Assert.Equal("pr", env.Payload.IssueBookmarks[1].Kind);            // 存库短名原样走（不从回执猜改判）
        Assert.Equal(7L, env.Payload.IssueBookmarks[1].Number);
        Assert.NotNull(env.Payload.GistBookmarks);
        var payloadGist = Assert.Single(env.Payload.GistBookmarks!);
        Assert.Equal(new List<string> { "a.cs", "b.md" }, payloadGist.FileNames);   // file_names JSON 数组解析形

        var dst = Seed(_db2);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(2, rr.IssueBookmarksRestored);
        Assert.Equal(1, rr.GistBookmarksRestored);
        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        var bookmarks = await dst.Items.GetIssueBookmarksAsync(restored.Id, CancellationToken.None);
        Assert.Equal(2, bookmarks.Count);
        // 编号升序（GitHub 上的自然叙事序）：7(pr) 在前、101(issue) 在后
        Assert.Equal(7L, bookmarks[0].Number);
        Assert.Equal(IssueBookmarkKind.PullRequest, bookmarks[0].Kind);
        Assert.Equal("merged", bookmarks[0].State);                        // PR 规范形状态跨机存续
        Assert.Null(bookmarks[0].Author);                                  // 诚实空跨机存续
        Assert.Equal(now + 5, bookmarks[0].CollectedAt);                   // 首收时刻（身世）跨机存续
        Assert.Equal(101L, bookmarks[1].Number);
        Assert.Equal(IssueBookmarkKind.Issue, bookmarks[1].Kind);
        Assert.Equal("收藏的 issue", bookmarks[1].Title);
        var gists = await dst.Items.GetGistBookmarksAsync(CancellationToken.None);
        var g = Assert.Single(gists);
        Assert.Equal("abc123def456", g.GistId);
        Assert.Equal("常用脚本", g.Description);
        Assert.True(g.IsPublic);
        Assert.Equal(new List<string> { "a.cs", "b.md" }, g.FileNames);    // file_names JSON 数组往返
        Assert.Equal(now + 2, g.UpdatedAtUnix);
        Assert.Equal(now + 10, g.CollectedAt);
    }

    [Fact]
    public async Task Restore_Merge_SameBackupTwice_DoesNotDuplicateBookmarks()
    {
        // 同一份备份 Merge 重跑是文档口径的常规操作：NOT EXISTS 挡下——收藏不翻倍，
        // 第二遍仍报命中（挡下也算「对上了」——P-9 含幂等命中）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "ib2", "幂等宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddIssueBookmarkAsync(new IssueBookmark
        {
            ItemId = item.Id, Kind = IssueBookmarkKind.Issue, Number = 33,
            Url = "https://github.com/o/r/issues/33", Title = "重跑不翻倍",
            State = "open", Author = "someone", CollectedAt = now,
        }, CancellationToken.None);
        await src.Items.AddGistBookmarkAsync(new GistBookmark
        {
            GistId = "aa11", Url = "https://gist.github.com/aa11",
            Description = "重跑 gist", Owner = null, IsPublic = false,
            FileNames = new List<string>(), UpdatedAtUnix = null, CollectedAt = now,
        }, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr1 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        var rr2 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr1.Success);
        Assert.True(rr2.Success);
        Assert.Equal(1, rr1.IssueBookmarksRestored);
        Assert.Equal(1, rr2.IssueBookmarksRestored);                       // 重跑仍报命中（挡下＝对上了）
        Assert.Equal(1, rr1.GistBookmarksRestored);
        Assert.Equal(1, rr2.GistBookmarksRestored);

        var gists = await dst.Items.GetGistBookmarksAsync(CancellationToken.None);
        var g = Assert.Single(gists);                                      // gist_id 单列唯一：不翻倍
        Assert.False(g.IsPublic);                                          // secret 臂往返
        Assert.Null(g.Owner);                                              // 诚实空往返
        Assert.Null(g.UpdatedAtUnix);
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM issue_bookmarks";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));        // 业务键四元组：不翻倍
        }
    }

    [Fact]
    public async Task Restore_Merge_LocalBookmarkStays_SnapshotDoesNotOverwriteLiveState()
    {
        // 冲突裁决＝本地已在挡下：收藏的现况刷新要新鲜数据（引擎的幂等刷新走 live API），
        // 备份是冻结快照——本地已有的同键收藏原样留下（⛔ 被旧快照盖掉），挡下也算「对上了」（P-9）。
        var src = Seed(_db1);
        var s = await UpsertAsync(src.Items, "test", "keep9", "备份宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddIssueBookmarkAsync(new IssueBookmark
        {
            ItemId = s.Id, Kind = IssueBookmarkKind.Issue, Number = 5,
            Url = "https://github.com/o/r/issues/5", Title = "快照旧标题",
            State = "open", Author = "a", CollectedAt = now,
        }, CancellationToken.None);
        await src.Items.AddGistBookmarkAsync(new GistBookmark
        {
            GistId = "gg77", Url = "https://gist.github.com/gg77",
            Description = "快照旧描述", Owner = "a", IsPublic = true,
            FileNames = new List<string> { "old.cs" }, UpdatedAtUnix = now, CollectedAt = now,
        }, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var d = await UpsertAsync(dst.Items, "test", "keep9", "本机宿主");
        await dst.Items.AddIssueBookmarkAsync(new IssueBookmark
        {
            ItemId = d.Id, Kind = IssueBookmarkKind.Issue, Number = 5,
            Url = "https://github.com/o/r/issues/5", Title = "本地新标题",
            State = "closed", Author = "b", CollectedAt = now - 100,
        }, CancellationToken.None);
        await dst.Items.AddGistBookmarkAsync(new GistBookmark
        {
            GistId = "gg77", Url = "https://gist.github.com/gg77",
            Description = "本地新描述", Owner = "b", IsPublic = true,
            FileNames = new List<string> { "new.cs" }, UpdatedAtUnix = now - 100, CollectedAt = now - 100,
        }, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.IssueBookmarksRestored);                        // 挡下＝对上了
        Assert.Equal(1, rr.GistBookmarksRestored);
        var bookmarks = await dst.Items.GetIssueBookmarksAsync(d.Id, CancellationToken.None);
        Assert.Single(bookmarks);
        Assert.Equal("本地新标题", bookmarks[0].Title);                     // 本地现况原样留下——旧快照没盖掉
        Assert.Equal("closed", bookmarks[0].State);
        Assert.Equal("b", bookmarks[0].Author);
        Assert.Equal(now - 100, bookmarks[0].CollectedAt);                 // 本地身世（首收时刻）不动
        var gists = await dst.Items.GetGistBookmarksAsync(CancellationToken.None);
        var g = Assert.Single(gists);
        Assert.Equal("本地新描述", g.Description);                          // gist 同裁决：快照不刷现况
        Assert.Equal("b", g.Owner);
        Assert.Equal(new List<string> { "new.cs" }, g.FileNames);
    }

    [Fact]
    public async Task Restore_Replace_ClearsExistingIssueAndGistBookmarksBeforeImport()
    {
        // Replace＝精确还原：本机旧收藏必须清掉。issue_bookmarks 无外键——ClearItemsAsync 不级联
        // 清它，不显式清就给精确还原留孤儿行；gist 收藏顶层无孤儿那一说，不清的话备份之后
        // 新收的仍留在「还原到备份时刻」之后。活条目查询看不出 issue 侧的孤儿行，数表才钉得住。
        var src = Seed(_db1);
        var s = await UpsertAsync(src.Items, "test", "s9", "备份条目");
        const long now = 1_800_000_000L;
        await src.Items.AddIssueBookmarkAsync(new IssueBookmark
        {
            ItemId = s.Id, Kind = IssueBookmarkKind.Issue, Number = 9,
            Url = "https://github.com/o/r/issues/9", Title = "备份收藏",
            State = "open", Author = "a", CollectedAt = now,
        }, CancellationToken.None);
        await src.Items.AddGistBookmarkAsync(new GistBookmark
        {
            GistId = "bk9", Url = "https://gist.github.com/bk9",
            Description = "备份 gist", Owner = "a", IsPublic = true,
            FileNames = new List<string>(), UpdatedAtUnix = null, CollectedAt = now,
        }, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var d = await UpsertAsync(dst.Items, "test", "d9", "本机条目");
        await dst.Items.AddIssueBookmarkAsync(new IssueBookmark
        {
            ItemId = d.Id, Kind = IssueBookmarkKind.Issue, Number = 3,
            Url = "https://github.com/o/r/issues/3", Title = "本机旧收藏",
            State = "open", Author = "z", CollectedAt = now - 50,
        }, CancellationToken.None);
        await dst.Items.AddGistBookmarkAsync(new GistBookmark
        {
            GistId = "local9", Url = "https://gist.github.com/local9",
            Description = "本机旧 gist", Owner = "z", IsPublic = false,
            FileNames = new List<string>(), UpdatedAtUnix = null, CollectedAt = now - 50,
        }, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.IssueBookmarksRestored);
        Assert.Equal(1, rr.GistBookmarksRestored);
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM issue_bookmarks";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));        // 本机旧收藏的行不在表里（⛔ 孤儿残留）
            cmd.CommandText = "SELECT COUNT(*) FROM gist_bookmarks";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));        // 备份之后新收的不留在「还原到备份时刻」之后
        }
        var gists = await dst.Items.GetGistBookmarksAsync(CancellationToken.None);
        Assert.Equal("bk9", Assert.Single(gists).GistId);                  // 只剩备份那份
    }

    [Fact]
    public async Task Export_WithoutIssueOrGistBookmarks_OmitsSections_OldEnvelopeShapeIntact()
    {
        // 没收藏：两节 null＋WhenWritingNull——整节不出现在档里，与老版本（没有这两节）的
        // 序列化形状一致，老档校验和照验照过（与摘抄/版本笔记同一条兼容路，⛔ 空表形状）。
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "test", "n9", "没收藏的条目");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var text = await File.ReadAllTextAsync(file);
        Assert.DoesNotContain("\"issueBookmarks\"", text);
        Assert.DoesNotContain("\"gistBookmarks\"", text);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);   // 校验和照验照过
        Assert.Null(env.Payload.IssueBookmarks);
        Assert.Null(env.Payload.GistBookmarks);
    }

    [Fact]
    public async Task Restore_CountsOnlyMatchedBookmarks_AndDropsMalformedRows()
    {
        // P-9 计数诚实性：载荷里混进「没主人」的 issue 收藏（另一套归一规则版本的备份常态）——
        // 对不上条目的不计入 IssueBookmarksRestored（0 命中不冒充「已恢复」）；认不出的 kind/
        // 非正数编号/空 gist_id 的行在校验节就被剔除（认不出的身份挂回去也是一行认不出的行）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "p9k", "计数宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddIssueBookmarkAsync(new IssueBookmark
        {
            ItemId = item.Id, Kind = IssueBookmarkKind.Issue, Number = 42,
            Url = "https://github.com/o/r/issues/42", Title = "对得上的收藏",
            State = "open", Author = "a", CollectedAt = now,
        }, CancellationToken.None);
        await src.Items.AddGistBookmarkAsync(new GistBookmark
        {
            GistId = "ok99", Url = "https://gist.github.com/ok99",
            Description = "对得上的 gist", Owner = "a", IsPublic = true,
            FileNames = new List<string> { "x.py" }, UpdatedAtUnix = null, CollectedAt = now,
        }, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        env.Payload.IssueBookmarks!.Add(new IssueBookmarkRecord("test", "ghost", "issue", 43,
            "https://github.com/o/r/issues/43", "没主人的收藏", "open", null, 1L));
        env.Payload.IssueBookmarks.Add(new IssueBookmarkRecord("test", "p9k", "weird", 44,
            "u", "认不出的 kind", "open", null, 1L));                      // kind 不在三个存库短名里：校验节剔除
        env.Payload.IssueBookmarks.Add(new IssueBookmarkRecord("test", "p9k", "issue", 0,
            "u", "编号非正数", "open", null, 1L));                          // number≤0：校验节剔除
        env.Payload.GistBookmarks!.Add(new GistBookmarkRecord("", "u", null, null, true,
            new List<string>(), null, 1L));                                 // 空 gist_id：校验节剔除
        env.Checksum = BackupService.ComputeChecksum(env.Payload);          // 手改载荷要重算（internal 可调）

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.IssueBookmarksRestored);                        // 3 条手改后只剩 1 条业务键有效且对上
        Assert.Equal(1, rr.GistBookmarksRestored);
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM issue_bookmarks";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));        // ghost 没对上条目：没落行
            cmd.CommandText = "SELECT COUNT(*) FROM gist_bookmarks";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));        // 空壳行没被落库
        }
        var gists = await dst.Items.GetGistBookmarksAsync(CancellationToken.None);
        Assert.Equal("ok99", Assert.Single(gists).GistId);
    }

    [Fact]
    public async Task ExportAndRestore_RoundTripsChatTurnsAndSkipsOrphanRows()
    {
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "ct1", "问答宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddItemChatTurnAsync(item.Id, "这个库怎么初始化？", "跑 migrate.sh 就行。", now, CancellationToken.None);
        await src.Items.AddItemChatTurnAsync(item.Id, "支持哪些数据库？", "只支持 SQLite。", now + 5, CancellationToken.None);
        // 孤儿行（主人 id 不存在）：JOIN items 不上——主人不跟着走就别带（同摘抄/收藏口径）
        using (var conn = src.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO ai_chat_turns (item_id, question, answer, created_at) VALUES (999999, '孤儿问', '孤儿答', 1)";
            cmd.ExecuteNonQuery();
        }

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        Assert.NotNull(env.Payload.AiChatTurns);                            // 有轮＝节在
        Assert.Equal(2, env.Payload.AiChatTurns!.Count);                    // 孤儿行没进载荷
        Assert.Equal("这个库怎么初始化？", env.Payload.AiChatTurns[0].Question);   // 载荷序确定性：行 id 升序在前
        Assert.Equal("支持哪些数据库？", env.Payload.AiChatTurns[1].Question);

        var dst = Seed(_db2);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(2, rr.AiChatTurnsRestored);
        var restored = Assert.Single(await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None));
        var turns = await dst.Items.GetItemChatTurnsAsync(restored.Id, CancellationToken.None);
        Assert.Equal(2, turns.Count);
        // 回放序（id 升序＝时间序）跨机不乱：载荷序落库、新自增 id 按同一顺序发放
        Assert.Equal("这个库怎么初始化？", turns[0].Question);
        Assert.Equal("跑 migrate.sh 就行。", turns[0].Answer);
        Assert.Equal(now, turns[0].CreatedAt);                              // 落轮时刻跨机存续
        Assert.Equal("支持哪些数据库？", turns[1].Question);
        Assert.Equal("只支持 SQLite。", turns[1].Answer);
        Assert.Equal(now + 5, turns[1].CreatedAt);
    }

    [Fact]
    public async Task Restore_Merge_SameBackupTwice_DoesNotDuplicateChatTurns()
    {
        // 同一份备份 Merge 重跑是文档口径的常规操作：NOT EXISTS 挡下——轮不翻倍，
        // 第二遍仍报命中（挡下也算「对上了」——P-9 含幂等命中）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "ct2", "幂等宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddItemChatTurnAsync(item.Id, "重跑不翻倍？", "不翻倍。", now, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr1 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        var rr2 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr1.Success);
        Assert.True(rr2.Success);
        Assert.Equal(1, rr1.AiChatTurnsRestored);
        Assert.Equal(1, rr2.AiChatTurnsRestored);                           // 重跑仍报命中（挡下＝对上了）
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM ai_chat_turns";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));         // 两半原文＋落轮时刻全同：不翻倍
        }
    }

    [Fact]
    public async Task Restore_Merge_LocalTurnsStay_SnapshotDoesNotOverwriteLiveChat()
    {
        // 冲突裁决＝本地已在挡下：问答历史是用户研究记录（非可再生物），本地已有的同轮原样留下
        // （⛔ 被旧快照挤掉），挡下也算「对上了」（P-9）；备份之后本地新问的轮照留。
        var src = Seed(_db1);
        var s = await UpsertAsync(src.Items, "test", "keep10", "备份宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddItemChatTurnAsync(s.Id, "它能导出吗？", "能，走备份包。", now, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var d = await UpsertAsync(dst.Items, "test", "keep10", "本机宿主");
        // 本地已有同一轮（两半原文＋落轮时刻全同）＋备份之后本地新问的一轮
        await dst.Items.AddItemChatTurnAsync(d.Id, "它能导出吗？", "能，走备份包。", now, CancellationToken.None);
        await dst.Items.AddItemChatTurnAsync(d.Id, "备份之后新问的？", "照留。", now + 100, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.AiChatTurnsRestored);                            // 挡下＝对上了
        var turns = await dst.Items.GetItemChatTurnsAsync(d.Id, CancellationToken.None);
        Assert.Equal(2, turns.Count);                                       // 不翻倍：本地两轮原样留下
        Assert.Equal("它能导出吗？", turns[0].Question);
        Assert.Equal("备份之后新问的？", turns[1].Question);                  // 本地新轮不被旧快照挤掉
    }

    [Fact]
    public async Task Restore_Replace_ClearsExistingChatTurnsBeforeImport()
    {
        // Replace＝精确还原：本机旧问答必须清掉。ai_chat_turns 无外键——ClearItemsAsync 不级联
        // 清它，不显式清就给精确还原留孤儿行。活条目查询看不出孤儿行，数表才钉得住。
        var src = Seed(_db1);
        var s = await UpsertAsync(src.Items, "test", "s10", "备份条目");
        const long now = 1_800_000_000L;
        await src.Items.AddItemChatTurnAsync(s.Id, "备份里的问", "备份里的答", now, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var d = await UpsertAsync(dst.Items, "test", "d10", "本机条目");
        await dst.Items.AddItemChatTurnAsync(d.Id, "本机旧问", "本机旧答", now - 50, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.AiChatTurnsRestored);
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM ai_chat_turns";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));         // 本机旧轮的行不在表里（⛔ 孤儿残留）
        }
    }

    [Fact]
    public async Task Export_WithoutChatTurns_OmitsSection_OldEnvelopeShapeIntact()
    {
        // 没问过：节 null＋WhenWritingNull——整节不出现在档里，与老版本（没有这一节）的
        // 序列化形状一致，老档校验和照验照过（与摘抄/收藏同一条兼容路，⛔ 空表形状）。
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "test", "n10", "没问过的条目");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var text = await File.ReadAllTextAsync(file);
        Assert.DoesNotContain("\"aiChatTurns\"", text);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);   // 校验和照验照过
        Assert.Null(env.Payload.AiChatTurns);
    }

    [Fact]
    public async Task Restore_CountsOnlyMatchedChatTurns_AndDropsMalformedRows()
    {
        // P-9 计数诚实性：载荷里混进「没主人」的轮（另一套归一规则版本的备份常态）——
        // 对不上条目的不计入 AiChatTurnsRestored（0 命中不冒充「已恢复」）；空问/空答的
        // 半壳行在校验节就被剔除（成了的轮两半都在——半壳行挂回去也是一轮回放不出来的轮）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "p9t", "计数宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddItemChatTurnAsync(item.Id, "对得上的问", "对得上的答", now, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        Assert.NotNull(env.Payload.AiChatTurns);
        env.Payload.AiChatTurns!.Add(new AiChatTurnRecord("test", "ghost", "没主人的问", "没主人的答", 1L));
        env.Payload.AiChatTurns.Add(new AiChatTurnRecord("test", "p9t", "", "空问的半壳", 1L));       // 空问：校验节剔除
        env.Payload.AiChatTurns.Add(new AiChatTurnRecord("test", "p9t", "空答的半壳", "  ", 1L));      // 空答：校验节剔除
        env.Checksum = BackupService.ComputeChecksum(env.Payload);          // 手改载荷要重算（internal 可调）

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.AiChatTurnsRestored);                            // 4 条手改后只剩 1 条业务键有效且对上
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM ai_chat_turns";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));         // ghost 没对上条目：没落行
        }
    }

    [Fact]
    public async Task ExportAndRestore_RoundTripsItemBoardsAndSkipsOrphanRows()
    {
        var src = Seed(_db1);
        var item1 = await UpsertAsync(src.Items, "test", "ib1", "挂联宿主一");
        var item2 = await UpsertAsync(src.Items, "test", "ib2", "挂联宿主二");
        const long now = 1_800_000_000L;
        const string board01 = "b1000000-0000-0000-0000-000000000001";
        const string board02 = "b1000000-0000-0000-0000-000000000002";
        // 同一块板（board01）挂两颗条目＋宿主二再挂第二块：归属账三类形状一次钉全
        await src.Items.AddItemBoardAsync(item1.Id, board01, now, CancellationToken.None);
        await src.Items.AddItemBoardAsync(item2.Id, board01, now + 10, CancellationToken.None);
        await src.Items.AddItemBoardAsync(item2.Id, board02, now + 20, CancellationToken.None);
        // 孤儿行（主人 id 不存在）：JOIN items 不上——主人不跟着走就别带（同摘抄/问答历史口径）
        using (var conn = src.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO item_boards (item_id, scene_id, created_at) VALUES (999999, '孤儿板', 1)";
            cmd.ExecuteNonQuery();
        }

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        Assert.NotNull(env.Payload.ItemBoards);                              // 有挂联＝节在
        Assert.Equal(3, env.Payload.ItemBoards!.Count);                      // 孤儿行没进载荷
        // 载荷序确定性：条目业务键＋scene_id 升序
        Assert.Equal("ib1", env.Payload.ItemBoards[0].SourceId);
        Assert.Equal(board01, env.Payload.ItemBoards[0].SceneId);
        Assert.Equal(now, env.Payload.ItemBoards[0].CreatedAt);              // 挂联时刻跨机存续
        Assert.Equal("ib2", env.Payload.ItemBoards[1].SourceId);
        Assert.Equal(board01, env.Payload.ItemBoards[1].SceneId);
        Assert.Equal("ib2", env.Payload.ItemBoards[2].SourceId);
        Assert.Equal(board02, env.Payload.ItemBoards[2].SceneId);

        var dst = Seed(_db2);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(3, rr.ItemBoardsRestored);
        var all = await dst.Items.GetAllAsync(
            new BrowseFilter { IncludeHidden = true, Limit = 1000 }, CancellationToken.None);
        var r1 = Assert.Single(all, i => i.SourceId == "ib1");
        var r2 = Assert.Single(all, i => i.SourceId == "ib2");
        var boards1 = await dst.Items.GetItemBoardsAsync(r1.Id, CancellationToken.None);
        var b1 = Assert.Single(boards1);
        Assert.Equal(board01, b1.SceneId);
        Assert.Equal(now, b1.CreatedAt);
        var boards2 = await dst.Items.GetItemBoardsAsync(r2.Id, CancellationToken.None);
        Assert.Equal(2, boards2.Count);
        // 清单序（挂上时间降序）：后挂的 board02 在前
        Assert.Equal(board02, boards2[0].SceneId);
        Assert.Equal(now + 20, boards2[0].CreatedAt);
        Assert.Equal(board01, boards2[1].SceneId);
        Assert.Equal(now + 10, boards2[1].CreatedAt);
    }

    [Fact]
    public async Task Restore_Merge_SameBackupTwice_DoesNotDuplicateItemBoards()
    {
        // 同一份备份 Merge 重跑是文档口径的常规操作：NOT EXISTS 挡下——挂联不翻倍
        // （表自己的 UNIQUE(item_id, scene_id) 幂等锚），第二遍仍报命中（挡下也算「对上了」——P-9 含幂等命中）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "ib3", "幂等挂联宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddItemBoardAsync(item.Id, "b1000000-0000-0000-0000-000000000003", now, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr1 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);
        var rr2 = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr1.Success);
        Assert.True(rr2.Success);
        Assert.Equal(1, rr1.ItemBoardsRestored);
        Assert.Equal(1, rr2.ItemBoardsRestored);                             // 重跑仍报命中（挡下＝对上了）
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM item_boards";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));         // 双键挡下：不翻倍
        }
    }

    [Fact]
    public async Task Restore_Merge_LocalItemBoardsStay_SnapshotDoesNotOverwriteLiveLinks()
    {
        // 冲突裁决＝本地已在挡下：挂联是用户的归属记录（非可再生物），本地已有的挂联原样留下
        // （⛔ 被旧快照挤掉），挡下也算「对上了」（P-9）；备份之后本地新挂的照留。
        // created_at 不参与挡下键（挂联的身份是双键）：本地先挂的那一刻照留。
        var src = Seed(_db1);
        var s = await UpsertAsync(src.Items, "test", "keep30", "备份宿主");
        const long now = 1_800_000_000L;
        const string board04 = "b1000000-0000-0000-0000-000000000004";
        await src.Items.AddItemBoardAsync(s.Id, board04, now, CancellationToken.None);

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var d = await UpsertAsync(dst.Items, "test", "keep30", "本机宿主");
        // 本地已挂同一块板（created_at 与备份不同——挡下键不含它）＋备份之后本地新挂的一块
        await dst.Items.AddItemBoardAsync(d.Id, board04, now + 77, CancellationToken.None);
        await dst.Items.AddItemBoardAsync(d.Id, "b1000000-0000-0000-0000-000000000098", now + 90, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.ItemBoardsRestored);                              // 挡下＝对上了
        var boards = await dst.Items.GetItemBoardsAsync(d.Id, CancellationToken.None);
        Assert.Equal(2, boards.Count);                                       // 不翻倍：本地两条挂联原样留下
        Assert.Equal("b1000000-0000-0000-0000-000000000098", boards[0].SceneId);   // 备份后新挂的没被旧快照挤掉
        Assert.Equal(board04, boards[1].SceneId);
        Assert.Equal(now + 77, boards[1].CreatedAt);                         // 本地先挂的那一刻照留
    }

    [Fact]
    public async Task Restore_Replace_ClearsExistingItemBoardsBeforeImport()
    {
        // Replace＝精确还原：本机旧挂联必须清掉。item_boards 无外键——ClearItemsAsync 不级联
        // 清它，不显式清就给精确还原留孤儿行。活条目查询看不出孤儿行，数表才钉得住。
        var src = Seed(_db1);
        var s = await UpsertAsync(src.Items, "test", "s30", "备份条目");
        const long now = 1_800_000_000L;
        await src.Items.AddItemBoardAsync(s.Id, "b1000000-0000-0000-0000-000000000005", now, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var d = await UpsertAsync(dst.Items, "test", "d30", "本机条目");
        await dst.Items.AddItemBoardAsync(d.Id, "b1000000-0000-0000-0000-000000000077", now - 50, CancellationToken.None);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.ItemBoardsRestored);
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM item_boards";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));         // 本机旧挂联的行不在表里（⛔ 孤儿残留）
        }
    }

    [Fact]
    public async Task Export_WithoutItemBoards_OmitsSection_OldEnvelopeShapeIntact()
    {
        // 没挂过：节 null＋WhenWritingNull——整节不出现在档里，与老版本（没有这一节）的
        // 序列化形状一致，老档校验和照验照过（与摘抄/问答历史同一条兼容路，⛔ 空表形状）。
        var src = Seed(_db1);
        await UpsertAsync(src.Items, "test", "n30", "没挂过的条目");

        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var text = await File.ReadAllTextAsync(file);
        Assert.DoesNotContain("\"itemBoards\"", text);

        var env = await BackupService.ReadAsync(file, CancellationToken.None);   // 校验和照验照过
        Assert.Null(env.Payload.ItemBoards);
    }

    [Fact]
    public async Task Restore_CountsOnlyMatchedItemBoards_AndDropsMalformedRows()
    {
        // P-9 计数诚实性：载荷里混进「没主人」的挂联（另一套归一规则版本的备份常态）——
        // 对不上条目的不计入 ItemBoardsRestored（0 命中不冒充「已恢复」）；空板 id 的
        // 空壳行在校验节就被剔除（板 id 空＝那行挂联谁也对不上）。
        var src = Seed(_db1);
        var item = await UpsertAsync(src.Items, "test", "p9b", "计数宿主");
        const long now = 1_800_000_000L;
        await src.Items.AddItemBoardAsync(item.Id, "b1000000-0000-0000-0000-000000000006", now, CancellationToken.None);
        var file = Path.Combine(Path.GetTempPath(), $"bk_{Guid.NewGuid():N}.json");
        await src.Backup.ExportToFileAsync(file, CancellationToken.None);

        var dst = Seed(_db2);
        var env = await BackupService.ReadAsync(file, CancellationToken.None);
        Assert.NotNull(env.Payload.ItemBoards);
        env.Payload.ItemBoards!.Add(new ItemBoardRecord("test", "ghost", "b1000000-0000-0000-0000-000000000009", 1L));
        env.Payload.ItemBoards.Add(new ItemBoardRecord("test", "p9b", "   ", 1L));      // 空板 id：校验节剔除
        env.Checksum = BackupService.ComputeChecksum(env.Payload);          // 手改载荷要重算（internal 可调）

        var rr = await dst.Backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None);

        Assert.True(rr.Success);
        Assert.Equal(1, rr.ItemBoardsRestored);                              // 3 条手改后只剩 1 条业务键有效且对上
        using (var conn = dst.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM item_boards";
            Assert.Equal(1L, Convert.ToInt64(cmd.ExecuteScalar()));         // ghost 没对上条目：没落行
        }
    }
}
