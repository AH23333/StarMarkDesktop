#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using StarMark.Abstractions;
using StarMark.Abstractions.Ai;
using StarMark.Abstractions.Feed;
using StarMark.Core.Feed;
using StarMark.Abstractions.Trending;
using StarMark.Core.Appearance;
using StarMark.Core.Hotkeys;
using StarMark.Core.Performance;
using StarMark.Integrations.Weather;
using StarMark.UI.Services;   // 热键注册投影要问"此刻的会话态"（架构方案 §6.1，投影只有这一处）

namespace StarMark.UI.Helpers;

/// <summary>
/// SettingsStore 的这一段——外观与材质那组设置：主题、磁吸、背衬、透明度、材质强度（组件与主窗各自一套）。
/// <para>按访问面拆出来的 partial：<b>不持有任何状态</b>——字段与构造都住在主文件里，这里只放"同一件事的那几条出口"，好让主文件回到能一眼看完的尺寸。</para>
/// </summary>
public sealed partial class SettingsStore
{

    public ThemePreference LoadTheme() => Load() is { } d && Enum.IsDefined(typeof(ThemePreference), d.Theme)
        ? (ThemePreference)d.Theme
        : ThemePreference.Default;

    public void SaveTheme(ThemePreference pref)
    {
        var d = Load() ?? new SettingsData();
        d.Theme = (int)pref;
        Save(d);
    }

    /// <summary>
    /// 主题色（批次 WI-81，用户裁「当前系统主题色只能选择两种」⇒ 加一颗自定义）。
    /// 交回设置档里那颗原文；<b>认不认得由 <c>AppPalette.ParseArgb</c> 判</b>，⛔ 在这颗里凑一颗颜色顶上。
    /// </summary>
    public string? LoadThemeAccent() => Load() is { } d ? d.ThemeAccent : null;

    /// <summary>落那颗 hex；<c>null</c>＝改回「随系统强调色」（照实写 null，读者读到的是「没设过」）。</summary>
    public void SaveThemeAccent(string? hex)
    {
        var d = Load() ?? new SettingsData();
        d.ThemeAccent = hex;
        Save(d);
    }

    /// <summary>组件边缘磁吸总开关（默认开启）。关闭后拖动/缩放都不再自动贴合。</summary>
    public bool LoadWidgetSnapEnabled() => Load() is { } d ? d.WidgetSnapEnabled ?? true : true;

    public void SaveWidgetSnapEnabled(bool enabled)
    {
        var d = Load() ?? new SettingsData();
        d.WidgetSnapEnabled = enabled;
        Save(d);
    }

    /// <summary>磁吸对齐间距（逻辑像素，默认与范围都在 <see cref="AppearanceSettingsPolicy"/>）：两组件贴合时保留的间隙。</summary>
    public int LoadWidgetSnapSpacing()
        => Load() is { } d && d.WidgetSnapSpacing is { } v
            ? AppearanceSettingsPolicy.NormalizeSnapSpacing(v)
            : AppearanceSettingsPolicy.SnapSpacingDefault;

    public void SaveWidgetSnapSpacing(int px)
    {
        var d = Load() ?? new SettingsData();
        d.WidgetSnapSpacing = AppearanceSettingsPolicy.NormalizeSnapSpacing(px);
        Save(d);
    }

    /// <summary>磁吸吸附强度＝进入吸附阈值（逻辑像素，默认与范围同上）：越大越早吸附。</summary>
    public int LoadWidgetSnapStrength()
        => Load() is { } d && d.WidgetSnapStrength is { } v
            ? AppearanceSettingsPolicy.NormalizeSnapStrength(v)
            : AppearanceSettingsPolicy.SnapStrengthDefault;

    public void SaveWidgetSnapStrength(int px)
    {
        var d = Load() ?? new SettingsData();
        d.WidgetSnapStrength = AppearanceSettingsPolicy.NormalizeSnapStrength(px);
        Save(d);
    }

    /// <summary>
    /// 组件窗口背景材质（默认亚克力）。
    /// 注意：旧版 settings.json 没有该字段（WidgetBackdrop 为 null），
    /// 此处必须先取值的空合并结果再校验枚举，绝不能直接对可空值取 .Value
    /// （历史 bug：先 `Enum.IsDefined(typeof(...), d.WidgetBackdrop ?? 0)` 通过后再 `d.WidgetBackdrop!.Value`
    /// 会对 null 解包，抛 "Nullable object must have a value"，导致设置页导航与组件显示直接崩溃）。
    /// </summary>
    public WidgetBackdropKind LoadWidgetBackdrop()
    {
        if (Load() is { } d && d.WidgetBackdrop is { } raw
            && Enum.IsDefined(typeof(WidgetBackdropKind), raw))
            return (WidgetBackdropKind)raw;
        return WidgetBackdropKind.Acrylic;
    }

    public void SaveWidgetBackdrop(WidgetBackdropKind kind)
    {
        var d = Load() ?? new SettingsData();
        d.WidgetBackdrop = (int)kind;
        Save(d);
    }

    /// <summary>组件背景不透明度（默认与范围见 <see cref="AppearanceSettingsPolicy"/>）。越接近 1 越不透明。</summary>
    public double LoadWidgetOpacity()
    {
        if (Load() is { } d && d.WidgetOpacity is > 0)
            return AppearanceSettingsPolicy.NormalizeOpacity(d.WidgetOpacity.Value);
        return AppearanceSettingsPolicy.OpacityDefault;
    }

    public void SaveWidgetOpacity(double opacity)
    {
        var d = Load() ?? new SettingsData();
        d.WidgetOpacity = AppearanceSettingsPolicy.NormalizeOpacity(opacity);
        Save(d);
    }

    /// <summary>主窗口背景不透明度（独立于组件）。从未单设则回落到组件不透明度（升级观感不变）。</summary>
    public double LoadMainWindowOpacity()
    {
        if (Load() is { } d && d.MainWindowOpacity is > 0)
            return AppearanceSettingsPolicy.NormalizeOpacity(d.MainWindowOpacity.Value);
        return LoadWidgetOpacity();
    }

    public void SaveMainWindowOpacity(double opacity)
    {
        var d = Load() ?? new SettingsData();
        d.MainWindowOpacity = AppearanceSettingsPolicy.NormalizeOpacity(opacity);
        Save(d);
    }

    /// <summary>毛玻璃材质浓度（默认 0.65）。批次 K（全材质改走扁平背衬画笔）删掉「材质浓度」滑杆、
    /// 各材质改用固定性格之后，这一口不再有消费方（值仍随 <see cref="SettingsData"/> 往返保存）；
    /// 从前的语义是"控制亚克力的染色/光亮度，值越大越「实」"。</summary>
    public double LoadWidgetMaterialIntensity()
    {
        if (Load() is { } d && d.WidgetMaterialIntensity is >= 0)
            return AppearanceSettingsPolicy.NormalizeMaterialIntensity(d.WidgetMaterialIntensity.Value);
        return AppearanceSettingsPolicy.MaterialIntensityDefault;
    }

    public void SaveWidgetMaterialIntensity(double intensity)
    {
        var d = Load() ?? new SettingsData();
        d.WidgetMaterialIntensity = AppearanceSettingsPolicy.NormalizeMaterialIntensity(intensity);
        Save(d);
    }

    /// <summary>主窗口是否跟随同样的半透明材质（默认开启）。</summary>
    public bool LoadMainWindowTranslucent() => Load() is { } d ? d.MainWindowTranslucent ?? true : true;

    public void SaveMainWindowTranslucent(bool enabled)
    {
        var d = Load() ?? new SettingsData();
        d.MainWindowTranslucent = enabled;
        Save(d);
    }

    /// <summary>
    /// 主窗口背景材质（独立于组件）。新配置直接读 <see cref="SettingsData.MainWindowBackdrop"/>；
    /// 旧配置（从未单设过主窗材质、只有「主窗口使用同一材质」布尔）按原语义迁移：
    /// 开关开 → 沿用组件材质，关 → 实色不透明（None）。这样升级后主窗口观感与升级前完全一致。
    /// </summary>
    public WidgetBackdropKind LoadMainWindowBackdrop()
    {
        if (Load() is { } d && d.MainWindowBackdrop is { } raw
            && Enum.IsDefined(typeof(WidgetBackdropKind), raw))
            return (WidgetBackdropKind)raw;
        return LoadMainWindowTranslucent() ? LoadWidgetBackdrop() : WidgetBackdropKind.None;
    }

    public void SaveMainWindowBackdrop(WidgetBackdropKind kind)
    {
        var d = Load() ?? new SettingsData();
        d.MainWindowBackdrop = (int)kind;
        // 同步写旧布尔，保证仍以 MainWindowTranslucent 读取的历史路径（若有）语义不漂移。
        d.MainWindowTranslucent = kind != WidgetBackdropKind.None;
        Save(d);
    }
}
