#nullable enable
using Xunit;
using StarMark.Abstractions;
using StarMark.Integrations.GitHub;

namespace StarMark.Tests;

/// <summary>
/// 片307·P-314 第一刀（②活跃度画像·分型纯函数）的行为钉测：
/// 窗格阈值边界（90/365 天）、归档盖一切、僵尸候选（star 后零 push・7 天宽限）、
/// 数据不足＝Unknown（⛔ 假装新鲜），与映射层「pushed_at 落进 meta」的契约。
/// 纯函数不触网：now 由调用方传，边界好钉。
/// </summary>
public sealed class RepoActivityProfileTests
{
    private const long Day = 86_400;

    // ────────── 窗格档：阈值边界逐秒钉 ──────────

    [Fact]
    public void ActiveWindow_BoundaryIsInclusive()
    {
        var now = 1_700_000_000L;
        long pushed = now - RepoActivityProfile.ActiveWindowDays * Day;
        Assert.Equal(RepoActivity.Active, RepoActivityProfile.Classify(false, pushed, null, now));
        // 出窗一秒＝放缓
        Assert.Equal(RepoActivity.Slowing,
            RepoActivityProfile.Classify(false, pushed - 1, null, now));
    }

    [Fact]
    public void SlowingWindow_BoundaryIsInclusive()
    {
        var now = 1_700_000_000L;
        long pushed = now - RepoActivityProfile.SlowingWindowDays * Day;
        Assert.Equal(RepoActivity.Slowing, RepoActivityProfile.Classify(false, pushed, null, now));
        // 一年之外一秒＝沉寂
        Assert.Equal(RepoActivity.Dormant,
            RepoActivityProfile.Classify(false, pushed - 1, null, now));
    }

    // ────────── 特殊档：归档盖一切、僵尸要锚点 ──────────

    [Fact]
    public void Archived_OverridesEverything_EvenFreshPush()
    {
        var now = 1_700_000_000L;
        // 归档仓库哪怕昨天还 push 过（删库前清尾）也是归档档——仓库主人给的最后答案。
        Assert.Equal(RepoActivity.Archived,
            RepoActivityProfile.Classify(true, now - Day, null, now));
    }

    [Fact]
    public void Zombie_IsNoPushSinceStar_WithGrace()
    {
        var starred = 1_600_000_000L;
        var now = starred + 400 * Day;   // star 了 400 天，仓库从没再动
        // 最后一次 push 落在 star 后宽限内（同日/同周 push 是时序撞车不是僵尸）
        long pushedInGrace = starred + RepoActivityProfile.ZombieGraceDays * Day;
        Assert.Equal(RepoActivity.Zombie,
            RepoActivityProfile.Classify(false, pushedInGrace, starred, now));
        // 宽限之外一秒：star 之后它真的动过——走窗格档（pushed 距今 400−7＝393 天＞一年＝沉寂）
        Assert.Equal(RepoActivity.Dormant,
            RepoActivityProfile.Classify(false, pushedInGrace + 1, starred, now));
        // star 之前 push 的也算僵尸：star 那一刻它就已经是这个样子
        Assert.Equal(RepoActivity.Zombie,
            RepoActivityProfile.Classify(false, starred - 30 * Day, starred, now));
    }

    [Fact]
    public void Zombie_NeedsStarAnchor_WithoutItFallsToWindow()
    {
        var now = 1_700_000_000L;
        long pushed = now - 200 * Day;
        // starredAt 缺（老行没存上）：零 push 判据没有锚点，不猜——走窗格档（放缓）。
        Assert.Equal(RepoActivity.Slowing,
            RepoActivityProfile.Classify(false, pushed, null, now));
    }

    // ────────── 数据不足＝Unknown，⛔ 假装新鲜 ──────────

    [Fact]
    public void MissingPushedAt_IsUnknown_NotFakedFresh()
    {
        var now = 1_700_000_000L;
        Assert.Equal(RepoActivity.Unknown, RepoActivityProfile.Classify(false, null, null, now));
        // 老行（本刀之前落的 extra_json 没有 PushedAt 字段）反序列化出来是 null——同样 Unknown。
        Assert.Equal(RepoActivity.Unknown, RepoActivityProfile.Classify(null, now));
        // 坏 JSON 一样安静地回 Unknown（GitHubStarExtra.TryRead 不抛）。
        Assert.Equal(RepoActivity.Unknown, RepoActivityProfile.Classify(new Item
        {
            Type = ItemType.GitHubStar,
            ExtraJson = "{ 坏的",
        }, now));
    }

    // ────────── 映射契约：pushed_at 落进 meta，缺/坏回 null ──────────

    [Fact]
    public void MapToItem_CarriesPushedAtIntoMeta()
    {
        var item = GitHubSource.MapToItem(new GitHubStarApiModel
        {
            Id = 4242,
            FullName = "octocat/Hello-World",
            PushedAt = "2026-11-01T00:00:00Z",
            CreatedAt = "2011-01-26T19:01:12Z",
            HtmlUrl = "https://github.com/octocat/Hello-World",
        }, 1_700_000_000);
        var meta = GitHubStarExtra.TryRead(item);
        Assert.NotNull(meta);
        // 同一串 ISO 经同一把解析路——期望值不手算（解析路径本身就是被测契约的一部分）
        Assert.Equal(System.DateTimeOffset.Parse("2026-11-01T00:00:00Z").ToUnixTimeSeconds(), meta!.PushedAt);
    }

    [Fact]
    public void MapToItem_MissingPushedAt_LeavesMetaNull_NotNow()
    {
        // 缺 pushed_at 的行：meta.PushedAt 留 null（画像走 Unknown）——⛔ 借 now 填充假装新鲜
        var item = GitHubSource.MapToItem(new GitHubStarApiModel
        {
            Id = 4242,
            FullName = "octocat/Hello-World",
            PushedAt = "",
            CreatedAt = "2011-01-26T19:01:12Z",
            HtmlUrl = "https://github.com/octocat/Hello-World",
        }, 1_700_000_000);
        var meta = GitHubStarExtra.TryRead(item);
        Assert.NotNull(meta);
        Assert.Null(meta!.PushedAt);
    }

    // ────────── 深度测试（片308 前夜）：时钟偏斜与极端值不炸、坏锚点不信 ──────────

    [Fact]
    public void ClockSkew_AndExtremeValues_AreSafeAndPinned()
    {
        var now = 1_700_000_000L;
        // 本地钟慢/GitHub 钟快：pushed_at 在「现在」之后——age 为负，落活跃档（刚 push 过的极端形态），不炸
        Assert.Equal(RepoActivity.Active,
            RepoActivityProfile.Classify(false, now + 10 * Day, null, now));
        // 史前垃圾值（pre-epoch 负数）：age 天文数字——沉寂档收编，不炸不溢出
        Assert.Equal(RepoActivity.Dormant,
            RepoActivityProfile.Classify(false, -100, null, now));
        // long 上限量级的垃圾值一样安静（负 age＝活跃档收编）
        Assert.Equal(RepoActivity.Active,
            RepoActivityProfile.Classify(false, long.MaxValue / 2, null, now));
    }

    [Fact]
    public void Zombie_AtExactStarSecond_StillZombie()
    {
        var starred = 1_600_000_000L;
        var now = starred + 400 * Day;
        // push 与 star 同秒：宽限的左边界（≤ 含等号）——star 那一刻它就是这个样子
        Assert.Equal(RepoActivity.Zombie,
            RepoActivityProfile.Classify(false, starred, starred, now));
    }

    [Fact]
    public void Zombie_WithFutureStarAnchor_IsNotTrusted()
    {
        var now = 1_700_000_000L;
        var starred = now + 30 * Day;   // star 时刻在「未来」＝坏数据（真 star 不可能未来）
        long pushed = now - 200 * Day;
        // 坏锚点不许驱动僵尸判据：pushed ≤ starred+宽限 对未来锚几乎恒真，会把它误判成僵尸——
        // 锚不可信时走窗格档（pushed 距今 200 天＝放缓），⛔ 拿坏数据下「僵尸」这种重结论
        Assert.Equal(RepoActivity.Slowing,
            RepoActivityProfile.Classify(false, pushed, starred, now));
    }

    [Fact]
    public void Classify_NonStarItem_IsUnknown_EvenWithExtraJson()
    {
        // 非星条目（哪怕带 extra_json）：TryRead 只认 GitHubStar——画像口径只对星
        Assert.Equal(RepoActivity.Unknown, RepoActivityProfile.Classify(new Item
        {
            Type = ItemType.Todo,
            Source = ItemSources.Local,
            ExtraJson = """{"PushedAt":1793516800,"StarredAt":1600000000}""",
        }, 1_700_000_000));
    }

    // ────────── 第四刀（片311）：release 信号＝僵尸臂例外，窗格档不托底 ──────────

    [Fact]
    public void Zombie_ReleaseAfterStar_DisprovesZombie_FallsToWindow()
    {
        var starred = 1_600_000_000L;
        var now = starred + 400 * Day;
        long pushed = starred - 30 * Day;   // star 前最后 push＝僵尸候选
        // star 之后 300 天主人挂牌发了个 v1.0（代码没动）——发版是「动静」，僵尸判据被证伪
        long released = starred + 300 * Day;
        Assert.Equal(RepoActivity.Zombie,
            RepoActivityProfile.Classify(false, pushed, starred, now));                        // 无信号照判
        Assert.Equal(RepoActivity.Dormant,                                                    // 救回＝窗格档
            RepoActivityProfile.Classify(false, pushed, starred, now, released));
        // 窗格档仍按 pushedAt、release 龄不托底：released 就在 30 天前，档也不说「活跃」——
        // 档的句子说的是 push（「最近 90 天内 push 过」为假），拿 release 抬档会让档文字撒谎
        Assert.Equal(RepoActivity.Dormant,
            RepoActivityProfile.Classify(false, pushed, starred, now, now - 30 * Day));
        // 例外救不回归档：release 昨天刚发、仓库今天归档了——归档盖一切
        Assert.Equal(RepoActivity.Archived,
            RepoActivityProfile.Classify(true, pushed, starred, now, now - Day));
    }

    [Fact]
    public void Zombie_ReleaseBeforeStarOrAtStarSecond_DoesNotDisprove()
    {
        var starred = 1_600_000_000L;
        var now = starred + 400 * Day;
        long pushed = starred - 30 * Day;
        // release 在 star 之前＝star 那一刻它就已经是这个样子，照判僵尸
        Assert.Equal(RepoActivity.Zombie,
            RepoActivityProfile.Classify(false, pushed, starred, now, starred - Day));
        // release 与 star 同秒＝时序撞车（同僵尸宽限的左边界口径），不构成「star 后的动静」
        Assert.Equal(RepoActivity.Zombie,
            RepoActivityProfile.Classify(false, pushed, starred, now, starred));
        // 一秒之后才算「star 后发过」——例外的左边界是严格大于
        Assert.Equal(RepoActivity.Dormant,
            RepoActivityProfile.Classify(false, pushed, starred, now, starred + 1));
    }

    [Fact]
    public void Zombie_FutureOrMissingReleaseSignal_IsNotTrusted()
    {
        var starred = 1_600_000_000L;
        var now = starred + 400 * Day;
        long pushed = starred - 30 * Day;
        // published 在「未来」＝坏数据：把僵尸改成非僵尸也是重结论，坏锚不驱动（未来锚护栏同一铁律）
        Assert.Equal(RepoActivity.Zombie,
            RepoActivityProfile.Classify(false, pushed, starred, now, now + 30 * Day));
        // 缺信号（没查过/没发过/坏行都归 null）＝没有证据＝不救：不知道≠发生过
        Assert.Equal(RepoActivity.Zombie,
            RepoActivityProfile.Classify(false, pushed, starred, now, null));
    }

    [Fact]
    public void Classify_ItemFace_CarriesLatestReleaseAt()
    {
        var starred = 1_600_000_000L;
        var now = starred + 400 * Day;
        long pushed = starred - 30 * Day;
        long released = starred + 300 * Day;
        // Item 直读面带上第 20 列联读的 release 信号：卡小签与直方图都走这一条
        var item = new Item
        {
            Type = ItemType.GitHubStar,
            ExtraJson = $$"""{"PushedAt":{{pushed}},"StarredAt":{{starred}}}""",
            LatestReleaseAt = released,
        };
        Assert.Equal(RepoActivity.Dormant, RepoActivityProfile.Classify(item, now));
        // 信号缺省（Item 上没有）＝照旧僵尸——防御式读落 null 的那条路
        item.LatestReleaseAt = null;
        Assert.Equal(RepoActivity.Zombie, RepoActivityProfile.Classify(item, now));
    }

    [Fact]
    public void ExtremeNegativePushedAt_DoesNotWrapIntoActive()
    {
        var now = 1_700_000_000L;
        // long.MinValue 附近做 long 减法会回绕成负 age，旧码把最老的垃圾值误判 Active（与 -100 落 Dormant 自相矛盾）
        Assert.Equal(RepoActivity.Dormant,
            RepoActivityProfile.Classify(false, long.MinValue, null, now));
        Assert.Equal(RepoActivity.Dormant,
            RepoActivityProfile.Classify(false, long.MinValue + Day, null, now));
    }
}
