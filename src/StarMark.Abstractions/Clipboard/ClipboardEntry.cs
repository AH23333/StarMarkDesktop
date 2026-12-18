#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using StarMark.Abstractions.I18n;

namespace StarMark.Abstractions.Clipboard;

/// <summary>
/// 一条剪贴板历史 ↔ 统一 <see cref="Item"/> 的映射，以及它自己的 <c>extra_json</c> 键读写。
/// <para>
/// 与 <see cref="LocalItemState"/> 同一范式：状态塞进 <c>extra_json</c>、缺字段即默认值 ⇒
/// <b>零迁移、零新表</b>，并白拿 FTS / 标签 / 置顶 / 隐藏 / 笔记 / 备份 / 组件刷新这一整套既有能力。
/// </para>
/// <para>
/// 正文放 <see cref="Item.Description"/> 而不是只放 Title：仓储层重算 <c>search_text</c> 的口径是
/// "title + description + notes + 标签"，只塞 Title 会让多行内容的第二行搜不到（Ditto 源踩过同一坑）。
/// </para>
/// </summary>
public static class ClipboardEntry
{
    private const string AppKey = "clipApp";
    private const string FormatKey = "clipFormat";
    private const string CopyCountKey = "clipCopyCount";
    private const string TruncatedKey = "clipTruncated";
    private const string FullLengthKey = "clipFullLength";
    private const string LinesKey = "clipLines";
    private const string WidthKey = "clipWidth";
    private const string HeightKey = "clipHeight";
    private const string BytesKey = "clipBytes";
    private const string FileKey = "clipFile";
    private const string ThumbKey = "clipThumb";
    private const string MissingKey = "clipMissing";
    private const string DropFilesKey = "clipDropFiles";

    /// <summary>条目格式：纯文本。与 <see cref="FormatFiles"/> 一起构成此前的两种负载。</summary>
    public const string FormatText = "text";

    /// <summary>条目格式：文件列表（CF_HDROP）。Title 为首个文件名，正文是所有路径。</summary>
    public const string FormatFiles = "files";

    /// <summary>
    /// 条目格式：图片。<b>正文一律空</b>——内容在 <c>%LOCALAPPDATA%\StarMark\clip</c> 下的那个文件里，
    /// 库里再存一份字节就回到"同一张图两处真值"（§3-Q1 磁盘有界与 Q6 可见性都要求只有一份）。
    /// </summary>
    public const string FormatImage = "image";

    /// <summary>图片条目的负载：文件名（相对 clip 目录）与三个显示要用的数。</summary>
    public readonly record struct ImageMeta(string MainName, string ThumbName, int Width, int Height, long Bytes);

    /// <summary>
    /// 把一次复制动作映射成待 upsert 的条目。
    /// <para>正文为归一（CRLF→LF、去首尾空白）后再按 <see cref="ClipboardPolicy.MaxStoredChars"/>
    /// 截断的结果；<c>clipFullLength</c> 记下<b>截断前</b>的长度，UI 据此说"共 N 字，已截断展示前 32 KB"，
    /// 而不是让用户以为原文就这么长。</para>
    /// </summary>
    public static Item Build(string? rawText, string? sourceApp, string format, DateTimeOffset now)
    {
        var normalized = ClipboardPolicy.NormalizeText(rawText);
        var body = ClipboardPolicy.Truncate(normalized, out var truncated);

        return new Item
        {
            Type = ItemType.Clipboard,
            Source = ItemSources.Clipboard,
            SourceId = ClipboardPolicy.BuildSourceId(normalized),   // 键用<b>全文</b>归一结果，不含截断
            Title = ClipboardPolicy.BuildTitle(body),
            // ✅P-199（他裁 (A)：库里只存中性形状，片114 落地）：副标题那四颗词
            // （「未知来源/N 行/N 字/N+ 字」）是界面语言，⛔ 再冻进 items.subtitle——交显示侧
            // 对空副标题当场念（SubtitleMessageOf）。新行零词入库；旧形状行照存原文
            // （⛔ 迁移历史行），显示侧库存优先照念。
            Subtitle = string.Empty,
            Uri = string.Empty,                                     // 本地内容无可打开 URI；点击=复制回剪贴板
            Description = body,
            CreatedAt = now.ToUnixTimeSeconds(),
            UpdatedAt = now.ToUnixTimeSeconds(),
            ExtraJson = Write(null, sourceApp, format, 1, truncated, normalized.Length,
                truncated ? CountLines(normalized) : 0),
        };
    }

    private static int CountLines(string text)
    {
        var lines = 1;
        foreach (var c in text) if (c == '\n') lines++;
        return lines;
    }

    /// <summary>
    /// 把一次"复制了图片"映射成待 upsert 的条目。
    /// <para><paramref name="meta"/> 里的文件名是<b>候选名</b>：同图再复制时仓储会把旧行的名字合并回来
    /// （见 <see cref="MergeForReplay"/>），因为名字一旦出现在用户目录里就是用户看得见的事实，
    /// 每次回放都换个新时间戳＝攒孤儿。</para>
    /// </summary>
    public static Item BuildImage(string sourceId, ImageMeta meta, string? sourceApp, DateTimeOffset now)
        => new()
        {
            Type = ItemType.Clipboard,
            Source = ItemSources.Clipboard,
            SourceId = sourceId,
            Title = ClipAssets.DescribeTitle(meta.Width, meta.Height),
            // ✅P-199：同 Build——副标题交显示侧当场念（SubtitleMessageOf），库里只留空串。
            Subtitle = string.Empty,
            Uri = UriOf(meta.MainName),                               // 见 UriOf：图片行的"可打开的东西"就是那张 PNG
            Description = string.Empty,                             // 正文在文件里，库里不存第二份
            CreatedAt = now.ToUnixTimeSeconds(),
            UpdatedAt = now.ToUnixTimeSeconds(),
            ExtraJson = Write(null, sourceApp, FormatImage, 1, false, 0, 0, meta),
        };

    /// <summary>
    /// 图片条目的 <c>Uri</c>：那张 PNG 的 <c>file://</c> 地址；文本/文件列表条目一律空串。
    /// <para>为什么给而不是留空（留空是 1b 的原方案）：<b>应用既有的"预览"与"打开位置"都从 Uri 走</b>
    /// （<c>PreviewHost</c> 按本地文件后缀分派图片/PDF/文本）。留空等于让"看得见存储"这条裁决
    /// 只兑现在目录路径上，用户想原样打开那张 PNG 还得自己去翻文件夹。</para>
    /// <para><b>点击卡片仍然是"复制回去"</b>——那条路径不看 Uri（<c>ClipboardPageViewModel.ReuseAsync</c>），
    /// 所以给 Uri 不会改变页头写明了的那个动作语义。</para>
    /// <para>名字不安全（手改过的备份）或没有名字时回空串：宁可不给预览，也不拼一个指不到文件的地址。</para>
    /// </summary>
    public static string UriOf(string? mainFileName)
    {
        if (ClipAssets.FullPathOf(mainFileName) is not { } path) return string.Empty;
        try { return new Uri(path).AbsoluteUri; } catch (UriFormatException) { return string.Empty; }
    }

    /// <summary>合并后的 extra 决定地址：<b>名字被回放换掉时 Uri 必须跟着换</b>，否则预览指向一个不存在的文件。</summary>
    public static string UriOfMerged(string? mergedExtraJson) => UriOf(NameOf(mergedExtraJson, FileKey));

    private static string Write(string? existingJson, string? sourceApp, string format, long copyCount,
        bool truncated, int fullLength, int fullLines, ImageMeta? image = null,
        IReadOnlyList<string>? dropFiles = null)
    {
        var node = Parse(existingJson);
        if (!string.IsNullOrWhiteSpace(sourceApp)) node[AppKey] = ClipboardPolicy.CollapseControlChars(sourceApp!);
        node[FormatKey] = string.IsNullOrEmpty(format) ? FormatText : format;
        node[CopyCountKey] = copyCount;
        if (truncated)
        {
            node[TruncatedKey] = true;
            node[FullLengthKey] = fullLength;
            // ✅P-199：截断前行数与 clipFullLength 同生同清（镜像那颗裁决）：显示侧要念「N 行」，
            // 而正文只剩前 32 KB，数正文数不出原文的行数。缺键即回落到数正文（缺字段即默认值，零迁移）。
            if (fullLines > 0) node[LinesKey] = fullLines;
            else node.Remove(LinesKey);
        }
        else
        {
            // 没截断就把旧标记清掉（而不是写成 JSON null）：留着"已截断"会让 UI 永远挂着半句假话。
            node.Remove(TruncatedKey);
            node.Remove(FullLengthKey);
            node.Remove(LinesKey);
        }
        if (image is { } m)
        {
            // 文件名以<b>已存在的那一行</b>为准（见 BuildImage 的注释）；字节数与尺寸按最新一次写，
            // clipMissing 一律清掉：走到这里意味着采集侧正要（重新）把文件写到那个名字上。
            // "有没有名字"问 HasStoredName（与读取侧 NameOf 同一口径）：手改/坏备份里的坏值不能把
            // "记一条历史"这条日常路径炸掉（GetValue<string> 对数字/布尔/数组直接抛）。
            if (!HasStoredName(node, FileKey)) node[FileKey] = m.MainName;
            if (!HasStoredName(node, ThumbKey)) node[ThumbKey] = m.ThumbName;
            node[WidthKey] = m.Width;
            node[HeightKey] = m.Height;
            node[BytesKey] = m.Bytes;
            node.Remove(MissingKey);
        }
        if (dropFiles is { Count: > 0 })
        {
            // 乙的认领名单只并不减（去重）：回放合并时旧行已认领的、这次草稿新认领的都得在——
            // 丢掉任何一边，物化出去的件当场变孤儿，而"名单还在"的那半句谎话会一路带到删除侧。
            var names = new List<string>(DropFileNamesOf(existingJson));
            foreach (var name in dropFiles)
                if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
            var array = new JsonArray();
            foreach (var name in names) array.Add(name);
            node[DropFilesKey] = array;
        }
        return node.ToJsonString();
    }

    private static JsonObject Parse(string? json)
    {
        // 坏 extra_json（用户手改、旧备份）不能把"记一条历史"这条日常路径炸掉：丢坏内容重开一个对象。
        // 与 LocalItemState.ParseObject 同口径。
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                if (JsonNode.Parse(json) is JsonObject obj) return obj;
            }
            catch { /* 落到下面重建 */ }
        }
        return new JsonObject();
    }

    /// <summary>该条目被复制过几次（旧数据无此字段 ⇒ 1）。</summary>
    public static long CopyCount(Item item) => CopyCountOf(item.ExtraJson);

    /// <summary>
    /// 次数读取的字符串入口（仓储层手里只有 extra_json 文本，不必为读一个数造一个 <see cref="Item"/>）。
    /// 0/负数/类型错乱一律按 1 返回——不能让一条坏数据在"按次数排序"上变成无穷小。
    /// </summary>
    public static long CopyCountOf(string? extraJson)
    {
        try
        {
            var v = Parse(extraJson)[CopyCountKey]?.GetValue<long>();
            return v is null or <= 0 ? 1 : v.Value;
        }
        catch { return 1; }
    }

    /// <summary>
    /// 同一条内容再次复制时，在<b>旧</b> extra 上累加次数并刷新来源应用（其余键原样保留，
    /// 例如以后可能加进来的用户标记）。次数由调用方（仓储层）从旧值算好后传进来，这里只做拼装。
    /// <para>图片条目要把"<b>旧行已存的文件名</b>"保住（<see cref="Write"/> 里以 existing 为准），
    /// 否则每次回放都写一个新时间戳的名字，旧文件立刻变孤儿——而 §3-Q6 说得很清楚：
    /// 用户目录里的东西不许我们悄悄留下一堆没人认领。</para>
    /// </summary>
    public static string MergeForReplay(string? existingExtraJson, Item draft, long copyCount)
        => Write(existingExtraJson, App(draft), Format(draft), copyCount, IsTruncated(draft), FullLength(draft),
            FullLines(draft), ImageOf(draft), DropFileNamesOf(draft.ExtraJson));

    /// <summary>条目格式（<see cref="FormatText"/> / <see cref="FormatFiles"/> / <see cref="FormatImage"/>；未知旧数据按文本）。</summary>
    public static string Format(Item item) => FormatOf(item.ExtraJson);

    /// <summary>复制时所处的前台应用进程名（可能为 null＝当时没取到）。</summary>
    public static string? App(Item item)
    {
        try
        {
            var v = Parse(item.ExtraJson)?[AppKey]?.GetValue<string>();
            return string.IsNullOrWhiteSpace(v) ? null : v;
        }
        catch { return null; }
    }

    /// <summary>正文是否被截断（决定了 UI 要不要说"内容过长，仅存前 32 KB"）。</summary>
    public static bool IsTruncated(Item item)
    {
        try
        {
            return Parse(item.ExtraJson)?[TruncatedKey]?.GetValue<bool>() ?? false;
        }
        catch { return false; }
    }

    /// <summary>截断前的原始长度；未被截断的条目返回 0。</summary>
    public static int FullLength(Item item)
    {
        if (!IsTruncated(item)) return 0;
        try
        {
            return Parse(item.ExtraJson)?[FullLengthKey]?.GetValue<int>() ?? 0;
        }
        catch { return 0; }
    }

    /// <summary>
    /// 截断前原文的行数（<c>clipLines</c>，与 <see cref="FullLength"/> 同一颗裁决：只在截断时落库）。
    /// 未被截断/坏数据 ⇒ 0：显示侧回落到数正文——没截断时正文就是全文，行数一样。
    /// </summary>
    public static int FullLines(Item item)
    {
        if (!IsTruncated(item)) return 0;
        try
        {
            return Parse(item.ExtraJson)?[LinesKey]?.GetValue<int>() ?? 0;
        }
        catch { return 0; }
    }

    // ==================== 显示出口（✅P-199 他裁 (A)：库里只存中性形状） ====================

    /// <summary>
    /// 标题格的显示出口。库存非空照原文——<see cref="ClipboardPolicy.BuildTitle"/> 折出来的首行
    /// 与图片行的 <c>W×H</c> 本来就是中性形状，照旧落库照旧念；空标题＋图片行是当年那颗「图片」
    /// 兜底的替代口：<b>当场</b>念 <c>clip.title.image</c>（建贴那一刻的语言，⛔ 冻进 items.title）。
    /// 其余空标题照空串回去。
    /// </summary>
    public static string TitleDisplayOf(Item item)
        => !string.IsNullOrEmpty(item.Title) ? item.Title
        : IsImageOf(item.ExtraJson) ? Locale.T("clip.title.image")
        : item.Title;

    /// <summary>
    /// 副标题的显示出口，交<b>还没取词</b>的那一句（谁渲染谁负责时机）。
    /// 库存非空＝旧形状行（或他源行），照原文包进 <c>common.rawValue</c>（⛔ 迁移历史行——已存的词是用户数据）；
    /// 空＋内置剪贴板行＝按中性数键当场拼（见 <see cref="DescribeSubtitle"/>）；
    /// 空＋Ditto 行＝念 <see cref="SourceNames"/> 那颗主人（那句来源名本来就登记在表里，
    /// 本批把 <c>DittoSource</c> 里剩下的第二份并回来＝P-192 本层第一颗确证上屏的落地）；
    /// 其余 null＝不是这一族的行，调用方自己决定说什么。
    /// </summary>
    public static LocMessage? SubtitleMessageOf(Item item)
    {
        if (item.Subtitle.Length > 0) return LocMessage.Of("common.rawValue", item.Subtitle);
        if (item.Source == ItemSources.Ditto) return SourceNames.NameOf(item.Source);
        if (item.Type != ItemType.Clipboard || item.Source != ItemSources.Clipboard) return null;
        return DescribeSubtitle(item);
    }

    /// <summary>副标题的纯文本出口（当场取词）。日志/通知/一次性格子用；常驻屏幕路径优先
    /// <see cref="SubtitleMessageOf"/>（交键＋实参，换语言重贴跟着换）。</summary>
    public static string SubtitleDisplayOf(Item item) => SubtitleMessageOf(item)?.Render() ?? string.Empty;

    private static LocMessage DescribeSubtitle(Item item)
    {
        // 「来源」那半句：应用名是中性事实（控制符折掉照念）；没取到才念「未知来源」那颗键——
        // 旧形状把这颗词写死进库，换语言就成了外文界面里的一行中文。
        var where = App(item) is { } app
            ? LocMessage.Of("common.rawValue", ClipboardPolicy.CollapseControlChars(app))
            : LocMessage.Of("clip.sub.unknown");
        if (IsImageOf(item.ExtraJson))
        {
            var (w, h) = ImageSize(item);
            return LocMessage.Of("clip.sub.image", where, w, h,
                LocMessage.Of("common.rawValue", ClipAssets.DescribeBytes(ImageBytes(item))));
        }
        var body = item.Description ?? string.Empty;
        var truncated = IsTruncated(item);
        // 截断时行数读 clipLines（正文只剩前 32 KB，数不出原文的行数）；没截断时正文就是全文，数它。
        // 坏数据（标着截断却没有 clipLines）回落到数正文——缺字段即默认值。
        var lines = truncated ? FullLines(item) : CountLines(body);
        if (lines <= 0) lines = 1;                      // 正文空也⛔ 把「0 行」念出去
        var chars = truncated ? FullLength(item) : body.Length;
        var charsMsg = LocMessage.Of(truncated ? "clip.sub.charsMore" : "clip.sub.chars", chars);
        return lines > 1
            ? LocMessage.Of("clip.sub.text2", where, LocMessage.Of("clip.sub.lines", lines), charsMsg)
            : LocMessage.Of("clip.sub.text1", where, charsMsg);
    }

    // ==================== 图片条目的负载 ====================

    /// <summary>图片尺寸（宽或高为 0＝这不是图片条目，UI 要退回文本行模板）。</summary>
    public static (int Width, int Height) ImageSize(Item item)
    {
        try
        {
            var n = Parse(item.ExtraJson);
            return (n[WidthKey]?.GetValue<int>() ?? 0, n[HeightKey]?.GetValue<int>() ?? 0);
        }
        catch { return (0, 0); }
    }

    /// <summary>落盘字节数（未记录/坏数据按 0；设置页的占用预估按它算，不 stat 单个文件）。</summary>
    public static long ImageBytes(Item item)
    {
        try { return Parse(item.ExtraJson)?[BytesKey]?.GetValue<long>() ?? 0; }
        catch { return 0; }
    }

    /// <summary>主图文件名（相对 clip 目录）。空＝这一行没有对应的文件记录。</summary>
    public static string? FileName(Item item) => NameOf(item.ExtraJson, FileKey);

    /// <summary>缩略图文件名（相对 clip 目录）。与主图同生同死，但缺失时分开报。</summary>
    public static string? ThumbFileName(Item item) => NameOf(item.ExtraJson, ThumbKey);

    private static string? NameOf(string? extraJson, string key)
    {
        try
        {
            var v = Parse(extraJson)?[key]?.GetValue<string>();
            return string.IsNullOrWhiteSpace(v) ? null : v;
        }
        catch { return null; }
    }

    /// <summary>
    /// 旧行 extra 里那个键是不是一个<b>读得出来的名字</b>（非空白字符串）。坏值（类型错乱／空白串）
    /// 一律按"没有名字"处理——与读取侧 <see cref="NameOf"/> 同一口径。<b>写侧也必须守</b>：
    /// <c>GetValue&lt;string&gt;()</c> 对数字／布尔／数组抛 <see cref="InvalidOperationException"/>，
    /// 而这一句住在 <see cref="MergeForReplay"/> 里＝"记一条历史"的日常路径（手改过的备份就能带来这种旧行）。
    /// </summary>
    private static bool HasStoredName(JsonObject node, string key)
    {
        try { return node[key]?.GetValue<string>() is { } name && !string.IsNullOrWhiteSpace(name); }
        catch { return false; }
    }

    /// <summary>
    /// 只有 <c>extra_json</c> 文本时读负载（<b>仓储层专用</b>：它手里是删除前后的一串 JSON，
    /// 不该为拿两个文件名先造一个 <see cref="Item"/>——造出来的那份一半字段是空的，
    /// 读错了没人发现）。两个名字都可以是 null：那代表这一行本来就没有文件（文本/文件列表条目）。
    /// </summary>
    public static (string? Main, string? Thumb) ClipFileNamesOf(string? extraJson)
        => (NameOf(extraJson, FileKey), NameOf(extraJson, ThumbKey));

    // ==================== clip-drops 认领名单（✅P-307 第二刀・乙） ====================

    /// <summary>
    /// 这一行认领的 clip-drops 件名（<c>clipDropFiles</c> 数组）——<b>删除侧的名单</b>：
    /// 行没了（轮转/清空/删单条）那一刻，名单里的件跟着没。
    /// <b>防御解析</b>：坏 JSON、键不是数组、数组里混着非字符串/空串的一律跳过——
    /// 名单是备份文件里用户可改的文本，读崩了最多"少删几件"（归对账数），不能把删除链炸断。
    /// </summary>
    public static IReadOnlyList<string> DropFileNamesOf(string? extraJson)
    {
        var names = new List<string>();
        try
        {
            if (Parse(extraJson)?[DropFilesKey] is JsonArray array)
                foreach (var entry in array)
                {
                    if (entry is not JsonValue value || !value.TryGetValue<string>(out var name)) continue;
                    if (!string.IsNullOrWhiteSpace(name)) names.Add(name);
                }
        }
        catch { /* 坏数据按"没有认领"处理 */ }
        return names;
    }

    /// <summary>
    /// 置/换这一行的认领名单。<paramref name="names"/> 空（或 null）＝移除那颗键：
    /// "认领了零件"与"没有这颗键"在删除侧是同一个行为，留着空数组只是让 extra 里多一行没意义的括号。
    /// </summary>
    public static string WithDropFilesOf(string? extraJson, IReadOnlyList<string>? names)
    {
        var node = Parse(extraJson);
        if (names is { Count: > 0 })
        {
            var array = new JsonArray();
            foreach (var name in names)
                if (!string.IsNullOrWhiteSpace(name)) array.Add(name);
            if (array.Count > 0) node[DropFilesKey] = array;
            else node.Remove(DropFilesKey);
        }
        else node.Remove(DropFilesKey);
        return node.ToJsonString();
    }

    /// <summary>格式的字符串入口（<see cref="Format(Item)"/> 的同一份判据，缺字段/坏数据按文本）。</summary>
    public static string FormatOf(string? extraJson)
    {
        try
        {
            return Parse(extraJson)?[FormatKey]?.GetValue<string>() is { Length: > 0 } f ? f : FormatText;
        }
        catch { return FormatText; }
    }

    /// <summary>这一行是不是图片条目（<b>轮转分桶与"删行要不要删文件"都问它，只许这一处定义</b>）。</summary>
    public static bool IsImageOf(string? extraJson) => FormatOf(extraJson) == FormatImage;

    /// <summary>
    /// <b>行有图无</b>的标记（§3-Q6 第一类：用户手删文件、旧备份恢复过来）。
    /// 条目一律保留——"文件不见了"不是"这条历史没价值"，删行等于替用户决定他不再需要它。
    /// </summary>
    public static bool IsMissing(Item item) => IsMissingOf(item.ExtraJson);

    /// <summary>置/清 <c>clipMissing</c>。清掉只在"文件真的又在了"那一刻由对账调用。</summary>
    public static string WithMissing(Item item, bool missing)
    {
        item.ExtraJson = WithMissingOf(item.ExtraJson, missing);
        return item.ExtraJson;
    }

    /// <summary>
    /// 字符串入口（<b>对账专用</b>：它手里是从库里读出来的一串 extra，不必为改一个布尔造一个 Item）。
    /// 坏 JSON 走 <see cref="Parse"/> 的同一兜底：丢掉读不出的内容重开一个对象——
    /// 这一行本来就是图片行，重建之后仍然打得开，只是那些读不懂的键没了。
    /// </summary>
    public static string WithMissingOf(string? extraJson, bool missing)
    {
        var node = Parse(extraJson);
        if (missing) node[MissingKey] = true;
        else node.Remove(MissingKey);
        return node.ToJsonString();
    }

    /// <summary><c>clipMissing</c> 的字符串入口（对账要"已经标过的就别再标一次"）。</summary>
    public static bool IsMissingOf(string? extraJson)
    {
        try { return Parse(extraJson)?[MissingKey]?.GetValue<bool>() ?? false; }
        catch { return false; }
    }

    /// <summary>
    /// 对账要的一行图片资产（<b>刻意不带正文/描述</b>：对账只看"文件名在不在"，
    /// 把 description 一并捞出来会让一次启动扫描把几十 MB 历史读进内存）。
    /// </summary>
    public readonly record struct ClipAssetRow(long Id, string? Main, string? Thumb, bool Flagged);

    /// <summary>
    /// 把一行的 <c>extra_json</c> 收成对账视角。<b>只给图片行用</b>（调用方按 clipFormat 分过桶）。
    /// </summary>
    public static ClipAssetRow AssetOf(long id, string? extraJson)
    {
        var (main, thumb) = ClipFileNamesOf(extraJson);
        return new ClipAssetRow(id, main, thumb, IsMissingOf(extraJson));
    }

    /// <summary>这条图片的负载（无文件名＝null，采集侧就不会以为自己有名字可以写）。</summary>
    public static ImageMeta? ImageOf(Item item)
    {
        var main = FileName(item);
        if (main is null) return null;
        var (w, h) = ImageSize(item);
        // 缩略图名字缺了就回落到主图名（坏数据的旧行）：UI 拿主图当缩略图用只是费点解码，
        // 编一个"看着像临时件"的名字反而会误导对账去删它。
        return new ImageMeta(main, ThumbFileName(item) ?? main, w, h, ImageBytes(item));
    }
}
