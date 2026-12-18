#nullable enable
using StarMark.Abstractions;
using StarMark.Abstractions.Trending;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StarMark.Integrations.GitHub;

/// <summary>
/// GitHub API 客户端（REST 为主，discussion 那一条走 GraphQL）。
/// 只暴露 StarMarkDesktop 需要的接口——从分页拉取 starred 列表（GET /user/starred?per_page=100&amp;page=N，
/// 文档：https://docs.github.com/en/rest/activity/starring#list-repositories-starred-by-the-authenticated-user）
/// 起家，逐步长出：加星/取消星（写）、当前用户名、仓库探针、fork 上游补拉、最新 release、
/// README 快照、issue/PR/discussion/gist 元数据查询。配额遥测见 <see cref="RateLimit"/>。
/// </summary>
public sealed class GitHubClient : IDisposable
{
    private const string ApiBase = "https://api.github.com";
    private const string UserAgent = "StarMarkDesktop/1.0";
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>GraphQL 回执的 JSON 口径（片321）：GraphQL 的字段是 camelCase（data/errors/repository/
    /// discussion/title/isAnswered…）——REST 那套 snake_case 的 <see cref="JsonOpts"/> ⛔ 复用，
    /// 请求体（query/variables）与回执共用这一套。</summary>
    private static readonly JsonSerializerOptions GraphQlJsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly HttpClient _http;
    private readonly GitHubOptions _options;

    /// <summary>
    /// 这颗 HttpClient 是否由本客户端自建（P-23）＝是否拥有它的生命周期。
    /// <para>
    /// 注入进来的 HttpClient 归调用方所有：这里代为 Dispose 是"双重释放"与"共享它的人连接被拔"
    /// 两个坑共用的一颗开关。今天生产里 DI 单例走自建那条臂，注入只出现在测试——但这颗开关
    /// 保护的是"共享注入"那一天，而不是今天。
    /// </para>
    /// </summary>
    private readonly bool _ownsHttp;

    /// <summary>
    /// 实际发给 GitHub 的每页条数。GitHub 硬性上限 100：请求 &gt;100 时它静默按 100 返回，
    /// 而翻页停止判定若用原始 PageSize 会把「返回 100 &lt; PageSize(200)」误判为末页 → 只拉第一页、
    /// 静默丢后续 Star。故 URL 与停止判定统一用这个钳到 [1,100] 的同源值（github.json 属外部输入，可被
    /// 手改/坏备份塞进越界值）。
    /// </summary>
    private readonly int _perPage;

    /// <summary>
    /// 一轮最多拉这么多条 star（<b>唯一出处</b>：翻页封顶、裁回、日志里那句"上限"都读它）。
    /// <para>它是个"防跑飞"的预算，不是产品口径——而<b>用到它就该露一声</b>：
    /// 旧写法悄悄裁掉真数据、还把 ETag 留在原地，于是下一次同步 304 短路，被裁掉的那些<b>永远拉不到</b>
    /// （P-57；界面上那句"同步完成"因此对超限用户不成立＝P-58）。今天裁的时候复位检查点＋记一条 Warn，
    /// "5000 这个上限该不该存在／要不要做成可配"仍是待拍项，本批不擅自扩。</para>
    /// </summary>
    internal const int MaxStarredItems = 5000;

    /// <summary>
    /// 条件请求缓存的 ETag（P1-4）。非 null 时首页请求带 If-None-Match，命中 304 直接短路整轮拉取。
    /// <para><b>不变式：它只代表"完整拉完的一轮"</b>——页 1 的 ETag 描述的是全量列表，中途取消/失败的
    /// 一轮若也把它前移，下一轮就会被 304 短路而永远补不回缺失部分（见 <see cref="GetAllStarredAsync"/>）。</para>
    /// <para>被 <see cref="MaxStarredItems"/> 掐断的一轮<b>同属"没拉完"</b>，走的是同一条复位（P-57 那个漏臂）。</para>
    /// </summary>
    public string? CachedETag { get; set; }

    /// <summary>
    /// 上一轮 <see cref="GetAllStarredAsync"/> 是否被 <see cref="MaxStarredItems"/> 预算掐断（P-57 落的那条腿，
    /// P-58 把它带出客户端：只记进日志的那半句算不上"说到做到"，超限用户在界面上听到的还得是
    /// 「没拉全」而不是「同步完成」）。
    /// <para>与 <see cref="CachedETag"/> 住在一起是因为同一副先例——"跑完才成立的那颗读数"可以挂在客户端上
    /// （由它的复位纪律保证不被误读）。但它是<b>一轮一清的旗</b>而非可推进的检查点：入口先收旗、
    /// 掐断那一臂才举旗，<c>GitHubSource.FetchAsync</c> 在拉取返回的同一拍把它装进
    /// <c>FetchResult</c> 那只信封——晚于这一拍来读的人，读到的就不知是哪一轮的旗。</para>
    /// </summary>
    public bool LastFetchTruncated { get; private set; }

    /// <summary>
    /// 配额遥测读数（片359·P-309 第六刀·预算调度）：每条响应经三颗咽喉包装
    /// （<see cref="SendCoreAsync"/>/<see cref="GetCoreAsync"/>/<see cref="PostCoreAsync"/>）喂它一口
    /// <c>X-RateLimit-Remaining/Reset</c>；后台调度方（①巡检/release 观察）开跑前读它问
    /// 「这轮窗口还够不够」（<see cref="GitHubRateLimitPolicy"/>）。
    /// </summary>
    public GitHubRateLimit RateLimit { get; } = new();

    public GitHubClient(GitHubOptions options, HttpClient? http = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _perPage = Math.Clamp(_options.PageSize, 1, 100);

        // 自己 new 的 HttpClient 必须有界：默认 100 s，代理/门户网络（TCP 连上但不回包）下每页都要
        // 冻满 100 s，而同步入口传的是 CancellationToken.None ⇒ 用户只能等或杀进程。
        // 注入进来的不动 Timeout（可能是共享实例，改它会波及别处）。
        _ownsHttp = http is null;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        // P-23：头"缺席才加"——注入的 HttpClient 可能带着主人自己的 UA/Accept（或已被另一颗
        // 客户端摆过同样的头），无条件 ParseAdd/Add 会叠出两份；缺席才加对两边都幂等，
        // 也不 wipe 主人自己的其他头。
        if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
            _http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        if (!_http.DefaultRequestHeaders.Accept.Any(h => h.MediaType == "application/vnd.github+json"))
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        SyncCredentials();
    }

    /// <summary>
    /// 把 <c>Authorization</c> 头换成 <see cref="_options"/> 里的当前 Token（设置页保存 Token 后调用）。
    /// <para>
    /// 少这一步就会出一个"改了还得重启"的坑：<see cref="IsConfigured"/> 读的是配置对象的当前值，
    /// 而请求带的是<b>构造时</b>那一次的凭据 ⇒ 界面以为已配置好、GitHub 回 401，用户只会觉得"填了没用"。
    /// </para>
    /// </summary>
    public void SyncCredentials()
    {
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(_options.Token)
            ? null
            : new AuthenticationHeaderValue("Bearer", _options.Token);
    }

    /// <summary>
    /// 检测 Token 是否配置。MVP 阶段不主动验证 Token 有效性（懒失败）。
    /// <b>判据本体在 <see cref="GitHubOptions.IsConfigured"/>，这里只是转发</b>——
    /// 源的 <c>IsAvailable</c> 要在不建客户端的情况下问同一件事，两处各写一遍就会分岔。
    /// </summary>
    public bool IsConfigured => _options.IsConfigured;

    /// <summary>
    /// 拉取当前用户 starred 仓库列表（分页）。
    /// 对应 GitHubStarMeta 字段：full_name / language / stargazers_count / topics / archived / homepage / html_url
    /// starred_at 真值来自 <c>Accept: application/vnd.github.star+json</c> 的<b>信封</b>（P-6A）：
    /// 响应是 <c>[{"starred_at":…,"repo":{…}}]</c>，这里解开信封、把 starred_at 盖进
    /// <see cref="GitHubStarApiModel.StarredAtRaw"/> 后照旧返回 repo 模型列表——信封对调用方透明。
    /// </summary>
    /// <param name="page">页码（1 起始）。</param>
    /// <param name="ct">取消令牌。</param>
    /// <returns>该页的 starred 仓库列表。</returns>
    public async Task<IReadOnlyList<GitHubStarApiModel>> GetStarredPageAsync(int page, CancellationToken ct)
    {
        if (!IsConfigured) return Array.Empty<GitHubStarApiModel>();

        var url = $"{ApiBase}/user/starred?per_page={_perPage}&page={page}";
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        // P-6A：starred_at 真值要拿 star+json 信封才肯给。这颗 Accept 挂在<b>请求级</b>而非
        // DefaultRequestHeaders——那颗头全体请求共享，动它会连 GetLoginAsync 等一起改掉；
        // 而默认头只在请求<b>缺席</b>该头时才合并进来（HttpClient 不合并两组值），外发恰为这一颗
        // （GitHubTruthInLabelingGateTests ⑤ 与客户端测各钉一头）。
        req.Headers.Accept.ParseAdd("application/vnd.github.star+json");
        // P1-4 条件请求：仅首页带 If-None-Match，命中 304 可省掉整轮拉取
        if (page == 1 && !string.IsNullOrEmpty(CachedETag))
        {
            req.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(CachedETag));
        }

        using var resp = await SendCoreAsync(req, ct);

        // P1-4 命中 304：内容未变，返回空（调用方据此短路整轮拉取）
        if (resp.StatusCode == HttpStatusCode.NotModified)
            return Array.Empty<GitHubStarApiModel>();

        // P1-4 错误分类：把 401/403/429 从通用 Exception 里分出来
        if (!resp.IsSuccessStatusCode)
            throw Classify(resp);

        // 仅在首页持久化 ETag（分页场景以首页为准），供下次条件请求
        if (page == 1 && resp.Headers.ETag is { } etag)
            CachedETag = etag.Tag;

        var envelopes = await resp.Content.ReadFromJsonAsync<List<GitHubStarEnvelopeApiModel>>(JsonOpts, ct)
                        ?? new List<GitHubStarEnvelopeApiModel>();
        var list = new List<GitHubStarApiModel>(envelopes.Count);
        foreach (var envelope in envelopes)
        {
            // 信封里缺 repo＝响应形状与 star+json 的 Accept 不符（中间盒剥了请求头、GitHub 退回
            // 裸 repo 数组等）。静默跳过会把"形状不对"吞成"少了一批数据"，抛出去让界面报错——
            // 报错比悄悄少一批好。
            var repo = envelope.Repo
                ?? throw new GitHubApiException(GitHubErrorKind.Unknown,
                    "GitHub star+json 响应的信封里缺 repo（响应形状与请求的 Accept 头不符）");
            repo.StarredAtRaw = envelope.StarredAt;
            list.Add(repo);
        }
        return list;
    }

    /// <summary>
    /// 拉取全量 starred 列表（自动分页，遵循 GitHub API 分页）。当返回数 &lt; pageSize 时停止翻页。
    /// <para>
    /// <b>取消＝抛，不是"带回半截"</b>：旧写法中途取消会 <c>break</c> 返回已拉到的那几页，而在调用方
    /// （<c>GitHubSource.FetchAsync</c>）看来这与完整一轮毫无差别 ⇒ 照样把页 1 带回的<b>全量列表</b> ETag
    /// 与 last_synced_at 落进 sync_state。下一次同步首页带 <c>If-None-Match</c> 直接命中 304 短路，
    /// 被掐掉的那几页<b>永远补不回来</b>（P-55；与 P-19 的崩溃窗口同一失序面，但取消是日常操作，窗口宽得多）。
    /// </para>
    /// <para>同理，异常/取消退回去时把 <see cref="CachedETag"/> 复位：单例客户端内存里留着"跑完才成立"的
    /// ETag，下一轮即使换了机器也会凭空 304。</para>
    /// </summary>
    public async Task<IReadOnlyList<GitHubStarApiModel>> GetAllStarredAsync(CancellationToken ct)
    {
        if (!IsConfigured) return Array.Empty<GitHubStarApiModel>();

        var etagBefore = CachedETag;   // 本轮开始前的检查点：未完成的一轮不得推进它
        LastFetchTruncated = false;    // 入口先收旗（P-58）：这颗读数只描述"这一轮"，不叠上一轮的残影
        var all = new List<GitHubStarApiModel>();
        var page = 1;
        // 安全上限按"条目数"而非"固定页数"封顶。过去 maxPages 固定 50，使真实上限 = 50 × _perPage，
        // AZ-3 让 _perPage 可随 PageSize 调小后，PageSize=10 会把可拉取量从宣称的 5000 静默砍到 500。
        const int maxItems = MaxStarredItems;
        var truncated = false;
        try
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var pageList = await GetStarredPageAsync(page, ct);
                if (pageList.Count == 0) break;
                all.AddRange(pageList);
                if (pageList.Count < _perPage) break;   // 末页：返回数不足一页
                if (all.Count >= maxItems)              // 条目预算封顶：这一轮**不是**完整轮（P-57）
                {
                    truncated = true;
                    break;
                }
                page++;
            }
        }
        catch
        {
            CachedETag = etagBefore;
            throw;
        }
        if (all.Count > maxItems) all.RemoveRange(maxItems, all.Count - maxItems);
        if (truncated)
        {
            // 被预算掐掉的一轮与取消的一轮是同一形状（上面那个 catch 已经管着后者）：
            // 页 1 带回的 ETag 描述的是**全量**列表，把它留在原地，下一轮就会 If-None-Match 命中 304 直接返回空
            // ⇒ 第 5001 条起连"再试一次"的机会都没有。复位之后至少每轮都重拉前 5000 条（HTTP 请求数与今天一样）。
            CachedETag = etagBefore;
            LastFetchTruncated = true;   // P-58：给信封留的本轮记号——预算掐断要从日志浮到界面（GitHubSource.FetchAsync 读走）
            StarLog.Warn($"GitHub star 数已达 {maxItems} 条上限，本轮只导入前 {maxItems} 条，其余未拉取"
                         + "（不是同步失败：下一次同步会重拉这一批）");
        }
        return all;
    }

    /// <summary>
    /// 获取当前认证用户信息（验证 Token 有效性 + 提取 login 名）。
    /// 对应 GET /user。
    /// </summary>
    public async Task<string?> GetLoginAsync(CancellationToken ct)
    {
        if (!IsConfigured) return null;
        using var resp = await GetCoreAsync($"{ApiBase}/user", ct);
        if (!resp.IsSuccessStatusCode) return null;
        var user = await resp.Content.ReadFromJsonAsync<GitHubUserApiModel>(JsonOpts, ct);
        return user?.Login;
    }

    /// <summary>
    /// 只释放自己 new 出来的那颗 HttpClient（P-23）：注入的那颗归调用方所有，
    /// 这里代为 Dispose ＝ 调用方那边再来一次双重释放，且共享同一颗实例的人连接被拔。
    /// 自建那条臂（DI 单例今天走的就是它）照旧整颗收走。
    /// </summary>
    public void Dispose()
    {
        if (_ownsHttp)
            _http.Dispose();
    }

    /// <summary>
    /// 给仓库加星 / 取消星（本应用<b>第一个 GitHub 写操作</b>）：
    /// <c>PUT</c> / <c>DELETE</c> <c>/user/starred/{owner}/{repo}</c>，成功是 204 无正文。
    /// <para>
    /// 与读侧的关键差别：读侧失败可以"少一批数据"，这里是<b>用户点了一下按钮</b>，
    /// 所以任何不成功的分支都必须抛出让界面说出原因——包括没配 Token
    /// （读侧那句 <c>if (!IsConfigured) return null/空;</c> 的静默处置在这里就是"点了没反应"）。
    /// </para>
    /// <para>
    /// <paramref name="fullName"/> 必须先过 <see cref="GitHubRepoId.Normalize"/>：它会被拼进 REST 路径，
    /// 不合法的两段之外的形状（<c>../../</c>、编码斜杠、空格）能把"给某仓库加星"变成打到任意端点的请求。
    /// </para>
    /// <param name="starred">true＝加星，false＝取消星。</param>
    /// <remarks>取消星时 404 视为成功：目标状态（"不再 star"）已经达成，报失败只会让用户以为没生效。</remarks>
    public async Task SetStarredAsync(string fullName, bool starred, CancellationToken ct)
    {
        if (GitHubRepoId.Normalize(fullName) is not { } repo)
            throw new GitHubApiException(GitHubErrorKind.Unknown, $"仓库标识不合法，无法{(starred ? "加星" : "取消星")}：「{fullName}」");
        if (!IsConfigured)
            throw new GitHubApiException(GitHubErrorKind.Auth,
                "未配置 GitHub Token（在设置里填入带 public_repo 范围的 Token 后即可）",
                HttpStatusCode.Unauthorized);

        using var req = new HttpRequestMessage(starred ? HttpMethod.Put : HttpMethod.Delete,
            $"{ApiBase}/user/starred/{repo}");
        req.Content = new ByteArrayContent(Array.Empty<byte>());   // GitHub 要求空正文 + Content-Length: 0
        using var resp = await SendCoreAsync(req, ct);

        if (resp.StatusCode == HttpStatusCode.NoContent) return;
        if (!starred && resp.StatusCode == HttpStatusCode.NotFound) return;
        if (resp.StatusCode == HttpStatusCode.NotFound)
            throw new GitHubApiException(GitHubErrorKind.Forbidden,
                "GitHub 找不到该仓库（可能已改名、被删除或不可见）", HttpStatusCode.NotFound);
        if (!resp.IsSuccessStatusCode) throw Classify(resp);
    }

    /// <summary>
    /// 探针：<c>GET /repositories/{repoId}</c>（片297·P-309 巡检引擎用）。三态回执、<b>任何 HTTP
    /// 状态都不抛</b>——探针是巡检不是用户动作，「说不清」与「问失败」对调用方是同一件事
    /// （<see cref="RepoProbeStatus.Unavailable"/>＝不认领，<c>items.health</c> 保留旧值）。
    /// 网络层异常（含 HttpClient 超时）照常上抛，由巡检器按行收编成 Unavailable
    /// （口径同 <c>SyncCoordinator</c> 对单源超时的 <c>when (!ct.IsCancellationRequested)</c> 那条）。
    /// <para>
    /// <b>为什么按 repo id 而不是按 owner/repo 探</b>：失联行的 extra_json 停在它最后一次同步时刻的
    /// 全名上——仓库若在那之后改了名，按旧名探是 404，会把「改了名」误判成「死了」；而
    /// <c>/repositories/{id}</c> 永远解析到当前实体（200 且带回<b>当前</b>全名），改名也能探活，
    /// 顺带把改名侦测的真值腿（<see cref="RepoProbeResult.FullName"/>）带回来。
    /// </para>
    /// </summary>
    public async Task<RepoProbeResult> ProbeRepoAsync(long repoId, CancellationToken ct)
    {
        // id 非正数＝SourceId 形状不对（不是 repo- 前缀那族），不值得发请求；未配 Token 同样不认领
        // （巡检器在入口已拦过一道，这里是给未来别的调用方的自卫）。
        if (repoId <= 0 || !IsConfigured)
            return new RepoProbeResult(RepoProbeStatus.Unavailable, null);

        using var resp = await GetCoreAsync($"{ApiBase}/repositories/{repoId}", ct);
        if (resp.IsSuccessStatusCode)
        {
            var repo = await resp.Content.ReadFromJsonAsync<GitHubRepoProbeApiModel>(JsonOpts, ct);
            return new RepoProbeResult(RepoProbeStatus.Ok, repo?.FullName);
        }
        return resp.StatusCode == HttpStatusCode.NotFound
            ? new RepoProbeResult(RepoProbeStatus.NotFound, null)
            : new RepoProbeResult(RepoProbeStatus.Unavailable, null);
    }

    /// <summary>
    /// fork 上游补拉：<c>GET /repos/{owner}/{repo}</c>（片328·⑮ parent 补拉刀）。starred list API
    /// 的回执<b>不内嵌 parent</b>（真机实锤：fork=true 而 parent=null——文档口径与实机不符，
    /// 片327 真机走查抓到），fork 归并判据的「上游全名」那一腿在 starred 腿上永久断供；
    /// 这一刀给「fork=true 且上游缺」的行补一发单仓查询，把 <c>parent.full_name</c> 带回来。
    /// <para>
    /// 回执只有两态：拿到非空 parent 全名（含 fork 位复验——回执 fork=false 时 parent 不采信）／
    /// null（404、403/429/5xx、坏 JSON、半截回执、未配 Token、形状不合法——一律「不知道」，
    /// 归并判据跳过，口径同 <see cref="ProbeRepoAsync"/>：任何 HTTP 状态都不抛；
    /// 网络层异常照常上抛，由调用方收编）。<b>404 单独说一句</b>：fork 被删/上游仓库没了是真实结局，
    /// 与「这次问不成」同走 null——归并判据对两者都是跳过，不必区分。
    /// </para>
    /// </summary>
    public async Task<string?> GetRepoParentAsync(string fullName, CancellationToken ct)
    {
        var repo = GitHubRepoId.Normalize(fullName);
        if (repo is null || !IsConfigured) return null;

        using var resp = await GetCoreAsync($"{ApiBase}/repos/{repo}", ct);
        if (!resp.IsSuccessStatusCode) return null;
        GitHubRepoDetailApiModel? model;
        try
        {
            model = await resp.Content.ReadFromJsonAsync<GitHubRepoDetailApiModel>(JsonOpts, ct);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;   // 坏 JSON＝半截回执：不认领（口径同 GetIssueAsync 的 JsonException 守卫）
        }
        // fork 位复验：单仓回执说「不是 fork」时 parent 字段无意义（甚至可能带着脏值）——不采信。
        return model is { Fork: true, Parent.FullName: { Length: > 0 } parent } ? parent : null;
    }

    /// <summary>
    /// 最新 release 查询：<c>GET /repositories/{repoId}/releases/latest</c>（片304·P-313 ③变化提醒引擎用）。
    /// 三态回执、<b>任何 HTTP 状态都不抛</b>（口径同 <see cref="ProbeRepoAsync"/>——巡检不是用户动作）；
    /// 网络层异常照常上抛，由调用方按行收编成 <see cref="RepoLatestReleaseStatus.Unavailable"/>。
    /// <para>
    /// 与探针同用 <c>/repositories/{id}</c> 前缀：仓库改名后按旧 owner/repo 查会 404（把「改了名」
    /// 误判成「没有 release」），按 id 永远解析到当前实体。<b>404 是合法答案</b>（仓库存在但没发过
    /// release），与「问失败」（Unavailable）分开——前者值得记基线刷轮转，后者不认领。
    /// </para>
    /// <para>
    /// <b>条件请求臂</b>（片352·P-309 错峰缓存小刀）：<paramref name="ifNoneMatch"/> 非空时带
    /// <c>If-None-Match</c> 问「变没变」，命中 304 回 <see cref="RepoLatestReleaseStatus.NotModified"/>
    /// ——<b>304 不计入 API 限额</b>（GitHub 官方口径），「没变化」是 release 观察的常态，这条臂是
    /// 轮转轮询的省配额主力。回执（200/404）带 ETag 时经 <see cref="RepoLatestReleaseResult.Etag"/>
    /// 交回调用方落基线——锚住基线表（跨轮持久），不挂客户端内存（先例＝同步首页
    /// <see cref="CachedETag"/>・P1-4，区别在那是单轮列表的内存锚）。回执没给 ETag＝null，
    /// 下一轮全量问；Unavailable 不采集（「没问成」没有可复用的回执）。
    /// </para>
    /// </summary>
    public async Task<RepoLatestReleaseResult> GetLatestReleaseAsync(long repoId, string? ifNoneMatch, CancellationToken ct)
    {
        if (repoId <= 0 || !IsConfigured)
            return new RepoLatestReleaseResult(RepoLatestReleaseStatus.Unavailable, null, null, null);

        using var req = new HttpRequestMessage(HttpMethod.Get, $"{ApiBase}/repositories/{repoId}/releases/latest");
        // 条件请求：带上一轮的 ETag 问「变没变」——命中 304 零配额（见方法注）。
        if (!string.IsNullOrEmpty(ifNoneMatch))
            req.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(ifNoneMatch));
        using var resp = await SendCoreAsync(req, ct);
        if (resp.StatusCode == HttpStatusCode.NotModified)
            return new RepoLatestReleaseResult(RepoLatestReleaseStatus.NotModified, null, null, null);
        if (resp.IsSuccessStatusCode)
        {
            GitHubRepoReleaseApiModel? release;
            try
            {
                release = await resp.Content.ReadFromJsonAsync<GitHubRepoReleaseApiModel>(JsonOpts, ct);
            }
            catch (System.Text.Json.JsonException)
            {
                // 坏 JSON 是半截回执的一种：按「说不清」收，⛔ 抛（口径同 GetIssueAsync / ProbeRepoAsync）。
                // 形状不合不采集 ETag：缓了它＝坏形状被 304 永远遮住，下一轮还是这副坏形状。
                return new RepoLatestReleaseResult(RepoLatestReleaseStatus.Unavailable, null, null, null);
            }
            // tag 缺失的 200（GitHub 正常必带 tag_name；缺＝回执形状不合）按「说不清」收——
            // 拿半截回执当「有新版本」发提醒比不发更糟。形状不合不采集 ETag：缓了它＝坏形状被
            // 304 永远遮住，下一轮还是这副坏形状。
            return release is null || string.IsNullOrEmpty(release.TagName)
                ? new RepoLatestReleaseResult(RepoLatestReleaseStatus.Unavailable, null, null, null)
                : new RepoLatestReleaseResult(RepoLatestReleaseStatus.Ok, release.TagName, release.Name, release.PublishedAt, resp.Headers.ETag?.Tag);
        }
        return resp.StatusCode == HttpStatusCode.NotFound
            ? new RepoLatestReleaseResult(RepoLatestReleaseStatus.NoReleases, null, null, null, resp.Headers.ETag?.Tag)
            : new RepoLatestReleaseResult(RepoLatestReleaseStatus.Unavailable, null, null, null);
    }

    /// <summary>
    /// README 离线快照拉取：<c>GET /repos/{owner}/{repo}/readme</c>（片381·P-335 ㉖「离线快照资料馆」
    /// 第一刀：引擎刀）。四态回执、<b>任何 HTTP 状态都不抛</b>（口径同 <see cref="GetLatestReleaseAsync"/>
    /// ——快照是后台轮转不是用户动作）；网络层异常照常上抛，由快照器按行收编成
    /// <see cref="ReadmeFetchStatus.Unavailable"/>。
    /// <para>
    /// 请求头带 <c>Accept: application/vnd.github.raw+json</c>——raw 形回执的 body 就是 README
    /// 文件字节（base64 JSON 信封那形要多一跳解码且配额同价），<see cref="ReadmeFetchResult.Content"/>
    /// 原样交回调用方落盘，不做解码重编码（README 可能带 BOM/非 UTF-8 编码，字节直存零损耗）。
    /// </para>
    /// <para>
    /// <b>为什么按 owner/repo 而不按 repo id</b>（与 <see cref="ProbeRepoAsync"/>/
    /// <see cref="GetLatestReleaseAsync"/> 的 <c>/repositories/{id}</c> 前缀不同）：README 端点文档
    /// 只立 <c>/repos/{owner}/{repo}</c> 形，<c>/repositories/{id}/readme</c> 未经文档实证——
    /// ⛔ 拿未实证的端点形状当引擎地基。全名取自 extra_json 的 meta（每轮同步刷过，最鲜）；
    /// 仓库在两次同步之间改名的那一窗，按旧名问会 404＝记零长行/触摸旧档，下一轮同步刷了新名
    /// 自愈（README 档的时效以同步节拍为底，诚实记着）。owner/repo 过
    /// <see cref="GitHubRepoId.Normalize"/>（外部串拼进 REST 路径的安全边界，
    /// 同 <see cref="GetRepoParentAsync"/> 先例）。
    /// </para>
    /// <para>
    /// <b>条件请求臂</b>（口径同 <see cref="GetLatestReleaseAsync"/>）：<paramref name="ifNoneMatch"/>
    /// 非空时带 <c>If-None-Match</c>，命中 304 零配额回 <see cref="ReadmeFetchStatus.NotModified"/>
    /// ——README「自上轮以来没变」是轮转轮询的常态，这条臂是省配额主力。回执（200/404）带 ETag
    /// 时经 <see cref="ReadmeFetchResult.Etag"/> 交回调用方落表（锚住快照表跨轮持久）。
    /// <b>空体 200＝半截回执</b>按 Unavailable 收（README 至少一字节，空体不是「问到了」——
    /// 口径同 GetLatestReleaseAsync 的 tag 缺失守卫；也不采集它的 ETag：缓了它＝坏形状被 304
    /// 永远遮住）。
    /// </para>
    /// </summary>
    public async Task<ReadmeFetchResult> GetReadmeAsync(string fullName, string? ifNoneMatch, CancellationToken ct)
    {
        var repo = GitHubRepoId.Normalize(fullName);
        if (repo is null || !IsConfigured)
            return new ReadmeFetchResult(ReadmeFetchStatus.Unavailable, null);

        using var req = new HttpRequestMessage(HttpMethod.Get, $"{ApiBase}/repos/{repo}/readme");
        // raw 形回执：README 原文直接做 body（见方法注），base64 JSON 信封那形多一跳解码。
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github.raw+json"));
        // 条件请求：带上一轮的 ETag 问「变没变」——命中 304 零配额。
        if (!string.IsNullOrEmpty(ifNoneMatch))
            req.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(ifNoneMatch));
        using var resp = await SendCoreAsync(req, ct);
        if (resp.StatusCode == HttpStatusCode.NotModified)
            return new ReadmeFetchResult(ReadmeFetchStatus.NotModified, null);
        if (resp.IsSuccessStatusCode)
        {
            var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
            // 空体 200＝半截回执（README 至少一字节）：按「说不清」收，且不缓存它的 ETag
            // （缓了＝坏形状被 304 永远遮住，下一轮还是这副坏形状）。
            return bytes.Length == 0
                ? new ReadmeFetchResult(ReadmeFetchStatus.Unavailable, null)
                : new ReadmeFetchResult(ReadmeFetchStatus.Ok, bytes, resp.Headers.ETag?.Tag);
        }
        return resp.StatusCode == HttpStatusCode.NotFound
            ? new ReadmeFetchResult(ReadmeFetchStatus.NotFound, null, resp.Headers.ETag?.Tag)
            : new ReadmeFetchResult(ReadmeFetchStatus.Unavailable, null);
    }

    /// <summary>
    /// 单颗 issue/PR 的元数据查询：<c>GET /repos/{owner}/{repo}/issues/{number}</c>（片317·P-317
    /// 第一刀：㉘ issue 收藏·引擎刀）。三态回执、<b>任何 HTTP 状态都不抛</b>（口径同
    /// <see cref="ProbeRepoAsync"/>）；网络层异常照常上抛，由调用方收编成
    /// <see cref="IssueApiStatus.Unavailable"/>。
    /// <para>
    /// PR 与 issue 同端点应答（GitHub 文档明说 issues API 是 PR 的超集视图）——kind <b>不从回执猜</b>，
    /// 以 <see cref="IssueRef.Kind"/>（用户贴的 URL 入口）为准；从哪个门进来就是哪种收藏。
    /// </para>
    /// <para>
    /// 404 是合法答案（编号贴错、issue 已删、仓库不可见）——与「问失败」（Unavailable：403/429/5xx/
    /// 未配 Token/半截回执）分开，前者值得对用户说「没有这颗」，后者只是「这次说不清」。
    /// 200 但缺 title/state 的半截回执、坏 JSON 一律按 Unavailable 收（口径同
    /// <see cref="GetLatestReleaseAsync"/> 的 tag 缺失守卫）——拿半截回执当「问到了」收藏进去，
    /// 用户拿到的是一条打不开的假收藏。
    /// </para>
    /// <para>
    /// owner/repo 过 <see cref="Trending.GitHubRepoId.Normalize"/>：外部粘贴串被拼进 REST 路径的
    /// 安全边界（同 <see cref="SetStarredAsync"/> 先例）。
    /// </para>
    /// </summary>
    public async Task<IssueApiResult> GetIssueAsync(IssueRef issue, CancellationToken ct)
    {
        var fullName = GitHubRepoId.Normalize($"{issue.Owner}/{issue.Repo}");
        // 未配 Token／形状不对（owner/repo/number 是外部粘贴串）不认领、不发请求；
        // number 过 long 再判一次负零——解析侧已挡，这里是给未来别的调用方的自卫。
        if (!IsConfigured || fullName is null || issue.Number <= 0)
            return new IssueApiResult(IssueApiStatus.Unavailable, null, null, null);

        using var resp = await GetCoreAsync($"{ApiBase}/repos/{fullName}/issues/{issue.Number}", ct);
        if (resp.IsSuccessStatusCode)
        {
            GitHubIssueApiModel? model;
            try
            {
                model = await resp.Content.ReadFromJsonAsync<GitHubIssueApiModel>(JsonOpts, ct);
            }
            catch (System.Text.Json.JsonException)
            {
                // 坏 JSON 是半截回执的一种：不认领（⛔ 崩——收藏路上的一颗坏回执不该掀翻调用方）。
                return new IssueApiResult(IssueApiStatus.Unavailable, null, null, null);
            }
            return model is null || string.IsNullOrEmpty(model.Title) || string.IsNullOrEmpty(model.State)
                ? new IssueApiResult(IssueApiStatus.Unavailable, null, null, null)
                : new IssueApiResult(IssueApiStatus.Ok, model.Title, model.State, model.User?.Login);
        }
        return resp.StatusCode == HttpStatusCode.NotFound
            ? new IssueApiResult(IssueApiStatus.NotFound, null, null, null)
            : new IssueApiResult(IssueApiStatus.Unavailable, null, null, null);
    }

    /// <summary>
    /// closed PR 的 merged 补问：<c>GET /repos/{owner}/{repo}/pulls/{number}</c>（片319·P-317
    /// 第三刀）。<b>追问不换门</b>——主查询仍是 <see cref="GetIssueAsync"/>（issues 端点・kind 以
    /// URL 入口为准，第一刀钉子不动）；这一颗只回答「这颗 closed 的 PR 是合并关的还是被拒关的」
    /// （issues 端点只答 closed）。三态口径同主查询：404 合法答案・403/429/5xx/未配 Token/
    /// 坏 JSON＝Unavailable；200 但缺 <c>merged</c> 的半截回执不认领（模型用 nullable bool——
    /// 缺失与显式 false 不可分）。网络层异常照常上抛，由调用方收编；调用方对追问失败
    /// fail-open（主体信息已到手，收藏照落）。
    /// </summary>
    public async Task<PullMergeApiResult> GetPullMergeAsync(IssueRef issue, CancellationToken ct)
    {
        var fullName = GitHubRepoId.Normalize($"{issue.Owner}/{issue.Repo}");
        if (!IsConfigured || fullName is null || issue.Number <= 0)
            return new PullMergeApiResult(IssueApiStatus.Unavailable, false);

        using var resp = await GetCoreAsync($"{ApiBase}/repos/{fullName}/pulls/{issue.Number}", ct);
        if (resp.IsSuccessStatusCode)
        {
            GitHubPullApiModel? model;
            try
            {
                model = await resp.Content.ReadFromJsonAsync<GitHubPullApiModel>(JsonOpts, ct);
            }
            catch (System.Text.Json.JsonException)
            {
                // 坏 JSON 是半截回执的一种：不认领、不崩（追问路上的坏回执不掀翻收藏）。
                return new PullMergeApiResult(IssueApiStatus.Unavailable, false);
            }
            return model is null || model.Merged is null
                ? new PullMergeApiResult(IssueApiStatus.Unavailable, false)
                : new PullMergeApiResult(IssueApiStatus.Ok, model.Merged.Value);
        }
        return resp.StatusCode == HttpStatusCode.NotFound
            ? new PullMergeApiResult(IssueApiStatus.NotFound, false)
            : new PullMergeApiResult(IssueApiStatus.Unavailable, false);
    }

    /// <summary>discussion 查询（片321·P-317 第五刀）：只取收藏卡要念的四根腿（title/closed/
    /// isAnswered/author）——discussions 没有 REST 端点（实测 404・docs 无页），GraphQL-only。</summary>
    private const string DiscussionQuery = @"query($owner: String!, $repo: String!, $number: Int!) {
  repository(owner: $owner, name: $repo) {
    discussion(number: $number) { title closed isAnswered author { login } }
  }
}";

    /// <summary>
    /// 单颗 discussion 的元数据查询：<c>POST /graphql</c>（片321·P-317 第五刀）——本客户端第一条
    /// GraphQL 通道，只这一条查询。三态口径同 <see cref="GetIssueAsync"/>，但 GraphQL 的 404 语义
    /// 住在 body 里：<b>HTTP 200</b>＋<c>errors[].type:"NOT_FOUND"</c>＋
    /// <c>data.repository.discussion:null</c>（贴错编号/已删/仓库不可见/仓库不存在同 arm——
    /// 与 REST 404 同一句话）。
    /// <para>
    /// <see cref="IssueApiResult.State"/> 存 GraphQL 事实的规范形：<c>isAnswered:true</c>→
    /// <c>"answered"</c>（已选定答案比 closed 更具体的结局，同 merged 优先先例）・
    /// <c>closed:true</c>→<c>"closed"</c>・<c>closed:false</c>→<c>"open"</c>。<c>isAnswered</c>
    /// 可空——null＝还没答案＝<b>合法未知</b>（⛔ 当半截——它不是回执坏了，是这颗讨论还没人答上），
    /// 照收 Ok；<c>closed</c> 在 schema 是 <c>Boolean!</c>，缺失＝半截回执→Unavailable。
    /// </para>
    /// <para>GraphQL 必须认证：未配 Token 不发请求（发出去也是 401）。owner/repo 过
    /// <see cref="Trending.GitHubRepoId.Normalize"/>（安全边界同 <see cref="GetIssueAsync"/>）。
    /// 坏 JSON/缺腿的半截一律 Unavailable，任何 HTTP 状态都不抛（网络层异常照常上抛，由调用方收编）。</para>
    /// </summary>
    public async Task<IssueApiResult> GetDiscussionAsync(IssueRef issue, CancellationToken ct)
    {
        var fullName = GitHubRepoId.Normalize($"{issue.Owner}/{issue.Repo}");
        // 未配 Token／形状不对（owner/repo/number 是外部粘贴串）不认领、不发请求（自卫同 GetIssueAsync）。
        if (!IsConfigured || fullName is null || issue.Number <= 0)
            return new IssueApiResult(IssueApiStatus.Unavailable, null, null, null);
        var slash = fullName.IndexOf('/');

        var payload = JsonSerializer.Serialize(new
        {
            query = DiscussionQuery,
            variables = new
            {
                owner = fullName[..slash],
                repo = fullName[(slash + 1)..],
                number = issue.Number,
            },
        }, GraphQlJsonOpts);
        using var requestContent = new StringContent(payload, Encoding.UTF8, "application/json");
        using var resp = await PostCoreAsync($"{ApiBase}/graphql", requestContent, ct);
        if (!resp.IsSuccessStatusCode)
            return new IssueApiResult(IssueApiStatus.Unavailable, null, null, null);

        GitHubGraphQlEnvelopeApiModel? envelope;
        try
        {
            envelope = await resp.Content.ReadFromJsonAsync<GitHubGraphQlEnvelopeApiModel>(GraphQlJsonOpts, ct);
        }
        catch (System.Text.Json.JsonException)
        {
            // 坏 JSON 是半截回执的一种：不认领（⛔ 崩——收藏路上一颗坏回执不该掀翻调用方）。
            return new IssueApiResult(IssueApiStatus.Unavailable, null, null, null);
        }
        var discussion = envelope?.Data?.Repository?.Discussion;
        if (discussion is not null && !string.IsNullOrEmpty(discussion.Title) && discussion.Closed.HasValue)
        {
            // State 规范形：answered 优先，且只有 isAnswered 显式 true 才开（null＝还没答案＝合法未知）。
            var state = discussion.IsAnswered == true ? "answered"
                : discussion.Closed.Value ? "closed" : "open";
            return new IssueApiResult(IssueApiStatus.Ok, discussion.Title, state, discussion.Author?.Login);
        }
        // discussion null：NOT_FOUND 证据在 errors 里（GraphQL 的 404 住在 body）＝合法答案；
        // 没有证据的 null、或缺腿的半截（title/closed）＝这次说不清，不收藏。
        var notFound = envelope?.Errors?.Any(e => e.Type == "NOT_FOUND") == true;
        return notFound
            ? new IssueApiResult(IssueApiStatus.NotFound, null, null, null)
            : new IssueApiResult(IssueApiStatus.Unavailable, null, null, null);
    }

    /// <summary>
    /// 单颗 gist 的元数据查询：<c>GET /gists/{id}</c>（片345·P-318 第一刀：gist 收藏·引擎刀）。
    /// 三态回执、<b>任何 HTTP 状态都不抛</b>（口径同 <see cref="GetIssueAsync"/>）；网络层异常
    /// 照常上抛，由调用方收编成 <see cref="GistApiStatus.Unavailable"/>。
    /// <para>
    /// 404 是合法答案（贴错 hash、gist 已删、**别人的 secret gist**——只有 owner 带凭证可见，
    /// 别人的 secret 链接回 404，与「不存在」同 arm，调用方不需要分清）。200 但缺 <c>id</c> 的
    /// 半截回执、坏 JSON 一律按 Unavailable 收（口径同 issue 的 title 缺失守卫）。
    /// </para>
    /// <para>
    /// <c>description</c> 可空＝<b>合法未知</b>（无名 gist 常见——⛔ 当半截：它不是回执坏了，
    /// 是这颗 gist 没起名）；<c>owner</c> 缺＝诚实空 null。<c>updated_at</c> 解析失败＝null
    /// （诚实空，⛔ 假时刻）。hash 由 <see cref="GistUrlParser"/> 保证十六进制（自证安全・无注入面）。
    /// </para>
    /// </summary>
    public async Task<GistApiResult> GetGistAsync(GistRef gist, CancellationToken ct)
    {
        // 未配 Token 不认领、不发请求（自卫同 GetIssueAsync——收藏动作的前提是同步已在跑，Token 在）。
        if (!IsConfigured || string.IsNullOrEmpty(gist.GistId))
            return GistApiResult.Failed(GistApiStatus.Unavailable);

        using var resp = await GetCoreAsync($"{ApiBase}/gists/{gist.GistId}", ct);
        if (resp.IsSuccessStatusCode)
        {
            GitHubGistApiModel? model;
            try
            {
                model = await resp.Content.ReadFromJsonAsync<GitHubGistApiModel>(JsonOpts, ct);
            }
            catch (System.Text.Json.JsonException)
            {
                // 坏 JSON 是半截回执的一种：不认领（⛔ 崩——收藏路上一颗坏回执不该掀翻调用方）。
                return GistApiResult.Failed(GistApiStatus.Unavailable);
            }
            if (model is null || string.IsNullOrEmpty(model.Id))
                return GistApiResult.Failed(GistApiStatus.Unavailable);
            var fileNames = model.Files is null
                ? Array.Empty<string>()
                : model.Files.Values
                    .Where(f => !string.IsNullOrEmpty(f.Filename))
                    .Select(f => f.Filename!)
                    .OrderBy(n => n, StringComparer.Ordinal)      // 文件名集合的确定性序（同 topic 频次表「同一份输入两次同一个序」口径）
                    .ToArray();
            long? updatedAtUnix = ParseGistUpdatedAtUnix(model.UpdatedAt);
            return new GistApiResult(GistApiStatus.Ok, model.Description, model.Owner?.Login,
                model.Public == true, fileNames, updatedAtUnix);
        }
        return resp.StatusCode == HttpStatusCode.NotFound
            ? GistApiResult.Failed(GistApiStatus.NotFound)
            : GistApiResult.Failed(GistApiStatus.Unavailable);
    }

    /// <summary>
    /// gist <c>updated_at</c>（GitHub API 恒 ISO 8601）→ Unix 秒（片425）。机器时间戳按机器口径解析：
    /// <see cref="System.Globalization.CultureInfo.InvariantCulture"/>＋假定 UTC——文化敏感解析在异区域机上
    /// 可能把这颗机器串读丢（诚实 null 是合法未知，读错是数据错）。解不动＝null（诚实空，⛔ 假时刻）。
    /// </summary>
    internal static long? ParseGistUpdatedAtUnix(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTimeOffset.TryParse(raw,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal,
            out var updated)
            ? updated.ToUnixTimeSeconds()
            : null;
    }

    // ── 配额咽喉（片359·P-309 第六刀·预算调度）──────────────────────────────
    // 全客户端仅有的三颗 _http 直发点（各动词恰一处）：每条响应先喂 RateLimit 一口配额遥测
    // （X-RateLimit-Remaining/Reset），再交回调用方。新增请求腿⛔ 绕开它们直发——绕过的腿
    // 不产遥测，调度方就看不见它花的配额（形状门 GitHubRateLimitTests 钉三动词各恰一处＝全在这里）。

    private async Task<HttpResponseMessage> SendCoreAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var resp = await _http.SendAsync(request, ct);
        RateLimit.UpdateFrom(resp.Headers, DateTimeOffset.UtcNow);
        return resp;
    }

    private async Task<HttpResponseMessage> GetCoreAsync(string url, CancellationToken ct)
    {
        var resp = await _http.GetAsync(url, ct);
        RateLimit.UpdateFrom(resp.Headers, DateTimeOffset.UtcNow);
        return resp;
    }

    private async Task<HttpResponseMessage> PostCoreAsync(string url, HttpContent content, CancellationToken ct)
    {
        var resp = await _http.PostAsync(url, content, ct);
        RateLimit.UpdateFrom(resp.Headers, DateTimeOffset.UtcNow);
        return resp;
    }

    /// <summary>P1-4 把非成功响应分类为可操作的错误类型。</summary>
    private static GitHubApiException Classify(HttpResponseMessage resp)
    {
        var status = resp.StatusCode;
        // 403 且限流剩余为 0 视为限流（GitHub 常以 403 返回限流）
        var remaining = resp.Headers.TryGetValues("X-RateLimit-Remaining", out var vals)
            ? vals.FirstOrDefault() : null;
        var isRateLimited = status == HttpStatusCode.TooManyRequests
                            || (status == HttpStatusCode.Forbidden && remaining == "0");

        var kind = status switch
        {
            HttpStatusCode.Unauthorized => GitHubErrorKind.Auth,
            _ when isRateLimited => GitHubErrorKind.RateLimit,
            HttpStatusCode.Forbidden => GitHubErrorKind.Forbidden,
            _ when (int)status >= 500 => GitHubErrorKind.Server,
            _ => GitHubErrorKind.Unknown,
        };

        var message = kind switch
        {
            GitHubErrorKind.Auth => "GitHub 令牌无效或已过期，请在设置中重新配置 Token（需 public_repo 或 read:user 范围）",
            GitHubErrorKind.RateLimit => "GitHub API 触发限流，请稍后再试（通常 1 小时后自动恢复）",
            GitHubErrorKind.Forbidden => "GitHub 拒绝访问，可能 Token 权限不足（需 public_repo 范围）",
            GitHubErrorKind.Server => "GitHub 服务端异常，请稍后重试",
            _ => $"GitHub 请求失败（{(int)status} {status}）",
        };
        return new GitHubApiException(kind, message, status);
    }
}

/// <summary>P1-4 GitHub 同步错误分类，供 UI 给出可操作文案。</summary>
public enum GitHubErrorKind
{
    Unknown,
    /// <summary>401：Token 无效/过期。</summary>
    Auth,
    /// <summary>限流（429 或 403 且 X-RateLimit-Remaining:0）。</summary>
    RateLimit,
    /// <summary>403：权限不足（如 Token 缺少 public_repo 范围）。</summary>
    Forbidden,
    /// <summary>5xx 服务端异常。</summary>
    Server,
}

/// <summary>P1-4 携带分类信息的 GitHub API 异常。</summary>
public sealed class GitHubApiException : Exception
{
    public GitHubErrorKind Kind { get; }
    public System.Net.HttpStatusCode? StatusCode { get; }

    public GitHubApiException(GitHubErrorKind kind, string message,
        System.Net.HttpStatusCode? status = null, Exception? inner = null)
        : base(message, inner)
    {
        Kind = kind;
        StatusCode = status;
    }
}

/// <summary>
/// <c>GET /repos/{owner}/{repo}/issues/{number}</c> 的回模型（片317·P-317）：只留收藏卡要念的
/// 三根腿——标题、状态原文、作者 login（PR 在此端点同样应答，回执里两种长得几乎一样；
/// kind 不从回执猜，以 IssueRef.Kind〔URL 入口〕为准）。
/// </summary>
public sealed class GitHubIssueApiModel
{
    public string Title { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public GitHubUserApiModel? User { get; set; }
}

/// <summary>
/// <c>GET /gists/{id}</c> 的回模型（片345·P-318 第一刀）：只留收藏要念的腿——
/// <c>Id</c> 是正身（缺＝半截不认领），<c>Description</c> 可空＝合法未知（无名 gist 常见，
/// ⛔ 当半截——它不是回执坏了，是这颗 gist 没起名），<c>Owner</c>/<c>UpdatedAt</c> 缺＝诚实空。
/// files 是字典（键是收藏前的原名，值里的 <c>filename</c> 才是现在的名——改名后键值不同，
/// <see cref="GitHubClient.GetGistAsync"/> 念 filename 腿）。<c>user: null</c> 是 gist 回执的
/// 固定怪癖（owner 才是正身），不建模。
/// </summary>
public sealed class GitHubGistApiModel
{
    public string? Id { get; set; }
    public string? Description { get; set; }
    public bool? Public { get; set; }
    public GitHubUserApiModel? Owner { get; set; }
    public Dictionary<string, GitHubGistFileApiModel>? Files { get; set; }
    public string? UpdatedAt { get; set; }
}

/// <summary>gist 回执 <c>files</c> 字典的值（片345·P-318）：本刀只念 <c>filename</c> 一颗。</summary>
public sealed class GitHubGistFileApiModel
{
    public string? Filename { get; set; }
}

/// <summary>
/// <c>GET /repos/{owner}/{repo}/pulls/{number}</c> 的回模型（片319·P-317 第三刀）：本刀只念
/// <c>merged</c> 一颗。<b>nullable bool</b>——缺失＝null＝半截回执不认领（不区分缺失与显式
/// false，会把半截回执读成「没合并」，被拒的假话比不说更糟）。
/// </summary>
public sealed class GitHubPullApiModel
{
    public bool? Merged { get; set; }
}

/// <summary>
/// <c>POST /graphql</c> 的回执信封（片321·P-317 第五刀）：GraphQL 的 404 语义住在 body——
/// <c>errors[].type:"NOT_FOUND"</c>＋<c>data.repository.discussion:null</c>（HTTP 仍是 200）。
/// 字段 camelCase，走 <c>GitHubClient</c> 的 GraphQL 专用 JsonOpts（REST 那套 snake_case ⛔ 复用）。
/// </summary>
public sealed class GitHubGraphQlEnvelopeApiModel
{
    public GitHubGraphQlDataApiModel? Data { get; set; }
    public List<GitHubGraphQlErrorApiModel>? Errors { get; set; }
}

/// <summary>GraphQL 回执 <c>data</c> 那格（片321）：只住 repository 一颗。</summary>
public sealed class GitHubGraphQlDataApiModel
{
    public GitHubGraphQlRepoApiModel? Repository { get; set; }
}

/// <summary>GraphQL 回执 <c>data.repository</c> 那格（片321）：仓库不存在/不可见时是 null。</summary>
public sealed class GitHubGraphQlRepoApiModel
{
    public GitHubGraphQlDiscussionApiModel? Discussion { get; set; }
}

/// <summary>GraphQL <c>errors</c> 数组的一行（片321）：只念 <c>type</c>（NOT_FOUND 证据）——
/// message 是人话，程序判据不用它（文案出路在回执三态，不在这一层）。</summary>
public sealed class GitHubGraphQlErrorApiModel
{
    public string? Type { get; set; }
    public string? Message { get; set; }
}

/// <summary>
/// GraphQL Discussion 的一行（片321·P-317 第五刀）：title/closed/isAnswered/author 四根腿。
/// <c>IsAnswered</c> 可空——null＝还没答案＝<b>合法未知</b>（⛔ 当半截——与 GitHubPullApiModel.Merged
/// 那颗「半截不认领」的 nullable 语义相反，各记各的）；<c>Closed</c> 在 schema 是 <c>Boolean!</c>，
/// 模型仍按可空接——缺失＝半截回执→Unavailable。
/// </summary>
public sealed class GitHubGraphQlDiscussionApiModel
{
    public string Title { get; set; } = string.Empty;
    public bool? Closed { get; set; }
    public bool? IsAnswered { get; set; }
    public GitHubUserApiModel? Author { get; set; }
}

/// <summary>
/// GET /user/starred 返回的 repo 数据模型（仅保留 StarMarkDesktop 关心的字段）。
/// 全部字段均为 snake_case，对应 GitHub API JSON 命名（snake_case）。
/// </summary>
public sealed class GitHubStarApiModel
{
    public long Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Homepage { get; set; }
    public string HtmlUrl { get; set; } = string.Empty;
    public string? Language { get; set; }
    public long StargazersCount { get; set; }
    public bool Archived { get; set; }
    public List<string> Topics { get; set; } = new();
    public string PushedAt { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
    public string? UpdatedAt { get; set; }

    /// <summary>star+json 信封里那颗真 starred_at（P-6A）＝用户点 Star 的时刻。
    /// 不是 repo JSON 自带字段——只在 <see cref="GetStarredPageAsync"/> 解信封时回填；
    /// 消费端是 <c>GitHubSource.MapToItem</c>（「最近 Star」那格排序的真值腿）。</summary>
    public string? StarredAtRaw { get; set; }

    /// <summary>Owner login，仅在 topics 子对象里有用。</summary>
    public GitHubOwnerApiModel? Owner { get; set; }

    /// <summary>是否 fork（⑮卫生体检·P-319）：starred 列表 repo 对象自带的 fork 位，映射层透传进 meta。</summary>
    public bool Fork { get; set; }

    /// <summary>
    /// fork 的上游 repo 对象（⑮卫生体检·P-319）。<b>真机实锤（片327）：starred list API 不内嵌
    /// parent——fork=true 而 parent=null，文档口径与实机不符</b>；片328 起由
    /// <see cref="GitHubSource.FetchAsync"/> 对「fork 且上游缺」的行经 <see cref="GetRepoParentAsync"/>
    /// 补拉（单仓查询带 parent），这条腿只是「payload 万一给了就白拿」的顺手腿。
    /// </summary>
    public GitHubRepoParentApiModel? Parent { get; set; }

    /// <summary>
    /// license 对象（㉛对比研究·P-328 第一刀）：starred 列表 repo 对象自带、此前在映射层被丢——
    /// 对比卡的「选型场景」三根腿（语言/活跃度/license）里唯一没落库的一根。null＝repo 没给
    /// （没 license 或 payload 缺格），由映射层原样透传为 meta 的两根 null 腿。
    /// </summary>
    public GitHubLicenseApiModel? License { get; set; }
}

/// <summary>
/// starred 列表 repo 对象里内嵌的 license 引用（㉛对比研究·P-328 第一刀）：只留显示要用的
/// 三根腿——spdx_id 是显示首选（MIT/Apache-2.0 那类标准标识），name 是 NOASSERTION 时的
/// 退化腿，key 与显示无关不收。GitHub 对无标准 license 的 repo 回 spdx_id="NOASSERTION"。
/// </summary>
public sealed class GitHubLicenseApiModel
{
    public string Key { get; set; } = string.Empty;
    public string SpdxId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// starred 列表 repo 对象里内嵌的上游引用（⑮卫生体检·P-319）：只留全名一根腿——
/// fork 链归并判据只需要「上游叫什么」，star 数那类字段读了也是白读。
/// </summary>
public sealed class GitHubRepoParentApiModel
{
    public string FullName { get; set; } = string.Empty;
}

/// <summary>
/// GET /repos/{owner}/{repo} 的最小形状（片328·⑮ parent 补拉刀）：只解 fork 位与 parent 那一格——
/// 其余字段（star 数、topics…）starred 腿已带，这里读了也是白读。
/// </summary>
public sealed class GitHubRepoDetailApiModel
{
    public bool Fork { get; set; }
    public GitHubRepoParentApiModel? Parent { get; set; }
}

/// <summary>
/// GET /user/starred 在 <c>Accept: application/vnd.github.star+json</c> 下的<b>信封行</b>（P-6A）：
/// starred_at＝用户点 Star 的时刻（真值），repo＝原 repo 模型原样内嵌。
/// 仅 <see cref="GitHubClient.GetStarredPageAsync"/> 内部解包，不外流。
/// </summary>
public sealed class GitHubStarEnvelopeApiModel
{
    public string? StarredAt { get; set; }
    public GitHubStarApiModel? Repo { get; set; }
}

public sealed class GitHubOwnerApiModel
{
    public string Login { get; set; } = string.Empty;
}

public sealed class GitHubUserApiModel
{
    public string Login { get; set; } = string.Empty;
    public string? Name { get; set; }
}

/// <summary>
/// <c>GET /repositories/{id}</c> 的探针回模型（片297·P-309）：只留全名一根腿——探针要答的是
/// 「活没活」「现在叫什么」，star 数那类字段探针读了也是白读。
/// </summary>
public sealed class GitHubRepoProbeApiModel
{
    public string FullName { get; set; } = string.Empty;
}

/// <summary>
/// <c>GET /repositories/{id}/releases/latest</c> 的回模型（片304·P-313）：tag 是变化判据的唯一锚
/// （<c>tag_name</c>），名称与发布时刻只喂日志（<c>published_at</c> 是 GitHub 的 ISO 8601 原文）。
/// </summary>
public sealed class GitHubRepoReleaseApiModel
{
    public string TagName { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? PublishedAt { get; set; }
}
