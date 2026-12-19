#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Core.Rules;
using StarMark.Core.Widgets;
using StarMark.Data;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// ⑭·片329·P-320 第一刀（引擎半刀）的全链钉测：真 SQLite 库上跑
/// <see cref="RuleEngine"/>——「加载→评估→动作→台账」一整轮，规则靠 SQL 直插 rules 表
/// （编辑器＝下一刀，本刀规则的唯一来路就是库）。
/// <para>三颗用户拍板的口径在这里逐颗钉死：<b>add_tag 免墓碑</b>（规则命中是用户显式意图，
/// auto_tag_tombstones 不许有行）；<b>ok 台账防重</b>（第二轮不重触发——用户删掉动作产物
/// ＝表过态）；<b>作用域＝在册可见</b>（hidden/stale 行不进评估面）。</para>
/// </summary>
public sealed class RuleEngineTests : IDisposable
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"starmark_rules_{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        foreach (var p in new[] { _db, _db + "-wal", _db + "-shm" })
            try { File.Delete(p); } catch { /* 临时库清理失败不影响断言 */ }
    }

    private sealed class Ctx
    {
        public required DbConnectionFactory Factory { get; init; }
        public required ItemRepository Items { get; init; }
        public required RuleRepository Rules { get; init; }
        public required RuleEngine Engine { get; init; }
    }

    private Ctx New()
    {
        var factory = new DbConnectionFactory(_db);
        new MigrationRunner(factory).EnsureSchema();
        var items = new ItemRepository(factory);
        return new Ctx
        {
            Factory = factory,
            Items = items,
            Rules = new RuleRepository(factory),
            Engine = new RuleEngine(items, new RuleRepository(factory), new ResearchQueueService(items)),
        };
    }

    private static void InsertRule(Ctx ctx, string name, string conditionsJson, string actionsJson, bool enabled = true)
    {
        using var conn = ctx.Factory.Open();
        using var cmd = conn.CreateCommand();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        cmd.CommandText = "INSERT INTO rules(name, enabled, conditions_json, actions_json, priority, created_at, updated_at) VALUES(@name, @en, @cond, @act, 0, @at, @at);";
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@en", enabled ? 1 : 0);
        cmd.Parameters.AddWithValue("@cond", conditionsJson);
        cmd.Parameters.AddWithValue("@act", actionsJson);
        cmd.Parameters.AddWithValue("@at", now);
        cmd.ExecuteNonQuery();
    }

    private static long Scalar(Ctx ctx, string sql, params (string Name, object Value)[] args)
    {
        using var conn = ctx.Factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);
        return (long)cmd.ExecuteScalar()!;
    }

    private static async Task<Item> SeedStarAsync(ItemRepository repo, string fullName, string? language, long? stars, long updatedAt)
    {
        var meta = new GitHubStarMeta
        {
            FullName = fullName, Owner = fullName.Split('/')[0], Repo = fullName.Split('/')[^1],
            Language = language, Stars = stars ?? 0, Url = "https://github.com/" + fullName, PushedAt = updatedAt,
        };
        var item = new Item
        {
            Type = ItemType.GitHubStar, Source = ItemSources.GitHub, SourceId = fullName,
            Title = fullName, Uri = meta.Url, StarsCount = stars, UpdatedAt = updatedAt,
            ExtraJson = JsonSerializer.Serialize(meta),
        };
        await repo.UpsertAsync(new[] { item }, CancellationToken.None);
        return item;
    }

    // ==================== add_tag：免墓碑＋ok 台账防重 ====================

    [Fact]
    public async Task AddTagRule_TagsItemWithoutTombstone_OkLedgerStopsSecondRun()
    {
        var ctx = New();
        var star = await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        InsertRule(ctx, "rust 规则",
            """{"logic":"AND","conditions":[{"field":"type","op":"eq","value":"githubstar"},{"field":"extra.language","op":"eq","value":"rust"}]}""",
            """[{"actionType":"add_tag","params":{"tag":"rust-lang"}}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));

        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM item_tags it JOIN tags t ON t.id = it.tag_id WHERE it.item_id = @id AND t.name = 'rust-lang';", ("@id", star.Id)));
        // 免墓碑：规则命中是用户显式意图表达，auto_tag_tombstones（启发式引擎的「替用户做主」台账）不许有行
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM auto_tag_tombstones;"));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE result = 'ok';"));

        // 第二轮（同步后每轮全量重放）：ok 过的 (rule, item) 不再触发——台账防重，不是增量
        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs;"));   // 没有新行
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM item_tags it JOIN tags t ON t.id = it.tag_id WHERE it.item_id = @id AND t.name = 'rust-lang';", ("@id", star.Id)));
    }

    [Fact]
    public async Task AddTagRule_UserDeletesTag_OkLedgerStillPreventsRetrigger()
    {
        // 用户三裁钉死的那条：ok 过＝表过态。用户删掉动作产物（摘标签）后规则不打回去——
        // 想重来＝删 rule_runs 行或改规则（编辑器刀的事），不是引擎自作主张。
        var ctx = New();
        var star = await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        InsertRule(ctx, "rust 规则",
            """{"logic":"AND","conditions":[{"field":"type","op":"eq","value":"githubstar"},{"field":"extra.language","op":"eq","value":"rust"}]}""",
            """[{"actionType":"add_tag","params":{"tag":"rust-lang"}}]""");
        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));

        await ctx.Items.UntagItemsAsync(new[] { new ItemTagAssignment(star.Id, new[] { "rust-lang" }) }, CancellationToken.None);
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM item_tags it JOIN tags t ON t.id = it.tag_id WHERE it.item_id = @id AND t.name = 'rust-lang';", ("@id", star.Id)));

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM item_tags it JOIN tags t ON t.id = it.tag_id WHERE it.item_id = @id AND t.name = 'rust-lang';", ("@id", star.Id)));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs;"));   // 台账没长：没触发就没记
    }

    [Fact]
    public async Task AddTagRule_IdempotentWhenTagAlreadyPresent()
    {
        // 幂等差集的另一条来路：用户手挂过同名标签——规则命中但已挂＝空转成功，照样记 ok（目标状态已达成）。
        var ctx = New();
        var star = await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        await ctx.Items.AddTagAsync(star.Id, "rust-lang", CancellationToken.None);
        InsertRule(ctx, "rust 规则",
            """{"logic":"AND","conditions":[{"field":"type","op":"eq","value":"githubstar"},{"field":"extra.language","op":"eq","value":"rust"}]}""",
            """[{"actionType":"add_tag","params":{"tag":"rust-lang"}}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM item_tags it JOIN tags t ON t.id = it.tag_id WHERE it.item_id = @id AND t.name = 'rust-lang';", ("@id", star.Id)));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE result = 'ok';"));   // 空转＝成功照记
    }

    // ==================== add_todo：研究待办＋非 star 空转 ====================

    [Fact]
    public async Task AddTodoRule_CreatesResearchTodoOnce()
    {
        var ctx = New();
        var star = await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        InsertRule(ctx, "千星入队",
            """{"logic":"AND","conditions":[{"field":"stars_count","op":"ge","value":100}]}""",
            """[{"actionType":"add_todo"}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        var todos = await ctx.Items.GetResearchTodosAsync(CancellationToken.None);
        Assert.Contains(todos, t => LocalItemState.GetResearchStarId(t) == star.Id);
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE result = 'ok';"));

        // 第二轮：ok 台账拦在前头（研究待办本身的幂等是第二道保险，不该被走到）
        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        todos = await ctx.Items.GetResearchTodosAsync(CancellationToken.None);
        Assert.Single(todos, t => LocalItemState.GetResearchStarId(t) == star.Id);
    }

    [Fact]
    public async Task AddTodoRule_OnNonStarIsNoOpSuccess()
    {
        // 研究待办的入口只有 star（ResearchQueueService 的裁定原样生效）：非 star 条目上
        // add_todo 空转＝成功——「把书签建成研究待办」不是本引擎的语义，也不是错。
        var ctx = New();
        var bookmark = new Item
        {
            Type = ItemType.Bookmark, Source = ItemSources.Chrome, SourceId = "research-me",
            Title = "research-me", Uri = "https://example.com/research-me", CreatedAt = 1_700_000_000,
        };
        await ctx.Items.UpsertAsync(new[] { bookmark }, CancellationToken.None);
        InsertRule(ctx, "标题入队",
            """{"logic":"AND","conditions":[{"field":"title","op":"contains","value":"research-me"}]}""",
            """[{"actionType":"add_todo"}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        Assert.Empty(await ctx.Items.GetResearchTodosAsync(CancellationToken.None));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE result = 'ok';"));   // 空转照记成功
    }

    // ==================== 作用域与安全口径 ====================

    [Fact]
    public async Task HiddenAndStaleRows_AreOutOfScope()
    {
        var ctx = New();
        var visible = await SeedStarAsync(ctx.Items, "me/visible", "rust", 500, 1_700_000_000);
        var hidden = await SeedStarAsync(ctx.Items, "me/hidden", "rust", 500, 1_700_000_000);
        var stale = await SeedStarAsync(ctx.Items, "me/stale", "rust", 500, 1_700_000_000);
        await ctx.Items.SetHiddenAsync(hidden.Id, true, CancellationToken.None);
        using (var conn = ctx.Factory.Open())
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE items SET stale = 1 WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", stale.Id);
            cmd.ExecuteNonQuery();
        }
        InsertRule(ctx, "rust 规则",
            """{"logic":"AND","conditions":[{"field":"extra.language","op":"eq","value":"rust"}]}""",
            """[{"actionType":"add_tag","params":{"tag":"rust-lang"}}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM item_tags it JOIN tags t ON t.id = it.tag_id WHERE t.name = 'rust-lang';"));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE result = 'ok' AND item_id = @id;", ("@id", visible.Id)));
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE item_id IN (@a, @b);", ("@a", hidden.Id), ("@b", stale.Id)));
    }

    [Fact]
    public async Task EmptyConditionGroup_NeverTriggers()
    {
        // 空组＝false（安全优先反数学惯例）：恒真规则会对全库每条触发动作。端到端钉——
        // 没写条件的规则一轮下来零标签零台账（哑火，不是全库触发）。
        var ctx = New();
        await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        InsertRule(ctx, "空条件规则",
            """{"logic":"AND","conditions":[]}""",
            """[{"actionType":"add_tag","params":{"tag":"everything"}}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM tags WHERE name = 'everything';"));
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs;"));
    }

    // ==================== 台账的 error 腿与健壮性 ====================

    [Fact]
    public async Task UnknownActionType_RecordsErrorAndRetriesNextRound()
    {
        // move_file 首版不收（v1 审计下调远期）——未知动作＝整条命中记 error，下轮重试（不收敛成 ok）。
        var ctx = New();
        var star = await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        InsertRule(ctx, "搬文件规则",
            """{"logic":"AND","conditions":[{"field":"type","op":"eq","value":"githubstar"}]}""",
            """[{"actionType":"move_file","params":{"to":"归档"}}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));   // 不抛：异常口径＝收编进台账
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE result = 'error' AND item_id = @id;", ("@id", star.Id)));

        // error 不进查重集合＝下轮重试：第二轮又一条 error（还没修，就还该再试）
        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        Assert.Equal(2, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE result = 'error';"));
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE result = 'ok';"));
    }

    [Fact]
    public async Task BadJsonRule_IsSkippedWithoutKillingOthers()
    {
        // 手改库是本刀规则的唯一来路——手改坏的 JSON 不许带走其余规则（口径同体检的坏行）。
        var ctx = New();
        var star = await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        InsertRule(ctx, "坏 JSON 规则", "{not json", """[{"actionType":"add_tag","params":{"tag":"bad"}}]""");
        InsertRule(ctx, "好规则",
            """{"logic":"AND","conditions":[{"field":"extra.language","op":"eq","value":"rust"}]}""",
            """[{"actionType":"add_tag","params":{"tag":"good"}}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM item_tags it JOIN tags t ON t.id = it.tag_id WHERE it.item_id = @id AND t.name = 'good';", ("@id", star.Id)));
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM tags WHERE name = 'bad';"));
    }

    /// <summary>
    /// 规则动作集「第一条失败后面的不再执行」：add_tag 先收集、循环后批量落；若后续动作失败，
    /// 这条命中记 error 的同时⛔ 把它之前收集的标签照落——半套动作已经改了用户数据却报 error。
    /// </summary>
    [Fact]
    public async Task FailingRuleDiscardsItsCollectedTagsInsteadOfApplyingHalfTheActionSet()
    {
        var ctx = New();
        var star = await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        InsertRule(ctx, "半套动作规则",
            """{"logic":"AND","conditions":[{"field":"type","op":"eq","value":"githubstar"}]}""",
            """[{"actionType":"add_tag","params":{"tag":"should-not-stick"}},{"actionType":"move_file"}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));

        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs WHERE result = 'error' AND item_id = @id;", ("@id", star.Id)));
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM item_tags it JOIN tags t ON t.id = it.tag_id WHERE it.item_id = @id AND t.name = 'should-not-stick';", ("@id", star.Id)));
    }

    /// <summary>
    /// add_tag 批量落库失败只该降级「等这批标签」的命中；同轮 add_todo 规则没等标签，
    /// ⛔ 被连坐改 error 下轮重跑（幂等只是第二道保险，台账的 ok/error 是真实性的事）。
    /// </summary>
    [Fact]
    public async Task AddTagBatchFailureDowngradesOnlyRunsThatWaitedOnTheTags()
    {
        var ctx = New();
        await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        using (var conn = ctx.Factory.Open())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "CREATE TRIGGER fail_item_tags BEFORE INSERT ON item_tags BEGIN SELECT RAISE(ABORT, 'boom'); END;";
            cmd.ExecuteNonQuery();
        }
        InsertRule(ctx, "打标签规则",
            """{"logic":"AND","conditions":[{"field":"type","op":"eq","value":"githubstar"}]}""",
            """[{"actionType":"add_tag","params":{"tag":"rust-lang"}}]""");
        InsertRule(ctx, "入队规则",
            """{"logic":"AND","conditions":[{"field":"type","op":"eq","value":"githubstar"}]}""",
            """[{"actionType":"add_todo"}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));

        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs r JOIN rules ru ON ru.id = r.rule_id WHERE r.result = 'error' AND ru.name = '打标签规则';"));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs r JOIN rules ru ON ru.id = r.rule_id WHERE r.result = 'ok' AND ru.name = '入队规则';"));
    }

    [Fact]
    public async Task ZeroRules_RunIsSilent()
    {
        // 引擎随库自跑（同步后自动触发）：没规则的库一轮跑完零行台账、不抛——安静收工。
        var ctx = New();
        await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));
        Assert.Equal(0, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs;"));
    }

    [Fact]
    public async Task NullParamsRule_RecordsErrorAndDoesNotKillOtherRules()
    {
        // 手改库／编辑器合法 JSON 里的 "params":null：缺 tag 的 add_tag 应按单条错误记账，
        // 不许一颗 NullReferenceException 把同轮其余规则一并带走。
        var ctx = New();
        var star = await SeedStarAsync(ctx.Items, "me/rag-chat", "rust", 500, 1_700_000_000);
        InsertRule(ctx, "坏动作规则",
            """{"logic":"AND","conditions":[{"field":"type","op":"eq","value":"githubstar"}]}""",
            """[{"actionType":"add_tag","params":null}]""");
        InsertRule(ctx, "好规则",
            """{"logic":"AND","conditions":[{"field":"extra.language","op":"eq","value":"rust"}]}""",
            """[{"actionType":"add_tag","params":{"tag":"good"}}]""");

        Assert.True(await ctx.Engine.RunAsync(CancellationToken.None));

        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs r JOIN rules ru ON ru.id = r.rule_id WHERE r.result = 'error' AND ru.name = '坏动作规则' AND r.item_id = @id;", ("@id", star.Id)));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM item_tags it JOIN tags t ON t.id = it.tag_id WHERE it.item_id = @id AND t.name = 'good';", ("@id", star.Id)));
        Assert.Equal(1, Scalar(ctx, "SELECT COUNT(*) FROM rule_runs r JOIN rules ru ON ru.id = r.rule_id WHERE r.result = 'ok' AND ru.name = '好规则' AND r.item_id = @id;", ("@id", star.Id)));
    }
}
