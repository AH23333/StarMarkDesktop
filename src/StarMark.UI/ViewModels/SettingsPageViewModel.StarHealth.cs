#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.UI.Helpers;

namespace StarMark.UI.ViewModels;

/// <summary>
/// SettingsPageViewModel 的这一段——GitHub Star 巡检那一头（片298·P-309 第二刀：界面出面）。
/// 巡检引擎（分型落库）随同步/启动自跑，这里只做三件事：报四桶读数（归档/已取消星/已删除/待探明）、
/// 给「已探明失联」的那一键清、给「留作纪念」的那一键软删除（片358·P-309 第五刀·软删除㉞）。
/// <para>按访问面拆出来的 partial：<b>不持有构造</b>——字段上下文与 <c>_repository</c> 都住在主文件里，
/// 与 <c>SettingsPageViewModel.StaleBookmarks</c> 同一拆法。</para>
/// <para>处置口径＝片297 引擎刀定的那半步保守：两键都只动<b>探针确证过</b>的失联行
/// （已取消星＋已删除），「待探明」的失联行不掺——成因没探清就处置，等于把「说不清」当「没问题」。
/// 旧行身上挂着标签与笔记，「源里没了」与「该删」不是同一件事（与失联书签那一卡同一拍板）；
/// 嫌「删」重的，走「留作纪念」：行转为「曾 star」纪念条目，笔记标签不丢、不再计入 star 口径，
/// 哪天重新 star 自动复活（类型翻转的全链理由见 <c>ItemRepository.Health</c> 那一侧）。</para>
/// </summary>
public partial class SettingsPageViewModel
{
    /// <summary>那句读数（含「读不到库」的坏消息）；<b>空＝还没数过</b>。非空就一定显示。</summary>
    [ObservableProperty] private LocMessage? _starHealthStatus;

    /// <summary>有没有可一键清的「已探明失联」行（那颗「清掉这些行」按钮的可见性）。</summary>
    [ObservableProperty] private bool _hasProbedStaleStars;

    /// <summary>
    /// 那句话该不该显示。<b>与 <see cref="HasProbedStaleStars"/> 刻意分开</b>：把说明的可见性绑在
    /// 「有没有可删的行」上，「数失败了」那句就会跟着按钮一起被藏起来——点了按钮既没反应也没人说话
    /// （与 <see cref="SettingsPageViewModel.StaleBookmarks"/> 那颗 <c>HasStaleBookmarksNotice</c> 同一教训）。
    /// </summary>
    public bool HasStarHealthNotice => StarHealthStatus is not null;

    partial void OnStarHealthStatusChanged(LocMessage? value)
        => OnPropertyChanged(nameof(HasStarHealthNotice));

    /// <summary>
    /// 数一遍巡检分型（进设置页与清完之后各跑一次）。分型由巡检器随同步/启动自跑落库，
    /// 这里只读计数——<b>⛔ 替巡检做决定</b>：这一格说「现在各档有几条」，不悄悄改任何一位。
    /// </summary>
    public async Task RefreshStarHealthAsync()
    {
        if (_repository is not { } repo)
        {
            StarHealthStatus = null;
            HasProbedStaleStars = false;
            return;
        }
        try
        {
            var counts = await repo.GetStarHealthCountsAsync(CancellationToken.None);
            HasProbedStaleStars = counts.Unstarred + counts.Dead > 0;
            StarHealthStatus = LocMessage.Of("settings.extend.starHealthCount",
                counts.Archived, counts.Unstarred, counts.Dead, counts.StaleUnprobed);
        }
        catch (Exception ex)
        {
            StarLog.Error("统计 Star 巡检读数失败", ex);
            HasProbedStaleStars = false;
            StarHealthStatus = LocMessage.Of("settings.extend.staleCountFailed", ex.Message);
        }
    }

    /// <summary>
    /// 一键清掉「已探明的失联 Star 行」（已取消星＋已删除）。<b>先报条数再确认</b>（一次点掉几十行
    /// 而没有回看的机会，等于把「清理」做成第二个缺陷），删完重数一遍——留着上一轮的读数就是新的一份假话。
    /// 待探明的失联行不掺进这一键（口径见类注），正文里把这一点说给用户。
    /// </summary>
    [RelayCommand]
    private async Task CleanStarHealthAsync()
    {
        if (_repository is not { } repo) return;

        int count;
        try
        {
            var counts = await repo.GetStarHealthCountsAsync(CancellationToken.None);
            count = counts.Unstarred + counts.Dead;
        }
        catch (Exception ex)
        {
            StarLog.Error("统计 Star 巡检读数失败", ex);
            App.MainWindow?.ShowError(LocMessage.Of("settings.local.cleanFailedTitle"),
                LocMessage.Of("common.rawValue", ex.Message));
            return;
        }
        if (count == 0)
        {
            await RefreshStarHealthAsync();
            return;
        }
        if (!await CenteredDialog.ConfirmAsync(
                LocMessage.Of("settings.local.cleanRowsTitle"),
                LocMessage.Of("settings.extend.starHealthCleanBody", count),
                LocMessage.Of("settings.local.cleanRowsGo"), LocMessage.Of("settings.local.cleanRowsKeep"),
                dedupeKey: "clean-star-health")) return;
        try
        {
            var removed = await repo.DeleteProbedStaleStarsAsync(CancellationToken.None);
            App.MainWindow?.ShowNotice(
                removed > 0 ? LocMessage.Of("settings.local.clearedTitle") : LocMessage.Of("settings.local.nothingLeftTitle"),
                removed > 0 ? LocMessage.Of("settings.extend.starHealthClearedBody", removed)
                            : LocMessage.Of("settings.local.nothingLeftBody"));
        }
        catch (Exception ex)
        {
            StarLog.Error("清理已探明的失联 Star 失败", ex);
            App.MainWindow?.ShowError(LocMessage.Of("settings.local.cleanFailedTitle"),
                LocMessage.Of("common.rawValue", ex.Message));
        }
        await RefreshStarHealthAsync();
    }

    /// <summary>
    /// 把「已探明的失联 Star 行」转为「曾 star」纪念条目（片358·P-309 第五刀·软删除㉞）：
    /// 行一根毫毛不删，类型翻成纪念条目——标签笔记不丢、star 口径的对账/巡检/计数自动出域，
    /// 用户重新 star 时经同步 conflict 臂自动复活（复活链见类注）。编排照
    /// <see cref="CleanStarHealthAsync"/> 的拍板形：先报条数再确认，转完重数一遍。
    /// 批量处置与「清掉」同一先例：<b>不逐行记活动</b>（巡检卡读数就是回执）。
    /// </summary>
    [RelayCommand]
    private async Task SoftDeleteStarHealthAsync()
    {
        if (_repository is not { } repo) return;

        int count;
        try
        {
            var counts = await repo.GetStarHealthCountsAsync(CancellationToken.None);
            count = counts.Unstarred + counts.Dead;
        }
        catch (Exception ex)
        {
            StarLog.Error("统计 Star 巡检读数失败", ex);
            App.MainWindow?.ShowError(LocMessage.Of("settings.local.cleanFailedTitle"),
                LocMessage.Of("common.rawValue", ex.Message));
            return;
        }
        if (count == 0)
        {
            await RefreshStarHealthAsync();
            return;
        }
        if (!await CenteredDialog.ConfirmAsync(
                LocMessage.Of("settings.extend.starHealthSoftDeleteTitle"),
                LocMessage.Of("settings.extend.starHealthSoftDeleteBody", count),
                LocMessage.Of("settings.extend.starHealthSoftDeleteGo"), LocMessage.Of("settings.local.cleanRowsKeep"),
                dedupeKey: "softdelete-star-health")) return;
        try
        {
            var memorialized = await repo.SoftDeleteProbedStaleStarsAsync(CancellationToken.None);
            App.MainWindow?.ShowNotice(
                memorialized > 0 ? LocMessage.Of("settings.extend.starHealthSoftDeletedTitle") : LocMessage.Of("settings.local.nothingLeftTitle"),
                memorialized > 0 ? LocMessage.Of("settings.extend.starHealthSoftDeletedBody", memorialized)
                                 : LocMessage.Of("settings.local.nothingLeftBody"));
        }
        catch (Exception ex)
        {
            StarLog.Error("软删除已探明的失联 Star 失败", ex);
            App.MainWindow?.ShowError(LocMessage.Of("settings.local.cleanFailedTitle"),
                LocMessage.Of("common.rawValue", ex.Message));
        }
        await RefreshStarHealthAsync();
    }
}
