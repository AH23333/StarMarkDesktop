#nullable enable
using System;
using System.IO;
using System.Reflection;
using System.Threading;

namespace StarMark.Data;

/// <summary>
/// 数据库迁移器。从嵌入资源加载 Schema.sql 并幂等执行。
/// 对应技术文档 §4 数据模型。
/// </summary>
public sealed class MigrationRunner
{
    private readonly DbConnectionFactory _factory;

    public MigrationRunner(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    /// <summary>初始化或升级 schema。应用启动时调用。</summary>
    public void EnsureSchema()
    {
        var sql = LoadEmbeddedSchema();
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // Schema.sql 中所有 CREATE 语句均为 IF NOT EXISTS，可幂等执行
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();

        // Schema.sql 只保证"表存在"，列级演进靠版本化迁移（v1 建库，v2 起 ALTER）。
        var version = ReadSchemaVersion(conn);
        if (version < 2) MigrateV2(conn);
        if (version < 3) MigrateV3(conn);
        if (version < 4) MigrateV4(conn);
        if (version < 5) MigrateV5(conn);
        if (version < 6) MigrateV6(conn);
        if (version < 7) MigrateV7(conn);
        if (version < 8) MigrateV8(conn);
        if (version < 9) MigrateV9(conn);
        if (version < 10) MigrateV10(conn);
        if (version < 11) MigrateV11(conn);
        if (version < 12) MigrateV12(conn);
        if (version < 13) MigrateV13(conn);
        if (version < 14) MigrateV14(conn);
        if (version < 15) MigrateV15(conn);
        if (version < 16) MigrateV16(conn);
        if (version < 17) MigrateV17(conn);
        if (version < 18) MigrateV18(conn);
        if (version < 19) MigrateV19(conn);
        if (version < 20) MigrateV20(conn);
        if (version < 21) MigrateV21(conn);
        if (version < 22) MigrateV22(conn);
        if (version < 23) MigrateV23(conn);

        // 只在真正向前迁移后才推进版本号。若库里存的版本已高于本二进制（应用降级：
        // 新版建库后回退到旧版），无条件写回 CurrentVersion 会把 schema_version 倒拨，
        // 掩盖"库结构其实比二进制更新"这一事实，并可能在下次升级时误重跑已执行过的迁移。
        if (version < CurrentVersion) WriteSchemaVersion(conn, CurrentVersion);
    }

    public const int CurrentVersion = 23;

    private static int ReadSchemaVersion(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM sync_state WHERE key = 'schema_version';";
        var obj = cmd.ExecuteScalar();
        return int.TryParse(obj?.ToString(), out var v) ? v : 1;
    }

    /// <summary>v2：items.pinned（用户置顶）。ALTER 仅在列缺失时执行，幂等。</summary>
    private static void MigrateV2(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        if (ColumnExists(conn, "items", "pinned")) return;
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "ALTER TABLE items ADD COLUMN pinned INTEGER NOT NULL DEFAULT 0;";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v3：重算 items.search_text 并重建 FTS 索引。
    /// </summary>
    /// <remarks>
    /// 存量行的 search_text 未经 CJK 展开，中文子串查询会全部落空（unicode61 把连续
    /// 中文当作单个 token）。此处按与 UpsertAsync 相同的口径（title + description +
    /// notes + 标签名）重算，再执行 FTS5 的 'rebuild' 从外部内容表重新灌索引。
    /// 幂等：重复执行结果一致。
    /// </remarks>
    private static void MigrateV3(Microsoft.Data.Sqlite.SqliteConnection conn)
        => RebuildSearchTextAndIndex(conn);

    /// <summary>
    /// v5：修复「非 CJK↔CJK 交界」漏召回后重算 search_text 并重建 FTS 索引。
    /// </summary>
    /// <remarks>
    /// 旧 <c>ExpandForIndex</c> 未在 CJK 段前补分隔符，unicode61 会把 "2023年" 之类
    /// 「数字/字母 + 中文」并成一个 token，令该段首字（及跨界词）永远搜不到。
    /// 分词器已修正，但<b>存量行</b>的 search_text 仍是旧的并词形态，必须按新口径全表重算 +
    /// 'rebuild' 才能生效。与 MigrateV3 同走 <see cref="RebuildSearchTextAndIndex"/>，幂等。
    /// </remarks>
    private static void MigrateV5(Microsoft.Data.Sqlite.SqliteConnection conn)
        => RebuildSearchTextAndIndex(conn);

    /// <summary>
    /// 全表按规范口径（title + description + notes + 标签名）重算 search_text 并对 FTS5
    /// 外部内容表执行 'rebuild'。幂等。凡改动过 notes / item_tags 但没走 UpsertOne 的路径
    /// 都需在事后调用它，否则新写入的正文/标签词永远进不了索引。
    /// <para>
    /// 除迁移外，备份还原收尾也走它：还原的 <c>ImportUserStateAsync</c> 用裸 <c>UPDATE ... SET notes</c>
    /// 改正文但不重算 search_text，AFTER UPDATE 触发器只会按旧的 search_text 重灌，未打标签的行
    /// 因此永远搜不到还原进来的笔记——这里做<b>全表</b>重算，把带标签与不带标签的行一并覆盖。
    /// </para>
    /// <para><b>片212·P-36 起这条路也吃取消令牌</b>：还原被取消前刚落库的行仍需进索引（那半截是
    /// 用户看得见、且快照可回滚的既成事实），所以取消检查放在两段循环里而非入口——
    /// 入口一票否决会把「已经动了库」的收尾重算整个跳掉。迁移那三个调用方（启动路径，无令牌）
    /// 走旧签名转 <see cref="CancellationToken.None"/>。</para>
    /// </summary>
    internal static void RebuildSearchTextAndIndex(Microsoft.Data.Sqlite.SqliteConnection conn)
        => RebuildSearchTextAndIndex(conn, CancellationToken.None);

    internal static void RebuildSearchTextAndIndex(Microsoft.Data.Sqlite.SqliteConnection conn, CancellationToken ct)
    {
        var rows = new List<(long Id, string Text)>();
        using (var sel = conn.CreateCommand())
        {
            // 摘抄全文进重算口径（片392·P-336 余刀）：备份还原收尾走这里，不带的话
            // 还原后摘抄永远搜不到——摘抄没有同步自愈臂（手动/书签条目不同步，抹了永不回来）。
            sel.CommandText = @"
                SELECT i.id,
                       COALESCE(i.title, '') || ' ' ||
                       COALESCE(i.description, '') || ' ' ||
                       COALESCE(i.notes, '') || ' ' ||
                       COALESCE((SELECT GROUP_CONCAT(t.name, ' ') FROM item_tags it
                                 JOIN tags t ON t.id = it.tag_id
                                 WHERE it.item_id = i.id), '') || ' ' ||
                       COALESCE((SELECT GROUP_CONCAT(content, ' ') FROM item_excerpts
                                 WHERE item_id = i.id), '')
                FROM items i;";
            using var reader = sel.ExecuteReader();
            while (reader.Read())
            {
                ct.ThrowIfCancellationRequested();
                string raw = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                rows.Add((reader.GetInt64(0), StarMark.Abstractions.Text.CjkTokenizer.ExpandForIndex(raw)));
            }
        }

        using var tx = conn.BeginImmediate();
        using (var upd = conn.CreateCommand())
        {
            upd.CommandText = "UPDATE items SET search_text = @t WHERE id = @id;";
            var pId = upd.Parameters.Add("@id", Microsoft.Data.Sqlite.SqliteType.Integer);
            var pText = upd.Parameters.Add("@t", Microsoft.Data.Sqlite.SqliteType.Text);
            foreach (var (id, text) in rows)
            {
                ct.ThrowIfCancellationRequested();
                pId.Value = id;
                pText.Value = text;
                upd.ExecuteNonQuery();
            }
        }

        // 外部内容表（content='items'）必须从源表重灌索引
        using (var rebuild = conn.CreateCommand())
        {
            rebuild.CommandText = "INSERT INTO items_fts(items_fts) VALUES('rebuild');";
            rebuild.ExecuteNonQuery();
        }
        tx.Commit();
    }

    /// <summary>
    /// v4：按归一化 <c>source_id</c> 合并重复条目（扩展对比方案 P1-5）。
    /// 同一资源的不同 URL 变体（尾斜杠 / utm 参数 / 默认端口 / GitHub <c>tab=</c> 查询）原会被
    /// 判为多条，导致标签与笔记分裂。此处按 (source, 归一化 key) 分组，每组保留最早
    /// <c>created_at</c> 的条目，合并其标签与笔记，删除其余。幂等：重复执行结果一致。
    /// </summary>
    private static void MigrateV4(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        MergeByNormalizedKey(conn, onlyCollidingGroups: true);
        // 合并改写了 keeper 的 notes 并新增了 item_tags，但都没经过 UpsertOne，
        // 故其 search_text 仍是被合并前的旧值——不重建则「被合并进来的笔记/标签词」永久搜不到。
        RebuildSearchTextAndIndex(conn);
    }

    /// <summary>
    /// v6：批次 RW（P-118）给 <c>UriNormalizer</c> 补了三折（<c>www.github.com</c> 折进主域、
    /// github 一律 https、主域 <c>/owner/repo</c> 折小写），而 <c>ItemRepository.UpsertOne</c>
    /// 找旧行只看 <c>(source, source_id)</c>。存量行若不改键，下一次同步会按新键<b>另起一行</b>，
    /// 把旧行连同它的标签/笔记/置顶<b>永久孤立</b>。
    /// </summary>
    /// <remarks>
    /// v4 那次合并只处理"归一后撞在一起"的分组（<c>Count &gt; 1</c>），恰好漏掉 v6 要补的这一类：
    /// <b>键变了但没有双胞胎的行</b>。所以这里对每个分组都落一次规范键——单行组就是纯改键，
    /// 撞了才走合并。幂等：第二次跑时所有行已在规范形，UPDATE 写回同值，行数不变。
    /// 索引重建与 v4 一样无条件做（一次升级一趟，不为省这一趟引入"到底改没改"的判定）。
    /// </remarks>
    private static void MigrateV6(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        MergeByNormalizedKey(conn, onlyCollidingGroups: false);
        RebuildSearchTextAndIndex(conn);
    }

    /// <summary>
    /// v7：items.stale（片215·P-5B）。来源清单里已没有它、但行还留着的「失联」标记——
    /// 同步对账（<c>ItemRepository.ReconcileStaleAsync</c>）负责置位/清位，界面上标灰展示。
    /// 新行一律默认 0（在册）；<c>UpsertOne</c> 不写这列，书签回归时靠同一轮对账的 CASE 清位。
    /// ALTER 仅在列缺失时执行，幂等（口径同 <see cref="MigrateV2"/> 的 pinned）。
    /// </summary>
    private static void MigrateV7(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        if (ColumnExists(conn, "items", "stale")) return;
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "ALTER TABLE items ADD COLUMN stale INTEGER NOT NULL DEFAULT 0;";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v8：items.health（片297·P-309）。GitHub Star 的「存活健康度」分型列——stale 只说「来源清单里
    /// 已没有它」这件未分型的事实（用户取消星与仓库已死是两种命运，标灰是同一张脸），health 把成因
    /// 探出来分型（0=Unknown / 1=Alive / 2=Archived / 3=Unstarred / 4=Dead），唯一写入者＝
    /// <c>StarHealthAuditor</c>（探针预算内逐行落）。ALTER 仅在列缺失时执行，幂等（口径同
    /// <see cref="MigrateV2"/> 的 pinned）。存量行补列后必须是 0：升级那一刻谁也没被分过型，
    /// 分型要等巡检亲口说。
    /// </summary>
    private static void MigrateV8(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        if (ColumnExists(conn, "items", "health")) return;
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "ALTER TABLE items ADD COLUMN health INTEGER NOT NULL DEFAULT 0;";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v9：auto_tag_tombstones（片301·P-311 第二刀）。自动打标引擎的墓碑表——「引擎替这条
    /// 做过一次主」的持久事实（item_id 一行），读侧＝引擎候选（零标签 star）做减法：被自动
    /// 打过、标签又被清空的条目不再自动打回（用户删过就是表过态）。新建表（非加列）：
    /// 同步 upsert 完全不碰它（items 的保留列清单一张不动），条目删除后的残留行无害。
    /// <c>CREATE TABLE IF NOT EXISTS</c> 自带幂等（口径同 <see cref="MigrateV8"/> 的列缺失守卫：
    /// 缺了才建，建过就是空操作）。
    /// </summary>
    private static void MigrateV9(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS auto_tag_tombstones (
                item_id     INTEGER PRIMARY KEY,
                tagged_at   INTEGER NOT NULL
            );";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v10：star_release_baselines（片304·P-313 第一刀：③变化提醒引擎）。release 观察的基线表
    /// ——「上次见到的最新 release」的持久事实（tag 变化判据锚＋checked_at 轮转锚）。基线住
    /// 独立表而非 extra_json（每轮同步被 upsert 整体重写，基线放那儿活不过一轮同步——巡检侧
    /// 数据归巡检，同 v9 墓碑先例）。新建表（非加列）：同步 upsert 不碰、残留行无害、
    /// <c>CREATE TABLE IF NOT EXISTS</c> 自带幂等（口径同 <see cref="MigrateV9"/>）。
    /// </summary>
    private static void MigrateV10(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS star_release_baselines (
                item_id      INTEGER PRIMARY KEY,
                tag          TEXT NOT NULL,
                name         TEXT,
                published_at TEXT,
                checked_at   INTEGER NOT NULL
            );";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v11：issue_bookmarks（片317·P-317 第一刀：㉘ issue 收藏）。挂在 repo 条目上的 issue/PR 收藏行
    /// ——GitHub 自身 repo 级 star 有、issue 级收藏无＝真缺口。业务键 (item_id, kind, number)：
    /// 同一颗条目同一 issue 收一次，重复收藏＝幂等刷新（现况读数刷新、collected_at 首收不刷——首见语义）。
    /// kind 以用户贴的 URL 入口为准（'issue'/'pr'），不从回执猜改判。无外键（墓碑/基线同族：同步 upsert
    /// 不碰、条目删除后残留行无害）。<c>CREATE TABLE IF NOT EXISTS</c> 自带幂等（口径同
    /// <see cref="MigrateV9"/>）。
    /// </summary>
    private static void MigrateV11(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS issue_bookmarks (
                item_id      INTEGER NOT NULL,
                kind         TEXT NOT NULL,
                number       INTEGER NOT NULL,
                url          TEXT NOT NULL,
                title        TEXT NOT NULL,
                state        TEXT NOT NULL,
                author       TEXT,
                collected_at INTEGER NOT NULL,
                UNIQUE(item_id, kind, number)
            );";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v12：items.id 补 <c>AUTOINCREMENT</c>（片320·P-317 第四刀·随刀发现的根修）。
    /// <para>
    /// 发现：items.id 原是裸 <c>INTEGER PRIMARY KEY</c>（rowid 别名）——删掉最大 id 行后，下一条
    /// INSERT <b>复用</b>该 id（SQLite 按现存最大 rowid+1 发号）。第一刀给 issue_bookmarks 钉的
    /// 「残留行无害（id 不复用）」前提实测不成立：孤儿收藏行会在 id 被复用那一刻挂到无关的新条目头上，
    /// v9 墓碑与 v10 基线的「残留行无害」踩的是同一颗前提。
    /// </para>
    /// <para>
    /// 修法：<c>AUTOINCREMENT</c> 是 SQLite 对「rowid 只发不复用」的官方机制（sqlite_sequence 记住
    /// 发过的最大号，删行也不回退）。SQLite 不能 ALTER 加它，走标准重建：建新表→原样拷行（id 逐行
    /// 照搬，卫星行不用动）→删旧表→改名→重建 items 的 5 颗索引与 3 颗 FTS 触发器→FTS 'rebuild' 自愈。
    /// </para>
    /// <para>
    /// 防级联：连接工厂每连接 <c>foreign_keys=ON</c>，而 <c>DROP TABLE</c> 父表在外键开着时会先做
    /// 隐式 <c>DELETE</c>——item_tags/notes 的 <c>ON DELETE CASCADE</c> 会把标签与笔记全删光。
    /// 重建期间先关外键（事务外设——pragma 在事务内是空操作），收尾无条件恢复 ON。
    /// </para>
    /// <para>
    /// 发号水位：AUTOINCREMENT 只保「迁移之后」不复用；迁移前用过又删掉的号无据可查。拷行把水位
    /// 顶到现存活行最大 id，再把所有还留着证据的卫星引用（item_tags/notes/rule_runs/墓碑/基线/收藏
    /// 的 <c>MAX(item_id)</c>）一并抬高——残行指向的每个 id 都不会再发给新行，「孤儿挂错头」的窗口
    /// 从迁移起关死（连卫星行都已删干净的号无据可查，但那样的号也没有行能被挂错）。
    /// </para>
    /// <para>
    /// 幂等：新库的 items 出生即 AUTOINCREMENT（Schema.sql 同刀更新），守卫看建表语句已含
    /// AUTOINCREMENT 就跳过（口径同 v2 的列缺失守卫——新库不走重建）。
    /// </para>
    /// </summary>
    private static void MigrateV12(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        // 守卫：建表语句已含 AUTOINCREMENT（新库出生即带）就跳过——重建只为裸 rowid 的旧库而设。
        using (var guard = conn.CreateCommand())
        {
            guard.CommandText = "SELECT sql FROM sqlite_master WHERE type = 'table' AND name = 'items';";
            var ddl = guard.ExecuteScalar() as string;
            if (ddl is not null && ddl.IndexOf("AUTOINCREMENT", StringComparison.OrdinalIgnoreCase) >= 0)
                return;
        }

        // 防级联第一步：事务外关外键（pragma 在事务内是空操作）。
        using (var fkOff = conn.CreateCommand())
        {
            fkOff.CommandText = "PRAGMA foreign_keys=OFF;";
            fkOff.ExecuteNonQuery();
        }
        try
        {
            using var tx = conn.BeginImmediate();
            using (var work = conn.CreateCommand())
            {
                work.CommandText = @"
                CREATE TABLE items_v12 (
                    id              INTEGER PRIMARY KEY AUTOINCREMENT,
                    type            TEXT    NOT NULL,
                    source          TEXT    NOT NULL,
                    source_id       TEXT,
                    title           TEXT    NOT NULL DEFAULT '',
                    subtitle        TEXT    NOT NULL DEFAULT '',
                    uri             TEXT    NOT NULL DEFAULT '',
                    search_text     TEXT    NOT NULL DEFAULT '',
                    description     TEXT,
                    stars_count     INTEGER,
                    file_size       INTEGER,
                    created_at      INTEGER NOT NULL,
                    updated_at      INTEGER NOT NULL,
                    synced_at       INTEGER,
                    extra_json      TEXT,
                    hidden          INTEGER NOT NULL DEFAULT 0,
                    pinned          INTEGER NOT NULL DEFAULT 0,
                    notes           TEXT,
                    stale           INTEGER NOT NULL DEFAULT 0,
                    health          INTEGER NOT NULL DEFAULT 0
                );
                INSERT INTO items_v12 (id, type, source, source_id, title, subtitle, uri, search_text, description,
                                       stars_count, file_size, created_at, updated_at, synced_at, extra_json, hidden,
                                       pinned, notes, stale, health)
                SELECT id, type, source, source_id, title, subtitle, uri, search_text, description,
                       stars_count, file_size, created_at, updated_at, synced_at, extra_json, hidden,
                       pinned, notes, stale, health
                FROM items;
                DROP TABLE items;
                ALTER TABLE items_v12 RENAME TO items;"
                    + ItemsIndexesAndFtsTriggersDdl + @"
                INSERT INTO items_fts(items_fts) VALUES('rebuild');";
                work.ExecuteNonQuery();
            }

            // 发号水位：现存活行最大 id 之外，把所有还留着证据的卫星引用一并抬高——
            // 残行指向的每个 id 都不能再发给新行（各表可能空＝NULL，COALESCE 归 0）。
            // DELETE 再 INSERT 是为了让「rename 没跟着改名」的旧水位行也不留：水位只有一颗主人。
            using (var seed = conn.CreateCommand())
            {
                seed.CommandText = @"
                DELETE FROM sqlite_sequence WHERE name IN ('items', 'items_v12');
                INSERT INTO sqlite_sequence(name, seq) VALUES ('items',
                    MAX(
                        (SELECT COALESCE(MAX(id), 0) FROM items),
                        (SELECT COALESCE(MAX(item_id), 0) FROM item_tags),
                        (SELECT COALESCE(MAX(item_id), 0) FROM notes),
                        (SELECT COALESCE(MAX(item_id), 0) FROM rule_runs),
                        (SELECT COALESCE(MAX(item_id), 0) FROM auto_tag_tombstones),
                        (SELECT COALESCE(MAX(item_id), 0) FROM star_release_baselines),
                        (SELECT COALESCE(MAX(item_id), 0) FROM issue_bookmarks)
                    ));";
                seed.ExecuteNonQuery();
            }
            tx.Commit();
        }
        finally
        {
            // 无条件恢复：连接工厂的口径是每连接 foreign_keys=ON，这一连接后面还要跑别的话。
            using (var fkOn = conn.CreateCommand())
            {
                fkOn.CommandText = "PRAGMA foreign_keys=ON;";
                fkOn.ExecuteNonQuery();
            }
        }
    }

    /// <summary>
    /// v13：建 <c>gist_bookmarks</c>（gist 收藏・P-318）。<c>CREATE TABLE IF NOT EXISTS</c> 幂等
    /// ——旧库执行到此即补挂，新库随 Schema.sql 出生已带、此处空过。无存量行要搬、无列要改。
    /// </summary>
    private static void MigrateV13(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
        CREATE TABLE IF NOT EXISTS gist_bookmarks (
            gist_id      TEXT PRIMARY KEY,
            url          TEXT NOT NULL,
            description  TEXT,
            owner        TEXT,
            is_public    INTEGER NOT NULL DEFAULT 1,
            file_names   TEXT NOT NULL DEFAULT '[]',
            updated_at   INTEGER,
            collected_at INTEGER NOT NULL
        );";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v14：star_release_baselines.etag（片352·P-309 错峰缓存小刀）。release 观察的条件请求缓存锚
    /// ——上一轮 200/404 回执的 ETag 原文，下一轮 <c>If-None-Match</c> 原样回传，命中 304 零配额
    /// （GitHub 不计 304）。「没变化」是 release 观察的常态，这颗列是轮转轮询的省配额主力。
    /// 存量基线行补列后必须是 NULL：没缓存就是没缓存（下一轮全量问），不许拿猜测值硬凑。
    /// ALTER 仅在列缺失时执行，幂等（口径同 <see cref="MigrateV8"/> 的 health）。
    /// </summary>
    private static void MigrateV14(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        if (ColumnExists(conn, "star_release_baselines", "etag")) return;
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "ALTER TABLE star_release_baselines ADD COLUMN etag TEXT;";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v15：items.auto_tagged（片357·P-311 第五刀・打标来源位）。1＝标签还是自动打标引擎放的那套
    /// （没被手动动过）——条目卡那枚「自动」徽标的唯一判据；0＝没打过，或被用户动过一次
    /// （「动过一次就以用户为准」，清位者是全部手动标签写路径）。存量行补列后必须是 0：
    /// 旧库没有这列就是「无从谈起」，绝不回头翻墓碑表倒推（墓碑只说「引擎打过」，用户
    /// 清空后又手打的情况它分不出来，徽标会指鹿为马）。ALTER 仅在列缺失时执行，幂等
    /// （口径同 <see cref="MigrateV8"/> 的 health）。
    /// </summary>
    private static void MigrateV15(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        if (ColumnExists(conn, "items", "auto_tagged")) return;
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "ALTER TABLE items ADD COLUMN auto_tagged INTEGER NOT NULL DEFAULT 0;";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v16：items.last_opened_at（片368·P-325 ⑥「被遗忘的 star」）。最近一次打开时刻的 Unix 秒——
    /// 「最久未打开」排序（sort.forgotten）的锚。存量行补列后必须是 NULL：旧库没有这列就是
    /// 「从未打开过」＝最被遗忘，绝不拿 created_at/updated_at 硬凑（收藏/更新是别的事，打开才是
    /// 打开）。ALTER 仅在列缺失时执行，幂等（口径同 <see cref="MigrateV15"/>）。
    /// </summary>
    private static void MigrateV16(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        if (ColumnExists(conn, "items", "last_opened_at")) return;
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "ALTER TABLE items ADD COLUMN last_opened_at INTEGER;";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v17：items.lifecycle（片371·P-327 ㉚「生命周期状态机」）。用户对条目的生命周期标注——
    /// NULL＝未设（缺省即「全新」，不为缺省造显式态）；四值白名单 studied/using/archived/dropped
    /// （研究过/在用/归档/放弃）。存量行补列后必须是 NULL：旧库没有这列就是「还没标过」，
    /// 绝不拿 health（GitHub 侧仓库归档分型）或 hidden 硬凑——那是别的字段说别的事。
    /// ALTER 仅在列缺失时执行，幂等（口径同 <see cref="MigrateV16"/>）。
    /// </summary>
    private static void MigrateV17(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        if (ColumnExists(conn, "items", "lifecycle")) return;
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "ALTER TABLE items ADD COLUMN lifecycle TEXT;";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v18：release_notes（片375·P-329 ㉙「版本锚定笔记」）。钉在 (条目, 版本 tag) 上的用户手写
    /// 笔记——「v2.0 架构值得学」钉在版本上。业务键 (item_id, tag)：同一颗条目同一版本一条，
    /// 重钉＝更新（updated_at 刷新——用户手写数据没有首见语义）。锚是 tag 字符串而非基线行外键
    /// （基线一颗条目一行随轮转被整写覆盖，笔记要活过覆盖）。无外键（墓碑/基线/收藏同族：同步
    /// upsert 不碰、条目删除后残留行无害）。<c>CREATE TABLE IF NOT EXISTS</c> 自带幂等
    /// （口径同 <see cref="MigrateV9"/>；新库随 Schema.sql 出生已带，此处空过）。
    /// </summary>
    private static void MigrateV18(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS release_notes (
                item_id     INTEGER NOT NULL,
                tag         TEXT NOT NULL,
                note        TEXT NOT NULL,
                updated_at  INTEGER NOT NULL,
                UNIQUE(item_id, tag)
            );";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v19：star_readme_snapshots（片381·P-335 ㉖「离线快照资料馆」第一刀）。README 离线快照的
    /// <b>行</b>（档的状态账）：一颗条目最多一行＝幂等锚。内容本体在盘上（ReadmeArchive 档库），
    /// 这里只记三件事——盘上档的字节数（0＝问过、当时没有 README）、ETag 缓存锚（If-None-Match
    /// 原文）、fetched_at 轮转锚（「最久没拉的先拉」）。行住独立表而非 extra_json（基线/墓碑同族
    /// 口径——extra_json 每轮同步被 upsert 整体重写，放那儿活不过一轮）。无外键、同步 upsert
    /// 不碰这张表；条目删除后残留行无害（读侧只对活条目 JOIN，id 不复用）。
    /// <c>CREATE TABLE IF NOT EXISTS</c> 自带幂等（口径同 <see cref="MigrateV18"/>；
    /// 新库随 Schema.sql 出生已带，此处空过）。
    /// </summary>
    private static void MigrateV19(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS star_readme_snapshots (
                item_id      INTEGER PRIMARY KEY,
                byte_length  INTEGER NOT NULL,
                etag         TEXT,
                fetched_at   INTEGER NOT NULL
            );";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v20：item_excerpts（片384·P-336 ㉗「摘抄关联」）。研究某项目时复制的关键代码片段挂条目：
    /// 一行＝一段摘抄。id 自增主键（AUTOINCREMENT——删除后不复用，清单按「新挂的在前」排）；
    /// 无 UNIQUE（同条目多段摘抄按时间排，重复拦截是摘抄面的判据，这一层只管存）；无外键、
    /// 同步 upsert 不碰（墓碑/基线/收藏/release_notes 同族口径）；条目删除后残留行无害
    /// （读侧只对活条目查，id 不复用）。<c>CREATE TABLE IF NOT EXISTS</c> 自带幂等
    /// （口径同 <see cref="MigrateV18"/>；新库随 Schema.sql 出生已带，此处空过）。
    /// </summary>
    private static void MigrateV20(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS item_excerpts (
                id          INTEGER PRIMARY KEY AUTOINCREMENT,
                item_id     INTEGER NOT NULL,
                content     TEXT NOT NULL,
                created_at  INTEGER NOT NULL
            );
            CREATE INDEX IF NOT EXISTS idx_item_excerpts_item ON item_excerpts(item_id, id DESC);";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v21：summary_caches（片393·P-337 ㉜「总结缓存」第四刀）。AI 摘要那句话的缓存行——
    /// 一颗条目最多一行（item_id 主键＝幂等锚）。材料指纹（material_key）对得上＝缓存有效
    /// （命中零 token——「重复开窗白问一遍」正是这颗刀要省的那笔），对不上＝重生成并整行覆盖。
    /// 行住独立表而非 extra_json（快照/墓碑同族口径——extra_json 每轮同步被 upsert 整体重写，
    /// 放那儿活不过一轮）。无外键、同步 upsert 不碰；条目删除后残留行无害（读侧只对活条目查
    /// ＋指纹对不上不认，id 不复用）。不进备份包（可再生物：换机/换模型/改提示词，旧句都该
    /// 重新生成而不是被还原回来）。<c>CREATE TABLE IF NOT EXISTS</c> 自带幂等
    /// （口径同 <see cref="MigrateV20"/>；新库随 Schema.sql 出生已带，此处空过）。
    /// </summary>
    private static void MigrateV21(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS summary_caches (
                item_id      INTEGER PRIMARY KEY,
                summary      TEXT NOT NULL,
                material_key TEXT NOT NULL,
                generated_at INTEGER NOT NULL
            );";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v22：ai_chat_turns（片395·P-337 ㉜「问答历史跨会话」第五刀）。AI 问答成了的轮一行一对
    /// （question＋answer）：开窗全量回放（id 升序＝时间序），关窗不再是研究脉络的断点。失败轮
    /// 不落库（与「只有成了的轮才进上下文」同一口径）；无 UNIQUE（同一问可以再问——追问不是
    /// 重复拦截面）；无外键、同步 upsert 不碰；条目删除后残留行无害（读侧只对活条目查，
    /// id 不复用）。FTS 不进（对话不是检索面）；总结缓存另一张表（开场白不是对话轮）。
    /// <c>CREATE TABLE IF NOT EXISTS</c> 自带幂等（口径同 <see cref="MigrateV21"/>；
    /// 新库随 Schema.sql 出生已带，此处空过）。
    /// </summary>
    private static void MigrateV22(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS ai_chat_turns (
                id          INTEGER PRIMARY KEY AUTOINCREMENT,
                item_id     INTEGER NOT NULL,
                question    TEXT NOT NULL,
                answer      TEXT NOT NULL,
                created_at  INTEGER NOT NULL
            );
            CREATE INDEX IF NOT EXISTS idx_ai_chat_turns_item ON ai_chat_turns(item_id, id);";
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// v23：item_boards（片397·P-336 ㉗ 第五刀「条目画板」）。板↔条目归属的映射行——
    /// 「这块板是研究那颗条目时画的」。UNIQUE(item_id, scene_id)＝幂等锚（同一块板重复
    /// 挂同一颗条目被 INSERT OR IGNORE 挡下）；无自增 id（双键本身就是身份——解除按双键
    /// 删，清单序靠 created_at）；无外键、同步 upsert 不碰；条目删除后残留行无害
    /// （读侧只对活条目查）；板档删掉后残留行无害（面里照实说「盘上没有这块板」，只给
    /// 解除不给打开）。FTS 不进（板自己的字已在板那颗 items 行里——BoardSceneIndex 那条
    /// 路；这张表只管归属导航）。<c>CREATE TABLE IF NOT EXISTS</c> 自带幂等
    /// （口径同 <see cref="MigrateV22"/>；新库随 Schema.sql 出生已带，此处空过）。
    /// </summary>
    private static void MigrateV23(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS item_boards (
                item_id    INTEGER NOT NULL,
                scene_id   TEXT    NOT NULL,
                created_at INTEGER NOT NULL,
                UNIQUE(item_id, scene_id)
            );
            CREATE INDEX IF NOT EXISTS idx_item_boards_item ON item_boards(item_id, created_at);";
        cmd.ExecuteNonQuery();
    }

    /// <summary>items 的 5 颗索引与 3 颗 FTS 触发器（Schema.sql 同款原文）：新库随 Schema.sql 出生，
    /// v12 重建旧库后由 <see cref="MigrateV12"/> 补挂——两处的正文必须是同一句 DDL。</summary>
    private const string ItemsIndexesAndFtsTriggersDdl = @"
                CREATE INDEX IF NOT EXISTS idx_items_type_source ON items(type, source);
                CREATE INDEX IF NOT EXISTS idx_items_stars       ON items(stars_count) WHERE stars_count IS NOT NULL;
                CREATE INDEX IF NOT EXISTS idx_items_updated     ON items(updated_at);
                CREATE INDEX IF NOT EXISTS idx_items_hidden      ON items(hidden);
                CREATE UNIQUE INDEX IF NOT EXISTS idx_items_source ON items(source, source_id);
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
                END;";

    /// <summary>
    /// 按 <c>(source, Normalize(source_id))</c> 分组合并，并把每组的 keeper 落到规范键上。
    /// <paramref name="onlyCollidingGroups"/> 为 true 时只处理撞在一起的多行组（v4 的原口径），
    /// 为 false 时单行组也改键（v6：键变了但没撞上的行也必须改，否则下次同步另起一行）。
    /// </summary>
    private static void MergeByNormalizedKey(Microsoft.Data.Sqlite.SqliteConnection conn, bool onlyCollidingGroups)
    {
        var rows = new List<(long Id, string Source, string SourceId, long CreatedAt, string? Notes, bool Hidden, bool Pinned)>();
        using (var sel = conn.CreateCommand())
        {
            sel.CommandText = "SELECT id, source, source_id, created_at, notes, hidden, pinned FROM items WHERE source_id IS NOT NULL;";
            using var reader = sel.ExecuteReader();
            while (reader.Read())
            {
                rows.Add((
                    reader.GetInt64(0),
                    reader.GetString(1),
                    reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                    reader.GetInt64(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4),
                    reader.GetInt64(5) != 0,
                    reader.GetInt64(6) != 0));
            }
        }

        // 仅对出现重复的分组合并（非 http(s) 源的 key 等于原 source_id，本就是去重）；
        // v6 口径下单行组也要过一遍——它的键可能已经换了规范形，只是没有双胞胎。
        var groups = rows
            .GroupBy(r => (r.Source, StarMark.Abstractions.UriNormalizer.Normalize(r.SourceId)))
            .Where(g => g.Count() > 1 || !onlyCollidingGroups)
            .ToList();
        if (groups.Count == 0) return;

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        using var tx = conn.BeginImmediate();
        foreach (var g in groups)
        {
            // keeper = 最早 created_at（并列取最小 id），其余为待删除的重复项
            var keeper = g.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).First();
            var normKey = StarMark.Abstractions.UriNormalizer.Normalize(keeper.SourceId);

            // hidden/pinned 是逐条用户状态，合并只搬标签+笔记、其余 dup 一律 DELETE，
            // 会把"用户当初隐藏的正是那条 URL 变体"的意图静默抹掉（升级后条目重新现身 / 丢置顶）。
            // 删除前对整个分组 OR 归并到 keeper：OR 单调故幂等，重复执行结果一致。
            var keepHidden = g.Any(r => r.Hidden);
            var keepPinned = g.Any(r => r.Pinned);

            foreach (var dup in g.Where(r => r.Id != keeper.Id))
            {
                // 合并标签：把 dup 的标签关联到 keeper（INSERT OR IGNORE 防重复）
                using (var move = conn.CreateCommand())
                {
                    move.CommandText = @"
                        INSERT OR IGNORE INTO item_tags(item_id, tag_id, created_at)
                        SELECT @keeper, it.tag_id, @now
                        FROM item_tags it
                        WHERE it.item_id = @dup;";
                    move.Parameters.AddWithValue("@keeper", keeper.Id);
                    move.Parameters.AddWithValue("@dup", dup.Id);
                    move.Parameters.AddWithValue("@now", now);
                    move.ExecuteNonQuery();
                }

                // 合并笔记：keeper 为空，或 dup 的笔记更长时采用 dup 的笔记
                // （非空冲突保留较长者，见扩展对比方案 P1-5）
                bool keeperEmpty = string.IsNullOrEmpty(keeper.Notes);
                bool dupLonger = !string.IsNullOrEmpty(dup.Notes)
                    && dup.Notes!.Length > (keeper.Notes?.Length ?? 0);
                if (keeperEmpty || dupLonger)
                {
                    using (var upd = conn.CreateCommand())
                    {
                        upd.CommandText = "UPDATE items SET notes = @n WHERE id = @id;";
                        // dup.Notes 可能为 null：Microsoft.Data.Sqlite 对 Value=null 的参数是
                        // 抛 "Value must be set."，必须显式传 DBNull.Value 表示 SQL NULL。
                        upd.Parameters.AddWithValue("@n", (object?)dup.Notes ?? DBNull.Value);
                        upd.Parameters.AddWithValue("@id", keeper.Id);
                        upd.ExecuteNonQuery();
                        keeper.Notes = dup.Notes;
                    }
                }

                // 删除 dup：ON DELETE CASCADE 清 item_tags，FTS 触发器维护索引
                using (var del = conn.CreateCommand())
                {
                    del.CommandText = "DELETE FROM items WHERE id = @id;";
                    del.Parameters.AddWithValue("@id", dup.Id);
                    del.ExecuteNonQuery();
                }
            }

            // keeper 的 source_id 归一到标准键，使后续同步直接合并而非再分裂；
            // 同时把整组的 hidden/pinned OR 结果落回 keeper，防止删 dup 时丢掉这份用户状态。
            using (var upd = conn.CreateCommand())
            {
                upd.CommandText = "UPDATE items SET source_id = @k, hidden = @h, pinned = @p WHERE id = @id;";
                upd.Parameters.AddWithValue("@k", normKey);
                upd.Parameters.AddWithValue("@h", keepHidden ? 1 : 0);
                upd.Parameters.AddWithValue("@p", keepPinned ? 1 : 0);
                upd.Parameters.AddWithValue("@id", keeper.Id);
                upd.ExecuteNonQuery();
            }
        }
        tx.Commit();
    }

    private static bool ColumnExists(Microsoft.Data.Sqlite.SqliteConnection conn, string table, string column)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = @col;";
        cmd.Parameters.AddWithValue("@col", column);
        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    }

    private static string LoadEmbeddedSchema()
    {
        var asm = Assembly.GetExecutingAssembly();
        // 嵌入资源名：命名空间.文件名
        var resourceName = "StarMark.Data.Schema.sql";
        using var stream = asm.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"嵌入资源 {resourceName} 未找到");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static void WriteSchemaVersion(Microsoft.Data.Sqlite.SqliteConnection conn, int version)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO sync_state(key, value) VALUES('schema_version', @v)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
        cmd.Parameters.AddWithValue("@v", version.ToString());
        cmd.ExecuteNonQuery();
    }
}
