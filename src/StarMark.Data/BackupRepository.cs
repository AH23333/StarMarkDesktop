#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;
using StarMark.Abstractions.Backup;

namespace StarMark.Data;

/// <summary>
/// <see cref="IBackupRepository"/> 的 SQLite 实现。
/// </summary>
/// <remarks>
/// 全部关联一律走 <c>(source, IFNULL(source_id,''))</c>——这是 items 表的业务唯一键，
/// 行 id 在导出/导入之间不保真，不能用作关联依据。
/// </remarks>
public sealed class BackupRepository : IBackupRepository
{
    private readonly DbConnectionFactory _factory;

    public BackupRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    // ==================== 导出 ====================

    public Task<IReadOnlyList<Item>> ExportItemsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes
            FROM items i;";
        var list = new List<Item>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();   // 大库的导出读循环也是一段可取消的长跑（片212·P-36）
            list.Add(MapItem(reader));
        }
        return Task.FromResult<IReadOnlyList<Item>>(list);
    }

    public Task<IReadOnlyList<UserStateRecord>> ExportUserStateAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // lifecycle（片371·P-327 ㉚）与 hidden/pinned/notes 同走用户状态通道：UpsertOne 的合并臂
        // 不携带它（同步不碰＝用户状态），全量条目导出导不回这颗——只有这里能带它走。
        cmd.CommandText = @"
            SELECT source, IFNULL(source_id, ''), hidden, pinned, notes, lifecycle
            FROM items
            WHERE hidden <> 0 OR pinned <> 0 OR (notes IS NOT NULL AND notes <> '')
               OR lifecycle IS NOT NULL;";
        var list = new List<UserStateRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            list.Add(new UserStateRecord(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt64(2) != 0,
                reader.GetInt64(3) != 0,
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5)));
        }
        return Task.FromResult<IReadOnlyList<UserStateRecord>>(list);
    }

    public Task<IReadOnlyList<TagRecord>> ExportTagsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT name, color, extra_json FROM tags;";
        var list = new List<TagRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            list.Add(new TagRecord(
                reader.GetString(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2)));
        }
        return Task.FromResult<IReadOnlyList<TagRecord>>(list);
    }

    public Task<IReadOnlyList<ItemTagLink>> ExportItemTagLinksAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.source, IFNULL(i.source_id, ''), t.name
            FROM item_tags it
            JOIN items i ON i.id = it.item_id
            JOIN tags  t ON t.id = it.tag_id;";
        var list = new List<ItemTagLink>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            list.Add(new ItemTagLink(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }
        return Task.FromResult<IReadOnlyList<ItemTagLink>>(list);
    }

    public Task<IReadOnlyList<ExcerptRecord>> ExportExcerptsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 孤儿行（条目已删）JOIN 不上就没行：主人不跟着走就别带——与 README 快照认领同一口径（片388·P-336）。
        // 序＝rowid（挂抄先后）：恢复侧按载荷序重建行 id，挂抄顺序跨机存续。
        // id 是 AUTOINCREMENT 主键＝rowid 别名；必须显式 ORDER BY，不能赌查询计划永远是 e 表扫。
        cmd.CommandText = @"
            SELECT i.source, IFNULL(i.source_id, ''), e.content, e.created_at
            FROM item_excerpts e
            JOIN items i ON i.id = e.item_id
            ORDER BY e.id ASC;";
        var list = new List<ExcerptRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            list.Add(new ExcerptRecord(
                reader.GetString(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                reader.GetInt64(3)));
        }
        return Task.FromResult<IReadOnlyList<ExcerptRecord>>(list);
    }

    public Task<IReadOnlyList<ReleaseNoteRecord>> ExportReleaseNotesAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 孤儿行（条目已删）JOIN 不上就没行：主人不跟着走就别带——与摘抄/README 快照认领同一口径（片389）。
        // 序＝updated_at 降序＋tag 兜底：与清单读腿（GetReleaseNotesAsync）同一排序——确定性保校验和与重跑可比。
        cmd.CommandText = @"
            SELECT i.source, IFNULL(i.source_id, ''), r.tag, r.note, r.updated_at
            FROM release_notes r
            JOIN items i ON i.id = r.item_id
            ORDER BY r.updated_at DESC, r.tag ASC;";
        var list = new List<ReleaseNoteRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            list.Add(new ReleaseNoteRecord(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                reader.GetInt64(4)));
        }
        return Task.FromResult<IReadOnlyList<ReleaseNoteRecord>>(list);
    }

    // ==================== 导入 ====================

    public async Task ImportItemsAsync(IReadOnlyList<Item> items, CancellationToken ct)
    {
        if (items.Count == 0) return;
        // 复用主仓储的 Upsert：用户状态合并且 search_text 按当前 CJK 规则重算
        var repo = new ItemRepository(_factory);
        const int batch = 200;
        for (int i = 0; i < items.Count; i += batch)
        {
            // 每批之间查一次取消（片212·P-36）：已提交的批不回滚（快照负责兜底），未开始的批不再动库。
            ct.ThrowIfCancellationRequested();
            await repo.UpsertAsync(Slice(items, i, batch), ct);
        }
    }

    // P-9（计数诚实性）：回传 UPDATE 实际命中行数——0 命中＝备份里的 (source, source_id) 没对上任何条目。
    // P-9(B)（片199）：查找键先跑与 UpsertOne 同一个 UriNormalizer.Normalize 再匹配——条目导入侧落库的是
    // 归一后的键，跨归一规则版本的老备份（键是旧规则导出的）若按原始键裸匹配会 0 命中、状态静默丢；
    // 归一后与写入口径一致即照常命中。非 http(s) 键（文件哈希、短 id）Normalize 原样返回，行为不变。
    public Task<long> ImportUserStateAsync(IReadOnlyList<UserStateRecord> states, CancellationToken ct)
    {
        if (states.Count == 0) return Task.FromResult(0L);
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            UPDATE items
               SET hidden = @hidden, pinned = @pinned, notes = @notes, lifecycle = @lifecycle
             WHERE source = @src AND IFNULL(source_id, '') = @sid;";
        var pHidden = cmd.Parameters.Add("@hidden", SqliteType.Integer);
        var pPinned = cmd.Parameters.Add("@pinned", SqliteType.Integer);
        var pNotes = cmd.Parameters.Add("@notes", SqliteType.Text);
        var pLifecycle = cmd.Parameters.Add("@lifecycle", SqliteType.Text);
        var pSrc = cmd.Parameters.Add("@src", SqliteType.Text);
        var pSid = cmd.Parameters.Add("@sid", SqliteType.Text);
        long hit = 0;

        foreach (var s in states)
        {
            // 事务内逐行查取消（片212·P-36）：抛出去由 using tx 回滚这一段，已过的行不留半截事务。
            ct.ThrowIfCancellationRequested();
            pHidden.Value = s.Hidden ? 1L : 0L;
            pPinned.Value = s.Pinned ? 1L : 0L;
            pNotes.Value = (object?)s.Notes ?? DBNull.Value;
            pLifecycle.Value = (object?)s.Lifecycle ?? DBNull.Value;
            pSrc.Value = s.Source;
            pSid.Value = UriNormalizer.Normalize(s.SourceId);
            hit += cmd.ExecuteNonQuery();
        }
        tx.Commit();
        return Task.FromResult(hit);
    }

    public Task ImportTagsAsync(IReadOnlyList<TagRecord> tags, CancellationToken ct)
    {
        if (tags.Count == 0) return Task.CompletedTask;
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using var cmd = conn.CreateCommand();
        // name 上已有 UNIQUE COLLATE NOCASE；已存在则只补 color/extra_json 的空缺
        cmd.CommandText = @"
            INSERT INTO tags(name, color, extra_json, created_at)
            VALUES (@name, @color, @extra, @now)
            ON CONFLICT(name) DO UPDATE SET
                color      = COALESCE(tags.color, excluded.color),
                extra_json = COALESCE(tags.extra_json, excluded.extra_json);";
        var pName = cmd.Parameters.Add("@name", SqliteType.Text);
        var pColor = cmd.Parameters.Add("@color", SqliteType.Text);
        var pExtra = cmd.Parameters.Add("@extra", SqliteType.Text);
        var pNow = cmd.Parameters.Add("@now", SqliteType.Integer);
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        foreach (var t in tags)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(t.Name)) continue;
            pName.Value = t.Name.Trim();
            pColor.Value = (object?)t.Color ?? DBNull.Value;
            pExtra.Value = (object?)t.ExtraJson ?? DBNull.Value;
            pNow.Value = now;
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
        return Task.CompletedTask;
    }

    // P-9（计数诚实性）：回传「对上了」的关联数——含关联已在的（NOT EXISTS 幂等挡下的那一半也算对上），
    // 只有条目/标签任一没对上的才不计入。若按插入行数回传，同一份备份在 Merge 下重跑会满盘「0 恢复」
    // 假告警（幂等重跑是文档口径的常规操作）；若按提供数回传，键漂移又变回静默虚报。
    // P-9(B)（片199）：@sid 与 ImportUserStateAsync 同款先 Normalize——条目行落库键是归一后的，
    // 老备份导出的原始键按裸匹配会静默 0 行；probe（探「已在/没对上」）必须与 INSERT 用同一颗归一键，
    // 两把尺子不一致会把「其实对上了」误判成失配。
    public Task<long> ImportItemTagLinksAsync(IReadOnlyList<ItemTagLink> links, CancellationToken ct)
    {
        if (links.Count == 0) return Task.FromResult(0L);
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO item_tags(item_id, tag_id, created_at)
            SELECT i.id, t.id, @now
              FROM items i, tags t
             WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid
               AND t.name = @tag
               AND NOT EXISTS (SELECT 1 FROM item_tags x WHERE x.item_id = i.id AND x.tag_id = t.id);";
        using var probe = conn.CreateCommand();
        // 0 插入有两种来历：关联已在（幂等重跑）或键没对上（P-9 要数的）。一次 EXISTS 分开：
        probe.CommandText = @"
            SELECT EXISTS(SELECT 1 FROM items i, tags t
                           WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid AND t.name = @tag);";
        var pSrc = cmd.Parameters.Add("@src", SqliteType.Text);
        var pSid = cmd.Parameters.Add("@sid", SqliteType.Text);
        var pTag = cmd.Parameters.Add("@tag", SqliteType.Text);
        var pNow = cmd.Parameters.Add("@now", SqliteType.Integer);
        var qSrc = probe.Parameters.Add("@src", SqliteType.Text);
        var qSid = probe.Parameters.Add("@sid", SqliteType.Text);
        var qTag = probe.Parameters.Add("@tag", SqliteType.Text);
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long resolved = 0;

        foreach (var l in links)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(l.TagName)) continue;
            var sid = UriNormalizer.Normalize(l.SourceId);
            pSrc.Value = l.Source;
            pSid.Value = sid;
            pTag.Value = l.TagName.Trim();
            pNow.Value = now;
            if (cmd.ExecuteNonQuery() > 0)
            {
                resolved++;
                continue;
            }
            qSrc.Value = l.Source;
            qSid.Value = sid;
            qTag.Value = l.TagName.Trim();
            if (Convert.ToInt64(probe.ExecuteScalar()) == 1L) resolved++;
        }
        tx.Commit();
        return Task.FromResult(resolved);
    }

    // P-9(B)（片388·P-336）：@sid 与 ImportUserStateAsync/ImportItemTagLinksAsync 同一把尺子——先跑
    // UriNormalizer.Normalize 再匹配，跨归一规则版本的老备份不再静默 0 行。
    // P-9（计数诚实性）：回传「对上了」的条数——含 NOT EXISTS 幂等挡下的（同一份备份 Merge 重跑
    // 是文档口径的常规操作）；只有条目没对上的才不计入，0 命中不冒充「已恢复」。
    public Task<long> ImportExcerptsAsync(IReadOnlyList<ExcerptRecord> excerpts, CancellationToken ct)
    {
        if (excerpts.Count == 0) return Task.FromResult(0L);
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using var cmd = conn.CreateCommand();
        // 同条目同正文幂等挡下：重复拦截是摘抄面的判据，这一层只管挂——重跑同一份备份不翻倍。
        cmd.CommandText = @"
            INSERT INTO item_excerpts(item_id, content, created_at)
            SELECT i.id, @content, @created
              FROM items i
             WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid
               AND NOT EXISTS (SELECT 1 FROM item_excerpts x WHERE x.item_id = i.id AND x.content = @content);";
        using var probe = conn.CreateCommand();
        // 0 插入有两种来历：同条目同正文已在（幂等重跑）或条目没对上（P-9 要数的）。一次 EXISTS 分开：
        // probe 与 INSERT 用同一颗归一后的键——两把尺子不一致会把「其实对上了」误判成失配。
        probe.CommandText = @"
            SELECT EXISTS(SELECT 1 FROM items i
                           JOIN item_excerpts x ON x.item_id = i.id
                          WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid AND x.content = @content);";
        var pSrc = cmd.Parameters.Add("@src", SqliteType.Text);
        var pSid = cmd.Parameters.Add("@sid", SqliteType.Text);
        var pContent = cmd.Parameters.Add("@content", SqliteType.Text);
        var pCreated = cmd.Parameters.Add("@created", SqliteType.Integer);
        var qSrc = probe.Parameters.Add("@src", SqliteType.Text);
        var qSid = probe.Parameters.Add("@sid", SqliteType.Text);
        var qContent = probe.Parameters.Add("@content", SqliteType.Text);
        long resolved = 0;

        foreach (var e in excerpts)
        {
            // 事务内逐行查取消（片212·P-36）：抛出去由 using tx 回滚这一段，已过的行不留半截事务。
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(e.Content)) continue;
            var sid = UriNormalizer.Normalize(e.SourceId);
            pSrc.Value = e.Source;
            pSid.Value = sid;
            pContent.Value = e.Content;
            pCreated.Value = e.CreatedAt;
            if (cmd.ExecuteNonQuery() > 0)
            {
                resolved++;
                continue;
            }
            qSrc.Value = e.Source;
            qSid.Value = sid;
            qContent.Value = e.Content;
            if (Convert.ToInt64(probe.ExecuteScalar()) == 1L) resolved++;
        }
        tx.Commit();
        return Task.FromResult(resolved);
    }

    public Task ClearItemExcerptsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // item_excerpts 无外键：ClearItemsAsync 不级联清它——Replace 的「精确还原」要显式走这一步，
        // 否则旧摘抄以孤儿行留在库里，导入后新旧两代并存。
        cmd.CommandText = "DELETE FROM item_excerpts;";
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    // P-9(B)（片389·P-329）：@sid 与 ImportUserStateAsync/ImportExcerptsAsync 同一把尺子——
    // 先跑 UriNormalizer.Normalize 再匹配，跨归一规则版本的老备份不再静默 0 行。
    // P-9（计数诚实性）：回传「对上了」的条数——含被本地较新笔记挡下的（较新者胜是 Merge 的
    // 文档口径）；只有条目没对上的才不计入，0 命中不冒充「已恢复」。
    public Task<long> ImportReleaseNotesAsync(IReadOnlyList<ReleaseNoteRecord> notes, CancellationToken ct)
    {
        if (notes.Count == 0) return Task.FromResult(0L);
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using var cmd = conn.CreateCommand();
        // upsert（UNIQUE(item_id, tag) 同表）：DO UPDATE 的 WHERE ＝ 较新者胜——备份比本地新才覆盖
        // （重跑同一份备份幂等不抖动；旧备份不盖本地后来的手写）。INSERT…SELECT 带 WHERE 子句＝
        // SQLite 对 UPSERT+SELECT 解析歧义的要求（SELECT 有真实 WHERE 即满足）。
        cmd.CommandText = @"
            INSERT INTO release_notes (item_id, tag, note, updated_at)
            SELECT i.id, @tag, @note, @updated
              FROM items i
             WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid
            ON CONFLICT(item_id, tag) DO UPDATE SET
                note = excluded.note,
                updated_at = excluded.updated_at
             WHERE excluded.updated_at > release_notes.updated_at;";
        using var probe = conn.CreateCommand();
        // 0 行有两种来历：同键已在且本地较新（挡下＝对上了）或条目没对上（P-9 要数的）。
        // 一次 EXISTS 分开：probe 与 INSERT 用同一颗归一后的键——两把尺子不一致会把「其实对上了」误判成失配。
        probe.CommandText = @"
            SELECT EXISTS(SELECT 1 FROM items i
                           JOIN release_notes r ON r.item_id = i.id
                          WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid AND r.tag = @tag);";
        var pSrc = cmd.Parameters.Add("@src", SqliteType.Text);
        var pSid = cmd.Parameters.Add("@sid", SqliteType.Text);
        var pTag = cmd.Parameters.Add("@tag", SqliteType.Text);
        var pNote = cmd.Parameters.Add("@note", SqliteType.Text);
        var pUpdated = cmd.Parameters.Add("@updated", SqliteType.Integer);
        var qSrc = probe.Parameters.Add("@src", SqliteType.Text);
        var qSid = probe.Parameters.Add("@sid", SqliteType.Text);
        var qTag = probe.Parameters.Add("@tag", SqliteType.Text);
        long resolved = 0;

        foreach (var n in notes)
        {
            // 事务内逐行查取消（片212·P-36）：抛出去由 using tx 回滚这一段，已过的行不留半截事务。
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(n.Tag) || string.IsNullOrWhiteSpace(n.Note)) continue;
            var sid = UriNormalizer.Normalize(n.SourceId);
            pSrc.Value = n.Source;
            pSid.Value = sid;
            pTag.Value = n.Tag;
            pNote.Value = n.Note;
            pUpdated.Value = n.UpdatedAt;
            if (cmd.ExecuteNonQuery() > 0)
            {
                resolved++;
                continue;
            }
            qSrc.Value = n.Source;
            qSid.Value = sid;
            qTag.Value = n.Tag;
            if (Convert.ToInt64(probe.ExecuteScalar()) == 1L) resolved++;
        }
        tx.Commit();
        return Task.FromResult(resolved);
    }

    public Task ClearReleaseNotesAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // release_notes 无外键：ClearItemsAsync 不级联清它——Replace 的「精确还原」要显式走这一步（片389），
        // 否则旧笔记以孤儿行留在库里，导入后新旧两代并存。
        cmd.CommandText = "DELETE FROM release_notes;";
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<IssueBookmarkRecord>> ExportIssueBookmarksAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 孤儿行（条目已删）JOIN 不上就没行：主人不跟着走就别带——与摘抄/版本笔记认领同一口径（片394·P-317）。
        // 序＝条目业务键＋kind＋number：确定性保校验和与重跑可比。
        cmd.CommandText = @"
            SELECT i.source, IFNULL(i.source_id, ''), b.kind, b.number, b.url, b.title, b.state, b.author, b.collected_at
            FROM issue_bookmarks b
            JOIN items i ON i.id = b.item_id
            ORDER BY i.source ASC, IFNULL(i.source_id, '') ASC, b.kind ASC, b.number ASC;";
        var list = new List<IssueBookmarkRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            list.Add(new IssueBookmarkRecord(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt64(3),
                reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.GetInt64(8)));
        }
        return Task.FromResult<IReadOnlyList<IssueBookmarkRecord>>(list);
    }

    // P-9(B)（片394·P-317）：@sid 与 ImportUserStateAsync/ImportExcerptsAsync 同一把尺子——
    // 先跑 UriNormalizer.Normalize 再匹配，跨归一规则版本的老备份不再静默 0 行。
    // P-9（计数诚实性）：回传「对上了」的条数——含 NOT EXISTS 幂等挡下的（同一份备份 Merge 重跑
    // 是文档口径的常规操作）；只有条目没对上的才不计入，0 命中不冒充「已恢复」。
    public Task<long> ImportIssueBookmarksAsync(IReadOnlyList<IssueBookmarkRecord> bookmarks, CancellationToken ct)
    {
        if (bookmarks.Count == 0) return Task.FromResult(0L);
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using var cmd = conn.CreateCommand();
        // 本地已在挡下：收藏的现况刷新要新鲜数据（引擎的幂等刷新走 live API），备份是冻结快照、
        // 快照不刷现况——重跑同一份备份不翻倍，本地（live）不被快照盖旧。
        cmd.CommandText = @"
            INSERT INTO issue_bookmarks (item_id, kind, number, url, title, state, author, collected_at)
            SELECT i.id, @kind, @number, @url, @title, @state, @author, @collectedAt
              FROM items i
             WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid
               AND NOT EXISTS (SELECT 1 FROM issue_bookmarks x
                                WHERE x.item_id = i.id AND x.kind = @kind AND x.number = @number);";
        using var probe = conn.CreateCommand();
        // 0 插入有两种来历：同键收藏已在（挡下＝对上了）或条目没对上（P-9 要数的）。一次 EXISTS 分开：
        // probe 与 INSERT 用同一颗归一后的键——两把尺子不一致会把「其实对上了」误判成失配。
        probe.CommandText = @"
            SELECT EXISTS(SELECT 1 FROM items i
                            JOIN issue_bookmarks x ON x.item_id = i.id
                           WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid
                             AND x.kind = @kind AND x.number = @number);";
        var pSrc = cmd.Parameters.Add("@src", SqliteType.Text);
        var pSid = cmd.Parameters.Add("@sid", SqliteType.Text);
        var pKind = cmd.Parameters.Add("@kind", SqliteType.Text);
        var pNumber = cmd.Parameters.Add("@number", SqliteType.Integer);
        var pUrl = cmd.Parameters.Add("@url", SqliteType.Text);
        var pTitle = cmd.Parameters.Add("@title", SqliteType.Text);
        var pState = cmd.Parameters.Add("@state", SqliteType.Text);
        var pAuthor = cmd.Parameters.Add("@author", SqliteType.Text);
        var pCollectedAt = cmd.Parameters.Add("@collectedAt", SqliteType.Integer);
        var qSrc = probe.Parameters.Add("@src", SqliteType.Text);
        var qSid = probe.Parameters.Add("@sid", SqliteType.Text);
        var qKind = probe.Parameters.Add("@kind", SqliteType.Text);
        var qNumber = probe.Parameters.Add("@number", SqliteType.Integer);
        long resolved = 0;

        foreach (var b in bookmarks)
        {
            // 事务内逐行查取消（片212·P-36）：抛出去由 using tx 回滚这一段，已过的行不留半截事务。
            ct.ThrowIfCancellationRequested();
            var sid = UriNormalizer.Normalize(b.SourceId);
            pSrc.Value = b.Source;
            pSid.Value = sid;
            pKind.Value = b.Kind;
            pNumber.Value = b.Number;
            pUrl.Value = b.Url;
            pTitle.Value = b.Title;
            pState.Value = b.State;
            // author 可为 null（GitHub 没给＝诚实空）：显式 DBNull 表示 SQL NULL（口径同 ItemRepository.Issues）。
            pAuthor.Value = (object?)b.Author ?? DBNull.Value;
            pCollectedAt.Value = b.CollectedAt;
            if (cmd.ExecuteNonQuery() > 0)
            {
                resolved++;
                continue;
            }
            qSrc.Value = b.Source;
            qSid.Value = sid;
            qKind.Value = b.Kind;
            qNumber.Value = b.Number;
            if (Convert.ToInt64(probe.ExecuteScalar()) == 1L) resolved++;
        }
        tx.Commit();
        return Task.FromResult(resolved);
    }

    public Task ClearIssueBookmarksAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // issue_bookmarks 无外键：ClearItemsAsync 不级联清它——Replace 的「精确还原」要显式走这一步（片394），
        // 否则旧收藏以孤儿行留在库里，导入后新旧两代并存。
        cmd.CommandText = "DELETE FROM issue_bookmarks;";
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<GistBookmarkRecord>> ExportGistBookmarksAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 序＝首收降序＋gist_id 兜底：与清单读腿（GetGistBookmarksAsync）同一排序——确定性保校验和与重跑可比。
        cmd.CommandText = @"
            SELECT gist_id, url, description, owner, is_public, file_names, updated_at, collected_at
            FROM gist_bookmarks
            ORDER BY collected_at DESC, gist_id ASC;";
        var list = new List<GistBookmarkRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            list.Add(new GistBookmarkRecord(
                reader.GetString(0),
                reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetInt64(4) != 0,
                DeserializeGistFileNames(reader.IsDBNull(5) ? "[]" : reader.GetString(5)),
                reader.IsDBNull(6) ? null : reader.GetInt64(6),
                reader.GetInt64(7)));
        }
        return Task.FromResult<IReadOnlyList<GistBookmarkRecord>>(list);
    }

    // P-9（计数诚实性）：回传「对上了」的条数——含 NOT EXISTS 幂等挡下的；gist_id 就是全部身份，
    // 「对不上」只有一种来历（手改载荷撞出重复键——业务键唯一，正常载荷恒插进）。
    public Task<long> ImportGistBookmarksAsync(IReadOnlyList<GistBookmarkRecord> bookmarks, CancellationToken ct)
    {
        if (bookmarks.Count == 0) return Task.FromResult(0L);
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using var cmd = conn.CreateCommand();
        // 本地已在挡下：同 issue 收藏——快照不刷现况，重跑同一份备份不翻倍。
        cmd.CommandText = @"
            INSERT INTO gist_bookmarks (gist_id, url, description, owner, is_public, file_names, updated_at, collected_at)
            SELECT @gistId, @url, @description, @owner, @isPublic, @fileNames, @updatedAt, @collectedAt
             WHERE NOT EXISTS (SELECT 1 FROM gist_bookmarks x WHERE x.gist_id = @gistId);";
        using var probe = conn.CreateCommand();
        probe.CommandText = "SELECT EXISTS(SELECT 1 FROM gist_bookmarks WHERE gist_id = @gistId);";
        var pGistId = cmd.Parameters.Add("@gistId", SqliteType.Text);
        var pUrl = cmd.Parameters.Add("@url", SqliteType.Text);
        var pDescription = cmd.Parameters.Add("@description", SqliteType.Text);
        var pOwner = cmd.Parameters.Add("@owner", SqliteType.Text);
        var pIsPublic = cmd.Parameters.Add("@isPublic", SqliteType.Integer);
        var pFileNames = cmd.Parameters.Add("@fileNames", SqliteType.Text);
        var pUpdatedAt = cmd.Parameters.Add("@updatedAt", SqliteType.Integer);
        var pCollectedAt = cmd.Parameters.Add("@collectedAt", SqliteType.Integer);
        var qGistId = probe.Parameters.Add("@gistId", SqliteType.Text);
        long resolved = 0;

        foreach (var b in bookmarks)
        {
            // 事务内逐行查取消（片212·P-36）：抛出去由 using tx 回滚这一段，已过的行不留半截事务。
            ct.ThrowIfCancellationRequested();
            pGistId.Value = b.GistId;
            pUrl.Value = b.Url;
            // description/owner/updated_at 可空＝诚实空：显式 DBNull 表示 SQL NULL（口径同 ItemRepository.Gists）。
            pDescription.Value = (object?)b.Description ?? DBNull.Value;
            pOwner.Value = (object?)b.Owner ?? DBNull.Value;
            pIsPublic.Value = b.IsPublic ? 1L : 0L;
            pFileNames.Value = JsonSerializer.Serialize(b.FileNames);
            pUpdatedAt.Value = (object?)b.UpdatedAt ?? DBNull.Value;
            pCollectedAt.Value = b.CollectedAt;
            if (cmd.ExecuteNonQuery() > 0)
            {
                resolved++;
                continue;
            }
            qGistId.Value = b.GistId;
            if (Convert.ToInt64(probe.ExecuteScalar()) == 1L) resolved++;
        }
        tx.Commit();
        return Task.FromResult(resolved);
    }

    public Task ClearGistBookmarksAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // Replace＝精确还原：不清的话备份之后新收的 gist 在「还原到备份时刻」之后仍留在库里（片394）。
        cmd.CommandText = "DELETE FROM gist_bookmarks;";
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AiChatTurnRecord>> ExportAiChatTurnsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 孤儿行（条目已删）JOIN 不上就没行：主人不跟着走就别带——与摘抄/issue 收藏认领同一口径（片396·P-337）。
        // 序＝条目业务键＋行 id 升序：确定性保校验和；行 id 不随包走，但相对序保得住——
        // 导入按载荷序落库、新自增 id 按同一顺序发放，回放序（id 升序＝时间序）跨机不乱。
        cmd.CommandText = @"
            SELECT i.source, IFNULL(i.source_id, ''), t.question, t.answer, t.created_at
            FROM ai_chat_turns t
            JOIN items i ON i.id = t.item_id
            ORDER BY i.source ASC, IFNULL(i.source_id, '') ASC, t.id ASC;";
        var list = new List<AiChatTurnRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            list.Add(new AiChatTurnRecord(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetInt64(4)));
        }
        return Task.FromResult<IReadOnlyList<AiChatTurnRecord>>(list);
    }

    // P-9(B)（片396·P-337）：@sid 与 ImportUserStateAsync/ImportIssueBookmarksAsync 同一把尺子——
    // 先跑 UriNormalizer.Normalize 再匹配，跨归一规则版本的老备份不再静默 0 行。
    // P-9（计数诚实性）：回传「对上了」的条数——含 NOT EXISTS 幂等挡下的（同一份备份 Merge 重跑
    // 是文档口径的常规操作）；只有条目没对上的才不计入，0 命中不冒充「已恢复」。
    public Task<long> ImportAiChatTurnsAsync(IReadOnlyList<AiChatTurnRecord> turns, CancellationToken ct)
    {
        if (turns.Count == 0) return Task.FromResult(0L);
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using var cmd = conn.CreateCommand();
        // 本地已在挡下：问答历史是用户研究记录（非可再生物），本地已有的同轮原样留下——
        // 重跑同一份备份不翻倍，备份之后本地新问的轮不被旧快照挤掉。
        // 「同一轮」＝两半原文＋落轮时刻全同（表无 UNIQUE——同一问可以再问，但再问的轮时刻必不同）。
        cmd.CommandText = @"
            INSERT INTO ai_chat_turns (item_id, question, answer, created_at)
            SELECT i.id, @question, @answer, @createdAt
              FROM items i
             WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid
               AND NOT EXISTS (SELECT 1 FROM ai_chat_turns x
                               WHERE x.item_id = i.id AND x.question = @question
                                 AND x.answer = @answer AND x.created_at = @createdAt);";
        using var probe = conn.CreateCommand();
        // 0 插入有两种来历：同轮已在（挡下＝对上了）或条目没对上（P-9 要数的）。一次 EXISTS 分开：
        // probe 与 INSERT 用同一颗归一后的键——两把尺子不一致会把「其实对上了」误判成失配。
        probe.CommandText = @"
            SELECT EXISTS(SELECT 1 FROM items i
                            JOIN ai_chat_turns x ON x.item_id = i.id
                           WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid
                             AND x.question = @question AND x.answer = @answer
                             AND x.created_at = @createdAt);";
        var pSrc = cmd.Parameters.Add("@src", SqliteType.Text);
        var pSid = cmd.Parameters.Add("@sid", SqliteType.Text);
        var pQuestion = cmd.Parameters.Add("@question", SqliteType.Text);
        var pAnswer = cmd.Parameters.Add("@answer", SqliteType.Text);
        var pCreatedAt = cmd.Parameters.Add("@createdAt", SqliteType.Integer);
        var qSrc = probe.Parameters.Add("@src", SqliteType.Text);
        var qSid = probe.Parameters.Add("@sid", SqliteType.Text);
        var qQuestion = probe.Parameters.Add("@question", SqliteType.Text);
        var qAnswer = probe.Parameters.Add("@answer", SqliteType.Text);
        var qCreatedAt = probe.Parameters.Add("@createdAt", SqliteType.Integer);
        long resolved = 0;

        foreach (var t in turns)
        {
            // 事务内逐行查取消（片212·P-36）：抛出去由 using tx 回滚这一段，已过的行不留半截事务。
            ct.ThrowIfCancellationRequested();
            var sid = UriNormalizer.Normalize(t.SourceId);
            pSrc.Value = t.Source;
            pSid.Value = sid;
            pQuestion.Value = t.Question;
            pAnswer.Value = t.Answer;
            pCreatedAt.Value = t.CreatedAt;
            if (cmd.ExecuteNonQuery() > 0)
            {
                resolved++;
                continue;
            }
            qSrc.Value = t.Source;
            qSid.Value = sid;
            qQuestion.Value = t.Question;
            qAnswer.Value = t.Answer;
            qCreatedAt.Value = t.CreatedAt;
            if (Convert.ToInt64(probe.ExecuteScalar()) == 1L) resolved++;
        }
        tx.Commit();
        return Task.FromResult(resolved);
    }

    public Task ClearAiChatTurnsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // ai_chat_turns 无外键：ClearItemsAsync 不级联清它——Replace 的「精确还原」要显式走这一步（片396），
        // 否则旧问答以孤儿行留库、导入后新旧两代并存。
        cmd.CommandText = "DELETE FROM ai_chat_turns;";
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ItemBoardRecord>> ExportItemBoardsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 孤儿行（条目已删）JOIN 不上就没行：主人不跟着走就别带——与摘抄/问答历史认领同一口径（片398·P-336）。
        // 序＝条目业务键＋scene_id 升序：确定性保校验和（双键行 (item, scene) 本身唯一，序无须再带 created_at）。
        // 板档本体不在此列：它走包里的 boards 文件族（PlanBoardScenes 片146）——表只管「哪块板跟着哪颗条目」那本账。
        cmd.CommandText = @"
            SELECT i.source, IFNULL(i.source_id, ''), b.scene_id, b.created_at
            FROM item_boards b
            JOIN items i ON i.id = b.item_id
            ORDER BY i.source ASC, IFNULL(i.source_id, '') ASC, b.scene_id ASC;";
        var list = new List<ItemBoardRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            list.Add(new ItemBoardRecord(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt64(3)));
        }
        return Task.FromResult<IReadOnlyList<ItemBoardRecord>>(list);
    }

    // P-9(B)（片398·P-336）：@sid 与 ImportUserStateAsync/ImportAiChatTurnsAsync 同一把尺子——
    // 先跑 UriNormalizer.Normalize 再匹配，跨归一规则版本的老备份不再静默 0 行。
    // P-9（计数诚实性）：回传「对上了」的条数——含 NOT EXISTS 幂等挡下的（同一份备份 Merge 重跑
    // 是文档口径的常规操作）；只有条目没对上的才不计入，0 命中不冒充「已恢复」。
    public Task<long> ImportItemBoardsAsync(IReadOnlyList<ItemBoardRecord> boards, CancellationToken ct)
    {
        if (boards.Count == 0) return Task.FromResult(0L);
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        using var cmd = conn.CreateCommand();
        // 本地已在挡下：挂联是用户的归属记录（非可再生物），本地已有的挂联原样留下——
        // 重跑同一份备份不翻倍，备份之后本地新挂的不被旧快照挤掉。
        // 挡下键＝双键（条目＋scene_id，表自己的 UNIQUE 口径）——created_at 不参与：
        // 挂联的身份就是双键，本地先挂的那一刻照留（同一块板在两台机器上先后挂同一颗条目，是同一件事）。
        cmd.CommandText = @"
            INSERT INTO item_boards (item_id, scene_id, created_at)
            SELECT i.id, @sceneId, @createdAt
              FROM items i
             WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid
               AND NOT EXISTS (SELECT 1 FROM item_boards x
                               WHERE x.item_id = i.id AND x.scene_id = @sceneId);";
        using var probe = conn.CreateCommand();
        // 0 插入有两种来历：挂联已在（挡下＝对上了）或条目没对上（P-9 要数的）。一次 EXISTS 分开：
        // probe 与 INSERT 用同一颗归一后的键——两把尺子不一致会把「其实对上了」误判成失配。
        probe.CommandText = @"
            SELECT EXISTS(SELECT 1 FROM items i
                            JOIN item_boards x ON x.item_id = i.id
                           WHERE i.source = @src AND IFNULL(i.source_id, '') = @sid
                             AND x.scene_id = @sceneId);";
        var pSrc = cmd.Parameters.Add("@src", SqliteType.Text);
        var pSid = cmd.Parameters.Add("@sid", SqliteType.Text);
        var pSceneId = cmd.Parameters.Add("@sceneId", SqliteType.Text);
        var pCreatedAt = cmd.Parameters.Add("@createdAt", SqliteType.Integer);
        var qSrc = probe.Parameters.Add("@src", SqliteType.Text);
        var qSid = probe.Parameters.Add("@sid", SqliteType.Text);
        var qSceneId = probe.Parameters.Add("@sceneId", SqliteType.Text);
        long resolved = 0;

        foreach (var b in boards)
        {
            // 事务内逐行查取消（片212·P-36）：抛出去由 using tx 回滚这一段，已过的行不留半截事务。
            ct.ThrowIfCancellationRequested();
            var sid = UriNormalizer.Normalize(b.SourceId);
            pSrc.Value = b.Source;
            pSid.Value = sid;
            pSceneId.Value = b.SceneId;
            pCreatedAt.Value = b.CreatedAt;
            if (cmd.ExecuteNonQuery() > 0)
            {
                resolved++;
                continue;
            }
            qSrc.Value = b.Source;
            qSid.Value = sid;
            qSceneId.Value = b.SceneId;
            if (Convert.ToInt64(probe.ExecuteScalar()) == 1L) resolved++;
        }
        tx.Commit();
        return Task.FromResult(resolved);
    }

    public Task ClearItemBoardsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // item_boards 无外键：ClearItemsAsync 不级联清它——Replace 的「精确还原」要显式走这一步（片398），
        // 否则旧挂联以孤儿行留库、导入后新旧两代并存。
        cmd.CommandText = "DELETE FROM item_boards;";
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    public Task ReindexAllSearchTextAsync(CancellationToken ct)
    {
        // 还原收尾做「全表」search_text 重算 + FTS rebuild，复用迁移里的同一口径（单一真源）。
        // 为什么全表而非只补带标签的行：ImportUserStateAsync 用裸 UPDATE SET notes 改正文却不重算
        // search_text，AFTER UPDATE 触发器只会按旧 search_text 重灌 → 未打标签行的还原笔记永远搜不到。
        // 全表重算把带/不带标签的行一并覆盖；还原是一次性离线操作，代价可接受，且方法幂等。
        using var conn = _factory.Open();
        MigrationRunner.RebuildSearchTextAndIndex(conn, ct);
        return Task.CompletedTask;
    }

    /// <summary>
    /// 覆盖恢复的第一步：清空整张 items。
    /// <para><b>这里刻意不碰剪贴板图片目录</b>（§3-Q6 第二类）：清库会把图片行删掉，而 b 期备份不带图片本体，
    /// 于是那些 PNG 一夜之间没有行认领。它们必须<b>留着</b>并由对账数出来、由用户点"清理孤儿"处理——
    /// 一次"恢复备份"绝不该顺带删掉用户磁盘上看得见的文件，那是最难解释的一类越权。</para>
    /// <para>反过来（恢复进来的行指向本机没有的文件）是 §3-Q6 第一类，由 <c>clipMissing</c> 如实标出来，
    /// 恢复文案已经把这层意思说给用户了（<c>BackupService.RestoreAsync</c>）。</para>
    /// </summary>
    public Task ClearItemsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // items_ad_fts 触发器会同步清理 FTS；item_tags 由外键 ON DELETE CASCADE 清理
        cmd.CommandText = "DELETE FROM items;";
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    public Task ClearItemTagLinksAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM item_tags;";
        cmd.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    // ==================== 内部 ====================

    /// <summary>
    /// gist file_names 列 → 文件名集合（片394）。坏 JSON＝空集合防御式收（⛔ 抛——导出这一路
    /// 不该被一段坏 JSON 掀翻；空集合是「哪些文件」读数的诚实降级）。与
    /// <c>ItemRepository.Gists</c> 的读腿同一口径（序列化住在写入者身边，读侧各自防御式收）。
    /// </summary>
    private static List<string> DeserializeGistFileNames(string json)
    {
        try
        {
            var parsed = JsonSerializer.Deserialize<List<string>>(json);
            if (parsed is null) return new List<string>();
            parsed.RemoveAll(string.IsNullOrEmpty);
            return parsed;
        }
        catch (JsonException)
        {
            return new List<string>();
        }
    }

    private static IReadOnlyList<Item> Slice(IReadOnlyList<Item> source, int offset, int count)
    {
        int n = Math.Min(count, source.Count - offset);
        var result = new List<Item>(n);
        for (int i = 0; i < n; i++) result.Add(source[offset + i]);
        return result;
    }

    private static Item MapItem(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Type = Enum.TryParse<ItemType>(r.GetString(1), ignoreCase: true, out var t) ? t : ItemType.Bookmark,
        Source = r.GetString(2),
        SourceId = r.IsDBNull(3) ? string.Empty : r.GetString(3),
        Title = r.GetString(4),
        Subtitle = r.IsDBNull(5) ? string.Empty : r.GetString(5),
        Uri = r.IsDBNull(6) ? string.Empty : r.GetString(6),
        Description = r.IsDBNull(7) ? null : r.GetString(7),
        StarsCount = r.IsDBNull(8) ? null : r.GetInt64(8),
        FileSize = r.IsDBNull(9) ? null : r.GetInt64(9),
        CreatedAt = r.GetInt64(10),
        UpdatedAt = r.GetInt64(11),
        SyncedAt = r.IsDBNull(12) ? null : r.GetInt64(12),
        ExtraJson = r.IsDBNull(13) ? null : r.GetString(13),
        Hidden = r.GetInt64(14) != 0,
        Pinned = r.IsDBNull(15) ? false : r.GetInt64(15) != 0,
        Notes = r.IsDBNull(16) ? null : r.GetString(16),
    };
}
