#nullable enable
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Core.Sync;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「离线快照」的动作与回执（片381·P-335 ㉖「离线快照资料馆」）：star 卡右键 →
/// 把这颗 star 的 README 攒一份离线档并打开——GitHub 挂了/仓库没了也翻得到
/// （404 也不怕：盘上的旧档不抹）。
/// <para>档在＝直接开档（<see cref="ReadmeArchive.PathFor"/> 按条目 id 落档——后台轮转攒的、
/// 上次菜单拉的，全是同一颗档）；档不在＝<see cref="ReadmeArchiver.FetchOneAsync"/> 按需单发
/// （后台轮转按预算走，首轮全量攒齐要几十轮——用户点的那颗不该等轮转；单发与轮转同一条
/// per-row 路径，不另养一套）。</para>
/// <para>回执走主窗全局通知栏（<see cref="MainWindow.ShowSnapshotNotice"/>）：star 卡在搜索/
/// 文件夹/标签/隐藏等所有页面复用，回执挂在任何一页都会「在别的页点了看不见」，只有全局
/// 那一行是永远可见的落点。开成的那一发 ⛔ 另报一句——那颗档在编辑器里自己打开就是回执。</para>
/// </summary>
public static class ReadmeSnapshotActions
{
    public static async Task OpenOrFetchAsync(ItemCardViewModel vm)
    {
        // 虚拟行（热榜候选 Id=0）与启动器模式不写主库：菜单项的显隐判据（CanReadmeSnapshot）
        // 已挡住常规入口，这里再问一次是给将来的快捷键/命令面板入口留的护栏——入口多一条，判据不许少一道。
        if (vm is null || vm.Id <= 0 || vm.Type != ItemType.GitHubStar) return;

        try
        {
            var path = ReadmeArchive.PathFor(vm.Id);
            if (!File.Exists(path))
            {
                var outcome = await App.Services.GetRequiredService<ReadmeArchiver>()
                    .FetchOneAsync(vm.Id, CancellationToken.None);
                if (outcome == ReadmeFetchOutcome.NoReadme)
                {
                    App.MainWindow?.ShowSnapshotNotice(InfoBarSeverity.Informational,
                        LocMessage.Of("readme.snapshot.noReadme", vm.Title), 6000);
                    return;
                }
                if (outcome != ReadmeFetchOutcome.Archived || !File.Exists(path))
                {
                    // Failed＝网络/配额/未配 Token/行刚被删；Archived 却盘上没有＝理论不可达的护栏，
                    // 一样按「这次没拿到」收口（诚实：不说「已存好」却两手空空）。
                    App.MainWindow?.ShowSnapshotNotice(InfoBarSeverity.Warning,
                        LocMessage.Of("readme.snapshot.failed", vm.Title), 7000);
                    return;
                }
            }

            // 开档：手上是磁盘路径，先经 UriForPath 拼成 file:// URI 再递（P-236：裸路径 ⛔ 在
            // LauncherEx 射程——过得去协议闸门却进不了 TryExistingPath，最后落在「文件已不在」那句坏话上）。
            var (kind, message) = await LauncherEx.TryOpenDetailedAsync(LocalFileIdentity.UriForPath(path));
            if (kind != OpenFailure.None)
            {
                // 只退化不回报，就是点了没反应（LauncherEx 的纪律）：话走全局通知栏，
                // 成因详情（LauncherEx 已给的那句）进日志——回执槽只收表里的键。
                StarLog.Warn($"readme.snapshot：快照已存好但打开失败 (id={vm.Id}, {kind})：{message}");
                App.MainWindow?.ShowSnapshotNotice(InfoBarSeverity.Warning,
                    LocMessage.Of("readme.snapshot.openFailed", vm.Title), 7000);
            }
        }
        catch (Exception ex)
        {
            // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：说一句「这次没拿到」，库和盘上的档一根毫毛不动。
            StarLog.Error($"离线快照失败 (id={vm.Id})", ex);
            App.MainWindow?.ShowSnapshotNotice(InfoBarSeverity.Warning,
                LocMessage.Of("readme.snapshot.failed", vm.Title), 7000);
        }
    }
}
