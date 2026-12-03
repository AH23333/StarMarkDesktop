#nullable enable
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片373·P-328 第一刀（㉛「对比研究」）的接线门：license 数据面全链——
/// starred payload 的 <c>license</c> 引用 → <c>GitHubLicenseApiModel</c> →
/// <c>MapToItem</c> 两腿透传（spdx 原样含 NOASSERTION・空串归 null）→
/// <c>GitHubStarMeta.LicenseSpdxId/LicenseName</c> → <c>LicenseDisplay</c>
/// （取舍住数据模型层：SPDX 优先・NOASSERTION 退 name・「Other」零信息裁掉）
/// → 卡片 license 行（构造时算好显隐，绑定不重解 extra_json）。
/// 范式同 <see cref="LifecycleGateTests"/>（SourceGate 罩，测试工程 ⛔ 引用 StarMark.UI）。
/// 行为面（映射透传＋显示取舍）由 <c>GitHubSourceTests</c> 的真单测罩——本门只钉接线与分层。
/// </summary>
public sealed class LicenseGateTests
{
    private const string ItemCardXaml = "src/StarMark.UI/Controls/ItemCard.xaml";
    private const string ViewModelCs = "src/StarMark.UI/ViewModels/ItemCardViewModel.cs";
    private const string ItemModelCs = "src/StarMark.Abstractions/ItemModel.cs";
    private const string GitHubSourceCs = "src/StarMark.Integrations/GitHub/GitHubSource.cs";
    private const string GitHubClientCs = "src/StarMark.Integrations/GitHub/GitHubClient.cs";

    // ────────── 节 A：卡片 license 行接线（bind＋显隐门成对，缺一＝空行上屏） ──────────

    [Fact]
    public void Card_LicenseLine_BindAndVisibilityGatePaired()
    {
        var xaml = ReadRepoFile(ItemCardXaml);
        // 显示串的 bind：没有它＝行永远空
        Assert.Contains("ViewModel.LicenseText", xaml);
        // 显隐门：没有它＝没 license 的行（占大多数）跟着出一颗空行
        Assert.Contains("ViewModel.HasLicense", xaml);
        // 门与串必须是同一颗 TextBlock 的一对（串在门外的「半接线」当场红）
        var line = Between(xaml, "ViewModel.LicenseText", "ViewModel.HasLicense");
        Assert.True(line.Length < 200, "LicenseText 与 HasLicense 不在同一颗 TextBlock 里");
    }

    // ────────── 节 B：VM 通道（构造时一次解出，绑定路径 ⛔ 重解 extra_json） ──────────

    [Fact]
    public void ViewModel_LicenseComputedOnceInCtor_ThroughTryRead()
    {
        var vm = Code(ReadRepoFile(ViewModelCs));
        // 缓存字段：构造时随首见快照同一次 TryRead 解出（口径同 _firstSeenStars）
        Assert.Contains("_licenseText = starMeta?.LicenseDisplay", vm);
        // 显隐门与串本体：非空才显示；串只是缓存字段的转发，⛔ 加词翻译
        Assert.Contains("public bool HasLicense => _licenseText.Length > 0", vm);
        Assert.Contains("public string LicenseText => _licenseText", vm);
        // 整颗 VM 只许有一次 extra_json 解析：构造那一次（历史页一次摆几百张卡的 remarks）——
        // 为 license 在 getter/属性里再解一遍当场红
        Assert.Equal(1, Count(vm, "GitHubStarExtra.TryRead"));
    }

    [Fact]
    public void ViewModel_DisplayTriageStaysInModel_NotDuplicatedInUi()
    {
        var vm = Code(ReadRepoFile(ViewModelCs));
        // 取舍（NOASSERTION/Other 的裁法）住 GitHubStarMeta.LicenseDisplay——UI 只拿串，
        // 在这里第二份＝两处取舍日后分叉（模型层收了、UI 还在放）当场红
        Assert.DoesNotContain("NOASSERTION", vm);
        Assert.DoesNotContain("\"Other\"", vm);
    }

    // ────────── 节 C：分层门（映射层不裁・取舍住模型层・字段在场） ──────────

    [Fact]
    public void MapToItem_RawPassthrough_NoDisplayTriageInMapping()
    {
        var map = MethodBody(Code(ReadRepoFile(GitHubSourceCs)), "internal static Item MapToItem");
        // 映射层原样透传：裁在映射层＝丢原文，NOASSERTION 的行永远进不了显示退化腿
        Assert.DoesNotContain("NOASSERTION", map);
        // 两腿都在映射层（缺一腿＝meta 那格永远 null，显示整行吞）
        Assert.Contains("LicenseSpdxId", map);
        Assert.Contains("LicenseName", map);
    }

    [Fact]
    public void Meta_LicenseLegsAndTriageLiveInModel()
    {
        var model = Code(ReadRepoFile(ItemModelCs));
        // 两根数据腿＋一颗显示属性：取舍住 Abstractions（可测），⛔ 搬进 UI/集成层
        Assert.Contains("public string? LicenseSpdxId", model);
        Assert.Contains("public string? LicenseName", model);
        Assert.Contains("public string LicenseDisplay", model);
    }

    [Fact]
    public void ApiModel_LicenseReferencePresentOnStarModel()
    {
        var client = Code(ReadRepoFile(GitHubClientCs));
        // starred 行的 license 引用腿（null＝repo 没给）＋嵌套模型三根腿在场
        Assert.Contains("public GitHubLicenseApiModel? License", client);
        Assert.Contains("public sealed class GitHubLicenseApiModel", client);
    }
}
