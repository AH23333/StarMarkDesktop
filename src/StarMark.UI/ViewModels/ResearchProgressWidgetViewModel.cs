#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.UI.Helpers;

namespace StarMark.UI.ViewModels;

/// <summary>
/// 「研究队列进度」组件 ViewModel（⑱・片377·P-331）：研究页那份进度的桌面摘要。
/// <para>
/// <b>零新读腿</b>：读面就是研究页那条引擎腿 <see cref="IItemRepository.GetResearchTodosAsync"/>
/// （含已完成——「队列进度要数『研究过了』的」，P-312 拍板），总颗数＝清单长、已研究颗数＝
/// <see cref="LocalItemState.IsDone"/> 现算，两颗数每次装载重算。<b>零 per-instance 状态</b>：
/// 无日锚无草稿，widgets.json 零新字段零迁移。
/// </para>
/// <para>
/// 进度行/空态<b>复用</b> <c>page.research.progress</c>／<c>page.research.empty</c>——
/// 同一句话同一语义，研究页念的就是这一句，组件是第二主人（同 <c>nav.research</c> 三处问的共享键先例）。
/// 交 <see cref="LocMessage"/>（键＋实参），由宿主整卡重贴（组件活得比一次换语言久，坑表 #276 那一族）。
/// </para>
/// <para>数据变更由 <see cref="DataChangeReloader"/> 跟刷：入队（star 卡右键）与勾选完成都走
/// <c>UpsertLocalItemAsync</c> 广播，摘要自动跟上。</para>
/// </summary>
public sealed class ResearchProgressWidgetViewModel
{
    private readonly IItemRepository? _repo;
    private readonly DataChangeReloader _sync;
    private readonly SemaphoreSlim _loadGate = new(1, 1);

    /// <summary>队列总颗数（含已完成——进度行数的是「研究过了」的颗数）。</summary>
    public int TotalCount { get; private set; }

    /// <summary>已研究颗数（LocalItemState.IsDone 现算）。</summary>
    public int DoneCount { get; private set; }

    /// <summary>有没有队列：空队列不念进度行（0/0 叠空态＝同一件事说两遍，研究页同判据）。</summary>
    public bool HasQueue => TotalCount > 0;

    /// <summary>进度行「已研究 {0} / 共 {1}」——复用研究页那颗键（同一句话同一语义）。</summary>
    public LocMessage ProgressLine => LocMessage.Of("page.research.progress",
        DoneCount.ToString(), TotalCount.ToString());

    /// <summary>空态那句「研究队列还是空的——…」——复用研究页那颗键（含去哪入队的指路）。</summary>
    public LocMessage EmptyState => LocMessage.Of("page.research.empty");

    /// <summary>装载完成那一拍（数据变了），宿主整卡重贴。</summary>
    public event Action? Updated;

    public ResearchProgressWidgetViewModel(IItemRepository? repo)
    {
        _repo = repo;
        _sync = new DataChangeReloader(LoadAsync);
        _ = LoadAsync();
    }

    /// <summary>退订数据广播 / 释放闸门（组件卸载时调用）。</summary>
    public void Dispose()
    {
        _sync.Dispose();
        _loadGate.Dispose();
    }

    public async Task LoadAsync()
    {
        if (_repo is null) return;
        await _loadGate.WaitAsync();
        try
        {
            var todos = await _repo.GetResearchTodosAsync(CancellationToken.None);
            TotalCount = todos.Count;
            DoneCount = todos.Count(LocalItemState.IsDone);
            Updated?.Invoke();
        }
        catch (Exception ex)
        {
            StarMark.Abstractions.StarLog.Error("加载研究队列进度失败", ex);
        }
        finally
        {
            _loadGate.Release();
        }
    }
}
