#nullable enable
using System.Text.Json.Serialization;

namespace StarMark.Core.Exchange;

/// <summary>
/// ㉝交换格式（P-323·片360 第一刀）——star＋标签＋笔记的可交换 JSON 信封（v1）。
/// <para>
/// 与 <see cref="StarMark.Core.Backup.BackupEnvelope"/> 的分工（两种格式互不可认，信封字段无重叠面）：
/// 备份＝<b>回滚点</b>——全库快照（条目＋用户状态＋标签＋挂件）、PascalCase、带校验和，只为回到过去某一刻；
/// 交换＝<b>可移植面</b>——星族条目的身份＋内容＋用户元数据（标签、笔记），camelCase、无校验和，
/// 为的是换工具/换机器/归档时「我的东西拿得走」。跨工具迁移用备份档是对牛弹琴，回滚用交换档是无米之炊。
/// </para>
/// <para>
/// 字段名用 <see cref="JsonPropertyNameAttribute"/> 显式钉死在模型上而不是靠序列化选项传播：
/// 交换格式是<b>对外的契约</b>（version 1 一旦出手就不可撤回），契约的稳定性不取决于本仓某一份
/// JsonSerializerOptions 的写法；camelCase＝面向外部工具的通用形，同时与仓内备份档（PascalCase）刻意区分——
/// 拿错档的人一眼可辨（备份档没有 <c>format</c> 字段，交换档没有校验和）。
/// </para>
/// </summary>
public sealed class ExchangeEnvelope
{
    /// <summary>格式标识。固定 <c>"starmark-exchange"</c>——导入器先认它再谈其余字段。</summary>
    [JsonPropertyName("format")]
    public string Format { get; set; } = StarExchangeService.FormatIdentifier;

    /// <summary>格式版本。v1 只收星族两型；加字段/加类型＝升 v2，导入器按版本认。</summary>
    [JsonPropertyName("version")]
    public int Version { get; set; } = StarExchangeService.FormatVersion;

    /// <summary>导出时刻（Unix 秒）。</summary>
    [JsonPropertyName("exportedAt")]
    public long ExportedAt { get; set; }

    [JsonPropertyName("items")]
    public List<ExchangeItem> Items { get; set; } = new();
}

/// <summary>
/// 交换档里的单行。只带「拿走后仍有意义」的面：
/// 身份三元组（type/source/sourceId，回来还能对上同一颗）＋展示三元组（title/subtitle/uri）
/// ＋用户元数据（notes/tags——㉝的动机本体「标签＋笔记不被锁死」）＋时刻。
/// <para>
/// 刻意不带的面：health/stale 是巡检态（导入后重巡检就有）；ExtraJson 本体是内部结构
/// （research 链、附件引用——外部工具读不懂），其中值得交换的 StarredAt/Language 已解出平铺；
/// description/stars_count 可从 GitHub 重拉，且与 subtitle 语义重叠。
/// </para>
/// </summary>
public sealed class ExchangeItem
{
    /// <summary>条目类型小写串（<c>"githubstar"</c> / <c>"starmemorial"</c>）——交换档不携带枚举数，导入器认串不认数。</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    [JsonPropertyName("sourceId")]
    public string SourceId { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("subtitle")]
    public string Subtitle { get; set; } = string.Empty;

    [JsonPropertyName("uri")]
    public string Uri { get; set; } = string.Empty;

    /// <summary>用户笔记。null＝字段缺席（WhenWritingNull），不写 <c>"notes": null</c>。</summary>
    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    /// <summary>标签。空也要写 <c>[]</c>——标签是交换面的核心字段，字段缺席会被误读成「没有标签栏」。</summary>
    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();

    [JsonPropertyName("createdAt")]
    public long CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public long UpdatedAt { get; set; }

    /// <summary>star 时刻（Unix 秒，extra_json 解出）。习惯曲线的正主时刻，非 star 行/坏元信息＝字段缺席。</summary>
    [JsonPropertyName("starredAt")]
    public long? StarredAt { get; set; }

    /// <summary>主语言（extra_json 解出）。空串归 null（空串不能当筛选值，口径同 GitHubStarExtra.LanguageOf）。</summary>
    [JsonPropertyName("language")]
    public string? Language { get; set; }
}
