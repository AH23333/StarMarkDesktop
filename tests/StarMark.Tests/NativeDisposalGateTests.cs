#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片424「内存/深层 bug」挖掘的收尾闸门：原生资源释放的<b>顺序与收尸</b>形状钉住。
/// <para>
/// 这一批修的是 P/Invoke 层的释放序与异常路径（DIB 还选在 DC 里就 DeleteObject＝拒删、
/// 构造半途而废没人收尸、finally 缺反选、模块半载不卸），行为面没法在单测里观测——
/// GDI 句柄计数是进程级且会被并行测试搅浑，"泄漏 33MB"更没有单进程断言可写。
/// 于是按本仓「接线守门」既有族（<c>CaptureReasonGateTests</c>/<c>CanvasBoardWiringGateTests</c>）
/// 的口径做<b>源码形状断言</b>：顺序换回去、收尸被删掉，这一颗先红。
/// </para>
/// </summary>
public sealed class NativeDisposalGateTests
{
    private const string CanvasWindow = "src/StarMark.Integrations/Canvas/LayeredCanvasWindow.cs";
    private const string CanvasHost = "src/StarMark.UI/Services/CanvasService.Host.cs";
    private const string Drawer = "src/StarMark.Integrations/Capture/GdiTextDrawer.cs";
    private const string Everything = "src/StarMark.Integrations/Everything/EverythingInterop.cs";
    private const string ClipStore = "src/StarMark.Integrations/Clipboard/ClipboardImageStore.cs";

    private static string Squashed(string rel) => SourceGate.Squash(SourceGate.ReadRepoFile(rel));

    /// <summary>
    /// ① 画布 Dispose：DeleteDC 必须先于 DeleteObject(_dib)。_dib 从建窗起就选在 _memDc 里，
    /// 位图还选在 DC 里时 DeleteObject 拒删（返回 0 且不删）——旧顺序把整块全屏 DIB section
    /// （4K 屏约 33MB 提交内存）漏到进程退出，每次关板/分辨率拓扑重建逐份累积。
    /// </summary>
    [Fact]
    public void CanvasDisposesDcBeforeDib()
    {
        var code = Squashed(CanvasWindow);
        var atDc = code.IndexOf("CanvasNative.DeleteDC(_memDc);", StringComparison.Ordinal);
        var atDib = code.IndexOf("NativeMethods.DeleteObject(_dib);", StringComparison.Ordinal);

        Assert.True(atDc >= 0, "Dispose 里找不到 DeleteDC(_memDc)——释放语句被改掉了");
        Assert.True(atDib >= 0, "Dispose 里找不到 DeleteObject(_dib)——释放语句被改掉了");
        Assert.True(atDc < atDib, "DeleteDC 必须先于 DeleteObject(_dib)：位图还选在 DC 里时 DeleteObject 拒删，整块全屏 DIB 漏到进程退出");
    }

    /// <summary>② 画布构造半途而废必须自己收尸：窗已登记进 Instances，调用方 catch 只记日志不回收，
    /// 这里不 Dispose 就没人 Dispose（HWND 悬到进程退出，Instances 留死句柄陷阱）。</summary>
    [Fact]
    public void CanvasConstructorCleansUpAfterRegistration()
    {
        Assert.Contains("catch { Dispose(); throw; }", Squashed(CanvasWindow));
    }

    /// <summary>③ OpenBoardHost 的 per-monitor catch 必须收半成品窗：它还没进 Screens
    /// （CloseBoardHost 够不着），SetBackdrop/InkDoc/Register 任一抛出后不收即整套悬挂。</summary>
    [Fact]
    public void CanvasHostCatchesDisposeHalfBuiltWindow()
    {
        Assert.Contains("if (window is not null) { try { window.Dispose(); }", Squashed(CanvasHost));
    }

    /// <summary>
    /// ④ 量宽的 finally：反选旧字体必须在 DeleteObject(font) 之前——字体还选在 DC 里时拒删，
    /// 量宽抛 CaptureFailureException 一次就漏一支 HFONT（GDI 对象每进程上限 1 万）。
    /// Draw／Measure／旋转路三处各一对锚点（共 3）：Measure 那对被删掉会掉到 2，
    /// 两颗数对不上则说明某处只删不反选。
    /// </summary>
    [Fact]
    public void MeasureFinallyRestoresFontBeforeDeleting()
    {
        var code = Squashed(Drawer);

        Assert.Equal(3, SourceGate.Count(code, "if (oldFont != IntPtr.Zero) SelectObject(dc, oldFont);"));
        Assert.Equal(3, SourceGate.Count(code, "if (font != IntPtr.Zero) DeleteObject(font);"));
    }

    /// <summary>⑤ Everything SDK 半载必须就地卸载：TryLoad 成功之后 Startup 失败/中途抛出时，
    /// 句柄既没登记进 _sdkModule（FreeSdk 够不着）也没人 Free——两处收尾各卸一次，共 2。</summary>
    [Fact]
    public void EverythingSdkFreesHalfLoadedModuleOnBothFailurePaths()
    {
        var code = Squashed(Everything);

        Assert.Equal(2, SourceGate.Count(code, "NativeLibrary.Free(module);"));
    }

    /// <summary>⑥ 剪贴板 PNG 编码流必须 Dispose：InMemoryRandomAccessStream 背后是原生缓冲
    /// （一张 4K 截图几十 MB），不释放＝每次编码留一段原生内存等 WinRT 终结器迟滞回收。</summary>
    [Fact]
    public void ClipPngEncodeDisposesItsStream()
    {
        Assert.Contains("using (stream) return await ToBytesAsync(stream).ConfigureAwait(false);",
            Squashed(ClipStore));
    }
}
