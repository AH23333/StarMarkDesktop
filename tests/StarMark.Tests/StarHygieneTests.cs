#nullable enable
using System.Collections.Generic;
using System.Linq;
using Xunit;
using StarMark.Abstractions;
using StarMark.Integrations.GitHub;

namespace StarMark.Tests;

/// <summary>
/// ⑮卫生体检（P-319 第一刀）契约钉测：fork/parent 两腿的 meta 往返（<see cref="GitHubStarExtra"/>
/// 唯一入口）＋fork 链归并判据（<see cref="StarHygienePolicy.FindForkMerges"/> 纯函数）。
/// </summary>
public sealed class StarHygieneTests
{
    // ==================== 节 A：fork/parent 两腿过 GitHubStarExtra 唯一入口的往返 ====================

    [Fact]
    public void MetaRoundTrip_ForkAndParentSurvive()
    {
        // 映射层写进 extra_json 的两颗新腿，必须能从唯一读入口原样读回——
        // 读路径（界面刀将来的体检读数）全走 GitHubStarExtra，这里钉的是那条路。
        var item = GitHubSource.MapToItem(new GitHubStarApiModel
        {
            Id = 7,
            FullName = "someone/forked-repo",
            HtmlUrl = "https://github.com/someone/forked-repo",
            Fork = true,
            Parent = new GitHubRepoParentApiModel { FullName = "original/repo" },
        }, Now);
        var meta = GitHubStarExtra.TryRead(item);
        Assert.NotNull(meta);
        Assert.True(meta!.Fork);
        Assert.Equal("original/repo", meta.ParentFullName);
    }

    [Fact]
    public void MetaRoundTrip_ForkWithoutParent_UnknownStaysNull()
    {
        // 数据不足臂的往返：fork=true 而 parent 缺——读回来还是 null，不会变成空串或别的假装值。
        var item = GitHubSource.MapToItem(new GitHubStarApiModel
        {
            Id = 8,
            FullName = "someone/lonely-fork",
            HtmlUrl = "https://github.com/someone/lonely-fork",
            Fork = true,
        }, Now);
        var meta = GitHubStarExtra.TryRead(item);
        Assert.NotNull(meta);
        Assert.True(meta!.Fork);
        Assert.Null(meta.ParentFullName);
    }

    // ==================== 节 B：fork 链归并判据（纯函数） ====================

    private static StarHygieneRow Row(long id, string fullName, bool fork = false, string? parent = null)
        => new(id, fullName, fork, parent);

    private const long Now = 1_700_000_000;

    [Fact]
    public void FindForkMerges_ForkAndUpstreamBothStarred_IsCandidate()
    {
        // ⑮立项句点名的本体：「star 了 fork 又 star 上游」——两颗都在清单里＝一颗归并候选。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "someone/forked", fork: true, parent: "original/upstream"),
            Row(2, "original/upstream"),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(1, finding.ForkItemId);
        Assert.Equal("someone/forked", finding.ForkFullName);
        Assert.Equal(2, finding.UpstreamItemId);
        Assert.Equal("original/upstream", finding.UpstreamFullName);
    }

    [Fact]
    public void FindForkMerges_UpstreamNotStarred_OrphanFork_NoFinding()
    {
        // 上游不在收藏里＝孤 fork：只是收藏了一颗 fork，不是「又 fork 又上游」的卫生问题。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "someone/forked", fork: true, parent: "original/not-starred"),
            Row(2, "other/repo"),
        });
        Assert.Empty(findings);
    }

    [Fact]
    public void FindForkMerges_ForkWithoutParent_UnknownSkipped()
    {
        // 数据不足臂（payload 没给 parent）：按「不知道」跳过——⛔ 假装无上游去报「没问题」，
        // 也不假装有上游去报候选。同清单里一颗真候选照常出（跳过≠吞掉整批）。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "someone/unknown-fork", fork: true, parent: null),
            Row(2, "other/fork", fork: true, parent: "other/origin"),
            Row(3, "other/origin"),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(2, finding.ForkItemId);
        Assert.Equal(3, finding.UpstreamItemId);
    }

    [Fact]
    public void FindForkMerges_NotFork_Ignored()
    {
        // 非 fork 的行（绝大多数）不产生候选，也不吃对照表。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "a/plain"),
            Row(2, "b/plain"),
        });
        Assert.Empty(findings);
    }

    [Fact]
    public void FindForkMerges_MatchIsCaseInsensitive()
    {
        // GitHub 的 owner/repo 名大小写不敏感：parent 引用与清单行大小写不一致也要对上。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "Someone/Forked", fork: true, parent: "ORIGINAL/Upstream"),
            Row(2, "original/upstream"),
        });
        var finding = Assert.Single(findings);
        Assert.Equal(1, finding.ForkItemId);
        Assert.Equal(2, finding.UpstreamItemId);
    }

    [Fact]
    public void FindForkMerges_ThreeLevelChain_TwoFindings()
    {
        // fork 链 A→B→C 三层都在清单：每颗 fork 行独立对照自己的上游，出两颗候选
        // （A 对 B、B 对 C）——链怎么归并（留顶层还是留根）是界面刀与用户的裁决，引擎只报事实。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "a/top", fork: true, parent: "b/middle"),
            Row(2, "b/middle", fork: true, parent: "c/root"),
            Row(3, "c/root"),
        });
        Assert.Equal(2, findings.Count);
        Assert.Contains(findings, f => f.ForkItemId == 1 && f.UpstreamItemId == 2);    // 集合判据——次序不是承诺面
        Assert.Contains(findings, f => f.ForkItemId == 2 && f.UpstreamItemId == 3);
    }

    [Fact]
    public void FindForkMerges_SelfParentGuarded()
    {
        // 坏数据臂：上游全名＝自己的全名（自指）不是候选——「fork 自己」不存在。
        var findings = StarHygienePolicy.FindForkMerges(new[]
        {
            Row(1, "weird/self", fork: true, parent: "weird/self"),
        });
        Assert.Empty(findings);
    }

    [Fact]
    public void FindForkMerges_EmptyRows_NoCrash()
    {
        // 空清单（刚装机/没配 Token）不抛——体检报告不许被「没数据」驱动崩掉。
        Assert.Empty(StarHygienePolicy.FindForkMerges(Enumerable.Empty<StarHygieneRow>()));
    }
}
