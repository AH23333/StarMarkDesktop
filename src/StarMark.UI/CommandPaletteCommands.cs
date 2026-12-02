#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace StarMark.UI;

/// <summary>一条面板命令：身份（＝词表键，键名即身份——本项目一贯「身份住键里」）＋图标字形。</summary>
public sealed record PaletteCommand(string Key, string Glyph);

/// <summary>面板里一行的形状：命令本体＋按当前语言现取的显示名（过滤那一刻取，⛔ 挂键——面板即开即关，换语言重开即新）。
/// ⚠ 顶层类型而非嵌套：x:Bind 的 x:DataType 对嵌套类型会生成 C# 源里非法的 <c>+</c> 语法。</summary>
public sealed record PaletteRow(PaletteCommand Cmd, string Title);

/// <summary>
/// 命令面板（Ctrl+K）的命令清单：<b>唯一出处</b>。这里是纯数据（身份＝词表键・图标），
/// 执行的 <c>switch</c> 住在 <see cref="MainWindow"/> 分部 <c>RunPaletteCommand</c> 里——
/// 谓词要触达主窗的 private 面（<c>DoSyncAsync</c>／主题循环），放进静态表就得把那些面掀成 public，
/// 清单随页长（导航八页之外还有的是要进来的命令），把主窗越掀越开⛔ 本刀的形状。
/// <para>命令名<b>全部复用现有键</b>（导航八颗 <c>nav.*</c>・设置 <c>tray.settings</c>・
/// 同步 <c>top.sync</c>・主题 <c>top.themeLabel</c>）——同一句话、同一语义，另立就是
/// 「同一颗命令两个名字，改一个漏一个」（片298 复用 <c>staleCountFailed</c> 同一口径）。</para>
/// <para>顺序即默认显示顺序（导航在前・与 NavView 同序），过滤只收窄不重排。</para>
/// </summary>
public static class CommandPaletteCommands
{
    public static readonly IReadOnlyList<PaletteCommand> All = new PaletteCommand[]
    {
        // ── 导航九页：键＝图标＝NavView 同一颗，路由交回 NavigateTo(tag) ──
        new("nav.tree", "\uE838"),
        new("nav.tags", "\uE8EC"),
        new("nav.activity", "\uE823"),
        new("nav.research", "\uE721"),   // 研究队列页（P-312 第三刀·片351）：图标与侧栏同一颗（E721=Search）
        new("nav.hidden", "\uE7B3"),
        new("nav.snapshot", "\uE787"),
        new("nav.clipboard", "\uE8CB"),
        new("nav.trending", "\uE735"),
        new("nav.rss", "\uE8A1"),
        // ── 主窗动作 ──
        new("tray.settings", "\uE713"),     // 设置页：与托盘那一项同一句话（tray.settings）
        new("top.sync", "\uE895"),          // 同步：与顶栏按钮同一句话（top.sync）
        new("top.themeLabel", "\uE790"),    // 主题循环：与顶栏 tooltip 同一句话（top.themeLabel）
        // ── 收藏动作（片346·P-318 第二刀）──
        new("gist.palette", "\uE71D"),      // gist 收藏：顶层 gist 无 repo 宿主——入口住命令面板（E71D=Link）
    };

    /// <summary>
    /// 命令键清单（身份・顺序即注册表顺序・片354 起）：设置页热键栏递给 <c>HotkeyActions.All</c>
    /// 生成 <c>palette.run:</c> 直达动作行——清单仍只此一份（这张表），热键栏那批行是它的投影。
    /// </summary>
    public static IReadOnlyList<string> Keys { get; } = All.Select(cmd => cmd.Key).ToList();
}
