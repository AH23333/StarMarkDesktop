#nullable enable
using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions.I18n;
using StarMark.UI.Helpers;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Views;

/// <summary>
/// 「研究队列进度」组件（⑱・片377·P-331）：研究页那份进度的桌面摘要。
/// 纯进度摘要卡——研究页是工作台，组件只报进度（进度行＋进度条＋去研究页按钮＋空态），
/// 所以⛔ 不复用 <see cref="ItemGridWidget"/>，与今日 star 摘要同为自定义控件。
/// <para>进度行/空态的字由 <see cref="PasteCard"/> 现贴（VM 交「键＋实参」，复用
/// <c>page.research.*</c>——同一句话同一语义），换语言整卡重贴一遍就换好了；
/// 去研究页按钮那颗静态键走 <c>LocText.Key</c> 重贴名单自己跟。</para>
/// </summary>
public sealed partial class ResearchProgressWidget : UserControl
{
    public ResearchProgressWidgetViewModel ViewModel { get; }

    public ResearchProgressWidget(WidgetWindow host)
    {
        ViewModel = new ResearchProgressWidgetViewModel(host.Repository);

        InitializeComponent();

        ViewModel.Updated += PasteCard;
        // 换语言：进度行/空态全是现算读出口，读取即重算——整卡重贴即可（⛔ 重建组件）
        Locale.Changed += PasteCard;
        // 卸载即退订：组件会被反复创建/销毁，留着订阅会白跑
        Unloaded += (_, _) => { ViewModel.Dispose(); Locale.Changed -= PasteCard; };
        PasteCard();
    }

    /// <summary>卡/空态两块按 <see cref="ResearchProgressWidgetViewModel.HasQueue"/> 现状铺开。装载与换语言共用这一颗 ⇒ ⛔ 第二份念法。</summary>
    private void PasteCard()
    {
        var hasQueue = ViewModel.HasQueue;
        CardHost.Visibility = hasQueue ? Visibility.Visible : Visibility.Collapsed;
        EmptyHint.Visibility = hasQueue ? Visibility.Collapsed : Visibility.Visible;
        if (!hasQueue)
        {
            // 空态那句由 VM 交「键＋实参」，贴这一颗走重贴名单：换语言那一刻不必重建组件也能换字
            LocText.SetMessage(EmptyHint, ViewModel.EmptyState);
            return;
        }

        LocText.SetMessage(ProgressText, ViewModel.ProgressLine);
        QueueBar.Maximum = ViewModel.TotalCount;
        QueueBar.Value = ViewModel.DoneCount;
    }

    /// <summary>
    /// 去研究页＝唤起主窗并落在研究页：进度卡是摘要，工作台（入队/勾选/行链接）在研究页。
    /// <see cref="MainWindow.Present"/> 先把主窗带回眼前（组件窗在主窗之外），
    /// 再 <see cref="MainWindow.NavigateTo"/> 走侧栏同一条路由。
    /// </summary>
    private void Open_Click(object sender, RoutedEventArgs e)
    {
        App.MainWindow?.Present(false);
        App.MainWindow?.NavigateTo("research");
    }
}
