#nullable enable
using System;
using System.Linq;
using StarMark.Abstractions.Capture;
using StarMark.Abstractions.I18n;
using StarMark.Core.Health;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 护眼节拍的判据（规格 §2.7 / 实现详解 §9）。这一批钉死四件事：
/// ① 到点才弹、弹过一次必须重新起一轮（否则每 tick 轰炸）；
/// ② 前台全屏时让路，且让路是按 60 s 重试而不是每 15 s 探一次；
/// ③ 让路让久了／机器休眠回来＝这一轮人已经离开过屏幕，安静重置而不是补一发；
/// ④ 全屏判据"贴住四条边"——差一像素仍算全屏，但露着任务栏的最大化不算。
/// 时间全部注入，不起表也不碰窗口。
/// </summary>
public sealed class EyeRestPolicyTests
{
    private static readonly DateTimeOffset T0 = new(2026, 9, 26, 9, 0, 0, TimeSpan.FromHours(8));

    private static TimeSpan Min(int m) => TimeSpan.FromMinutes(m);

    // ────────── 节拍 ──────────

    [Fact]
    public void NotDue_BeforeTheInterval_Elaps()
        => Assert.Equal(EyeRestPolicy.Decision.Waiting,
            new EyeRestPolicy(T0).Decide(T0 + Min(44), 45, false, false));

    [Fact]
    public void ExactlyAtTheInterval_IsDue()
        => Assert.Equal(EyeRestPolicy.Decision.Due,
            new EyeRestPolicy(T0).Decide(T0 + Min(45), 45, false, false));

    [Fact]
    public void AfterReminding_TheCycleStartsAnew()
    {
        var policy = new EyeRestPolicy(T0);
        var now = T0 + Min(45);
        Assert.Equal(EyeRestPolicy.Decision.Due, policy.Decide(now, 45, false, false));

        policy.Reset(now);                       // 遮罩淡出／提示卡已发
        Assert.Equal(EyeRestPolicy.Decision.Waiting, policy.Decide(now + Min(1), 45, false, false));
        Assert.Equal(now + Min(45), policy.DueAt(45));
    }

    [Fact]
    public void ShorterInterval_IsHonored()
    {
        var policy = new EyeRestPolicy(T0);
        Assert.Equal(EyeRestPolicy.Decision.Waiting, policy.Decide(T0 + Min(14), 15, false, false));
        // 第 16 分：按 15 分钟已到点（在宽限期内 ⇒ 该弹），按 45 分钟还早得多
        Assert.Equal(EyeRestPolicy.Decision.Due, policy.Decide(T0 + Min(16), 15, false, false));
        Assert.Equal(EyeRestPolicy.Decision.Waiting, policy.Decide(T0 + Min(16), 45, false, false));
    }

    [Fact]
    public void ShrinkingTheIntervalMidCycle_DoesNotFireInstantly()
    {
        var policy = new EyeRestPolicy(T0);
        // 45 分改 15 分，此刻是第 20 分：新节拍的到点时刻（第 15 分）已经过去 5 分钟 ⇒
        // 走宽限期那条路安静重置，而不是"刚改完设置遮罩就砸下来"。改完立刻挨一发是打扰。
        Assert.Equal(EyeRestPolicy.Decision.Waiting, policy.Decide(T0 + Min(20), 15, false, false));
        Assert.Equal(T0 + Min(20) + Min(15), policy.DueAt(15));
    }

    // ────────── 全屏让路 ──────────

    [Fact]
    public void ForegroundFullscreen_DeferredAndProbedAgainAfterTheGap()
    {
        var policy = new EyeRestPolicy(T0);
        var due = T0 + Min(45);

        Assert.Equal(EyeRestPolicy.Decision.Deferred, policy.Decide(due, 45, deferOnFullscreen: true, foregroundFullscreen: true));
        // 让路窗口内不再重复探前台（30 s 后仍在等待，且不返回 Deferred）
        Assert.Equal(EyeRestPolicy.Decision.Waiting, policy.Decide(due.AddSeconds(30), 45, true, true));
        // 60 s 到点再探：全屏已结束 ⇒ 该弹了
        Assert.Equal(EyeRestPolicy.Decision.Due, policy.Decide(due.AddSeconds(60), 45, true, false));
    }

    [Fact]
    public void DeferredStillExpires_ThroughTheGraceWindow()
    {
        var policy = new EyeRestPolicy(T0);
        var due = T0 + Min(45);
        Assert.Equal(EyeRestPolicy.Decision.Deferred, policy.Decide(due, 45, true, true));
        Assert.Equal(EyeRestPolicy.Decision.Deferred, policy.Decide(due.AddSeconds(60), 45, true, true));

        // 第三次探测已在宽限期（2 分钟）之外：放映还在继续 ⇒ 这一轮取消，安静地重新计时
        var expired = due.AddSeconds(121);
        Assert.Equal(EyeRestPolicy.Decision.Waiting, policy.Decide(expired, 45, true, true));
        Assert.Equal(expired + Min(45), policy.DueAt(45));
    }

    [Fact]
    public void TurnedOffDefer_RemindsRightIntoTheFullscreen()
        => Assert.Equal(EyeRestPolicy.Decision.Due,
            new EyeRestPolicy(T0).Decide(T0 + Min(45), 45, deferOnFullscreen: false, foregroundFullscreen: true));

    [Fact]
    public void AwayTooLong_IsNotRepaidWithAReminder()
    {
        var policy = new EyeRestPolicy(T0);
        var back = T0 + Min(200);                       // 休眠/离场两小时多
        Assert.Equal(EyeRestPolicy.Decision.Waiting, policy.Decide(back, 45, true, false));
        Assert.Equal(back + Min(45), policy.DueAt(45));  // 起点已挪到回来那一刻，不补弹
    }

    // ────────── 区间取值 ──────────

    [Theory]
    [InlineData(45, 45)]
    [InlineData(5, 5)]
    [InlineData(180, 180)]
    [InlineData(0, 45)]         [InlineData(-3, 45)]     [InlineData(9999, 45)]
    [InlineData(4, 45)]         [InlineData(181, 45)]
    public void IllegalInterval_FallsBackToDefault_NotToTheEdge(int raw, int want)
        => Assert.Equal(want, EyeRestPolicy.ClampInterval(raw));

    [Fact]
    public void DueAt_UsesTheFallbackWhenTheStoredIntervalIsBroken()
    {
        var policy = new EyeRestPolicy(T0);
        Assert.Equal(T0 + Min(45), policy.DueAt(0));    // 存档里 0 ⇒ 不是"每分钟弹"，是 45 分钟
    }

    // ────────── 界面档位（下拉的唯一真源也在 Core）──────────

    /// <summary>
    /// 默认值必须在档位列表里：不在的话设置页回灌时下拉<b>选不中当前值</b>，
    /// 显示成空白而实际用着 45——用户看到的就是错的。
    /// </summary>
    [Fact]
    public void DefaultInterval_IsOneOfTheOptions()
        => Assert.Contains(EyeRestPolicy.DefaultIntervalMinutes, EyeRestPolicy.IntervalOptions);

    /// <summary>
    /// 每一档都得是 <c>ClampInterval</c> 认的合法值：某档被回落成默认的话，
    /// 用户选了"90 分钟"实际攒的是 45 分钟，而且回灌时下拉还会跳到别的档位。
    /// </summary>
    [Fact]
    public void EveryOption_SurvivesClampUnchanged()
    {
        foreach (var minutes in EyeRestPolicy.IntervalOptions)
            Assert.Equal(minutes, EyeRestPolicy.ClampInterval(minutes));
    }

    /// <summary>
    /// 每一档的说法都<b>带着自己那个数</b>，而且这一排<b>不许退回"一颗键＋实参"</b>（批次 WI-37-B 收口时改的）。
    /// <para>为什么：这一排要进<b>「数据项＋模板」的下拉</b>，而模板里那颗 <c>TextBlock</c> 只能交出一颗键——
    /// 实参信箱只有代码调 <c>LocText.SetKey(el, key, args)</c> 时才填得进去，模板没有那个机会。
    /// 用带 <c>{0}</c> 的行，屏幕上就是坏的一格：真机英文档闭合的格子显示成 <c>(0) min</c>，
    /// 而 5499 格形状闸门<b>全绿</b>（坑表 #317 那一族，也正是屏幕读数存在的理由）。</para>
    /// <para>⛔ 判据不许只看"渲染出来的串里有数字"——那会放过"六档共用一个数"。这里四件一起钉：
    /// 键的<b>颗数＝档数</b>、六颗键<b>互不相同</b>、每档<b>不带实参也不带占位符</b>、
    /// 表里那一行的<b>三列各自</b>写着它自己那个数字（行直接按那颗键从表里切出来数）。</para>
    /// </summary>
    [Fact]
    public void Labels_AreOnePerOption_AndCarryTheirOwnNumber()
    {
        Assert.Equal(EyeRestPolicy.IntervalOptions.Length, EyeRestPolicy.IntervalKeys.Length);
        Assert.Equal(EyeRestPolicy.IntervalKeys.Length, EyeRestPolicy.IntervalKeys.Distinct().Count());
        var table = SourceGate.ReadRepoFile("src/StarMark.Abstractions/I18n/UiStrings.cs");
        for (var i = 0; i < EyeRestPolicy.IntervalOptions.Length; i++)
        {
            var minutes = EyeRestPolicy.IntervalOptions[i];
            var number = minutes.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var message = EyeRestPolicy.IntervalMessage(minutes);
            Assert.Equal(EyeRestPolicy.IntervalKeys[i], message.Key);      // 顺序＝IntervalOptions（下拉的选中项跟着档位走）
            Assert.Null(message.Args);                                     // 这一排交不出实参，也不该要实参
            Assert.DoesNotContain("{0}", message.Render(), StringComparison.Ordinal);
            var at = table.IndexOf("\"" + message.Key + "\"", StringComparison.Ordinal);
            Assert.True(at >= 0, $"表里找不到这一档的键：{message.Key}");
            var row = table[(at + message.Key.Length + 2)..];
            row = row[..row.IndexOf("),", StringComparison.Ordinal)];
            Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(row, number).Count);   // 中／英／日各一次
        }
        // 非法值先夹再说话：界面上不许出现"0 分钟"这种下拉里根本没有的档位
        Assert.Contains(EyeRestPolicy.DefaultIntervalMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture),
            EyeRestPolicy.IntervalMessage(0).Render(), StringComparison.Ordinal);
    }

    [Fact]
    public void IndexOf_NearestOptionWins_AndBrokenValuesLandOnTheDefault()
    {
        for (var i = 0; i < EyeRestPolicy.IntervalOptions.Length; i++)
            Assert.Equal(i, EyeRestPolicy.IntervalIndexOf(EyeRestPolicy.IntervalOptions[i]));   // 逐档往返

        Assert.Equal(1, EyeRestPolicy.IntervalIndexOf(22));      // 22 → 20（不是 30）
        Assert.Equal(2, EyeRestPolicy.IntervalIndexOf(27));      // 27 → 30
        Assert.Equal(3, EyeRestPolicy.IntervalIndexOf(0));       // 非法值先回落 45，再定位到 45 那档
        Assert.Equal(3, EyeRestPolicy.IntervalIndexOf(-999));
        Assert.Equal(3, EyeRestPolicy.IntervalIndexOf(9999));
    }

    [Fact]
    public void IntervalAt_ClampsOutOfBoundsIndexes_InsteadOfThrowing()
    {
        Assert.Equal(EyeRestPolicy.IntervalOptions[0], EyeRestPolicy.IntervalAt(-7));
        Assert.Equal(EyeRestPolicy.IntervalOptions[^1], EyeRestPolicy.IntervalAt(999));
    }

    /// <summary>
    /// 存档里是合法但不在档位表里的分钟数（5–180 之间，如手改成 17、旧滑杆留下的 22）：
    /// <c>ClampInterval</c> 照原样放行（5→5、180→180 已由上一格钉着），旧 <c>IntervalKey</c> 却拿
    /// <c>Array.IndexOf</c> 去档位表里找这颗数 ⇒ -1 ⇒ <c>IntervalKeys[-1]</c> 抛
    /// <c>IndexOutOfRangeException</c>：到点那一刻 <c>BeginRest</c> 的提示卡正文、幕布那行读数与时钟菜单
    /// 全在这颗键上，异常被全局兜底记 ERROR、这一轮静默不提醒，下一轮照样重复。说法必须落到最近那一档，不抛。
    /// </summary>
    [Theory]
    [InlineData(17, 15)]
    [InlineData(22, 20)]
    [InlineData(27, 30)]
    [InlineData(5, 15)]
    [InlineData(180, 90)]
    public void IntervalInRangeButNotAnOption_SpeaksItsNearestOption_InsteadOfThrowing(int minutes, int nearest)
    {
        var message = EyeRestPolicy.IntervalMessage(minutes);
        Assert.Equal(EyeRestPolicy.IntervalKeys[EyeRestPolicy.IntervalIndexOf(minutes)], message.Key);
        Assert.Contains(nearest.ToString(System.Globalization.CultureInfo.InvariantCulture), message.Render(), StringComparison.Ordinal);
    }

    // ────────── 提醒形式那三档（批次 RS：暗幕与"能不能提前退出"解耦）──────────

    /// <summary>
    /// 数值钉死：这一档是按整数落进 <c>settings.json</c> 的，中间插一档或换顺序会让用户已有的设置
    /// <b>静默变成另一档</b>（同批次 EV 给 <c>ItemType</c>／<c>WidgetChromeMode</c> 立下的口径）。
    /// </summary>
    [Theory]
    [InlineData(EyeRestNotice.Card, 0)]
    [InlineData(EyeRestNotice.Curtain, 1)]
    [InlineData(EyeRestNotice.Forced, 2)]
    public void NoticeValues_ArePinned(EyeRestNotice notice, int raw)
        => Assert.Equal(raw, (int)notice);

    [Fact]
    public void EveryNotice_IsKnownAndSurvivesClampUnchanged()
    {
        for (var i = 0; i < EyeRestPolicy.NoticeOptions.Length; i++)
        {
            var notice = EyeRestPolicy.NoticeOptions[i];
            Assert.True(EyeRestPolicy.IsKnownNotice((int)notice));
            Assert.Equal(notice, EyeRestPolicy.ClampNotice((int)notice));     // 某档被回落成默认的话，
            Assert.Equal(notice, EyeRestPolicy.ClampNotice(notice));          // 用户选"强制"实际跑的是别的
            Assert.Equal(i, EyeRestPolicy.NoticeIndexOf(notice));             // 下拉的选中项跟着档位走
        }
        // 三档＝三颗键，一颗不多一颗不少（WI-37-B 起说法在表里，Core 这边只数键）
        Assert.Equal(EyeRestPolicy.NoticeOptions.Length, EyeRestPolicy.NoticeKeys.Length);
    }

    /// <summary>
    /// 认不得的数值<b>回默认档，不夹到最近的一端</b>：3 紧挨着"强制"、-1 紧挨着"提示卡"，
    /// 夹过去就等于让一处存档损坏替用户挑一档——而挑到的那档可能是"把所有退出出口关掉"。
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(9999)]
    public void BrokenNotice_LandsOnTheDefault_NotOnTheNearestEdge(int? raw)
        => Assert.Equal(EyeRestPolicy.DefaultNotice, EyeRestPolicy.ClampNotice(raw));

    [Fact]
    public void AnIllegalEnumValue_LandsOnTheDefaultToo()
        => Assert.Equal(EyeRestPolicy.DefaultNotice, EyeRestPolicy.ClampNotice((EyeRestNotice)7));

    [Fact]
    public void NoticeAt_ClampsOutOfBoundsIndexes_InsteadOfThrowing()
    {
        Assert.Equal(EyeRestPolicy.NoticeOptions[0], EyeRestPolicy.NoticeAt(-7));
        Assert.Equal(EyeRestPolicy.NoticeOptions[^1], EyeRestPolicy.NoticeAt(999));
    }

    /// <summary>
    /// 这次改判的核心：三档各自回答<b>两个问题</b>，而且"盖暗幕"与"扣住用户"必须能分开成立。
    /// 旧形状把两者绑成一颗布尔，于是 <c>(暗幕，可提前结束)</c> 这一格是空的——用户原话
    /// "要么无法使用暗幕，要么使用暗幕时无法提前跳过"。这一枚测钉的就是那一格必须存在。
    /// </summary>
    [Theory]
    [InlineData(EyeRestNotice.Card, false, true)]    // 什么都不盖
    [InlineData(EyeRestNotice.Curtain, true, true)]    // 新增的那一格：盖幕布，但点得开
    [InlineData(EyeRestNotice.Forced, true, false)]    // 盖幕布且扣住（原规格那条"防形同虚设"仍在）
    public void TheCurtainAndTheExitAreTwoSeparateQuestions(EyeRestNotice notice, bool usesCurtain, bool skippable)
    {
        Assert.Equal(usesCurtain, EyeRestPolicy.UsesCurtain(notice));
        Assert.Equal(skippable, EyeRestPolicy.IsSkippable(notice));
    }

    /// <summary>
    /// 默认档必须是中间那一档：默认成"强制"＝一打开护眼就吃一次锁屏（惊吓），
    /// 默认成"提示卡"＝这次改判要治的原始形状又回来了（想看看暗幕必须先接受不能退出）。
    /// </summary>
    [Fact]
    public void DefaultNotice_UsesTheCurtain_AndIsStillSkippable()
    {
        Assert.True(EyeRestPolicy.UsesCurtain(EyeRestPolicy.DefaultNotice));
        Assert.True(EyeRestPolicy.IsSkippable(EyeRestPolicy.DefaultNotice));
        Assert.Equal(EyeRestNotice.Curtain, EyeRestPolicy.DefaultNotice);
    }

    /// <summary>
    /// 幕布上那句退出说明<b>不许承诺按键</b>：这扇窗不抢焦点，而按键只投递给有焦点的窗，
    /// 所以写"按 Esc 可提前结束"是把一条做不到的出口印在屏幕上。给的出口是鼠标（点击不依赖焦点）。
    /// <para>批次 WI-37-B 起这句话住语言表里，所以这一格实际是<b>中文那一列</b>的证人——
    /// ⛔ 换语言不会让它松口：三列各查各的由 <c>I18nContractTests</c> 那族管（这里钉的是判据形状还在）。</para>
    /// </summary>
    [Theory]
    [InlineData(EyeRestNotice.Card)]
    [InlineData(EyeRestNotice.Curtain)]
    [InlineData(EyeRestNotice.Forced)]
    public void NoticeHint_NeverPromisesAKeystroke_TheCurtainCannotReceive(EyeRestNotice notice)
    {
        var hint = EyeRestPolicy.NoticeHintMessage(notice).Render();
        Assert.DoesNotContain("Esc", hint, System.StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("按键", hint);
        if (EyeRestPolicy.IsSkippable(notice)) Assert.Contains("点一下", hint);
        else Assert.Contains("不能提前结束", hint);
    }

    /// <summary>
    /// 三档的说法不许再提"气泡"：批次 RV 起第一档真的是一张自绘的右下角提示卡，而托盘气泡在 Windows 11 上
    /// <b>一次都没有显示过</b>——把做不到的事写在设置页上，用户就会照着那句话去找一个不存在的东西
    /// （口径同"幕布上不承诺 Esc"）。
    /// </summary>
    [Fact]
    public void NoNoticeLabelPromisesSomethingTheUserCannotSee()
    {
        foreach (var key in EyeRestPolicy.NoticeKeys) Assert.DoesNotContain("气泡", Locale.T(key));
        Assert.Contains("提示卡", Locale.T(EyeRestPolicy.NoticeKeys[0]));
    }

    /// <summary>状态行、下拉、幕布共用同一颗键；认不得的值也要说得出默认档那一句（不能空着）。</summary>
    [Fact]
    public void NoticeLabel_FallsBackToTheDefaultWordings_AsWell()
    {
        Assert.Equal(EyeRestPolicy.NoticeKeys[EyeRestPolicy.NoticeIndexOf(EyeRestPolicy.DefaultNotice)],
            EyeRestPolicy.NoticeKey(EyeRestPolicy.DefaultNotice));
        Assert.Equal(EyeRestPolicy.NoticeMessage(EyeRestPolicy.DefaultNotice).Render(),
            EyeRestPolicy.NoticeMessage((EyeRestNotice)7).Render());
    }

    /// <summary>
    /// 秒数只有一个出处：幕布上写的"{N} 秒走完"与档位说法里那个数必须跟着
    /// <see cref="EyeRestPolicy.RestSeconds"/> 动——倒数到 30 而说明写着 20 是用户第一眼看得见的自相矛盾
    /// （同批次 WR 那条"档位要落到最终产物"）。
    /// <para>批次 WI-37-B 起它是<b>实参</b>而不是句子的一部分：表里那三行都不许自带秒数字面，
    /// 否则改了常量之后一句跟着变、一句不变。所以两头钉——渲染出来含这个数，而表里那一行不含别的数。</para>
    /// </summary>
    [Fact]
    public void TheSecondsInTheWordingComeFromRestSeconds()
    {
        var seconds = EyeRestPolicy.RestSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Assert.Contains(seconds, EyeRestPolicy.NoticeHintMessage(EyeRestNotice.Forced).Render(), StringComparison.Ordinal);
        Assert.Contains(seconds, EyeRestPolicy.NoticeMessage(EyeRestNotice.Forced).Render(), StringComparison.Ordinal);
        Assert.Equal(new object?[] { EyeRestPolicy.RestSeconds }, EyeRestPolicy.NoticeMessage(EyeRestNotice.Forced).Args);
        // 表里那两行不许自己写死秒数：只有 {0} 才是合法的出处
        var rows = SourceGate.ReadRepoFile("src/StarMark.Abstractions/I18n/UiStrings.cs");
        foreach (var key in new[] { "health.eyeRest.notice.forced", "health.eyeRest.hint.forced" })
        {
            var line = rows.Split('\n').First(l => l.Contains("\"" + key + "\"", StringComparison.Ordinal));
            Assert.DoesNotContain(seconds + " 秒", line);
            Assert.Contains("{0}", line);
        }
    }

    // ────────── 全屏几何判据 ──────────

    private static readonly IntRect Screen = new(0, 0, 1920, 1080);
    private static readonly IntRect SecondMonitor = new(-1920, 0, 1920, 1080);   // 主屏左边的副屏：原点是负的

    [Theory]
    [InlineData(0, 0, 1920, 1080, true)]          // 正好铺满
    [InlineData(-1, -1, 1922, 1082, true)]        // 越过屏幕边缘（有些全屏实现会多画一圈）
    [InlineData(0, 0, 1919, 1079, true)]          // 差一像素：DWM 边界与分数缩放取整，仍按全屏算
    [InlineData(0, 0, 1920, 1040, false)]         // 最大化窗口：底下露着 40 高的任务栏 ⇒ 不算全屏
    [InlineData(10, 10, 1920, 1080, false)]       // 右下角越界但左上角缩进去 ⇒ 不算
    [InlineData(0, 0, 100, 100, false)]
    public void CoversScreen(int x, int y, int w, int h, bool want)
        => Assert.Equal(want, EyeRestPolicy.CoversScreen(new IntRect(x, y, w, h), Screen));

    [Fact]
    public void CoversScreen_ComparesAgainstTheMonitorsOwnOrigin_NotZero()
    {
        // 负原点副屏上：贴满自己那块屏的窗＝全屏；拿主屏(0,0)的尺子量会一路判成"不覆盖"
        Assert.True(EyeRestPolicy.CoversScreen(new IntRect(-1920, 0, 1920, 1080), SecondMonitor));
        Assert.False(EyeRestPolicy.CoversScreen(new IntRect(-1920, 0, 1920, 1080), Screen));
    }
}
