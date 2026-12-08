#nullable enable
using System.Threading;
using Microsoft.UI.Xaml;
using Microsoft.Extensions.DependencyInjection;
using StarMark.Abstractions;
using StarMark.Abstractions.Backup;
using StarMark.Abstractions.I18n;
using StarMark.Core.Backup;
using StarMark.Core.Hotkeys;
using StarMark.Core.Widgets;
using StarMark.Core.Performance;
using StarMark.Core.Startup;
using StarMark.UI.Helpers;
using StarMark.UI.Services;
using StarMark.UI.ViewModels;

namespace StarMark.UI;

/// <summary>
/// WinUI 3 应用程序入口。DI 容器 + 数据库初始化 + 单实例 + 桌面组件。
/// </summary>
public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public static MainWindow? MainWindow { get; private set; }

    private Window? _window;

    /// <summary>单实例互斥体（进程生命周期内保持引用，防止被 GC 释放）。</summary>
    private static Mutex? _singleInstanceMutex;
    private const string SingleInstanceMutexName = "Local\\StarMark.Desktop.SingleInstance";

    /// <summary>
    /// 启动参数：<c>--resolve-ghost &lt;pid&gt;</c>＝"我是为了收掉一台残留进程才被提权重启的"。
    /// 提权实例在抢互斥体<b>之前</b>先按这个 pid 收一次（见 <see cref="ResolveStaleInstanceFromArgs"/>）。
    /// </summary>
    private const string ResolveGhostArg = "--resolve-ghost";

    public App()
    {
        InitializeComponent();
        // 启动刻度的"本线程 CPU"这一列由这里接线（批次 TC）：刻度本身在 Abstractions 层，那一层不许碰 Win32，
        // 而按线程的 CPU 时间在 net9 只能是 kernel32 的活。**必须在第一把刻度之前接上**，
        // 没接线不是崩溃而是那一列一直空白，所以刻度侧会在第一次用到时说一次（UIStallWatchdog.InstallSelfCpuReader）。
        UIStallWatchdog.InstallSelfCpuReader();
        // 全局未处理异常：写日志并置 Handled=true 兜住，绝不让单次 UI 异常杀掉整个进程。
        // 关键背景：WinUI 3 中若这里不设 e.Handled，任何从点击处理里冒出的未处理异常
        // （例如组件落盘时 WidgetStorage.Save 撞上 OneDrive/杀软文件锁抛 IOException，
        //  该调用经 OnUiAsync 在 UI 线程同步内联执行，直接逃出点击处理）都会让应用崩溃。
        // 组件/主界面是常驻桌面工具，一次操作失败应降级为"这条没存上"而非整个应用闪退。
        // 注：真正的原生 AccessViolation（踩坑 #60 那类）非托管异常，本兜不住，靠调用点自身规避。
        UnhandledException += (_, e) =>
        {
            StarLog.Error($"UI 未处理异常（已拦截，进程继续）: {e.Exception}");
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            StarLog.Error($"非 UI 线程未处理异常: {e.ExceptionObject}");
        };
    }

    /// <summary>
    /// 启动期异常的兜底弹窗：避免在 OnLaunched 抛错时进程静默退出、用户看到"双击无反应"。
    /// 用 Win32 MessageBox（不依赖任何 XAML 窗口，启动早期即可用）。
    /// </summary>
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    private static void ShowStartupError(Exception ex)
    {
        try { StarLog.Error("启动失败", ex); } catch { }
        try
        {
            var logPath = StarLog.LogDirectory;
            MessageBoxW(IntPtr.Zero,
                $"StarMark 启动失败：\n\n{ex.GetType().Name}: {ex.Message}\n\n详细日志见：\n{logPath}",
                "StarMark 启动错误", 0x10 /* MB_ICONERROR */);
        }
        catch { }
    }

    /// <summary>
    /// 交接前让出单实例互斥体：提权/重启出的新实例会在数百毫秒内起跑并抢这把锁，
    /// 而旧进程要等 Environment.Exit 之后 OS 才释放句柄。抢锁失败的新实例会走
    /// 「激活已有窗口 + 自己退出」——它激活的正是那个马上消失的旧窗口，结果两个进程都没了，
    /// 用户看到的就是"双击没反应 / 闪退"。所有"拉起新进程后自己退出"的路径都必须先调这里。
    /// </summary>
    public static void ReleaseSingleInstanceForHandoff()
    {
        var m = _singleInstanceMutex;
        _singleInstanceMutex = null;
        if (m is null) return;
        try { m.ReleaseMutex(); } catch (ApplicationException) { }   // 非持有者释放会抛，交接场景下无所谓
        m.Dispose();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // 会话边界标记：日志里此前没有任何"开始/结束"行，用户报"闪退"时无从判断一次运行
        // 是正常关闭还是被打断。ProcessExit 在正常返回与 Environment.Exit 两条路径都会触发，
        // 因此"有会话开始、无进程退出"就等价于异常终止，可直接把崩溃时刻与最后一次操作对齐。
        // build= 是这一行第二次被要求承担职责：真机反馈里出现过"修好的代码在树里、跑的是旧产物"
        // 而双方都不知道（VS 源码没变时 F5 不重编，产物时间戳看不出），于是"问题依旧"被当成了
        // "修复无效"。会话边界带上构建时刻，一句日志就能把这两种解释分开。
        StarLog.Info($"===== StarMark 会话开始 pid={Environment.ProcessId} elev={Privilege.IsElevated()} " +
            $"build={BuildInfo.Display} =====");
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            StarLog.Info($"===== StarMark 进程退出 pid={Environment.ProcessId} =====");

        // 上一轮用户同意"提权收掉残留进程"时，这次就是来兑现的：必须在抢互斥体之前做，
        // 否则残留还攥着那把锁，我们自己就是那个"唤起不到窗口 → 自我退出"的新实例。
        ResolveStaleInstanceFromArgs();

        // 单实例：再次启动时唤起已有主窗口并退出新进程
        _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName,
            createdNew: out var createdNew);
        if (!createdNew)
        {
            if (TryActivateExistingInstance())
            {
                StarLog.Info("二次启动：已唤起已有实例，退出本进程");
                Environment.Exit(0);
                return;
            }
            // 唤不起：对面要么是一具没有窗口的残留（退出没结束进程留下的），要么正好在消失。
            // 这两种都不该让用户对着"双击没反应"猜，所以先试着把锁拿回来，拿不回才退。
            var problem = TryRecoverStaleInstance();
            if (problem is not null)
            {
                StarLog.Warn($"二次启动：既唤不起也没能回收残留，退出本进程。原因：{problem}");
                Environment.Exit(0);
                return;
            }
        }

        // 1. 构建 DI 容器
        var services = new ServiceCollection();

        // 数据访问层
        var dbFactory = new StarMark.Data.DbConnectionFactory();
        services.AddSingleton(dbFactory);
        services.AddSingleton(sp => new StarMark.Data.MigrationRunner(sp.GetRequiredService<StarMark.Data.DbConnectionFactory>()));
        services.AddSingleton<IItemRepository, StarMark.Data.ItemRepository>();

        // 备份与恢复（P0-2）：不可重建的用户元数据需要可导出/回滚
        services.AddSingleton<IBackupRepository, StarMark.Data.BackupRepository>();
        services.AddSingleton<BackupService>();
        // ㉝交换档导出引擎（P-323·片361）：读 IItemRepository 产可交换 JSON，设置页备份卡「导出交换档」那条路。
        services.AddSingleton<StarMark.Core.Exchange.StarExchangeService>();
        services.AddSingleton<StarMark.Core.Exchange.StarListExporter>();
        // ⑲每周 digest 引擎（P-332·片378·谱⑲）：读 IItemRepository 产周报 markdown，
        // 命令面板「每周 digest」那条路（预览与导出同一扇窗）。
        services.AddSingleton<StarMark.Core.Exchange.WeeklyDigestExporter>();
        // AI 通道网关（批次 A）。单例：它持有两个 HttpClient，按窗口创建会攒出连接池；
        // 批次 B 的批量整理也从这里取同一个实例，配置与"能不能用"的判定只此一份。
        services.AddSingleton<StarMark.Integrations.Ai.AiGateway>();
        // §20.1 用量账本：一张 ai_usage 表、一个写入口（AiClassifyService 的检查点回调）。
        // 注册在分类服务之前，构造顺序不成问题（容器按请求顺序现起）。
        services.AddSingleton<IAiUsageRepository, StarMark.Data.AiUsageRepository>();
         services.AddSingleton<StarMark.UI.Services.AiClassifyService>();
         // ㉜AI 摘要（P-337·片385）：一句话「这项目/条目是干嘛的」——预算闸复用 AiClassifyService
         // 那一道（§20.2 唯一入口），用量入 feature="summary" 同一本账（§20.1）。
         services.AddSingleton<StarMark.UI.Services.AiSummaryService>();

        // 内置剪贴板历史：单例持有监听窗口与去重闸门。开关默认关 ⇒ 本会话绝不 TryStart（零读取、零落盘）。
        services.AddSingleton(sp => new StarMark.Integrations.Clipboard.ClipboardWatcher(
            sp.GetRequiredService<IItemRepository>()));

        // 集成适配层
        // P0-1b：本地文件索引配置从设置读取后注入 EverythingSource（避免 Integrations 反向依赖 UI）。
        var fileSettings = new StarMark.UI.Helpers.SettingsStore();
        // SettingsStore 必须作为单例登记：WidgetWindow.Reveal 等处通过 App.Services.GetRequiredService<SettingsStore>()
        // 取用它。此前只 new 了本地实例却未注册，导致每次显示组件都在 Reveal 早期抛
        // InvalidOperationException（No service for type ... SettingsStore），被 UI 线程未处理异常安全网吞掉后
        // 组件既不显示也不套主题/材质——表现为"材质不切换、数据不同步、四种材质看不出区别"。
        services.AddSingleton(fileSettings);
        // 本地磁盘搜索总开关（P0-1b 的 Roots/MaxCount 已在批次 VQ 随「索引进库」一起拆掉：那颗按钮只落盘配置、
        // 真进库要等顶栏同步，而四条失败出口全都无声 ⇒ 用户读作"已进库"，实际一条没有）。
        services.AddSingleton(new StarMark.Integrations.Everything.FileIndexOptions
        {
            Enabled = fileSettings.LoadLocalDiskSearchEnabled(),
        });
        services.AddSingleton<StarMark.Integrations.Everything.EverythingQueryQueue>();
        services.AddSingleton<StarMark.Integrations.Everything.EverythingSource>(sp =>
            new StarMark.Integrations.Everything.EverythingSource(
                sp.GetRequiredService<StarMark.Integrations.Everything.EverythingQueryQueue>(),
                sp.GetRequiredService<StarMark.Integrations.Everything.FileIndexOptions>()));
        services.AddSingleton<IItemSource>(sp => sp.GetRequiredService<StarMark.Integrations.Everything.EverythingSource>());

        services.AddSingleton(sp =>
            StarMark.Integrations.GitHub.GitHubOptions.Load().WithEnvironmentOverrides());
        services.AddSingleton<StarMark.Integrations.GitHub.GitHubClient>();
        // 客户端**延迟到第一次真要发请求时**才从容器取（P-135 剩半边：没配 Token 的人启动期不该多建一对 HttpClient），
        // 且取的就是容器里那唯一一颗——设置页保存 Token 后推凭据推的也是它（P-140：旧写法源自己 new 第二颗，
        // 于是"填了 Token、界面说已配置、点同步却 401"，只能重启）。
        services.AddSingleton(sp => new StarMark.Integrations.GitHub.GitHubSource(
            sp.GetRequiredService<StarMark.Integrations.GitHub.GitHubOptions>(),
            sp.GetRequiredService<IItemRepository>(),
            () => sp.GetRequiredService<StarMark.Integrations.GitHub.GitHubClient>()));
        services.AddSingleton<IItemSource>(sp => sp.GetRequiredService<StarMark.Integrations.GitHub.GitHubSource>());

        // GitHub 热榜（不入库的候选流）：抓取在 Integrations、编排在 Core、缓存写在 sync_state（键前缀 trending:）。
        // Token 走 tokenProvider 现取而非构造期快照 ⇒ 设置里改了 Token 不需要重启就能按新配额抓取。
        services.AddSingleton<StarMark.Abstractions.Trending.ITrendingSource>(sp =>
            new StarMark.Integrations.Trending.TrendingFetcher(
                tokenProvider: () => sp.GetRequiredService<StarMark.Integrations.GitHub.GitHubOptions>().Token));
        services.AddSingleton(sp =>
            new StarMark.Core.Trending.TrendingService(
                sp.GetRequiredService<StarMark.Abstractions.Trending.ITrendingSource>(),
                (key, ct) => sp.GetRequiredService<IItemRepository>().GetSyncStateAsync(key, ct),
                (key, val, ct) => sp.GetRequiredService<IItemRepository>().SetSyncStateAsync(key, val, ct)));
        // 「已 Star / 已收藏」的会话态：远端 Star 成功后先记在这里，避免同步前刷新又显示成未 Star。
        services.AddSingleton<StarMark.Abstractions.Trending.TrendingStarState>();

        // 检查更新（批次 UE）：契约在 Abstractions、抓取在 Integrations、编排在 Core，这里只把它们接起来。
        // **自动那一路仍然只读**：每天那一发只问"这个仓库发布了哪一版"，往磁盘上写的只有"上次查的结果"那五格设置。
        // Token 仍走 tokenProvider 现取（热榜同一条）：改完 Token 不必重启就能按新配额问。
        services.AddSingleton<StarMark.Abstractions.Updates.IReleaseSource>(sp =>
            new StarMark.Integrations.Updates.GitHubReleaseSource(
                tokenProvider: () => sp.GetRequiredService<StarMark.Integrations.GitHub.GitHubOptions>().Token));
        // 状态宿主就是设置档那一份（必须复用容器里那颗单例：两处各 new 一个 SettingsStore 会互相盖写）
        services.AddSingleton<StarMark.Core.Updates.IUpdateStateStore>(
            sp => sp.GetRequiredService<StarMark.UI.Helpers.SettingsStore>());
        services.AddSingleton(sp => new StarMark.Core.Updates.UpdateService(
            sp.GetRequiredService<StarMark.Abstractions.Updates.IReleaseSource>(),
            sp.GetRequiredService<StarMark.Core.Updates.IUpdateStateStore>()));
        // 「立即更新」（批次 UG-3）：**只有他点那一下才会下载与替换**，所以这一对也接进容器。
        // 取包那颗不带 Token（发布资产是匿名可下的）：把凭据递进一条"往盘上写字节"的链路是多余的攻击面。
        // 编排在 Core（UpdateApplier），UI 只递给它一个标签——落点、地址、验签全在 Core 里自己算。
        services.AddSingleton<StarMark.Abstractions.Updates.IUpdatePackageSource>(
            _ => new StarMark.Integrations.Updates.GitHubUpdatePackageSource());
        services.AddSingleton(sp => new StarMark.Core.Updates.UpdateApplier(
            sp.GetRequiredService<StarMark.Abstractions.Updates.IUpdatePackageSource>()));

        // 浏览器书签源（Chrome / Edge）
        services.AddSingleton<StarMark.Integrations.Bookmarks.ChromeBookmarksSource>();
        services.AddSingleton<IItemSource>(sp => sp.GetRequiredService<StarMark.Integrations.Bookmarks.ChromeBookmarksSource>());
        services.AddSingleton<StarMark.Integrations.Bookmarks.EdgeBookmarksSource>();
        services.AddSingleton<IItemSource>(sp => sp.GetRequiredService<StarMark.Integrations.Bookmarks.EdgeBookmarksSource>());

        // Ditto 剪贴板源（直读 Ditto 的剪贴板库）
        services.AddSingleton<StarMark.Integrations.Ditto.DittoSource>();
        services.AddSingleton<IItemSource>(sp => sp.GetRequiredService<StarMark.Integrations.Ditto.DittoSource>());

        // 应用服务层
        services.AddSingleton<StarMark.Core.Search.SearchService>();
        services.AddSingleton<StarMark.Core.Sync.SyncCoordinator>();
        // GitHub Star 存活巡检器（片297·P-309）：客户端经工厂取容器里那唯一一颗（口径同 GitHubSource
        // 的 P-140 先例——设置页保存 Token 后推凭据推的是容器那颗，巡检探针必须共享同一颗才吃得到）。
        services.AddSingleton(sp => new StarMark.Core.Sync.StarHealthAuditor(
            sp.GetRequiredService<IItemRepository>(),
            () => sp.GetRequiredService<StarMark.Integrations.GitHub.GitHubClient>()));
        // GitHub Star 自动打标器（片300·P-311）：零标签 star 的本地启发式收纳（语言＋官方 topics），
        // 纯本地零 API；写半边走 ApplyAutoTagsAsync（无活动流水的批量变体，#51 口径）。
        services.AddSingleton<StarMark.Core.Sync.StarAutoTagger>();
        // GitHub Star release 观察器（片304·P-313 第一刀：③变化提醒引擎）：已 star 项目的
        // 「发新 release」观察（基线表 v10＋按 repo id 查 /releases/latest＋tag 比对）。
        // 客户端经工厂取容器里那唯一一颗（口径同上面巡检器那条）。
        services.AddSingleton(sp => new StarMark.Core.Sync.ReleaseAuditor(
            sp.GetRequiredService<IItemRepository>(),
            () => sp.GetRequiredService<StarMark.Integrations.GitHub.GitHubClient>()));
        // README 离线快照器（片381·P-335 ㉖「离线快照资料馆」第一刀：引擎刀）：每颗在册 star 的
        // README 攒一份离线档（ReadmeArchive 档库＋star_readme_snapshots 行 v19），
        // 「star 变成攒下的资料库」——GitHub 挂了/仓库没了也翻得到（404 也不怕：旧档不抹）。
        // 客户端经工厂取容器里那唯一一颗（口径同上面巡检器/观察器那条）。
        services.AddSingleton(sp => new StarMark.Core.Sync.ReadmeArchiver(
            sp.GetRequiredService<IItemRepository>(),
            () => sp.GetRequiredService<StarMark.Integrations.GitHub.GitHubClient>()));
        // 研究队列（片302·P-312）：star 一键变「研究 {repo}」待办的入队服务（统一条目模型＋extra_json 研究链，
        // 队列不是新表）；界面刀出按钮时从这里取。
        services.AddSingleton<StarMark.Core.Widgets.ResearchQueueService>();
        // 规则引擎（⑭·片329·P-320 第一刀：引擎半刀）：rules/rule_runs 的存储腿＋引擎本体
        // （加载→评估→动作→台账；add_tag/add_todo 两枚动作，编辑器＝下一刀）。
        services.AddSingleton<StarMark.Data.RuleRepository>();
        services.AddSingleton<StarMark.Core.Rules.RuleEngine>();
        services.AddSingleton<StarMark.Core.Diagnostics.DiagnosticsService>();

        // 桌面组件（DeskBox 式独立小组件）
        services.AddSingleton<WidgetStorage>();
        services.AddSingleton<WidgetManager>();
        // 内存门禁（常驻进程按性能模式预算回收）。MemoryReclaimer 设计为静态单例（Default），
        // 构造器不公开（internal，DI 照样 new 不出来、单测可造实例做状态隔离），
        // 注册其单例实例，GetRequiredService 才能取到并 Start。
        services.AddSingleton(MemoryReclaimer.Default);

        // 全局快捷键（动作映射 + 冲突允许；见 HotkeyService）
        services.AddSingleton<HotkeyService>();
        services.AddSingleton<AutostartService>();

        // ViewModel 层
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<SearchPageViewModel>();
        services.AddSingleton<FolderTreePageViewModel>();
        services.AddSingleton<TagsPageViewModel>();
        services.AddTransient<ActivityPageViewModel>();
        // 研究队列页 VM（P-312 第三刀·片351）：transient——每页一份，进页即装载现读，
        // 不持跨页状态（与活动页同款；唯一的写路径 Toggle 都落在库里，不在 VM 上留账）。
        services.AddTransient<ResearchPageViewModel>();
        services.AddTransient<HiddenPageViewModel>();
        services.AddTransient<ClipboardPageViewModel>();
        // 热榜页 VM 用单例：页面每次进入都重读设置与缓存，抓取结果与两个动作的回填状态留在这一份上，
        // 切走再回来不必重抓（它同时是 TrendingItemActions.NoticeRaised 的唯一订阅者， transient 会累积委托）。
        services.AddSingleton<TrendingPageViewModel>();
        // RSS 页 VM 同样是单例：它持有这一轮抓到的条目，并且是 RssItemActions.NoticeRaised 的唯一订阅者
        // （transient 会让每次进页面都多挂一个委托，回报就会重复）。
        // 缓存档必须在它之前就能解析到——没注册的话 GetRequiredService 在构造 VM 时当场抛，
        // 表现是"点 RSS 这一页没反应"（SettingsStore 未入 DI 那次踩过同一处，批次 H1）。
        services.AddSingleton<StarMark.Core.Feed.RssCacheStore>();
        services.AddSingleton<RssPageViewModel>();
        services.AddTransient<SettingsPageViewModel>();

        Services = services.BuildServiceProvider();

        // 性能模式设置来源注入（MemoryReclaimer 经 PerformanceSettingsPolicy 读取预算）
        try { PerformanceSettingsPolicy.Provider = fileSettings; }
        catch (Exception pex) { StarLog.Error("性能模式设置来源注入失败", pex); }

        // 本地磁盘搜索<b>不再</b>把自己提权重启（P-108 改判，2026-09-29 实测）。
        // 当年提权的理由是"要连上以管理员运行的 Everything"；真机量下来两边都不需要：
        //   · 我们自带并拉起的引擎在 %LOCALAPPDATA%\StarMark\everything\Everything.exe，实测 IL = S-1-16-8192（普通）；
        //   · 同权限的 WM_COPYDATA IPC 本来就不被 UIPI 拦，提权对"能不能搜到"没有任何增益。
        // 而自我提权换回来的是整族跨完整性故障：资源管理器拖进／拖出被静默掐掉（快捷启动、拖出到桌面全废）、
        // 系统文件对话框调不起来（备份那条链因此专门做过兜底）、每次启动弹一次 UAC。
        // 保留的出口：App 仍会在启动行记 elev=，跨 IL 残留的收法（--resolve-ghost）也留着——那是"对面权限比我们先"
        // 时的处置，不再是"我们主动把权限抬上去"。
        if (fileSettings.LoadLocalDiskSearchEnabled())
            StarLog.Info("本地磁盘搜索：按普通权限运行（不自我提权），Everything 由下面的就绪流程就地准备。");

        // Everything 就绪流程（下载 SDK / 主程序未运行时自动安装）——仅在用户开启「本地磁盘搜索」后执行。
        // 默认关时绝不在此下载/安装/拉起 Everything，满足"轻度用户零打扰、默认零内存"。
        if (fileSettings.LoadLocalDiskSearchEnabled())
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await Services.GetRequiredService<StarMark.Integrations.Everything.EverythingSource>()
                        .EnsureReadyAsync();
                }
                catch { /* 内部已兜底 */ }
            });
        }

        try
        {
            // 应用级主题（必须在首个窗口创建前设置）
            ThemeManager.ApplyAppLevelTheme(fileSettings.LoadTheme());

            // 自定义背景色在首个窗口创建前初始化，避免首屏先按系统色着色再刷新。
            Helpers.ThemeAccent.Apply(fileSettings.LoadThemeAccent());

            // 2. 执行数据库迁移
            Services.GetRequiredService<StarMark.Data.MigrationRunner>().EnsureSchema();
            StarMark.Abstractions.StartupProfile.Mark("DI 与数据库迁移完成");

            // 2.1 「种子数据」整段删除（批次 VQ）。那颗 seeder 的自述就是"接入同步后可移除"，而那一天早到了：
            // 它会把三条假 GitHub/书签条目和一条**指向不存在的文件**的假路径（技术文档.md）灌进用户真库——
            // 用户报的"文件夹树里留着早已删除的测试用例路径、点开没反应又删不掉"，第一颗就是它。
            // 现在库里有什么＝用户自己登记或同步来的，空库就照实显示"暂无条目"。
            StarMark.Abstractions.StartupProfile.Mark("种子数据（已移除，空库不再灌假条目）");

            // 2.2 本地条目（待办/随记）迁移进统一 items 表（幂等，一次）
            try
            {
                var repo = Services.GetRequiredService<IItemRepository>();
                var migration = new LocalItemsMigration(new WidgetStorage(), repo);
                Task.Run(() => migration.MigrateAsync(CancellationToken.None)).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                StarLog.Error("本地条目迁移失败", ex);
            }
            StarMark.Abstractions.StartupProfile.Mark("本地条目迁移");

            // 3. 显示主窗口
            // 界面语言要在第一个窗口建出来之前定（批次 WI-1）：晚一步的表现不是"晚一点才变英文"，
            // 而是先按默认档建一整窗、再重贴一遍——那一闪用户看得见，注册表里还会留下一批只按旧语言取过词的元素。
            Locale.TrySet(Locale.Resolve(fileSettings.LoadUiLanguageCode(), AppLanguages.SystemLanguageTags()));
            UiLanguageOverride.Apply();   // 框架资源那条语言链与自表对齐（WI-34；顺序在 TrySet 之后＝覆盖读的是最终 Locale）
            _window = new MainWindow();
            MainWindow = _window as StarMark.UI.MainWindow;
            StarMark.Abstractions.StartupProfile.Mark("主窗构造（含首屏导航）");
            _window.Activate();
            StarMark.Abstractions.StartupProfile.Mark("首帧提交");
            UIStallWatchdog.Start(_window.DispatcherQueue);   // 卡顿取证：把"卡死了"变成日志里的时长与当时的页面

            // 3.1 自动备份（P-51 → 批次 BK：间隔可调、可关，并且开着时真的按间隔巡查）：
            // 不可重建的笔记/标签/组件数据不能只靠用户记得手动导出。
            // 先延后 20 s 补一次（避开与迁移、组件创建抢同一批磁盘 I/O），再起巡查定时器。
            _ = Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                await AutoBackupScheduler.ProbeAsync(
                    fileSettings, Services.GetRequiredService<BackupService>()).ConfigureAwait(false);
            });
            AutoBackupScheduler.Start(fileSettings, Services.GetRequiredService<BackupService>());

            // 3.1b 检查更新（批次 UE）：与自动备份同一配方——先让出首屏那 20 秒再问第一次，之后每小时巡查
            // "距上次满 24 小时了没"。开关关着时连定时器都不建（"看着关了其实还在上网问"是最难发现的不诚实）。
            try
            {
                var updates = Services.GetRequiredService<StarMark.Core.Updates.UpdateService>();
                UpdateScheduler.ScheduleFirstProbe(fileSettings, updates);
                UpdateScheduler.Start(fileSettings, updates);
                // 片280：更新完成后的说明卡。排在巡查起好之后（它自己会让出 10 秒），
                // 与开关无关都排——开关只管"弹不弹"，记账（上一场是哪一版）永远要走。
                UpdateScheduler.ScheduleChangelogAfterUpdate(updates);
            }
            catch (Exception uex)
            {
                StarLog.Error("更新检查排程没起来（不影响其它功能，设置里点「立即检查」仍然可用）", uex);
            }

            // 3.2 剪贴板历史（默认关）：开着才建监听窗口。必须在 UI 线程建——HWND_MESSAGE 的 WndProc
            // 由所属线程的消息泵驱动，线程池线程没有消息泵就永远收不到 WM_CLIPBOARDUPDATE。
            try
            {
                if (fileSettings.LoadClipboardHistoryEnabled())
                    ApplyClipboardHistory(true);
            }
            catch (Exception cex)
            {
                StarLog.Error("剪贴板历史启动失败（不影响其它功能）", cex);
            }

            // 3.1c 自动摘抄回执（片390·P-336 余刀）：监听管道在后台线程挂上摘抄后，主窗给一条短通知
            // （「已自动摘抄 → {条目标题}」）。事件在线程池上发（ReadLoopAsync 的轮次），回 UI 线程
            // 靠 DispatcherQueue；主窗不在（还没建起来/正在退出）就只留 watcher 那边的日志——
            // 通知是顺手的事，摘抄本身在库里。
            try
            {
                var watcherForExcerpt = Services.GetRequiredService<StarMark.Integrations.Clipboard.ClipboardWatcher>();
                watcherForExcerpt.AutoExcerptAttached += (_, title) =>
                {
                    var window = MainWindow;
                    if (window is null) return;
                    // ⛔ `_ = TryEnqueue(...)`：lambda 参数 `_`（long——事件签名那格）会遮蔽
                    // discard（本档 485 行注释记过同一坑），赋值就成了 bool→long。返回值本就
                    // 只是「排上了没」，排不上＝主窗在退出，日志那行已经在 watcher 侧。
                    window.DispatcherQueue.TryEnqueue(() =>
                        MainWindow?.ShowSnapshotNotice(Microsoft.UI.Xaml.Controls.InfoBarSeverity.Success,
                            LocMessage.Of("excerpt.auto.attached", title), 4000));
                };
            }
            catch (Exception aex)
            {
                StarLog.Error("自动摘抄回执订阅失败（不影响摘抄本身，只影响通知）", aex);
            }

            // 3.2b 剪贴板图片对账（§4：默认开、<b>不设关</b>——安全护栏留一个"可以关掉不看"的口子就没护栏了）。
            // 放在池线程、并让出首屏那几秒：它要读一次目录、最多改几条标记，
            // 而这些写恰好会与首屏的读抢那把库写锁（"启动后 1.5–3 秒 UI 冻结"正在被量，别再给它添一份）。
            // 片292 起 clip-drops（拖入文件）对账顺在同一拍跑：同样只读目录、只数只记日志
            // （零类动库、零类动文件），两族一前一后各自失败各自兜——一族对不上不该连累另一族。
            _ = Task.Run(async () =>
            {
                await Task.Delay(3000);
                await StarMark.Integrations.Clipboard.ClipboardAssetAudit
                    .RunAsync(Services.GetRequiredService<IItemRepository>(), CancellationToken.None);
                await StarMark.Integrations.Clipboard.ClipboardDropAudit
                    .RunAsync(Services.GetRequiredService<IItemRepository>(), CancellationToken.None);
            });

            // 3.2c 画板正文回填（Phase C 片146＝集成矩阵「场景 → 可检索」那一行的前半）。
            // 为什么⛔ 只接"从现在起写的那一发"：本批之前落盘的那几十颗板压根没进过库，用户手上的旧板
            // 照样搜不到——那一行要交付的正是"图第一次能被收藏系统检索"，旧板不在内就是没交付。
            // 让开首屏那几秒、且排在剪贴板对账后面：那些写会与首屏的读抢同一把库写锁（3.2b 那句理由在这一格同样成立，
            // 两批挤在同一秒就是互相抢锁）。⛔ 设关：它是索引件的重建，⛔ 是一件用户可以关掉的特性。
            _ = Task.Run(async () =>
            {
                await Task.Delay(6000);
                try { await StarMark.UI.Boards.BoardSceneIndex.BackfillAsync(CancellationToken.None); }
                catch (Exception bex)
                {
                    StarLog.Warn("boards.index.backfill.failed " + bex.GetType().Name + " " + bex.Message);
                }
            });

            // 3.2d GitHub Star 存活巡检（片297·P-309 第一刀：死链/改名/归档巡检引擎）。
            // 触发两处，同一颗单例、内部跳过闸：①同步完成后——stale 行本来就是那轮对账（ReconcileStaleAsync）
            // 刚标出来的，对账说完「这几条失联了」，下一拍就探它们；②启动延迟一发——覆盖上一版二进制
            // 留下的、还没被本引擎分过型的存量失联行（每次启动只此一发，不设周期表：失联行只在同步时产生，
            // 同步后那一发已经追上了）。探针预算 50/轮在巡检器里封顶（API 限额治理的第一颗闸），
            // 未配 Token 时一颗不探、只做在册行的本地分型。
            var starHealthAuditor = Services.GetRequiredService<StarMark.Core.Sync.StarHealthAuditor>();
            // async void 形的事件订阅在这处是安全的：RunAsync 除入口取消外不抛（内部收编一切），
            // 而 lambda 参数 `_` 会遮蔽体内的 discard `_ =`——之前那种写法把 Task<bool> 赋给了参数。
            Services.GetRequiredService<StarMark.Core.Sync.SyncCoordinator>().SyncCompleted
                += async _ => { await starHealthAuditor.RunAsync(CancellationToken.None); };
            _ = Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                await starHealthAuditor.RunAsync(CancellationToken.None).ConfigureAwait(false);
            });

            // 3.2e GitHub Star 自动打标（片300·P-311 第一刀：④自动标签的本地启发式半刀；
            // 片301·P-311 第二刀：设置开关；片356·第四刀：AI 语义分类升级腿）。触发口径与巡检器
            // 完全同构：①同步完成后——extra_json 刚被那轮 UpsertOne 刷过，语言/topics 最鲜；
            // ②启动延迟一发——覆盖上一版二进制留下的零标签存量。本地腿只动「一个标签都没有」的
            // 条目（GetUntaggedAsync 的 SQL 下推），打过的/用户整理过的永远不碰；墓碑
            // （auto_tag_tombstones，v9）拦「删过自动标又被清空」的打回；内部重入＝跳过闸，
            // 幂等可重放。两颗开关（SettingsStore）都在挂线这一拍读——引擎自身不掺设置，
            // 关掉就是两处触发都不发。async void 形订阅同上：本地腿 RunAsync 除入口取消外
            // 不抛（内部收编一切）；AI 腿的收编在 AutoClassifyStarsAsync 自己身上（片425）——
            // 预算/候选/参考标签任何一路抛都回空方案只记日志，两条臂（async void 订阅＋
            // 无观察 Task.Run）各自都兜得住。
            // 片356·AI 腿：本地腿跑完后<b>还零标签</b>的 star 交给 AiClassifyService 分类兜底——
            // 顺序刻意「先本地后 AI」（本地零成本能判的先判完，AI 只收剩下的＝省 token）；
            // 建议进待应用预览等用户点头，不写库；开关默认关（AI 花钱），与本地腿（缺省开）分颗。
            var starAutoTagger = Services.GetRequiredService<StarMark.Core.Sync.StarAutoTagger>();
            var autoTagSettings = Services.GetRequiredService<StarMark.UI.Helpers.SettingsStore>();
            var aiStarClassifier = Services.GetRequiredService<StarMark.UI.Services.AiClassifyService>();
            Services.GetRequiredService<StarMark.Core.Sync.SyncCoordinator>().SyncCompleted
                += async _ =>
                {
                    if (!autoTagSettings.LoadAutoTagEnabled()) return;
                    await starAutoTagger.RunAsync(CancellationToken.None);
                    if (autoTagSettings.LoadAiStarClassifyEnabled())
                        await aiStarClassifier.AutoClassifyStarsAsync(CancellationToken.None);
                };
            _ = Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                if (!autoTagSettings.LoadAutoTagEnabled()) return;
                await starAutoTagger.RunAsync(CancellationToken.None).ConfigureAwait(false);
                if (autoTagSettings.LoadAiStarClassifyEnabled())
                    await aiStarClassifier.AutoClassifyStarsAsync(CancellationToken.None).ConfigureAwait(false);
            });

            // 3.2f GitHub Star release 观察（片304·P-313 第一刀：③变化提醒·引擎刀；片305 第二刀：
            // 活动流入账；片306 第三刀：全局通知栏通知；片352·P-309 错峰缓存小刀：两臂错峰＋条件请求缓存）。
            // 触发口径：双触发同巡检器（①同步完成后——同步面最鲜，新 star 当轮就进观察候选；
            // ②启动延迟一发——覆盖上一版二进制留下的从没查过的存量），但两臂都比同步/巡检
            // 错开 ReleaseAuditor.StaggerDelay（片352）：同步收尾那一拍＝同步分页本体＋巡检探针
            // 在同一段拍里烧配额，观察器再同拍叠上去就是三家挤尖——错开把峰值拉平（5000/时是
            // 全窗预算，拉平比挤尖省心；观察是耐心轮转，晚几分钟零损失）。观察预算 50/轮在
            // 观察器里封顶（API 限额治理的第二颗闸），候选按「最久没查的先查」轮转（checked_at 锚，
            // 全部轮到只是时间问题）；每颗带基线里的 ETag 缓存锚问（If-None-Match→304 零配额——
            // 「没变化」是常态，这臂是省配额主力）；首见只记基线不发「新版本」，tag 变＝新事件
            // （活动流入账＝ActivityKind.ReleaseSeen・通知＝NewReleasesSeen 聚合事件）。
            // async void 形订阅同上：RunAsync 除入口取消外不抛（内部收编一切）。
            var releaseAuditor = Services.GetRequiredService<StarMark.Core.Sync.ReleaseAuditor>();
            Services.GetRequiredService<StarMark.Core.Sync.SyncCoordinator>().SyncCompleted
                += async _ => { await Task.Delay(StarMark.Core.Sync.ReleaseAuditor.StaggerDelay); await releaseAuditor.RunAsync(CancellationToken.None); };
            _ = Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30) + StarMark.Core.Sync.ReleaseAuditor.StaggerDelay).ConfigureAwait(false);
                await releaseAuditor.RunAsync(CancellationToken.None).ConfigureAwait(false);
            });

            // 3.2g 规则引擎（⑭·片329·P-320 第一刀：引擎半刀——十强收官位，P-308 排序裁决的
            // 「巡检＋提醒＋待办全齐后的串场核心」）。触发口径与巡检器/打标器/观察器完全同构：
            // ①同步完成后——extra_json 刚被那轮同步刷过，规则字段最鲜；②启动延迟一发——覆盖
            // 上一版二进制留下的存量。每轮全量评估、rule_runs 台账防重（ok 不再触发・error 重试），
            // 手动全量与自动走同一发 RunAsync；零启用规则时安静收工。规则编辑器（RuleEditorView）
            // ＝下一刀——本刀规则只能手改库，挂线先通（引擎随同步自跑的骨架先立）。async void 形
            // 订阅同上：RunAsync 除入口取消外不抛（内部收编一切）。
            var ruleEngine = Services.GetRequiredService<StarMark.Core.Rules.RuleEngine>();
            Services.GetRequiredService<StarMark.Core.Sync.SyncCoordinator>().SyncCompleted
                += async _ => { await ruleEngine.RunAsync(CancellationToken.None); };
            _ = Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                await ruleEngine.RunAsync(CancellationToken.None).ConfigureAwait(false);
            });

            // 片306·P-313 第三刀：release 新事件通知。观察器（Core 零 UI）整轮聚合发「看见了哪些
            // 新 release」的标题清单，「挂在哪」在这里落：主窗全局通知栏（SyncInfoBar——跨页面
            // 永远可见的那一行）。事件在后台线程触发（同步收尾/启动延迟都在线程池上），UI 那一行
            // 必须回主线程再碰；单发念得出是哪颗 repo，多发只报颗数（⛔ 逐颗轰炸通知栏）。
            // 通知是易失的锦上添花——活动流那一行才是正账（片305 已入账），通知只负责「现在就看见」。
            releaseAuditor.NewReleasesSeen += titles =>
            {
                MainWindow?.DispatcherQueue.TryEnqueue(() =>
                {
                    var notice = titles.Count == 1 && !string.IsNullOrWhiteSpace(titles[0])
                        ? LocMessage.Of("release.notice.single", titles[0])
                        : LocMessage.Of("release.notice.multi", titles.Count.ToString());
                    MainWindow?.ShowReleaseNotice(
                        Microsoft.UI.Xaml.Controls.InfoBarSeverity.Informational, notice, 8000);
                });
            };

            // 3.2h README 离线快照（片381·P-335 ㉖「离线快照资料馆」第一刀：引擎＋卡片菜单）。
            // 触发口径与观察器（3.2f）同构的双触发：①同步完成后——同步面最鲜，新 star 当轮就进
            // 快照候选；②启动延迟一发——覆盖上一版二进制留下的从没拉过的存量。但两臂都比
            // release 观察器再错开一档（ReadmeArchiver.StaggerDelay＝6 分钟：同步/巡检同拍、
            // release +3、README +6——四家不挤同一拍，5000/时是全窗预算，拉平比挤尖省心；
            // 快照是耐心轮转，晚几分钟零损失）。预算 50/轮在快照器里封顶（API 限额治理的
            // 第三颗闸），候选按「最久没拉的先拉」轮转（fetched_at 锚），每颗带 ETag 缓存锚问
            // （304 零配额——「没变化」是常态）；「档不在＝不带锚全量重拉」的自愈在快照器里
            // （盘上事实盖掉行缓存锚）。菜单「离线快照」的按需单发（FetchOneAsync）走同一颗
            // 单例——档不在当场拉，不等轮转。async void 形订阅同上：RunAsync 除入口取消外
            // 不抛（内部收编一切）。
            var readmeArchiver = Services.GetRequiredService<StarMark.Core.Sync.ReadmeArchiver>();
            Services.GetRequiredService<StarMark.Core.Sync.SyncCoordinator>().SyncCompleted
                += async _ => { await Task.Delay(StarMark.Core.Sync.ReadmeArchiver.StaggerDelay); await readmeArchiver.RunAsync(CancellationToken.None); };
            _ = Task.Run(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30) + StarMark.Core.Sync.ReadmeArchiver.StaggerDelay).ConfigureAwait(false);
                await readmeArchiver.RunAsync(CancellationToken.None).ConfigureAwait(false);
            });

            // 3.3 护眼 / 休息提醒（默认关）：开着才挂那张 15 秒的节拍表。表挂在主窗的 DispatcherQueue 上，
            // 所以必须在主窗建好之后起（与剪贴板监听同一条顺序理由）。
            try
            {
                if (fileSettings.LoadEyeRestEnabled())
                    ApplyEyeRest(true);
            }
            catch (Exception ex)
            {
                StarLog.Error("护眼提醒启动失败（不影响其它功能）", ex);
            }

            // 4. 全局快捷键：在 MainWindow 句柄上子类化接收 WM_HOTKEY，绑定动作并应用设置
            try
            {
                var hotkey = Services.GetRequiredService<HotkeyService>();
                var widgetManager = Services.GetRequiredService<WidgetManager>();
                var settings = fileSettings;

                hotkey.RegisterHandler(HotkeyActions.MainToggle, () => { ToggleMainWindow(); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.MainShow, () => { PresentMainWindow(); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.MainHide, () => { HideMainWindow(); return Task.CompletedTask; });
                // P-63：剪贴板历史选择器（默认 Ctrl+Alt+V，用户裁决）。窗自己是单例——连按是"刷新"，不是叠一扇。
                hotkey.RegisterHandler(HotkeyActions.ClipboardSelector, () => { StarMark.UI.Views.ClipboardSelectorWindow.Present(); return Task.CompletedTask; });
                // 片339：命令面板的窗内键（默认 Ctrl+K）。真正吃键的是主窗口的键盘加速键（⛔ 不走 RegisterHotKey），
                // 处理器却登记在这里——窗内入口（HotkeyService.InvokeAsync）与全局热键走同一条分派路。
                hotkey.RegisterHandler(HotkeyActions.PaletteToggle, () => { MainWindow?.TogglePalette(); return Task.CompletedTask; });
                // 片354·P-310 可配置化：面板每条命令一颗可改绑的窗内直达键（palette.run:＋命令键）。
                // 执行交回唯一 switch（RunPaletteCommand）——热键直达与面板 Enter 一条执行路；
                // 命令清单遍历注册表（唯一出处），加一条命令自动多一颗可绑动作。
                foreach (var cmd in CommandPaletteCommands.All)
                {
                    var commandKey = cmd.Key;
                    hotkey.RegisterHandler(HotkeyActions.PaletteRun(commandKey),
                        () => { MainWindow?.RunPaletteCommand(commandKey); return Task.CompletedTask; });
                }

                hotkey.RegisterHandler(HotkeyActions.WidgetsShowAll, () => widgetManager.ShowAllAsync());
                hotkey.RegisterHandler(HotkeyActions.WidgetsHideAll, () => widgetManager.HideAllAsync());
                hotkey.RegisterHandler(HotkeyActions.WidgetsToggleAll, () => widgetManager.ToggleAllInstancesAsync());
                hotkey.RegisterHandler(HotkeyActions.WidgetsToggleTopmostAll, () => widgetManager.ToggleAllTopmostAsync());
                hotkey.RegisterHandler(HotkeyActions.ScreenCapture, () => { StarMark.UI.Services.ScreenshotService.Start(StarMark.UI.Services.CaptureMode.Toolbar); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.ScreenPin, () => { StarMark.UI.Services.ScreenshotService.Start(StarMark.UI.Services.CaptureMode.Pin); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.ScreenOcr, () => { StarMark.UI.Services.ScreenshotService.Start(StarMark.UI.Services.CaptureMode.Ocr); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.ScreenPinToggleHidden, () => { StarMark.UI.Services.PinManager.ToggleHidden(); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.ScreenPinClickThrough, () => { StarMark.UI.Services.PinManager.ToggleClickThrough(); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.CanvasToggle, () => { StarMark.UI.Services.CanvasService.Toggle(); return Task.CompletedTask; });
                // 画布内那批动作（发起人点名"全部要"）。三支笔没开画布时会先把画布开起来再选那支笔：
                // 按"画笔"的人是要画画，不是要先按另一个键；其余各条在画布没开时给一句看得见的原因，
                // 而不是"按了没反应"（那与功能坏了在用户眼里是同一件事）。
                // 条数不写在这里：加一条动作只改 Core 那张表（HotkeyActions.Canvas），
                // 注释里写死"九个"下一次加动作就变成假话（这一轮加「重做」时刚踩过）。
                hotkey.RegisterHandler(HotkeyActions.CanvasClickThrough, () => { StarMark.UI.Services.CanvasService.HotkeyClickThrough(); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.CanvasPen, () => { StarMark.UI.Services.CanvasService.HotkeyTool(StarMark.Core.Canvas.CanvasTool.Pen); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.CanvasHighlighter, () => { StarMark.UI.Services.CanvasService.HotkeyTool(StarMark.Core.Canvas.CanvasTool.Highlighter); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.CanvasEraser, () => { StarMark.UI.Services.CanvasService.HotkeyTool(StarMark.Core.Canvas.CanvasTool.Eraser); return Task.CompletedTask; });
                // 白板底折成一条会话事件（Hub 里顺带把鼠标收回给画布——白板与穿透不能并存，判据在 Core）
                hotkey.RegisterHandler(HotkeyActions.CanvasBoard, () => { StarMark.UI.Services.CanvasService.ToggleWhiteboard(); return Task.CompletedTask; });
                // 幕布同一条路（它是半透明的，所以不会被那条"不透明的底不许穿透"的闸门牵连）
                hotkey.RegisterHandler(HotkeyActions.CanvasCurtain, () => { StarMark.UI.Services.CanvasService.ToggleCurtain(); return Task.CompletedTask; });
                // 撤销／重做走 Hub 的落点路由：前台窗是贴图就还给那张贴图，否则落画布板（批次 S2-c3）。
                hotkey.RegisterHandler(HotkeyActions.CanvasUndo, () => { StarMark.UI.Services.AnnotationHub.HotkeyUndoRedo(redo: false); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.CanvasRedo, () => { StarMark.UI.Services.AnnotationHub.HotkeyUndoRedo(redo: true); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.CanvasClear, () => { StarMark.UI.Services.CanvasService.HotkeyClear(); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.CanvasSave, () => { StarMark.UI.Services.CanvasService.HotkeySave(); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.CanvasCopy, () => { StarMark.UI.Services.CanvasService.HotkeyCopy(); return Task.CompletedTask; });
                hotkey.RegisterHandler(HotkeyActions.CanvasPin, () => { StarMark.UI.Services.CanvasService.HotkeyPin(); return Task.CompletedTask; });
                foreach (var k in WidgetStorage.AllKinds)
                {
                    var kind = k;
                    hotkey.RegisterHandler(HotkeyActions.WidgetCreate(kind), () => widgetManager.AddInstanceAsync(kind));
                    hotkey.RegisterHandler(HotkeyActions.WidgetShow(kind), () => widgetManager.ShowKindAsync(kind));
                    hotkey.RegisterHandler(HotkeyActions.WidgetHide(kind), () => widgetManager.HideKindAsync(kind));
                    hotkey.RegisterHandler(HotkeyActions.WidgetToggle(kind), () => widgetManager.ToggleKindAsync(kind));
                }

                // 布局切换动作是动态的（用户随时新增/删除布局），用兜底处理器按需分派，
                // 免去每次布局变化都重新注册一圈 handler。
                hotkey.FallbackHandler = action =>
                {
                    if (!HotkeyActions.IsLayoutAction(action)) return Task.CompletedTask;
                    var id = HotkeyActions.LayoutIdOf(action);
                    return id is null ? Task.CompletedTask : widgetManager.ApplyLayoutAsync(id);
                };

                hotkey.Initialize(WindowInterop.GetHwnd(_window));
                // GetRegisterableHotkeyBindings 而不是 GetHotkeyBindings：功能总开关关掉的那几条不该继续
                // 占着系统的组合键（设置页那边照旧显示用户绑的全部键位，两件事各自一份口径）
                IReadOnlyDictionary<string, HotkeyGesture> bindings = settings.LoadEnableGlobalHotKey()
                    ? settings.GetRegisterableHotkeyBindings()
                    : new Dictionary<string, HotkeyGesture>();
                hotkey.ApplyBindings(bindings);
                // 窗内键的加速键此刻挂上：处理器已在上面登记完（首按就有人接），
                // 手势读合并表；用户在设置页改绑后由保存那条路重挂（见 SettingsPage.Hotkeys.cs）。
                MainWindow?.RefreshPaletteAccelerator();

                // 内存门禁：常驻进程按性能模式预算回收（best-effort，失败不影响启动）
                try
                {
                    var reclaimer = Services.GetRequiredService<MemoryReclaimer>();
                    // 片402·工作集修剪执行体由宿主接进来（Core 层零 Win32 互操作）。真机读数：
                    // 稳态工作集 342 MB／托管堆 6 MB，大头是原生侧框架账单——这把刀只动物理驻留，不动 commit。
                    reclaimer.WorkingSetTrimmer = WindowInterop.EmptyWorkingSetForCurrentProcess;
                    // 启动收尾一刀：给启动翻腾留 90 秒静默期再落（砍前后读数进日志）。
                    // ⛔ 只许这一刀＋托盘隐藏那一刀：周期性反复裁＝软缺页抖动，轮询回路永不落这把刀。
                    reclaimer.ScheduleStartupWorkingSetTrim(TimeSpan.FromSeconds(90));
                    reclaimer.Start();
                }
                catch (Exception rex) { StarLog.Error("内存门禁启动失败", rex); }
            }
            catch (Exception ex)
            {
                StarLog.Error("全局快捷键初始化失败", ex);
            }
            StarMark.Abstractions.StartupProfile.Mark("热键注册与内存门禁");
        }
        catch (Exception ex)
        {
            // 启动期异常若静默吞掉，用户会看到"双击无反应"。弹窗定位问题后退出。
            ShowStartupError(ex);
            Environment.Exit(1);
        }
    }

    /// <summary>
    /// 唤起已有实例的主窗口（按窗口标题查找，组件窗口标题不同不会误匹配）。
    /// 返回是否真的唤起了——没唤起时调用方还要判断"对面是不是一具没窗口的残留"，
    /// 不能像早先那样不问缘由地自我退出（那正是"双击图标没反应"的成因）。
    /// <para>
    /// 必须校验属主进程：任意程序都能把自己的窗口标题设成 "StarMark"（浏览器标签页标题、同名小工具…），
    /// 不加校验时我们会对**别人的**窗口 ShowWindow/SetForegroundWindow——既把陌生人弹到用户面前、
    /// 又让自己这个实例退出，用户表现为"双击图标开了另一个程序，StarMark 没起来"，
    /// 且这是一个可被本地任意进程利用的前置抢占面。校验取不到结论时一律不动别人的窗口。
    /// </para>
    /// </summary>
    private static bool TryActivateExistingInstance()
    {
        try
        {
            var hwnd = WindowInterop.FindWindowW(null, AppConstants.AppName);
            if (hwnd == IntPtr.Zero) return false;

            if (!IsOurMainWindow(hwnd)) return false;

            // 窗口可能处于隐藏（最小化到托盘）或最小化状态：先显示再还原
            WindowInterop.ShowWindow(hwnd, WindowInterop.SW_SHOW);
            WindowInterop.ShowWindow(hwnd, WindowInterop.SW_RESTORE);
            WindowInterop.SetForegroundWindow(hwnd);
            return true;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"唤起已有实例时出错（本实例接着判断残留）：{ex.Message}");
            return false;
        }
    }

    /// <summary>该 hwnd 是否属于"另一个 StarMark 进程"：进程名与自身所在 exe 同名且 pid 不是自己。</summary>
    private static bool IsOurMainWindow(IntPtr hwnd)
    {
        WindowInterop.GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == 0 || pid == (uint)Environment.ProcessId)
        {
            StarLog.Warn($"按标题找到的「{AppConstants.AppName}」窗口属主 pid={pid} 不是另一实例，放弃转交");
            return false;
        }
        try
        {
            var name = System.Diagnostics.Process.GetProcessById(unchecked((int)pid)).ProcessName;
            if (string.Equals(name, InstanceProbe.OurProcessName, StringComparison.OrdinalIgnoreCase)) return true;
            StarLog.Warn($"按标题找到的「{AppConstants.AppName}」窗口属主是进程「{name}」(pid={pid})，非本应用，放弃转交");
            return false;
        }
        catch (Exception ex)
        {
            // 进程已退出 / 无权限读名字：宁可不动别人的窗口，也不要把陌生程序前置
            StarLog.Warn($"无法确认「{AppConstants.AppName}」窗口属主 pid={pid}（{ex.Message}），放弃转交");
            return false;
        }
    }

    /// <summary>
    /// 唤起不到窗口之后，判断并收掉"界面已经拆完、进程却没结束"的残留，把单实例锁拿回来。
    /// 返回 null＝锁已归本实例，可以照常启动；返回一段原因＝什么都不动、本进程退出（原因进日志）。
    /// </summary>
    private static string? TryRecoverStaleInstance()
    {
        var (action, pid, why) = InstanceHandoff.Decide(InstanceProbe.ListPeers());
        switch (action)
        {
            case HandoffAction.ActivatePeer:
                // 它还留着窗口，只是按标题没找到（主窗被关、只剩组件窗那类）：那不是残留，
                // 结束一个还在正常显示东西的进程比一次"双击没反应"严重得多。
                return $"{why}，但按标题没能唤起它的窗口";

            case HandoffAction.RecoverPeer:
                var (ok, permissionDenied, problem) = InstanceProbe.TryStop(pid);
                if (!ok)
                {
                    if (permissionDenied && !Privilege.IsElevated() && AcceptsElevatedCleanup(pid))
                    {
                        // 提权后的新实例会带着 --resolve-ghost 收掉它并照常启动。这里必须先把锁让出去
                        // 再退（见 ReleaseSingleInstanceForHandoff），否则新实例抢不到锁、又去唤起这个
                        // 马上要消失的进程，结果是两个都没了。
                        ReleaseSingleInstanceForHandoff();
                        Environment.Exit(0);
                    }
                    return problem;
                }
                return TryClaimMutex() ? null : $"{why}，但结束后互斥体仍没拿到";

            default:
                // 判定说"证据不足"时仍值得等一把：持有者可能正好在我们枚举的这几毫秒里结束——
                // 进程一死，锁会被"遗弃"，等到遗弃通知的这一方直接接管。
                return TryClaimMutex() ? null : why;
        }
    }

    /// <summary>再抢一次单实例锁（对面进程结束时锁会被遗弃，接到通知的一方即获得所有权）。</summary>
    private static bool TryClaimMutex(int waitMs = 2000)
    {
        if (_singleInstanceMutex is not { } m) return false;
        try
        {
            return m.WaitOne(waitMs);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
        catch (Exception ex)
        {
            StarLog.Warn($"等待单实例锁时出错：{ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 问一句要不要以管理员权限收掉那个残留。<b>这一句问不得省</b>：对面权限比我们高，是系统在拦
    /// （UIPI），程序自己没有任何合法路径越过去；而"打开任务管理器手动结束"是把活推给用户。
    /// 返回 true 表示提权实例已经拉起来，本进程要把锁让出去后退出。
    /// </summary>
    private static bool AcceptsElevatedCleanup(int pid)
    {
        const uint MB_YESNO = 0x04;
        const uint MB_ICONWARNING = 0x10;
        const int IDYES = 6;
        var answer = MessageBoxW(IntPtr.Zero,
            $"StarMark 发现上一次运行没收干净的进程（pid={pid}）。它以管理员权限运行，" +
            "当前这个实例没有权限结束它，所以既唤不起它、也抢不回单实例锁。\n\n" +
            "「是」＝以管理员权限重启 StarMark 并自动收掉那个残留（系统会再弹一次确认框）。\n" +
            "「否」＝本次启动直接退出，不动任何进程。",
            "StarMark 需要结束一个残留进程", MB_YESNO | MB_ICONWARNING);
        return answer == IDYES && Privilege.TryRelaunchSelfElevated($"{ResolveGhostArg} {pid}");
    }

    /// <summary>
    /// 兑现"提权收残留"那一句：只在带 <c>--resolve-ghost &lt;pid&gt;</c> 时做事，而且只结束
    /// <b>指名那台、同名、已过宽限期、确实一个窗口都没有</b>的进程——四个条件缺任何一个都不动手。
    /// 这里不再弹框、也不再递归提权（这次已是提权实例；失败只记一行日志）。
    /// </summary>
    private static void ResolveStaleInstanceFromArgs()
    {
        var argv = Environment.GetCommandLineArgs();
        var at = Array.FindIndex(argv, a => string.Equals(a, ResolveGhostArg, StringComparison.OrdinalIgnoreCase));
        if (at < 0) return;
        if (at + 1 >= argv.Length || !int.TryParse(argv[at + 1], out var pid) || pid <= 0)
        {
            StarLog.Warn($"{ResolveGhostArg} 后面没带上 pid，跳过清理");
            return;
        }
        if (!Privilege.IsElevated())
        {
            StarLog.Warn($"{ResolveGhostArg} pid={pid}：这次不是管理员权限，收不掉，跳过（不再重复弹框）");
            return;
        }
        if (!InstanceProbe.ListPeers().Any(p =>
                p.Pid == pid && p.NameMatches && !p.HasTopLevelWindow && p.PastGrace))
        {
            StarLog.Info($"{ResolveGhostArg} pid={pid} 已不是残留状态（窗口回来了／已经不在了），不用清理");
            return;
        }
        var (ok, _, problem) = InstanceProbe.TryStop(pid);
        StarLog.Info(ok ? $"{ResolveGhostArg}：已结束残留实例 pid={pid}" : $"{ResolveGhostArg}：{problem}");
    }

    /// <summary>托盘/组件唤起主窗口的统一入口。</summary>
    public static void PresentMainWindow(bool settings = false)
    {
        MainWindow?.Present(settings);
    }

    /// <summary>
    /// 按设置启停剪贴板采集，返回<b>实际</b>是否在采集（而不是"用户点了开"）。
    /// <para>必须在 UI 线程调用：监听窗口的消息泵属于调用线程。设置页的开关回调正在 UI 线程上，
    /// 因此直接同步调用即可——拿到 false 就把"没启起来"照实显示出来，不能默默假装有历史。</para>
    /// </summary>
    public static bool ApplyClipboardHistory(bool enabled)
    {
        try
        {
            var watcher = Services.GetRequiredService<StarMark.Integrations.Clipboard.ClipboardWatcher>();
            if (!enabled)
            {
                watcher.Stop();
                return false;
            }
            return watcher.TryStart();
        }
        catch (Exception ex)
        {
            StarLog.Error("切换剪贴板采集失败", ex);
            return false;
        }
        finally
        {
            // 放在 finally：总开关有没有起来，图片开关与两个上限都得跟着设置走——
            // 否则会出现"开关是照设置开的，上限还是上次会话的"这种看不见的错配。
            RefreshClipboardLimits();
        }
    }

    /// <summary>
    /// 把设置里的三项（图片采集分开关、图片/文本各自条数上限）推给采集器。
    /// <para>采集器上那几个字段是易失的，设置文件才是唯一真源：<b>启动推一次、每次改动再推一次</b>，
    /// 于是"改了设置要重启才生效"这件事在这条链上根本不存在（也不该让用户去重启）。</para>
    /// <para>上限的具体数值不在这里夹——<c>ClipboardWatcher</c> 的写入口自己夹
    /// （<c>ClipboardPolicy.Clamp*</c>），设置页的读出口也夹；这里只是搬运。</para>
    /// </summary>
    public static void RefreshClipboardLimits()
    {
        try
        {
            var watcher = Services.GetRequiredService<StarMark.Integrations.Clipboard.ClipboardWatcher>();
            var s = new StarMark.UI.Helpers.SettingsStore();
            watcher.ImageCapture = s.LoadClipboardImageEnabled();
            watcher.ImageMaxEntries = s.LoadClipboardImageMaxEntries();
            watcher.TextMaxEntries = s.LoadClipboardTextMaxEntries();
        }
        catch (Exception ex)
        {
            StarLog.Error("应用剪贴板图片/上限设置失败（沿用上一次的值）", ex);
        }
    }

    /// <summary>
    /// 按设置起停护眼提醒，回报<b>实际</b>是否在跑（设置页显示的是这个，不是"用户点了开"）。
    /// 必须在 UI 线程调用：节拍表挂在主窗的 DispatcherQueue 上，而主窗可能在托盘里——
    /// 所以拿 <see cref="MainWindow"/> 的队列而不是"指望调用方在哪条线程"。
    /// </summary>
    public static bool ApplyEyeRest(bool enabled)
    {
        try
        {
            if (!enabled)
            {
                StarMark.UI.Services.EyeRestService.Stop();
                return false;
            }
            var queue = MainWindow?.DispatcherQueue;
            if (queue is null)
            {
                StarLog.Warn("护眼提醒起不来：主窗还不存在（应用还没起完？）");
                return false;
            }
            StarMark.UI.Services.EyeRestService.Start(queue, Services.GetRequiredService<StarMark.UI.Helpers.SettingsStore>());
            return StarMark.UI.Services.EyeRestService.IsRunning;
        }
        catch (Exception ex)
        {
            StarLog.Error("切换护眼提醒失败", ex);
            return false;
        }
    }

    /// <summary>剪贴板采集当前是否真的在跑（监听窗口已建立）。</summary>
    public static bool IsClipboardCollecting
    {
        get
        {
            try
            {
                return Services.GetRequiredService<StarMark.Integrations.Clipboard.ClipboardWatcher>().IsRunning;
            }
            catch { return false; }
        }
    }

    /// <summary>用户是否开过「剪贴板历史」开关（默认关）。与"是否真的在采集"是两件事，分开问。</summary>
    public static bool IsClipboardHistoryEnabled()
    {
        try
        {
            return new StarMark.UI.Helpers.SettingsStore().LoadClipboardHistoryEnabled();
        }
        catch (Exception ex)
        {
            StarLog.Error("读取剪贴板历史开关失败（按未开启处理）", ex);
            return false;
        }
    }

    /// <summary>是否处于「暂停记录」（监听在跑但不落库）。取不到监听窗时按未暂停处理，不猜。</summary>
    public static bool IsClipboardPaused
    {
        get
        {
            try
            {
                var w = Services.GetRequiredService<StarMark.Integrations.Clipboard.ClipboardWatcher>();
                return w.IsRunning && w.Paused;
            }
            catch { return false; }
        }
    }

    /// <summary>暂停/恢复记录（临时粘贴私密内容用）。暂停期间监听仍在，只是不落库。</summary>
    public static void SetClipboardPaused(bool paused)
    {
        try
        {
            Services.GetRequiredService<StarMark.Integrations.Clipboard.ClipboardWatcher>().Paused = paused;
        }
        catch (Exception ex) { StarLog.Error("切换剪贴板暂停失败", ex); }
    }

    /// <summary>
    /// 登记"这段内容是 StarMark 自己写进剪贴板的"，采集时按回声挡掉一次。
    /// 任何往剪贴板写内容的地方（复制链接、历史页"再复制"）都必须在写之前调它，
    /// 否则用户点开历史页翻几下，列表就会自己重排——像是被别的东西动过。
    /// </summary>
    public static void NoteClipboardOwnWrite(string? text)
    {
        try
        {
            Services.GetRequiredService<StarMark.Integrations.Clipboard.ClipboardWatcher>().NoteOwnWrite(text);
        }
        catch { /* 登记失败最多导致多记一条回声，不该影响复制本身 */ }
    }

    /// <summary>
    /// 登记"这张图是 StarMark 写回剪贴板的"（历史页"再复制图片"必须先在写之前调它）。
    /// <b>像素身份</b>：系统会把我们写的 PNG 重排成 CF_DIB 再广播回来，按文件字节登记挡不住那一次。
    /// </summary>
    public static void NoteClipboardOwnImageWrite(byte[]? pixels)
    {
        try
        {
            Services.GetRequiredService<StarMark.Integrations.Clipboard.ClipboardWatcher>().NoteOwnWrite(pixels);
        }
        catch { /* 同上：登记失败只是多一条回声，复制本身已经完成 */ }
    }

    /// <summary>隐藏主界面（快捷键动作用）：主进程继续驻留托盘。</summary>
    public static void HideMainWindow()
    {
        var win = MainWindow;
        if (win is null) return;
        if (win.AppWindow.IsVisible) win.AppWindow.Hide();
    }

    /// <summary>呼出/关闭主界面（快捷键动作用）：可见则隐藏到托盘，否则显示并前置。</summary>
    public static void ToggleMainWindow()
    {
        var win = MainWindow;
        if (win is null) return;
        if (win.AppWindow.IsVisible) win.AppWindow.Hide();
        else win.Present(false);
    }
}
