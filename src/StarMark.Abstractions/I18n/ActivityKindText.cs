#nullable enable
using StarMark.Abstractions.I18n;

namespace StarMark.Abstractions.I18n;

/// <summary>
/// <see cref="ActivityKind"/> 每一档的事件名（片378·P-332 谱⑲）：<b>「这类事件叫什么名」的唯一主人</b>。
/// <para>从前这张 switch 独住在 <c>ActivityItemViewModel</c>（UI），每周 digest（Core 生成器）也要念同一批
/// 事件名——活动页念「收藏 Star」、周报里念「取消 Star」，两处各写一份 switch 就会各改各的（同一颗事件
/// 两个名字）。收成一处后档名只许住表（<c>activity.kind.*</c> 13 键三语），这里只是那颗 switch——
/// 口径同 <see cref="ActivityNames"/>（名词）与 <see cref="UiStrings"/> 的「键住表、字现取」。</para>
/// <para>⚠ 兜底臂念「删除条目」（itemDelete）是 P-3 沿革：枚举 13 档在 switch 里逐成员显式点名，
/// 兜底只承接枚举外的旧值并转交显式 ItemDelete 臂（⛔ 再写第二个键字面量）；
/// ActivityNeutralFallbackGateTests 那族门盯的是三色归类那半边，
/// 这半边由 TemplateRowWordGateTests 逐成员门盯（枚举加第 14 档忘了显式交键当场红）。</para>
/// </summary>
public static class ActivityKindText
{
    /// <summary>这一档事件名那颗键（键＋取词推迟到念的那一拍，<see cref="LocMessage"/> 口径）。</summary>
    public static LocMessage MessageOf(ActivityKind kind) => kind switch
    {
        ActivityKind.StarAdd => LocMessage.Of("activity.kind.starAdd"),
        ActivityKind.StarRemove => LocMessage.Of("activity.kind.starRemove"),
        ActivityKind.BookmarkAdd => LocMessage.Of("activity.kind.bookmarkAdd"),
        ActivityKind.BookmarkRemove => LocMessage.Of("activity.kind.bookmarkRemove"),
        ActivityKind.FileAdd => LocMessage.Of("activity.kind.fileAdd"),
        ActivityKind.FileRemove => LocMessage.Of("activity.kind.fileRemove"),
        ActivityKind.ClipAdd => LocMessage.Of("activity.kind.clipAdd"),
        ActivityKind.ClipRemove => LocMessage.Of("activity.kind.clipRemove"),
        ActivityKind.ItemDelete => LocMessage.Of("activity.kind.itemDelete"),
        ActivityKind.ItemAdd => LocMessage.Of("activity.kind.itemAdd"),
        ActivityKind.ItemModify => LocMessage.Of("activity.kind.itemModify"),
        // 引擎发现事件（片305·P-313 第二刀）：release 观察器入账的「发布了新版本」——
        // 显式交键（⛔ 落进 `_ =>` 兜底：那颗念的是「删除条目」，这一档不是删除）。
        ActivityKind.ReleaseSeen => LocMessage.Of("activity.kind.releaseSeen"),
        // 改名侦测（片353·P-309 第三刀）：巡检探针带回来的「仓库已改名」。显式交键，理由同上：⛔ 落 `_ =>`。
        ActivityKind.RepoRenamed => LocMessage.Of("activity.kind.repoRenamed"),
        // P-3 沿革：枚举外的旧值仍念「删除条目」，转交显式臂——唯一键字面量只住 ItemDelete 那一行。
        _ => MessageOf(ActivityKind.ItemDelete),
    };
}
