-- StarMark SQLite Schema v1
-- 对应技术文档 §4 数据模型设计
-- 所有时间戳均为 Unix 秒。

PRAGMA journal_mode = WAL;       -- 读写不互锁
PRAGMA foreign_keys = ON;
PRAGMA synchronous = NORMAL;

-- ============================================================
-- 统一条目主表（§4.1）
-- ============================================================
CREATE TABLE IF NOT EXISTS items (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,  -- v12 起（片320·P-317 第四刀）：rowid 只发不复用——
                                                       -- 裸 INTEGER PRIMARY KEY 删掉最大 id 后下一条 INSERT
                                                       -- 会复用该 id，卫星表（墓碑/基线/issue 收藏）的
                                                       -- 「残留行无害（id 不复用）」全押在这颗保证上
    type            TEXT    NOT NULL,                 -- 枚举名小写：'file' | 'bookmark' | 'githubstar' | 'clipboard' | 'todo' | 'note'（写入方是 Type.ToString().ToLowerInvariant()，见 ItemRepository）
    source          TEXT    NOT NULL,                 -- 'filesystem' | 'chrome' | 'github' | 'ditto' ...
    source_id       TEXT,                             -- 源内唯一标识
    title           TEXT    NOT NULL DEFAULT '',
    subtitle        TEXT    NOT NULL DEFAULT '',
    uri             TEXT    NOT NULL DEFAULT '',
    search_text     TEXT    NOT NULL DEFAULT '',       -- 拼接后的可搜索文本（FTS5 索引目标）
    description     TEXT,
    stars_count     INTEGER,                           -- GitHub Star 数（仅 github_star 类型有值）
    file_size       INTEGER,                           -- 文件大小字节（仅 file 类型有值）
    created_at      INTEGER NOT NULL,
    updated_at      INTEGER NOT NULL,
    synced_at       INTEGER,
    extra_json      TEXT,                              -- 扩展字段 JSON
    hidden          INTEGER NOT NULL DEFAULT 0,        -- 0/1 用户状态，同步不覆盖
    pinned          INTEGER NOT NULL DEFAULT 0,        -- 0/1 用户置顶，同步不覆盖（v2 迁移列）
    notes           TEXT,                              -- 用户状态，同步不覆盖
    stale           INTEGER NOT NULL DEFAULT 0,         -- 0/1 源侧对账「失联」标记（v7 迁移列，片215·P-5B）：
                                                      -- 书签/Star 的来源清单里已没有它，但行还留着（标灰展示）；
                                                      -- 唯一写入者＝同步对账（ReconcileStaleAsync）与一键清理
    health          INTEGER NOT NULL DEFAULT 0,        -- StarHealth 枚举值（v8 迁移列，片297·P-309）：0=未分型，
                                                      -- 1=Alive 2=Archived 3=Unstarred 4=Dead；GitHub Star 巡检
                                                      -- （StarHealthAuditor）唯一写入者。stale 只说「失联」这件
                                                      -- 事实，health 把成因探出来分型（归档/取消星/已死）
    auto_tagged     INTEGER NOT NULL DEFAULT 0,        -- 打标来源位（v15 迁移列，片357·P-311 第五刀）：1=标签
                                                      -- 还是自动打标引擎放的那套（没被手动动过）＝条目卡那枚
                                                      -- 「自动」徽标的唯一判据。唯一置 1 者＝引擎写路径
                                                      -- （ApplyAutoTagsAsync，与标签同事务）；清 0＝一切手动
                                                      -- 标签写路径（编辑器/chip/批量摘/规则）＝「动过一次就以
                                                      -- 用户为准」。同步 upsert 不碰这列（口径同 hidden/pinned）
    last_opened_at  INTEGER                           -- 最近一次打开时刻 Unix 秒（v16 迁移列，片368·P-325
                                                       -- ⑥「被遗忘的 star」）：NULL＝从未打开＝最被遗忘。
                                                       -- 唯一写入者＝TouchOpenedAsync（条目卡打开路径埋点）；
                                                       -- 同步 upsert 不碰这列（用户行为，口径同 hidden/pinned）
    lifecycle       TEXT                              -- 生命周期状态（v17 迁移列，片371·P-327 ㉚「生命周期
                                                       -- 状态机」）：NULL＝未设（缺省即「全新」，不为缺省造
                                                       -- 显式态）；四值白名单 studied/using/archived/dropped
                                                       -- （研究过/在用/归档/放弃）。唯一写入者＝
                                                       -- SetLifecycleAsync（条目卡菜单「标记为」）；同步 upsert
                                                       -- 不碰这列（用户状态，口径同 hidden/pinned/notes）
);

CREATE INDEX IF NOT EXISTS idx_items_type_source ON items(type, source);
CREATE INDEX IF NOT EXISTS idx_items_stars       ON items(stars_count) WHERE stars_count IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_items_updated     ON items(updated_at);
CREATE INDEX IF NOT EXISTS idx_items_hidden      ON items(hidden);
CREATE UNIQUE INDEX IF NOT EXISTS idx_items_source ON items(source, source_id);

-- ============================================================
-- FTS5 外部内容表（§4.2 关键架构）
-- content='items' 指示 FTS5 不自己存文本，通过 rowid 回查 items 表
-- tokenize='porter unicode61'：英文词干还原。
-- 注意：unicode61 并不按字切分中文，它把一段连续 CJK 视为【一个】token，
-- 因此中文检索必须由写入侧展开补偿——见 StarMark.Abstractions.Text.CjkTokenizer。
-- 不要依赖本行分词器处理中文，也不要换成 trigram（实测 2 字词全灭）。
-- ============================================================
CREATE VIRTUAL TABLE IF NOT EXISTS items_fts USING fts5(
    title,
    search_text,
    content='items',
    content_rowid='id',
    tokenize='porter unicode61'
);

-- 同步触发器：items 表变更时自动维护 FTS5 索引
CREATE TRIGGER IF NOT EXISTS items_ai_fts AFTER INSERT ON items BEGIN
    INSERT INTO items_fts(rowid, title, search_text)
    VALUES (new.id, new.title, new.search_text);
END;

CREATE TRIGGER IF NOT EXISTS items_ad_fts AFTER DELETE ON items BEGIN
    INSERT INTO items_fts(items_fts, rowid, title, search_text)
    VALUES('delete', old.id, old.title, old.search_text);
END;

CREATE TRIGGER IF NOT EXISTS items_au_fts AFTER UPDATE ON items BEGIN
    INSERT INTO items_fts(items_fts, rowid, title, search_text)
    VALUES('delete', old.id, old.title, old.search_text);
    INSERT INTO items_fts(rowid, title, search_text)
    VALUES (new.id, new.title, new.search_text);
END;

-- ============================================================
-- 标签与关联（§4.3）
-- ============================================================
CREATE TABLE IF NOT EXISTS tags (
    id          INTEGER PRIMARY KEY,
    name        TEXT NOT NULL UNIQUE COLLATE NOCASE,
    color       TEXT,
    created_at  INTEGER NOT NULL,
    extra_json  TEXT
);

CREATE TABLE IF NOT EXISTS item_tags (
    item_id     INTEGER NOT NULL,
    tag_id      INTEGER NOT NULL,
    created_at  INTEGER NOT NULL,
    PRIMARY KEY (item_id, tag_id),
    FOREIGN KEY (item_id) REFERENCES items(id) ON DELETE CASCADE,
    FOREIGN KEY (tag_id)  REFERENCES tags(id)  ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS idx_item_tags_tag ON item_tags(tag_id);

-- ============================================================
-- 笔记（§4.4）
-- ============================================================
CREATE TABLE IF NOT EXISTS notes (
    id          INTEGER PRIMARY KEY,
    item_id     INTEGER NOT NULL,
    content     TEXT NOT NULL,
    created_at  INTEGER NOT NULL,
    updated_at  INTEGER NOT NULL,
    FOREIGN KEY (item_id) REFERENCES items(id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS idx_notes_item ON notes(item_id);

-- ============================================================
-- 规则引擎（§4.5）
-- ============================================================
CREATE TABLE IF NOT EXISTS rules (
    id              INTEGER PRIMARY KEY,
    name            TEXT NOT NULL,
    enabled         INTEGER NOT NULL DEFAULT 1,
    conditions_json TEXT NOT NULL,
    actions_json    TEXT NOT NULL,
    priority        INTEGER NOT NULL DEFAULT 0,
    created_at      INTEGER NOT NULL,
    updated_at      INTEGER NOT NULL
);

CREATE TABLE IF NOT EXISTS rule_runs (
    id              INTEGER PRIMARY KEY,
    rule_id         INTEGER NOT NULL,
    item_id         INTEGER NOT NULL,
    triggered_at    INTEGER NOT NULL,
    result          TEXT,
    error_message   TEXT,
    FOREIGN KEY (rule_id) REFERENCES rules(id)
);

-- ============================================================
-- 同步状态（§4.6 配套）
-- ============================================================
CREATE TABLE IF NOT EXISTS sync_state (
    key             TEXT PRIMARY KEY,
    value           TEXT NOT NULL
);

-- ============================================================
-- 活动流（扩展对比方案 P1-3）
-- 记录「新增 / 移除条目」等事件，主体从 items 消失后仍可读。
-- kind 存储 ActivityKind 的小写名（staradd / bookmarkremove ...）。
-- ============================================================
CREATE TABLE IF NOT EXISTS activity (
    id          INTEGER PRIMARY KEY,
    at          INTEGER NOT NULL,                -- Unix 秒
    kind        TEXT    NOT NULL,
    item_key    TEXT,                             -- source:source_id，用于回查（若存在）
    title       TEXT    NOT NULL DEFAULT '',
    uri         TEXT
);

CREATE INDEX IF NOT EXISTS idx_activity_at ON activity(at DESC);

-- ============================================================
-- AI 用量计量（组件功能扩展详解 §20.1）
-- 一次调用一行，写侧是 AiUsageRepository，读侧是设置页用量面板与预算闸门。
-- estimated=1 的行是"服务没回 usage、按字符折算"的估算值——面板要如实标注，
-- 预算判定也带上它：宁可提前警告，也不让"看不见的消耗"绕过熔断。
-- 月度窗口按表内最大 at 滚动而非墙钟（§20.5：防改系统时间绕预算）。
-- ============================================================
CREATE TABLE IF NOT EXISTS ai_usage (
    id              INTEGER PRIMARY KEY,
    at              INTEGER NOT NULL,             -- Unix 秒（收到答复那一刻）
    feature         TEXT    NOT NULL,             -- 'classify' 等：哪个功能花的
    provider        TEXT    NOT NULL,             -- 'ollama' | 'openai-compatible'
    model           TEXT,                         -- 配置里的模型名（没填则空）
    input_tokens    INTEGER NOT NULL,
    output_tokens   INTEGER NOT NULL,
    estimated       INTEGER NOT NULL DEFAULT 0    -- 0=服务原数 1=字符折算
);

CREATE INDEX IF NOT EXISTS idx_ai_usage_at ON ai_usage(at DESC);

-- ============================================================
-- 自动打标墓碑（片301·P-311 第二刀）
-- 「引擎自动替这条打过标签」的持久事实：一行＝引擎做过一次主。引擎候选
-- （零标签 star）读它做减法——被自动打过、后来标签又被清空的条目不再自动
-- 打回（用户删过就是表过态）。同步 upsert 不碰这张表（引擎与同步各管各的
-- 面）；条目删除后残留行无害（id 不复用，读侧只对活条目生效）。
-- ============================================================
CREATE TABLE IF NOT EXISTS auto_tag_tombstones (
    item_id     INTEGER PRIMARY KEY,                 -- items.id（一颗条目最多一行＝幂等锚）
    tagged_at   INTEGER NOT NULL                     -- Unix 秒（引擎替它做主那一刻）
);

-- ============================================================
-- star release 基线（片304·P-313 第一刀：③变化提醒引擎）
-- 「上次见到的最新 release」的持久基线：一行＝查过一次有答案的仓库。
-- 基线住独立表而非 extra_json——extra_json 每轮同步被 upsert 整体重写，
-- 基线放那儿活不过一轮同步（巡检侧数据归巡检，同墓碑表先例）。
-- tag 是变化判据的唯一锚：tag 变了＝发了新 release。tag 空串＝查过但
-- 当时没有 release（与「没查过」的无行区分——之后查到有 tag 就是新事件）。
-- checked_at 是轮转公平的锚：观察按「最久没查的先查」轮转，几千颗 star
-- 每轮只查预算内的一小撮，全部轮到只是时间问题。同步 upsert 不碰这张表；
-- 条目删除后残留行无害（读侧只对活条目 JOIN，id 不复用）。
-- ============================================================
CREATE TABLE IF NOT EXISTS star_release_baselines (
    item_id      INTEGER PRIMARY KEY,                 -- items.id（一颗条目最多一行＝幂等锚）
    tag          TEXT NOT NULL,                       -- 已知最新 tag（''＝查过、当时没有 release）
    name         TEXT,                                -- release 名称（仅日志念得出人话）
    published_at TEXT,                                -- 发布时刻（GitHub ISO 8601 原文，仅日志用）
    checked_at   INTEGER NOT NULL,                    -- Unix 秒（最近一次问到答案那一刻＝轮转锚）
    etag         TEXT                                 -- 上一轮 200/404 回执的 ETag 原文（片352·含引号回传＝If-None-Match 原文；NULL＝没问过/回执没给＝下一轮全量问）
);

-- ============================================================
-- issue 收藏（片317·P-317 第一刀：㉘ issue 收藏·引擎刀）
-- 挂在 repo 条目上的 issue/PR 收藏行：研究某项目时遇到的那些值得
-- 长期追的 issue/PR，GitHub 自身 repo 级 star 有、issue 级收藏无
-- （真缺口）。一行＝一条收藏。业务键 (item_id, kind, number)：同一
-- 颗条目同一 issue 收一次，重复收藏＝幂等刷新（url/title/state/
-- author 刷新，collected_at 首收那拍不刷——首见语义）。kind 以用户
-- 贴的 URL 入口为准（'issue'＝/issues/{n}・'pr'＝/pull/{n}），不从
-- 回执猜改判。url 存规范形（原始粘贴串带查询串锚点，存它＝同一颗
-- issue 十种长相）。无外键、同步 upsert 不碰这张表（墓碑/基线同族
-- 口径）；条目删除后残留行无害（id 不复用，读侧按活条目查）。
-- ============================================================
CREATE TABLE IF NOT EXISTS issue_bookmarks (
    item_id      INTEGER NOT NULL,                   -- items.id（挂哪颗 repo 条目）
    kind         TEXT NOT NULL,                      -- 'issue' | 'pr'（URL 入口为准）
    number       INTEGER NOT NULL,                   -- issue/PR 编号（repo 内唯一）
    url          TEXT NOT NULL,                      -- 规范形 https://github.com/{owner}/{repo}/{issues|pull}/{number}
    title        TEXT NOT NULL,                      -- 收藏那拍 GitHub 应答的标题
    state        TEXT NOT NULL,                      -- 状态原文（'open' | 'closed'；PR merged 不追问）
    author       TEXT,                               -- 作者 login（缺＝NULL，诚实空）
    collected_at INTEGER NOT NULL,                   -- Unix 秒（首收那拍，重复收藏不刷）
    UNIQUE(item_id, kind, number)
);

-- ============================================================
-- gist_bookmarks：gist 收藏行（片345·P-318 第一刀，schema v13）。
-- gist 是顶层实体（无 repo 宿主可挂、编号是十六进制 hash 非数字、
-- URL 域 gist.github.com——P-317 挂靠模型三处不成立），所以收藏住
-- 独立表而非 items：items 是「star 仓库宇宙」（分型/巡检/体检按在册
-- star 行说话），塞 gist 进去＝污染作用域。一行＝一条收藏。业务键
-- gist_id 单列唯一（hash 就是全部身份）：同一颗收一次，重复收藏＝
-- 幂等刷新现况（description/owner/is_public/file_names/updated_at
-- 刷新，collected_at 首收那拍不刷——首见语义）。url 存规范形
-- https://gist.github.com/{hash}（user 段被解析器消费丢弃——owner
-- 正身以回执 owner.login 为准，hash 永久标识・改名不受牵连）。
-- description 可空＝合法未知（无名 gist 常见，⛔ 当坏行）。无外键、
-- 同步 upsert 不碰这张表（同 issue_bookmarks 口径）；无 repo 挂靠
-- 也就无孤儿可扫。gist 无状态语义，⛔ state 列（issue 有 open/
-- closed，gist 没有——404 刷新臂留后续刀）。
-- ============================================================
CREATE TABLE IF NOT EXISTS gist_bookmarks (
    gist_id      TEXT PRIMARY KEY,                   -- gist 十六进制 hash（GitHub 回执 id 正身・规范小写）
    url          TEXT NOT NULL,                      -- 规范形 https://gist.github.com/{hash}
    description  TEXT,                               -- 收藏那拍 GitHub 应答的描述（无名 gist＝NULL，诚实空）
    owner        TEXT,                               -- owner login（回执缺 owner＝NULL，诚实空）
    is_public    INTEGER NOT NULL DEFAULT 1,         -- 1=公开 0=secret（收藏 secret 的是自己那颗）
    file_names   TEXT NOT NULL DEFAULT '[]',         -- 文件名 JSON 数组（清单念「哪些文件」；读回坏 JSON＝空数组防御式收）
    updated_at   INTEGER,                            -- GitHub updated_at（Unix 秒・现况读数；回执没给＝NULL）
    collected_at INTEGER NOT NULL                    -- Unix 秒（首收那拍，重复收藏不刷）
);

-- ============================================================
-- 版本锚定笔记（片375·P-329 ㉙「版本锚定笔记」，schema v18）
-- 钉在 (条目, 版本 tag) 上的用户手写笔记：「v2.0 架构值得学」
-- 钉在版本上。一行＝一条笔记。业务键 (item_id, tag)：同一颗条目
-- 同一版本一条，重钉＝更新（updated_at 刷新——用户手写数据没有
-- 首见语义，改了就是改了）。锚是 tag 字符串而非基线行外键：
-- star_release_baselines 一颗条目只有一行、随轮转被整写覆盖，
-- 而笔记要活过覆盖（v2.0 的笔记在基线轮到 v3.0 之后还得在）。
-- tag 与基线的 tag 同源（GitHub release 回执的 tag_name 原文），
-- 但两表互不引用：基线是巡检侧的现况（轮转覆盖），笔记是用户侧
-- 的沉淀（只增删于用户之手）。无外键、同步 upsert 不碰这张表
-- （墓碑/基线/收藏同族口径）；条目删除后残留行无害（id 不复用，
-- 读侧按活条目查）。
-- ============================================================
CREATE TABLE IF NOT EXISTS release_notes (
    item_id     INTEGER NOT NULL,                    -- items.id（挂哪颗 repo 条目）
    tag         TEXT NOT NULL,                       -- 钉住的版本 tag（GitHub tag_name 原文，如 'v2.0'）
    note        TEXT NOT NULL,                       -- 笔记正文（用户手写）
    updated_at  INTEGER NOT NULL,                    -- Unix 秒（最近一次钉/改）
    UNIQUE(item_id, tag)
);

-- ============================================================
-- README 离线快照（片381·P-335 ㉖「离线快照资料馆」，schema v19）
-- 「行是账、档是货」：README 内容本体在盘上（ReadmeArchive 档库，
-- readme-archive/{条目id}.md——档跟条目走不跟名字走，仓库改名不产生
-- 孤儿档），这张表只记货的三件事。一行＝一颗在册 star 的快照状态
-- （item_id 主键＝幂等锚）。byte_length＝盘上档的字节数：0＝问过、
-- 当时没有 README（404——合法答案）；>0＝档在盘上。etag＝上一轮
-- 200/404 回执的 ETag 原文（含引号回传＝If-None-Match 原文；NULL＝
-- 没问过/回执没给＝下一轮全量问）。fetched_at＝Unix 秒轮转锚
-- （「最久没拉的先拉」，几千颗 star 每轮只拉预算内的一小撮，全部
-- 轮到只是时间问题）。行住独立表而非 extra_json（基线/墓碑同族
-- 口径——extra_json 每轮同步被 upsert 整体重写）；无外键、同步
-- upsert 不碰这张表；条目删除后残留行无害（读侧只对活条目 JOIN，
-- id 不复用）。「档在不在」最终以盘为准：用户手删档后行会短暂说谎，
-- 快照器发请求前以盘上事实盖掉缓存锚（档不在＝不带 ETag 全量重拉）。
-- ============================================================
CREATE TABLE IF NOT EXISTS star_readme_snapshots (
    item_id      INTEGER PRIMARY KEY,               -- items.id（一颗条目最多一行＝幂等锚）
    byte_length  INTEGER NOT NULL,                  -- 盘上档的字节数（0＝问过、当时没有 README）
    etag         TEXT,                              -- 上一轮回执的 ETag 原文（NULL＝下一轮全量问）
    fetched_at   INTEGER NOT NULL                   -- Unix 秒（最近一次问到答案那一刻＝轮转锚）
);

-- ============================================================
-- 摘抄（片384·P-336 ㉗「摘抄关联」，schema v20）
-- 研究某项目时复制的关键代码片段挂条目：一行＝一段挂上来的
-- 摘抄。id 自增主键（AUTOINCREMENT——删除后不复用：清单按
-- 「新挂的在前」排，id 复用会让删过的位置看起来倒插）；无
-- UNIQUE——同一颗条目挂几段像的就几段（重复拦截是摘抄面的
-- 判据，这一层只管存）；无外键、同步 upsert 不碰这张表
-- （墓碑/基线/收藏/release_notes 同族口径）；条目删除后残留
-- 行无害（读侧只对活条目查，id 不复用）。created_at＝Unix 秒
-- （挂上那一刻——用户贴的动作时刻）。FTS 不进（search_text 是
-- 条目自己的检索面，摘抄全文进 FTS 等第二刀拍口径）。
-- ============================================================
CREATE TABLE IF NOT EXISTS item_excerpts (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,  -- 自增主键（删除后不复用）
    item_id     INTEGER NOT NULL,                   -- items.id（挂哪颗条目）
    content     TEXT NOT NULL,                      -- 摘抄正文（贴入的代码片段原文）
    created_at  INTEGER NOT NULL                    -- Unix 秒（挂上那一刻）
);
CREATE INDEX IF NOT EXISTS idx_item_excerpts_item ON item_excerpts(item_id, id DESC);

-- ============================================================
-- 总结缓存（片393·P-337 ㉜「总结缓存」，schema v21）
-- AI 摘要那句话的缓存行：一颗条目最多一行（item_id 主键＝
-- 幂等锚）。材料指纹（material_key——System＋User 提示全文
-- 的 SHA-256）对得上＝缓存有效（命中零 token），对不上＝重
-- 生成并整行覆盖。行住独立表而非 extra_json（快照/墓碑同族
-- 口径——extra_json 每轮同步被 upsert 整体重写，放那儿活
-- 不过一轮）；无外键、同步 upsert 不碰这张表；条目删除后残
-- 留行无害（读侧只对活条目查＋指纹对不上不认，id 不复用）。
-- 不进备份包（可再生物：换台机器/换模型/改提示词，旧句都
-- 该重新生成而不是被还原回来）。
-- ============================================================
CREATE TABLE IF NOT EXISTS summary_caches (
    item_id      INTEGER PRIMARY KEY,               -- items.id（一颗条目最多一行＝幂等锚）
    summary      TEXT NOT NULL,                     -- 那句一句话总结（念给人读的原文）
    material_key TEXT NOT NULL,                     -- 材料指纹（System＋User 提示全文的 SHA-256 十六进制）
    generated_at INTEGER NOT NULL                   -- Unix 秒（生成那一刻）
);

-- ============================================================
-- 问答历史（片395·P-337 ㉜「问答历史跨会话」第五刀，schema v22）
-- AI 问答成了的轮一行一对（question＋answer）：关窗即散＝研究
-- 脉络断——这颗刀让对话跨会话活着（开窗全量回放）。失败轮不落
-- 库（与「只有成了的轮才进上下文」同一口径——半截对话存下来只
-- 会教模型接着编）。id 自增主键（AUTOINCREMENT——删除后不复用，
-- 回放按时间序读）；无 UNIQUE（同一问可以再问——追问不是重复
-- 拦截面）；无外键、同步 upsert 不碰（墓碑/基线/摘抄同族口径）；
-- 条目删除后残留行无害（读侧只对活条目查，id 不复用）。FTS 不
-- 进（对话不是检索面）；总结缓存另一张表（开场白不是对话轮）。
-- ============================================================
CREATE TABLE IF NOT EXISTS ai_chat_turns (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,  -- 自增主键（删除后不复用——回放按时间序）
    item_id     INTEGER NOT NULL,                   -- items.id（哪颗条目的对话）
    question    TEXT NOT NULL,                      -- 用户那一问（原文）
    answer      TEXT NOT NULL,                      -- 模型那一答（成了的那句原文）
    created_at  INTEGER NOT NULL                    -- Unix 秒（落轮那一刻）
);
CREATE INDEX IF NOT EXISTS idx_ai_chat_turns_item ON ai_chat_turns(item_id, id);

-- ============================================================
-- 条目画板（片397·P-336 ㉗「画板联动」第五刀，schema v23）
-- 板↔条目归属：研究某颗条目时画的板挂回这颗条目——映射一行＝
-- 「这块板是研究那颗条目时画的」。UNIQUE(item_id, scene_id)＝
-- 幂等锚（同一块板重复挂同一颗条目不翻倍——INSERT OR IGNORE
-- 挡下）；无自增 id（双键本身就是身份——解除按双键删，清单
-- 序靠 created_at）；无外键、同步 upsert 不碰（墓碑/摘抄/问答
-- 历史同族口径）；条目删除后残留行无害（读侧只对活条目查）；
-- 板档删掉后残留行无害（面里照实说「盘上没有这块板」，只给
-- 解除不给打开）。FTS 不进（板自己的字已在板那颗 items 行里
-- ——BoardSceneIndex 那条路；这张表只管归属导航）。
-- ============================================================
CREATE TABLE IF NOT EXISTS item_boards (
    item_id    INTEGER NOT NULL,                   -- items.id（挂哪颗条目）
    scene_id   TEXT    NOT NULL,                   -- 板 id（BoardPolicy.NewSceneId 的形状＝板档档名）
    created_at INTEGER NOT NULL,                   -- Unix 秒（挂上那一刻）
    UNIQUE(item_id, scene_id)
);
CREATE INDEX IF NOT EXISTS idx_item_boards_item ON item_boards(item_id, created_at);
