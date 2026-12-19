#nullable enable
using System;
using StarMark.Abstractions.I18n;
using StarMark.Core.Widgets;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 今日速览（Glance）的农历 / 节日计算测试。
/// 农历底层是 .NET 内置 <see cref="System.Globalization.ChineseLunisolarCalendar"/>，
/// 闰月处理容易差一位，故用若干「已知阳历↔农历」的锚点日钉死，防止算法回归。
/// <para>
/// 批次 WI-56（P-186）起，<b>节日那颗 API 交出的是键而⛔ 名字</b>——所以这里钉的是
/// <c>glance.festival.*</c> 那颗键＋日期，⛔「春节」这种表里的措辞（钉措辞＝把"只改说法"判成缺陷，
/// 规则 #130；而这一族连"名字"都不再由 Core 交出，Core 交键是它的契约）。
/// 三张清单（中／美／日）各钉一格：只钉中文档＝另两档排错了也没人知道。
/// </para>
/// </summary>
[Collection("LocaleGlobal")]
public sealed class GlanceCalendarTests : IDisposable
{
    private readonly AppLanguage _before = Locale.Current;

    public void Dispose() => Locale.TrySet(_before);

    [Theory]
    // 2026 春节：正月初一 = 2026-02-17
    [InlineData(2026, 2, 17, "正月初一")]
    // 2025 春节：正月初一 = 2025-01-29
    [InlineData(2025, 1, 29, "正月初一")]
    // 2024 春节：正月初一 = 2024-02-10
    [InlineData(2024, 2, 10, "正月初一")]
    public void LunarText_SpringFestival_IsFirstDayOfFirstMonth(int y, int m, int d, string expected)
        => Assert.Equal(expected, GlanceCalendar.LunarText(new DateOnly(y, m, d)));

    [Theory]
    [InlineData(2026, 2, 17, "glance.festival.lunarNewYear")]
    [InlineData(2025, 1, 29, "glance.festival.lunarNewYear")]
    [InlineData(2026, 10, 1, "glance.festival.nationalDay")]
    [InlineData(2026, 1, 1, "glance.festival.newYear")]
    [InlineData(2026, 12, 25, "glance.festival.christmas")]
    public void Festival_KnownDates(int y, int m, int d, string expectedKey)
    {
        Locale.TrySet(AppLanguage.Chinese);
        Assert.Equal(expectedKey, GlanceCalendar.FestivalMessage(new DateOnly(y, m, d))?.Key);
    }

    /// <summary>同一颗概念在三档清单里各落在哪一天：<b>名字一样不代表日期一样</b>（儿童节＝中国 6/1、日本 5/5），
    /// 而"另一档念什么"由表里那一行负责——这里钉的是"排在哪天"。</summary>
    [Theory]
    [InlineData(AppLanguage.Chinese, 2026, 6, 1, "glance.festival.childrensDay")]
    [InlineData(AppLanguage.Japanese, 2026, 5, 5, "glance.festival.childrensDay")]
    [InlineData(AppLanguage.Chinese, 2026, 8, 19, "glance.festival.qixi")]   // 农历七月初七
    [InlineData(AppLanguage.Japanese, 2026, 7, 7, "glance.festival.qixi")]    // 公历七月七日
    [InlineData(AppLanguage.English, 2026, 9, 7, "glance.festival.labourDay")]  // 九月第一个周一
    [InlineData(AppLanguage.Chinese, 2026, 5, 1, "glance.festival.labourDay")]  // 五一
    public void SameConceptLandsOnEachCulturesOwnDay(AppLanguage language, int y, int m, int d, string expectedKey)
    {
        Locale.TrySet(language);
        Assert.Equal(expectedKey, GlanceCalendar.FestivalMessage(new DateOnly(y, m, d))?.Key);
    }

    /// <summary>"第几个星期几"与"最后一个星期几"那两类：钉的是<b>某一年的真日历</b>＋该格形状自证，
    /// ⛔ 在测试里再实现一遍规则（那样实现与判据会一起算错）。</summary>
    [Theory]
    [InlineData(AppLanguage.English, 2026, 1, 19, "glance.festival.mlkDay", DayOfWeek.Monday, 3)]
    [InlineData(AppLanguage.English, 2026, 2, 16, "glance.festival.presidentsDay", DayOfWeek.Monday, 3)]
    [InlineData(AppLanguage.English, 2026, 5, 25, "glance.festival.memorialDay", DayOfWeek.Monday, 0)]  // 0＝最后一个
    [InlineData(AppLanguage.English, 2026, 5, 10, "glance.festival.mothersDay", DayOfWeek.Sunday, 2)]
    [InlineData(AppLanguage.English, 2026, 11, 26, "glance.festival.thanksgiving", DayOfWeek.Thursday, 4)]
    [InlineData(AppLanguage.Japanese, 2026, 1, 12, "glance.festival.comingOfAgeDay", DayOfWeek.Monday, 2)]
    [InlineData(AppLanguage.Japanese, 2026, 7, 20, "glance.festival.marineDay", DayOfWeek.Monday, 3)]
    [InlineData(AppLanguage.Japanese, 2026, 9, 21, "glance.festival.respectForAgedDay", DayOfWeek.Monday, 3)]
    public void MovableHolidays_HitTheAnchorAndItsOwnShapeOnly(
        AppLanguage language, int y, int m, int d, string expectedKey, DayOfWeek weekday, int occurrence)
    {
        var date = new DateOnly(y, m, d);
        // 用例自己的形状先自证（锚点写错就该红在这里，而不是被读成"实现错了"）
        Assert.Equal(weekday, date.DayOfWeek);
        Assert.Equal(m, date.Month);
        if (occurrence > 0) Assert.Equal(occurrence, (date.Day - 1) / 7 + 1);
        else Assert.True(date.Day > DateTime.DaysInMonth(y, m) - 7, "这一格钉的是最后一个，日期必须在最后七天里");

        Locale.TrySet(language);
        Assert.Equal(expectedKey, GlanceCalendar.FestivalMessage(date)?.Key);

        // 同一个月里不许有第二格也念这颗键（"第 3 个周一"写成"每个周一"就是这一格抓的）
        var hits = 0;
        for (var day = 1; day <= DateTime.DaysInMonth(y, m); day++)
            if (GlanceCalendar.FestivalMessage(new DateOnly(y, m, day))?.Key == expectedKey) hits++;
        Assert.Equal(1, hits);
    }

    /// <summary>2020／2021 东京奥运特例：海の日与スポーツの日随开闭幕日挪进 7 月（国立天文台历要项／内阁府）；
    /// 这两天不再按常规「第几个周一」落位，也⛔ 在原星期位置重复再报一次。</summary>
    [Theory]
    [InlineData(2020, 7, 23, "glance.festival.marineDay")]
    [InlineData(2020, 7, 24, "glance.festival.sportsDay")]
    [InlineData(2021, 7, 22, "glance.festival.marineDay")]
    [InlineData(2021, 7, 23, "glance.festival.sportsDay")]
    public void JapanOlympicYears_MoveMarineAndSportsDayIntoJuly(int y, int m, int d, string expectedKey)
    {
        Locale.TrySet(AppLanguage.Japanese);
        Assert.Equal(expectedKey, GlanceCalendar.FestivalMessage(new DateOnly(y, m, d))?.Key);
    }

    [Fact]
    public void JapanOlympicYears_DoNotAlsoFireOnTheRegularWeekdays()
    {
        Locale.TrySet(AppLanguage.Japanese);
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2020, 7, 20)));    // 7 月第三周一
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2020, 10, 12)));  // 10 月第二周一
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2021, 7, 19)));
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2021, 10, 11)));
    }

    [Fact]
    public void Festival_Qingming_IsInApril()
    {
        Locale.TrySet(AppLanguage.Chinese);
        // 清明按寿星公式浮动在 4/4~4/6，只能落在 4 月且必须是该年算出的那一天。
        for (var year = 2024; year <= 2030; year++)
        {
            var hit = -1;
            for (var day = 1; day <= 30; day++)
            {
                if (GlanceCalendar.FestivalMessage(new DateOnly(year, 4, day))?.Key == "glance.festival.qingming") hit = day;
            }
            Assert.InRange(hit, 4, 6);
        }
    }

    /// <summary>日本那两颗<b>日期不固定</b>的国民の祝日（春分／秋分）：钉的是国立天文台那张年表的原文，
    /// ⛔ 在测试里再算一遍天文公式（那正是账本 P-189 说的"拿不到第二处读数"的处境）。
    /// 每格还自证"同月只许一格念这颗键"——把浮动日号写成整月都算，就红在这一句。</summary>
    [Theory]
    [InlineData(2020, 3, 20)]
    [InlineData(2022, 3, 21)]   // ← 公式在这一格读成 20，年表（与真历）是 21
    [InlineData(2024, 9, 22)]
    [InlineData(2026, 3, 20)]
    [InlineData(2026, 9, 23)]
    [InlineData(2027, 3, 21)]
    [InlineData(2041, 9, 23)]   // ← 公式在这一格读成 22
    [InlineData(2050, 9, 23)]
    public void JapanEquinox_LandsOnTheOfficialTableRow(int year, int month, int day)
    {
        Assert.True(GlanceCalendar.TryJapanEquinoxDay(year, month, out var got),
            $"{year} 年 {month} 月不在年表里＝这颗年表被改短了");
        Assert.Equal(day, got);

        var key = month == 3 ? "glance.festival.springEquinoxDay" : "glance.festival.autumnEquinoxDay";
        Locale.TrySet(AppLanguage.Japanese);
        Assert.Equal(key, GlanceCalendar.FestivalMessage(new DateOnly(year, month, day))?.Key);

        var hits = 0;
        for (var d = 1; d <= DateTime.DaysInMonth(year, month); d++)
            if (GlanceCalendar.FestivalMessage(new DateOnly(year, month, d))?.Key == key) hits++;
        Assert.Equal(1, hits);
    }

    /// <summary>年表覆盖不到的年份＝<b>那一行不出</b>。这是 P-189 的"寧缺毋滥"那一半：
    /// ⛔ 拿公式外推到年表之外去说一颗浮动祝日（错了就是屏幕上"距秋分还差一天"的假话）。</summary>
    [Fact]
    public void JapanEquinox_OutsideTheTable_ShowsNothingRatherThanAGuess()
    {
        Locale.TrySet(AppLanguage.Japanese);
        Assert.False(GlanceCalendar.TryJapanEquinoxDay(2019, 3, out _));
        Assert.False(GlanceCalendar.TryJapanEquinoxDay(2051, 9, out _));
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2019, 3, 20)));
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2051, 9, 22)));
        Assert.NotNull(GlanceCalendar.FestivalMessage(new DateOnly(2020, 3, 20)));   // 边界内那一格要出
    }

    /// <summary><b>第二处读数</b>那一格：寿星公式与年表 2020～2050 逐年逐颗对一遍，并把"公式错的正好这两颗"
    /// 钉死。它⛔ 证明年表是对的（年表的出处是天文台），它证明的是<b>这颗年表有第二处可对</b>、
    /// 以及"为什么⛔ 用公式上屏"。有人换常数或改年表，这一格当场红。</summary>
    [Fact]
    public void JapanEquinox_FormulaDisagreesWithTheTableOnExactlyThoseTwoRows()
    {
        var diff = new System.Collections.Generic.List<string>();
        for (var year = 2020; year <= 2050; year++)
        {
            if (Shouxing(year, 20.646) != TableDay(year, 3)) diff.Add(year + " 春分");
            if (Shouxing(year, 23.042) != TableDay(year, 9)) diff.Add(year + " 秋分");
        }
        Assert.Equal(new[] { "2022 春分", "2041 秋分" }, diff);
    }

    private static int Shouxing(int year, double centuryConstant)
    {
        var shortYear = year % 100;
        return (int)Math.Floor(shortYear * 0.2422 + centuryConstant) - shortYear / 4;
    }

    private static int TableDay(int year, int month)
    {
        Assert.True(GlanceCalendar.TryJapanEquinoxDay(year, month, out var day), $"{year} 年 {month} 月缺行＝年表断档");
        return day;
    }

    /// <summary>
    /// 節分（立春前一日，片161・P-189）：钉的是国立天文台暦要項各年「節分」行的原文——
    /// 官方年页只覆盖 2020～2027（暦要項每年 2 月只公布翌年），表外＝不出，⛔ 在测试里拿公式再算一遍
    /// （寿星公式的立春系数连 2020・2024 都读错，这正是这一颗此前一直⛔ 排的原因）。
    /// </summary>
    [Theory]
    [InlineData(2020, 2, 3)]
    [InlineData(2021, 2, 2)]   // 124 年ぶりの 2 月 2 日（官方 topics「節分の日が動き出す」钉的同一年）
    [InlineData(2022, 2, 3)]
    [InlineData(2024, 2, 3)]
    [InlineData(2025, 2, 2)]
    [InlineData(2026, 2, 3)]
    [InlineData(2027, 2, 3)]
    public void Setsubun_LandsOnTheOfficialTableRow(int year, int month, int day)
    {
        Assert.True(GlanceCalendar.TryJapanSetsubunDay(year, out var got),
            $"{year} 年不在年表里＝这颗年表被改短了");
        Assert.Equal(day, got);

        Locale.TrySet(AppLanguage.Japanese);
        Assert.Equal("glance.festival.setsubun", GlanceCalendar.FestivalMessage(new DateOnly(year, month, day))?.Key);

        var hits = 0;
        for (var d = 1; d <= DateTime.DaysInMonth(year, month); d++)
            if (GlanceCalendar.FestivalMessage(new DateOnly(year, month, d))?.Key == "glance.festival.setsubun") hits++;
        Assert.Equal(1, hits);
    }

    /// <summary>官方年页覆盖不到的年份（2028 起）＝<b>那一行不出</b>：与春分／秋分同一条「寧缺毋滥」——
    /// 節分那句「2 月 3 日」的定见在 2021・2025 那两年本来就是错的，表外再拿公式外推只会更假。</summary>
    [Fact]
    public void Setsubun_OutsideTheTable_ShowsNothingRatherThanAGuess()
    {
        Locale.TrySet(AppLanguage.Japanese);
        Assert.False(GlanceCalendar.TryJapanSetsubunDay(2019, out _));
        Assert.False(GlanceCalendar.TryJapanSetsubunDay(2028, out _));
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2028, 2, 3)));
        Assert.NotNull(GlanceCalendar.FestivalMessage(new DateOnly(2027, 2, 3)));   // 边界内那一格要出
    }

    /// <summary>
    /// <b>第二处读数</b>那一格（P-189 的口径：两处读数一起对才允许上屏）：節分表的第二处读数＝
    /// 同一批官方年页里的「立春」行，经官方规则「立春が定まれば節分もその前日として定まる」
    /// （暦計算室 topics「節分の日が動き出す」）逐年互证——有人改短或改错節分年表，这一格当场红。
    /// </summary>
    [Fact]
    public void Setsubun_RowIsAlwaysTheDayBeforeTheOfficialRisshun()
    {
        var risshun = new System.Collections.Generic.Dictionary<int, int>
        {
            [2020] = 4, [2021] = 3, [2022] = 4, [2023] = 4,
            [2024] = 4, [2025] = 3, [2026] = 4, [2027] = 4,
        };
        foreach (var row in risshun)
        {
            Assert.True(GlanceCalendar.TryJapanSetsubunDay(row.Key, out var setsubunDay),
                row.Key + " 年缺行＝節分年表断档");
            Assert.Equal(row.Value - 1, setsubunDay);
        }
    }

    [Fact]
    public void Festival_OrdinaryDay_IsNull()
    {
        Locale.TrySet(AppLanguage.Chinese);
        // 2026-03-10（农历正月廿二）：既非农历节日、也非公历节日、更不在清明所在的 4 月。
        // 注意别挑 3/3——那天是正月十五元宵节。
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2026, 3, 10)));
    }

    /// <summary>英文档里挑一天三档都⛔ 节日的（2026-03-17：美国那档没有这一项，中国那档也没有）——
    /// "换档就读到东西了"这种假命中要能被读出来（月历上的圆点就是这个判据的屏幕形状）。</summary>
    [Fact]
    public void EnglishList_DoesNotCarryTheChineseOnlyFestivals()
    {
        Locale.TrySet(AppLanguage.English);
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2026, 10, 1)));   // 中国国庆节⛔ 是美国的
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2026, 3, 17)));
        Assert.Equal("glance.festival.newYear", GlanceCalendar.FestivalMessage(new DateOnly(2026, 1, 1))?.Key);
    }

    [Fact]
    public void NextFestival_ReturnsNonPastAndMatchingDay()
    {
        Locale.TrySet(AppLanguage.Chinese);
        var from = new DateOnly(2026, 3, 3);
        var next = GlanceCalendar.NextFestival(from);

        Assert.NotNull(next);
        Assert.True(next!.Days >= 0, "倒计时不能为负");
        Assert.Equal(next.Days, next.Date.DayNumber - from.DayNumber);
        Assert.Equal(next.Name.Key, GlanceCalendar.FestivalMessage(next.Date)?.Key);
    }

    [Fact]
    public void NextFestival_OnFestivalDay_IsSameDay()
    {
        Locale.TrySet(AppLanguage.Chinese);
        var newYear = new DateOnly(2026, 1, 1);
        var next = GlanceCalendar.NextFestival(newYear);

        Assert.NotNull(next);
        Assert.Equal(0, next!.Days);
        Assert.Equal("glance.festival.newYear", next.Name.Key);
    }

    [Fact]
    public void LunarText_OutOfCalendarRange_ReturnsEmpty()
    {
        Locale.TrySet(AppLanguage.Chinese);
        // ChineseLunisolarCalendar 只覆盖约 1901~2100，越界必须静默兜底而不是抛异常
        Assert.Equal(string.Empty, GlanceCalendar.LunarText(new DateOnly(1800, 1, 1)));
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(1800, 1, 1)));
    }

    /// <summary>
    /// 批次 SF 之前这里钉的是 <c>GlanceCalendar.WeekdayText</c>——那颗<b>没有任何读者</b>（界面走的是
    /// <c>GlanceWidget</c> 自己的全称表），是一张没人看的抄本，已删。星期名的逐字覆盖面搬去
    /// <see cref="DateTimeTextTests"/>（判据七格全称+七格短名）与 <see cref="WeekdayNameTests"/>（三个真读者）。
    /// </summary>
    [Fact]
    public void GlanceCalendarHoldsNoWeekdayTableAnymore()
    {
        var code = FormatScanner.Scan(SourceGate.ReadRepoFile("src/StarMark.Core/Widgets/GlanceCalendar.cs")).Code;
        Assert.DoesNotContain("WeekdayText", code, StringComparison.Ordinal);
    }

    /// <summary>
    /// 回归 AT：本类契约「所有入口绝不把异常冒到 UI 线程」。NextFestival 的 AddDays(i) 在 from
    /// 逼近 DateOnly.MaxValue 时抛 ArgumentOutOfRangeException（旧实现未钳窗口）。修后须返回 null 而非抛。
    /// </summary>
    [Fact]
    public void NextFestival_NearDateOnlyMaxValue_ReturnsNullNotThrow()
    {
        Assert.Null(GlanceCalendar.NextFestival(DateOnly.MaxValue));
        Assert.Null(GlanceCalendar.NextFestival(new DateOnly(9999, 12, 30), 5));
    }

    /// <summary>
    /// 契约护栏（DC）：除夕按「次日即正月初一」反推，刻意<b>不</b>硬编码「腊月三十」——
    /// 因农历十二月有 29 天（无年三十）与 30 天两种，硬编码会在 29 天年份<b>静默漏掉除夕</b>。
    /// 该分支此前无测（<see cref="Festival_KnownDates"/> 仅覆盖春节/公历节日）。以本文件已钉死的三个春节
    /// （正月初一）锚点日各减一天即除夕，跨年验证反推恒命中，且再前一天不得是除夕（排除把窗口算宽）；
    /// 春节锚点自洽复核。⚠ 除夕这一颗<b>只存在于中文档</b>（那档才排了农历规则），所以整颗 Theory 钉死语言。
    /// </summary>
    [Theory]
    [InlineData(2026, 2, 17)] // 正月初一 → 除夕 02-16
    [InlineData(2025, 1, 29)] // 正月初一 → 除夕 01-28
    [InlineData(2024, 2, 10)] // 正月初一 → 除夕 02-09
    public void Festival_Chuxi_IsDerivedFromDayBeforeSpringFestival(int y, int m, int d)
    {
        Locale.TrySet(AppLanguage.Chinese);
        var springFestival = new DateOnly(y, m, d);
        var chuxi = springFestival.AddDays(-1);

        Assert.Equal("glance.festival.chuxi", GlanceCalendar.FestivalMessage(chuxi)?.Key);     // 次日即正月初一 → 命中
        Assert.NotEqual("glance.festival.chuxi", GlanceCalendar.FestivalMessage(chuxi.AddDays(-1))?.Key);
        Assert.Equal("glance.festival.lunarNewYear", GlanceCalendar.FestivalMessage(springFestival)?.Key);
    }

    /// <summary>
    /// 批次 DH：承 DB→DG 透镜（审到<b>分支进入 + 输出值</b>粒度）。本类文件头注释白纸黑字称
    /// 「闰月处理容易差一位，故用若干已知阳历↔农历锚点日钉死，防止算法回归」——但当时的全部锚点
    /// <b>都在任何闰月之前</b>，于是 <c>GetChineseDate</c> 的闰月判据 <c>isLeap</c> 与「闰月当月及其后月份号
    /// <c>-1</c>」的调整、以及 <c>LunarText</c> 的「闰」前缀此前<b>从未被任何用例进入</b>。
    /// 回归面正是注释担心的那一类且<b>静默</b>：把 <c>calendarMonth &gt;= leapMonth</c> 误写成 <c>&gt;</c>
    /// （闰月当月漏 <c>-1</c>）就会把闰二月初一画成「闰三月」；整个 <c>-1</c> 调整被删则闰月之后
    /// <b>每个月份号整体 +1</b>、农历文本逐月错位——现有测全绿无感。
    /// 用经 .NET <c>ChineseLunisolarCalendar</c> 与权威历法事实核对的<b>两个不同闰月年</b>（2023 闰二月 lm=3 /
    /// 2025 闰六月 lm=7）钉死三段语义：闰月前（cm&lt;lm 不调整）、闰月当月（cm==lm 触发 isLeap + <c>-1</c>）、
    /// 闰月次月（cm&gt;lm 仍 <c>-1</c>）；取不同 lm 值证明该调整不依赖闰月的具体位置。真值经一次性探针实测、非手算。
    /// </summary>
    [Theory]
    [InlineData(2023, 3, 21, "二月三十")]    // cm=2 < lm=3：闰月前，月号不调整
    [InlineData(2023, 3, 22, "闰二月初一")]  // cm=3 == lm：isLeap=true 且 3-1=2 →「闰二月」
    [InlineData(2023, 4, 19, "闰二月廿九")]  // 闰月末（day=29→「廿九」，同时校验闰月内的日名派生）
    [InlineData(2023, 4, 20, "三月初一")]    // cm=4 > lm=3：4-1=3 → 次月正确续号
    [InlineData(2025, 7, 24, "六月三十")]    // cm=6 < lm=7：另一闰月位置前，不调整
    [InlineData(2025, 7, 25, "闰六月初一")]  // cm=7 == lm：isLeap + 7-1=6 →「闰六月」
    [InlineData(2025, 8, 23, "七月初一")]    // cm=8 > lm=7：8-1=7 → 次月正确续号
    public void LunarText_LeapMonth_RenderingAndMonthNumbering(int y, int m, int d, string expected)
        => Assert.Equal(expected, GlanceCalendar.LunarText(new DateOnly(y, m, d)));

    /// <summary>
    /// 农历节日一律要求<b>非闰月</b>（批次 DH 的另一段语义，WI-56 起它是一条规则的形状）：
    /// 2025 闰六月初一⛔ 是端午、也⛔ 是任何别的农历节日——闰月那一格必须读成"没节日"。
    /// </summary>
    [Fact]
    public void LeapMonth_NeverCountsAsALunarFestival()
    {
        Locale.TrySet(AppLanguage.Chinese);
        Assert.Equal("glance.festival.duanwu", GlanceCalendar.FestivalMessage(new DateOnly(2025, 5, 31))?.Key); // 五月初一
        Assert.Null(GlanceCalendar.FestivalMessage(new DateOnly(2025, 6, 29)));                                  // 閏六月初一（同日号、闰月）
    }

    /// <summary>
    /// 批次 EK（潜在缺陷修复 + 回归）：本类契约「越界日期一律兜底、绝不冒异常」——测试
    /// <see cref="LunarText_OutOfCalendarRange_ReturnsEmpty"/> 已断言 <c>Festival(1800-01-01)==null</c>。
    /// 旧实现把清明判定放在 <c>GetChineseDate</c> <b>之前</b>：清明是纯公历寿星公式、不读农历、不抛越界异常，
    /// 于是「范围外(约 1901~2100)又恰撞清明公式那天」的 4 月日期会漏过越界闸门、错误返回那颗键。
    /// 反证：范围内清明照旧命中，闸门未矫枉过正。
    /// ⚠ 批次 WI-56 把这条闸门写成<b>分档</b>的：只有排了农历规则的中文档越界一律 null（就是这一颗），
    /// 英／日两档没有农历规则，也就没有那把闸门（同一颗⛔ 在两档里被读成两种结果）。
    /// </summary>
    [Fact]
    public void Festival_QingmingFormulaDateOutsideCalendarRange_IsNullLikeOtherFestivals()
    {
        Locale.TrySet(AppLanguage.Chinese);
        foreach (var year in new[] { 1800, 2200 })   // 1800 低于范围下界、2200 高于上界
        {
            for (var day = 1; day <= 30; day++)
            {
                var d = new DateOnly(year, 4, day);
                Assert.Equal(string.Empty, GlanceCalendar.LunarText(d));                     // 越界：农历文本空（既有契约）
                Assert.Null(GlanceCalendar.FestivalMessage(d));                              // 越界：节日须一律 null（清明不再漏网）
            }
        }
        Assert.Equal("glance.festival.qingming", GlanceCalendar.FestivalMessage(new DateOnly(2026, 4, 5))?.Key);
    }

    /// <summary>
    /// 三档清单都不许是空的（0 颗＝那一档的节日行与月历圆点会静默消失，界面上"看不出漏了什么"）。
    /// 颗数只当下读数、⛔ 当判据——判据是"非空"，写死的数字改一次就要修一次。
    /// </summary>
    [Theory]
    [InlineData(AppLanguage.Chinese)]
    [InlineData(AppLanguage.English)]
    [InlineData(AppLanguage.Japanese)]
    public void EveryLanguageListIsNonEmpty(AppLanguage language)
        => Assert.True(GlanceCalendar.FestivalRuleCount(language) > 0, $"{language} 那一档一颗节日都没排");
}
