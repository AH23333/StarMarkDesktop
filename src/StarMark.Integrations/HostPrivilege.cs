#nullable enable
using System;
using System.Runtime.InteropServices;

namespace StarMark.Integrations;

/// <summary>
/// 宿主进程的完整性（提权）自检——<b>全仓单实现位</b>（片406 从 UI 的 <c>StarMark.UI.Helpers.Privilege</c> 下沉：
/// Integrations 拉起自带 Everything 前也要问「宿主提权了吗」，UI 层的旧入口改为转发到这里）。
/// <para>为什么要问：<c>EverythingQueryQueue</c> 拉起的子进程会**继承本进程的令牌**——本程序提权运行时，
/// 拉出的自带 Everything 也是提权的，而之后普通会话收走时读不到提权进程的主模块，按「宁漏勿误」跳过不杀，
/// 它就成了收不走的提权常驻（坑 #1200：2026-10 起实发过一只，常驻两个月才被 UAC 提权收尸）。
/// 拉起点据此在产生那一刻把后果写进日志，⛔ 等僵尸成了形再让人对着「已停=0 · 未停=0」猜。</para>
/// <para>用 OpenProcessToken + TokenElevation，避免引 <c>System.Security.Principal.Windows</c> 依赖。
/// 仓内 OpenProcessToken P/Invoke 只许这一份（护栏测试钉死）。</para>
/// </summary>
public static class HostPrivilege
{
    private const uint TOKEN_QUERY = 0x0008;
    private const int TokenElevation = 20; // TOKEN_INFORMATION_CLASS.TokenElevation

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(IntPtr processToken, uint access, out IntPtr token);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetTokenInformation(IntPtr tokenHandle, int infoClass, out uint info, uint infoLength, out uint returned);

    [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool CloseHandle(IntPtr h);

    /// <summary>当前进程是否以管理员（提权）权限运行。</summary>
    public static bool IsElevated()
    {
        if (!OpenProcessToken(GetCurrentProcess(), TOKEN_QUERY, out var tok)) return false;
        try
        {
            return GetTokenInformation(tok, TokenElevation, out var elev, sizeof(uint), out _) && elev == 1;
        }
        finally { CloseHandle(tok); }
    }
}
