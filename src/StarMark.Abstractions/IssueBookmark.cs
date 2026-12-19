#nullable enable
using System;
using System.Globalization;

namespace StarMark.Abstractions;

/// <summary>
/// issue 收藏的种类（片317·P-317 第一刀：㉘ issue 收藏）。
/// <para>
/// <b>口径：以用户贴的 URL 入口为准</b>——<c>/issues/{n}</c> 是 <see cref="Issue"/>、
/// <c>/pull/{n}</c> 是 <see cref="PullRequest"/>，⛔ 用回执猜改判（issues 端点对 PR 也应答，
/// 回执里两种长得几乎一样；用户从哪个门进来就是哪种收藏）。
/// </para>
/// </summary>
public enum IssueBookmarkKind
{
    /// <summary>从 <c>/issues/{n}</c> 进来的收藏。</summary>
    Issue,
    /// <summary>从 <c>/pull/{n}</c> 进来的收藏（含 <c>/pull/{n}/files</c> diff 子视图）。</summary>
    PullRequest,
    /// <summary>从 <c>/discussions/{n}</c> 进来的收藏（片321·P-317 第五刀）。</summary>
    Discussion,
}

/// <summary>
/// <see cref="IssueBookmarkKind"/> 的存库短名（片317·P-317）：issue 收藏表 <c>kind</c> 列存的
/// 两个两字短名。与枚举成员名解耦——改枚举名不动库（枚举成员名不是持久化契约，这两个短名才是）。
/// </summary>
public static class IssueBookmarkKinds
{
    /// <summary><see cref="IssueBookmarkKind.Issue"/> 的存库短名。</summary>
    public const string Issue = "issue";
    /// <summary><see cref="IssueBookmarkKind.PullRequest"/> 的存库短名。</summary>
    public const string PullRequest = "pr";
    /// <summary><see cref="IssueBookmarkKind.Discussion"/> 的存库短名（片321 起）。</summary>
    public const string Discussion = "discussion";

    /// <summary>枚举 → 存库短名（唯一出处：写库与删库的参数绑定都走它，两边各写一遍就会分岔）。</summary>
    public static string ToStorage(IssueBookmarkKind kind)
        => kind == IssueBookmarkKind.PullRequest ? PullRequest
        : kind == IssueBookmarkKind.Discussion ? Discussion
        : Issue;

    /// <summary>存库短名 → 枚举（防御式读：库里冒出别的文本按 <see cref="IssueBookmarkKind.Issue"/> 收——
    /// 读写两侧的唯一出处是 <see cref="ToStorage"/>，别的文本只可能来自手改库，按近亲收好过崩）。</summary>
    public static IssueBookmarkKind FromStorage(string? text)
        => text == PullRequest ? IssueBookmarkKind.PullRequest
        : text == Discussion ? IssueBookmarkKind.Discussion
        : IssueBookmarkKind.Issue;
}

/// <summary>
/// 一颗 issue/PR 的定位四元组（片317·P-317）：owner、repo、门（<see cref="IssueBookmarkKind"/>）、
/// 编号。<see cref="CanonicalUrl"/> 是它的规范形网址——解析成功那一刻就定型（原始粘贴串带
/// 查询串与锚点，存它＝同一颗 issue 十种长相）。
/// </summary>
public readonly record struct IssueRef(
    string Owner,
    string Repo,
    IssueBookmarkKind Kind,
    long Number)
{
    /// <summary>规范形：<c>https://github.com/{owner}/{repo}/{issues|pull|discussions}/{number}</c>。</summary>
    public string CanonicalUrl
        => $"https://github.com/{Owner}/{Repo}/{(Kind == IssueBookmarkKind.PullRequest ? "pull" : Kind == IssueBookmarkKind.Discussion ? "discussions" : "issues")}/{Number}";
}

/// <summary>
/// GitHub issue/PR 网址的解析器（片317·P-317 第一刀・纯函数）。
/// <para>
/// 收 <c>github.com</c>（含 <c>www.</c>）上形如 <c>/{owner}/{repo}/{issues|pull|discussions}/{number}</c> 的
/// 网页地址：查询串与锚点照收（<c>?tab=comments#issuecomment-…</c> 是用户真实会复制的长相）、
/// <c>/pull/{n}/files</c> diff 子视图也认；<c>discussions</c> 片321（第五刀）起收（GraphQL 端点——
/// 与 REST 不同族，客户端那侧 <c>GetDiscussionAsync</c> 单管）；<c>gist.github.com</c>（顶层实体
/// 不挂 repo）仍不收（账本 P-317 余下）。
/// </para>
/// <para>
/// owner/repo 两段过 <see cref="Trending.GitHubRepoId.Normalize"/>——既是安全边界
/// （这两段会被拼进 REST 路径），也是规范形出处（大小写/末尾斜杠收进同一形）。
/// </para>
/// </summary>
public static class IssueUrlParser
{
    /// <summary>
    /// 解析一条 GitHub issue/PR 网址。不是收藏对象（repo 主页、discussion、gist、别的域名、
    /// 编号不是正整数、owner/repo 形状不对、纯文本垃圾）返回 <c>null</c>——调用方拿 null 说
    /// 「这不是一颗 issue 地址」，<b>不猜近亲</b>（把 discussion 网址猜成 issue 收进去，
    /// 用户下次点开是 404）。
    /// </summary>
    public static IssueRef? TryParse(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed)) return null;
        if (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp) return null;
        var host = parsed.Host;
        if (!host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
            && !host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase)) return null;
        if (!parsed.IsDefaultPort) return null;                 // 非默认端口是另一台服务，不是 GitHub 网页

        var parts = new System.Collections.Generic.List<string>();
        foreach (var seg in parsed.Segments)
        {
            var v = seg.Trim('/');
            if (v.Length > 0) parts.Add(v);
        }
        if (parts.Count < 4) return null;                       // /owner/repo/issues/{n} 至少四段

        // 第三段定门：issues → Issue、pull → PullRequest、discussions → Discussion（片321 起收）；
        // 其余（commits/releases/…）不收。
        IssueBookmarkKind kind;
        if (parts[2] == "issues") kind = IssueBookmarkKind.Issue;
        else if (parts[2] == "pull") kind = IssueBookmarkKind.PullRequest;
        else if (parts[2] == "discussions") kind = IssueBookmarkKind.Discussion;
        else return null;
        // 唯一允许的第 5 段是 PR 的 /files diff 子视图；issue/discussion 多段或 files 之后再挂段都不认。
        if (parts.Count > 4 && (kind != IssueBookmarkKind.PullRequest || parts.Count != 5 || parts[4] != "files"))
            return null;

        // 第四段必须是正整数编号（/pull/{n}/files 子视图的第 5 段不拦——diff 页是真实会复制的地址）。
        // 只认纯十进制数字：默认 Integer 样式会吞掉正号（+5→5），把坏地址猜成另一颗 issue。
        if (!long.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number <= 0)
            return null;

        // owner/repo 过 GitHubRepoId.Normalize：安全边界＋规范形（多段路径/异字符/越界长度都不收）。
        var fullName = Trending.GitHubRepoId.Normalize(parts[0] + "/" + parts[1]);
        if (fullName is null) return null;
        var slash = fullName.IndexOf('/');
        return new IssueRef(fullName[..slash], fullName[(slash + 1)..], kind, number);
    }
}

/// <summary>
/// 一条 issue 收藏（片317·P-317）：<c>issue_bookmarks</c> 表的一行——挂在 repo 条目
/// （<see cref="ItemId"/>）上的收藏事实。业务键 (ItemId, Kind, Number)：同一颗条目同一 issue
/// 收一次，重复收藏＝幂等刷新（现况读数刷新、<see cref="CollectedAt"/> 首收那拍不刷）。
/// </summary>
public sealed class IssueBookmark
{
    /// <summary>挂哪颗 repo 条目（items.id）。收藏是 repo 的资料纵深，不是主网格的条目。</summary>
    public long ItemId { get; set; }

    /// <summary>从哪个门收进来的（URL 入口为准，⛔ 用回执猜改判）。</summary>
    public IssueBookmarkKind Kind { get; set; }

    /// <summary>issue/PR 编号（repo 内唯一）。</summary>
    public long Number { get; set; }

    /// <summary>规范形网址（<see cref="IssueRef.CanonicalUrl"/> 定型的那一刻起不变）。</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>收藏那拍 GitHub 应答的标题。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>状态（值域 open/closed/merged/answered）。issue/PR 存 issues 端点原文（open/closed），
    /// PR 追问合并成功后存规范形 <c>merged</c>——片319·pulls 端点 <c>merged:true</c> 的规范形，不是
    /// issues 端点原文；追问没成那拍＝存 issues 端点原值。discussion 存 GraphQL 事实的规范形
    /// （片321 第五刀：<c>closed</c> 布尔→open/closed、<c>isAnswered:true</c>→<c>answered</c>——
    /// 已选定答案比 closed 更具体的结局，同 merged 优先先例）。</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>作者 login；GitHub 没给（或给了空的）＝<c>null</c>＝诚实空。</summary>
    public string? Author { get; set; }

    /// <summary>首收那拍的 Unix 秒（首见语义同 StarFirstSeen「写一次永不改」——重复收藏刷新现况、不刷身世）。</summary>
    public long CollectedAt { get; set; }
}

/// <summary>
/// 单颗 issue 查询的三态结果（片317·P-317 第一刀：㉘ issue 收藏·引擎刀）。
/// <see cref="NotFound"/> 与 <see cref="Unavailable"/> 是两回事：<b>404 是合法答案</b>
/// （贴错了编号、issue/仓库不存在或不可见——事实成立，值得对用户说「没有这颗」）；
/// <see cref="Unavailable"/>（403/429/5xx/网络异常/未配 Token/半截回执）＝「这次说不清」——
/// <b>不收藏</b>，把「没问成」当「问过没有」收藏进去，用户拿到的是一条打不开的假收藏。
/// </summary>
public enum IssueApiStatus
{
    /// <summary>200且回执齐全：带回标题/状态/作者，可以收藏。</summary>
    Ok,
    /// <summary>404：这颗 issue 不存在（编号贴错、已删、仓库不可见）。</summary>
    NotFound,
    /// <summary>其余（403/429/5xx/网络异常/未配 Token/200 但半截或坏回执）：本轮不认领，不收藏。</summary>
    Unavailable,
}

/// <summary>
/// 一次单颗 issue 查询的回执（片317·P-317）。只有 <see cref="IssueApiStatus.Ok"/> 时三根腿
/// 非空；半截回执一律按 <see cref="IssueApiStatus.Unavailable"/> 收（口径同 release 查询的
/// tag 缺失守卫——拿半截当「问到了」比不问更糟）。
/// </summary>
public readonly record struct IssueApiResult(
    IssueApiStatus Status,
    string? Title,
    string? State,
    string? Author);

/// <summary>
/// 一次 PR merged 追问的回执（片319·P-317 第三刀）：closed 的 PR「合并关的还是被拒关的」
/// issues 端点不说（只答 closed），pulls 端点补问。复用 <see cref="IssueApiStatus"/> 三态
/// （404 合法答案・半截/坏回执不认领）；<see cref="Merged"/> 只在 Ok 时有意义。
/// </summary>
public readonly record struct PullMergeApiResult(
    IssueApiStatus Status,
    bool Merged);
