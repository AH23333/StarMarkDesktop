#nullable enable
using System;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片400 的形状门（坑 #1198）：真机日志两轮命中「<c>Tags.Clear()</c> 发的 Reset 撞上正在量/排的
/// <c>ItemsRepeater</c> → COMException 0x80004005（E_FAIL）」，且那颗 Clear 原先住在 try 外——
/// 异常一抛 <c>IsLoading</c> 就永卡 true、异常直冲全局拦截。修法＝标签云那条链上<b>所有</b>会动云的
/// 触发点延迟到 UI 消息队列末尾（与 chip 三面同款纪律・坑 #36 族）＋ Clear 挪进 try（残路降级成
/// 「加载失败」那行）。本类钉形状：延迟包住的必须是<b>真动作</b>（⛔ 空队），且档内计数钉住
/// 「没有第六处裸奔的 Execute」。
/// </summary>
public sealed class TagCloudReloadDeferralGateTests
{
    private const string TagsCs = "src/StarMark.UI/Views/TagsPage.xaml.cs";
    private const string VmCs = "src/StarMark.UI/ViewModels/TagsPageViewModel.cs";
    private const string SearchCs = "src/StarMark.UI/MainWindow.Search.cs";

    private const string DeferredLoad = "TryEnqueue(() => ViewModel.LoadCommand.Execute(null))";

    /// <summary>页内五处重载（构造、主题切换、OnNavigatedTo、卡片摘标签后、卡片加标签后）逐一延迟；
    /// 档内 <c>LoadCommand.Execute</c> 总数＝五＝延迟数——多出来的一处就是裸奔的第六处。</summary>
    [Fact]
    public void EveryCloudReloadOnTheTagsPageDefersToTheQueueTail()
    {
        var code = Code(ReadRepoFile(TagsCs));
        Assert.Equal(5, Count(code, DeferredLoad));
        Assert.Equal(5, Count(code, "LoadCommand.Execute"));
        var ctor = MethodBody(code, "public TagsPage()");
        Assert.Equal(2, Count(ctor, DeferredLoad));   // 构造那一拍＋主题切换那一拍都住在构造里
        foreach (var anchor in new[]
        {
            "protected override void OnNavigatedTo",
            "private void Card_TagRemoveRequested",
            "private void Card_TagAddRequested",
        })
        {
            var body = MethodBody(code, anchor);
            Assert.Contains(DeferredLoad, body, StringComparison.Ordinal);   // 排进队里的是真动作，⛔ 空队
        }
    }

    /// <summary>清理单条目标签的确认流：确认之后那一次动云同样走队列尾（确认窗收尾那一拍布局还在抖）。</summary>
    [Fact]
    public void ThePruneReloadAlsoDefersPastTheDialogDismissal()
    {
        var handler = MethodBody(Code(ReadRepoFile(TagsCs)), "private async void PruneSingleItemTags_Click");
        Assert.Contains("TryEnqueue(() => _ = ViewModel.PruneSingleItemTagsAsync", handler, StringComparison.Ordinal);
    }

    /// <summary>数据变更广播刷当前页：标签页那一臂也延迟（同一颗云、同一种撞法）。</summary>
    [Fact]
    public void TheDataChangeRefreshDefersTheTagsPageReload()
    {
        var body = MethodBody(Code(ReadRepoFile(SearchCs)), "private void RefreshCurrentPageForData");
        Assert.Contains("DispatcherQueue.TryEnqueue(() => tp.ViewModel.LoadCommand.Execute(null))", body, StringComparison.Ordinal);
    }

    /// <summary>残路兜底：Clear 挪进 try 之后，万一 Reset 仍被原生侧回 E_FAIL，降级成「加载失败」那行
    /// ＋<c>finally</c> 复位 <c>IsLoading</c>——⛔ 再把 IsLoading 永卡 true 加异常直冲全局拦截。</summary>
    [Fact]
    public void TheClearSitsInsideTheTrySoAResidualFailureDegrades()
    {
        var load = MethodBody(Code(ReadRepoFile(VmCs)), "private async Task LoadAsync()");
        var iTry = load.IndexOf("try", StringComparison.Ordinal);
        var iClear = load.IndexOf("Tags.Clear()", StringComparison.Ordinal);
        Assert.True(iTry >= 0 && iClear > iTry, "Tags.Clear() 必须住在 try 体内（坑 #1198 的降级半边）");
        Assert.Contains(@"""common.loadFailed""", load, StringComparison.Ordinal);
        Assert.Contains("IsLoading = false;", load, StringComparison.Ordinal);   // finally 那半边还在
    }
}
