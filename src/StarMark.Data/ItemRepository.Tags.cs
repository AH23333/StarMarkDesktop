#nullable enable
using System.Diagnostics;
using System.Text;
using Microsoft.Data.Sqlite;
using StarMark.Abstractions;
using StarMark.Abstractions.Clipboard;
using StarMark.Abstractions.Language;
using ActivityKind = StarMark.Abstractions.ActivityKind;

namespace StarMark.Data;

/// <summary>
/// 标签与笔记：条目用户状态的读写。 <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>
/// （partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// </summary>
public sealed partial class ItemRepository
{
    // ===== 标签 =====

    public async Task<IReadOnlyList<(string Name, int Count)>> GetAllTagsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 用 INNER JOIN 驱动标签集合：只列出仍有 item_tags 关联的标签。全库没有 DELETE FROM tags，
        // RemoveTagAsync/删条目/备份 Replace 都只清 item_tags，tags 行会残留成孤儿；用 LEFT JOIN 会让
        // 这些零引用孤儿以「(标签, 0)」幽灵形式永久挂在列表里（含备份还原后未重新挂接的历史标签）。
        // 注意：COUNT(i.id) 仍只计非隐藏条目（W-A 口径），故「条目全被隐藏」的标签因 item_tags 仍在而保留，
        // 本改动只剔除「无任何关联」的孤儿标签，不改动隐藏语义。
        cmd.CommandText = @"
            SELECT t.name, COUNT(i.id) AS cnt
            FROM tags t
            JOIN item_tags it ON it.tag_id = t.id
            LEFT JOIN items i ON i.id = it.item_id AND i.hidden = 0
            GROUP BY t.id
            ORDER BY cnt DESC, t.name ASC;";
        var result = new List<(string, int)>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            result.Add((reader.GetString(0), reader.GetInt32(1)));
        }
        return result;
    }

    public async Task<List<string>> GetTagsForItemAsync(long itemId, CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT t.name FROM tags t
            JOIN item_tags it ON it.tag_id = t.id
            WHERE it.item_id = @id
            ORDER BY t.name;";
        cmd.Parameters.AddWithValue("@id", itemId);
        var tags = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            tags.Add(reader.GetString(0));
        }
        return tags;
    }

    public async Task<bool> AddTagAsync(long itemId, string tagName, CancellationToken ct)
    {
        // P-15（AW 批发现 F-3）：与兄弟写入路径（快照循环／备份导入）同口径——先归一再落库。
        // 全空白＝拒（false＝没变化，不广播），带首尾空白折成净名，
        // 防"别的写入器永不复用、UI 也搜不到"的孤儿标签行。
        if (string.IsNullOrWhiteSpace(tagName))
        {
            return false;
        }
        tagName = tagName.Trim();

        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();

        // 获取或创建标签
        long tagId;
        using (var findTag = conn.CreateCommand())
        {
            findTag.CommandText = "SELECT id FROM tags WHERE name = @name COLLATE NOCASE";
            findTag.Parameters.AddWithValue("@name", tagName);
            var existing = await findTag.ExecuteScalarAsync(ct);
            if (existing is long id)
            {
                tagId = id;
            }
            else
            {
                using var createTag = conn.CreateCommand();
                createTag.CommandText = "INSERT INTO tags(name, created_at) VALUES(@name, @now); SELECT last_insert_rowid();";
                createTag.Parameters.AddWithValue("@name", tagName);
                createTag.Parameters.AddWithValue("@now", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                tagId = (long)(await createTag.ExecuteScalarAsync(ct))!;
            }
        }

        // 关联（幂等：INSERT OR IGNORE）。落到 0 行在这里只有一种解释——这个挂接本来就存在；
        // 目标条目不存在时 SQLite 直接抛 FOREIGN KEY 违例，OR IGNORE 并不咽它（P-40 复验时纠正的旧说法）。
        int linkRows;
        using (var link = conn.CreateCommand())
        {
            link.CommandText = "INSERT OR IGNORE INTO item_tags(item_id, tag_id, created_at) VALUES(@item, @tag, @now)";
            link.Parameters.AddWithValue("@item", itemId);
            link.Parameters.AddWithValue("@tag", tagId);
            link.Parameters.AddWithValue("@now", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            linkRows = await link.ExecuteNonQueryAsync(ct);
        }

        if (linkRows == 0)
        {
            // 到这里只有一个解释：这个挂接本来就存在（**外键违例不会被 OR IGNORE 咽掉**——SQLite 对 FK 直接抛，
            // 本批的 `AddingATagToAMissingItemThrows...` 就是量这件事的）。撤掉这笔事务是把它写成结构而不是运气：
            // "没挂上"就不该留下任何别的东西，比如一颗顺手新建、却谁都没用的空标签。
            await tx.RollbackAsync(ct);
            return false;
        }

        // 标签参与全文搜索：在同一事务内用 C# 侧 CJK 展开重建 search_text。
        await RebuildSearchTextAsync(conn, itemId, ct);

        // 打标来源位清 0（items.auto_tagged，v15·片357）：手动挂一颗也是「动过」——从这一刻起标签
        // 以用户为准，「自动」徽标随之消失。同一事务（挂接真落地才走到这，linkRows==0 早退了）。
        using (var clearFlag = conn.CreateCommand())
        {
            clearFlag.CommandText = "UPDATE items SET auto_tagged = 0 WHERE id = @id;";
            clearFlag.Parameters.AddWithValue("@id", itemId);
            await clearFlag.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);
        return true;
    }

    /// <summary>
    /// 一次事务给一批条目追加标签。<b>存在的理由是把往返压下来</b>：逐条 <see cref="AddTagAsync"/>
    /// 时"500 条各加 2 个标签"要开 1000 次连接、起 1000 个事务、把同一条目的 search_text 重建 2 遍、
    /// 通知 1000 次；这里压成 1 次连接、每条目最多重建 1 次、整批通知 1 次。
    /// <para>
    /// <b>语义与逐条调用严格一致</b>：只追加不替换、已关联的跳过、标签名按 NOCASE 复用同一行、
    /// 发生变化的条目各写一条「修改」活动。两点是有意的差别：
    /// ① 全批都没有可加的东西时<b>一条语句都不多发</b>（幂等重放不该在活动流里留下足迹）；
    /// ② 条目在读取后已被删除，则整条跳过——不给一个不存在的条目建关联（外键会拒，但那时已经花了语句）。
    /// </para>
    /// </summary>
    public async Task<int> TagItemsAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct)
        => (await TagItemsCoreAsync(assignments, ct, logActivity: true, markAutoTagged: false)).ChangedItems;

    /// <summary>P-90「整批撤销」的读半边：同一核心，把<b>真的新挂上的差集</b>一并交回来。</summary>
    public async Task<TagItemsOutcome> TagItemsRecordedAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct)
        => await TagItemsCoreAsync(assignments, ct, logActivity: true, markAutoTagged: false);

    /// <summary>
    /// 自动打标引擎（片300·P-311）的写半边：<see cref="TagItemsAsync"/> 的无活动变体——
    /// 同一核心、同一幂等差集、同一整批一次通知，两处差别：①<b>不写活动流水</b>；②<b>真挂上的
    /// 条目各记一行墓碑</b>（auto_tag_tombstones，v9）——「引擎替这条做过主」落进同一事务，
    /// 标签挂了墓碑没记的窗口不存在；墓碑是下一刀「用户删过就别再打回」的判据。
    /// <para>为什么单独开门而不给 <see cref="TagItemsAsync"/> 加参数：活动与墓碑的口径都是
    /// 调用方的<b>身份</b>而非选项——「用户在界面上的批量整理」要留痕不要墓碑、「后台引擎的
    /// 自动收纳」反过来，让接口签名把这件事说死，调用方就不可能选错（#51：后台 sync/upsert
    /// 不记活动事件）。</para>
    /// </summary>
    public async Task<int> ApplyAutoTagsAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct)
        => (await TagItemsCoreAsync(assignments, ct, logActivity: false, markAutoTagged: true)).ChangedItems;

    /// <summary>
    /// 规则引擎（⑭·片329）add_tag 动作的写半边（接口注释正本在 <see cref="IItemRepository.ApplyRuleTagsAsync"/>）：
    /// <see cref="ApplyAutoTagsAsync"/> 的免墓碑变体——同一核心、同一幂等差集、同一无活动整批（#51），
    /// 差别只是 <paramref name="markAutoTagged"/> 传 false：规则命中是用户显式配置的意图表达，
    /// 不是启发式引擎替用户做主，auto_tag_tombstones 不适用（防重由 rule_runs 拦）。
    /// </summary>
    public async Task<int> ApplyRuleTagsAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct)
        => (await TagItemsCoreAsync(assignments, ct, logActivity: false, markAutoTagged: false)).ChangedItems;

    /// <summary>墓碑读面（片301·P-311 第二刀）：auto_tag_tombstones 全表 id 集合。
    /// 一连接一次读（引擎一轮只问一遍）；空表也照走——「没有墓碑」与「读失败」对引擎是两种局面。</summary>
    public async Task<IReadOnlyCollection<long>> GetAutoTagTombstonesAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT item_id FROM auto_tag_tombstones;";
        var ids = new HashSet<long>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) ids.Add(r.GetInt64(0));
        return ids;
    }

    /// <summary>
    /// 批量追加的核心（<see cref="TagItemsAsync"/>、<see cref="TagItemsRecordedAsync"/> 与
    /// <see cref="ApplyAutoTagsAsync"/> 共用，判据单源）。
    /// <b>存在的理由是把往返压下来</b>：逐条 <see cref="AddTagAsync"/>
    /// 时"500 条各加 2 个标签"要开 1000 次连接、起 1000 个事务、把同一条目的 search_text 重建 2 遍、
    /// 通知 1000 次；这里压成 1 次连接、每条目最多重建 1 次、整批通知 1 次。
    /// <para>
    /// <b>语义与逐条调用严格一致</b>：只追加不替换、已关联的跳过、标签名按 NOCASE 复用同一行、
    /// <paramref name="logActivity"/> 为真时发生变化的条目各写一条「修改」活动。两点是有意的差别：
    /// ① 全批都没有可加的东西时<b>一条语句都不多发</b>（幂等重放不该在活动流里留下足迹）；
    /// ② 条目在读取后已被删除，则整条跳过——不给一个不存在的条目建关联（外键会拒，但那时已经花了语句）。
    /// </para>
    /// <para>差集（返回值）＝<b>已关联的不算</b>：应用前就挂着的同名标签不在里面——
    /// 撤销记录只信这份差集，才摘得掉 AI 加的而保得住用户手打的。</para>
    /// </summary>
    private async Task<TagItemsOutcome> TagItemsCoreAsync(IReadOnlyList<ItemTagAssignment> assignments, CancellationToken ct, bool logActivity, bool markAutoTagged)
    {
        if (assignments is null || assignments.Count == 0)
            return new TagItemsOutcome(0, Array.Empty<ItemTagAssignment>());

        // 入参先收口：同一条目重复出现要并起来，否则后面按差集算会漏
        var wanted = new Dictionary<long, List<string>>();
        foreach (var assignment in assignments)
        {
            if (assignment is null || assignment.ItemId <= 0 || assignment.Tags is null) continue;
            if (!wanted.TryGetValue(assignment.ItemId, out var names)) wanted[assignment.ItemId] = names = new List<string>();
            foreach (var raw in assignment.Tags)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var name = raw.Trim();
                if (!names.Any(has => string.Equals(has, name, StringComparison.OrdinalIgnoreCase))) names.Add(name);
            }
        }
        if (wanted.Count == 0)
            return new TagItemsOutcome(0, Array.Empty<ItemTagAssignment>());

        var ids = wanted.Keys.ToList();
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();

        // ① 一次读回这批条目已有的标签（大小写不敏感比对用）
        var existing = new Dictionary<long, HashSet<string>>();
        foreach (var chunk in Chunks(ids))
        {
            using var read = conn.CreateCommand();
            read.CommandText = @$"
                SELECT it.item_id, t.name FROM item_tags it JOIN tags t ON t.id = it.tag_id
                WHERE it.item_id IN ({InParams(chunk, read)});";
            await using var r = await read.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                var id = r.GetInt64(0);
                if (!existing.TryGetValue(id, out var set)) existing[id] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                set.Add(r.GetString(1));
            }
        }

        // ② 算差集
        var additions = new Dictionary<long, List<string>>();
        foreach (var (id, names) in wanted)
        {
            var has = existing.TryGetValue(id, out var set) ? set : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var fresh = names.Where(name => !has.Contains(name)).ToList();
            if (fresh.Count > 0) additions[id] = fresh;
        }
        if (additions.Count == 0)
            return new TagItemsOutcome(0, Array.Empty<ItemTagAssignment>());      // 没有任何可加的：直接结束，不写不通知

        // ③ 条目现在还在不在（批量整理跑几分钟，期间用户删掉某条是完全正常的）
        var rows = new Dictionary<long, (string Title, string? Uri, string Source, string SourceId, string? Description, string? Notes)>();
        foreach (var chunk in Chunks(additions.Keys.ToList()))
        {
            using var read = conn.CreateCommand();
            read.CommandText = @$"
                SELECT id, title, uri, source, source_id, description, notes FROM items
                WHERE id IN ({InParams(chunk, read)});";
            await using var r = await read.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
                rows[r.GetInt64(0)] = (
                    r.IsDBNull(1) ? string.Empty : r.GetString(1),
                    r.IsDBNull(2) ? null : r.GetString(2),
                    r.IsDBNull(3) ? string.Empty : r.GetString(3),
                    r.IsDBNull(4) ? string.Empty : r.GetString(4),
                    r.IsDBNull(5) ? null : r.GetString(5),
                    r.IsDBNull(6) ? null : r.GetString(6));
        }

        var live = additions.Where(pair => rows.ContainsKey(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
        if (live.Count == 0)
            return new TagItemsOutcome(0, Array.Empty<ItemTagAssignment>());

        // ④ 标签行：已知的名字一次查回来，缺的才建（RETURNING 省掉一次 last_insert_rowid）
        var neededNames = live.Values.SelectMany(names => names).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var tagIds = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        foreach (var chunk in Chunks(neededNames))
        {
            using var find = conn.CreateCommand();
            find.CommandText = $"SELECT id, name FROM tags WHERE name COLLATE NOCASE IN ({InParams(chunk, find, "tn")});";
            await using var r = await find.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) tagIds[r.GetString(1)] = r.GetInt64(0);
        }
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        foreach (var name in neededNames)
        {
            if (tagIds.ContainsKey(name)) continue;
            using var create = conn.CreateCommand();
            create.CommandText = "INSERT INTO tags(name, created_at) VALUES(@name, @now) RETURNING id;";
            create.Parameters.AddWithValue("@name", name);
            create.Parameters.AddWithValue("@now", now);
            tagIds[name] = (long)(await create.ExecuteScalarAsync(ct))!;
        }

        // ⑤ 建关联：每个 (条目, 新标签) 一条 INSERT OR IGNORE（幂等，靠的是唯一索引）
        foreach (var (id, names) in live)
        {
            foreach (var name in names)
            {
                using var link = conn.CreateCommand();
                link.CommandText = "INSERT OR IGNORE INTO item_tags(item_id, tag_id, created_at) VALUES(@item, @tag, @now);";
                link.Parameters.AddWithValue("@item", id);
                link.Parameters.AddWithValue("@tag", tagIds[name]);
                link.Parameters.AddWithValue("@now", now);
                await link.ExecuteNonQueryAsync(ct);
            }
        }

        // ⑥ 索引重建：每个变动的条目一次（标签并进 search_text 是全文检索的前提，见 EP/AM 两批的教训）。
        //    已有的 + 刚加的合起来就是最终状态，不必再回库里读一遍。
        foreach (var (id, names) in live)
        {
            var finalTags = new List<string>(existing.TryGetValue(id, out var has) ? has : Enumerable.Empty<string>());
            finalTags.AddRange(names);
            var row = rows[id];
            await WriteSearchTextAsync(conn, id, row.Title, row.Description, row.Notes, finalTags, ct);
        }

        // ⑤½ 自动打标的墓碑（markAutoTagged=true 路径）：真挂上了的条目各记一行
        //    「引擎替它做过主」（auto_tag_tombstones，v9）。**必须在同一事务里**——
        //    拆到事务外就有一扇窗口：标签已挂、墓碑没记，进程死在窗里＝用户下次清空标签后
        //    引擎不认账又打回去。INSERT OR IGNORE 靠 item_id 主键幂等（重放不重记）。
        if (markAutoTagged)
        {
            foreach (var id in live.Keys)
            {
                using var mark = conn.CreateCommand();
                mark.CommandText = "INSERT OR IGNORE INTO auto_tag_tombstones(item_id, tagged_at) VALUES(@item, @now);";
                mark.Parameters.AddWithValue("@item", id);
                mark.Parameters.AddWithValue("@now", now);
                await mark.ExecuteNonQueryAsync(ct);
            }
        }

        // ⑤¾ 打标来源位（items.auto_tagged，v15·片357·P-311 第五刀）：置 1/清 0 都在这颗核心里——
        //     引擎路径（markAutoTagged=true）置 1（条目卡「自动」徽标的判据＝「标签还是引擎放的那套」），
        //     其余路径（手动批量 TagItemsAsync/规则 ApplyRuleTagsAsync）清 0（「动过一次就以用户为准」）。
        //     **必须与 ⑤½ 一样在同一事务里**：标签挂了位没记（或反之）都是「徽标与库各说各话」的窗口。
        //     全批一句话（分块 IN），不随条目数翻语句。
        foreach (var chunk in Chunks(live.Keys.ToList()))
        {
            using var flag = conn.CreateCommand();
            flag.CommandText = $"UPDATE items SET auto_tagged = @v WHERE id IN ({InParams(chunk, flag, "at")});";
            flag.Parameters.AddWithValue("@v", markAutoTagged ? 1 : 0);
            await flag.ExecuteNonQueryAsync(ct);
        }

        // ⑦ 活动流水：整批一次多行 INSERT + 一次裁剪（逐条写的话光活动就两倍语句数）。
        //    后台引擎路径（logActivity=false，见 ApplyAutoTagsAsync）跳过：几千条自动打标若各记一笔，
        //    500 条环形缓冲一口就被刷穿，活动流从此只见打标不见别的（#51「后台 sync/upsert 不记活动事件」口径）。
        if (logActivity)
        {
            var activityRows = new List<(ActivityKind Kind, string? Key, string Title, string? Uri)>();
            foreach (var id in live.Keys.OrderBy(id => id))
            {
                var row = rows[id];
                activityRows.Add((ActivityKind.ItemModify, row.Source + ":" + row.SourceId, row.Title, row.Uri));
            }
            await LogActivitiesOnConnection(conn, tx, activityRows, ct);
        }

        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);       // 整批只通知一次：每条都通知会让所有常驻组件各重读一遍库
        // 差集只交"落在活条目上的"：读取后被删的条目一个挂接都没建，撤销记录里也⛔ 有它。
        return new TagItemsOutcome(live.Count,
            live.Select(pair => new ItemTagAssignment(pair.Key, pair.Value)).ToList());
    }

    /// <summary>
    /// P-90「整批撤销」的写半边：一次事务摘掉一批条目身上列名的标签挂接（形状镜像
    /// <see cref="TagItemsCoreAsync"/>）。<b>只摘列出来的</b>——没列到的原样保留，
    /// 列到但已不在（手删过/条目已删）的跳过不抛；全批没有可摘的时不发任何写语句。
    /// </summary>
    public async Task<int> UntagItemsAsync(IReadOnlyList<ItemTagAssignment> removals, CancellationToken ct)
    {
        if (removals is null || removals.Count == 0) return 0;

        // 入参先收口：同一条目重复出现要并起来（与 TagItemsCoreAsync 同一形状）
        var wanted = new Dictionary<long, List<string>>();
        foreach (var removal in removals)
        {
            if (removal is null || removal.ItemId <= 0 || removal.Tags is null) continue;
            if (!wanted.TryGetValue(removal.ItemId, out var names)) wanted[removal.ItemId] = names = new List<string>();
            foreach (var raw in removal.Tags)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var name = raw.Trim();
                if (!names.Any(has => string.Equals(has, name, StringComparison.OrdinalIgnoreCase))) names.Add(name);
            }
        }
        if (wanted.Count == 0) return 0;

        var ids = wanted.Keys.ToList();
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();

        // ① 一次读回这批条目现在真挂着的标签：撤销面对的是"应用之后库又动过"的常态，只摘两边都点名的
        var existing = new Dictionary<long, HashSet<string>>();
        foreach (var chunk in Chunks(ids))
        {
            using var read = conn.CreateCommand();
            read.CommandText = @$"
                SELECT it.item_id, t.name FROM item_tags it JOIN tags t ON t.id = it.tag_id
                WHERE it.item_id IN ({InParams(chunk, read)});";
            await using var r = await read.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                var id = r.GetInt64(0);
                if (!existing.TryGetValue(id, out var set)) existing[id] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                set.Add(r.GetString(1));
            }
        }

        // ② 差集：列到的 ∩ 真挂着的——没挂着的跳过（幂等），没列到的一根手指都不碰
        var toRemove = new Dictionary<long, List<string>>();
        foreach (var (id, names) in wanted)
        {
            if (!existing.TryGetValue(id, out var has)) continue;
            var doomed = names.Where(has.Contains).ToList();
            if (doomed.Count > 0) toRemove[id] = doomed;
        }
        if (toRemove.Count == 0) return 0;      // 没有任何可摘的：直接结束，不写不通知

        // ③ 条目现在还在不在（撤销离应用可能隔了很久，期间删条目完全正常）
        var rows = new Dictionary<long, (string Title, string? Uri, string Source, string SourceId, string? Description, string? Notes)>();
        foreach (var chunk in Chunks(toRemove.Keys.ToList()))
        {
            using var read = conn.CreateCommand();
            read.CommandText = @$"
                SELECT id, title, uri, source, source_id, description, notes FROM items
                WHERE id IN ({InParams(chunk, read)});";
            await using var r = await read.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
                rows[r.GetInt64(0)] = (
                    r.IsDBNull(1) ? string.Empty : r.GetString(1),
                    r.IsDBNull(2) ? null : r.GetString(2),
                    r.IsDBNull(3) ? string.Empty : r.GetString(3),
                    r.IsDBNull(4) ? string.Empty : r.GetString(4),
                    r.IsDBNull(5) ? null : r.GetString(5),
                    r.IsDBNull(6) ? null : r.GetString(6));
        }

        var live = toRemove.Where(pair => rows.ContainsKey(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
        if (live.Count == 0) return 0;

        // ④ 摘挂接：与 DetachTagsAsync 同一口径——只删关联、不删 tags 行（孤儿由 GetAllTagsAsync 的 INNER JOIN 挡掉）
        foreach (var (id, names) in live)
        {
            using var unlink = conn.CreateCommand();
            unlink.CommandText = $@"
                DELETE FROM item_tags
                WHERE item_id = @item
                  AND tag_id IN (SELECT id FROM tags WHERE name COLLATE NOCASE IN ({InParams(names.ToList(), unlink, "dn")}));";
            unlink.Parameters.AddWithValue("@item", id);
            await unlink.ExecuteNonQueryAsync(ct);
        }

        // ⑤ 索引重建：每个变动的条目一次，最终状态＝现有的减去刚摘的，不必再回库里读一遍
        foreach (var (id, names) in live)
        {
            var finalTags = existing.TryGetValue(id, out var has)
                ? has.Where(tag => !names.Any(doomed => string.Equals(doomed, tag, StringComparison.OrdinalIgnoreCase))).ToList()
                : new List<string>();
            var row = rows[id];
            await WriteSearchTextAsync(conn, id, row.Title, row.Description, row.Notes, finalTags, ct);
        }

        // ⑤½ 打标来源位清 0（items.auto_tagged，v15·片357）：批量摘也是「动过」——从这一刻起标签以
        //     用户为准，「自动」徽标随之消失。同一事务、整批分块一句话（口径同 TagItemsCoreAsync ⑤¾）。
        foreach (var chunk in Chunks(live.Keys.ToList()))
        {
            using var clearFlag = conn.CreateCommand();
            clearFlag.CommandText = $"UPDATE items SET auto_tagged = 0 WHERE id IN ({InParams(chunk, clearFlag, "ut")});";
            await clearFlag.ExecuteNonQueryAsync(ct);
        }

        // ⑥ 活动流水：整批一次多行 INSERT + 一次裁剪（与批量打标签同款）
        var activityRows = new List<(ActivityKind Kind, string? Key, string Title, string? Uri)>();
        foreach (var id in live.Keys.OrderBy(id => id))
        {
            var row = rows[id];
            activityRows.Add((ActivityKind.ItemModify, row.Source + ":" + row.SourceId, row.Title, row.Uri));
        }
        await LogActivitiesOnConnection(conn, tx, activityRows, ct);

        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);       // 整批只通知一次
        return live.Count;
    }

    /// <summary>IN (…) 的参数个数上限。SQLite 默认变量上限是 999（老版本）——留足余量分块，
    /// 免得"条目多了"变成一个看不懂的 SqliteException。</summary>
    private const int InChunkSize = 400;

    private static IEnumerable<List<T>> Chunks<T>(IReadOnlyList<T> items)
    {
        for (var i = 0; i < items.Count; i += InChunkSize)
            yield return items.Skip(i).Take(InChunkSize).ToList();
    }

    /// <summary>给命令挂上 @<paramref name="prefix"/>0…n 并返回 SQL 里的占位串。<b>只用参数化</b>：
    /// 拼字符串的那条路一旦被复用就是注入面。</summary>
    private static string InParams<T>(List<T> values, SqliteCommand command, string prefix = "in")
    {
        var names = new List<string>(values.Count);
        for (var i = 0; i < values.Count; i++)
        {
            var name = "@" + prefix + i;
            command.Parameters.AddWithValue(name, values[i]!);
            names.Add(name);
        }
        return string.Join(",", names);
    }

    /// <summary>批量写活动流水。<b>与 <see cref="LogActivityOnConnection"/> 同一套环形缓冲口径</b>（只留最近 500 条），
    /// 区别只在于一次多行 INSERT、最后裁剪一次，而不是每条都数一遍总数。</summary>
    private static async Task LogActivitiesOnConnection(
        SqliteConnection conn, ImmediateTxn tx,
        IReadOnlyList<(ActivityKind Kind, string? Key, string Title, string? Uri)> rows, CancellationToken ct)
    {
        for (var start = 0; start < rows.Count; start += InChunkSize)
        {
            var slice = rows.Skip(start).Take(InChunkSize).ToList();
            using var insert = conn.CreateCommand();
            var valueGroups = new List<string>(slice.Count);
            for (var i = 0; i < slice.Count; i++)
            {
                valueGroups.Add($"(@at{i}, @kind{i}, @key{i}, @title{i}, @uri{i})");
                insert.Parameters.AddWithValue($"@at{i}", DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                insert.Parameters.AddWithValue($"@kind{i}", slice[i].Kind.ToString().ToLowerInvariant());
                insert.Parameters.AddWithValue($"@key{i}", (object?)slice[i].Key ?? DBNull.Value);
                insert.Parameters.AddWithValue($"@title{i}", slice[i].Title);
                insert.Parameters.AddWithValue($"@uri{i}", (object?)slice[i].Uri ?? DBNull.Value);
            }
            insert.CommandText = "INSERT INTO activity(at, kind, item_key, title, uri) VALUES " + string.Join(",", valueGroups) + ";";
            await insert.ExecuteNonQueryAsync(ct);
        }

        using var countCmd = conn.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) - 500 FROM activity;";
        var overflow = Convert.ToInt64(await countCmd.ExecuteScalarAsync(ct));
        if (overflow <= 0) return;
        using var prune = conn.CreateCommand();
        prune.CommandText = "DELETE FROM activity WHERE id IN (SELECT id FROM activity ORDER BY at ASC, id ASC LIMIT @n);";
        prune.Parameters.AddWithValue("@n", overflow);
        await prune.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// 一次连接写入一批活动事件（拖入 N 个快捷入口时的那一圈写库：逐条 <see cref="LogActivityAsync"/>
    /// 就是 N 次开库 + N 次数总数 + N 次裁剪）。环形缓冲口径与单条完全一致：整批插完只裁一次，仍留最近 500 条。
    /// </summary>
    public async Task LogActivitiesAsync(IReadOnlyList<ActivityDraft> events, CancellationToken ct = default)
    {
        if (events is not { Count: > 0 }) return;             // 空批不开库：没有"什么都没记"还要惊动组件的道理
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        var rows = new List<(ActivityKind Kind, string? Key, string Title, string? Uri)>(events.Count);
        foreach (var e in events) rows.Add((e.Kind, e.ItemKey, e.Title, e.Uri));
        await LogActivitiesOnConnection(conn, tx, rows, ct);
        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);   // 活动事件本身也是「数据」：让常驻的最近活动格即时跟上，整批一次
    }

    public async Task<bool> RemoveTagAsync(long itemId, string tagName, CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            DELETE FROM item_tags
            WHERE item_id = @item
              AND tag_id = (SELECT id FROM tags WHERE name = @name COLLATE NOCASE);";
        cmd.Parameters.AddWithValue("@item", itemId);
        cmd.Parameters.AddWithValue("@name", tagName);
        var rows = await cmd.ExecuteNonQueryAsync(ct);
        if (rows == 0) return false;      // 那个挂接本来就不在（或标签名不存在）：没变化，不重建索引也不广播（P-40）
        // 删标签同样影响 search_text（标签词应随之从索引移除）。
        await RebuildSearchTextAsync(conn, itemId, ct);

        // 打标来源位清 0（items.auto_tagged，v15·片357）：chip 上的 ✕ 摘一颗也是「动过」——标签从这一刻
        // 以用户为准，「自动」徽标随之消失。真摘到东西才走到这（rows==0 早退），位不会白写。
        using (var clearFlag = conn.CreateCommand())
        {
            clearFlag.CommandText = "UPDATE items SET auto_tagged = 0 WHERE id = @id;";
            clearFlag.Parameters.AddWithValue("@id", itemId);
            await clearFlag.ExecuteNonQueryAsync(ct);
        }

        DataChangeHub.Notify(DataChangeKind.Items);
        return true;
    }

    /// <summary>
    /// 批量清理「只有一个条目」的标签（片380）。语义与口径详见接口注释
    /// （<see cref="StarMark.Abstractions.IItemRepository.PruneSingleItemTagsAsync"/>）。
    /// </summary>
    public async Task<IReadOnlyList<string>> PruneSingleItemTagsAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();

        // ① 选靶：非隐藏计数 == 1——与 GetAllTagsAsync 显示的计数同一把尺（云里看到「1」的才算），
        //    连「条目全被隐藏但关联还在」的 0 计数幽灵都不碰：那些等用户自己显隐处理，不混进这一刀。
        var tagIds = new List<long>();
        var names = new List<string>();
        using (var select = conn.CreateCommand())
        {
            select.CommandText = @"
                SELECT t.id, t.name
                FROM tags t
                JOIN item_tags it ON it.tag_id = t.id
                LEFT JOIN items i ON i.id = it.item_id AND i.hidden = 0
                GROUP BY t.id
                HAVING COUNT(i.id) = 1
                ORDER BY t.name;";
            await using var reader = await select.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                tagIds.Add(reader.GetInt64(0));
                names.Add(reader.GetString(1));
            }
        }
        if (tagIds.Count == 0) return Array.Empty<string>();   // 没靶子：不发写语句、不广播（幂等口径同 P-40）

        // ② 受影响条目（含隐藏条目上的关联——一并摘，否则隐藏关联把标签以「计数 0」幽灵留在云里）
        var affected = new List<long>();
        foreach (var chunk in Chunks(tagIds))
        {
            using var read = conn.CreateCommand();
            read.CommandText = $"SELECT DISTINCT it.item_id FROM item_tags it WHERE it.tag_id IN ({InParams(chunk, read, "pr")});";
            await using var reader = await read.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) affected.Add(reader.GetInt64(0));
        }
        var itemIds = affected.Distinct().ToList();

        // ③ 摘关联（tags 行保留——全库从不删 tags 行，孤儿由 GetAllTagsAsync 的 INNER JOIN 挡掉）
        foreach (var chunk in Chunks(tagIds))
        {
            using var del = conn.CreateCommand();
            del.CommandText = $"DELETE FROM item_tags WHERE tag_id IN ({InParams(chunk, del, "pd")});";
            await del.ExecuteNonQueryAsync(ct);
        }

        // ④ 受影响条目逐个收尾：重建 search_text（标签词随之从索引移除）＋ 清 auto_tagged（标签被用户动过）
        foreach (var itemId in itemIds)
        {
            await RebuildSearchTextAsync(conn, itemId, ct);
            using var clearFlag = conn.CreateCommand();
            clearFlag.CommandText = "UPDATE items SET auto_tagged = 0 WHERE id = @id;";
            clearFlag.Parameters.AddWithValue("@id", itemId);
            await clearFlag.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);   // 标签云/各页 chips/搜索索引都靠这条刷新
        return names;
    }

    /// <summary>
    /// 标签编辑器的唯一写入出口：读现状 → 算差集 → 一次事务里删/建/关联 → 重建索引一次 → 记一笔活动 → 通知一次。
    /// <para>
    /// <b>search_text 只在最终状态下重建一次</b>是这里比逐条调用更重要的差别：
    /// 逐条调用时中间每次重建用的都是半成品标签集，最后一次才是对的——
    /// 中途被查询命中就会拿到一个"少了刚加的标签"的索引。
    /// </para>
    /// </summary>
    public async Task<TagEditResult> SetItemTagsAsync(long itemId, IReadOnlyList<string> desired, CancellationToken ct = default)
    {
        if (itemId <= 0) return TagEditResult.Unchanged;

        // 目标集合先收口（去空白、去重、大小写不敏感）：编辑器那边已经做一次，这里再做一次是因为
        // 存档/撤销/批量路径都可能把同一个名字给两遍，差集算错会写出重复关联。
        var target = new List<string>();
        if (desired is not null)
        {
            foreach (var raw in desired)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var name = raw.Trim();
                if (!target.Any(has => string.Equals(has, name, StringComparison.OrdinalIgnoreCase))) target.Add(name);
            }
        }

        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();

        var row = await ReadItemShellAsync(conn, tx, itemId, ct);
        if (row is null) return TagEditResult.Unchanged;      // 条目已经不在了：编辑动作没有落点

        var current = await ReadTagNamesAsync(conn, tx, itemId, ct);
        var currentSet = new HashSet<string>(current, StringComparer.OrdinalIgnoreCase);
        var targetSet = new HashSet<string>(target, StringComparer.OrdinalIgnoreCase);

        var removed = current.Where(name => !targetSet.Contains(name)).ToList();
        var added = target.Where(name => !currentSet.Contains(name)).ToList();
        if (removed.Count == 0 && added.Count == 0)
            return new TagEditResult(false, 0, 0, current);   // 原样保存：不发写语句、不记活动

        if (removed.Count > 0) await DetachTagsAsync(conn, tx, itemId, removed, ct);
        if (added.Count > 0) await AttachTagsAsync(conn, tx, itemId, added, ct);

        var finalTags = targetSet.Count == 0 ? new List<string>() : target;
        await WriteSearchTextAsync(conn, itemId, row.Value.Title, row.Value.Description, row.Value.Notes, finalTags, ct);

        // 打标来源位清 0（items.auto_tagged，v15·片357）：编辑器是用户亲手改——从这一刻起标签以用户为准，
        // 条目卡那枚「自动」徽标随之消失。同一事务（位与标签差集同拍）。
        using (var clearFlag = conn.CreateCommand())
        {
            clearFlag.CommandText = "UPDATE items SET auto_tagged = 0 WHERE id = @id;";
            clearFlag.Parameters.AddWithValue("@id", itemId);
            await clearFlag.ExecuteNonQueryAsync(ct);
        }

        await LogActivityOnConnection(conn, ActivityKind.ItemModify,
            row.Value.Source + ":" + row.Value.SourceId, row.Value.Title, row.Value.Uri, ct);

        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);
        return new TagEditResult(true, added.Count, removed.Count, finalTags);
    }

    /// <summary>条目上那几个"重建索引/记活动"要用的字段，一次读回。</summary>
    private static async Task<(string Title, string? Description, string? Notes, string? Uri, string Source, string SourceId)?>
        ReadItemShellAsync(SqliteConnection conn, ImmediateTxn tx, long itemId, CancellationToken ct)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT title, description, notes, uri, source, source_id FROM items WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", itemId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return (
            reader.IsDBNull(0) ? string.Empty : reader.GetString(0),
            reader.IsDBNull(1) ? null : reader.GetString(1),
            reader.IsDBNull(2) ? null : reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
            reader.IsDBNull(5) ? string.Empty : reader.GetString(5));
    }

    private static async Task<List<string>> ReadTagNamesAsync(
        SqliteConnection conn, ImmediateTxn tx, long itemId, CancellationToken ct)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT t.name FROM item_tags it JOIN tags t ON t.id = it.tag_id
            WHERE it.item_id = @id ORDER BY t.name;";
        cmd.Parameters.AddWithValue("@id", itemId);
        var names = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) names.Add(reader.GetString(0));
        return names;
    }

    /// <summary>解绑一批标签。<b>只删关联、不删 tags 行</b>：与 <see cref="RemoveTagAsync"/> 同口径
    /// （全库没有 DELETE FROM tags，孤儿由 GetAllTagsAsync 的 INNER JOIN 挡掉）。</summary>
    private static async Task DetachTagsAsync(
        SqliteConnection conn, ImmediateTxn tx, long itemId, IReadOnlyList<string> names, CancellationToken ct)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $@"
            DELETE FROM item_tags
            WHERE item_id = @item
              AND tag_id IN (SELECT id FROM tags WHERE name COLLATE NOCASE IN ({InParams(names.ToList(), cmd, "dn")}));";
        cmd.Parameters.AddWithValue("@item", itemId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>挂上一批标签：名字已存在的复用同一行（NOCASE），缺的才建。</summary>
    private static async Task AttachTagsAsync(
        SqliteConnection conn, ImmediateTxn tx, long itemId, IReadOnlyList<string> names, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        foreach (var name in names)
        {
            long tagId;
            using (var find = conn.CreateCommand())
            {
                find.CommandText = "SELECT id FROM tags WHERE name = @name COLLATE NOCASE;";
                find.Parameters.AddWithValue("@name", name);
                var existing = await find.ExecuteScalarAsync(ct);
                if (existing is long known) tagId = known;
                else
                {
                    using var create = conn.CreateCommand();
                    create.CommandText = "INSERT INTO tags(name, created_at) VALUES(@name, @now) RETURNING id;";
                    create.Parameters.AddWithValue("@name", name);
                    create.Parameters.AddWithValue("@now", now);
                    tagId = (long)(await create.ExecuteScalarAsync(ct))!;
                }
            }

            using var link = conn.CreateCommand();
            link.CommandText = "INSERT OR IGNORE INTO item_tags(item_id, tag_id, created_at) VALUES(@item, @tag, @now);";
            link.Parameters.AddWithValue("@item", itemId);
            link.Parameters.AddWithValue("@tag", tagId);
            link.Parameters.AddWithValue("@now", now);
            await link.ExecuteNonQueryAsync(ct);
        }
    }

    /// <summary>
    /// 拖动排序的写入出口：读现状 → 只改 order → 只写变化的行。
    /// <para><b>为什么不用 <see cref="UpsertLocalItemAsync"/> 逐条写</b>：那条路径按整行覆盖并重建全文索引，
    /// 而顺序既不在索引里也不该影响别的列——一次 20 条的拖动会变成 20 次开库 + 20 次无谓的索引重建，
    /// 还把"整行覆盖"的风险引进一个只该改一个数字的动作里。</para>
    /// </summary>
    public async Task<int> ReorderLocalItemsAsync(IReadOnlyList<long> orderedIds, CancellationToken ct = default)
    {
        if (orderedIds is null || orderedIds.Count == 0) return 0;

        var ids = orderedIds.Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0) return 0;

        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();

        var current = new Dictionary<long, string?>();
        foreach (var chunk in Chunks(ids))
        {
            using var read = conn.CreateCommand();
            read.CommandText = $"SELECT id, extra_json FROM items WHERE id IN ({InParams(chunk, read, "ro")});";
            await using var reader = await read.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                current[reader.GetInt64(0)] = reader.IsDBNull(1) ? null : reader.GetString(1);
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var changed = 0;
        for (var position = 0; position < ids.Count; position++)
        {
            var id = ids[position];
            if (!current.TryGetValue(id, out var extraJson)) continue;     // 已经不在了：跳过，不新建行

            // 顺序的编码只在 LocalItemState 一处定义，这里借它算目标写法（不自己拼 JSON）
            var probe = new Item { Id = id, ExtraJson = extraJson };
            LocalItemState.SetOrder(probe, position);
            if (string.Equals(probe.ExtraJson, extraJson, StringComparison.Ordinal)) continue;

            using var upd = conn.CreateCommand();
            upd.CommandText = "UPDATE items SET extra_json = @extra, updated_at = @at WHERE id = @id;";
            upd.Parameters.AddWithValue("@extra", (object?)probe.ExtraJson ?? DBNull.Value);
            upd.Parameters.AddWithValue("@at", now);
            upd.Parameters.AddWithValue("@id", id);
            await upd.ExecuteNonQueryAsync(ct);
            changed++;
        }

        if (changed == 0) return 0;                                       // 拖回原位：不写、不通知
        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);                                           // 整批一次：待办组件与列表各自重读一遍就够
        return changed;
    }

    // ===== 笔记 =====

    public async Task<string?> GetNoteAsync(long itemId, CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT notes FROM items WHERE id = @id";
        cmd.Parameters.AddWithValue("@id", itemId);
        var result = await cmd.ExecuteScalarAsync(ct);
        return result == DBNull.Value ? null : (string?)result;
    }

    public async Task<bool> SetNoteAsync(long itemId, string content, CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 更新 notes；search_text 由 RebuildSearchTextAsync 走 C# 侧 CJK 展开重建（不能在 SQL 里拼原文，
        // 否则 unicode61 把连续中文当单 token，中文子串检索失效——见 CjkTokenizer 类注释）。
        cmd.CommandText = "UPDATE items SET notes = @content WHERE id = @id;";
        cmd.Parameters.AddWithValue("@content", content);
        cmd.Parameters.AddWithValue("@id", itemId);
        var rows = await cmd.ExecuteNonQueryAsync(ct);
        if (rows == 0)
        {
            // 值没变 SQLite 也报 1 行 ⇒ 0 行只有一个解释：那一行不在了。调用方必须知道，
            // 否则笔记框显示着新内容、活动流记下一笔"修改"，而库里什么都没有（P-40）。
            LogNoRowLanded("笔记", $"id={itemId}");
            return false;
        }
        await RebuildSearchTextAsync(conn, itemId, ct);
        DataChangeHub.Notify(DataChangeKind.Items);
        return true;
    }

    /// <summary>
    /// 依据 items 行当前的 title/description/notes 与关联标签，用 <c>CjkTokenizer.ExpandForIndex</c> 重建 search_text。
    /// 与 <c>UpsertOne</c> 的拼接口径一致（title + description + notes + tags + topics 全量 + 摘抄全文
    /// ——片392 起摘抄进、片424 起 topics 进），确保中文/加删标签/挂删摘抄后全文检索不失效。
    /// 传入的连接若正处事务中，命令自动 enlist（与既有 <c>AddTagAsync</c> 内建命令同行为）。
    /// </summary>
    private static async Task RebuildSearchTextAsync(SqliteConnection conn, long itemId, CancellationToken ct)
    {
        string? title = null, description = null, notes = null;
        using (var read = conn.CreateCommand())
        {
            read.CommandText = "SELECT title, description, notes FROM items WHERE id = @id;";
            read.Parameters.AddWithValue("@id", itemId);
            await using var r = await read.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return;   // 条目已删，无需重建
            title = r.IsDBNull(0) ? null : r.GetString(0);
            description = r.IsDBNull(1) ? null : r.GetString(1);
            notes = r.IsDBNull(2) ? null : r.GetString(2);
        }

        var tags = new List<string>();
        using (var readTags = conn.CreateCommand())
        {
            readTags.CommandText = @"
                SELECT t.name FROM item_tags it JOIN tags t ON t.id = it.tag_id
                WHERE it.item_id = @id;";
            readTags.Parameters.AddWithValue("@id", itemId);
            await using var r = await readTags.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) tags.Add(r.GetString(0));
        }

        await WriteSearchTextAsync(conn, itemId, title, description, notes, tags, ct);
    }

    /// <summary>
    /// 拼出并写入某条目的 search_text。<b>拆成"算"与"写"两半是给批量路径用的</b>：
    /// 那边一次把整批的标题/描述/标签读回来了，再按条目各读一遍就等于把省下的往返又加回去。
    /// 拼接口径仍是唯一一份（title + description + notes + tags + 摘抄全文，再过 CJK 展开）。
    /// <para>
    /// 片392·P-336 余刀：摘抄段<b>在这读而不是由调用方传</b>——单行重建/批量打标/SetItemTags/
    /// notes 各路径都汇到这，改成参数就会有调用方漏传、把摘抄 token 从索引静默抹掉，而摘抄没有
    /// 同步自愈臂（手动/书签条目不同步，抹了永不回来）。走 idx_item_excerpts_item 索引，
    /// 多数条目零摘抄＝索引探一趟即回。
    /// </para>
    /// </summary>
    private static async Task WriteSearchTextAsync(
        SqliteConnection conn, long itemId, string? title, string? description, string? notes,
        IReadOnlyList<string> tags, CancellationToken ct)
    {
        var raw = new StringBuilder();
        raw.Append(title).Append(' ');
        if (!string.IsNullOrEmpty(description)) raw.Append(description).Append(' ');
        if (!string.IsNullOrEmpty(notes)) raw.Append(notes).Append(' ');
        if (tags.Count > 0) raw.Append(string.Join(' ', tags));
        // topics 全量段（片424）：与摘抄段同一条教训（片392·P-336）——在这读而不是由调用方传。
        // 单行重建/批量打标/SetItemTags/notes 各路径都汇到这，改成参数就会有调用方漏传、把第 11+ 个
        // topic 从索引静默抹掉：前 10 个经标签路径（映射层 Take(10)）仍在，坏法是「偶尔搜得到」，
        // 比整段消失更隐蔽；重建臂原本缺这一段，加标签/改笔记一次就把 topics 11+ 冲出 FTS，
        // 只能等下一轮 GitHub 同步整写才自愈。拼接序对齐 <c>UpsertOne</c>：tags 之后、摘抄之前。
        // type/extra_json 与摘抄同一条命令取回（items 主键一趟），批量路径不多加往返。
        using (var readExtras = conn.CreateCommand())
        {
            readExtras.CommandText = @"
                SELECT type, extra_json,
                       COALESCE((SELECT GROUP_CONCAT(content, ' ') FROM item_excerpts WHERE item_id = @id), '')
                FROM items WHERE id = @id;";
            readExtras.Parameters.AddWithValue("@id", itemId);
            await using var r = await readExtras.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                var type = r.IsDBNull(0) ? null : r.GetString(0);
                if (type == "githubstar" && !r.IsDBNull(1))
                {
                    var topics = GitHubStarExtra.TryReadJson(r.GetString(1))?.Topics;
                    if (topics is { Count: > 0 })
                        raw.Append(' ').Append(string.Join(' ', topics));
                }
                var excerpts = r.GetString(2);
                if (excerpts.Length > 0)
                    raw.Append(' ').Append(excerpts);
            }
        }
        var expanded = StarMark.Abstractions.Text.CjkTokenizer.ExpandForIndex(raw.ToString());

        using var upd = conn.CreateCommand();
        upd.CommandText = "UPDATE items SET search_text = @s WHERE id = @id;";
        upd.Parameters.AddWithValue("@s", expanded);
        upd.Parameters.AddWithValue("@id", itemId);
        await upd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> SetPinnedAsync(long itemId, bool pinned, CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE items SET pinned = @pinned WHERE id = @id";
        cmd.Parameters.AddWithValue("@pinned", pinned ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", itemId);
        var rows = await cmd.ExecuteNonQueryAsync(ct);
        if (rows == 0)
        {
            // 0 行＝库里没那一行（值没变也报 1 行）。翻旗与广播都撤回来：让调用方说实话（P-40）。
            LogNoRowLanded("置顶", $"id={itemId}");
            return false;
        }
        DataChangeHub.Notify(DataChangeKind.Items);   // 置顶条目组件、快捷启动格都靠这条实时跟上
        return true;
    }

}
