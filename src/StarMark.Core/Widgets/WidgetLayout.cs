#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using StarMark.Abstractions.I18n;

namespace StarMark.Core.Widgets;

/// <summary>
/// 「几何 + 外观」条目契约。布局模板条目与快照条目共享同一套位置/尺寸/置顶/外观字段，
/// 使 <c>WidgetManager</c> 的套用逻辑（按「类型+序号」匹配实例并落位）可为二者复用一份实现。
/// </summary>
public interface IWidgetGeometryEntry
{
    WidgetKind Kind { get; }
    int Index { get; }
    double X { get; }
    double Y { get; }
    double Width { get; }
    double Height { get; }
    bool Topmost { get; }
    WidgetAppearanceOverride? Appearance { get; }
}

/// <summary>
/// 布局中的单个组件条目：按「类型 + 该类型内的序号」匹配实例，而不是写死实例 ID。
/// 这样换一批实例（例如删除重建后）仍能套用同一套布局。
/// </summary>
public sealed class WidgetLayoutEntry : IWidgetGeometryEntry
{
    public WidgetKind Kind { get; set; }

    /// <summary>在该类型实例列表中的序号（从 0 起），用于套用布局时挑选实例。</summary>
    public int Index { get; set; }

    /// <summary>位置与尺寸（物理像素）。</summary>
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }

    public bool Topmost { get; set; }

    /// <summary>
    /// 保存布局时该组件实例的自定义外观（材质/背景色/前景色/边框/圆角/文本缩放）。
    /// <para>
    /// 应用布局时据此决定组件用哪套主题：
    /// <list type="bullet">
    ///   <item>null（保存时用户**未**给该组件单独配置）→ 恢复为无覆盖，跟随**当前设置**里的全局主题/材质；</item>
    ///   <item>非 null（保存时用户**已**单独改过该组件）→ 还原为这套自定义外观，不受当前全局主题影响。</item>
    /// </list>
    /// 即"只有用户未修改的组件才使用当前设置内主题"。
    /// </para>
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WidgetAppearanceOverride? Appearance { get; set; }
}

/// <summary>
/// 一套用户保存的组件布局快照（**纯模板**：位置/尺寸/置顶 + 每组件外观配置，**不含**任何条目内容数据 ——
/// 待办/随记/快捷入口/笔记/标签钉选都不入模板，数据快照是另一子系统）。
/// 语义约定：**同一时刻只显示一套布局**——应用某布局时会隐藏不属于该布局的组件实例
/// （实例本身保留，内容不丢），因此用户可以在多套布局间切换而不会数据丢失。
/// </summary>
public sealed class WidgetLayout
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = string.Empty;

    public long CreatedAt { get; set; }

    public List<WidgetLayoutEntry> Entries { get; set; } = new();

    /// <summary>
    /// 布局摘要（设置页列表与组件右键菜单展示用）。这颗是<b>每次现算的展示值</b>（<c>[JsonIgnore]</c>⛔ 落库），
    /// 所以交「键＋实参」＝换语言即换字；⛔ 在这里拼成品字（批次 WI-67 片5，P-193 那一族收官）。
    /// </summary>
    [JsonIgnore]
    public LocMessage Summary => Entries.Count == 0
        ? LocMessage.Of("widget.layout.summaryEmpty")
        : LocMessage.Of("widget.layout.summaryCount", Entries.Count.ToString());
}

/// <summary>布局集合的纯逻辑工具（去重命名、规范排序），便于单元测试。</summary>
public static class WidgetLayoutCollection
{
    /// <summary>规范化：去空名、按类型内序号排序、为每个命名补全唯一名。</summary>
    public static List<WidgetLayout> Normalize(IEnumerable<WidgetLayout>? layouts)
    {
        var result = new List<WidgetLayout>();
        if (layouts is null) return result;
        // 手改 JSON／合并备份可能带来重复 Id；FindLayout/DeleteLayout 按 Id 只认第一条，不重派时删一条像没删。
        var usedIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var l in layouts)
        {
            if (l is null) continue;
            if (string.IsNullOrWhiteSpace(l.Id)) l.Id = Guid.NewGuid().ToString("N");
            while (!usedIds.Add(l.Id)) l.Id = Guid.NewGuid().ToString("N");
            l.Entries ??= new List<WidgetLayoutEntry>();
            l.Entries = l.Entries
                .Where(e => e is not null)
                .OrderBy(e => e.Kind)
                .ThenBy(e => e.Index)
                .ToList();
            result.Add(l);
        }

        // 名称去重：以「最终名」为准防碰撞。同名追加 (2)(3)…；生成的 "X (N)"
        // 不得再与某个本就叫 "X (N)" 的布局撞车（旧实现只记基名，会出现两个同名）。
        // 先收下输入里所有非空原名的字面集合：生成后缀时必须同时避开 used 与这份字面集合，
        // 否则输入顺序靠前的重名 "A" 会先抢走 "A (2)"，把后面本就名为 "A (2)" 的布局改名成 "A (2) (2)"。
        var literalNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in result)
        {
            var desiredName = WidgetDisplayName.Neutralize(l.Name);
            if (desiredName.Length > 0) literalNames.Add(desiredName);
        }
        // ⚠ 空白名一律留<b>空串</b>＝中性形状：⛔ 在这里写「未命名布局」——那是会被冻进 widgets.json 的界面语言内容
        //   （P-199 那颗形状；✅P-200 他裁 (A)）。词与屏幕上的序号都归 <see cref="WidgetDisplayName"/> 现算。
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in result)
        {
            var desired = WidgetDisplayName.Neutralize(l.Name);
            var name = desired;
            if (name.Length > 0 && used.Contains(name))
            {
                for (var n = 2; ; n++)
                {
                    name = $"{desired} ({n})";
                    if (!used.Contains(name) && !literalNames.Contains(name)) break;
                }
            }
            if (name.Length > 0) used.Add(name);
            l.Name = name;
        }

        return result.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// 为新布局生成一个不与现有重名的名字。<b>空白一律原样交回空串</b>（＝中性形状，屏幕上那一句由
    /// <see cref="WidgetDisplayName"/> 现算）：⛔ 在这里补「未命名布局」，也⛔ 在这里给它编 (2) 那颗序号。
    /// </summary>
    public static string MakeUniqueName(IEnumerable<WidgetLayout> existing, string desired)
    {
        desired = WidgetDisplayName.Neutralize(desired);
        if (desired.Length == 0) return string.Empty;
        var names = new HashSet<string>(existing.Select(e => e.Name), StringComparer.OrdinalIgnoreCase);
        if (!names.Contains(desired)) return desired;
        for (var i = 2; i < 1000; i++)
        {
            var candidate = $"{desired} ({i})";
            if (!names.Contains(candidate)) return candidate;
        }
        return $"{desired} ({Guid.NewGuid().ToString("N")[..4]})";
    }
}
