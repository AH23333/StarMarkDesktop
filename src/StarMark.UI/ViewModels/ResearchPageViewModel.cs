#nullable enable
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.UI.ViewModels;

/// <summary>
/// 研究队列页面的一行（P-312 第三刀·视图）：一颗「研究 {repo}」待办。
/// 标题/简介/链接都是<b>入队那一刻的快照</b>（主体将来消失仍念得出点得开，#51 同口径），
/// 完成态住 <see cref="LocalItemState.IsDone"/>——本行只是它的屏幕侧影子，写路径统一走页 VM 的 Toggle。
/// </summary>
public partial class ResearchRowViewModel : ObservableObject
{
    public long Id { get; }

    /// <summary>入队那一刻的标题快照（「研究 {repo}」，语言冻在建行那一拍——换语言不重算，与活动流行同族）。</summary>
    public string Title { get; }

    /// <summary>被研究 star 的一句话简介快照：队列视图不用回条目表就能交代「这是什么」（引擎刀的零成本承诺）。</summary>
    public string Description { get; }

    /// <summary>被研究 star 的地址快照（打开就是去 GitHub 看）。</summary>
    public string Uri { get; }

    [ObservableProperty] private bool _isDone;

    public ResearchRowViewModel(Item todo)
    {
        Id = todo.Id;
        Title = todo.Title;
        Description = todo.Description ?? string.Empty;
        Uri = todo.Uri ?? string.Empty;
        _isDone = LocalItemState.IsDone(todo);
    }
}

/// <summary>
/// 研究队列页面 ViewModel（P-312 第三刀·视图，片351）：⑦研究队列的「本周研究」工作台。
/// 读面＝引擎刀备好的 <see cref="IItemRepository.GetResearchTodosAsync"/>（含已完成——
/// 「队列进度要数『研究过了』的」是读面拍板时的原话）；完成/取消完成走待办家族同一条写路径
/// （<see cref="LocalItemState.SetDone"/>＋<c>UpsertLocalItemAsync</c>，与桌面待办组件同一口径）。
/// </summary>
public partial class ResearchPageViewModel : ObservableObject
{
    private readonly IItemRepository _repository;

    [ObservableProperty] private bool _isLoading = true;
    [ObservableProperty] private LocMessage? _emptyHint;
    [ObservableProperty] private bool _hasItems;
    [ObservableProperty] private LocMessage? _progressLine;

    public ObservableCollection<ResearchRowViewModel> Queue { get; } = new();

    public ResearchPageViewModel(IItemRepository repository)
    {
        _repository = repository;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsLoading = true;
        Queue.Clear();
        try
        {
            var todos = await _repository.GetResearchTodosAsync(CancellationToken.None);
            foreach (var todo in todos)
                Queue.Add(new ResearchRowViewModel(todo));
            HasItems = Queue.Count > 0;
            EmptyHint = HasItems ? null : LocMessage.Of("page.research.empty");
        }
        catch (Exception ex)
        {
            // HasItems 与 EmptyHint 是同一行的两半：不复位，这句"加载失败"就被可见性绑藏住了（批次 IJ 同一条口径）。
            HasItems = false;
            EmptyHint = LocMessage.Of("common.loadFailed", ex.Message);
        }
        finally
        {
            UpdateProgress();
            IsLoading = false;
        }
    }

    /// <summary>
    /// 队列进度行：「已研究 {0} / 共 {1}」。空队列不念这句（空态那句在说话），
    /// 否则一行「0 / 0」叠着「队列是空的」是同一件事说两遍。
    /// </summary>
    private void UpdateProgress()
    {
        ProgressLine = Queue.Count == 0
            ? null
            : LocMessage.Of("page.research.progress", Queue.Count(r => r.IsDone).ToString(), Queue.Count.ToString());
    }

    /// <summary>
    /// 完成/取消完成一颗研究待办——与桌面待办组件同一条写路径（SetDone＋Upsert）：
    /// 研究待办本来就是统一条目模型里的 Todo，队列视图⛔ 另造第二条完成路。
    /// 失败重装载：勾选框的视觉态在点击那一拍就翻了，装载是把它拽回库里的真值的唯一办法。
    /// </summary>
    [RelayCommand]
    public async Task ToggleAsync(ResearchRowViewModel row)
    {
        try
        {
            // 从库里现取那一行再写：入队后 star 的快照可能在别的页面被改过（标题/链接），
            // 页面上那份是装载那一刻的影子——按影子整行写回会把别人的改动盖掉。
            var todo = await _repository.GetByIdAsync(row.Id, CancellationToken.None);
            if (todo is null) { await LoadAsync(); return; }
            LocalItemState.SetDone(todo, !row.IsDone);
            todo.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            await _repository.UpsertLocalItemAsync(todo, CancellationToken.None);
            row.IsDone = !row.IsDone;
            UpdateProgress();
        }
        catch (Exception ex)
        {
            StarMark.Abstractions.StarLog.Error("更新研究待办状态失败", ex);
            await LoadAsync();
        }
    }
}
