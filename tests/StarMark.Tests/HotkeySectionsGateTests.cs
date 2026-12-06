#nullable enable
using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 片407·方案 A「分节平铺」：快捷键那一栏的节卡结构。
/// <para>立案形状：原先右卡是一摞 17 个同级折叠头（5 个固定分类 + 12 类组件 + 布局），全折叠＝
/// 「看一眼画布键位」得先点开 5 个折叠头；「主界面」里还混着 17 条命令面板直达（22 行）；
/// 左右两卡也失衡（说明卡矮、键位表一长条）。定案：说明卡横贯全宽做顶栏；六个固定分类各成一张
/// 节卡直接铺行（行本来就看得见，折叠头只是又一道门）；命令面板直达自成一类（Core 侧的分家由
/// <c>HotkeyBindingTests.PaletteActionsFormTheirOwnCategoryRightAfterMain</c> 钉着）；12 类组件收进
/// 「桌面组件」父卡里的折叠 Expander——全平铺会淹掉整页，而每类那颗「（N 项已绑定）」计数也只在
/// 折叠头上才有省一眼的意义。</para>
/// <para>这一格守三件事：①节卡在 XAML 里<b>静态声明</b>（节头挂 hotkey.cat.* 那颗键，词只在表里；
/// 顶栏说明卡横贯全宽，⛔ 再被塞回分栏）；②C# 只递行——六张节卡各接各的分类，没递到行的节卡
/// ⛔ 残留上一次的行，布局空时那张卡整张收走，组件种类仍走 <c>BuildCategoryExpander</c>
/// （那颗方法自己的护栏在 <c>ExpanderNameKeyGateTests</c>）；③旧形状（HotkeyGroups 面板＋
/// mapTitle 那句总标题）⛔ 半撤——留一半＝下一批以为这一栏已经翻好了。</para>
/// </summary>
public sealed class HotkeySectionsGateTests
{
    private const string PageXaml = "src/StarMark.UI/Views/SettingsPage.xaml";
    private const string RowsCs = "src/StarMark.UI/Views/SettingsPage.Hotkeys.cs";
    private const string Table = "src/StarMark.Abstractions/I18n/UiStrings.cs";

    private static readonly XNamespace Ui = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly XNamespace Ctrl = "using:StarMark.UI.Controls";
    private static readonly XNamespace I18n = "using:StarMark.UI.Helpers";

    /// <summary>六张固定节卡：节头那颗键 ↔ 节卡里那只 ItemsRepeater 的名字（名单位点，⛔ 只数卡）。</summary>
    private static readonly (string HeaderKey, string Repeater)[] FixedSections =
    {
        ("hotkey.cat.main", "HotkeySectionMain"),
        ("hotkey.cat.palette", "HotkeySectionPalette"),
        ("hotkey.cat.widgets", "HotkeySectionWidgets"),
        ("hotkey.cat.screen", "HotkeySectionScreen"),
        ("hotkey.cat.canvas", "HotkeySectionCanvas"),
        ("hotkey.cat.layout", "HotkeySectionLayout"),
    };

    private static XElement TabHotkeys()
    {
        var page = XDocument.Parse(ReadRepoFile(PageXaml));
        return Assert.Single(page.Descendants(Ui + "TabViewItem"),
            t => (string?)t.Attribute(X + "Name") == "TabHotkeys");
    }

    /// <summary>
    /// ① 顶栏说明卡横贯全宽，分节区独占下方：ScrollViewer 里是一颗竖排 StackPanel，直接子元素
    /// 恰两个（说明卡 Border ＋ ColumnFlowPanel）——把说明卡塞回 ColumnFlowPanel 就是回到立案时的失衡形状
    /// （左栏说明卡矮矮一条、右栏键位表一长条）。
    /// </summary>
    [Fact]
    public void TheIntroCardSpansTheFullWidthAboveTheSectionFlow()
    {
        var tab = TabHotkeys();
        var root = Assert.Single(tab.Descendants(Ui + "ScrollViewer")).Elements(Ui + "StackPanel").Single();
        Assert.Equal(2, root.Elements().Count());
        Assert.Equal(Ui + "Border", root.Elements().First().Name);
        Assert.Equal(Ctrl + "ColumnFlowPanel", root.Elements().Last().Name);
    }

    /// <summary>
    /// ①b 六张固定节卡＋「桌面组件」父卡都在 XAML 里静态声明：每张节卡里恰好一只同名 ItemsRepeater，
    /// 节头那颗 TextBlock 挂的正是该分类自己的键（hotkey.cat.*——身份在 Core、词在表，同一颗键⛔ 第二份文案）。
    /// </summary>
    [Fact]
    public void EverySectionCardIsDeclaredInMarkupWithItsOwnCategoryKey()
    {
        var tab = TabHotkeys();
        var flow = tab.Descendants(Ctrl + "ColumnFlowPanel").Single();
        // 七张卡：六个固定分类 ＋ 「桌面组件」父卡（布局空时那张卡运行时收走，声明还在）
        Assert.Equal(7, flow.Elements(Ui + "Border").Count());

        foreach (var (headerKey, repeater) in FixedSections)
        {
            var host = Assert.Single(tab.Descendants(Ui + "ItemsRepeater"),
                r => (string?)r.Attribute(X + "Name") == repeater);
            var card = host.Ancestors(Ui + "Border").First();
            Assert.Equal(headerKey,
                (string?)Assert.Single(card.Descendants(Ui + "TextBlock")).Attribute(I18n + "LocText.Key"));
        }

        // 「桌面组件」父卡：节头那颗键只属于它，12 类组件的折叠 Expander 由 C# 装进 HotkeyWidgetKinds
        var kindsHost = Assert.Single(tab.Descendants(Ui + "StackPanel"),
            s => (string?)s.Attribute(X + "Name") == "HotkeyWidgetKinds");
        var kindsCard = kindsHost.Ancestors(Ui + "Border").First();
        Assert.Equal("hotkey.cat.widgetKinds",
            (string?)Assert.Single(kindsCard.Descendants(Ui + "TextBlock")).Attribute(I18n + "LocText.Key"));

        // 布局那张卡有自己的名字：空布局时 C# 按这个名字整张收走
        Assert.Single(flow.Elements(Ui + "Border"), b => (string?)b.Attribute(X + "Name") == "HotkeySectionLayoutCard");
    }

    /// <summary>
    /// ② C# 只递行：六张节卡各接各的分类（名单位点），没递到行的节卡先复位（布局被删光就是这一条路——
    /// 残留＝屏幕上还有已删布局的键位行），布局卡默认收走、有行才亮，「桌面组件」父卡里的
    /// 折叠 Expander 每次重建先清空再装。
    /// </summary>
    [Fact]
    public void TheHostOnlyHandsRowsToTheDeclaredCards()
    {
        var build = MethodBody(Code(ReadRepoFile(RowsCs)), "private void BuildHotkeyRows()");

        foreach (var (_, repeater) in FixedSections)
        {
            Assert.Contains(repeater + ".ItemsSource = rows;", build, StringComparison.Ordinal);
            Assert.Contains(repeater + ".ItemsSource = null;", build, StringComparison.Ordinal);
        }
        Assert.Contains("HotkeySectionLayoutCard.Visibility = Visibility.Collapsed;", build, StringComparison.Ordinal);
        Assert.Contains("HotkeySectionLayoutCard.Visibility = Visibility.Visible;", build, StringComparison.Ordinal);
        // 组件种类仍走那颗带护栏的建造方法（标题/计数/可访问名三件事都在它身上）
        Assert.Contains("HotkeyWidgetKinds.Children.Clear();", build, StringComparison.Ordinal);
        Assert.Contains("HotkeyWidgetKinds.Children.Add(BuildCategoryExpander(cat, rows));", build, StringComparison.Ordinal);
        // 六个固定分类⛔ 绕回 BuildCategoryExpander——节卡是 XAML 声明的，C# 再建一份就是两处主人
        Assert.DoesNotContain("BuildCategoryExpander(HotkeyActions.Category.", build, StringComparison.Ordinal);
    }

    /// <summary>
    /// ③ 旧形状⛔ 半撤：HotkeyGroups 面板（C# 建一摞同级折叠头）与 mapTitle 那句总标题（「动作 → 快捷键」）
    /// 一边一个主人——XAML、C#、词表三处都不许再出现（留一半＝下一批以为这一栏已经翻好了）。
    /// </summary>
    [Fact]
    public void TheOldStackAndItsTitleAreGoneFromAllThreeHomes()
    {
        Assert.DoesNotContain("HotkeyGroups", ReadRepoFile(PageXaml), StringComparison.Ordinal);
        Assert.DoesNotContain("HotkeyGroups", Code(ReadRepoFile(RowsCs)), StringComparison.Ordinal);

        Assert.DoesNotContain("settings.hotkeys.mapTitle", ReadRepoFile(PageXaml), StringComparison.Ordinal);
        Assert.DoesNotContain("settings.hotkeys.mapTitle", ReadRepoFile(Table), StringComparison.Ordinal);
    }
}
