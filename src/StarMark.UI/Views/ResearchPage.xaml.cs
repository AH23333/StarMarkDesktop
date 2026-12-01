#nullable enable
using Microsoft.Extensions.DependencyInjection;
using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using StarMark.Abstractions.I18n;
using StarMark.UI.Helpers;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Views;

/// <summary>
/// 研究队列页面（P-312 第三刀·视图，片351）：⑦研究队列的「本周研究」工作台。
/// 行＝「研究 {repo}」待办（读面含已完成——「队列进度要数『研究过了』的」）；勾选＝研究过了，
/// 写路径与桌面待办组件同一条（SetDone＋Upsert，⛔ 另造第二条完成路）；链接点开＝URI 快照。
/// 空态与进度两句由 VM 交「键＋实参」，本页只负责贴（换语言的重贴归 LocText 那份名单）。
/// </summary>
public sealed partial class ResearchPage : Page
{
    public ResearchPageViewModel ViewModel { get; }

    public ResearchPage()
    {
        InitializeComponent();
        ViewModel = App.Services.GetRequiredService<ResearchPageViewModel>();
        ViewModel.PropertyChanged += OnEmptyHintChanged;
        ViewModel.PropertyChanged += OnProgressChanged;
        ApplyEmptyHint();
        ApplyProgress();
    }

    private void OnEmptyHintChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ResearchPageViewModel.EmptyHint)) ApplyEmptyHint();
    }

    private void OnProgressChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ResearchPageViewModel.ProgressLine)) ApplyProgress();
    }

    /// <summary>「没话了」也走这一颗门：SetMessage(… null) 把重贴名单那条一起摘掉，否则换语言把旧句子贴回来。</summary>
    private void ApplyEmptyHint() => LocText.SetMessage(EmptyHintText, ViewModel.EmptyHint);

    private void ApplyProgress() => LocText.SetMessage(ProgressText, ViewModel.ProgressLine);

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        // 每次进页现读：入队入口长在别的页的 star 卡上，这里不订广播去抖——
        // 「进来看一眼最新的队列」按导航拍刷新是页面族的既有形状（活动页同款）。
        ViewModel.LoadCommand.Execute(null);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.PropertyChanged -= OnEmptyHintChanged;
        ViewModel.PropertyChanged -= OnProgressChanged;
    }

    /// <summary>勾选＝研究过了（或取消）：交页 VM 的 Toggle（现取库行再写，与待办组件同一条路）。</summary>
    private void Toggle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { Tag: ResearchRowViewModel row })
            _ = ViewModel.ToggleCommand.ExecuteAsync(row);
    }

    /// <summary>点开＝按行上的 URI 快照去 GitHub 看（异常兜底与回执在 OpenUriAndReport 那一侧统一说）。</summary>
    private void RowLink_Click(object sender, RoutedEventArgs e)
    {
        if (sender is HyperlinkButton { Tag: string uri } && !string.IsNullOrEmpty(uri))
            ItemCardActions.OpenUriAndReport(uri);
    }
}
