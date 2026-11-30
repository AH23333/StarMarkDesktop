#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「清理重复 star」的逐对选择弹窗（片327·P-319 第五刀）。用户裁决＝<b>一次列表全呈上</b>：
/// 全部候选对一屏列出，每对勾「留哪颗」，一次提交——⛔ 一键全清（App 只提供入口与工具，
/// 每对去留是用户的裁量，与巡检卡「成因没探清不删」同一拍板谱系）。
/// <para>承载走 <see cref="CenteredDialog.ShowContentAsync"/>（同一套去重/主题/拖拽/Esc 语义），
/// 每对三颗 <see cref="RadioButton"/>（同容器互斥）：<b>跳过这对（默认）</b>／留 fork／留上游。
/// 默认全跳过＝没有勾就一项不动；关闭窗口或 Esc 返回 null（等同全跳过，但连提交都不发生）。</para>
/// <para>弹窗只收集选择，<b>不执行任何 unstar</b>——执行（逐对调 GitHub、失败记账、回执）
/// 住 ViewModel 那一侧（<c>SettingsPageViewModel.StarHygiene</c>），与「弹窗不碰库」同一分工。</para>
/// </summary>
public static class StarMergeCleanDialog
{
    /// <summary>一对候选的勾选结果。</summary>
    public enum PairChoice
    {
        /// <summary>跳过这对（默认）：两颗都不动。</summary>
        Skip = 0,
        /// <summary>留 fork：把上游那颗从 GitHub 取消 star。</summary>
        KeepFork = 1,
        /// <summary>留上游：把 fork 那颗从 GitHub 取消 star。</summary>
        KeepUpstream = 2,
    }

    /// <summary>去重键：同一时刻只允许一个清理弹窗（重复点按钮置顶已有窗口、丢弃本次请求）。</summary>
    private const string DedupeKey = "clean-star-merges";

    /// <summary>
    /// 列出全部候选对并收集每对的选择。返回 null＝取消/关闭（一项也不动）；
    /// 非 null＝与 <paramref name="pairs"/> 等长的选择数组（未勾选的对为 <see cref="PairChoice.Skip"/>）。
    /// </summary>
    public static async Task<IReadOnlyList<PairChoice>?> ShowAsync(
        IReadOnlyList<ForkMergeFinding> pairs, Window? owner = null)
    {
        if (pairs.Count == 0) return null;

        var choices = new List<PairChoice>(pairs.Count);
        var list = new StackPanel { Spacing = 16 };
        for (var i = 0; i < pairs.Count; i++)
        {
            // for 的循环变量在闭包里是共享的——每对拷一份下标，别让所有 Radio 写进同一格。
            var idx = i;
            var pair = pairs[i];
            choices.Add(PairChoice.Skip);
            // 三颗 Radio 同一父容器内互斥（不设 GroupName：每对各自一个容器，跨对不串台）。
            var skip = new RadioButton { IsChecked = true };
            LocText.SetMessage(skip, LocMessage.Of("settings.extend.mergeSkip"));
            var keepFork = new RadioButton();
            LocText.SetMessage(keepFork, LocMessage.Of("settings.extend.mergeKeepFork", pair.ForkFullName));
            var keepUpstream = new RadioButton();
            LocText.SetMessage(keepUpstream, LocMessage.Of("settings.extend.mergeKeepUpstream", pair.UpstreamFullName));
            skip.Checked += (_, _) => choices[idx] = PairChoice.Skip;
            keepFork.Checked += (_, _) => choices[idx] = PairChoice.KeepFork;
            keepUpstream.Checked += (_, _) => choices[idx] = PairChoice.KeepUpstream;
            list.Children.Add(new StackPanel { Spacing = 4, Children = { skip, keepFork, keepUpstream } });
        }

        var intro = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.85, FontSize = 13 };
        LocText.SetMessage(intro, LocMessage.Of("settings.extend.mergeCleanBody"));
        var scroller = new ScrollViewer
        {
            Content = list,
            VerticalScrollMode = ScrollMode.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollMode = ScrollMode.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0, 10, 4, 0),
        };
        var content = new StackPanel { Children = { intro, scroller } };

        var result = await CenteredDialog.ShowContentAsync(
            LocMessage.Of("settings.extend.mergeCleanTitle"),
            content, owner,
            dedupeKey: DedupeKey,
            width: 520,
            height: Math.Clamp(300 + pairs.Count * 118, 380, 640),
            primaryText: LocMessage.Of("settings.extend.mergeCleanGo"),
            cancelText: LocMessage.Of("dialog.cancel"));

        return result == CenteredDialog.HostedDialogResult.Committed ? choices : null;
    }
}
