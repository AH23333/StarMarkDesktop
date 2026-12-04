#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.Backup;
using StarMark.Core.Backup;
using StarMark.Data;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片383·P-335 ㉖ 第二刀＝「README 离线快照」与备份基建联动（换机不丢）的行为面：
/// <b>货（档）随包走、账（star_readme_snapshots 行）不随包</b>——轮转查询条目驱动、
/// 没行的排最前全量重拉自愈，UI 与菜单全读盘不读行，行不随包走对用户完全无感（侦查定案）。
/// <para>要钉住的裁决：① 导出按<b>载荷条目</b>认领快照（id &gt; 0 且盘上有档），
/// 孤儿档与半途件不进包；② 恢复按「包里旧条目 id → 导入后本机新 id」<b>重映射</b>落盘——
/// 行 id 跨机不保真（v12 的 AUTOINCREMENT 只发不复用），照抄档名＝写到没人认领的号码上；
/// ③ 三道闸（形状／上限／不覆盖本机已有）与 boards/drops 同构；④ 回执按「这份包里到底带没带」
/// 分档，没带一句不提（对包内容的断言，包里没那一族就没资格说）。</para>
/// <para>这一批的东西<b>几乎全都必须碰真文件系统才验得出来</b>（包里到底有几份、换机之后档落没落盘、
/// 本机已有的份有没有被覆盖——都是磁盘上的事实），所以真库真包往返（⛔ mock 那颗包）；
/// 档库经 <see cref="ReadmeArchive.FolderOverride"/> 改道临时目录（写读两侧共用同一字段，
/// 与 <see cref="ReadmeSnapshotTests"/> 同一条纪律）。</para>
/// </summary>
public sealed class ReadmeBackupChainTests : IDisposable
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"starmark_readmebk_{Guid.NewGuid():N}.db");
    private readonly string _archive = Path.Combine(Path.GetTempPath(), $"starmark_readmebk_dir_{Guid.NewGuid():N}");
    private readonly string _backupDir = Path.Combine(Path.GetTempPath(), $"starmark_readmebk_bk_{Guid.NewGuid():N}");
    private readonly DbConnectionFactory _factory;
    private readonly ItemRepository _repo;
    private readonly BackupService _backup;

    /// <summary>本例真写出去的导出文件（Dispose 时清掉，含换名后的另一半）。</summary>
    private readonly List<string> _exports = new();

    public ReadmeBackupChainTests()
    {
        Directory.CreateDirectory(_archive);
        Directory.CreateDirectory(_backupDir);
        // ⛔ 不改道＝往用户真实快照档库里写测试件/删测试件（与 ClipDropAssets.FolderOverride 同一条纪律）。
        ReadmeArchive.FolderOverride = _archive;
        BackupService.SnapshotDirectoryOverride = _backupDir;
        _factory = new DbConnectionFactory(_db);
        new MigrationRunner(_factory).EnsureSchema();
        _repo = new ItemRepository(_factory);
        _backup = new BackupService(new BackupRepository(_factory));
    }

    public void Dispose()
    {
        ReadmeArchive.FolderOverride = null;
        BackupService.SnapshotDirectoryOverride = null;
        foreach (var p in new[] { _db, _db + "-wal", _db + "-shm" })
            try { File.Delete(p); } catch { }
        foreach (var d in new[] { _archive, _backupDir })
            try { Directory.Delete(d, true); } catch { }
        foreach (var f in _exports)
            try { if (File.Exists(f)) File.Delete(f); } catch { }
    }

    // ────────── 助手 ──────────

    /// <summary>在册 star 行（<see cref="ReadmeSnapshotTests"/> 的形状：全名只在 extra_json）。UpsertAsync 原地回填 Id。</summary>
    private async Task<Item> RecStarAsync(long repoId)
    {
        var star = new Item
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = $"repo-{repoId}",
            Title = $"repo-{repoId} · C#",
            Subtitle = $"owner/repo-{repoId}",
            Uri = $"https://github.com/owner/repo-{repoId}",
            ExtraJson = $"{{\"FullName\":\"owner/repo-{repoId}\",\"Owner\":\"owner\",\"Repo\":\"repo-{repoId}\",\"Language\":\"C#\"}}",
            CreatedAt = 100,
            UpdatedAt = 100,
            SyncedAt = 100,
        };
        await _repo.UpsertAsync(new[] { star }, CancellationToken.None);
        return star;
    }

    private static void WriteSnapshot(long itemId, string content)
        => File.WriteAllText(ReadmeArchive.PathFor(itemId), content);

    private static string ReadSnapshot(long itemId)
        => File.ReadAllText(ReadmeArchive.PathFor(itemId));

    /// <summary>换机演练：档库里清空（条目回来时快照一份都没有）。</summary>
    private void ClearArchive()
    {
        foreach (var f in Directory.GetFiles(_archive)) File.Delete(f);
    }

    /// <summary>要一份 .json 名字的目标路径（带附件导出会换成同名 .zip，返回的那才是实际写的）。</summary>
    private string Target()
    {
        var p = Path.Combine(_backupDir, $"out_{Guid.NewGuid():N}.json");
        _exports.Add(p);
        _exports.Add(BackupContainer.SwapExtension(p));
        return p;
    }

    /// <summary>包里的 <c>readme-archive/</c> 成员名（去掉前缀之后的整段）。</summary>
    private static List<string> ReadmePackageNames(string zipPath)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        return zip.Entries
            .Where(e => e.FullName.StartsWith(BackupContainer.ReadmePrefix, StringComparison.Ordinal))
            .Select(e => e.FullName[BackupContainer.ReadmePrefix.Length..])
            .ToList();
    }

    // ==================== 导出侧 ====================

    [Fact]
    public async Task ExportClaimsSnapshotsByPayloadItem_AndLeavesOrphansAndHalfWrittenFilesBehind()
    {
        var a = await RecStarAsync(101);
        var b = await RecStarAsync(102);
        WriteSnapshot(a.Id, "# A 的 README");
        WriteSnapshot(b.Id, "# B 的 README");
        // 孤儿档（id 不在载荷里）与半途件：都不是「这一份备份的条目认领的」，不该混进包。
        File.WriteAllText(Path.Combine(_archive, "999999.md"), "孤儿");
        File.WriteAllText(Path.Combine(_archive, a.Id + ".md.tmp"), "半途");

        var export = await _backup.ExportWithClipImagesAsync(Target());

        // 用户要拷走的是"一个文件"：条目与快照本体在同一份包里。
        Assert.True(BackupContainer.IsContainer(export.Path), "带快照的导出必须写成 .zip");
        Assert.Equal(2, export.Readmes);
        Assert.True(export.ReadmeBytes > 0);
        Assert.Equal(2, BackupContainer.CountReadmeEntries(export.Path));
        Assert.Equal(new[] { $"{a.Id}.md", $"{b.Id}.md" },
            ReadmePackageNames(export.Path).OrderBy(n => n, StringComparer.Ordinal).ToArray());
        // 清单照旧读得回（条目本体一句没变——账不随包走说的是行，条目本来就随包）
        Assert.Equal(2, (await BackupService.ReadAsync(export.Path)).Payload.Items.Count);
    }

    [Fact]
    public async Task AMachineWithoutAnySnapshotStillExportsAPlainJsonCarrier()
    {
        await RecStarAsync(201);
        var export = await _backup.ExportWithClipImagesAsync(Target());
        Assert.False(BackupContainer.IsContainer(export.Path), "快照一份都没有时载体仍是 .json");
        Assert.Equal(0, export.Readmes);
        Assert.Equal(0, export.ReadmeBytes);
    }

    // ==================== 恢复侧 ====================

    [Fact]
    public async Task RestoringOntoAFreshMachineRemapsTheSnapshotOntoTheNewRowId()
    {
        var star = await RecStarAsync(301);
        var oldId = star.Id;
        WriteSnapshot(oldId, "# 换机也翻得到的原文");
        var export = await _backup.ExportWithClipImagesAsync(Target());
        var env = await BackupService.ReadAsync(export.Path);
        ClearArchive();                          // 换机：条目回来了，快照一份都没有

        var result = await _backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None, export.Path);

        Assert.True(result.Success);
        // Replace 清库重导 ⇒ AUTOINCREMENT 只发不复用 ⇒ 新 id 必然不是旧号（重映射真正被考到的前提）
        var newId = env.Payload.Items[0].Id;
        Assert.NotEqual(oldId, newId);
        // 档跟着条目走：落在「导入后本机那条」的号码上，而不是照抄包里那颗旧号
        Assert.False(File.Exists(ReadmeArchive.PathFor(oldId)));
        Assert.True(File.Exists(ReadmeArchive.PathFor(newId)));
        Assert.Equal("# 换机也翻得到的原文", ReadSnapshot(newId));
        Assert.False(File.Exists(ReadmeArchive.PathFor(newId) + ReadmeArchive.TempSuffix), "半途件不该留在盘上");
        Assert.Equal(1, result.ReadmesRestored);
        Assert.Equal(0, result.ReadmesSkipped);
        Assert.Equal(0, result.ReadmesFailed);
        var readmes = LocAssert.Arm(result.Message, 5);      // readme 那一句是恢复回执的第六档：
        Assert.Equal("settings.data.backup.restoredReadmes", LocAssert.KeyOf(readmes));   // {0}条数{1}组件{2}图片{3}画板{4}拖入文件{5}readme
        Assert.Equal(1, LocAssert.Arg(readmes, 0));          // 包里带着 1 份
        Assert.Equal(1, LocAssert.Arg(readmes, 1));          // 写回 1 份
        LocAssert.Silent(readmes, 2);                        // 没跳过：那一档不许说话
        LocAssert.Silent(readmes, 3);                        // 没失败
    }

    [Fact]
    public async Task RestoringNeverOverwritesASnapshotThisMachineAlreadyHas()
    {
        var star = await RecStarAsync(401);
        WriteSnapshot(star.Id, "包里那份旧内容");
        var export = await _backup.ExportWithClipImagesAsync(Target());
        var env = await BackupService.ReadAsync(export.Path);
        // 本机这份还在盘上（Merge 那条路 id 不变）：旧备份不该把它顶掉。
        File.WriteAllText(ReadmeArchive.PathFor(star.Id), "我自己那份更新的内容");

        var result = await _backup.RestoreAsync(env, RestoreMode.Merge, null, CancellationToken.None, export.Path);

        Assert.Equal("我自己那份更新的内容", ReadSnapshot(star.Id));
        Assert.Equal(0, result.ReadmesRestored);
        Assert.Equal(1, result.ReadmesSkipped);
        Assert.Equal(0, result.ReadmesFailed);
        var skipped = LocAssert.Arm(LocAssert.Arm(result.Message, 5), 2);
        Assert.Equal("settings.data.backup.restoredReadmesSkipped", LocAssert.KeyOf(skipped));
        Assert.Equal(1, LocAssert.Arg(skipped, 0));
    }

    [Fact]
    public async Task HostileEntriesStaySkippedAndNothingLandsOutsideTheFolder()
    {
        var star = await RecStarAsync(501);
        WriteSnapshot(star.Id, "合法那份");
        var export = await _backup.ExportWithClipImagesAsync(Target());
        var env = await BackupService.ReadAsync(export.Path);
        // 手工往包里塞四条来路不明的成员：带 ..（Zip Slip）、没条目认领的号码、不合规的形状、子目录形式。
        using (var zip = ZipFile.Open(export.Path, ZipArchiveMode.Update))
        {
            foreach (var name in new[]
                     {
                         BackupContainer.ReadmePrefix + "../escaped.md",
                         BackupContainer.ReadmePrefix + "888888.md",
                         BackupContainer.ReadmePrefix + "not-a-number.md",
                         BackupContainer.ReadmePrefix + "sub/1.md",
                     })
                using (var w = new StreamWriter(zip.CreateEntry(name, CompressionLevel.NoCompression).Open()))
                    w.Write("不该落盘");
        }
        var parent = Directory.GetParent(_archive)!.FullName;
        ClearArchive();      // 先当作"换机"：才看得出这四条越权成员到底落没落盘

        var result = await _backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None, export.Path);

        Assert.False(File.Exists(Path.Combine(parent, "escaped.md")));
        Assert.False(File.Exists(Path.Combine(_archive, "888888.md")));
        Assert.False(File.Exists(Path.Combine(_archive, "not-a-number.md")));
        Assert.False(Directory.Exists(Path.Combine(_archive, "sub")));
        // 越权的那四条算"没动"（⛔ 写失败），合法那份仍要按重映射写回——三个箱子不许混成一个数。
        Assert.Equal(1, result.ReadmesRestored);
        Assert.Equal(4, result.ReadmesSkipped);
        Assert.Equal(0, result.ReadmesFailed);
        Assert.Equal("合法那份", ReadSnapshot(env.Payload.Items[0].Id));
    }

    [Fact]
    public async Task APlainJsonBackupStaysSilentAboutReadmes()
    {
        // 开关关着导出的那一份（ExportToFileAsync 只带清单）：条目在、快照本体不在。
        var star = await RecStarAsync(601);
        WriteSnapshot(star.Id, "本体");
        var plain = await _backup.ExportToFileAsync(Target());
        var env = await BackupService.ReadAsync(plain);
        ClearArchive();

        var result = await _backup.RestoreAsync(env, RestoreMode.Replace, null, CancellationToken.None, plain);

        Assert.True(result.Success);
        Assert.Equal(0, result.ReadmesRestored);
        LocAssert.Silent(result.Message, 5);      // 纯清单没带快照：没资格说，一句不提
    }

    [Fact]
    public async Task RestoreWithoutASourcePathNeverTouchesTheArchive()
    {
        // 快照与每日自动件都是不经 UI 的调用：路径不递＝附件那一步整段跳过，
        // 把它们的路径接进档库逻辑＝每次回滚都往 readme-archive 里写文件。
        var star = await RecStarAsync(701);
        WriteSnapshot(star.Id, "本体");
        var export = await _backup.ExportWithClipImagesAsync(Target());
        var env = await BackupService.ReadAsync(export.Path);
        ClearArchive();

        var result = await _backup.RestoreAsync(env, RestoreMode.Replace);

        Assert.Equal(0, result.ReadmesRestored);
        Assert.Empty(Directory.GetFiles(_archive));
        LocAssert.Silent(result.Message, 5);      // 没人递路径＝那一档不许说话
    }

    // ==================== 闸门：三道闸与接线 ====================

    [Fact]
    public void TheThreeRestoreGatesAndThePlanAreTheFamilysOwn()
    {
        // 20 MB 这颗线是快照一族自己的（与图片那颗同值而各住各处）：拉取侧没有这道线（那半边是我们
        // 与服务器之间的对话），恢复侧面对的是任意构造的包——这颗线挡的是伪造包，不是"当初带得走的件"。
        // 超线的份造不出来（单测里写一颗 20 MB 的 zip 条目不叫测试），按源码守：判据那一行真的在。
        Assert.Equal(20L * 1024 * 1024, ReadmeArchive.MaxFileBytes);
        // 形状闸的谓词只住 ReadmeArchive 一份（命名与路径只住这一份——档头那句）。
        Assert.True(ReadmeArchive.IsArchiveFileName("123.md"));
        Assert.False(ReadmeArchive.IsArchiveFileName("123.MD"));       // 大小写敏感：PathFor 只产小写
        Assert.False(ReadmeArchive.IsArchiveFileName("123.md.tmp"));
        Assert.False(ReadmeArchive.IsArchiveFileName("sub/123.md"));
        Assert.False(ReadmeArchive.IsArchiveFileName("../123.md"));
        Assert.False(ReadmeArchive.IsArchiveFileName("abc.md"));
        Assert.False(ReadmeArchive.IsArchiveFileName(".md"));
        var extract = SourceGate.MethodBody(
            SourceGate.ReadRepoFile("src/StarMark.Core/Backup/BackupContainer.cs"),
            "ExtractReadmesAsync(string path, IReadOnlyDictionary<long, long> idRemap, CancellationToken ct)");
        Assert.Contains("ReadmeArchive.IsArchiveFileName(name)", extract);
        Assert.Contains("entry.Length > StarMark.Abstractions.ReadmeArchive.MaxFileBytes", extract);
        Assert.Contains("File.Exists(target)", extract);
        // 导出认领那一行也在：载荷条目＋盘上有档＝带的全部理由（memorial 条目同样带——404 场景正是要它）。
        var plan = SourceGate.MethodBody(
            SourceGate.ReadRepoFile("src/StarMark.Core/Backup/BackupService.cs"),
            "IReadOnlyList<string> PlanReadmeArchives");
        Assert.Contains("ids.Contains(id)", plan);

        // 接线：确认框那句"带几份"读的是包（⛔ 清单条目数），导出回执那一句各自成槽。
        var ui = SourceGate.Code(SourceGate.ReadRepoFile("src/StarMark.UI/Views/SettingsPage.Backup.cs"));
        Assert.Contains("BackupContainer.CountReadmeEntries(source)", ui);
        Assert.Contains("settings.data.backup.carriesReadmes", ui);
        Assert.Contains("settings.data.backup.exportedReadmes", ui);
        // 恢复回执的第六档在服务层真的递进去了（⑥ 那颗槽不递＝那一句永远念不出来）。
        var svc = SourceGate.Code(SourceGate.ReadRepoFile("src/StarMark.Core/Backup/BackupService.cs"));
        Assert.Contains("p.Items.Count, widgetsNote, clipImageNote, boardsNote, dropNote, readmeNote)", svc);
    }
}
