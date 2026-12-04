#nullable enable
using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions.I18n;
using StarMark.Core.Widgets;
using StarMark.UI.Helpers;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Views;

/// <summary>
/// 「今日 star 摘要」组件（⑱・片376·P-330 谱⑱头牌）：每天翻一颗被遗忘的 star。
/// 单卡摘要形——格族（标签/剪贴板/活动/置顶/Release）是列表形，这里是「今天这一颗」，
/// 所以⛔ 不复用 <see cref="ItemGridWidget"/>，与今日速览（Glance）同为自定义控件。
/// <para>卡上所有字由 <see cref="PasteCard"/> 现贴：卡 VM 的属性是<b>现算读出口</b>（构造那一刻
/// 不折字），换语言整卡重贴一遍就换好了（卡对象不换、不闪白）；两颗静态键（顶签/打开按钮）
/// 走 <c>LocText.Key</c> 重贴名单自己跟。</para>
/// </summary>
public sealed partial class DailyStarWidget : UserControl
{
    public DailyStarWidgetViewModel ViewModel { get; }

    public DailyStarWidget(WidgetWindow host)
    {
        ViewModel = new DailyStarWidgetViewModel(
            host.Repository, host.Storage, host.InstanceId, host.Kind);

        InitializeComponent();

        ViewModel.Card.CollectionChanged += (_, _) => PasteCard();
        // 换语言：卡的显示串与证据行全是现算读出口，读取即重算——整卡重贴即可（⛔ 重建组件）
        Locale.Changed += PasteCard;
        // 卸载即退订：组件会被反复创建/销毁，留着订阅会白跑
        Unloaded += (_, _) => { ViewModel.Dispose(); Locale.Changed -= PasteCard; };
        PasteCard();
    }

    /// <summary>卡/空态两块按 <see cref="DailyStarWidgetViewModel.Card"/> 现状铺开。装载与换语言共用这一颗 ⇒ ⛔ 第二份念法。</summary>
    private void PasteCard()
    {
        var hasCard = ViewModel.Card.Count > 0;
        CardHost.Visibility = hasCard ? Visibility.Visible : Visibility.Collapsed;
        EmptyHint.Visibility = hasCard ? Visibility.Collapsed : Visibility.Visible;
        if (!hasCard)
        {
            // 空态那句由 VM 交「键＋实参」，贴这一颗走重贴名单：换语言那一刻不必重建组件也能换字
            LocText.SetMessage(EmptyHint, ViewModel.EmptyState);
            return;
        }

        var card = ViewModel.Card[0];
        GlyphText.Text = card.Glyph;
        TitleText.Text = card.TitleText;
        SubtitleText.Text = card.SubtitleText;
        SubtitleText.Visibility = card.HasSubtitle ? Visibility.Visible : Visibility.Collapsed;
        DescriptionText.Text = card.Description ?? string.Empty;
        DescriptionText.Visibility = card.HasDescription ? Visibility.Visible : Visibility.Collapsed;
        StarsText.Text = card.StarsText;
        StarsText.Visibility = card.HasStars ? Visibility.Visible : Visibility.Collapsed;
        // 证据行（「从未打开过」／「上次打开 x 天前」）交键＋实参（Relative 那颗由 VM 折好）
        LocText.SetMessage(EvidenceText, card.Evidence);
    }

    /// <summary>
    /// 打开 = 条目卡的完整打开路径（<see cref="ItemCardActions"/> 现查分流＋last_opened_at
    /// 埋点内建——待办/剪贴板行那种类型分流它都会处理，GitHub star 走 URI 启动）。
    /// 点完就地重载一次：<c>TouchOpenedAsync</c> 刻意不发数据广播（P-325 三个「不」），
    /// 不重载的话证据行还停在「上次打开 90 天前」——刚点开的这颗明明是「刚刚」。
    /// 日锚钉着，重载不翻牌（「每天翻一颗」＝当天不许翻第二颗）。
    /// </summary>
    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.Card.Count == 0) return;
        ItemCardActions.Open(this.XamlRoot, new ItemCardViewModel(ViewModel.Card[0].GetItem()));
        _ = ViewModel.LoadAsync();
    }
}
