#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Data;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 「清理单条目标签」的落库行为（片380）。<b>口径是这一族最重要的东西</b>：
/// 靶子＝非隐藏计数恰好为 1 的标签（与 <c>GetAllTagsAsync</c> 在标签云里显示的计数同一把尺），
/// 动作＝摘掉该标签的<b>全部</b>关联（含隐藏条目上的残留）、只删关联不删 <c>tags</c> 行、
/// 索引与来源位跟着收。形状层面的门见 <c>TagCloudWrapGateTests</c>，本类钉「数据真的被改对」。
/// </summary>
public sealed class PruneSingleItemTagsTests : IAsyncLifetime, IDisposable
{
    private readonly string _dbPath;
    private readonly DbConnectionFactory _factory;
    private ItemRepository _repo = null!;

    public PruneSingleItemTagsTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"starmark_prunetag_{Guid.NewGuid():N}.db");
        _factory = new DbConnectionFactory(_dbPath);
        new MigrationRunner(_factory).EnsureSchema();
    }

    public async Task InitializeAsync()
    {
        _repo = new ItemRepository(_factory);
        await Task.CompletedTask;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() { try { File.Delete(_dbPath); } catch { /* 临时库删不掉不影响结论 */ } }

    private async Task<long> NewItem(string title, string sourceId, params string[] tags)
    {
        var item = new Item
        {
            Type = ItemType.Bookmark,
            Source = ItemSources.Local,
            SourceId = sourceId,
            Title = title,
            Uri = "https://example.test/" + sourceId,
            Tags = tags.ToList(),
        };
        await _repo.RecordItemAsync(item, CancellationToken.None);
        return item.Id;
    }

    private async Task<object?> ScalarAsync(string sql, long id)
    {
        using var conn = _factory.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@id", id);
        return await cmd.ExecuteScalarAsync();
    }

    [Fact]
    public async Task PrunesExactlyTheSingleItemTagsAndNothingElse()
    {
        var soloA = await NewItem("甲", "pt1", "独苗");
        var shared = await NewItem("乙", "pt2", "共享", "另一颗独苗");
        await NewItem("丙", "pt3", "共享");
        await NewItem("丁", "pt4");

        var pruned = await _repo.PruneSingleItemTagsAsync(CancellationToken.None);

        // 返回名单按 SQL 排序（t.name 码点序）：另(U+53E6) 在 独(U+72EC) 之前
        Assert.Equal(new[] { "另一颗独苗", "独苗" }, pruned);
        // 云里只剩共享那颗，计数 2；条目本身一颗没少
        var after = await _repo.GetAllTagsAsync(CancellationToken.None);
        var row = Assert.Single(after);
        Assert.Equal("共享", row.Name);
        Assert.Equal(2, row.Count);
        Assert.NotNull(await _repo.GetByIdAsync(soloA, CancellationToken.None));
        Assert.Equal(new[] { "共享" }, await _repo.GetTagsForItemAsync(shared, CancellationToken.None));
    }

    [Fact]
    public async Task HiddenAssociationsOfAPrunedTagGoToo()
    {
        // 「混合」挂在两颗条目上：一颗可见（云里计数 1）、一颗隐藏。清理必须把隐藏那条关联
        // 一并摘掉——只摘可见半边，隐藏关联会把标签以「计数 0」幽灵形态留在云里。
        var visible = await NewItem("可见", "pt5", "混合");
        var hidden = await NewItem("隐藏", "pt6", "混合", "隐藏件专属");
        await _repo.SetHiddenAsync(hidden, true, CancellationToken.None);

        var pruned = await _repo.PruneSingleItemTagsAsync(CancellationToken.None);

        Assert.Equal(new[] { "混合" }, pruned);
        Assert.Empty(await _repo.GetTagsForItemAsync(visible, CancellationToken.None));
        // 隐藏件上的其它标签不动（「隐藏件专属」因其唯一宿主被隐藏而计数 0——不在这刀的口径里）
        Assert.Equal(new[] { "隐藏件专属" }, await _repo.GetTagsForItemAsync(hidden, CancellationToken.None));
        var cloud = await _repo.GetAllTagsAsync(CancellationToken.None);
        var ghost = Assert.Single(cloud);
        Assert.Equal("隐藏件专属", ghost.Name);
        Assert.Equal(0, ghost.Count);
    }

    [Fact]
    public async Task ZeroCountGhostsAreNotTouched()
    {
        var hidden = await NewItem("只此一件", "pt7", "全隐");
        await _repo.SetHiddenAsync(hidden, true, CancellationToken.None);

        var pruned = await _repo.PruneSingleItemTagsAsync(CancellationToken.None);

        // 云里计数 0 的幽灵不在这刀的口径里：用户看不到它们（显示 0），动了等于删了他看不见的信息
        Assert.Empty(pruned);
        Assert.Equal(new[] { "全隐" }, await _repo.GetTagsForItemAsync(hidden, CancellationToken.None));
    }

    [Fact]
    public async Task PrunedTagWordsLeaveTheSearchIndexAndTheAutoFlagClears()
    {
        var id = await NewItem("2023年报", "pt8", "独门");
        await ScalarAsync("UPDATE items SET auto_tagged = 1 WHERE id = @id;", id);   // 模拟一颗自动打标的条目

        await _repo.PruneSingleItemTagsAsync(CancellationToken.None);

        // 索引跟着收：标题还在、被摘的标签词不在（AM/EP 两批的教训都在这条上）
        var text = (string)(await ScalarAsync("SELECT search_text FROM items WHERE id = @id;", id))!;
        Assert.Contains("2023", text);
        Assert.DoesNotContain("独门", text);
        // 来源位跟着清（v15·片357 同族）：标签被用户动过，「自动」徽标随之消失
        Assert.Equal(0L, Convert.ToInt64(await ScalarAsync("SELECT auto_tagged FROM items WHERE id = @id;", id)));
    }

    [Fact]
    public async Task PruneWithNoTargetsReturnsEmptyAndLeavesTheLibraryAlone()
    {
        await NewItem("甲", "pt9", "共享一");
        await NewItem("乙", "pt10", "共享一");

        var pruned = await _repo.PruneSingleItemTagsAsync(CancellationToken.None);

        Assert.Empty(pruned);                                        // 没靶子＝空手回，不发写语句、不广播
        Assert.Single(await _repo.GetAllTagsAsync(CancellationToken.None));
    }
}
