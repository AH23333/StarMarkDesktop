#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「加入研究队列」的动作与回执（片303·P-312 第二刀）：star 卡右键 → 取真入库的 star →
/// <see cref="StarMark.Core.Widgets.ResearchQueueService.EnqueueAsync"/>。回执走主窗全局通知栏
/// （<see cref="MainWindow.ShowResearchNotice"/>）：star 卡在搜索/文件夹/标签/隐藏等所有页面复用，
/// 回执挂在任何一页都会「在别的页点了看不见」，只有全局那一行是永远可见的落点。
/// <para>入队幂等已在服务层（重复入队返 null）；这一层只把「成了／已在队列」翻成两句不同的话。</para>
/// </summary>
public static class ItemResearchActions
{
    public static async Task EnqueueAsync(ItemCardViewModel vm)
    {
        // 虚拟行（热榜候选 Id=0）与启动器模式不写主库：菜单项的显隐判据（CanEnqueueResearch）
        // 已挡住常规入口，这里再问一次是给将来的快捷键/命令面板入口留的护栏——入口多一条，判据不许少一道。
        if (vm is null || vm.Id <= 0 || vm.Type != ItemType.GitHubStar) return;

        var services = App.Services;
        try
        {
            var star = await services.GetRequiredService<IItemRepository>()
                .GetByIdAsync(vm.Id, CancellationToken.None);
            if (star is null || star.Type != ItemType.GitHubStar) return;   // 刚被同步删掉的行：安静退出

            var todo = await services.GetRequiredService<StarMark.Core.Widgets.ResearchQueueService>()
                .EnqueueAsync(star);
            App.MainWindow?.ShowResearchNotice(
                todo is not null ? InfoBarSeverity.Success : InfoBarSeverity.Informational,
                todo is not null ? LocMessage.Of("card.research.queued", star.Title)
                                 : LocMessage.Of("card.research.alreadyQueued", star.Title),
                5000);
        }
        catch (Exception ex)
        {
            StarLog.Error("加入研究队列失败", ex);
            App.MainWindow?.ShowResearchNotice(InfoBarSeverity.Warning, LocMessage.Of("card.research.failed"), 7000);
        }
    }
}
