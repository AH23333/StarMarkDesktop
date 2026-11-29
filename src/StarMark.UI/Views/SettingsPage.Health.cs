#nullable enable
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions.I18n;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Views;

/// <summary>
/// 设置页健康报告「Star 活跃度」签 → 点进那一档的清单对话框（片314·P-314 第七刀：画像过滤入口）。
/// <para>为什么是 ContentDialog 而不是另立一页：这一扇是「报告点进明细」——名单来自健康报告那一次
/// 快照（<see cref="SettingsPageViewModel.Health"/> 的 <c>ActivityGroups</c>：报告产出侧单遍分型・
/// 同一只钟，签上的读数与名单长度<b>构造上相等</b>），看完即关、不进导航栈；主窗口上下文里
/// <c>ContentDialog</c> 也没有小组件窗口那种被窗口边界裁掉的问题（<c>CenteredDialog</c> 的告诫
/// 只针对组件窗口）。分型现算不落库＝这条路上<b>没有 SQL</b>：过滤在报告产出侧的内存里完成。</para>
/// <para>清单是<b>一次性界面</b>：开对话框那一刻按当前语言念成品字（行模型在 VM 侧念好——
/// <see cref="SettingsPageViewModel.BuildActivityRows"/>），⛔ 挂 <c>Locale.Changed</c> 重念——
/// 关掉重开就是新语言的一句（同诊断行那一族）。</para>
/// </summary>
public sealed partial class SettingsPage
{
    /// <summary>签的点击入口（签数据＝<see cref="ActivityChip"/>；签模板在 SettingsPage.xaml 那排 ItemsRepeater 里）。</summary>
    private async void OnActivityChipClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ActivityChip chip })
            await ShowActivityListAsync(chip);
    }

    private async Task ShowActivityListAsync(ActivityChip chip)
    {
        // 名单照报告快照现念（BuildActivityRows 只做念法：分型阈值、SQL 都不在这一侧）。
        // 签在读数 > 0 时才会出现；这里空表只防「报告换血那一瞬点在旧签上」——没名单就不弹窗。
        var rows = ViewModel.BuildActivityRows(chip.Activity);
        if (rows.Count == 0) return;
        var dialog = new ContentDialog
        {
            // 标题＝「哪一档的仓库（几颗）」：档名经 ActivityNames（六键共用），几颗读名单长度
            // （＝签上的读数，同一次快照）。行是成品字（VM 念好），模板里的绑定 OneTime 即可。
            Title = LocMessage.Of("health.activity.listTitle",
                ActivityNames.NameOf(chip.Activity), rows.Count).Render(),
            Content = new ListView
            {
                ItemsSource = rows,
                ItemTemplate = (DataTemplate)Resources["ActivityRepoRowTemplate"],
                SelectionMode = ListViewSelectionMode.None,
                MaxHeight = 460,
            },
            CloseButtonText = Locale.T("dialog.close"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
        };
        await dialog.ShowAsync();
    }
}
