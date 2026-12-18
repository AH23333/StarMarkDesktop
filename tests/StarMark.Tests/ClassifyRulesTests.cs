#nullable enable
using System;
using System.Linq;
using StarMark.Abstractions;
using StarMark.Abstractions.Ai;
using StarMark.Core.Ai;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// O2 规则预分类的边界。<b>钉的不是"规则能不能命中"，是三个最容易长歪的方向</b>：
/// ① 空条件规则不得变成"全库命中"（那是"写了个半成品 JSON → 全库被打上同一个标签"的事故形状）；
/// ② 规则命中≠跳过用户（提案与 AI 进同一份方案、同一个预览，下游一刀不能少）；
/// ③ 用户 JSON 坏了按"只有内置"降级，而不是半份生效或炸掉整理。
/// </summary>
public sealed class ClassifyRulesTests
{
    private static ClassifyItem Item(long id, string title, string source = "test", params string[] tags)
        => new(id, title, null, null, source, tags);

    [Fact]
    public void GithubAndLocalSourcesAreRuledWithoutAskingTheModel()
    {
        var items = new[]
        {
            Item(1, "dotnet/runtime", "GitHub"),
            Item(2, "笔记", "本地文件"),
            Item(3, "一篇博客", "书签"),
        };
        var (forAi, ruled) = ClassifyRules.Split(items, ClassifyRules.Defaults);

        Assert.Equal(new[] { 3L }, forAi.Select(i => i.Id));
        Assert.Equal(2, ruled.Count);                             // GitHub→dev 与 本地文件→local files 都被截胡，不进 AI
        // ✅P-210 他裁「始终为英文」：内置标签词改英文；SourceEquals「本地文件」是来源数据（NameOf 产出），照旧中文。
        Assert.Equal(new[] { "dev" }, ruled.Single(r => r.Id == 1).Tags);
        Assert.Equal(new[] { "local files" }, ruled.Single(r => r.Id == 2).Tags);   // 提案形状与 AI 产物完全一致，下游无从分辨来源
    }

    [Fact]
    public void DomainNeedlesMatchTitleCaseInsensitively()
    {
        var (_, ruled) = ClassifyRules.Split(
            new[] { Item(1, "C# 入门 - DOCS.MICROSOFT.COM", "书签", "已有") }, ClassifyRules.Defaults);
        Assert.Single(ruled);
        Assert.Equal(new[] { "docs", "microsoft" }, ruled[0].Tags);
    }

    [Fact]
    public void HalfWrittenRuleNeverMatchesAnything()
    {
        var noCondition = new ClassifyRule(null, null, new[] { "随便" });
        Assert.False(noCondition.Matches(Item(1, "任何标题", "任何来源")));

        var noTags = new ClassifyRule("GitHub", null, Array.Empty<string>());
        Assert.False(noTags.Matches(Item(1, "x", "GitHub")));   // 没标签输出的规则不配"命中"
    }

    [Fact]
    public void BlankStringConditionsNeverMatchWholeLibrary()
    {
        // 手改 JSON 常见半成品形状：条件键写了空串/纯空白——Contains("") 对任何非空标题恒真，
        // 旧实现会把它当"全库命中"，与两格 null 的守卫绕过同一条事故路径。
        var blankNeedle = new ClassifyRule(null, "", new[] { "x" });
        Assert.False(blankNeedle.Matches(Item(1, "任何标题", "书签")));
        var blankSpaces = new ClassifyRule("   ", "   ", new[] { "x" });
        Assert.False(blankSpaces.Matches(Item(1, "a   b", "书签")));

        // 只填了一格时空串另一格视作未给：有来源仍可命中，标题条件是空串不会拖累它
        var sourceOnly = new ClassifyRule("GitHub", "", new[] { "dev" });
        Assert.True(sourceOnly.Matches(Item(1, "any", "GitHub")));
        var titleOnly = new ClassifyRule("", "docs", new[] { "docs" });
        Assert.True(titleOnly.Matches(Item(1, "DOCS", "书签")));

        // 走用户 JSON 入口：一条只有空标题条件的规则不得把全库截胡进 ruled
        var merged = ClassifyRules.Merged("""[{"titleContains":"","tags":["x"]}]""");
        var (forAi, ruled) = ClassifyRules.Split(
            new[] { Item(1, "a", "书签"), Item(2, "b", "其他") }, merged);
        Assert.Equal(2, forAi.Count);
        Assert.Empty(ruled);
    }

    [Fact]
    public void BrokenUserJsonFallsBackToDefaults_Alone()
    {
        var merged = ClassifyRules.Merged("这不是 JSON{{{");
        Assert.Equal(ClassifyRules.Defaults.Count, merged.Count);   // 坏档＝没有自定义，内置照常，半份生效不存在

        // 空数组串是"用户把所有自定义删干净了"，不是坏档（[] 合法）
        Assert.Equal(ClassifyRules.Defaults.Count, ClassifyRules.Merged("[]").Count);
    }

    [Fact]
    public void UserRulesTakePrecedenceOverBuiltins()
    {
        const string user = """[{"titleContains":"runtime","tags":["基础设施"]}]""";
        var merged = ClassifyRules.Merged(user);
        var (forAi, ruled) = ClassifyRules.Split(new[] { Item(1, "dotnet/runtime", "GitHub") }, merged);

        Assert.Empty(forAi);
        Assert.Equal(new[] { "基础设施" }, ruled[0].Tags);       // 用户规则在前，先到先得——用户能盖内置，反过来不行
    }

    [Fact]
    public void RuledItemsNeverReachTheModelButKeptInOnePass()
    {
        // 两条 GitHub 条目：一条规则命中；同 id 不会既进 AI 批又进规则堆（一条只有一个归宿）
        var items = new[] { Item(1, "a", "GitHub"), Item(2, "b", "GitHub") };
        var (forAi, ruled) = ClassifyRules.Split(items, ClassifyRules.Defaults);
        Assert.Empty(forAi);
        Assert.Equal(2, ruled.Count);
        Assert.DoesNotContain(ruled.Select(r => r.Id).GroupBy(id => id).Where(g => g.Count() > 1), g => g.Any());
    }
}

/// <summary>§19 O6 分级模型的换算：只有两句话，<b>但"降级规则住在配置里、不散在调用方"这句要靠断言钉</b>——
/// Gateway 与 Runner 各判一次 "ClassifyModel 空就用 Model"，漏的那一处就是"悄悄用了贵模型"。</summary>
public sealed class ClassifyModelSelectionTests
{
    [Fact]
    public void ForClassifyReplacesModelAndTrims()
    {
        var s = new AiSettings(Enabled: true, Provider: AiProviderKind.Ollama, Model: "qwen2.5:32b", ClassifyModel: "  llama3.2:3b  ");
        var forIt = s.ForClassify();
        Assert.Equal("llama3.2:3b", forIt.Model);
        Assert.Equal("qwen2.5:32b", s.Model);               // 原配置不动：主模型是别的路的"主"
        Assert.Equal(s.ClassifyModel, forIt.ClassifyModel); // 分级格原样保留（Trim 只发生在顶上 Model 那一步）
        Assert.Equal(forIt.Model, forIt.ForClassify().Model); // 幂等：对换算结果再换算一次不许再变形
    }

    [Fact]
    public void EmptyClassifyModelFallsThroughToMain()
    {
        var s = new AiSettings(Enabled: true, Model: "big", ClassifyModel: "   ");
        Assert.Same(s, s.ForClassify());                    // 没配分级＝原样，不造"Model 变空白"的中间态
        Assert.Equal("big", s.EffectiveClassifyModel);
    }
}

/// <summary>§19 O5 即时分类的四关闸门（<c>ClassifyRules.ShouldInstant</c>，判据在 Core 才可测——
/// 这一路最坏的失败形状不是"少分一条"，而是<b>用户在没按任何 AI 键时看到外发请求/弹窗/收藏变慢</b>——
/// 所以每一关都要单独有一个"关掉就不发"的断言，而不是只测"全开时分了"。</summary>
public sealed class InstantClassifyGateTests
{
    private static Item Item(ItemType type = ItemType.Bookmark, params string[] tags)
        => new() { Id = 1, Type = type, Source = "chrome", SourceId = "u1", Title = "t", Tags = tags.ToList() };

    private static readonly AiSettings Ready = new(Enabled: true, Provider: AiProviderKind.Ollama, Model: "m");
    private static readonly AiSettings NoModel = new(Enabled: true);

    [Fact] public void AllFourOpenClassifies()
        => Assert.True(ClassifyRules.ShouldInstant(Item(), Ready, true));

    [Fact] public void SwitchOffNeverSends()
        => Assert.False(ClassifyRules.ShouldInstant(Item(), Ready, false));

    [Fact] public void AiDisabledNeverSends()
        => Assert.False(ClassifyRules.ShouldInstant(Item(), Ready with { Enabled = false }, true));

    [Fact] public void MisconfiguredChannelNeverSends()
        => Assert.False(ClassifyRules.ShouldInstant(Item(), NoModel, true));

    [Fact] public void AlreadyTaggedItemIsNotSecondGuessed()
        => Assert.False(ClassifyRules.ShouldInstant(Item(tags: "已有"), Ready, true));

    [Fact] public void TagPresenceIsCountedNotInspected()
    {
        var blank = Item();
        blank.Tags.Add("   ");
        Assert.False(ClassifyRules.ShouldInstant(blank, Ready, true));   // 按"有没有"判，不为脏标签多引一套清洗逻辑
    }

    [Fact] public void ClipboardOutOfScope()
    {
        var clip = new Item { Id = 2, Type = ItemType.Clipboard, Source = "ditto", SourceId = "c", Title = "x" };
        Assert.False(ClassifyRules.ShouldInstant(clip, Ready, true));
    }
}
