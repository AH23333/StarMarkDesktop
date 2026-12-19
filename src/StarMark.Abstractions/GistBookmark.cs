#nullable enable
using System;
using System.Collections.Generic;

namespace StarMark.Abstractions;

/// <summary>
/// 一颗 gist 的定位（片345·P-318 第一刀：gist 收藏·引擎刀）。
/// <para>
/// 只有 <see cref="GistId"/> 一根腿：gist 是<b>顶层实体</b>（无 repo 宿主可挂、编号是
/// 十六进制 hash 不是数字、URL 域是 gist.github.com——P-317 挂靠模型三处不成立的那三处），
/// hash 就是它的全部身份。<see cref="GistUrlParser"/> 收下的 user 段被消费掉丢弃——
/// 用户会改名、user 段会贴错，owner 正身以 GitHub 回执为准（<c>owner.login</c>），
/// 把 user 段当身份存它＝收藏跟着改名走丢了。
/// </para>
/// </summary>
public readonly record struct GistRef(string GistId);

/// <summary>
/// gist.github.com 网址的解析器（片345·P-318 第一刀・纯函数）。
/// <para>
/// 收 <c>gist.github.com</c>（含 <c>www.</c>・大写 host）上形如 <c>/{hash}</c> 与
/// <c>/{user}/{hash}</c> 的地址：查询串与锚点照收、末尾斜杠照收——同一颗 gist 的几种
/// 真实长相收进同一个 <see cref="GistRef"/>（user 段丢弃，hash 才是身份）。
/// hash 是十六进制串（实测 octocat 的老 gist 是 20 位——账本「32 位新格式／8 位旧短链」
/// 口径按实探修正放宽：8–40 位十六进制都收，反正 404 同 arm 兜底）。
/// </para>
/// <para>
/// 拒绝族：github.com（repo 宇宙・IssueUrlParser 的地盘）、hash 非 hex、hash 太短
/// （&lt;8 位）、纯 user 无 hash、别的域名、纯文本垃圾——一律 null，不猜近亲。
/// </para>
/// </summary>
public static class GistUrlParser
{
    /// <summary>
    /// 解析一条 gist 网址。不是 gist 地址返回 <c>null</c>——调用方拿 null 说
    /// 「这不是一颗 gist 地址」，<b>不猜近亲</b>。
    /// </summary>
    public static GistRef? TryParse(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed)) return null;
        if (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp) return null;
        var host = parsed.Host;
        if (!host.Equals("gist.github.com", StringComparison.OrdinalIgnoreCase)
            && !host.Equals("www.gist.github.com", StringComparison.OrdinalIgnoreCase)) return null;
        if (!parsed.IsDefaultPort) return null;              // 非默认端口是另一台服务，不是 gist 网页
        if (parsed.AbsolutePath.Contains("//")) return null; // 空路径段不能被 Trim 折掉后冒充 /{hash} 或 /{user}/{hash}

        var parts = new List<string>();
        foreach (var seg in parsed.Segments)
        {
            var v = seg.Trim('/');
            if (v.Length > 0) parts.Add(v);
        }
        if (parts.Count is < 1 or > 2) return null;          // /{hash} 或 /{user}/{hash}，多一段都不是 gist 面

        var hash = parts[^1];
        if (hash.Length is < 8 or > 40) return null;         // 8–40 位（实测 20；太短容易误收别的路径段）
        foreach (var c in hash)
            if (!Uri.IsHexDigit(c)) return null;             // 非十六进制＝不是 gist hash

        return new GistRef(hash.ToLowerInvariant());         // 规范小写（GitHub hash 本就小写，大写粘贴串收进同一形）
    }
}

/// <summary>
/// 单颗 gist 查询的三态（片345·P-318 第一刀）。口径同 <see cref="IssueApiStatus"/>：
/// <see cref="NotFound"/>（404）是合法答案——贴错 hash、gist 已删、**别人的 secret gist**
/// （只有 owner 带凭证可见，别人的 secret 链接回 404，与「不存在」同 arm——调用方分不清
/// 也不需要分清，都是「这里没有这颗」）；<see cref="Unavailable"/>（403/429/5xx/网络异常/
/// 未配 Token/坏 JSON/半截回执）＝「这次说不清」——<b>不收藏</b>。
/// </summary>
public enum GistApiStatus
{
    /// <summary>200 且回执有 id（正身腿在）：带回现况读数，可以收藏。</summary>
    Ok,
    /// <summary>404：这颗 gist 不存在（贴错/已删/secret 不可见）。</summary>
    NotFound,
    /// <summary>其余（403/429/5xx/网络异常/未配 Token/坏 JSON/200 但缺 id）：本轮不认领，不收藏。</summary>
    Unavailable,
}

/// <summary>
/// 一次单颗 gist 查询的回执（片345·P-318）。只有 <see cref="GistApiStatus.Ok"/> 时各腿有意义。
/// <para>
/// <see cref="Description"/> 可空＝<b>合法未知</b>（无名 gist 常见——GitHub 文档明说 description
/// 可空，⛔ 当半截回执：它不是回执坏了，是这颗 gist 没起名，清单念「（无名）」）。
/// <see cref="Owner"/> 可空＝诚实空（owner 缺＝null，⛔ 假名填充）。
/// </para>
/// </summary>
public readonly record struct GistApiResult(
    GistApiStatus Status,
    string? Description,
    string? Owner,
    bool IsPublic,
    IReadOnlyList<string> FileNames,
    long? UpdatedAtUnix)
{
    /// <summary>非 Ok 的速造（各腿空——三态语义里「问失败」没有现况读数）。</summary>
    public static GistApiResult Failed(GistApiStatus status)
        => new(status, null, null, false, Array.Empty<string>(), null);
}

/// <summary>
/// 一条 gist 收藏（片345·P-318）：<c>gist_bookmarks</c> 表的一行。
/// 业务键 <see cref="GistId"/> 单列唯一（顶层实体——hash 就是全部身份，同一颗收一次，
/// 重复收藏＝幂等刷新现况、<see cref="CollectedAt"/> 首收那拍不刷）。
/// <para>收藏住独立表而非 items（star 仓库宇宙）：gist 塞进 items 会污染分型/巡检/体检的
/// 作用域——它们都按「在册 star 行」说话。无 repo 挂靠也就无孤儿可扫（无 item_id 外键关系）。</para>
/// </summary>
public sealed class GistBookmark
{
    /// <summary>gist 的十六进制 hash（GitHub 回执的 id 正身・规范小写）。</summary>
    public string GistId { get; set; } = string.Empty;

    /// <summary>规范形网址 <c>https://gist.github.com/{hash}</c>（hash 永久标识——owner 改名不受牵连）。</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>收藏那拍 GitHub 应答的描述；null＝无名 gist（诚实空，清单念「（无名）」）。</summary>
    public string? Description { get; set; }

    /// <summary>owner login；null＝诚实空。</summary>
    public string? Owner { get; set; }

    /// <summary>公开与否（secret gist 收藏的是自己那颗——回执 public:false）。</summary>
    public bool IsPublic { get; set; } = true;

    /// <summary>文件名集合（清单念「哪些文件」的读数；坏 JSON 读回＝空集合防御式收）。</summary>
    public List<string> FileNames { get; set; } = new();

    /// <summary>GitHub 的 updated_at（Unix 秒・现况读数）；null＝回执没给（诚实空）。</summary>
    public long? UpdatedAtUnix { get; set; }

    /// <summary>首收那拍的 Unix 秒（首见语义同 issue 收藏「写一次永不改」）。</summary>
    public long CollectedAt { get; set; }
}
