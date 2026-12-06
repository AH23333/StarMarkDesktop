#nullable enable
using System;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片406 护栏（坑 #1200：提权 Everything 僵尸）——「提权实例怎么来、来了怎么被看见」的三面说实话修复：
/// <list type="bullet">
/// <item><b>收走侧低报</b>：<c>StopOwnedEverything</c> 原来把「读不到主模块、验不了正身」的跳过与
/// 「不是自带那只」共用一条 <c>continue</c>，谁也不计数——一只提权残留常驻两个月，十几次退出日志全写
/// 「已停=0 · 未停=0」，低报到看不出有东西没收走。修法＝跳过单独计数进日志行。</item>
/// <item><b>产生侧静默</b>：提权宿主拉起自带实例前必须 WARN——子进程继承提权令牌，之后普通会话按
/// 「宁漏勿误」收不走它（不拦拉起：拦了提权会话就没本地搜索，但后果必须在产生那一刻进日志）。</item>
/// <item><b>附着侧静默</b>：刚拉起的实例随即退出而 IPC 窗口仍在＝它把默认实例让给了某只读不到正身的
/// 既有进程（典型：提权残留），本会话的查询实际由那只常驻应答——必须当场 WARN 说破。</item>
/// <item><b>单实现</b>：提权自检（OpenProcessToken + TokenElevation）全仓只许一份——
/// <c>StarMark.Integrations.HostPrivilege</c>；UI 的 <c>Privilege.IsElevated</c> 只许转发。</item>
/// </list>
/// </summary>
public class EverythingElevationHonestyGateTests
{
    private const string QueuePath = "src/StarMark.Integrations/Everything/EverythingQueryQueue.cs";
    private const string PrivilegePath = "src/StarMark.UI/Helpers/Privilege.cs";
    private const string HostPrivilegePath = "src/StarMark.Integrations/HostPrivilege.cs";

    /// <summary>收走侧：三字段如实账——「验不了正身」的跳过必须与「不是自带那只」分家、单独计数进日志行，
    /// ⛔ 回到两字段时代（「已停=0 · 未停=0」正是本坑两个月没人看出来的低报假象）。</summary>
    [Fact]
    public void StopOwnedEverything_CountsUnverifiableSkipsIntoTheHonestReapLog()
    {
        var stop = SourceGate.Code(SourceGate.MethodBody(SourceGate.ReadRepoFile(QueuePath),
            "public static void StopOwnedEverything()"));
        Assert.Contains("if (path is null)", stop, StringComparison.Ordinal);
        Assert.Contains("unverifiable++;", stop, StringComparison.Ordinal);
        Assert.Contains("收走自带 Everything：已停={stopped} · 未停={missed} · 验不了正身跳过={unverifiable}", stop, StringComparison.Ordinal);
    }

    /// <summary>产生侧：提权宿主拉起前必须先说后果——警告在 <c>Process.Start</c> 之前在场，且把
    /// 「将继承提权」的因果写明在日志里。</summary>
    [Fact]
    public void EnsureOwnedRunningAsync_WarnsAboutInheritedElevation_BeforeSpawning()
    {
        var body = SourceGate.Code(SourceGate.MethodBody(SourceGate.ReadRepoFile(QueuePath),
            "public static async Task<bool> EnsureOwnedRunningAsync"));
        var warnAt = body.IndexOf("将继承提权", StringComparison.Ordinal);
        var spawnAt = body.IndexOf("Process.Start", StringComparison.Ordinal);
        Assert.True(warnAt >= 0, "提权宿主拉起前的「将继承提权」警告不见了——坑 #1200 产生侧护栏被拆");
        Assert.True(spawnAt > warnAt, "警告必须先于 Process.Start——拉完再说就成了事后日志");
    }

    /// <summary>附着侧：刚拉起即退出而 IPC 窗口仍在＝本会话实际附着在读不到正身的既有实例上——
    /// 这句实话必须在场（此前十几次会话的查询全由背后那只提权残留应答，日志却一字不提）。</summary>
    [Fact]
    public void EnsureOwnedRunningAsync_WarnsWhenTheSpawnDefersToAnUnverifiableInstance()
    {
        var body = SourceGate.Code(SourceGate.MethodBody(SourceGate.ReadRepoFile(QueuePath),
            "public static async Task<bool> EnsureOwnedRunningAsync"));
        Assert.Contains("HasExited", body, StringComparison.Ordinal);
        Assert.Contains("附着在一只读不到正身的既有实例", body, StringComparison.Ordinal);
    }

    /// <summary>单实现：OpenProcessToken P/Invoke 全仓（抹注释后）只许一份——片406 把它从 UI 下沉到
    /// Integrations 之后，防有人把同一把尺再抄回去（台架规则：同一动作⛔两份实现）。</summary>
    [Fact]
    public void OpenProcessToken_HasExactlyOneImplementation_AcrossAllOfSrc()
    {
        var count = 0;
        foreach (var (_, text) in SourceGate.ReadRepoUnder("src"))
            count += SourceGate.Count(SourceGate.Code(text), "extern bool OpenProcessToken");
        Assert.Equal(1, count);
    }

    /// <summary>UI 侧旧入口只许转发：<c>Privilege.IsElevated</c> 委托到单实现位，本档不再自带 P/Invoke——
    /// 「提权与否」两把尺读出两个答案的坏法从结构上堵死。</summary>
    [Fact]
    public void UiPrivilege_IsElevated_DelegatesAndCarriesNoSecondImplementation()
    {
        var code = SourceGate.Code(SourceGate.ReadRepoFile(PrivilegePath));
        Assert.Contains("StarMark.Integrations.HostPrivilege.IsElevated()", code, StringComparison.Ordinal);
        Assert.DoesNotContain("extern bool OpenProcessToken", code, StringComparison.Ordinal);
    }

    /// <summary>单实现位本体：Integrations 层的 <c>HostPrivilege</c> 持有公开的提权自检——
    /// 拉起自带 Everything 的那一层自己问，⛔ 经由 UI 层代问。</summary>
    [Fact]
    public void HostPrivilege_OwnsTheElevationCheck_ForTheIntegrationsLayer()
    {
        var code = SourceGate.Code(SourceGate.ReadRepoFile(HostPrivilegePath));
        Assert.Contains("public static bool IsElevated()", code, StringComparison.Ordinal);
        Assert.Contains("extern bool OpenProcessToken", code, StringComparison.Ordinal);
    }
}
