#nullable enable
using System.Globalization;
using System.Text.Json;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.Integrations.GitHub;

/// <summary>
/// GitHub Stars 源适配器。实现 <see cref="IItemSource"/>。
/// 对应技术文档 §3.2 GitHubSource：拉取用户 starred 列表，写入 items 表。
/// 同步策略：
///   - FetchAsync：全量拉取所有页，载荷交回协调器统一落库（按 source+source_id 幂等）；检查点另见 CommitCheckpointAsync（P-19）
///   - SearchAsync：返回空，由 SearchService 落到本地 FTS5（GitHub Stars 不支持实时查询；MVP 不实现）
/// 增量同步通过 SyncContext.ContinuationToken 传递上次最后一条 repo id，本 MVP 暂未启用。
/// </summary>
public sealed class GitHubSource : IItemSource, IAsyncDisposable
{
    private readonly GitHubOptions _options;
    private readonly IItemRepository _repository;
    private readonly Func<GitHubClient> _clientFactory;
    private readonly object _gate = new();

    /// <summary>只有"这颗客户端是我这颗源自己的"时才由源释放它（见 <see cref="DisposeAsync"/>）。</summary>
    private readonly bool _ownsClient;
    private GitHubClient? _client;
    private bool _disposed;

    /// <summary>
    /// 这一轮拉到、但<b>还没资格落库</b>的检查点（P-19）。null＝这一轮没跑完（取消/抛出/源不可用），
    /// 所以 <see cref="CommitCheckpointAsync"/> 什么都不写。Etag 可为 null（GitHub 没回 ETag 时只提交时间）。
    /// </summary>
    private (string? Etag, long At)? _pendingCheckpoint;

    /// <summary>
    /// DI 用的形状：客户端<b>不在构造时建</b>，第一次真要发请求时才经工厂取<b>容器里那唯一一颗</b>。
    /// <para>
    /// 为什么不沿用旧的"构造期 <c>new GitHubClient(options)</c>"：那样一来容器里注册的那颗
    /// 与这里新造的是<b>两个对象</b>，而设置页保存 Token 后推凭据（<c>SyncCredentials</c>）推的是容器那颗
    /// ⇒ 真正跑 Star 同步的这颗仍带着<b>启动那一刻</b>的 Authorization 头，
    /// 表现就是"填了 Token、界面说已配置，点同步却 401，只能重启"（P-140；重启在本项目按缺陷算）。
    /// </para>
    /// </summary>
    public GitHubSource(GitHubOptions options, IItemRepository repository, Func<GitHubClient> clientFactory)
    {
        _options = options;
        _repository = repository;
        _clientFactory = clientFactory;
    }

    /// <summary>
    /// 测试缝：注入带假 HTTP 的客户端，用来钉死"取消/失败的一轮绝不推进 sync_state 检查点"。
    /// 走这条时源<b>拥有</b>那颗客户端 ⇒ <see cref="DisposeAsync"/> 照旧把它一并释放（既有契约，未放宽）。
    /// </summary>
    internal GitHubSource(GitHubOptions options, IItemRepository repository, GitHubClient client)
        : this(options, repository, () => client)
    {
        _client = client;
        _ownsClient = true;
    }

    /// <summary>惰性取客户端：并发下也只会建/取一次（工厂背后是容器单例，重复取回的是同一颗）。</summary>
    private GitHubClient Client
    {
        get
        {
            var built = _client;
            if (built is not null) return built;
            lock (_gate)
            {
                return _client ??= _clientFactory();
            }
        }
    }

    public string SourceId => ItemSources.GitHub;

    public bool IsAvailable => _options.IsConfigured;

    /// <summary>这里的「可用」靠<b>配置</b>成立（Token 填了就能用），与"本机有没有文件"那族事实无关（片212·P-47）。</summary>
    public SourceAvailabilityKind AvailabilityKind => SourceAvailabilityKind.Configured;

    /// <summary>
    /// "不可用"在这里的成因是<b>没配 Token</b>，不是坏了；且只影响 Star 同步这一条源。
    /// 那句话自批次 WI-57 起住在表里（这一行上屏幕，⛔ 在这里拼成品字）。
    /// </summary>
    public LocMessage? AvailabilityHint
        => LocMessage.Of("source.hint.githubNoToken");

    /// <summary>
    /// 全量拉取 starred 列表。<b>本方法不写检查点</b>——它只把"这一轮拉到了什么检查点"暂存起来，
    /// 等 <see cref="CommitCheckpointAsync"/> 在协调器把载荷落库之后再写（P-19）。
    /// 对应技术文档 §4.7 sync_state（P1-4 兑现）：etag + last_synced_at 存 DB 的 sync_state 表。
    /// 同步策略：
    ///   - 拉取前载入上次 ETag，用于条件请求（命中 304 省掉整轮拉取）
    ///   - 拉取后暂存最新 ETag 与 last_synced_at，落库成功后才提交
    /// <para>
    /// <b>两道时序都要，缺一道都会永久丢数据</b>：
    /// ① <b>整轮分页跑完</b>才暂存（中途取消/失败的那一轮抛出 ⇒ 什么都不留，P-55）；
    /// ② <b>载荷已 <c>UpsertAsync</c> 进库</b>才落检查点（P-19）——旧写法在 <c>FetchAsync</c> 内部就写库，
    /// 而 upsert 是协调器拿到返回后才做的，中间那一崩＝<b>新 ETag 已进、条目没进</b>，
    /// 下一轮首页带 <c>If-None-Match</c> 命中 304 ⇒ 返回零条 ⇒ 那批新 Star 再也不会被拉回来，
    /// 直到用户的 starred 列表再次变动产生新 ETag。
    /// </para>
    /// <para>
    /// <b>回执是信封（P-58）</b>：载荷之外把「这一轮被预算掐断」那颗旗（<c>GitHubClient.LastFetchTruncated</c>）
    /// 在拉取返回的同一拍读走、装进 <c>FetchResult.Truncated</c>——慢一拍再读客户端属性，
    /// 中间任何一次新拉取都可能已把旗收走，读到的就不知是哪一轮的。
    /// </para>
    /// </summary>
    public async Task<FetchResult> FetchAsync(SyncContext ctx, CancellationToken ct)
    {
        _pendingCheckpoint = null;      // 上一轮没提交成的（崩溃/异常）一律不带进这一轮：宁可重复提交，不可提交空结果
        if (!IsAvailable) return FetchResult.Full(Array.Empty<Item>());

        // P1-4：载入上次 ETag，用于条件请求（命中 304 直接短路整轮拉取）。
        var priorEtag = await _repository.GetSyncStateAsync("github:etag", ct);
        // 无条件以库里的检查点为准（含 null/空）：内存里那颗可能是上一轮已拉完但载荷还没落库、
        // 检查点也没提交的「未收尾 ETag」——不抹掉它，重试会带 If-None-Match 命中 304 返回零条，
        // 而那一轮的条目根本没进库（P-19/P-55 同一条不变式：只有落库成功的一轮才配留 ETag）。
        Client.CachedETag = priorEtag;

        var repos = await Client.GetAllStarredAsync(ct);
        var truncated = Client.LastFetchTruncated;   // P-58：同一拍读走装进信封——这颗旗只描述刚刚那一轮

        // P1-4：整轮跑完才暂存 etag + last_synced_at（落库交给 CommitCheckpointAsync，见上面②）
        _pendingCheckpoint = Client.CachedETag is { Length: > 0 } freshEtag
            ? (freshEtag, DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            : (null, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var now = _pendingCheckpoint.Value.At;

        var items = new List<Item>(repos.Count);
        // ⑮片328·parent 补拉刀：starred list API 不内嵌 parent（真机实锤——fork=true 而 parent=null），
        // fork 归并判据的「上游全名」那一腿在 starred 腿上断供。对「fork 且上游缺」的行补一发单仓查询
        // （GET /repos/{fullName} 带 parent）。**预算 10 颗/轮**：防「收藏全是 fork」的账号把每轮同步
        // 打成几十上百次请求（starred 列表每变一次全量重拉，补拉跟着每轮重发）；304 轮零条天然不触发。
        // 超预算/补拉失败都静默＝「不知道」语义不变，归并判据跳过，列表再变时下一轮接着试。
        const int parentFetchBudget = 10;
        var parentFetched = 0;
        foreach (var repo in repos)
        {
            string? parentOverride = null;
            if (repo.Fork && string.IsNullOrEmpty(repo.Parent?.FullName) && parentFetched < parentFetchBudget)
            {
                parentOverride = await Client.GetRepoParentAsync(repo.FullName, ct);
                parentFetched++;
            }
            items.Add(MapToItem(repo, now, parentOverride));
        }
        return new FetchResult(items, truncated);
    }

    /// <summary>
    /// 提交这一轮的检查点（etag + last_synced_at）到 sync_state。<b>由同步协调器在载荷 <c>UpsertAsync</c>
    /// 成功之后调用</b>（P-19）——顺序反过来就是缺陷本身：ETag 先进库、条目没进，下一轮命中 304 返回零条，
    /// 那批新 Star 就永远不会被重新拉回来。
    /// <para>这里刻意<b>不吞异常</b>：提交失败意味着这一轮的条目其实已经落库了，下一次同步会带着旧 ETag
    /// 再全量拉一遍（多花一次请求），而不是反过来丢数据——报错比悄悄少一批好。</para>
    /// </summary>
    public async Task CommitCheckpointAsync(CancellationToken ct)
    {
        var pending = _pendingCheckpoint;
        if (pending is null) return;                      // 没跑完的一轮：什么都不写，下一次照样全量拉
        _pendingCheckpoint = null;

        if (pending.Value.Etag is { Length: > 0 } etag)
            await _repository.SetSyncStateAsync("github:etag", etag, ct);
        await _repository.SetSyncStateAsync("github:last_synced_at", pending.Value.At.ToString(), ct);
    }

    /// <summary>
    /// 实时搜索：MVP 阶段不实现（GitHub Search API 限流较严，且已有本地 DB 缓存）。
    /// 返回空，由 SearchService 落到本地 FTS5 查询。
    /// </summary>
    public Task<IReadOnlyList<Item>> SearchAsync(string query, SearchFilter filter, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<Item>>(Array.Empty<Item>());

    /// <summary>GitHub REST API repo 模型 → StarMark Item。<c>internal</c> 仅为可机检单测（StarMark.Tests 已 InternalsVisibleTo）。
    /// <paramref name="parentOverride"/>＝fork 上游的<b>补拉结果</b>（片328·⑮ parent 补拉刀）：starred list
    /// API 不内嵌 parent（真机实锤），fork=true 且 payload 缺上游的行由 <see cref="FetchAsync"/> 预先经
    /// <c>GetRepoParentAsync</c> 补拉后从这条腿传进来——映射层仍只有一处写 meta，不另起第二个写点。</summary>
    internal static Item MapToItem(GitHubStarApiModel repo, long now, string? parentOverride = null)
    {
        // P-6A：StarredAt 用信封里那颗真 starred_at（用户点 Star 的时刻，客户端解 star+json 信封后
        // 盖进 StarredAtRaw）；缺/坏退 now，不再借 pushed_at——排序键被 push 时间顶替那件事就此收口。
        var starredAt = ParseUnixTime(repo.StarredAtRaw) ?? now;
        var updatedAt = ParseUnixTime(repo.UpdatedAt) ?? ParseUnixTime(repo.PushedAt) ?? now;
        var createdAt = ParseUnixTime(repo.CreatedAt) ?? now;
        var parentName = repo.Parent?.FullName;

        var meta = new GitHubStarMeta
        {
            FullName = repo.FullName,
            Owner = repo.Owner?.Login ?? string.Empty,
            Repo = repo.FullName.Contains('/') ? repo.FullName.Split('/', 2)[1] : repo.FullName,
            Language = repo.Language,
            Stars = repo.StargazersCount,
            Topics = repo.Topics ?? new(),
            Archived = repo.Archived,
            Homepage = repo.Homepage,
            Url = repo.HtmlUrl,
            StarredAt = starredAt,
            // ②活跃度画像的「last commit」信号（片307·P-314）：payload 自带、此前被丢；缺/坏回 null——
            // 画像按「数据不足」走 Unknown，⛔ 借 now 假装新鲜（star 后零 push 的僵尸识别全靠它）。
            PushedAt = ParseUnixTime(repo.PushedAt),
            // ⑮卫生体检（P-319 第一刀）：fork 位与上游全名——payload 自带、此前被丢。fork 位是门：
            // 非 fork 而带 parent（payload 矛盾）以 fork 位为准丢弃；fork=true 而 parent 缺＝数据不足
            // （null——⛔ 假装无上游），归并判据按「不知道」跳过。
            // 片328：starred 腿不带 parent（真机实锤）——effectiveParent 三级取值：补拉结果（override）→
            // payload 万一给了（白拿）→ null（「不知道」）。
            Fork = repo.Fork,
            // 空串归 null：meta 里「上游缺」只有一种形状（null），不许空串混进来假充有值。
            ParentFullName = repo.Fork && (parentOverride ?? parentName) is { Length: > 0 } effective ? effective : null,
            // ㉛对比研究·P-328 第一刀：license 两腿透传——spdx 原样（含 NOASSERTION 占位，显示层裁）、
            // name 作退化显示腿。空串归 null：口径同 ParentFullName，「没给」只有 null 一种形状。
            LicenseSpdxId = repo.License?.SpdxId is { Length: > 0 } spdx ? spdx : null,
            LicenseName = repo.License?.Name is { Length: > 0 } licenseName ? licenseName : null,
        };

        var ownerLogin = meta.Owner;
        var title = meta.Repo + (string.IsNullOrEmpty(meta.Language) ? string.Empty : $" · {meta.Language}");

        return new Item
        {
            Type = ItemType.GitHubStar,
            Source = ItemSources.GitHub,
            SourceId = "repo-" + repo.Id,
            Title = title,
            Subtitle = meta.FullName,
            Uri = meta.Url,
            Description = repo.Description ?? string.Empty,
            StarsCount = meta.Stars,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
            SyncedAt = now,
            Tags = meta.Topics.Take(10).ToList(),
            ExtraJson = JsonSerializer.Serialize(meta),
        };
    }

    /// <summary>
    /// ISO 8601 时间字符串 → Unix 秒。失败返回 null。<c>internal</c> 仅为可机检单测。
    /// <para>
    /// 锁 InvariantCulture 是<b>纵深防御</b>：GitHub 现网回的 <c>2024-05-01T12:00:00Z</c> 这类完整
    /// ISO 走 .NET 的 ISO 快路，本就不吃机器文化的历法（已实测）；但日期一旦退化成
    /// <c>2024-05-01</c> / <c>2024-05-01 12:00:00</c>（代理改写、缓存字段、以后别的来源），
    /// th-TH/ar-SA 的 <c>DateTimeFormatInfo.Calendar</c> 会把四位数年份按佛历/希吉来历解释，
    /// 实测同一字符串从 1.71e9 掉到 -1.54e10（差 ~540 年），排序/相对时间/洞察一起歪。
    /// 与日志文件名的同源处置（见 StarLog），也与 OpenMeteoClient 已锁文化的时间解析一致。
    /// 逐例断言见 CultureInvariantNamingTests。
    /// </para>
    /// </summary>
    internal static long? ParseUnixTime(string? iso)
    {
        if (string.IsNullOrEmpty(iso)) return null;
        if (DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto))
            return dto.ToUnixTimeSeconds();
        return null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        if (!_ownsClient) return;   // DI 那条路上客户端是容器的单例：这里 dispose 会把共享实例打死，容器关机时自己收
        if (_client is { } owned) await Task.Run(() => owned.Dispose());
    }
}
