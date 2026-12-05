#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「摘抄」的管理面与回执（片384·P-336 ㉗「摘抄关联」）：条目卡右键 → 这颗条目的摘抄清单＋
/// 从剪贴板贴入。研究某项目时复制的关键代码片段挂条目——「这段就是当时想抄下来的那句」，
/// 挂在条目上日后翻起来有处可查。
/// <para>宿主＝<see cref="CenteredDialog.ShowContentAsync"/>（VersionNote/EditNote/EditTags 先例：
/// 卡片发的弹窗一律外部居中窗口——按主题着色・可拖动・dedupeKey 防重；⛔ ContentDialog，那是设置页
/// 上下文的宿主）。回执内联在对话框（管理面开着窗，反馈要在眼前）。</para>
/// <para><b>一次性界面 ⛔ <see cref="Locale.Changed"/></b>：开窗那一刻念成品字（关掉重开即新语言句），
/// 不碰 LocaleSubscriptionPair 分母。表结构与幂等语义在引擎刀（ItemExcerpt.cs・
/// ItemRepository.Excerpts.cs・schema v20）。</para>
/// <para>读剪贴板走 <b>WinRT 前台口径</b>（<c>Clipboard.GetContent()</c>——用户点「贴入」令读一次）：
/// 剪贴板基建的后台监听（ClipboardWatcher 的 AddClipboardFormatListener）是 Integrations 那条
/// Win32 管道，管实时监听；这里是用户令的前台读，两口径不混。「自动挂」（片390·P-336 余刀）已由
/// 监听管道联动落地：本面那颗「复制时自动摘抄」开关收拢 watcher 的臂（单焦点），别处复制的文本
/// 在历史记上那一帧之后自动挂到这颗条目（<c>ClipboardExcerpt</c> 裁决链——闸门与本面手贴同一套）。</para>
/// </summary>
public static class ExcerptActions
{
    /// <summary>
    /// 打开这颗条目的摘抄管理面。入口判据（CanExcerpts）已挡住常规入口，这里再问一次是给
    /// 将来的快捷键/命令面板入口留的护栏——入口多一条，判据不许少一道
    /// （<see cref="VersionNoteActions.ManageAsync"/> 同款口径）。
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
            // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：管理面打不开说一句，库里的摘抄一根毫毛不动。
            StarLog.Error($"打开摘抄管理面失败 (id={vm.Id})", ex);
        }
    }

    private static async Task ShowManagerAsync(
        XamlRoot xamlRoot,
        ItemCardViewModel vm,
        IItemRepository repository)
    {
        var pasteButton = new Button { Content = Locale.T("excerpt.list.paste") };

        var list = new StackPanel { Spacing = 6 };
        var emptyHint = new TextBlock
        {
            FontSize = 12, Opacity = 0.7, TextWrapping = TextWrapping.Wrap,
            Text = Locale.T("excerpt.list.empty"),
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

        // 自动摘抄开关（片390·P-336 余刀「自动挂」）：收拢/放开 watcher 那条臂——
        // 「正在研究谁」的上下文就是这颗开关：开着＝这颗条目是当前研究焦点（单焦点，
        // 再开另一颗＝顶掉这一颗，最后令生效）。初始态照臂现值贴（另一颗面板开着也能对得上）。
        var watcher = App.Services.GetRequiredService<StarMark.Integrations.Clipboard.ClipboardWatcher>();
        var autoToggle = new CheckBox
        {
            Content = Locale.T("excerpt.auto.label"),
            IsChecked = watcher.AutoExcerptItemId == vm.Id,
        };
        var autoHint = new TextBlock
        {
            FontSize = 11, Opacity = 0.65, TextWrapping = TextWrapping.Wrap,
            Text = Locale.T("excerpt.auto.hint"),
        };
        autoToggle.Checked += (_, _) => ArmAutoExcerpt();
        autoToggle.Unchecked += (_, _) => DisarmAutoExcerpt();

        void ArmAutoExcerpt()
        {
            watcher.AutoExcerptItemId = vm.Id;
            // 剪贴板历史没开＝臂收拢了但这一轮挂不上（监听窗口不存在）。照实说——
            // ⛔ 静默替用户开历史（那是隐私功能的开关，只能用户自己在设置页开）。
            Show(watcher.IsRunning
                ? LocMessage.Of("excerpt.auto.armed")
                : LocMessage.Of("excerpt.auto.historyOff"));
        }

        void DisarmAutoExcerpt()
        {
            // 只收自己那颗的臂：臂在别的条目上时这里不动它（单焦点换人是 Checked 那边的事）。
            if (watcher.AutoExcerptItemId == vm.Id) watcher.AutoExcerptItemId = 0;
            Show(LocMessage.Of("excerpt.auto.disarmed"));
        }

        async Task RefreshAsync()
        {
            var rows = await repository.GetItemExcerptsAsync(vm.Id, CancellationToken.None);
            list.Children.Clear();
            emptyHint.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var excerpt in rows)
                list.Children.Add(BuildRow(excerpt,
                    () => CopyBackAsync(excerpt),
                    () => RemoveAsync(excerpt)));
        }

        async Task RemoveAsync(ItemExcerpt excerpt)
        {
            // 删掉的反馈就是清单本身少了一行（回执留给「说不清结果」的那几步）。双键删——
            // 只凭 id 删会把别的条目的同名段一起带走（RemoveItemExcerptAsync 的签名防线）。
            await repository.RemoveItemExcerptAsync(excerpt.ItemId, excerpt.Id, CancellationToken.None);
            await RefreshAsync();
        }

        async Task PasteFromClipboardAsync()
        {
            // WinRT 前台读（用户点「贴入」令读一次）：Clipboard.GetContent() 偶发被别的进程
            // 占着（COM 竞态），按「没读出文本」走，不算错到要关窗。
            string? raw = null;
            try
            {
                var view = Windows.ApplicationModel.DataTransfer.Clipboard.GetContent();
                if (view.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.Text))
                    raw = await view.GetTextAsync();
            }
            catch (Exception ex)
            {
                StarLog.Warn($"读剪贴板失败 (id={vm.Id})：{ex.Message}");
            }

            var content = (raw ?? string.Empty).Trim();
            if (content.Length == 0)
            {
                Show(LocMessage.Of("excerpt.list.clipboardEmpty"));
                return;
            }
            if (content.Length > ExcerptPolicy.MaxChars)
            {
                // 摘抄是「关键代码片段」不是「整档搬运」——超线拒收（回执告诉上限），
                // ⛔ 静默截断：用户以为存全了，翻出来只有半句，比拒收糟糕得多。
                Show(LocMessage.Of("excerpt.list.tooLong", ExcerptPolicy.MaxChars));
                return;
            }

            var existing = await repository.GetItemExcerptsAsync(vm.Id, CancellationToken.None);
            if (existing.Any(e => e.Content == content))
            {
                // 一段挂过就够——重复贴同一段不另起一行（清单会变成同一段刷屏）。
                Show(LocMessage.Of("excerpt.list.duplicate"));
                return;
            }

            await repository.AddItemExcerptAsync(vm.Id, content,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(), CancellationToken.None);
            var rows = await repository.GetItemExcerptsAsync(vm.Id, CancellationToken.None);
            Show(LocMessage.Of("excerpt.list.added", rows.Count));
            await RefreshAsync();
        }

        async Task CopyBackAsync(ItemExcerpt excerpt)
        {
            // 先登记回声再写剪贴板（ItemCardActions 复制链接同款）：不登记的话，开着剪贴板
            // 历史时「复制回一次」会被自己再记一条。顺序不能反——写入是同步的，登记慢了
            // 就可能已被采集读到。Flush 不省：用户点了「复制」就该在剪贴板里，不靠应用还活着。
            App.NoteClipboardOwnWrite(excerpt.Content);
            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetText(excerpt.Content);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
            Windows.ApplicationModel.DataTransfer.Clipboard.Flush();
            Show(LocMessage.Of("excerpt.list.copied"));
        }

        pasteButton.Click += async (_, _) => await PasteFromClipboardAsync();

        var content = new StackPanel { Spacing = 10 };
        content.Children.Add(autoToggle);
        content.Children.Add(autoHint);
        content.Children.Add(pasteButton);
        content.Children.Add(new ScrollViewer
        {
            Content = new StackPanel { Spacing = 6, Children = { list, emptyHint } },
            MaxHeight = 264, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        });
        content.Children.Add(receipt);

        await RefreshAsync();

        await CenteredDialog.ShowContentAsync(
            LocMessage.Of("excerpt.list.title", vm.Title),
            content,
            owner: WindowInterop.ResolveWindow(xamlRoot, App.MainWindow),
            dedupeKey: "excerpts:" + vm.Id.ToString(),
            width: 520, height: 420,
            cancelText: LocMessage.Of("dialog.close"));
    }

    /// <summary>
    /// 清单一行：摘抄正文（可换行——多行代码不许被 ✂ 截成半句；竖向限高剪裁＋tooltip 全文——
    /// 十几行的片段也要一行放得下，翻清单看的是「有哪些」，点「复制」拿的才是全文）＋
    /// 复制回（整段原文回剪贴板）＋✕ 移除。
    /// </summary>
    private static FrameworkElement BuildRow(ItemExcerpt excerpt, Func<Task> copyAsync, Func<Task> removeAsync)
    {
        var text = new TextBlock
        {
            FontSize = 12, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center,
            MaxHeight = 72, TextTrimming = TextTrimming.Clip,
            Text = excerpt.Content,
        };
        ToolTipService.SetToolTip(text, excerpt.Content);

        var copyButton = new Button
        {
            Content = new FontIcon { Glyph = "\uE8C8", FontSize = 12 },
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 30, MinHeight = 28,
            Padding = new Thickness(4, 2, 4, 2),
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
        Grid.SetColumn(text, 0);
        Grid.SetColumn(copyButton, 1);
        Grid.SetColumn(removeButton, 2);
        row.Children.Add(text);
        row.Children.Add(copyButton);
        row.Children.Add(removeButton);

        copyButton.Click += async (_, _) => await copyAsync();
        removeButton.Click += async (_, _) => await removeAsync();
        return row;
    }
}
