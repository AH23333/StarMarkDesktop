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

/// <summary>
/// 「今日 star 摘要」单卡的视图模型（⑱・片376·P-330 谱⑱头牌）。
/// 属性全是<b>现算的读出口</b>（构造那一刻不折字）：换语言由宿主整卡重贴（读取即重算），
/// 数据变化由装载路径整卡替换——这里不做逐字段通知。
/// </summary>
public sealed class DailyStarCardViewModel
{
    private readonly ForgottenStar _pick;

    internal DailyStarCardViewModel(ForgottenStar pick) => _pick = pick;

    public long Id => _pick.Item.Id;

    /// <summary>这一颗的 <c>last_opened_at</c> 原值（null＝从未打开）。证据行的分档判据。</summary>
    public long? LastOpenedAt => _pick.LastOpenedAt;

    public string Glyph => ItemCardPolicy.GlyphOf(_pick.Item.Type);

    /// <summary>标题走显示出口（空值当场念中性数键，✅P-199——与格族行同判据）。</summary>
    public string TitleText => ClipboardEntry.TitleDisplayOf(_pick.Item);

    public string SubtitleText => ClipboardEntry.SubtitleDisplayOf(_pick.Item);

    public bool HasSubtitle => SubtitleText.Length > 0;

    public string? Description => _pick.Item.Description;

    public bool HasDescription => !string.IsNullOrWhiteSpace(_pick.Item.Description);

    /// <summary>★ 星数（Grouped 千分位）。零/缺星给空串——那行整行收掉。</summary>
    public string StarsText => _pick.Item.StarsCount is long s && s > 0
        ? $"★ {NumberText.Grouped(s)}"
        : string.Empty;

    public bool HasStars => StarsText.Length > 0;

    /// <summary>
    /// 「被遗忘」的证据行：<b>从未打开过</b>单独立键（空值是值得单独说的那类事实，不是「0 分钟前」）；
    /// 打开过则给「上次打开 {相对时间}」——相对时间走 <see cref="DateTimeText.Relative"/>（四档：
    /// 刚刚／x 分钟前／x 小时前／x 天前），日期格式的唯一主人不变。
    /// 交的是 <see cref="LocMessage"/>（键＋实参），由宿主重贴（组件活得比一次换语言久，坑表 #276 那一族）。
    /// </summary>
    public LocMessage Evidence => _pick.LastOpenedAt is long at
        ? LocMessage.Of("widget.dailystar.lastOpenedAt",
            DateTimeText.Relative(at, DateTimeOffset.UtcNow, TimeZoneInfo.Local))
        : LocMessage.Of("widget.dailystar.neverOpened");

    /// <summary>打开那一按交给 <see cref="Helpers.ItemCardActions"/> 的完整条目（现查现分流＋埋点链内建）。</summary>
    public Item GetItem() => _pick.Item;

    /// <summary>
    /// 这张卡要不要整卡换掉：库字段（含 last_opened_at）全同＝零操作。<b>语言不在比</b>——
    /// 显示串是现算读出口，换语言由宿主重贴（这里换卡只会白白闪一次白）。
    /// </summary>
    internal bool Represents(ForgottenStar pick)
    {
        var a = _pick.Item;
        var b = pick.Item;
        return _pick.LastOpenedAt == pick.LastOpenedAt
            && a.Id == b.Id
            && a.Title == b.Title
            && a.Subtitle == b.Subtitle
            && (a.Description ?? string.Empty) == (b.Description ?? string.Empty)
            && a.StarsCount == b.StarsCount;
    }
}

/// <summary>
/// 「今日 star 摘要」组件 ViewModel（⑱・片376·P-330）：每天翻一颗被遗忘的 star。
/// <para>
/// <b>翻牌选法＝「第 N 天取第 N 颗」</b>：候选＝全库 star 按 forgotten 序（从未打开最前、
/// 最久未打开次之——见 <see cref="IItemRepository.GetForgottenStarsAsync"/>），
/// 取下标＝<c>本地日序号 % 候选数</c>。确定性轮转：每天沿遗忘序走一格，被打开过的自然沉底，
/// 下轮翻牌绕开它们——<b>不是</b>每天随机（RANDOM() 每查询洗牌失锚，P-325 裁决原文）。
/// </para>
/// <para>
/// <b>日锚</b>（<c>widgets.json</c> 的 <see cref="DailyStarPick"/>）：翻到的那颗当天钉住——
/// 当天内数据广播/打开埋点引发的重装载一律复用它（「每天翻一颗」＝当天不许翻第二颗），
/// 换天或行被删才重选。按实例存：两颗摘要组件各翻各的牌（Todos/Notes 同判据）。
/// </para>
/// <para>单卡最小差异：<see cref="Card"/> 里 0 或 1 张卡，同颗同证据零操作（防常驻组件闪白，#51 同判据）；
/// 换语言不换卡（显示串是现算读出口，宿主整卡重贴）。</para>
/// </summary>
public sealed class DailyStarWidgetViewModel
{
    private readonly IItemRepository? _repo;
    private readonly WidgetStorage _storage;
    private readonly string _instanceId;
    private readonly WidgetKind _kind;

    /// <summary>数据变更同步器：同步增删 star、删行、改内容后本组件自动重载（日锚内仍是那颗，证据行跟上）。</summary>
    private readonly DataChangeReloader _sync;

    /// <summary>加载闸门：广播与用户操作可能同时触发，串行化避免重复打库。</summary>
    private readonly SemaphoreSlim _loadGate = new(1, 1);

    /// <summary>上一次装载到的那份（含 last_opened_at 原值）。</summary>
    private ForgottenStar? _lastPick;

    /// <summary>今天翻到的这张卡（0＝空库/未装载）。同颗同证据时最小差异保持原对象。</summary>
    public ObservableCollection<DailyStarCardViewModel> Card { get; } = new();

    /// <summary>空库时该说什么。交 <see cref="LocMessage"/>（键＋实参），⛔ 成品字（批次 WI-67 片3）。</summary>
    public LocMessage EmptyState => LocMessage.Of("widget.dailystar.empty");

    public DailyStarWidgetViewModel(IItemRepository? repo, WidgetStorage storage, string instanceId, WidgetKind kind)
    {
        _repo = repo;
        _storage = storage;
        _instanceId = instanceId;
        _kind = kind;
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
            var candidates = await _repo.GetForgottenStarsAsync(CancellationToken.None);
            if (candidates.Count == 0)
            {
                ApplyPick(null);
                return;
            }

            // 本地日序号（DateOnly.DayNumber）：「每天」按墙上日算，与时区无关的稳定日键。
            var today = DateOnly.FromDateTime(DateTime.Now).DayNumber;

            // 日锚：今天翻过且那颗还在库里 → 复用（行被删＝FirstOrDefault 落 null → 重选）。
            ForgottenStar? pick = null;
            var inst = _storage.FindInstance(_instanceId);
            if (inst?.DailyStar is { } saved && saved.Day == today)
                pick = candidates.FirstOrDefault(c => c.Item.Id == saved.ItemId);

            if (pick is null)
            {
                // 第 N 天取第 N 颗：沿遗忘序确定性轮转（见类注释），选完钉日锚落盘。
                pick = candidates[today % candidates.Count];
                SavePick(today, pick.Item.Id);
            }

            ApplyPick(pick);
        }
        catch (Exception ex)
        {
            StarMark.Abstractions.StarLog.Error("加载今日 star 摘要失败", ex);
        }
        finally
        {
            _loadGate.Release();
        }
    }

    private void ApplyPick(ForgottenStar? pick)
    {
        _lastPick = pick;
        if (pick is null)
        {
            if (Card.Count > 0) Card.Clear();
            return;
        }
        // 同颗同证据（含 last_opened_at）：零操作——打开埋点刷新后证据变了才换卡。
        if (Card.Count == 1 && Card[0].Represents(pick)) return;
        Card.Clear();
        Card.Add(new DailyStarCardViewModel(pick));
    }

    /// <summary>把「今天翻到的是哪颗」钉进 widgets.json（日锚：当天内装载/广播一律复用）。</summary>
    private void SavePick(int day, long itemId)
    {
        var data = _storage.Load();
        var inst = WidgetStorage.GetOrAddInstance(data, _instanceId, _kind);
        inst.DailyStar = new DailyStarPick { Day = day, ItemId = itemId };
        _storage.Save(data);
    }
}
