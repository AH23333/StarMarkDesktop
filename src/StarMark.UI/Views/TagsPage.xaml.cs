#nullable enable
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using StarMark.Abstractions.I18n;
using StarMark.UI.Helpers;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Views;

public sealed partial class TagsPage : Page
{
    public TagsPageViewModel ViewModel { get; }

    public TagsPage()
    {
        InitializeComponent();
        ViewModel = App.Services.GetRequiredService<TagsPageViewModel>();
        // 空态那句由 VM 交「键＋实参」，本页只负责贴（换语言的重贴归 LocText 那份名单，⛔ 再造一位主人）。
        ViewModel.PropertyChanged += OnEmptyHintChanged;
        ApplyEmptyHint();
        // 坑 #1198：动云（Clear 给活着的 ItemsRepeater 发 Reset）必须躲开它正在量/排的那一拍——
        // 导航切换、主题应用、弹窗收尾时同步 Clear 会被原生侧回 E_FAIL（COMException 0x80004005）。
        // 与 chip 那三面同款纪律（坑 #36 族）：重载一律延迟到 UI 消息队列末尾。
        DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() => ViewModel.LoadCommand.Execute(null));
        // 主题切换后重载标签云，让按主题明度计算的标签颜色随之刷新
        ActualThemeChanged += (_, _) => DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() => ViewModel.LoadCommand.Execute(null));
    }

    private void OnEmptyHintChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TagsPageViewModel.EmptyHint)) ApplyEmptyHint();
    }

    /// <summary>「没话了」也走这一颗门：SetMessage(… null) 把重贴名单那条一起摘掉，否则换语言把旧句子贴回来。</summary>
    private void ApplyEmptyHint() => LocText.SetMessage(EmptyHintText, ViewModel.EmptyHint);

    /// <summary>那颗 VM 是<b>单例</b>而本页每次导航新建：挂着不摘＝每进一次本页多留一份订阅（坑表 #386 那一族）。</summary>
    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.PropertyChanged -= OnEmptyHintChanged;
    }

    private static StarMark.Abstractions.IItemRepository GetRepo()
        => App.Services.GetRequiredService<StarMark.Abstractions.IItemRepository>();

    private static StarMark.UI.ViewModels.MainViewModel GetMain()
        => App.Services.GetRequiredService<StarMark.UI.ViewModels.MainViewModel>();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() => ViewModel.LoadCommand.Execute(null));
        if (e.Parameter is string tag && !string.IsNullOrWhiteSpace(tag))
        {
            _ = ViewModel.FilterByTagAsync(tag);
        }
    }

    private void Tag_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tagName)
            _ = ViewModel.ToggleTagCommand.ExecuteAsync(tagName);
    }

    // ───────── 标签筛选 chips（数据来自全局 Main.GlobalTagFilters）─────────

    /// <summary>移除一枚已选标签。延迟到 UI 消息队列末尾执行——直接在此 Click 内同步从
    /// ItemsRepeater 的 ItemsSource（GlobalTagFilters）移除会触发 WinUI 3 重入崩溃
    /// （被点的元素仍在视觉树中正被测量，且移除最后一枚 chip 会让父容器折叠）——
    /// 与 SearchPage/FolderTreePage 同款延迟（坑 #36 同族）。</summary>
    private void RemoveFilterChip_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tagName })
            DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() => _ = ViewModel.ToggleTagCommand.ExecuteAsync(tagName));
    }

    /// <summary>一键清除全部标签筛选，同一颗延迟门（同上）。</summary>
    private void ClearFilters_Click(object sender, RoutedEventArgs e)
    {
        DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() => _ = ViewModel.ClearFiltersCommand.ExecuteAsync(null));
    }

    /// <summary>「清理单条目标签」入口（片380）：先过确认弹窗，确认了才动库——破坏性动作
    /// （命中的标签从各自条目上摘掉、不可撤销），入口本身只负责「问」；去重键防连点开两颗确认窗。
    /// 摘完云由 <c>PruneSingleItemTagsAsync</c> 内部重载（清理按钮随靶子清零自行消失）。</summary>
    private async void PruneSingleItemTags_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SingleItemTagCount == 0) return;
        var confirmed = await CenteredDialog.ConfirmAsync(
            LocMessage.Of("tags.prune.confirmTitle"),
            LocMessage.Of("tags.prune.confirmBody", ViewModel.SingleItemTagCount),
            LocMessage.Of("tags.prune.primary"),
            LocMessage.Of("dialog.cancel"),
            App.MainWindow,
            "tags.prune.confirm");
        if (!confirmed) return;
        // 坑 #1198 同族：确认窗收尾那一拍布局还在抖，摘完标签的重载同样走队列尾。
        DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() => _ = ViewModel.PruneSingleItemTagsAsync(CancellationToken.None));
    }

    private void Card_OpenRequested(object sender, long itemId)
    {
        // 与主窗一致：本地文件虚拟条目（Id=0）须按视图模型 Uri 打开。
        if (sender is Controls.ItemCard { ViewModel: { } vm }) { ItemCardActions.Open(this.XamlRoot, vm); return; }
        ItemCardActions.Open(this.XamlRoot, itemId);
    }

    private void Card_EditNoteRequested(object? sender, ViewModels.ItemCardViewModel vm)
        => ItemCardActions.EditNote(this.XamlRoot, vm);

    private void Card_EditTagsRequested(object? sender, ViewModels.ItemCardViewModel vm)
        => ItemCardActions.EditTags(this.XamlRoot, vm);

    private async void Card_HideRequested(object? sender, ViewModels.ItemCardViewModel vm)
    {
        await ItemCardActions.ToggleHidden(this.XamlRoot, vm);
    }

    private void Card_PinRequested(object? sender, ViewModels.ItemCardViewModel vm)
        => ItemCardActions.TogglePin(vm);

    private void Card_CopyLinkRequested(object? sender, ViewModels.ItemCardViewModel vm)
        => ItemCardActions.CopyUri(vm);

    private void Card_OpenLocationRequested(object? sender, ViewModels.ItemCardViewModel vm)
        => ItemCardActions.OpenLocation(vm);

    private void Card_TagFilterRequested(object? sender, (ViewModels.ItemCardViewModel VM, string Tag) e)
        => App.MainWindow?.NavigateTo("tags", e.Tag);

    private void Card_TagRemoveRequested(object? sender, (ViewModels.ItemCardViewModel VM, string Tag) e)
    {
        ItemCardActions.RemoveTag(this.XamlRoot, e.VM, e.Tag);
        DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() => ViewModel.LoadCommand.Execute(null));
    }

    private void Card_TagAddRequested(object? sender, ViewModels.ItemCardViewModel vm)
    {
        ItemCardActions.AddTag(this.XamlRoot, vm);
        DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() => ViewModel.LoadCommand.Execute(null));
    }
}