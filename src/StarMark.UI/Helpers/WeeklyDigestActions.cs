#nullable enable
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Core.Backup;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace StarMark.UI.Helpers;

/// <summary>
/// 「每周 digest」的管理面与导出（片378·P-332·谱⑲）：本地生成周报（本周动态＋新增＋重温推荐）
/// markdown——入口住命令面板（<see cref="CommandPaletteCommands"/>，键 digest.weekly），
/// 宿主＝<see cref="CenteredDialog.ShowContentAsync"/>（gist 收藏管理面先例：外部居中窗口・
/// dedupeKey 防重；⛔ ContentDialog）。窗体＝预览（生成的 markdown 全文）＋导出按钮＋回执
/// （反馈内联在对话框——导出完窗还开着，结果要在眼前）。
/// <para>一次性界面 ⛔ <see cref="Locale.Changed"/>：开窗那一刻念成品字（关掉重开即新语言句），
/// 不碰 LocaleSubscriptionPair 分母。生成与导出全在引擎刀（<see cref="WeeklyDigestExporter"/>），
/// 这一层只摆窗与选路径。</para>
/// </summary>
public static class WeeklyDigestActions
{
    /// <summary>
    /// 打开每周 digest 预览窗。xamlRoot null（调用方还没挂进树）就什么都不做——
    /// 入口多一条，判据不许少一道（gist 收藏同款口径）。
    /// </summary>
    public static async Task ShowAsync(XamlRoot? xamlRoot)
    {
        if (xamlRoot is null) return;
        try
        {
            await ShowDigestAsync(xamlRoot);
        }
        catch (Exception ex)
        {
            // 坏数据不许驱动崩报告（AnchorDate 铁律）：窗打不开说一句，库里一根毫毛不动。
            StarLog.Error("打开每周 digest 失败", ex);
        }
    }

    private static async Task ShowDigestAsync(XamlRoot xamlRoot)
    {
        var exporter = App.Services.GetRequiredService<StarMark.Core.Exchange.WeeklyDigestExporter>();
        // 开窗前生成：预览念的就是将要导出的那一份（同一份真值，窗里窗外一个样）
        var markdown = await exporter.ExportMarkdownAsync(CancellationToken.None);

        var preview = new TextBlock
        {
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Text = markdown,
        };
        var exportButton = new Button { Content = LocMessage.Of("digest.export").Render() };
        var receipt = new TextBlock
        {
            FontSize = 12, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed,
        };

        void Show(LocMessage message)
        {
            receipt.Text = message.Render();
            receipt.Visibility = Visibility.Visible;
        }

        exportButton.Click += async (_, _) =>
        {
            // 选择器是模态，这里再摘一次按钮防的是兜底输入框那一路的重复点
            exportButton.IsEnabled = false;
            try
            {
                var target = await RequestDigestPathAsync();
                if (target is null) return;    // 用户取消
                await File.WriteAllTextAsync(target, markdown);
                Show(LocMessage.Of("digest.exported", target));
            }
            catch (Exception ex)
            {
                StarLog.Error("每周 digest 导出失败", ex);
                Show(LocMessage.Of("digest.exportFailed", ex.Message));
            }
            finally
            {
                exportButton.IsEnabled = true;
            }
        };

        var content = new StackPanel { Spacing = 10 };
        content.Children.Add(new ScrollViewer
        {
            Content = preview,
            MaxHeight = 320, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        });
        content.Children.Add(exportButton);
        content.Children.Add(receipt);

        await CenteredDialog.ShowContentAsync(
            LocMessage.Of("digest.weekly"),
            content,
            owner: WindowInterop.ResolveWindow(xamlRoot, App.MainWindow),
            dedupeKey: "weekly-digest",
            width: 560, height: 480,
            cancelText: LocMessage.Of("dialog.close"));
    }

    /// <summary>
    /// 周报保存路径。普通权限走系统保存框（.md）；提权/宿主不可用退回应用内输入框——
    /// 同备份区规矩（清单导出/交换档同款）：不让用户为了导出去关开关、降权限、重启。
    /// 兜底输入框那四句复用备份区现成键（exportTo/pickerBlocked/pathExample/export——
    /// ⛔ 另立第二措辞：同一句话只许有一颗键）。
    /// <para>手输路径没写扩展名时补 <c>.md</c>：名字跟着内容走（清单导出同规）。</para>
    /// </summary>
    private static async Task<string?> RequestDigestPathAsync()
    {
        var suggestedName = $"starmark-digest-{DateTimeText.BackupStamp(DateTimeOffset.UtcNow)}.md";
        if (!Privilege.IsElevated())
        {
            try
            {
                var picker = new FileSavePicker();
                InitializeWithWindow.Initialize(picker, WindowInterop.GetHwnd(App.MainWindow!));
                picker.FileTypeChoices.Add(
                    LocMessage.Of("digest.weekly").Render(), new[] { ".md" });
                picker.SuggestedFileName = Path.GetFileNameWithoutExtension(suggestedName);
                return (await picker.PickSaveFileAsync())?.Path;
            }
            catch (Exception ex)
            {
                StarLog.Error("文件保存对话框调起失败（多为提权进程跨完整性级别访问系统对话框宿主被拦）", ex);
            }
        }

        var text = Path.Combine(BackupService.SnapshotDirectory, suggestedName);
        while (true)
        {
            var input = await CenteredDialog.PromptAsync(
                LocMessage.Of("settings.data.exportTo"),
                message: LocMessage.Of("settings.data.pickerBlocked"),
                placeholder: LocMessage.Of("settings.data.pathExample", text),
                defaultText: text,
                primaryText: LocMessage.Of("settings.data.export"),
                owner: App.MainWindow);
            if (input is null) return null;   // 取消
            if (!string.IsNullOrWhiteSpace(input))
            {
                var path = input.Trim();
                if (!Path.HasExtension(path)) path += ".md";
                return path;
            }
            text = input;   // 空白输入：带着默认值再问一次，他要改的只是一个字符
        }
    }
}
