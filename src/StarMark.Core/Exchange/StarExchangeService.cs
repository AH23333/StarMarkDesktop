#nullable enable
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Abstractions;

namespace StarMark.Core.Exchange;

/// <summary>
/// ㉝交换格式（P-323·片360 第一刀）的导出引擎。谱原文「star＋标签＋笔记的可交换 JSON 格式
/// （跨工具迁移・不被锁死）」——第一刀只做引擎半刀（产 JSON 文本），不出界面（P-309/313 先例）。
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
}
