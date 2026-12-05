#nullable enable
using System.Collections.Generic;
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
using StarMark.Abstractions.Language;
using StarMark.Core.Capture;
using StarMark.Core.Hotkeys;
using StarMark.Core.Widgets;
using StarMark.Integrations.SystemTray;
using StarMark.UI.Helpers;
using StarMark.UI.Services;
using StarMark.UI.ViewModels;
using StarMark.UI.Views;

namespace StarMark.UI;

/// <summary>
/// MainWindow 的这一段——搜索这一头：输入合并、排序/来源/文件类型/语言四条筛选，以及数据变化时要刷哪一页。
/// <para>按访问面拆出来的 partial：<b>不持有任何状态</b>——字段与构造都住在主文件里，这里只放"同一件事的那几条出口"，好让主文件回到能一眼看完的尺寸。</para>
/// </summary>
public sealed partial class MainWindow
{

    /// <summary>数据变更后的主界面刷新：计数恒刷，当前页按类型重载（见 <see cref="RefreshCurrentPageForData"/>）。</summary>
    private async Task RefreshOnDataChangedAsync()
    {
        await ViewModel.LoadCountsAsync();
        RefreshCurrentPageForData();
    }

    /// <summary>
    /// 只重载「当前正显示、且内容来自条目库」的页，避免无谓打库。
    /// <para>
    /// 刻意<b>不</b>自动重载 <see cref="SearchPage"/>：用户可能正在搜索框逐字输入，
    /// 广播一来就重跑查询会打断编辑（且结果本由 OnQueryChanged 驱动，无需外部刷新）；
    /// <see cref="SettingsPage"/> 无条目列表，同样跳过。
    /// </para>
    /// </summary>
    private void RefreshCurrentPageForData()
    {
        switch (ContentFrame?.Content)
        {
            case FolderTreePage ftp: _ = ftp.ViewModel.LoadCommand.ExecuteAsync(null); break;
            case TagsPage tp: DispatcherQueue.TryEnqueue(() => tp.ViewModel.LoadCommand.Execute(null)); break;   // 坑 #1198：动云延迟到队列尾
            case HiddenPage hp: hp.ViewModel.LoadCommand.Execute(null); break;
            case ActivityPage ap: ap.ViewModel.LoadCommand.Execute(null); break;
        }
    }

    private void SearchFromWidget(string query)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            Present(false);
            SearchBox.Text = query;
            if (string.IsNullOrWhiteSpace(query)) return;
            ViewModel.Query = query;
            ViewModel.CurrentPageTag = "search";
            NavView.SelectedItem = null;
            SetNavVisible(false);
            ContentFrame.Navigate(typeof(SearchPage));
            PushToolbarToContent();
            if (ContentFrame.Content is SearchPage sp)
                sp.ViewModel.Query = query;
        });
    }

    // ===== 搜索框防抖 =====

    private void SearchBox_TextChanging(TextBox sender, TextBoxTextChangingEventArgs args)
    {
        // 单实例：本方法按击键频率触发，续期只需 Stop/Start，不必每键 new 一个计时器再另挂委托。
        var timer = _debounceTimer ??= BuildDebounceTimer();
        timer.Stop();
        timer.Start();
    }

    private DispatcherTimer BuildDebounceTimer()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        timer.Tick += (s, args2) =>
        {
            timer.Stop();
            var q = SearchBox.Text;
            ViewModel.Query = q;

            if (!string.IsNullOrWhiteSpace(q) && ViewModel.CurrentPageTag != "search")
            {
                // 顶部搜索框常驻：输入自动切到搜索页（搜索页不在导航菜单内）
                ViewModel.CurrentPageTag = "search";
                NavView.SelectedItem = null;
                SetNavVisible(false);
                DispatcherQueue.TryEnqueue(() =>
                {
                    ContentFrame.Navigate(typeof(SearchPage));
                    PushToolbarToContent();
                    if (ContentFrame.Content is SearchPage sp)
                        sp.ViewModel.Query = q;
                });
            }
            else if (ContentFrame.Content is SearchPage sp)
            {
                sp.ViewModel.Query = q;
                // 清空关键词后恢复导航栏，否则用户被困在搜索页无法切回浏览页
                if (string.IsNullOrWhiteSpace(q)) SetNavVisible(true);
            }
        };
        return timer;
    }

    private void SearchBox_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (ContentFrame.Content is not SearchPage sp || sp.ViewModel.Results.Count == 0) return;
        switch (e.Key)
        {
            case Windows.System.VirtualKey.Down:
                sp.MoveKeyboardSelection(1);
                e.Handled = true;
                break;
            case Windows.System.VirtualKey.Up:
                sp.MoveKeyboardSelection(-1);
                e.Handled = true;
                break;
            case Windows.System.VirtualKey.Enter when sp.ViewModel.SelectedItem is { } selected:
                var ctrl = Microsoft.UI.Input.InputKeyboardSource
                    .GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control)
                    .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
                if (ctrl) ItemCardActions.OpenLocation(selected);
                else ItemCardActions.Open(SearchBox.XamlRoot, selected);   // 传视图模型：Everything 文件结果是 Id=0 虚拟条目，按 Id 查库会静默失效
                e.Handled = true;
                break;
        }
    }

    // ===== 工具栏事件（全局唯一：排序、来源、显示隐藏）=====

    private void SortCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        PushToolbarToContent();
    }

    private string _currentSource = "all";

    private void SourceFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string tag) return;
        _currentSource = tag;
        SetSourceButtonsHighlight(tag);
        // 语言是 Star 的维度：来源切到本地文件时它无从生效，直接禁用而不是"选了没反应"。
        LanguageCombo.IsEnabled = tag != "file";
        // 健康同族（items.health 只属于 star）：同一颗开关一起管（片353·P-309 第三刀）。
        HealthCombo.IsEnabled = tag != "file";
        PushToolbarToContent();
    }

    // ───────── 「类型」多选（本地文件；翻译成 Everything 检索式，不进搜索框）─────────

    private bool _suppressFileKindEvents;

    private void FileKind_Changed(object sender, RoutedEventArgs e) => ApplyFileKinds();

    private void FileKind_Clear_Click(object sender, RoutedEventArgs e)
    {
        // 逐个取消会各触发一次 Unchecked；不抑制就会为"清除"这一动作重跑 N 次搜索。
        _suppressFileKindEvents = true;
        try
        {
            foreach (var box in FileKindBoxes()) box.IsChecked = false;
        }
        finally
        {
            _suppressFileKindEvents = false;
        }
        ApplyFileKinds();
    }

    private IEnumerable<CheckBox> FileKindBoxes()
        => FileKindPanel is { } a && FileCondPanel is { } b
            ? a.Children.OfType<CheckBox>().Concat(b.Children.OfType<CheckBox>())
            : Enumerable.Empty<CheckBox>();

    /// <summary>当前勾选的类型（面板 Tag 存枚举名）。面板尚未创建时视为无勾选。</summary>
    private IReadOnlyList<FileKind> CurrentFileKinds()
    {
        var kinds = new List<FileKind>(8);
        foreach (var box in FileKindBoxes())
            if (box.IsChecked == true && box.Tag is string tag
                && Enum.TryParse<FileKind>(tag, out var kind)) kinds.Add(kind);
        return kinds;
    }

    private void ApplyFileKinds()
    {
        if (_suppressFileKindEvents || FileKindLabel == null) return;
        var kinds = CurrentFileKinds();
        // 交键而不是交字：这句随"选中了几个类型"变，XAML 里挂静态键＝换语言那一刻盖掉带值那句（#295）。
        // 宿主＝按钮内层的 FileKindLabel（二改把字面搬进 chip：钮本体挂键会连 ▾ 图标一起被字面顶掉）。
        if (kinds.Count == 0) LocText.SetKey(FileKindLabel, "kind.button");
        else LocText.SetKey(FileKindLabel, "kind.buttonCount", kinds.Count);
        // 只下发给搜索页：书签/Star 没有扩展名与体积概念，类型筛选对它们无意义。
        if (ContentFrame?.Content is SearchPage sp) sp.ViewModel.SetFileKinds(kinds);
    }

    private string CurrentSourceTag() => _currentSource;

    // ───────── 语言筛选（常态显示于工具栏；选项由搜索页结果聚合）─────────

    /// <summary>
    /// 「全部」那一行的<b>身份就是空字符串</b>（<see cref="MainViewModel.CurrentLanguage"/> 认这个值＝不过滤）。
    /// <para>⛔ 别再存一颗中文常量当"全部"的显示文字：那颗下拉的其余各项是仓库语言的<b>自名</b>（不翻），
    /// 只有这一项是界面话——它必须走表（<c>searchLang.placeholder</c>，与占位文字同一颗键，⛔ 不起第二个键名），
    /// 而身份交回 <c>Value</c>，换语言那一刻屏幕上改口、选中的还是同一项。</para>
    /// </summary>
    private const string LanguageAllValue = "";

    private bool _syncingLanguageCombo;
    private bool _languageHooked;

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingLanguageCombo) return;
        var lang = LanguageCombo.SelectedItem is LocOption { Value: string name } ? name : LanguageAllValue;
        // 单一事实来源：主界面语言下拉同时驱动浏览（文件夹/star）与搜索两套过滤
        ViewModel.CurrentLanguage = lang;
        if (ContentFrame?.Content is SearchPage sp) sp.ViewModel.CurrentLanguage = lang;
    }

    private void HookLanguageOptions(SearchPageViewModel vm)
    {
        if (_languageHooked) return;
        _languageHooked = true;
        // SearchPageViewModel 是单例：选项集合变化（每次搜索后重建）时同步下拉框
        vm.AvailableLanguages.CollectionChanged += (_, _) => SyncLanguageCombo(vm);
    }

    /// <summary>
    /// 把语言选项同步到工具栏下拉框：目录（始终直选）+ 搜索页聚合到的语言去重合并；
    /// 当前选中以 <see cref="MainViewModel.CurrentLanguage"/> 为准（null/空 = 「语言：全部」）。
    /// </summary>
    private void SyncLanguageCombo(SearchPageViewModel? vm)
    {
        _syncingLanguageCombo = true;
        try
        {
            // 只取 star 条目中真实存在的语言（由 LoadStarLanguagesAsync 从库里聚合），
            // 不再使用 LanguageCatalog.AllNames —— 避免出现当前 star 项目不存在的语言选项。
            var set = new HashSet<string>(_starLanguages, StringComparer.OrdinalIgnoreCase);
            // 搜索结果里实际出现的语言一并合并（同样是真实存在的语言）
            if (vm is not null) foreach (var l in vm.AvailableLanguages) set.Add(l);
            var items = new List<LocOption> { LocOption.T("searchLang.placeholder", LanguageAllValue) };
            // 其余各项是仓库语言的<b>自名</b>（Python 在英文界面上也叫 Python）⇒ 走 SelfName，⛔ 不进表。
            items.AddRange(set.Select(l => LocOption.SelfName(l, l)));
            LanguageCombo.ItemsSource = items;
            var current = ViewModel.CurrentLanguage;
            LanguageCombo.SelectedIndex = string.IsNullOrEmpty(current)
                ? 0
                : Math.Max(0, items.FindIndex(o => o.Value is string name
                    && string.Equals(name, current, StringComparison.OrdinalIgnoreCase)));
        }
        finally { _syncingLanguageCombo = false; }
    }

    /// <summary>
    /// 从库里聚合 star 条目中<b>真实存在</b>的编程语言，作为语言下拉的数据源。
    /// 保证下拉里每一项都至少对应一个 star 项目，不会出现未被任何 star 使用的语言。
    /// </summary>
    private async Task LoadStarLanguagesAsync()
    {
        try
        {
            var repo = App.Services.GetRequiredService<IItemRepository>();
            if (repo is null) return;
            var langs = await repo.GetStarLanguagesAsync();
            _starLanguages.Clear();
            _starLanguages.AddRange(langs);
            SyncLanguageCombo(ContentFrame?.Content as SearchPageViewModel);
        }
        catch (Exception ex)
        {
            StarLog.Error("加载 star 语言列表失败", ex);
        }
    }

    /// <summary>
    /// 工具栏那颗排序下拉的数据项：一句措辞（住在表里）＋一颗<b>数据层的排序键</b>（住在 <c>Value</c> 里）。
    /// <para>⛔ 不许拿显示文字当排序键：换语言之后屏幕上那行字是英文，而查询参数得一直是
    /// <c>recent</c>／<c>starred</c> 这几个（<c>ItemRepositoryTests</c> 钉着它们）。</para>
    /// <para>那颗提示键一律写成 <c>tipKey:</c> <b>具名实参</b>——这一族的第 2、3 位都可能是普通字符串
    /// （排序键就是第 2 位），按位置认"哪个字面量是键"迟早把 <c>"starred"</c> 当成键去查表。</para>
    /// </summary>
    public IReadOnlyList<LocOption> SortOptions { get; } =
    [
        LocOption.T("sort.recent", "recent"),
        // 措辞即判据（P-6）：这一档排的是「仓库最后一次 git push」——GitHubSource.MapToItem 把 StarredAt
        // 填成 repo.PushedAt，而 GitHub 要换 Accept: …star+json 才拿得到真正的"我点 Star 的时间"。
        // 原来那句"最近 Star"对老仓库被新近 Star 的情形是假话（它排在很后面）。值仍是 starred。
        LocOption.T("sort.starred", "starred", tipKey: "sort.starredTip"),
        LocOption.T("sort.collected", "collected"),
        // 最久未打开（片368·P-325 ⑥「被遗忘的 star」）：NULL＝从未打开排最前。tipKey 具名实参
        // ——这一族第 2 位是普通字符串（排序键），按位置认字面量迟早把 "forgotten" 当键查表。
        LocOption.T("sort.forgotten", "forgotten", tipKey: "sort.forgottenTip"),
        LocOption.T("sort.stars", "stars"),
        LocOption.T("sort.name", "name"),
    ];

    /// <summary>
    /// 健康下拉的数据项（片353·P-309 第三刀）：身份是 <see cref="StarHealth"/> 枚举值（装箱进 Value），
    /// 「全部」那行没有身份（Value＝null）＝不过滤。三档 tier 名刻意复用 <c>card.health.*</c> 那三颗键
    /// （同一档、同一句话，卡上徽标与下拉选项永远同口）；存活档另立 <c>health.filter.alive</c>
    /// （徽标「说得出事的三档才出面」，Alive 从不上屏，没有可复用的键）。
    /// <para><b>Unknown 不进选项</b>：「还没探」不是一个可浏览的档，选出来是一屏旧数据的静默子集。</para>
    /// </summary>
    public IReadOnlyList<LocOption> HealthOptions { get; } =
    [
        LocOption.T("health.filter.all"),
        LocOption.T("health.filter.alive", StarHealth.Alive),
        LocOption.T("card.health.archived", StarHealth.Archived),
        LocOption.T("card.health.unstarred", StarHealth.Unstarred),
        LocOption.T("card.health.dead", StarHealth.Dead),
    ];

    private void HealthCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // XAML 解析期（SelectedIndex="0" 的初始选择）会先于 MainWindow 构造里那行 ViewModel 赋值跑进来。
        if (ViewModel is null) return;
        // 选中项不是枚举（＝「全部」）→ null＝不过滤；「全部」行选中即清过滤。
        ViewModel.CurrentHealthFilter = HealthCombo.SelectedItem is LocOption { Value: StarHealth h } ? h : null;
    }

    /// <summary>
    /// 生命周期下拉的数据项（片372·P-327 第二刀）：身份是 <see cref="LifecycleState"/> 常量，
    /// 「全部」那行没有身份（Value＝null）＝不过滤。四值档名刻意复用 <c>lifecycle.*</c> 那四颗键
    /// （菜单项与徽标同词——同一档同一句话，另立分家就是两颗各自会改坏的口径）；第六档是
    /// <see cref="LifecycleState.Unlabeled"/> 哨兵（「全新（未标注）」＝lifecycle IS NULL 的读面档，
    /// 值不进写面白名单）。
    /// </summary>
    public IReadOnlyList<LocOption> LifecycleOptions { get; } =
    [
        LocOption.T("lifecycle.filter.all"),
        LocOption.T("lifecycle.studied", LifecycleState.Studied),
        LocOption.T("lifecycle.using", LifecycleState.Using),
        LocOption.T("lifecycle.archived", LifecycleState.Archived),
        LocOption.T("lifecycle.dropped", LifecycleState.Dropped),
        LocOption.T("lifecycle.unlabeled", LifecycleState.Unlabeled),
    ];

    private void LifecycleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // XAML 解析期（SelectedIndex="0" 的初始选择）会先于 MainWindow 构造里那行 ViewModel 赋值跑进来。
        if (ViewModel is null) return;
        // 选中项不是常量（＝「全部」）→ null＝不过滤；「全部」行选中即清过滤。
        var lc = LifecycleCombo.SelectedItem is LocOption { Value: string v } ? v : null;
        // 单一事实来源：主界面生命周期下拉同时驱动浏览（文件夹）与搜索两套过滤
        //（语言下拉同款传播形：搜索页副本驱动重查）。
        ViewModel.CurrentLifecycleFilter = lc;
        if (ContentFrame?.Content is SearchPage sp) sp.ViewModel.CurrentLifecycle = lc ?? string.Empty;
    }

    // ───────── 对比研究（片374·P-328 第二刀 ㉛）：工具栏字面与入口 ─────────

    /// <summary>
    /// 工具栏「对比」的字面随在篮数走：0→<c>compare.button</c>、&gt;0→<c>compare.buttonCount</c>
    /// （FileKindButton 双键先例 <c>kind.button</c>/<c>kind.buttonCount</c>）。主人在这里（code-behind），
    /// ⛔ XAML 挂静态键——换语言那一刻静态键重贴会盖掉带值那句。<see cref="LocText.SetKey"/> 挂上键，
    /// 换语言轮得到它重贴（带着当时的在篮数）。
    /// </summary>
    private void RefreshCompareButton()
    {
        // XAML 解析期（ctor 里订阅后初贴）可能早于元素就绪；null 一律静默跳过（HealthCombo 同款护栏）。
        if (CompareButton is null) return;
        var count = ViewModel.Compare.Count;
        if (count == 0) LocText.SetKey(CompareButton, "compare.button");
        else LocText.SetKey(CompareButton, "compare.buttonCount", count);
    }

    /// <summary>工具栏「对比」：打开并排对比卡（业务与回执全在 <see cref="CompareActions"/>）。</summary>
    private void CompareButton_Click(object sender, RoutedEventArgs e)
        => _ = CompareActions.ShowAsync();

    private string CurrentSortTag()
        => SortCombo.SelectedItem is LocOption option && option.Value is string tag ? tag : "recent";
}
