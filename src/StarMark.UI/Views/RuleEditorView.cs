#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.UI;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.UI.Helpers;

namespace StarMark.UI.Views;

/// <summary>
/// 规则编辑器（⑭·片330·P-320 第二刀）：一扇独立窗，规则的增删改全住这里（用户三裁：
/// 独立窗口／列表＋JSON／完整增删改）。设置页那一卡只留「立即运行」与这扇窗的门把手
/// （<c>settings.extend.rulesManage</c>）。
/// <para><b>为什么是 JSON 框</b>：条件支持嵌套 AND/OR（<see cref="RuleCondition"/> 里
/// conditions 套 conditions），表单罩不住嵌套组——JSON 是它的诚实形状。保存前先过解析门
/// （与 <see cref="StarMark.Data.RuleRepository"/> 同一套 <c>JsonSerializerOptions</c>），
/// 坏 JSON ⛔ 落库；引擎那侧「坏 JSON 跳过」是兜底，⛔ 是编辑器的放行条。</para>
/// <para><b>台账跟着规则走</b>（RuleRepository 文件头那句口径在这一刀落地）：改了条件/动作＝
/// 想重来，仓储的 <c>UpdateRuleAsync</c> 同事务清这条规则的 rule_runs；只改名/启停不清；
/// 删规则连台账一起删（外键开着，不清必撞）。</para>
/// <para><b>为什么保留原生窗框</b>（与 <see cref="WidgetAppearanceEditor"/> 的无框浮层不同裁处）：
/// JSON 编辑要缩放窗——无框窗得自带拖拽/圆角/置顶三件互操作，而这一扇是「编辑器」不是「浮层」，
/// 原生标题栏（标题/关闭/可缩放）全都要。</para>
/// <para><b>换语言</b>：标签/按钮/勾选框走 <see cref="LocText"/>（常驻族自动重贴）；每张卡的回执
/// 与窗口级坏消息是「键＋实参」的 <see cref="LocMessage"/>，换语言那一刻由本窗自己订阅
/// <c>Locale.Changed</c> 重贴（自己的节拍里没有语言——坑表 #386 那一族；挂 <see cref="Show"/>、
/// 摘在 <see cref="Window.Closed"/>，成对）。</para>
/// <para><b>片331 打磨刀（UI/UX）</b>：空态行挂树（此前建了、切了可见性、没挂进可视树——
/// 清单空时永远不显示，真伤）；回执分色（错误＝红・成功＝绿）；出错回执把焦点带给出错的框；
/// Ctrl＋S 保存<b>焦点所在</b>那张卡；JSON 框 Tab＝缩进两空格（Ctrl/Shift＋Tab 仍走焦点路——
/// ⛔ 把打字的人锁死在框里）；保存进行中按钮禁用（双击＝新卡两行 INSERT）；未落库那张卡的
/// 「删除」钮读作「丢弃这张」（丢的是草稿，不是库里的行——保存成功才改口「删除」）；
/// 窗口最小尺寸钳制（780×640 可缩，但缩不穿 560×420 的地板）。</para>
/// </summary>
public static class RuleEditorView
{
    /// <summary>窗名册（BoardsWindows 先例）：编辑器只此一扇——已开就把它唤到前台，
    /// ⛔ 第二扇（两扇窗各编辑各的＝同一张表两份互相覆盖的改稿）。</summary>
    private static Window? _open;

    /// <summary>
    /// 打开（或唤起已开的那一扇）规则编辑器。规则清单从 DI 里那颗与引擎共用的
    /// <see cref="StarMark.Data.RuleRepository"/> 单例拿——同库同表，⛔ 第二份仓储口径。
    /// </summary>
    public static void Show(Window? owner)
    {
        if (_open is not null)
        {
            try { _open.Activate(); } catch { /* 已关未及摘名册 */ }
            return;
        }

        var rules = App.Services.GetService(typeof(StarMark.Data.RuleRepository)) as StarMark.Data.RuleRepository;

        var win = new Window();
        // 窗口标题只许交 LocText 的第二张名单（坑表 #338：Window 不是 DependencyObject）。
        // 复用设置页那一卡的标题键：同一件东西一个名字，⛔ 第二份措辞。
        LocText.SetWindowTitle(win, "settings.extend.rulesTitle");

        // 换语言那一刻要重贴的「键＋实参」回执（见 RebuildWords）：标签按钮不在内——那族走 LocText 自己重贴
        var wordRefreshers = new List<Action>();
        var cards = new List<Card>();

        // ── 顶栏：新增按钮（右对齐——「先看见能加」再看见清单） ──
        var addBtn = new Button { Padding = new Thickness(14, 6, 14, 6), CornerRadius = new CornerRadius(6) };
        LocText.SetKey(addBtn, "rules.editor.add");
        var topBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Children = { addBtn },
        };

        // ── 窗口级坏消息（读库失败/DI 未就绪）：与卡级回执分开——它说的是「整扇窗的事」 ──
        var windowStatus = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush("TextFillColorSecondaryBrush", Colors.Gray),
            Visibility = Visibility.Collapsed,
        };
        LocMessage? windowMsg = null;
        void SetWindowMessage(LocMessage msg)
        {
            windowMsg = msg;
            // 窗口级的坏消息是错误族＝红（片331 分色；MainWindow.Status 同款刷子）
            windowStatus.Foreground = Brush("SystemFillColorCriticalBrush", Colors.Red);
            LocText.SetMessage(windowStatus, msg);
            windowStatus.Visibility = Visibility.Visible;
        }
        wordRefreshers.Add(() => { if (windowMsg is not null) LocText.SetMessage(windowStatus, windowMsg); });

        // ── 清单：每条规则一张卡；空态那一行只有清单真空时才见 ──
        var listHost = new StackPanel { Spacing = 12 };
        var emptyHint = new TextBlock
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 28, 0, 4),
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brush("TextFillColorSecondaryBrush", Colors.Gray),
            Visibility = Visibility.Collapsed,
        };
        LocText.SetKey(emptyHint, "rules.editor.empty");
        // 真伤修复（片331）：这行此前建了、RefreshEmptyHint 也切了它的可见性，却从没挂进可视树——
        // 清单空时用户看见的是一片空白，「点新增建第一条」那句指路话永远出不了屏。
        listHost.Children.Add(emptyHint);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = listHost,
            Margin = new Thickness(0, 10, 0, 0),
        };

        var root = new Grid
        {
            Padding = new Thickness(20, 16, 20, 16),
            Background = Brush("ApplicationPageBackgroundThemeBrush", Colors.Black),
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
            },
            Children = { topBar, windowStatus, scroll },
        };
        Grid.SetRow(topBar, 0);
        Grid.SetRow(windowStatus, 1);
        Grid.SetRow(scroll, 2);

        void RefreshEmptyHint()
            => emptyHint.Visibility = cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // ── 卡级回执：写进信箱那颗（键＋实参），换语言按它重贴；成色跟着对错走（片331 分色） ──
        void SetCardStatus(Card c, LocMessage msg, bool error)
        {
            c.Status = msg;
            c.StatusIsError = error;
            c.StatusText.Foreground = Brush(
                error ? "SystemFillColorCriticalBrush" : "SystemFillColorSuccessBrush",
                error ? Colors.Red : Colors.Green);
            LocText.SetMessage(c.StatusText, msg);
            c.StatusText.Visibility = Visibility.Visible;
        }

        /// <summary>保存那一按的门：先名字、后 JSON、最后才落库——坏 JSON ⛔ 落库是本刀的裁处。
        /// 出错时焦点跟着错走（片331）：缺名→名称框、坏 JSON→出错的那段；保存进行中按钮禁用
        /// （双击＝新卡两行 INSERT）。</summary>
        async Task SaveAsync(Card c)
        {
            var name = c.NameBox.Text.Trim();
            if (name.Length == 0)
            {
                SetCardStatus(c, LocMessage.Of("rules.editor.nameMissing"), true);
                c.FocusName();
                return;
            }
            var (bad, badBox) = FirstJsonError(c.ConditionsBox.Text, c.ActionsBox.Text, c.ConditionsBox, c.ActionsBox);
            if (bad is not null)
            {
                SetCardStatus(c, LocMessage.Of("rules.editor.badJson", bad), true);
                badBox?.Focus(FocusState.Keyboard);
                return;
            }
            c.SaveBtn.IsEnabled = false;
            try
            {
                if (c.Id == 0)
                {
                    c.Id = await rules!.AddRuleAsync(name, c.IsChecked, c.ConditionsBox.Text, c.ActionsBox.Text);
                    // 落了库，那张卡就不再是草稿——「丢弃这张」改口「删除」（同一颗钮，词跟着语义走）
                    LocText.SetKey(c.DeleteBtn, "rules.editor.delete");
                }
                else
                    await rules!.UpdateRuleAsync(c.Id, name, c.IsChecked, c.ConditionsBox.Text, c.ActionsBox.Text);
                c.Snapshot();
                SetCardStatus(c, LocMessage.Of("rules.editor.saved"), false);
            }
            catch (Exception ex)
            {
                StarLog.Error("规则编辑器：保存失败", ex);
                SetCardStatus(c, LocMessage.Of("rules.editor.saveFailed", ex.Message), true);
            }
            finally
            {
                c.SaveBtn.IsEnabled = true;
            }
        }

        async Task DeleteAsync(Card c)
        {
            // 新卡还没落库：只有「丢掉没保存的改动」这一件事要确认
            if (c.Id != 0)
            {
                var yes = await CenteredDialog.ConfirmAsync(
                    LocMessage.Of("rules.editor.deleteConfirmTitle"),
                    LocMessage.Of("rules.editor.deleteConfirmBody"),
                    owner: win);
                if (!yes) return;
                try { await rules!.DeleteRuleAsync(c.Id); }
                catch (Exception ex)
                {
                    StarLog.Error("规则编辑器：删除失败", ex);
                    SetCardStatus(c, LocMessage.Of("rules.editor.deleteFailed", ex.Message), true);
                    return;
                }
            }
            else if (c.IsDirty())
            {
                var discard = await CenteredDialog.ConfirmAsync(
                    LocMessage.Of("rules.editor.dirtyTitle"),
                    LocMessage.Of("rules.editor.dirtyBody"),
                    owner: win);
                if (!discard) return;
            }
            cards.Remove(c);
            listHost.Children.Remove(c.Root);
            RefreshEmptyHint();
        }

        // ── 建一张卡（读面来的行或「新增」那一按的空模板都走这一颗） ──
        Card AddCard(long id, string name, bool enabled, string conditionsJson, string actionsJson)
        {
            var nameLabel = MakeLabel("rules.editor.name");
            var nameBox = new TextBox { MinWidth = 180, MaxWidth = 320 };
            nameBox.Text = name;

            var enabledBox = new CheckBox { Margin = new Thickness(12, 0, 0, 0) };
            LocText.SetKey(enabledBox, "rules.editor.enabled");
            enabledBox.IsChecked = enabled;

            var deleteBtn = new Button { Margin = new Thickness(12, 0, 0, 0), CornerRadius = new CornerRadius(6) };
            // 未落库那张卡的这颗钮语义是「丢掉这张草稿」不是「删库里的行」——词跟着语义走（片331）；
            // 保存成功后 SaveAsync 里改口「删除」。
            LocText.SetKey(deleteBtn, id == 0 ? "rules.editor.discard" : "rules.editor.delete");

            var head = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Auto },
                },
                Children = { nameLabel, nameBox, enabledBox, deleteBtn },
            };
            Grid.SetColumn(nameLabel, 0);
            Grid.SetColumn(nameBox, 1);
            Grid.SetColumn(enabledBox, 2);
            Grid.SetColumn(deleteBtn, 3);

            var condLabel = MakeLabel("rules.editor.conditions");
            var condBox = MakeJsonBox(conditionsJson, 72);

            var actLabel = MakeLabel("rules.editor.actions");
            var actBox = MakeJsonBox(actionsJson, 56);

            var saveBtn = new Button { Padding = new Thickness(14, 5, 14, 5), CornerRadius = new CornerRadius(6) };
            LocText.SetKey(saveBtn, "rules.editor.save");
            var statusText = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0),
                Foreground = Brush("TextFillColorSecondaryBrush", Colors.Gray),
                Visibility = Visibility.Collapsed,
            };
            var foot = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                },
                Children = { saveBtn, statusText },
            };
            Grid.SetColumn(saveBtn, 0);
            Grid.SetColumn(statusText, 1);

            var body = new StackPanel
            {
                Spacing = 8,
                Children = { head, condLabel, condBox, actLabel, actBox, foot },
            };
            var cardRoot = new Border
            {
                BorderThickness = new Thickness(1),
                BorderBrush = Brush("CardStrokeColorDefaultBrush", Colors.Gray),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 12, 14, 12),
                Child = body,
            };

            var card = new Card(cardRoot, nameBox, enabledBox, condBox, actBox, saveBtn, deleteBtn, statusText) { Id = id };
            card.Snapshot();
            wordRefreshers.Add(() => { if (card.Status is not null) LocText.SetMessage(card.StatusText, card.Status); });

            // 落库成功后的「已保存」是张旧回执——用户一改字就该退场（停在屏上＝谎报现状）；
            // 错误族不清：红字还在指出错的那段（片331）。
            nameBox.TextChanged += (_, _) => card.ClearTransientStatus();
            condBox.TextChanged += (_, _) => card.ClearTransientStatus();
            actBox.TextChanged += (_, _) => card.ClearTransientStatus();
            enabledBox.Checked += (_, _) => card.ClearTransientStatus();
            enabledBox.Unchecked += (_, _) => card.ClearTransientStatus();

            saveBtn.Click += (_, _) => _ = SaveAsync(card);
            deleteBtn.Click += (_, _) => _ = DeleteAsync(card);

            cards.Add(card);
            listHost.Children.Add(cardRoot);
            return card;
        }

        addBtn.Click += (_, _) =>
        {
            // 新卡模板：空条件组（空组＝false，匹配零条——安全）＋空动作表
            AddCard(0, string.Empty, true, "{\"logic\":\"AND\",\"conditions\":[]}", "[]");
            RefreshEmptyHint();
            cards[^1].FocusName();
        };

        // ── 读面（DI 缺→复用设置页那句；读库失败→窗口级坏消息，卡照旧能加） ──
        async Task LoadAsync()
        {
            if (rules is null)
            {
                SetWindowMessage(LocMessage.Of("settings.extend.rulesUnavailable"));
                return;
            }
            try
            {
                var rows = await rules.ListRulesAsync();
                foreach (var row in rows)
                    AddCard(row.Id, row.Name, row.Enabled, row.ConditionsJson, row.ActionsJson);
            }
            catch (Exception ex)
            {
                StarLog.Error("规则编辑器：读库失败", ex);
                SetWindowMessage(LocMessage.Of("rules.editor.loadFailed", ex.Message));
            }
            RefreshEmptyHint();
        }

        // ── 关窗的脏确认：AppWindow.Closing 先拦（e.Cancel），确认丢弃后才真关 ──
        var closingConfirmed = false;
        async Task ConfirmCloseAsync()
        {
            if (cards.Any(c => c.IsDirty()))
            {
                var discard = await CenteredDialog.ConfirmAsync(
                    LocMessage.Of("rules.editor.dirtyTitle"),
                    LocMessage.Of("rules.editor.dirtyBody"),
                    owner: win);
                if (!discard) return;
            }
            closingConfirmed = true;
            try { win.Close(); } catch { /* 已关 */ }
        }
        win.AppWindow.Closing += (s, e) =>
        {
            if (closingConfirmed) return;
            e.Cancel = true;                        // 先拦住，确认丢弃后再放行——Esc/关闭钮走同一条路
            _ = ConfirmCloseAsync();
        };

        // 焦点所在的那张卡（片331）：沿可视树上溯认卡根——Ctrl＋S 保存的是「用户正在看的那张」，
        // ⛔ 猜「最后一张」（清单一长，焦点与清单尾各有各的主）
        Card? FocusedCard()
        {
            var focused = root.XamlRoot is null ? null : Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(root.XamlRoot) as DependencyObject;
            while (focused is not null)
            {
                var hit = cards.FirstOrDefault(c => ReferenceEquals(c.Root, focused));
                if (hit is not null) return hit;
                focused = VisualTreeHelper.GetParent(focused);
            }
            return null;
        }

        // Esc＝关窗（与关闭钮同一套脏确认）；Ctrl＋S＝保存焦点所在那张卡（与保存钮同一条路）
        root.KeyDown += (s, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Escape)
            {
                e.Handled = true;
                _ = ConfirmCloseAsync();
            }
            else if (e.Key == Windows.System.VirtualKey.S && IsCtrlDown())
            {
                var card = FocusedCard();
                if (card is not null)
                {
                    e.Handled = true;
                    _ = SaveAsync(card);
                }
            }
        };

        // 换语言：标签/按钮走 LocText 自动重贴；「键＋实参」的回执那一族由这里按信箱重贴
        void RebuildWords()
        {
            foreach (var paste in wordRefreshers) paste();
        }
        Locale.Changed += RebuildWords;
        win.Closed += (_, _) =>
        {
            Locale.Changed -= RebuildWords;         // 与上面成对：订阅挂的是静态事件，窗关了不摘＝永远活着
            _open = null;
        };
        _open = win;

        // ── 挂载：ThemeManager.Apply 必须在 Content 设好之后（Content 为 null 时是空操作）──
        win.Content = root;
        try { ThemeManager.Apply(win, new SettingsStore().LoadTheme()); } catch { }
        // 登记进弹窗主题同步表：主界面运行期切深浅色不会传导到独立顶层窗口，须由 CenteredDialog 统一重刷
        CenteredDialog.TrackForThemeSync(win);

        var scale = WindowInterop.GetScale(win);
        const double W = 780, H = 640;
        var w = (int)(W * scale);
        var h = (int)(H * scale);
        var work = owner is null ? WindowInterop.GetWorkArea(win) : WindowInterop.GetWorkArea(owner);
        var x = work.X + Math.Max(0, (work.Width - w) / 2);
        var y = work.Y + Math.Max(0, (work.Height - h) / 2);
        win.AppWindow.MoveAndResize(new RectInt32(x, y, w, h));

        // 窗口地板（片331）：AppWindow 没有原生最小尺寸一说，缩穿 560×420（按缩放折算）这里钳回——
        // 780×640 是开窗尺，不是枷锁；但缩成 unusable 那一路必须有人拦。
        win.AppWindow.Changed += (s, e) =>
        {
            if (!e.DidSizeChange) return;
            var minW = (int)(560 * scale);
            var minH = (int)(420 * scale);
            var sz = win.AppWindow.Size;
            if (sz.Width < minW || sz.Height < minH)
                win.AppWindow.Resize(new SizeInt32(Math.Max(sz.Width, minW), Math.Max(sz.Height, minH)));
        };

        win.Activate();
        _ = LoadAsync();
    }

    /// <summary>保存前的解析门（与 <see cref="StarMark.Data.RuleRepository"/> 同一套配置：
    /// 大小写不敏感/跳注释/容尾逗号——两边的「合法」必须说得通同一句话）。
    /// 返回 (第一条错, 出错的那颗框)——null＝两段都合法；出错时把框一并交出去，
    /// 让回执把焦点带过去（片331）。消息进 badJson 那颗 {0}。</summary>
    private static (string? Error, TextBox? Box) FirstJsonError(string conditionsJson, string actionsJson, TextBox conditionsBox, TextBox actionsBox)
    {
        try
        {
            if (JsonSerializer.Deserialize<RuleCondition>(conditionsJson, JsonOpts) is null) return ("empty", conditionsBox);
        }
        catch (JsonException ex) { return (ex.Message, conditionsBox); }
        try
        {
            if (JsonSerializer.Deserialize<List<RuleActionDef>>(actionsJson, JsonOpts) is null) return ("empty", actionsBox);
        }
        catch (JsonException ex) { return (ex.Message, actionsBox); }
        return (null, null);
    }

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>一行标题：交的是<b>那颗键</b>——这些标题建一次就常驻在屏幕上，而编辑器可以开着不动、
    /// 语言却被人换掉 ⇒ 属「常驻」族，走 <see cref="LocText"/> 重贴（⛔ 当场取词写死在 Text 上）。</summary>
    private static TextBlock MakeLabel(string key)
    {
        var tb = new TextBlock
        {
            FontSize = 13,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = Brush("TextFillColorPrimaryBrush", Colors.Black),
        };
        LocText.SetKey(tb, key);
        return tb;
    }

    /// <summary>JSON 编辑框：等宽字、可换行、自带竖滚动——嵌套组那几层缩进靠它读得清。
    /// Tab＝缩进两空格（片331）：JSON 的层级靠缩进读，Tab 却默认只跳焦点＝打字的人得手敲空格；
    /// Ctrl/Shift＋Tab 不拦——仍走焦点路（⛔ 把人锁死在框里）。</summary>
    private static TextBox MakeJsonBox(string text, double minHeight)
    {
        var box = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            IsSpellCheckEnabled = false,
            FontFamily = new FontFamily("Consolas"),
            MinHeight = minHeight,
            MaxHeight = 220,
        };
        box.KeyDown += (s, e) =>
        {
            if (e.Key != Windows.System.VirtualKey.Tab || IsCtrlDown() || IsShiftDown()) return;
            e.Handled = true;
            var start = box.SelectionStart;
            var len = box.SelectionLength;
            box.Text = box.Text[..start] + "  " + box.Text[(start + len)..];
            box.Select(start + 2, 0);
        };
        ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto);
        box.Text = text;
        return box;
    }

    private static bool IsCtrlDown()
        => Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

    private static bool IsShiftDown()
        => Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Shift)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

    private static Brush Brush(string key, Color fallback)
        => ThemeBrush.For(EffectiveTheme(), key) ?? new SolidColorBrush(fallback);

    /// <summary>把用户「设置里存的」主题偏好折算成窗口实际渲染的 <see cref="ElementTheme"/>，
    /// 让代码侧解析的画笔与窗口根元素的 RequestedTheme 完全一致（WidgetAppearanceEditor 同款）。</summary>
    private static ElementTheme EffectiveTheme()
        => App.MainWindow?.CurrentThemePreference switch
        {
            ThemePreference.Light => ElementTheme.Light,
            ThemePreference.Dark => ElementTheme.Dark,
            _ => new SettingsStore().LoadTheme() switch
            {
                ThemePreference.Light => ElementTheme.Light,
                ThemePreference.Dark => ElementTheme.Dark,
                _ => ElementTheme.Default,
            },
        };

    /// <summary>一张卡＝一条规则的编辑面。脏不脏由「当前控件值 vs 上次落库快照」现算——
    /// 关窗/删新卡的确认都问它；<see cref="Snapshot"/> 只在保存成功后拍。</summary>
    private sealed class Card
    {
        public Card(Border root, TextBox nameBox, CheckBox enabledBox, TextBox conditionsBox, TextBox actionsBox, Button saveBtn, Button deleteBtn, TextBlock statusText)
        {
            Root = root; NameBox = nameBox; EnabledBox = enabledBox;
            ConditionsBox = conditionsBox; ActionsBox = actionsBox;
            SaveBtn = saveBtn; DeleteBtn = deleteBtn; StatusText = statusText;
        }

        public long Id { get; set; }                 // 0＝还没落库的新卡（保存那一按才 INSERT）
        public Border Root { get; }
        public TextBox NameBox { get; }
        public CheckBox EnabledBox { get; }
        public TextBox ConditionsBox { get; }
        public TextBox ActionsBox { get; }
        public Button SaveBtn { get; }               // 保存进行中禁用——双击＝新卡两行 INSERT（片331）
        public Button DeleteBtn { get; }             // 未落库时读「丢弃这张」，落库后读「删除」——改口在 SaveAsync
        public TextBlock StatusText { get; }

        /// <summary>卡级回执的信箱（「键＋实参」）：换语言那一刻按它重贴——⛔ 把成品串写进 Text
        /// （那就停在旧语言了，✅WI-61b 那道门）。</summary>
        public LocMessage? Status { get; set; }

        /// <summary>回执的成色（片331 分色）：错误＝红（Critical）、成功＝绿（Success）；
        /// 换语言重贴只换字，颜色跟着信箱成色走。</summary>
        public bool StatusIsError { get; set; }

        public bool IsChecked => EnabledBox.IsChecked == true;

        private (string Name, bool Enabled, string Cond, string Act) _saved;

        /// <summary>拍下「此刻已落库」的快照——脏判据的分母。只在保存成功后调。</summary>
        public void Snapshot()
            => _saved = (NameBox.Text.Trim(), IsChecked, ConditionsBox.Text, ActionsBox.Text);

        public bool IsDirty()
            => NameBox.Text.Trim() != _saved.Name || IsChecked != _saved.Enabled
                || ConditionsBox.Text != _saved.Cond || ActionsBox.Text != _saved.Act;

        /// <summary>用户一改字，成功族的旧回执就退场（「已保存」停在屏上＝谎报现状）；
        /// 错误族不清——红字还在指出错的那段。只藏字不清信箱成色：下一次 SetCardStatus 全量重写。</summary>
        public void ClearTransientStatus()
        {
            if (StatusIsError) return;
            Status = null;
            StatusText.Visibility = Visibility.Collapsed;
        }

        public void FocusName()
        {
            NameBox.Focus(FocusState.Keyboard);
            NameBox.SelectAll();
        }
    }
}
