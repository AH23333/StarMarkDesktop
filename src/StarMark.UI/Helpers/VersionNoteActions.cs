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
/// 「版本锚定笔记」的管理面与回执（片375·P-329 ㉙「版本锚定笔记」）：star 卡右键 → 这颗 repo 的
/// 版本笔记清单＋钉笔记区。「v2.0 架构值得学」钉在版本上——版本是天然的记忆锚
/// （changelog/迁移指南都按版本说话），钉在版本上的笔记日后翻起来有处可查。
/// <para>宿主＝<see cref="CenteredDialog.ShowContentAsync"/>（EditNote/EditTags/issue 收藏先例：卡片发的
/// 弹窗一律外部居中窗口——按主题着色・可拖动・dedupeKey 防重；⛔ ContentDialog，那是设置页上下文的宿主）。
/// 回执内联在对话框（管理面开着窗，反馈要在眼前）。</para>
/// <para><b>一次性界面 ⛔ <see cref="Locale.Changed"/></b>：开窗那一刻念成品字（关掉重开即新语言句），
/// 不碰 LocaleSubscriptionPair 分母。业务键/幂等语义全在引擎刀（ReleaseNote.cs・ItemRepository.ReleaseNotes.cs）。
/// 版本输入框预填巡检已知的最新 tag（<see cref="IItemRepository.GetReleaseBaselineTagAsync"/>——
/// 「现在最新的版本是哪个」不用用户手打；没查过/没有 release＝空着，不拿猜测值硬凑）。</para>
/// </summary>
public static class VersionNoteActions
{
    /// <summary>
    /// 打开这颗 repo 条目的版本笔记管理面。入口判据（CanVersionNotes）已挡住常规入口，
    /// 这里再问一次是给将来的快捷键/命令面板入口留的护栏——入口多一条，判据不许少一道
    /// （<see cref="IssueBookmarkActions.ManageAsync"/> 同款口径）。
    /// </summary>
    public static async Task ManageAsync(XamlRoot? xamlRoot, ItemCardViewModel? vm)
    {
        if (xamlRoot is null) return;
        if (vm is null || vm.Id <= 0 || vm.Type != ItemType.GitHubStar) return;

        var repository = App.Services.GetRequiredService<IItemRepository>();
        try
        {
            await ShowManagerAsync(xamlRoot, vm, repository);
        }
        catch (Exception ex)
        {
            // 坏数据/坏库不许驱动崩报告（AnchorDate 铁律）：管理面打不开说一句，库里的笔记一根毫毛不动。
            StarLog.Error($"打开版本笔记管理面失败 (id={vm.Id})", ex);
        }
    }

    private static async Task ShowManagerAsync(
        XamlRoot xamlRoot,
        ItemCardViewModel vm,
        IItemRepository repository)
    {
        var list = new StackPanel { Spacing = 4 };
        var emptyHint = new TextBlock
        {
            FontSize = 12, Opacity = 0.7, TextWrapping = TextWrapping.Wrap,
            Text = Locale.T("vnote.list.empty"),
        };

        // 版本输入框预填巡检已知的最新 tag（没查过/没有 release＝空着——诚实空，不猜）。
        var knownTag = await repository.GetReleaseBaselineTagAsync(vm.Id, CancellationToken.None);
        var tagBox = new TextBox { PlaceholderText = Locale.T("vnote.list.tagHint"), MinWidth = 120, Text = knownTag ?? string.Empty };
        var noteBox = new TextBox { PlaceholderText = Locale.T("vnote.list.noteHint") };
        var addButton = new Button { Content = Locale.T("vnote.list.add") };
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
            var rows = await repository.GetReleaseNotesAsync(vm.Id, CancellationToken.None);
            list.Children.Clear();
            emptyHint.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var note in rows)
                list.Children.Add(BuildRow(note, () => RemoveAsync(note)));
        }

        async Task RemoveAsync(ReleaseNote note)
        {
            // 删掉的反馈就是清单本身少了一行（回执留给「说不清结果」的那几步）。
            await repository.RemoveReleaseNoteAsync(note.ItemId, note.Tag, CancellationToken.None);
            await RefreshAsync();
        }

        async Task AddFromBoxAsync()
        {
            var tag = tagBox.Text.Trim();
            var note = noteBox.Text.Trim();
            if (tag.Length == 0 || note.Length == 0)
            {
                Show(LocMessage.Of("vnote.list.badInput"));
                return;
            }

            // 先记「已在不在」再落库：added/refreshed 两句按它分（钉本身幂等——引擎 upsert）。
            // 全清单 Any 判——重钉的不一定是「最近动的那条」（updated_at 降序只排最新在前）。
            var existing = await repository.GetReleaseNotesAsync(vm.Id, CancellationToken.None);
            var wasThere = existing.Any(n => n.Tag == tag);

            await repository.UpsertReleaseNoteAsync(new ReleaseNote
            {
                ItemId = vm.Id,
                Tag = tag,
                Note = note,
                UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            }, CancellationToken.None);

            Show(wasThere
                ? LocMessage.Of("vnote.list.refreshed", tag)
                : LocMessage.Of("vnote.list.added", tag));
            tagBox.Text = string.Empty;
            noteBox.Text = string.Empty;
            await RefreshAsync();
        }

        addButton.Click += async (_, _) => await AddFromBoxAsync();
        noteBox.KeyDown += async (_, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Enter) await AddFromBoxAsync();
        };

        // 钉笔记区：tag 框＋笔记框占满、按钮贴右（Grid 而非横向 StackPanel——后者不认 Stretch）。
        var addRow = new Grid { ColumnSpacing = 8 };
        addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        addRow.ColumnDefinitions.Add(new ColumnDefinition());
        addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(tagBox, 0);
        Grid.SetColumn(noteBox, 1);
        Grid.SetColumn(addButton, 2);
        addRow.Children.Add(tagBox);
        addRow.Children.Add(noteBox);
        addRow.Children.Add(addButton);

        var content = new StackPanel { Spacing = 10 };
        content.Children.Add(new ScrollViewer
        {
            Content = new StackPanel { Spacing = 6, Children = { list, emptyHint } },
            MaxHeight = 264, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        });
        content.Children.Add(addRow);
        content.Children.Add(receipt);

        await RefreshAsync();

        await CenteredDialog.ShowContentAsync(
            LocMessage.Of("vnote.list.title", vm.Title),
            content,
            owner: WindowInterop.ResolveWindow(xamlRoot, App.MainWindow),
            dedupeKey: "version-notes:" + vm.Id.ToString(),
            width: 560, height: 440,
            cancelText: LocMessage.Of("dialog.close"));
    }

    /// <summary>
    /// 清单一行：版本 tag（粗体——锚就是锚，念得出分量）＋笔记正文（可换行——用户手写的长句
    /// 不许被 ✂ 截掉）＋✕ 移除。
    /// </summary>
    private static FrameworkElement BuildRow(ReleaseNote note, Func<Task> removeAsync)
    {
        var tagText = new TextBlock
        {
            FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Opacity = 0.85,
            VerticalAlignment = VerticalAlignment.Center,
            Text = note.Tag,
        };

        var noteText = new TextBlock
        {
            FontSize = 12, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center,
            Text = note.Note,
        };

        var removeButton = new Button
        {
            Content = new FontIcon { Glyph = "\uE711", FontSize = 12 },
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 30, MinHeight = 28,
            Padding = new Thickness(4, 2, 4, 2),
        };

        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(tagText, 0);
        Grid.SetColumn(noteText, 1);
        Grid.SetColumn(removeButton, 2);
        row.Children.Add(tagText);
        row.Children.Add(noteText);
        row.Children.Add(removeButton);

        removeButton.Click += async (_, _) => await removeAsync();
        return row;
    }
}
