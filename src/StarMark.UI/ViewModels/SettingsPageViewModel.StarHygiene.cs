#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.UI.ViewModels;

/// <summary>
/// SettingsPageViewModel 的这一段——Star 卫生体检那一头（片324·P-319 第二刀：读出面）。
/// 体检引擎（fork/上游两腿随同步落库＋归并判据纯函数，片323 第一刀）在这里接上读出：
/// 现算 fork 归并候选的对数，一句读数交给设置页那一卡。<b>只报数</b>——
/// 处置（留哪颗/怎么归并）是后续刀与用户的裁决，这一卡连按钮都没有。
/// <para>按访问面拆出来的 partial：<b>不持有构造</b>——字段上下文与 <c>_repository</c> 都住在主文件里，
/// 与 <c>SettingsPageViewModel.StarHealth</c> 同一拆法。</para>
/// <para>数失败那句刻意复用巡检卡的 <c>staleCountFailed</c>（同一句语义，
/// 分家就是两颗各自会改坏的口径——口径同巡检卡复用书签卡那句）。</para>
/// </summary>
public partial class SettingsPageViewModel
{
    /// <summary>那句读数（含「读不到库」的坏消息）；<b>空＝还没数过</b>。非空就一定显示。</summary>
    [ObservableProperty] private LocMessage? _starHygieneStatus;

    /// <summary>
    /// 那句话该不该显示。与巡检卡的 <c>HasStarHealthNotice</c> 同一教训：可见性只绑「有没有话要说」
    /// （含数失败那句），不跟别的任何判据绑——绑错了就是「点了没反应也没人说话」那一族。
    /// </summary>
    public bool HasStarHygieneNotice => StarHygieneStatus is not null;

    partial void OnStarHygieneStatusChanged(LocMessage? value)
        => OnPropertyChanged(nameof(HasStarHygieneNotice));

    /// <summary>那几行重叠提示（片326·P-319 第四刀：每簇一行，换行折在 <see cref="LocLines"/> 里）；<b>空＝没有达到阈值的簇</b>。非空就一定显示。</summary>
    [ObservableProperty] private LocMessage? _starOverlapStatus;

    /// <summary>重叠那几行该不该显示：可见性只绑「有没有话要说」，不跟别的判据绑（同 <see cref="HasStarHygieneNotice"/> 那条教训）。</summary>
    public bool HasStarOverlapNotice => StarOverlapStatus is not null;

    partial void OnStarOverlapStatusChanged(LocMessage? value)
        => OnPropertyChanged(nameof(HasStarOverlapNotice));

    /// <summary>
    /// 泛滥 topic 的黑名单（片326 裁决）：<c>hacktoberfest</c> 这类活动 tag 谁 star 几十颗都挂，
    /// 聚出来是一簇大噪音。引擎中立不裁 key（片325 钉过），取舍住界面这一侧——名单只会是界面裁量，⛔ 塞回引擎。
    /// </summary>
    private static readonly HashSet<string> NoiseTopics = new(StringComparer.OrdinalIgnoreCase) { "hacktoberfest" };

    /// <summary>
    /// 现算一遍 fork 归并候选（进设置页跑一次）。候选＝「star 了 fork 又 star 上游」都在册的对——
    /// 仓库只交 extra_json 原文（SQL 不解析 JSON），meta 解析与归并判据都在
    /// <see cref="StarHygienePolicy"/> 那一侧（解析只此一处，判据只有一份）。
    /// 同一批行顺手把功能重叠簇也聚了（两判据各读各的，零第二次查询）。
    /// 失败不抛给页面：那句坏消息也走同一颗状态行。
    /// </summary>
    public async Task RefreshStarHygieneAsync()
    {
        if (_repository is not { } repo)
        {
            StarHygieneStatus = null;
            StarOverlapStatus = null;
            return;
        }
        try
        {
            var rows = await repo.GetStarHygieneRowsAsync(CancellationToken.None);
            var findings = StarHygienePolicy.FindForkMergesFromJson(rows);
            StarHygieneStatus = LocMessage.Of("settings.extend.starHygieneCount", findings.Count);
            StarOverlapStatus = ComposeOverlapNotice(StarHygienePolicy.FindOverlapsFromJson(rows));
        }
        catch (Exception ex)
        {
            StarLog.Error("统计 Star 卫生体检读数失败", ex);
            StarHygieneStatus = LocMessage.Of("settings.extend.staleCountFailed", ex.Message);
            StarOverlapStatus = null;   // 坏消息由归并那行一句说完，重叠行不剩半句旧话
        }
    }

    /// <summary>
    /// 重叠簇 → 每簇一行的话（片326·P-319 第四刀）。三件事都住这一侧（引擎只报簇不排序不裁 key，片325 钉过）：
    /// <b>滤噪</b>（黑名单 topic，<see cref="NoiseTopics"/>）；<b>定序</b>（簇大小降序——堆积越重越靠前，
    /// 同大小按 key 字母序——两次进页同一个序）；<b>折行</b>（单行直接交，多行折
    /// <c>common.rawValue</c>＋<see cref="LocLines"/>——照拖放回执先例，换行是布局不是语言，取词仍在贴上去那一刻）。
    /// topic 的 key 是 GitHub 的 kebab-case slug，行里美化成空格分词（语言那 kind 是本名，不动）。
    /// </summary>
    private static LocMessage? ComposeOverlapNotice(IReadOnlyList<OverlapFinding> findings)
    {
        var lines = new List<object?>();
        foreach (var f in findings
                     .Where(f => f.Kind != StarHygieneOverlapKind.Topic || !NoiseTopics.Contains(f.Key))
                     .OrderByDescending(f => f.ItemIds.Count)
                     .ThenBy(f => f.Key, StringComparer.OrdinalIgnoreCase))
        {
            lines.Add(f.Kind == StarHygieneOverlapKind.Topic
                ? LocMessage.Of("settings.extend.starOverlapTopic", f.ItemIds.Count, f.Key.Replace('-', ' '))
                : LocMessage.Of("settings.extend.starOverlapLanguage", f.ItemIds.Count, f.Key));
        }
        if (lines.Count == 0) return null;
        return lines.Count == 1 && lines[0] is LocMessage single
            ? single
            : LocMessage.Of("common.rawValue", new LocLines(lines));
    }
}
