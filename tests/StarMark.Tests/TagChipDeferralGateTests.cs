#nullable enable
using System;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// P-302 甲的对照判例（片277）：三颗宿主页的标签筛选 chip 交互<b>同款</b>钉住。
/// <para>① chip 的 ✕／一键清除都在 Click 里把「动 <c>Main.GlobalTagFilters</c>」延迟到 UI 消息队列末尾
/// （坑 #36 那族：被点元素仍在视觉树中正被测量时同步增删 <c>ItemsRepeater</c> 的 ItemsSource 会重入崩溃——
/// 搜索页与文件夹页先行（对照 <c>SearchPage.xaml.cs</c>／<c>FolderTreePage.xaml.cs</c>），本批补齐标签页第三面）；
/// 每臂只红自己那一页，缺一颗 handler 就缺一条证人。</para>
/// <para>② 标签页筛选条的形状（片335·用户裁决「UI 恢复原样，不是恢复 bug」后重钉）：
/// P-302 甲①的常驻空槽撤销——无筛选时那 36px 空白条被实测报障「标签栏上方多了一块空白区域」；
/// 筛选条回原形（只在有筛选时出现），空态提示回云下方旧位（浏览态显示・筛选态隐藏）。
/// 甲①撤销的只是「槽位恒占」半边；甲②延迟（本类 Theory 钉着）与防崩全保留。</para>
/// </summary>
public sealed class TagChipDeferralGateTests
{
    private const string SearchCs = "src/StarMark.UI/Views/SearchPage.xaml.cs";
    private const string FolderCs = "src/StarMark.UI/Views/FolderTreePage.xaml.cs";
    private const string TagsCs = "src/StarMark.UI/Views/TagsPage.xaml.cs";
    private const string TagsXaml = "src/StarMark.UI/Views/TagsPage.xaml";

    /// <summary>三页同款：移除 handler 与清除 handler 的名字（搜索页那颗移除门叫 <c>TagFilterChip_Click</c>），
    /// 加各自延迟体内必须出现的「真动作」——只钉 <c>TryEnqueue</c> 字样会放过排了个空队的假修。</summary>
    public static TheoryData<string, string, string, string, string> ChipHosts => new()
    {
        // 页、移除 handler、移除体真动作、清除 handler、清除体真动作
        { SearchCs, "private void TagFilterChip_Click", "RemoveGlobalTagFilter(tag))",
            "private void ClearTagFilters_Click", "ClearGlobalTagFilters())" },
        { FolderCs, "private void RemoveFilterChip_Click", "RemoveGlobalTagFilter(tagName))",
            "private void ClearTagFilters_Click", "ClearGlobalTagFilters())" },
        { TagsCs, "private void RemoveFilterChip_Click", "ToggleTagCommand.ExecuteAsync(tagName))",
            "private void ClearFilters_Click", "ClearFiltersCommand.ExecuteAsync(null))" },
    };

    [Theory]
    [MemberData(nameof(ChipHosts))]
    public void ChipClicksDeferTheFilterMutationToTheQueueTail(
        string rel, string removeHandler, string removeAction, string clearHandler, string clearAction)
    {
        var code = Code(ReadRepoFile(rel));
        foreach (var (handler, action) in new[] { (removeHandler, removeAction), (clearHandler, clearAction) })
        {
            var body = MethodBody(code, handler);
            Assert.False(body.Length == 0, $"{rel} 少了 {handler}（三页同款的 chip 门，缺一面就没人守）");
            Assert.Contains("DispatcherQueue.GetForCurrentThread()?.TryEnqueue", body, StringComparison.Ordinal);
            Assert.Contains(action, body, StringComparison.Ordinal);   // 排进队里的是真动作，⛔ 空队
        }
    }

    /// <summary>标签页筛选条（片335 撤槽后钉新形状）：无筛选时 Row 0 整条折叠（常驻空槽撤销・
    /// 用户裁决「UI 恢复原样」），有筛选时 chips＋一键清除才出现；空态提示回云下方旧位
    /// （浏览态显示・筛选态隐藏——防空文本＋40/16 边距在筛选结果上方留白）。甲②延迟由本类 Theory 钉着。</summary>
    [Fact]
    public void TheTagsStripCollapsesWhenNoFilterIsSelected()
    {
        var xaml = ReadRepoFile(TagsXaml);
        var row0 = xaml.IndexOf("Grid.Row=\"0\"", StringComparison.Ordinal);
        var row1 = xaml.IndexOf("Grid.Row=\"1\"", StringComparison.Ordinal);
        Assert.True(row0 >= 0 && row1 > row0, "TagsPage.xaml 的两行骨架变了，这一枚要先跟着改");
        var strip = xaml[row0..row1];
        // 筛选条本体挂可见性折叠：无筛选＝整条不出现（片335 用户裁决・P-302 甲①常驻槽撤销）
        Assert.Contains("Visibility=\"{x:Bind ViewModel.HasActiveFilter", strip);
        Assert.Contains("Margin=\"0,0,0,10\"", strip);                  // 原形边距：只在出现时占位
        Assert.DoesNotContain("MinHeight=\"36\"", strip);               // 常驻槽钉高的形状不复存在
        Assert.Contains("ItemsSource=\"{x:Bind ViewModel.ActiveFilterChips", strip);
        Assert.DoesNotContain("x:Name=\"EmptyHintText\"", strip);       // 空态提示不住筛选条里
        // 空态提示回云下方旧位：浏览态显示・筛选态隐藏
        var below = xaml[row1..];
        Assert.Contains("x:Name=\"EmptyHintText\"", below);
        Assert.Contains("ConverterParameter=Invert", below);
    }
}
