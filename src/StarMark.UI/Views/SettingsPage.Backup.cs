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
using StarMark.Core.Backup;
using StarMark.Core.Hotkeys;
using StarMark.Core.Widgets;
using StarMark.UI.Helpers;
using StarMark.UI.Services;
using StarMark.UI.ViewModels;
using Windows.Storage.Pickers;
using Windows.System;
using WinRT.Interop;
using StarMark.Abstractions.I18n;

namespace StarMark.UI.Views;

/// <summary>
/// SettingsPage 的这一段——备份与恢复这一头：选文件（原生对话框与兜底两条路）、导出导入、还原、删除与打开目录。
/// <para>按访问面拆出来的 partial：<b>不持有任何状态</b>——字段与构造都住在主文件里，这里只放"同一件事的那几条出口"，好让主文件回到能一眼看完的尺寸。</para>
/// </summary>
public sealed partial class SettingsPage
{

    // WinRT 的文件选择器要走系统对话框宿主（普通权限）。本进程权限高于宿主时——过去是"开本地磁盘搜索就自我提权"
    // 造成的（P-108 已改判，程序不再自己抬权限），现在只剩"用户自己以管理员运行"这一种——
    // PickSaveFileAsync/PickSingleFileAsync 稳定抛 COMException E_FAIL（真机日志：提权 pid 内连挂 4 次），
    // 且 try 若从 picker 之后才开始，异常就冲到 UI 兜底网、用户只看到"点了没反应"。
    // 处置：picker 调用本身进 try；失败**不写死成因、也不要求用户换权限重启**，而是退回应用内路径输入框（见 RequestBackupPathAsync）。
    private static LocMessage PickerBlockedHint => LocMessage.Of("settings.data.pickerBlocked");

    /// <summary>调起 WinRT 选择器；返回 null 表示用户取消。（提权下抛 InvalidOperationException＝对话框宿主不可用。）</summary>
    private static async Task<Windows.Storage.IStorageItem?> PickAsync(
        Windows.Storage.Pickers.FileOpenPicker picker)
    {
        try { return await picker.PickSingleFileAsync(); }
        catch (Exception ex)
        {
            StarLog.Error("文件选择器调起失败（多为提权进程跨完整性级别访问系统对话框宿主被拦）", ex);
            throw new InvalidOperationException(PickerBlockedHint.Render(), ex);
        }
    }

    private static async Task<Windows.Storage.IStorageItem?> PickAsync(
        Windows.Storage.Pickers.FileSavePicker picker)
    {
        try { return await picker.PickSaveFileAsync(); }
        catch (Exception ex)
        {
            StarLog.Error("文件保存对话框调起失败（多为提权进程跨完整性级别访问系统对话框宿主被拦）", ex);
            throw new InvalidOperationException(PickerBlockedHint.Render(), ex);
        }
    }

    /// <summary>
    /// 系统文件对话框那一条路（普通权限会话）。**类型表必须与"实际会写出去/读进来的载体"一致**：
    /// 只列 <c>.json</c> 时，导入框里"刚导出的那一份 .zip"根本看不见（等于这个功能在普通权限下用不了），
    /// 导出框里挑到的名字也必然与实际落盘的那个差一个扩展名。
    /// 建议名的扩展名已经跟着那颗开关走（见 <c>ExportBackup_Click</c>），这里就按它来定类型表。
    /// </summary>
    private static async Task<string?> PickNativeAsync(bool save, string fileName)
    {
        var hwnd = WindowInterop.GetHwnd(App.MainWindow!);
        if (save)
        {
            var picker = new FileSavePicker();
            InitializeWithWindow.Initialize(picker, hwnd);
            var carriesContainer = string.Equals(Path.GetExtension(fileName),
                BackupContainer.ContainerExtension, StringComparison.OrdinalIgnoreCase);
            var primary = carriesContainer ? BackupContainer.ContainerExtension : BackupContainer.ManifestExtension;
            var secondary = carriesContainer ? BackupContainer.ManifestExtension : BackupContainer.ContainerExtension;
            // 两种载体都列进下拉（默认那一项跟着开关走）：只给一种时，用户想反过来挑的那个名字会被对话框拦下，
            // 而落盘的扩展名由内容决定——挑不到、写了另一个名字，两边就永远对不上。
            picker.FileTypeChoices.Add(CarrierLabel(primary).Render(), new[] { primary });
            picker.FileTypeChoices.Add(CarrierLabel(secondary).Render(), new[] { secondary });
            picker.DefaultFileExtension = primary;
            picker.SuggestedFileName = Path.GetFileNameWithoutExtension(fileName);
            return (await PickAsync(picker))?.Path;
        }
        var open = new FileOpenPicker();
        InitializeWithWindow.Initialize(open, hwnd);
        // 两种都列：只列 .json 的导入框里，唯一带图片的那一份是不存在的文件（这个功能在普通权限下等于没做）。
        open.FileTypeFilter.Add(BackupContainer.ManifestExtension);
        open.FileTypeFilter.Add(BackupContainer.ContainerExtension);
        return (await PickAsync(open))?.Path;
    }

    /// <summary>
    /// 对话框里那两项的标签（说的是"带不带图片本体"，不是"哪种压缩格式"——store 不压缩，别提"压缩"）。
    /// <para>交的是身份，<b>取词点在调起对话框那一行</b>：那张下拉是即时消费的一次性 surface（不像状态行那样长命），
    /// 递给 <c>FileTypeChoices</c> 的必须是字符串，所以这里 <c>.Render()</c> 是合规出口（✅<see cref="PickerBlockedHint"/> 同一形状）。</para>
    /// </summary>
    private static LocMessage CarrierLabel(string extension)
        => LocMessage.Of(extension == BackupContainer.ContainerExtension
            ? "settings.data.backup.carrierZip" : "settings.data.backup.carrierManifest");

    /// <summary>
    /// 取得备份文件路径。普通权限会话仍用系统选择器（用户熟悉、能浏览）；提权会话里宿主调不通，
    /// 直接退回应用内输入框——**不让用户为了备份去关开关、降权限、重启**。
    /// 输入非法时带着原因再问一次（就地改正），而不是失败退出后再点一遍。
    /// </summary>
    private static async Task<string?> RequestBackupPathAsync(bool save, string suggestedPath)
    {
        if (!Privilege.IsElevated())
        {
            try { return await PickNativeAsync(save, Path.GetFileName(suggestedPath)); }
            catch (InvalidOperationException) { /* 宿主不可用（不止提权一种成因）：落到输入框 */ }
        }

        LocMessage? error = null;
        var text = suggestedPath;
        while (true)
        {
            var input = await CenteredDialog.PromptAsync(
                save ? LocMessage.Of("settings.data.exportTo") : LocMessage.Of("settings.data.importFrom"),
                // 那句"原因话"从今天起也住在表里（批次 WI-62）：Core 的 `BackupPathPolicy` 交回的是「键＋实参」，
                // 所以这里⛔ 再走 `common.rawValue` 那道门——那道门只装<b>数据</b>，装句子就是第二个措辞出处（✅WI-61d 片1 定口径）。
                message: error ?? PickerBlockedHint,
                placeholder: LocMessage.Of("settings.data.pathExample", suggestedPath),
                defaultText: text,
                primaryText: save ? LocMessage.Of("settings.data.export") : LocMessage.Of("settings.data.import"),
                owner: App.MainWindow);
            if (input is null) return null;   // 取消

            var (path, validation) = save
                ? BackupPathPolicy.ForExport(input, BackupService.SnapshotDirectory)
                : BackupPathPolicy.ForImport(input);
            if (validation is null) return path;

            // 校验不过就带着原因重问，且保留用户刚敲的内容——他要改的只是一个字符，不该从头再来。
            error = validation;
            text = input;
        }
    }

    /// <summary>备份目录里最近改动过的一份 .json（目录不存在/被占用时返回 null，不打断导入流程）。</summary>
    private static string? NewestBackupPath()
    {
        try
        {
            var dir = BackupService.SnapshotDirectory;
            if (!Directory.Exists(dir)) return null;
            // 两种载体一起认：带图片的那份导出是 .zip，只认 .json 会让"最近一份"回退到旧的那份，
            // 用户在导入框里看到的默认值就成了一个几周前的备份。
            return new DirectoryInfo(dir).EnumerateFiles()
                .Where(f => BackupContainer.IsBackupPath(f.Name))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Select(f => f.FullName)
                .FirstOrDefault();
        }
        catch (Exception ex)
        {
            // 只是"默认值取不到"，不是失败：用户照样能手输路径，故只记一行不弹提示。
            StarLog.Warn($"扫描备份目录失败，导入对话框将退回目录本身作默认值：{ex.Message}");
            return null;
        }
    }

    private async void ExportBackup_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsBackupBusy) return;
        ViewModel.IsBackupBusy = true;      // 必须覆盖"弹对话框"阶段：否则等待期间可重复点，多个 picker 并存在提权下更是必挂
        var token = ViewModel.BeginBackupCancelScope();   // 选完路径后的写盘段可取消（片212·P-36）
        try
        {
            // 先读开关：它同时决定建议名的扩展名与走哪条导出路。
            // 两条路是两个具名方法，不是一颗布尔参数——含义只写在被调方时，接线处写反是必然风险。
            var carry = ViewModel.BackupClipboardImagesEnabled;

            // 默认落在备份目录（那里已有"恢复前快照"），用户回车即接受，不必从 C:\ 一路敲过来。
            // 建议名里的扩展名跟着开关走：开着却提示 .json，用户会以为导出的是纯清单。
            var suggested = Path.Combine(BackupService.SnapshotDirectory,
                $"starmark-backup-{DateTimeText.BackupStamp(DateTimeOffset.UtcNow)}"
                + (carry ? BackupContainer.ContainerExtension
                         : BackupContainer.ManifestExtension));
            var target = await RequestBackupPathAsync(save: true, suggested);
            if (target is null) return;

            var written = carry
                ? await Task.Run(() => _backup.ExportWithClipImagesAsync(target, token), token)
                : null;
            if (written is not null)
            {
                // 那一行的七颗读数各是一句独立的话（外层句子留七颗可选槽，没出现的那一档交 null＝格式化时那一格自己变空）；
                // 字节数与路径都是<b>数据</b> ⇒ 走实参（✅P-178 口径，⛔ 抄进句子）。
                ViewModel.BackupStatus = LocMessage.Of(
                    "settings.data.backup.exportedWith", written.Path, written.ItemCount,
                    written.ClipImages > 0
                        ? LocMessage.Of("settings.data.backup.exportedImages", written.ClipImages,
                            StarMark.Abstractions.Clipboard.ClipAssets.DescribeBytes(written.ClipImageBytes))
                        : LocMessage.Of("settings.data.backup.exportedNoImages"),
                    written.MissingImages > 0 ? LocMessage.Of("settings.data.backup.exportedMissing", written.MissingImages) : null,
                    written.FailedImages > 0 ? LocMessage.Of("settings.data.backup.exportedFailed", written.FailedImages) : null,
                    // 画板那一族单独一颗槽（片146）：把"三块板四张图"说成"带了 7 个附件"，用户就没法核对自己那几块板跟没跟过去。
                    written.Boards > 0
                        ? LocMessage.Of("settings.data.backup.exportedBoards", written.Boards,
                            StarMark.Abstractions.Clipboard.ClipAssets.DescribeBytes(written.BoardBytes))
                        : null,
                    // 拖入文件那一族又是一颗槽（片292）：连内容都不是同一族，并进哪一族都说不清。
                    // "有认领但件不在"与"读不出来"两小段是这一句自己的嵌套槽，没出现的那一档交 null。
                    written.DropFiles > 0
                        ? LocMessage.Of("settings.data.backup.exportedDrops", written.DropFiles,
                            StarMark.Abstractions.Clipboard.ClipAssets.DescribeBytes(written.DropFileBytes),
                            written.MissingDrops > 0 ? LocMessage.Of("settings.data.backup.exportedDropsMissing", written.MissingDrops) : null,
                            written.FailedDrops > 0 ? LocMessage.Of("settings.data.backup.exportedDropsFailed", written.FailedDrops) : null)
                        : null,
                    // README 快照那一族又是一颗槽（片383）：「仓库没了也翻得到」的那份原文，并进哪一族都说不清。
                    written.Readmes > 0
                        ? LocMessage.Of("settings.data.backup.exportedReadmes", written.Readmes,
                            StarMark.Abstractions.Clipboard.ClipAssets.DescribeBytes(written.ReadmeBytes))
                        : null);
            }
            else
            {
                // 报实际写出去的那个名字：开关关着时若用户手输了 x.zip，那份文件仍是纯清单，
                // 名字会被改成 x.json（一个叫 .zip 的 JSON 会让下一个读它的人以为它坏了）。
                var plain = await Task.Run(() => _backup.ExportToFileAsync(target, token), token);
                ViewModel.BackupStatus = LocMessage.Of("settings.data.backup.exportedPlain", plain);
            }
            ViewModel.RefreshBackups();     // 刚导出那份必须立刻出现在下面列表里，否则用户会以为没写成
        }
        catch (OperationCanceledException)
        {
            // 用户自己按的取消：Core 那一侧已把写了一半的文件清掉（TryDeletePartial），
            // 这里只按事实报「没生成完整备份」，⛔ 套异常口吻（片212·P-36）。
            ViewModel.BackupStatus = LocMessage.Of("settings.data.backup.cancelledExport");
        }
        catch (Exception ex)
        {
            // 导出这条路上异常自己那句话本来就是<b>数据</b>（.NET 的原文，⛔ 没有句子可交表）⇒ 走 `common.rawValue` 那道门，
            // 屏幕上那行与改之前逐字相同（⛔ 顺手给它加一句"导出失败："＝本批没说要改它）。
            ViewModel.BackupStatus = LocMessage.Of("common.rawValue", ex.Message);
        }
        finally
        {
            ViewModel.EndBackupCancelScope();
            ViewModel.IsBackupBusy = false;
        }
    }

    private async void ImportBackup_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsBackupBusy) return;
        ViewModel.IsBackupBusy = true;      // 同导出：选择器阶段也要占住忙碌位，避免重复点击叠出第二个 picker
        try
        {
            // 默认指向最近一份备份（导入最常就是"回到上一次"），没有就直接给备份目录当输入起点。
            var suggested = NewestBackupPath()
                ?? BackupService.SnapshotDirectory + Path.DirectorySeparatorChar;
            var source = await RequestBackupPathAsync(save: false, suggested);
            if (source is null) return;
            await ImportFromPathAsync(source);
        }
        catch (Exception ex)
        {
            ViewModel.BackupStatus = LocMessage.Of("settings.data.backup.importFailed", ex.Message);
        }
        finally { ViewModel.IsBackupBusy = false; }
    }

    /// <summary>
    /// ㉝交换档导出（P-323·片361）：star＋标签＋笔记写成可交换 JSON——「我的东西拿得走」。
    /// <para>与备份导出同卡不同格式（备份＝回滚点含挂件与用户状态；交换＝可移植面只带星族内容），
    /// 状态行与忙碌位共用（同一张卡同一时刻只该有一个选择器/一条长跑）；量级是几 MB 的 JSON，
    /// 不设取消钮（备份导出几十 MB 才有这个需求）。</para>
    /// </summary>
    private async void ExportExchange_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsBackupBusy) return;
        ViewModel.IsBackupBusy = true;      // 选择器阶段就要占住：否则等待期间可重复点，叠出第二个 picker
        try
        {
            var target = await RequestExchangePathAsync();
            if (target is null) return;    // 用户取消
            var json = await _exchange.ExportAsync();
            await File.WriteAllTextAsync(target, json);
            ViewModel.BackupStatus = LocMessage.Of("settings.data.exchangeExported", target);
        }
        catch (Exception ex)
        {
            ViewModel.BackupStatus = LocMessage.Of("settings.data.exchangeExportFailed", ex.Message);
        }
        finally { ViewModel.IsBackupBusy = false; }
    }

    /// <summary>
    /// 交换档保存路径。普通权限走系统保存框（.json）；提权/宿主不可用退回应用内输入框——
    /// 同备份区规矩：不让用户为了导出去关开关、降权限、重启。返回 null＝用户取消。
    /// <para>手输路径没写扩展名时补 <c>.json</c>：名字跟着内容走——一份没有扩展名的 JSON
    /// 到了别的工具那里没人认。</para>
    /// </summary>
    private async Task<string?> RequestExchangePathAsync()
    {
        var suggestedName = $"starmark-stars-{DateTimeText.BackupStamp(DateTimeOffset.UtcNow)}.json";
        if (!Privilege.IsElevated())
        {
            try
            {
                var picker = new FileSavePicker();
                InitializeWithWindow.Initialize(picker, WindowInterop.GetHwnd(App.MainWindow!));
                picker.FileTypeChoices.Add(
                    LocMessage.Of("settings.data.exchangeFileLabel").Render(), new[] { ".json" });
                picker.SuggestedFileName = Path.GetFileNameWithoutExtension(suggestedName);
                return (await PickAsync(picker))?.Path;
            }
            catch (InvalidOperationException) { /* 宿主不可用（不止提权一种成因）：落到输入框 */ }
        }

        var text = Path.Combine(BackupService.SnapshotDirectory, suggestedName);
        while (true)
        {
            var input = await CenteredDialog.PromptAsync(
                LocMessage.Of("settings.data.exportTo"),
                message: PickerBlockedHint,
                placeholder: LocMessage.Of("settings.data.pathExample", text),
                defaultText: text,
                primaryText: LocMessage.Of("settings.data.export"),
                owner: App.MainWindow);
            if (input is null) return null;   // 取消
            if (!string.IsNullOrWhiteSpace(input))
            {
                var path = input.Trim();
                if (!Path.HasExtension(path)) path += ".json";
                return path;
            }
            text = input;   // 空白输入：带着默认值再问一次，他要改的只是一个字符
        }
    }

    /// <summary>
    /// ⑪清单导出（P-324·片363）：在册 star 生成给人读的清单（markdown/网页）——「我的 star 分享出去能读」。
    /// <para>与交换档导出同卡不同受众：交换档给机器（结构化 JSON 迁移），清单给人（阅读形分享）；
    /// 格式在保存框里选（.md/.html 双下拉），按扩展名分流引擎；状态行与忙碌位共用
    /// （同一张卡同一时刻只该有一个选择器/一条长跑）。</para>
    /// </summary>
    private async void ExportList_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsBackupBusy) return;
        ViewModel.IsBackupBusy = true;      // 选择器阶段就要占住：否则等待期间可重复点，叠出第二个 picker
        try
        {
            var target = await RequestListPathAsync();
            if (target is null) return;    // 用户取消
            // 按扩展名分流：.html 走网页渲染（自包含・双击即看）；其余走 markdown（默认格式，含补过 .md 的手输）
            var isHtml = string.Equals(Path.GetExtension(target), ".html", StringComparison.OrdinalIgnoreCase);
            var text = isHtml ? await _list.ExportHtmlAsync() : await _list.ExportMarkdownAsync();
            await File.WriteAllTextAsync(target, text);
            ViewModel.BackupStatus = LocMessage.Of("settings.data.listExported", target);
        }
        catch (Exception ex)
        {
            ViewModel.BackupStatus = LocMessage.Of("settings.data.listExportFailed", ex.Message);
        }
        finally { ViewModel.IsBackupBusy = false; }
    }

    /// <summary>
    /// 清单保存路径。普通权限走系统保存框（.md/.html 双格式下拉）；提权/宿主不可用退回应用内输入框——
    /// 同备份区规矩：不让用户为了导出去关开关、降权限、重启。返回 null＝用户取消。
    /// <para>手输路径没写扩展名时补 <c>.md</c>（默认格式）；写 <c>.html</c> 的由调用方按扩展名分流引擎。</para>
    /// </summary>
    private async Task<string?> RequestListPathAsync()
    {
        var suggestedName = $"starmark-stars-{DateTimeText.BackupStamp(DateTimeOffset.UtcNow)}.md";
        if (!Privilege.IsElevated())
        {
            try
            {
                var picker = new FileSavePicker();
                InitializeWithWindow.Initialize(picker, WindowInterop.GetHwnd(App.MainWindow!));
                // 双格式平级摆：markdown（贴进 README/博客）与网页（双击直接打开）是两种受众，不分高低
                picker.FileTypeChoices.Add(
                    LocMessage.Of("settings.data.listMarkdownLabel").Render(), new[] { ".md" });
                picker.FileTypeChoices.Add(
                    LocMessage.Of("settings.data.listHtmlLabel").Render(), new[] { ".html" });
                picker.SuggestedFileName = Path.GetFileNameWithoutExtension(suggestedName);
                return (await PickAsync(picker))?.Path;
            }
            catch (InvalidOperationException) { /* 宿主不可用（不止提权一种成因）：落到输入框 */ }
        }

        var text = Path.Combine(BackupService.SnapshotDirectory, suggestedName);
        while (true)
        {
            var input = await CenteredDialog.PromptAsync(
                LocMessage.Of("settings.data.exportTo"),
                message: PickerBlockedHint,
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

    /// <summary>
    /// ㉝交换档导入（P-323·片365·第四刀）：把别处导出的交换档读回来——谱原文「换机器数据不丢」的读侧收口。
    /// 与导出同卡成对相邻（导出/导入一颗业务的两向）；状态行与忙碌位共用（同一张卡同一时刻只该有一个选择器）；
    /// 引擎 fail-fast 的三张脸（不是本格式/版本不认/条目损坏）已是 LocMessage，原样交状态行——
    /// ⛔ 再包一层 exchangeImportFailed：那句是给「读文件都失败」的意外臂用的，两臂各走各的。
    /// </summary>
    private async void ImportExchange_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsBackupBusy) return;
        ViewModel.IsBackupBusy = true;      // 选择器阶段就要占住：否则等待期间可重复点，叠出第二个 picker
        try
        {
            var source = await RequestExchangeImportPathAsync();
            if (source is null) return;    // 用户取消
            var json = await File.ReadAllTextAsync(source);
            var result = await _exchange.ImportAsync(json);
            ViewModel.BackupStatus = LocMessage.Of("settings.data.exchangeImported", result.Imported, result.Skipped);
        }
        catch (BackupFormatException ex)
        {
            ViewModel.BackupStatus = ex.Reason;   // fail-fast 三张脸（片364）：键＋实参已在异常里，原样上屏
        }
        catch (Exception ex)
        {
            ViewModel.BackupStatus = LocMessage.Of("settings.data.exchangeImportFailed", ex.Message);
        }
        finally { ViewModel.IsBackupBusy = false; }
    }

    /// <summary>
    /// 交换档来源路径。普通权限走系统打开框（.json）；提权/宿主不可用退回应用内输入框——
    /// 同备份区规矩：不让用户为了导进去关开关、降权限、重启。返回 null＝用户取消。
    /// <para>手输路径 ⛔ 补扩展名：用户指向的是一份<b>已存在的文件</b>，名字是它本来的样子——
    /// 补了反而造出一个不存在的路径（导出侧补扩展名是因为那里要落盘新文件，方向相反）。</para>
    /// </summary>
    private static async Task<string?> RequestExchangeImportPathAsync()
    {
        if (!Privilege.IsElevated())
        {
            try
            {
                var open = new FileOpenPicker();
                InitializeWithWindow.Initialize(open, WindowInterop.GetHwnd(App.MainWindow!));
                // 只列 .json：交换档永远是纯 JSON（备份族的 .zip 容器不认——拿错档引擎第一道校验也会拒）
                open.FileTypeFilter.Add(".json");
                return (await PickAsync(open))?.Path;
            }
            catch (InvalidOperationException) { /* 宿主不可用（不止提权一种成因）：落到输入框 */ }
        }

        // 兜底默认值给「这台机器刚导出的那个位置」：换机场景档从别处来，用户手输；同机试链场景回车即达
        var example = Path.Combine(BackupService.SnapshotDirectory,
            $"starmark-stars-{DateTimeText.BackupStamp(DateTimeOffset.UtcNow)}.json");
        while (true)
        {
            var input = await CenteredDialog.PromptAsync(
                LocMessage.Of("settings.data.importFrom"),
                message: PickerBlockedHint,
                placeholder: LocMessage.Of("settings.data.pathExample", example),
                defaultText: "",
                primaryText: LocMessage.Of("settings.data.import"),
                owner: App.MainWindow);
            if (input is null) return null;   // 取消
            if (!string.IsNullOrWhiteSpace(input)) return input.Trim();
            // 空白输入再问一次：示例只是格式提示，真路径用户手里有
        }
    }

    /// <summary>列表里某一行的「恢复这份 / 用它回滚」：跳过选择器，直接走与导入完全相同的那条链。</summary>
    private async void RestoreBackup_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsBackupBusy) return;
        if (sender is not Microsoft.UI.Xaml.Controls.Button { Tag: BackupService.BackupFile file }) return;
        ViewModel.IsBackupBusy = true;
        try
        {
            await ImportFromPathAsync(file.Path);
        }
        catch (Exception ex)
        {
            ViewModel.BackupStatus = LocMessage.Of("settings.data.backup.restoreThrew", ex.Message);
        }
        finally { ViewModel.IsBackupBusy = false; }
    }

    /// <summary>
    /// 列表里某一行的「删除」：先确认、再删，成功与失败都要有一行回执。
    /// <para>确认框里必须带上"这一份属于哪一类"的代价说明——三种类删掉之后的后果不同
    /// （自动件还会再生成，手动件与恢复前快照不会），只看文件名分不出来。</para>
    /// <para>真正的路径校验在 <see cref="BackupService.DeleteBackup"/> 里（Core 那道闸）：
    /// 这里传的 <c>Tag</c> 来自目录扫描，但列表可能已经过期，不能当成"必然是备份件"。</para>
    /// </summary>
    private async void DeleteBackup_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Microsoft.UI.Xaml.Controls.Button { Tag: BackupService.BackupFile file }) return;
        var confirm = await CenteredDialog.ConfirmAsync(
            LocMessage.Of("settings.data.deleteBackupTitle"),
            // 句子里那两个换行⛔ 抄进表（规则 #100：表里不许有控制字符，换行是布局）⇒ 交成实参 {4}
            LocMessage.Of("settings.data.deleteBackupBody", file.FileName,
                StarMark.Abstractions.FileSizeText.Human(file.LengthBytes),
                DateTimeText.Minute(file.ModifiedUtc.ToLocalTime()),
                BackupRow.DeleteWarningFor(file.Kind), "\n"),
            LocMessage.Of("dialog.delete"), LocMessage.Of("dialog.cancel"),
            owner: App.MainWindow, dedupeKey: "deletebackup-" + file.FileName);
        if (!confirm) return;
        ViewModel.BackupStatus = BackupService.DeleteBackup(file.Path);
        ViewModel.RefreshBackups();
    }

    /// <summary>打开备份目录（备份就在本机，"去看一眼/自己拷走"不该让用户去地址栏敲路径）。</summary>
    private void OpenBackupFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dir = BackupService.SnapshotDirectory;
            Directory.CreateDirectory(dir);     // 首次使用时目录可能还没建；开着空目录也比报错有用
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{dir}\"")
            { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ViewModel.BackupStatus = LocMessage.Of("settings.data.backup.openFolderFailed", ex.Message);
            StarMark.Abstractions.StarLog.Warn($"打开备份目录失败：{ex.Message}");
        }
    }

    /// <summary>
    /// 把两句已交表的话<b>按当前语言叠成一行一句</b>：连接用的换行由<b>实参</b>递进来（⛔ 抄进表＝规则 #100：
    /// 表里不许有控制字符，换行是布局），而两半的<b>顺序</b>由那颗骨架键管（✅WI-61c 那颗 <c>autoBackupSentence</c> 同一口径：
    /// 在 C# 里用 <c>+</c> 拼成品字＝语序被定死在中文那一侧）。<paramref name="tail"/> 为 null 就等于"那一档没有话要说"。
    /// </summary>
    private static LocMessage Stack(LocMessage head, LocMessage? tail, string gap = "\n")
        => tail is null ? head : LocMessage.Of("settings.data.backup.lineJoin", head, tail, gap);

    /// <summary>
    /// 从一份已知路径导入。<b>「导入备份…」与列表里的「恢复这份」共用这一条</b>——
    /// 两条路径若各写一遍，摘要/合并-覆盖确认/恢复前快照这些护栏很容易只存在于其中一条。
    /// 调用方负责 <see cref="SettingsPageViewModel.IsBackupBusy"/> 的置位与异常兜底。
    /// </summary>
    private async Task ImportFromPathAsync(string source)
    {
        // 备份文件可达数十 MB：整份读盘 + 反序列化必须在后台线程做（Microsoft.Data.Sqlite 与
        // File/Json 都是同步实现，await 并不让出），否则"点导入备份"就是先冻住整个界面几秒。
        // 读盘与恢复两段都可取消（片212·P-36）：范围从进本方法圈到 return。
        var token = ViewModel.BeginBackupCancelScope();
        try
        {
            BackupEnvelope env;
            try
            {
                env = await Task.Run(() => BackupService.ReadAsync(source, token), token);
            }
            catch (BackupFormatException ex)
            {
                // 读 <c>Reason</c> 而不是 <c>Message</c>：后者从 WI-62 起只装键名（给日志 grep 用），
                // 屏幕上那一行必须按<b>现在</b>的语言取词（✅WI-57 那颗"设置页是长命宿主"的界）。
                ViewModel.BackupStatus = ex.Reason;
                return;
            }

            // 摘要直接从已解析的 env 算：旧代码再调 Peek(file.Path)，等于把整份备份第二次读盘+反序列化。
            var summary = BackupService.Summarize(env);
            var summaryBlock = Stack(
                LocMessage.Of("settings.data.backup.fileLine", Path.GetFileName(source)),
                Stack(LocMessage.Of("settings.data.backup.exportedLine",
                        DateTimeText.Minute(DateTimeOffset.FromUnixTimeSeconds(summary.ExportedAt).LocalDateTime)),
                    LocMessage.Of("settings.data.backup.countsLine", summary.ItemCount, summary.UserStateCount, summary.TagCount,
                        summary.HasWidgets ? LocMessage.Of("settings.data.backup.widgetsYes") : null)));

            // 统一走外部居中窗口（非 ContentDialog）：按用户主题着色、可拖动、不可重复。
            // 三选一场景（合并导入 / 覆盖导入 / 取消）用 ShowContentAsync 的 primary+secondary 双按钮。
            // 附件张数：确认框上那句"这份还带 N 张图"必须来自包本身，而不是清单里的条目数——
            // 后者会说"带了"而其实一张都没进包。只读中央目录，不解压，故留在 UI 线程上是几毫秒的事。
            // 画板那一族（片146）与拖入文件那一族（片292）各起各的句、各报各的数：
            // 把"三块板四张图两件拖入"并成"九个附件"，用户就没法在点下去之前核对自己那几块板跟没跟过去；
            // 而"没带图片"那句在只带板/只带拖入件时照旧是真话。
            var clipCount = BackupContainer.CountClipEntries(source);
            var boardCount = BackupContainer.CountBoardEntries(source);
            var dropCount = BackupContainer.CountDropEntries(source);
            var readmeCount = BackupContainer.CountReadmeEntries(source);
            var boardsNote = boardCount > 0 ? LocMessage.Of("settings.data.backup.carriesBoards", boardCount) : null;
            var dropsNote = dropCount > 0 ? LocMessage.Of("settings.data.backup.carriesDrops", dropCount) : null;
            var readmesNote = readmeCount > 0 ? LocMessage.Of("settings.data.backup.carriesReadmes", readmeCount) : null;
            // 三族"还带 N 件"各起各的句、哪一族没带就不占行。三元叠到第三层就读不动了（片383 起四族），
            // 改按"有话说的那几族"顺次叠——Stack 对 null 尾巴自动收起，没有一族时整段只剩图片那一句。
            var families = new List<LocMessage>();
            if (boardsNote is not null) families.Add(boardsNote);
            if (dropsNote is not null) families.Add(dropsNote);
            if (readmesNote is not null) families.Add(readmesNote);
            LocMessage? familiesNote = families.Count > 0 ? families[0] : null;
            for (var i = 1; i < families.Count; i++)
                familiesNote = Stack(familiesNote!, families[i]);
            var attachmentsNote = Stack(
                clipCount > 0
                    ? LocMessage.Of("settings.data.backup.carriesImages", clipCount)
                    : LocMessage.Of("settings.data.backup.noImages"),
                familiesNote);
            var guideBlock = Stack(
                LocMessage.Of("settings.data.backup.mergeLine"),
                Stack(LocMessage.Of("settings.data.backup.replaceLine"), LocMessage.Of("settings.data.backup.snapshotLine")));
            var body = Stack(summaryBlock, Stack(guideBlock, attachmentsNote, "\n\n"), "\n\n");
            var detailBlock = new TextBlock { TextWrapping = TextWrapping.Wrap };
            // 交身份给 LocText 那颗门而不是先 Render 成字符串：这张窗开着的时候换语言，那一格才跟着重贴（坑表 #276 那一族）。
            LocText.SetMessage(detailBlock, body);
            var choice = await CenteredDialog.ShowContentAsync(
                LocMessage.Of("settings.data.importBackupTitle"), detailBlock, owner: App.MainWindow, dedupeKey: "importbackup",
                // 340 → 380：片146 给这一格加了那句"还带 N 块画板"，真机读到那句被裁在窗沿外
                // （正文最后一行只露出半截，用户看不到"包里有几块板会回来"这件事就白说）。
                width: 480, height: 380,
                primaryText: LocMessage.Of("settings.data.importMerge"),
                secondaryText: LocMessage.Of("settings.data.importOverwrite"),
                cancelText: LocMessage.Of("dialog.cancel"));

            if (choice != CenteredDialog.HostedDialogResult.Committed
                && choice != CenteredDialog.HostedDialogResult.Secondary) return;

            var mode = choice == CenteredDialog.HostedDialogResult.Secondary ? RestoreMode.Replace : RestoreMode.Merge;
            // 附件从<b>这一份文件</b>里解：把路径一起递进去，服务层据此现算"条目认领哪些文件名"，
            // 调用方就没有机会把别的包里的名字写进图片目录。
            var rr = await Task.Run(() => _backup.RestoreAsync(
                env, mode, null, token, source), token);
            // Core 交回的那半句是身份（嵌套实参，靠 LocMessage.ToString 在贴上去那一刻取词）⇒
            // 这一行的两半从此同一语言（✅WI-61c 登记"⛔ 一批只改一半"要的就是这一格）。
            // 被取消的那一档单独走：Core 已按「走到哪一步」备好那两句（未动数据／停在半路＋快照），
            // ⛔ 再套「导入失败」口吻——取消不是事故（片212·P-36）。
            ViewModel.BackupStatus = rr.Success
                ? LocMessage.Of("settings.data.backup.withSnapshot", rr.Message, rr.SnapshotPath)
                : rr.Cancelled
                    ? rr.Message
                    : LocMessage.Of("settings.data.backup.importFailed", rr.Message);
            ViewModel.RefreshBackups();     // 这次恢复留下的快照要立刻可见——它就是"撤销"的入口

            // 恢复把画板写回盘上之后，那几块板的<b>索引件</b>当场补一遍（片146：矩阵那一行的前半与后半在这一格咬合）。
            // ⛔ 等下次开机才补：用户刚导完就去搜那块板，"要重启才搜得到"会被当成缺陷（P-53 那句"坏话要说在用户能做的那件事上"的反面＝
            // 一件本来能当场办成的事被排到了下次启动）。那颗回填是幂等的，⛔ 需要"哪几块"的名单。
            if (rr.Success && rr.BoardsRestored > 0)
            {
                _ = System.Threading.Tasks.Task.Run(async () =>
                {
                    try { await StarMark.UI.Boards.BoardSceneIndex.BackfillAsync(CancellationToken.None); }
                    catch (Exception bex)
                    {
                        StarMark.Abstractions.StarLog.Warn(
                            "boards.index.backfill.after-import " + bex.GetType().Name + " " + bex.Message);
                    }
                });
            }
        }
        catch (OperationCanceledException)
        {
            // 取消发生在读盘阶段（恢复阶段由 Core 交回 Cancelled 结果，不走这里）＝数据一个字节没动。
            ViewModel.BackupStatus = LocMessage.Of("settings.data.backup.cancelledBefore");
        }
        finally
        {
            ViewModel.EndBackupCancelScope();
        }
    }
}
