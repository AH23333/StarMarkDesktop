#nullable enable

namespace StarMark.Abstractions;

/// <summary>
/// 一颗条目的总结缓存行（片393·P-337 ㉜ 第四刀「总结缓存」）：summary_caches 表的一行——
/// AI 摘要那句话与它的材料指纹成对存着。一颗条目最多一行（item_id 主键＝幂等锚）：
/// 重复总结/重新总结＝整行覆盖。
/// <para>
/// 材料指纹（<see cref="MaterialKey"/>——System＋User 提示全文的 SHA-256）对得上＝缓存有效
/// （命中零 token），对不上＝按没缓存处理重生成。挂哪颗条目由 <see cref="ItemId"/> 说；
/// 条目删除后残留行无害（读侧只对活条目查＋指纹对不上不认，id 不复用——墓碑/基线/快照
/// 同族口径）。无外键、同步 upsert 不碰这张表；不进备份包（可再生物）。
/// </para>
/// </summary>
public sealed class ItemSummaryCache
{
    /// <summary>哪颗条目（items.id）。一颗条目最多一行＝幂等锚。</summary>
    public long ItemId { get; set; }

    /// <summary>那句一句话总结（念给人读的原文——存的就是生成成功那一刻模型给的那句）。</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>材料指纹（System＋User 提示全文的 SHA-256 十六进制）：与 <see cref="Summary"/>
    /// 永远成对——「这份材料配这句话」。指纹对不上＝旧句按新材料念就是不诚实，重生成。</summary>
    public string MaterialKey { get; set; } = string.Empty;

    /// <summary>生成那一刻的 Unix 秒（什么时候算的这局）。</summary>
    public long GeneratedAt { get; set; }
}
