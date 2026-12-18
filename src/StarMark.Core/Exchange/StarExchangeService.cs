#nullable enable
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Core.Backup;

namespace StarMark.Core.Exchange;

/// <summary>
/// ㉝交换格式（P-323·片360 第一刀导出／片364 第三刀导入）的引擎。
/// 谱原文「star＋标签＋笔记的可交换 JSON 格式（跨工具迁移・不被锁死）」——
/// 导出是「拿得走」，导入是「放得回」：换机器场景（同应用新实例读回交换档）没有读侧就断头，
/// 契约 v1 已出手不可撤回，读侧是对契约的最强验证（round-trip）。
/// </summary>
public sealed class StarExchangeService
{
    public const string FormatIdentifier = "starmark-exchange";
    public const int FormatVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// v1 收录的星族两型（在册 star 与纪念行），type 列小写串——GetAllAsync 的 TypeFilter 精确匹配。
    /// 纪念行的笔记标签同样是用户数据，「不被锁死」对已散场的 star 一样成立；
    /// 书签/待办/剪藏不在谱原文动机里，留给格式 v2（version 字段就是干这个的）。
    /// </summary>
    private static readonly string[] StarTypeFilters = { "githubstar", "starmemorial" };

    private readonly IItemRepository _repo;

    public StarExchangeService(IItemRepository repo)
    {
        _repo = repo;
    }

    /// <summary>
    /// 导出全量星族交换档（JSON 文本）。写文件/选路径是宿主与界面刀的事，引擎止于产文本——
    /// 与 <see cref="StarMark.Core.Backup.BackupService"/> 的分工同理（引擎产数据，宿主落盘）。
    /// </summary>
    public async Task<string> ExportAsync(CancellationToken ct = default)
    {
        var items = new List<ExchangeItem>();
        foreach (var typeFilter in StarTypeFilters)
        {
            var rows = await _repo.GetAllAsync(new BrowseFilter
            {
                TypeFilter = typeFilter,
                IncludeHidden = true,   // 「不被锁死」对隐藏行同样成立——藏起来的是浏览面，不是数据本体
                Limit = int.MaxValue,   // 交换导出＝全量带走，不截断（浏览默认 500 在这里反而会悄悄丢行）
                Sort = "recent",
            }, ct);
            foreach (var row in rows)
                items.Add(ToExchangeItem(row));
        }

        var envelope = new ExchangeEnvelope
        {
            ExportedAt = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Items = items,
        };
        return JsonSerializer.Serialize(envelope, JsonOptions);
    }

    /// <summary>
    /// 单行映射。StarredAt/Language 走 <see cref="GitHubStarExtra.TryReadJson"/>（字符串版唯一解析入口）：
    /// Item 版 <see cref="GitHubStarExtra.TryRead"/> 带 <c>Type != GitHubStar</c> 的门，纪念行会被它挡掉——
    /// 而字符串版注释写明「调用方作用域已在仓库查询的 SQL 里写死 source＋type」，本引擎的
    /// TypeFilter 两族正是那个前提。坏 JSON 静默缺省：一条被截断的 extra_json 不带走整份交换档。
    /// </summary>
    internal static ExchangeItem ToExchangeItem(Item item)
    {
        var meta = GitHubStarExtra.TryReadJson(item.ExtraJson);
        var language = meta?.Language;
        return new ExchangeItem
        {
            Type = item.Type.ToString().ToLowerInvariant(),
            Source = item.Source,
            SourceId = item.SourceId,
            Title = item.Title,
            Subtitle = item.Subtitle,
            Uri = item.Uri,
            Notes = item.Notes,
            Tags = new List<string>(item.Tags),
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt,
            StarredAt = meta?.StarredAt,
            Language = string.IsNullOrEmpty(language) ? null : language,
        };
    }

    // ───────────────────────────────────────────────────────────────
    // 片364·P-323 第三刀：导入（读侧）。导出是「拿得走」，导入是「放得回」。
    // ───────────────────────────────────────────────────────────────

    /// <summary>导入回执：新落库条数与已有跳过条数（入口刀的回执文案各走各的臂）。</summary>
    public sealed record ExchangeImportResult(int Imported, int Skipped);

    /// <summary>
    /// 导入一份交换档（片364·P-323 第三刀）：档里带来<b>这台库还没有的</b>星族行；
    /// 库里已有的整行跳过——本机行是活的（巡检/笔记还在长），交换档是导出那拍的死照，
    /// 拿死照覆盖活行＝research 链/首见锚/最新笔记全被旧值冲掉。跳过语义＝幂等无害：
    /// 同一份档导两遍第二遍全 skip；换机场景＝新机器本来就一行都没有。
    /// <para>
    /// 校验 fail-fast：不是本格式的档/版本不认/某条损坏（type 两族之外、sourceId 缺）整档拒绝，
    /// ⛔ 静默跳坏条——半份导入会让人以为「都回来了」，其实丢的那几条他再也看不见。
    /// </para>
    /// <para>
    /// <b>JSON null＝字段缺席</b>（与导出侧 <c>WhenWritingNull</c> 的「缺席」同一读法）：交换档是
    /// 给别的工具读写的对外契约，<c>"tags": null</c>、<c>"items": null</c> 是它们真会写出来的形状——
    /// 按缺席收（空表/空串/空档），⛔ 穿到 Split/foreach 上变成 NRE；<b>整行 null</b> 与身份缺项
    /// （type/sourceId）才判「第几条损坏」（片821）。
    /// </para>
    /// </summary>
    public async Task<ExchangeImportResult> ImportAsync(string json, CancellationToken ct = default)
    {
        ExchangeEnvelope? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<ExchangeEnvelope>(json, JsonOptions);
        }
        catch (JsonException)
        {
            throw NotOurs();
        }
        // null＝空文本/纯空 JSON（"null"）——与坏 JSON 同一臂：先认这是不是我们的档，再谈其余
        if (envelope is null || envelope.Format != FormatIdentifier)
            throw NotOurs();
        if (envelope.Version != FormatVersion)
            throw new BackupFormatException(LocMessage.Of("settings.data.exchangeImportBadVersion", envelope.Version));

        // 已有行图（两族・含隐藏・全量）：source:sourceId 各自唯一，跳过判定按业务键不按自增 id
        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var typeFilter in StarTypeFilters)
        {
            var rows = await _repo.GetAllAsync(new BrowseFilter
            {
                TypeFilter = typeFilter,
                IncludeHidden = true,
                Limit = int.MaxValue,
                Sort = "recent",
            }, ct);
            foreach (var row in rows)
                known.Add(row.Source + ":" + row.SourceId);
        }

        var fresh = new List<Item>();
        var skipped = 0;
        var index = 0;
        // items:null＝空档（「档里没有条目」与「档坏了」是两回事）；整行 null 才是第几条坏
        foreach (var row in envelope.Items ?? new List<ExchangeItem>())
        {
            index++;
            if (row is null || string.IsNullOrEmpty(row.SourceId) || !TryParseType(row.Type, out var type))
                throw Corrupt(index);
            if (known.Contains(row.Source + ":" + row.SourceId))
            {
                skipped++;
                continue;
            }
            fresh.Add(ToItem(row, type));
        }

        // UpsertOne 用 INSERT … RETURNING id 把真实 id 回填到 item——标签腿要拿它当外键
        await _repo.UpsertAsync(fresh, ct);
        foreach (var item in fresh)
        {
            if (item.Tags.Count > 0)
                await _repo.SetItemTagsAsync(item.Id, item.Tags, ct);
        }
        return new ExchangeImportResult(fresh.Count, skipped);
    }

    private static BackupFormatException NotOurs()
        => new(LocMessage.Of("settings.data.exchangeImportNotOurs"));

    private static BackupFormatException Corrupt(int index)
        => new(LocMessage.Of("settings.data.exchangeImportCorrupt", index));

    /// <summary>交换档的 type 是小写串，不带枚举数——认串不认数（导出侧写的什么就认什么）。</summary>
    private static bool TryParseType(string? type, out ItemType parsed)
    {
        switch (type)
        {
            case "githubstar":
                parsed = ItemType.GitHubStar;
                return true;
            case "starmemorial":
                parsed = ItemType.StarMemorial;
                return true;
            default:
                parsed = default;   // 编译器要确定赋值；这条臂永远跟着 Corrupt 异常走
                return false;
        }
    }

    /// <summary>
    /// 单行还原。ExtraJson 本体没有跟着交换档走（片360：research 链/附件引用＝内部结构外部读不懂），
    /// 值得交换的 StarredAt/Language 已平铺在档里——这里放回重建的 GitHubStarMeta：
    /// 不放回去「最近 star」排序就塌了（COALESCE 里的 StarredAt 读不到，全库退 updated_at）。
    /// FullName/Owner/Repo 从 title 拆（githubstar 的 title 就是 owner/repo）——拆不开（斜杠缺位）
    /// 就退化 FullName 整串、Owner/Repo 留空：行还是那条行（业务键不靠 title），巡检下轮补全。
    /// </summary>
    private static Item ToItem(ExchangeItem row, ItemType type)
    {
        var item = new Item
        {
            Type = type,
            Source = row.Source ?? string.Empty,
            SourceId = row.SourceId,
            Title = row.Title ?? string.Empty,
            Subtitle = row.Subtitle ?? string.Empty,
            Uri = row.Uri ?? string.Empty,
            Notes = row.Notes,
            // 档里的时刻原样带回来（保时间线——「何时 star 的」是用户数据不是机器元信息）
            CreatedAt = row.CreatedAt,
            UpdatedAt = row.UpdatedAt,
            // 这台库的首见＝导入这拍（「最近收藏」口径 P-34B：synced_at＝入库时刻，conflict 臂不刷）
            SyncedAt = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        };
        if (row.Tags is { Count: > 0 })
            item.Tags.AddRange(row.Tags);

        var title = row.Title ?? string.Empty;
        var parts = title.Split('/', 2);
        var meta = new GitHubStarMeta
        {
            FullName = title,
            Owner = parts.Length == 2 ? parts[0] : string.Empty,
            Repo = parts.Length == 2 ? parts[1] : string.Empty,
            Url = row.Uri ?? string.Empty,
            StarredAt = row.StarredAt,
            Language = row.Language,
        };
        item.ExtraJson = JsonSerializer.Serialize(meta, JsonOptions);
        return item;
    }
}
