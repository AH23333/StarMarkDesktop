#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Abstractions.Updates;
using StarMark.Core.Updates;
using StarMark.UI.Helpers;

namespace StarMark.UI.ViewModels;

/// <summary>
/// SettingsPageViewModel 的这一段——「关于与更新」（批次 UE）：版本号、自动检查开关、上次检查的那句话。
/// <para>按访问面拆出来的 partial：构造与跨段共用的字段住在主文件里；这一段自己的可观察状态（两颗开关、状态行与本次会话的报告）与出口放在这一段，主文件只经它们回灌初值——"同一件事的那几条出口"聚在一处。</para>
/// <para>
/// 这一段最要紧的一条是<b>进页面不许顺手发请求</b>：这一屏打开时读的是上一次检查留在设置档里的那条答复
/// （<see cref="UpdateService.LastReport"/>，不联网）。否则"我只是想看一眼版本"就变成了每进一次设置页
/// 上一次网，而匿名配额每小时只有 60 次——用不了几次就会被对方限流，届时界面只能说"现在问不了"。
/// </para>
/// </summary>
public partial class SettingsPageViewModel
{
    /// <summary>「每天自动检查一次」那颗开关。默认开＝这条功能刚上线时的行为；关掉之后程序一次网也不上。</summary>
    [ObservableProperty] private bool _updateAutoCheckEnabled;

    /// <summary>「更新完成后弹说明卡」那颗开关（片280，默认开）。与上面那颗是两件事：关掉自动检查是
    /// "别自己上网问"，关掉这颗是"更新完了别拿说明卡打扰我"。记账不停（上一场跑的是哪一版照写），
    /// 所以关一阵子再打开，收到的仍是"刚装的那一版"的说明，而不是一张迟到好几版的卡。</summary>
    [ObservableProperty] private bool _updateShowChangelogEnabled;

    /// <summary>状态行（<b>只给界面读</b>：名字含 Status，因此不会被那次防抖整页保存当成待写项）。
    /// <para>批次 WI-65 片1 起它交的是<b>还没取词的</b>「键＋实参」：那句话的一半住在 <c>UpdatePolicy.Describe*</c>，
    /// 从前在这里先拼成字符串，换语言那一刻既没人重贴也没人重算 ⇒ 整行停在上一门语言（✅P-194 第一颗）。
    /// 贴上屏幕由本页那一拍走 <c>LocText.SetMessage</c>，取词发生在这一刻。</para></summary>
    [ObservableProperty] private LocMessage? _updateStatus;

    private bool _suppressUpdateApply;

    /// <summary>
    /// <b>这一次会话里真问过的那一发</b>（批次 VX）。只有它带着说明正文——<see cref="UpdateService.LastReport"/>
    /// 那一读是<b>从设置档重算的</b>，而正文不落盘（理由写在 <see cref="UpdateReport.Notes"/>），
    /// 所以重启后进这一屏看到的是同一句话、没有那一格折叠区。
    /// <para>界面因此不许把这一格当"上一次检查的存档"读：它是这一次答复的一部分，与那两颗出口按钮同一批。</para>
    /// </summary>
    private UpdateReport? _thisSessionReport;

    /// <summary>本机版本号。读不到就照实说"未知"——写 0.0.0 会让界面看着像一个很旧的版本。</summary>
    public string LocalVersionText => AppVersion.LocalDisplay;

    partial void OnUpdateAutoCheckEnabledChanged(bool value)
    {
        if (_suppressUpdateApply) return;
        ApplyUpdateAutoCheck(value);
    }

    /// <summary>按下去当场落盘（片280）。这颗开关没有定时器要重排：说明卡那一条每次出卡前现读这一格。</summary>
    partial void OnUpdateShowChangelogEnabledChanged(bool value)
    {
        if (_suppressUpdateApply) return;
        Updates().ShowChangelogEnabled = value;
    }

    /// <summary>
    /// 落盘 + <b>当场</b>把巡查表按新设置重排。
    /// <para>"关掉之后别再偷偷上网问"与"开着就别要我重启才生效"是同一条要求的两面，
    /// 与自动备份那颗开关完全同理（<see cref="AutoBackupScheduler"/>）。</para>
    /// </summary>
    private void ApplyUpdateAutoCheck(bool enabled)
    {
        Updates().AutoCheckEnabled = enabled;
        UpdateScheduler.Start(_settings, Updates());
        RefreshUpdateStatus();
    }

    private static UpdateService Updates() => App.Services.GetRequiredService<UpdateService>();

    /// <summary>问一次（他点了「立即检查」）。手动那一发绕过节奏，但同一个版本仍然只提醒一次。
    /// 回来的那一发顺手留在这一场里：<b>只有它带着这一版的说明正文</b>（批次 VX）。</summary>
    public async Task<UpdateReport> CheckForUpdatesAsync()
    {
        var report = await Updates().CheckAsync(manual: true);
        _thisSessionReport = report;
        return report;
    }

    /// <summary>
    /// 这一版的说明文字（<b>界面只读，不改</b>：markdown 的收敛在 Core 那一处，
    /// 这里再 <c>Replace</c> 一次就是开出第二份写法）。没有正文时给空串，那一格折叠区整个收起。
    /// </summary>
    public string ReleaseNotesText => _thisSessionReport?.Notes ?? string.Empty;

    /// <summary>
    /// 那一格折叠区出不出现。<b>判据只有"Core 这一次真给回了可读正文"这一条</b>：
    /// "有没有新版"那一格 Core 已经判过（不在"已经最新"那一格摊开改动），
    /// 而"对方压根没写说明"也是没有——摆一个点开是空的折叠区，与一颗点了没反应的按钮是同一种坏。
    /// </summary>
    public bool HasReleaseNotes => !string.IsNullOrWhiteSpace(ReleaseNotesText);

    /// <summary>这一版有没有东西可下：只有"确实有新版"才出现那颗「打开下载页」（判据在 Core，这里不重写）。</summary>
    public bool HasDownloadableRelease
        => Updates().LastReport() is { } report && UpdatePolicy.HasDownloadableRelease(report.Verdict);

    /// <summary>「打开下载页」要去的那个地址——<b>按配置里的仓库拼出来</b>，不是远端回的连接串。</summary>
    public string ReleasePageUrl => Updates().PageUrl(Updates().LastReport()?.RemoteTag);

    /// <summary>把状态行按当前存档重算一遍（进页面时、每次检查之后各走一次）。</summary>
    public void RefreshUpdateStatus()
    {
        UpdateStatus = BuildUpdateStatus();
        OnPropertyChanged(nameof(LocalVersionText));
        OnPropertyChanged(nameof(HasDownloadableRelease));
        // 那一格正文绑在 XAML 上（OneWay），得由这里报一声；它读的正是这一次带回来的那一发。
        OnPropertyChanged(nameof(ReleaseNotesText));
    }

    /// <summary>
    /// 那句状态：<b>开着就说清多久问一次、上一次问出了什么；关着就说清代价</b>（不再自己上网，
    /// 于是新版本只能靠他主动点那一下发现）。上一次的答案照 <see cref="UpdatePolicy.Describe"/> 原样念，
    /// 界面这里不另写一套措辞。
    /// </summary>
    private LocMessage BuildUpdateStatus()
    {
        var cadence = UpdateAutoCheckEnabled
            ? LocMessage.Of("upd.status.autoOn", UpdatePolicy.ProbeGapHours.ToString())
            : LocMessage.Of("upd.status.off");
        var last = Updates().LastReport();
        // 三段都交「键＋实参」：节奏那句、上次检查的相对时间、上一次问出的那句话——
        // 任何一段先念成字符串，换语言就只重贴外层，屏幕上剩半中半英（⛔ 在这里 Relative/Text 先 Render）。
        return last is null
            ? LocMessage.Of("upd.status.neverChecked", cadence)
            : LocMessage.Of("upd.status.lastCheck", cadence,
                DateTimeText.RelativeMessage(last.CheckedUtc.ToUnixTimeSeconds(), DateTimeOffset.Now, TimeZoneInfo.Local),
                last.Text);
    }

    /// <summary>
    /// 这一次检查没走到尽头（<see cref="UpdateService.CheckAsync"/> 已把绝大多数故障折成一句结局，
    /// 漏出来的这一种属意外）。界面必须当场说出来：留着上一次那句话会看着像"刚查过，还是那个答案"。
    /// </summary>
    public void ReportCheckCrash(Exception ex)
    {
        StarLog.Error("检查更新没走完", ex);
        UpdateStatus = LocMessage.Of("upd.status.checkCrash", ex.GetType().Name);
    }

    /// <summary>「打开下载页」那句返回值是"系统有没有找到能处理它的程序"，不接住它就是一次看不见的点击。
    /// <para>那句话的主人是 <c>LauncherEx</c>（它自己念完的 <c>string</c>），这一层接不住它的键——
    /// 只能走 <c>common.rawValue</c> 那道数据门原样交出去（<c>DialogWordGateTests</c> ⑧格逐颗点名；
    /// ⛔ 为它再立一颗「{0}」的行，那道门早有主人＝P-171 那一族）。</para></summary>
    public void ShowOpenReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return;
        UpdateStatus = LocMessage.Of("common.rawValue", reason);
    }

    private static UpdateApplier Apply() => App.Services.GetRequiredService<UpdateApplier>();

    /// <summary>
    /// 「立即更新」那一下（批次 UG-3，读数那一条批次 VW 补，发布时刻那一条批次 VZ 补）。
    /// <b>界面只递"上一次问出来的那一版"这一个事实的两个半边</b>：哪一版、以及它是什么时候发布的。
    /// 地址由 Core 按配置里的仓库拼，落点由 Core 按正在跑的这颗 exe 算——能被参数改动的东西就能被改成别的落点；
    /// 而发布时刻<b>不参与"去哪儿取、往哪儿写"的任何判断</b>，它只进"这份清单对不对得上这一版"那道算术。
    /// <paramref name="onBytes"/> 也不是第三个"事实"而是同一件事的读数：它只能被写进那一行字
    /// （有闸门钉着这条接线仍然只递这两样）。
    /// </summary>
    public Task<UpdateApplier.ApplyResult> ApplyUpdateAsync(
        Action<ApplyPhase> onPhase, Action<DownloadProgress> onBytes, CancellationToken ct)
    {
        // 两个值取自<b>同一份</b>答复：分两次读就可能配成"新标签＋旧时刻"那一对，
        // 而那一刻是清单新鲜度唯一的参照——配错了会把一份正常发布的清单判成"不是为这一版签的"。
        var report = Updates().LastReport();
        return Apply().ApplyAsync(report?.RemoteTag, onPhase, ct, onBytes: onBytes,
            releasePublishedUtc: report?.PublishedUtc);
    }

    /// <summary>走到哪一步的那行字：措辞出自 <see cref="UpdatePolicy"/>，界面这一侧一个字都不抄。</summary>
    public void ShowApplyPhase(ApplyPhase phase) => UpdateStatus = UpdatePolicy.Describe(phase);

    /// <summary>
    /// 下载期间的读数（批次 VW）。<b>这一句不许变成结局</b>：它写的是"已下多少"，而 <c>Percent</c> 自己压不到 100；
    /// 措辞同样出自 <see cref="UpdatePolicy"/>，界面不另拼一份数字写法（P-122 那一族：两处写法迟早漂成两种读数）。
    /// </summary>
    public void ShowDownloadProgress(DownloadProgress progress) => UpdateStatus = UpdatePolicy.Describe(progress);

    /// <summary>没装成的那句：原样念各步已有的那一句（不许在这里补一句"没关系"把它抹平，#232）。</summary>
    public void ShowApplyResult(UpdateApplier.ApplyResult result)
        => UpdateStatus = result.Sentence ?? UpdatePolicy.Describe(result.Status);

    /// <summary>他自己掐掉那一发：这不是失败，那句也不许写成失败（什么都没改，出口还在同一颗按钮上）。</summary>
    public void ShowApplyCancelled() => UpdateStatus = UpdatePolicy.UpdateCancelledSentence;

    /// <summary>
    /// 这条链漏出来的一种（编排本身不该有；与检查那侧同一口径）：当场说出来，
    /// 留着上一行"正在摊开…"会看着像还在跑，而那颗按钮已经回到「立即更新」了。
    /// </summary>
    public void ReportApplyCrash(Exception ex)
    {
        StarLog.Error("更新没走完", ex);
        UpdateStatus = LocMessage.Of("upd.status.applyCrash", ex.GetType().Name);
    }

    /// <summary>
    /// 回灌只读那三格：<b>不因为"显示"而去起停定时器、也不落盘</b>（否则每次打开设置页都把巡查表收掉再起，
    /// 与自动备份、护眼那两条同一口径）。
    /// </summary>
    public void BackfillUpdateState()
    {
        _suppressUpdateApply = true;
        UpdateAutoCheckEnabled = Safe(() => _settings.LoadUpdateState().AutoCheckEnabled, true, "自动检查更新");
        UpdateShowChangelogEnabled = Safe(() => _settings.LoadUpdateState().ShowChangelogEnabled, true, "更新完成弹说明卡");
        _suppressUpdateApply = false;
        RefreshUpdateStatus();
    }
}
