#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 画板 WebView2 生命周期（片405）的接线闸门：按需开合的四条边界钉进测试。
/// <para>片401-404 把主进程的物理驻留优化到平台（双挂点一次性修剪・净省 200+ MB・托盘终值
/// ≈120-130 MB 是 WinUI3 加巡逻套件的地板）之后，WebView2 是本仓最后一棵会自己长出
/// 浏览器进程树的东西——它「按需开・关窗即拆」的形状此前只活在 BoardWindow 与
/// BoardsWindows 的类注释里，一颗尺也没有。这一组闸门钉四条边界：
/// ①引擎只许从画板那一扇窗起（其余 UI 档出现第二颗挂点＝常态驻留的后门）；
/// ②「关窗即散」四件套（名册除名・静态事件摘除・计时器停・控件 Close）缺一不可；
/// ③起窗只许走名册那两位主人（第三处 new＝绕过「同一块板只开一扇」的去重）；
/// ④进程失效绝不往正在拆的窗上重建控件，重建也只许换那一颗控件（订阅先摘再挂）。</para>
/// </summary>
public sealed class BoardWebView2LifecycleGateTests
{
    private const string BoardWindowCs = "src/StarMark.UI/Boards/BoardWindow.cs";
    private const string BoardsWindowsCs = "src/StarMark.UI/Boards/BoardsWindows.cs";

    /// <summary>①引擎挂点唯一：App／主窗／组件里冒出第二颗挂点，「按需」就成了后门。</summary>
    [Fact]
    public void TheEngineAttachesOnlyInsideABoardWindow()
    {
        var hits = 0;
        foreach (var (path, text) in SourceGate.ReadRepoUnder("src/StarMark.UI"))
        {
            var n = SourceGate.Count(SourceGate.Code(text), "EnsureCoreWebView2Async");
            if (n == 0) continue;
            Assert.Equal(BoardWindowCs, path);
            hits += n;
        }
        Assert.Equal(1, hits);
        var cs = SourceGate.ReadRepoFile(BoardWindowCs);
        Assert.Equal(1, SourceGate.Count(SourceGate.Code(cs), "CreateWithOptionsAsync("));
        var open = SourceGate.MethodBody(cs, "Task OpenAsync(");
        Assert.Contains("CoreWebView2Environment.CreateWithOptionsAsync", open);
        Assert.Contains("EnsureCoreWebView2Async(env)", open);
    }

    /// <summary>②改道钉死（v1 §坑8）：userDataFolder 只许从 <c>%LOCALAPPDATA%</c> 下那颗常量拼出来。</summary>
    [Fact]
    public void TheUserDataFolderStaysRedirectedUnderLocalAppData()
    {
        var cs = SourceGate.ReadRepoFile(BoardWindowCs);
        Assert.Equal(1, SourceGate.Count(SourceGate.Code(cs), "wbview2"));
        Assert.Contains("public const string UserDataFolderRelative = @\"StarMark\\wbview2\";", cs);
        var open = SourceGate.MethodBody(cs, "Task OpenAsync(");
        Assert.Contains("Environment.SpecialFolder.LocalApplicationData", open);
        Assert.Contains("UserDataFolderRelative", open);
    }

    /// <summary>③「关窗即散」：四件套缺一不可，构造里那副对子（建控件・挂 Closed・进名册）也得在。</summary>
    [Fact]
    public void ClosingAWindowTearsDownTheControlAndItsSubscriptions()
    {
        var cs = SourceGate.ReadRepoFile(BoardWindowCs);
        var ctor = SourceGate.MethodBody(cs, "public BoardWindow()");
        Assert.Contains("_web = NewWeb();", ctor);
        Assert.Contains("Closed += (_, _) => OnClosed();", ctor);
        Assert.Contains("BoardsWindows.Add(this);", ctor);
        var closed = SourceGate.MethodBody(cs, "private void OnClosed()");
        Assert.Contains("BoardsWindows.Remove(this);", closed);
        Assert.Contains("Locale.Changed -= OnLocaleChanged;", closed);
        Assert.Contains("_linkNoticeTimer?.Stop();", closed);
        Assert.Contains("_web.Close();", closed);
    }

    /// <summary>④起窗唯一主人：全 UI 树里 <c>new BoardWindow()</c> 只许名册那两处（续上／新起各一）。</summary>
    [Fact]
    public void WindowsAreSpawnedOnlyThroughTheRegistry()
    {
        var total = 0;
        foreach (var (path, text) in SourceGate.ReadRepoUnder("src/StarMark.UI"))
        {
            var n = SourceGate.Count(SourceGate.Code(text), "new BoardWindow()");
            if (n == 0) continue;
            Assert.Equal(BoardsWindowsCs, path);
            total += n;
        }
        Assert.Equal(2, total);
        var registry = SourceGate.ReadRepoFile(BoardsWindowsCs);
        Assert.Contains("var win = new BoardWindow();",
            SourceGate.MethodBody(registry, "public static async Task OpenSceneAsync"));
        Assert.Contains("var win = new BoardWindow();",
            SourceGate.MethodBody(registry, "public static async Task<string> OpenNewSceneAsync"));
    }

    /// <summary>⑤拆着的窗 ⛔ 重建：失效那一拍先看 <c>_tearingDown</c> 再分档；控件只许两处出生。</summary>
    [Fact]
    public void AWindowBeingTornDownIsNeverRebuilt()
    {
        var cs = SourceGate.ReadRepoFile(BoardWindowCs);
        var failed = SourceGate.MethodBody(cs, "private void OnProcessFailed");
        Assert.Contains("if (_tearingDown", failed);
        Assert.Contains("if (_recovering) return;", failed);
        Assert.Contains("_recreateTries >= BoardPolicy.MaxRecreatePerWindow", failed);
        Assert.Equal(2, SourceGate.Count(SourceGate.Code(cs), "= NewWeb();"));
        var recover = SourceGate.MethodBody(cs, "private void RecoverByRecreatingWeb");
        Assert.Contains("_stage.Children.Remove(old);", recover);
        Assert.Contains("_stage.Children.Insert(0, _web);", recover);
    }

    /// <summary>⑥订阅手臂成对：开场那一路七颗事件先摘再挂（重载／重建再进来 ⛔ 双订）；关窗摘回三颗。</summary>
    [Fact]
    public void SubscriptionsAreDetachedBeforeReattachedInTheOnlyOpeningPath()
    {
        var cs = SourceGate.ReadRepoFile(BoardWindowCs);
        var open = SourceGate.MethodBody(cs, "Task OpenAsync(");
        foreach (var name in new[]
        {
            "OnProcessFailed", "OnWebMessageReceived", "OnNavigationCompleted", "OnWebResourceRequested",
            "OnNewWindowRequested", "OnNavigationStarting", "OnFrameNavigationStarting",
        })
        {
            var off = open.IndexOf("-= " + name, StringComparison.Ordinal);
            var on = open.IndexOf("+= " + name, StringComparison.Ordinal);
            Assert.True(off >= 0, "OpenAsync 里没找到 " + name + " 的先摘");
            Assert.True(on >= 0, "OpenAsync 里没找到 " + name + " 的再挂");
            Assert.True(off < on, name + " 得先摘再挂：重载那一趟再进来会双订");
        }
        var closed = SourceGate.MethodBody(cs, "private void OnClosed()");
        Assert.Contains("-= OnWebMessageReceived;", closed);
        Assert.Contains("-= OnProcessFailed;", closed);
        Assert.Contains("-= OnNavigationCompleted;", closed);
    }
}
