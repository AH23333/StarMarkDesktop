#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Integrations.GitHub;
using StarMark.UI.Helpers;

namespace StarMark.UI.ViewModels;

/// <summary>
/// SettingsPageViewModel 的这一段——Star 卫生体检那一头（片324·P-319 第二刀：读出面）。
/// 体检引擎（fork/上游两腿随同步落库＋归并判据纯函数，片323 第一刀）在这里接上读出：
/// 现算 fork 归并候选的对数，一句读数交给设置页那一卡。
/// <para>片327·第五刀起这一卡不再只是读数：<b>重复清理报告＋一键清理</b>（用户拍板「报告＋一键清理」
/// 「一次列表全呈上」「每对人工选」）——那颗按钮弹 <see cref="StarMergeCleanDialog"/>
/// 把全部候选对一屏呈上，每对勾留哪颗、一次提交；执行＝把没选中的那颗从 GitHub <b>取消 star</b>
/// （<c>GitHubClient.SetStarredAsync</c>，热榜 Star 同一条腿）。⛔ 一键全清：每对去留是用户的裁量，
/// App 只提供入口与工具（与「引擎 ⛔ 替用户扔东西」片323 裁决同构）。</para>
/// <para>unstar 成功后<b>本地行不动</b>：巡检闭环收尾（下轮同步→探针「已取消星」→巡检卡一键清）。
/// 窗口期（unstar 完到下轮同步之间，库里行还在）用<b>会话内过滤名单</b>垫——本会话报告立即干净；
/// 同步前重启会重现（再点一次即可，GitHub unstar 幂等侧由失败分支接住），回执把这一点说给用户。</para>
/// <para>按访问面拆出来的 partial：<b>不持有构造</b>——字段上下文与 <c>_repository</c> 都住在主文件里，
/// 与 <see cref="SettingsPageViewModel.StarHealth"/> 同一拆法。</para>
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

    /// <summary>最近一次算出的候选对（会话内已 unstar 的已被滤掉）——那颗清理按钮与弹窗用的就是这一份。</summary>
    private IReadOnlyList<ForkMergeFinding>? _lastMergeFindings;

    /// <summary>
    /// 本会话里已经从 GitHub 取消过 star 的仓库（OrdinalIgnoreCase：GitHub 全名大小写不敏感）。
    /// unstar 后本地行要等下轮同步巡检才收走，这份名单把窗口期里的「已处理对」从报告滤掉
    /// ——<b>纯内存</b>，不落库：同步前重启会重现，回执已交代「再点一次即可」。
    /// </summary>
    private readonly HashSet<string> _mergeUnstarredNames = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>有没有可清理的候选对（那颗「查看并清理重复…」按钮的可见性）。与读数那行刻意分开绑（巡检卡同款教训）。</summary>
    [ObservableProperty] private bool _hasMergePairs;

    /// <summary>
    /// 现算一遍 fork 归并候选（进设置页与清完之后各跑一次）。候选＝「star 了 fork 又 star 上游」都在册的对——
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
            _lastMergeFindings = null;
            HasMergePairs = false;
            return;
        }
        try
        {
            var rows = await repo.GetStarHygieneRowsAsync(CancellationToken.None);
            var findings = StarHygienePolicy.FindForkMergesFromJson(rows);
            // 会话内已 unstar 的对滤掉（窗口期垫层——本地行等下轮同步巡检收走，这里只管报告当次干净）。
            _lastMergeFindings = findings
                .Where(f => !_mergeUnstarredNames.Contains(f.ForkFullName) && !_mergeUnstarredNames.Contains(f.UpstreamFullName))
                .ToArray();
            HasMergePairs = _lastMergeFindings.Count > 0;
            StarHygieneStatus = LocMessage.Of("settings.extend.starHygieneCount", _lastMergeFindings.Count);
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
    /// 清理重复 star（片327·第五刀）：弹 <see cref="StarMergeCleanDialog"/> 把候选对一次全呈上，
    /// 每对勾「留哪颗」，提交后把没选中的那颗从 GitHub 取消 star（<c>SetStarredAsync</c>——
    /// 与热榜 Star 同一条腿，只有这一条）。三颗口径：
    /// <b>单对失败不带走整批</b>（try 在循环内，失败记账继续下一对）；<b>全跳过也回执</b>
    /// （「点了没反应也没人说话」那一族，零也是数）；<b>本地行不动</b>（巡检闭环收尾，见类注）。
    /// </summary>
    /// <para>
    /// 片328·重入放行（真机走查抓到的 UX 缺陷）：弹窗被主窗盖住后（用户点了一下主窗那一拍），
    /// 命令仍挂在 <c>await ShowAsync</c> 上，<c>AsyncRelayCommand</c> 默认把 <c>CanExecute</c>
    /// 掰成 false ⇒「查看并清理重复…」按钮灰死锁，<see cref="CenteredDialog"/> 的「置顶已有窗口」
    /// 找回通道被灰挡死（用户只剩 Alt+Tab 一条路）。<c>AllowConcurrentExecutions</c> 放行重入：
    /// 重入那一发 <c>await ShowAsync</c> 被 dedupe 顶回已有弹窗并立刻返回 Cancelled ⇒ 干净退出
    /// 不重复开窗（CenteredDialog 的 <c>_openByKey</c> 兜底先于重入生效，不会出现两颗弹窗）。
    /// </para>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CleanStarMergesAsync()
    {
        if (_lastMergeFindings is not { Count: > 0 } pairs)
        {
            await RefreshStarHygieneAsync();
            return;
        }
        var choices = await StarMergeCleanDialog.ShowAsync(pairs, App.MainWindow);
        if (choices is null) return;   // 取消/关闭：一项不动，也不留半句「已清理」的假话

        var client = App.Services.GetRequiredService<GitHubClient>();
        int removed = 0, failed = 0, skipped = 0;
        for (var i = 0; i < pairs.Count && i < choices.Count; i++)
        {
            if (choices[i] != StarMergeCleanDialog.PairChoice.Skip)
            {
                var victim = choices[i] == StarMergeCleanDialog.PairChoice.KeepFork
                    ? pairs[i].UpstreamFullName
                    : pairs[i].ForkFullName;
                try
                {
                    await client.SetStarredAsync(victim, starred: false, CancellationToken.None);
                    _mergeUnstarredNames.Add(victim);
                    removed++;
                }
                catch (Exception ex)
                {
                    StarLog.Warn($"清理重复 star 失败（{victim}）：{ex.Message}");
                    failed++;
                }
            }
            else
            {
                skipped++;
            }
        }
        App.MainWindow?.ShowNotice(
            LocMessage.Of("settings.extend.mergeCleanTitle"),
            LocMessage.Of("settings.extend.mergeCleanDone", removed, failed, skipped));
        await RefreshStarHygieneAsync();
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
