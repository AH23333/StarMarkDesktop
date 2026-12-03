#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace StarMark.Abstractions;

/// <summary>
/// 对比研究的「选择篮」（㉛对比研究·P-328 第二刀）：用户在卡片菜单上一颗颗挑进来的待对比条目，
/// 对比面（并排对比卡）按这里的顺序摆列。纯逻辑（Abstractions 可测），UI 侧由
/// MainViewModel 持有实例、CompareActions 消费——<b>选择态只有这一份</b>，⛔ 在对比面里另存一份。
/// </summary>
public sealed class CompareBasket
{
    /// <summary>上限 4 颗：选型场景「两三个候选再带一颗备胎」够用；再多列并排反而读不动（横向滚动是坏对比）。</summary>
    public const int MaxEntries = 4;

    private readonly List<long> _ids = new();

    /// <summary>当前篮内的条目 id（加入顺序）。只读视图（活列表）：要跨翻转持有快照的调用方自己 <c>ToArray()</c>。</summary>
    public IReadOnlyList<long> Ids => _ids;

    public int Count => _ids.Count;

    public bool Contains(long id) => _ids.Contains(id);

    /// <summary>
    /// 翻转一颗条目的在篮状态。三态结果（<see cref="CompareToggleResult"/>）：
    /// 已在篮→移出（Removed）；不在篮且未满→加入（Added）；不在篮且已满→拒绝（Full，篮不动）。
    /// </summary>
    public CompareToggleResult Toggle(long id)
    {
        if (_ids.Contains(id))
        {
            _ids.Remove(id);
            return CompareToggleResult.Removed;
        }
        if (_ids.Count >= MaxEntries) return CompareToggleResult.Full;
        _ids.Add(id);
        return CompareToggleResult.Added;
    }

    /// <summary>移出一颗（对比面列头的 ✕）。不在篮＝无操作（对比面重建后的迟到点击不该抛）。</summary>
    public void Remove(long id) => _ids.Remove(id);

    /// <summary>清空（对比面的「清空对比」）。</summary>
    public void Clear() => _ids.Clear();
}

/// <summary>
/// <see cref="CompareBasket.Toggle"/> 的三态结果：Added/Removed 是正常翻转，
/// Full＝篮已满拒绝加入（回执要说「满了」而不是假装成功）。
/// </summary>
public enum CompareToggleResult
{
    Added,
    Removed,
    Full,
}
