#nullable enable
using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions.I18n;
using StarMark.Core.Widgets;
using StarMark.UI.ViewModels;
using StarMark.UI.Views;

namespace StarMark.UI.Services;

/// <summary>
/// 组件内容工厂：负责"某种组件的内容长什么样"，窗口宿主只负责承载。
/// 移植自 DeskBox <c>Services/WidgetContentFactory.cs</c>（DeskBox 自 v1.2.0 起以 GPL-3.0 授权，本档为其 GPL-3.0 派生）的分层思路——
/// 元数据在 <see cref="WidgetRegistry"/>，创建逻辑在工厂，生命周期与层级在窗口/管理器。
/// 新增组件只需在此注册一个委托，不必修改 <c>WidgetWindow</c>。
/// </summary>
public sealed class WidgetContentFactory
{
    private readonly Dictionary<WidgetKind, Func<WidgetWindow, UIElement>> _builders = new();

    public static WidgetContentFactory Default { get; } = CreateDefault();

    public void Register(WidgetKind kind, Func<WidgetWindow, UIElement> builder)
    {
        _builders[kind] = builder;
    }

    public bool CanBuild(WidgetKind kind) => _builders.ContainsKey(kind);

    public UIElement Build(WidgetKind kind, WidgetWindow host)
    {
        if (_builders.TryGetValue(kind, out var builder))
        {
            return builder(host);
        }

        string title = WidgetStorage.KindTitle(kind);
        return new TextBlock
        {
            Text = Locale.Fmt("widget.notImplemented", title),
            Margin = new Thickness(16),
            Opacity = 0.6,
        };
    }

    private static WidgetContentFactory CreateDefault()
    {
        var factory = new WidgetContentFactory();
        factory.Register(WidgetKind.QuickLaunch, w => new QuickLaunchWidget(w.Storage, w.Manager, w.InstanceId, w));
        factory.Register(WidgetKind.Todo, w => new TodoWidget(w.Repository, w.InstanceId));
        factory.Register(WidgetKind.QuickNote, w => new QuickNoteWidget(w.Repository, w.InstanceId));
        // 时钟现在带着"这个实例的闹钟"（批次 RU），所以要拿到自己的配置与管理器才能读写与落盘。
        factory.Register(WidgetKind.Clock, w => new ClockWidget(w.Config, w.Manager));
        factory.Register(WidgetKind.Search, w => new SearchWidget(w.Repository));
        // 差异化条目格：四种模式共用一个 ItemGridWidget，按 WidgetKind 决定查询策略。
        factory.Register(WidgetKind.TagGrid, w => new ItemGridWidget(ItemGridMode.Tag, w));
        factory.Register(WidgetKind.Clipboard, w => new ItemGridWidget(ItemGridMode.Clipboard, w));
        factory.Register(WidgetKind.Activity, w => new ItemGridWidget(ItemGridMode.Activity, w));
        factory.Register(WidgetKind.Pinned, w => new ItemGridWidget(ItemGridMode.Pinned, w));
        // Phase C：今日速览（日期 + 农历/节日 + 倒计时 + 常看条目）
        factory.Register(WidgetKind.Glance, w => new GlanceWidget(w.Repository));
        // Phase C：天气（Open-Meteo 实况 + 未来三天）+ 音乐（SMTC 播放控制）
        factory.Register(WidgetKind.Weather, _ => new WeatherWidget());
        factory.Register(WidgetKind.Music, _ => new MusicWidget());
        // 效率组件批次 LA：计算器（历史带按实例持久化，故要拿到实例配置与管理器）
        factory.Register(WidgetKind.Calc, w => new CalcWidget(w.Config, w.Manager));
        factory.Register(WidgetKind.WorldClock, w => new WorldClockWidget(w.Config, w.Manager));
        factory.Register(WidgetKind.Countdown, w => new CountdownWidget(w.Config, w.Manager));
        factory.Register(WidgetKind.Focus, w => new FocusTimerWidget(w.Config, w.Manager));
        // 效率组件批次 MM：系统监控（勾选按实例持久化；采样只在窗口可见时进行）
        factory.Register(WidgetKind.SystemMonitor, w => new SystemMonitorWidget(w.Config, w.Manager));
        // 组件批次 ⑰（片350·P-313 第五刀）：Release 提醒——复用条目格控件，按 kind 过滤的 ReleaseSeen 事件流
        factory.Register(WidgetKind.Release, w => new ItemGridWidget(ItemGridMode.Release, w));
        // 组件批次 ⑱（片376·P-330 谱⑱头牌）：今日 star 摘要——每天翻一颗被遗忘的 star。
        // 单卡摘要形（非格族列表形），与今日速览同为自定义控件；翻牌选法与日锚见 DailyStarWidgetViewModel
        factory.Register(WidgetKind.DailyStar, w => new DailyStarWidget(w));
        // 组件批次 ⑱（续・片377·P-331）：研究队列进度——研究页那份进度的桌面摘要（纯进度卡，工作台在研究页）
        factory.Register(WidgetKind.ResearchProgress, w => new ResearchProgressWidget(w));
        return factory;
    }
}
