#nullable enable
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StarMark.Abstractions.Backup;

/// <summary>
/// 用户不可重建的元数据。条目本体（书签/Star/文件）可重新同步，但这几项不行：
/// 用户手写的笔记、隐藏状态、置顶状态、生命周期标注。
/// </summary>
/// <remarks>
/// 以 <c>(Source, SourceId)</c> 为键而非自增 <c>Item.Id</c>——恢复后行 id 会变，
/// 用 id 关联会让整份用户元数据挂到错误的条目上。
/// <para><c>Lifecycle</c>（片371·P-327 ㉚）带默认 <c>null</c>＝旧备份档缺字段反序列化落 null
/// ＝未设，天然兼容；旧版二进制读新备份多出的属性按未知字段忽略，双向不炸。</para>
/// </remarks>
public sealed record UserStateRecord(string Source, string SourceId, bool Hidden, bool Pinned, string? Notes, string? Lifecycle = null);

/// <summary>标签定义（不含自增 id，理由同上）。</summary>
public sealed record TagRecord(string Name, string? Color, string? ExtraJson);

/// <summary>条目—标签关联，以 <c>(Source, SourceId, TagName)</c> 表达。</summary>
public sealed record ItemTagLink(string Source, string SourceId, string TagName);

/// <summary>
/// 一条挂回条目的摘抄（片388·P-336 ㉗ 余刀「摘抄进备份包」）：item_excerpts 的一行以
/// <c>(Source, SourceId)</c> 表达——行 id 与条目 id 跨机都不保真（<c>BackupRepository</c> 类注的约定），
/// 挂哪颗条目由业务键说。
/// <para><c>CreatedAt</c> 保留挂上那一刻：条目重挂后新行 id 按载荷序重建，挂抄时刻是那份清单里
/// 唯一不随导入漂的「它是什么时候抄的」。</para>
/// </summary>
public sealed record ExcerptRecord(string Source, string SourceId, string Content, long CreatedAt);

/// <summary>
/// 一条版本锚定笔记（片389·P-329 ㉙ 余刀「版本笔记进备份包」）：release_notes 的一行以
/// <c>(Source, SourceId, Tag)</c> 表达——行挂哪颗条目由业务键说（跨机行 id 不保真，
/// <c>BackupRepository</c> 类注的约定），锚是 tag 字符串（与表同口径：tag 与基线同源但两表互不引用）。
/// <para><c>UpdatedAt</c> 保留最近一次钉/改的时刻：Merge 的冲突裁决靠它——<b>较新者胜</b>
/// （旧备份不盖本地后来的手写）。</para>
/// </summary>
public sealed record ReleaseNoteRecord(string Source, string SourceId, string Tag, string Note, long UpdatedAt);

/// <summary>
/// 一条挂回条目的 issue/PR/discussion 收藏（片394·P-317 ㉘ 余刀「issue 收藏进备份包」）：issue_bookmarks
/// 的一行以 <c>(Source, SourceId, Kind, Number)</c> 表达——行挂哪颗条目由业务键说（跨机行 id 不保真，
/// <c>BackupRepository</c> 类注的约定），<c>Kind</c> 是存库短名（<see cref="IssueBookmarkKinds"/> 的
/// 'issue'/'pr'/'discussion'——与表同口径，不从回执猜改判）。
/// <para><c>CollectedAt</c> 保留首收那一刻：首见语义跨机存续（重复收藏不刷身世是表的口径，
/// 备份恢复不改变它）。Merge 的冲突裁决＝<b>本地已在挡下</b>——收藏的现况刷新要新鲜数据
/// （引擎的幂等刷新走 live API），备份是冻结快照，快照不刷现况；要刷新走「再收一次」。</para>
/// </summary>
public sealed record IssueBookmarkRecord(
    string Source, string SourceId, string Kind, long Number,
    string Url, string Title, string State, string? Author, long CollectedAt);

/// <summary>
/// 一条 gist 收藏（片394·P-318 余刀「gist 收藏进备份包」）：gist_bookmarks 的一行。
/// gist 是顶层实体（无 repo 宿主可挂），<c>GistId</c> 单列就是全部身份——没有 (Source, SourceId)
/// 那层挂靠，行自身即是业务键。
/// <para><c>FileNames</c> 是 file_names 列的 JSON 数组解析形（序列化住在 Data 层写入者身边，
/// 载荷里交类型化的名字表）。Merge 的冲突裁决＝<b>本地已在挡下</b>（同 issue 收藏：快照不刷现况）。</para>
/// </summary>
public sealed record GistBookmarkRecord(
    string GistId, string Url, string? Description, string? Owner, bool IsPublic,
    List<string> FileNames, long? UpdatedAt, long CollectedAt);

/// <summary>
/// 一轮挂回条目的问答（片396·P-337 ㉜ 余刀「问答历史进备份包」）：ai_chat_turns 的一行以
/// <c>(Source, SourceId)</c> 表达——行 id 与条目 id 跨机都不保真（<c>BackupRepository</c> 类注的约定），
/// 挂哪颗条目由业务键说。<c>Question/Answer</c> 是成了的那轮原文两半（失败轮不落库，载荷里
/// 自然也没有它）；<c>CreatedAt</c> 保留落轮那一刻——它与两半原文一起构成「同一轮」的完整身份，
/// 也是重跑幂等的挡下判据（<see cref="IBackupRepository.ImportAiChatTurnsAsync"/>）。
/// <para>载荷序＝条目业务键＋行 id 升序：行 id 不随包走，但<b>相对序</b>保得住——导入按载荷序
/// 逐行落库，新的自增 id 按同一顺序发放，回放序（id 升序＝时间序）跨机不乱。</para>
/// <para>冲突裁决＝<b>本地已在挡下</b>：问答历史是用户研究记录（非可再生物），本地已有的同轮
/// 原样留下——重跑同一份备份不翻倍，本地备份之后新问的轮不会被旧快照挤掉。</para>
/// </summary>
public sealed record AiChatTurnRecord(string Source, string SourceId, string Question, string Answer, long CreatedAt);

/// <summary>
/// 一条条目画板挂联（片398·P-336 ㉗ 余刀「item_boards 进备份包」）：item_boards 的一行以
/// <c>(Source, SourceId)</c> 表达挂哪颗条目（跨机行 id 与条目 id 都不保真，
/// <c>BackupRepository</c> 类注的约定）；<c>SceneId</c> 是板 id——同时就是板档档名与板那颗
/// items 行的 Title，它<b>自己就是业务键</b>，跨机不漂。
/// <para><c>CreatedAt</c> 保留挂上那一刻：挂联时刻跨机存续（与摘抄/落轮时刻同款）。
/// 它<b>不参与</b>挡下判据——挂联的身份是双键（条目＋板，表自己的 UNIQUE 口径），
/// 本地已挂的照留本地那一刻（<see cref="IBackupRepository.ImportItemBoardsAsync"/>）。</para>
/// <para>板档本体不在这张表上：它走包里的 boards 文件族（<c>PlanBoardScenes</c> 片146）。
/// 这张表只管「哪块板跟着哪颗条目」那本账——板档与账各走各的节，缺了板档的行读侧
/// 照实说「盘上没有这块板」，只给解除不给打开（片397 的面口径）。</para>
/// </summary>
public sealed record ItemBoardRecord(string Source, string SourceId, string SceneId, long CreatedAt);

/// <summary>恢复策略。</summary>
public enum RestoreMode
{
    /// <summary>
    /// 合并（默认）：Upsert 条目并覆盖用户元数据，<b>不删除</b>备份中不存在的现有条目。
    /// 幂等、可重复执行，适合「找回丢失的笔记/标签」这一真实场景。
    /// </summary>
    Merge = 0,

    /// <summary>
    /// 覆盖：先清空 items 与标签关联，再导入。精确还原到备份时刻，但会丢掉备份之后新增的条目。
    /// 执行前同样强制落快照，可回滚。
    /// </summary>
    Replace = 1,
}

/// <summary>
/// 备份专用仓储。与 <see cref="IItemRepository"/> 分开，避免为一次性能力污染主接口。
/// </summary>
public interface IBackupRepository
{
    Task<IReadOnlyList<Item>> ExportItemsAsync(CancellationToken ct);
    Task<IReadOnlyList<UserStateRecord>> ExportUserStateAsync(CancellationToken ct);
    Task<IReadOnlyList<TagRecord>> ExportTagsAsync(CancellationToken ct);
    Task<IReadOnlyList<ItemTagLink>> ExportItemTagLinksAsync(CancellationToken ct);

    /// <summary>Upsert 条目（按 source+source_id）。会重算 search_text，CJK 展开自动生效。</summary>
    Task ImportItemsAsync(IReadOnlyList<Item> items, CancellationToken ct);

    /// <summary>按 (source, source_id) 覆盖 hidden / pinned / notes。回传 UPDATE 实际命中数——小于提供数＝备份里的键没对上任何条目（P-9）。</summary>
    Task<long> ImportUserStateAsync(IReadOnlyList<UserStateRecord> states, CancellationToken ct);

    /// <summary>写入标签定义（已存在则保留，仅补缺失项）。</summary>
    Task ImportTagsAsync(IReadOnlyList<TagRecord> tags, CancellationToken ct);

    /// <summary>重建条目—标签关联。Merge 模式为「追加」，Replace 模式需先调 ClearItemTagLinksAsync。回传「对上了」的关联数——含关联已在的（幂等重跑不算失配）；小于提供数＝有条目/标签没对上（P-9）。</summary>
    Task<long> ImportItemTagLinksAsync(IReadOnlyList<ItemTagLink> links, CancellationToken ct);

    /// <summary>
    /// 导出条目挂着的摘抄（片388·P-336 ㉗ 余刀「摘抄进备份包」）。只带活条目的行：
    /// 孤儿行（条目已删）JOIN 不上就没行——「主人不跟着走就别带」与 README 快照认领同一口径。
    /// </summary>
    Task<IReadOnlyList<ExcerptRecord>> ExportExcerptsAsync(CancellationToken ct);

    /// <summary>
    /// 把摘抄挂回条目（按 (source, source_id) 匹配；同条目同正文由 NOT EXISTS 幂等挡下——
    /// 重复拦截是摘抄面的判据，这里只管挂）。回传「对上了」的条数——含幂等挡下的
    /// （同一份备份 Merge 重跑是文档口径的常规操作）；小于提供数＝有摘抄没对上任何条目（P-9）。
    /// </summary>
    Task<long> ImportExcerptsAsync(IReadOnlyList<ExcerptRecord> excerpts, CancellationToken ct);

    /// <summary>清空全部摘抄（Replace 模式）。item_excerpts 无外键——<see cref="ClearItemsAsync"/> 不级联清它，不显式清就给精确还原留孤儿行。</summary>
    Task ClearItemExcerptsAsync(CancellationToken ct);

    /// <summary>
    /// 导出条目钉着的版本锚定笔记（片389·P-329 ㉙ 余刀）。只带活条目的行：
    /// 孤儿行（条目已删）JOIN 不上就没行——「主人不跟着走就别带」与摘抄/README 快照认领同一口径。
    /// </summary>
    Task<IReadOnlyList<ReleaseNoteRecord>> ExportReleaseNotesAsync(CancellationToken ct);

    /// <summary>
    /// 把版本笔记挂回条目（按 (source, source_id, tag) 匹配）。冲突裁决＝<b>较新者胜</b>：
    /// 备份的 <c>UpdatedAt</c> 比本地新才覆盖（重跑同一份备份幂等不抖动；旧备份不盖本地后来的手写）。
    /// 回传「对上了」的条数——含被本地较新笔记挡下的；小于提供数＝有笔记没对上任何条目（P-9）。
    /// </summary>
    Task<long> ImportReleaseNotesAsync(IReadOnlyList<ReleaseNoteRecord> notes, CancellationToken ct);

    /// <summary>清空全部版本笔记（Replace 模式）。release_notes 无外键——<see cref="ClearItemsAsync"/> 不级联清它，不显式清就给精确还原留孤儿行。</summary>
    Task ClearReleaseNotesAsync(CancellationToken ct);

    /// <summary>
    /// 导出条目挂着的 issue/PR/discussion 收藏（片394·P-317 ㉘ 余刀「issue 收藏进备份包」）。只带活条目的行：
    /// 孤儿行（条目已删）JOIN 不上就没行——「主人不跟着走就别带」与摘抄/版本笔记认领同一口径。
    /// </summary>
    Task<IReadOnlyList<IssueBookmarkRecord>> ExportIssueBookmarksAsync(CancellationToken ct);

    /// <summary>
    /// 把 issue 收藏挂回条目（按 (source, source_id, kind, number) 匹配）。冲突裁决＝<b>本地已在挡下</b>：
    /// 收藏的现况刷新要新鲜数据（引擎的幂等刷新走 live API），备份是冻结快照、快照不刷现况——
    /// 本地已有的同键收藏不动，要刷新走「再收一次」（幂等刷新既有语义）。
    /// 回传「对上了」的条数——含挡下的（同一份备份 Merge 重跑是文档口径的常规操作）；
    /// 小于提供数＝有收藏没对上任何条目（P-9）。
    /// </summary>
    Task<long> ImportIssueBookmarksAsync(IReadOnlyList<IssueBookmarkRecord> bookmarks, CancellationToken ct);

    /// <summary>清空全部 issue 收藏（Replace 模式）。issue_bookmarks 无外键——<see cref="ClearItemsAsync"/> 不级联清它，不显式清就给精确还原留孤儿行。</summary>
    Task ClearIssueBookmarksAsync(CancellationToken ct);

    /// <summary>
    /// 导出全部 gist 收藏（片394·P-318 余刀「gist 收藏进备份包」）。gist 是顶层实体——
    /// 没有「主人跟着走」那一层，全表即载荷（孤儿概念在这张表上不存在）。
    /// </summary>
    Task<IReadOnlyList<GistBookmarkRecord>> ExportGistBookmarksAsync(CancellationToken ct);

    /// <summary>
    /// 把 gist 收藏落回库（按 gist_id 匹配）。冲突裁决＝<b>本地已在挡下</b>（同 issue 收藏：
    /// 快照不刷现况，要刷新走「再收一次」）。回传「对上了」的条数——含挡下的；
    /// 小于提供数＝有收藏没能落库（P-9）。
    /// </summary>
    Task<long> ImportGistBookmarksAsync(IReadOnlyList<GistBookmarkRecord> bookmarks, CancellationToken ct);

    /// <summary>清空全部 gist 收藏（Replace 模式）。Replace＝精确还原：不清的话备份之后新收的 gist 在「还原到备份时刻」之后仍留在库里。</summary>
    Task ClearGistBookmarksAsync(CancellationToken ct);

    /// <summary>
    /// 导出条目挂着的问答历史（片396·P-337 ㉜ 余刀「问答历史进备份包」）。只带活条目的行：
    /// 孤儿行（条目已删）JOIN 不上就没行——「主人不跟着走就别带」与摘抄/issue 收藏认领同一口径。
    /// </summary>
    Task<IReadOnlyList<AiChatTurnRecord>> ExportAiChatTurnsAsync(CancellationToken ct);

    /// <summary>
    /// 把问答历史挂回条目（按 (source, source_id) 匹配条目；同条目同问同答同落轮时刻由
    /// NOT EXISTS 幂等挡下）。冲突裁决＝<b>本地已在挡下</b>：问答历史是用户研究记录（非可再生物），
    /// 本地已有的同轮原样留下——重跑同一份备份不翻倍，备份之后本地新问的轮不被旧快照挤掉。
    /// 回传「对上了」的条数——含挡下的（同一份备份 Merge 重跑是文档口径的常规操作）；
    /// 小于提供数＝有轮没对上任何条目（P-9）。
    /// </summary>
    Task<long> ImportAiChatTurnsAsync(IReadOnlyList<AiChatTurnRecord> turns, CancellationToken ct);

    /// <summary>清空全部问答历史（Replace 模式）。ai_chat_turns 无外键——<see cref="ClearItemsAsync"/> 不级联清它，不显式清就给精确还原留孤儿行。</summary>
    Task ClearAiChatTurnsAsync(CancellationToken ct);

    /// <summary>
    /// 导出条目挂着的画板挂联（片398·P-336 ㉗ 余刀「item_boards 进备份包」）。只带活条目的行：
    /// 孤儿行（条目已删）JOIN 不上就没行——「主人不跟着走就别带」与摘抄/问答历史认领同一口径。
    /// </summary>
    Task<IReadOnlyList<ItemBoardRecord>> ExportItemBoardsAsync(CancellationToken ct);

    /// <summary>
    /// 把画板挂联挂回条目（按 (source, source_id) 匹配条目；同条目同板由 NOT EXISTS 幂等挡下——
    /// 挡下键是<b>双键</b>（条目＋scene_id，表自己的 UNIQUE 口径），created_at 不参与：本地已挂的
    /// 照留本地那一刻）。冲突裁决＝<b>本地已在挡下</b>：挂联是用户的归属记录（非可再生物），
    /// 重跑同一份备份不翻倍，备份之后本地新挂的不被旧快照挤掉。
    /// 回传「对上了」的条数——含挡下的（同一份备份 Merge 重跑是文档口径的常规操作）；
    /// 小于提供数＝有挂联没对上任何条目（P-9）。
    /// </summary>
    Task<long> ImportItemBoardsAsync(IReadOnlyList<ItemBoardRecord> boards, CancellationToken ct);

    /// <summary>清空全部画板挂联（Replace 模式）。item_boards 无外键——<see cref="ClearItemsAsync"/> 不级联清它，不显式清就给精确还原留孤儿行。</summary>
    Task ClearItemBoardsAsync(CancellationToken ct);

    /// <summary>
    /// 还原收尾：全表重算 <c>search_text</c> 并对 FTS5 rebuild。既把标签名补进带标签行的全文索引
    /// （按标签词检索依赖它，否则还原后失灵），又把 <see cref="ImportUserStateAsync"/> 裸 UPDATE
    /// 改动的 notes 重算进索引（否则未打标签行的还原笔记搜不到）。必须在所有导入落库后调用一次。
    /// </summary>
    Task ReindexAllSearchTextAsync(CancellationToken ct);

    /// <summary>清空全部条目（Replace 模式）。FTS 由 items_ad_fts 触发器同步清理。</summary>
    Task ClearItemsAsync(CancellationToken ct);

    /// <summary>清空全部条目—标签关联（Replace 模式）。</summary>
    Task ClearItemTagLinksAsync(CancellationToken ct);
}
