#nullable enable
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Media;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Abstractions.Insights;
using StarMark.Integrations.Clipboard;
using StarMark.Core.Backup;
using StarMark.Core.Hotkeys;
using StarMark.Core.Insights;
using StarMark.Core.Performance;
using StarMark.UI.Helpers;
using Windows.UI;

namespace StarMark.UI.ViewModels;

/// <summary>
/// SettingsPageViewModel 的这一段——屏幕画布与热榜开关这一头：画布总开关、热键只读一览的文本从哪来，热榜两颗开关的即时联动也住这里。
/// <para>按访问面拆出来的 partial：<b>不持有任何状态</b>——字段与构造都住在主文件里，这里只放"同一件事的那几条出口"，好让主文件回到能一眼看完的尺寸。</para>
/// </summary>
public partial class SettingsPageViewModel
{

    /// <summary>
    /// 键位改了之后重算这几处（「保存快捷键」与「重试注册」两条路都调它，否则这里会显示旧键位）。
    /// <para>画布那一览、画布状态行、截屏状态行<b>三处都引用键位文本</b>，所以三处一起重算——
    /// 少带一处，那一处就会一直显示改之前的键，而"照着说明按，没反应"正是这类残骸的症状。</para>
    /// </summary>
    public void RefreshCanvasHotkeySheet()
    {
        CanvasHotkeyRows = new System.Collections.ObjectModel.ObservableCollection<StarMark.UI.Views.CanvasHotkeyRow>(
            BuildCanvasHotkeyRows());
        CanvasStatus = BuildCanvasStatus();
        CaptureStatus = BuildCaptureStatus();
    }

    /// <summary>
    /// 一张表生成十行，<b>每行两个字段</b>：动作名与键位各归各的列。
    /// <para>旧做法是拼成一条多行字符串（<c>$"{名字}　{键位}"</c>）。那样渲染出来的是<b>十个左对齐的段落</b>：
    /// 键位的起点跟着名字的长度跑，十行里没有一个共同的右界，卡片右侧那一大片始终空着——
    /// 这就是发起人点名的"文字全部挤在一起，而右侧却有很大空间"。分成两列之后名字吃掉剩余宽度，键位贴右缘，读起来才是一张表。</para>
    /// </summary>
    private IEnumerable<StarMark.UI.Views.CanvasHotkeyRow> BuildCanvasHotkeyRows()
        => HotkeyActions.Canvas.Select(a => new StarMark.UI.Views.CanvasHotkeyRow(HotkeyActions.DisplayName(a), HotkeyText(a)));

    private LocMessage? BuildCanvasStatus()
    {
        var open = HotkeyText(HotkeyActions.CanvasToggle);
        // 交出去的是「键＋那颗键位」：键位与文化无关（`CanvasService.BindingText` 那份），
        // 而"按哪颗键进画布"这句必须跟着语言走——原先是拼好的一句，换语言就钉在上一门。
        return CanvasEnabled
            ? LocMessage.Of("settings.extend.canvasOn", open)
            : LocMessage.Of("settings.extend.canvasOff", open);
    }

    /// <summary>
    /// 一条动作当前的键位文本。<b>整条链只有 <c>CanvasService.BindingText</c> 一份实现</b>：
    /// 设置页这一览、画布上那块 ⌨ 面板、还有"要先打开屏幕画布（××键…）"那句里引用的，都是它。
    /// 两处各判一次"没绑定时显示什么"，迟早有一处编出一个看着对、按下去没反应的键位（那正是这块面板要防的事）。
    /// </summary>
    private static string HotkeyText(string action) => StarMark.UI.Services.CanvasService.BindingText(action);

    partial void OnTrendingEnabledChanged(bool value)
    {
        if (_suppressTrendingApply) return;
        _settings.SaveTrendingEnabled(value);
        App.MainWindow?.ApplyTrendingNavVisibility(value);
        TrendingStatus = value
            ? LocMessage.Of("settings.extend.trendingOn")
            : LocMessage.Of("settings.extend.trendingOff");
        if (value) _ = AskTrendingGlanceAsync();
    }

    partial void OnTrendingGlanceEnabledChanged(bool value)
    {
        if (_suppressTrendingApply) return;
        _settings.SaveTrendingGlanceEnabled(value);
        TrendingStatus = value
            ? LocMessage.Of("settings.extend.glanceOnStatus")
            : LocMessage.Of("settings.extend.glanceOffStatus");
        // 组件即时跟上：这条广播就是各组件"数据变了重载一次"的既有通道，不必等重启、也不新写一套通知。
        // ✅P-44：这颗开关属于「设置」族——条目数据没变，声明了只收 Items 的订阅者不该被惊动；
        // 组件里听设置的就是今日速览那颗（热榜块显隐跟着它走），由它自己声明全收。
        StarMark.Abstractions.DataChangeHub.Notify(StarMark.Abstractions.DataChangeKind.Settings);
    }
}
