#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.Backup;
using StarMark.Abstractions.Clipboard;
using StarMark.Abstractions.I18n;
using StarMark.Integrations.Clipboard;
using StarMark.Core.Widgets;
using StarLog = StarMark.Abstractions.StarLog;

namespace StarMark.Core.Backup;

/// <summary>
/// 备份与恢复。
/// </summary>
/// <remarks>
/// <b>为什么必须有它：</b>条目本体（书签 / Star / 文件）可重新同步，
/// 但用户手写笔记、标签体系、隐藏/置顶状态、桌面组件的待办与随记<b>全部不可重建</b>。
/// 重命名数据库、升级失败、误触清空，都会一次性带走。
///
/// <b>三条硬性规则（前两条是浏览器扩展 backup.ts 缺失的）：</b>
/// 1. <b>导入前自动快照</b>——先落盘再动数据，任何恢复都可回滚。
/// 2. <b>校验和前置</b>——不匹配直接拒绝，不等 Upsert 崩到一半留下半截状态。
/// 3. <b>语义分层</b>——条目与用户元数据分开存，可只恢复元数据。
/// </remarks>
public sealed class BackupService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private static readonly JsonSerializerOptions CanonicalOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly IBackupRepository _repo;

    public BackupService(IBackupRepository repo)
    {
        _repo = repo;
    }

    /// <summary>
    /// 自动快照目录（恢复前快照、每日自动件都放这里）。
    /// <para><b>那颗根被环境变量改道时跟着走</b>（Phase C 片146 补的洞）：这一颗从前只拼 <c>%LOCALAPPDATA%</c>，
    /// 于是一次沙盒取证——哪怕数据库、设置、日志、画板档全都指到了别处——仍会往用户真的备份目录里
    /// 落一颗 <c>pre-restore-*.json</c> 与 <c>auto-*.json</c>。坏的不是那几 KB，而是他打开「本机备份」那一列
    /// 会看到两份<b>来自空库</b>的"备份"，其中一份还长得像他自己那份的回滚点（真读数：片146 那一跑留下
    /// <c>auto-20261030-074809.json</c> 1 434 字节与 <c>pre-restore-20261030-080716.json</c> 952 字节，
    /// 两份都由取证进程写出、事后手工清掉）。这与批次 SS 定性过的那一族同一条线：<b>改道带不走的那一份不会报错，
    /// 它只是永远写进真目录</b>。</para>
    /// <para>没改道时照旧落 <c>%LOCALAPPDATA%\StarMark\backups</c>：那是用户手上已有的落点，
    /// ⛔ 为了"统一"把他的备份目录搬到 <c>%APPDATA%</c> 去（那等于替他移动数据）。</para>
    /// </summary>
    public static string SnapshotDirectory
    {
        get
        {
            if (SnapshotDirectoryOverride is not null) return SnapshotDirectoryOverride;
            var redirected = StarMark.Abstractions.UserDataPaths.RedirectedDataRoot();
            if (redirected is not null) return Path.Combine(redirected, "backups");
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(local, StarMark.Abstractions.AppConstants.AppName, "backups");
        }
    }

    /// <summary>测试用：把快照目录重定向到临时目录，避免污染真实 AppData。也可由宿主在特殊环境下覆盖。</summary>
    public static string? SnapshotDirectoryOverride { get; set; }

    // ==================== 导出 ====================

    public async Task<BackupEnvelope> ExportAsync(CancellationToken ct = default)
    {
        var items = await _repo.ExportItemsAsync(ct);
        var userState = await _repo.ExportUserStateAsync(ct);
        var tags = await _repo.ExportTagsAsync(ct);
        var itemTags = await _repo.ExportItemTagLinksAsync(ct);
        var excerpts = await _repo.ExportExcerptsAsync(ct);
        var releaseNotes = await _repo.ExportReleaseNotesAsync(ct);
        var issueBookmarks = await _repo.ExportIssueBookmarksAsync(ct);
        var gistBookmarks = await _repo.ExportGistBookmarksAsync(ct);
        var aiChatTurns = await _repo.ExportAiChatTurnsAsync(ct);
        var itemBoards = await _repo.ExportItemBoardsAsync(ct);
        var env = new BackupEnvelope
        {
            ExportedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Payload = new BackupPayload
            {
                Items = new List<Item>(items),
                UserState = new List<UserStateRecord>(userState),
                Tags = new List<TagRecord>(tags),
                ItemTags = new List<ItemTagLink>(itemTags),
                // 摘抄（片388·P-336 ㉗ 余刀）：没挂摘抄写 null（⛔ 空表）——WhenWritingNull 时整节不出现，
                // 载荷形状与老版本逐字节同形，老档校验和照验照过。
                Excerpts = excerpts.Count > 0 ? new List<ExcerptRecord>(excerpts) : null,
                // 版本笔记（片389·P-329 ㉙ 余刀）：同一条可空节路——没钉笔记写 null（⛔ 空表）。
                ReleaseNotes = releaseNotes.Count > 0 ? new List<ReleaseNoteRecord>(releaseNotes) : null,
                // issue 收藏（片394·P-317 ㉘ 余刀）：同一条可空节路——没收藏写 null（⛔ 空表）。
                IssueBookmarks = issueBookmarks.Count > 0 ? new List<IssueBookmarkRecord>(issueBookmarks) : null,
                // gist 收藏（片394·P-318 余刀）：同一条可空节路——没收藏写 null（⛔ 空表）。
                GistBookmarks = gistBookmarks.Count > 0 ? new List<GistBookmarkRecord>(gistBookmarks) : null,
                // 问答历史（片396·P-337 ㉜ 余刀）：同一条可空节路——没问过写 null（⛔ 空表）。
                AiChatTurns = aiChatTurns.Count > 0 ? new List<AiChatTurnRecord>(aiChatTurns) : null,
                // 画板挂联（片398·P-336 ㉗ 余刀）：同一条可空节路——没挂过写 null（⛔ 空表）。
                ItemBoards = itemBoards.Count > 0 ? new List<ItemBoardRecord>(itemBoards) : null,
                WidgetsJson = ReadWidgetsJson(),
            },
        };
        env.Checksum = ComputeChecksum(env.Payload);
        return env;
    }

    /// <summary>
    /// 导出一份<b>带剪贴板图片本体</b>的备份（§3-Q2 的 a 期）。<b>刻意做成另一个方法而不是加一个布尔参数</b>：
    /// 布尔的含义只写在被调方时，接线处写反是必然风险（本仓踩过两次，症状都是"全绿而功能是反的"）。
    /// <para>只用在<b>用户主动点"导出备份"</b>那一条路上。恢复前快照与每日自动件<b>不带附件</b>
    /// （见 <see cref="WriteSnapshotAsync"/> 与 <see cref="RunAutoBackupAsync"/>）：它们是回滚点，
    /// 一份几十 MB 的库配几百 MB 的图会把"随时能撤一步"变成"每次恢复都先填一盘磁盘"。</para>
    /// <para>没有图片可带时仍写 <c>.json</c>（与不带附件的导出逐字节相同）；有图片时写同名 <c>.zip</c>，
    /// 返回值里的路径就是实际写出去的那一个——<b>扩展名跟着内容走</b>，
    /// 一个叫 <c>.json</c> 的 zip 会让下一个拿它的人先输错一次。</para>
    /// </summary>
    public async Task<BackupExport> ExportWithClipImagesAsync(string path, CancellationToken ct = default)
    {
        var env = await ExportAsync(ct);
        var (names, missing, plannedFailed) = ClipboardImageStore.PlanBackup(env.Payload.Items);
        var (dropNames, dropMissing, dropPlannedFailed) = ClipboardDropFileStore.PlanBackup(env.Payload.Items);
        var sceneNames = PlanBoardScenes();
        var readmeNames = PlanReadmeArchives(env.Payload.Items);
        var json = SerializeEnvelope(env);
        // 载体跟着内容走这件事从此<b>一次判定</b>而不是两遍：改前那句 <c>names.Count > 0</c> 在两处各问一次，
        // 片146 加进画板这一族后，任何一处漏改都会写出一颗"叫 .json 的 zip"或"叫 .zip 的纯清单"——
        // 而这两个坏法档头那句注释已经各自定性过一次。
        var carries = names.Count > 0 || sceneNames.Count > 0 || dropNames.Count > 0 || readmeNames.Count > 0;
        var target = AgreeExtensionWithContent(path, carries);
        if (!carries)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            // 先查再写（⛔ 放进下面那个 try）：此刻取消＝旧档（若有）完好无损，
            // 落进「清半截」那条臂会把它删掉；try 里能抛 OCE 的只剩写本身——那才是旧档已被截断的路。
            ct.ThrowIfCancellationRequested();
            try
            {
                await File.WriteAllTextAsync(target, json, ct);
            }
            catch (OperationCanceledException)
            {
                TryDeletePartial(target);   // 写已经开始＝旧档已被 FileMode.Create 截断，半截文件既打不开又占名字
                throw;
            }
            return new BackupExport(target, env.Payload.Items.Count, 0, 0, 0, 0, missing, plannedFailed,
                0, 0, dropMissing, dropPlannedFailed, 0, 0L);
        }
        try
        {
            var (carried, carriedBytes, boards, boardBytes, dropCarried, dropCarriedBytes, readmes, readmeBytes) =
                await BackupContainer.WriteAsync(target, json, names, sceneNames, dropNames, readmeNames, ct);
            // 计划要带、结果没进包的那些（此刻正被别的程序独占、或刚被删掉）并进"没能带上"这一档：
            // 报出去的张数与字节都只算真在包里的，两个数说的是同一份东西。drops 那一族同一口径（片292）。
            // README 快照那一族（片383）不设 missing/failed 那一对——与画板同口径：盘上有档就带、
            // 带不上的那刻还在用户盘上，回执只报真进了包的数。
            return new BackupExport(target, env.Payload.Items.Count, carried, carriedBytes, boards, boardBytes, missing,
                plannedFailed + names.Count - carried, dropCarried, dropCarriedBytes,
                dropMissing, dropPlannedFailed + dropNames.Count - dropCarried, readmes, readmeBytes);
        }
        catch (OperationCanceledException)
        {
            // WriteAsync 本身已是「先写 *.tmp 再同卷改名」的原子形（片212·P-36 读实）：取消时改名还没发生，
            // target 完好无损（旧档若有也还在），半截在 .tmp 且已被它自己的 catch 清掉 ⇒ 这里⛔ 再删 target。
            throw;
        }
    }

    /// <summary>
    /// 取消后清掉写了一半的导出件（片212·P-36）。<b>只在「确实开始过写」之后调用</b>：
    /// 那时目标位置的旧档（若有）已被 FileMode.Create / File.Create 截断，留着的半截
    /// 既打不开（下一个读它的人会以为备份坏了）又占着那个名字（再导一次还得先腾它）。
    /// 写之前取消不会走到这里——旧档完好，⛔ 拿它的名字冒风险。
    /// 清场失败只记日志：取消不该因为清不掉半截反过来变成一次报错。
    /// </summary>
    private static void TryDeletePartial(string path)
    {
        try
        {
            if (!File.Exists(path)) return;
            File.Delete(path);
            StarLog.Info($"导出取消：已清掉写了一半的文件（{Path.GetFileName(path)}）");
        }
        catch (Exception ex)
        {
            StarLog.Warn($"导出取消后清理半截文件失败（可手动删除：{path}）：{ex.Message}");
        }
    }

    /// <summary>
    /// 盘上那棵 <c>boards\</c> 里有几颗板该跟这一份走（Phase C 片146＝「场景 → 备份链」那一行）。
    /// <para>它⛔ 问库而只问盘：那颗档自己在盘上就是事实——库里那一行是它的索引件（片146 前半），
    /// 索引件缺了⛔ 影响"这块板该不该备份"。</para>
    /// <para>只带主档：<c>.bak</c> 与 <c>*.tmp</c> 由 <see cref="StarMark.Core.Boards.BoardPolicy.IsSceneFileName"/>
    /// 挡在外面（退路那份归退路；半途那一颗压根不算一块板）。那颗目录整个盘不起来＝这一份不带画板并留一行痕：
    /// 导出这一路⛔ 因为一棵子目录失败而整份失败（条目与笔记才是不可重建的部分）。</para>
    /// <para>序按档名逐字节排（⛔ 用枚举顺序当判据——那颗数要能被别人复算）。</para>
    /// </summary>
    private static IReadOnlyList<string> PlanBoardScenes()
    {
        try
        {
            var folder = StarMark.Core.Boards.BoardPolicy.ScenesFolder();
            if (!Directory.Exists(folder)) return Array.Empty<string>();
            var list = new List<string>();
            foreach (var file in Directory.EnumerateFiles(folder))
                if (StarMark.Core.Boards.BoardPolicy.IsSceneFileName(Path.GetFileName(file)))
                    list.Add(Path.GetFileName(file)!);
            list.Sort(StringComparer.Ordinal.Compare);
            return list;
        }
        catch (Exception ex)
        {
            StarLog.Warn("备份导出：板档目录盘不起来（这一份就不带画板）：" + ex.GetType().Name + " " + ex.Message);
            return Array.Empty<string>();
        }
    }

    /// <summary>
    /// 档库那棵 <c>readme-archive\</c> 里有几份快照该跟这一份走（片383·P-335 ㉖ 第二刀＝README 离线快照与备份基建联动）。
    /// <para>按<b>载荷条目</b>认领而不按行、也不按类型：档名是条目 id（<see cref="ReadmeArchive.PathFor"/>），
    /// 「这一份备份里有这条条目、盘上又有它的快照」就是该带的全部理由——memorial 条目的档同样带
    /// （「仓库没了也翻得到」正是 404 那一档存在的理由）。孤儿档（id 不在载荷里）不进包：
    /// 它的主人这次不跟着走，带过去只会变成换机后的另一颗孤儿。</para>
    /// <para>档库的<b>行</b>（star_readme_snapshots）刻意不进备份载荷：轮转查询条目驱动，没行的排最前
    /// 全量重拉自愈，UI 与菜单全读盘不读行——行不随包走对用户完全无感（侦查定案）。</para>
    /// <para>那棵目录整个盘不起来＝这一份不带快照并留一行痕：导出这一路⛔ 因为一棵子目录失败而整份失败。
    /// 序按档名逐字节排（⛔ 用枚举顺序当判据——那颗数要能被别人复算）。</para>
    /// </summary>
    private static IReadOnlyList<string> PlanReadmeArchives(IReadOnlyList<Item> items)
    {
        try
        {
            var ids = new HashSet<long>();
            foreach (var it in items)
                if (it.Id > 0) ids.Add(it.Id);
            if (ids.Count == 0) return Array.Empty<string>();
            var folder = ReadmeArchive.Folder;
            if (!Directory.Exists(folder)) return Array.Empty<string>();
            var list = new List<string>();
            foreach (var file in Directory.EnumerateFiles(folder))
            {
                var name = Path.GetFileName(file);
                if (!ReadmeArchive.IsArchiveFileName(name)) continue;
                if (long.TryParse(name[..^ReadmeArchive.Extension.Length], NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                    && ids.Contains(id))
                    list.Add(name);
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }
        catch (Exception ex)
        {
            StarLog.Warn("备份导出：README 快照档库盘不起来（这一份就不带快照）：" + ex.GetType().Name + " " + ex.Message);
            return Array.Empty<string>();
        }
    }

    /// <summary>
    /// 一次带附件导出的事实：实际写到哪儿、装了多少条、带了几张图／多少字节、带了几块板／多少字节、几张没带上。
    /// <para>画板那两颗数<b>单独成对</b>而⛔ 并进图片那一对：那两族是不同的东西，一句"带了 7 个附件"
    /// 会把"三块板四张图"说成一件用户没法核对的事。拖入文件那一对（片292）同理——它连内容都不是同一族。
    /// README 快照那一对（片383）同理——档库里那份「仓库没了也翻得到」的原文。</para>
    /// </summary>
    public sealed record BackupExport(
        string Path, int ItemCount, int ClipImages, long ClipImageBytes,
        int Boards, long BoardBytes, int MissingImages, int FailedImages,
        int DropFiles, long DropFileBytes, int MissingDrops, int FailedDrops,
        int Readmes, long ReadmeBytes);

    /// <summary>
    /// 写<b>不带附件</b>的备份（恢复前快照、每日自动件、以及"开关关着导出的那一份"）。
    /// 返回实际写出去的路径：可能不是传进来的那一个，因为扩展名跟着内容走（见 <see cref="AgreeExtensionWithContent"/>）。
    /// </summary>
    public async Task<string> ExportToFileAsync(string path, CancellationToken ct = default)
    {
        var env = await ExportAsync(ct);   // 取消发生在收集阶段：目标还没被碰过，无半截可清
        var target = AgreeExtensionWithContent(path, carries: false);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        // 先查再写（⛔ 放进下面那个 try，理由同带附件那条导出路的纯清单臂）：
        // 此刻取消＝旧档（若有）完好无损；try 里能抛 OCE 的只剩写本身——那才是旧档已被截断的路。
        ct.ThrowIfCancellationRequested();
        try
        {
            await File.WriteAllTextAsync(target, SerializeEnvelope(env), ct);
        }
        catch (OperationCanceledException)
        {
            TryDeletePartial(target);
            throw;
        }
        return target;
    }

    /// <summary>
    /// 扩展名跟着内容走：带附件本体（图片／画板）的那份是 <c>.zip</c>，纯清单那份不许占着 <c>.zip</c> 这个名字。
    /// <para>两个方向都要改：<b>一个叫 <c>.zip</c> 的 JSON</b>（开关开着但本机一张图都没有、或用户在开关关着时
    /// 手输了 <c>x.zip</c>）会被下一个拿它的人按压缩包去读，而读它的人正是本程序的导入路径——
    /// 报出来的是"这个备份包打不开"，让人以为文件坏了，其实只是名字错了。</para>
    /// <para>片146 起那颗参数叫 <c>carries</c> 而⛔ <c>carriesImages</c>：画板也走这一道门，
    /// 名字留在"图片"会让下一个加第三族的人以为这颗只管图。</para>
    /// </summary>
    private static string AgreeExtensionWithContent(string path, bool carries)
        => BackupContainer.IsContainer(path) == carries
            ? path
            : BackupContainer.SwapExtension(path);

    /// <summary>清单的序列化<b>只有这一处</b>：写盘、打包、校验和三处调用方共用同一串字节。</summary>
    private static string SerializeEnvelope(BackupEnvelope env) => JsonSerializer.Serialize(env, JsonOptions);

    // ==================== 读取与校验 ====================

    /// <summary>
    /// 读取并校验备份文件——<b>两种载体都从这一个门进</b>：<c>.json</c> 直接读，
    /// 带附件的 <c>.zip</c> 读它里面那份清单（校验与版本判定完全同一套，附件不改变清单的字节）。
    /// 校验和不匹配或版本不兼容时抛 <see cref="BackupFormatException"/>。
    /// <para>批次 WI-62（P-193）：那六句拒绝理由一律交「键＋实参」——念它们的是设置页「数据」那一行
    /// （<c>BackupStatus</c>，长命宿主），Core 当场取词就等于把那行钉在"上一次导入那一刻的语言"上。</para>
    /// </summary>
    public static async Task<BackupEnvelope> ReadAsync(string path, CancellationToken ct = default)
    {
        var text = await BackupContainer.ReadManifestAsync(path, ct);
        BackupEnvelope env;
        try
        {
            env = JsonSerializer.Deserialize<BackupEnvelope>(text, JsonOptions)
                  ?? throw new BackupFormatException(LocMessage.Of("settings.data.backup.badJson"));
        }
        catch (JsonException ex)
        {
            // 半份文件、被改过后缀的压缩包、手改坏一个字符的清单都落到这里。
            // 报成"读不懂"而不是把 .NET 那句英文（"The JSON value could not be converted to …"）递给用户：
            // 前者是可执行的结论（这份文件不能用，换一份），后者只会让人以为是应用坏了。
            // 「开头」那颗也是句子的一部分 ⇒ 交成<b>嵌套的身份</b>（实参带 LocMessage，贴上屏幕那一刻才取词）。
            throw new BackupFormatException(LocMessage.Of("settings.data.backup.unreadable",
                string.IsNullOrEmpty(ex.Path) ? LocMessage.Of("settings.data.backup.pathStart") : ex.Path));
        }

        if (!string.Equals(env.App, BackupEnvelope.AppId, StringComparison.Ordinal))
            throw new BackupFormatException(LocMessage.Of("settings.data.backup.notStarMark", env.App));

        if (env.Version > BackupEnvelope.CurrentVersion)
            throw new BackupFormatException(
                LocMessage.Of("settings.data.backup.tooNew", env.Version, BackupEnvelope.CurrentVersion));

        // JSON 里的 "payload": null 会把属性覆盖成 null：若放行，校验和按「null」算过页，
        // 但 UI 读完立刻 Summarize(env) 就会在 Payload.Items 上 NRE，轮不到 RestoreAsync 的 ValidatePayload。
        if (env.Payload is null)
            throw new BackupFormatException(LocMessage.Of("settings.data.backup.payloadMissing"));

        if (string.IsNullOrEmpty(env.Checksum))
            throw new BackupFormatException(LocMessage.Of("settings.data.backup.noChecksum"));

        var actual = ComputeChecksum(env.Payload);
        if (!string.Equals(actual, env.Checksum, StringComparison.Ordinal))
            throw new BackupFormatException(LocMessage.Of("settings.data.backup.checksumMismatch"));

        return env;
    }

    /// <summary>
    /// 从<b>已解析</b>的信封算摘要，供 UI 确认框展示条数。
    /// 旧签名是 <c>Peek(string path)</c>：唯一调用方（导入备份）在那之前已经用 <see cref="ReadAsync"/>
    /// 把整份文件读盘并反序列化过一次，再走 path 版本等于为一部可达数十 MB 的备份重复读+解析一次
    /// （且在 UI 线程上）。改为收 env 后该次冗余 I/O 归零，也不再需要吞异常的"摘要读不出"分支。
    /// </summary>
    public static BackupSummary Summarize(BackupEnvelope env)
        => new(
            env.ExportedAt,
            env.Payload.Items.Count,
            env.Payload.UserState.Count,
            env.Payload.Tags.Count,
            env.Payload.WidgetsJson is not null);

    // ==================== 恢复 ====================

    /// <summary>
    /// 恢复。<b>任何模式下都会先落一份当前数据的快照</b>，再动数据库。
    /// <para><paramref name="attachmentSourcePath"/>＝<b>那份备份文件自己的路径</b>：带图片的包要在条目落库之后
    /// 再按"这些条目认领哪些文件名"把附件解回 clip 目录。刻意传路径而不是传字节（几百张一次进内存＝几百 MB），
    /// 也刻意不在此处重新解析清单——清单来自哪份文件，附件就该从同一份文件解，调用方只要把同一个路径递进来。</para>
    /// </summary>
    public async Task<RestoreResult> RestoreAsync(
        BackupEnvelope env,
        RestoreMode mode = RestoreMode.Merge,
        string? widgetsTargetPath = null,
        CancellationToken ct = default,
        string? attachmentSourcePath = null)
    {
        // 规则 0（先于快照与清库）：Replace 会先清空 items/item_tags 再导入，若导入途中抛异常，
        // 已提交的清空不会回滚 → 库被毁却只报「恢复失败」。校验和只保证字节完整、不保证语义合法，
        // 故在动任何数据前先拒绝缺业务键（Source/SourceId）的条目、并把可空字符串/集合归一到安全值，
        // 让「会崩到一半留半截状态」的载荷根本进不到清库那步。合法备份恒满足，行为不变。
        var validateFail = ValidatePayload(env.Payload);
        if (validateFail is not null)
            return new RestoreResult { Success = false, Message = validateFail };

        // 规则 1：导入前自动快照（扩展没有这一步，是最该补的）
        string? snapshotPath = null;
        try
        {
            snapshotPath = await WriteSnapshotAsync(ct);
        }
        catch (OperationCanceledException)
        {
            // 取消发生在快照阶段＝库还没被碰过：这不是失败，是「干净地没做」。
            // （半截快照已由 ExportToFileAsync 的取消臂清掉，目录里不留垃圾件。）
            StarLog.Info("恢复被取消（快照阶段，未改动任何数据）");
            return CancelledResult(null);
        }
        catch (Exception ex)
        {
            // 快照失败不应静默继续——否则恢复出错就无从回滚
            return new RestoreResult
            {
                Success = false,
                Message = LocMessage.Of("settings.data.backup.snapshotFailed", ex.Message),
            };
        }

        try
        {
            var p = env.Payload;

            // README 快照的钥匙先拍下来（片383）：包里档名是「导出那条机器上的条目 id」，而下面的导入会把
            // <see cref="Item.Id"/> 原地换成本机的新号（UpsertAsync 按 (source, source_id) 认身份）——
            // 导入前不拍、导入后就读不回旧号了。重复旧号只认第一颗（手改的包才有这形状）。
            var readmeClaim = new List<(long OldId, Item Item)>();
            var readmeClaimedIds = new HashSet<long>();
        // 问答历史（片396·P-337 ㉜）：可空节同摘抄——老备份没有这一节是常态（null），有节才清形：
        // null 元素/缺业务键/空问/空答的行剔除（成了的轮两半都在——半壳行挂回去也只是一轮
        // 回放不出来的轮，「什么算一轮值得存的问答」由落库侧守住，这里守住不为空壳建行）。
        p.AiChatTurns?.RemoveAll(t => t is null || string.IsNullOrWhiteSpace(t.Source)
            || string.IsNullOrWhiteSpace(t.SourceId) || string.IsNullOrWhiteSpace(t.Question)
            || string.IsNullOrWhiteSpace(t.Answer));

        foreach (var it in p.Items)
                if (it.Id > 0 && readmeClaimedIds.Add(it.Id))
                    readmeClaim.Add((it.Id, it));

            if (mode == RestoreMode.Replace)
            {
                await _repo.ClearItemTagLinksAsync(ct);
                await _repo.ClearItemsAsync(ct);
                // item_excerpts 无外键（ClearItemsAsync 不级联）：Replace 的「精确还原」要显式清摘抄，
                // 否则旧摘抄以孤儿行留库、导入后新旧两代并存（片388·P-336 ㉗ 余刀）。
                await _repo.ClearItemExcerptsAsync(ct);
                // release_notes 同族（无外键・不级联）：Replace 显式清版本笔记（片389·P-329 ㉙ 余刀）。
                await _repo.ClearReleaseNotesAsync(ct);
                // issue 收藏同族（无外键・不级联）：Replace 显式清（片394·P-317 ㉘ 余刀）——
                // 否则旧收藏以孤儿行留库、导入后新旧两代并存。
                await _repo.ClearIssueBookmarksAsync(ct);
                // gist 收藏（片394·P-318 余刀）：无条目挂靠没有孤儿那一说，但 Replace＝精确还原——
                // 不清的话备份之后新收的 gist 在「还原到备份时刻」之后仍留在库里。
                await _repo.ClearGistBookmarksAsync(ct);
                // 问答历史（片396·P-337 ㉜ 余刀）：ai_chat_turns 无外键不级联——Replace 显式清，
                // 否则旧问答以孤儿行留库、导入后新旧两代并存。
                await _repo.ClearAiChatTurnsAsync(ct);
                // 画板挂联（片398·P-336 ㉗ 余刀）：item_boards 无外键不级联——Replace 显式清，
                // 否则旧挂联以孤儿行留库、导入后新旧两代并存。
                await _repo.ClearItemBoardsAsync(ct);
            }

            await _repo.ImportItemsAsync(p.Items, ct);
            // 拍下的旧号对上刚落库的新号：包里的档名靠这张表才知道该落在本机哪条条目身上
            // （行 id 跨机不保真，档跟条目走——BackupRepository 类注那句「id 不能用作关联依据」的正件）。
            var readmeIdRemap = new Dictionary<long, long>();
            foreach (var claim in readmeClaim)
                readmeIdRemap[claim.OldId] = claim.Item.Id;
            // P-9（计数诚实性）：用户状态/关联改回传**实命中数**，RestoreResult 与日志都按实命中说话——
            // 旧口径把「0 命中」也报成「已恢复 N 条」，跨归一规则版本的老备份（键漂移）静默丢笔记无人知。
            // 告警只在「实命中 < 提供数」时落日志；根因修（还原侧也 Normalize 匹配键）是 (B)，动语义须另议。
            long userStatesHit = await _repo.ImportUserStateAsync(p.UserState, ct);
            await _repo.ImportTagsAsync(p.Tags, ct);
            long linksHit = await _repo.ImportItemTagLinksAsync(p.ItemTags, ct);
            // 摘抄（片388·P-336 ㉗ 余刀）：可空节——老备份没有这一节是常态，有节才挂。
            long excerptsHit = 0;
            var excerptsProvided = 0;
            if (p.Excerpts is { } excerpts)
            {
                excerptsProvided = excerpts.Count;
                excerptsHit = await _repo.ImportExcerptsAsync(excerpts, ct);
            }
            // 版本笔记（片389·P-329 ㉙ 余刀）：可空节同摘抄——老备份没有这一节是常态，有节才挂。
            long releaseNotesHit = 0;
            var releaseNotesProvided = 0;
            if (p.ReleaseNotes is { } releaseNotes)
            {
                releaseNotesProvided = releaseNotes.Count;
                releaseNotesHit = await _repo.ImportReleaseNotesAsync(releaseNotes, ct);
            }
            // issue 收藏（片394·P-317 ㉘ 余刀）：可空节同摘抄——老备份没有这一节是常态，有节才挂。
            long issueBookmarksHit = 0;
            var issueBookmarksProvided = 0;
            if (p.IssueBookmarks is { } issueBookmarks)
            {
                issueBookmarksProvided = issueBookmarks.Count;
                issueBookmarksHit = await _repo.ImportIssueBookmarksAsync(issueBookmarks, ct);
            }
            // gist 收藏（片394·P-318 余刀）：可空节同摘抄——老备份没有这一节是常态，有节才挂。
            long gistBookmarksHit = 0;
            var gistBookmarksProvided = 0;
            if (p.GistBookmarks is { } gistBookmarks)
            {
                gistBookmarksProvided = gistBookmarks.Count;
                gistBookmarksHit = await _repo.ImportGistBookmarksAsync(gistBookmarks, ct);
            }
            // 问答历史（片396·P-337 ㉜ 余刀）：可空节同摘抄——老备份没有这一节是常态，有节才挂。
            long aiChatTurnsHit = 0;
            var aiChatTurnsProvided = 0;
            if (p.AiChatTurns is { } aiChatTurns)
            {
                aiChatTurnsProvided = aiChatTurns.Count;
                aiChatTurnsHit = await _repo.ImportAiChatTurnsAsync(aiChatTurns, ct);
            }
            // 画板挂联（片398·P-336 ㉗ 余刀）：可空节同摘抄——老备份没有这一节是常态，有节才挂。
            long itemBoardsHit = 0;
            var itemBoardsProvided = 0;
            if (p.ItemBoards is { } itemBoards)
            {
                itemBoardsProvided = itemBoards.Count;
                itemBoardsHit = await _repo.ImportItemBoardsAsync(itemBoards, ct);
            }
            if (userStatesHit < p.UserState.Count)
                StarLog.Warn($"还原告警（P-9）：{p.UserState.Count - userStatesHit} 条用户状态（隐藏/置顶/笔记）没对上任何条目——备份可能来自另一套归一规则版本");
            if (linksHit < p.ItemTags.Count)
                StarLog.Warn($"还原告警（P-9）：{p.ItemTags.Count - linksHit} 条条目-标签关联没对上任何条目/标签——备份可能来自另一套归一规则版本");
            if (excerptsHit < excerptsProvided)
                StarLog.Warn($"还原告警（P-9）：{excerptsProvided - excerptsHit} 条摘抄没对上任何条目——备份可能来自另一套归一规则版本");
            if (releaseNotesHit < releaseNotesProvided)
                StarLog.Warn($"还原告警（P-9）：{releaseNotesProvided - releaseNotesHit} 条版本笔记没对上任何条目——备份可能来自另一套归一规则版本");
            if (issueBookmarksHit < issueBookmarksProvided)
                StarLog.Warn($"还原告警（P-9）：{issueBookmarksProvided - issueBookmarksHit} 条 issue 收藏没对上任何条目——备份可能来自另一套归一规则版本");
            if (gistBookmarksHit < gistBookmarksProvided)
                StarLog.Warn($"还原告警（P-9）：{gistBookmarksProvided - gistBookmarksHit} 条 gist 收藏没落回库——备份载荷可能畸形");
            if (aiChatTurnsHit < aiChatTurnsProvided)
                StarLog.Warn($"还原告警（P-9）：{aiChatTurnsProvided - aiChatTurnsHit} 轮问答历史没对上任何条目——备份可能来自另一套归一规则版本");
            if (itemBoardsHit < itemBoardsProvided)
                StarLog.Warn($"还原告警（P-9）：{itemBoardsProvided - itemBoardsHit} 条画板挂联没对上任何条目——备份可能来自另一套归一规则版本");

            // 所有导入落库后做一次「全表」search_text 重算 + FTS rebuild（复用迁移里的同一口径）。
            // 覆盖两类缺失：① 导出条目不带 Tags，按标签词的全文检索需要把标签名烘进 search_text；
            // ② ImportUserStateAsync 用裸 UPDATE SET notes 改正文却不重算 search_text，AFTER UPDATE
            // 触发器只按旧值重灌 → 未打标签行的还原笔记搜不到。全表重算一并修掉两者。
            await _repo.ReindexAllSearchTextAsync(ct);
            // 收尾两闸：取消若恰好落在最后一步返回之后（或附件解包刚结束），令牌已取消就必须按
            // 「停在半路＋快照」收尾，⛔ 继续写 widgets / 广播 / 交 Success=true 假装整次恢复走完。
            ct.ThrowIfCancellationRequested();

            bool widgetsRestored = false;
            string? widgetsError = null;
            if (!string.IsNullOrEmpty(p.WidgetsJson))
            {
                (widgetsRestored, widgetsError) = WriteWidgetsJson(p.WidgetsJson!, widgetsTargetPath);
            }

            // 附件必须在条目落库<b>之后</b>解：白名单是"这一份备份里的条目认领哪些文件名"，
            // 而条目本身刚刚才写进库。放在清库之前解会出现"文件已落盘、行被 Replace 清掉"的孤儿。
            var clip = attachmentSourcePath is null
                ? (Written: 0, Skipped: 0, Failed: 0, PackageEntries: 0, RowsWithoutPicture: 0, Opened: true)
                : await ExtractClipImagesAsync(p.Items, attachmentSourcePath, ct);

            // 画板那一族（片146）与 clip 排在同一拍，而判据各自独立：clip 那份要先算"这一份备份里的条目
            // 认领哪些文件名"，那块板的身份<b>就是那颗档名</b>（盘上有什么就带什么），⛔ 需要名单。
            // 它因此⛔ 受"条目落库了没"影响——排在这里只为两族各摸一次盘，⛔ 各摸两遍。
            var boards = attachmentSourcePath is null
                ? (Written: 0, Skipped: 0, Failed: 0, Carried: 0, Opened: true)
                : await BackupContainer.ExtractBoardsAsync(attachmentSourcePath, ct);

            // 拖入文件那一族（片292）与 clip 那一族同一拍、同一条"条目落库之后才解"的规矩：
            // 白名单是"这一份备份里的条目认领哪些文件名"，而条目刚刚才写进库。
            var drops = attachmentSourcePath is null
                ? (Written: 0, Skipped: 0, Failed: 0, PackageEntries: 0, RowsWithoutFiles: 0, Opened: true)
                : await ExtractDropFilesAsync(p.Items, attachmentSourcePath, ct);

            // README 快照那一族（片383）与 drops 同一拍、同一条"条目落库之后才解"的规矩：
            // 档名要按「旧 id → 导入后的新 id」重映射落盘，而新号只有导入完才存在。
            var readmes = attachmentSourcePath is null
                ? (Written: 0, Skipped: 0, Failed: 0, Carried: 0, Opened: true)
                : await BackupContainer.ExtractReadmesAsync(attachmentSourcePath, readmeIdRemap, ct);

            ct.ThrowIfCancellationRequested();

            // 还原走的是批量 DELETE + INSERT（绕开 ItemRepository 各写方法的 Notify），

            // 而 ReindexAllSearchTextAsync 的注释约定「调用方收尾统一刷新」——
            // 但 SettingsPage 的调用方只更新了一行状态文本、并未刷新任何界面/组件。
            // 这里在成功返回前补一次广播：主界面计数/列表页与各组件的 DataChangeReloader 才会去抖重载，
            // 否则还原后满屏仍是旧数据（要重启才更新）。
            DataChangeHub.Notify(DataChangeKind.Items);

            // 备份里带了组件数据却写盘失败时，若仍返回纯成功文案就是「假成功」——调用方
            // (SettingsPage) 只把 rr.Message 显示到状态栏、并不单独呈现 WidgetsRestored，
            // 用户会误以为组件也一并还原了。这里把失败并入文案，Success 仍为 true（条目本体确已还原）。
            // 原因必须一起给出：旧文案是"请稍后重试或检查 %APPDATA% 是否被占用"，等于让用户去猜
            // 一个日志里已经写明的东西（P-54）。
            // 并入的方式⛔ 在 C# 里拼字符串：那半句是<b>独立的一句话</b>，交成实参递进外层句子的槽里
            // （✅WI-61c 那颗 `settings.data.autoBackupSentence` 同一口径；没有的那一档交 null，格式化时那一格自己变空）。
            var widgetsNote = !string.IsNullOrEmpty(p.WidgetsJson) && !widgetsRestored
                ? LocMessage.Of("settings.data.backup.widgetsNotWritten", widgetsError)
                : null;

            // 图片本体的那句必须按<b>这一份备份到底带没带</b>来说，三种事实三种话（§3-Q2 反批：b 期文案
            // 在 a 期上线前不许撤——现在 a 上线了，就要按事实分支，留着它同样是假话）：
            // ① 包里确实有附件 → 报"包里几张 / 写回几张 / 跳过几张 / 写不进几张"；
            // ② 条目落库了但一张都没带（开关关着导的，或 a 期之前的老备份）→ 保留原来那句；
            // ③ 带了、但仍有历史行在这份包里就没有对应文件 → 单独报，不许一句"已恢复"盖过去。
            // 这里每一档说的都是"这一份文件里的事实"，不是"用户机器上现在一共有几张图"。
            var clipImageCount = p.Items.Count(i =>
                i.Source == ItemSources.Clipboard && ClipboardEntry.IsImageOf(i.ExtraJson));
            var clipImageNote = clip.PackageEntries switch
            {
                > 0 => ClipPackageSentence(clip),
                0 when clipImageCount == 0 => (LocMessage?)null,
                // 包打不开（被云盘抽成占位件、正被别的程序独占、或刚被删掉）：这时"这份备份不带图片本体"
                // 是没资格说的——我们连里面有什么都没看见。单独一句，并把原因留在日志里。
                0 when !clip.Opened => LocMessage.Of("settings.data.backup.clipNotOpened"),
                // 调用方没把那份文件的路径递进来（只有不经 UI 的调用会这样）：谁也没打开过那个包，
                // 因此"这份备份不带图片本体"这句没资格说——它是对文件内容的断言，得看过文件才配说。
                0 when attachmentSourcePath is null
                    => LocMessage.Of("settings.data.backup.clipNoSource", clipImageCount),
                _ => LocMessage.Of("settings.data.backup.clipManifestOnly", clipImageCount),
            };

            // 画板那一句（片146）只按<b>这一份包里到底带没带</b>来说：没带就一句也不提（⛔ 说"没恢复"，
            // 那是对文件内容的断言，而包里压根没那一族）。带了就把三个数分开报——"本机已有同名的没动"
            // 与"写不进"必须分得开，否则用户分不清"我的板都回来了"与"一块也没回来"（clip 那族同一口径）。
            var boardsNote = boards.Carried > 0
                ? LocMessage.Of("settings.data.backup.restoredBoards",
                    boards.Carried, boards.Written, boards.Skipped,
                    boards.Failed > 0 ? LocMessage.Of("settings.data.backup.restoredBoardsFailed", boards.Failed) : null)
                : (LocMessage?)null;

            // 拖入文件那一句（片292）也只按<b>这份包里到底带没带</b>来说，三档与图片那句同构：
            // ① 包里确实有 drops 条目 → 四个数分开报；② 包里一条都没有而有历史行认领着拖入文件
            // → 说清"这份没带、认领还在"（那是"清单在、本体不在"，删行解不了，得重导带附件的那份）；
            // ③ 没有任何行认领（包没开成，或压根没人认领）→ 一句不提——"这份备份不带拖入文件本体"
            // 是对包内容的断言，包没打开就没资格说（图片那句的 clipNotOpened 同一条理由）。
            var dropNote = drops.PackageEntries > 0
                ? DropPackageSentence(drops)
                : drops.RowsWithoutFiles > 0 && drops.Opened
                    ? LocMessage.Of("settings.data.backup.dropManifestOnly", drops.RowsWithoutFiles)
                    : (LocMessage?)null;

            // README 快照那一句（片383）也只按<b>这份包里到底带没带</b>来说：没带就一句不提
            // （那是对包内容的断言，包里没那一族就没资格说）。带了就把三个数分开报——
            // "本机已有的没动"与"写不进"必须分得开，否则用户分不清"原文都回来了"与"一份也没回来"。
            var readmeNote = readmes.Carried > 0
                ? LocMessage.Of("settings.data.backup.restoredReadmes",
                    readmes.Carried, readmes.Written,
                    readmes.Skipped > 0 ? LocMessage.Of("settings.data.backup.restoredReadmesSkipped", readmes.Skipped) : null,
                    readmes.Failed > 0 ? LocMessage.Of("settings.data.backup.restoredReadmesFailed", readmes.Failed) : null)
                : (LocMessage?)null;

            return new RestoreResult
            {
                Success = true,
                Message = LocMessage.Of(
                    mode == RestoreMode.Replace ? "settings.data.backup.restoredReplace" : "settings.data.backup.restoredMerge",
                    p.Items.Count, widgetsNote, clipImageNote, boardsNote, dropNote, readmeNote),
                SnapshotPath = snapshotPath,
                ItemsRestored = p.Items.Count,
                // P-9：按实命中数汇报，0 命中不再冒充「已恢复」
                UserStatesRestored = (int)Math.Min(userStatesHit, int.MaxValue),
                TagsRestored = p.Tags.Count,
                LinksRestored = (int)Math.Min(linksHit, int.MaxValue),
                WidgetsRestored = widgetsRestored,
                ClipImagesRestored = clip.Written,
                ClipImagesSkipped = clip.Skipped,
                ClipImagesFailed = clip.Failed,
                BoardsRestored = boards.Written,
                BoardsSkipped = boards.Skipped,
                BoardsFailed = boards.Failed,
                DropFilesRestored = drops.Written,
                DropFilesSkipped = drops.Skipped,
                DropFilesFailed = drops.Failed,
                ReadmesRestored = readmes.Written,
                ReadmesSkipped = readmes.Skipped,
                ReadmesFailed = readmes.Failed,
                ExcerptsRestored = (int)Math.Min(excerptsHit, int.MaxValue),
                ReleaseNotesRestored = (int)Math.Min(releaseNotesHit, int.MaxValue),
                IssueBookmarksRestored = (int)Math.Min(issueBookmarksHit, int.MaxValue),
                GistBookmarksRestored = (int)Math.Min(gistBookmarksHit, int.MaxValue),
                AiChatTurnsRestored = (int)Math.Min(aiChatTurnsHit, int.MaxValue),
                ItemBoardsRestored = (int)Math.Min(itemBoardsHit, int.MaxValue),
            };
        }
        catch (OperationCanceledException)
        {
            // 取消发生在快照之后＝清库/导入可能已提交了一部分（ImportItemsAsync 每 200 条一批各自提交）。
            // ⛔ 假装原子：明说「停在半路」，并把回滚入口（快照路径）递给用户；
            // 已落库的那半截也要广播一次刷新——屏幕停在取消前的旧数据上，用户会以为「其实什么都没发生」。
            StarLog.Info($"恢复被取消（停在半路，快照可回滚：{snapshotPath}）");
            DataChangeHub.Notify(DataChangeKind.Items);
            return CancelledResult(snapshotPath);
        }
        catch (Exception ex)
        {
            StarLog.Error("恢复失败", ex);
            // 换行⛔ 写进表（规则 #100：表里不许有控制字符，换行是布局）⇒ 由实参 {2} 递进去。
            return new RestoreResult
            {
                Success = false,
                Message = LocMessage.Of("settings.data.backup.restoreFailed", ex.Message, snapshotPath, "\n"),
                SnapshotPath = snapshotPath,
            };
        }
    }

    /// <summary>
    /// 「这次恢复是被取消的」那一句回执（片212·P-36）：按<b>取消发生在哪一步</b>分两档——
    /// 快照都没落成（null）＝数据一个字节没动；快照已在（非 null）＝清库/导入停在半路，
    /// 那半截是既成事实（快照负责兜底回滚），⛔ 套「失败」的口吻把中间态说没。
    /// </summary>
    private static RestoreResult CancelledResult(string? snapshotPath)
        => new()
        {
            Success = false,
            Cancelled = true,
            SnapshotPath = snapshotPath,
            Message = snapshotPath is null
                ? LocMessage.Of("settings.data.backup.cancelledBefore")
                : LocMessage.Of("settings.data.backup.cancelledMid", snapshotPath),
        };

    /// <summary>把当前数据落一份快照到自动快照目录，返回文件路径。</summary>
    public async Task<string> WriteSnapshotAsync(CancellationToken ct = default)
    {
        Directory.CreateDirectory(SnapshotDirectory);
        // 锁定 InvariantCulture：非公历区域（th-TH 佛历 / ar-SA 希吉来历）下不加锁定会得到错误年份，破坏回滚点按名排序的时间序。
        var name = $"{AutoBackupPolicy.SnapshotPrefix}{DateTimeText.BackupStamp(DateTimeOffset.UtcNow)}.json";
        var path = Path.Combine(SnapshotDirectory, name);
        await ExportToFileAsync(path, ct);
        return path;
    }

    // ==================== 备份盘点（界面上的"本机已有备份"列表） ====================

    /// <summary>一份备份文件的盘点结果（路径、类别、写入时刻、体积）。</summary>
    public sealed record BackupFile(
        string Path, string FileName, DateTimeOffset ModifiedUtc, long LengthBytes,
        AutoBackupPolicy.BackupKind Kind);

    /// <summary>
    /// 列出目录里的备份件，按写入时刻<b>倒序</b>（同一秒内再按文件名倒序，避免刷新时上下抖），
    /// 最多 <paramref name="max"/> 份。
    /// <para>
    /// 存在的理由：卡片一直写着"应用会自己备份""任何恢复都可回滚"，却没有任何地方能看到
    /// "有哪些份、什么时候、多大"——要恢复指定某一份得自己敲文件名，回滚点也得靠同一份文件手动导入。
    /// 这里先把盘点做成可单测的纯扫描，界面上的列表与「恢复」按钮都从它取数。
    /// </para>
    /// <para>
    /// 容错方向刻意偏"少说不是错"：目录不存在或没有件＝空表；<b>单个文件的属性读不出来只跳过该件</b>
    /// （一份正被云盘/杀软占用的件不该让整列消失）；整个目录枚举失败才记一行日志返回空。
    /// </para>
    /// </summary>
    public static IReadOnlyList<BackupFile> EnumerateBackups(string? directory = null, int max = 50)
    {
        var dir = directory ?? SnapshotDirectory;
        var list = new List<BackupFile>();
        try
        {
            if (!Directory.Exists(dir)) return list;
            // 两种载体都要盘点：带图片的导出是 .zip，只带条目的还是 .json。
            // 少扫一种，界面上就是"我明明导出过三份，列表只有两份"——而那份 zip 恰恰是唯一带图的。
            foreach (var f in new DirectoryInfo(dir).EnumerateFiles()
                         .Where(f => BackupContainer.IsBackupPath(f.Name)))
            {
                try
                {
                    list.Add(new BackupFile(f.FullName, f.Name,
                        // LastWriteTimeUtc 是 Kind=Utc 的 DateTime：不显式包装会被按本地时区解释，差出一个时区。
                        new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero),
                        f.Length, AutoBackupPolicy.Classify(f.Name)));
                }
                catch (Exception ex)
                {
                    StarLog.Warn($"备份件属性读不出，跳过该件（{f.Name}）：{ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            StarLog.Warn($"扫描备份目录失败（{dir}）：{ex.Message}");
            return list;
        }
        return list.OrderByDescending(b => b.ModifiedUtc)
                   .ThenByDescending(b => b.FileName, StringComparer.Ordinal)
                   .Take(Math.Max(0, max))
                   .ToList();
    }

    /// <summary>
    /// 删掉列表里的某一份备份（设置页每行那颗「删除」）。
    /// <para><b>先过 <see cref="AutoBackupPolicy.DeleteRefusal"/> 那道闸</b>再删：只认"备份目录里那一份
    /// 文件名认得出是备份件"的文件。没有这道闸，"照传进来的路径删"就成了一条被改过的路径 ⇒
    /// 程序删掉用户任意文件的入口。</para>
    /// <para>返回给界面看的回执（成功与失败都要有下文，静默删或静默不删都不许）。</para>
    /// </summary>
    /// <param name="path">要删的那一份的完整路径。</param>
    /// <returns>给界面看的那句回执的「键＋实参」（⛔ 成品字：那一行是设置页「数据」那一屏的读数，批次 WI-62／P-193）。</returns>
    public static LocMessage DeleteBackup(string? path)
    {
        if (AutoBackupPolicy.DeleteRefusal(path, SnapshotDirectory) is { } refusal)
        {
            // 日志这一侧⛔ 交表（它是给查问题的人看的），所以这里才取词——那句只许出现在这一行。
            StarLog.Warn($"拒绝删除备份：{refusal.Render()}");
            return refusal;
        }
        var full = Path.GetFullPath(path!);
        try
        {
            File.Delete(full);
            StarLog.Info($"已删除备份件：{Path.GetFileName(full)}");
            return LocMessage.Of("settings.data.backup.deleted", Path.GetFileName(full));
        }
        catch (Exception ex)
        {
            // 被云盘/杀软占用时的失败：说清没删掉，列表还在原地，别让人以为已经腾出空间了。
            StarLog.Warn($"删除备份件失败（{Path.GetFileName(full)}）：{ex.Message}");
            return LocMessage.Of("settings.data.backup.deleteFailed", ex.Message);
        }
    }

    // ==================== 自动备份（P-51） ====================
    /// <summary>
    /// 自动备份：<b>开关关掉就直接不跑</b>（连目录都不扫，界面上"关了还在写文件"是最难发现的那类不诚实）；
    /// 开着时距最近一份 <c>auto-</c> 件超过 <paramref name="intervalHours"/> 才落盘，
    /// 落完后把自动件裁到最近 <see cref="AutoBackupPolicy.Keep"/> 份（手动导出与 pre-restore 快照不动）。
    /// <para>返回写出的路径；本次跳过（关着 / 间隔未到 / 空库）返回 null。<b>异常上抛</b>由调用方记日志——
    /// 在这儿吞掉就会出现"以为备份了其实没有"，与本条存在的理由相反。</para>
    /// <para>间隔为什么走参数而不是读设置：Core 不认 UI 的 <c>SettingsStore</c>，
    /// 而"该不该跑"这件事必须留在这里（时钟异常那一段判断只写一遍）。</para>
    /// </summary>
    /// <param name="enabled">自动备份总开关。<b>关掉时连目录都不扫</b>（见下面那句短路）。</param>
    /// <param name="intervalHours">用户选的间隔档位；脏值由 <see cref="AutoBackupPolicy"/> 回落到默认档。</param>
    public async Task<string?> RunAutoBackupAsync(bool enabled, int intervalHours, CancellationToken ct = default)
    {
        // 这一句看着与 ShouldRun 里的 enabled 臂重复，作用却不是判据而是"不去扫盘"：
        // ShouldRun 要先读目录里最近一份的时间戳，关着的时候那一次扫描本身就是一次可见的 IO。
        if (!enabled) return null;
        var dir = SnapshotDirectory;
        if (!AutoBackupPolicy.ShouldRun(DateTimeOffset.UtcNow, NewestAutoBackupUtc(dir), enabled, intervalHours))
            return null;

        var env = await ExportAsync(ct);
        // 空库不落盘：首次运行的"空备份"只是占位噪声，还会把"最近一份"的时钟推后 24h。
        // 但"空库"不能只看 items/userState/tags：gist 收藏独立成表，组件快捷入口/倒计时/闹钟等
        // 只住在 widgets.json；这些同样会进备份载荷，漏判会让只剩这类数据的库永远没有自动备份。
        if (!HasBackupContent(env.Payload))
            return null;

        Directory.CreateDirectory(dir);
        var stamp = DateTimeText.BackupStamp(DateTimeOffset.UtcNow);
        var path = Path.Combine(dir, $"{AutoBackupPolicy.Prefix}{stamp}.json");
        await File.WriteAllTextAsync(path, SerializeEnvelope(env), ct);

        foreach (var stale in AutoBackupPolicy.PrunePlan(EnumerateAutoBackups(dir)))
        {
            try { File.Delete(stale); }
            catch (Exception ex)
            {
                // 清理失败不影响本次备份已落盘；被占用的过期件下次启动会再试。
                StarLog.Warn($"自动备份过期件未删掉（{stale}）：{ex.Message}");
            }
        }
        return path;
    }

    /// <summary>最近一份自动件的写入时刻；目录不存在/没有自动件/探测被拦都返回 null（＝该备份）。</summary>
    private static DateTimeOffset? NewestAutoBackupUtc(string dir)
        => EnumerateAutoBackups(dir).Max(f => (DateTimeOffset?)f.ModifiedUtc);

    private static IEnumerable<(string Path, DateTimeOffset ModifiedUtc)> EnumerateAutoBackups(string dir)
    {
        try
        {
            if (!Directory.Exists(dir)) return Array.Empty<(string, DateTimeOffset)>();
            return new DirectoryInfo(dir).EnumerateFiles(AutoBackupPolicy.Prefix + "*.json")
                .Where(f => AutoBackupPolicy.IsAuto(f.Name))
                // LastWriteTimeUtc 是 Kind=Utc 的 DateTime；直接当 DateTimeOffset 用会按本地时区解释，
                // 差出一个时区的量就足以让"24 小时"判定天天提前或天天推后。
                .Select(f => (f.FullName, new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero)))
                .ToList();
        }
        catch (Exception ex)
        {
            StarLog.Warn($"扫描自动备份目录失败（{dir}）：{ex.Message}");
            return Array.Empty<(string, DateTimeOffset)>();
        }
    }

    // ==================== 内部 ====================

    /// <summary>SHA-256，覆盖载荷的规范序列化（无缩进、属性顺序固定）。</summary>
    internal static string ComputeChecksum(BackupPayload payload)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload, CanonicalOptions);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// 把附件解回图片目录。白名单<b>由这一份备份的条目现算</b>（而不是由调用方传进来）：
    /// "哪些文件名属于这次恢复"只有看着刚落库的那批条目才说得清，传字符串数组就等于让调用方可以
    /// 递进任意名字——而下一个动作是往用户的图片目录里写文件。
    /// <para>同时算出<b>在这份包里根本没有对应文件的图片行数</b>（<c>RowsWithoutPicture</c>）。
    /// 这个数<b>不能用"包里的条目数 − 写回数"之类减法得到</b>：条目与文件是两种量纲（一行占两张文件，
    /// 旧行只占一张），3b 自查时正是拿行减文件，得出"缺 0 条"而实际缺一条。唯一的算法是
    /// 按行认领的名字与包内条目名<b>取交集</b>。</para>
    /// </summary>
    private static async Task<(int Written, int Skipped, int Failed, int PackageEntries, int RowsWithoutPicture, bool Opened)>
        ExtractClipImagesAsync(List<Item> items, string sourcePath, CancellationToken ct)
    {
        var claimed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<List<string>>();
        foreach (var item in items)
        {
            var names = new List<string>();
            foreach (var name in ClipboardImageStore.ClaimedNamesOf(item))
                if (!string.IsNullOrEmpty(name)) names.Add(name!);
            if (names.Count == 0) continue;
            rows.Add(names);
            foreach (var name in names) claimed.Add(name);
        }

        var (written, skipped, failed, packageNames, opened) =
            await BackupContainer.ExtractClipsAsync(sourcePath, claimed, ct);
        if (packageNames.Count == 0) return (0, skipped, failed, 0, rows.Count, opened);

        var inPackage = new HashSet<string>(packageNames, StringComparer.OrdinalIgnoreCase);
        var covered = rows.Count(names => names.Any(inPackage.Contains));
        return (written, skipped, failed, packageNames.Count, rows.Count - covered, opened);
    }

    /// <summary>
    /// "这一份包到底把图片带回来了没有"那句话。<b>四个数分四档说，逗号跟着实际出现的那几档走</b>——
    /// 用嵌套三元拼出来的句子在"没跳过也没失败，但有行没带着文件"时会写出"写回 2 个，；还有…"这种话。
    /// <para>批次 WI-62（P-193）之后，"出现才拼"这件事由<b>表里那三行自己带的连接号</b>承担：外层那颗句子有
    /// 三颗可选槽，没出现的那一档交 <c>null</c>（格式化时那一格自己变空，✅WI-41 那颗 <c>settings.ai.usage.full</c> 同一口径），
    /// 而 Core 只交身份、⛔ 在这里取词。</para>
    /// </summary>
    private static LocMessage ClipPackageSentence(
        (int Written, int Skipped, int Failed, int PackageEntries, int RowsWithoutPicture, bool Opened) clip)
        => LocMessage.Of(
            "settings.data.backup.clipCarried",
            clip.PackageEntries,
            clip.Written,
            clip.Skipped > 0 ? LocMessage.Of("settings.data.backup.clipSkipped", clip.Skipped) : null,
            clip.Failed > 0 ? LocMessage.Of("settings.data.backup.clipFailed", clip.Failed) : null,
            clip.RowsWithoutPicture > 0
                ? LocMessage.Of("settings.data.backup.clipRowsMissing", clip.RowsWithoutPicture)
                : null);

    /// <summary>
    /// 把拖入文件解回 clip-drops 目录（片292）。白名单<b>由这一份备份的条目现算</b>——与
    /// <see cref="ExtractClipImagesAsync"/> 同一条理由：下一个动作是往用户的拖入文件目录里写文件，
    /// "哪些名字属于这次恢复"只有看着刚落库的那批条目才说得清。
    /// <para>RowsWithoutFiles（认领着拖入文件、却在这份包里没有对应条目的行数）<b>照抄图片那族的算法</b>：
    /// 按行认领的名字与包内条目名取交集——条目与行是两种量纲（一行认 N 件），减法算不出来。</para>
    /// </summary>
    private static async Task<(int Written, int Skipped, int Failed, int PackageEntries, int RowsWithoutFiles, bool Opened)>
        ExtractDropFilesAsync(List<Item> items, string sourcePath, CancellationToken ct)
    {
        var claimed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<IReadOnlyList<string>>();
        foreach (var item in items)
        {
            var names = ClipboardEntry.DropFileNamesOf(item.ExtraJson);
            if (names.Count == 0) continue;
            rows.Add(names);
            foreach (var name in names) claimed.Add(name);
        }

        var (written, skipped, failed, packageNames, opened) =
            await BackupContainer.ExtractDropsAsync(sourcePath, claimed, ct);
        if (packageNames.Count == 0) return (0, skipped, failed, 0, rows.Count, opened);

        var inPackage = new HashSet<string>(packageNames, StringComparer.OrdinalIgnoreCase);
        var covered = rows.Count(names => names.Any(inPackage.Contains));
        return (written, skipped, failed, packageNames.Count, rows.Count - covered, opened);
    }

    /// <summary>
    /// "这份包到底把拖入文件带回来了没有"那句话（片292）。四个数分四档说、没出现的档交 null——
    /// 与 <see cref="ClipPackageSentence"/> 同一口径，连接号由表里那三行自己带。
    /// </summary>
    private static LocMessage DropPackageSentence(
        (int Written, int Skipped, int Failed, int PackageEntries, int RowsWithoutFiles, bool Opened) drops)
        => LocMessage.Of(
            "settings.data.backup.dropCarried",
            drops.PackageEntries,
            drops.Written,
            drops.Skipped > 0 ? LocMessage.Of("settings.data.backup.dropSkipped", drops.Skipped) : null,
            drops.Failed > 0 ? LocMessage.Of("settings.data.backup.dropFailed", drops.Failed) : null,
            drops.RowsWithoutFiles > 0
                ? LocMessage.Of("settings.data.backup.dropRowsMissing", drops.RowsWithoutFiles)
                : null);

    /// <summary>
    /// 动数据前的语义校验（校验和只保证字节完整，不保证载荷可用）。缺业务键的条目直接拒绝导入并原样
    /// 返回错误；null 元素与空白键行剔除；可空字符串/集合归一到安全值，<c>extra_json</c> 归一到
    /// "<b>要么是可读对象、要么是 null</b>"（P-17）——把「Replace 清库后才崩、留下半截空库」的载荷挡在
    /// 清库之前。合法备份恒满足，行为不变。返回 null 表示通过。
    /// </summary>
    private static LocMessage? ValidatePayload(BackupPayload? p)
    {
        // STJ 会把 JSON 显式 null 覆盖到集合的 `= new()` 初始值之上，故 payload 或任一必需集合
        // 都可能为 null——直接 RemoveAll 会 NRE 且发生在 try 之外、以异常形式逃出本应"返回失败"的方法。
        // null（字段缺失/被置 null）语义上≠空备份 `[]`，属畸形载荷，一律在清库之前拒绝。
        if (p is null)
            return LocMessage.Of("settings.data.backup.payloadMissing");
        if (p.Items is null || p.UserState is null || p.Tags is null || p.ItemTags is null)
            return LocMessage.Of("settings.data.backup.payloadSetsMissing");

        p.Items.RemoveAll(it => it is null);
        p.UserState.RemoveAll(s => s is null || string.IsNullOrWhiteSpace(s.Source) || string.IsNullOrWhiteSpace(s.SourceId));
        p.Tags.RemoveAll(t => t is null || string.IsNullOrWhiteSpace(t.Name));
        p.ItemTags.RemoveAll(l => l is null || string.IsNullOrWhiteSpace(l.Source) || string.IsNullOrWhiteSpace(l.SourceId) || string.IsNullOrWhiteSpace(l.TagName));
        // 摘抄（片388）：可空节——老备份没有这一节是常态（null），有节才清形：
        // null 元素/缺业务键/空正文的行剔除（空正文挂回去了也只是一行看不见的行）。
        p.Excerpts?.RemoveAll(e => e is null || string.IsNullOrWhiteSpace(e.Source)
            || string.IsNullOrWhiteSpace(e.SourceId) || string.IsNullOrWhiteSpace(e.Content));
        // 版本笔记（片389）：可空节同摘抄——老备份没有这一节是常态（null），有节才清形：
        // null 元素/缺业务键/空 tag/空正文的行剔除（空笔记钉回去了也是一行看不见的行——
        // 「什么算一条值得钉的笔记」由 UI 面守住，这里守住不为空壳建行）。
        p.ReleaseNotes?.RemoveAll(n => n is null || string.IsNullOrWhiteSpace(n.Source)
            || string.IsNullOrWhiteSpace(n.SourceId) || string.IsNullOrWhiteSpace(n.Tag)
            || string.IsNullOrWhiteSpace(n.Note));
        // issue 收藏（片394·P-317 ㉘）：可空节同摘抄——老备份没有这一节是常态（null），有节才清形：
        // null 元素/缺业务键（Source/SourceId/kind 短名不认得/编号非正数）的行剔除。
        // kind 只认三个存库短名：业务键四元组里的 kind 若是别的文本，行挂回去读侧认不出来（防御式
        // FromStorage 按近亲收）——「认不出的身份」在这里挡掉好过挂一行看不见的行。
        if (p.IssueBookmarks is { } issueBookmarks)
        {
            issueBookmarks.RemoveAll(b => b is null || string.IsNullOrWhiteSpace(b.Source)
                || string.IsNullOrWhiteSpace(b.SourceId) || !IsKnownIssueKind(b.Kind) || b.Number <= 0);
            // 可空字符串归一到安全值（口径同 items 那轮，record init-only 用 with 重建）：
            // Url/Title/State 缺失＝空串——行仍可点开（url 有值时）/仍显示，比整行丢掉温和；
            // Author 本就可空。
            for (var i = 0; i < issueBookmarks.Count; i++)
            {
                var b = issueBookmarks[i];
                if (b.Url is not null && b.Title is not null && b.State is not null) continue;
                issueBookmarks[i] = b with
                {
                    Url = b.Url ?? string.Empty,
                    Title = b.Title ?? string.Empty,
                    State = b.State ?? string.Empty,
                };
            }
        }
        // gist 收藏（片394·P-318）：可空节同摘抄——老备份没有这一节是常态（null），有节才清形：
        // null 元素/缺业务键（gist_id 空）的行剔除；FileNames 缺失归空表（「哪些文件」读数的诚实空）。
        if (p.GistBookmarks is { } gistBookmarks)
        {
            gistBookmarks.RemoveAll(g => g is null || string.IsNullOrWhiteSpace(g.GistId));
            for (var i = 0; i < gistBookmarks.Count; i++)
            {
                var g = gistBookmarks[i];
                if (g.FileNames is null)
                {
                    gistBookmarks[i] = g with { Url = g.Url ?? string.Empty, FileNames = new List<string>() };
                    continue;
                }
                // 列表本体的元素可清（init-only 只锁属性槽位，不锁列表内容）：空白文件名逐个剔除。
                g.FileNames.RemoveAll(string.IsNullOrWhiteSpace);
                if (g.Url is null) gistBookmarks[i] = g with { Url = string.Empty };
            }
        }

        // 画板挂联（片398·P-336 ㉗ 余刀）：可空节同摘抄——老备份没有这一节是常态（null），有节才清形：
        // null 元素/缺业务键（Source/SourceId/SceneId 任一空白）的行剔除（板 id 空＝那行挂联谁也对不上，
        // 空壳行挂回去也只是读侧认不出的行）。
        p.ItemBoards?.RemoveAll(b => b is null || string.IsNullOrWhiteSpace(b.Source)
            || string.IsNullOrWhiteSpace(b.SourceId) || string.IsNullOrWhiteSpace(b.SceneId));

        foreach (var it in p.Items)
        {
            if (string.IsNullOrWhiteSpace(it.Source) || string.IsNullOrWhiteSpace(it.SourceId))
                return LocMessage.Of("settings.data.backup.itemKeyMissing");
            it.Title ??= string.Empty;
            it.Subtitle ??= string.Empty;
            it.Uri ??= string.Empty;
            it.SearchText ??= string.Empty;
            it.Tags ??= new List<string>();
            // extra_json 不许带着"读不出"的形状进库：坏串与空串会让 SQL 侧的 json_extract 整句抛
            // （P-17），而归 null 只是"这条没有元数据"——C# 侧读者本来就把 null 与坏串同样兜底。
            it.ExtraJson = ExtraJsonGuard.SanitizeForStore(it.ExtraJson);
        }
        return null;
    }

    /// <summary>
    /// issue 收藏的 kind 文本是否是三个存库短名之一（片394·P-317 ㉘）。
    /// <see cref="IssueBookmarkKinds.FromStorage"/> 是防御式读（别的文本按近亲收），验载荷不能用它——
    /// 那会把「认不出的身份」放行成 issue 行；这里要的是白名单，认不出＝剔除。
    /// </summary>
    private static bool IsKnownIssueKind(string? kind)
        => kind == IssueBookmarkKinds.Issue || kind == IssueBookmarkKinds.PullRequest
        || kind == IssueBookmarkKinds.Discussion;

    /// <summary>
    /// 这次导出的载荷里有没有值得自动落盘的用户内容。
    /// 除了条目/元数据/标签这三张"主库"表，还要把独立成表的 gist 收藏与 widgets.json 里的
    /// 组件用户数据（快捷入口、倒计时、闹钟、世界时钟点位、计算器历史等）算进来；
    /// 首启预置的默认时钟空壳不算内容，否则新装机器会立刻写一份占位自动备份。
    /// </summary>
    private static bool HasBackupContent(BackupPayload p)
        => p.Items.Count > 0
           || p.UserState.Count > 0
           || p.Tags.Count > 0
           || p.ItemTags.Count > 0
           || p.Excerpts is { Count: > 0 }
           || p.ReleaseNotes is { Count: > 0 }
           || p.IssueBookmarks is { Count: > 0 }
           || p.GistBookmarks is { Count: > 0 }
           || p.AiChatTurns is { Count: > 0 }
           || p.ItemBoards is { Count: > 0 }
           || WidgetsJsonHasUserContent(p.WidgetsJson);

    /// <summary>
    /// widgets.json 原文里是否带着用户自己的数据。只认真正的用户内容字段，不把实例几何/默认空数组
    /// 当内容；读不懂的原文（解析失败）视作有内容——那可能是用户仅剩的可挽回字节，备份原样带走。
    /// </summary>
    private static bool WidgetsJsonHasUserContent(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Array) return root.GetArrayLength() > 0;
            if (root.ValueKind == JsonValueKind.Null) return false;
            if (root.ValueKind != JsonValueKind.Object) return true;

            if (HasNonEmptyArray(root, "Layouts") || HasNonEmptyArray(root, "Snapshots")
                || HasNonEmptyString(root, "DefaultLayoutId")
                || HasNonEmptyArray(root, "Todos") || HasNonEmptyArray(root, "Notes")
                || HasNonEmptyArray(root, "Links"))
                return true;

            if (!root.TryGetProperty("Instances", out var instances) || instances.ValueKind != JsonValueKind.Array)
                return false;
            foreach (var instance in instances.EnumerateArray())
            {
                if (instance.ValueKind != JsonValueKind.Object) continue;
                if (HasNonEmptyArray(instance, "Todos") || HasNonEmptyArray(instance, "Notes")
                    || HasNonEmptyArray(instance, "Links") || HasNonEmptyArray(instance, "CalcHistory")
                    || HasNonEmptyArray(instance, "WorldClockZones") || HasNonEmptyArray(instance, "Countdowns")
                    || HasNonEmptyArray(instance, "Alarms")
                    || HasNonNullObject(instance, "Focus") || HasNonNullObject(instance, "Appearance")
                    || HasNonNullObject(instance, "DailyStar")
                    || HasNonNullScalar(instance, "MonitorMetrics")
                    || HasNonEmptyString(instance, "GridTag") || HasNonEmptyString(instance, "Title"))
                    return true;
            }
            return false;
        }
        catch (JsonException)
        {
            return true;
        }
    }

    private static bool HasNonEmptyArray(JsonElement parent, string name)
        => parent.TryGetProperty(name, out var value)
           && value.ValueKind == JsonValueKind.Array && value.GetArrayLength() > 0;

    private static bool HasNonEmptyString(JsonElement parent, string name)
        => parent.TryGetProperty(name, out var value)
           && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString());

    private static bool HasNonNullObject(JsonElement parent, string name)
        => parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object;

    private static bool HasNonNullScalar(JsonElement parent, string name)
        => parent.TryGetProperty(name, out var value)
           && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined);

    private static string? ReadWidgetsJson()
    {
        try
        {
            var path = WidgetStorage.DefaultPath();
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"读取 widgets.json 失败（备份将不含组件数据）: {ex.Message}");
            return null;
        }
    }

    /// <summary>把备份里的组件数据写回磁盘。返回成败与失败原因（原因要一路带到状态栏，见调用点）。</summary>
    private static (bool Ok, string? Error) WriteWidgetsJson(string json, string? targetPath)
    {
        try
        {
            var path = targetPath ?? WidgetStorage.DefaultPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // 先备份现有文件，再覆盖
            if (File.Exists(path))
            {
                File.Copy(path, path + ".bak", overwrite: true);
            }
            // 原子落盘：先写 .tmp 再 File.Move(overwrite) 覆盖，与 WidgetStorage.Save / SettingsStore.Save /
            // GitHubOptions.Save 同口径——否则写一半崩溃/磁盘满会把线上 widgets.json 截断成非法 JSON，
            // 而 .bak 无任何代码自动回滚，用户下次启动即整块组件全丢（R10-1 会把截断判为「内容损坏」留 .bak 但返回空）。
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, path, overwrite: true);
            return (true, null);
        }
        catch (Exception ex)
        {
            StarLog.Error("恢复 widgets.json 失败", ex);
            return (false, ex.Message);
        }
    }
}

/// <summary>备份文件摘要（供 UI 确认对话框展示）。</summary>
public sealed record BackupSummary(
    long ExportedAt,
    int ItemCount,
    int UserStateCount,
    int TagCount,
    bool HasWidgets);
