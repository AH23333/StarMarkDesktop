#nullable enable
using System;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片380 双正身的形状门。①标签云从「<c>UniformGridLayout</c> 钉死四列」改成「按内容流的 wrap」
/// （用户报障「标签被限制在四列、标签页巨长」的正身：每颗 chip 自适应宽、排满一行自动换行）；
/// ②「清理单条目标签」整条链的形状：入口只问不删、确认后才动库、口径＝可见计数 1、只摘关联。
/// <para>落库行为（口径真的改对数据）由 <see cref="PruneSingleItemTagsTests"/> 实库钉着；
/// 本类钉「形状」——四列帽回潮、入口直删、口径漂移都在这里红。</para>
/// </summary>
public sealed class TagCloudWrapGateTests
{
    private const string TagsXaml = "src/StarMark.UI/Views/TagsPage.xaml";
    private const string TagsCs = "src/StarMark.UI/Views/TagsPage.xaml.cs";
    private const string VmCs = "src/StarMark.UI/ViewModels/TagsPageViewModel.cs";
    private const string WrapCs = "src/StarMark.UI/Controls/TagCloudWrapLayout.cs";
    private const string RepoTags = "src/StarMark.Data/ItemRepository.Tags.cs";

    [Fact]
    public void TheCloudFlowsInsteadOfFourFixedColumns()
    {
        var xaml = ReadRepoFile(TagsXaml);
        Assert.Contains("<controls:TagCloudWrapLayout Spacing=\"6\"/>", xaml);
        Assert.DoesNotContain("UniformGridLayout", xaml);            // 四列等宽格的形状不复存在
        Assert.DoesNotContain("MaximumRowsOrColumns=\"4\"", xaml);   // 钉死列数的那一颗也一并钉在门外
    }

    [Fact]
    public void TheWrapLayoutMeasuresArrangesAndWrapsByContent()
    {
        var code = Code(ReadRepoFile(WrapCs));
        Assert.Contains(": NonVirtualizingLayout", code);            // ItemsRepeater 挂得住的最小布局基类
        Assert.Contains("protected override Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize)", code);
        Assert.Contains("protected override Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize)", code);
        Assert.Contains("context.Children[i].Measure(availableSize)", code);      // 排布前先量（DesiredSize 的唯一来源）
        Assert.Contains("context.Children[i].Arrange(rects[i])", code);
        // 换行判据：本行已放 > 0 且放不下才换（行首永不换——防孤儿死循环）
        Assert.Contains("if (x > 0 && x + size.Width > limit)", code);
    }

    [Fact]
    public void ThePruneButtonAsksBeforeItDeletes()
    {
        var xaml = ReadRepoFile(TagsXaml);
        Assert.Contains("i18n:LocText.Key=\"tags.prune.button\"", xaml);
        Assert.Contains("Click=\"PruneSingleItemTags_Click\"", xaml);
        // 没靶子不出现（与筛选条「无筛选即折叠」同款纪律）
        Assert.Contains("Visibility=\"{x:Bind ViewModel.HasSingleItemTags, Mode=OneWay", xaml);

        var handler = MethodBody(Code(ReadRepoFile(TagsCs)), "private async void PruneSingleItemTags_Click");
        Assert.False(handler.Length == 0, "TagsPage.xaml.cs 少了清理入口 handler");
        Assert.Contains("CenteredDialog.ConfirmAsync", handler);         // 先问
        Assert.Contains("tags.prune.confirmBody", handler);              // 问的那句带着颗数
        Assert.Contains("if (!confirmed) return;", handler);             // 不确认不动库
        Assert.Contains("ViewModel.PruneSingleItemTagsAsync", handler);  // 确认了才删
    }

    [Fact]
    public void TheViewModelCountsSingleItemTagsAndPrunesThroughTheRepository()
    {
        var vm = Code(ReadRepoFile(VmCs));
        // 计数与 GetAllTagsAsync 显示计数同尺：只有 Count == 1 的算
        Assert.Contains("Tags.Count(t => t.Count == 1)", vm);
        Assert.Contains("public bool HasSingleItemTags => SingleItemTagCount > 0", vm);
        var prune = MethodBody(vm, "public async Task<IReadOnlyList<string>> PruneSingleItemTagsAsync");
        Assert.False(prune.Length == 0, "TagsPageViewModel 少了清理委托方法");
        Assert.Contains("_repository.PruneSingleItemTagsAsync", prune);
        Assert.Contains("await LoadAsync()", prune);                     // 摘到东西才重载云（按钮随靶子清零消失）
    }

    [Fact]
    public void TheRepositoryPrunesByVisibleCountOneAndNeverDeletesTagRows()
    {
        var body = MethodBody(Code(ReadRepoFile(RepoTags)), "public async Task<IReadOnlyList<string>> PruneSingleItemTagsAsync");
        Assert.False(body.Length == 0, "ItemRepository.Tags.cs 少了批量清理写入出口");
        Assert.Contains("HAVING COUNT(i.id) = 1", body);                 // 口径＝非隐藏计数 1（与云显示同尺）
        Assert.Contains("DELETE FROM item_tags", body);                  // 只摘关联
        Assert.DoesNotContain("DELETE FROM tags", body);                 // tags 行永不删（孤儿由 INNER JOIN 挡）
        Assert.Contains("RebuildSearchTextAsync", body);                 // 索引跟着收
        Assert.Contains("auto_tagged = 0", body);                        // 来源位跟着清（v15·片357 同族）
        Assert.Contains("DataChangeHub.Notify(DataChangeKind.Items)", body);
    }
}
