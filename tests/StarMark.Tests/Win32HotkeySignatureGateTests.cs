#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// Win32 热键 P/Invoke 的签名契约（片743 实锤：<c>DefSubclassProc</c> 曾照 <c>SUBCLASSPROC</c>
/// 回调多写了 <c>uIdSubclass</c>/<c>dwRefData</c> 两参，而 comctl32 的 <c>DefSubclassProc</c>
/// 官方只有 4 参）。x64 调用约定下多传的参被忽略所以平时看不出来，x86 的 stdcall 会因栈不平
/// 当场崩——UI 层行为测出不了契约（测试工程不引用 StarMark.UI），这里把五枚 extern 与两处
/// 窗口子类化调用钉成唯一形状。
/// </summary>
public sealed class Win32HotkeySignatureGateTests
{
    private const string Win32File = "src/StarMark.UI/Helpers/Win32Hotkey.cs";
    private const string ServiceFile = "src/StarMark.UI/Services/HotkeyService.cs";

    private static string Code(string file) => SourceGate.Code(SourceGate.ReadRepoFile(file));

    [Fact]
    public void PInvokeSignaturesMatchWin32()
    {
        var code = Code(Win32File);
        Assert.Equal(1, SourceGate.Count(code,
            "public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);"));
        Assert.Equal(1, SourceGate.Count(code,
            "public static extern bool UnregisterHotKey(IntPtr hWnd, int id);"));
        Assert.Equal(1, SourceGate.Count(code,
            "public static extern bool SetWindowSubclass(IntPtr hWnd, SubclassProc lpfnSubclass, UIntPtr uIdSubclass, UIntPtr dwRefData);"));
        Assert.Equal(1, SourceGate.Count(code,
            "public static extern bool RemoveWindowSubclass(IntPtr hWnd, SubclassProc lpfnSubclass, UIntPtr uIdSubclass);"));
        Assert.Equal(1, SourceGate.Count(code,
            "public static extern IntPtr DefSubclassProc(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam);"));
    }

    [Fact]
    public void SubclassCallbackKeepsItsSixParameters_ButDefSubclassProcCallPassesFour()
    {
        var code = Code(Win32File);
        // SUBCLASSPROC 回调本身确实是 6 参——多出来的两参只属于回调，不属于 DefSubclassProc。
        Assert.Equal(1, SourceGate.Count(code,
            "public delegate IntPtr SubclassProc(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam, UIntPtr uIdSubclass, UIntPtr dwRefData);"));
        var service = Code(ServiceFile);
        Assert.Equal(1, SourceGate.Count(service,
            "return Win32Hotkey.DefSubclassProc(hWnd, uMsg, wParam, lParam);"));
        Assert.Equal(0, SourceGate.Count(service,
            "DefSubclassProc(hWnd, uMsg, wParam, lParam, uIdSubclass, dwRefData)"));
    }
}