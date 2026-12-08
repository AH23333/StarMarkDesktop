#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using StarMark.Abstractions;
using StarMark.Core.Widgets;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Views;

/// <summary>
/// 随记组件（R3 收尾）：XAML + ViewModel + ItemsRepeater，替代原
/// WidgetWindow.BuildQuickNote() 的手工构建。保存 / 删除只刷新列表集合，
/// 输入框内容保留（不再整树重建）；数据契约不变（widgets.json Notes）。
/// </summary>
public sealed partial class QuickNoteWidget : UserControl
{
    public QuickNoteWidgetViewModel ViewModel { get; }

    public QuickNoteWidget(IItemRepository? repo, string instanceId)
    {
        ViewModel = new QuickNoteWidgetViewModel(repo, instanceId);
        InitializeComponent();
        Unloaded += (_, _) => ViewModel.Dispose();
    }

    private void SaveNote_Click(object sender, RoutedEventArgs e) => Save();

    private void NoteBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        var ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
        if (ctrl && e.Key == VirtualKey.Enter) Save();
    }

    // 片425：两条出口（按钮与 Ctrl+Enter）同一份收编（QuickLaunch.SubmitAddLink 同款）——
    // SaveAsync 落库抛（库被占/库文件锁）不许穿 async void＝崩；失败时文本留在输入框里：
    // 一个字都不丢，重试就在原地。
    private async void Save()
    {
        try
        {
            if (await ViewModel.SaveAsync(NoteBox.Text))
                NoteBox.Text = string.Empty;
        }
        catch (Exception ex)
        {
            StarLog.Error("[随记] 保存失败（内容仍在输入框里，没有丢）", ex);
        }
    }

    private void DeleteNote_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: long id })
            _ = DeleteGuardedAsync(id);
    }

    // 片425：删除原先是一句 `_ = ViewModel.DeleteAsync(id)`——里面一抛就成了无人看的
    // 异常（P-54：按了没反应也没人知道）。收编＋落一行：行还在列表里就是「没删成」的可见证。
    private async Task DeleteGuardedAsync(long id)
    {
        try { await ViewModel.DeleteAsync(id); }
        catch (Exception ex) { StarLog.Error("[随记] 删除失败（这行还在列表里，再按一次即可）", ex); }
    }
}
