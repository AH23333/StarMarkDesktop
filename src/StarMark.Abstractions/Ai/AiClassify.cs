#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using StarMark.Abstractions.I18n;

namespace StarMark.Abstractions.Ai;

/// <summary>一条待整理的条目。<b>只带标题/副标题/摘要/已有标签</b>：不带正文——一是本地文件与剪贴板条目
/// 根本没有"正文"这个概念，二是把整段内容发出去远超"给它贴个标签"所需的量。</summary>
public sealed record ClassifyItem(
    long Id,
    string Title,
    string? Subtitle,
    string? Description,
    string Source,
    IReadOnlyList<string> ExistingTags);

/// <summary>某一条被建议打上的标签。<b>追加而非替换</b>：条目原有的标签一律保留——
/// "整理"不等于"覆盖用户亲手打的东西"，那是不可逆的破坏。</summary>
public sealed record TagProposal(long Id, IReadOnlyList<string> Tags);

/// <summary>标签文本自己的规则。<b>这一层不是美化：不挡住就会写出读不回来的标签</b>——
/// 标签在读 SQL 里是用 char 31 拼成一列再拆的（见 ItemRepository 的 GROUP_CONCAT），
/// 名字里含这个字符会把一个标签劈成两个。</summary>
public static class TagText
{
    /// <summary>与 SQL 侧同一个分隔符：标签名里绝对不许出现。</summary>
    public const char ListSeparator = (char)31;

    /// <summary>标签上限 24 字。模型给的短语一般 2–6 字，超出多半是它把一句话塞成了标签。</summary>
    public const int MaxLength = 24;

    /// <summary>把模型给的一个词收成合法标签；不合法则 null。<b>宁可丢掉一个标签，
    /// 也不要写进一个读不出来的</b>。</summary>
    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var builder = new StringBuilder(raw.Length);
        var pendingSpace = false;
        foreach (var ch in raw.Trim())
        {
            if (char.IsControl(ch) || ch == ListSeparator) continue;      // 控制字符一律去掉（模型偶尔夹换行与制表）
            if (ch is ' ' or '\t' or '　')                                 // 半角 / 制表 / 全角空格
            {
                if (builder.Length > 0) pendingSpace = true;
                continue;
            }
            if (pendingSpace) { builder.Append(' '); pendingSpace = false; }
            builder.Append(ch);
        }

        var text = builder.ToString();
        // 只剩符号的东西（"—"、"「"）当标签既搜不到也没法读
        if (!text.Any(char.IsLetterOrDigit)) return null;
        if (text.Length > MaxLength) text = TextTrim.Cut(text, MaxLength).Trim();
        return text.Length == 0 ? null : text;
    }

    /// <summary>一组标签的收口：规范化 → 大小写不敏感去重 → 按原顺序保留 → 截到 max。
    /// <b>上限取 3 是"与扩展取同一个值"，不是实测结论</b>（扩展 <c>classify.ts:52</c> <c>CLASSIFY_MAX_TAGS_PER_ITEM = 3</c>；
    /// 原先这里写着"对齐扩展侧实测"，那句依据在两库都找不到出处，批次 UL 按 P-116 更正）。
    /// 这条自己的理由：一条给四个已经够分类用了，而多出来的那一个往往就是
    /// "给这一条单独造的专有词"——正是整理要消灭的东西。</summary>
    public static IReadOnlyList<string> Sanitize(IEnumerable<string?> proposed, int max = 3)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (var raw in proposed)
        {
            var tag = Normalize(raw);
            if (tag is null || !seen.Add(tag)) continue;
            result.Add(tag);
            if (result.Count >= max) break;
        }
        return result;
    }
}

/// <summary>一轮答复的解读结果。</summary>
/// <param name="Proposals">这一批里给出了标签的那些条（<b>绝不含批次之外的 id</b>）。</param>
/// <param name="MissingIds">批次里有、答复里没给的那些——<b>不能当成"模型觉得不用打标签"</b>，
/// 它更可能是漏抄了几条，界面要能看出来"这批只答了 43/50"。</param>
/// <param name="UnknownIds">答复里出现了但本批没有的编号（模型自己编的行号）。丢掉并回报：
/// 否则一个幻觉编号会去改一条用户根本没选的东西。</param>
/// <param name="NewTags">目录里原本没有的标签名。界面上与"沿用既有标签"分开确认——
/// 造新词是这次整理最容易后悔的部分。</param>
/// <param name="Error">整份答复读不出来时的原因；null＝解析成功（哪怕一条都没提）。
/// 交 <see cref="LocMessage"/>（批次 WI-67 片7）：这五句今天经 <c>ClassifyBatchReport.Error</c>
/// 走到「批量整理」那句"这批为什么没成"上屏——那是屏幕，不是日志。</param>
public sealed record ClassifyParseResult(
    IReadOnlyList<TagProposal> Proposals,
    IReadOnlyList<long> MissingIds,
    IReadOnlyList<long> UnknownIds,
    IReadOnlyList<string> NewTags,
    LocMessage? Error = null)
{
    public bool Readable => Error is null;
}

/// <summary>
/// 提示词构建与答复解读。<b>整类纯函数</b>：批量分类真正的风险全在这里（预算超了、答复形状变了、
/// 编号对不上），而这些都必须能在没有模型的情况下断言。
/// </summary>
public static class ClassifyPrompt
{
    /// <summary>一批最多几条。§19 O7：载荷按 O1 瘦身后每条只剩标题级（~44 字），
    /// 50 的旧上限是"长摘要时代"为了压 18K 预算定的——瘦身前 50 条 ≈ 15K token 会撞预算，瘦身后 80 条 ≈ 3.5K。
    /// <b>80 这个数没有实测依据</b>（P-116；原先那句"扩展侧实测过的拐点"是假出处，批次 UL 删掉——
    /// 扩展用的是 50，见 <c>classify.ts:50</c>，两库都没做过那次实测）：
    /// 它只是"预算已经宽裕"与"批次越大漏抄率越高"之间取的一个中间值。
    /// 要给它真依据：跑一轮整理并按 <c>ai_usage</c> 档统计漏抄率随批次大小的变化（R5 那个出口），别再去另一库找现成的数。</summary>
    public const int MaxItemsPerBatch = 80;

    /// <summary>参考类别上限：把库里最常用的标签锚进提示词，<b>让模型优先沿用已有的</b>——
    /// 否则同一件事会出现"前端 / 前端开发 / 前端技术"三个标签，那正是用户要整理的原因。</summary>
    public const int MaxReferenceTags = 40;

    /// <summary>用户那一段的字符预算。<b>O1 瘦身后它退居保险丝</b>（80 条 × ~44 字 ≈ 3.6K，
    /// 永远够不到 18K）——不删它，防的是将来把 MaxItemsPerBatch 或截断参数调大时预算闸整段形同虚设。
    /// 两处上限（条数与预算）都判的语义保留，见 <see cref="Batches"/>。</summary>
    public const int UserBudgetChars = 18_000;

    /// <summary>O1 截断参数：分类要判"这是什么"，而这个判断的证据几乎全在标题——
    /// 副标题删发，摘要只在标题薄到读不出是什么（<see cref="ThinTitleChars"/> 以下）时
    /// 顶 <see cref="DescFallbackChars"/> 字兜底。</summary>
    public const int TitleChars = 40;
    public const int DescFallbackChars = 40;
    public const int ThinTitleChars = 12;

    /// <summary>
    /// 系统段。<b>整段始终是英文，不进表、不随界面语言</b>（✅P-210 他裁「始终为英文」）：
    /// 提示词是给模型的协议文本，不是界面话——同一批条目在中文界面与英文界面下应当得到同一套分类，
    /// 且标签词以英文为工作语言（旧库里已有的中文标签由「优先沿用已有标签」那一句自然收敛，库不迁移）。
    /// 语义规则与中文时代逐条对齐：1-3 标签／短词／同义同词／至少 3 条成类／宁缺毋滥／不重复／不空词。
    /// </summary>
    public static string SystemPrompt(IReadOnlyList<string> referenceTags)
    {
        var vocabulary = referenceTags is null or { Count: 0 }
            ? "The library has no tags yet; propose short, reusable category names yourself"
            : "Prefer the existing tags listed below, and only coin a new one when none of them really fits: "
              + string.Join(", ", referenceTags.Take(MaxReferenceTags));

        return "You are tagging items in a personal collection. " + vocabulary + ". "
            + "Write tags in English. "
            + "Rules: give 1-3 tags per item; keep each tag short (2-6 characters); "
            + "the same concept must use the same word across the whole batch; "
            + "tags must work as categories: a tag should apply to at least 3 items, "
            + "so if a tag would fit only one or two items, skip it — "
            + "never coin a term for individual items; under-tagging beats one tag per item. "
            + "Do not repeat tags the item already has. "
            + "Do not use uninformative words (like \"other\", \"misc\", \"important\"). "
            + "Output: one item per line, in the form \"index: tag1, tag2\" "
            + "(index starts at 1; no explanations, no code fences). "
            + "Omit the line entirely for items that need no tags.";
    }

    /// <summary>一批的正文。<b>编号用条目在批次内的序号而不是数据库 id</b>：数据库 id 常常是九位数，
    /// 模型抄错一位就会指到另一条真实存在的条目上；而序号错位会被"批次外编号一律丢掉"挡住。
    /// 行体与 <see cref="CostOf"/> 共用 <see cref="ItemLine"/>——<b>预算若按另一套口径算，
    /// 就会出现"检查放行 18K、实际发出去 24K"的双口径漂移</b>（§19.1 落地注钉的就是这里）。
    /// 表头同样是英文协议文本（✅P-210 他裁），与 <see cref="SystemPrompt"/> 同一批定形。</summary>
    public static string UserPrompt(IReadOnlyList<ClassifyItem> batch)
    {
        var builder = new StringBuilder();
        builder.Append("Tag each item by number:\n");
        for (var i = 0; i < batch.Count; i++)
            builder.Append(i + 1).Append(". ").Append(ItemLine(batch[i])).Append('\n');
        return builder.ToString();
    }

    /// <summary>一条的行体（O1 后的全部载荷）：Title(≤40)，标题薄时 Desc 顶 40 兜底；
    /// 副标题/来源/已有标签一律不发——来源从标题就能认（仓库名、书签域名），
    /// 已有标签由 <c>ClassifyPlan.WithoutAlreadyTagged</c> 在发出前过滤。</summary>
    public static string ItemLine(ClassifyItem item)
    {
        var title = OneLine(item.Title, TitleChars);
        if (FlatLength(item.Title) >= ThinTitleChars || string.IsNullOrWhiteSpace(item.Description))
            return title;
        return title + " ｜ " + OneLine(item.Description, DescFallbackChars);
    }

    /// <summary>这一行占用的预算：<b>行体 + 编号与前缀 ". " 与换行的最坏余量（+8：3 位编号也够）</b>。</summary>
    public static int CostOf(ClassifyItem item) => ItemLine(item).Length + 8;

    /// <summary>摘要里的换行必须压掉：一行一条的清单被塞进多行文本后就对不上编号，
    /// 而"对不上编号"表现为标签打到别的条目上——静默的错。</summary>
    private static string OneLine(string? text, int max)
    {
        var flat = FlatOf(text);
        return TextTrim.Ellipsize(flat, max);
    }

    private static string FlatOf(string? text)
        => (text ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Trim();

    private static int FlatLength(string? text) => FlatOf(text).Length;

    /// <summary>按"每批最多 <see cref="MaxItemsPerBatch"/> 条 <b>且</b> 提示词不超预算"分批。
    /// <b>两个上限都要判</b>：只看条数时，一批全是长摘要的条目会整批发不出去。</summary>
    public static IReadOnlyList<IReadOnlyList<ClassifyItem>> Batches(IReadOnlyList<ClassifyItem> items)
    {
        var batches = new List<IReadOnlyList<ClassifyItem>>();
        if (items.Count == 0) return batches;

        var current = new List<ClassifyItem>();
        var used = 0;
        foreach (var item in items)
        {
            var cost = CostOf(item);
            if (current.Count > 0 && (current.Count >= MaxItemsPerBatch || used + cost > UserBudgetChars))
            {
                batches.Add(current);
                current = new List<ClassifyItem>();
                used = 0;
            }
            current.Add(item);
            used += cost;
        }
        if (current.Count > 0) batches.Add(current);
        return batches;
    }

    /// <summary>开跑前的可见预估（§20.3）：<b>用真实分批与真实提示词算出来，不是百分比猜价</b>——
    /// "N 条 ≈ M 批 / 约 X token"与即将发出去的东西逐字同源（中文按字≈token 的粗口径，
    /// 与 §20.5 的用量估算同一条尺子）。O2 规则截胡的条目不在入参里，预估天然只含真正会问的。</summary>
    public static (int Batches, long ApproxTokens) Estimate(IReadOnlyList<ClassifyItem> items, IReadOnlyList<string> catalog)
    {
        var batches = Batches(items);
        if (batches.Count == 0) return (0, 0);
        var sys = SystemPrompt(catalog ?? Array.Empty<string>()).Length;
        var total = 0L;
        foreach (var batch in batches)
            total += sys + UserPrompt(batch).Length;
        return (batches.Count, total);
    }

    // ────────── 行级去重（P-296）：同款只问一遍，标签扇出全体 ──────────

    /// <summary>行级去重的结果（P-296）。<b>判据钉 <see cref="ItemLine"/> 而不是标题</b>：
    /// ItemLine 才是真正发给模型的那一行——两条标题不同但行体相同（长标题截到同一截、或薄标题垫同一段摘要）的条目，
    /// 模型看得见的载荷一字不差 ⇒ 答什么就给什么，扇出是恒等式而不是近似。</summary>
    /// <param name="Representatives">进批的条目：每组的第一条，按首次出现序。</param>
    /// <param name="Groups">代表者 id → 同款全体（含代表者）。扇出时每组的标签复制给全体成员。</param>
    public sealed record DedupedItems(
        IReadOnlyList<ClassifyItem> Representatives,
        IReadOnlyDictionary<long, IReadOnlyList<ClassifyItem>> Groups);

    /// <summary>把「发给模型的行完全相同」的条目并成一组、只留代表者（P-296）。
    /// <para>真实库里同款条目常见——同一网址收进多个目录、同一文件多次收藏——这些行今天各发各的，
    /// 而模型对一字不差的两行理应给出一样的答案。<b>零重复时输出与输入恒等</b>（每组一条），
    /// 行为零差；有重复时批数与 token 预估跟着 <see cref="Representatives"/> 走——省的量在开跑前可见。</para>
    /// <para>⚠ 判据是 <see cref="ItemLine"/> 的<b>逐字</b>比较（Ordinal）：标题差一个字的两条是两行，
    /// 不会被并；已打标签的条目早在候选阶段就被过滤（<c>GetUntaggedAsync</c>），与本刀无关。</para>
    /// <para>⚠ 前提：入参内 <see cref="ClassifyItem.Id"/> 互不重复（组表以 Id 为键・同 Id 二次出现会静默盖掉前一组）。
    /// 候选来自主键查询天然满足；换数据源先保证这一点，或改键后再用。</para></summary>
    public static DedupedItems DistinctByLine(IReadOnlyList<ClassifyItem> items)
    {
        var representatives = new List<ClassifyItem>();
        var groups = new Dictionary<long, IReadOnlyList<ClassifyItem>>();
        if (items.Count == 0) return new DedupedItems(representatives, groups);

        var byLine = new Dictionary<string, List<ClassifyItem>>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            var line = ItemLine(item);
            if (byLine.TryGetValue(line, out var members))
            {
                members.Add(item);
                continue;
            }
            members = new List<ClassifyItem> { item };
            byLine[line] = members;
            representatives.Add(item);        // 组内第一条＝代表者：组序＝首次出现序
            groups[item.Id] = members;
        }
        return new DedupedItems(representatives, groups);
    }

    /// <summary>把代表者拿到的标签扇出给全体同款（P-296）。<b>在编排层收完、写库之前跑</b>——
    /// 批次检查点存的方案就已含同款全体，中途被杀回来也不会丢掉孪生条目的标签。
    /// 编号不在组里的提案原样放行（防御：扇出表与提案不同源时宁可多放一条也不吞结果）。</summary>
    public static IReadOnlyList<TagProposal> FanOut(
        IReadOnlyList<TagProposal> proposals, IReadOnlyDictionary<long, IReadOnlyList<ClassifyItem>> groups)
    {
        if (groups.Count == 0) return proposals;
        var result = new List<TagProposal>(proposals.Count);
        foreach (var proposal in proposals)
        {
            if (groups.TryGetValue(proposal.Id, out var members))
            {
                foreach (var member in members)
                    result.Add(new TagProposal(member.Id, proposal.Tags));
            }
            else
            {
                result.Add(proposal);
            }
        }
        return result;
    }

    /// <summary>
    /// 解读答复。<b>四种形状都认</b>（O4 后行格式是提示词要求的主输出，JSON 三态是旧习惯的兼容层）：
    /// ① <c>{"items":[{"id":1,"tags":["a"]}]}</c>；② <c>{"categories":{"前端":[1,2]}}</c>（按标签分组）；
    /// ③ 裸数组 <c>[["a"],["b"]]</c>（按顺序对位）；④ <c>1: 前端、工具</c> 行格式（提示词现在要的这份）。
    /// 先剥代码围栏再按形状分支；<b>一个模型在同一批里混着给也不该丢字</b>。
    /// </summary>
    public static ClassifyParseResult Parse(string? reply, IReadOnlyList<ClassifyItem> batch, IReadOnlyList<string>? catalog = null)
    {
        var ids = batch.Select(item => item.Id).ToList();
        var empty = new ClassifyParseResult(Array.Empty<TagProposal>(), ids, Array.Empty<long>(), Array.Empty<string>());

        var json = ExtractJson(reply);
        if (json is null)
            // O4：行格式现在是第一公民；"自然语言一整段"（既无 JSON 也无编号行）才是读不出来。
            return ParseLineReply(reply, ids, catalog)
                ?? empty with { Error = LocMessage.Of("ai.parse.nothingReadable") };

        var proposals = new Dictionary<long, List<string>>();
        var unknown = new List<long>();
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
                ReadPositional(root, ids, proposals);
            else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("items", out var itemsNode))
            {
                if (itemsNode.ValueKind != JsonValueKind.Array)
                    return ParseLineReply(reply, ids, catalog)
                        ?? empty with { Error = LocMessage.Of("ai.parse.itemsNotArray") };
                ReadItems(itemsNode, ids, proposals, unknown);
            }
            else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("categories", out var categoriesNode))
            {
                if (categoriesNode.ValueKind != JsonValueKind.Object)
                    return ParseLineReply(reply, ids, catalog)
                        ?? empty with { Error = LocMessage.Of("ai.parse.categoriesNotObject") };
                ReadCategories(categoriesNode, ids, proposals, unknown);
            }
            else
                return ParseLineReply(reply, ids, catalog)
                    ?? empty with { Error = LocMessage.Of("ai.parse.noKnownShape") };
        }
        catch (JsonException ex)
        {
            // 半截 JSON（被 max_tokens 切断）：先试行格式——"JSON 起头没闭合但下面其实是逐行"
            // 在真实答复里出现过；行也读不出才按坏 JSON 报（错误原文保留，别让它被行分支话术盖掉）。
            return ParseLineReply(reply, ids, catalog)
                ?? empty with { Error = LocMessage.Of("ai.parse.jsonBroken", ex.Message) };
        }

        return Finalize(proposals, unknown, ids, catalog, empty);
    }

    /// <summary>行格式解读：一行一条 <c>编号: 标签一、标签二</c>。<b>一行都读不出返回 null 而不是空结果</b>——
    /// "这批模型干脆没按行回"与"它按行回了但每条都不要标签"是两句话，前者要回退报错路径、后者是合法空集。
    /// 半角/全角冒号、半角/全角编号数字都认（中文模型爱打全角），越界编号与 JSON 分支同口径丢弃并回报。</summary>
    private static ClassifyParseResult? ParseLineReply(string? reply, List<long> ids, IReadOnlyList<string>? catalog)
    {
        if (string.IsNullOrWhiteSpace(reply)) return null;
        var proposals = new Dictionary<long, List<string>>();
        var unknown = new List<long>();
        var sawAnyLine = false;
        foreach (var rawLine in reply.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim().TrimStart('-', '*', '·', '\u2022').Trim();
            var colon = line.IndexOfAny(new[] { ':', '：' });
            if (colon <= 0) continue;
            var head = line[..colon].Trim();
            if (!TryReadOrdinal(head, out var ordinal)) continue;
            sawAnyLine = true;
            if (!WithinBatch(ordinal, ids.Count))
            {
                if (ordinal > ids.Count) unknown.Add(ordinal);
                continue;
            }
            AddTo(proposals, ids[ordinal - 1], SplitLoose(line[(colon + 1)..]));   // 标签切分与 JSON 分支同一把刀
        }
        if (!sawAnyLine) return null;
        var empty = new ClassifyParseResult(Array.Empty<TagProposal>(), ids, Array.Empty<long>(), Array.Empty<string>());
        return Finalize(proposals, unknown, ids, catalog, empty);
    }

    /// <summary>
    /// 读行首编号（0–3 位十进制数字，全角／半角都认——与上面全角冒号同一族：中文模型爱打全角）。
    /// <b>不能拿 <see cref="char.IsDigit(char)"/> 筛完再把串丢给 <see cref="int.Parse(string)"/></b>：
    /// 前者对全角与其它 Unicode 十进制数字（如 <c>１</c>、<c>٣</c>）为真，后者只吃 ASCII
    /// ⇒ 全角编号一个 <see cref="FormatException"/> 把整批从"读得出标签"打崩成 batchFailed。
    /// </summary>
    private static bool TryReadOrdinal(string head, out int ordinal)
    {
        ordinal = 0;
        if (head.Length == 0 || head.Length > 3) return false;
        foreach (var c in head)
        {
            if (!char.IsDigit(c)) return false;
            ordinal = ordinal * 10 + (int)char.GetNumericValue(c);
        }
        return true;
    }

    private static ClassifyParseResult Finalize(Dictionary<long, List<string>> proposals, List<long> unknown,
        List<long> ids, IReadOnlyList<string>? catalog, ClassifyParseResult empty)
    {
        var result = proposals
            .Select(pair => new TagProposal(pair.Key, TagText.Sanitize(pair.Value)))
            .Where(proposal => proposal.Tags.Count > 0)
            .OrderBy(proposal => ids.IndexOf(proposal.Id))
            .ToList();

        var hit = new HashSet<long>(result.Select(proposal => proposal.Id));
        var proposedTags = result.SelectMany(proposal => proposal.Tags)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        // 目录为空（库里还没有标签）时，所有词都是"新"的——这时候单独标出来没有信息量，只会吓到人
        var fresh = catalog is null or { Count: 0 }
            ? new List<string>()
            : proposedTags.Where(tag => !catalog.Any(existing => string.Equals(existing, tag, StringComparison.OrdinalIgnoreCase)))
                .ToList();

        return new ClassifyParseResult(
            result,
            ids.Where(id => !hit.Contains(id)).ToList(),
            unknown,
            fresh);
    }

    private static void ReadItems(JsonElement itemsNode, IReadOnlyList<long> ids,
        Dictionary<long, List<string>> proposals, List<long> unknown)
    {
        foreach (var row in itemsNode.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object) continue;
            var ordinal = Ordinal(row.TryGetProperty("id", out var id) ? id : default);
            if (!WithinBatch(ordinal, ids.Count))
            {
                if (ordinal is { } stray && stray > ids.Count) unknown.Add(stray);
                continue;
            }
            AddTo(proposals, ids[(int)ordinal!.Value - 1], TagsOf(row));
        }
    }

    private static void ReadCategories(JsonElement categoriesNode, IReadOnlyList<long> ids,
        Dictionary<long, List<string>> proposals, List<long> unknown)
    {
        foreach (var group in categoriesNode.EnumerateObject())
        {
            var tag = TagText.Normalize(group.Name);
            if (tag is null) continue;
            if (group.Value.ValueKind != JsonValueKind.Array) continue;
            foreach (var cell in group.Value.EnumerateArray())
            {
                var ordinal = Ordinal(cell);
                if (!WithinBatch(ordinal, ids.Count))
                {
                    if (ordinal is { } stray && stray > ids.Count) unknown.Add(stray);
                    continue;
                }
                AddTo(proposals, ids[(int)ordinal!.Value - 1], new[] { tag });   // 用规范化后的名字，不重复收一遍
            }
        }
    }

    /// <summary>裸数组按顺序对位。<b>多出来的元素直接不看</b>：模型有时会自己多加几条，
    /// 而对位关系一错位，标签就会挂到隔壁那条上——宁可不给也不能给错。</summary>
    private static void ReadPositional(JsonElement array, IReadOnlyList<long> ids,
        Dictionary<long, List<string>> proposals)
    {
        var at = 0;
        foreach (var row in array.EnumerateArray())
        {
            if (at >= ids.Count) break;
            var tags = row.ValueKind switch
            {
                JsonValueKind.Array => StringsOf(row),
                JsonValueKind.String => new[] { row.GetString() },
                JsonValueKind.Object => TagsOf(row),
                _ => Array.Empty<string?>(),
            };
            AddTo(proposals, ids[at], tags);
            at++;
        }
    }

    private static IEnumerable<string?> TagsOf(JsonElement row)
    {
        if (!row.TryGetProperty("tags", out var tags)) return Array.Empty<string?>();
        return tags.ValueKind switch
        {
            JsonValueKind.Array => StringsOf(tags),
            JsonValueKind.String => SplitLoose(tags.GetString()),      // 有的模型给 "前端, 工具" 这样一行
            _ => Array.Empty<string?>(),
        };
    }

    private static IEnumerable<string?> StringsOf(JsonElement array)
        => array.EnumerateArray()
            .Select(cell => cell.ValueKind == JsonValueKind.String ? cell.GetString() : cell.ToString())
            .ToList();

    private static IEnumerable<string?> SplitLoose(string? text)
        => string.IsNullOrWhiteSpace(text)
            ? Array.Empty<string?>()
            : text.Split(new[] { ',', '，', '、', ';', '；', '/', '|' }, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>编号是否落在本批范围内（1 起）。<b>0 与负数也在拒绝之列</b>：
    /// 有的模型从 0 开始编号，直接减一就会指到批次末尾那条上去。</summary>
    private static bool WithinBatch(long? ordinal, int count)
        => ordinal is { } value && value >= 1 && value <= count;

    /// <summary>编号：数字与"数字字符串"都收（有些模型会给 <c>"id":"3"</c>）。</summary>
    private static long? Ordinal(JsonElement cell) => cell.ValueKind switch
    {
        JsonValueKind.Number when cell.TryGetInt64(out var n) => n,
        JsonValueKind.String when long.TryParse(cell.GetString()?.Trim(), out var s) => s,
        _ => null,
    };

    private static void AddTo(Dictionary<long, List<string>> proposals, long id, IEnumerable<string?> tags)
    {
        if (!proposals.TryGetValue(id, out var list)) proposals[id] = list = new List<string>();
        foreach (var tag in tags)
        {
            if (string.IsNullOrWhiteSpace(tag)) continue;   // 空位由 Sanitize 之前就先挡掉，不让 null 流进 List<string>
            list.Add(tag);
        }
    }

    /// <summary>从答复里抠出第一段完整的 JSON。<b>必须先剥代码围栏再找括号</b>：
    /// 模型很规矩地回 <c>```json … ```</c> 时，直接 Parse 整个字符串必炸，
    /// 而那看起来就像"这个模型不会输出 JSON"。</summary>
    private static string? ExtractJson(string? reply)
    {
        if (string.IsNullOrWhiteSpace(reply)) return null;
        var text = reply.Trim();
        if (text.StartsWith("```"))
        {
            var firstBreak = text.IndexOf('\n');
            if (firstBreak > 0) text = text[(firstBreak + 1)..];
            var fence = text.LastIndexOf("```", StringComparison.Ordinal);
            if (fence >= 0) text = text[..fence];
        }

        var start = text.IndexOfAny(new[] { '{', '[' });
        if (start < 0) return null;
        var open = text[start];
        var close = open == '{' ? '}' : ']';

        var depth = 0;
        var inString = false;
        var escaped = false;
        for (var i = start; i < text.Length; i++)
        {
            var ch = text[i];
            if (inString)
            {
                if (escaped) escaped = false;
                else if (ch == '\\') escaped = true;
                else if (ch == '"') inString = false;
                continue;
            }
            switch (ch)
            {
                case '"': inString = true; break;
                case var c when c == open: depth++; break;
                case var c when c == close:
                    depth--;
                    if (depth == 0) return text[start..(i + 1)];
                    break;
            }
        }
        return null;        // 括号没闭合：半截 JSON（答复被 max_tokens 切断）——交给上层按"读不出来"处理
    }
}
