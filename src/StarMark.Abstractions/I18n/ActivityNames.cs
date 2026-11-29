#nullable enable
using StarMark.Abstractions.I18n;

namespace StarMark.Abstractions.I18n;

/// <summary>
/// <see cref="RepoActivity"/> 每一档的名词（片310·P-314 第三刀）：<b>「这一档叫什么名」的唯一主人</b>。
/// <para>两处消费者——star 卡的小签（<c>ItemCardViewModel.ActivityBadgeText</c>）与健康度报告的
/// 活跃度直方图（<c>SettingsPageViewModel.Health</c>）——念的是<b>同一批词</b>：直方图上写「僵尸 3」、
/// 卡片上挂「僵尸」，两处各立一颗键就会各改各的（「僵尸／死星」在同一张屏幕上撞脸）。收成一处后
/// 档名只许住表（<c>activity.name.*</c> 六键三语），这里只是那颗 switch——口径同
/// <see cref="UiStrings"/> 的「键住表、字现取」。</para>
/// <para>⚠ 这只是<b>名词</b>；小签的 tooltip（成因那两句）仍归卡片那族
/// （<c>card.tip.activity*</c>）——名词共用，解释各归各。</para>
/// </summary>
public static class ActivityNames
{
    /// <summary>这一档的名词（键＋取词推迟到念的那一拍，<see cref="LocMessage"/> 口径）。</summary>
    public static LocMessage NameOf(RepoActivity activity) => activity switch
    {
        RepoActivity.Active => LocMessage.Of("activity.name.active"),
        RepoActivity.Slowing => LocMessage.Of("activity.name.slowing"),
        RepoActivity.Dormant => LocMessage.Of("activity.name.dormant"),
        RepoActivity.Zombie => LocMessage.Of("activity.name.zombie"),
        RepoActivity.Archived => LocMessage.Of("activity.name.archived"),
        _ => LocMessage.Of("activity.name.unknown"),
    };
}
