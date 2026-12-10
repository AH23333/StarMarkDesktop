#nullable enable
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Core.Search;
using StarMark.UI.Helpers;

namespace StarMark.UI.ViewModels;

/// <summary>
/// 搜索页面 ViewModel。对应浏览器扩展搜索框 + 结果列表。
/// </summary>
public partial class SearchPageViewModel : ObservableObject
{
    private readonly SearchService _searchService;
    private readonly IItemRepository? _repo;
    private CancellationTokenSource? _searchCts;

    /// <summary>输入合并窗口（与 <see cref="SearchDebouncedAsync"/> 配对）。每键一次全链路的代价见该方法的注释。</summary>
    private CancellationTokenSource? _typingCts;

    // UI 调度器：ViewModel 由 DI 在 UI 线程创建，捕获后用于把结果集合变更封送回 UI 线程，
    // 避免 await 后在后台线程直接改 ObservableCollection 触发 RPC_E_WRONG_THREAD。
    private readonly DispatcherQueue? _ui = DispatcherQueue.GetForCurrentThread();

    private Task RunOnUi(Action action)
    {
        if (_ui is null) { action(); return Task.CompletedTask; }
        if (_ui.HasThreadAccess) { action(); return Task.CompletedTask; }
        var tcs = new TaskCompletionSource();
        _ui.TryEnqueue(() =>
        {
            try { action(); tcs.SetResult(); }
            catch (Exception ex) { tcs.SetException(ex); }
        });
        return tcs.Task;
    }

    [ObservableProperty] private string _query = string.Empty;
    [ObservableProperty] private LocMessage? _emptyHint = LocMessage.Of("search.empty.keyword");
    [ObservableProperty] private bool _hasResults;
    [ObservableProperty] private bool _isSearching;

    /// <summary>上一页之后仍有命中 ⇒ 显示「加载更多」。浏览态（空关键词）恒 false，那条路径不分页。</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanLoadMoreButton)), NotifyPropertyChangedFor(nameof(LoadMoreLabel))]
    private bool _canLoadMore;

    /// <summary>正在取下一页：按钮禁用，避免连点把偏移推过头。</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanLoadMoreButton)), NotifyPropertyChangedFor(nameof(LoadMoreLabel))]
    private bool _isLoadingMore;

    /// <summary>「加载更多」可点＝还有剩余 且 当前没在取页。</summary>
    public bool CanLoadMoreButton => CanLoadMore && !IsLoadingMore;

    /// <summary>「加载更多」那颗按钮上的话：交的是<b>键</b>，不是取过词的句子——取词发生在宿主贴上去那一刻（批次 WI-67 片9b）。
    /// <para>留着一颗 <c>string</c> 出口＝那句话又被冻在"上一次算出它的那一门语言"里（与 ✅片8 那颗 <c>WidgetsLoadHint</c> 同一形状）。</para></summary>
    public LocMessage LoadMoreLabel => LocMessage.Of(IsLoadingMore ? "search.loadingMore" : "search.loadMore");
    [ObservableProperty] private string _currentSort = "relevance";
    [ObservableProperty] private string _currentSource = "all";
    [ObservableProperty] private bool _showHidden;

    /// <summary>键盘导航当前选中索引（↑↓）；-1 = 未选中。</summary>
    [ObservableProperty] private int _selectedIndex = -1;

    /// <summary>
    /// 当前生效的标签过滤统一走 Main.GlobalTagFilters（单一真源，对齐扩展 tagFilters）。
    /// 搜索页不再持有独立的标签状态，避免与导航栏「标签」出现两套入口、互相脱节。
    /// </summary>

    public ObservableCollection<ItemCardViewModel> Results { get; } = new();

    // ───────── 结果分段（P2-7，对齐扩展「精确匹配 / 相关结果」两段）─────────
    // 与 Results 持有同一批 VM 实例（分区展示），键盘导航仍走扁平 Results。

    /// <summary>精确匹配段：标题以关键词开头或 URI 包含关键词。</summary>
    public ObservableCollection<ItemCardViewModel> ExactResults { get; } = new();

    /// <summary>相关结果段：其余命中。</summary>
    public ObservableCollection<ItemCardViewModel> RelatedResults { get; } = new();

    [ObservableProperty] private bool _hasExact;
    [ObservableProperty] private bool _hasRelated;
    // 两颗段名⛔ 再带一句"没数出来的默认值"：它们只在 HasExact／HasRelated 为真时上屏，而那时念的
    // 永远是现算的带数那句——从前那三行不带数的汉字⛔ 见到过一次屏幕（批次 WI-67 片9b 现读，故交 null）。
    [ObservableProperty] private LocMessage? _exactHeader;
    [ObservableProperty] private LocMessage? _relatedHeader;

    // ───────── 语言筛选维度（P2-7，GitHubStar 主语言）─────────

    [ObservableProperty] private string _currentLanguage = string.Empty;

    /// <summary>语言下拉可选项：由最近一次（未按语言过滤的）搜索结果聚合而来。</summary>
    public ObservableCollection<string> AvailableLanguages { get; } = new();

    // ───────── 生命周期筛选维度（片372·P-327 第二刀；主源＝MainViewModel.CurrentLifecycleFilter）─────────

    /// <summary>当前生效的生命周期过滤副本（主界面下拉直选后下发，语言下拉同款传播形）。
    /// 空字符串表示不过滤；四值之一＝该档；Unlabeled 哨兵＝只看未标注。</summary>
    [ObservableProperty] private string _currentLifecycle = string.Empty;

    // ───────── 「类型」多选（本地文件检索式片段，见 FileKindQuery）─────────

    /// <summary>
    /// 工具栏「类型」多选翻译出的 Everything 检索式片段。空数组＝不追加语法。
    /// 刻意只存翻译结果、不存勾选：片段本身已是序稳定的，比对它即等价于比对勾选集合。
    /// </summary>
    private IReadOnlyList<string> _fileFragments = Array.Empty<string>();

    /// <summary>工具栏「类型」多选的当前勾选（UI 在搜索页被激活时下发）。</summary>
    public IReadOnlyList<string> FileQueryFragments => _fileFragments;

    /// <summary>
    /// 应用「类型」多选：勾选变化即重跑当前查询。同一组勾选（片段逐字相同）不重复发查询——
    /// 工具栏状态每次进搜索页都会重新下发一遍，无此判等就会在导航时空转一轮搜索。
    /// </summary>
    public void SetFileKinds(IReadOnlyCollection<FileKind>? kinds)
    {
        var fragments = FileKindQuery.Fragments(kinds ?? Array.Empty<FileKind>());
        if (fragments.SequenceEqual(_fileFragments)) return;
        _fileFragments = fragments;
        _ = SearchAsync();
    }

    /// <summary>本地磁盘搜索开关：只用来决定空结果时该说「没找到」还是「还没开启」。</summary>
    private static bool IsLocalDiskSearchOn()
        => App.Services.GetService<StarMark.Integrations.Everything.FileIndexOptions>()?.Enabled == true;

    public ItemCardViewModel? SelectedItem
        => SelectedIndex >= 0 && SelectedIndex < Results.Count ? Results[SelectedIndex] : null;

    /// <summary>↑/↓ 移动键盘选中项。</summary>
    public void MoveSelection(int delta)
    {
        if (Results.Count == 0) return;
        SetSelectedIndex(Math.Clamp(SelectedIndex + delta, 0, Results.Count - 1));
    }

    public void SetSelectedIndex(int index)
    {
        if (Results.Count == 0) return;
        if (SelectedIndex >= 0 && SelectedIndex < Results.Count)
            Results[SelectedIndex].IsKeyboardSelected = false;
        SelectedIndex = Math.Clamp(index, 0, Results.Count - 1);
        Results[SelectedIndex].IsKeyboardSelected = true;
    }

    public void ClearSelection()
    {
        if (SelectedItem is { } old) old.IsKeyboardSelected = false;
        SelectedIndex = -1;
    }

    /// <summary>重置搜索页：清掉查询词与全部结果（离开搜索态时调用，
    /// 保证下次进入搜索页不会闪现上次的搜索结果）。</summary>
    public void Reset()
    {
        Results.Clear();
        ExactResults.Clear();
        RelatedResults.Clear();
        HasExact = false;
        HasRelated = false;
        ClearSelection();
        HasResults = false;
        CanLoadMore = false;
        IsLoadingMore = false;
        IsSearching = false;
        EmptyHint = LocMessage.Of("search.empty.keyword");
        // 语言筛选与选项一并复位，避免残留过滤让下次搜索静默变窄。
        if (CurrentLanguage.Length > 0)
            CurrentLanguage = string.Empty; // 触发 OnCurrentLanguageChanged → 幂等空查询
        AvailableLanguages.Clear();
        // 注意：全局标签筛选（Main.GlobalTagFilters）不在离开搜索页时清空，
        // 它独立于搜索、由导航栏「标签」控制，应在各页面间持久保留。
        if (Query.Length > 0)
            Query = string.Empty; // 触发 OnQueryChanged → SearchAsync 空查询分支（幂等）
    }

    public SearchPageViewModel(SearchService searchService, MainViewModel main, IItemRepository? repo = null)
    {
        _searchService = searchService;
        _repo = repo;
        Main = main;
        // 全局标签筛选变化（标签页增删/清除）→ 按新组合重搜（搜索在标签筛选结果内执行）
        Main.GlobalTagFiltersChanged += OnGlobalTagFiltersChanged;
        // 条目自身标签被增删 → 当前搜索结果可能不再匹配/应新纳入，实时重搜（仅搜索页激活时）。
        ItemCardActions.ItemTagsChanged += OnItemTagsChanged;
    }

    /// <summary>主窗口 ViewModel（持有全局标签筛选单一真源）。</summary>
    public MainViewModel Main { get; }

    [RelayCommand]
    private async Task SearchAsync()
    {
        // 显式动作（回车、点搜索按钮、切来源/排序/语言/显示隐藏）自己就把这一次搜完了：
        // 先把还压着的合并窗口关掉，否则用户按完回车，150 ms 后又会被补一次一模一样的查询。
        CancelPendingTypingSearch();
        await RunSearchAsync(append: false);
    }

    /// <summary>
    /// 「搜索即输入」的合并窗口：连打时只跑最后一次。快捷搜索组件早就是这个口径
    /// （<see cref="SearchWidgetViewModel.SearchDebouncedAsync"/>，120 ms），这里窗口给到 150 ms——
    /// 主窗这一条链比组件重（整表 SQL + 多源合并 + 映射 + 卡片重建），每键跑一遍就是每敲一个字
    /// 把界面冻一次（真机反馈里"打字时卡顿"的来源）。
    /// <para>
    /// 两条不变式：<b>①跑的是最后一次那一句</b>（延时期一到就现取 <see cref="Query"/>，不快照旧文本）；
    /// <b>②被更晚的键入顶掉时本轮直接放弃</b>，不留下"两次搜索交叠"的旧病（同 批次 13 那条 fire-and-forget 教训）。
    /// </para>
    /// </summary>
    private async Task SearchDebouncedAsync(int mergeMs = 150)
    {
        _typingCts?.Cancel();
        var cts = _typingCts = new CancellationTokenSource();
        try
        {
            await Task.Delay(mergeMs, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;   // 有更晚的一次键入进来，本轮作废
        }
        finally
        {
            if (ReferenceEquals(_typingCts, cts)) _typingCts = null;
            cts.Dispose();
        }
        await RunSearchAsync(append: false);
    }

    /// <summary>关掉待跑的合并窗口（显式动作抢先整跑一次时用）。</summary>
    private void CancelPendingTypingSearch()
    {
        var cts = _typingCts;
        _typingCts = null;
        if (cts is null) return;
        cts.Cancel();
        cts.Dispose();
    }

    /// <summary>
    /// 「加载更多」：把偏移推到当前列表末尾，再取一页接上去。分页语义是"合并去重后再切片"
    /// （<see cref="SearchService"/>，P-42 路线 D），所以第 N 页就是完整有序列表的第 N 段。
    /// 上一页没报剩余时不可点，也不允许并发重入。
    /// </summary>
    [RelayCommand]
    private async Task LoadMoreAsync()
    {
        if (!CanLoadMore || IsLoadingMore) return;
        await RunSearchAsync(append: true);
    }

    private async Task RunSearchAsync(bool append)
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;

        if (string.IsNullOrWhiteSpace(Query) && !Main.HasGlobalTagFilters && FileQueryFragments.Count == 0)
        {
            if (append) return;   // 浏览态不分页（该分支 CanLoadMore 恒 false，此为双保险）
            // 空关键词 + 无标签 → 浏览模式：展示最近条目（对齐扩展：清空搜索框回到浏览列表而非空白）
            await LoadBrowseAsync(token);
            return;
        }
        // 空关键词 + 已选标签 → 不提前返回：SearchService 会退化为「按标签浏览」
        // （与桌面组件同一规则），让主界面也能不输关键词、纯靠标签组合过滤。
        // 空关键词 + 已勾「类型」→ 也不提前返回：交给 Everything 当「浏览该类型的文件」。

        IsSearching = !append;
        IsLoadingMore = append;

        var filter = new SearchFilter
        {
            MaxResults = 100,
            Offset = append ? Results.Count : 0,
            IncludeSize = true,
            IncludeDate = true,
            IncludeHidden = ShowHidden,
            Type = CurrentSource switch
            {
                "star" => ItemType.GitHubStar,
                "bookmark" => ItemType.Bookmark,
                "file" => ItemType.File,
                // P-59：剪贴板历史复用 items 表，这档落到已有 ItemType.Clipboard（i.type=3），零 SQL 新增
                "clipboard" => ItemType.Clipboard,
                _ => null,
            },
            Sort = CurrentSort,
            // 语言是 GitHubStar 的维度：来源切到「本地文件」时整体失效（带上它只会让文件被
            // 语言闸门筛光）。合并/SQL 两侧也已豁免 File 类型，这里是让条件根本不进查询。
            Language = CurrentSource == "file" || string.IsNullOrEmpty(CurrentLanguage)
                ? null : CurrentLanguage,
            // 生命周期（片372·P-327 第二刀）：面向所有真入库条目，⛔「file 源豁免」（与语言不同）；
            // 实时源虚拟行由 SearchService 合并侧后过滤排除（Id=0 永不匹配）。
            Lifecycle = string.IsNullOrEmpty(CurrentLifecycle) ? null : CurrentLifecycle,
            Tags = Main.HasGlobalTagFilters ? Main.GlobalTagFilters.Select(t => t.Name).ToArray() : null,
            FileQueryFragments = FileQueryFragments.Count > 0 ? FileQueryFragments : null,
        };

        try
        {
            var result = await _searchService.SearchAsync(Query.Trim(), filter, token);
            if (token.IsCancellationRequested) return;

            // 结果集合与 PropertyChanged 必须在 UI 线程上更新
            await RunOnUi(() =>
            {
                var keyword = Query.Trim();
                if (append)
                {
                    // 追加页照旧整段接上：按预览去重键挡住重复——两页之间底层结果若被同步/编辑改过，
                    // 切片边界可能把同一条再给一次；重复显示比少显示更刺眼，故宁可在接上时过滤。
                    var seen = new HashSet<string>(Results.Select(r => r.PreviewDedupeKey), StringComparer.Ordinal);
                    for (var i = 0; i < result.Items.Count; i++)
                    {
                        var vm = new ItemCardViewModel(result.Items[i]);
                        vm.HighlightQuery = keyword;
                        if (!seen.Add(vm.PreviewDedupeKey)) continue;
                        Results.Add(vm);
                        // 分段：Items 前 ExactCount 条为精确匹配，其余为相关结果（ExactCount 按本页给）
                        if (i < result.ExactCount) ExactResults.Add(vm); else RelatedResults.Add(vm);
                    }
                }
                else
                {
                    // 片212·P-48：整跑（逐键合并窗口每 150 ms 一拍）不再整表 Clear+重建——
                    // 那会让每张卡片重放一遍 EntranceThemeTransition（同一批结果每键闪一次）。
                    // 按预览去重键对账：键同且屏幕字段没变（ItemCardViewModel.SameDisplayContent）
                    // ⇒ 复用旧卡片、只把高亮词就地换掉；键缺席或内容变了 ⇒ 那一张换新。
                    // 三颗集合按引用做最小差异（TodoWidgetViewModel.SyncVisible 同口径）。
                    var reuse = new Dictionary<string, ItemCardViewModel>(Results.Count, StringComparer.Ordinal);
                    foreach (var existing in Results)
                        reuse[existing.PreviewDedupeKey] = existing;
                    var fresh = new List<ItemCardViewModel>(result.Items.Count);
                    var exactCount = 0;
                    for (var i = 0; i < result.Items.Count; i++)
                    {
                        var item = result.Items[i];
                        var key = ItemCardViewModel.PreviewDedupeKeyOf(item);
                        ItemCardViewModel vm;
                        if (reuse.TryGetValue(key, out var old) && old.SameDisplayContent(item))
                        {
                            vm = old;
                            vm.HighlightQuery = keyword;   // 复用的容器只换高亮词（[ObservableProperty] 就地刷新，不重建行）
                            // 同键第二条不再复用同一实例：结果集自带重复时保持旧行为（两颗独立卡片）。
                            reuse.Remove(key);
                        }
                        else
                        {
                            vm = new ItemCardViewModel(item);
                            vm.HighlightQuery = keyword;
                        }
                        if (i < result.ExactCount) exactCount++;
                        fresh.Add(vm);
                    }
                    SyncByReference(Results, fresh);
                    var exactTarget = new List<ItemCardViewModel>(exactCount);
                    var relatedTarget = new List<ItemCardViewModel>(Math.Max(0, fresh.Count - exactCount));
                    for (var i = 0; i < fresh.Count; i++)
                    {
                        if (i < exactCount) exactTarget.Add(fresh[i]);
                        else relatedTarget.Add(fresh[i]);
                    }
                    SyncByReference(ExactResults, exactTarget);
                    SyncByReference(RelatedResults, relatedTarget);
                }
                HasExact = ExactResults.Count > 0;
                HasRelated = RelatedResults.Count > 0;
                ExactHeader = LocMessage.Of("search.header.exactCount", ExactResults.Count);
                RelatedHeader = LocMessage.Of("search.header.relatedCount", RelatedResults.Count);
                CanLoadMore = result.HasMore;

                // 语言下拉选项：仅在「未按语言过滤」时重建，避免过滤后列表塌缩成单项。
                // 追加页不重建——它只覆盖第 N 段，用它聚合会把首页带来的语言项悄悄抹掉。
                if (!append && string.IsNullOrEmpty(CurrentLanguage))
                {
                    AvailableLanguages.Clear();
                    foreach (var lang in result.Items
                                 .Where(it => it.Type == ItemType.GitHubStar && !string.IsNullOrEmpty(it.ExtraJson))
                                 .Select(it => TryGetLanguage(it))
                                 .Where(l => l is not null)
                                 .Distinct(StringComparer.OrdinalIgnoreCase)
                                 .OrderBy(l => l, StringComparer.OrdinalIgnoreCase)
                                 .Cast<string>())
                    {
                        AvailableLanguages.Add(lang);
                    }
                }

                if (!append) ClearSelection();   // 追加页不该把用户已选中的那条丢掉
                HasResults = Results.Count > 0;
                // 空态那几句交「键＋实参」：引号、书名号与「没有同时带…」那串的连接符都住在表里，
                // 槽里递的是⛔ 取过词的关键词本身与一颗 LocJoin（批次 WI-67 片9b·P-188 第五刀）。
                EmptyHint = Results.Count == 0
                    ? CurrentSource switch
                    {
                        // 本地文件空结果最常被误读成"搜索坏了"：开关没开时直接说出下一步该做什么。
                        "file" when !IsLocalDiskSearchOn() => LocMessage.Of("search.empty.diskOff"),
                        "file" when keyword.Length > 0 => LocMessage.Of("search.empty.diskKeyword", keyword),
                        "file" => LocMessage.Of("search.empty.diskKind"),
                        _ when Main.HasGlobalTagFilters => LocMessage.Of("search.empty.tagAnd",
                            new LocJoin(Main.GlobalTagFilters.Select(t => (object?)("#" + t.Name)).ToList(), "search.tagJoin")),
                        _ => LocMessage.Of("search.empty.noMatch", keyword),
                    }
                    : null;
            });
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            // 那颗 StatusText 从来⛔ 被任何绑定读过（本批把那颗死出口删了）：坏消息改交这一屏唯一看得见的那一行，
            // 并按 ✅HG（P-56）的口径带上原因与下一步——只写日志等于屏幕上又一次"点了没反应"。
            StarLog.Error("搜索页查询失败", ex);
            await RunOnUi(() =>
            {
                if (!append)
                {
                    // 失败清场与成功对齐走同一颗 SyncByReference（对齐到空表）：
                    // 行为与旧 Clear 相同，机制上不再有第二处「整表推倒」的写法。
                    SyncByReference(Results, Array.Empty<ItemCardViewModel>());
                    SyncByReference(ExactResults, Array.Empty<ItemCardViewModel>());
                    SyncByReference(RelatedResults, Array.Empty<ItemCardViewModel>());
                    HasExact = HasRelated = false;
                }
                HasResults = false;   // 那颗提示按 HasResults 取反显示，不抹掉就没人看得见这句
                EmptyHint = LocMessage.Of("search.failed", ex.Message);
            });
        }
        finally
        {
            await RunOnUi(() =>
            {
                IsSearching = false;
                IsLoadingMore = false;
            });
        }
    }

    /// <summary>
    /// 把 <paramref name="collection"/> 增量对齐到 <paramref name="target"/>（按卡片实例＝引用，片212·P-48）。
    /// <para>整表 Clear+Add 会让每张卡片重放一遍进场动画；按引用对齐后「同一批结果」是零操作，
    /// 位置错了 Move、缺了 Insert，内容变了的那张已在调用方换过实例。形状与
    /// <c>TodoWidgetViewModel.SyncVisible</c>／<c>ItemGridWidgetViewModel.ApplyRows</c> 同口径。</para>
    /// </summary>
    private static void SyncByReference(ObservableCollection<ItemCardViewModel> collection, IReadOnlyList<ItemCardViewModel> target)
    {
        var targetSet = new HashSet<ItemCardViewModel>(target, ReferenceEqualityComparer.Instance);

        // 1) 移除已不在目标里的
        for (var i = collection.Count - 1; i >= 0; i--)
            if (!targetSet.Contains(collection[i])) collection.RemoveAt(i);

        // 2) 逐位对齐：引用对得上就零操作，位置错了 Move，缺了 Insert
        for (var i = 0; i < target.Count; i++)
        {
            var want = target[i];
            if (i < collection.Count && ReferenceEquals(collection[i], want)) continue;

            var at = -1;
            for (var j = i + 1; j < collection.Count; j++)
                if (ReferenceEquals(collection[j], want)) { at = j; break; }

            if (at >= 0) collection.Move(at, i);
            else collection.Insert(i, want);
        }

        // 3) 尾部多余的（兜底）
        while (collection.Count > target.Count) collection.RemoveAt(collection.Count - 1);
    }

    /// <summary>
    /// 浏览模式：无关键词、无标签时展示最近条目（工具栏的来源 / 排序 / 隐藏状态同样生效）。
    /// 对齐扩展：清空搜索框后回到浏览列表，而不是留一页空白。
    /// </summary>
    private async Task LoadBrowseAsync(CancellationToken token)
    {
        IsSearching = true;
        try
        {
            var source = CurrentSource switch
            {
                "star" => "githubstar",
                "bookmark" => "bookmark",
                "clipboard" => "clipboard",   // P-59：浏览模式同样吃这档（GetAllAsync 的 TypeFilter 原样透传）
                _ => null,
            };
            var filter = new BrowseFilter
            {
                Sort = CurrentSort,
                TypeFilter = source,
                IncludeHidden = ShowHidden,
                // 生命周期下拉直选（片372·P-327 第二刀）：浏览态与关键词态同收窄（主源 Main，
                // 页面副本由下拉 handler 下发）。language/health 不进这条腿＝既有缺口，非本刀债。
                Lifecycle = string.IsNullOrEmpty(CurrentLifecycle) ? null : CurrentLifecycle,
                Limit = 100,
            };
            var items = _repo is not null
                ? await _repo.GetAllAsync(filter, token)
                : Array.Empty<Item>();
            if (token.IsCancellationRequested) return;

            // 结果集合与 PropertyChanged 必须在 UI 线程上更新
            await RunOnUi(() =>
            {
                Results.Clear();
                ExactResults.Clear();
                RelatedResults.Clear();
                ClearSelection();
                foreach (var it in items)
                {
                    var vm = new ItemCardViewModel(it);
                    Results.Add(vm);
                    RelatedResults.Add(vm);
                }
                HasExact = false;
                HasRelated = Results.Count > 0;
                ExactHeader = null;   // 浏览态⛔ 精确匹配段：那句段名从前也只是一句没人读的默认值
                RelatedHeader = LocMessage.Of("search.header.recentCount", Results.Count);
                CanLoadMore = false;   // 浏览态走 GetAllAsync（无偏移），故不给"加载更多"入口
                HasResults = Results.Count > 0;
                EmptyHint = Results.Count == 0 ? LocMessage.Of("search.empty.noRows") : null;
            });
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            StarLog.Error("搜索页浏览最近条目失败", ex);
            await RunOnUi(() =>
            {
                HasResults = false;   // 与上一颗 catch 同一条理由：不抹掉这句就藏在屏幕外
                EmptyHint = LocMessage.Of("search.failed", ex.Message);
            });
        }
        finally
        {
            await RunOnUi(() => IsSearching = false);
        }
    }

    public void RemoveItem(long id)
    {
        var vm = Results.FirstOrDefault(r => r.Id == id);
        if (vm is null) return;
        Results.Remove(vm);
        ExactResults.Remove(vm);
        RelatedResults.Remove(vm);
        HasExact = ExactResults.Count > 0;
        HasRelated = RelatedResults.Count > 0;
        ExactHeader = LocMessage.Of("search.header.exactCount", ExactResults.Count);
        RelatedHeader = LocMessage.Of("search.header.relatedCount", RelatedResults.Count);
    }

    /// <summary>键入这条路径走合并窗口（连打只跑最后一次）；显式动作（回车/按钮/切来源排序语言）仍立即执行。</summary>
    partial void OnQueryChanged(string value)
        => _ = SearchDebouncedAsync();

    partial void OnShowHiddenChanged(bool value) { _ = SearchAsync(); }

    partial void OnCurrentSourceChanged(string value) { _ = SearchAsync(); }

    partial void OnCurrentSortChanged(string value) { _ = SearchAsync(); }

    partial void OnCurrentLanguageChanged(string value) { _ = SearchAsync(); }

    partial void OnCurrentLifecycleChanged(string value) { _ = SearchAsync(); }

    /// <summary>解析条目主语言（仅 GitHubStar）。供语言下拉聚合。</summary>
    private static string? TryGetLanguage(Item it) => StarMark.Abstractions.GitHubStarExtra.LanguageOf(it);

    // ───────── 全局标签筛选（单一真源 = Main.GlobalTagFilters，对齐扩展 tagFilters）─────────

    /// <summary>
    /// 全局标签筛选变化（导航栏「标签」增删/清除，或吸顶 chip 的 ✕）→ 无条件重搜。
    /// 有查询词/标签时按新组合搜（AND 语义，搜索始终在标签筛选结果之内执行）；
    /// 清到最后一个（浏览态无关键词）时也必须重跑——从前这里只认「有词或有标签」，
    /// 清到零那一拍不重搜：吸顶条已经消失，列表却残留按标签过滤的旧结果，直到下一次键入才纠正。
    /// </summary>
    private void OnGlobalTagFiltersChanged()
    {
        _ = SearchAsync();
    }

    /// <summary>
    /// 条目自身标签被用户增删（内联编辑）→ 当前结果集可能失配/应纳入，实时重搜。
    /// 仅在搜索页激活时重跑，避免对不可见的页面做无谓查询。
    /// </summary>
    private void OnItemTagsChanged()
    {
        if (Main.CurrentPageTag == "search")
            _ = SearchAsync();
    }
}

/// <summary>吸顶标签筛选条上的一枚标签（带 ✕ 可移除）。</summary>
public partial class TagFilterChip : ObservableObject
{
    public string Name { get; }

    public TagFilterChip(string name) => Name = name;
}
