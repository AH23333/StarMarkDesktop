#nullable enable
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.Integrations.Bookmarks;

/// <summary>
/// 浏览器书签源基类（Chrome / Edge 共用）。
/// 读取本地 Bookmarks JSON → 全量映射为 Item。
/// </summary>
public abstract class BrowserBookmarksSource : IItemSource
{
    private readonly string _bookmarksPath;
    private IReadOnlyList<string>? _sources;

    /// <param name="bookmarksPath">显式指定书签文件（测试 / 特殊安装）；其所在目录名不是 Default 时不做 profile 发现。</param>
    protected BrowserBookmarksSource(string? bookmarksPath = null)
        => _bookmarksPath = bookmarksPath ?? DefaultPath();

    /// <summary>来源标识（chrome / edge）。</summary>
    public abstract string SourceId { get; }

    /// <summary>用户数据目录下浏览器名的子路径（如 Google/Chrome 或 Microsoft/Edge）。</summary>
    protected abstract string BrowserSubPath { get; }

    /// <summary>
    /// 要读的书签文件：Default 之外，浏览器还常把真实配置放在 <c>Profile 1/2/…</c>（多账号机器上极常见）。
    /// 只读 Default 时，这类机器上"同步成功"却一条书签都没有（同步记录仍是 Success=true，不提示任何异常）。
    /// 只在目录形状确实是 Chromium 的 <c>…\User Data\Default\Bookmarks</c> 时才去枚举同级 profile
    /// （显式传别的路径时不多扫一次盘）；一次运行内 profile 目录视为不变。
    /// </summary>
    private IReadOnlyList<string> Sources() => _sources ??= DiscoverProfiles();

    private IReadOnlyList<string> DiscoverProfiles()
    {
        var list = new List<string> { _bookmarksPath };
        // _bookmarksPath 形如 …\User Data\Default\Bookmarks ⇒ 再往上一级就是 User Data
        var defaultDir = Path.GetDirectoryName(_bookmarksPath);
        if (defaultDir is null || !string.Equals(Path.GetFileName(defaultDir), "Default", StringComparison.OrdinalIgnoreCase))
            return list;
        var userData = Path.GetDirectoryName(defaultDir);
        if (userData is null) return list;
        // 浏览器没装／没跑过＝User Data 整个不在场：这是装机差异不是故障（IsAvailable 本就交 false，
        // 可用性提示也只递"找过哪条路径"的事实）。此前不加判直接 EnumerateDirectories，对着不存在的
        // 目录每轮同步都抛一次 DirectoryNotFoundException，把「Chrome 未安装」常年挂成 WARN 噪声（坑 #1171）。
        if (!Directory.Exists(userData)) return list;
        try
        {
            foreach (var dir in Directory.EnumerateDirectories(userData)
                         .Where(d => Path.GetFileName(d).StartsWith("Profile ", StringComparison.OrdinalIgnoreCase))
                         .OrderBy(d => d, StringComparer.Ordinal))   // 顺序稳定，同步幂等
            {
                var candidate = Path.Combine(dir, "Bookmarks");
                if (!list.Contains(candidate, StringComparer.OrdinalIgnoreCase)) list.Add(candidate);
            }
        }
        catch (Exception ex)
        {
            // 枚举失败（权限/网络盘）不该让书签源整体不可用：Default 那条仍然是好的
            StarLog.Warn($"枚举 {SourceId} 的浏览器 profile 目录失败，本次只读 Default（{userData}）：{ex.Message}");
        }
        return list;
    }

    public bool IsAvailable => Sources().Any(File.Exists);

    /// <summary>
    /// 书签清单<b>没有拉取预算、每一轮都是完整清单</b>，所以有资格举手当对账依据（片215·P-5B）：
    /// 同步协调器据此把「浏览器里已经删掉」的旧行标上失联（标灰），回归时同一轮清位。
    /// 截断那道副门对书签族恒放行（<see cref="FetchResult.Truncated"/> 恒 false），留着它是给
    /// 未来带预算的源看的。
    /// </summary>
    public bool SupportsStaleReconciliation => true;

    /// <summary>这里的「可用」靠<b>本机数据文件在场</b>成立（书签 JSON 找到了才谈得上读），与"配没配"那族事实无关（片212·P-47）。</summary>
    public SourceAvailabilityKind AvailabilityKind => SourceAvailabilityKind.FilePresent;

    /// <summary>
    /// 说清"找过哪个文件"，并点破一件容易被误判成故障的事：Chrome 与 Edge <b>各读各自的用户数据目录</b>，
    /// 只用 Edge 的机器上「Chrome 书签 没有这项数据」是正常状态，不影响 Edge 那一条。
    /// <para><b>交回键＋实参（批次 WI-57）</b>：那句话住在表里，这里只递"找过哪条路径"这颗机器事实。
    /// 长度上限也只套在路径上——⛔ 拿它切整句，那会把括号和句号切没（<see cref="SourceAvailabilityText.MaxFactLength"/>）。</para>
    /// </summary>
    public LocMessage? AvailabilityHint
    {
        get
        {
            var candidates = Sources();
            var head = TextTrim.Ellipsize(candidates[0], SourceAvailabilityText.MaxFactLength);
            // 多条候选时"及同级 Profile 目录"是那一句的一部分，所以它也是语言内容：交嵌进去的那颗键，
            // 单条时候直接把路径原样递过去（那是事实，不是话）。
            object where = candidates.Count <= 1
                ? head
                : LocMessage.Of("source.hint.profilesSuffix", head);
            return LocMessage.Of("source.hint.bookmarks", where);
        }
    }

    public Task<FetchResult> FetchAsync(SyncContext ctx, CancellationToken ct)
        // 书签文件常有数 MB：File.ReadAllText + JSON 解析 + 全量映射都是同步的，而点「立即同步」
        // 是从 UI 线程一路 await 下来的 ⇒ 不 offload 就是点一下冻一下。
        // 有意不把 ct 传给 Task.Run：书签的读与解析不可中断，取消语义由调用方（WaitAsync）承担。
        // ✅P-28B′：契约从「任何情况下都不抛，只返回空」改成「读得到就交数据、在场文件全数读败
        // 就抛 SourceReadException」——吞成空表会在汇总里冒充「成功导入零条」，
        // 协调器要的是「这颗源读取失败」那句真话。「未配置」（一个文件都不在场）仍交空：那是装机差异，
        // 不是故障。
        // 回执走信封（P-58）：本源没有拉取预算，Truncated 恒 false。
        => Task.Run(() =>
        {
            if (!IsAvailable) return FetchResult.Full(Array.Empty<Item>());
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var items = new List<Item>();
            var attempted = 0;
            var failed = 0;
            Exception? lastError = null;
            // 逐个 profile 读：某一个文件损坏/被占用只跳过它，不牵连其余（旧写法一份坏
            // Bookmarks 会让整台机器的书签一条都不进，且只留一行日志）。
            // 跨 profile 的同一 URL 由 SourceId=归一 URL 天然合并，不会互相覆盖成丢条目。
            foreach (var file in Sources())
            {
                if (!File.Exists(file)) continue;
                attempted++;
                try
                {
                    items.AddRange(BookmarksFileParser.ParseFile(file)
                        .Select(e => BookmarkItemFactory.MapItem(e, SourceId, now)));
                }
                catch (Exception ex)
                {
                    // 必须留痕——否则「整份书签一条没导入」会毫无日志地静默发生
                    // （历史上解析器抛 InvalidOperationException 就被无声吞掉过）。
                    failed++;
                    lastError = ex;
                    StarLog.Warn($"读取浏览器书签失败，跳过该 profile（{file}）：{ex.Message}");
                }
            }
            // ✅P-28B′：在场的书签文件全数读败（浏览器正写、文件被锁、权限被收）＝这一轮
            // 一条书签都没读到。交空表会让「账号上明明有书签」在汇总里念成「成功导入零条」，
            // 所以改抛 SourceReadException，由 SyncCoordinator 记成这一源的「读取失败」。
            // （部分失败仍走上面的跳过＋日志：好的 profile 照常交，⛔ 一颗坏文件连累整台机器。）
            if (attempted > 0 && failed == attempted && lastError is not null)
                throw new SourceReadException(
                    $"读取 {SourceId} 书签失败：{attempted} 个书签文件全部读取失败（{_bookmarksPath}）",
                    lastError);
            return new FetchResult(items, false);
        });

    public Task<IReadOnlyList<Item>> SearchAsync(string query, SearchFilter filter, CancellationToken ct)
        => Empty();

    private static Task<IReadOnlyList<Item>> Empty()
        => Task.FromResult<IReadOnlyList<Item>>(Array.Empty<Item>());

    private string DefaultPath()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(local, BrowserSubPath, "User Data", "Default", "Bookmarks");
    }
}