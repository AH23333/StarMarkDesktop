#nullable enable
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarMark.Abstractions;
using StarMark.Core.Search;
using StarMark.Core.Sync;

namespace StarMark.UI.ViewModels;

/// <summary>
/// 主窗口 ViewModel。管理导航状态、全局搜索查询、跨页共享的标签/语言筛选与计数。
/// （同步的进行状态与结果由 MainWindow 顶栏直接呈现，不在这里另存一份。）
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly SearchService _searchService;
    private readonly IItemRepository _repository;

    [ObservableProperty] private string _currentPageTag = "tree";
    [ObservableProperty] private int _starsCount;
    [ObservableProperty] private int _bookmarksCount;
    [ObservableProperty] private int _filesCount;
    [ObservableProperty] private string _query = string.Empty;

    // ────── 全局标签筛选（标签页多选 → 文件夹页消费，对齐扩展侧栏 tag-banner 交互）──────

    /// <summary>当前生效的全局标签筛选（AND 语义）。由标签页写入，文件夹页消费。</summary>
    public ObservableCollection<TagFilterChip> GlobalTagFilters { get; } = new();

    private bool _hasGlobalTagFilters;
    public bool HasGlobalTagFilters
    {
        get => _hasGlobalTagFilters;
        private set => SetProperty(ref _hasGlobalTagFilters, value);
    }

    /// <summary>全局标签筛选变化（增/删/清）。文件夹页订阅后重载列表。</summary>
    public event Action? GlobalTagFiltersChanged;

    public void ToggleGlobalTagFilter(string tag)
    {
        var existing = GlobalTagFilters.FirstOrDefault(t => string.Equals(t.Name, tag, StringComparison.OrdinalIgnoreCase));
        if (existing is not null) GlobalTagFilters.Remove(existing);
        else GlobalTagFilters.Add(new TagFilterChip(tag));
        OnGlobalTagFiltersChanged();
    }

    public void RemoveGlobalTagFilter(string tag)
    {
        var existing = GlobalTagFilters.FirstOrDefault(t => string.Equals(t.Name, tag, StringComparison.OrdinalIgnoreCase));
        if (existing is null) return;
        GlobalTagFilters.Remove(existing);
        OnGlobalTagFiltersChanged();
    }

    public void SetGlobalTagFilters(IReadOnlyList<string> tags)
    {
        GlobalTagFilters.Clear();
        foreach (var t in tags)
            GlobalTagFilters.Add(new TagFilterChip(t));
        OnGlobalTagFiltersChanged();
    }

    public void ClearGlobalTagFilters()
    {
        if (GlobalTagFilters.Count == 0) return;
        GlobalTagFilters.Clear();
        OnGlobalTagFiltersChanged();
    }

    private void OnGlobalTagFiltersChanged()
    {
        HasGlobalTagFilters = GlobalTagFilters.Count > 0;
        GlobalTagFiltersChanged?.Invoke();
    }

    // ────── 全局语言筛选（主界面语言下拉直选 → 文件夹/搜索页消费）──────

    /// <summary>当前生效的语言筛选（extra_json.Language）。空字符串表示不过滤。</summary>
    [ObservableProperty] private string _currentLanguage = string.Empty;

    /// <summary>语言筛选变化。文件夹页订阅后重载列表，仅显示匹配语言的 star 条目。</summary>
    public event Action? LanguageFilterChanged;

    partial void OnCurrentLanguageChanged(string value) => LanguageFilterChanged?.Invoke();

    // ────── 全局健康过滤卡（片353·P-309 第三刀：巡检分型的浏览面出口）──────

    /// <summary>当前生效的健康过滤（items.health，主界面健康下拉直选）。null 表示不过滤。</summary>
    [ObservableProperty] private StarHealth? _currentHealthFilter;

    /// <summary>健康过滤变化。文件夹页订阅后重载列表，仅显示匹配巡检分型的 star 条目。</summary>
    public event Action? HealthFilterChanged;

    partial void OnCurrentHealthFilterChanged(StarHealth? value) => HealthFilterChanged?.Invoke();

    // ────── 全局生命周期过滤（片372·P-327 第二刀：lifecycle 过滤腿的浏览面出口）──────

    /// <summary>当前生效的生命周期过滤（items.lifecycle，主界面生命周期下拉直选）。null 表示不过滤；
    /// <see cref="LifecycleState"/> 四值之一＝该档；<see cref="LifecycleState.Unlabeled"/> 哨兵＝只看未标注。</summary>
    [ObservableProperty] private string? _currentLifecycleFilter;

    /// <summary>生命周期过滤变化。文件夹页订阅后重载列表，仅显示匹配标注的条目。</summary>
    public event Action? LifecycleFilterChanged;

    partial void OnCurrentLifecycleFilterChanged(string? value) => LifecycleFilterChanged?.Invoke();

    // ────── 对比研究选择篮（片374·P-328 第二刀：㉛「对比研究」的对比面出口）──────

    /// <summary>对比研究的选择篮：卡片菜单一颗颗挑进来的待对比条目（加入顺序）。
    /// 逻辑住 <see cref="CompareBasket"/>（Abstractions 可测），这里只持有那唯一一份选择态。</summary>
    public CompareBasket Compare { get; } = new();

    /// <summary>选择篮变化（加入/移出/清空）。工具栏「对比」按钮订阅后刷字，对比面订阅后重建列。</summary>
    public event Action? CompareSelectionChanged;

    /// <summary>翻转一颗条目的在篮状态（卡片菜单「加入/移出对比」）。篮满拒绝＝篮不动也照样广播——
    /// 回执要说「满了」这件事本身也是状态变化的一种说法（按钮字不变，通知栏那句话在变）。</summary>
    public CompareToggleResult ToggleCompare(long id)
    {
        var result = Compare.Toggle(id);
        CompareSelectionChanged?.Invoke();
        return result;
    }

    /// <summary>移出一颗（对比面列头的 ✕）。</summary>
    public void RemoveCompare(long id)
    {
        if (!Compare.Contains(id)) return;
        Compare.Remove(id);
        CompareSelectionChanged?.Invoke();
    }

    /// <summary>清空选择篮（对比面的「清空对比」）。</summary>
    public void ClearCompare()
    {
        if (Compare.Count == 0) return;
        Compare.Clear();
        CompareSelectionChanged?.Invoke();
    }

    public MainViewModel(SearchService searchService, IItemRepository repository)
    {
        _searchService = searchService;
        _repository = repository;
    }

    // 同步入口只有 MainWindow.DoSyncAsync 一处（顶栏「同步」+「取消同步」）。
    // 这里原先另有一个无人绑定的 SyncAsync/IsSyncing/StatusText/StatusDotBrush：一条不带取消、
    // 也不写 InfoBar 的第二同步路径，一旦被人绑上就会与真入口分叉（P-55 收口时删除）。

    public async Task LoadCountsAsync()
    {
        try
        {
            var counts = await _repository.GetCountsByTypeAsync(CancellationToken.None);
            StarsCount = counts.GetValueOrDefault(ItemType.GitHubStar, 0);
            BookmarksCount = counts.GetValueOrDefault(ItemType.Bookmark, 0);
            FilesCount = counts.GetValueOrDefault(ItemType.File, 0);
        }
        catch { }
    }
}
