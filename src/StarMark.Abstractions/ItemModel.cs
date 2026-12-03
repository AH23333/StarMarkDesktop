#nullable enable
using System.Text.Json.Serialization;

namespace StarMark.Abstractions;

/// <summary>
/// 条目类型。对应原 StarMark 浏览器扩展中的 <c>Source</c>，桌面端扩展为四类。
/// <para>
/// <b>持久化契约：只能追加、不得重排或改值。</b>SQLite <c>items.type</c> 按 <c>ToString()</c>
/// 名字存（重排安全），但备份 JSON 的 <c>Item.Type</c> 经 <c>System.Text.Json</c> 按<b>底层整数</b>存
/// （全仓无 <c>JsonStringEnumConverter</c>）。故此处显式钉死序号：中途插值会让既有备份的
/// <c>"type"</c> 整数静默重映射到别的成员（且备份校验和只重算已解析载荷、查不出），必须保持
/// File=0…Note=5 恒定。
/// </para>
/// </summary>
public enum ItemType
{
    File = 0,
    Bookmark = 1,
    GitHubStar = 2,
    Clipboard = 3,
    /// <summary>本地待办（不入任何外部源，统一条目模型下的本地内容）。</summary>
    Todo = 4,
    /// <summary>本地随记（不入任何外部源，统一条目模型下的本地内容）。</summary>
    Note = 5,
    /// <summary>
    /// 一块画板（excalidraw 那颗场景档）。与 <see cref="Note"/> 同族＝本机内容、⛔ 来自任何外部源，
    /// 但它的身分⛔ 「本库的一行」而<b>盘上那颗档</b>：这一行是那颗档的<b>索引件</b>（Phase C 片146＝
    /// 集成矩阵「场景 → 可检索」那一行）。
    /// </summary>
    Board = 6,
    /// <summary>
    /// 「曾 star」纪念条目（片358·P-309 第五刀·软删除㉞）：GitHub 侧已取消星/已删除的失联 Star 行
    /// 经设置页巡检卡「留作纪念」从 <see cref="GitHubStar"/> <b>翻转类型</b>而来——行一根毫毛不动
    /// （笔记/标签/活动全保留），只换这一位。<b>对账口径单列靠的就是类型这一位</b>：全仓 star 作用域
    /// SQL（对账/巡检/健康计数/统计/规则/release 观察）全带 <c>type='githubstar'</c>，类型一换全部
    /// 自动出域，零 SQL 清扫——这正是选类型翻转而非新列的理由（新列要把全仓每颗 star 作用域补一遍
    /// 排除，漏一颗就是纪念条目混进对账）。⛔ 手动创建；用户哪天重新 star，同一轮同步的 UpsertOne
    /// conflict 臂（<c>type = excluded.type</c>）把类型翻回、对账 CASE 清 stale、下一拍巡检在册分型
    /// 刷 Alive/Archived——复活全链零新代码。
    /// </summary>
    StarMemorial = 7,
}

/// <summary>条目来源标识。每个来源对应一个 IItemSource 实现。</summary>
public static class ItemSources
{
    public const string FileSystem = "filesystem";
    public const string Chrome = "chrome";
    public const string Firefox = "firefox";
    public const string Edge = "edge";
    public const string GitHub = "github";
    public const string Ditto = "ditto";
    /// <summary>内置剪贴板历史（本机采集，不来自任何外部源，永不参与来源同步）。</summary>
    public const string Clipboard = "clipboard";
    /// <summary>本地内容来源（待办/随记）。不入任何 IItemSource，永不参与同步。</summary>
    public const string Local = "local";
    /// <summary>
    /// 画板（Phase C 片146＝集成矩阵「场景 → 可检索」那一行）。与 <see cref="Clipboard"/>／
    /// <see cref="Local"/> 同族：⛔ 是任何 <c>IItemSource</c>、永不参与来源同步——那颗板的正身是盘上
    /// <c>boards\&lt;id&gt;.excalidraw</c>，这一行只是它的<b>索引件</b>（随时能由那颗档重算，
    /// 所以它进不了备份里"不可重建"那一族）。
    /// </summary>
    public const string Board = "board";
    /// <summary>
    /// GitHub 热榜候选（外部数据，<b>默认不入库</b>）。它不是 IItemSource，也不写 items 表：
    /// 界面用它作"这一行来自热榜"的标记，所有会写主库的动作都必须对它关闭。
    /// </summary>
    public const string Trending = "trending";
    /// <summary>
    /// RSS 源里的候选条目（外部数据，<b>默认不入库</b>，D4 口径）。与 <see cref="Trending"/> 同族：
    /// 不写 items 表，界面用它作"这一行来自订阅源"的标记，所有会写主库的动作（置顶 / 隐藏 / 笔记 / 标签）
    /// 都必须对它关闭——否则"顺手右键一个置顶"就把一次性候选灌进了库。
    /// </summary>
    public const string Rss = "rss";
}

/// <summary>
/// 生命周期状态（片371·P-327 ㉚「生命周期状态机」・v17 列 items.lifecycle）：用户对条目的
/// 生命周期标注——研究过/在用/归档/放弃。NULL＝未设（缺省即「全新」，不为缺省造显式态：
/// 没标过就是没标过，不与「刚收藏的」混为一谈）。值域白名单只在这里（写面
/// <c>SetLifecycleAsync</c> 按它校验，白名单外一律清 NULL——防脏值入库后徽标/过滤两头指鹿为马）。
/// <para>与 <see cref="StarHealth"/>（GitHub 侧巡检分型）是两个字段两件事：那颗说「仓库在源头
/// 怎么了」（归档/取消星/死链，引擎写的），这颗说「我怎么对待它」（我归档/我放弃，用户写的）；
/// 词面上「归档」两字撞车但主语不同，UI 语境（条目卡菜单动作）分得清。</para>
/// </summary>
public static class LifecycleState
{
    /// <summary>研究过（全新→研究过：看过了，笔记在条目上）。</summary>
    public const string Studied = "studied";
    /// <summary>在用（日常还在用/还在跟）。</summary>
    public const string Using = "using";
    /// <summary>归档（我的归档：留档不删，但不再投入注意力）。</summary>
    public const string Archived = "archived";
    /// <summary>放弃（判过死刑：不推荐、不再看）。</summary>
    public const string Dropped = "dropped";

    /// <summary>「全新（未标注）」读面哨兵（片372·P-327 第二刀）：过滤下拉里 lifecycle IS NULL 那一档的身份。
    /// 刻意<b>不进 <see cref="All"/> 白名单</b>、<see cref="IsValid"/> 恒 false——写面
    /// （<c>SetLifecycleAsync</c> 按白名单收口）永远收不到它，只活在读面（下拉 Value→过滤谓词），
    /// 防「未标注」被写回库里变成第五个真值。</summary>
    public const string Unlabeled = "unlabeled";

    /// <summary>四值全集（白名单）。只许追加，⛔ 改名重排（口径同 ItemType/StarHealth）。
    /// ⛔ 把 <see cref="Unlabeled"/> 塞进来：那是读面哨兵，不是可写的值。</summary>
    public static readonly string[] All = { Studied, Using, Archived, Dropped };

    /// <summary>是否白名单内的合法值（null/空/白名单外＝false）。</summary>
    public static bool IsValid(string? value)
    {
        return value is not null && System.Array.IndexOf(All, value) >= 0;
    }
}

/// <summary>
/// 统一条目。对应 SQLite items 表的一行，也是 UI、规则引擎、所有源适配器的统一数据形态。
/// 移植自浏览器扩展 <c>StarItem</c>，新增 <c>Type</c>/<c>SourceId</c> 以支撑多源条目模型。
/// </summary>
public sealed class Item
{
    public long Id { get; set; }

    [JsonPropertyName("type")]
    public ItemType Type { get; set; }

    /// <summary>来源标识（filesystem / chrome / github / ditto ...）。见 <see cref="ItemSources"/>。</summary>
    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    /// <summary>源内唯一标识（GitHub repo id、书签 URL、文件路径哈希等）。与 Source 组成唯一键。</summary>
    [JsonPropertyName("source_id")]
    public string SourceId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    /// <summary>副标题：文件路径 / 书签域名 / repo 全名。</summary>
    public string Subtitle { get; set; } = string.Empty;

    /// <summary>可打开的统一标识（file:// / https:// / starmark://item/{id}）。</summary>
    public string Uri { get; set; } = string.Empty;

    /// <summary>拼接后的可搜索文本（title + description + tags + notes）。供 FTS5 索引。</summary>
    public string SearchText { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>GitHub Star 数。仅 GitHubStar 类型有值。供数值过滤。</summary>
    public long? StarsCount { get; set; }

    /// <summary>文件大小字节。仅 File 类型有值。供数值过滤。</summary>
    public long? FileSize { get; set; }

    /// <summary>Unix 时间戳（秒）。</summary>
    public long CreatedAt { get; set; }

    public long UpdatedAt { get; set; }

    public long? SyncedAt { get; set; }

    /// <summary>扩展字段（语言、Topic、浏览器、剪贴板类型等）。JSON 文本。</summary>
    public string? ExtraJson { get; set; }

    /// <summary>敏感条目隐藏。对应原扩展 <c>StarItem.hidden</c>。用户状态：同步不覆盖。</summary>
    public bool Hidden { get; set; }

    /// <summary>用户置顶（deskbox 式快速访问）。用户状态：同步不覆盖。</summary>
    public bool Pinned { get; set; }

    /// <summary>
    /// 最近一次 release 的发布时刻（Unix 秒・片311·P-314 第四刀）。<b>不是落库列</b>——渲染 SELECT
    /// 第 20 号位联读 <c>star_release_baselines.published_at</c>（ISO 8601 文本，SQL 侧 strftime 现转），
    /// 基线表仍是唯一出处（巡检侧数据不搬家）；没查过/没发过/坏行＝<c>null</c>＝无信号
    /// （分型器拿它做僵尸臂例外，缺证据不救——不知道≠发生过）。
    /// </summary>
    public long? LatestReleaseAt { get; set; }

    /// <summary>
    /// 源侧失联标记（片215·P-5B）：来源清单里已经没有它、但行还留着——书签在浏览器里被删了、
    /// Star 取消了，下一轮同步对账（<see cref="IItemRepository.ReconcileStaleAsync"/>）置位；
    /// 回归时同一轮对账清位。界面读它把卡片标灰（「这条在源头已经不在」），⛔ 参与任何删除决策。
    /// 与 <see cref="Hidden"/>/<see cref="Pinned"/> 同列一族，但主人不同：那两颗是用户状态（同步不覆盖），
    /// 这颗是<b>对账状态</b>——每轮全量同步按源侧清单现算，用户改不了它。
    /// </summary>
    public bool Stale { get; set; }

    /// <summary>
    /// GitHub Star 巡检分型（片297 落库・片298 读出面）：归档/取消星/死链的成因档案。
    /// 默认 <see cref="StarHealth.Unknown"/>＝未分型；<b>唯一写入者</b>＝巡检器
    /// （<c>StarHealthAuditor</c> 经 <c>SetStarHealthBatchAsync</c>，SQL 卫 github+githubstar），
    /// 其余任何路径（含同步 upsert）不碰这列。渲染用的七处 SELECT 把它带在 stale 后面（19 号位），
    /// 没带的读路径自动落 Unknown——防御式读，口径同 <see cref="Stale"/>。
    /// </summary>
    public StarHealth Health { get; set; }

    /// <summary>
    /// 打标来源位（片357·P-311 第五刀・v15 列）：标签还是自动打标引擎放的那套＝<c>true</c>——
    /// 条目卡那枚「自动」徽标的唯一判据；手动动过一次（编辑器/chip/批量摘/规则）就翻回
    /// <c>false</c>，徽标随之消失（「动过一次就以用户为准」）。<b>唯一置 1 者</b>＝引擎写路径
    /// （<c>ApplyAutoTagsAsync</c>，与标签同事务）；清 0＝全部手动标签写路径。同步 upsert
    /// 不碰这列（口径同 <see cref="Hidden"/>/<see cref="Pinned"/>）；没带的读路径自动落
    /// <c>false</c>——防御式读，口径同 <see cref="Health"/>。备份不携带（派生态，与
    /// stale/health 同族）。
    /// </summary>
    public bool AutoTagged { get; set; }

    /// <summary>
    /// 生命周期状态（片371·P-327 ㉚・v17 列 items.lifecycle）：用户对条目的研究过/在用/归档/放弃标注，
    /// 值域见 <see cref="LifecycleState"/>；<c>null</c>＝未设（缺省即「全新」）。用户状态：同步 upsert
    /// 不碰这列（口径同 <see cref="Hidden"/>/<see cref="Pinned"/>/<see cref="Notes"/>）；备份走
    /// 用户状态通道（UserStateRecord）。渲染 SELECT 把它带在 auto_tagged 后面（22 号位），
    /// 没带的读路径自动落 <c>null</c>——防御式读，口径同 <see cref="Health"/>。
    /// </summary>
    public string? Lifecycle { get; set; }

    public string? Notes { get; set; }

    /// <summary>标签集合。UI 展示时由 JOIN 聚合得到。</summary>
    public List<string> Tags { get; set; } = new();
}

/// <summary>
/// GitHub 仓库的 Star 元信息。对应原扩展 <c>StarMeta</c>。存入 <see cref="Item.ExtraJson"/>。
/// </summary>
public sealed class GitHubStarMeta
{
    public string FullName { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public string Repo { get; set; } = string.Empty;
    public string? Language { get; set; }
    public long Stars { get; set; }
    public List<string> Topics { get; set; } = new();
    public bool Archived { get; set; }
    public string? Homepage { get; set; }
    public string Url { get; set; } = string.Empty;
    public long? StarredAt { get; set; }

    /// <summary>
    /// 最近一次 push（默认分支提交）的 Unix 秒——②活跃度画像的「last commit」信号（片307·P-314 第一刀落库）。
    /// 同步 payload 里本来就有、此前在映射层被丢掉；缺/坏回 <c>null</c>（⛔ 借 now 填充——「不知道」
    /// 与「刚刚还活着」是两回事，画像按数据不足走 Unknown 档，不假装新鲜）。
    /// </summary>
    public long? PushedAt { get; set; }

    /// <summary>
    /// StarMark 首见那拍的 stargazers 数（片312·P-314 第五刀落库）——④「star 时刻快照对比」信号的锚点。
    /// <para>
    /// 真实 star 时刻的历史 GitHub 不给（列表 API 只有当前值），锚的是<b>本工具的首见</b>：
    /// 新行＝入库那拍；存量老行＝本功能上线后首轮拿到 stars 的那拍（回填）。念这颗读数时
    /// ⛔ 说「自收藏起」——真话是「自首见起」。<b>写一次永不改</b>：唯一写入者＝同步 upsert
    /// （<see cref="StarFirstSeen.Ensure"/>，冲突臂整写 extra_json 时原样带过），语义同
    /// synced_at conflict 臂不刷（P-34B）。payload 没给 stars 的那一轮不落，下轮再试。
    /// </para>
    /// </summary>
    public long? FirstSeenStars { get; set; }

    /// <summary>首见快照的锚拍（Unix 秒）。与 <see cref="FirstSeenStars"/> 同拍成对写入；区分「快照取自入库拍」与「取自老行回填拍」。</summary>
    public long? FirstSeenAt { get; set; }

    /// <summary>
    /// 是否 fork（⑮卫生体检·P-319 第一刀落库）：starred 列表 payload 自带、此前在映射层被丢。
    /// 供 fork 链归并与将来重复清理读（P-308 十强⑮——「star 了 fork 又 star 上游」的第一根腿）。
    /// payload 没给＝false：bool 无三态，「不知道」由 <see cref="ParentFullName"/> 兜（fork 而上游缺＝数据不足）。
    /// </summary>
    public bool Fork { get; set; }

    /// <summary>
    /// fork 的上游全名（⑮卫生体检·P-319 第一刀）：payload 的 <c>parent.full_name</c>。非 fork 恒 null；
    /// fork=true 而 null＝<b>数据不足</b>（starred 列表对 fork 是否带 parent 对象未实测——动工界面刀前
    /// 照片321 前置探测先例真机补一轮）——归并判据按「不知道」跳过，⛔ 假装无上游。
    /// </summary>
    public string? ParentFullName { get; set; }

    /// <summary>
    /// license 的 SPDX 标识（㉛对比研究·P-328 第一刀）：payload 的 <c>license.spdx_id</c>（MIT/Apache-2.0
    /// 那类标准标识）。null＝repo 没给（无 license 或 payload 缺格）。<b>原样保留</b>：GitHub 对无标准
    /// license 的 repo 回 <c>"NOASSERTION"</c>、对自定义 license 也可能回别的占位串——<b>映射层不裁</b>，
    /// 显示取舍归 <see cref="LicenseDisplay"/>（数据忠实与显示取舍分层）。
    /// </summary>
    public string? LicenseSpdxId { get; set; }

    /// <summary>
    /// license 的显示名（㉛对比研究·P-328 第一刀）：payload 的 <c>license.name</c>——SPDX 是
    /// NOASSERTION 时的退化显示腿（「Other」这类零信息名也在这层裁掉）。
    /// </summary>
    public string? LicenseName { get; set; }

    /// <summary>
    /// license 的显示串（㉛对比研究·P-328 第一刀）：<see cref="LicenseSpdxId"/> 优先（跳
    /// <c>NOASSERTION</c> 占位），退化 <see cref="LicenseName"/>（跳「Other」零信息名），两腿全空回
    /// 空串＝卡片那行整行收掉。<b>取舍住数据模型层</b>（Abstractions 可测），⛔ 搬进 UI——
    /// UI 只负责拿串与显隐门。
    /// </summary>
    public string LicenseDisplay
        => LicenseSpdxId is { Length: > 0 } spdx && spdx != "NOASSERTION" ? spdx
         : LicenseName is { Length: > 0 } name && name != "Other" ? name
         : string.Empty;
}

/// <summary>书签来源元信息。对应原扩展 <c>BookmarkMeta</c>。</summary>
public sealed class BookmarkMeta
{
    public List<string> FolderPaths { get; set; } = new();
    public List<string> FolderIds { get; set; } = new();
    public long? BookmarkedAt { get; set; }
    public string? FaviconUrl { get; set; }
}
