#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Xunit;
using StarMark.Core.Hotkeys;
using StarMark.Core.Widgets;

namespace StarMark.Tests;

/// <summary>
/// 快捷键绑定的合并 / 归并契约。
/// <para>
/// 这批规则原本住在 <c>StarMark.UI</c>（<c>SettingsStore.GetHotkeyBindings</c> 与
/// <c>HotkeyService.ApplyBindings</c>/GetConflicts 各写一遍"按手势归并"），而 UI 工程进不了
/// 单测工程 ⇒ 批次 JB 修掉的那条真因（用户清掉的快捷键被默认值复活）当时<b>没有任何可机检护栏</b>，
/// 全靠真机验收。把规则下沉到 Core 之后，这里把它逐条钉住。
/// </para>
/// </summary>
public sealed class HotkeyBindingTests
{
    private static HotkeyGesture CtrlAltSpace => new(CtrlAlt | HotkeyModifiers.NoRepeat, HotkeyBindings.VirtualKeySpace);
    private const HotkeyModifiers CtrlAlt = HotkeyModifiers.Control | HotkeyModifiers.Alt;

    // ===== 默认 + 已保存的合并（JB 的真因） =====

    /// <summary>
    /// 「清掉了某个快捷键」必须能压住默认值：已保存的空手势算一次覆盖，而不是"这条没设过"。
    /// 一旦有人把它改回"删键"，Ctrl+Alt+Space 会在下次读取复活 ⇒ 界面显示未设置、热键却仍注册着。
    /// </summary>
    [Fact]
    public void Merge_SavedEmptyGesture_SuppressesDefault()
    {
        var cleared = new Dictionary<string, HotkeyGesture>
        {
            [HotkeyActions.MainToggle] = new HotkeyGesture(HotkeyModifiers.NoRepeat, 0),
        };

        var merged = HotkeyBindings.MergeWithDefaults(cleared);

        Assert.True(merged.ContainsKey(HotkeyActions.MainToggle));   // 键还在（这就是"显式清过"的记号）
        var g = merged[HotkeyActions.MainToggle];
        Assert.True(g.IsEmpty);
        Assert.Equal(0u, g.VirtualKey);
    }

    /// <summary>从没设过这个动作 ⇒ 默认值仍然生效（与上一条合起来才叫"覆盖 vs 缺省"可分辨）。</summary>
    [Fact]
    public void Merge_MissingSavedKey_KeepsDefault()
    {
        var merged = HotkeyBindings.MergeWithDefaults(new Dictionary<string, HotkeyGesture>());

        Assert.Equal(CtrlAltSpace.Modifiers, merged[HotkeyActions.MainToggle].Modifiers);
        Assert.Equal(CtrlAltSpace.VirtualKey, merged[HotkeyActions.MainToggle].VirtualKey);
    }

    /// <summary>已保存的非空手势整条替换默认（修饰键与主键一起换，不做逐位或运算）。</summary>
    [Fact]
    public void Merge_SavedGesture_ReplacesDefaultEntirely()
    {
        var saved = new Dictionary<string, HotkeyGesture>
        {
            [HotkeyActions.MainToggle] = new HotkeyGesture(HotkeyModifiers.Control, 0x41),   // Ctrl+A
        };

        var merged = HotkeyBindings.MergeWithDefaults(saved);

        Assert.Equal(HotkeyModifiers.Control, merged[HotkeyActions.MainToggle].Modifiers);
        Assert.Equal(0x41u, merged[HotkeyActions.MainToggle].VirtualKey);
    }

    /// <summary>用户自定的动作 id（布局方案是动态生成的）也必须原样保留下来。</summary>
    [Fact]
    public void Merge_KeepsSavedActionsThatDefaultsDoNotHave()
    {
        var saved = new Dictionary<string, HotkeyGesture>
        {
            [HotkeyActions.LayoutApply("plan-a")] = new HotkeyGesture(HotkeyModifiers.Shift, 0x70),
        };

        var merged = HotkeyBindings.MergeWithDefaults(saved);

        Assert.True(merged.ContainsKey(HotkeyActions.LayoutApply("plan-a")));
        Assert.True(merged.ContainsKey(HotkeyActions.MainToggle));   // 默认没被"整表替换"掉
    }

    /// <summary>
    /// 合并的写法是"取默认表 ⇒ 就地叠加"，所以默认表<b>每次都得是新的</b>：
    /// 若哪天有人把 <see cref="HotkeyBindings.Defaults"/> 改成 static readonly 缓存，
    /// 第一个用户的保存值就会永久污染后面每一次读取（重启前看不出，重启后诡异复活/消失）。
    /// </summary>
    [Fact]
    public void Merge_OverlaysOntoAFreshDefaultsCopy_EveryCall()
    {
        var saved = new Dictionary<string, HotkeyGesture>
        {
            [HotkeyActions.MainToggle] = new HotkeyGesture(HotkeyModifiers.Windows, 0x42),   // Win+B
        };

        var first = HotkeyBindings.MergeWithDefaults(saved);
        Assert.NotSame(first, HotkeyBindings.MergeWithDefaults(saved));
        Assert.Equal(0x42u, first[HotkeyActions.MainToggle].VirtualKey);

        var second = HotkeyBindings.MergeWithDefaults(saved);
        Assert.Equal(0x42u, second[HotkeyActions.MainToggle].VirtualKey);

        // 默认表本身既没被写脏、也不共享实例
        var defaults = HotkeyBindings.Defaults();
        Assert.NotSame(defaults, HotkeyBindings.Defaults());
        Assert.Equal(CtrlAltSpace.VirtualKey, defaults[HotkeyActions.MainToggle].VirtualKey);
    }

    /// <summary>绑定 JSON 损坏 ⇒ 读取侧传 null ⇒ 整表按默认，而不是崩溃或清空。</summary>
    [Fact]
    public void Merge_NullSaved_FallsBackToDefaults()
    {
        var merged = HotkeyBindings.MergeWithDefaults(null);

        Assert.Equal(CtrlAltSpace.VirtualKey, merged[HotkeyActions.MainToggle].VirtualKey);
    }

    /// <summary>磁盘上被手改出来的显式 <c>null</c> 值：当作没设过，不能让下游按非空假设取值时崩。</summary>
    [Fact]
    public void Merge_IgnoresExplicitNullValues()
    {
        var saved = new Dictionary<string, HotkeyGesture> { [HotkeyActions.MainToggle] = null! };

        var merged = HotkeyBindings.MergeWithDefaults(saved);

        Assert.Equal(CtrlAltSpace.VirtualKey, merged[HotkeyActions.MainToggle].VirtualKey);
    }

    /// <summary>
    /// 出厂默认是用户点名要的产品事实（"主界面切换默认 Ctrl+Alt+Space"），钉住它而不是靠读代码确认。
    /// 虚拟键码写死为 Win32 VK_SPACE = 0x20。
    /// </summary>
    [Fact]
    public void Defaults_MainToggle_IsCtrlAltSpace()
    {
        var g = HotkeyBindings.Defaults()[HotkeyActions.MainToggle];

        Assert.True(g.Modifiers.HasFlag(HotkeyModifiers.Control));
        Assert.True(g.Modifiers.HasFlag(HotkeyModifiers.Alt));
        Assert.True(g.Modifiers.HasFlag(HotkeyModifiers.NoRepeat));
        Assert.Equal(0x20u, g.VirtualKey);
        Assert.Equal(0x4003u, (uint)g.Modifiers);
    }

    /// <summary>
    /// 空手势必须能原样走完"序列化 ⇒ 落盘 ⇒ 读回"，否则上面第一条在磁盘上就不成立。
    /// <see cref="HotkeyGesture"/> 之所以是可变类而不是 record：STJ 反序列化 record 时填不回主键。
    /// </summary>
    [Fact]
    public void EmptyGesture_SurvivesJsonRoundTrip()
    {
        var bindings = new Dictionary<string, HotkeyGesture>
        {
            [HotkeyActions.MainToggle] = new HotkeyGesture(HotkeyModifiers.NoRepeat, 0),
            [HotkeyActions.MainShow] = CtrlAltSpace,
        };

        var back = JsonSerializer.Deserialize<Dictionary<string, HotkeyGesture>>(
            JsonSerializer.Serialize(bindings))!;

        Assert.True(back[HotkeyActions.MainToggle].IsEmpty);
        Assert.Equal(CtrlAltSpace.VirtualKey, back[HotkeyActions.MainShow].VirtualKey);
        Assert.Equal(CtrlAltSpace.Modifiers, back[HotkeyActions.MainShow].Modifiers);
    }

    // ===== 手势归并（注册表与冲突提示共用同一份规则） =====

    /// <summary>空手势一律不注册；同一手势的多个动作合成一个注册单元；组的顺序＝手势首次出现的顺序。</summary>
    [Fact]
    public void GroupByGesture_SkipsEmpty_MergesAndKeepsFirstSeenOrder()
    {
        var shiftF5 = new HotkeyGesture(HotkeyModifiers.Shift, 0x74);
        var bindings = new Dictionary<string, HotkeyGesture>
        {
            [HotkeyActions.MainToggle] = CtrlAltSpace,
            [HotkeyActions.MainShow] = shiftF5,
            [HotkeyActions.MainHide] = CtrlAltSpace,
            [HotkeyActions.WidgetsShowAll] = new HotkeyGesture(HotkeyModifiers.NoRepeat, 0),
        };

        var groups = HotkeyBindings.GroupByGesture(bindings);

        Assert.Equal(2, groups.Count);
        Assert.Equal(new[] { HotkeyActions.MainToggle, HotkeyActions.MainHide }, groups[0].Actions);
        Assert.Equal(new[] { HotkeyActions.MainShow }, groups[1].Actions);
        Assert.True(groups[0].IsConflict);
        Assert.False(groups[1].IsConflict);
    }

    /// <summary>
    /// 归并键把 NoRepeat 算进身份（掩码 0x400F），因为 <c>RegisterHotKey</c> 的键身份就是
    /// 修饰键 + 主键。本项目录制与默认值一律带 NoRepeat ⇒ 现网不会出现"只差 NoRepeat"的两条；
    /// 这条断言是给"哪天有人不再统一加 NoRepeat"时报警用的（那时它们会各自注册成两个热键）。
    /// </summary>
    [Fact]
    public void GestureKey_TreatsNoRepeatAsPartOfTheIdentity()
    {
        const uint ctrlAlt = (uint)CtrlAlt;

        Assert.Equal("16387:32", HotkeyGesture.GestureKey(CtrlAltSpace));
        Assert.Equal($"{ctrlAlt}:32", HotkeyGesture.GestureKey(new HotkeyGesture(CtrlAlt, 0x20)));
        Assert.NotEqual(
            HotkeyGesture.GestureKey(CtrlAltSpace),
            HotkeyGesture.GestureKey(new HotkeyGesture(CtrlAlt, 0x20)));
    }

    /// <summary>冲突＝一个手势挂了多个动作；只报冲突组，且空手势不参与（否则"未设置"会被当成彼此的冲突）。</summary>
    [Fact]
    public void GetConflicts_ReportsOnlySharedNonEmptyGestures()
    {
        var bindings = new Dictionary<string, HotkeyGesture>
        {
            [HotkeyActions.MainToggle] = CtrlAltSpace,
            [HotkeyActions.WidgetsHideAll] = CtrlAltSpace,
            [HotkeyActions.MainShow] = new HotkeyGesture(HotkeyModifiers.Shift, 0x43),
            [HotkeyActions.MainHide] = new HotkeyGesture(HotkeyModifiers.NoRepeat, 0),
            [HotkeyActions.WidgetsToggleAll] = new HotkeyGesture(HotkeyModifiers.NoRepeat, 0),
        };

        var conflicts = HotkeyBindings.GetConflicts(bindings);

        var conflict = Assert.Single(conflicts);
        Assert.Equal(CtrlAltSpace.VirtualKey, conflict.Gesture.VirtualKey);
        Assert.Equal(2, conflict.Actions.Count);
        Assert.Empty(HotkeyBindings.GetConflicts(new Dictionary<string, HotkeyGesture>()));
        Assert.Empty(HotkeyBindings.GetConflicts(null));
    }

    /// <summary>
    /// 动作目录由组件注册表派生（托盘子菜单那次 P-62b 的同一形状）：新增一种组件后，
    /// 它的显示/隐藏/切换动作与分类要自动出现，别让人去补一份手写清单。
    /// </summary>
    [Fact]
    public void HotkeyActions_CoverEveryRegisteredWidgetKind()
    {
        var all = HotkeyActions.All();
        var order = HotkeyActions.CategoryOrder;

        foreach (var kind in WidgetStorage.AllKinds)
        {
            var category = HotkeyActions.Category.Of(kind);
            Assert.Contains(HotkeyActions.WidgetToggle(kind), all);
            Assert.Contains(HotkeyActions.WidgetCreate(kind), all);
            Assert.Contains(HotkeyActions.WidgetShow(kind), all);
            Assert.Contains(HotkeyActions.WidgetHide(kind), all);
            // 批次 WI-40-2：分组身份是 `widget:<kind>`，⛔ 那颗带图标又已按当下语言取过词的成品串
            // （那颗串当键用＝换语言那一刻这一组自己搬家；图标字形更是⛔ 语言内容）
            Assert.Equal(category, HotkeyActions.CategoryOf(HotkeyActions.WidgetToggle(kind)));
            Assert.Contains(category, order);
            // 名字的唯一真源＝注册表那颗键（托盘与组件窗都读它），这一栏⛔ 另起一份
            Assert.Equal(WidgetStorage.KindTitleKey(kind), HotkeyActions.CategoryTitleKey(category));
        }
    }

    /// <summary>
    /// 目录完整性：每个动作都必须同时登记在 All() / CategoryOf() / DisplayName() 三处。
    /// <para>
    /// 加一个动作却漏登记其中一处时，设置页会渲染出一行"裸 id + 分类=其它"的条目——
    /// 一个看得见、绑得上、却没人认得的入口（与"加一个可见条目类型＝立刻制造静默死菜单项"同形）。
    /// 「切换所有组件置顶」就是本轮新加的动作，本条同时守住它。
    /// </para>
    /// </summary>
    [Fact]
    public void HotkeyActions_EveryActionIsFullyRegistered()
    {
        var layouts = new List<WidgetLayout> { new() { Id = "id-1", Name = "工作" } };
        var all = HotkeyActions.All(layouts);

        Assert.Equal(all.Count, all.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains(HotkeyActions.WidgetsToggleTopmostAll, all);
        foreach (var action in all)
        {
            Assert.NotEqual(HotkeyActions.Category.Other, HotkeyActions.CategoryOf(action, layouts));
            Assert.NotEqual(action, HotkeyActions.DisplayName(action, layouts));   // 展示名不许退回裸 id
        }
        Assert.Equal(HotkeyActions.Category.Widgets, HotkeyActions.CategoryOf(HotkeyActions.WidgetsToggleTopmostAll));
        // 身份之外还要钉一次"那句话说的是哪颗键"：漏了这颗映射，设置页那一组会露出 ⟨键⟩ 而不是空或英文 id
        Assert.Equal("hotkey.cat.widgets", HotkeyActions.CategoryTitleKey(HotkeyActions.Category.Widgets));
    }

    /// <summary>
    /// 命令面板一族自成一类（片407·方案 A）：「主界面」从 22 行瘦回 5 行，唤起 + 命令直达搬进自己的
    /// 「命令面板直达」节。这一格钉三件事：归属（唤起与直达都进 Palette）、渲染序（紧跟「主界面」之后——
    /// 节卡的排列次序由它派生）、那句话的键（hotkey.cat.palette——节头念的就是这颗）。
    /// </summary>
    [Fact]
    public void PaletteActionsFormTheirOwnCategoryRightAfterMain()
    {
        Assert.Equal(HotkeyActions.Category.Palette, HotkeyActions.CategoryOf(HotkeyActions.PaletteToggle));
        Assert.Equal(HotkeyActions.Category.Palette, HotkeyActions.CategoryOf(HotkeyActions.PaletteRun("nav.tree")));
        var order = HotkeyActions.CategoryOrder;
        Assert.Equal(HotkeyActions.Category.Main, order[0]);
        Assert.Equal(HotkeyActions.Category.Palette, order[1]);
        Assert.Equal("hotkey.cat.palette", HotkeyActions.CategoryTitleKey(HotkeyActions.Category.Palette));
    }

    /// <summary>布局被删掉后它的动作还在磁盘上：展示名要说明"已删除"，而不是回显裸 id 或空串。</summary>
    [Fact]
    public void DisplayName_ForMissingLayout_SaysItWasDeleted()
    {
        Assert.Equal("切换布局（已删除）", HotkeyActions.DisplayName(HotkeyActions.LayoutApply("gone")));
        Assert.Equal("切换布局 · 工作", HotkeyActions.DisplayName(
            HotkeyActions.LayoutApply("id-1"),
            new List<WidgetLayout> { new WidgetLayout { Id = "id-1", Name = "工作" } }));
    }

    // ===== 修饰键键码表（钩子累计、系统状态兜底、录制判定三方共用） =====

    /// <summary>
    /// Win32 对同一个修饰键给三种码（通用 + 左 + 右），而键盘钩子实际送左右码、
    /// GetAsyncKeyState 三种都应答 ⇒ 少认一个就会出现"按住左 Ctrl 录制却没记到 Ctrl 位"。
    /// </summary>
    [Theory]
    [InlineData(0x11, HotkeyModifiers.Control)]
    [InlineData(0xA2, HotkeyModifiers.Control)]
    [InlineData(0xA3, HotkeyModifiers.Control)]
    [InlineData(0x12, HotkeyModifiers.Alt)]
    [InlineData(0xA4, HotkeyModifiers.Alt)]
    [InlineData(0xA5, HotkeyModifiers.Alt)]
    [InlineData(0x10, HotkeyModifiers.Shift)]
    [InlineData(0xA0, HotkeyModifiers.Shift)]
    [InlineData(0xA1, HotkeyModifiers.Shift)]
    [InlineData(0x5B, HotkeyModifiers.Windows)]
    [InlineData(0x5C, HotkeyModifiers.Windows)]
    public void ModifierCodes_MapToTheirBit(int vk, HotkeyModifiers expected)
    {
        Assert.Equal(expected, HotkeyKeys.ModifierOf((uint)vk));
        Assert.True(HotkeyKeys.IsModifier((uint)vk));
    }

    /// <summary>主键绝不能被认成修饰键（Space 与字母是最常见的主键）。</summary>
    [Theory]
    [InlineData(0x20)]   // Space
    [InlineData(0x41)]   // A
    [InlineData(0x70)]   // F1
    public void MainKeys_AreNotModifiers(int vk)
        => Assert.False(HotkeyKeys.IsModifier((uint)vk));

    /// <summary>
    /// "哪个虚拟键码属于哪个修饰位"必须是同一张表的两个视图：任一处漏改，
    /// 兜底读系统状态与录制判定就会给出互相矛盾的答案。
    /// </summary>
    [Fact]
    public void CodesOf_And_ModifierOf_AgreeOnEveryBit()
    {
        foreach (var bit in HotkeyKeys.ModifierBits)
        {
            var codes = HotkeyKeys.CodesOf(bit);
            Assert.NotEmpty(codes);
            foreach (var vk in codes) Assert.Equal(bit, HotkeyKeys.ModifierOf(vk));
        }

        // 通用码排在前（逐码探测时先问一次通用码即可命中多数情况）；Win 键没有通用码，只有左右两个
        Assert.Equal(0x11u, HotkeyKeys.CodesOf(HotkeyModifiers.Control)[0]);
        Assert.Equal(new uint[] { 0x5B, 0x5C }, HotkeyKeys.CodesOf(HotkeyModifiers.Windows));

        // 组合入参给出并集；NoRepeat 不是按键，没有对应键码
        Assert.Equal(6, HotkeyKeys.CodesOf(HotkeyModifiers.Control | HotkeyModifiers.Alt).Count);
        Assert.Empty(HotkeyKeys.CodesOf(HotkeyModifiers.NoRepeat));
    }

    // ===== Win32 错误码 → 给人看的原因 =====

    /// <summary>1409 是"已被别的程序占用"，可直接说成事实；其它码不编造解释。</summary>
    [Fact]
    public void RegisterFailure_NamesTheOccupiedCase_AndKeepsOtherCodesRaw()
    {
        // WI-40-3b 起 Core 交回的是「键＋实参」，这里 .Render() 一次再比句子：判据钉的还是同一串字，⛔ 因此放宽
        Assert.Equal("该组合键已被其它程序占用", HotkeyErrorText.RegisterFailure(1409).Render());
        Assert.Equal("系统拒绝注册（Win32 错误 5）", HotkeyErrorText.RegisterFailure(5).Render());
    }

    /// <summary>
    /// 1409 不许一律写成"被其它程序占用"：本机还开着本程序的另一个实例时，那条键其实在<b>那边</b>好好生效着，
    /// 用户照这句话去关别的软件、或给动作换个组合，都是白做工（真机一天里 43 条这种日志）。
    /// 所以认出自己人就把实例与 pid 报出来；<b>探不到时不许凭空指认</b>，退回通用措辞。
    /// </summary>
    [Fact]
    public void RegisterFailure_BlamesOtherProgramsOnlyWhenNoSiblingInstanceIsRunning()
    {
        var own = HotkeyErrorText.RegisterFailure(1409, new[] { 21648 }).Render();
        Assert.Contains("本程序还另开着 1 个实例", own);
        Assert.Contains("21648", own);
        Assert.DoesNotContain("其它程序", own);
        // 多个实例要一次报全：只报第一个的话，用户关掉一个还以为问题解决了
        var two = HotkeyErrorText.RegisterFailure(1409, new[] { 7, 9 }).Render();
        Assert.Contains("7", two);
        Assert.Contains("9", two);
        // 空列表＝没探到自己人 ⇒ 不能编出"自己人占的"这个结论
        Assert.Equal("该组合键已被其它程序占用", HotkeyErrorText.RegisterFailure(1409, new int[0]).Render());
        // 非 1409 的码不被这条线索改写：仍然只给编号，不编造解释
        Assert.Equal("系统拒绝注册（Win32 错误 5）", HotkeyErrorText.RegisterFailure(5, new[] { 21648 }).Render());
    }

    /// <summary>
    /// 无论认不认识这个码，文案都必须带编号：用户拿着编号能查到根因，只看到"可能失败"就只能挨个猜。
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(1401)]
    [InlineData(9999)]
    public void HookInstallFailure_AlwaysCarriesTheCodeNumber(int code)
        => Assert.Contains(code.ToString(), HotkeyErrorText.HookInstallFailure(code).Render());

    // ===== 组合键被占用时，那一行要把出路说出来（批次 SW，P-136） =====

    /// <summary>
    /// 报完"被占用"不能就地停手：<b>换键的入口本来就在那一行</b>（那颗显示键位的按钮点下去就是重录），
    /// 以前缺的只是把它说出来的一句。措辞住在 Core，所以能逐字钉住。
    /// </summary>
    [Fact]
    public void RebindHint_NamesTheEntryOnThatVeryRow()
    {
        Assert.Contains("这一行", HotkeyErrorText.RebindHint.Render(), StringComparison.Ordinal);
        Assert.Contains("键位", HotkeyErrorText.RebindHint.Render(), StringComparison.Ordinal);
        // 只说"重录"不够——重录完不点「保存快捷键」是不生效（JE/KL 定的两步流程），指路要指到底
        Assert.Contains("保存快捷键", HotkeyErrorText.RebindHint.Render(), StringComparison.Ordinal);
    }

    /// <summary>
    /// 三条"不许"各有出处：<b>重启</b>（本项目按缺陷算）、<b>请你／手动</b>（把活儿推回用户，P-54 口径）、
    /// <b>已自动</b>（程序不许替他改掉他选的那颗键——那是动用户配置）。
    /// </summary>
    [Theory]
    [InlineData("重启")]
    [InlineData("请你")]
    [InlineData("手动")]
    [InlineData("已自动")]
    public void RebindHint_NeverPushesWorkBackToTheUser(string banned)
        => Assert.DoesNotContain(banned, HotkeyErrorText.RebindHint.Render(), StringComparison.Ordinal);

    [Fact]
    public void GroupByGesture_SkipsExplicitNullValues()
    {
        // 手改绑定 JSON 可留下显式 null 值；Merge 已把它当没设过，归并也不能按非空假设崩掉。
        var bindings = new Dictionary<string, HotkeyGesture>
        {
            [HotkeyActions.MainToggle] = CtrlAltSpace,
            [HotkeyActions.MainShow] = null!,
            [HotkeyActions.MainHide] = CtrlAltSpace,
        };

        var group = Assert.Single(HotkeyBindings.GroupByGesture(bindings));
        Assert.Equal(new[] { HotkeyActions.MainToggle, HotkeyActions.MainHide }, group.Actions);
    }

    [Fact]
    public void CategoryTitleKey_RejectsNumericWidgetIdentitiesAsUnknown()
    {
        // 分类身份由 Category.Of(kind) 生成（widget:<枚举名>）；Enum.TryParse 却会接受数字串，
        // 既能把 "widget:1" 误认成真实组件，也能让 "widget:999" 把裸数字当词面键交出去。
        Assert.Equal("hotkey.cat.other", HotkeyActions.CategoryTitleKey("widget:1"));
        Assert.Equal("hotkey.cat.other", HotkeyActions.CategoryTitleKey("widget:999"));
    }
}
