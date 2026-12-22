#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using StarMark.Abstractions;
using StarMark.Core.Rules;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// ⑭·片329·P-320 第一刀：规则评估器（<see cref="RuleEvaluator"/>）的纯函数直测——
/// 九算符（eq/ne/gt/lt/ge/le/contains/startswith/in）＋AND/OR＋类型归一＋时间锚
/// ＋「数据不足＝不匹配」「空组＝false」两条安全口径。
/// </summary>
public sealed class RuleEvaluatorTests
{
    private const long Now = 1_800_000_000;

    private static ConditionLeaf Leaf(string field, string op, object? value) => new() { Field = field, Op = op, Value = value };

    private static RuleCondition Group(string logic, params ConditionLeaf[] leaves) => new() { Logic = logic, Conditions = leaves.ToList() };

    private static Item Star(long id = 1, string title = "rag-chat", long? stars = 420, string? language = "rust",
        string[]? topics = null, long updatedAt = Now - 90 * 86400, bool archived = false)
    {
        topics ??= new[] { "llm", "rag" };
        var meta = new GitHubStarMeta
        {
            FullName = "owner/rag-chat", Language = language, Stars = stars ?? 0, Topics = topics.ToList(),
            Archived = archived, Url = "https://github.com/owner/rag-chat", PushedAt = Now - 30 * 86400,
        };
        return new Item
        {
            Id = id, Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = "owner/rag-chat",
            Title = title, Uri = meta.Url, StarsCount = stars, UpdatedAt = updatedAt,
            ExtraJson = System.Text.Json.JsonSerializer.Serialize(meta),
        };
    }

    // ===== 九算符 =====

    [Fact]
    public void Eq_String_OrdinalIgnoreCase()
    {
        Assert.True(RuleEvaluator.Matches(Leaf("extra.language", "eq", "Rust"), Star(), Now));
        Assert.False(RuleEvaluator.Matches(Leaf("extra.language", "eq", "go"), Star(), Now));
    }

    [Fact]
    public void Eq_Number_CrossesLongAndDouble()
    {
        Assert.True(RuleEvaluator.Matches(Leaf("stars_count", "eq", 420L), Star(), Now));
        Assert.True(RuleEvaluator.Matches(Leaf("stars_count", "eq", 420.0), Star(), Now));   // long 字段 × double 规则值
        Assert.True(RuleEvaluator.Matches(Leaf("stars_count", "eq", "420"), Star(), Now));   // 数字形字符串放行（JSON 手写形）
    }

    [Fact]
    public void Ne_MismatchedTypeIsNotEqual()
    {
        Assert.True(RuleEvaluator.Matches(Leaf("type", "ne", "bookmark"), Star(), Now));
        // 类型对不上（拿数字比字符串）＝不相等也不抛：数据不足口径，false 而非崩
        Assert.False(RuleEvaluator.Matches(Leaf("title", "ne", 123), Star(), Now));
    }

    [Theory]
    [InlineData("gt", 419, true)]
    [InlineData("gt", 420, false)]
    [InlineData("ge", 420, true)]
    [InlineData("lt", 421, true)]
    [InlineData("le", 420, true)]
    public void Ordering_Numbers(string op, int threshold, bool expected)
        => Assert.Equal(expected, RuleEvaluator.Matches(Leaf("stars_count", op, (long)threshold), Star(), Now));

    [Fact]
    public void Ordering_NonNumericFieldIsFalseNotThrow()
        => Assert.False(RuleEvaluator.Matches(Leaf("title", "gt", 100), Star(), Now));

    [Fact]
    public void Contains_StringField_SubstringOrdinalIgnoreCase()
    {
        Assert.True(RuleEvaluator.Matches(Leaf("title", "contains", "RAG"), Star(), Now));
        Assert.False(RuleEvaluator.Matches(Leaf("title", "contains", "terminal"), Star(), Now));
    }

    [Fact]
    public void Contains_ListField_ElementOrdinalIgnoreCase()
    {
        Assert.True(RuleEvaluator.Matches(Leaf("extra.topics", "contains", "LLM"), Star(), Now));
        var tagged = Star();
        tagged.Tags.Add("ai");
        Assert.True(RuleEvaluator.Matches(Leaf("tags", "contains", "AI"), tagged, Now));
        Assert.False(RuleEvaluator.Matches(Leaf("tags", "contains", "ai"), Star(), Now));   // tags 空表：没有就是没有
    }

    [Fact]
    public void Startswith_PrefixOnly()
    {
        Assert.True(RuleEvaluator.Matches(Leaf("title", "startswith", "rag"), Star(), Now));
        Assert.False(RuleEvaluator.Matches(Leaf("title", "startswith", "chat"), Star(), Now));
    }

    [Fact]
    public void In_MembershipAcrossStringAndNumber()
    {
        Assert.True(RuleEvaluator.Matches(Leaf("type", "in", new List<object?> { "bookmark", "githubstar" }), Star(), Now));
        Assert.False(RuleEvaluator.Matches(Leaf("extra.language", "in", new List<object?> { "go", "zig" }), Star(), Now));
    }

    // ===== AND/OR 与空组 =====

    [Fact]
    public void And_AllLeavesMustHit()
    {
        var cond = Group("AND", Leaf("type", "eq", "githubstar"), Leaf("stars_count", "ge", 500));
        Assert.False(RuleEvaluator.Matches(cond, Star(), Now));
        Assert.True(RuleEvaluator.Matches(cond, Star(stars: 900), Now));
    }

    [Fact]
    public void Or_AnyLeafHits()
    {
        var cond = Group("OR", Leaf("extra.archived", "eq", true), Leaf("stars_count", "ge", 10000));
        Assert.True(RuleEvaluator.Matches(cond, Star(archived: true), Now));
        Assert.False(RuleEvaluator.Matches(cond, Star(), Now));
    }

    [Fact]
    public void EmptyGroupIsFalse_SafetyOverMath()
    {
        // 数学上空合取是 true，但「没写条件的规则」更像配置事故——恒真规则会对全库触发动作。
        // 宁可哑火（补上条件就恢复），不可全库触发。
        Assert.False(RuleEvaluator.Matches(new RuleCondition { Logic = "AND", Conditions = new List<ConditionLeaf>() }, Star(), Now));
        Assert.False(RuleEvaluator.Matches((RuleCondition?)null, Star(), Now));
    }

    /// <summary>
    /// 未知逻辑不许当 AND：类注写的是「空组／未知逻辑＝false（安全优先）」，而编辑器是个 JSON 框
    /// （<c>RuleEditorView</c> 只过解析门、不校验 logic 词形）——<c>{"logic":"XOR"}</c> 或打错的大小写
    /// 旧实现会落到「不是 OR ⇒ 按 AND 走」，全中时恒真触发，正是安全口径要防的那种配置事故。
    /// </summary>
    [Fact]
    public void UnknownLogic_IsFalse_NotSilentlyTreatedAsAnd()
    {
        var bothHit = Group("XOR", Leaf("type", "eq", "githubstar"), Leaf("stars_count", "ge", 100));
        Assert.False(RuleEvaluator.Matches(bothHit, Star(), Now));
        // 空/空白 logic 同理：认的只有 AND / OR 两个词
        Assert.False(RuleEvaluator.Matches(Group("  ", Leaf("type", "eq", "githubstar")), Star(), Now));
        // 前后空白要像 op 一样被容忍：旧实现只对 OR 精确匹配，" or " 会静默退化成 AND
        Assert.True(RuleEvaluator.Matches(
            Group(" or ", Leaf("type", "eq", "githubstar"), Leaf("stars_count", "ge", 100000)), Star(), Now));
    }

    /// <summary>
    /// OR 组里的坏叶子（JSON 数组塞了 null）只是「这一片不成立」，不该把后面还能中的叶子一起判死；
    /// AND 组里它仍是 false（缺证据＝不成立）。
    /// </summary>
    [Fact]
    public void NullLeaf_InOrGroup_DoesNotAbortTheRest()
    {
        var or = new RuleCondition
        {
            Logic = "OR",
            Conditions = new List<ConditionLeaf> { null!, Leaf("type", "eq", "githubstar") },
        };
        Assert.True(RuleEvaluator.Matches(or, Star(), Now));

        var and = new RuleCondition
        {
            Logic = "AND",
            Conditions = new List<ConditionLeaf> { null!, Leaf("type", "eq", "githubstar") },
        };
        Assert.False(RuleEvaluator.Matches(and, Star(), Now));
    }

    [Fact]
    public void UnknownFieldOrOp_IsFalseNotThrow()
    {
        Assert.False(RuleEvaluator.Matches(Leaf("no.such.field", "eq", "x"), Star(), Now));
        Assert.False(RuleEvaluator.Matches(Leaf("title", "regex", ".*"), Star(), Now));     // 九算符之外没有暗门
    }

    // ===== 时间锚 =====

    [Fact]
    public void NowAnchor_MinusDaysComparesAgainstUnixSeconds()
    {
        // 「连续半年零动静→打僵尸标签」那族判据：JSON 里写不了运行时的秒，锚在评估时现算。
        var halfYearAgo = "now-180d";
        Assert.True(RuleEvaluator.Matches(Leaf("updated_at", "lt", halfYearAgo), Star(updatedAt: Now - 200 * 86400), Now));
        Assert.False(RuleEvaluator.Matches(Leaf("updated_at", "lt", halfYearAgo), Star(updatedAt: Now - 90 * 86400), Now));
        Assert.True(RuleEvaluator.Matches(Leaf("updated_at", "lt", "now"), Star(updatedAt: Now - 90 * 86400), Now));
    }

    [Fact]
    public void NowAnchor_BadShapePassesThroughAsPlainString()
    {
        // now-x（负号）、now-（空天数）、now-1w（不认识的单位）都原样过——当普通字符串比数字＝false，不抛不暗转
        Assert.False(RuleEvaluator.Matches(Leaf("updated_at", "lt", "now-1w"), Star(), Now));
        Assert.False(RuleEvaluator.Matches(Leaf("updated_at", "lt", "now-"), Star(), Now));
    }

    // ===== JsonElement 归一（conditions_json 反序列化的真形状） =====

    [Fact]
    public void JsonElementValues_AreNormalizedBeforeComparing()
    {
        // conditions_json 反序列化进 object? 目标产 JsonElement——评估器入口先归一再比
        var leaf = new ConditionLeaf
        {
            Field = "stars_count", Op = "ge",
            Value = JsonSerializer.Deserialize<object>("500"),
        };
        Assert.True(RuleEvaluator.Matches(leaf, Star(stars: 900), Now));
        Assert.False(RuleEvaluator.Matches(leaf, Star(stars: 100), Now));
    }

    [Fact]
    public void FieldExtraction_CoversBaseAndExtraLegs()
    {
        var star = Star();
        Assert.Equal("githubstar", RuleEvaluator.FieldValue("type", star));
        Assert.Equal("github", RuleEvaluator.FieldValue("source", star));
        Assert.Equal(420L, RuleEvaluator.FieldValue("stars_count", star));
        Assert.Equal("rust", RuleEvaluator.FieldValue("extra.language", star));
        // 非 star 条目上 extra.* 恒 null＝数据不足不匹配——规则自会把 type=githubstar 写进条件
        var bookmark = new Item { Type = ItemType.Bookmark, Source = ItemSources.Chrome, Title = "b" };
        Assert.Null(RuleEvaluator.FieldValue("extra.language", bookmark));
        Assert.False(RuleEvaluator.Matches(Leaf("extra.language", "eq", "rust"), bookmark, Now));
        // 字段名大小写不敏感
        Assert.Equal("rust", RuleEvaluator.FieldValue("EXTRA.Language", star));
    }

    [Fact]
    public void In_AcceptsProgrammaticTypedArrays()
    {
        Assert.True(RuleEvaluator.Matches(Leaf("stars_count", "in", new[] { 3, 420 }), Star(stars: 420), Now));
        Assert.True(RuleEvaluator.Matches(Leaf("title", "in", new List<string> { "other", "RAG-CHAT" }), Star(), Now));
    }
}
