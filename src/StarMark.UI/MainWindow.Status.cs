#nullable enable
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Windowing;
using Microsoft.UI;
using Windows.Foundation;
using Windows.Graphics;
using WinRT.Interop;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Abstractions.Language;
using StarMark.Core.Capture;
using StarMark.Core.Hotkeys;
using StarMark.Core.Sync;
using StarMark.Core.Widgets;
using StarMark.Integrations.SystemTray;
using StarMark.UI.Helpers;
using StarMark.UI.Services;
using StarMark.UI.ViewModels;
using StarMark.UI.Views;

namespace StarMark.UI;

/// <summary>
/// MainWindow 的这一段——状态与同步这一头：小圆点的种类、工具条投影、错误/提示的可见回执，以及同步的取消。
/// <para>按访问面拆出来的 partial：<b>不持有任何状态</b>——字段与构造都住在主文件里，这里只放"同一件事的那几条出口"，好让主文件回到能一眼看完的尺寸。</para>
/// </summary>
public sealed partial class MainWindow
{

    private enum StatusKind
    {
        Caution,
        Success,
    }

    /// <summary>
    /// 共享提示卡的<b>世代号</b>（片425）：每次贴卡换代，旧卡留下的自动关闭计时器只许关自己那一代。
    /// 没有它，8 秒的旧计时器会把后贴的 15 秒新卡提前关掉——多张卡共用同一颗 <see cref="SyncInfoBar"/>，
    /// 关闭权就必须跟着「现在屏幕上是哪一张」走，而不是跟着「谁先排上了关闭」走。
    /// </summary>
    private long _infoBarGeneration;

    /// <summary>状态点按窗口实际主题解析画笔（§3.1 主题感知），切换主题时经 RefreshAppearance 重放。</summary>
    private void SetStatusDot(StatusKind kind)
    {
        _statusKind = kind;
        var key = kind == StatusKind.Success ? "SystemFillColorSuccessBrush" : "SystemFillColorCautionBrush";
        StatusDot.Fill = ThemeBrush.For(RootGrid.ActualTheme, key)
            ?? (SolidColorBrush)Application.Current.Resources[key]; // 词典缺失时兜底（仅 Style 场景外的最后手段）
    }

    private void SetSourceButtonsHighlight(string source)
    {
        // 按实际主题取画笔，选中字色按强调底色判定。
        var accent = ThemeBrush.For(RootGrid.ActualTheme, "AccentFillColorDefaultBrush");
        var muted = ThemeBrush.For(RootGrid.ActualTheme, "TextFillColorSecondaryBrush");
        var onAccent = accent is SolidColorBrush accentBrush
            ? new SolidColorBrush(StarMark.Core.Appearance.SurfaceReadability.ReadableOn(accentBrush.Color))
            : ThemeBrush.For(RootGrid.ActualTheme, "TextOnAccentFillColorPrimaryBrush");
        foreach (var (btn, tag) in new[]
                 { (SourceAll, "all"), (SourceStar, "star"), (SourceBookmark, "bookmark"), (SourceFile, "file"), (SourceClipboard, "clipboard") })
        {
            var selected = tag == source;
            btn.Background = selected ? accent : new SolidColorBrush(Colors.Transparent);
            btn.Foreground = selected ? onAccent : muted;
        }
    }

    /// <summary>把全局工具栏状态下发到当前页面（搜索/文件夹页），并触发重新查询。</summary>
    private void PushToolbarToContent()
    {
        // XAML 解析期间（如 SortCombo 初始 SelectedIndex）相关控件可能尚未创建
        if (ContentFrame == null || ShowHiddenCheck == null) return;
        if (ContentFrame.Content is not Page page) return;
        var source = CurrentSourceTag();
        var sort = CurrentSortTag();
        var hidden = ShowHiddenCheck.IsChecked == true;

        switch (page)
        {
            case SearchPage sp:
                sp.ViewModel.CurrentSource = source;
                sp.ViewModel.CurrentSort = sort;
                sp.ViewModel.ShowHidden = hidden;
                HookLanguageOptions(sp.ViewModel);
                SyncLanguageCombo(sp.ViewModel);
                break;
            case FolderTreePage ftp:
                ftp.ViewModel.CurrentSource = source;
                ftp.ViewModel.CurrentSort = sort;
                ftp.ViewModel.ShowHidden = hidden;
                SyncLanguageCombo(null);
                break;
        }
    }

    /// <summary>顶栏那一行状态<b>唯一的出口</b>（批次 WI-2m）：只把"键＋读数"交给 <c>LocText.SetMessage</c> 那颗门。</summary>
    /// <remarks>那颗元素上挂着 <c>i18n:LocText.Key="top.indexReady"</c>（没有同步在跑时的那句常态）。
    /// 直接写 <c>StatusText.Text</c> 会留下一个洞：换语言那一刻它按<b>注册项里那句</b>重贴，
    /// 而注册项还停在标记那颗键上＝"同步中…"被"索引就绪"盖掉——界面替一件还在跑的事改口（坑表 #295 的镜像）。
    /// 走门＝把"当前这一句"记进注册项，重贴时贴回的是同一句、按当时的语言重新取词。</remarks>
    private void SetStatusText(LocMessage? message) => LocText.SetMessage(StatusText, message);

    private void SyncButton_Click(object sender, RoutedEventArgs e) => _ = DoSyncAsync();

    /// <summary>在途同步的取消源。null＝没有同步在跑。</summary>
    private CancellationTokenSource? _syncCts;

    private void SyncCancelButton_Click(object sender, RoutedEventArgs e)
    {
        if (_syncCts is null) return;
        _syncCts.Cancel();
        // 取消是"请求"：正在 await 的那一页要等 HTTP 回包或抛异常才退出。按钮就地禁用，
        // 免得用户连点三下以为没反应、转去杀进程。
        SyncCancelButton.IsEnabled = false;
        SetStatusText(LocMessage.Of("top.statusCancelling"));
    }

    private async Task DoSyncAsync()
    {
        SyncButton.IsEnabled = false;
        SyncProgress.IsActive = true;
        SyncProgress.Visibility = Visibility.Visible;
        SyncCancelButton.IsEnabled = true;
        SyncCancelButton.Visibility = Visibility.Visible;
        SetStatusDot(StatusKind.Caution);
        SetStatusText(LocMessage.Of("top.statusSyncing"));
        SyncInfoBar.IsOpen = false;

        var cts = _syncCts = new CancellationTokenSource();
        try
        {
            var syncCoordinator = App.Services.GetRequiredService<StarMark.Core.Sync.SyncCoordinator>();
            {
                var summary = await syncCoordinator.SyncAllAsync(cts.Token);
                // Core 交回的是"还没取词"的那句话：在这里 Render 一次＝那句话的语言被钉死在同步完成的那一刻
                SetStatusText(summary.Message());
                // 批次 WI-81／P-212 走 B：有源没成时这张卡不再顶着「索引同步完成」＋Success。
                // 从前屏幕上只报"失败 N 源"那颗数——用户问的「哪一源、为什么」一处都没回答，
                // 而"为什么"恰好决定下一步（换 Token／等一会儿／去把 Ditto 开着）。
                // 现在逐源一行摆在这句话下面；鉴权那一档就地给那颗换 Token 的按钮（P-54 的口径：
                // 程序能做的动作不许写成用户作业），所以卡不自动收走，等它被按下或被关掉。
                if (summary.FailedCount == 0)
                {
                    // P-38 (A)＋P-58：没失败时先问两份名单——「谁没参与」与「谁没拉全」。
                    // 都空才落绿卡；任一非空＝灰卡逐源说清：跳过既⛔ 顶着绿卡说"全部完成"、也⛔ 刷红吓人，
                    // 没拉全是同一张卡的第二种名单（拉到的那批是真的，⛔ 念成失败）。
                    // 两份名单同场时正文接成一块——合订住 Core（SkippedOrTruncatedLines），
                    // lineJoin 那颗布局键全 src 只有一处取词（#161）；标题念先撞见的那一份——
                    // 跳过＝一颗都没给，比「给了一半」更该进标题。
                    var skipped = summary.SkippedLines();
                    var truncated = summary.TruncatedLines();
                    if (skipped is null && truncated is null)
                    {
                        ShowInfoBar(InfoBarSeverity.Success, LocMessage.Of("top.syncDoneTitle"), null, 6500);
                    }
                    else
                    {
                        ShowInfoBar(InfoBarSeverity.Informational,
                            skipped is not null ? LocMessage.Of("top.syncSkippedTitle")
                                : LocMessage.Of("top.syncTruncatedTitle"),
                            summary.SkippedOrTruncatedLines(), 6500);
                    }
                }
                else
                {
                    var needsToken = summary.Sources.Any(s => !s.Success && s.ErrorKind == SourceSyncErrorKind.Auth);
                    ShowInfoBar(InfoBarSeverity.Warning, LocMessage.Of("top.syncPartialTitle"),
                        summary.FailureLines(), needsToken ? -1 : 9000,
                        needsToken ? ActionButton(LocMessage.Of("top.syncFixToken"),
                            () => OpenSettingsPage(SettingsTabIds.General)) : null);
                }
            }
            SetStatusDot(StatusKind.Success);
            await ViewModel.LoadCountsAsync();
            await LoadStarLanguagesAsync();   // 同步后新 star 的语言要出现在下拉里
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // 用户主动取消不是故障：与「同步失败」分开报。已拉完的源逐源提交过（幂等 upsert），
            // 所以这句话必须说清"部分结果留下了、缺的下次补齐"，否则用户以为白点了一次同步。
            var cancelled = LocMessage.Of("top.syncCancelledBody");
            SetStatusText(cancelled);
            SetStatusDot(StatusKind.Success);
            ShowInfoBar(InfoBarSeverity.Informational, LocMessage.Of("top.syncCancelledTitle"), cancelled, 6500);
            await ViewModel.LoadCountsAsync();
        }
        catch (Exception ex)
        {
            // 异常原文是数据不是措辞：它当实参进去，句子本身仍由表管
            SetStatusText(LocMessage.Of("top.statusFailed", ex.Message));
            SetStatusDot(StatusKind.Caution);
            ShowInfoBar(InfoBarSeverity.Error, LocMessage.Of("top.syncFailedTitle"), LocMessage.Of("common.rawValue", ex.Message));
        }
        finally
        {
            SyncButton.IsEnabled = true;
            SyncProgress.IsActive = false;
            SyncProgress.Visibility = Visibility.Collapsed;
            SyncCancelButton.Visibility = Visibility.Collapsed;
            var own = _syncCts;
            _syncCts = null;
            own?.Dispose();   // 在途 await 已退出（正常返回或抛错）才走到这里
        }
    }

    /// <summary>
    /// 供共享卡片动作（<c>ItemCardActions</c>）等"没有自己状态行的页面"用的瞬时错误提示。
    /// 判据同 P-53/P-54：<b>日志不是用户能看到的反馈面</b>——失败要么就地写清楚，要么就别报"已完成"。
    /// </summary>
    public void ShowError(LocMessage title, LocMessage message)
        => ShowInfoBar(InfoBarSeverity.Error, title, message, 8000);

    /// <summary>
    /// 坏消息 ＋ <b>就地那一颗按钮</b>（批次 VQ）。
    /// <para>为什么要多这一格：只说"这个文件已经不在了"，用户仍停在原地——他真正要问的是"那这一行怎么办"。
    /// P-54 的口径是<b>程序能做的动作不许写成用户作业</b>，所以"从库里删掉这一行"必须贴在这句话旁边，
    /// 而不是让他去某个设置页找一个清理入口（今天也确实没有那一页）。
    /// 按钮只在"删得掉、且删是对的动作"那一类失败里出现——"系统里没有能开它的程序"给同一颗按钮就是错的。</para>
    /// </summary>
    public void ShowErrorWithAction(LocMessage title, LocMessage message, LocMessage actionLabel, Action onAction)
        => ShowInfoBar(InfoBarSeverity.Error, title, message, 15000, ActionButton(actionLabel, onAction));

    /// <summary>
    /// 提示卡上那颗<b>就地动作</b>按钮（批次 WI-81：「文件不在了⇒从库里删掉这一行」与「同步没成⇒去换 Token」共用一颗）。
    /// <para>名字必须走 <see cref="LocText.SetMessage"/> 而⛔ 直接赋成品字：这颗按钮跟着的是那句坏消息，
    /// 换语言那一刻要一起重贴。点击先把卡收掉——动作做完还留着一张写着旧事实的卡，比没有卡更糟。</para>
    /// </summary>
    private Button ActionButton(LocMessage label, Action onAction)
    {
        var button = new Button();
        LocText.SetMessage(button, label);
        button.Click += (_, _) =>
        {
            SyncInfoBar.IsOpen = false;
            onAction();
        };
        return button;
    }

    /// <summary>
    /// 中性提示（不是错误也不是"操作完成"）：右下角提示卡贴不上屏幕时的兜底出口。
    /// 停留久一点——护眼这类提醒是"给你看一眼"，不该 8 秒就自己收走。
    /// </summary>
    public void ShowNotice(LocMessage title, LocMessage message)
        => ShowInfoBar(InfoBarSeverity.Informational, title, message, 15000);

    private void ShowInfoBar(InfoBarSeverity severity, LocMessage title, LocMessage? message, int autoCloseMs = -1, object? action = null)
    {
        SyncInfoBar.Severity = severity;
        // 这两句是**常驻**元素（同一颗 SyncInfoBar 反复换内容）⇒ 只许走"键＋实参进注册项"那一条路，
        // ⛔ 直接赋成品字：赋了就是"形参交身份、手臂⛔ 跟着搬"那半截（新证人 TheNoticeCardFamilyIsMovedWhole 拦着）。
        LocText.SetMessage(SyncInfoBar, InfoBar.TitleProperty, title);
        LocText.SetMessage(SyncInfoBar, InfoBar.MessageProperty, message);
        // 每次都写：上一句留下的按钮不清掉，下一次"已完成"旁边就挂着一颗对不上号的按钮。
        // （WinUI 的 InfoBar 没有 ActionContent 那一格，能挂东西的位置就是 Content——按钮放进去即可。）
        SyncInfoBar.Content = action;
        SyncInfoBar.IsOpen = true;
        // 换代放在每个出口上（含不自动关的那支）：新卡一贴，旧卡排的关闭就地作废——
        // "永远开着"的新卡同样不该被上一张 8 秒卡的尾巴关掉（片425 世代号的本体）。
        var generation = Interlocked.Increment(ref _infoBarGeneration);
        if (autoCloseMs > 0)
            _ = Task.Delay(autoCloseMs).ContinueWith(_ =>
                DispatcherQueue.TryEnqueue(() =>
                {
                    if (Volatile.Read(ref _infoBarGeneration) == generation)
                        SyncInfoBar.IsOpen = false;
                }));
    }

    private void InfoBar_Close(InfoBar sender, object args) => sender.IsOpen = false;

    /// <summary>
    /// 研究队列入队回执的落点（片303·P-312）：全局通知栏那一行的<b>公开入口</b>。
    /// star 卡跨页面复用，回执挂在任何一页都会「在别的页点了看不见」——全局这行是唯一永远可见的落点。
    /// 只做薄包装（severity/标题/自动关闭），内容照旧走「键＋实参进注册项」那一条路（ShowInfoBar 的纪律）。
    /// </summary>
    public void ShowResearchNotice(InfoBarSeverity severity, LocMessage title, int autoCloseMs)
        => ShowInfoBar(severity, title, null, autoCloseMs);

    /// <summary>
    /// release 新事件通知的落点（片306·P-313 第三刀）：全局通知栏那一行的<b>公开入口</b>，
    /// 与 <see cref="ShowResearchNotice"/> 同一颗薄包装纪律——观察器（Core）只交「看见了什么」，
    /// 「挂在哪」由订阅方落：全局这行跨页面永远可见，比挂在任何一页都稳。
    /// 只做薄包装（severity/标题/自动关闭），内容照旧走「键＋实参进注册项」那一条路（ShowInfoBar 的纪律）。
    /// </summary>
    public void ShowReleaseNotice(InfoBarSeverity severity, LocMessage title, int autoCloseMs)
        => ShowInfoBar(severity, title, null, autoCloseMs);

    /// <summary>
    /// 对比研究回执的落点（片374·P-328 第二刀）：全局通知栏那一行的<b>公开入口</b>，
    /// 与 <see cref="ShowResearchNotice"/> 同一颗薄包装纪律——卡片菜单跨页面复用
    /// （加入/移出/篮满三态回执），回执挂在任何一页都会「在别的页点了看不见」——
    /// 全局这行是唯一永远可见的落点。只做薄包装（severity/标题/自动关闭），
    /// 内容照旧走「键＋实参进注册项」那一条路（ShowInfoBar 的纪律）。
    /// </summary>
    public void ShowCompareNotice(InfoBarSeverity severity, LocMessage title, int autoCloseMs)
        => ShowInfoBar(severity, title, null, autoCloseMs);

    /// <summary>
    /// README 离线快照回执的落点（片381·P-335 ㉖「离线快照资料馆」）：全局通知栏那一行的
    /// <b>公开入口</b>，与 <see cref="ShowResearchNotice"/> 同一颗薄包装纪律——卡片菜单跨页面复用
    /// （按需拉取三态回执：没拉成/这颗没有 README/网络不合），回执挂在任何一页都会
    /// 「在别的页点了看不见」——全局这行是唯一永远可见的落点。只做薄包装
    /// （severity/标题/自动关闭），内容照旧走「键＋实参进注册项」那一条路（ShowInfoBar 的纪律）。
    /// </summary>
    public void ShowSnapshotNotice(InfoBarSeverity severity, LocMessage title, int autoCloseMs)
        => ShowInfoBar(severity, title, null, autoCloseMs);
}
