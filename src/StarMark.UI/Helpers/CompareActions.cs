#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「对比研究」的翻转回执与对比面（片374·P-328 第二刀）：同类 repo 选型场景——卡片菜单把候选
/// 一颗颗攒进选择篮（<see cref="MainViewModel.Compare"/>，上限 4），工具栏「对比」打开这里的
/// 并排对比卡（语言/活跃度/license 三根腿＋星数）。
/// <para>宿主＝<see cref="CenteredDialog.ShowContentAsync"/>（EditNote/EditTags/issue 收藏先例：
/// 卡片发的弹窗一律外部居中窗口——按主题着色・可拖动・dedupeKey 防重；⛔ ContentDialog）。
/// 翻转回执走主窗全局通知栏（<see cref="MainWindow.ShowCompareNotice"/>）——star 卡跨页面复用，
/// 「点了菜单就完事」的动作与回执必须全局可见。</para>
/// <para><b>一次性界面 ⛔ <see cref="Locale.Changed"/></b>：开窗那一刻念成品字（关掉重开即新语言句），
/// 不碰 LocaleSubscriptionPair 分母。</para>
/// <para>license 那一格的取舍在 <see cref="GitHubStarMeta.LicenseDisplay"/>（第一刀裁决：住数据模型层，
/// ⛔ 在这里第二份）；活跃度档名词表六键唯一主人（<see cref="ActivityNames"/>），这里只念不裁；
/// 缺数据的格子念「—」（诚实空，⛔ 借别的词假装有值）。</para>
/// </summary>
public static class CompareActions
{
    /// <summary>对比面的四行读数行标（语言/活跃度/许可证/星数）——词表键按行序排死，⛔ 运行时拼。</summary>
    private static readonly string[] RowKeys =
    {
        "compare.row.language",
        "compare.row.activity",
        "compare.row.license",
        "compare.row.stars",
    };

    /// <summary>
    /// 翻转一颗条目的在篮状态（卡片菜单「加入/移出对比」）。三态回执：加入（带在篮数）／移出／
    /// 篮满（篮不动，回执说满）。篮的选择态只有 MainViewModel 那一份，这里 ⛔ 另存。
    /// </summary>
    public static void Toggle(ItemCardViewModel vm)
    {
        // 虚拟行（热榜候选 Id=0）与启动器模式不进篮：菜单项的显隐判据（CanCompare）已挡住常规入口，
        // 这里再问一次是给将来的快捷键/命令面板入口留的护栏——入口多一条，判据不许少一道
        // （ItemResearchActions.EnqueueAsync 同款口径）。
        if (vm is null || vm.Id <= 0 || vm.Type != ItemType.GitHubStar) return;

        var main = App.Services.GetRequiredService<MainViewModel>();
        var result = main.ToggleCompare(vm.Id);
        App.MainWindow?.ShowCompareNotice(
            result switch
            {
                CompareToggleResult.Added => InfoBarSeverity.Success,
                CompareToggleResult.Removed => InfoBarSeverity.Informational,
                _ => InfoBarSeverity.Warning,
            },
            result switch
            {
                CompareToggleResult.Added => LocMessage.Of("compare.added", main.Compare.Count),
                CompareToggleResult.Removed => LocMessage.Of("compare.removed"),
                _ => LocMessage.Of("compare.full"),
            },
            4000);
    }

    /// <summary>
    /// 打开并排对比卡（工具栏「对比」按钮）。列＝选择篮里的条目（加入顺序），行＝三根腿＋星数；
    /// 列头带 ✕ 移除单颗（即时重建），底部主按钮＝「清空对比」（Committed 才清）。
    /// 没攒够两项不摆只列一头的「对比卡」——那不是对比，是明细：念提示。
    /// </summary>
    public static async Task ShowAsync()
    {
        var services = App.Services;
        var main = services.GetRequiredService<MainViewModel>();
        var repository = services.GetRequiredService<IItemRepository>();
        try
        {
            var content = new StackPanel { Spacing = 8 };

            async Task RefreshAsync()
            {
                content.Children.Clear();
                // 篮里的 id 按加入顺序逐颗取行：行没了（同步删掉）顺手从篮里清掉，对比面不摆空列。
                var items = new List<Item>();
                foreach (var id in main.Compare.Ids.ToArray())
                {
                    var item = await repository.GetByIdAsync(id, CancellationToken.None);
                    if (item is null || item.Type != ItemType.GitHubStar)
                    {
                        main.RemoveCompare(id);
                        continue;
                    }
                    items.Add(item);
                }

                if (items.Count < 2)
                {
                    content.Children.Add(new TextBlock
                    {
                        Text = Locale.T("compare.hint"),
                        Opacity = 0.75,
                        TextWrapping = TextWrapping.Wrap,
                    });
                    return;
                }

                content.Children.Add(new ScrollViewer
                {
                    Content = BuildGrid(main, items, RefreshAsync),
                    MaxHeight = 320,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                });
            }

            await RefreshAsync();

            var committed = await CenteredDialog.ShowContentAsync(
                LocMessage.Of("compare.title"),
                content,
                owner: App.MainWindow,
                dedupeKey: "compare",
                width: 760, height: 420,
                primaryText: LocMessage.Of("compare.clear"),
                cancelText: LocMessage.Of("dialog.close"));
            if (committed == CenteredDialog.HostedDialogResult.Committed) main.ClearCompare();
        }
        catch (Exception ex)
        {
            // 坏数据不许驱动崩报告（AnchorDate 铁律）：对比面打不开说一句，选择篮一根毫毛不动。
            StarLog.Error("打开对比面失败", ex);
        }
    }

    /// <summary>
    /// 对比面主体：标签列＋每颗条目一列的网格。列头＝repo 全名（粗体换行）＋✕ 移除；
    /// 行＝四行读数（缺数据的格子念「—」）。行标词表键唯一主人在 <see cref="RowKeys"/>。
    /// </summary>
    private static Grid BuildGrid(MainViewModel main, IReadOnlyList<Item> items, Func<Task> refreshAsync)
    {
        var grid = new Grid { ColumnSpacing = 12, RowSpacing = 8 };

        // 列：标签列（Auto，贴住内容）＋每颗条目一列（均分，最小宽防挤成竖条）。
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        foreach (var _ in items)
            grid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = new GridLength(1, GridUnitType.Star),
                MinWidth = 150,
            });

        // 行：列头行＋四行读数。
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        foreach (var _ in RowKeys)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // 行标（第 0 列，跳过列头行）。
        for (var r = 0; r < RowKeys.Length; r++)
        {
            var label = new TextBlock
            {
                Text = Locale.T(RowKeys[r]),
                Opacity = 0.65,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetRow(label, r + 1);
            Grid.SetColumn(label, 0);
            grid.Children.Add(label);
        }

        for (var c = 0; c < items.Count; c++)
        {
            var item = items[c];
            var meta = GitHubStarExtra.TryRead(item);
            var column = c + 1;

            // 列头：repo 全名（粗体换行）＋✕ 移除单颗（移除后整面重建——列跟着篮走）。
            var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            header.Children.Add(new TextBlock
            {
                Text = meta?.FullName is { Length: > 0 } fullName ? fullName : item.Title,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 210,
            });
            var removeButton = new Button
            {
                Content = new FontIcon { Glyph = "\uE711", FontSize = 12 },
                Padding = new Thickness(4, 2, 4, 2),
                MinWidth = 0, MinHeight = 0,
                VerticalAlignment = VerticalAlignment.Top,
            };
            removeButton.Click += async (_, _) =>
            {
                main.RemoveCompare(item.Id);
                await refreshAsync();
            };
            header.Children.Add(removeButton);
            Grid.SetRow(header, 0);
            Grid.SetColumn(header, column);
            grid.Children.Add(header);

            // 四行读数：缺数据的格子念「—」（诚实空）；license 取舍与活跃度档名都是别人的主人，这里只念。
            // StarsCount 是 long?（payload 没给＝null）——pattern 一并接住 null 与 0（「—」），Grouped 只见 long。
            var values = new[]
            {
                meta?.Language is { Length: > 0 } language ? language : "—",
                ActivityNames.NameOf(RepoActivityProfile.Classify(item, now)).Render(),
                meta?.LicenseDisplay is { Length: > 0 } license ? license : "—",
                item.StarsCount is long stars && stars > 0 ? "★ " + NumberText.Grouped(stars) : "—",
            };
            for (var r = 0; r < values.Length; r++)
            {
                var cell = new TextBlock
                {
                    Text = values[r],
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                Grid.SetRow(cell, r + 1);
                Grid.SetColumn(cell, column);
                grid.Children.Add(cell);
            }
        }

        return grid;
    }
}
