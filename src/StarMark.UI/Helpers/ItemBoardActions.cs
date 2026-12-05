#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.UI.Boards;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「画板」的挂联管理面与回执（片397·P-336 ㉗「画板联动」）：条目卡右键 → 这颗条目挂着的板
/// 清单＋新起一块。研究某颗条目时画的板挂回这颗条目——「这块板是研究那颗条目时画的」，
/// 挂在条目上日后翻起来有处可查。
/// <para>宿主＝<see cref="CenteredDialog.ShowContentAsync"/>（ExcerptActions 先例：卡片发的弹窗
/// 一律外部居中窗口——按主题着色・可拖动・dedupeKey 防重；⛔ ContentDialog，那是设置页上下文的
/// 宿主）。回执内联在挂联面（管理面开着窗，反馈要在眼前）。</para>
/// <para><b>一次性界面 ⛔ <see cref="Locale.Changed"/></b>：开窗那一刻念成品字（关掉重开即新语言句），
/// 不碰 LocaleSubscriptionPair 分母。表结构与幂等语义在仓储刀（ItemBoard.cs・
/// ItemRepository.Boards.cs・schema v23）。</para>
/// <para><b>「新起一块」的顺序反不得</b>：先 <see cref="BoardsWindows.OpenNewSceneAsync"/> 拿真开窗
/// 的那颗板 id，再落库——预造一颗 id 传进去＝映射与画布各说各话（窗缺档静默新起时用的是它自己
/// 构造里那颗 id，调用方手里那颗谁也对不上）。「打开」只走
/// <see cref="BoardsWindows.OpenSceneAsync"/>（名册去重在那一头）；<b>缺档的板只给解除不给打开</b>
/// （「打开」那颗钮按 <see cref="BoardSceneStore.TryLoad"/> 的实话亮灭——缺档时
/// <c>OpenSceneAsync</c> 会静默新起一块空板，那正是这一面要堵的坏），行里照实说
/// 「盘上没有这块板」。</para>
/// </summary>
public static class ItemBoardActions
{
    /// <summary>
    /// 打开这颗条目的画板挂联面。入口判据（CanBoards）已挡住常规入口，这里再问一次是给
    /// 将来的快捷键/命令面板入口留的护栏——入口多一条，判据不许少一道
    /// （<see cref="ExcerptActions.ManageAsync"/> 同款口径）。
    /// </summary>
    public static async Task ManageAsync(XamlRoot? xamlRoot, ItemCardViewModel? vm)
    {
        if (xamlRoot is null) return;
        if (vm is null || vm.Id <= 0 || vm.IsLauncherMode) return;

        var repository = App.Services.GetRequiredService<IItemRepository>();
        try
        {
            await ShowManagerAsync(xamlRoot, vm, repository);
        }
        catch (Exception ex)
        {
            // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：挂联面打不开说一句，库里的挂联一根毫毛不动。
            StarLog.Error($"打开画板挂联面失败 (id={vm.Id})", ex);
        }
    }

    private static async Task ShowManagerAsync(
        XamlRoot xamlRoot,
        ItemCardViewModel vm,
        IItemRepository repository)
    {
        var newButton = new Button { Content = Locale.T("board.list.new") };

        var list = new StackPanel { Spacing = 6 };
        var emptyHint = new TextBlock
        {
            FontSize = 12, Opacity = 0.7, TextWrapping = TextWrapping.Wrap,
            Text = Locale.T("board.list.empty"),
        };
        var receipt = new TextBlock
        {
            FontSize = 12, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed,
        };

        void ShowText(string text)
        {
            receipt.Text = text;
            receipt.Visibility = Visibility.Visible;
        }
        void Show(LocMessage message) => ShowText(message.Render());

        async Task RefreshAsync()
        {
            var rows = await repository.GetItemBoardsAsync(vm.Id, CancellationToken.None);
            list.Children.Clear();
            emptyHint.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var board in rows)
                list.Children.Add(BuildRow(board,
                    onDisk: BoardSceneStore.TryLoad(board.SceneId, out _, out _, out _),
                    openAsync: () => BoardsWindows.OpenSceneAsync(board.SceneId),
                    removeAsync: () => RemoveAsync(board)));
        }

        async Task RemoveAsync(ItemBoard board)
        {
            // 解除的反馈就是清单本身少了一行（回执留给「说不清结果」的那几步）。双键删——
            // 板档与板那颗 items 行都不动：解除的是「归属」，不是板本身。
            await repository.RemoveItemBoardAsync(board.ItemId, board.SceneId, CancellationToken.None);
            await RefreshAsync();
        }

        async Task StartNewAsync()
        {
            // 先拿真开窗的那颗 id 再落库（类头那条顺序铁律）；UNIQUE 幂等锚挡重复挂，
            // 这里交去的每一颗都来自刚开的那一扇窗，天然不重。
            var sceneId = await BoardsWindows.OpenNewSceneAsync();
            await repository.AddItemBoardAsync(vm.Id, sceneId,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(), CancellationToken.None);
            var rows = await repository.GetItemBoardsAsync(vm.Id, CancellationToken.None);
            Show(LocMessage.Of("board.list.added", rows.Count));
            await RefreshAsync();
        }

        newButton.Click += async (_, _) => await StartNewAsync();

        var content = new StackPanel { Spacing = 10 };
        content.Children.Add(newButton);
        content.Children.Add(new ScrollViewer
        {
            Content = new StackPanel { Spacing = 6, Children = { list, emptyHint } },
            MaxHeight = 264, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        });
        content.Children.Add(receipt);

        await RefreshAsync();

        await CenteredDialog.ShowContentAsync(
            LocMessage.Of("board.list.title", vm.Title),
            content,
            owner: WindowInterop.ResolveWindow(xamlRoot, App.MainWindow),
            dedupeKey: "itemboards:" + vm.Id.ToString(),
            width: 520, height: 420,
            cancelText: LocMessage.Of("dialog.close"));
    }

    /// <summary>
    /// 清单一行：板 id（＝板档档名＝板那颗 items 行的 Title——用户在文件那边看到的与在这里
    /// 看到的是同一个东西）＋「打开」（缺档时亮灭并照实说一句 board.row.missing——
    /// <c>OpenSceneAsync</c> 对缺档会静默新起一块空板，那颗钮⛔ 在缺档时可点）＋✕ 解除。
    /// </summary>
    private static FrameworkElement BuildRow(
        ItemBoard board, bool onDisk, Func<Task> openAsync, Func<Task> removeAsync)
    {
        var idText = new TextBlock
        {
            FontSize = 12, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center,
            Text = board.SceneId,
        };

        FrameworkElement textCell = idText;
        if (!onDisk)
        {
            var missingHint = new TextBlock
            {
                FontSize = 11, Opacity = 0.65, TextWrapping = TextWrapping.Wrap,
                Text = Locale.T("board.row.missing"),
            };
            textCell = new StackPanel { Spacing = 2, Children = { idText, missingHint } };
        }

        var openButton = new Button
        {
            Content = Locale.T("board.row.open"),
            VerticalAlignment = VerticalAlignment.Center,
            IsEnabled = onDisk,
            Padding = new Thickness(8, 2, 8, 2),
        };

        var removeButton = new Button
        {
            Content = new FontIcon { Glyph = "\uE711", FontSize = 12 },
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 30, MinHeight = 28,
            Padding = new Thickness(4, 2, 4, 2),
        };

        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(textCell, 0);
        Grid.SetColumn(openButton, 1);
        Grid.SetColumn(removeButton, 2);
        row.Children.Add(textCell);
        row.Children.Add(openButton);
        row.Children.Add(removeButton);

        openButton.Click += async (_, _) => await openAsync();
        removeButton.Click += async (_, _) => await removeAsync();
        return row;
    }
}
