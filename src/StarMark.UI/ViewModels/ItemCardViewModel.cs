#nullable enable
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using StarMark.Abstractions;
using StarMark.Abstractions.Clipboard;
using StarMark.Abstractions.I18n;
using StarMark.UI.Helpers;

namespace StarMark.UI.ViewModels;

/// <summary>
/// 单条结果卡片 ViewModel。对应浏览器扩展 ResultCard。
/// 在搜索、文件夹树、标签云、活动、隐藏等所有页面复用。
/// </summary>
public partial class ItemCardViewModel : ObservableObject
{
    private readonly Item _item;

    // ✅P-199：副标题那句「还没取词的话」构造时算一次（键＋实参，语言中立）——写进 getter
    // 就是每格都重解一遍 extra_json，历史页一次摆几百张（同 IsClipboardImageRow 的 remarks）。
    private readonly LocMessage? _subtitleMessage;

    /// <summary>首见快照的星数（片313·P-314 第六刀）：构造时解一次 extra_json（TryRead 对非星行
    /// 回 null→没有 tooltip，别的卡型零负担，口径同 Activity 那行）；<see cref="StarsFirstSeenTip"/>
    /// 的判据与句子在 <see cref="StarFirstSeen.DescribeDelta"/>——⛔ 在这里第二份。</summary>
    private readonly long? _firstSeenStars;

    /// <summary>license 显示串（㉛对比研究·P-328 第一刀）：构造时随首见快照同一次 TryRead 解出
    /// （取舍住 <see cref="GitHubStarMeta.LicenseDisplay"/>——⛔ 在这里第二份），绑定路径上
    /// 不再解 extra_json。空串＝没 license／非星行／坏 JSON，卡片那行整行收掉。</summary>
    private readonly string _licenseText;

    public long Id => _item.Id;

    /// <summary>标题格。✅P-199（他裁 (A)）：新写的行不再把「图片」兜底冻进 <c>items.title</c>；
    /// 空标题的图片行在这里<b>当场</b>念键（建贴那一刻的语言）。判据用构造时算好的
    /// <see cref="IsClipboardImageRow"/>，⛔ 为这一格再调显示出口解一遍 <c>extra_json</c>。</summary>
    public string Title => !string.IsNullOrEmpty(_item.Title) ? _item.Title
        : IsClipboardImageRow ? Locale.T("clip.title.image")
        : _item.Title;

    /// <summary>副标题格。✅P-199：库存非空照原文（含旧形状行，⛔ 迁移）；空＋剪贴板行＝
    /// <see cref="_subtitleMessage"/> 那颗 LocMessage 在这一格被念出来那一刻取词。
    /// 口径同 <see cref="StarLabel"/>：卡片住在绑定行里，换语言不追改，但念的是当下语言。</summary>
    public string Subtitle => _subtitleMessage?.Render() ?? string.Empty;
    public string Uri => _item.Uri;

    /// <summary>
    /// 卡片 tooltip 上那一条：<b>给人看的路径</b>（库里存的是 percent 编码的历史行时，别把
    /// <c>file:///D:/Visual%20Studio%20Code/…</c> 原样印出来——批次 VR，用户原话「文件路径中的空格会被展示为%20」）。
    /// <para>只有 <c>file://</c> 且两格里"解码那格在盘上、原样那格不在"时才换；其余一律原文。
    /// ⚠ 它<b>只用于显示</b>——复制地址、打开、去重键都仍用 <see cref="Uri"/> 原文，
    /// 否则会把"库里存的那一串"偷偷改掉（那是 <c>source_id</c> 与往返契约的口径）。</para>
    /// </summary>
    public string UriForDisplay => StarMark.Abstractions.LocalFileIdentity.DisplayPath(
        Uri, StarMark.UI.Helpers.LauncherEx.ExistsOnDisk);
    public string? Description => _item.Description;
    public long? StarsCount => _item.StarsCount;

    /// <summary>
    /// 预览弹窗的去重键（单源）。Everything 本地文件结果是不入库的虚拟条目（一律 <see cref="Id"/>＝0），
    /// 只按 Id 组键会让「预览 A 后预览 B」被当成重复请求——B 的窗口不出现，只把 A 置顶，故退到 Uri。
    /// <para>静态入口（片212·P-48）：搜索页对账「旧卡片 vs 新条目」时还没建卡片，也要按同一把尺取键；
    /// 两处各写一份尺（实例一份、对账一份）就会分岔——虚拟行的退路改了、一边没跟上，复用就会认错行。</para>
    /// </summary>
    public static string PreviewDedupeKeyOf(Item item)
        => item.Id > 0 ? $"preview:{item.Id}" : $"preview:uri:{item.Uri}";

    public string PreviewDedupeKey => PreviewDedupeKeyOf(_item);

    /// <summary>
    /// 把这张卡片的条目换成 <paramref name="other"/>，屏幕上会不会变样（片212·P-48）：
    /// 搜索页整跑按「键同＋这句为真」复用旧卡片（只换高亮词），否则那一张换新。
    /// <para>只比<b>会上屏</b>的字段：SearchText（FTS 专用）、CreatedAt／SyncedAt（不显示）不参与——
    /// 屏幕外的字段也算进"内容变了"就会把没变的卡片也整颗换掉，进场动画重放＝本刀要消的那颗病。
    /// 反过来屏幕上有的（标签、笔记、置顶/隐藏位）一颗都不能少：少一颗就是
    /// 「编辑了标题、屏上还是旧标题」的陈旧档。</para>
    /// </summary>
    public bool SameDisplayContent(Item other)
        => _item.Type == other.Type
           && string.Equals(_item.Source, other.Source, StringComparison.Ordinal)
           && string.Equals(_item.SourceId, other.SourceId, StringComparison.Ordinal)
           && string.Equals(_item.Title, other.Title, StringComparison.Ordinal)
           && string.Equals(_item.Subtitle, other.Subtitle, StringComparison.Ordinal)
           && string.Equals(_item.Uri, other.Uri, StringComparison.Ordinal)
           && string.Equals(_item.Description, other.Description, StringComparison.Ordinal)
           && string.Equals(_item.Notes, other.Notes, StringComparison.Ordinal)
           && string.Equals(_item.ExtraJson, other.ExtraJson, StringComparison.Ordinal)
           && _item.StarsCount == other.StarsCount
           && _item.FileSize == other.FileSize
           && _item.UpdatedAt == other.UpdatedAt
           && _item.Hidden == other.Hidden
           && _item.Pinned == other.Pinned
           && _item.Stale == other.Stale
           && _item.Health == other.Health
           && _item.AutoTagged == other.AutoTagged
           && string.Equals(_item.Lifecycle, other.Lifecycle, StringComparison.Ordinal)
           && TagsMatch(_item.Tags, other.Tags);

    /// <summary>标签逐颗序敏感比较（<see cref="SameDisplayContent"/> 的那一格）。</summary>
    private static bool TagsMatch(List<string> left, List<string> right)
    {
        if (left.Count != right.Count) return false;
        for (var i = 0; i < left.Count; i++)
            if (!string.Equals(left[i], right[i], StringComparison.Ordinal)) return false;
        return true;
    }

    [ObservableProperty] private bool _isHidden;
    [ObservableProperty] private bool _isPinned;

    /// <summary>键盘导航时的选中高亮（搜索结果 ↑↓ 选择）。</summary>
    [ObservableProperty] private bool _isKeyboardSelected;

    /// <summary>
    /// 启动器（快捷启动格自定义入口）模式。为 true 时卡片代表一个没有主库 Item 的
    /// 合成条目，必须隐藏「隐藏 / 置顶 / 编辑笔记 / 编辑标签 / 发送到桌面」等会误写主库的操作。
    /// </summary>
    [ObservableProperty] private bool _isLauncherMode;

    /// <summary>
    /// 搜索关键词。设置后 <see cref="TitleSegments"/> / <see cref="SubtitleSegments"/>
    /// 会按命中位置切分，供卡片做字段高亮。留空表示不高亮（浏览态卡片）。
    /// </summary>
    [ObservableProperty] private string _highlightQuery = string.Empty;
    partial void OnHighlightQueryChanged(string value)
    {
        OnPropertyChanged(nameof(TitleSegments));
        OnPropertyChanged(nameof(SubtitleSegments));
    }

    public IReadOnlyList<Core.Text.TextSegment> TitleSegments => Core.Text.Highlighter.Split(Title, HighlightQuery);
    public IReadOnlyList<Core.Text.TextSegment> SubtitleSegments => Core.Text.Highlighter.Split(Subtitle, HighlightQuery);
    public string? Notes => _item.Notes;
    public IReadOnlyList<string> Tags => _item.Tags;
    public ItemType Type => _item.Type;
    public string Source => _item.Source;
    public long UpdatedAt => _item.UpdatedAt;

    /// <summary>
    /// 「加入研究队列」的判据（片303·P-312）：只有<b>真入库</b>的 GitHub star 行给这个入口——
    /// 虚拟行（热榜候选 Id=0）与启动器模式不写主库，入队会把没落库的候选当 star 研究一遍。
    /// </summary>
    public bool CanEnqueueResearch => Id > 0 && Type == ItemType.GitHubStar && !IsLauncherMode;

    /// <summary>
    /// 「issue 收藏」的判据（片318·P-317 第二刀）：只有<b>真入库</b>的 GitHub star 行给这个入口——
    /// 收藏挂在主库行上（issue_bookmarks.item_id），虚拟行（热榜候选 Id=0）与启动器模式没有行可挂
    /// （同 <see cref="CanEnqueueResearch"/> 族的镜像判据）。
    /// </summary>
    public bool CanBookmarkIssues => Id > 0 && Type == ItemType.GitHubStar && !IsLauncherMode;

    /// <summary>
    /// 「加入对比研究」的判据（片374·P-328 第二刀）：只有<b>真入库</b>的 GitHub star 行给这个入口——
    /// 对比面的腿（语言/活跃度/license/星数）全读主库行，虚拟行（热榜候选 Id=0）与启动器模式没有行可读
    /// （同 <see cref="CanEnqueueResearch"/> 族的镜像判据）。
    /// </summary>
    public bool CanCompare => Id > 0 && Type == ItemType.GitHubStar && !IsLauncherMode;

    /// <summary>
    /// 「版本笔记」的判据（片375·P-329 ㉙「版本锚定笔记」）：只有<b>真入库</b>的 GitHub star 行给这个
    /// 入口——笔记挂在主库行上（release_notes.item_id），虚拟行（热榜候选 Id=0）与启动器模式没有
    /// 行可挂（同 <see cref="CanEnqueueResearch"/> 族的镜像判据）。
    /// </summary>
    public bool CanVersionNotes => Id > 0 && Type == ItemType.GitHubStar && !IsLauncherMode;

    /// <summary>
    /// 「离线快照」的判据（片381·P-335 ㉖「离线快照资料馆」）：只有<b>真入库</b>的 GitHub star 行
    /// 给这个入口——快照按条目 id 落档（ReadmeArchive.PathFor(Id)），虚拟行（热榜候选 Id=0）与
    /// 启动器模式没有行可落档（同 <see cref="CanEnqueueResearch"/> 族的镜像判据）。
    /// </summary>
    public bool CanReadmeSnapshot => Id > 0 && Type == ItemType.GitHubStar && !IsLauncherMode;

    /// <summary>
    /// 「摘抄」的判据（片384·P-336 ㉗「摘抄关联」）：<b>所有真入库行</b>给这个入口——摘抄挂
    /// 主库行（item_excerpts.item_id），不限 star（书签/文件同样值得挂摘抄：研究时复制的
    /// 关键片段，研究对象不只是 repo——谱丑㉗原文）；虚拟行（热榜候选 Id=0）与启动器模式
    /// 没有行可挂（同 <see cref="CanEnqueueResearch"/> 族的镜像判据，但放宽了类型那段）。
    /// </summary>
    public bool CanExcerpts => Id > 0 && !IsLauncherMode;

    /// <summary>
    /// 「AI 摘要」的判据（片385·P-337 ㉜）：<b>所有真入库行</b>给这个入口——总结问的是
    /// 「这颗条目是干嘛的」，不限 star（书签/文件的「这干嘛的」同样问得通；谱丑㉜的
    /// 「这项目干嘛的」是最高频场景但不是唯一场景）；虚拟行（热榜候选 Id=0）与启动器
    /// 模式没有行可读（同 <see cref="CanExcerpts"/> 族的镜像判据）。未配 AI 照常给入口：
    /// 点开是「还没配好」的回执，不是把菜单项藏掉。
    /// </summary>
    public bool CanAiSummary => Id > 0 && !IsLauncherMode;

    /// <summary>
    /// 「画板」的判据（片397·P-336 ㉗「画板联动」）：<b>所有真入库行</b>给这个入口——挂联
    /// 挂主库行（item_boards.item_id），不限 star（书签/文件研究时画的板同样有处可挂；
    /// 板自己的那颗 items 行由 BoardSceneIndex 那条路负责，这里只管归属导航）；虚拟行
    /// （热榜候选 Id=0）与启动器模式没有行可挂（同 <see cref="CanExcerpts"/> 族的镜像判据）。
    /// </summary>
    public bool CanBoards => Id > 0 && !IsLauncherMode;

    public string HideMenuText => IsHidden ? Locale.T("card.hide.show") : Locale.T("card.hide.hide");
    public string PinMenuText => IsPinned ? Locale.T("card.pin.unpin") : Locale.T("card.pin.pin");

    /// <summary>
    /// 「打开」这一项对该条目到底做什么。剪贴板历史条目没有可启动的目标，
    /// 它的"打开"＝把正文再复制回剪贴板；文案若仍写"打开"，用户点之前无从知道会发生什么。
    /// <para>那颗动作的<b>身份</b>（批次 WI-61d·P-185）：键的选择只此一处——条目卡右键、贴图条右键与
    /// 两颗对话框（"打开"／"复制到剪贴板"）都从这一颗出。⛔ 把选好的<b>字</b>交出去：那样语言就被定死在
    /// 算出它那一刻（坑表 #276／#423 那一族），换语言时弹窗与菜单各留一门语言。</para>
    /// </summary>
    public LocMessage OpenMenuMessage =>
        LocMessage.Of(ClipboardPolicy.OpensAsCopy(Type, Uri) ? "card.open.asCopy" : "card.open.open");

    /// <summary>同一颗句子的<b>成品字</b>薄包装，只喂给"当下就要一个字串"的消费者（XAML 绑定与菜单行的 Text）。
    /// 它⛔ 第二份措辞出处——字由上面那颗键现取。</summary>
    public string OpenMenuText => OpenMenuMessage.Render();

    /// <summary>同上：对没有链接的条目，这一项复制的是正文而不是"链接/路径"。</summary>
    public string CopyMenuText => ClipboardPolicy.OpensAsCopy(Type, Uri) ? Locale.T("card.copy.content") : Locale.T("card.copy.link");

    partial void OnIsHiddenChanged(bool value) => OnPropertyChanged(nameof(HideMenuText));
    partial void OnIsPinnedChanged(bool value) => OnPropertyChanged(nameof(PinMenuText));

    /// <summary>是否可“打开所在位置”（仅本地文件条目）。</summary>
    public bool HasOpenLocation
        => Type == ItemType.File && Uri.StartsWith("file://", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 是否给「复制图片」（位图数据进剪贴板，与那颗"复制链接/路径"是两件事）。
    /// 判据全在 <see cref="ItemCardPolicy.CanCopyAsImage"/>，菜单两处读同一个属性——
    /// 分处各判一次就会出现"组件行右键有、主窗卡片没有"。
    /// </summary>
    public bool CanCopyAsImage => ItemCardPolicy.CanCopyAsImage(Uri);

    /// <summary>
    /// 「贴到桌面」这一项点不点得动。<b>可见性与可点性是两件事</b>：前者问"这类行有没有这个动作"
    /// （只认 <see cref="CanCopyAsImage"/>，不在这里第二判一次"什么算图片行"），后者多问一句
    /// "这一张的像素还拿得到吗"。
    /// <para>为什么这一句能白拿：<see cref="ClipboardImageMissing"/> 是构造卡片时算好的一个位
    /// （对账标记，或那次为缩略图做的 stat 顺带答出来的），不新增一次盘查——菜单构建是每行一次的批处理，
    /// 这条纪律就是这么保住的。</para>
    /// </summary>
    public bool CanPinAsImage => CanCopyAsImage && !ClipboardImageMissing;

    /// <summary>
    /// 灰项自己在标题上说原因（全程序口径）：置灰而不解释，用户只看到一个永远点不动的菜单项，
    /// 分不清是"这个功能坏了"还是"这一条本来就不行"。
    /// <para>动作名「贴到桌面」归本类（菜单项的名字只有一个主人），原因那半句归政策层——
    /// 抄一份「这张图的文件已不在本机」就会与状态行、卡片那一格各说各话（批次 SI）。</para>
    /// </summary>
    public string PinImageMenuText => CanPinAsImage
        ? Locale.T("card.pinImage.ok")
        : Locale.Fmt("card.pinImage.missing", ClipboardPolicy.MissingFileClause);   // WI-2y：骨架按各语言句法排；「灰项自己在标题上说原因」口径不变

    /// <summary>
    /// 是否可"发送到桌面 · 快捷启动"。快捷启动存的是<b>可启动的 URI</b>，没有 URI 的条目
    /// （剪贴板正文、无链接的待办/随记）发过去只会是一条永远打不开的空入口，故不提供该动作。
    /// 启动器行与热榜候选同样排除（判据在 <see cref="ItemCardPolicy.CanSendToLauncher"/>）：
    /// 前者本来就在快捷启动里，后者会把"顺手一发"变成长期入口。
    /// </summary>
    public bool CanSendToWidget
        => ItemCardPolicy.CanSendToLauncher(IsLauncherMode, IsTrendingRepo, !string.IsNullOrWhiteSpace(Uri), IsRssCandidate);

    /// <summary>
    /// 是否提供"删除这一条"（<b>永久移除</b>，与「隐藏」相对）。真值表在 <see cref="ItemCardPolicy.CanDeletePermanently"/>，
    /// 这里只回答"这一行是什么"：内置剪贴板历史（正文可再复制，删了不心疼）＋ <b>本机文件条目</b>（批次 VQ 新加的一族）。
    /// <para>书签 / Star 仍不给，理由一条没变：要么被下次同步原样拉回来（＝看着无效的动作）、
    /// 要么连不可重建的用户状态一起丢（＝危险），那两类的正确动作是「隐藏」。
    /// 而文件行今天<b>已经不会被拉回来了</b>——那台生产者（「索引进库」的全量索引）与本批一起拆掉了，
    /// 这条前提写在 <see cref="ItemCardPolicy"/> 的注释里，也有闸门盯着。</para>
    /// <para>判据必须含 source：<b>Ditto 派条目类型也是 <see cref="ItemType.Clipboard"/></b>，
    /// 但那是外部程序的库，我们从这里删既越界也删不掉（仓储的 WHERE 限定了 source），
    /// 菜单上就会多出一个只会报"记录已经不在"的死项。"能删"与"删得掉"必须是同一个判据。</para>
    /// </summary>
    public bool CanDeletePermanently
        => ItemCardPolicy.CanDeletePermanently(Source, Type, IsLauncherMode, ClipboardPolicy.IsBuiltinEntry(Source, Type));

    /// <summary>
    /// 那颗删除项的文字。<b>动作名归本类</b>（口径同 <see cref="PinImageMenuText"/>：菜单项的名字只有一个主人），
    /// 而"能不能出现"归上一条判据——两者分开才不会出现"文案写着删历史、点的却是文件行"。
    /// </summary>
    public string DeleteMenuText => Type == ItemType.File ? Locale.T("card.delete.fileRow") : Locale.T("card.delete.history");

    /// <summary>
    /// 这一行是不是 GitHub 热榜候选（外部数据、<b>不入库</b>）。判据收在 <see cref="ItemCardPolicy"/>：
    /// 它决定"哪些动作连出现都不该出现"——置顶/隐藏/笔记/标签对 Id=0 的候选会经按需登记把它写进 items。
    /// </summary>
    public bool IsTrendingRepo => ItemCardPolicy.IsTrendingRepo(Source);

    /// <summary>这一行是不是 RSS 源里的候选（外部数据、<b>不入库</b>）。与热榜同族，但动作集不同：
    /// 没有远端可 Star，也没有"预览"（要先抓正文），多一个"收藏到文件夹"。</summary>
    public bool IsRssCandidate => ItemCardPolicy.IsRssCandidate(Source);

    /// <summary>是否显示"库管理"类动作（置顶 / 隐藏 / 笔记 / 标签 / 发送到桌面）——单一判据，取代逐处写条件。</summary>
    public bool ShowsLibraryActions => ItemCardPolicy.ShowsLibraryActions(IsLauncherMode, IsTrendingRepo, IsRssCandidate);

    /// <summary>是否给「预览」：RSS 候选不给（用户裁决：点条目直接跳文章，网页正文解析暂不做）；
    /// 热榜候选也不给（只有仓库主页，预览等于再开一次浏览器）。两枚旗分开交政策层，不在宿主里合并。
    /// 菜单项与操作栏按钮<b>读同一个属性</b>，两处各判一次就会出现"菜单里没有、按钮上却有"。</summary>
    public bool ShowsPreview => ItemCardPolicy.ShowsPreview(IsRssCandidate, IsTrendingRepo);

    /// <summary>是否给「收藏」（热榜与 RSS 两类候选共用这一个动作位，文案按种类分流）。</summary>
    public bool ShowsCollect => ItemCardPolicy.ShowsCollect(IsTrendingRepo, IsRssCandidate);

    partial void OnIsLauncherModeChanged(bool value) => OnPropertyChanged(nameof(ShowsLibraryActions));

    // ===== 热榜行的两个状态位（由宿主在加载与每次操作后回填；非热榜行永远为 false） =====

    private bool _isStarred;
    private bool _isCollected;
    private bool _hasToken = true;

    /// <summary>回填热榜状态。<paramref name="hasToken"/> 只影响提示文案——没 Token 时按钮照点，点了会说为什么要配。</summary>
    public void SetTrendingState(bool starred, bool collected, bool hasToken)
    {
        _isStarred = starred;
        _isCollected = collected;
        _hasToken = hasToken;
        foreach (var name in new[] { nameof(IsStarred), nameof(StarGlyph), nameof(StarLabel), nameof(StarTip),
                                     nameof(IsCollected), nameof(CollectLabel), nameof(CollectTip) })
            OnPropertyChanged(name);
    }

    public bool IsStarred => _isStarred;
    public bool IsCollected => _isCollected;
    public string StarGlyph => ItemCardPolicy.StarGlyph(_isStarred);

    /// <summary>那四颗按钮字：<b>措辞只住表里</b>，这里交出的是「键＋实参」，字由 getter 现取（批次 WI-67 片4）。
    /// <para>与上面 <see cref="OpenMenuText"/> 同一口径：卡片住在绑定行里，换语言那一刻⛔ 回来重念这一格
    /// （<c>SettingsPage.I18n.cs</c> 卷首那句"已铺出的树不追改，重进页现取"），但<b>念的是当前语言</b>——
    /// 本批之前这几句是 Abstractions 里写死的中文，英文界面上就是屏幕上的一行汉字（发起人逐行报障那两颗）。</para></summary>
    public string StarLabel => ItemCardPolicy.StarLabel(_isStarred).Render();

    public string StarTip => ItemCardPolicy.StarTip(_isStarred, _hasToken).Render();

    public string CollectLabel => ItemCardPolicy.CollectLabelFor(IsRssCandidate, _isCollected).Render();

    public string CollectTip => ItemCardPolicy.CollectTipFor(IsRssCandidate, _isCollected, RssFolderPath).Render();

    /// <summary>RSS 候选收藏后的落点（根按当前语言念表，源名一级是数据）。<b>取自这一行自带的 ExtraJson</b>，
    /// 不另算一遍：提示里说的文件夹与真正写进去的文件夹必须是同一个来源，否则 tooltip 会指一个不存在的路径。
    /// 显示侧统一走 <see cref="FolderPathUtil.DisplayName"/>（✅P-210）：身份留在库里，念出来的是当前语言的话。</summary>
    public string RssFolderPath
        => string.Join(" / ", FolderPathUtil.BookmarkSegments(_item).Select(FolderPathUtil.DisplayName));

    /// <summary>收藏态回填（两类候选共用这一个状态位；RSS 那边只会由未收过成"已收藏"，不会反向）。</summary>
    public void SetCollected(bool collected)
    {
        if (_isCollected == collected) return;
        _isCollected = collected;
        OnPropertyChanged(nameof(IsCollected));
        OnPropertyChanged(nameof(CollectLabel));
        OnPropertyChanged(nameof(CollectTip));
    }

    /// <summary>热榜行右键：Star / 取消 Star。</summary>
    public event Action<ItemCardViewModel>? StarRequested;

    /// <summary>热榜行右键：收进收藏 / 移出收藏。</summary>
    public event Action<ItemCardViewModel>? CollectRequested;

    /// <summary>由右键菜单工厂（组件里的紧凑行）转发动作；卡片自身的事件走 XAML 事件线。</summary>
    public void RaiseStarRequested() => StarRequested?.Invoke(this);

    public void RaiseCollectRequested() => CollectRequested?.Invoke(this);

    public string SourceIcon => ItemCardPolicy.GlyphOf(Type);

    // ────────── 失联行（片215·P-5B）──────────

    /// <summary>这条在源头（书签/Star 的来源清单）里已经不在了。卡片整卡压暗照常显示——
    /// 删由用户在设置页那一键决定，这里只说清「你看到的这条是个背影」。</summary>
    public bool IsStale => _item.Stale;

    /// <summary>失联卡的 tooltip：<b>只有失联时才有话</b>（null＝不给 tooltip，别让每张正常卡
    /// 都背一句与它无关的解释）。句子住在表里，这一格被念到才取词。</summary>
    public string? StaleTip => IsStale
        ? Locale.T(Health switch
        {
            // 探针确证的失联（片298·P-309 第二刀）：说成因，不再拿「可能已被删除」含糊——
            // 已知是取消星/已删除，还念「可能」就是在浪费用户的一次悬停。
            StarHealth.Unstarred => "card.tip.staleUnstarred",
            StarHealth.Dead => "card.tip.staleDead",
            _ => "card.tip.stale",
        })
        : null;

    // ────────── 巡检分型徽标（片298·P-309 第二刀：界面出面）──────────

    /// <summary>当前落库分型（<see cref="StarHealth.Unknown"/>＝未分型）。读自 <c>items.health</c>——
    /// 巡检器随同步/启动自跑落库，卡片这里只读不判（判据在 <see cref="StarHealthPolicy"/>，写入在巡检器）。</summary>
    public StarHealth Health => _item.Health;

    /// <summary>徽标只给「说得出事」的三档：已归档/已取消星/已删除。Alive/Unknown 不出——
    /// 正常卡一枚徽标都不背，几百张的列表里那才是常态。</summary>
    public bool HasHealthBadge
        => Health is StarHealth.Archived or StarHealth.Unstarred or StarHealth.Dead;

    /// <summary>徽标字（键随分型现取——卡片住在绑定行里，念的是当下语言，口径同 <see cref="StaleTip"/>）。</summary>
    public string HealthBadgeText => Health switch
    {
        StarHealth.Archived => Locale.T("card.health.archived"),
        StarHealth.Unstarred => Locale.T("card.health.unstarred"),
        StarHealth.Dead => Locale.T("card.health.dead"),
        _ => string.Empty,
    };

    /// <summary>徽标 tooltip：<b>只有归档档给</b>——归档卡不失联、整卡没有 tooltip，这一句是它唯一的解释；
    /// 失联两档（已取消星/已删除）的整卡 tooltip（<see cref="StaleTip"/>）已把成因说清，
    /// 徽标上再来一份就是同一句话的两个出处。null＝不给，悬停自然落到整卡那颗上。</summary>
    public string? HealthBadgeTip
        => Health == StarHealth.Archived ? Locale.T("card.tip.healthArchived") : null;

    // ────────── 活跃度画像小签（片309·P-314 第二刀：界面出面）──────────

    /// <summary>这一行的活跃度分档。构造时算一次（口径同 <see cref="IsClipboardImageRow"/>：画像判据要解
    /// <c>extra_json</c>，写成表达式属性就是让每张卡在绑定路径上反复付反序列化的钱）；分型与阈值
    /// ⛔ 在这里第二份——唯一出处是 <see cref="RepoActivityProfile"/>（画像现算不落库・读数要鲜）。</summary>
    public RepoActivity Activity { get; }

    /// <summary>小签只给「值得说」的两档：<see cref="RepoActivity.Zombie"/>（star 后零提交——收藏那一刻
    /// 它就已经是这个样子）与 <see cref="RepoActivity.Dormant"/>（一年没提交）。活跃/放缓是几百张列表里
    /// 的常态，全员挂签＝噪音（正常卡零徽标，口径同巡检徽标）；<see cref="RepoActivity.Archived"/> 不出——
    /// 归档那句话由巡检徽标（<see cref="HealthBadgeText"/>）说，同一句话不出两个出处。</summary>
    public bool HasActivityBadge
        => Activity is RepoActivity.Zombie or RepoActivity.Dormant;

    /// <summary>小签字（片310 起走 <see cref="ActivityNames.NameOf"/>：档名词的唯一主人——健康度报告的
    /// 活跃度直方图念的是同一批词，两处各立一颗键就会各改各的）。口径同 <see cref="HealthBadgeText"/>：
    /// 卡片住在绑定行里，念的是当下语言。</summary>
    public string ActivityBadgeText
        => HasActivityBadge ? ActivityNames.NameOf(Activity).Render() : string.Empty;

    /// <summary>小签 tooltip：<b>两档都给</b>（与巡检徽标不同——那两档失联签有整卡 tooltip 承接成因，
    /// 这里没有：这一枚就是它唯一的解释）。null＝不给。</summary>
    public string? ActivityBadgeTip => Activity switch
    {
        RepoActivity.Zombie => Locale.T("card.tip.activityZombie"),
        RepoActivity.Dormant => Locale.T("card.tip.activityDormant"),
        _ => null,
    };

    // ────────── 打标来源徽标（片357·P-311 第五刀：界面出面）──────────

    /// <summary>标签还是自动打标引擎放的那套（<c>items.auto_tagged</c>，v15）——条目卡那枚
    /// 「自动」徽标的唯一判据。判据位由引擎写路径（<c>ApplyAutoTagsAsync</c>）置 1（与标签同事务）、
    /// 一切手动标签写路径（编辑器/chip/批量摘）清 0（「动过一次就以用户为准」），卡片这里只读不判；
    /// AI 确认与规则命中都走清 0 的路径＝无徽标（用户点过头/用户配的规则都算「用户的主」）。</summary>
    public bool HasAutoTagBadge => _item.AutoTagged && _item.Tags.Count > 0;

    /// <summary>徽标字（口径同 <see cref="HealthBadgeText"/>：卡片住在绑定行里，念的是当下语言）。</summary>
    public string AutoTagBadgeText => HasAutoTagBadge ? Locale.T("card.badge.autoTag") : string.Empty;

    /// <summary>徽标 tooltip：整卡没有别的 tooltip 承接，这一枚就是「自动」二字的唯一解释
    /// （口径同 <see cref="ActivityBadgeTip"/>）。null＝不给。</summary>
    public string? AutoTagBadgeTip => HasAutoTagBadge ? Locale.T("card.tip.autoTag") : null;

    // ────────── 生命周期徽标（片371·P-327 ㉚：界面出面）──────────

    /// <summary>徽标只给「标过」的行：<c>items.lifecycle</c>（v17）非空即显——四值白名单见
    /// <see cref="LifecycleState"/>，NULL＝未设＝「全新」缺省不出（正常卡零徽标，口径同巡检徽标）。
    /// 标注是用户自己标的，徽标字就是档名词，不需要悬停再解释一遍。</summary>
    public bool HasLifecycleBadge => _item.Lifecycle is not null;

    /// <summary>徽标字（档名词唯一主人在词表的 lifecycle.studied/using/archived/dropped 四键——
    /// 菜单项与这枚徽标念同一批词，两处各立键就会各改各的）。口径同 <see cref="HealthBadgeText"/>：
    /// 卡片住在绑定行里，念的是当下语言。</summary>
    public string LifecycleBadgeText => _item.Lifecycle switch
    {
        LifecycleState.Studied => Locale.T("lifecycle.studied"),
        LifecycleState.Using => Locale.T("lifecycle.using"),
        LifecycleState.Archived => Locale.T("lifecycle.archived"),
        LifecycleState.Dropped => Locale.T("lifecycle.dropped"),
        _ => string.Empty,
    };

    /// <summary>更新时间（热榜候选不显示：它们没有"本机更新时间"，缺省 0 会印成 1970-01-01）。</summary>
    public string RelativeTime => ItemCardPolicy.ShowsTimeAndStarsLines(IsTrendingRepo, IsRssCandidate)
        ? RelativeTimeHelper.Format(UpdatedAt) : string.Empty;

    /// <summary>
    /// 本地文件的体积读数（Everything 已按 size 请求字段）。仅 File 类型且拿到体积时才非空——
    /// 0 字节文件也应当显示「0 B」而不是留白，故判定用 has-value 而非大小。
    /// </summary>
    public string SizeText => Type == ItemType.File && _item.FileSize is long b
        ? StarMark.Abstractions.FileSizeText.Human(b)
        : string.Empty;

    public bool HasSizeText => SizeText.Length > 0;

    // ────────── 剪贴板图片行（ClipIMG-2a）──────────

    /// <summary>
    /// 这一行是不是剪贴板图片。<b>判据只有一份</b>（<see cref="ClipboardEntry.IsImageOf"/>，
    /// 与仓储层轮转分桶用的是同一句）——卡片自己再认一遍"有没有 clipFile"就会分出两种"什么算图片行"。
    /// </summary>
    /// <remarks>图片那三条判据都在构造时算一次：每条都要解一遍 <c>extra_json</c>，写成表达式属性
    /// 就是让一张卡片付两三次反序列化，而历史页一次要摆几百张。</remarks>
    public bool IsClipboardImageRow { get; }

    /// <summary>
    /// 列表上那一张小图。<b>优先缩略图</b>（§3-Q5：4K 主图按行解码会把滚动的代价压到 UI 线程上），
    /// 缩略图缺了才回退主图，并用 <c>DecodePixelWidth</c> 把解码尺寸钉在 Core 那个长边上——
    /// 回退是为了"看得见"，钉尺寸是为了回退时仍然便宜。文件缺失（对账标的）一律不给图。
    /// </summary>
    public BitmapImage? ClipboardThumb { get; }

    /// <summary>有图可显（决定卡片左侧那块小图占位出不出现）。</summary>
    public bool HasClipboardThumb => ClipboardThumb is not null;

    /// <summary>
    /// 图<b>真的</b>不在了（对账打上的标记，或文件被用户手删）。这一格必须说出来：
    /// 空着不解释，看起来像程序坏了，而不是"文件没了但条目还在"。
    /// </summary>
    public bool ClipboardImageMissing { get; }

    /// <summary>
    /// 那一格说的话。<b>不写在 XAML 里</b>：同一句事实今天还要在状态行与灰项标题上说一遍，
    /// 写死在页面上它就只属于这一格，改了这里别处照旧（句子本体在 <see cref="ClipboardPolicy"/>）。
    /// </summary>
    public string ClipboardImageMissingText => ClipboardPolicy.DescribeMissingImageBanner().Render();

    /// <summary>
    /// 取这一行的缩略图源。<paramref name="flaggedMissing"/>＝对账打上的"文件缺失"标记；
    /// 返回值第二项＝<b>这一刻 stat 出来两张文件都不在</b>（用户刚手删，还没到下次对账）。
    /// 两种都得报，但成因不能混：extra 读不出名字时<b>不许</b>冒充"文件没了"。
    /// </summary>
    private (BitmapImage? Thumb, bool FileAbsent) BuildClipboardThumb(bool flaggedMissing)
    {
        if (!IsClipboardImageRow || flaggedMissing) return (null, false);
        var meta = ClipboardEntry.ImageOf(_item);
        if (meta is null) return (null, false);
        // 优先缩略图；缺了才回退主图——回退也必须 stat，否则给一个指不到文件的 UriSource，
        // 症状是"那一格永远空白且不解释"（解码失败不抛到我们能看见的地方）。
        var thumb = ClipAssets.FullPathOf(meta.Value.ThumbName);
        var main = ClipAssets.FullPathOf(meta.Value.MainName);
        var source = thumb is not null && System.IO.File.Exists(thumb) ? thumb
                   : main is not null && System.IO.File.Exists(main) ? main : null;
        if (source is null) return (null, true);
        try
        {
            // DecodePixelWidth 在这条回退路上才真正值钱：主图常是 4K PNG，按原尺寸解码一张
            // 就是几十 MB，而历史页一次摆几百张。
            return (new BitmapImage
            {
                DecodePixelWidth = ClipAssets.ThumbnailMaxEdge,
                UriSource = new Uri(source),
            }, false);
        }
        catch (Exception ex)
        {
            StarLog.Warn($"剪贴板缩略图没法显示（{Title}）：{ex.Message}");
            return (null, false);
        }
    }

    public bool HasSubtitle => !string.IsNullOrEmpty(Subtitle);
    public bool HasDescription => !string.IsNullOrEmpty(Description);
    public bool HasNotes => !string.IsNullOrEmpty(Notes);
    /// <summary>独立星数行（热榜候选的星数已在副标题里与语言、本期新增一并给出，不再重复一行）。</summary>
    public bool HasStars => ItemCardPolicy.ShowsTimeAndStarsLines(IsTrendingRepo, IsRssCandidate) && StarsCount is long s && s > 0;
    public string StarsText => HasStars && StarsCount is long s ? $"★ {NumberText.Grouped(s)}" : string.Empty;

    /// <summary>license 行的显隐门（㉛对比研究·P-328 第一刀）：构造时算好的显示串非空才显示——
    /// 没 license／非星行／坏 JSON 整行收掉，口径同 <see cref="HasStars"/>（构造算好，绑定不重解）。</summary>
    public bool HasLicense => _licenseText.Length > 0;

    /// <summary>license 行的显示串（㉛对比研究·P-328 第一刀）：SPDX 标识原文（MIT/Apache-2.0），
    /// 串本身不加词不翻译——标识是法定名词，词表里没有它的位置。</summary>
    public string LicenseText => _licenseText;

    /// <summary>星数行的首见对比 tooltip（片313·P-314 第六刀）：<see cref="StarFirstSeen.DescribeDelta"/>
    /// 判据的唯一消费者——Δ≠0 才有话（Δ=0 时星数行本身就是全部事实），缺快照/缺现值回 null＝不给。
    /// 口径同 <see cref="ActivityBadgeText"/>：卡片住在绑定行里，念的是当下语言。</summary>
    public string? StarsFirstSeenTip
        => StarFirstSeen.DescribeDelta(_firstSeenStars, _item.StarsCount)?.Render();

    public Windows.UI.Color TagColor(string tag) => TagColorHelper.GetTagColor(tag);

    public ItemCardViewModel(Item item)
    {
        _item = item;
        IsHidden = item.Hidden;
        // 置顶状态必须从条目映射：否则置顶条目在主窗口永远显示为未置顶，
        // 「置顶/取消置顶」菜单点击只会再次写入 pinned=1，永远无法取消置顶。
        IsPinned = item.Pinned;
        IsClipboardImageRow = item.Type == ItemType.Clipboard && ClipboardEntry.IsImageOf(item.ExtraJson);
        var flaggedMissing = IsClipboardImageRow && ClipboardEntry.IsMissing(item);
        // 缩略图在这里建一次而不是绑定时建：BitmapImage 每被 x:Bind 重解析一次就多一个解码器实例，
        // 列表滚动会变成"反复新建同一张小图"。同一次 stat 顺带答出"文件还在不在"，不各查一遍。
        var built = BuildClipboardThumb(flaggedMissing);
        ClipboardThumb = built.Thumb;
        ClipboardImageMissing = flaggedMissing || built.FileAbsent;
        _subtitleMessage = ClipboardEntry.SubtitleMessageOf(item);
        // 活跃度画像：构造时现算一档（TryRead 对非 star 行回 null→Unknown，别的卡型零负担）。
        Activity = RepoActivityProfile.Classify(item, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        // 首见快照（片313·P-314 第六刀）＋license 显示串（㉛对比研究·P-328 第一刀）：同一次构造里
        // 把 extra_json 解一遍、两颗读数一起带出，绑定路径上不再解（TryRead 对非星行回 null，
        // license 取舍住 GitHubStarMeta.LicenseDisplay——⛔ 在这里第二份）。
        var starMeta = GitHubStarExtra.TryRead(item);
        _firstSeenStars = starMeta?.FirstSeenStars;
        _licenseText = starMeta?.LicenseDisplay ?? string.Empty;
    }

    public void SetHidden(bool value) => IsHidden = value;

    public void SetPinned(bool value) => IsPinned = value;

    public void ApplyNotes(string? notes) { _item.Notes = notes; OnPropertyChanged(nameof(Notes)); OnPropertyChanged(nameof(HasNotes)); }

    public void ApplyTags(IReadOnlyList<string> tags) { _item.Tags = tags.ToList(); OnPropertyChanged(nameof(Tags)); }

    /// <summary>生命周期标注写后同步卡片（片371·P-327 ㉚）：菜单标完即时出/收徽标，不等重载。
    /// null＝清标注——徽标随 HasLifecycleBadge 落 false 一起收掉。</summary>
    public void ApplyLifecycle(string? lifecycle)
    {
        _item.Lifecycle = lifecycle;
        OnPropertyChanged(nameof(HasLifecycleBadge));
        OnPropertyChanged(nameof(LifecycleBadgeText));
    }

    public Item GetItem() => _item;
}
