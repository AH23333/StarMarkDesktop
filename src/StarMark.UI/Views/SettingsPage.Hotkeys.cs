#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using StarMark.Abstractions;
using StarMark.Abstractions.Backup;
using StarMark.Abstractions.I18n;
using StarMark.Core.Backup;
using StarMark.Core.Hotkeys;
using StarMark.Core.Widgets;
using StarMark.UI.Helpers;
using StarMark.UI.Services;
using StarMark.UI.ViewModels;
using Windows.Storage.Pickers;
using Windows.System;
using WinRT.Interop;

namespace StarMark.UI.Views;

/// <summary>
/// SettingsPage 的这一段——全局快捷键这一头：行与分组怎么长出来、录制那把钩子、保存/放弃/恢复默认与注册失败的回执。
/// <para>按访问面拆出来的 partial：<b>不持有任何状态</b>——字段与构造都住在主文件里，这里只放"同一件事的那几条出口"，好让主文件回到能一眼看完的尺寸。</para>
/// </summary>
public sealed partial class SettingsPage
{

    private HotkeyService? HotkeySvc()
        => App.Services.GetRequiredService<HotkeyService>();

    /// <summary>
    /// 页面活着的时候盯住"占用中"清单：注册是自动重试的，占用者一退出提示就该消失。
    /// 不刷新等于让一句已经过期的"被占用"留在界面上——那从"看得见失败"变成"撒谎的旧提示"。
    /// </summary>
    private void OnRegistrationStateFlushed(System.Collections.Generic.IReadOnlyList<HotkeyRegistrationFailure> _)
        => MarkRegistrationFailures();

    /// <summary>
    /// 换语言那一拍：把「快捷键」这一栏每一行的四句话各重念一次。
    /// <para>这里⛔ 重建行、⛔ 重算键位、⛔ 重查冲突——数据一个字都没变，变的只是<b>取词用的那版语言</b>（P-175 缺口②）。
    /// 挂在主文件里那颗<b>已有</b>的 <c>Locale.Changed</c> 订阅旁、与摘掉<b>成对</b>：这一页早就是主人了，
    /// ⛔ 为这件事新开第十位（坑表 #386＝"谁在改文案"一旦有两处，下次就有一处漏摘）。</para>
    /// </summary>
    private void RepasteHotkeyRows()
    {
        foreach (var row in HotkeyRowsItems) row.Repaste();
        // 「拓展功能」那一页的热键只读一览同属这一拍：那一排的行是<b>建出来那一刻</b>把动作名念成字的（P-202），
        // 而重算入口早就有（保存快捷键/重试注册都走它）——这一发⛔ 新开主人，只把它挂到同一拍上。
        ViewModel.RefreshCanvasHotkeySheet();
    }

    private void BuildHotkeyRows()
    {
        // 有未保存的录制结果时保留内存副本，避免布局增删等重建把用户刚录的键冲掉
        if (!_hotkeysDirty)
        {
            _hotkeyBindings.Clear();
            foreach (var kv in new SettingsStore().GetHotkeyBindings())
                _hotkeyBindings[kv.Key] = kv.Value;
        }

        _layouts = WidgetManager()?.GetLayouts() ?? new List<WidgetLayout>();
        HotkeyRowsItems.Clear();
        // 分节平铺（片407·方案 A）：「桌面组件」父卡里那批折叠 Expander 每次重建先清空，
        // 六张固定节卡的 ItemsSource 由下面那一拨按 byCat 重新递（复位也在那一拨里）
        if (HotkeyWidgetKinds is not null) HotkeyWidgetKinds.Children.Clear();

        // 先按动作建行（同时进扁平列表供冲突标注），再按分类分组
        var byCat = new Dictionary<string, List<HotkeyRow>>();
        // 片354：第二参递命令键清单——热键栏长出 palette.run 直达键那批行（名字＝命令名，零新词面键）
        foreach (var action in HotkeyActions.All(_layouts, CommandPaletteCommands.Keys))
        {
            var bound = _hotkeyBindings.TryGetValue(action, out var g) && !g.IsEmpty;
            var row = new HotkeyRow
            {
                Action = action,
                // 动作名交回 Core 那颗「键＋实参」：这一行住在模板里，取词时刻归换语言那一拍（P-175 缺口②）
                ActionNameMessage = HotkeyActions.DisplayMessage(action, _layouts),
                // 绑没绑记在 Bound 上：那一栏的计数读它。⛔ 让"给人看的那一句"兼任真值判据——
                // 「未设置」进了表之后，按字符串相等数出来的数会在换语言那一刻全归零（坑表 #354）。
                Bound = bound,
                // 键位是数据（走 common.rawValue 那道门），「未设置」才是表里的那句话：两件事⛔ 并成一颗 null。
                BindingMessage = bound
                    ? LocMessage.Of("common.rawValue", HotkeyDisplay.Display(g!))
                    : LocMessage.Of("hotkey.unset"),
            };
            HotkeyRowsItems.Add(row);
            var cat = HotkeyActions.CategoryOf(action, _layouts);
            if (!byCat.TryGetValue(cat, out var list)) { list = new List<HotkeyRow>(); byCat[cat] = list; }
            list.Add(row);
        }

        // 分节平铺（片407·方案 A）：六个固定分类各自一张节卡直接铺行（XAML 里静态声明，这里只递行；
        // 行本来就看得见，折叠头只是又一道门）；组件种类仍收进「桌面组件」父卡里的折叠 Expander——
        // 12 类各 4 行全平铺会淹掉整页，而每类那颗「（N 项已绑定）」计数也只在折叠头上才有省一眼的意义。
        // ⚠ 守卫同时点名两颗：只查 Main 一颗，编译器对 HotkeyWidgetKinds 的空态停在 76 行那次检查的汇合点，
        // 133 行的裸解引用会亮 CS8602（非空字段一旦被 `is not null` 问过，空态就不再是"未问＝非空"）
        if (HotkeySectionMain is not null && HotkeyWidgetKinds is not null)
        {
            // 先复位：没递到行的节卡⛔ 残留上一次的行（布局被删光就是这一条路），布局卡默认收走
            HotkeySectionMain.ItemsSource = null;
            HotkeySectionPalette.ItemsSource = null;
            HotkeySectionWidgets.ItemsSource = null;
            HotkeySectionScreen.ItemsSource = null;
            HotkeySectionCanvas.ItemsSource = null;
            HotkeySectionLayout.ItemsSource = null;
            HotkeySectionLayoutCard.Visibility = Visibility.Collapsed;   // 没有布局方案＝空卡，整张收走（空卡＝白占一栏）

            foreach (var cat in HotkeyActions.CategoryOrder)
            {
                if (!byCat.TryGetValue(cat, out var rows)) continue;
                if (cat == HotkeyActions.Category.Main) HotkeySectionMain.ItemsSource = rows;
                else if (cat == HotkeyActions.Category.Palette) HotkeySectionPalette.ItemsSource = rows;
                else if (cat == HotkeyActions.Category.Widgets) HotkeySectionWidgets.ItemsSource = rows;
                else if (cat == HotkeyActions.Category.Screen) HotkeySectionScreen.ItemsSource = rows;
                else if (cat == HotkeyActions.Category.Canvas) HotkeySectionCanvas.ItemsSource = rows;
                else if (cat == HotkeyActions.Category.Layout)
                {
                    HotkeySectionLayout.ItemsSource = rows;
                    HotkeySectionLayoutCard.Visibility = Visibility.Visible;
                }
                // CategoryOrder 里剩下的只有组件种类那一批身份（widget:*）——目录完整性由
                // HotkeyActions_EveryActionIsFullyRegistered 钉着（每颗动作的分类都⛔ Other），这里⛔ 再编一条兜底
                else if (cat.StartsWith(HotkeyActions.Category.WidgetPrefix, StringComparison.Ordinal))
                    HotkeyWidgetKinds.Children.Add(BuildCategoryExpander(cat, rows));
            }
        }
        RefreshConflictMarks();
        MarkRegistrationFailures();   // 行是新建的，注册失败要在建行时就标出来（否则开页看不到原因）
    }

    /// <summary>把一个分类的动作行装进一个可折叠 <see cref="Expander"/>（标题=分类名，内容=该类的快捷键行）。</summary>
    private Expander BuildCategoryExpander(string category, IList<HotkeyRow> rows)
    {
        var repeater = new ItemsRepeater
        {
            ItemsSource = rows,
            ItemTemplate = (DataTemplate)Resources["HotkeyRowTemplate"],
        };
        repeater.Layout = new StackLayout { Spacing = 4 };

        var count = rows.Count(r => r.Bound);
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        // 标题与计数都挂键：这颗 Expander 的头部建一次就常驻，写成品串等于把语言钉在建那一刻
        // （他那条"要重进才生效"的同一族，只是宿主从 XAML 换成了 C#）。计数带读数 ⇒ 实参交给信箱。
        var title = new TextBlock
        {
            FontSize = 14,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = Brush("TextFillColorPrimaryBrush", Microsoft.UI.Colors.Black),
        };
        LocText.SetKey(title, HotkeyActions.CategoryTitleKey(category));
        header.Children.Add(title);
        var boundCount = new TextBlock
        {
            FontSize = 11,
            Opacity = 0.7,
            Foreground = Brush("TextFillColorSecondaryBrush", Microsoft.UI.Colors.Gray),
            VerticalAlignment = VerticalAlignment.Center,
        };
        LocText.SetKey(boundCount, "hotkey.cat.boundCount", count);
        header.Children.Add(boundCount);

        return new Expander
        {
            Header = header,
            Content = repeater,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 0, 0, 4),
            // 一律折叠：进这一页不等于"要看这两类"。原先每次点「快捷键」都把「主界面」「组件总控」摊开，
            // 用户要看的在底下、却先被两屏不相关的行顶下去（展开与否是用户的事）。
            IsExpanded = false,
        }.TitleNamed(HotkeyActions.CategoryTitleKey(category));
    }

    /// <summary>把「同一组合绑定了多个动作」就地标注到每一行（不弹窗，用户可直接忽略）。</summary>
    private void RefreshConflictMarks()
    {
        var byGesture = HotkeyBindings.GetConflicts(_hotkeyBindings)
            .ToDictionary(c => c.Key, c => c.Actions);

        foreach (var row in HotkeyRowsItems)
        {
            if (!_hotkeyBindings.TryGetValue(row.Action, out var g) || g.IsEmpty)
            {
                row.ConflictMessage = null;
                continue;
            }
            if (!byGesture.TryGetValue(HotkeyGesture.GestureKey(g), out var actions) || actions.Count <= 1)
            {
                row.ConflictMessage = null;
                continue;
            }
            // 名单里每一项都还是「键＋实参」：组件名与布局名跟着当下语言走，⛔ 在这里先取一次词
            var others = actions.Where(a => a != row.Action)
                                .Select(a => HotkeyActions.DisplayMessage(a, _layouts)
                                            ?? LocMessage.Of("common.rawValue", a))
                                .ToList();
            // 连接号也住在表里：整句在这一刻交出，而「、 / ,  / 、」要等被贴上去那一刻才取词（坑表 #362）
            row.ConflictMessage = others.Count == 0
                ? null
                : LocMessage.Of("hotkey.conflict.shares", new LocJoin(others, "hotkey.conflict.join"));
        }
    }

    private void RecordButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        if (btn.Tag is not string action) return;

        // 录制按钮保留焦点，若用户录的正是 Space / Enter，按键会顺带再次触发按钮的 Click。
        // 这里在录制结束后的短时间内忽略重复点击，避免「录完立刻又进入录制」。
        if (DateTimeOffset.UtcNow < _ignoreClickUntil) return;

        var row = HotkeyRowsItems.FirstOrDefault(r => r.Action == action);
        if (row is null) return;

        // 再次点击同一项：已录了键 → 当作「确认结束」；一个键都没录 → 取消录制
        if (_recordingAction == action)
        {
            if (RecordedKeyCount > 0) FinishRecording();
            else CancelRecording();
            return;
        }

        StopRecording(resetText: true);      // 先把上一个录制还原
        BeginRecording(action, btn, row);
    }

    /// <summary>进入录制态：先装底层钩子（装不上就说明原因、保持原显示），再清空按钮文字（不高亮）并开始回显按键。</summary>
    private void BeginRecording(string action, Button btn, HotkeyRow row)
    {
        // 先装钩子、再进录制态：钩子装不上就一个按键都收不到，而原先的顺序会先把按钮文字清空，
        // 用户看到的是"按了没反应、原来的快捷键也不显示了"，而不是一句"录制现在不可用"。
        if (!_hkHook.TryStart(out var hookError))
        {
            var why = HotkeyErrorText.HookInstallFailure(hookError);
            StarMark.Abstractions.StarLog.Warn($"无法安装键盘钩子：{why} ⇒ 快捷键录制不可用");
            RecordingAlert = Locale.Fmt("hotkey.record.hookRetry", why);
            return;
        }
        RecordingAlert = string.Empty;

        _recordingAction = action;
        _recordingButton = btn;
        _recordingRow = row;
        _recordingPrevMessage = row.BindingMessage;
        _recordingWasSet = _hotkeyBindings.TryGetValue(action, out var g) && !g.IsEmpty;
        _recordedModifiers = HotkeyModifiers.None;
        _recordedMainKey = 0;

        row.IsRecording = true;
        row.BindingMessage = null;                      // 清空文字，保留按钮样式——用户可实时看到按下的键
        row.ConflictMessage = null;
        // 注意：不设置 btn.Background，保持默认按钮样式（按用户要求不高亮）

        // 录制期间挂起全局热键（避免按下旧键当场触发动作打断录制）；窗内加速键（命令面板的 Ctrl+K）同样先摘——录键时按下它不该顺手把面板开了。
        HotkeySvc()?.Suspend();
        App.MainWindow?.SuspendPaletteAccelerator();
        btn.Focus(FocusState.Programmatic);
    }

    private void OnHookKeyDown(uint vk)
    {
        if (_recordingAction is null || _recordingRow is null) return;
        var row = _recordingRow;

        // Esc：
        // · 已录入若干键 → 确认结束（定稿）；
        // · 一个键都没录、且该动作原本就有绑定 → 视为「清除该快捷键」（按用户要求）；
        // · 一个键都没录、且原本未设置 → 取消录制（无改动）。
        if (vk == (uint)VirtualKey.Escape)
        {
            if (RecordedKeyCount > 0) FinishRecording();
            else if (_recordingWasSet) ClearBinding();
            else CancelRecording();
            return;
        }

        // Backspace / Delete：清除该动作的快捷键（同样需保存后生效）
        if (vk == (uint)VirtualKey.Back || vk == (uint)VirtualKey.Delete) { ClearBinding(); return; }

        // 修饰键：累加到已录组合；仅当已有主键且总键数达到上限才自动结束
        // （纯修饰键不能单独构成热键，不结束，避免录成空绑定）
        if (HotkeyKeys.IsModifier(vk))
        {
            var mod = HotkeyKeys.ModifierOf(vk);
            // 走到这里 mod 必非 None（IsModifier 与取位出自同一张表），只需处理"重复按下同一修饰键"
            if (_recordedModifiers.HasFlag(mod)) { UpdateRecordingText(); return; }
            _recordedModifiers |= mod;
            UpdateRecordingText();
            if (_recordedMainKey != 0 && RecordedKeyCount >= MaxHotkeyKeys) FinishRecording();
            return;
        }

        // 主键：最后一个按下的非修饰键即主键
        _recordedModifiers |= _hkHook.CurrentModifiers;   // 钩子漏记的修饰键补上
        _recordedMainKey = vk;
        UpdateRecordingText();
        if (_recordedMainKey != 0 && RecordedKeyCount >= MaxHotkeyKeys) FinishRecording();
    }

    private void OnHookKeyUp(uint vk)
    {
        if (_recordingAction is null || _recordingRow is null) return;
        UpdateRecordingText();
    }

    /// <summary>当前已录入的按键个数（修饰键个数 + 主键）。</summary>
    private int RecordedKeyCount => CountModifiers(_recordedModifiers) + (_recordedMainKey != 0 ? 1 : 0);

    private static int CountModifiers(HotkeyModifiers m) => HotkeyKeys.ModifierBits.Count(bit => m.HasFlag(bit));

    /// <summary>把已录入的键实时显示在按钮上（未录任何键时保持空白）。</summary>
    private void UpdateRecordingText()
    {
        if (_recordingRow is null) return;
        var mods = HotkeyDisplay.ModifiersDisplay(_recordedModifiers);
        var text = _recordedMainKey == 0
            ? mods
            : (mods.Length == 0 ? HotkeyDisplay.KeyName(_recordedMainKey) : $"{mods} + {HotkeyDisplay.KeyName(_recordedMainKey)}");
        // 回显的是键位＝数据，走同一道门：⛔ 因为"这句不归表管"就把它塞成 null——那会让取消录制时还原不出原来的句子
        _recordingRow.BindingMessage = LocMessage.Of("common.rawValue", text);
    }

    /// <summary>结束录制：只落到内存待保存字典里，**不注册生效**（需点保存）。</summary>
    private void FinishRecording()
    {
        var action = _recordingAction;
        var row = _recordingRow;
        if (action is null || row is null) { CancelRecording(); return; }

        // 定稿常常就由这最后一次按下触发，而 StopRecording 会在同一个钩子回调里把热键 Resume
        // 回注册态 ⇒ 这次按键若继续派发给系统，会当场命中（可能是别的动作已绑的）热键并执行，
        // 表现为"刚设置完就触发一次"。把这一键吞掉，动作只能等用户点「保存快捷键」后由新键触发。
        _hkHook.SwallowCurrentKeyDown();

        _hotkeyBindings[action] = new HotkeyGesture(_recordedModifiers | HotkeyModifiers.NoRepeat, _recordedMainKey);

        StopRecording(resetText: false);
        row.IsRecording = false;
        var g = _hotkeyBindings[action];
        row.Bound = !g.IsEmpty;
        row.BindingMessage = g.IsEmpty
            ? LocMessage.Of("hotkey.unset")
            : LocMessage.Of("common.rawValue", HotkeyDisplay.Display(g));
        _ignoreClickUntil = DateTimeOffset.UtcNow.AddMilliseconds(400);  // 吞掉本键附带的那次 Click
        _hotkeysDirty = true;
        RaiseHotkeyStateChanged();
        RefreshConflictMarks();
    }

    /// <summary>停止钩子并复位录制态；resetText 时把该行显示还原到录制前。</summary>
    private void StopRecording(bool resetText)
    {
        _hkHook.Stop();
        // 录制结束（完成 / 取消 / 切换 / 离开页面）即恢复全局热键，窗内加速键按盘上那份重挂（新键要等保存）
        HotkeySvc()?.Resume();
        App.MainWindow?.RefreshPaletteAccelerator();
        if (resetText && _recordingRow is not null)
        {
            _recordingRow.IsRecording = false;
            _recordingRow.Bound = _recordingWasSet;
            _recordingRow.BindingMessage = _recordingPrevMessage ?? LocMessage.Of("hotkey.unset");
        }
        _recordingAction = null;
        _recordingButton = null;
        _recordingRow = null;
        _recordingPrevMessage = null;
        _recordingWasSet = false;
        _recordedModifiers = HotkeyModifiers.None;
        _recordedMainKey = 0;
    }

    private void CancelRecording()
    {
        StopRecording(resetText: true);
        RefreshConflictMarks();
    }

    /// <summary>
    /// 清除当前动作的绑定（不立即生效，需保存）。
    /// <para>
    /// 写的是<b>空手势</b>而不是从字典里 Remove：磁盘上必须留下"用户明确清过这一条"的痕迹，
    /// 否则 <c>GetHotkeyBindings</c> 的"默认 + 已存"合并会因为键缺失而把默认手势补回来 ⇒
    /// 表现为「Ctrl+Alt+Space（切换主界面）清不掉」，且界面显示与真实注册状态还会不一致。
    /// </para>
    /// </summary>
    private void ClearBinding()
    {
        if (_recordingAction is null) return;
        var row = _recordingRow;
        // 同 FinishRecording：清除也由一次按下（Esc / Backspace / Delete）触发，而 StopRecording
        // 会在同一回调里恢复热键注册 ⇒ 不吞掉就会让这一键当场命中某个已生效的组合并执行动作。
        _hkHook.SwallowCurrentKeyDown();
        _hotkeyBindings[_recordingAction] = new HotkeyGesture(HotkeyModifiers.NoRepeat, 0);
        StopRecording(resetText: false);
        if (row is not null)
        {
            row.Bound = false;
            row.BindingMessage = LocMessage.Of("hotkey.unset");
        }
        _hotkeysDirty = true;
        RaiseHotkeyStateChanged();
        RefreshConflictMarks();
    }

    // ── 保存 / 撤销 / 恢复默认 ──

    /// <summary>把内存里的绑定真正写盘并注册生效（快捷键录制结果必须走这一步）。</summary>
    private void SaveHotkeys_Click(object sender, RoutedEventArgs e)
    {
        StopRecording(resetText: true);
        ApplyHotkeyBindings();
        _hotkeysDirty = false;
        RaiseHotkeyStateChanged();
        BuildHotkeyRows();
    }

    /// <summary>放弃未保存的录制结果，回到磁盘上的绑定。</summary>
    private void DiscardHotkeys_Click(object sender, RoutedEventArgs e)
    {
        StopRecording(resetText: true);
        _hotkeysDirty = false;
        RaiseHotkeyStateChanged();
        BuildHotkeyRows();
    }

    private async void ResetHotkeys_Click(object sender, RoutedEventArgs e)
    {
        // 破坏性操作：先确认（统一走外部居中窗口：按用户主题着色、可拖动、不可重复）
        // 那句确认文字原先写死在代码里，还顺手抄了一颗键位（"只保留默认的 Ctrl + Alt + Space"）：
        // ① 抄键位＝用户改过键之后这句话成假话（键位只有一个出处＝每一行自己显示的那份绑定）；
        // ② "只保留那一颗"本身也是假的——出厂默认里有截图／贴图／穿透／画布那一整批，
        //    恢复默认还原的是<b>每一行</b>。两列现在都说"每一行都还原成出厂默认"。
        var confirm = await CenteredDialog.ConfirmAsync(
            LocMessage.Of("settings.hotkeys.reset"),
            LocMessage.Of("settings.hotkeys.resetConfirm"),
            primaryText: LocMessage.Of("settings.hotkeys.reset"), cancelText: LocMessage.Of("dialog.cancel"),
            owner: App.MainWindow, dedupeKey: "resethotkeys");
        if (!confirm) return;

        StopRecording(resetText: true);
        var defaults = HotkeyBindings.Defaults();
        _hotkeyBindings.Clear();
        foreach (var kv in defaults) _hotkeyBindings[kv.Key] = kv.Value;
        ApplyHotkeyBindings();      // 确认后立即生效（用户显式确认过）
        _hotkeysDirty = false;
        RaiseHotkeyStateChanged();
        BuildHotkeyRows();
    }

    /// <summary>存在尚未保存的快捷键改动（录制完成 / 清除后为 true）。</summary>
    public bool HasUnsavedHotkeys => _hotkeysDirty;

    private void RaiseHotkeyStateChanged() => RaisePropertyChanged(nameof(HasUnsavedHotkeys));

    /// <summary>保存绑定 → 热更新 HotkeyService（冲突信息由行内标记呈现，不弹窗）。</summary>
    private void ApplyHotkeyBindings()
    {
        var settings = new SettingsStore();
        settings.SaveHotkeyBindings(_hotkeyBindings);

        if (App.Services.GetRequiredService<HotkeyService>() is HotkeyService hotkey)
            hotkey.ApplyBindings(ViewModel.EnableGlobalHotKey
                ? settings.GetRegisterableHotkeyBindings()   // 刚写盘的那一份 + 功能总开关的闸门（关掉的那批不占键）
                : new Dictionary<string, HotkeyGesture>());
        MarkRegistrationFailures();   // 保存后立刻把"没注册上"的那几条说清楚
        // 「拓展功能」页那一览跟着重算：改完键却还显示旧键位，比不显示更容易误导人
        ViewModel.RefreshCanvasHotkeySheet();
        // 「使用说明」的按键那一节是从绑定表现场渲染的：键刚改完，这一栏也得跟着重贴，否则同页内看着旧键
        BuildGuideTab();
        // 窗内键刚写盘：按新表重挂加速键（它只读合并表，不走上面的注册投影）
        App.MainWindow?.RefreshPaletteAccelerator();
    }

    private void EnableGlobalHotKey_Toggled(object sender, RoutedEventArgs e)
    {
        // 即时生效：总开关关闭时清空所有热键，开启时应用当前绑定
        var settings = new SettingsStore();
        settings.SaveEnableGlobalHotKey(ViewModel.EnableGlobalHotKey);
        ApplyHotkeyBindings();
    }

    /// <summary>
    /// 把"注册失败（组合键已被其它程序占用）"说出来：逐行标原因 + 一条带「重试注册」的汇总。
    /// <para>
    /// 原先这一失败只写 <c>StarLog.Warn</c>：那一行仍显示用户刚录的组合、「保存快捷键」也算成功，
    /// 用户看到的只是"设了却永远不生效"，且没有任何地方告诉他为什么（P-54：失败要看得见、点得动）。
    /// </para>
    /// </summary>
    private void MarkRegistrationFailures()
    {
        var failed = HotkeySvc()?.RegistrationFailures ?? Array.Empty<HotkeyRegistrationFailure>();
        var reasons = new Dictionary<string, LocMessage>();
        foreach (var f in failed) reasons[HotkeyGesture.GestureKey(f.Gesture)] = f.Reason;

        foreach (var row in HotkeyRowsItems)
        {
            // 措辞刻意不是"失败/未注册"：绑定已经存下并在自动重试，这一行只是"此刻还归别人"的事实提示。
            // 出路要**点在同一行上说**（P-136）：页底那句汇总离这一行有十几行之远，"给这些动作换一个组合"
            // 到底点哪里，用户得自己猜——而入口就是这一行那颗显示键位的按钮。文案在 Core 那颗里，界面不重写一份。
            // ⚠ 这里交的是「键＋实参」而不是拼好的那句：占用状态是**自动重试**的，原因可能在换语言之前几分钟就算好了。
            row.RegisterErrorMessage =
                _hotkeyBindings.TryGetValue(row.Action, out var g) && !g.IsEmpty
                && reasons.TryGetValue(HotkeyGesture.GestureKey(g), out var why)
                    ? LocMessage.Of("hotkey.err.rowNotice", why, HotkeyErrorText.RebindHint) : null;
        }

        RegisterErrorSummary = failed.Count == 0
            ? string.Empty
            // 这里不写"被其它程序占用"：Win32 没回答归属，而实际占用方常是本程序自己的另一个实例。
            // 具体是谁由每一条的 Reason 说（那边有 pid 就报 pid），汇总句只说"此刻没归这个实例"这个事实。
            // 汇总句**不再重复教他怎么换键**——那句话只有一个出处（Core 的 RebindHint），由每一行自己说；
            // 同一件事在两处各写一遍，下次改措辞就会只改到一半（P-123/P-130 那条线）。
            // 每一条都还是「键＋实参」，连接号也交键：这一句离"下一次自动重试"最多隔 OccupancyRetrySeconds，
            // 中途换过语言时它自己会重算，⛔ 在这里先把词取死。
            : Locale.Fmt("hotkey.err.summary",
                  failed.Count.ToString(),
                  new LocJoin(failed
                      .Select(f => (object?)LocMessage.Of("hotkey.err.summaryItem",
                          HotkeyDisplay.Display(f.Gesture), f.Reason))
                      .ToList(), "hotkey.err.pidJoin"),
                  HotkeyService.OccupancyRetrySeconds.ToString());
    }

    /// <summary>重试注册：不改绑定内容，只再向系统注册一次（用户可能刚关掉占用该组合键的程序）。</summary>
    private void RetryHotkeyRegister_Click(object sender, RoutedEventArgs e)
    {
        if (HotkeySvc() is { } hotkey && ViewModel.EnableGlobalHotKey)
        {
            var store = new SettingsStore();
            hotkey.ApplyBindings(store.GetRegisterableHotkeyBindings());  // 磁盘上那份，不含未保存的录制；关掉的那批不占键
            ViewModel.RefreshCanvasHotkeySheet();
        }
        MarkRegistrationFailures();
    }

    private string _registerErrorSummary = string.Empty;

    /// <summary>未能注册的组合键汇总（空＝全部注册成功，提示与按钮随之隐藏）。</summary>
    public string RegisterErrorSummary
    {
        get => _registerErrorSummary;
        set
        {
            if (_registerErrorSummary == value) return;
            _registerErrorSummary = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(HasRegisterErrors));
        }
    }

    public bool HasRegisterErrors => !string.IsNullOrEmpty(_registerErrorSummary);

    private string _recordingAlert = string.Empty;

    /// <summary>键盘钩子装不上时的一次性说明（成功后自动清空）。装不上＝一个按键都收不到。</summary>
    public string RecordingAlert
    {
        get => _recordingAlert;
        set
        {
            if (_recordingAlert == value) return;
            _recordingAlert = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(HasRecordingAlert));
        }
    }

    public bool HasRecordingAlert => !string.IsNullOrEmpty(_recordingAlert);
}
