#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StarMark.Abstractions;

/// <summary>统一搜索结果。</summary>
public sealed class SearchResult
{
    public required IReadOnlyList<Item> Items { get; init; }
    public int Total { get; init; }
    public long ElapsedMs { get; init; }

    /// <summary>精确匹配条数（Items 前 ExactCount 条为「精确匹配」，其余为「相关结果」）。
    /// 对应扩展 selectors.ts 的 isStrong 分段，见对比方案 P2-7。</summary>
    public int ExactCount { get; init; }

    /// <summary>本次切片之后还有未取回的命中（供「加载更多」按钮可见性）。
    /// 分页语义＝合并去重后再切片，见 <c>SearchService</c> 与 P-42。</summary>
    public bool HasMore { get; init; }
}

/// <summary>批量 upsert 的分家回执（片408）：新增＝库里首见的行，更新＝既有行走了冲突臂整写。</summary>
public sealed record UpsertResult(int Inserted, int Updated)
{
    /// <summary>落库总行数＝新增＋更新。同批里重复业务键的第二条计「更新」——它改的确实是
    /// 第一条刚落的行，与单条 upsert 的幂等语义同口供。</summary>
    public int Total => Inserted + Updated;
}

/// <summary>仓储接口。供 ItemRepository 实现，UI/AppService 调用。</summary>
public interface IItemRepository
{
    /// <summary>两阶段查询：FTS5 MATCH → JOIN items 数值过滤。对应技术文档 §4.6。</summary>
    Task<SearchResult> SearchAsync(string keyword, SearchFilter filter, CancellationToken ct);

    Task<Item?> GetByIdAsync(long id, CancellationToken ct);

    /// <summary>
    /// 批量插入/更新条目。同步协调器调用。回执按「新增/更新」分家计数（片408）：判据＝单条
    /// upsert 开头那颗 (source, source_id) 存在性读——库里没有＝<b>新增</b>（首见），已有＝<b>更新</b>
    /// （冲突臂整写，行内容没变也算——用户问的是「这轮进来几条新的」，不是「几行字节变了」）。
    /// <para>为什么要分家：全量重拉的源每轮把整库再写一遍，只报一颗总数会把「同步完成: 3000 条」
    /// 念成「这轮新增 3000」——分家后「新增 3 · 更新 2997」才是真话（<c>top.syncDone</c> 从此报得出）。</para>
    /// </summary>
    Task<UpsertResult> UpsertAsync(IReadOnlyList<Item> items, CancellationToken ct);

    /// <summary>
    /// 把一条「实时源虚拟条目」（Everything 文件结果等：<c>Id=0</c>、查询时从不入库）按 <c>(source, source_id)</c>
    /// 幂等登记进主库，返回持久化后的真实 <c>Id</c>（同一 <c>source_id</c> 已入库则返回既有 Id，不产生重复行）。
    /// 复用与后台同步完全一致的 upsert 口径（保留既有 hidden/pinned/notes、按 CJK 重建 search_text），
    /// 故与后续 Everything 全量索引天然合并、不分裂。<b>只写索引记录，绝不改动磁盘上的实际文件</b>（不移动 / 改名 / 删除）。
    /// 真实 Id 同时回填到 <paramref name="item"/>，调用方可继续使用。缺 <c>Source</c>/<c>SourceId</c> 业务键时返回 0。
    /// </summary>
    Task<long> RecordItemAsync(Item item, CancellationToken ct);

    /// <summary>标签 CRUD。</summary>
    Task<IReadOnlyList<(string Name, int Count)>> GetAllTagsAsync(CancellationToken ct);

    Task<List<string>> GetTagsForItemAsync(long itemId, CancellationToken ct);

    /// <summary>
    /// 给条目打标签。幂等。
    /// <para><b>返回值＝这次真的挂上了一个新挂接吗</b>（P-40）：<c>false</c> 只有一种解释——<b>这个挂接本来就存在</b>。
    /// （目标条目不存在时<b>不是</b>返回 <c>false</c>，而是抛：<c>INSERT OR IGNORE</c> 只咽 UNIQUE/主键/CHECK 那类冲突，
    /// <b>外键违例照常报错</b>——这是本批复验时纠正的一条旧说法。）
    /// 没变化就不广播，所以基元内部<b>连带 <c>DataChangeHub.Notify()</c> 一起不发</b>。</para>
    /// </summary>
    Task<bool> AddTagAsync(long itemId, string tagName, CancellationToken ct);

    /// <summary>
    /// 摘掉一个标签挂接。幂等。<b>返回值＝这次真的删掉了一行挂接吗</b>（P-40，理由同 <see cref="AddTagAsync"/>）。
    /// </summary>
    Task<bool> RemoveTagAsync(long itemId, string tagName, CancellationToken ct);

    /// <summary>
    /// 批量清理「只有一个条目」的标签（片380·标签页「清理单条目标签」那颗按钮的唯一写入出口）。
    /// 靶子口径与 <see cref="GetAllTagsAsync"/> 的显示计数完全同尺——非隐藏条目计数为 1 的那批
    /// （用户在标签云里看到「1」的每一颗）。命中即摘掉该标签的<b>全部</b> <c>item_tags</c> 关联
    /// （含隐藏条目上的残留——只摘可见半边会让隐藏关联把标签以「计数 0」的幽灵形态留在云里）；
    /// 只删关联、不删 <c>tags</c> 行，与 <see cref="RemoveTagAsync"/> 同口径（孤儿由 INNER JOIN 挡掉）。
    /// 一次事务里完成摘关联、受影响条目重建 <c>search_text</c>、清 <c>auto_tagged</c>，返回摘掉的标签名
    /// （没有靶子时返回空表、不广播）。
    /// </summary>
    Task<IReadOnlyList<string>> PruneSingleItemTagsAsync(CancellationToken ct);

    /// <summary>笔记。</summary>
    Task<string?> GetNoteAsync(long itemId, CancellationToken ct);

    /// <summary>
    /// 写笔记。<b>返回值＝<c>UPDATE ... WHERE id</c> 真的落到了那一行吗</b>（P-40）。
    /// <para>SQLite 对"值没变"的 UPDATE 也报 1 行，所以 <c>false</c> 只有一个解释：<b>那条条目已经不在了</b>
    /// （被并发改删）。这种写必须让调用方知道——否则界面上笔记框显示着新内容、活动流记下一笔"修改"，
    /// 而库里什么都没有（与 <see cref="DeleteClipboardEntryAsync"/> 已有的 bool 约定同一条口径）。</para>
    /// </summary>
    Task<bool> SetNoteAsync(long itemId, string content, CancellationToken ct);

    /// <summary>条目总数（按类型分桶）。对应侧边栏状态栏 "Stars: X / Bookmarks: Y / Files: Z"。</summary>
    Task<Dictionary<ItemType, int>> GetCountsByTypeAsync(CancellationToken ct);

    /// <summary>
    /// star 条目中实际存在的编程语言列表（去重、归一化）。
    /// 主界面语言下拉据此渲染——只显示真实存在于 star 项目的语言。
    /// </summary>
    Task<IReadOnlyList<string>> GetStarLanguagesAsync(CancellationToken ct = default);

    /// <summary>获取所有可见条目（浏览模式），按排序方式返回。</summary>
    Task<IReadOnlyList<Item>> GetAllAsync(BrowseFilter filter, CancellationToken ct);

    /// <summary>获取隐藏条目列表。</summary>
    Task<IReadOnlyList<Item>> GetHiddenAsync(CancellationToken ct);

    /// <summary>
    /// 设置条目隐藏状态。<b>返回值＝真的落到了那一行吗</b>（P-40，判读同 <see cref="SetNoteAsync"/>：
    /// <c>false</c> ⇒ 那条条目已经不在了，调用方不许把界面翻成"已隐藏"就完事）。
    /// </summary>
    Task<bool> SetHiddenAsync(long itemId, bool hidden, CancellationToken ct);

    /// <summary>
    /// 设置条目置顶状态（用户状态，同步不覆盖）。<b>返回值＝真的落到了那一行吗</b>（P-40，同上）。
    /// </summary>
    Task<bool> SetPinnedAsync(long itemId, bool pinned, CancellationToken ct);

    /// <summary>获取最近更新的条目（活动时间线）。</summary>
    Task<IReadOnlyList<Item>> GetRecentAsync(int limit, CancellationToken ct);

    /// <summary>记录一条活动事件（新增 / 移除条目等）。环形缓冲仅保留最近 500 条。见扩展对比方案 P1-3。</summary>
    Task LogActivityAsync(ActivityKind kind, string? itemKey, string title, string? uri, CancellationToken ct);

    /// <summary>读取最近的活动事件（活动时间线）。见扩展对比方案 P1-3。</summary>
    Task<IReadOnlyList<ActivityRecord>> GetActivityAsync(int limit, CancellationToken ct);

    /// <summary>读取指定类型的最近活动事件（⑰ Release 提醒格：按 kind 过滤），按时间倒序（片350）。</summary>
    Task<IReadOnlyList<ActivityRecord>> GetActivityByKindAsync(ActivityKind kind, int limit, CancellationToken ct);

    /// <summary>读取同步状态键值（sync_state 表）。见扩展对比方案 P1-4。</summary>
    Task<string?> GetSyncStateAsync(string key, CancellationToken ct);

    /// <summary>写入同步状态键值（sync_state 表，幂等 upsert）。见扩展对比方案 P1-4。</summary>
    Task SetSyncStateAsync(string key, string value, CancellationToken ct);

    /// <summary>获取用户置顶条目（桌面快捷启动组件），按更新时间倒序。</summary>
    Task<IReadOnlyList<Item>> GetPinnedAsync(int limit, CancellationToken ct);

    /// <summary>按来源读取条目（本地待办/随记用）。type 可限定；按更新时间倒序。</summary>
    Task<IReadOnlyList<Item>> GetBySourceAsync(string source, ItemType? type = null, int limit = 1000, CancellationToken ct = default);

    /// <summary>
    /// 列出"由 RSS 收藏动作写进库"的那些链接（一次连接、只读 <c>source_id</c> 一列、<b>不带行数窗口</b>）。
    /// <para>为什么不用 <see cref="GetBySourceAsync"/> 再在内存里筛：那个调用有 <c>limit</c>（默认 1000），
    /// 落在窗口外的已收藏条目会被当成"没收藏过"，于是 RSS 页上那颗按钮说假话——
    /// <b>少报比报错更难被发现</b>（批次 PA 的同一教训：界面报"没有"，用户就信了"没有"）。</para>
    /// <para>作用域同样写进 SQL：<c>source='local'</c> + <c>type=bookmark</c> + 前缀，
    /// 只认这一族 <c>source_id</c>，别处生产的同 URL 书签不会被算进来。</para>
    /// </summary>
    Task<IReadOnlyList<string>> GetCollectedRssLinksAsync(CancellationToken ct = default);

    /// <summary>
    /// 按来源 + source_id 删除一条本地条目。<b>返回值＝真的删掉了一行吗</b>（P-40）。
    /// <para>这里 <c>false</c> 是<b>合法的幂等结果</b>（同步/收藏那一路可能重复调到同一键），所以基元只负责
    /// "没删到就不广播、也不去碰 clip 目录"，<b>不</b>替调用方把它报成失败；要不要说、怎么说归调用方。</para>
    /// </summary>
    Task<bool> DeleteBySourceIdAsync(string source, string sourceId, CancellationToken ct = default);

    /// <summary>写入本地条目（待办/随记）：只写 items 表，不写活动流、不跑 UriNormalizer/LanguageDetector。</summary>
    /// <param name="activity">带上它，那一笔活动就<b>与本次写落在同一事务里</b>（调用方因此不必
    /// 为了"记一笔"再开一次库）。活动的主体字段（键/标题/URI）<b>由本方法从这条 item 现推</b>——
    /// 调用方只说"这一笔算什么"，于是时间线里不可能出现一条与库里内容对不上的标题。</param>
    Task UpsertLocalItemAsync(Item item, CancellationToken ct = default, ActivityKind? activity = null);

    /// <summary>
    /// 研究队列读面（P-312）：全部研究待办——带 <c>extra_json.research</c> 链的本地待办条目
    /// （<b>含已完成</b>：队列进度要数「研究过了」的，要不要看未完成归调用方过滤）。
    /// 判据在 SQL 里下推（json_extract），普通待办一条都不进结果；新入的在前（created_at 倒排）。
    /// </summary>
    Task<IReadOnlyList<Item>> GetResearchTodosAsync(CancellationToken ct = default);

    /// <summary>
    /// 记录一条剪贴板历史（source=<see cref="ItemSources.Clipboard"/>）：按 (source, source_id) 幂等，
    /// 同一段文本再次复制 = 移回最近 + 复制次数累加，并<b>保留</b>用户在该条上的置顶/隐藏/笔记/标签。
    /// 不写活动流；落库后按上限轮转，置顶条目豁免删除。返回带真实 Id 与合并后 extra_json 的条目。
    /// </summary>
    /// <remarks>
    /// 轮转<b>分桶</b>：这一行是图片还是文本/文件，由它自己的 <c>extra_json.clipFormat</c> 决定，
    /// 不是由调用方说——所以两个上限都传进来、各归各的桶。§4 给图片和文本两条独立线（200 / 500），
    /// 混成一桶的话"复制满 500 段文字"会把用户的截图裁出历史，反过来也一样，而两种都看不出成因。
    /// 图片行被裁掉时，实现还要<b>尽力删掉它记着的主图与缩略图</b>（文件不在事务里，删不掉就出声，
    /// 由启动对账数成孤儿）。
    /// </remarks>
    /// <param name="maxEntries">非图片那一路的上限（名字沿用不改：既有文本测试的调用点都写它）。</param>
    /// <param name="imageMaxEntries">图片那一路的上限。</param>
    Task<Item> RecordClipboardAsync(Item draft, CancellationToken ct = default,
        int maxEntries = Clipboard.ClipboardPolicy.MaxEntries,
        int imageMaxEntries = Clipboard.ClipboardPolicy.DefaultImageMaxEntries);

    /// <summary>清空全部剪贴板历史（含置顶条目），返回删除条数。图片行按行记着的文件名一并尽力删文件。</summary>
    Task<int> ClearClipboardHistoryAsync(CancellationToken ct = default);

    /// <summary>
    /// 删除<b>一条</b>剪贴板历史，返回是否真的删掉一行。实现必须在 SQL 里同时限定 Id 与
    /// <c>source='clipboard'</c>——否则误传的 Id 会连书签 / Star / 待办一起删掉。
    /// </summary>
    Task<bool> DeleteClipboardEntryAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 删掉若干条<b>本机文件条目</b>（库里 <c>type=file</c> 且 <c>source</c> 是 filesystem/local 的那些行），
    /// 返回真正删掉的行数。实现必须在 SQL 里同时限定 Id 与 (type, source)——否则误传的 Id 会连书签 / Star / 待办一起删掉。
    /// <para>⚠ <b>只删行，绝不碰磁盘上的文件</b>：那一行只是我们自己库里的索引，文件归用户（剪贴板图片那一族
    /// 删行时顺带删文件，是因为那些附件是写进我们目录的，两类所有权不同）。</para>
    /// </summary>
    Task<int> DeleteFileEntriesAsync(IReadOnlyList<long> itemIds, CancellationToken ct = default);

    /// <summary>
    /// 按源侧现值清单对账「失联」标记（片215·P-5B）：<paramref name="presentSourceIds"/> 里没有的行
    /// 置 stale=1、重新出现的清回 0，返回<b>这次新标</b>的行数。作用域（source＋type）在实现里写进 SQL。
    /// <para>为什么要对账而不是同步时顺手删：旧行身上挂着用户的标签与笔记，「源里没了」与「该删」
    /// 不是同一件事（账本 P-5 拍 (B)「标灰＋一键清」——程序挑出来、说清楚，删不删用户按）。</para>
    /// </summary>
    Task<int> ReconcileStaleAsync(string source, ItemType type, IReadOnlyList<string> presentSourceIds, CancellationToken ct = default);

    /// <summary>数一遍「失联的书签行」（设置页那张卡的读数）。</summary>
    Task<int> CountStaleAsync(CancellationToken ct = default);

    /// <summary>
    /// 一键清掉「失联的书签行」，返回真正删掉的行数。只删对账标过的那一族
    /// （stale=1 且 type='bookmark'），其余一律不碰。
    /// </summary>
    Task<int> DeleteStaleAsync(CancellationToken ct = default);

    /// <summary>
    /// 列出巡检要看的<b>全部 GitHub Star 行</b>（片297·P-309）：id、source_id、title、stale、health、
    /// extra_json 原文，一行不少、<b>无行数窗口</b>——理由同 <see cref="GetClipboardImageAssetsAsync"/>：
    /// 借一个带 limit 的查询来巡检，窗口外的行会被当成「不用看」，该分型的永远轮不到。
    /// 作用域（source='github' AND type='githubstar'）写进实现 SQL。
    /// </summary>
    Task<IReadOnlyList<StarHealthRow>> GetGitHubStarHealthRowsAsync(CancellationToken ct = default);

    /// <summary>
    /// 批量落巡检分型（片297·P-309）：<paramref name="updates"/> 逐行写 <c>items.health</c>，返回真正
    /// 落到的行数。实现必须在 SQL 里同时限定 Id 与 (source='github', type='githubstar')——口径同
    /// <see cref="DeleteClipboardEntryAsync"/> 的自卫先例，误传的 Id 不许连书签/待办的行一起改。
    /// </summary>
    Task<int> SetStarHealthBatchAsync(IReadOnlyList<StarHealthUpdate> updates, CancellationToken ct = default);

    /// <summary>
    /// 数一遍巡检分型（片298·P-309 第二刀）：归档/已取消星/已删除/失联待探明四桶计数，
    /// 设置页「GitHub Star 巡检」卡的那句读数与按钮可见性都从这份来。
    /// 作用域（source='github' AND type='githubstar'）写进实现 SQL。
    /// </summary>
    Task<StarHealthCounts> GetStarHealthCountsAsync(CancellationToken ct = default);

    /// <summary>
    /// 一键清掉「已探明的失联 Star 行」（片298·P-309 第二刀）：只删失联且探针确证
    /// （<see cref="StarHealth.Unstarred"/>／<see cref="StarHealth.Dead"/>）的行，返回真正删掉的行数；
    /// 待探明的失联行<b>不动</b>（成因没探清就删＝把「说不清」当「没问题」）。
    /// 作用域（source='github' AND type='githubstar'）写进实现 SQL——口径同 <see cref="DeleteStaleAsync"/> 的自卫。
    /// </summary>
    Task<int> DeleteProbedStaleStarsAsync(CancellationToken ct = default);

    /// <summary>
    /// 把「已探明的失联 Star 行」转为「曾 star」纪念条目（片358·P-309 第五刀·软删除㉞）：不删行——
    /// 类型翻成 <see cref="ItemType.StarMemorial"/>，笔记/标签全保留；star 作用域的对账/巡检/计数/
    /// 统计随类型翻转自动出域（对账口径单列），用户重新 star 时经 UpsertOne conflict 臂自动复活。
    /// 作用域与取材同 <see cref="DeleteProbedStaleStarsAsync"/>（失联且探针确证，待探明不动）。
    /// </summary>
    Task<int> SoftDeleteProbedStaleStarsAsync(CancellationToken ct = default);

    /// <summary>
    /// 列出体检要看的<b>在册</b> GitHub Star 行（片324·P-319 第二刀：读出面）：id 与 extra_json 原文，
    /// 只交原文不解析——FullName/Fork/ParentFullName 全在 meta 里，解析与判据归
    /// <see cref="StarHygienePolicy"/> 那一侧（SQL 不解析 JSON，口径同巡检读）。
    /// <b>只取在册行</b>（stale=0）：体检管「在着的这些颗之间」的关系，失联行归巡检。
    /// 作用域（source='github' AND type='githubstar'）写进实现 SQL。
    /// </summary>
    Task<IReadOnlyList<StarHygieneJsonRow>> GetStarHygieneRowsAsync(CancellationToken ct = default);

    /// <summary>
    /// 取一批 release 观察候选（片304·P-313 第一刀：③变化提醒引擎）：<b>在册</b>（stale=0）的
    /// GitHub star 行，按「没查过的先（id 序稳定）、查过的按 checked_at 最久优先」轮转，只取
    /// <paramref name="limit"/> 颗——观察预算封顶在调用方，轮转公平在 SQL 里（几千颗 star 每轮
    /// 只查一小撮，全部轮到只是时间问题）。失联行不进候选（它们由 ① 巡检管生死，release
    /// 提醒对已取消星的行没有收件人）。作用域写进实现 SQL。
    /// </summary>
    Task<IReadOnlyList<ReleaseWatchRow>> GetReleaseWatchRowsAsync(int limit, CancellationToken ct = default);

    /// <summary>
    /// 落/刷一颗 release 基线（片304·P-313）：upsert <c>star_release_baselines</c> 一行——
    /// 「问到答案的那一刻」就该写（首见/没发过 release/tag 没变都写：checked_at 是轮转公平的锚，
    /// 不写＝这颗永远排最前面白吃预算）；「没问成」（Unavailable）由调用方不调这条来守住。
    /// <para><paramref name="etag"/>（片352·P-309 错峰缓存小刀）＝这轮回执的 ETag 缓存锚：
    /// 问到答案（200/404）才带值，下一轮条件请求（If-None-Match→304 零配额）才有得带；
    /// 回执没给就传 null（没有锚＝下一轮全量问）。</para>
    /// </summary>
    Task SetReleaseBaselineAsync(long itemId, string tag, string? name, string? publishedAt, long checkedAt, string? etag, CancellationToken ct = default);

    /// <summary>
    /// 只刷一颗基线的轮转锚（片352·P-309 错峰缓存小刀）：304 命中（If-None-Match 说「自上轮
    /// 以来没变」）时调这条——tag/name/published_at/etag 按 ETag 语义<b>原样有效不动</b>，
    /// 只把 checked_at 推进。不刷＝这颗永远排候选最前面白吃每一轮的预算头部；而拿
    /// <see cref="SetReleaseBaselineAsync"/> 整写来代替触摸＝把 200 那轮的 name/published_at
    /// 快照抹掉（304 回执不带它们）。
    /// </summary>
    Task TouchReleaseBaselineCheckedAtAsync(long itemId, long checkedAt, CancellationToken ct = default);

    /// <summary>
    /// 取一批 README 离线快照候选（片381·P-335 ㉖「离线快照资料馆」第一刀）：<b>在册</b>（stale=0）的
    /// GitHub star 行，按「没拉过的先（id 序稳定）、拉过的按 fetched_at 最久优先」轮转，只取
    /// <paramref name="limit"/> 颗——快照预算封顶在调用方，轮转公平在 SQL 里（口径同
    /// <see cref="GetReleaseWatchRowsAsync"/>）。失联行不进候选（档库收「还 star 着的」，
    /// 失联行归 ① 巡检管生死）。作用域写进实现 SQL。
    /// </summary>
    Task<IReadOnlyList<ReadmeSnapshotRow>> GetReadmeSnapshotRowsAsync(int limit, CancellationToken ct = default);

    /// <summary>
    /// 取单颗的快照拉取读模型（片381·P-335）：菜单「离线快照」按需单发
    /// （<c>ReadmeArchiver.FetchOneAsync</c>）用——档不在时当场拉一发，走与轮转同一条
    /// per-row 路径（缓存锚/轮转锚共用）。行不在（刚被同步删掉/虚拟行）返回 null。
    /// </summary>
    Task<ReadmeSnapshotRow?> GetReadmeSnapshotRowAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 落/刷一颗快照行（片381·P-335）：upsert <c>star_readme_snapshots</c> 一行——问到答案
    /// （200 档已落盘，或 404 当时没有 README）的那一刻就写（fetched_at 是轮转公平的锚，
    /// 不写＝这颗永远排最前面白吃预算）；「没问成」（Unavailable）由调用方不调这条来守住。
    /// <paramref name="byteLength"/>＝盘上那份档的字节数（200＝实长，404＝0）；
    /// <paramref name="etag"/>＝回执的 ETag 缓存锚（回执没给就传 null——下一轮全量问）。
    /// </summary>
    Task SetReadmeSnapshotAsync(long itemId, long byteLength, string? etag, long fetchedAt, CancellationToken ct = default);

    /// <summary>
    /// 只刷一颗快照行的轮转锚（片381·P-335）：304 命中（档按 ETag 语义原样有效不动）与
    /// 「档在盘上时的 404」（旧档不抹、状态不动，只推进轮转）都走这条——SET 清单里只有
    /// fetched_at 一列（口径同 <see cref="TouchReleaseBaselineCheckedAtAsync"/>：多一列就是
    /// 把「没变」/「旧档还在」的语义写穿）。
    /// </summary>
    Task TouchReadmeSnapshotFetchedAtAsync(long itemId, long fetchedAt, CancellationToken ct = default);

    /// <summary>
    /// 落/刷一条 issue 收藏（片317·P-317 第一刀：㉘ issue 收藏）：upsert <c>issue_bookmarks</c> 一行
    /// ——业务键 (item_id, kind, number)，同一颗条目同一 issue 收一次；重复收藏＝幂等刷新
    /// （url/title/state/author 刷新、collected_at 首收那拍不刷——首见语义同 StarFirstSeen「写一次永不改」）。
    /// </summary>
    Task AddIssueBookmarkAsync(IssueBookmark bookmark, CancellationToken ct = default);

    /// <summary>
    /// 一颗条目的 issue 收藏清单（片317·P-317），按编号升序——收藏是「这个 repo 里我在追哪几颗」
    /// 的清单，编号序是 GitHub 上的自然叙事序。挂空的 item_id 返回空清单（残留行按活条目查不见＝无害）。
    /// </summary>
    Task<IReadOnlyList<IssueBookmark>> GetIssueBookmarksAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 删一条 issue 收藏（片317·P-317）。返回是否真删掉一行——没收藏过就删＝false（幂等答案，
    /// 调用方拿它对用户说「已删」还是「本来就没有」）。
    /// </summary>
    Task<bool> RemoveIssueBookmarkAsync(long itemId, IssueBookmarkKind kind, long number, CancellationToken ct = default);

    /// <summary>
    /// 孤儿清扫（片320·P-317 第四刀）：删掉 issue 收藏表里挂靠条目已不在 items 的行，返回清掉的行数。
    /// <para>判据只有一条：<c>item_id</c> 在 items 查无此行（条目硬删后的残留）。stale 条目仍在 items
    /// （标灰＝失联，⛔ 删除）——清扫不碰它们的收藏；id 不复用（自增），清掉的行不会误伤未来挂上来的新条目。</para>
    /// <para>为什么现在要扫：第一刀钉的「残留行无害」（id 不复用、读侧按活条目查）说的是<b>读不出错</b>，
    /// 无害 ⛔ 等于该永久占着——行数只增不减是另一笔账，趁同步这个既有节律顺带扫。</para>
    /// </summary>
    Task<int> SweepOrphanIssueBookmarksAsync(CancellationToken ct = default);

    /// <summary>
    /// 落/刷一条 gist 收藏（片345·P-318 第一刀）：upsert <c>gist_bookmarks</c> 一行——业务键
    /// gist_id 单列唯一（hash 就是全部身份——顶层实体无 repo 挂靠），同一颗收一次；重复收藏＝
    /// 幂等刷新（url/description/owner/is_public/file_names/updated_at 刷新、collected_at 首收
    /// 那拍不刷——首见语义同 issue 收藏）。
    /// </summary>
    Task AddGistBookmarkAsync(GistBookmark bookmark, CancellationToken ct = default);

    /// <summary>
    /// 全部 gist 收藏清单（片345·P-318），按首收时间降序（新收的在最前——设置页清单卡的
    /// 自然叙事序）；同一拍收的两颗按 gist_id 兜底排序（确定性）。
    /// </summary>
    Task<IReadOnlyList<GistBookmark>> GetGistBookmarksAsync(CancellationToken ct = default);

    /// <summary>
    /// 删一条 gist 收藏（片345·P-318）。返回是否真删掉一行——没收藏过就删＝false（幂等答案，
    /// 调用方拿它对用户说「已删」还是「本来就没有」）。
    /// </summary>
    Task<bool> RemoveGistBookmarkAsync(string gistId, CancellationToken ct = default);

    /// <summary>
    /// 落/改一条版本锚定笔记（片375·P-329 ㉙「版本锚定笔记」）：upsert <c>release_notes</c> 一行
    /// ——业务键 (item_id, tag)，同一颗条目同一版本一条；重钉＝更新（note/updated_at 刷新——
    /// 用户手写数据没有首见语义，改了就是改了，改的时刻就是这行的时刻）。
    /// </summary>
    Task UpsertReleaseNoteAsync(ReleaseNote note, CancellationToken ct = default);

    /// <summary>
    /// 一颗条目的版本锚定笔记清单（片375·P-329），按 updated_at 降序——最近动的在最前
    /// （用户回来看自己刚写的那条不用翻）。挂空的 item_id 返回空清单（残留行按活条目查不见＝无害）。
    /// </summary>
    Task<IReadOnlyList<ReleaseNote>> GetReleaseNotesAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 删一条版本锚定笔记（片375·P-329）。返回是否真删掉一行——没钉过就删＝false（幂等答案，
    /// 调用方拿它对用户说「已删」还是「本来就没有」）。
    /// </summary>
    Task<bool> RemoveReleaseNoteAsync(long itemId, string tag, CancellationToken ct = default);

    /// <summary>
    /// 读一颗条目的 release 基线 tag（片375·P-329）：版本笔记输入框的预填候选——「现在最新的
    /// 版本是哪个」巡检已经问过（star_release_baselines），开管理面前读它一次，用户不必手打。
    /// 没查过（无行）或查过但当时没有 release（tag 空串）都返回 null＝没有可预填的候选（诚实空，
    /// 不拿猜测值硬凑）。
    /// </summary>
    Task<string?> GetReleaseBaselineTagAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 挂一段摘抄（片384·P-336 ㉗「摘抄关联」）：插入 <c>item_excerpts</c> 一行，返回新行的
    /// 自增 id（AUTOINCREMENT——删除后不复用，清单按「新挂的在前」排）。⓪ 空内容/超线
    /// （<see cref="ExcerptPolicy.MaxChars"/>）由摘抄面守住，这一层只管存；无 UNIQUE——
    /// 同条目几段像的就几段（重复拦截是摘抄面的判据）。
    /// </summary>
    Task<long> AddItemExcerptAsync(long itemId, string content, long createdAt, CancellationToken ct = default);

    /// <summary>
    /// 一颗条目的摘抄清单（片384·P-336 ㉗），按 id 降序——新挂的在前（用户回来翻自己刚贴的
    /// 那段不用翻到底）。挂空的 item_id 返回空清单（残留行按活条目查不见＝无害）。
    /// </summary>
    Task<IReadOnlyList<ItemExcerpt>> GetItemExcerptsAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 删一段摘抄（片384·P-336 ㉗）。双键（item_id＋id）——只凭 id 删会把别的条目的同名段
    /// 一起带走。返回是否真删掉一行——没挂过就删＝false（幂等答案）。
    /// </summary>
    Task<bool> RemoveItemExcerptAsync(long itemId, long excerptId, CancellationToken ct = default);

    /// <summary>
    /// 读一颗条目的总结缓存行（片393·P-337 ㉜ 第四刀「总结缓存」）。没总结过（无行）返回
    /// null（诚实空）。行在但材料指纹对不上由调用方（AiSummaryService）判＝没缓存——这一层
    /// 只管把行原样端出来。
    /// </summary>
    Task<ItemSummaryCache?> GetItemSummaryCacheAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 落/刷一颗条目的总结缓存（片393·P-337 ㉜ 第四刀「总结缓存」）：upsert summary_caches
    /// 一行——一句话总结生成成功那一刻就写。重复总结/重新总结＝整行覆盖：材料指纹与那句话
    /// 永远成对（旧指纹配新句＝缓存说自己有效、端出来的却是按旧材料算的话）。
    /// </summary>
    Task PutItemSummaryCacheAsync(long itemId, string summary, string materialKey, long generatedAt,
        CancellationToken ct = default);

    /// <summary>
    /// 读一颗条目的问答历史（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：成了的轮全量
    /// id 升序（时间序——对话从上往下读）。没问过＝空表（诚实空）。
    /// </summary>
    Task<IReadOnlyList<AiChatTurn>> GetItemChatTurnsAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 落一轮成了的问答（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：一问一答成对入库
    /// （失败轮不落库——与「只有成了的轮才进上下文」同一口径）。返回新行自增 id。
    /// </summary>
    Task<long> AddItemChatTurnAsync(long itemId, string question, string answer, long createdAt,
        CancellationToken ct = default);

    /// <summary>
    /// 清空一颗条目的问答历史（片395·P-337 ㉜ 第五刀「问答历史跨会话」）：
    /// 「清空对话」钮的库侧——只删这颗条目的行。返回删除行数（没问过＝0，幂等答案）。
    /// </summary>
    Task<int> ClearItemChatTurnsAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 挂一块板到条目（片397·P-336 ㉗ 第五刀「画板联动」）：item_boards 插一行。
    /// UNIQUE(item_id, scene_id)＝幂等锚——同一块板重复挂同一颗条目被 INSERT OR
    /// IGNORE 挡下（清单不翻倍）。scene_id 的形状由起窗那条路
    /// （BoardsWindows.OpenNewSceneAsync 交回的板 id）交给它的那一刻就定好，这一层只管存。
    /// </summary>
    Task AddItemBoardAsync(long itemId, string sceneId, long createdAt, CancellationToken ct = default);

    /// <summary>
    /// 一颗条目挂着的板（片397·P-336 ㉗ 第五刀「画板联动」），按挂上时间降序——
    /// 新挂的在前（回来翻自己刚起的那块不用翻到底；摘抄清单同款理由）。
    /// 没挂过＝空清单（诚实空）。
    /// </summary>
    Task<IReadOnlyList<ItemBoard>> GetItemBoardsAsync(long itemId, CancellationToken ct = default);

    /// <summary>
    /// 解除一条挂联（片397·P-336 ㉗ 第五刀「画板联动」）。双键（item_id＋scene_id）——
    /// 只凭 scene_id 删会把别的条目对同一块板的挂联一起带走。返回是否真删掉一行——
    /// 没挂过就删＝false（幂等答案）。板档与板那颗 items 行都不动：解除的是「归属」，
    /// 不是板本身。
    /// </summary>
    Task<bool> RemoveItemBoardAsync(long itemId, string sceneId, CancellationToken ct = default);

    /// <summary>
    /// 列出<b>所有</b>图片行的文件名与缺失标记，供启动对账（§3-Q6 三分类）使用。
    /// <para>实现必须无行数窗口：借一个带 limit 的查询来对账，窗口外的行会被当成"没人认领的文件"，
    /// 于是本来完好的目录被报成一堆孤儿。也只需文件名——把正文捞进来是白付的内存。</para>
    /// </summary>
    Task<IReadOnlyList<Clipboard.ClipboardEntry.ClipAssetRow>> GetClipboardImageAssetsAsync(CancellationToken ct = default);

    /// <summary>
    /// 列出<b>所有</b>认领着拖入文件的行、各自的认领名单（片292・clip-drops 对账用）。
    /// <para>实现必须无行数窗口——理由与 <see cref="GetClipboardImageAssetsAsync"/> 同一条：
    /// 窗口外的行会让完好的 clip-drops 目录被报成一堆孤儿。只交名字不交 id：drops 对账是纯读，
    /// 没有"打标记"那一类，id 在这条路上没有用途。</para>
    /// </summary>
    Task<IReadOnlyList<IReadOnlyList<string>>> GetClipboardDropClaimsAsync(CancellationToken ct = default);

    /// <summary>
    /// 批量置 / 清 <c>clipMissing</c>，返回<b>真正改动</b>的行数（已经标着的 / 坏 JSON 的行都不算，
    /// 所以调用方可以用"要改的条数 − 返回条数"发现有一批行标不上去）。
    /// <para>置标记是<b>唯一</b>允许因文件缺失而写回这些行的动作；<b>清库与删行都不许反过来删文件</b>，
    /// 那些没人认领的文件只能数出来给用户看（决议 §3-Q6 第二类）。</para>
    /// </summary>
    Task<int> SetClipboardMissingFlagsAsync(
        IReadOnlyList<long> markMissing, IReadOnlyList<long> clearMissing, CancellationToken ct = default);

    /// <summary>
    /// 读取某一组件实例名下的全部本地条目（待办 + 随记），含隐藏/置顶/子标题/URI/描述/笔记与标签等用户状态。
    /// 以 <c>source_id</c> 前缀 <c>instanceId + "|"</c> 精确圈定本实例，无跨实例数量窗口（区别于
    /// <see cref="GetBySourceAsync"/> 的全局 limit 截断）。供快照忠实捕获使用。
    /// </summary>
    Task<IReadOnlyList<Item>> GetLocalItemsForInstanceAsync(string instanceId, CancellationToken ct = default);

    /// <summary>
    /// 单事务把某实例的本地条目整体替换为给定集合（快照忠实还原用）：先按前缀删除本实例既有条目
    /// （连带其 <c>item_tags</c> 级联），再逐条插入并保留隐藏/置顶/子标题/URI/描述/笔记，且按标签名重新挂接。
    /// 调用方负责给定唯一且已按目标实例编码的 <c>source_id</c>。全程原子，任何异常回滚不留下半套数据。
    /// </summary>
    Task ReplaceLocalItemsForInstanceAsync(string instanceId, IReadOnlyList<Item> items, CancellationToken ct = default);

    /// <summary>
    /// <b>一次事务里</b>给一批条目追加标签，返回真正发生变化的条目数。
    /// <para>
    /// 为什么要有这个方法：AI 批量整理一次要动几百条。用 <see cref="AddTagAsync"/> 逐条调的话，
    /// 一个条目两个标签就要开 2 次连接、起 2 个事务、把同一个条目的 search_text 重建 2 遍、
    /// 通知 DataChangeHub 2 次——"给 500 条打标签"从几秒变成几十秒。
    /// 这里把往返压成：<b>连接 1 次、每个条目最多重建一次索引、整批通知一次</b>。
    /// </para>
    /// <para>
    /// 语义与逐条调用一致：标签<b>只追加不替换</b>（用户手打过的不动）、已关联的跳过、
    /// 标签名大小写不敏感地复用同一行、每个发生变化的条目写一条「修改」活动。
    /// 一个条目都不需要变化时<b>不发任何写语句</b>（幂等重放不该留下活动流水）。
    /// </para>
    /// </summary>
    Task<int> TagItemsAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct = default);

    /// <summary>
    /// 与 <see cref="TagItemsAsync"/> 同一核心的"留档"出口：除了变动条目数，还把<b>这次真的新挂上的 (条目, 标签) 差集</b>
    /// 交回来。P-90「整批撤销这次整理」的撤销记录只信这一份差集——<b>应用前就挂着的同名标签不在里面</b>，
    /// 撤销时才摘得掉 AI 加的而保得住用户手打的。判据与 <see cref="TagItemsAsync"/> 同源（同一核心方法），
    /// ⛔ 在调用方再自己读一遍现状算差集——那是第二个事实源，与写入事务之间没有隔离。
    /// </summary>
    Task<TagItemsOutcome> TagItemsRecordedAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct = default);

    /// <summary>
    /// 自动打标引擎（片300·P-311）的写半边：<see cref="TagItemsAsync"/> 的<b>无活动</b>变体——
    /// 同一核心、同一幂等差集（只追加不替换、已关联跳过、NOCASE 复用标签行）、同一整批一次通知，
    /// 唯一差别是<b>不写活动流水</b>：几千条后台自动打标若各记一笔「修改」，500 条环形缓冲一口就被
    /// 刷穿（#51「后台 sync/upsert 不记活动事件」口径）。调用方只有 <c>StarAutoTagger</c>——
    /// 活动口径是调用方的<b>身份</b>而非选项，单独开门让签名把这件事说死，调用方就不可能选错。
    /// </summary>
    Task<int> ApplyAutoTagsAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct = default);

    /// <summary>
    /// 自动打标引擎的墓碑读面（片301·P-311 第二刀）：所有「引擎替它做过主」的条目 id 集合
    /// （auto_tag_tombstones 全表，v9）。引擎候选（零标签 star）拿它做减法——被自动打过、
    /// 标签又被清空的条目不再自动打回（用户删过就是表过态）。<b>只在引擎那一侧用</b>：
    /// 浏览页的「待整理」视图照常显示这些条目（手动整理入口不关）。
    /// </summary>
    Task<IReadOnlyCollection<long>> GetAutoTagTombstonesAsync(CancellationToken ct = default);

    /// <summary>
    /// 规则引擎（⑭·片329）add_tag 动作的写半边：<see cref="ApplyAutoTagsAsync"/> 的<b>免墓碑</b>变体——
    /// 同一核心、同一幂等差集、同一无活动整批（#51），唯一差别是<b>不记 auto_tag_tombstones</b>：
    /// 墓碑是「启发式引擎替用户做主」的台账（AutoTagger 打的是它自己判的标签）；规则命中是
    /// <b>用户显式配置的意图表达</b>——用户写了「star&gt;500 打 rag」，挂上 rag 就是照办，
    /// 不是引擎自作主张，墓碑不适用（防重由 rule_runs 的「同一 (rule,item) 只触发一次」拦）。
    /// 单独开门照 <see cref="ApplyAutoTagsAsync"/> 先例：调用方身份由签名说死。
    /// </summary>
    Task<int> ApplyRuleTagsAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct = default);

    /// <summary>
    /// <b>一次事务里</b>摘掉一批条目身上列名的标签挂接，返回真正发生变化的条目数（P-90 撤销路径的写半边，
    /// 形状镜像 <see cref="TagItemsAsync"/>：连接 1 次、每条目最多重建一次索引、整批通知一次）。
    /// <para>
    /// 只摘<b>列出来的挂接</b>：条目身上没列到的标签原样保留——撤销 AI 整理不许顺手把用户自己挂的也摘了。
    /// 列到的挂接已经不在（用户事后手删过、或条目已删）就跳过，<b>不抛</b>：撤销面对的是"应用之后库又动过"的常态。
    /// 全批没有任何可摘的东西时<b>不发任何写语句</b>（幂等重放不留在活动流里的足迹）。
    /// </para>
    /// </summary>
    Task<int> UntagItemsAsync(IReadOnlyList<ItemTagAssignment> removals, CancellationToken ct = default);

    /// <summary>
    /// 取"还没有任何标签"的条目，按浏览页同一套最近优先顺序，最多 <paramref name="limit"/> 条。
    /// <para>
    /// <b>这个条件只能在 SQL 里判</b>：先取一批再看有没有标签，取的那一批是有窗口的——
    /// 库里最近几千条都打了标签时，早期那些没标签的条目根本进不了窗口，
    /// 于是界面会说"没有待整理的条目"，而实际上还有几百条。少报的这类错比报错更难发现。
    /// </para>
    /// <para>返回的条目 <see cref="Item.Tags"/> 恒为空（这就是筛选条件本身），
    /// 因此不跑每行一次的 GROUP_CONCAT 子查询。</para>
    /// </summary>
    Task<IReadOnlyList<Item>> GetUntaggedAsync(IReadOnlyList<ItemType> types, int limit, CancellationToken ct = default);

    /// <summary>
    /// 规则引擎（⑭·片329）的候选面：在册可见条目（<c>hidden=0 AND stale=0</c>）完整 <see cref="Item"/>、
    /// 最多 <paramref name="limit"/> 条。<b>失联行不在规则的作用域里</b>——stale 归巡检/体检的处置面管，
    /// 规则对着一条已失联的行打标签、建待办，是把「还在收着」说成「还在用着」；隐藏行同理
    /// （用户藏了就是不想让任何自动化碰它）。完整形状（含 extra_json 与标签）一次读回：
    /// 评估字段与执行动作共用一份，规则引擎不再回库二次读。
    /// </summary>
    Task<IReadOnlyList<Item>> GetRuleScopeItemsAsync(int limit, CancellationToken ct = default);

    /// <summary>
    /// 把某个条目的标签集合<b>整体设成</b> <paramref name="desired"/>（差集写入），一次连接、一次事务、一次通知。
    /// <para>
    /// 为什么要有这个方法：标签编辑器是"改一次标签、库里跑好几趟"最典型的地方——
    /// 逐条 <c>AddTagAsync</c>/<c>RemoveTagAsync</c> 时每个标签各开一次库、各重建一次 search_text、
    /// 各通知一次组件；加五个删三个就是十六次往返，而其中每次"重建索引"用的都是半成品状态。
    /// 中间态本身还是个正确性问题：<b>search_text 会被按最终的标签集重建一次才对</b>。
    /// </para>
    /// <para>没有净变化时不写不通知不记活动（原样保存不该在时间线里留下"我改过"）。</para>
    /// </summary>
    Task<TagEditResult> SetItemTagsAsync(long itemId, IReadOnlyList<string> desired, CancellationToken ct = default);

    /// <summary>
    /// 记下「这一条刚被用户打开」（<c>items.last_opened_at</c>＝<paramref name="openedAtUnix"/>）——
    /// ⑥「被遗忘的 star」的埋点写面（片368·P-325），唯一调用方＝条目卡打开路径。
    /// <para>只刷这一列：<b>不碰 <c>updated_at</c></b>（「内容变过」与「被看过」是两件事——upsert 的
    /// conflict 臂整行重写时把 updated_at 当合并 freshness 用，打开不该搅进去），<b>不发
    /// <c>DataChangeHub</c></b>（这颗列只喂排序档，没有组件订阅它的变化），<b>不记活动</b>
    /// （打开不是条目的增删改——#51 口径）。行不存在（刚被同步删掉）时静默零行，不是错。</para>
    /// </summary>
    Task TouchOpenedAsync(long id, long openedAtUnix, CancellationToken ct = default);

    /// <summary>
    /// 读「被遗忘的 star」候选清单（⑱・片376·P-330「今日 star 摘要」组件的数据面）：
    /// 全库 <c>githubstar</c> 行按 forgotten 序排——<b>从未打开（NULL 归 0）最前、最久未打开次之</b>，
    /// 同刻按 updated_at 久者优先，口径与浏览模式 <c>forgotten</c> 档逐字一致（两腿同档必须同序）。
    /// <para>每行同时带出 <c>last_opened_at</c>（<see cref="Item"/> 不水合这一列——它此前是纯排序列）：
    /// 「上次打开多久了」那句证据行要现值；NULL＝从未打开，调用方自己说那句话。</para>
    /// <para>隐藏行不在候选里（用户藏了就是不想被翻牌，口径同规则作用域 <see cref="GetRuleScopeItemsAsync"/>）。
    /// 失联行<b>在</b>候选里——「翻一颗被遗忘的」本来就该翻到失联的（巡检分型在卡上自己说）。</para>
    /// </summary>
    Task<IReadOnlyList<ForgottenStar>> GetForgottenStarsAsync(CancellationToken ct = default);

    /// <summary>
    /// 写条目的生命周期标注（<c>items.lifecycle</c>＝<paramref name="lifecycle"/>）——㉚「生命周期
    /// 状态机」的写面（片371·P-327），唯一调用方＝条目卡菜单「标记为」。
    /// <para>值域白名单 <see cref="LifecycleState.All"/> 四值（studied/using/archived/dropped）在写面
    /// 收口：白名单外或 <c>null</c> 一律清 NULL＝回到「未设」（缺省即全新——清标注就是清标注，
    /// 不留残余态）。<b>不碰 <c>updated_at</c></b>（口径同 <see cref="TouchOpenedAsync"/>）、
    /// <b>不发 <c>DataChangeHub</c></b>（刷新由调用方的 UI 动作自己带）、<b>不记活动</b>在写面
    /// （ItemModify 由调用路径记——仓储只管状态，事件归交互路径，口径同 hidden/pinned）。
    /// 回传行是否真被改到（口径同 <see cref="SetPinnedAsync"/>／P-40：行刚被同步删掉＝false，
    /// 调用方据此别给假反馈）。</para>
    /// </summary>
    Task<bool> SetLifecycleAsync(long id, string? lifecycle, CancellationToken ct = default);

    /// <summary>
    /// 按给定顺序把 <c>order</c> 写回这批本地条目（待办/随记的拖动排序），返回真正改了写法的条目数。
    /// <para>
    /// 一次连接、一次事务，<b>每条只更新 extra_json 与 updated_at 两列</b>。
    /// 之前是逐条 <c>UpsertLocalItemAsync</c>：拖一次 20 条的待办要开 20 次库，
    /// 而且每次都按整行重写并<strong>重建一次全文索引</strong>——顺序根本不在 search_text 里，
    /// 那 20 次索引重建是纯粹的浪费，还顺手把"整行覆盖"的风险带进一个只该改一个数字的动作。
    /// </para>
    /// <para>顺序与现状一致的条目<b>不写</b>；整批都没变时不发任何写语句、不通知。</para>
    /// </summary>
    Task<int> ReorderLocalItemsAsync(IReadOnlyList<long> orderedIds, CancellationToken ct = default);

    /// <summary>
    /// <b>一次事务</b>登记多条实时源虚拟条目（一次拖入 N 个文件），返回真正拿到 Id 的条数。
    /// 逐条 <see cref="RecordItemAsync"/> 的形状是"每项一趟往返"的典型：N 个文件就是 N 次开库
    /// （每次还要跑三遍 PRAGMA）、N 个事务、N 次组件通知。
    /// </summary>
    /// <remarks>
    /// 语义与逐条调用完全一致：缺 <c>Source</c>/<c>SourceId</c> 业务键的<b>不写</b>、
    /// 同一 <c>(source, source_id)</c> 幂等合并、保留既有 hidden/pinned/notes、按最终内容重建 search_text。
    /// 差别在于<b>整批要么全记要么全不记</b>（一个拖放动作是一个动作），
    /// 且整批都没键时连库都不开。
    /// 同一批里出现两次的路径<b>只登记一次</b>，所以返回值是"登记了几条"而不是"收了几项"。
    /// </remarks>
    Task<int> RecordItemsAsync(IReadOnlyList<Item> items, CancellationToken ct = default);

    /// <summary>
    /// <b>一次连接</b>写入一批活动事件，环形缓冲口径与单条 <see cref="LogActivityAsync"/> 相同（只留最近 500 条）。
    /// 空集合不开库。
    /// </summary>

    /// <summary>
    /// 按 id 取回<b>一条</b>本地条目（待办/随记组件每次编辑都要先拿到它）。
    /// <para>
    /// 为什么不用 <see cref="GetBySourceAsync"/> 再在内存里筛：那个调用会把该类型的全部本地条目
    /// （默认上限 1000，每条还带一次标签 <c>GROUP_CONCAT</c>）读回来，只为了用其中一行——
    /// 用户有 300 条待办时，勾一次框就要物化 300 行。
    /// </para>
    /// <para><c>source='local'</c> 与 <paramref name="type"/> 一律<b>在 SQL 里限定</b>：
    /// 拿着一个来自别处的 id（书签 / Star / 剪贴板）来改，这里必须回 null，
    /// 否则组件就能把整行 <c>extra_json</c> 写到别人的记录上。<b>隐藏的行照样取得到</b>
    /// （撤销与删除要能作用在自己刚操作过的那一行上，隐藏不是"不许改"的信号）。</para>
    /// </summary>
    Task<Item?> GetLocalItemAsync(long id, ItemType type, CancellationToken ct = default);

    /// <summary>
    /// 删掉一条本地条目，并在<b>同一连接同一事务</b>里（可选）记一笔活动，返回被删掉的那一行（供撤销用）；
    /// 没删到就返回 null，此时<b>活动也不记</b>。
    /// <para>作用域与 <see cref="GetLocalItemAsync"/> 同样在 SQL 里限定，故一次删除既不用先把整表读回来找那一行，
    /// 也不可能删到别处的记录。</para>
    /// <para>删除与活动同事务：否则中途出点问题就是「条目没了、时间线里却找不到这一笔」——
    /// 而时间线正是用户回头查自己改动时唯一能看的证据。</para>
    /// </summary>
    Task<Item?> DeleteLocalItemAsync(long id, ItemType type, ActivityKind? activity = null, CancellationToken ct = default);

    /// <summary>
    /// 列出"当前确实有本地条目（待办/随记）"的组件实例 id（去重、按 Ordinal 排序）。
    /// <b>一次连接、只读 <c>source_id</c> 一列</b>（不跑每行一次的标签 <c>GROUP_CONCAT</c>），
    /// 实例归属一律交给 <c>LocalItemState.DecodeInstanceId</c> 解——<b>编码规则只有一份，
    /// 这里不再另写一套 SQL 字符串切割</b>（否则改了编码，这条就会安静地漏人）。
    /// <para>用途：快照要为每个实例捕获/还原本地条目，而十几个实例里通常只有两三台真的有内容；
    /// 逐个实例各开一次库去"确认它是空的"，代价全花在空集上。</para>
    /// </summary>
    Task<IReadOnlyList<string>> GetInstancesWithLocalItemsAsync(CancellationToken ct = default);
    Task LogActivitiesAsync(IReadOnlyList<ActivityDraft> events, CancellationToken ct = default);
}

/// <summary>"往活动流记这一笔"。<see cref="IItemRepository.LogActivitiesAsync"/> 的入参。</summary>
public sealed record ActivityDraft(ActivityKind Kind, string? ItemKey, string Title, string? Uri);

/// <summary>一次标签编辑的结果。<b>把"有没有变"回报清楚，界面才知道要不要刷新</b>。</summary>
public sealed record TagEditResult(bool Changed, int Added, int Removed, IReadOnlyList<string> FinalTags)
{
    public static readonly TagEditResult Unchanged = new(false, 0, 0, Array.Empty<string>());
}

/// <summary>"给这个条目追加这些标签"。<see cref="IItemRepository.TagItemsAsync"/> 的入参。</summary>
public sealed record ItemTagAssignment(long ItemId, IReadOnlyList<string> Tags);

/// <summary>
/// 「被遗忘的 star」候选清单的一行（⑱・片376·P-330）：<see cref="IItemRepository.GetForgottenStarsAsync"/> 的返回元素。
/// <see cref="LastOpenedAt"/> 是 <c>items.last_opened_at</c> 的原值——<see cref="Item"/> 不水合那一列
/// （它此前只当排序键用），「上次打开」那句证据行要现值；null＝从未打开。
/// </summary>
public sealed record ForgottenStar(Item Item, long? LastOpenedAt);

/// <summary>批量打标签（留档出口）的结果：变动条目数＋这次<b>真的新挂上</b>的差集。
/// <see cref="IItemRepository.TagItemsRecordedAsync"/> 的返回值。</summary>
public sealed record TagItemsOutcome(int ChangedItems, IReadOnlyList<ItemTagAssignment> Additions);

/// <summary>浏览过滤器（非搜索模式）。</summary>
public sealed class BrowseFilter
{
    public string? TypeFilter { get; init; }
    public string Sort { get; init; } = "recent";
    public bool IncludeHidden { get; init; }
    public IReadOnlyList<string>? TagFilters { get; init; }
    public int Limit { get; init; } = 500;

    /// <summary>语言筛选（extra_json.Language）。null/空表示不过滤。主界面语言下拉直选后仅显示匹配 star 条目。</summary>
    public string? Language { get; init; }

    /// <summary>健康过滤（items.health，片353·P-309 第三刀：主界面健康下拉直选）。null 表示不过滤；
    /// 语义＝「按巡检分型筛选 star」，SQL 侧带 type 闸门（同 <see cref="Language"/> 那条的理由——
    /// 「全部来源」视图下选一档＝只看该档的 star，而不是把非 star 行也卷进来）。</summary>
    public StarHealth? HealthFilter { get; init; }

    /// <summary>生命周期过滤（items.lifecycle，片372·P-327 第二刀：主界面生命周期下拉直选）。
    /// null 表示不过滤；<see cref="LifecycleState"/> 四值之一＝只看该档；
    /// <see cref="LifecycleState.Unlabeled"/> 哨兵＝只看未标注（IS NULL）。
    /// ⛔ type 闸门（与 <see cref="Language"/>/<see cref="HealthFilter"/> 不同）：lifecycle
    /// 面向所有真入库条目（片371 裁决——本地文件/书签同样可标），「全部来源」视图下选一档
    /// ＝只看该档的全部条目，而非 star 专属维度。</summary>
    public string? Lifecycle { get; init; }
}
