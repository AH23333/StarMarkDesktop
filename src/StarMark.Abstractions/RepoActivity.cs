#nullable enable

namespace StarMark.Abstractions;

/// <summary>
/// 已 star 仓库的活跃度分档（片307·P-314 第一刀：②活跃度画像·分型纯函数）。
/// <para>档位按「最近一次 push 距今多久」分，<see cref="Archived"/> 与 <see cref="Zombie"/> 是两颗
/// 特殊档盖在窗格档之上——枚举只许追加、⛔ 改名重排（口径同 <see cref="ActivityKind"/>）。</para>
/// </summary>
public enum RepoActivity
{
    /// <summary>数据不足（PushedAt 缺/坏）——不知道≠新鲜，⛔ 假装。</summary>
    Unknown,
    /// <summary>最近 90 天内 push 过。</summary>
    Active,
    /// <summary>最近 365 天内 push 过（90 天窗之外）。</summary>
    Slowing,
    /// <summary>超过一年没 push（还活着但很久没动）。</summary>
    Dormant,
    /// <summary>star 之后零 push（宽限 7 天）：star 那一刻它就已经是这个样子——「僵尸候选」。</summary>
    Zombie,
    /// <summary>已归档（archived 盖一切窗格档——归档是仓库主人给的最后答案）。</summary>
    Archived,
}

/// <summary>
/// 活跃度画像的分型器（片307·P-314 第一刀）：纯函数、零 IO 零 API——输入全是同步/巡检已经落下的
/// 元数据（<see cref="GitHubStarMeta.PushedAt"/>・<see cref="GitHubStarMeta.Archived"/>・
/// <see cref="GitHubStarMeta.StarredAt"/>・最近一次 release 的发布时刻〔第四刀：读路径联读
/// star_release_baselines，见 <see cref="Item.LatestReleaseAt"/>〕），画像<b>现算不落库</b>
/// （每次同步 upsert 都会刷新这些信号，存一档派生值反而会 stale——与基线表不同：那是「变化判据」要锚，这是「读数」要鲜）。
/// <para>窗格阈值与僵尸宽限都是这里的<b>唯一出处</b>（常量公开：界面文案/过滤卡将来直接引用）。</para>
/// </summary>
public static class RepoActivityProfile
{
    /// <summary>活跃窗：最近这么多天内 push 过＝<see cref="RepoActivity.Active"/>（GitHub 项目的常见迭代节奏）。</summary>
    public const int ActiveWindowDays = 90;

    /// <summary>放缓窗：一年内 push 过＝<see cref="RepoActivity.Slowing"/>，之外＝<see cref="RepoActivity.Dormant"/>。</summary>
    public const int SlowingWindowDays = 365;

    /// <summary>
    /// 僵尸宽限：<c>pushed_at ≤ starred_at + 这么多天</c> 才判 <see cref="RepoActivity.Zombie"/>——
    /// 星和 push 同日的那颗（当天刚 star 完它就有动静）不是僵尸，是时序撞车。
    /// </summary>
    public const int ZombieGraceDays = 7;

    private const long SecondsPerDay = 86_400;

    /// <summary>
    /// 分一档。<c>now</c> 是「现在」的 Unix 秒（调用方传，测试好钉边界）；
    /// <c>archived</c> 盖一切（归档仓库哪怕上周还 push 过也是 <see cref="RepoActivity.Archived"/>——
    /// push 可能是删库前的清尾）；<c>pushedAt</c> 缺＝<see cref="RepoActivity.Unknown"/>（⛔ 假装新鲜）。
    /// <para><c>latestReleaseAt</c>（第四刀）：最近一次 release 的发布时刻（Unix 秒，缺＝没查过/没发过）。
    /// 唯一语义是<b>僵尸臂例外</b>——star 之后发过 release＝仓主人回来动过（发版是「动静」），
    /// 「star 后零动静」被证伪，跳过僵尸档走窗格档。窗格档仍按 <c>pushedAt</c>：档的句子说的是 push
    /// （「最近 90 天内 push 过」），拿 release 龄托底会让档文字撒谎。</para>
    /// </summary>
    public static RepoActivity Classify(bool archived, long? pushedAt, long? starredAt, long now, long? latestReleaseAt = null)
    {
        if (archived) return RepoActivity.Archived;
        if (pushedAt is null) return RepoActivity.Unknown;

        // 僵尸候选：star 之后零 push（宽限之内不算——同日 push 是时序撞车不是僵尸）。
        // starredAt 缺（老行没存上）时跳过这档、走窗格档：零 push 判据没有锚点，不猜；
        // starredAt 在「未来」（坏数据——真 star 不可能晚于现在）同样跳过：未来锚几乎把任意
        // pushed_at 都盖进宽限窗，会把「还在动」的仓整批误判成僵尸——坏锚点不许下重结论
        // （深度测试探针：未来锚 30 天・pushed 200 天前的那例，修前误判 Zombie・修后走窗格档）。
        // 例外（第四刀）：star 之后发过 release（starred &lt; published ≤ now）→ 不是僵尸——发版是
        // 仓主人回来看过的动静，「star 后零动静」这句被证伪。published 在「未来」不信（坏数据不
        // 驱动重结论——把僵尸改成非僵尸也是重结论，与未来锚护栏同一铁律）；缺/没查过（null）＝
        // 没有证据＝不救（不知道≠发生过——「查过且没有」与「还没查」都归 null，后者下轮巡检自补）。
        if (starredAt is long starred && starred <= now
            && pushedAt.Value <= starred + ZombieGraceDays * SecondsPerDay
            && !(latestReleaseAt is long released && starred < released && released <= now))
            return RepoActivity.Zombie;

        var age = (decimal)now - pushedAt.Value;
        if (age <= ActiveWindowDays * SecondsPerDay) return RepoActivity.Active;
        if (age <= SlowingWindowDays * SecondsPerDay) return RepoActivity.Slowing;
        return RepoActivity.Dormant;
    }

    /// <summary>从一条条目的 star 元信息分档（<see cref="GitHubStarExtra.TryRead"/> 的直读面）——坏/缺 JSON 回 <see cref="RepoActivity.Unknown"/>。
    /// release 信号取 <see cref="Item.LatestReleaseAt"/>（渲染 SELECT 第 20 列联读 star_release_baselines，缺＝无信号）。</summary>
    public static RepoActivity Classify(Item? item, long now)
    {
        var meta = GitHubStarExtra.TryRead(item);
        if (meta is null) return RepoActivity.Unknown;
        return Classify(meta.Archived, meta.PushedAt, meta.StarredAt, now, item?.LatestReleaseAt);
    }
}
