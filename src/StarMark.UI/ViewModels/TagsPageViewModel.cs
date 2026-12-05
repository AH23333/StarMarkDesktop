#nullable enable
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.UI.ViewModels;

/// <summary>
/// 标签云页面 ViewModel。对应浏览器扩展 tags tab + tag-cloud。
/// </summary>
public partial class TagsPageViewModel : ObservableObject
{
    private readonly IItemRepository _repository;

    [ObservableProperty] private bool _isLoading = true;
    [ObservableProperty] private LocMessage? _emptyHint;

    /// <summary>只有一个条目的标签颗数（片380）：计数与 <c>GetAllTagsAsync</c> 的显示计数同尺，
    /// 「清理单条目标签」那颗按钮的可见性与确认弹窗的实参都从这一颗来。</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSingleItemTags))]
    private int _singleItemTagCount;

    /// <summary>有没有可清理的单条目标签：按钮只在有靶子时出现（与筛选条「无筛选即折叠」同款纪律）。</summary>
    public bool HasSingleItemTags => SingleItemTagCount > 0;

    public ObservableCollection<TagItemViewModel> Tags { get; } = new();

    public MainViewModel Main { get; }

    /// <summary>是否有生效的标签筛选（全局状态，转发自 MainViewModel）。</summary>
    public bool HasActiveFilter => Main.HasGlobalTagFilters;

    /// <summary>当前生效的标签筛选 chips（全局集合，标签页与文件夹页共享同一份）。</summary>
    public ObservableCollection<TagFilterChip> ActiveFilterChips => Main.GlobalTagFilters;

    public TagsPageViewModel(IItemRepository repository, MainViewModel main)
    {
        _repository = repository;
        Main = main;
        // 单例：仅订阅一次。全局标签筛选变化 → 同步刷新云选中态与转发属性，
        // 这样在别的页面（搜索/文件夹 banner）增删/清除标签后，回到标签页立即可见正确选中态，
        // 不再需要「切换导航栏才刷新」。
        Main.GlobalTagFiltersChanged += OnGlobalTagFiltersChanged;
    }

    private void OnGlobalTagFiltersChanged()
    {
        OnPropertyChanged(nameof(HasActiveFilter));
        OnPropertyChanged(nameof(ActiveFilterChips));
        RefreshSelection();
    }

    /// <summary>按全局标签筛选状态重算标签云的 IsSelected（单一真源 = Main.GlobalTagFilters）。</summary>
    private void RefreshSelection()
    {
        foreach (var tag in Tags)
            tag.IsSelected = Main.GlobalTagFilters.Any(t => string.Equals(t.Name, tag.Name, StringComparison.OrdinalIgnoreCase));
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            // 坑 #1198：这颗 Clear 会给活着的 ItemsRepeater 发 Reset——挪进 try，
            // 万一原生侧回 E_FAIL（重入那一拍），降级成「加载失败」那行，而不是把 IsLoading 永卡在 true。
            Tags.Clear();
            var tagList = await _repository.GetAllTagsAsync(CancellationToken.None);
            foreach (var (name, count) in tagList)
                Tags.Add(new TagItemViewModel(name, count));
            SingleItemTagCount = Tags.Count(t => t.Count == 1);
            EmptyHint = Tags.Count == 0 ? LocMessage.Of("page.tags.empty") : null;
            // 载入后按当前全局筛选标记选中态（例如他页已选标签，回到标签页应高亮）。
            RefreshSelection();
        }
        catch (Exception ex)
        {
            EmptyHint = LocMessage.Of("common.loadFailed", ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ToggleTagAsync(string tagName)
    {
        Main.ToggleGlobalTagFilter(tagName);

        // 刷新标签选中状态
        foreach (var tag in Tags)
            tag.IsSelected = Main.GlobalTagFilters.Any(t => string.Equals(t.Name, tag.Name, StringComparison.OrdinalIgnoreCase));

        await Task.CompletedTask;
    }

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        Main.ClearGlobalTagFilters();
        foreach (var tag in Tags)
            tag.IsSelected = false;
        await Task.CompletedTask;
    }

    /// <summary>卡片标签点击：以单个标签作为筛选条件（导航参数传入）。仅设定全局筛选，结果在文件夹页查看。</summary>
    public Task FilterByTagAsync(string tagName)
    {
        Main.SetGlobalTagFilters(new List<string> { tagName });
        foreach (var tag in Tags)
            tag.IsSelected = tag.Name == tagName;
        return Task.CompletedTask;
    }

    /// <summary>
    /// 清理「只有一个条目」的标签（片380）：委托仓储一次事务摘掉全部命中关联，摘到东西才重载云
    /// （云重载顺带重算 <see cref="SingleItemTagCount"/>——按钮随之消失）。返回摘掉的标签名供调用方汇报。
    /// </summary>
    public async Task<IReadOnlyList<string>> PruneSingleItemTagsAsync(CancellationToken ct)
    {
        var pruned = await _repository.PruneSingleItemTagsAsync(ct);
        if (pruned.Count > 0) await LoadAsync();
        return pruned;
    }
}

/// <summary>
/// 标签云中的单个标签。对应浏览器扩展 count-tag。
/// </summary>
public partial class TagItemViewModel : ObservableObject
{
    public string Name { get; }
    public int Count { get; }
    public string FormattedName => $"#{Name}";

    [ObservableProperty] private bool _isSelected;

    public TagItemViewModel(string name, int count)
    {
        Name = name;
        Count = count;
    }
}
