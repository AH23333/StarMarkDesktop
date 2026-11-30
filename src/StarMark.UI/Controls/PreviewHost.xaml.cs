#nullable enable
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using StarMark.Abstractions;
using StarMark.Abstractions.I18n;
using StarMark.Abstractions.Text;
using StarMark.Integrations.Clipboard;
using StarMark.UI.Helpers;
using StarMark.UI.ViewModels;
using Windows.Storage;
using Windows.Storage.Streams;

namespace StarMark.UI.Controls;

/// <summary>
/// QuickLook 风格内嵌预览：文本 / 图片 / PDF（Windows.Data.Pdf 首页渲染）/ 压缩包清单 /
/// 音频视频（MediaPlayerElement 内嵌播放）/ 链接。
/// 由 ItemCard 自包含调用（ContentDialog），无需各页面接线。
/// 不支持的格式不硬猜解码器——给出「用默认程序打开」的出口，交回 Windows 关联程序。
/// </summary>
public sealed partial class PreviewHost : UserControl
{
    private static readonly HashSet<string> ImageExts = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff", ".ico" };

    private static readonly HashSet<string> TextExts = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".md", ".markdown", ".rst", ".adoc", ".cs", ".xaml", ".json", ".xml", ".yml", ".yaml",
        ".toml", ".ini", ".cfg", ".conf", ".properties", ".log", ".sql", ".csv", ".tsv", ".js", ".mjs",
        ".ts", ".tsx", ".jsx", ".html", ".htm", ".css", ".scss", ".less",
        ".cpp", ".cc", ".h", ".hpp", ".c", ".java", ".kt", ".kts", ".py", ".rb", ".go", ".rs", ".sh",
        ".bat", ".cmd", ".ps1", ".psm1", ".pl", ".php", ".swift", ".lua", ".dart", ".scala", ".r",
        ".vue", ".svelte", ".graphql", ".proto", ".tex", ".cmake", ".gradle", ".vim", ".editorconfig",
        ".gitignore", ".gitattributes", ".sln", ".csproj", ".fsproj", ".vbproj", ".vcxproj",
        ".props", ".targets", ".nuspec", ".config",
    };

    private static readonly HashSet<string> PdfExts = new(StringComparer.OrdinalIgnoreCase) { ".pdf" };

    /// <summary>zip：BCL 列条目即有用预览。docx/xlsx/pptx 虽同为 zip 容器，列内部 XML 对办公用户是噪音，故不列。</summary>
    private static readonly HashSet<string> ArchiveExts = new(StringComparer.OrdinalIgnoreCase) { ".zip" };

    private static readonly HashSet<string> AudioExts = new(StringComparer.OrdinalIgnoreCase)
        { ".mp3", ".wav", ".m4a", ".aac", ".flac", ".wma", ".ogg", ".opus" };

    private static readonly HashSet<string> VideoExts = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".m4v", ".mkv", ".mov", ".avi", ".wmv", ".webm", ".mpg", ".mpeg", ".3gp" };

    private Windows.Media.Playback.MediaPlayer? _player;

    public ItemCardViewModel? ViewModel
    {
        get => _viewModel;
        set
        {
            _viewModel = value;
            _ = RenderAsync();
        }
    }

    private ItemCardViewModel? _viewModel;
    private bool _rendered;

    public PreviewHost()
    {
        InitializeComponent();
        Loaded += (_, _) => { if (_viewModel != null && !_rendered) _ = RenderAsync(); };
        // 对话框关闭即卸载：不停掉播放器会变成「预览窗口没了、声音还在放」。
        Unloaded += (_, _) => ReleasePlayer();
    }

    private async System.Threading.Tasks.Task RenderAsync()
    {
        _rendered = true;
        var vm = _viewModel;
        if (vm == null)
        {
            ShowFallback(LocMessage.Of("preview.fallback.none"), null, false);
            return;
        }

        ReleasePlayer();
        LoadingRing.IsActive = true;
        try
        {
            // 「盘上有没有这个文件」那一问进线程池（片251）：判据 IsPreviewableFile 本质是一次 File.Exists，
            // 冷盘／网络路径上可达秒级，卡的是预览窗点开后的那一帧。还原与判定本体（TryGetLocalFile）不动。
            var path = string.Empty;
            if (await System.Threading.Tasks.Task.Run(() => TryGetLocalFile(vm.Uri, out path)))
            {
                var ext = Path.GetExtension(path);
                if (PdfExts.Contains(ext))
                {
                    await ShowPdfAsync(path);
                    return;
                }
                if (ImageExts.Contains(ext))
                {
                    await ShowImageAsync(path);
                    return;
                }
                if (TextExts.Contains(ext))
                {
                    await ShowTextFileAsync(path);
                    return;
                }
                if (ArchiveExts.Contains(ext))
                {
                    await ShowArchiveAsync(path);
                    return;
                }
                if (AudioExts.Contains(ext) || VideoExts.Contains(ext))
                {
                    // 「音频/视频」是词（进失败回执那句里），交没取词的 LocMessage：取词落在贴上去那一刻。
                    var kind = AudioExts.Contains(ext)
                        ? LocMessage.Of("preview.media.kind.audio")
                        : LocMessage.Of("preview.media.kind.video");
                    await ShowMediaAsync(path, kind);
                    return;
                }
                // 本地文件但没打算支持解码的格式（rar/7z、office 旧格式、exe、字体…）：
                // 不猜、不把路径当正文糊上去，直接说明并交回系统关联程序。
                ShowFallback(LocMessage.Of("common.rawValue", Path.GetFileName(path)),
                    LocMessage.Of("preview.unsupported", string.IsNullOrEmpty(ext)
                        ? LocMessage.Of("preview.unsupported.noext")
                        : LocMessage.Of("preview.unsupported.ext", ext)),
                    true, LocMessage.Of("preview.open.local"));
                return;
            }

            if (vm.Uri.StartsWith("http://") || vm.Uri.StartsWith("https://"))
            {
                ShowWeb(vm);
                return;
            }

            // 通用文本（描述 / 笔记 / 剪贴板内容）
            var body = FirstNonEmpty(vm.Description, vm.Subtitle, vm.Notes, vm.Title);
            if (!string.IsNullOrEmpty(body))
                ShowText(body);
            else
                ShowFallback(LocMessage.Of("common.rawValue", vm.Title), LocMessage.Of("preview.empty.item"), false);
        }
        catch (Exception ex)
        {
            ShowFallback(LocMessage.Of("common.rawValue", vm.Title), LocMessage.Of("preview.failed", ex.Message), false);
        }
        finally
        {
            LoadingRing.IsActive = false;
        }
    }

    /// <summary>
    /// 预览只接"磁盘上真的存在、且已归一的绝对路径"那一个候选。
    /// 还原规则本身（两类互补的 <c>file://</c> 生产者）归 <c>LocalFileIdentity.TryExistingPath</c> 一颗，
    /// 这里只交本宿主的判定语义：<b>文件</b>（目录不预览）＋ <see cref="Path.GetFullPath"/> 相等（拒绝 <c>..</c>／相对遍历）。
    /// </summary>
    private static bool TryGetLocalFile(string? uri, out string path)
        => StarMark.Abstractions.LocalFileIdentity.TryExistingPath(uri, IsPreviewableFile, out path);

    private static bool IsPreviewableFile(string p)
        => !string.IsNullOrEmpty(p) && File.Exists(p) && Path.GetFullPath(p) == p;

    private async System.Threading.Tasks.Task ShowImageAsync(string path)
    {
        ImageScroll.Visibility = Visibility.Visible;
        var bmp = new BitmapImage { DecodePixelWidth = 900 };
        try
        {
            await bmp.SetSourceAsync(await FileRandomAccessStream(path));
            ImagePreview.Source = bmp;
        }
        catch
        {
            ShowFallback(LocMessage.Of("common.rawValue", Path.GetFileName(path)),
                LocMessage.Of("preview.image.decode.failed"), true, LocMessage.Of("preview.open.local"));
        }
    }

    private async System.Threading.Tasks.Task ShowPdfAsync(string path)
    {
        try
        {
            var file = await StorageFile.GetFileFromPathAsync(path);
            var doc = await Windows.Data.Pdf.PdfDocument.LoadFromFileAsync(file);
            if (doc.PageCount == 0)
            {
                ShowFallback(LocMessage.Of("common.rawValue", Path.GetFileName(path)),
                    LocMessage.Of("preview.pdf.no.pages"), true, LocMessage.Of("preview.open.local"));
                return;
            }

            using var page = doc.GetPage(0);
            var pageStream = new InMemoryRandomAccessStream();
            await page.RenderToStreamAsync(pageStream);

            ImageScroll.Visibility = Visibility.Visible;
            var bmp = new BitmapImage();
            pageStream.Seek(0);
            await bmp.SetSourceAsync(pageStream);
            ImagePreview.Source = bmp;
        }
        catch (Exception ex)
        {
            ShowFallback(LocMessage.Of("common.rawValue", Path.GetFileName(path)),
                LocMessage.Of("preview.pdf.render.failed", ex.Message), true, LocMessage.Of("preview.open.local"));
        }
    }

    /// <summary>
    /// 音频 / 视频内嵌播放（尽力而为）：解码失败不静默——回落到「用默认程序打开」。
    /// 走 StorageFile 而非 <c>new Uri(path)</c>：文件名里的 <c>#</c> 会被 Uri 当片段截断。
    /// </summary>
    private async System.Threading.Tasks.Task ShowMediaAsync(string path, LocMessage kind)
    {
        var ui = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
        var file = await StorageFile.GetFileFromPathAsync(path);
        var player = new Windows.Media.Playback.MediaPlayer
        {
            Source = Windows.Media.Core.MediaSource.CreateFromStorageFile(file),
            AutoPlay = false,
        };
        player.MediaFailed += (_, args) => ui?.TryEnqueue(() =>
        {
            if (!ReferenceEquals(_player, player)) return;   // 已被新一次渲染取代
            ReleasePlayer();
            ShowFallback(LocMessage.Of("common.rawValue", Path.GetFileName(path)),
                LocMessage.Of("preview.media.failed", kind, args.ErrorMessage), true, LocMessage.Of("preview.open.local"));
        });
        _player = player;
        MediaPreview.SetMediaPlayer(player);
        MediaPreview.Visibility = Visibility.Visible;
    }

    /// <summary>停掉并释放播放器：预览对话框关掉后不该还在放音、握着文件句柄。</summary>
    private void ReleasePlayer()
    {
        var p = _player;
        _player = null;
        if (p is null) return;
        p.Pause();
        p.Source = null;
        p.Dispose();
        MediaPreview.Visibility = Visibility.Collapsed;
    }

    /// <summary>zip：BCL 直接列条目，让用户不进资源管理器就知道包里有什么。
    /// 读包与列条目整段进线程池（片251）：压缩包可以躺在冷盘上、条目可以上万，卡的是预览窗点开后的那一帧。</summary>
    private async System.Threading.Tasks.Task ShowArchiveAsync(string path)
    {
        try
        {
            var listing = await System.Threading.Tasks.Task.Run(() =>
            {
                using var zip = System.IO.Compression.ZipFile.OpenRead(path);
                var sb = new StringBuilder();
                // 头行与省略行的词住表里（项/件那颗量词也是语言）；两颗前导空格是清单的排版（与条目行同款），⛔ 混进词里。
                sb.AppendLine(Locale.Fmt("preview.zip.header", Path.GetFileName(path),
                    StarMark.Abstractions.FileSizeText.Human(new FileInfo(path).Length), zip.Entries.Count));
                const int cap = 80;
                foreach (var entry in zip.Entries.Take(cap))
                    sb.AppendLine($"  {entry.FullName}  {StarMark.Abstractions.FileSizeText.Human(entry.Length)}");
                if (zip.Entries.Count > cap)
                    sb.AppendLine("  " + Locale.Fmt("preview.zip.more", zip.Entries.Count - cap));
                return sb.ToString();
            });
            ShowText(listing);
        }
        catch
        {
            ShowFallback(LocMessage.Of("common.rawValue", Path.GetFileName(path)),
                LocMessage.Of("preview.zip.unreadable"), true, LocMessage.Of("preview.open.local"));
        }
    }

    private async System.Threading.Tasks.Task ShowTextFileAsync(string path)
    {
        // 取长度与读首段整段进线程池（片251）：FileInfo.Length 与文件打开在冷盘／网络路径上可达秒级，
        // 卡的是预览窗点开后的那一帧。解码判据（P-132）不动，仍在拿到字节之后。
        var (bytes, read) = await System.Threading.Tasks.Task.Run(async () =>
        {
            var buffer = new byte[Math.Min(new FileInfo(path).Length, 200_000)];
            await using var fs = File.OpenRead(path);
            var read = await fs.ReadAsync(buffer.AsMemory(0, buffer.Length));
            return (buffer, read);
        });
        // P-132：磁盘上的文本文件不归我们定编码——BOM / 声明 / UTF-8 探测都不通才跟随本机 ANSI 码页。
        var text = ExternalText.Decode(bytes, read, null, AnsiText.Decode, AnsiText.SystemAnsiCodePage).Text;
        ShowText(text);
    }

    private static async System.Threading.Tasks.Task<IRandomAccessStream> FileRandomAccessStream(string path)
    {
        var file = await StorageFile.GetFileFromPathAsync(path);
        return await file.OpenReadAsync();
    }

    private void ShowText(string text)
    {
        TextScroll.Visibility = Visibility.Visible;
        // 空文那颗「（空）」也是词：与正文同一条注册路（SetMessage 换句即换注册，无残留、换语言同贴）。
        LocText.SetMessage(TextPreview, string.IsNullOrWhiteSpace(text)
            ? LocMessage.Of("preview.text.empty")
            : LocMessage.Of("common.rawValue", text.Trim('\uFEFF').TrimEnd('\r', '\n')));
    }

    private void ShowWeb(ItemCardViewModel vm)
    {
        FallbackPanel.Visibility = Visibility.Visible;
        // 标题与那行 URL 都是机器事实：走 common.rawValue 那道门，与词句同一条注册路（换语言重贴对它无害）。
        LocText.SetMessage(FallbackTitle, LocMessage.Of("common.rawValue", FirstNonEmpty(vm.Title, vm.Uri) ?? vm.Uri));
        LocText.SetMessage(FallbackDetail, LocMessage.Of("common.rawValue", vm.Uri));
        OpenButton.Visibility = Visibility.Visible;
        LocText.SetMessage(OpenButton, LocMessage.Of("preview.open.browser"));
    }

    /// <param name="title">抬头：文件名/条目标题这类机器事实，调用方交 <c>common.rawValue</c> 包装。</param>
    /// <param name="detail">那句回执；没有话交 <c>null</c>（同一条路摘掉注册，⛔ 留着等换语言贴回旧句）。</param>
    /// <param name="openText">主按钮文案；省略时按 uri 是网页还是本地文件自动选「在浏览器中打开」/「用默认程序打开」那两颗键。</param>
    private void ShowFallback(LocMessage title, LocMessage? detail, bool showOpen, LocMessage? openText = null)
    {
        FallbackPanel.Visibility = Visibility.Visible;
        LocText.SetMessage(FallbackTitle, title);
        LocText.SetMessage(FallbackDetail, detail);
        OpenButton.Visibility = showOpen ? Visibility.Visible : Visibility.Collapsed;
        if (!showOpen) return;
        var isWeb = _viewModel?.Uri is { } u
            && (u.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
        // 交出去的是「键＋实参」，念词落在 SetMessage 那一拍：调用方给的那句优先，省略时按网页/本机文件选一颗。
        LocText.SetMessage(OpenButton, openText ?? LocMessage.Of(isWeb ? "preview.open.browser" : "preview.open.local"));
    }

    private static string? FirstNonEmpty(params string?[] values)
        => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var uri = _viewModel?.Uri;
        if (!string.IsNullOrWhiteSpace(uri))
        {
            // 经统一入口打开：套用协议白名单闸门，并让 file:// 走 ShellExecute（直调 LaunchUriAsync 对 file:// 静默失效）。
            // 批次 VR：这里原来是 `_ = LauncherEx.OpenAsync(uri)`——预览窗里点"打开"没反应时，连一句为什么都听不到。
            StarMark.UI.Helpers.ItemCardActions.OpenUriAndReport(uri, _viewModel?.Id ?? 0);
        }
    }
}