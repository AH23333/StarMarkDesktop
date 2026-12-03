#nullable enable
using System;
using System.IO;
using Microsoft.Data.Sqlite;
using Xunit;
using StarMark.Data;

namespace StarMark.Tests;

/// <summary>
/// MigrationRunner 的版本闸门行为：EnsureSchema 幂等建库，且绝不把 schema_version 倒拨。
/// </summary>
public sealed class MigrationRunnerTests : IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;

    public MigrationRunnerTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"starmark_mig_{Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
    }

    public void Dispose() { try { File.Delete(_dbPath); } catch { } }

    private int ReadVersion()
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM sync_state WHERE key = 'schema_version';";
        var obj = cmd.ExecuteScalar();
        return int.TryParse(obj?.ToString(), out var v) ? v : -1;
    }

    private void WriteVersion(int version)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO sync_state(key, value) VALUES('schema_version', @v)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
        cmd.Parameters.AddWithValue("@v", version.ToString());
        cmd.ExecuteNonQuery();
    }

    [Fact]
    public void EnsureSchema_FreshDb_WritesCurrentVersion()
    {
        new MigrationRunner(_factory).EnsureSchema();

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>
    /// AM-1 回归：应用降级（新版建库、旧二进制打开）时，库里存的 schema_version 会高于
    /// 本二进制的 CurrentVersion。旧实现无条件写回 CurrentVersion，把版本号倒拨，
    /// 掩盖"库结构比二进制更新"的事实，并可能在下次升级误重跑已执行过的迁移。
    /// 修复后：version ≥ CurrentVersion 时不动 schema_version。
    /// </summary>
    [Fact]
    public void EnsureSchema_WhenStoredVersionNewer_IsNotRewound()
    {
        // 先建库（写入 schema_version=CurrentVersion），再人为拔高到"未来版本"
        new MigrationRunner(_factory).EnsureSchema();
        const int future = MigrationRunner.CurrentVersion + 95; // 99
        WriteVersion(future);
        Assert.Equal(future, ReadVersion());

        new MigrationRunner(_factory).EnsureSchema();

        Assert.Equal(future, ReadVersion()); // 不得被倒拨回 CurrentVersion
    }

    private void Exec(string sql)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private T Scalar<T>(string sql)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var obj = cmd.ExecuteScalar();
        return (T)Convert.ChangeType(obj!, typeof(T));
    }

    /// <summary>原值版 <see cref="Scalar{T}"/>：NULL 列要的是 <see cref="System.DBNull.Value"/> 这颗原值
    /// （<c>Convert.ChangeType</c> 吃不下 DBNull），补列后「真的是 NULL」的断言用它。</summary>
    private object? ScalarRaw(string sql)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }

    /// <summary>
    /// 契约护栏：MigrateV4 按归一化 source_id 合并重复条目时，必须把整组的用户状态
    /// （hidden / pinned）与更长笔记、标签关联，全部 OR/合并回「最早 created_at」的 keeper，
    /// 只删 URL 变体不丢用户意图。此路径每次从 &lt;v4 升级都会跑，且回归会静默删除用户数据——
    /// 此前完全无测。构造两条归一后同键的 github_star（尾斜杠 vs tab= 查询）验证：
    /// keeper 保留、dup 删除、hidden/pinned OR 落到 keeper、空笔记被 dup 长笔记填充、source_id 归一。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV4_MergesDuplicatesPreservingUserState()
    {
        new MigrationRunner(_factory).EnsureSchema(); // 建表

        // keeper：URL 带尾斜杠，created_at 更早(100)，用户未隐藏/未置顶、无笔记
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(1,'github_star','github','https://github.com/foo/bar/','A','A',100,100,0,0,'');");
        // dup：tab= 查询变体（归一后与 keeper 同键），created_at 更晚(200)，但用户把隐藏/置顶/笔记都留在了这条上
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(2,'github_star','github','https://github.com/foo/bar?tab=issues','B','B',200,200,1,1,'这是较长的一条笔记');");
        // 标签挂在 dup 上
        Exec("INSERT INTO tags(id,name,created_at) VALUES(1,'work',1);");
        Exec("INSERT INTO item_tags(item_id,tag_id,created_at) VALUES(2,1,1);");

        // 回退到 v3 触发 v4 合并
        WriteVersion(3);
        new MigrationRunner(_factory).EnsureSchema();

        // 只剩 keeper（id=1），dup 被删
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM items;"));
        Assert.Equal(1, Scalar<long>("SELECT id FROM items;"));
        // 用户状态整组 OR 归并到 keeper（原本只在 dup 上的 hidden/pinned 未丢）
        Assert.Equal(1, Scalar<long>("SELECT hidden FROM items WHERE id=1;"));
        Assert.Equal(1, Scalar<long>("SELECT pinned FROM items WHERE id=1;"));
        // keeper 空笔记被 dup 的长笔记填充
        Assert.Equal("这是较长的一条笔记",
            Scalar<string>("SELECT notes FROM items WHERE id=1;"));
        // keeper 的 source_id 归一到标准键（尾斜杠与 tab= 均被剥除）
        Assert.Equal("https://github.com/foo/bar",
            Scalar<string>("SELECT source_id FROM items WHERE id=1;"));
        // 标签关联随合并搬到 keeper
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM item_tags WHERE item_id=1 AND tag_id=1;"));
    }

    /// <summary>
    /// 批次 RW（P-118）v6 要补的那一类：<b>键变了、但没有双胞胎的行</b>。
    /// <para>
    /// <c>ItemRepository.UpsertOne</c> 找旧行只看 <c>(source, source_id)</c>，而它写库前会先把
    /// source_id 过一遍 <c>Normalize</c>。RW 之后规范形变成 <c>https://github.com/foo/bar</c>，
    /// 但库里那行存量 <c>https://www.github.com/Foo/Bar</c> 没人改 ⇒ 下一次同步按新键<b>另起一行</b>，
    /// 旧行连同它的标签/笔记/置顶被永久孤立（v4 只合并"归一后撞上"的组，恰好漏掉这种单行组）。
    /// </para>
    /// 这条不测"合并"，只测"改键且不丢用户状态"——id 不变、标签还在、笔记还在。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV6_RenamesOrphanedKeyWithoutLosingUserState()
    {
        new MigrationRunner(_factory).EnsureSchema();

        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(7,'github_star','github','https://www.github.com/Foo/Bar','A','A',100,100,1,0,'留在旧键上的笔记');");
        Exec("INSERT INTO tags(id,name,created_at) VALUES(3,'keepme',1);");
        Exec("INSERT INTO item_tags(item_id,tag_id,created_at) VALUES(7,3,1);");

        WriteVersion(5);                                   // 只触发 v6
        new MigrationRunner(_factory).EnsureSchema();

        Assert.Equal("https://github.com/foo/bar",
            Scalar<string>("SELECT source_id FROM items WHERE id=7;"));
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM items;"));
        Assert.Equal(1, Scalar<long>("SELECT hidden FROM items WHERE id=7;"));
        Assert.Equal("留在旧键上的笔记", Scalar<string>("SELECT notes FROM items WHERE id=7;"));
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM item_tags WHERE item_id=7 AND tag_id=3;"));
    }

    /// <summary>
    /// v6 的另一半：RW 之后 <c>http://</c> 与 <c>https://</c> 两种写法<b>撞成同键</b>了，
    /// 必须按 v4 那套合并口径收（keeper＝最早 created_at、标签并、笔记取长、hidden/pinned 整组 OR），
    /// 而不是留下两行让"疑似重复"继续误报。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV6_MergesVariantsThatNewlyCollide()
    {
        new MigrationRunner(_factory).EnsureSchema();

        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(1,'github_star','github','http://github.com/foo/bar','A','A',100,100,0,0,'');");
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(2,'github_star','github','https://github.com/Foo/Bar','B','B',200,200,0,1,'较长的一条笔记');");
        Exec("INSERT INTO tags(id,name,created_at) VALUES(1,'work',1);");
        Exec("INSERT INTO item_tags(item_id,tag_id,created_at) VALUES(2,1,1);");

        WriteVersion(5);
        new MigrationRunner(_factory).EnsureSchema();

        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM items;"));
        Assert.Equal(1, Scalar<long>("SELECT id FROM items;"));                    // 留最早那条
        Assert.Equal("https://github.com/foo/bar",
            Scalar<string>("SELECT source_id FROM items WHERE id=1;"));
        Assert.Equal(1, Scalar<long>("SELECT pinned FROM items WHERE id=1;"));      // 整组 OR
        Assert.Equal("较长的一条笔记", Scalar<string>("SELECT notes FROM items WHERE id=1;"));
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM item_tags WHERE item_id=1 AND tag_id=1;"));
    }

    /// <summary>
    /// v6 幂等：所有行已在规范形时，第二次跑不得再改任何东西
    /// （"改键数为 0 ⇒ 连索引重建都不触发"这条也顺带钉住——它防的是每次启动都全表重算）。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV6_IsIdempotent()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(1,'github_star','github','https://www.github.com/Foo/Bar','A','A',100,100,0,0,'');");

        WriteVersion(5);
        new MigrationRunner(_factory).EnsureSchema();
        var first = Scalar<string>("SELECT source_id FROM items WHERE id=1;");

        WriteVersion(5);                                            // 再逼 v6 跑一遍
        new MigrationRunner(_factory).EnsureSchema();

        Assert.Equal("https://github.com/foo/bar", first);
        Assert.Equal(first, Scalar<string>("SELECT source_id FROM items WHERE id=1;"));
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM items;"));
    }

    /// <summary>
    /// v6 的边界：<b>非 http(s) 的键一个都不许动</b>。
    /// <c>trending-bookmark:{owner/repo}</c> 是热榜"收进收藏"的业务键，删除按
    /// <c>(source, source_id)</c> 精确匹配（<c>TrendingItemDraft</c> 的注释就是为此写的）；
    /// 本地文件键是 <c>LocalFileIdentity</c> 的 16 位十六进制串。两者一旦被顺手折成小写，
    /// 下一次"取消收藏"就匹配不到行——<b>条目再也删不掉</b>，比多出一行严重得多。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV6_LeavesNonHttpSourceIdsAlone()
    {
        new MigrationRunner(_factory).EnsureSchema();
        var fileKey = StarMark.Abstractions.LocalFileIdentity.SourceIdForPath(@"C:\Users\me\报告.txt");

        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(1,'bookmark','trending-bookmark:PowerShell/PowerShell','PowerShell/PowerShell','A','A',100,100,0,0,'');");
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(2,'file','local',@k,'B','B',100,100,0,0,'');"
             .Replace("@k", "'" + fileKey + "'"));

        WriteVersion(5);
        new MigrationRunner(_factory).EnsureSchema();

        Assert.Equal("PowerShell/PowerShell", Scalar<string>("SELECT source_id FROM items WHERE id=1;"));
        Assert.Equal(fileKey, Scalar<string>("SELECT source_id FROM items WHERE id=2;"));
        Assert.Equal(2, Scalar<long>("SELECT COUNT(*) FROM items;"));   // 没被错并
    }

    /// <summary>
    /// 片215·P-5B 的 v7：给<b>旧二进制建的库</b>补 <c>items.stale</c> 列。
    /// <c>Schema.sql</c> 的 <c>CREATE TABLE IF NOT EXISTS</c> 不会给已存在的表补列——
    /// 旧库升级这条路只能靠 MigrateV7 的 ALTER。存量行补列后必须是 0（一个不标）：
    /// 升级那一刻谁也不「失联」，失联要等下一轮同步对账亲口说。
    /// <para>
    /// 老库的造法：先建一座<b>新形状</b>的库，再 <c>ALTER TABLE … DROP COLUMN stale</c>
    /// 人为退回 v6 的形状（比手写旧 DDL 逼真：FTS 触发器、索引、其余列与真实 v6 库一致，
    /// 也不会造出「行在库、FTS 没那行」这种真实库不存在的形状——那会让 MigrateV3 的
    /// UPDATE 触发 FTS delete 报 malformed）。
    /// </para>
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV7_AddsStaleColumnToPreV7Databases()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec("ALTER TABLE items DROP COLUMN stale;");                      // 退回 v6：只剩 stale 没补
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(1,'bookmark','chrome','k1','A','A',100,100,1,1,'存量笔记');");

        WriteVersion(6);
        new MigrationRunner(_factory).EnsureSchema();                      // v6 → v7：只有 MigrateV7 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT stale FROM items WHERE id=1;"));          // 存量行一个不标
        Assert.Equal(1, Scalar<long>("SELECT hidden FROM items WHERE id=1;"));         // 用户状态原样
        Assert.Equal("存量笔记", Scalar<string>("SELECT notes FROM items WHERE id=1;"));

        // 幂等：再跑一遍不许动（ColumnExists 守卫；没有守卫的第二次 ALTER 会直接炸库）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(0, Scalar<long>("SELECT stale FROM items WHERE id=1;"));
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>
    /// v7 的另一半：新库的 stale 列随 <c>Schema.sql</c> 出生（双轨），不写这列的新行默认 0。
    /// </summary>
    [Fact]
    public void EnsureSchema_FreshDb_StaleColumnShipsWithSchemaSql()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at)
               VALUES(1,'bookmark','chrome','k1','A','A',1,1);");

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT stale FROM items WHERE id=1;"));
    }

    /// <summary>
    /// 片297·P-309 的 v8：给<b>旧二进制建的库</b>补 <c>items.health</c> 列。
    /// 造法同 v7 那条：新形状建库再 <c>DROP COLUMN</c> 人为退回 v7 形状。存量行补列后必须是 0
    /// （一个不分型——分型要等巡检亲口说），用户状态原样，幂等重跑不炸（ColumnExists 守卫）。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV8_AddsHealthColumnToPreV8Databases()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec("ALTER TABLE items DROP COLUMN health;");                     // 退回 v7：只剩 health 没补
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(1,'github_star','github','repo-123','A','A',100,100,1,1,'存量笔记');");

        WriteVersion(7);
        new MigrationRunner(_factory).EnsureSchema();                      // v7 → v8：只有 MigrateV8 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT health FROM items WHERE id=1;"));           // 存量行一个不分型
        Assert.Equal(1, Scalar<long>("SELECT hidden FROM items WHERE id=1;"));           // 用户状态原样
        Assert.Equal("存量笔记", Scalar<string>("SELECT notes FROM items WHERE id=1;"));

        // 幂等：再跑一遍不许动（ColumnExists 守卫；没有守卫的第二次 ALTER 会直接炸库）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(0, Scalar<long>("SELECT health FROM items WHERE id=1;"));
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>v8 的另一半：新库的 health 列随 <c>Schema.sql</c> 出生（双轨），不写这列的新行默认 0。</summary>
    [Fact]
    public void EnsureSchema_FreshDb_HealthColumnShipsWithSchemaSql()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at)
               VALUES(1,'github_star','github','repo-123','A','A',1,1);");

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT health FROM items WHERE id=1;"));
    }

    /// <summary>
    /// 片301·P-311 第二刀的 v9：给<b>旧二进制建的库</b>补 <c>auto_tag_tombstones</c> 表。
    /// 造法＝DROP TABLE 人为退回 v8 形状（新表不像新列能 DROP COLUMN——建表迁移的退法）。
    /// 幂等重跑不炸（CREATE TABLE IF NOT EXISTS）。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV9_AddsTombstoneTableToPreV9Databases()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec("DROP TABLE auto_tag_tombstones;");                           // 退回 v8：墓碑表没建
        WriteVersion(8);
        new MigrationRunner(_factory).EnsureSchema();                      // v8 → v9：只有 MigrateV9 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='auto_tag_tombstones';"));

        // 幂等：再跑一遍不许炸（IF NOT EXISTS；没有守卫的第二次 CREATE 才会报 already exists）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>v9 的另一半：新库的墓碑表随 <c>Schema.sql</c> 出生（双轨）——出生即空，
    /// 引擎第一轮把每个真打上的条目各记一行。</summary>
    [Fact]
    public void EnsureSchema_FreshDb_TombstoneTableShipsWithSchemaSql()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT COUNT(*) FROM auto_tag_tombstones;"));
    }

    /// <summary>
    /// 片304·P-313 第一刀的 v10：给<b>旧二进制建的库</b>补 <c>star_release_baselines</c> 表。
    /// 造法＝DROP TABLE 人为退回 v9 形状（建表迁移的退法，同 v9 例）。幂等重跑不炸。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV10_AddsReleaseBaselineTableToPreV10Databases()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec("DROP TABLE star_release_baselines;");                        // 退回 v9：基线表没建
        WriteVersion(9);
        new MigrationRunner(_factory).EnsureSchema();                      // v9 → v10：只有 MigrateV10 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='star_release_baselines';"));

        // 幂等：再跑一遍不许炸（IF NOT EXISTS；没有守卫的第二次 CREATE 才会报 already exists）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>v10 的另一半：新库的基线表随 <c>Schema.sql</c> 出生（双轨）——出生即空，
    /// 观察器第一轮把每颗问到答案的 star 各记一行。</summary>
    [Fact]
    public void EnsureSchema_FreshDb_ReleaseBaselineTableShipsWithSchemaSql()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT COUNT(*) FROM star_release_baselines;"));
    }

    /// <summary>
    /// 片317·P-317 第一刀的 v11：给<b>旧二进制建的库</b>补 <c>issue_bookmarks</c> 表。
    /// 造法＝DROP TABLE 人为退回 v10 形状（建表迁移的退法，同 v9/v10 例）。幂等重跑不炸。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV11_AddsIssueBookmarkTableToPreV11Databases()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec("DROP TABLE issue_bookmarks;");                               // 退回 v10：收藏表没建
        WriteVersion(10);
        new MigrationRunner(_factory).EnsureSchema();                      // v10 → v11：只有 MigrateV11 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='issue_bookmarks';"));

        // 幂等：再跑一遍不许炸（IF NOT EXISTS；没有守卫的第二次 CREATE 才会报 already exists）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>v11 的另一半：新库的收藏表随 <c>Schema.sql</c> 出生（双轨）——出生即空，
    /// 收藏动作第一轮把每颗收进来的 issue 各记一行。</summary>
    [Fact]
    public void EnsureSchema_FreshDb_IssueBookmarkTableShipsWithSchemaSql()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT COUNT(*) FROM issue_bookmarks;"));
    }

    /// <summary>
    /// 片320·P-317 第四刀的 v12（旧库轨）：把 items 换成 <c>AUTOINCREMENT</c> 形——
    /// 裸 rowid 删掉最大 id 后下一条 INSERT 复用该 id，卫星表的「残留行无害（id 不复用）」
    /// 全押在这颗保证上（发现＝同刀 SyncCoordinator 那颗同步收尾清扫的原始红灯）。
    /// 造法：新形状建库后把 items 换回裸 rowid 版（退形 SQL 与 MigrateV12 的重建互为镜像——
    /// 拷行走 FK 关着的旧口径：退形时行还没插，DROP 不级联）。验证钉四样：行与用户状态原样、
    /// 卫星引用抬水位、删最大后新行不复用、FTS 与触发器活着。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV12_RebuildsItems_NoIdReuse_SatellitesRaiseTheBar()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec(@"CREATE TABLE items_v11 (
                id              INTEGER PRIMARY KEY,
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
            INSERT INTO items_v11 (id, type, source, source_id, title, subtitle, uri, search_text, description,
                                   stars_count, file_size, created_at, updated_at, synced_at, extra_json, hidden,
                                   pinned, notes, stale, health)
            SELECT id, type, source, source_id, title, subtitle, uri, search_text, description,
                   stars_count, file_size, created_at, updated_at, synced_at, extra_json, hidden,
                   pinned, notes, stale, health
            FROM items;
            DROP TABLE items;
            ALTER TABLE items_v11 RENAME TO items;
            CREATE INDEX IF NOT EXISTS idx_items_type_source ON items(type, source);
            CREATE INDEX IF NOT EXISTS idx_items_stars       ON items(stars_count) WHERE stars_count IS NOT NULL;
            CREATE INDEX IF NOT EXISTS idx_items_updated     ON items(updated_at);
            CREATE INDEX IF NOT EXISTS idx_items_hidden      ON items(hidden);
            CREATE UNIQUE INDEX IF NOT EXISTS idx_items_source ON items(source, source_id);
            CREATE TRIGGER items_ai_fts AFTER INSERT ON items BEGIN
                INSERT INTO items_fts(rowid, title, search_text) VALUES (new.id, new.title, new.search_text);
            END;
            CREATE TRIGGER items_ad_fts AFTER DELETE ON items BEGIN
                INSERT INTO items_fts(items_fts, rowid, title, search_text) VALUES('delete', old.id, old.title, old.search_text);
            END;
            CREATE TRIGGER items_au_fts AFTER UPDATE ON items BEGIN
                INSERT INTO items_fts(items_fts, rowid, title, search_text) VALUES('delete', old.id, old.title, old.search_text);
                INSERT INTO items_fts(rowid, title, search_text) VALUES (new.id, new.title, new.search_text);
            END;");                                                        // 退回 v11：items 还是裸 rowid

        // 存量：三颗活条目（id 1–3，带笔记与标签）＋一颗挂空卫星引用（item_id=5，比活行最大 id 还高——
        // 水位必须被它抬高，否则迁移后新行拿到 4/5 时孤儿挂错头）。
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at,hidden,pinned,notes)
               VALUES(1,'github_star','github','r1','A','A',100,100,1,0,'存量笔记一');");
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at)
               VALUES(2,'bookmark','chrome','k2','B','B',100,100);");
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at)
               VALUES(3,'github_star','github','r3','C','C',100,100);");
        Exec("INSERT INTO tags(id,name,created_at) VALUES(1,'work',1);");
        Exec("INSERT INTO item_tags(item_id,tag_id,created_at) VALUES(1,1,1);");
        Exec("INSERT INTO issue_bookmarks(item_id,kind,number,url,title,state,author,collected_at) VALUES(3,'issue',7,'https://github.com/o/r/issues/7','Seven','open','alice',100);");
        Exec("INSERT INTO issue_bookmarks(item_id,kind,number,url,title,state,author,collected_at) VALUES(5,'issue',9,'https://github.com/o/r/issues/9','挂空行','open','bob',100);");

        WriteVersion(11);
        new MigrationRunner(_factory).EnsureSchema();                      // v11 → v12：只有 MigrateV12 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        // 行与用户状态原样（FK 关着的重建没把标签/笔记级联删光）。
        Assert.Equal(3, Scalar<long>("SELECT COUNT(*) FROM items;"));
        Assert.Equal("存量笔记一", Scalar<string>("SELECT notes FROM items WHERE id=1;"));
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM item_tags WHERE item_id=1 AND tag_id=1;"));
        Assert.Equal(2, Scalar<long>("SELECT COUNT(*) FROM issue_bookmarks;"));
        // 水位：活行最大 3 被挂空卫星引用抬到 5——新行从 6 起发号，孤儿（item_id=5）不会再被挂错头。
        Assert.Equal(5, Scalar<long>("SELECT seq FROM sqlite_sequence WHERE name='items';"));
        // 删最大后不复用：这是 AUTOINCREMENT 的本体（裸 rowid 会把删掉的号再发一遍）。
        Exec(@"INSERT INTO items(type,source,source_id,title,search_text,created_at,updated_at)
               VALUES('bookmark','chrome','k4','D','D',1,1);");
        Assert.Equal(6, Scalar<long>("SELECT MAX(id) FROM items;"));
        Exec("DELETE FROM items WHERE id = 6;");
        Exec(@"INSERT INTO items(type,source,source_id,title,search_text,created_at,updated_at)
               VALUES('bookmark','chrome','k5','E','E',1,1);");
        Assert.Equal(7, Scalar<long>("SELECT MAX(id) FROM items;"));       // 不是 6：删过的号不重发
        // FTS 与触发器活着：迁移后新插的行要能搜到（触发器在重建后的 items 上照常喂索引）。
        Assert.Equal(1, Scalar<long>("SELECT COUNT(*) FROM items_fts WHERE items_fts MATCH 'E';"));

        // 幂等：再跑一遍不许炸（AUTOINCREMENT 守卫；没有守卫的第二次重建会把索引/触发器重造一遍）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(4, Scalar<long>("SELECT COUNT(*) FROM items;"));
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>v12 的另一半：新库的 items 出生即 <c>AUTOINCREMENT</c>（Schema.sql 双轨），
    /// 且从出生起删最大就不复用。</summary>
    [Fact]
    public void EnsureSchema_FreshDb_ItemsIdShipsAutoincrement_NoReuseFromBirth()
    {
        new MigrationRunner(_factory).EnsureSchema();

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        // 出生轨：建表语句带着 AUTOINCREMENT（Schema.sql 与旧库重建写同一句 DDL）。
        var ddl = Scalar<string>("SELECT sql FROM sqlite_master WHERE type='table' AND name='items';");
        Assert.Contains("AUTOINCREMENT", ddl, StringComparison.OrdinalIgnoreCase);
        // 行为钉：显式插 1、2，删 2，自增插进来的是 3——不是把删掉的 2 再发一遍。
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at)
               VALUES(1,'bookmark','chrome','k1','A','A',1,1);");
        Exec(@"INSERT INTO items(id,type,source,source_id,title,search_text,created_at,updated_at)
               VALUES(2,'bookmark','chrome','k2','B','B',1,1);");
        Exec("DELETE FROM items WHERE id = 2;");
        Exec(@"INSERT INTO items(type,source,source_id,title,search_text,created_at,updated_at)
               VALUES('bookmark','chrome','k3','C','C',1,1);");
        Assert.Equal(3, Scalar<long>("SELECT MAX(id) FROM items;"));
    }

    /// <summary>
    /// 片352·P-309 错峰缓存小刀的 v14：给<b>旧二进制建的库</b>补 <c>star_release_baselines.etag</c>
    /// （release 观察的条件请求缓存锚）。造法同 v7/v8 那两条：新形状建库再 <c>DROP COLUMN</c>
    /// 人为退回 v13 形状。存量基线行补列后必须是 NULL（没缓存就是没缓存——下一轮全量问，
    /// 不许拿猜测值硬凑），tag/checked_at 原样，幂等重跑不炸（ColumnExists 守卫）。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV14_AddsEtagColumnToPreV14Databases()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec("ALTER TABLE star_release_baselines DROP COLUMN etag;");      // 退回 v13：基线表没有缓存锚
        Exec(@"INSERT INTO star_release_baselines(item_id,tag,name,published_at,checked_at)
               VALUES(1,'v1','首版','2026-10-01T00:00:00Z',100);");

        WriteVersion(13);
        new MigrationRunner(_factory).EnsureSchema();                      // v13 → v14：只有 MigrateV14 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal("v1", Scalar<string>("SELECT tag FROM star_release_baselines WHERE item_id=1;"));
        Assert.Equal(100, Scalar<long>("SELECT checked_at FROM star_release_baselines WHERE item_id=1;"));
        Assert.Equal(0, Scalar<long>("SELECT COUNT(*) FROM star_release_baselines WHERE etag IS NOT NULL;"));   // 存量行没缓存＝NULL

        // 幂等：再跑一遍不许动（ColumnExists 守卫；没有守卫的第二次 ALTER 会直接炸库）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(0, Scalar<long>("SELECT COUNT(*) FROM star_release_baselines WHERE etag IS NOT NULL;"));
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>v14 的另一半：新库的 etag 列随 <c>Schema.sql</c> 出生（双轨）——出生即 NULL，
    /// 观察器第一轮问到答案才落第一颗缓存锚。</summary>
    [Fact]
    public void EnsureSchema_FreshDb_EtagColumnShipsWithSchemaSql()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Exec("INSERT INTO star_release_baselines(item_id,tag,checked_at) VALUES(1,'v1',100);");

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT COUNT(*) FROM star_release_baselines WHERE etag IS NOT NULL;"));
    }

    /// <summary>
    /// 片357·P-311 第五刀的 v15：给<b>旧二进制建的库</b>补 <c>items.auto_tagged</c>（打标来源位
    /// ——条目卡「自动」徽标的判据）。造法同 v14 那条：新形状建库再 <c>DROP COLUMN</c> 人为退回
    /// v14 形状。存量行补列后必须是 0：旧库没有这列就是「无从谈起」，绝不回头翻墓碑表倒推
    /// （墓碑只说「引擎打过」，用户清空后又手打的情况它分不出来——徽标会指鹿为马），
    /// 存量 title 原样，幂等重跑不炸（ColumnExists 守卫）。
    /// </summary>
    [Fact]
    public void EnsureSchema_MigrateV15_AddsAutoTaggedColumnToPreV15Databases()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec(@"INSERT INTO items(type,source,source_id,title,search_text,created_at,updated_at)
               VALUES('githubstar','github','repo-1','A','A',1,1);");
        Exec("ALTER TABLE items DROP COLUMN auto_tagged;");                // 退回 v14：items 没有打标来源位

        WriteVersion(14);
        new MigrationRunner(_factory).EnsureSchema();                      // v14 → v15：只有 MigrateV15 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal("A", Scalar<string>("SELECT title FROM items WHERE source_id='repo-1';"));   // 存量行原样
        Assert.Equal(0, Scalar<long>("SELECT auto_tagged FROM items WHERE source_id='repo-1';")); // 补列＝0，不猜

        // 幂等：再跑一遍不许动（ColumnExists 守卫；没有守卫的第二次 ALTER 会直接炸库）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(0, Scalar<long>("SELECT auto_tagged FROM items WHERE source_id='repo-1';"));
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>v15 的另一半：新库的 auto_tagged 列随 <c>Schema.sql</c> 出生（双轨）——出生即 0，
    /// 引擎写路径（<c>ApplyAutoTagsAsync</c>）第一轮挂上标签才置 1。</summary>
    [Fact]
    public void EnsureSchema_FreshDb_AutoTaggedColumnShipsWithSchemaSql()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Exec(@"INSERT INTO items(type,source,source_id,title,search_text,created_at,updated_at)
               VALUES('githubstar','github','repo-1','A','A',1,1);");

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT COUNT(*) FROM items WHERE auto_tagged != 0;"));   // 出厂缺省＝没被引擎打过
    }

    [Fact]
    public void EnsureSchema_MigrateV16_AddsLastOpenedAtColumnToPreV16Databases()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec(@"INSERT INTO items(type,source,source_id,title,search_text,created_at,updated_at)
               VALUES('githubstar','github','repo-1','A','A',1,1);");
        Exec("ALTER TABLE items DROP COLUMN last_opened_at;");             // 退回 v15：items 没有打开时刻列

        WriteVersion(15);
        new MigrationRunner(_factory).EnsureSchema();                      // v15 → v16：只有 MigrateV16 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal("A", Scalar<string>("SELECT title FROM items WHERE source_id='repo-1';"));        // 存量行原样
        // 补列＝NULL＝从未打开，不猜。ExecuteScalar 对 NULL 列回 DBNull.Value（不是 C# null），
        // 直接对表里的原值判 DBNull——Scalar<T> 那颗 helper 走 Convert.ChangeType，吃不下 DBNull。
        Assert.Equal(System.DBNull.Value, ScalarRaw("SELECT last_opened_at FROM items WHERE source_id='repo-1';"));

        // 幂等：再跑一遍不许动（ColumnExists 守卫；没有守卫的第二次 ALTER 会直接炸库）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(System.DBNull.Value, ScalarRaw("SELECT last_opened_at FROM items WHERE source_id='repo-1';"));
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>v16 的另一半：新库的 last_opened_at 列随 <c>Schema.sql</c> 出生（双轨）——出生即
    /// NULL＝从未打开；第一次 <c>TouchOpenedAsync</c> 才有值。</summary>
    [Fact]
    public void EnsureSchema_FreshDb_LastOpenedAtColumnShipsWithSchemaSql()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Exec(@"INSERT INTO items(type,source,source_id,title,search_text,created_at,updated_at)
               VALUES('githubstar','github','repo-1','A','A',1,1);");

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT COUNT(*) FROM items WHERE last_opened_at IS NOT NULL;"));   // 出厂缺省＝从未打开
    }

    [Fact]
    public void EnsureSchema_MigrateV17_AddsLifecycleColumnToPreV17Databases()
    {
        new MigrationRunner(_factory).EnsureSchema();                      // 新形状建库
        Exec(@"INSERT INTO items(type,source,source_id,title,search_text,created_at,updated_at)
               VALUES('githubstar','github','repo-1','A','A',1,1);");
        Exec("ALTER TABLE items DROP COLUMN lifecycle;");                  // 退回 v16：items 没有生命周期列

        WriteVersion(16);
        new MigrationRunner(_factory).EnsureSchema();                      // v16 → v17：只有 MigrateV17 该跑

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal("A", Scalar<string>("SELECT title FROM items WHERE source_id='repo-1';"));        // 存量行原样
        // 补列＝NULL＝还没标过（缺省即「全新」，不为缺省造显式态），不拿 health/hidden 硬凑。
        // Scalar<T> 走 Convert.ChangeType 吃不下 DBNull——对表里的原值直接判 DBNull（口径同 v16 例）。
        Assert.Equal(System.DBNull.Value, ScalarRaw("SELECT lifecycle FROM items WHERE source_id='repo-1';"));

        // 幂等：再跑一遍不许动（ColumnExists 守卫；没有守卫的第二次 ALTER 会直接炸库）
        new MigrationRunner(_factory).EnsureSchema();
        Assert.Equal(System.DBNull.Value, ScalarRaw("SELECT lifecycle FROM items WHERE source_id='repo-1';"));
        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
    }

    /// <summary>v17 的另一半：新库的 lifecycle 列随 <c>Schema.sql</c> 出生（双轨）——出生即
    /// NULL＝未设；条目卡「标记为」菜单第一次 <c>SetLifecycleAsync</c> 才有值。</summary>
    [Fact]
    public void EnsureSchema_FreshDb_LifecycleColumnShipsWithSchemaSql()
    {
        new MigrationRunner(_factory).EnsureSchema();
        Exec(@"INSERT INTO items(type,source,source_id,title,search_text,created_at,updated_at)
               VALUES('githubstar','github','repo-1','A','A',1,1);");

        Assert.Equal(MigrationRunner.CurrentVersion, ReadVersion());
        Assert.Equal(0, Scalar<long>("SELECT COUNT(*) FROM items WHERE lifecycle IS NOT NULL;"));   // 出厂缺省＝未设
    }
}
