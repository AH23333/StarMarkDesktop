#nullable enable
using System.Linq;
using StarMark.Abstractions.I18n;

namespace StarMark.Core.Widgets;

/// <summary>组件内容的成熟阶段。</summary>
public enum WidgetContentStage
{
    Implemented,
    Placeholder
}

/// <summary>组件对用户的可见性。</summary>
public enum WidgetContentAvailability
{
    Available,
    Planned
}

/// <summary>
/// 组件外壳（标题栏/胶囊）的呈现模式，移植自 DeskBox <c>WidgetChromeMode</c>（DeskBox 自 v1.2.0 起以 GPL-3.0 授权，本档为其 GPL-3.0 派生）。
/// <para>
/// <b>持久化契约：只能追加、不得重排或改值。</b>此枚举经 <c>System.Text.Json</c> 按<b>底层整数</b>
/// 写入 <c>widgets.json</c>（全仓无 <c>JsonStringEnumConverter</c>），且 <c>WidgetStorage</c> 依赖
/// <c>0 == Standard</c> 作为遗留/缺省文件的兜底。显式钉死序号以防中途插值静默重映射既有配置。
/// </para>
/// </summary>
public enum WidgetChromeMode
{
    /// <summary>标准标题栏 + 内容。</summary>
    Standard = 0,
    /// <summary>收起为胶囊（Phase B 胶囊模式用）。</summary>
    Compact = 1,
    /// <summary>完全隐藏外壳，仅留内容（透明浮层）。</summary>
    Hidden = 2
}

/// <summary>
/// 组件类型的元数据描述。
/// 移植自 DeskBox <c>WidgetContentDescriptor</c>（DeskBox 自 v1.2.0 起以 GPL-3.0 授权，本档为其 GPL-3.0 派生）：把标题、图标、默认尺寸、可否缩放、
/// 成熟度、外壳模式等"按类型分支"的信息集中到一个不可变记录里，
/// 使新增组件只需在 <see cref="WidgetRegistry"/> 的清单中加一行，
/// 而不必到各处 switch 里补分支。
/// </summary>
public sealed record WidgetDescriptor(
    WidgetKind Kind,
    string TitleKey,
    string Glyph,
    int DefaultWidth,
    int DefaultHeight,
    bool IsResizable = true,
    WidgetContentStage Stage = WidgetContentStage.Implemented,
    WidgetContentAvailability Availability = WidgetContentAvailability.Available,
    bool CanCreateWindow = true,
    bool ShowInCreateEntry = true,
    // ── 对标 DeskBox WidgetContentDescriptor 的扩展维度（A-1 补齐）──
    /// <summary>默认外壳模式。</summary>
    WidgetChromeMode DefaultChromeMode = WidgetChromeMode.Standard,
    /// <summary>是否允许收起为胶囊（Phase B 胶囊模式前提）。</summary>
    bool CanHideChrome = true)
{
    /// <summary>带图标的展示名，用于托盘菜单 / 设置页。</summary>
    public string DisplayTitle => $"{Glyph} {Locale.T(TitleKey)}";

    public bool HasImplementedContent => Stage == WidgetContentStage.Implemented;
    public bool IsAvailable => Availability == WidgetContentAvailability.Available;
}

/// <summary>
/// 组件类型注册表：整个应用对"有哪些组件"的唯一事实来源。
/// 移植自 DeskBox <c>Services/WidgetRegistry.cs</c>（DeskBox 自 v1.2.0 起以 GPL-3.0 授权，本档为其 GPL-3.0 派生）。
/// 已规划但未实现的类型可以先注册进来（<c>CanCreateWindow: false</c>），
/// 使其配置可持久化，但不会被创建成窗口。
/// </summary>
public sealed class WidgetRegistry
{
    public static WidgetRegistry Default { get; } = new(CreateDefaults());

    private readonly IReadOnlyDictionary<WidgetKind, WidgetDescriptor> _map;
    private readonly IReadOnlyList<WidgetDescriptor> _list;

    public WidgetRegistry(IEnumerable<WidgetDescriptor> descriptors)
    {
        _list = descriptors.ToArray();
        _map = _list.ToDictionary(descriptor => descriptor.Kind);
    }

    /// <summary>全部已注册描述符，声明顺序有意义（设置页与托盘菜单按此顺序展示）。</summary>
    public IReadOnlyList<WidgetDescriptor> All => _list;

    public bool IsKnown(WidgetKind kind) => _map.ContainsKey(kind);

    /// <summary>取描述符；未注册的类型直接抛异常，避免静默走到默认分支。</summary>
    public WidgetDescriptor Get(WidgetKind kind) =>
        _map.TryGetValue(kind, out var descriptor)
            ? descriptor
            : throw new NotSupportedException($"组件类型 '{kind}' 未注册描述符。");

    public bool TryGet(WidgetKind kind, out WidgetDescriptor descriptor)
    {
        if (_map.TryGetValue(kind, out var found))
        {
            descriptor = found;
            return true;
        }

        descriptor = null!;
        return false;
    }

    public bool CanCreateWindow(WidgetKind kind) => TryGet(kind, out var d) && d.CanCreateWindow;

    /// <summary>可在"新建组件"入口中列出的类型。</summary>
    public IReadOnlyList<WidgetDescriptor> GetCreateEntryDescriptors() =>
        _list.Where(d => d.ShowInCreateEntry).ToArray();

    /// <summary>可真正创建窗口的类型（已实现且可用）。</summary>
    public IReadOnlyList<WidgetDescriptor> GetWindowDescriptors() =>
        _list.Where(d => d.CanCreateWindow && d.HasImplementedContent && d.IsAvailable).ToArray();

    // 单一事实来源：新增组件只在这里加一行。
    private static IEnumerable<WidgetDescriptor> CreateDefaults()
    {
        yield return new WidgetDescriptor(
            WidgetKind.QuickLaunch, "widget.kind.quickLaunch", "★", 320, 460);

        yield return new WidgetDescriptor(
            WidgetKind.Todo, "widget.kind.todo", "✅", 300, 380);

        yield return new WidgetDescriptor(
            WidgetKind.QuickNote, "widget.kind.quickNote", "📝", 300, 340);

        yield return new WidgetDescriptor(
            // 时钟同样可以缩放（字号随窗口自适应，见 ClockWidget.ApplyAdaptiveFontSize）
            WidgetKind.Clock, "widget.kind.clock", "🕒", 240, 170, IsResizable: true);

        yield return new WidgetDescriptor(
            WidgetKind.Search, "widget.kind.search", "🔍", 300, 130);

        // ── 差异化条目格（StarMark 护城河：全部基于统一 items 表，DeskBox 结构上做不到）──
        yield return new WidgetDescriptor(
            WidgetKind.TagGrid, "widget.kind.tagGrid", "🏷️", 300, 400);

        yield return new WidgetDescriptor(
            WidgetKind.Clipboard, "widget.kind.clipboard", "📋", 320, 420);

        yield return new WidgetDescriptor(
            WidgetKind.Activity, "widget.kind.activity", "🕘", 300, 400);

        yield return new WidgetDescriptor(
            WidgetKind.Pinned, "widget.kind.pinned", "⏫", 300, 380);

        // ── Phase C：今日速览（Glance）──
        // 节日 / 农历算法照搬 DeskBox 的 GlanceFestivalService（基于 .NET 内置 ChineseLunisolarCalendar）。
        yield return new WidgetDescriptor(
            WidgetKind.Glance, "widget.kind.glance", "📅", 300, 360);

        // ── Phase C：天气 ──
        // 数据源 Open-Meteo（免费、无需 API Key）；WMO 码映射照搬 DeskBox 的 WeatherCodeMapper。
        yield return new WidgetDescriptor(
            WidgetKind.Weather, "widget.kind.weather", "🌤️", 300, 320);

        // ── Phase C：音乐 ──
        // 走 Windows SMTC，读取系统当前播放会话并控制播放，不需要对接任何第三方播放器。
        yield return new WidgetDescriptor(
            WidgetKind.Music, "widget.kind.music", "🎵", 300, 240);

        // ── 效率组件批次 LA：计算器 ──
        // 表达式求值 / 单位换算 / 时间戳换算三页；换算率是内置静态表，断网可用，刻意不含汇率（发起人裁决）。
        yield return new WidgetDescriptor(
            WidgetKind.Calc, "widget.kind.calc", "🧮", 300, 400);

        // ── 效率组件批次 LB：世界时钟 ──
        // 只用 Windows 自带时区 Id（不引 TimeZoneConverter）；缺时区的极端环境逐行给原因，不静默少一行。
        yield return new WidgetDescriptor(
            WidgetKind.WorldClock, "widget.kind.worldClock", "🌍", 300, 360);

        // ── 效率组件批次 LC：倒计时 / 纪念日 ──
        // 存"墙上时钟 + 时区"而非 UTC 瞬间：每年重复项若按 UTC 月日推进，跨时区会把纪念日错开一整天。
        yield return new WidgetDescriptor(
            WidgetKind.Countdown, "widget.kind.countdown", "⏳", 300, 400);

        // ── 效率组件批次 LD：番茄钟 ──
        // 纯状态机在 Core（FocusTimer），UI 只传 now 与显示文本；第一版不做统计，重启即回空闲。
        // 必须可缩放：用户要把倒计时拉大成"桌面时钟"用（真机反馈：不可缩放等于少一种用法）。
        yield return new WidgetDescriptor(
            WidgetKind.Focus, "widget.kind.focus", "🍅", 250, 330);

        // ── 效率组件批次 MM：系统监控 ──
        // 判据在 Core（SystemMonitorPolicy），原生读数在 Integrations（SystemMetricsProbe）；
        // 采样只在有可见实例时进行（D7），所以隐藏起来的组件一次 P/Invoke 都不发。
        yield return new WidgetDescriptor(
            WidgetKind.SystemMonitor, "widget.kind.systemMonitor", "📊", 260, 300);

        // ── 组件批次 ⑰：Release 提醒（片350·P-313 第五刀）──
        // 行＝观察器入账的 ReleaseSeen 活动事件（star_release_baselines 那一路的旁支读面），
        // 复用最近活动格的查询/增量对齐/换语言机制（详见 ItemGridWidget 家族注释）。
        yield return new WidgetDescriptor(
            WidgetKind.Release, "widget.kind.release", "🚀", 300, 400);

        // ── 组件批次 ⑱：今日 star 摘要（片376·P-330 谱⑱头牌）──
        // 「每天翻一颗被遗忘的」：单卡摘要形（非格族列表形）——候选＝全库 star 按
        // forgotten 序（最久未打开在前），日锚（widgets.json 的 DailyStarPick）定当天那颗。
        yield return new WidgetDescriptor(
            WidgetKind.DailyStar, "widget.kind.dailyStar", "⭐", 300, 340);

        // ── 组件批次 ⑱（续）：研究队列进度（片377·P-331）──
        // 纯进度摘要卡：研究页是工作台，组件只报进度（进度行＋进度条＋去研究页按钮＋空态）。
        // 读腿零新增——GetResearchTodosAsync（含已完成）现成，计数 LocalItemState.IsDone 现算；
        // 进度行/空态复用 page.research.*（同一句话同一语义，研究页那句就是这一句）。
        yield return new WidgetDescriptor(
            WidgetKind.ResearchProgress, "widget.kind.researchProgress", "🔬", 300, 260);
    }
}
