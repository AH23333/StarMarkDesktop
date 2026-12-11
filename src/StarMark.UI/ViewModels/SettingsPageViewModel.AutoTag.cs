#nullable enable
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using StarMark.Core.Sync;

namespace StarMark.UI.ViewModels;

/// <summary>
/// SettingsPageViewModel 的这一段——GitHub Star 自动标签的开关（片301·P-311 第二刀）。
/// <para>按访问面拆出来的 partial：构造与跨段共用的字段住在主文件里；
/// 这一段自己的可观察状态（两颗开关，连同回灌抑制位）与出口放在这一段，主文件只经它们回灌初值
/// ——"同一件事的那几条出口"聚在一处（口径同 Capture/StarHealth 两个分部）。</para>
/// <para>开关只管「两处触发（SyncCompleted/启动延迟）发不发」：关掉＝挂线那一拍不调引擎；
/// 已打上的标签<b>留着</b>（关开关不是删数据）。打开那一刻补跑一发——多等一轮同步才生效
/// 的话，用户会把「开关没接上」当缺陷报。</para>
/// </summary>
public partial class SettingsPageViewModel
{
    /// <summary>
    /// 自动标签总开关（<b>缺省＝开</b>）：引擎在设置页出现之前（片300 第一刀）就是随同步自跑，
    /// 加开关是为了让用户能关掉，不是顺手改掉既有行为（口径同自动备份开关）。
    /// 纯本地启发式（语言＋官方 topics），零 API 消耗——与 AI 那族（默认关）不同族。
    /// </summary>
    [ObservableProperty] private bool _autoTagEnabled = true;

    /// <summary>LoadFromStore 回灌初值期间抑制写盘与补跑（否则每次进设置页都重写一遍档、
    /// 还白跑一轮引擎——回灌不是用户表态）。</summary>
    private bool _suppressAutoTagApply;

    partial void OnAutoTagEnabledChanged(bool value)
    {
        if (_suppressAutoTagApply) return;
        _settings.SaveAutoTagEnabled(value);
        // 打开当场补跑一发（fire-and-forget）：引擎幂等＋重入闸，补跑无副作用；
        // 关掉不做任何事——已打上的标签是数据不是开关状态，关开关不删数据。
        if (!value) return;
        var tagger = App.Services.GetService(typeof(StarAutoTagger)) as StarAutoTagger;
        if (tagger is null) return;              // 设计期/异常态：开关照存，补跑跳过（下一轮同步会跑）
        _ = Task.Run(async () => await tagger.RunAsync(System.Threading.CancellationToken.None));
    }

    /// <summary>
    /// AI 语义分类腿开关（片356·P-311 第四刀·<b>默认关</b>）：本地启发式腿跑完后还零标签的 star，
    /// 同步后由 AI 兜底分类，建议进设置页 AI 栏的待应用预览等用户点头——AI 花钱，
    /// 口径与上面那颗零成本本地腿（缺省开）刻意相反。
    /// <para>打开<b>不补跑</b>（与本地腿的当场补跑刻意相反）：那一发要花钱，打开只表态，
    /// 下一轮同步后自然生效——静默烧 token 的补跑配不上「用户没看着」这四个字。</para>
    /// </summary>
    [ObservableProperty] private bool _autoTagAiEnabled = false;

    partial void OnAutoTagAiEnabledChanged(bool value)
    {
        if (_suppressAutoTagApply) return;       // 回灌不是表态（与本地腿同一把抑制闸）
        _settings.SaveAiStarClassifyEnabled(value);
    }
}
