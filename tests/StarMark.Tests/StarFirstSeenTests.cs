#nullable enable
using System;
using System.Linq;
using Xunit;
using StarMark.Abstractions;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

// ────────── 片312·P-314 第五刀：star 首见快照（④「star 时刻快照对比」信号的存储刀） ──────────
// 锚＝StarMark 首见那拍的 stargazers 数（真实 star 时刻的历史 GitHub 不给）；
// 写一次永不改（冲突臂整写 extra_json 也带过，语义同 synced_at 不刷 P-34B）。
// 行为台架（真库 upsert 首轮/重拉/回填/非星行）在 ItemRepositoryTests；这里钉 Ensure 纯函数与接线面。

public sealed class StarFirstSeenTests
{
    private const long Now = 1_800_000_000;

    [Fact]
    public void Ensure_NewRowWithStars_WritesAnchor()
    {
        // 新行首见：旧串没有（null＝库里还没这行），本轮拿到 stars → 落锚（数＋拍成对）
        var result = StarFirstSeen.Ensure(@"{""FullName"":""o/r"",""Stars"":100}", null, 100, Now);
        Assert.NotNull(result);
        Assert.Contains(@"""FirstSeenStars"":100", result);
        Assert.Contains($@"""FirstSeenAt"":{Now}", result);
    }

    [Fact]
    public void Ensure_ExistingAnchor_CarriedVerbatimEvenWhenStarsMoved()
    {
        // 写一次永不改：旧串里的锚照搬，本轮现值涨到 150 也不动锚
        var oldJson = @"{""FirstSeenStars"":100,""FirstSeenAt"":1770000000}";
        var newJson = @"{""FullName"":""o/r"",""Stars"":150}";
        var result = StarFirstSeen.Ensure(newJson, oldJson, 150, Now);
        Assert.NotNull(result);
        Assert.Contains(@"""FirstSeenStars"":100", result);
        Assert.Contains(@"""FirstSeenAt"":1770000000", result);
        Assert.DoesNotContain("150", result!.Replace(@"""Stars"":150", string.Empty));
    }

    [Fact]
    public void Ensure_NoAnchorAndNoStars_Deferred()
    {
        // payload 没给 stars 且无旧锚：本轮不落（原样返回），下轮再试
        var newJson = @"{""FullName"":""o/r"",""Stars"":0}";
        var result = StarFirstSeen.Ensure(newJson, null, null, Now);
        Assert.Equal(newJson, result);
    }

    [Fact]
    public void Ensure_OldRowWithoutAnchor_BackfillsCurrentStars()
    {
        // 存量老行（本功能上线前的形状）：extra_json 里没有快照字段 → 回填现值，锚拍＝回填那拍
        var oldJson = @"{""FullName"":""o/r"",""Stars"":120}";
        var newJson = @"{""FullName"":""o/r"",""Stars"":120}";
        var result = StarFirstSeen.Ensure(newJson, oldJson, 120, Now);
        Assert.NotNull(result);
        Assert.Contains(@"""FirstSeenStars"":120", result);
        Assert.Contains($@"""FirstSeenAt"":{Now}", result);
    }

    [Fact]
    public void Ensure_BadOldJson_TreatedAsNoAnchor()
    {
        // 坏旧串＝当没锚（照常落新锚），⛔ 抛——这在上万行的同步循环里
        var result = StarFirstSeen.Ensure(@"{""Stars"":90}", "{not json", 90, Now);
        Assert.NotNull(result);
        Assert.Contains(@"""FirstSeenStars"":90", result);
    }

    [Fact]
    public void Ensure_BadNewJson_ReturnedAsIs()
    {
        // 坏新串不硬塞：原样返回，让这一轮同步自己去找原因
        const string bad = "{broken";
        Assert.Equal(bad, StarFirstSeen.Ensure(bad, @"{""FirstSeenStars"":100,""FirstSeenAt"":1770000000}", 100, Now));
    }

    [Fact]
    public void Ensure_NullOrEmptyNewJson_AnchorStillLands()
    {
        // star 行理应带完整 meta，但构造方漏给时也 ⛔ 连带丢锚：空＝起一颗只装快照的对象
        var carried = StarFirstSeen.Ensure(null, @"{""FirstSeenStars"":1,""FirstSeenAt"":1}", null, Now);
        Assert.NotNull(carried);
        Assert.Contains(@"""FirstSeenStars"":1", carried);
        Assert.Contains(@"""FirstSeenAt"":1", carried);

        var fresh = StarFirstSeen.Ensure(string.Empty, null, 5, Now);
        Assert.NotNull(fresh);
        Assert.Contains(@"""FirstSeenStars"":5", fresh);
        Assert.Contains($@"""FirstSeenAt"":{Now}", fresh);
    }

    // ────────── 接线面（源门） ──────────

    [Fact]
    public void Wiring_OnlyWriterIsSyncUpsert()
    {
        // 快照的唯一写入者＝同步 upsert（ItemRepository.UpsertOne）：全库手写源码里
        // StarFirstSeen.Ensure 只许有一个调用点。挪去别处（映射层/巡检器）＝多口径漂移的入口。
        var src = ReadRepoUnder("src");
        var calls = src.Where(f => Code(f.Text).Contains("StarFirstSeen.Ensure(")).ToList();
        var call = Assert.Single(calls);
        Assert.Equal("src/StarMark.Data/ItemRepository.cs", call.RelativePath);
    }

    [Fact]
    public void Wiring_MapperNeverSetsSnapshot()
    {
        // 映射层 ⛔ 落快照：它不知道旧行里有没有锚，落了＝每轮重拉把锚冲成现值（永不改作废）
        var mapper = Code(ReadRepoFile("src/StarMark.Integrations/GitHub/GitHubSource.cs"));
        Assert.DoesNotContain("FirstSeenStars", mapper);
        Assert.DoesNotContain("FirstSeenAt", mapper);
    }

    // ────────── 片313·P-314 第六刀：快照对比读数（DescribeDelta＝判据与句子的唯一出处） ──────────

    [Fact]
    public void DescribeDelta_Risen_SaysPlusAndBothEnds()
    {
        // 涨了才有故事：首见 100 → 现在 234，念「+134」并两端都给（tooltip 要自含）
        var msg = StarFirstSeen.DescribeDelta(100, 234);
        Assert.NotNull(msg);
        var text = msg!.Render();
        Assert.Contains("100", text);
        Assert.Contains("234", text);
        Assert.Contains("+134", text);
    }

    [Fact]
    public void DescribeDelta_Fallen_SaysMinus()
    {
        var text = StarFirstSeen.DescribeDelta(100, 90)!.Render();
        Assert.Contains("-10", text);
        Assert.DoesNotContain("+", text);
    }

    [Fact]
    public void DescribeDelta_Unchanged_HasNothingToSay()
    {
        // Δ=0＝星数行本身就是全部事实（首见以来没动过），多一句反而是噪音
        Assert.Null(StarFirstSeen.DescribeDelta(100, 100));
    }

    [Fact]
    public void DescribeDelta_MissingEitherEnd_Silent()
    {
        // 缺快照（没锚/回填前）或缺现值（payload 没给）＝没故事，⛔ 硬造半句
        Assert.Null(StarFirstSeen.DescribeDelta(null, 5));
        Assert.Null(StarFirstSeen.DescribeDelta(5, null));
        Assert.Null(StarFirstSeen.DescribeDelta(null, null));
    }

    [Fact]
    public void DescribeDelta_LargeNumbers_Grouped()
    {
        // 读数分组全应用只有一个口径（NumberText.Grouped）：tooltip 与星数行同一把尺
        var text = StarFirstSeen.DescribeDelta(1_000_000, 2_001_234)!.Render();
        Assert.Contains("1,000,000", text);
        Assert.Contains("2,001,234", text);
        Assert.Contains("+1,001,234", text);
    }

    [Fact]
    public void DescribeDelta_LongMinAnchor_ComputesExactDeltaWithoutOverflow()
    {
        // 坏 extra_json 可把 FirstSeenStars 注成长最小值；差值 2^63 不能走 long 减法＋Math.Abs(long.MinValue)
        var up = StarFirstSeen.DescribeDelta(long.MinValue, 0)!.Render();
        Assert.Contains("-9,223,372,036,854,775,808", up);
        Assert.Contains("+9,223,372,036,854,775,808", up);

        var down = StarFirstSeen.DescribeDelta(0, long.MinValue)!.Render();
        Assert.Contains("-9,223,372,036,854,775,808", down);
        Assert.DoesNotContain("+", down);
    }
}
