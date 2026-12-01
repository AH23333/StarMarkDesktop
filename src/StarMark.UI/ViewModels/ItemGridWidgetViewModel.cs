#nullable enable
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.Clipboard;
using StarMark.Abstractions.I18n;
using StarMark.Core.Widgets;
using StarMark.UI.Helpers;

namespace StarMark.UI.ViewModels;

/// <summary>差异化条目格的查询模式（StarMark 护城河：全部基于统一 items 表）。</summary>
public enum ItemGridMode
{
    /// <summary>标签格：某标签条目常驻。</summary>
    Tag,
    /// <summary>最近活动格：按 updated_at 展示最近条目。</summary>
    Activity,
    /// <summary>置顶条目格：pinned=1 的条目。</summary>
    Pinned,
    /// <summary>
    /// 剪贴板格：本机复制历史常驻（<c>source='clipboard'</c>）。<b>展示型组件</b>——
    /// 与置顶条目格同构：一行一条、点一条把它再复制回剪贴板、右键是与主窗逐条一致的条目菜单、
    /// 并订阅数据广播实时刷新（复制一条就当场出现在桌面上）。
    /// </summary>
    Clipboard,
    /// <summary>
    /// Release 提醒格（片350·P-313 第五刀·⑰）：观察器入账的 <c>ReleaseSeen</c> 事件流（按 kind 过滤的读面）。
    /// 与最近活动格同构——只读、无配置、行可按 URI 快照点开；同一族事件流（Events），
    /// 只是把「全部事件」换成「star 的项目发了新版本」那一类。
    /// </summary>
    Release,
}

/// <summary>
/// 条目格里的一行（复用统一条目模型，渲染与主窗口一致）。
/// <b>必须带上 <paramref name="Source"/>/<paramref name="Type"/> 等业务键</b>：右键菜单由共享工厂按需现查库构建，
/// 查不到时要用行数据兜底建条目（<c>ItemContextMenu.ShowForItem</c> 的 fallback）——而
/// 「这条是不是内置剪贴板历史（可删）」「打开=复制还是启动」这类判据全都依赖 Type/Source。
/// </summary>
public sealed record ItemRowItem(long Id, string Title, string Subtitle, string Uri, string Emoji, ItemType Type, string Source, string SourceId);

/// <summary>
/// 差异化条目格 ViewModel（Phase A-2，StarMark 护城河）：
/// 标签格 / 剪贴板格 / 最近活动格 / 置顶条目格，全部查询统一 <c>items</c> 表，
/// 与 DeskBox 的"文件收纳"路线完全区分。只有标签格支持组件内配置（钉标签）并持久化到 widgets.json；
/// 其余三格的内容就是"当前库里最近的那一份"，没有可钉参数。
/// 抄 DeskBox 思路：内容只读查询、外壳由 WidgetWindow 承载。
/// </summary>
public sealed class ItemGridWidgetViewModel
{
    private readonly IItemRepository? _repo;
    private readonly WidgetStorage _storage;
    private readonly string _instanceId;
    private readonly WidgetKind _kind;

    /// <summary>数据变更同步器：主界面置顶/取消置顶、改标签、删除条目后本组件自动重载。</summary>
    private readonly DataChangeReloader _sync;

    /// <summary>加载闸门：广播与用户操作可能同时触发，串行化避免重复打库。</summary>
    private readonly SemaphoreSlim _loadGate = new(1, 1);

    /// <summary>上一次装载的那份 <c>Item</c>：换语言那一刻只重念显示出口，⛔ 再打一次库。</summary>
    private IReadOnlyList<Item> _lastItems = new List<Item>();

    public ItemGridMode Mode { get; }

    public ObservableCollection<ItemRowItem> Items { get; } = new();

    /// <summary>最近活动格（#51）专用：用户主动的增/删/改事件流（非条目本身），按时间倒序。</summary>
    public ObservableCollection<ActivityItemViewModel> Events { get; } = new();

    /// <summary>标签格所钉的标签名。</summary>
    public string? GridTag { get; private set; }

    /// <summary>是否仍需要用户配置（标签格还没钉标签）。</summary>
    public bool NeedsConfig => Mode == ItemGridMode.Tag && string.IsNullOrWhiteSpace(GridTag);

    /// <summary>该格是否需要配置栏（只有标签格有可钉参数）。</summary>
    public bool IsConfigurable => Mode == ItemGridMode.Tag;

    /// <summary>剪贴板格最多铺几条：桌面上的展示型组件要"一眼看完最近"，完整列表在「剪贴板」页里看。</summary>
    public const int ClipboardLimit = 100;

    /// <summary>
    /// 空列表时该说什么。<b>剪贴板格不能只说"暂无条目"</b>：一片空白最容易被读成"组件坏了"，
    /// 而真实原因有四种（没开启 / 开着但监听窗没建立 / 正在暂停 / 真的还没复制过），
    /// 每种对应的下一步动作都不一样——照实说是省掉一轮"是不是 bug"来回沟通的唯一办法。
    /// <para><b>交的是 <see cref="LocMessage"/>（键＋实参），⛔ 成品字</b>（批次 WI-67 片3）：
    /// 这一句在组件被建出来那一刻取词，而组件活在换语言之后——宿主 <c>UpdateEmptyHint()</c> 把它交给
    /// <c>LocText.SetMessage</c>，换语言那一刻由重贴名单自己来（⛔ 在这档再挂一颗 <c>Locale.Changed</c>）。
    /// 在 VM 里 <c>Render()</c> 一次就把语言冻在了"这一格第一次空着"的那一刻，而那一刻可能是三天前。</para>
    /// </summary>
    public LocMessage EmptyState => Mode switch
    {
        // 「没开启」那一句与「剪贴板」页同源同键（⛔ 在这里另抄一份：两处各写一次＝换语言时只有其中一处跟着走）。
        ItemGridMode.Clipboard when !App.IsClipboardHistoryEnabled()
            => LocMessage.Of("clip.empty.off"),
        ItemGridMode.Clipboard when !App.IsClipboardCollecting
            => LocMessage.Of("clip.empty.noWindow"),
        ItemGridMode.Clipboard when App.IsClipboardPaused
            => LocMessage.Of("clip.empty.pausedCell"),
        ItemGridMode.Clipboard
            => LocMessage.Of("clip.empty.none"),
        ItemGridMode.Activity
            => LocMessage.Of("widget.grid.emptyActivity"),
        ItemGridMode.Release
            => LocMessage.Of("widget.release.empty"),
        _ => NeedsConfig ? LocMessage.Of("widget.grid.needConfig") : LocMessage.Of("widget.grid.emptyNone"),
    };

    public ItemGridWidgetViewModel(ItemGridMode mode, WidgetStorage storage, IItemRepository? repo, string instanceId, WidgetKind kind)
    {
        Mode = mode;
        _storage = storage;
        _repo = repo;
        _instanceId = instanceId;
        _kind = kind;
        LoadConfig();
        _sync = new DataChangeReloader(LoadAsync);
        _ = LoadAsync();
    }

    /// <summary>退订数据广播 / 释放闸门（组件卸载时调用）。</summary>
    public void Dispose()
    {
        _sync.Dispose();
        _loadGate.Dispose();
    }

    private void LoadConfig()
    {
        var inst = _storage.FindInstance(_instanceId);
        if (inst is null) return;
        GridTag = inst.GridTag;
    }

    public async Task LoadAsync()
    {
        if (_repo is null) return;
        await _loadGate.WaitAsync();
        try
        {
            // 最近活动格（#51）：读用户主动增/删/改的「事件流」，而不是「最近更新条目」。
            if (Mode == ItemGridMode.Activity)
            {
                var recs = await _repo.GetActivityAsync(200, CancellationToken.None);
                _lastItems = Array.Empty<Item>();   // 这一格的行不住在 Items 里：清掉，免得重念时把条目插回去
                ApplyEvents(recs);
                return;
            }

            // Release 提醒格（片350·⑰）：同一族事件流，读面按 kind 过滤（WHERE kind）；
            // 对齐/换语言/数据广播全复用活动格那一路（ApplyEvents 增量对齐不闪白，#51 同判据）。
            if (Mode == ItemGridMode.Release)
            {
                var recs = await _repo.GetActivityByKindAsync(ActivityKind.ReleaseSeen, 200, CancellationToken.None);
                _lastItems = Array.Empty<Item>();
                ApplyEvents(recs);
                return;
            }

            IReadOnlyList<Item> items = Mode switch
            {
                ItemGridMode.Tag => await _repo.GetAllAsync(
                    new BrowseFilter { TagFilters = new List<string> { GridTag ?? string.Empty }, Limit = 200 }, CancellationToken.None),
                ItemGridMode.Pinned => await _repo.GetPinnedAsync(200, CancellationToken.None),
                // 剪贴板格：只读本机采集的那一份（source 限定 ⇒ 不会把 Ditto 的历史混进来，
                // 那类行的正文属于外部程序，展示在这里会诱导用户去删别人的库）。
                ItemGridMode.Clipboard => (await _repo.GetBySourceAsync(
                        ItemSources.Clipboard, ItemType.Clipboard, ClipboardLimit, CancellationToken.None))
                    // 与「剪贴板」页同一口径：置顶优先，其余按最近复制（仓储已按 updated_at 倒序）。
                    .OrderByDescending(i => i.Pinned).ToList(),
                _ => Array.Empty<Item>(),
            };

            _lastItems = items;
            ApplyRows(MapRows(items));
        }
        catch (Exception ex)
        {
            StarMark.Abstractions.StarLog.Error("加载条目格失败", ex);
        }
        finally
        {
            _loadGate.Release();
        }
    }

    /// <summary>把库里那一份变成行（标题／副标题走显示出口＝当场念那颗键，✅P-199）。</summary>
    private static List<ItemRowItem> MapRows(IReadOnlyList<Item> items) => items
        // ✅P-199：标题/副标题走显示出口（空值当场念中性数键），⛔ 再把库里的原文当屏幕话——
        // 新写的剪贴板行副标题是空串，念的活在这一格干（库存非空照原文＝旧形状行不受影响）。
        .Select(it => new ItemRowItem(it.Id, ClipboardEntry.TitleDisplayOf(it), ClipboardEntry.SubtitleDisplayOf(it), it.Uri, ItemCardPolicy.GlyphOf(it.Type), it.Type, it.Source, it.SourceId))
        .ToList();

    /// <summary>
    /// 换语言那一刻重念<b>条目那几行</b>的标题与副标题。
    /// <para>这一族的形状：行的两个槽位在装载那一刻就被 <c>TitleDisplayOf</c>／<c>SubtitleDisplayOf</c>
    /// 折成了成品字（空标题的图片行念的是「Image」那一类中性词，副标题里那个连接号也来自表），
    /// 而组件活在换语言之后——片155 真机就地 en→ja 读到：同一格里标题「クリップボード」改了口，
    /// 行里那两颗仍念 <c>Image</c>。</para>
    /// <para>只重念、⛔ 再打库：库里那份还在 <c>_lastItems</c> 里（语言换了，数据没换——与文件夹树那一位主人
    /// 同一条判据）；落点走现成的 <c>ApplyRows</c>，那颗是按 id 做最小差异的 ⇒ 换语言⛔ 让整格闪一次白（#51 那条）。</para>
    /// </summary>
    public void ReresolveDisplay() => ApplyRows(MapRows(_lastItems));

    /// <summary>
    /// 把 <see cref="Items"/> 增量对齐到查询结果。
    /// 早先是「先 Clear 再逐条 Add」——数据一变就这么来一次，列表会闪一下白并重建所有行容器；
    /// 置顶条目格挂在桌面上常驻，隔几秒闪一次是不能接受的。改成按 id 做最小差异后，
    /// 内容没变时是<b>零操作</b>。
    /// </summary>
    private void ApplyRows(List<ItemRowItem> rows)
    {
        var targetIds = new HashSet<long>(rows.Select(r => r.Id));

        for (var i = Items.Count - 1; i >= 0; i--)
            if (!targetIds.Contains(Items[i].Id)) Items.RemoveAt(i);

        for (var i = 0; i < rows.Count; i++)
        {
            var want = rows[i];
            if (i < Items.Count && Items[i].Id == want.Id)
            {
                if (Items[i] != want) Items[i] = want;   // 标题/链接变了
                continue;
            }

            var at = -1;
            for (var j = i + 1; j < Items.Count; j++)
                if (Items[j].Id == want.Id) { at = j; break; }

            if (at >= 0) Items.Move(at, i);
            else Items.Insert(i, want);
        }

        while (Items.Count > rows.Count) Items.RemoveAt(Items.Count - 1);
    }

    /// <summary>
    /// 最近活动格的事件流增量对齐（#51）：按事件 id 做最小差异，避免每次数据广播都 Clear 重建导致常驻组件闪一下白。
    /// 事件按时间倒序，新事件天然落在最前。
    /// </summary>
    private void ApplyEvents(IReadOnlyList<ActivityRecord> recs)
    {
        var target = recs.Select(r => new ActivityItemViewModel(r)).ToList();
        var targetIds = new HashSet<long>(target.Select(t => t.Id));

        for (var i = Events.Count - 1; i >= 0; i--)
            if (!targetIds.Contains(Events[i].Id)) Events.RemoveAt(i);

        for (var i = 0; i < target.Count; i++)
        {
            var want = target[i];
            if (i < Events.Count && Events[i].Id == want.Id) continue;   // 同一事件，标题/时间是快照，不重绘
            var at = -1;
            for (var j = i + 1; j < Events.Count; j++)
                if (Events[j].Id == want.Id) { at = j; break; }
            if (at >= 0) Events.Move(at, i);
            else Events.Insert(i, want);
        }

        while (Events.Count > target.Count) Events.RemoveAt(Events.Count - 1);
    }

    /// <summary>标签格：设置所钉标签并持久化后重载。</summary>
    public void ApplyTagConfig(string tag)
    {
        GridTag = tag.Trim();
        SaveConfig();
        _ = LoadAsync();
    }

    private void SaveConfig()
    {
        var data = _storage.Load();
        var inst = WidgetStorage.GetOrAddInstance(data, _instanceId, _kind);
        inst.GridTag = GridTag;
        _storage.Save(data);
    }
}
