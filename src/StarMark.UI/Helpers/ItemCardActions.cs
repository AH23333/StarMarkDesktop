#nullable enable
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using StarMark.Abstractions;
using StarMark.Abstractions.Clipboard;
using StarMark.Abstractions.I18n;
using StarMark.Integrations.Clipboard;
using StarMark.UI.Services;
using StarMark.UI.ViewModels;

namespace StarMark.UI.Helpers;

/// <summary>
/// ItemCard 操作集中处理：打开条目 / 编辑笔记 / 编辑标签 / 隐藏 / 置顶 / 复制链接 / 复制图片 / 打开所在位置。
/// 供所有页面复用，避免重复实现 ContentDialog 逻辑。
/// 所有入口都有异常保护并写 StarLog——async void 中的未捕获异常会直接命中全局 UnhandledException。
/// </summary>
public static class ItemCardActions
{
    /// <summary>
    /// 条目标签被改动后触发（增/删/重设）。供搜索页/文件夹页订阅——
    /// 用户在内联编辑标签后，当前的条件搜索与浏览结果需要实时刷新（对齐扩展实时条件搜索）。
    /// 在 UI 线程触发（调用方均为 UI 事件处理器，async void 默认回到 UI 同步上下文）。
    /// </summary>
    public static event Action? ItemTagsChanged;

    public static IItemRepository GetRepo() => App.Services.GetRequiredItemRepository();

    /// <summary>
    /// 确保一条「实时源虚拟条目」（Everything 文件结果：Id=0、查询时从不入库）已登记进主库，返回其真实 Id；
    /// 已入库条目（Id&gt;0）原样返回其 Id。<b>只登记索引记录（复用同步口径的幂等 upsert），绝不移动 / 改名 / 删除磁盘上的实际文件。</b>
    /// 登记会把真实 Id 回填到 <paramref name="item"/>——其宿主 <see cref="ItemCardViewModel"/> 随即指向真实条目，
    /// 故紧随其后的置顶/隐藏/标签/笔记等按 Id 写库的操作得以生效。缺 (Source, SourceId) 业务键无法登记时返回 0。
    /// </summary>
    public static async Task<long> EnsureRecordedAsync(Item? item, CancellationToken ct = default)
    {
        if (item is null) return 0;
        if (item.Id > 0) return item.Id;
        return await GetRepo().RecordItemAsync(item, ct);
    }

    public static async void Open(XamlRoot xamlRoot, long itemId)
    {
        try
        {
            var repo = GetRepo();
            var item = await repo.GetByIdAsync(itemId, CancellationToken.None);
            if (item is null) return;
            // 剪贴板条目没有可启动的目标，对它"打开"＝把正文复制回剪贴板。各页/组件都从这一个入口进来，
            // 所以在这里收口一次即可；否则搜索页右键一条剪贴板记录点"打开"会静默无事发生。
            if (ClipboardPolicy.OpensAsCopy(item.Type, item.Uri)) { CopyUri(new ItemCardViewModel(item)); return; }
            // 一块板「点开这一行」＝把那块板请回画布。⛔ 走下面那一路：那颗 <c>.excalidraw</c> 交给系统关联
            // 程序，今天端出来的是记事本里一屏 JSON——用户要的是画布上那块板（片146＝「场景 → 可检索」那行的后半：
            // 搜到了还得点得开）。判据在 Core 的 BoardPolicy.OpensAsScene，起窗与托盘那两颗入口同一颗主人。
            if (StarMark.Core.Boards.BoardPolicy.OpensAsScene(item.Type))
            {
                try { await StarMark.UI.Boards.BoardsWindows.OpenSceneAsync(item.SourceId); }
                catch (Exception ex)
                {
                    StarLog.Warn("boards.open.failed: " + ex.Message);
                    App.MainWindow?.ShowError(LocMessage.Of("boards.openFailedTitle"),
                        LocMessage.Of("boards.openFailedBody"));
                }
                return;
            }
            if (!string.IsNullOrEmpty(item.Uri))
            {
                // 打开埋点（片368·P-325 ⑥「被遗忘的 star」）：记下「这一条刚被打开」——排在启动
                // 之前（点开即访问：开不开得成是本地系统的事，用户「我要看它」的意图已经表达）。
                // fire-and-forget：不许让一次埋点写库拖慢启动路径，也不许它的失败炸开条目；
                // 写面 TouchOpenedAsync 零行命中（行刚被同步删）静默，不是错。
                try
                {
                    _ = repo.TouchOpenedAsync(item.Id, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), CancellationToken.None);
                }
                catch (Exception touchEx)
                {
                    StarLog.Warn($"touch.opened failed (id={item.Id}): {touchEx.Message}");
                }
                ReportOpenFailure(item.Id, await LauncherEx.TryOpenDetailedAsync(item.Uri));
            }
        }
        catch (Exception ex)
        {
            StarLog.Error($"打开条目失败 (id={itemId})", ex);
        }
    }

    /// <summary>
    /// 按卡片视图模型打开条目。<b>未入库的实时源虚拟条目（Everything 本地文件结果 Id=0）库里必然查不到，
    /// 旧的"只按 Id 打开"对它们静默失效</b>——现象即"文件夹能开、文件点了没反应"。Id≤0 时直接按其 Uri 走
    /// <see cref="LauncherEx"/>（ShellExecute：文件交系统关联程序，无关联则由 Windows 提示选应用；文件夹在资源管理器打开）；
    /// 已入库条目仍按 Id 取最新库值，行为不变。
    /// </summary>
    public static async void Open(XamlRoot xamlRoot, ItemCardViewModel? vm)
    {
        if (vm is null) return;
        if (vm.Id <= 0) { ReportOpenFailure(vm.Id, await LauncherEx.TryOpenDetailedAsync(vm.Uri)); return; }
        Open(xamlRoot, vm.Id);
    }

    /// <summary>
    /// 只有一条地址时的打开入口（组件行、预览窗内按钮这类"手上没有视图模型"的宿主）。
    /// <para>批次 VR 加的：同一句"打开的回报"原来在六个宿主各被 <c>await LauncherEx.OpenAsync(...)</c>／
    /// <c>_ = ...</c> 扔掉一次——<b>症状与 VQ 那条一模一样，只是换了宿主</b>。现在所有入口都汇到这里或
    /// <see cref="Open(XamlRoot, ItemCardViewModel?)"/>，坏消息只有一条出路。</para>
    /// <para><paramref name="itemId"/> 传 0（实时源虚拟行／快捷入口合成行）＝库里没这东西，按"只说不删"处理。</para>
    /// </summary>
    public static async void OpenUriAndReport(string? uri, long itemId = 0)
        => ReportOpenFailure(itemId, await LauncherEx.TryOpenDetailedAsync(uri));

    /// <summary>
    /// 「点开这一行」的坏消息要说得出、并且落在用户能做的那件事上（批次 VQ，P-53/P-54 同口径）。
    /// <para>原来这里 <c>await LauncherEx.OpenAsync(...)</c> 把回报的那句话丢掉了——而那句话其实一直写得好好的，
    /// 只是没人递到界面：<b>症状"点了毫无反应"不是缺文案，是把已有的文案扔在了 await 的返回值里</b>。</para>
    /// <para>只有 <see cref="OpenFailure.MissingOnDisk"/> 这一类才递出「从库里删掉这一行」：那一行是我们自己的索引、
    /// 盘上已经没有东西可指。其余四类不给这颗按钮——"系统里没有能开它的程序"删行反而是把用户想开的东西弄丢，
    /// 没地址／协议被挡／认不出地址就更不该由用户来清理数据。<paramref name="itemId"/> 为 0＝这行没有库身份，同样只说不删。</para>
    /// <para>⚠ 每一次"打不开"都同时写一行日志：这条出口以前只在界面上停 8 秒，界面上的话没人截图我就取不到证据
    /// （批次 VQ 的真原话就是「点击也无反应…也没有告知用户'该内容已不存在，建议删除'的提醒」——
    /// 那一族当时在日志里一个字都没有，只能靠只读查库反推；批次 VS 更正过：VR 当年给这句挂了两条"另外的反馈"，
    /// 逐字核对后那两条不是用户说的，见坑表 #252。欠账本身是真的）。</para>
    /// </summary>
    private static void ReportOpenFailure(long itemId, (OpenFailure Kind, string? Message) outcome)
    {
        var (kind, message) = outcome;
        if (kind == OpenFailure.None || string.IsNullOrEmpty(message)) return;
        StarLog.Warn($"打不开这一行（{kind}，id={itemId}）：{message}");
        if (kind != OpenFailure.MissingOnDisk || itemId <= 0)
        {
            App.MainWindow?.ShowError(LocMessage.Of("card.open.fail"), LocMessage.Of("common.rawValue", message));
            return;
        }
        App.MainWindow?.ShowErrorWithAction(LocMessage.Of("card.open.fail"), LocMessage.Of("common.rawValue", message),
            LocMessage.Of("card.deleteRow.remove"), () => DeleteFileRow(itemId));
    }

    /// <summary>
    /// 删掉一条本机文件条目（<b>只删行，绝不动磁盘</b>）。删完当场说删了几条——静默删掉会让人以为"还是没反应"，
    /// 而那正是这一批要消掉的那个症状。
    /// </summary>
    public static async void DeleteFileRow(long itemId)
    {
        try
        {
            var removed = await GetRepo().DeleteFileEntriesAsync(new[] { itemId }, CancellationToken.None);
            App.MainWindow?.ShowNotice(
                removed > 0 ? LocMessage.Of("card.deleteRow.done") : LocMessage.Of("card.deleteRow.already"),
                removed > 0 ? LocMessage.Of("card.deleteRow.doneBody")
                            : LocMessage.Of("card.deleteRow.alreadyBody"));
        }
        catch (Exception ex)
        {
            StarLog.Error($"删除本机文件条目失败 (id={itemId})", ex);
            App.MainWindow?.ShowError(LocMessage.Of("card.delete.fail"), LocMessage.Of("common.rawValue", ex.Message));
        }
    }

    /// <summary>打开所在位置：本地文件 → 资源管理器定位；其余类型无位置概念。</summary>
    public static async void OpenLocation(ItemCardViewModel vm)
    {
        try
        {
            if (!vm.HasOpenLocation) return;
            // 还原规则（两类互补的 file:// 生产者）归 LocalFileIdentity 一颗，别再在这里只写一半：
            // 只试原始形态时，剪贴板图片行那类 percent 编码的 Uri 会还原成带 %XX 的假路径 ⇒ 磁盘上不存在 ⇒ 静默不定位。
            // 本宿主的判定留在本地：① 只在本地命名空间（UNC/设备路径在解析那一刻就让 Windows 发起 SMB 并出示
            // NTLM 凭据——被污染备份/快照的 uri 点一下「打开位置」即出网，决策 L4 拒、映射盘符照旧放）；
            // ② 不含引号（这条启动点不经 LaunchGuard.IsAllowedScheme，路径直拼进 explorer.exe
            // 命令行、被子进程重切参数；被污染备份/快照的 uri 可携双引号越界注入额外参数 → 任意本地程序被执行）；
            // ③ 磁盘上真有这个东西（合法「打开所在位置」恒满足；对已删除/伪造路径 explorer 本就无意义）。
            // 三道里的「在不在盘上」这一问进线程池（片251）：冷盘／网络路径上可达秒级，卡的是按下菜单后的那一帧。
            var localPath = string.Empty;
            if (!await Task.Run(() => LocalFileIdentity.TryExistingPath(vm.Uri, IsShellSelectTarget, out localPath))) return;
            System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{localPath}\"");
        }
        catch (Exception ex)
        {
            StarLog.Error($"打开所在位置失败 (id={vm.Id}, uri={vm.Uri})", ex);
        }
    }

    /// <summary>复制链接/路径到剪贴板（file:// 转本地路径）。</summary>
    public static async void CopyUri(ItemCardViewModel vm)
    {
        try
        {
            var text = vm.Uri;
            if (text.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            {
                // 复制出去的东西要"粘进资源管理器就能用"：先取磁盘上真存在的那个候选——
                // 剪贴板图片行/快捷启动那些 percent 编码形态，只试原始形态会复制出一条带 %XX 的假路径。
                // 两个候选都不存在时照抄原始形态（保留 '#'/%，与改道前一致），不猜、不静默造路径。
                // 「在不在盘上」这一问进线程池（片251）：冷盘／网络路径上可达秒级，卡的是点「复制」后的那一帧。
                var real = string.Empty;
                if (await Task.Run(() => LocalFileIdentity.TryExistingPath(text, LauncherEx.ExistsOnDisk, out real))) text = real;
                else if (LocalFileIdentity.TryPathFromUri(text, out var localPath)) text = localPath;
            }
            else if (ClipboardPolicy.OpensAsCopy(vm.Type, text))
            {
                // 剪贴板历史条目没有 URI，正文才是"可复制的东西"。这里若照抄空串，
                // 菜单点下去毫无反应（还静默），等于一个看着能点其实无效的动作。
                text = vm.Description ?? string.Empty;
            }
            if (text.Length == 0) return;

            // 先登记回声再写剪贴板：不登记的话，开着剪贴板历史时"在应用里复制一次"会被自己再记一条，
            // 表现为"我只是翻了翻列表，它自己重排了"。顺序不能反——写入是同步的，登记慢了就可能已被采集读到。
            App.NoteClipboardOwnWrite(text);

            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetText(text);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
            // Flush：SetContent 默认是延迟渲染，主窗口/组件被挂起或进程退出时内容会丢。
            // 用户点了"复制"就该在剪贴板里，不靠应用还活着。
            Windows.ApplicationModel.DataTransfer.Clipboard.Flush();
        }
        catch (Exception ex)
        {
            StarLog.Error($"复制链接失败 (id={vm.Id})", ex);
        }
    }

    /// <summary>
    /// 「复制图片」：把<b>位图数据</b>放进剪贴板。它与 <see cref="CopyUri"/> 是两件事，且这区别是用户看得见的——
    /// 交路径时画图/Word/浏览器粘出来的是一串文字，交位图才粘出一张图（真机坏法见 ClipIMG-2c：
    /// 把 <c>file://</c> 递给 <c>SetBitmap</c>，系统按"复制了一个文件"呈现，症状就是"只能复制路径"）。
    /// <para><b>刻意自包含、不走页面事件</b>（同 <see cref="DeleteClipboard"/>）：卡片被剪贴板页 / 文件夹树 /
    /// 搜索页 / 组件行十余处复用，靠宿主订阅的话，没订阅的那几处又是一个"看着能点其实没反应"的菜单项。</para>
    /// <para>读盘与转码整段离 UI 线程：文件夹树里挑中的可能是一张几十 MB 的 TIFF。</para>
    /// </summary>
    public static async void CopyImage(ItemCardViewModel vm)
    {
        try
        {
            // 判据只有一份：菜单上不该出现这一项时，这里也不动剪贴板（否则宿主页面自己挂的按钮会绕过规则）。
            if (!vm.CanCopyAsImage) return;

            // 历史行走 TryReadEntryImage（"是哪个文件"要过 ClipAssets 的名字名册——备份文件里回来的
            // Uri 可以是任意字符串）；文件行按路径问那一条读文件的入口。两条路共用同一个解码原语。
            var (png, frame, why) = vm.IsClipboardImageRow
                ? await Task.Run(() => ReadEntryImage(vm), CancellationToken.None)
                : await Task.Run(() => ClipboardImageStore.TryReadFileAsPngAsync(
                    LocalFileIdentity.TryExistingPath(vm.Uri, LauncherEx.ExistsOnDisk, out var localPath) ? localPath : null,
                    CancellationToken.None), CancellationToken.None);

            if (png is null)
            {
                // 坏消息要说得出为什么、并落在用户能做的那件事上（P-54 同口径）：
                // 只回一句"复制失败"，他只能去猜是程序坏了还是这张图坏了。
                App.MainWindow?.ShowError(LocMessage.Of("card.copyImage.fail"),
                    why ?? LocMessage.Of("card.image.unreadable"));
                return;
            }

            // 先登记像素回声再写剪贴板，顺序不能反：WM_CLIPBOARDUPDATE 在 SetContent 之后就到，
            // 登记晚一步就挡不住那一帧——症状是"每右键复制一次图片，剪贴板历史多出一条"。
            App.NoteClipboardOwnImageWrite(frame.Bgra);

            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetBitmap(Windows.Storage.Streams.RandomAccessStreamReference
                .CreateFromStream(ClipboardImageStore.StreamOf(png)));
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
            Windows.ApplicationModel.DataTransfer.Clipboard.Flush();   // 不 Flush，窗口一挂起内容就没了
        }
        catch (Exception ex)
        {
            StarLog.Error($"复制图片失败 (id={vm.Id}, uri={vm.Uri})", ex);
            App.MainWindow?.ShowError(LocMessage.Of("card.copyImage.fail"), LocMessage.Of("common.rawValue", ex.Message));
        }
    }

    /// <summary>把一条图片历史/图片文件贴到桌面上（ClipIMG-P3：接合贴图管线，收官格）。
    /// <para>与 <see cref="CopyImage"/> 是两个动作，共用同一个读与同一套读不出的说法：那颗交像素给
    /// 剪贴板（所以要登记回声——不登记，每复制一次历史就多一条自采集），这颗<b>不经剪贴板</b>，
    /// 没有回声问题；成功也<b>不在此处另报一句</b>——"已钉住（共 N 张，上限 M 张）"由 PinManager
    /// 的通知卡统一说话，这里再报就成同一件事两种措辞。</para>
    /// <para>判据只有一份："这类行有没有这个动作"仍是 <c>CanCopyAsImage</c>（菜单两处与这里都读它），
    /// 这颗只再多问一句"这张的像素这会儿还在不在"（<c>CanPinAsImage</c>，用的是卡片构造时已经算好的那个位，
    /// 不在菜单构建里 stat 文件）。文件真不在时那条路仍由读盘那一步带着原因报告（P-54 同口径）。</para>
    /// <para>摆放＝光标屏工作区居中（判据在 <c>ItemCardPolicy.CenteredPlacement</c>，可单测）；
    /// 探测不到光标屏时老实退回 (0,0) 并写日志——比"贴不出去"更贴近用户按下的意图，
    /// 那张窗仍可拖走，而拒绝执行没有第二次机会。</para></summary>
    public static async void PinImageToDesktop(ItemCardViewModel vm)
    {
        try
        {
            if (!vm.CanPinAsImage) return;

            var (png, frame, why) = vm.IsClipboardImageRow
                ? await Task.Run(() => ReadEntryImage(vm), CancellationToken.None)
                : await Task.Run(() => ClipboardImageStore.TryReadFileAsPngAsync(
                    LocalFileIdentity.TryExistingPath(vm.Uri, LauncherEx.ExistsOnDisk, out var localPath) ? localPath : null,
                    CancellationToken.None), CancellationToken.None);

            if (png is null || frame.Width <= 0 || frame.Height <= 0)
            {
                App.MainWindow?.ShowError(LocMessage.Of("card.pinImage.fail"),
                    why ?? LocMessage.Of("card.image.unreadable"));
                return;
            }

            var cursorWork = WindowInterop.MonitorWorkAreaAtCursor();
            if (cursorWork is null) StarLog.Info("[ClipIMG-P3] 光标所在屏没探到，贴图落 (0,0)");
            var work = cursorWork?.Work;
            var placement = ItemCardPolicy.CenteredPlacement(
                work?.X ?? 0, work?.Y ?? 0, work?.Width ?? frame.Width, work?.Height ?? frame.Height,
                frame.Width, frame.Height);

            // 交出去即完：PinManager 自己判上限、自己广播，那扇窗本身就是编辑器（PN 口径）。
            ScreenshotService.PinPixels(frame.Bgra, frame.Width, frame.Height, placement);
        }
        catch (Exception ex)
        {
            StarLog.Error($"剪贴板图片贴到桌面失败 (id={vm.Id}, uri={vm.Uri})", ex);
            App.MainWindow?.ShowError(LocMessage.Of("card.pinImage.fail"), LocMessage.Of("common.rawValue", ex.Message));
        }
    }

    /// <summary>把一条图片历史／图片文件放上<b>画板</b>（深析 §四 第4行：剪贴板图 → 素材／背景）。
    /// <para>与 <see cref="PinImageToDesktop"/> 共用同一个读与同一套"读不出"的说法，差别只在落点：
    /// 那一路要拿尺寸算摆放（所以它灰掉时把原因写在标题上），这一路交的是<b>档本体那串 PNG 字节</b>——
    /// 摆在眼前这一眼的正中由画板自己算，宿主⛔ 替它挑位置。</para>
    /// <para>成功⛔ 另报一句：那一扇窗开起来（或眼前那块板上多出一张图）本身就是回执，再补一张卡＝同一件事两种措辞
    /// （与那一路把成功交给 PinManager 同一口径）。失败必须说出来，且说的是<b>哪一问没过</b>：
    /// "这张太大"与"画板压根没起来"在用户那边是两件不同的下一手。</para></summary>
    public static async void SendImageToBoard(ItemCardViewModel vm)
    {
        try
        {
            var (png, frame, why) = vm.IsClipboardImageRow
                ? await Task.Run(() => ReadEntryImage(vm), CancellationToken.None)
                : await Task.Run(() => ClipboardImageStore.TryReadFileAsPngAsync(
                    LocalFileIdentity.TryExistingPath(vm.Uri, LauncherEx.ExistsOnDisk, out var localPath) ? localPath : null,
                    CancellationToken.None), CancellationToken.None);

            if (png is null || frame.Width <= 0 || frame.Height <= 0)
            {
                App.MainWindow?.ShowError(LocMessage.Of("capture.card.boardFailedTitle"),
                    why ?? LocMessage.Of("card.image.unreadable"));
                return;
            }

            var verdict = await Boards.BoardsWindows.SendImageAsync(png, "image/png", frame.Width, frame.Height);
            if (verdict == StarMark.Core.Boards.BridgeProtocol.Insert.Posted) return;
            App.MainWindow?.ShowError(LocMessage.Of("capture.card.boardFailedTitle"),
                verdict == StarMark.Core.Boards.BridgeProtocol.Insert.OverCeiling
                    ? LocMessage.Of("boards.insertTooBigBody")
                    : LocMessage.Of("capture.card.boardFailedBody"));
        }
        catch (Exception ex)
        {
            StarLog.Error($"剪贴板图片放上画板失败 (id={vm.Id}, uri={vm.Uri})", ex);
            App.MainWindow?.ShowError(LocMessage.Of("capture.card.boardFailedTitle"),
                LocMessage.Of("common.rawValue", ex.Message));
        }
    }

    /// <summary>把历史行的读盘入口折成与文件侧同一个形状（两条路的失败都得带得出原因，不能一个抛一个返回）。</summary>
    private static (byte[]? Png, ClipboardPayload.ImageFrame Frame, LocMessage? Reason) ReadEntryImage(ItemCardViewModel vm)
    {
        var ok = ClipboardImageStore.TryReadEntryImage(vm.GetItem(), out var bytes, out var frame, out var reason);
        return ok ? (bytes, frame, null) : (null, default, reason);
    }

    /// <summary>
    /// 永久删除一条剪贴板历史（单条正文可再复制，故不设确认框；"清空全部"那条才有确认）。
    /// <b>刻意自包含、不走页面事件</b>：卡片被搜索页 / 标签格 / 组件行等十余处复用，
    /// 若靠宿主订阅，凡是没订阅的那几处就又是一个"看着能点其实没反应"的菜单项。
    /// 成功不需要额外反馈（数据广播会让这一行自己消失）；<b>失败必须说出来</b>——
    /// "点完什么都没发生"与"这条已经没了"在界面上长得一样，是最难自证的一种歧义。
    /// </summary>
    public static async void DeleteClipboard(ItemCardViewModel vm)
    {
        try
        {
            if (vm.Id <= 0)
            {
                App.MainWindow?.ShowError(LocMessage.Of("card.delete.fail"), LocMessage.Of("card.delete.notInLib"));
                return;
            }
            var removed = await GetRepo().DeleteClipboardEntryAsync(vm.Id, CancellationToken.None);
            if (!removed)
                App.MainWindow?.ShowError(LocMessage.Of("card.delete.fail"), LocMessage.Of("card.delete.gone"));
        }
        catch (Exception ex)
        {
            StarLog.Error($"删除剪贴板历史失败 (id={vm.Id})", ex);
            App.MainWindow?.ShowError(LocMessage.Of("card.delete.fail"), LocMessage.Of("common.rawValue", ex.Message));
        }
    }

    public static async void TogglePin(ItemCardViewModel vm)
    {
        try
        {
            // 未入库的实时源虚拟条目（Everything，Id=0）没有可写 pinned 的主库行：先按路径登记拿真实 Id。
            if (vm.Id == 0 && await EnsureRecordedAsync(vm.GetItem()) == 0) return;
            var newState = !vm.IsPinned;
            var word = newState ? LocMessage.Of("card.pin.pin") : LocMessage.Of("card.pin.unpin");
            // 库里没那一行时不许翻旗：从前它翻完就没人管，150 ms 后重载把它弹回去，
            // 用户看到的只是"点了一下没反应"（P-40）。
            if (!await GetRepo().SetPinnedAsync(vm.Id, newState, CancellationToken.None))
            {
                App.MainWindow?.ShowError(StateWriteNotice.Title(word), StateWriteNotice.RowGone(word));
                return;
            }
            vm.SetPinned(newState);
        }
        catch (Exception ex)
        {
            // 抛异常＝旗标那列没动 ⇒ 翻回原样交给界面自己（vm 未被写过，UI 照旧），并把原因当面说出来。
            // 动作词按<b>当前</b>状态反推：现在仍写着"已置顶"＝他刚才点的是「取消置顶」。
            var word = LocMessage.Of(vm.IsPinned ? "card.pin.unpin" : "card.pin.pin");
            App.MainWindow?.ShowError(StateWriteNotice.Title(word), StateWriteNotice.WriteFailed(word, ex.Message));
            StarLog.Error($"置顶切换失败 (id={vm.Id})", ex);
        }
    }

    /// <summary>把 XamlRoot 解析为发起窗口（用于弹窗居中显示器）。无可靠映射时回落到主窗口。</summary>
    private static Window? ResolveOwner(XamlRoot? xamlRoot) => WindowInterop.ResolveWindow(xamlRoot, App.MainWindow);

    public static async void EditNote(XamlRoot xamlRoot, ItemCardViewModel vm)
    {
        try
        {
            var box = new TextBox
            {
                Text = vm.Notes ?? string.Empty,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                MinHeight = 100,
                PlaceholderText = Locale.T("card.note.placeholder"),
            };
            box.Select(box.Text.Length, 0);

            // 统一走外部居中窗口（非 ContentDialog），自动按用户主题着色、可拖动、不可重复。
            var result = await CenteredDialog.ShowContentAsync(
                LocMessage.Of("card.note.title"), box, owner: ResolveOwner(xamlRoot),
                dedupeKey: $"editnote:{vm.Id}", width: 460, height: 260,
                primaryText: LocMessage.Of("dialog.save"), cancelText: LocMessage.Of("dialog.cancel"));

            if (result != CenteredDialog.HostedDialogResult.Committed) return;
            var text = box.Text.Trim();
            // 仅在真正改动时记一条「修改」事件——空保存/重复保存不污染活动流（#51）。
            var oldNotes = vm.Notes ?? string.Empty;
            if (string.Equals(oldNotes, text, StringComparison.Ordinal)) return;
            // 虚拟条目（Everything，Id=0）无主库行可写 notes：先按路径登记拿真实 Id，再落笔。
            if (vm.Id == 0 && await EnsureRecordedAsync(vm.GetItem()) == 0) return;
            if (!await GetRepo().SetNoteAsync(vm.Id, text, CancellationToken.None))
            {
                // 笔记没落到那一行上：既不改笔记框，也不往活动流记一笔"修改"（那是条假事件，比没改更难解释）。
                App.MainWindow?.ShowError(StateWriteNotice.Title(LocMessage.Of("card.note.save")), StateWriteNotice.RowGone(LocMessage.Of("card.note.save")));
                return;
            }
            vm.ApplyNotes(string.IsNullOrWhiteSpace(text) ? null : text);
            await LogModify(vm);
        }
        catch (Exception ex)
        {
            // 笔记写不进去＝笔记框照旧（上面那颗 ApplyNotes 没跑到），但这句话⛔ 只进日志：
            // 用户刚点过"保存"，屏幕得告诉他这一笔没落上（同 0 行那一支一颗出口、同一族措辞）。
            var word = LocMessage.Of("card.note.save");
            App.MainWindow?.ShowError(StateWriteNotice.Title(word), StateWriteNotice.WriteFailed(word, ex.Message));
            StarLog.Error($"编辑笔记失败 (id={vm.Id})", ex);
        }
    }

    public static async void EditTags(XamlRoot xamlRoot, ItemCardViewModel vm)
    {
        try
        {
            var repo = GetRepo();
            var editor = new Controls.TagEditor
            {
                AllTags = (await repo.GetAllTagsAsync(CancellationToken.None)).Select(t => t.Name).ToList(),
            };
            editor.SetTags(vm.Tags);

            // 统一走外部居中窗口（非 ContentDialog），自动按用户主题着色、可拖动、不可重复。
            var result = await CenteredDialog.ShowContentAsync(
                LocMessage.Of("card.tags.title"), editor, owner: ResolveOwner(xamlRoot),
                dedupeKey: $"edittags:{vm.Id}", width: 460, height: 460,
                primaryText: LocMessage.Of("dialog.save"), cancelText: LocMessage.Of("dialog.cancel"));

            if (result != CenteredDialog.HostedDialogResult.Committed) return;

            // 差集、索引重建、活动流水、组件通知全部交给仓储一次做完（PA-3）。
            // 逐条 Add/RemoveTagAsync 的写法里，"加五个删三个"要开十六次库，
            // 而且中间每次重建 search_text 用的都是半成品标签集——中途来一次搜索就会少命中。
            var desired = editor.Tags.ToList();

            // 虚拟条目（Everything，Id=0）无主库行可挂标签：想打标签就得先按路径登记拿真实 Id。
            // 判据从"有净改动"变成"清单非空"是等价的：虚拟条目在库里没有行，现状必然是空集。
            if (vm.Id == 0 && desired.Count > 0 && await EnsureRecordedAsync(vm.GetItem()) == 0) return;

            var edit = await repo.SetItemTagsAsync(vm.Id, desired, CancellationToken.None);
            vm.ApplyTags(edit.FinalTags.ToArray());
            ItemTagsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            StarLog.Error($"编辑标签失败 (id={vm.Id})", ex);
        }
    }

    public static async Task<bool> ToggleHidden(XamlRoot xamlRoot, ItemCardViewModel vm)
    {
        // 兄弟方法（EditTags/RemoveTag/AddTag）均有 try/catch，此前唯 ToggleHidden 裸奔：
        // 它被多个 async void 的 Card_HideRequested 直接 await（SearchPage / ClipboardPage /
        // FolderTreePage / TagsPage），SetHiddenAsync 抛 SqliteException 会顺着 async void 冒到
        // UI 线程成未处理异常。改为兜异常并回传"未改变"的当前状态（调用方据此不再做移除/刷新）。
        try
        {
            // 虚拟条目（Everything，Id=0）无主库行可写 hidden：先按路径登记拿真实 Id，「隐藏」才落得下去。
            if (vm.Id == 0 && await EnsureRecordedAsync(vm.GetItem()) == 0) return vm.IsHidden;
            var repo = GetRepo();
            var newState = !vm.IsHidden;
            var word = newState ? LocMessage.Of("card.hide.hide") : LocMessage.Of("card.hide.show");
            if (!await repo.SetHiddenAsync(vm.Id, newState, CancellationToken.None))
            {
                // 回传"未改变"（调用方据此不摘行、不整表重载），并把原因当面对他说（P-40）。
                App.MainWindow?.ShowError(StateWriteNotice.Title(word), StateWriteNotice.RowGone(word));
                return vm.IsHidden;
            }
            vm.SetHidden(newState);
            return newState;
        }
        catch (Exception ex)
        {
            // 抛异常＝库里那一行照旧 ⇒ 回传"未改变"，也把这句当面说出来（与上面那颗 0 行同一颗出口、同一族措辞）。
            // 动作词按<b>当前</b>状态反推：旗标现在仍写着"已隐藏"＝他刚才点的是「显示」，反之亦然。
            var word = LocMessage.Of(vm.IsHidden ? "card.hide.show" : "card.hide.hide");
            App.MainWindow?.ShowError(StateWriteNotice.Title(word), StateWriteNotice.WriteFailed(word, ex.Message));
            StarLog.Error($"切换隐藏状态失败 (id={vm.Id})", ex);
            return vm.IsHidden;
        }
    }

    public static async void RemoveTag(XamlRoot xamlRoot, ItemCardViewModel vm, string tag)
    {
        try
        {
            var unlinked = await GetRepo().RemoveTagAsync(vm.Id, tag, CancellationToken.None);
            // 挂接本来就不在库里时芯片照样收（那才是现状），但**不往活动流记一笔"修改"**——
            // 库里这次什么都没发生（P-40）。
            vm.ApplyTags(vm.Tags.Where(t => !string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)).ToArray());
            if (unlinked) await LogModify(vm);
            ItemTagsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            StarLog.Error($"移除标签失败 (id={vm.Id}, tag={tag})", ex);
        }
    }

    /// <summary>
    /// 快速添加标签。与 <see cref="EditTags"/> 共用 TagEditor，因此同样享有
    /// 历史标签建议（避免把 ai 打成 AI 造成同义标签分裂）。
    /// </summary>
    public static async void AddTag(XamlRoot xamlRoot, ItemCardViewModel vm)
    {
        try
        {
            var repo = GetRepo();
            var editor = new Controls.TagEditor
            {
                AllTags = (await repo.GetAllTagsAsync(CancellationToken.None)).Select(t => t.Name).ToList(),
            };

            // 统一走外部居中窗口（非 ContentDialog），自动按用户主题着色、可拖动、不可重复。
            var result = await CenteredDialog.ShowContentAsync(
                LocMessage.Of("card.tags.quickAdd"), editor, owner: ResolveOwner(xamlRoot),
                dedupeKey: $"addtag:{vm.Id}", width: 460, height: 460,
                primaryText: LocMessage.Of("dialog.add"), cancelText: LocMessage.Of("dialog.cancel"));

            if (result != CenteredDialog.HostedDialogResult.Committed) return;

            var desired = editor.Tags.ToList();
            if (desired.Count == 0) return;

            var current = await repo.GetTagsForItemAsync(vm.Id, CancellationToken.None);

            // 虚拟条目（Everything，Id=0）无主库行可挂标签：先按路径登记拿真实 Id。
            if (vm.Id == 0 && await EnsureRecordedAsync(vm.GetItem()) == 0) return;

            // 差集与"要不要记活动"都在 TagItemsAsync 里判（PA-1）：这里再算一遍就是第二套判据，
            // 而两处判据一旦分叉，就会出现"卡片上写着加了、库里其实没加"。
            await repo.TagItemsAsync(new[] { new ItemTagAssignment(vm.Id, desired) }, CancellationToken.None);

            vm.ApplyTags(current.Concat(desired).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
            ItemTagsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            StarLog.Error($"添加标签失败 (id={vm.Id})", ex);
        }
    }

    /// <summary>
    /// 记一条用户主动「修改」事件（笔记 / 标签增删）。活动流只反映用户操作，不含同步/种子（#51）。
    /// item_key 用条目的 (source:source_id) 作为业务键，便于后续按条目聚合。
    /// </summary>
    private static async Task LogModify(ItemCardViewModel vm)
    {
        try
        {
            var it = vm.GetItem();
            var key = !string.IsNullOrEmpty(it.Source) ? $"{it.Source}:{it.SourceId}" : null;
            await GetRepo().LogActivityAsync(ActivityKind.ItemModify, key, vm.Title, vm.Uri, CancellationToken.None);
        }
        catch (Exception ex)
        {
            StarLog.Error($"记录修改活动失败 (id={vm.Id})", ex);
        }
    }

    /// <summary>
    /// 生命周期标注（片371·P-327 ㉚「生命周期状态机」）：条目卡菜单「标记为」的写路径——
    /// <c>SetLifecycleAsync</c> 落库（值域白名单在写面收口）＋<see cref="LogModify"/> 记活动
    /// （ItemModify＝用户编辑内容，口径同改笔记/标签）＋<c>ApplyLifecycle</c> 即时出/收徽标
    /// （反馈不等重载）。<c>null</c>＝清标注回「全新」缺省。
    /// <para>行刚被同步删掉（写面回 false）时<b>不给假反馈</b>：徽标不动＋当面说「行没了」
    /// （P-40「点了一下没反应」防线，口径同置顶）。</para>
    /// </summary>
    public static async Task SetLifecycleAsync(ItemCardViewModel vm, string? lifecycle)
    {
        try
        {
            // 虚拟条目（Everything 实时源，Id=0）没有可标注的主库行：先按路径登记拿真实 Id（口径同置顶/标签）。
            if (vm.Id == 0 && await EnsureRecordedAsync(vm.GetItem()) == 0) return;
            var word = LocMessage.Of("lifecycle.mark");
            // 行刚被同步删掉（写面回 false）时不给假反馈：徽标不动＋当面说「行没了」（P-40，口径同置顶）。
            if (!await GetRepo().SetLifecycleAsync(vm.Id, lifecycle, CancellationToken.None))
            {
                App.MainWindow?.ShowError(StateWriteNotice.Title(word), StateWriteNotice.RowGone(word));
                return;
            }
            await LogModify(vm);
            vm.ApplyLifecycle(lifecycle);
        }
        catch (Exception ex)
        {
            var word = LocMessage.Of("lifecycle.mark");
            App.MainWindow?.ShowError(StateWriteNotice.Title(word), StateWriteNotice.WriteFailed(word, ex.Message));
            StarLog.Error($"生命周期标注失败 (id={vm.Id})", ex);
        }
    }

    /// <summary>
    /// 「打开所在位置」的宿主判定：<b>两个候选都要过这三道</b>——
    /// ① <see cref="LaunchGuard.IsLocalOnlyPath"/>（UNC/设备命名空间在解析那一刻就让 Windows 发起
    ///    SMB 协商并向对方主机出示 NTLM 凭据——被污染备份/快照的 uri 点一下「打开位置」即出网，
    ///    决策 L4：拒网络命名空间、留本地盘符，含用户显式映射的 <c>Z:\</c>）；
    /// ② <see cref="LaunchGuard.IsSafeShellSelectTarget"/>（这条启动点不经协议白名单，路径直拼进
    ///    <c>explorer.exe</c> 命令行、被子进程重切参数 → 含引号者可越界注入额外参数）；
    /// ③ 磁盘上真有这个东西（对已删除／伪造路径，explorer 本就无意义）——"在不在"问 <see cref="LauncherEx.ExistsOnDisk"/> 那颗唯一出处。
    /// </summary>
    private static bool IsShellSelectTarget(string path)
        => LaunchGuard.IsLocalOnlyPath(path)
        && LaunchGuard.IsSafeShellSelectTarget(path)
        && LauncherEx.ExistsOnDisk(path);
}
