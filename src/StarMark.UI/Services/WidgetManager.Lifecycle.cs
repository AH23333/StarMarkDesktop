#nullable enable
using System.Diagnostics;
using Microsoft.UI.Dispatching;
using Windows.Graphics;
using StarMark.Abstractions;
using StarMark.Core.Widgets;
using StarMark.UI.Helpers;
using StarMark.UI.Views;

namespace StarMark.UI.Services;

/// <summary>
/// WidgetManager 的这一段——一扇组件窗的一生：建、显、临时收、真关，以及每步之后要不要落盘（persist 那个旗标就在这条链上）。
/// <para>按访问面拆出来的 partial：<b>不持有任何状态</b>——字段与构造都住在主文件里，这里只放"同一件事的那几条出口"，好让主文件回到能一眼看完的尺寸。</para>
/// </summary>
public sealed partial class WidgetManager
{

    /// <summary>在 UI 线程上记录调度器（MainWindow 构造时调用）。</summary>
    public void Initialize(DispatcherQueue ui) => _ui = ui;

    /// <summary>新增一个指定类型的组件实例（可重复添加同类型）。</summary>
    public Task AddInstanceAsync(WidgetKind kind)
        => OnUiAsync(() =>
        {
            var data = _storage.Load();
            var cfg = CreateInstanceConfig(data, kind);
            data.Instances.Add(cfg);
            _storage.Save(data);
            InstancesChanged?.Invoke();   // 设置页立即出现新实例行
            ShowInternal(cfg.Id);
        });

    /// <summary>移除指定实例（设置页移除 / 菜单"移除本组件"；片340 起标题栏 ✕ 改走隐藏、不再到这）。</summary>
    public Task RemoveInstanceAsync(string id)
        => OnUiAsync(() =>
        {
            var data = _storage.Load();
            var inst = data.Instances.FirstOrDefault(i => i.Id == id);
            if (inst is not null)
            {
                data.Instances.Remove(inst);
                _storage.Save(data);
                InstancesChanged?.Invoke();   // 设置页立即移除该实例行
            }
            CloseInternal(id, persist: false);
            // 片281：被遮挡收掉等复原的册子里也不许再有它——实例都删了，复原会把死人叫回来
            _occludedReclaimed.Remove(id);
        });

    /// <summary>移除实例的别名（与旧 API 同名，便于调用处过渡）。</summary>
    public Task RemoveAsync(string id) => RemoveInstanceAsync(id);

    /// <summary>显示指定实例（临时隐藏后恢复；实例不存在则忽略）。</summary>
    public Task ShowAsync(string id) => OnUiAsync(() => ShowInternal(id));

    /// <summary>临时隐藏（实例保留）。</summary>
    public Task HideTemporaryAsync(string id) => OnUiAsync(() =>
    {
        if (_windows.TryGetValue(id, out var w)) HideTemporaryAll(new[] { w });
    });

    /// <summary>新建实例配置：在同类已有实例基础上做级联偏移，避免叠在一起。</summary>
    private static WidgetInstanceConfig CreateInstanceConfig(WidgetStoreData data, WidgetKind kind)
    {
        var kindIndex = (int)kind;
        var sameKind = data.Instances.Count(i => i.Kind == kind);
        return new WidgetInstanceConfig
        {
            Kind = kind,
            // 新建实例默认采用描述符推荐的外壳模式（目前均为 Standard；未来个别组件可声明 Compact/Hidden）
            ChromeMode = WidgetRegistry.Default.Get(kind).DefaultChromeMode,
            X = 120 + kindIndex * 28 + sameKind * 26,
            Y = 90 + kindIndex * 28 + sameKind * 26,
            Width = WidgetStorage.DefaultWidth(kind),
            Height = WidgetStorage.DefaultHeight(kind),
        };
    }

    /// <summary>
    /// 除指定实例外的**可见**组件窗口。供 Ctrl+拖动协同移动（对齐 DeskBox CoordinatedMove）招募参与者。
    /// 只在 UI 线程调用。
    /// </summary>
    public IReadOnlyList<WidgetWindow> VisibleWindowsExcept(string excludeInstanceId) =>
        _windows.Values
            .Where(w => w.InstanceId != excludeInstanceId && w.IsVisible && !w.IsDragBusy)
            .ToList();

    /// <summary>
    /// 启动时恢复组件：若存在默认布局则自动套用它（恢复「最后一次选择的布局」），否则逐个显示全部实例。
    /// <para>
    /// <paramref name="loadOnStartup"/>＝设置页那颗「开机自动加载组件」（用户裁决：取舍给他自己选，默认开＝今天的观感）。
    /// 关掉时<b>一颗都不建</b>，而不是"先建再收"——后者退不回来是真机量出来的（报告 §二百零九：私有内存 0 变化）。
    /// </para>
    /// <para>
    /// 片243 起<b>分帧</b>：一颗组件＝一拍 UI 回合（建窗＋套外观之间 UI 线程能喘气）。
    /// 此前 12 颗在同一回合里连建，UI 线程连占 1.7-2.1s——UIStallWatchdog 每轮启动都报，
    /// 用户感知就是「启动那两秒点不动」。数据与窗口操作仍全部在 UI 线程串行（回合之间用户可交互，
    /// 状态一致性与原同步版等价：同一根线程，只是回合切开了）。
    /// </para>
    /// </summary>
    public async Task RestoreOnStartupAsync(bool loadOnStartup = true)
    {
        // 拿数据/建窗全在 UI 回合里（WidgetStorage 与窗口集合的非线程安全口径不变）；
        // 方法体自身只做回合编排，落在哪根线程无所谓。
        var data = await OnUiAsync(() => _storage.Load());

        if (!loadOnStartup)
        {
            await OnUiAsync(() =>
            {
                // 这句日志不能省：开机内存突然少了几十兆，第一种猜测会是"组件功能坏了"，而不是"你上周关过那个开关"。
                StarLog.Info($"[内存] {WidgetStartupPolicy.DescribeSkipped(data.Instances.Count)}");
                StarMark.Abstractions.StartupProfile.Mark($"桌面组件未加载（{data.Instances.Count} 个实例在册）");
            });
            return;
        }

        var layout = !string.IsNullOrEmpty(data.DefaultLayoutId)
            ? await OnUiAsync(() => _storage.FindLayout(data.DefaultLayoutId!))
            : null;

        var applied = false;
        if (layout is not null)
        {
            // 片254：恢复路自报——上一轮只能靠「排空刻度没出」反推走的是哪条路，先说清省一轮猜
            StarLog.Info("[恢复路] 布局：启动时套用默认布局");
            try
            {
                await ApplyLayoutSlicedAsync(data, layout);
                await OnUiAsync(() => _storage.Save(data));     // 保证默认布局状态与磁盘一致
                applied = true;
            }
            catch (Exception ex)
            {
                StarLog.Error("应用默认布局失败，回退为逐个显示实例", ex);
            }
        }
        if (!applied)
        {
            // 无布局（逐个显示）与「应用默认布局失败回退」同走这条分帧路
            StarLog.Info("[恢复路] 回退：无默认布局或套用失败，逐个显示");
            foreach (var inst in data.Instances)
            {
                await OnUiAsync(() =>
                {
                    try { ShowInternal(inst.Id); }
                    catch (Exception ex) { StarLog.Error($"恢复桌面组件失败 ({inst.Kind})", ex); }
                });
                // 片244：回合切开≠合成切开——12 颗首帧曾一批落地 1860 ms（UI 自耗 CPU 1657 ms）。
                // 每颗 Reveal 后留真墙钟间隔，让首帧各自落进合成回合（间隔数字住 WidgetStartupPolicy）。
                await Task.Delay(WidgetStartupPolicy.RevealIntervalMs);
                // 片254 刻度：这颗窗「显示排空」回退路同款——14:16 实测（片253 换装）用户启动走的是
                // 这条路（无默认布局），片253 只插了布局路＝一颗读数没出（坑 #1178）。738 ms 空档＝
                // 下一颗派发的排队等待：起表在派发侧、停表在这颗回调被调度到，这把读数量它。
                var drainFrom = Stopwatch.GetTimestamp();
                await OnUiAsync(() => StarMark.Abstractions.StartupProfile.Elapsed($"组件显示排空 {inst.Kind}", drainFrom));
            }
        }
        // 这一段是启动里最重的一块（建窗口＋套材质），单独计时才有"改完有没有变快"的对照
        await OnUiAsync(() => StarMark.Abstractions.StartupProfile.Mark($"桌面组件恢复（{data.Instances.Count} 个实例）"));
    }

    public Task ShutdownAllAsync() => OnUiAsync(() =>
    {
        // 片281：退出时清掉遮挡复原册——进程都要没了，残余的复原债只会误导下一次启动的日志
        _occludedReclaimed.Clear();
        CloseAll(_windows.Keys.ToList(), persist: true);
    });

    // ───────────────────────── 内部 ─────────────────────────

    /// <summary>
    /// 显示某实例。<b>这一层只做计时</b>：启动要建十几颗组件窗口，"每颗多贵"必须由日志说话，
    /// 而不是靠"约 -50~150 ms"这类猜（超过 30 ms 才写行，正常环境一条都不出）。
    /// </summary>
    private void ShowInternal(string id, WidgetStoreData? pendingData = null)
        => StarMark.Abstractions.StartupProfile.Measure($"显示组件窗口 {id}", () => ShowNow(id, pendingData), logWhenMs: 30);

    private void ShowNow(string id, WidgetStoreData? pendingData = null)
    {
        // 窗口创建/显示必须整体兜错：这里的异常会顺着 UI 线程冒到点击处理，
        // 演变成未处理异常让整个应用卡死崩溃（历史事故：外观设置读取失败导致「全部显示」崩溃）。
        try
        {
            if (!_windows.TryGetValue(id, out var window))
            {
                // ✅P-43 widgets 半边：调用方手里已有一份待落盘的存档（布局/快照正套用到一半）时直接用它——
                // 新建实例此刻只在那份内存里，从盘上读会扑空。从前的解法是显示前先落盘（N 颗新实例 N 趟整档写读），
                // 现在那一趟由调用方收尾统一完成。
                var data = pendingData ?? _storage.Load();
                var cfg = data.Instances.FirstOrDefault(i => i.Id == id);
                if (cfg is null) return;
                window = new WidgetWindow(id, cfg, _storage, _repo, this);
                _windows[id] = window;
            }
            window.Reveal();
            // 片281：有组件窗活着，遮挡轮询就得转（首显起表，之后幂等——表建过就不再建）
            EnsureOcclusionPolling();
        }
        catch (Exception ex)
        {
            StarLog.Error($"显示桌面组件失败 ({id})", ex);
        }
    }

    /// <summary>
    /// 关闭一个实例。<paramref name="persist"/> 决定"要不要先把屏幕上的几何留在盘上"：
    /// 移除实例（那一行已从存档里删掉）与应用快照（磁盘刚按快照写好，不许用旧几何盖回去）时必须 false，
    /// 退出应用时必须 true。<b>这个旗标曾经被完全忽略</b>——于是每个调用点都各写一趟整档，
    /// 而"该不该写"根本没人说了算。
    /// </summary>
    private void CloseInternal(string id, bool persist = true)
    {
        if (!_windows.Remove(id, out var window)) return;
        if (persist) PersistBoundsFor(new[] { window });
        window.Shutdown();
    }

    /// <summary>整批关闭：<b>几何一次落盘</b>，再逐个关窗（逐个 PersistBounds 时 N 个窗口＝N 趟整档读写）。</summary>
    private void CloseAll(IReadOnlyList<string> ids, bool persist)
    {
        if (persist)
        {
            var targets = new List<WidgetWindow>();
            foreach (var id in ids)
                if (_windows.TryGetValue(id, out var w)) targets.Add(w);
            PersistBoundsFor(targets);
        }
        foreach (var id in ids.ToList()) CloseInternal(id, persist: false);
    }

    /// <summary>整批临时隐藏：同样先一次性把几何写好，再逐个隐藏。</summary>
    private void HideTemporaryAll(IReadOnlyList<WidgetWindow> windows)
    {
        if (windows.Count == 0) return;
        PersistBoundsFor(windows);
        foreach (var w in windows) w.HideTemporary();
        // 隐藏的窗口不释放＝12 颗 80 MB 私有／771 句柄的来源（真机量在报告 §二百零八）。
        // 这里起一次性定时器，而不是每颗挂一张表：一次巡查就能把整群做完。
        ArmHiddenWindowReclaim();
        // 片281：用户亲手藏起的窗不欠遮挡复原的债——留着册子的话，"全部隐藏"之后一次遮挡结束
        // 又会自动弹回几颗，与"我把它藏起来了"直接矛盾。整群动作压过自动复原。
        _occludedReclaimed.Clear();
    }

    /// <summary>
    /// 就地收起并<b>释放</b>全部组件窗——给「开机自动加载组件」关掉那一下用，不要求重启
    /// （"要用户重启"在本项目里按缺陷算）。
    /// <para>
    /// 与「全部隐藏」不是一件事，也不复用它的出口：隐藏只是 <c>SW_HIDE</c>，窗口与组合面都留着，
    /// 那按颗算的私有内存一分不退（真机数在报告 §二百零九／§二百一十二，钱数只有 <see cref="WidgetStartupPolicy"/> 一处）；
    /// 这里走既有的整批关闭出口——几何一次落盘、实例留在档里，下次点亮按存档重建。
    /// </para>
    /// </summary>
    public Task CollapseAllAsync() => OnUiAsync(() =>
    {
        var ids = _windows.Keys.ToList();
        if (ids.Count == 0) return;
        CloseAll(ids, persist: true);
        // 片281：与隐藏同款——用户整群收起压过遮挡复原债，否则收起后遮挡一结束又弹回几颗
        _occludedReclaimed.Clear();
        StarLog.Info($"[内存] 开机自动加载已关：收起并释放 {ids.Count} 颗组件窗"
                     + $"（约 {WidgetStartupPolicy.EstimatedPrivateMb(ids.Count)} MB 私有），实例仍在档里，点亮即重建");
    });

    /// <summary>
    /// 给"持续隐藏满宽限期"的组件窗排一次回收。<b>不在这个时刻收</b>：藏起来又马上调出来是最常做的动作，
    /// 而重建一颗窗口实测 33–52 ms——宽限期（<see cref="WidgetReclaimPolicy.HiddenGrace"/>）就是给这个动作留的。
    /// </summary>
    private void ArmHiddenWindowReclaim()
    {
        var timer = _reclaimTimer ??= BuildReclaimTimer();
        // 每次新的隐藏都从头给满整段宽限期（"你刚动过，说明还要用"）。
        timer.Stop();
        timer.Interval = WidgetReclaimPolicy.HiddenGrace;
        timer.Start();
    }

    private DispatcherQueueTimer BuildReclaimTimer()
    {
        // 必须挂在 UI 线程的队列上：回调里要 Close 窗口，线程池定时器做不到这件事（内存门禁那张表就是线程池的）。
        var t = Ui().CreateTimer();
        t.IsRepeating = false;
        t.Tick += (_, _) => ReclaimHiddenWindows();
        return t;
    }

    /// <summary>
    /// （遮挡腿）整屏遮挡开始时排一次巡查。<b>与隐藏腿共用同一张表</b>（<see cref="_reclaimTimer"/>）：
    /// 两个宽限同一段时长，先到点的那次巡查会把两条腿一起看完；只有那张表<b>没在转</b>时才从这头起
    /// ——已在转就让它按原节奏走（那边的钟可能比遮挡更早到点，重排反而把它拨慢）。
    /// </summary>
    private void ArmOcclusionReclaim()
    {
        var timer = _reclaimTimer ??= BuildReclaimTimer();
        if (timer.IsRunning) return;
        timer.Interval = WidgetReclaimPolicy.HiddenGrace;
        timer.Start();
    }

    /// <summary>
    /// 关掉"用户持续看不见满宽限期、且这一类被点名可收"的组件窗。看不见有两条腿（片281）：
    /// 隐藏（SW_HIDE）与被整屏遮挡（可见但盖在底下）——两钟各记各的，这里取
    /// <see cref="WidgetReclaimPolicy.InvisibleFor"/> 的 max 当"持续看不见"的时长。
    /// <para>哪一类能收<b>不写在这里</b>——判据只有 <see cref="WidgetReclaimPolicy"/> 一颗：
    /// 宿主这里再写一份"隐藏的都可以收"，就会在新增组件类型的那天悄悄丢掉用户的字。</para>
    /// <para>没收的每一颗都记一句原因。少了这句，"点了清理但内存没降"永远归不了因，
    /// 而那恰好是这一条最可能被问到的事。</para>
    /// </summary>
    private void ReclaimHiddenWindows()
    {
        var reclaimed = 0;
        TimeSpan? remaining = null;      // 还差多久才有下一轮可收的
        foreach (var (id, window) in _windows.ToList())
        {
            // 可见但被整屏遮挡的窗与隐藏窗走同一条判据——用户"看不见它"是同一件事；
            // 纯可见又没被遮挡的窗不归这条链管：它就在用户眼皮底下。
            if (window.IsVisible && !window.IsOccluded) continue;
            var invisibleFor = WidgetReclaimPolicy.InvisibleFor(window.HiddenFor(), window.OccludedFor());
            if (!WidgetReclaimPolicy.ShouldReclaim(window.Kind, invisibleFor))
            {
                if (invisibleFor < WidgetReclaimPolicy.HiddenGrace)
                {
                    var left = WidgetReclaimPolicy.HiddenGrace - invisibleFor;
                    if (remaining is null || left < remaining) remaining = left;
                }
                StarLog.Info($"[内存] 不收 {WidgetStorage.KindTitle(window.Kind)}：{WidgetReclaimPolicy.Reason(window.Kind, invisibleFor)}");
                continue;
            }
            if (window.IsVisible)
            {
                // 被遮挡的可见窗：几何从没因遮挡落过盘（遮挡不动窗口），收之前必须把摆位写进去，
                // 否则复原时按旧档重建会跳回上一次落盘的位置。persist:true 让 CloseInternal 里那一趟去写。
                CloseInternal(id, persist: true);
                // 记下"收它那一刻它所在的那块屏"：遮挡结束、那块屏重新露出来时分帧复原
                // （WidgetManager.Occlusion 段的 RestoreOccludedReclaimedAsync）。
                _occludedReclaimed[id] = window.OccludedMonitorKey;
                reclaimed++;
                StarLog.Info($"[内存] 回收被遮挡的可见组件窗口 {WidgetStorage.KindTitle(window.Kind)}"
                    + $"（用户看不见已 {WidgetReclaimPolicy.Format(invisibleFor)}，遮挡结束后将复原）");
                continue;
            }
            // persist:false——几何在 HideTemporaryAll 那一刻已经整批落过盘，隐藏期间它不会自己变。
            // 这里再写一趟就是每轮回收 N 趟整档读写（AU 那批专门收掉过这件事，别再引回来）。
            CloseInternal(id, persist: false);
            reclaimed++;
            StarLog.Info($"[内存] 回收隐藏组件窗口 {WidgetStorage.KindTitle(window.Kind)}"
                + $"（已隐藏 {WidgetReclaimPolicy.Format(invisibleFor)}，关闭后在册 {_windows.Count} 颗）");
        }
        if (reclaimed > 0)
            StarLog.Info($"[内存] 本轮回收 {reclaimed} 颗组件窗口，在册 {_windows.Count} 颗");
        // 还有"藏得还不够久"的：按剩下的时间再排一次（加 1 秒余量，免得差几十毫秒空转一轮）。
        if (remaining is { } wait)
        {
            _reclaimTimer!.Stop();
            _reclaimTimer.Interval = wait + TimeSpan.FromSeconds(1);
            _reclaimTimer.Start();
        }
    }

    /// <summary>
    /// 一批窗口各自的几何<b>共用一次读档、最多一次落盘</b>。<see cref="WidgetStorage.Mutate"/> 存在的理由就在这里：
    /// <c>WidgetWindow</c> 自己 Load+Save 的话，N 个窗口就是 N 趟整档读写（隐藏/关闭/协同拖动都会踩到）。
    /// 一个窗口都没写动到（实例已移除）时一次盘都不写。
    /// </summary>
    private void PersistBoundsFor(IReadOnlyList<WidgetWindow> windows) =>
        _storage.Mutate(data =>
        {
            var wrote = false;
            foreach (var w in windows) wrote |= w.WriteBoundsInto(data);
            return wrote;
        });
}
