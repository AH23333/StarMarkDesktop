#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.UI.ViewModels;

/// <summary>
/// SettingsPageViewModel 的这一段——跨源规则引擎（⑭·片329·P-320 第一刀：引擎半刀）的手动全量入口。
/// 引擎本体（加载→评估→动作→台账）随同步/启动自跑（App.xaml.cs 3.2g 挂线），这里只有
/// 用户拍板的那半边：<b>「立即运行」＝手动全量跑一轮</b>——与自动那一发是同一发
/// <see cref="StarMark.Core.Rules.RuleEngine.RunAsync"/>（每轮全量评估・rule_runs 台账防重，
/// 跑过的不重复触发），所以按钮不需要任何「增量参数」，回执也只需要交代这一轮的结果。
/// <para>按访问面拆出来的 partial：<b>不持有构造</b>——字段上下文住在主文件里，
/// 与 <see cref="SettingsPageViewModel.StarHygiene"/> 同一拆法。</para>
/// <para>片330 会来规则编辑器（RuleEditorView）：规则的增删改不在本刀——现在规则只能手改库，
/// 这一行先把手动的腿通上（引擎半刀照 P-309/P-313/P-319 先例：内核与管线先钉死）。</para>
/// </summary>
public partial class SettingsPageViewModel
{
    /// <summary>手动跑完那一轮的回执（含「上一轮没收尾已跳过」那句）；<b>空＝还没跑过</b>。非空就一定显示。</summary>
    [ObservableProperty] private LocMessage? _ruleEngineStatus;

    /// <summary>回执该不该显示：可见性只绑「有没有话要说」，不跟别的判据绑
    /// （「点了没反应也没人说话」那一族——巡检/体检两卡同一条教训）。</summary>
    public bool HasRuleEngineNotice => RuleEngineStatus is not null;

    partial void OnRuleEngineStatusChanged(LocMessage? value)
        => OnPropertyChanged(nameof(HasRuleEngineNotice));

    /// <summary>
    /// 手动全量跑一轮（那颗「立即运行」按钮）。零启用规则＝零规则那句（引擎随库自跑，
    /// 空库不该有「跑完了」的假回执）；跑完/跳过各有各的话；引擎与仓储取不到（设计期/异常态）
    /// 也给那句坏消息——按钮不能白点。
    /// </summary>
    [RelayCommand]
    private async Task RunRulesAsync()
    {
        var engine = App.Services.GetService(typeof(StarMark.Core.Rules.RuleEngine)) as StarMark.Core.Rules.RuleEngine;
        var rules = App.Services.GetService(typeof(StarMark.Data.RuleRepository)) as StarMark.Data.RuleRepository;
        if (engine is null || rules is null)
        {
            RuleEngineStatus = LocMessage.Of("settings.extend.rulesUnavailable");
            return;
        }
        try
        {
            var enabled = await rules.GetEnabledRulesAsync(CancellationToken.None);
            if (enabled.Count == 0)
            {
                RuleEngineStatus = LocMessage.Of("settings.extend.rulesNone");
                return;
            }
            var ran = await engine.RunAsync(CancellationToken.None);
            RuleEngineStatus = ran
                ? LocMessage.Of("settings.extend.rulesRunDone", enabled.Count)
                : LocMessage.Of("settings.extend.rulesSkipped");
        }
        catch (Exception ex)
        {
            StarLog.Error("手动运行规则引擎失败", ex);
            RuleEngineStatus = LocMessage.Of("settings.extend.rulesFailed", ex.Message);
        }
    }
}
