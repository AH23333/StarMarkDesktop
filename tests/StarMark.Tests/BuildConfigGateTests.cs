#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 构建配置本身的守门（批次 RG-1 / RG-2）。
/// <para>
/// 起因是用户报"生成失败，无法编译运行"，错误只有一句
/// <c>WindowsAppSDKSelfContained requires a supported Windows architecture.</c>——天书，
/// 而且指向 WinAppSDK 的包目录，看上去像"SDK 装坏了"。真因是包那道闸门只把 <c>$(Platform)</c> 的
/// <b>字面量</b>映射成架构，而 <c>Platform</c> 常常是<b>全局属性</b>（VS 配置管理器或命令行传进来），
/// <b>MSBuild 里项目体改不动全局属性</b>：csproj 那行"AnyCPU 就归一化成 x64"的兜底从来没生效过，
/// 注释却宣称已经处理＝一条假线索（RG-1）。
/// </para>
/// <para>
/// RG-1 只救住了 AnyCPU 一族，而实跑发现差一点也不行：<c>" X64 "</c>、<c>x64＋全角引号</c> 同样炸
/// （后者有现场证据——仓库里曾多出过一个 <c>bin/x64‘/</c> 目录）。用户第二次仍报同一句，
/// 说明"再猜一种拼法"这条路是错的 ⇒ RG-2 改成<b>把这道判断收回来</b>：
/// <c>Directory.Build.targets</c> 里覆盖同名 target，认不出的值统一落到 x64（本仓库只发 x64），
/// 不再报天书。为什么覆盖得掉：<c>Directory.Build.targets</c> 由 Microsoft.Common.targets 导入，
/// 位置在 NuGet 的 <c>nuget.g.targets</c> 之后，而 MSBuild 取<b>最后定义</b>的那个 target。
/// </para>
/// <para>下面三条各钉一头：覆盖在不在、覆盖丢没丢包里的逻辑、以及 csproj 那条 RID 兜底别被顺手删掉。</para>
/// </summary>
public sealed class BuildConfigGateTests
{
    private const string UiProject = "src/StarMark.UI/StarMark.UI.csproj";
    private const string RootTargets = "Directory.Build.targets";
    private const string Gate = "<Target Name=\"GetWindowsAppSDKNativePlatform\">";

    /// <summary>核心那条：<b>架构判断在我们手里</b>，且"认不出来的值"是落到 x64 而不是报错。</summary>
    [Fact]
    public void TheArchitectureDecisionIsOursAndUnknownSpellingsFallBackToX64()
    {
        var targets = ReadRepoFile(RootTargets);
        var body = Between(targets, Gate, "</Target>");

        Assert.Contains("<NativePlatform>x64</NativePlatform>", body);           // 默认值＝我们唯一发布的架构
        Assert.Contains("ToLowerInvariant()", body);                            // 差大小写/首尾空白的值也算认得
        Assert.DoesNotContain("<Error", body);                                   // 不再靠"报天书"收场
        // 覆盖必须无条件生效：加了 SelfContained 条件，就等于给"哪天改成 false"留下一个空架构窗口
        Assert.Contains(Gate, targets);
    }

    /// <summary>
     /// 覆盖别人家的 target 有一条红线：<b>不能顺手丢掉它原本做的事</b>。
     /// 这里去读装好的包里那个 target 的原文，要求它至今仍然只干"算 NativePlatform"这一件事
     /// （没有 Copy/Exec/ItemGroup 之类）——包升级改了形状，这条就红，逼着回来核对。
     /// </summary>
    [Fact]
    public void ThePackageTargetWeOverrideStillOnlyComputesThatOneProperty()
    {
        // 片314 把全局包缓存迁去 D 盘（C 盘只剩 2.1GB，.nuget\packages 占 1.9GB）并设了 NUGET_PACKAGES——
        // 这条按 NuGet 自己的解析次序认那颗变量（变量先于默认位），两种部署都读得到包，⛔ 是放宽：
        // 哪一边都找不到＝还是要红，逼着回来核对覆盖。
        var globalPackages = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
            ?? Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE") ?? ".", ".nuget", "packages");
        var cache = Path.Combine(globalPackages, "microsoft.windowsappsdk.base");
        var file = Directory.Exists(cache)
            ? Directory.GetFiles(cache, "Microsoft.WindowsAppSDK.SelfContained.targets", SearchOption.AllDirectories)
                  .OrderByDescending(File.GetLastWriteTimeUtc)
                  .FirstOrDefault()
            : null;
        Assert.NotNull(file);   // 找不到＝包改名/换了目录结构，我们的覆盖需要重新核对

        var text = File.ReadAllText(file!);
        var at = text.IndexOf("Name=\"GetWindowsAppSDKNativePlatform\"", StringComparison.Ordinal);
        Assert.True(at >= 0, "包里已经没有这个 target 了：我们的覆盖要么多余、要么已经失效，必须重新看这段");
        var end = text.IndexOf("</Target>", at, StringComparison.Ordinal);
        var original = text[at..end];

        Assert.Contains("<NativePlatform>", original);
        Assert.Contains("requires a supported Windows architecture", original);
        foreach (var task in new[] { "<Exec", "<Copy", "<ItemGroup", "<MakeDir", "<Delete", "<MSBuild" })
            Assert.False(original.Contains(task, StringComparison.Ordinal), $"包这段多做了 {task}，覆盖会把它丢掉");
    }

    /// <summary>RG-1 那条 RID 兜底还在（它是包<i>自己</i>认的第二通道，与我们的覆盖互为保险）。</summary>
    [Fact]
    public void TheProjectsOwnAnyCpuRescueIsStillThere()
    {
        var proj = ReadRepoFile(UiProject);

        Assert.Contains("<RuntimeIdentifier Condition=", proj);
        Assert.Contains("'$(Platform)' == 'AnyCPU'", proj);
        Assert.Contains("win-x64", proj);
        Assert.Contains("全局属性", proj);      // 注释要说清那行 Platform 归一化为什么不够（别让它又变回假线索）
    }

    /// <summary>本仓库只发 x64：这句话必须写在声明里，而不是散在各处的 if 里。</summary>
    [Fact]
    public void TheUiProjectDeclaresX64AsItsOnlyPlatform()
        => Assert.Equal("x64", Regex.Match(ReadRepoFile(UiProject), @"<Platforms>([^<]*)</Platforms>").Groups[1].Value);

    /// <summary>
    /// <b>解决方案那一层</b>只准有 x64 这一对配置，且它点名的每一颗工程都得真在磁盘上。
    /// <para>起因（批次 UF，当场复现）：把签名工具加进 sln 时用了 <c>dotnet sln add</c>，它照一份
    /// "全平台模板"重写了整个 <c>GlobalSection</c>，把 <c>Debug|Any CPU</c>／<c>Debug|x86</c> 连项目映射
    /// 一起加回来，还给首行添了个 BOM。§5.1 那句"已恢复 x64-only 解决方案"此后<b>一直没有见证</b>，
    /// 所以它被第二次破坏时没有任何一条测会红——这正是 #226 说的"该红而没红"。</para>
    /// <para>多出来的那几档不是无害的装饰：解决方案一旦挑中 Any CPU，WinAppSDK(SelfContained) 就炸在
    /// RG-1/RG-2 那句天书上，而报错指向的是 SDK 目录，没人会往解决方案文件里找。</para>
    /// <para>断法按形状而不是按一个具体数字：解决方案级 x64 恰两行、"Any CPU"/"x86" 一个字都不许出现、
    /// 每颗被点名的工程在配置表里恰有 4 行（Debug|x64 与 Release|x64 各 ActiveCfg＋Build.0）——
    /// 这样"再加一档"与"删掉一档"都会红，而不是要人来改常数。</para>
    /// </summary>
    [Fact]
    public void TheSolutionOffersNoPlatformButX64AndEveryProjectItNamesExists()
    {
        var sln = ReadRepoFile("StarMark.sln");

        Assert.Equal(2, Count(sln, "|x64 = "));            // Debug|x64 = Debug|x64 ＋ Release|x64 = Release|x64
        Assert.DoesNotContain("Any CPU", sln);
        Assert.DoesNotContain("|x86", sln);

        var named = Regex.Matches(sln, @"Project\(""[^""]*""\) = ""[^""]*"", ""([^""]+\.csproj)"", ""(\{[^}]*\})""");
        Assert.True(named.Count >= 6,
            $"sln 里只认出 {named.Count} 颗工程——这条闸门本身失效了（守门失效比红测更危险，故直接判红）");
        foreach (System.Text.RegularExpressions.Match m in named)
        {
            var declared = m.Groups[1].Value;
            var file = Path.Combine(RepoRoot(), declared.Replace('\\', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(file), $"sln 点名了 {declared}，磁盘上没有这颗工程（§5.1 那半边）");
            Assert.Equal(4, Count(sln, m.Groups[2].Value + "."));
        }
    }

    /// <summary>
    /// 反方向也必须成立：<b>磁盘上每一颗工程都得被 sln 点名</b>（批次 UG-2 加 <c>StarMark.Updater</c> 时补的）。
    /// <para>少了这一条，"新加一颗工程忘了入解决方案"是这一族里最安静的一种坏：<c>dotnet build StarMark.sln</c>
    /// 照过、全量测试照跑（那颗工程<b>根本没被构建</b>，更没有被它的闸门测过），于是"全绿"说的其实是
    /// "除了新写的那部分之外全绿"（#226/#231 同一族：该红而没红）。UG-2 这一批恰好是第三种：
    /// 全绿但没人编译过那颗 exe 的壳。）</para>
    /// </summary>
    [Fact]
    public void EveryProjectOnDiskIsNamedByTheSolution()
    {
        var sln = ReadRepoFile("StarMark.sln");
        var onDisk = new[] { "src", "tests", "tools" }
            .SelectMany(dir => Directory.EnumerateFiles(Path.Combine(RepoRoot(), dir), "*.csproj",
                SearchOption.AllDirectories))
            // ⚠ 造安装包那颗外部工具的便携副本里有 Inno 自己的 Examples\*.csproj（批次 VB 第一次装上它就撞了这条）：
            //   它不是"新加一颗工程忘了入解决方案"，是别人的树。跳过判据与另两颗普查共用一颗（见 SourceGate）。
            .Where(f => !IsGeneratedOrThirdPartyCopy(f))
            .Select(f => Path.GetRelativePath(RepoRoot(), f).Replace(Path.DirectorySeparatorChar, '\\'))
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();

        Assert.True(onDisk.Count >= 8,
            $"只扫到 {onDisk.Count} 颗工程——这条闸门本身失效了（守门失效比红测更危险，故直接判红）");
        foreach (var declared in onDisk)
            Assert.Contains("\"" + declared + "\"", sln, StringComparison.Ordinal);
    }
}
