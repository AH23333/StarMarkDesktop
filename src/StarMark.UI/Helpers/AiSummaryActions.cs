#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.UI.Services;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「AI 摘要」的宿主与回执（片385·P-337 ㉜）：条目卡右键 → 一句话「这项目/条目是干嘛的」。
/// <para>宿主＝<see cref="CenteredDialog.ShowContentAsync"/>（摘抄/版本笔记先例：卡片发的弹窗一律
/// 外部居中窗口——按主题着色・可拖动・dedupeKey 防重；⛔ ContentDialog，那是设置页上下文的宿主）。
/// 进度环「正在总结…」→ 结果两段式：content 引用由调用方持有，窗口开着就能从进度翻成结果。</para>
/// <para><b>一次性界面 ⛔ <see cref="Locale.Changed"/></b>：开窗那一刻念成品字（关掉重开即新语言句），
/// 不碰 LocaleSubscriptionPair 分母。未配 AI 时点开给「还没配好」回执（判据只在
/// <see cref="Abstractions.Ai.AiSettings.Problem"/>，⛔ 在菜单里判配置把入口藏起来——
/// 发现「有这个功能」比「配好了才能见」重要）。</para>
/// </summary>
public static class AiSummaryActions
{
    /// <summary>
    /// 打开这颗条目的 AI 摘要。入口判据（CanAiSummary）已挡住常规入口，这里再问一次是给
    /// 将来的快捷键/命令面板入口留的护栏——入口多一条，判据不许少一道
    /// （<see cref="ExcerptActions.ManageAsync"/> 同款口径）。
    /// </summary>
    public static async Task SummarizeAsync(XamlRoot? xamlRoot, ItemCardViewModel? vm)
    {
        if (xamlRoot is null) return;
        if (vm is null || vm.Id <= 0 || vm.IsLauncherMode) return;

        var service = App.Services.GetRequiredService<AiSummaryService>();
        try
        {
            await ShowAsync(xamlRoot, vm, service);
        }
        catch (Exception ex)
        {
            // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：打不开说一句，库里的东西一根毫毛不动。
            StarLog.Error($"打开 AI 摘要失败 (id={vm.Id})", ex);
        }
    }

    private static async Task ShowAsync(XamlRoot xamlRoot, ItemCardViewModel vm, AiSummaryService service)
    {
        var ring = new ProgressRing
        {
            IsActive = true, Width = 20, Height = 20,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var working = new TextBlock
        {
            FontSize = 12, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center,
            Text = Locale.T("ai.summary.working"),
        };
        var workingRow = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, Children = { ring, working },
        };
        var result = new TextBlock
        {
            FontSize = 13, TextWrapping = TextWrapping.Wrap,
            IsTextSelectionEnabled = true,            // 总结是拿来贴去别处的：可选中可复制
            Visibility = Visibility.Collapsed,
        };
        var content = new StackPanel { Spacing = 10, Children = { workingRow, result } };

        // 先开窗再算（dedupeKey 防同条目双开）：用户点下去立刻有回响，总结在开着窗的这一路上算完。
        var dialogTask = CenteredDialog.ShowContentAsync(
            LocMessage.Of("ai.summary.title", vm.Title),
            content,
            owner: WindowInterop.ResolveWindow(xamlRoot, App.MainWindow),
            dedupeKey: "aiSummary:" + vm.Id.ToString(),
            width: 520, height: 220,
            cancelText: LocMessage.Of("dialog.close"));

        var outcome = await service.SummarizeAsync(vm.Id, vm.Title, vm.Uri, vm.Description,
            CancellationToken.None);

        // 进度→结果两段式：窗口中途被关掉也只是更新一块已离线的元素，无害。
        ring.IsActive = false;
        workingRow.Visibility = Visibility.Collapsed;
        result.Text = outcome.Ok
            ? outcome.Text
            : outcome.Error?.Render() ?? Locale.T("ai.summary.blank");
        result.Visibility = Visibility.Visible;

        await dialogTask;
    }
}
