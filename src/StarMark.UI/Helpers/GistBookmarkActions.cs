#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Integrations.GitHub;
using Windows.System;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「gist 收藏」的管理面与回执（片346·P-318 第二刀）：顶层 gist 收藏——gist 无 repo 宿主
/// （P-317 挂靠模型三处不成立），收藏住独立表，宿主是<b>两个入口开同一个面</b>：
/// 命令面板「收藏 gist」命令（<see cref="CommandPaletteCommands"/>）＋设置页清单卡按钮。
/// <para>宿主＝<see cref="CenteredDialog.ShowContentAsync"/>（issue 收藏管理面先例：外部居中窗口
/// ——按主题着色・可拖动・dedupeKey 防重；⛔ ContentDialog）。回执内联在对话框（管理面开着窗，
/// 反馈要在眼前）。一次性界面 ⛔ <see cref="Locale.Changed"/>：开窗那一刻念成品字（关掉重开
/// 即新语言句），不碰 LocaleSubscriptionPair 分母。解析/三态/幂等/真库 CRUD 全在引擎刀
/// （GistBookmark.cs・ItemRepository.Gists.cs・片345）。</para>
/// </summary>
public static class GistBookmarkActions
{
    /// <summary>
    /// 打开 gist 收藏管理面（清单＋贴 URL 收藏）。两个入口共用：命令面板与设置页清单卡
    /// ——同一颗动作同一句话（gist.palette），同一颗面（这里）。xamlRoot null（调用方还没
    /// 挂进树）就什么都不做——入口多一条，判据不许少一道（issue 收藏同款口径）。
    /// </summary>
    public static async Task ManageAsync(XamlRoot? xamlRoot)
    {
        if (xamlRoot is null) return;
        try
        {
            await ShowManagerAsync(xamlRoot);
        }
        catch (Exception ex)
        {
            // 坏数据/坏网络不许驱动崩报告（AnchorDate 铁律）：管理面打不开说一句，库里的收藏一根毫毛不动。
            StarLog.Error("打开 gist 收藏管理面失败", ex);
        }
    }

    private static async Task ShowManagerAsync(XamlRoot xamlRoot)
    {
        var services = App.Services;
        var repository = services.GetRequiredService<IItemRepository>();
        var client = services.GetRequiredService<GitHubClient>();

        var list = new StackPanel { Spacing = 4 };
        var emptyHint = new TextBlock
        {
            FontSize = 12, Opacity = 0.7, TextWrapping = TextWrapping.Wrap,
            Text = Locale.T("gist.list.empty"),
        };
        var urlBox = new TextBox { PlaceholderText = Locale.T("gist.list.hint") };
        var addButton = new Button { Content = Locale.T("gist.list.add") };
        var receipt = new TextBlock
        {
            FontSize = 12, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed,
        };

        // LauncherEx 的失败话是裸文案不是键——回执行收两路：键路（LocMessage 渲染）与裸话路。
        void ShowText(string text)
        {
            receipt.Text = text;
            receipt.Visibility = Visibility.Visible;
        }
        void Show(LocMessage message) => ShowText(message.Render());

        async Task RefreshAsync()
        {
            var rows = await repository.GetGistBookmarksAsync(CancellationToken.None);
            list.Children.Clear();
            emptyHint.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var bookmark in rows)
                list.Children.Add(BuildRow(bookmark, ShowText, () => RemoveAsync(bookmark)));
        }

        async Task RemoveAsync(GistBookmark bookmark)
        {
            // 删掉的反馈就是清单本身少了一行（回执留给「说不清结果」的那几步）。
            await repository.RemoveGistBookmarkAsync(bookmark.GistId, CancellationToken.None);
            await RefreshAsync();
        }

        async Task AddFromBoxAsync()
        {
            var parsed = GistUrlParser.TryParse(urlBox.Text);
            if (parsed is null)
            {
                Show(LocMessage.Of("gist.list.badUrl"));
                return;
            }
            var gist = parsed.Value;

            // 先记「已在不在」再问 GitHub：added/refreshed 两句按它分（收藏本身幂等——引擎 upsert）。
            var existing = await repository.GetGistBookmarksAsync(CancellationToken.None);
            var wasThere = existing.Any(b => string.Equals(b.GistId, gist.GistId, StringComparison.Ordinal));

            // 三态分句（引擎刀的裁决）：404 是合法答案（贴错/已删/别人的 secret gist 同 arm——
            // 调用方分不清也不需要分清）；「没问成」（403/429/5xx/坏回执）与「问过没有」两句话，
            // 把说不清的收进去＝给用户一条打不开的假收藏。
            var result = await client.GetGistAsync(gist, CancellationToken.None);
            if (result.Status == GistApiStatus.NotFound)
            {
                Show(LocMessage.Of("gist.list.notFound"));
                return;
            }
            if (result.Status != GistApiStatus.Ok)
            {
                Show(LocMessage.Of("gist.list.unavailable"));
                return;
            }

            // 只有 Ok 才落库（幂等在引擎 upsert，这一层 ⛔ 自写 SQL）。url 存规范形 hash 形
            // （owner 改名不受牵连——user 段早被解析器消费丢弃）；首收那拍 Unix 秒（重复收藏的
            // collected_at 由引擎 upsert 保住，这一层只递首收候选）。
            await repository.AddGistBookmarkAsync(new GistBookmark
            {
                GistId = gist.GistId,
                Url = $"https://gist.github.com/{gist.GistId}",
                Description = result.Description,
                Owner = result.Owner,
                IsPublic = result.IsPublic,
                FileNames = result.FileNames.ToList(),
                UpdatedAtUnix = result.UpdatedAtUnix,
                CollectedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            }, CancellationToken.None);

            Show(wasThere
                ? LocMessage.Of("gist.list.refreshed")
                : LocMessage.Of("gist.list.added"));
            urlBox.Text = string.Empty;
            await RefreshAsync();
        }

        addButton.Click += async (_, _) => await AddFromBoxAsync();
        urlBox.KeyDown += async (_, e) =>
        {
            if (e.Key == VirtualKey.Enter) await AddFromBoxAsync();
        };

        // 收藏区：TextBox 占满、按钮贴右（Grid 而非横向 StackPanel——后者不认 Stretch）。
        var addRow = new Grid { ColumnSpacing = 8 };
        addRow.ColumnDefinitions.Add(new ColumnDefinition());
        addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(urlBox, 0);
        Grid.SetColumn(addButton, 1);
        addRow.Children.Add(urlBox);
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
            LocMessage.Of("gist.list.title"),
            content,
            owner: WindowInterop.ResolveWindow(xamlRoot, App.MainWindow),
            dedupeKey: "gist-bookmarks",
            width: 540, height: 440,
            cancelText: LocMessage.Of("dialog.close"));
    }

    /// <summary>
    /// 清单一行：描述（无名 gist 念「（无名）」——description 可空是合法未知，⛔ 当坏数据）
    /// ＋secret 徽标（非公开时——收藏 secret gist 的是自己那颗，回执 public:false 的诚实读数）
    /// ＋✕ 移除。
    /// </summary>
    private static FrameworkElement BuildRow(
        GistBookmark bookmark, Action<string> showText, Func<Task> removeAsync)
    {
        // 主文字念描述；无名 gist 念占位句（占位句也是词表键——三语各一句，⛔ 硬编码「（无名）」）。
        var link = new HyperlinkButton
        {
            Content = new TextBlock
            {
                Text = string.IsNullOrEmpty(bookmark.Description)
                    ? Locale.T("gist.unnamed")
                    : bookmark.Description,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 340,
            },
        };

        // secret 徽标：public gist 是默认形态不标（主族默认，同 issue kind 徽标口径）；
        // secret 标出身——「这条链接别人打不开」是用户该一眼知道的事。
        FrameworkElement? secretSign = bookmark.IsPublic ? null : new TextBlock
        {
            FontSize = 11, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center,
            Text = Locale.T("gist.sign.secret"),
        };

        var removeButton = new Button
        {
            Content = new FontIcon { Glyph = "\uE711", FontSize = 12 },
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 30, MinHeight = 28,
            Padding = new Thickness(4, 2, 4, 2),
        };

        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(link);
        if (secretSign is not null) row.Children.Add(secretSign);
        row.Children.Add(removeButton);

        link.Click += async (_, _) =>
        {
            var failure = await LauncherEx.TryOpenAsync(bookmark.Url);
            if (failure is not null) showText(failure);
        };
        removeButton.Click += async (_, _) => await removeAsync();
        return row;
    }
}
