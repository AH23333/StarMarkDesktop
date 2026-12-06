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
/// 条目 CRUD 与浏览模式（按文件夹/类型浏览的读路径）。 <b>与同目录其余 ItemRepository.*.cs 是同一个类</b>
/// （partial）——按 SQLite 访问面分文件，不是一个新抽象层。
/// </summary>
public sealed partial class ItemRepository
{
    // ===== 条目 CRUD =====

    public async Task<Item?> GetByIdAsync(long id, CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes,
                   (SELECT GROUP_CONCAT(t.name, char(31)) FROM item_tags it
                    JOIN tags t ON t.id = it.tag_id
                    WHERE it.item_id = i.id) AS tag_names,
                   i.stale,
                   i.health,
                   -- 第 20 号位（片311·P-314 第四刀）：最近一次 release 的 Unix 秒——僵尸臂例外的信号源。
                   -- published_at 是巡检侧落的 ISO 8601 文本，strftime 现转秒；没查过（无行）/没发过
                   -- （NULL）/坏文本一律 NULL＝无信号（分型器缺证据不救）。口径与 tag_names 那颗
                   -- 关联子查询同族：巡检侧数据不搬家，读路径现联。
                   (SELECT CAST(strftime('%s', b.published_at) AS INTEGER)
                    FROM star_release_baselines b WHERE b.item_id = i.id) AS latest_release_at,
                    -- 第 21 号位（片357·P-311 第五刀）：打标来源位——「自动」徽标的唯一判据。
                    -- 引擎写路径置 1（与标签同事务）、手动路径清 0；MapItem 21 号位防御式水合
                    -- （没带的读路径自动落 false）。加列只在带满 20 号位链的渲染 SELECT 尾。
                    i.auto_tagged,
                    i.lifecycle
            FROM items i
            WHERE i.id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? MapItem(reader) : null;
    }

    public async Task<UpsertResult> UpsertAsync(IReadOnlyList<Item> items, CancellationToken ct)
    {
        if (items.Count == 0) return new UpsertResult(0, 0);
        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();

        // 片408 分家计数：判据＝UpsertOne 开头那颗存在性读（读到行＝更新臂、没读到＝新增臂），
        // 不为计数另发一条 SQL。「新增」说的是「这一批里有几条是库里首见」，不是「内容变了没」——
        // 全量重拉时行内容照抄也计「更新」，这正是要报给用户的真相（不是每轮都新增 N 条）。
        var inserted = 0;
        var updated = 0;
        foreach (var item in items)
        {
            if (await UpsertOne(conn, item, ct)) updated++;
            else inserted++;
        }

        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);   // 主界面/同步写入后，桌面组件要跟着变
        return new UpsertResult(inserted, updated);
    }

    /// <summary>
    /// 登记一条实时源虚拟条目（Everything 文件结果，Id=0）：走与 <see cref="UpsertAsync"/> 完全相同的
    /// <see cref="UpsertOne"/> 口径（按 (source, source_id) 幂等，保留既有 hidden/pinned/notes、重建 search_text），
    /// 故与后台全量索引天然合并。<b>只写这一条索引记录，不触碰磁盘上的实际文件。</b>
    /// UpsertOne 用 <c>INSERT … RETURNING id</c> 把真实 Id 回填到 <paramref name="item"/>；缺业务键时返回 0。
    /// </summary>
    public async Task<long> RecordItemAsync(Item item, CancellationToken ct)
    {
        if (item is null) return 0;
        if (string.IsNullOrEmpty(item.Source) || string.IsNullOrEmpty(item.SourceId)) return 0;

        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        await UpsertOne(conn, item, ct);
        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);   // 记录后置顶/标签/搜索等组件实时跟上
        return item.Id;
    }

    /// <summary>
    /// 一次事务登记多条（一次拖入 N 个文件时的那一圈写库）。逐条 <see cref="RecordItemAsync"/> 的话
    /// N 个文件要开 N 次库、跑 N×3 遍 PRAGMA、通知组件 N 次；这里全部压成一次。
    /// 单条语义原样保留：缺业务键的不写、同一 (source, source_id) 幂等合并、保留用户态、重建 search_text。
    /// 同一批里重复的业务键只登记一次（返回登记条数，不是入参条数）。
    /// </summary>
    public async Task<int> RecordItemsAsync(IReadOnlyList<Item> items, CancellationToken ct = default)
    {
        if (items is not { Count: > 0 }) return 0;
        var writable = new List<Item>(items.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (item is null || string.IsNullOrEmpty(item.Source) || string.IsNullOrEmpty(item.SourceId)) continue;
            // 同一批里重复的业务键只写一次：一次拖放很容易带进同一个文件两遍，
            // 第二次 upsert 不落任何新事实，却白重建一次全文索引。
            if (!seen.Add(item.Source + ":" + item.SourceId)) continue;
            writable.Add(item);
        }
        if (writable.Count == 0) return 0;               // 整批都没业务键：不开库、不通知

        using var conn = _factory.Open();
        using var tx = conn.BeginImmediate();
        foreach (var item in writable) await UpsertOne(conn, item, ct);
        await tx.CommitAsync(ct);
        DataChangeHub.Notify(DataChangeKind.Items);   // 整批一次：置顶/标签/搜索等组件跟着刷一遍，而不是 N 遍
        return writable.Count;
    }

    // ===== 浏览模式 =====

    public async Task<IReadOnlyList<Item>> GetAllAsync(BrowseFilter filter, CancellationToken ct)
    {
        using var conn = _factory.Open();
        var where = new List<string> { "(@include_hidden = 1 OR i.hidden = 0)" };
        if (!string.IsNullOrEmpty(filter.TypeFilter))
            where.Add("i.type = @type_filter");
        if (!string.IsNullOrEmpty(filter.Language))
            // 语言下拉的语义是「按编程语言筛选 star」（见 LanguageDetector / FolderTreePage 注释）。
            // 但 LanguageDetector.EnsureLanguage 会给任意来源（含本地文件/书签）按扩展名兜底打 Language，
            // 「所有来源」视图下若不加 type 闸门，一个 .py 本地文件会冒充 Python star 混入结果集。
            // P-8 (A)：比较改 trim + NOCASE——下拉给归一值（"C++"），库里原样存 API 回传串（"c++"），
            // BINARY = 会让该选项 0 结果；与关键词搜索腿、内存兜底三处口径一致。
            where.Add($"(i.type = 'githubstar' AND trim(json_extract({ExtraJsonGuard.Safe("i.extra_json")}, '$.Language')) COLLATE NOCASE = trim(@lang))");
        if (filter.HealthFilter.HasValue)
            // 健康下拉的语义＝「按巡检分型筛选 star」（片353·P-309 第三刀）：type 闸门同语言那条——
            // 「全部来源」视图下选一档＝只看该档的 star（与语言下拉行为一致）；枚举值经参数
            // ⛔ SQL 字面量（口径同计数四桶那条）。
            where.Add("(i.type = 'githubstar' AND i.health = @health)");
        if (filter.Lifecycle is not null)
            // 生命周期过滤（片372·P-327 第二刀）：⛔ type 闸门——lifecycle 面向所有真入库条目
            //（片371 裁决：本地文件/书签同样可标，非 star 专属维度），「全部来源」视图下选一档
            // ＝只看该档的全部条目。Unlabeled 哨兵＝「全新（未标注）」档＝IS NULL（四值恒非
            // null，NULL 即没标过）；值经参数 ⛔ SQL 字面量（口径同上两条）。
            where.Add(filter.Lifecycle == LifecycleState.Unlabeled
                ? "i.lifecycle IS NULL"
                : "i.lifecycle = @lifecycle");

        // 标签过滤：AND 语义（必须同时具备全部标签）。
        // 原实现用 `JOIN + t.name IN (...) + GROUP BY` 实际是 OR —— 多选标签时结果反而变多，
        // 与「多选收窄」的预期相反，已改为与搜索一致的 EXISTS 逐条判定。

        var orderBy = filter.Sort switch
        {
            "stars" => "i.pinned DESC, i.stars_count DESC NULLS LAST",
            "name" => "i.pinned DESC, i.title COLLATE NOCASE ASC",
            // 最近 Star / 最近收藏：与 SearchAsync 的同名分支口径一致（starredAt 取 extra_json，无则退
            // updated_at）。此前浏览模式漏了这两支，落入 default 变成「最近更新」。
            // P-34B：「最近收藏」＝入库时刻——collected 改读 synced_at（首见；upsert 的 conflict 臂不再刷它，
            // 见 ItemRepository.UpsertOne），本地条目不落 synced_at、老行可空，退 created_at 兜底。
            "starred" => $"i.pinned DESC, COALESCE(CAST(json_extract({ExtraJsonGuard.Safe("i.extra_json")}, '$.StarredAt') AS INTEGER), i.updated_at) DESC",
            "collected" => "i.pinned DESC, COALESCE(i.synced_at, i.created_at) DESC",
            // 最久未打开（片368·P-325 ⑥「被遗忘的 star」）：NULL＝从未打开＝最被遗忘，排最前
            // （COALESCE 归 0）；然后最久没打开的优先；同刻（含「都是从未打开」）按 updated_at 久者优先
            // ——沉得越深捞得越先。口径与 SearchAsync 的同名分支一致（钉死两腿不许分岔）。
            "forgotten" => "i.pinned DESC, COALESCE(i.last_opened_at, 0) ASC, i.updated_at ASC",
            "recent" or _ => "i.pinned DESC, i.updated_at DESC",
        };

        var sql = $@"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes,
                   (SELECT GROUP_CONCAT(t2.name, char(31)) FROM item_tags it2
                    JOIN tags t2 ON t2.id = it2.tag_id
                    WHERE it2.item_id = i.id) AS tag_names,
                   i.stale,
                   i.health,
                   -- 第 20 号位（片311·P-314 第四刀）：最近一次 release 的 Unix 秒——僵尸臂例外的信号源。
                   -- published_at 是巡检侧落的 ISO 8601 文本，strftime 现转秒；没查过（无行）/没发过
                   -- （NULL）/坏文本一律 NULL＝无信号（分型器缺证据不救）。口径与 tag_names 那颗
                   -- 关联子查询同族：巡检侧数据不搬家，读路径现联。
                   (SELECT CAST(strftime('%s', b.published_at) AS INTEGER)
                    FROM star_release_baselines b WHERE b.item_id = i.id) AS latest_release_at,
                    -- 第 21 号位（片357·P-311 第五刀）：打标来源位——「自动」徽标的唯一判据。
                    -- 引擎写路径置 1（与标签同事务）、手动路径清 0；MapItem 21 号位防御式水合
                    -- （没带的读路径自动落 false）。加列只在带满 20 号位链的渲染 SELECT 尾。
                    i.auto_tagged,
                    i.lifecycle
            FROM items i
            WHERE {string.Join(" AND ", where)}{BuildTagClause(filter.TagFilters, "i")}
            GROUP BY i.id
            ORDER BY {orderBy}
            LIMIT @limit;";

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@include_hidden", filter.IncludeHidden ? 1 : 0);
        cmd.Parameters.AddWithValue("@limit", filter.Limit);
        if (!string.IsNullOrEmpty(filter.TypeFilter))
            cmd.Parameters.AddWithValue("@type_filter", filter.TypeFilter);
        if (!string.IsNullOrEmpty(filter.Language))
            cmd.Parameters.AddWithValue("@lang", filter.Language);
        if (filter.HealthFilter.HasValue)
            cmd.Parameters.AddWithValue("@health", (int)filter.HealthFilter.Value);
        if (filter.Lifecycle is not null && filter.Lifecycle != LifecycleState.Unlabeled)
            cmd.Parameters.AddWithValue("@lifecycle", filter.Lifecycle);
        BindTagParams(cmd, filter.TagFilters);

        var items = new List<Item>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            items.Add(MapItem(reader));
        return items;
    }

    /// <summary>
    /// 「被遗忘的 star」候选清单（⑱・片376·P-330「今日 star 摘要」的数据面）：
    /// 全库 <c>githubstar</c> 行按 forgotten 序——从未打开（NULL 归 0）最前、最久未打开次之、
    /// 同刻按 updated_at 久者优先，与 <see cref="GetAllAsync"/> 的 <c>forgotten</c> 档同判据。
    /// 每行把 <c>last_opened_at</c> 原值带在渲染列面之后（第 23 号位）——
    /// <see cref="Item"/> 不水合那一列，而「上次打开」那句证据行要现值。
    /// <para>⚠️ 与浏览 forgotten 档有一处<b>刻意分岔</b>：浏览档带 <c>pinned DESC</c>（置顶排前
    /// 是浏览语境），翻牌语境里常来常往恰恰是「被遗忘」的反证，这里不带它——候选序就是纯遗忘序。</para>
    /// <para>无 LIMIT：翻牌的选法是「第 N 天取第 N 颗」（见组件 VM），候选必须全量才轮得起来；
    /// star 库是几百到几千行的量级，一次读回可承受。隐藏行不在候选（口径同规则作用域）。</para>
    /// </summary>
    public async Task<IReadOnlyList<ForgottenStar>> GetForgottenStarsAsync(CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        // 列面（0–22 号位）与 GetAllAsync 的渲染 SELECT 逐字一致——MapItem 按序水合，列序漂一格整页错位；
        // 23 号位是本腿独有的 last_opened_at（MapItem 不读它，这里自己读）。
        cmd.CommandText = @"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes,
                   (SELECT GROUP_CONCAT(t2.name, char(31)) FROM item_tags it2
                    JOIN tags t2 ON t2.id = it2.tag_id
                    WHERE it2.item_id = i.id) AS tag_names,
                   i.stale,
                   i.health,
                   (SELECT CAST(strftime('%s', b.published_at) AS INTEGER)
                    FROM star_release_baselines b WHERE b.item_id = i.id) AS latest_release_at,
                   i.auto_tagged,
                   i.lifecycle,
                   i.last_opened_at
            FROM items i
            WHERE i.hidden = 0 AND i.type = 'githubstar'
            ORDER BY COALESCE(i.last_opened_at, 0) ASC, i.updated_at ASC, i.id ASC;";
        var stars = new List<ForgottenStar>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var item = MapItem(reader);
            stars.Add(new ForgottenStar(item, reader.IsDBNull(23) ? null : reader.GetInt64(23)));
        }
        return stars;
    }

    /// <summary>
    /// 打开埋点（片368·P-325）：只刷 <c>last_opened_at</c> 一列——不碰 updated_at、不 Notify、不记活动，
    /// 三个「不」的理由见 <see cref="IItemRepository.TouchOpenedAsync"/>。行不存在（刚被同步删掉）
    /// 时 UPDATE 命中零行，静默返回——打开路径 fire-and-forget，这里不许抛。
    /// </summary>
    public async Task TouchOpenedAsync(long id, long openedAtUnix, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE items SET last_opened_at = @at WHERE id = @id;";
        cmd.Parameters.AddWithValue("@at", openedAtUnix);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// 生命周期标注写面（片371·P-327 ㉚）：只刷 <c>lifecycle</c> 一列。值域白名单在这里收口——
    /// <paramref name="lifecycle"/> 不是 <see cref="LifecycleState.All"/> 四值之一时一律清 NULL
    /// （清态/null 同臂：未知值＝没标过，防脏值入库后徽标/过滤两头指鹿为马）。不碰 updated_at
    /// （「内容变过」与「我改了标注」是两件事，口径同 <see cref="TouchOpenedAsync"/>）；活动记录由
    /// 调用路径（条目卡菜单）写 ItemModify——写面本身不记（口径同 hidden/pinned：仓储只管状态，
    /// 事件归交互路径）。回传行是否真被改到（行刚被同步删掉＝false，调用方据此别给假反馈——
    /// P-40「点了一下没反应」防线，口径同 SetPinnedAsync）。
    /// </summary>
    public async Task<bool> SetLifecycleAsync(long id, string? lifecycle, CancellationToken ct = default)
    {
        var value = LifecycleState.IsValid(lifecycle) ? lifecycle : null;
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE items SET lifecycle = @state WHERE id = @id;";
        cmd.Parameters.AddWithValue("@state", (object?)value ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id", id);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    /// <summary>
    /// 一次连接取回"还没有任何标签"的条目。<b>NOT EXISTS 直接下推</b>：
    /// 反过来（先取一批再在 C# 里筛）会带上一个窗口，而窗口会<b>静默少报</b>——
    /// 最近几千条都有标签时，早期没标签的一条都不会被列出，界面却说"没有待整理的条目"。
    /// <para>顺序与浏览页 "recent" 档一致（置顶优先，再按更新时间倒序），
    /// 同一件事在两处排出不同顺序，用户会以为看到的是两份数据。</para>
    /// </summary>
    public async Task<IReadOnlyList<Item>> GetUntaggedAsync(IReadOnlyList<ItemType> types, int limit, CancellationToken ct = default)
    {
        if (types is null || types.Count == 0 || limit <= 0) return Array.Empty<Item>();

        var names = types.Select(type => type.ToString().ToLowerInvariant()).Distinct().ToList();
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();

        var placeholders = new List<string>(names.Count);
        for (var i = 0; i < names.Count; i++)
        {
            var name = "@ty" + i;
            cmd.Parameters.AddWithValue(name, names[i]);
            placeholders.Add(name);
        }
        cmd.Parameters.AddWithValue("@limit", limit);

        // tag_names 直接给 NULL：候选的定义就是"没有标签"，再为每行跑一次关联子查询是白跑
        cmd.CommandText = $@"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes,
                   NULL AS tag_names,
                   i.stale,
                   i.health,
                   -- 第 20 号位（片311·P-314 第四刀）：最近一次 release 的 Unix 秒——僵尸臂例外的信号源。
                   -- published_at 是巡检侧落的 ISO 8601 文本，strftime 现转秒；没查过（无行）/没发过
                   -- （NULL）/坏文本一律 NULL＝无信号（分型器缺证据不救）。口径与 tag_names 那颗
                   -- 关联子查询同族：巡检侧数据不搬家，读路径现联。
                   (SELECT CAST(strftime('%s', b.published_at) AS INTEGER)
                    FROM star_release_baselines b WHERE b.item_id = i.id) AS latest_release_at,
                    -- 第 21 号位（片357·P-311 第五刀）：打标来源位——「自动」徽标的唯一判据。
                    -- 引擎写路径置 1（与标签同事务）、手动路径清 0；MapItem 21 号位防御式水合
                    -- （没带的读路径自动落 false）。加列只在带满 20 号位链的渲染 SELECT 尾。
                    i.auto_tagged,
                    i.lifecycle
            FROM items i
            WHERE i.hidden = 0
              AND i.type IN ({string.Join(",", placeholders)})
              AND NOT EXISTS (SELECT 1 FROM item_tags it WHERE it.item_id = i.id)
            ORDER BY i.pinned DESC, i.updated_at DESC
            LIMIT @limit;";

        var items = new List<Item>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) items.Add(MapItem(reader));
        return items;
    }

    /// <summary>
    /// 规则引擎（⑭·片329）的候选面：在册可见条目（hidden=0 AND stale=0）完整形状，最多
    /// <paramref name="limit"/> 条（接口注释正本在 <see cref="IItemRepository.GetRuleScopeItemsAsync"/>）。
    /// 失联/隐藏行不在规则作用域里；tag_names 关联子查询照 <see cref="GetAllAsync"/> 款带上——
    /// 评估 <c>tags</c> 字段与 add_tag 的「已挂跳过」预滤都要用。
    /// </summary>
    public async Task<IReadOnlyList<Item>> GetRuleScopeItemsAsync(int limit, CancellationToken ct = default)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.Parameters.AddWithValue("@limit", limit);
        cmd.CommandText = @"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes,
                   (SELECT GROUP_CONCAT(t2.name, char(31)) FROM item_tags it2
                    JOIN tags t2 ON t2.id = it2.tag_id
                    WHERE it2.item_id = i.id) AS tag_names,
                   i.stale,
                   i.health,
                   (SELECT CAST(strftime('%s', b.published_at) AS INTEGER)
                    FROM star_release_baselines b WHERE b.item_id = i.id) AS latest_release_at,
                    -- 第 21 号位（片357·P-311 第五刀）：打标来源位——「自动」徽标的唯一判据。
                    -- 引擎写路径置 1（与标签同事务）、手动路径清 0；MapItem 21 号位防御式水合
                    -- （没带的读路径自动落 false）。加列只在带满 20 号位链的渲染 SELECT 尾。
                    i.auto_tagged,
                    i.lifecycle
            FROM items i
            WHERE i.hidden = 0 AND i.stale = 0
            ORDER BY i.pinned DESC, i.updated_at DESC
            LIMIT @limit;";

        var items = new List<Item>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) items.Add(MapItem(reader));
        return items;
    }

    public async Task<IReadOnlyList<Item>> GetHiddenAsync(CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes,
                   (SELECT GROUP_CONCAT(t.name, char(31)) FROM item_tags it
                    JOIN tags t ON t.id = it.tag_id
                    WHERE it.item_id = i.id) AS tag_names,
                   i.stale,
                   i.health,
                   -- 第 20 号位（片311·P-314 第四刀）：最近一次 release 的 Unix 秒——僵尸臂例外的信号源。
                   -- published_at 是巡检侧落的 ISO 8601 文本，strftime 现转秒；没查过（无行）/没发过
                   -- （NULL）/坏文本一律 NULL＝无信号（分型器缺证据不救）。口径与 tag_names 那颗
                   -- 关联子查询同族：巡检侧数据不搬家，读路径现联。
                   (SELECT CAST(strftime('%s', b.published_at) AS INTEGER)
                    FROM star_release_baselines b WHERE b.item_id = i.id) AS latest_release_at,
                    -- 第 21 号位（片357·P-311 第五刀）：打标来源位——「自动」徽标的唯一判据。
                    -- 引擎写路径置 1（与标签同事务）、手动路径清 0；MapItem 21 号位防御式水合
                    -- （没带的读路径自动落 false）。加列只在带满 20 号位链的渲染 SELECT 尾。
                    i.auto_tagged,
                    i.lifecycle
            FROM items i WHERE i.hidden = 1 ORDER BY i.updated_at DESC;";
        var items = new List<Item>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            items.Add(MapItem(reader));
        return items;
    }

    public async Task<bool> SetHiddenAsync(long itemId, bool hidden, CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE items SET hidden = @hidden WHERE id = @id";
        cmd.Parameters.AddWithValue("@hidden", hidden ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", itemId);
        var rows = await cmd.ExecuteNonQueryAsync(ct);
        if (rows == 0) { LogNoRowLanded("隐藏状态", $"id={itemId}"); return false; }   // P-40：库里没那一行，别翻旗也别广播
        DataChangeHub.Notify(DataChangeKind.Items);
        return true;
    }

    public async Task<IReadOnlyList<Item>> GetRecentAsync(int limit, CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes,
                   (SELECT GROUP_CONCAT(t.name, char(31)) FROM item_tags it
                    JOIN tags t ON t.id = it.tag_id
                    WHERE it.item_id = i.id) AS tag_names,
                   i.stale,
                   i.health,
                   -- 第 20 号位（片311·P-314 第四刀）：最近一次 release 的 Unix 秒——僵尸臂例外的信号源。
                   -- published_at 是巡检侧落的 ISO 8601 文本，strftime 现转秒；没查过（无行）/没发过
                   -- （NULL）/坏文本一律 NULL＝无信号（分型器缺证据不救）。口径与 tag_names 那颗
                   -- 关联子查询同族：巡检侧数据不搬家，读路径现联。
                   (SELECT CAST(strftime('%s', b.published_at) AS INTEGER)
                    FROM star_release_baselines b WHERE b.item_id = i.id) AS latest_release_at,
                    -- 第 21 号位（片357·P-311 第五刀）：打标来源位——「自动」徽标的唯一判据。
                    -- 引擎写路径置 1（与标签同事务）、手动路径清 0；MapItem 21 号位防御式水合
                    -- （没带的读路径自动落 false）。加列只在带满 20 号位链的渲染 SELECT 尾。
                    i.auto_tagged,
                    i.lifecycle
            FROM items i WHERE i.hidden = 0
            ORDER BY i.updated_at DESC LIMIT @limit;";
        cmd.Parameters.AddWithValue("@limit", limit);
        var items = new List<Item>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            items.Add(MapItem(reader));
        return items;
    }

    public async Task<IReadOnlyList<Item>> GetPinnedAsync(int limit, CancellationToken ct)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT i.id, i.type, i.source, i.source_id, i.title, i.subtitle, i.uri,
                   i.description, i.stars_count, i.file_size, i.created_at, i.updated_at,
                   i.synced_at, i.extra_json, i.hidden, i.pinned, i.notes,
                   (SELECT GROUP_CONCAT(t.name, char(31)) FROM item_tags it
                    JOIN tags t ON t.id = it.tag_id
                    WHERE it.item_id = i.id) AS tag_names,
                   i.stale,
                   i.health,
                   -- 第 20 号位（片311·P-314 第四刀）：最近一次 release 的 Unix 秒——僵尸臂例外的信号源。
                   -- published_at 是巡检侧落的 ISO 8601 文本，strftime 现转秒；没查过（无行）/没发过
                   -- （NULL）/坏文本一律 NULL＝无信号（分型器缺证据不救）。口径与 tag_names 那颗
                   -- 关联子查询同族：巡检侧数据不搬家，读路径现联。
                   (SELECT CAST(strftime('%s', b.published_at) AS INTEGER)
                    FROM star_release_baselines b WHERE b.item_id = i.id) AS latest_release_at,
                    -- 第 21 号位（片357·P-311 第五刀）：打标来源位——「自动」徽标的唯一判据。
                    -- 引擎写路径置 1（与标签同事务）、手动路径清 0；MapItem 21 号位防御式水合
                    -- （没带的读路径自动落 false）。加列只在带满 20 号位链的渲染 SELECT 尾。
                    i.auto_tagged,
                    i.lifecycle
            FROM items i WHERE i.hidden = 0 AND i.pinned = 1
            ORDER BY i.updated_at DESC LIMIT @limit;";
        cmd.Parameters.AddWithValue("@limit", limit);
        var items = new List<Item>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            items.Add(MapItem(reader));
        return items;
    }

}
