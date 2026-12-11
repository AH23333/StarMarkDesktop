#nullable enable
using CommunityToolkit.Mvvm.ComponentModel;
using StarMark.Core.Hotkeys;
using StarMark.Abstractions.I18n;

namespace StarMark.UI.ViewModels;

/// <summary>
/// SettingsPageViewModel 的这一段——截屏这一族的总开关（批次 RP，应发起人点名"需要将截屏功能总开关放入拓展功能设置页"）。
/// <para>按访问面拆出来的 partial：构造与跨段共用的字段住在主文件里；这一段自己的可观察状态（截屏总开关与状态行，连同回灌抑制位）与出口放在这一段，主文件只经它们回灌初值——"同一件事的那几条出口"聚在一处。</para>
/// </summary>
public partial class SettingsPageViewModel
{
    /// <summary>
    /// 截屏总开关（<b>默认开</b>）。关掉之后两件事同时发生：三条"发起框选"的全局热键<b>不再注册</b>
    /// （F1／F3 这类裸功能键交还给其它软件），托盘里那三项整条消失。
    /// <para><b>不</b>影响已经钉在桌面上的贴图，也不影响"显示／隐藏所有贴图""忽略鼠标"那两条——
    /// 它们管的是"图已经在那里"，而关掉一个功能不该顺手把用户桌上的东西变成拆不掉的。</para>
    /// </summary>
    [ObservableProperty] private bool _captureEnabled = true;

    /// <summary>开关当前含义的一句话（键位从当前绑定现取，界面不自己写"F1"）。</summary>
    [ObservableProperty] private LocMessage? _captureStatus;

    /// <summary>LoadFromStore 回灌初值期间抑制写盘（否则每次进设置页都重写一遍档，还会顺带重建托盘与重注册热键）。</summary>
    private bool _suppressCaptureApply;

    partial void OnCaptureEnabledChanged(bool value)
    {
        if (_suppressCaptureApply) return;
        _settings.SaveCaptureEnabled(value);
        // 托盘与热键注册表<b>当场</b>跟着改：不重启，也不要用户再去点一次「保存快捷键」——多一步就算缺陷。
        App.MainWindow?.ApplyTraySettings();
        CaptureStatus = BuildCaptureStatus();
    }

    /// <summary>
    /// 状态那一行要说的两件事：<b>哪三条入口没了</b>，以及<b>哪些东西不受影响</b>。
    /// <para>键位一律现取（<c>HotkeyText</c> 转发 <c>CanvasService.BindingText</c>，读的是真实绑定）——
    /// 把"F1"写死在说明里，用户改了键之后这句就成了假指引（同一族：批次 WM"界面不自己写中文"）。</para>
    /// </summary>
    private LocMessage? BuildCaptureStatus()
    {
        var capture = HotkeyText(HotkeyActions.ScreenCapture);
        var pin = HotkeyText(HotkeyActions.ScreenPin);
        var ocr = HotkeyText(HotkeyActions.ScreenOcr);
        // 三条键位走实参（它们与文化无关，且⛔ 抄进句子＝改了键这句就成假话，✅P-178 同一口径）
        return CaptureEnabled
            ? LocMessage.Of("settings.extend.captureOn", capture, pin, ocr)
            : LocMessage.Of("settings.extend.captureOff", capture, pin, ocr);
    }
}
