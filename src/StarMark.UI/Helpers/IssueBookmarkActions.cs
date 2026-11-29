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
using StarMark.Abstractions.Trending;
using StarMark.Integrations.GitHub;
using StarMark.UI.ViewModels;
using Windows.System;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「issue 收藏」的管理面与回执（片318·P-317 第二刀）：star 卡右键 → 这颗 repo 的收藏清单＋贴 URL 收藏。
/// 研究某项目时遇到的那些值得长期追的 issue/PR，GitHub 自身 repo 级 star 有、issue 级收藏无＝真缺口。
/// <para>宿主＝<see cref="CenteredDialog.ShowContentAsync"/>（EditNote/EditTags/Preview 先例：卡片发的
/// 弹窗一律外部居中窗口——按主题着色・可拖动・dedupeKey 防重；⛔ ContentDialog，那是设置页上下文的宿主）。
/// 回执内联在对话框（管理面开着窗，反馈要在眼前）；研究队列那种「点了菜单就完事」的动作才走主窗全局通知栏。</para>
/// <para><b>一次性界面 ⛔ <see cref="Locale.Changed"/></b>：开窗那一刻念成品字（关掉重开即新语言句），
/// 不碰 LocaleSubscriptionPair 分母。收藏判据/幂等/三态语义全在引擎刀（IssueBookmark.cs・ItemRepository.Issues.cs）。</para>
/// </summary>
public static class IssueBookmarkActions
{
    /// <summary>
    /// 打开这颗 repo 条目的 issue 收藏管理面。入口判据（CanBookmarkIssues）已挡住常规入口，
    /// 这里再问一次是给将来的快捷键/命令面板入口留的护栏——入口多一条，判据不许少一道
    /// （<see cref="ItemResearchActions.EnqueueAsync"/> 同款口径）。
    /// </summary>
    public static async Task ManageAsync(XamlRoot? xamlRoot, ItemCardViewModel? vm)
    {
        if (xamlRoot is null) return;
        if (vm is null || vm.Id <= 0 || vm.Type != ItemType.GitHubStar) return;

        var services = App.Services;
        var repository = services.GetRequiredService<IItemRepository>();
        var client = services.GetRequiredService<GitHubClient>();
        try
        {
            await ShowManagerAsync(xamlRoot, vm, repository, client);
        }
        catch (Exception ex)
        {
            // 坏数据/坏网络不许驱动崩报告（AnchorDate 铁律）：管理面打不开说一句，库里的收藏一根毫毛不动。
            StarLog.Error($"打开 issue 收藏管理面失败 (id={vm.Id})", ex);
        }
    }

    private static async Task ShowManagerAsync(
        XamlRoot xamlRoot,
        ItemCardViewModel vm,
        IItemRepository repository,
        GitHubClient client)
    {
        // 条目的 repo 身份：star 行的副标题＝repo 全名（Normalize 收口大小写/末尾斜杠）。
        // 比不出的回落放行——条目身份数据坏不许拦住收藏，归属检查是护栏不是闸门。
        var repoFullName = GitHubRepoId.Normalize(vm.Subtitle);

        var list = new StackPanel { Spacing = 4 };
        var emptyHint = new TextBlock
        {
            FontSize = 12, Opacity = 0.7, TextWrapping = TextWrapping.Wrap,
            Text = Locale.T("issue.list.empty"),
        };
        var urlBox = new TextBox { PlaceholderText = Locale.T("issue.list.hint") };
        var addButton = new Button { Content = Locale.T("issue.list.add") };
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
            var rows = await repository.GetIssueBookmarksAsync(vm.Id, CancellationToken.None);
            list.Children.Clear();
            emptyHint.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var bookmark in rows)
                list.Children.Add(BuildRow(bookmark, ShowText, () => RemoveAsync(bookmark)));
        }

        async Task RemoveAsync(IssueBookmark bookmark)
        {
            // 删掉的反馈就是清单本身少了一行（回执留给「说不清结果」的那几步）。
            await repository.RemoveIssueBookmarkAsync(bookmark.ItemId, bookmark.Kind, bookmark.Number, CancellationToken.None);
            await RefreshAsync();
        }

        async Task AddFromBoxAsync()
        {
            var parsed = IssueUrlParser.TryParse(urlBox.Text);
            if (parsed is null)
            {
                Show(LocMessage.Of("issue.list.badUrl"));
                return;
            }
            var issue = parsed.Value;

            // 归属检查：挂错行的收藏点开是别人的仓库（owner/repo 与条目身份 OrdinalIgnoreCase 比对）。
            if (repoFullName is not null
                && !GitHubRepoId.Comparer.Equals(issue.Owner + "/" + issue.Repo, repoFullName))
            {
                Show(LocMessage.Of("issue.list.foreign"));
                return;
            }

            // 先记「已在不在」再问 GitHub：added/refreshed 两句按它分（收藏本身幂等——引擎 upsert）。
            var existing = await repository.GetIssueBookmarksAsync(vm.Id, CancellationToken.None);
            var wasThere = existing.Any(b => b.Kind == issue.Kind && b.Number == issue.Number);

            // 主查询按门分发（片321 起）：issue/PR 走 issues 端点（PR 同端点应答），
            // discussion 走 GraphQL（discussions 没有 REST 端点——GetDiscussionAsync 单管）；
            // kind 以 URL 入口为准的钉子不动，回执形状两边一致（三态＋title/state/author）。
            var result = issue.Kind == IssueBookmarkKind.Discussion
                ? await client.GetDiscussionAsync(issue, CancellationToken.None)
                : await client.GetIssueAsync(issue, CancellationToken.None);
            if (result.Status == IssueApiStatus.NotFound)
            {
                Show(LocMessage.Of("issue.list.notFound"));   // 404 是合法答案：编号贴错/已删/仓库不可见
                return;
            }
            if (result.Status != IssueApiStatus.Ok)
            {
                Show(LocMessage.Of("issue.list.unavailable")); // 没问成≠问过没有：⛔ 把说不清的收进去
                return;
            }

            // PR merged 追问（片319·P-317 第三刀）：closed 的 PR「合并了还是被拒了」issues 端点不说——
            // pulls 端点补问；open 的 PR 不问（open 必未合并，问也是白付配额）。
            // fail-open：追问失败不拦收藏（主体信息已到手，State 存 issues 端点原值）——
            // 只有 Ok 且 merged 才改写为规范形 "merged"。
            var state = result.State ?? string.Empty;
            if (issue.Kind == IssueBookmarkKind.PullRequest && state == "closed")
            {
                var merge = await client.GetPullMergeAsync(issue, CancellationToken.None);
                if (merge.Status == IssueApiStatus.Ok && merge.Merged) state = "merged";
            }

            await repository.AddIssueBookmarkAsync(new IssueBookmark
            {
                ItemId = vm.Id,
                Kind = issue.Kind,
                Number = issue.Number,
                Url = issue.CanonicalUrl,
                Title = result.Title ?? string.Empty,
                State = state,
                Author = result.Author,
                CollectedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            }, CancellationToken.None);

            Show(wasThere
                ? LocMessage.Of("issue.list.refreshed")
                : LocMessage.Of("issue.list.added", issue.Number));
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
            LocMessage.Of("issue.list.title", repoFullName ?? vm.Title),
            content,
            owner: WindowInterop.ResolveWindow(xamlRoot, App.MainWindow),
            dedupeKey: "issue-bookmarks:" + vm.Id.ToString(),
            width: 540, height: 440,
            cancelText: LocMessage.Of("dialog.close"));
    }

    /// <summary>
    /// 清单一行：#编号＋标题（点击开规范形网址——<see cref="LauncherEx.TryOpenAsync"/>，带协议闸门与
    /// 失败话）＋kind 徽标（片321 起：非主族标出身——PR/讨论，issue 主族不标＝主族默认）＋状态签
    /// （四臂：closed／merged／answered／open——片319 起 merged、片321 起 answered 是规范值；
    /// 没给状态就不占这格——诚实空）＋✕ 移除。
    /// </summary>
    private static FrameworkElement BuildRow(
        IssueBookmark bookmark, Action<string> showText, Func<Task> removeAsync)
    {
        var link = new HyperlinkButton
        {
            Content = new TextBlock
            {
                Text = $"#{bookmark.Number}  {bookmark.Title}",
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 340,
            },
        };

        // kind 徽标（片321 起）：清单三族（issue/PR/讨论）视觉不可分是既有缺口，非主族加徽标
        // ——PR→「PR」・讨论→「讨论」，issue 主族不标（主族默认，同 GitHub 自家 UI 的简化形）。
        TextBlock? kindSign = null;
        if (bookmark.Kind == IssueBookmarkKind.PullRequest || bookmark.Kind == IssueBookmarkKind.Discussion)
        {
            kindSign = new TextBlock
            {
                FontSize = 11, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center,
                Text = bookmark.Kind == IssueBookmarkKind.PullRequest
                    ? Locale.T("issue.kind.pr")
                    : Locale.T("issue.kind.discussion"),
            };
        }

        // 状态签四臂（片321 起）：closed→已关闭・merged→已合并（pulls 端点 merged:true 的规范形）・
        // answered→已解决（GraphQL isAnswered:true 的规范形——已选定答案比 closed 更具体的结局）・
        // 其余非空→开放（防御式近亲收）；空→不出现（不猜近亲也不虚报）。
        TextBlock? stateSign = null;
        if (!string.IsNullOrEmpty(bookmark.State))
        {
            stateSign = new TextBlock
            {
                FontSize = 11, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center,
                Text = Locale.T(bookmark.State switch
                {
                    "closed" => "issue.state.closed",
                    "merged" => "issue.state.merged",
                    "answered" => "issue.state.answered",
                    _ => "issue.state.open",
                }),
            };
        }

        var removeButton = new Button
        {
            Content = new FontIcon { Glyph = "\uE711", FontSize = 12 },
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 30, MinHeight = 28,
            Padding = new Thickness(4, 2, 4, 2),
        };

        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(link);
        if (kindSign is not null) row.Children.Add(kindSign);
        if (stateSign is not null) row.Children.Add(stateSign);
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
