#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// async 逃逸一族的形状门（片425）。共病：挂在 <c>async void</c>（计时器 tick／事件订阅）或
/// 无人观察的 Task（<c>_ = …</c>）上的 await，一抛就不再是「静默失败」——是<b>直接崩</b>
/// （async void 穿出去＝交给线程池分发器）或<b>整腿静默死</b>（无观察 Task 把异常吞进墓碑）。
/// <para>
/// tests 工程不引用 <c>StarMark.UI</c>（WinUI），行为面测不到——按接线守门族口径钉源码形状：
/// 收编体在、旧的无守卫形状没长回来、资源销毁落在 finally。行为真测（可测的部分）在
/// <see cref="GitHubClientTests"/>（gist 三臂）与 <see cref="EverythingCsvParseTests"/>（CSV 日期两把尺）。
/// </para>
/// </summary>
public sealed class AsyncEscapeGateTests
{
    private const string ClockWidgetCs = "src/StarMark.UI/Views/ClockWidget.xaml.cs";
    private const string QuickNoteCs = "src/StarMark.UI/Views/QuickNoteWidget.xaml.cs";
    private const string ClassifyCs = "src/StarMark.UI/Services/AiClassifyService.cs";
    private const string StatusCs = "src/StarMark.UI/MainWindow.Status.cs";
    private const string TrendingVmCs = "src/StarMark.UI/ViewModels/TrendingPageViewModel.cs";
    private const string TrayCs = "src/StarMark.Integrations/SystemTray/TrayHost.cs";
    private const string EverythingCs = "src/StarMark.Integrations/Everything/EverythingInterop.cs";
    private const string ReloaderCs = "src/StarMark.UI/Helpers/DataChangeReloader.cs";

    [Fact]
    public void ClockPersistChain_GuardsBothAsyncVoidArms()
    {
        var code = SourceGate.ReadRepoFile(ClockWidgetCs);
        // tick（每秒 async void）与启动校准（UpdateRunning 里的 await）两条臂共这一颗：
        // 调用侧锚点由 AlarmWiringGateTests 钉着，这里钉收编本体——PersistAsync 抛
        // （widgets.json 被杀软/OneDrive 摁住）不许穿 async void＝崩。
        var persist = SourceGate.MethodBody(code, "private async System.Threading.Tasks.Task PersistIfNotifiedAsync()");
        Assert.Contains("if (ViewModel.Update() > 0) await PersistAsync();", persist);
        Assert.Contains("catch (Exception ex)", persist);
        Assert.Contains("StarLog.Error", persist);
        // 菜单那一路（第三条 async void 臂）自己的 catch 各管各的入口，两道互不代劳。
        var apply = SourceGate.MethodBody(code, "private async void Apply(Action edit)");
        Assert.Contains("catch (Exception ex)", apply);
    }

    [Fact]
    public void QuickNoteSaveAndDelete_NoEscapeeLeftBehind()
    {
        var code = SourceGate.ReadRepoFile(QuickNoteCs);
        // 两条入口（按钮／Ctrl+Enter）都汇进 Save：收编在 Save 身上，一处修两条。
        var save = SourceGate.MethodBody(code, "private async void Save()");
        Assert.Contains("await ViewModel.SaveAsync(NoteBox.Text)", save);
        Assert.Contains("catch (Exception ex)", save);
        // 删除链的旧形状（_ = ViewModel.DeleteAsync）＝无人观察的异常：按了没反应也没人知道——
        // 抹掉注释后全档不许再回来（注释里引用旧句是为了讲清为什么，不算违规）。
        Assert.DoesNotContain("_ = ViewModel.DeleteAsync", SourceGate.Code(code));
        var delete = SourceGate.MethodBody(code, "private async Task DeleteGuardedAsync(long id)");
        Assert.Contains("await ViewModel.DeleteAsync(id);", delete);
        Assert.Contains("catch (Exception ex)", delete);
    }

    [Fact]
    public void AutoClassify_BackgroundLegReturnsInsteadOfThrowing()
    {
        var code = SourceGate.ReadRepoFile(ClassifyCs);
        var auto = SourceGate.MethodBody(code, "public async Task<OrganiseOutcome> AutoClassifyStarsAsync");
        // 管线三锚（StarAutoTagUiGateTests 已钉）必须在 try 里——收编不得把腿换掉。
        Assert.Contains("OrganiseAsync(DefaultCandidates", auto);
        Assert.Contains("StarsOnly", auto);
        Assert.Contains("skipItemsWithPendingProposals: true", auto);
        // 收编本体：挂线两臂（async void 事件订阅＝同步完成那一拍穿出去就是崩；
        // 无观察 Task.Run＝启动延迟那一拍穿了就是整腿静默死）兜的就是这一道。
        Assert.Contains("catch (Exception ex)", auto);
        Assert.Contains("StarLog.Error", auto);
        // 回口是空方案＋原因（首错误腿带出去），⛔ 裸抛越过本方法。
        Assert.Contains("new OrganiseOutcome(ClassifyPlan.Empty", auto);
    }

    [Fact]
    public void SharedInfoBar_CloseBelongsToTheGenerationThatOpenedIt()
    {
        var code = SourceGate.ReadRepoFile(StatusCs);
        Assert.Contains("private long _infoBarGeneration;", code);
        var show = SourceGate.MethodBody(code, "private void ShowInfoBar(");
        // 换代在「每个出口」上（含不自动关的那支）：新卡一贴，旧卡排的关闭就地作废。
        Assert.Contains("Interlocked.Increment(ref _infoBarGeneration)", show);
        Assert.Contains("Volatile.Read(ref _infoBarGeneration) == generation", show);
        // 关闭动作必须站在世代号比对之后——旧形状（8 秒计时器提前关掉 15 秒新卡）正是要修的病。
        var guardAt = show.IndexOf("Volatile.Read(ref _infoBarGeneration)", StringComparison.Ordinal);
        var closeAt = show.IndexOf("SyncInfoBar.IsOpen = false;", StringComparison.Ordinal);
        Assert.True(guardAt >= 0 && closeAt > guardAt, "关闭 InfoBar 前必须先比对世代号");
        // 无守卫的旧形状（压平空白后仍完整可辨）不许长回来。
        Assert.DoesNotContain("TryEnqueue(() => SyncInfoBar.IsOpen = false)", SourceGate.Squash(show));
    }

    [Fact]
    public void TrendingLoad_DisposesItsOwnCtsInFinally()
    {
        var code = SourceGate.ReadRepoFile(TrendingVmCs);
        var load = SourceGate.MethodBody(code, "public async Task LoadAsync(bool force)");
        // 自己这发 CTS 自己收（对照 SearchWidgetViewModel 的 finally 同款）：
        // Cancel 只掐在途请求，Dispose 放 try 尾＝抛路漏收，必须落 finally。
        Assert.Contains("cts.Dispose();", load);
        Assert.True(load.IndexOf("finally", StringComparison.Ordinal)
                < load.IndexOf("cts.Dispose();", StringComparison.Ordinal),
            "cts.Dispose() 必须在 finally 里");
    }

    [Fact]
    public void TrayMenu_DestroyedExactlyOnce_AndFailedAddLeavesNothingBehind()
    {
        var code = SourceGate.ReadRepoFile(TrayCs);
        var menu = SourceGate.MethodBody(code, "private void ShowContextMenu()");
        // 菜单句柄恰销毁一次且在 finally：宿主命令回调（CommandProvider）是托管代码、会抛，
        // 抛点落在 Create 与 Destroy 之间就是一次 HMENU 泄漏——finally 覆盖全部出路。
        Assert.Equal(1, SourceGate.Count(menu, "DestroyMenu(menu);"));
        Assert.True(menu.IndexOf("finally", StringComparison.Ordinal)
                < menu.IndexOf("DestroyMenu(menu);", StringComparison.Ordinal),
            "DestroyMenu(menu) 必须在 finally 里");
        // 量取（TrackPopupMenuEx）在 try 里：先建后量，收口不掺进量取。
        Assert.True(menu.IndexOf("TrackPopupMenuEx", StringComparison.Ordinal)
                < menu.IndexOf("finally", StringComparison.Ordinal),
            "TrackPopupMenuEx 必须在 try 段里");

        var init = SourceGate.MethodBody(code, "public bool Initialize()");
        // NIM_ADD 失败的半成品收尸：挂线方只看得到返回值——不自清就是「托盘没挂上但
        // 隐窗+图标留到进程退出」，静态派发目标还指着这具半成品。三段清理与 Dispose 同款。
        var failAt = init.IndexOf("NIM_ADD 失败", StringComparison.Ordinal);
        Assert.True(failAt >= 0, "NIM_ADD 失败那行 Error 还在（先把失败说出来）");
        Assert.Contains("DestroyIcon(_hIcon)", init[(failAt)..]);
        Assert.Contains("DestroyWindow(_hwnd)", init[(failAt)..]);
        Assert.Contains("ReferenceEquals(_current, this)) _current = null;", init[(failAt)..]);
    }

    [Fact]
    public void EverythingCsvDate_TwoRulersAndALoudFallback()
    {
        var code = SourceGate.ReadRepoFile(EverythingCs);
        var parse = SourceGate.MethodBody(code,
            "internal static Item? ParseCsvLine(string line, RequestFlags flags)");
        // 两把尺：本机文化（Everything 默认显示格式）＋Invariant（date_format 配成 ISO 的那一支）。
        Assert.Contains("DateTime.TryParse(fields[3], out var d)", parse);
        Assert.Contains("System.Globalization.CultureInfo.InvariantCulture", parse);
        // 两把尺都解不动＝按导入时刻落账，但要出声（StarLog.Warn）：
        // 「日期错」与「没日期」混进同一列时，那行日志是唯一能分清它们的地方。
        Assert.Contains("StarLog.Warn", parse);
    }

    [Fact]
    public void DataChangeReload_TimerLegIsObservedNotFireAndForget()
    {
        var code = SourceGate.ReadRepoFile(ReloaderCs);
        var tick = SourceGate.MethodBody(code, "private void Timer_Tick(DispatcherQueueTimer sender, object args)");
        // 去抖重载挂在 DispatcherQueueTimer.Tick（sync void）上：tick 只负责起表，
        // 真正的重载必须交给有人观察的守卫臂——不许把 Task 拍回 tick 里一丢了之。
        Assert.Contains("ReloadGuardedAsync", tick);
        // 旧形状（_ = _reload()）抹掉注释后全档不许回来（注释里引用旧句是为了讲清为什么）。
        Assert.DoesNotContain("_ = _reload()", SourceGate.Code(code));
        var guarded = SourceGate.MethodBody(code, "private async Task ReloadGuardedAsync()");
        Assert.Contains("await _reload();", guarded);
        Assert.Contains("catch (Exception ex)", guarded);
        Assert.Contains("StarLog.Error", guarded);
    }
}
