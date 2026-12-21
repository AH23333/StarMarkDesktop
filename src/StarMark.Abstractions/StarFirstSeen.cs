#nullable enable
using System.Text.Json.Nodes;
using StarMark.Abstractions.I18n;

namespace StarMark.Abstractions;

/// <summary>
/// Star 首见快照（片312·P-314 第五刀）：GitHubStar 行把「StarMark 首见那拍的 stargazers 数」
/// 锚进 extra_json 的两个 meta 字段（<see cref="GitHubStarMeta.FirstSeenStars"/>/<c>FirstSeenAt</c>），
/// 供④「star 时刻快照对比」信号用（首见 vs 现值的涨跌读数）。
/// <para>
/// 为什么需要它：star 时刻的历史 GitHub 不给（starred 列表 API 只回当前值），
/// 同步冲突臂又整写 extra_json（<c>ItemRepository.UpsertOne</c>）——不锚住，首见的数每轮被现值冲掉。
/// 锚法＝<b>写一次永不改</b>：已有快照照搬（同 synced_at conflict 臂不刷的精神，P-34B）；
/// 没有才落。UI 念这颗读数时 ⛔ 说「自收藏起」——锚的是本工具首见，真话是「自首见起」。
/// </para>
/// </summary>
public static class StarFirstSeen
{
    /// <summary>
    /// 给一条 star 的（新一轮）extra_json 落/带首见快照：旧 extra_json 里已有快照 → 原样照搬
    /// （写一次永不改，现值再涨也不动锚）；没有 → 落新锚（stars 现值＋now 拍）。
    /// payload 没给 stars（<paramref name="stars"/> 为 null）且无旧锚 → 本轮不落、原样返回（下轮再试）。
    /// 坏 JSON 安静回退：旧串坏＝当没锚（照常落新锚）；新串坏＝原样返回，<b>不抛</b>——这在上万行的同步循环里。
    /// </summary>
    /// <param name="newJson">映射层新产出的 extra_json（不含快照；本方法负责注入）。</param>
    /// <param name="oldJson">库里同一行的既有 extra_json（可能带旧锚；null＝新行首见）。</param>
    /// <param name="stars">本轮 payload 的 stargazers 数；null＝没拿到。</param>
    /// <param name="now">本轮同步拍（Unix 秒）。</param>
    public static string? Ensure(string? newJson, string? oldJson, long? stars, long now)
    {
        // 先从旧串找锚：有则照搬（永不改），没有才用本轮现值落新锚。
        long? seenStars = null;
        long? seenAt = null;
        if (!string.IsNullOrWhiteSpace(oldJson))
        {
            try
            {
                if (JsonNode.Parse(oldJson) is JsonObject old &&
                    old["FirstSeenStars"] is JsonValue v && v.TryGetValue<long>(out var s))
                {
                    seenStars = s;
                    if (old["FirstSeenAt"] is JsonValue av && av.TryGetValue<long>(out var a)) seenAt = a;
                }
            }
            catch { /* 坏旧串＝当没锚 */ }
        }
        if (seenStars is null && stars is null) return newJson;   // 没锚也没料：本轮不落
        seenStars ??= stars;
        seenAt ??= now;                                            // 回填的老行：锚拍＝回填那拍

        // star 行理应带完整 meta，但构造方漏给（空/坏）时也 ⛔ 连带丢锚：空＝起一颗只装快照的对象；
        // 坏＝原样返回让这轮同步自己去找原因（不硬塞进认不出的文本里）。
        JsonObject obj;
        if (string.IsNullOrWhiteSpace(newJson)) obj = new JsonObject();
        else
        {
            try
            {
                if (JsonNode.Parse(newJson) is not JsonObject parsed) return newJson;
                obj = parsed;
            }
            catch { return newJson; }
        }
        obj["FirstSeenStars"] = seenStars;
        obj["FirstSeenAt"] = seenAt;
        return obj.ToJsonString();
    }

    /// <summary>
    /// 快照对比读数（片313·P-314 第六刀）：首见 vs 现值的涨跌一句话——④「star 时刻快照对比」信号的读出面。
    /// <b>只有 Δ≠0 才有话</b>：Δ=0 时星数行本身就是全部事实（首见以来没动过），多一句反而是噪音
    /// （「值得说」口径同活跃度小签只出僵尸/沉寂两档）。缺快照／缺现值＝没故事，回 null。
    /// <para>句键 <c>card.tip.starsFirstSeen</c>（三语三槽：首见数／现数／带符号涨跌）。
    /// ⚠ 念这句话 ⛔ 说「自收藏起」——锚的是 StarMark 首见，真话是「自首见起」（见
    /// <see cref="Ensure"/> 的锚拍语义）。带符号涨跌在这里拼（<c>+/−</c>＋<see cref="NumberText.Grouped"/>）：
    /// 符号不是语言，读数分组全应用只有一个口径。</para>
    /// </summary>
    public static LocMessage? DescribeDelta(long? firstSeenStars, long? currentStars)
    {
        if (firstSeenStars is not long first || currentStars is not long now || first == now) return null;
        var delta = (decimal)now - first;
        var signed = (delta > 0 ? "+" : "-") + NumberText.Grouped(Math.Abs(delta));
        return LocMessage.Of("card.tip.starsFirstSeen",
            NumberText.Grouped(first), NumberText.Grouped(now), signed);
    }
}
