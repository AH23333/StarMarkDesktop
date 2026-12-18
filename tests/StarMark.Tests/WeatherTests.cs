#nullable enable
using System.Globalization;
using System.Net;
using StarMark.Core.Widgets;
using StarMark.Integrations.Weather;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 天气组件的可测部分：WMO 码映射（纯逻辑）与 Open-Meteo 的 URL 构造（拼串，不发请求）。
/// 真正的网络请求不进单测——离线/限流时测试不该红。
/// </summary>
public class WeatherTests
{
    // ── WMO 天气码映射 ──

    /// <summary>
    /// 批次 WI-53（P-182a）：那颗词厂从此交<b>键</b>而⛔ 词。
    /// <para>期望那一侧⛔ 抄表里的中文（那等于把"措辞"当判据，改一个字就得回来改测试；规则 #130）——
    /// 这里钉的是<b>码→键</b>的归属，词本身由"每颗被问的键都在表里"那颗通用尺与三列闸门管。</para>
    /// <para>同词共用一颗键（53 与 61 都说"小雨"）⇒ 两码给同一颗键是<b>对的</b>，⛔ 为每个码各开一颗。</para>
    /// </summary>
    [Theory]
    [InlineData(0, "weather.desc.clear")]
    [InlineData(2, "weather.desc.cloudy")]
    [InlineData(3, "weather.desc.overcast")]
    [InlineData(45, "weather.desc.fog")]
    [InlineData(63, "weather.desc.moderateRain")]
    [InlineData(53, "weather.desc.lightRain")]      // 毛毛雨档的"小雨"与雨档的"小雨"同一颗键
    [InlineData(61, "weather.desc.lightRain")]
    [InlineData(75, "weather.desc.heavySnow")]
    [InlineData(95, "weather.desc.thunderstorm")]
    [InlineData(99, "weather.desc.thunderstormHeavyHail")]
    public void DescribeMessage_KnownCodes_ReturnTheKeyOfThatWord(int code, string expectedKey)
        => Assert.Equal(expectedKey, WeatherCode.DescribeMessage(code).Key);

    [Fact]
    public void DescribeMessage_UnknownCode_FallsBackToUnknown()
        => Assert.Equal("weather.desc.unknown", WeatherCode.DescribeMessage(12345).Key);

    [Fact]
    public void Glyph_DistinguishesDayAndNightForClearSky()
    {
        // 晴天的日/夜图标必须不同（太阳 vs 月亮），否则夜里显示太阳很出戏
        Assert.Equal("\uE706", WeatherCode.Glyph(0, isDay: true));
        Assert.Equal("\uE708", WeatherCode.Glyph(0, isDay: false));
    }

    /// <summary>
    /// 批次 DG：承 DB→DF 透镜（审到**分支进入 + 输出值**粒度，非"有没有同名测试"）。作者为「夜里不得显示太阳」
    /// 这一行为契约**专门写了** <see cref="Glyph_DistinguishesDayAndNightForClearSky"/>，却只钉了 Glyph 的 0 号臂。
    /// 同一 `isDay ?` 三元模式在 Glyph 的 晴间多云(1)、多云(2) 两臂，以及 **Emoji 的 0/1/2 全部三臂**的日/夜两支
    /// ——此前**从未被任何用例进入或校验**。回归面真实：若把 <c>2 =&gt; isDay ? "\uE9D2" : "\uE708"</c> 手误改成
    /// <c>2 =&gt; "\uE9D2"</c>（漏夜支）或删某条独立臂，夜间多云/晴间多云会画成云或太阳而非月亮，现有测全绿无感。
    /// 这与 Describe 的纯字面码→串表不同（补全=测数据表值·注水，DF 已申明），本批扫的是**日/夜二选一的布尔分支**，
    /// 且刻意沿用作者既有测试确立的同一契约口径、只把覆盖面从 1 个码补齐到全部有日/夜之分的码。
    /// </summary>
    [Theory]
    [InlineData(1, true, "\uE706")]   // 晴间多云·日=太阳
    [InlineData(1, false, "\uE708")]  // 晴间多云·夜=月亮（独立于 0 号臂，可被单独改坏）
    [InlineData(2, true, "\uE9D2")]   // 多云·日=云
    [InlineData(2, false, "\uE708")]  // 多云·夜=月亮（不得沿用日支画成云）
    public void Glyph_DayNightTernary_NonClearCodes_MatchContract(int code, bool isDay, string expected)
        => Assert.Equal(expected, WeatherCode.Glyph(code, isDay));

    /// <summary>
    /// Emoji 的日/夜三元此前零测（<see cref="Emoji_NeverEmptyForKnownCodes"/> 只断非空、不含 isDay 维度）。
    /// 夜支恒为月亮 U+1F319、且日≠夜——用「夜=月亮 + 日夜相异」钉住选择逻辑本身，避开 ☀️/⛅ 变体选择符的字节脆弱。
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Emoji_CodesWithDayNightTernary_AreMoonAtNightAndDifferFromDay(int code)
    {
        Assert.Equal("\U0001F319", WeatherCode.Emoji(code, isDay: false));
        Assert.NotEqual(WeatherCode.Emoji(code, isDay: true), WeatherCode.Emoji(code, isDay: false));
    }

    [Theory]
    [InlineData(0, WeatherCode.Condition.Clear)]
    [InlineData(3, WeatherCode.Condition.Cloudy)]
    [InlineData(45, WeatherCode.Condition.Fog)]
    [InlineData(53, WeatherCode.Condition.Drizzle)]
    [InlineData(63, WeatherCode.Condition.Rain)]
    [InlineData(75, WeatherCode.Condition.Snow)]
    [InlineData(95, WeatherCode.Condition.Thunderstorm)]
    [InlineData(-1, WeatherCode.Condition.Unknown)]
    public void Classify_MapsToCondition(int code, WeatherCode.Condition expected)
        => Assert.Equal(expected, WeatherCode.Classify(code));

    [Fact]
    public void IsPrecipitation_ExcludesFogAndClear()
    {
        Assert.False(WeatherCode.IsPrecipitation(0));    // 晴
        Assert.False(WeatherCode.IsPrecipitation(45));   // 雾不算降水
        Assert.True(WeatherCode.IsPrecipitation(63));    // 雨
        Assert.True(WeatherCode.IsPrecipitation(75));    // 雪
        Assert.True(WeatherCode.IsPrecipitation(95));    // 雷
    }

    /// <summary>
    /// 批次 DF：承 DB→DE 透镜（审到**分支逻辑**粒度、非"有没有同名测试"）。`Classify` 的两条
    /// 「range 析取」臂——Rain 的 <c>&gt;=80 and &lt;=82</c>、Snow 的 <c>or 85 or 86</c>——此前**零测**：
    /// 既有 Classify/IsPrecipitation 用例只命中 61-67 与 71-77 前半，析取后半从未走到。阵雨/强阵雨/暴雨
    /// (80-82)、阵雪/强阵雪(85-86) 是 Open-Meteo 常返的真实 WMO 码；若把 <c>A and B or C and D</c> 的
    /// 优先级写错或漏臂，这些码静默落到 Unknown、<c>IsPrecipitation</c> 误判「非降水」→组件漏报降水。
    /// 这与 Describe 的纯字面码→串表不同（补全 27 臂=测数据表值·注水），本测钉的是**布尔范围逻辑与派生谓词**。
    /// </summary>
    [Theory]
    [InlineData(80, WeatherCode.Condition.Rain)]
    [InlineData(81, WeatherCode.Condition.Rain)]
    [InlineData(82, WeatherCode.Condition.Rain)]
    [InlineData(85, WeatherCode.Condition.Snow)]
    [InlineData(86, WeatherCode.Condition.Snow)]
    public void Classify_RangeDisjunctArms_MapToRainAndSnow(int code, WeatherCode.Condition expected)
        => Assert.Equal(expected, WeatherCode.Classify(code));

    [Theory]
    [InlineData(80)]   // 阵雨
    [InlineData(82)]   // 暴雨
    [InlineData(85)]   // 阵雪
    [InlineData(86)]   // 强阵雪
    public void IsPrecipitation_ShowerAndSnowShowerCodes_ArePrecipitation(int code)
        => Assert.True(WeatherCode.IsPrecipitation(code));

    [Fact]
    public void Emoji_NeverEmptyForKnownCodes()
    {
        foreach (var code in new[] { 0, 1, 2, 3, 45, 48, 51, 61, 71, 80, 95, 99 })
        {
            Assert.False(string.IsNullOrEmpty(WeatherCode.Emoji(code)));
        }
    }

    /// <summary>
    /// 回归 AT：表外 WMO 码（Describe/Classify 判为「未知」/Unknown）的 Glyph/Emoji 绝不能回落成太阳，
    /// 否则组件头部会画成自相矛盾的「☀️ 未知」。旧实现的 _ 兜底分支给了 ☀️/U+E706（晴），
    /// 与 Unknown 哨兵的 ❓/U+E9CB 不一致。修后表外码与 Unknown 同处理。
    /// </summary>
    [Fact]
    public void GlyphAndEmoji_OffTableCode_MatchUnknownNotSun()
    {
        Assert.Equal(WeatherCode.Glyph(WeatherCode.Unknown), WeatherCode.Glyph(4));       // 表外码 4
        Assert.Equal(WeatherCode.Emoji(WeatherCode.Unknown), WeatherCode.Emoji(12345));   // 任意越界码
        Assert.Equal("❓", WeatherCode.Emoji(4));
        Assert.Equal("❓", WeatherCode.Emoji(7));                    // 非 WMO 值：不得是雨/太阳
        Assert.Equal("\uE9CB", WeatherCode.Glyph(4, isDay: true));   // 中性字形而非太阳 U+E706
    }

    // ── Open-Meteo URL 构造 ──

    [Fact]
    public void BuildGeocodingUrl_EscapesCityName()
    {
        var url = OpenMeteoClient.BuildGeocodingUrl("北京 朝阳", 8, "zh");
        Assert.StartsWith("https://geocoding-api.open-meteo.com/v1/search?", url);
        Assert.Contains("name=%E5%8C%97%E4%BA%AC", url);   // 中文必须被转义
        Assert.Contains("count=8", url);
        Assert.Contains("language=zh", url);
        Assert.Contains("format=json", url);
    }

    /// <summary>
    /// 安全回归：城市名由用户输入（搜索框键入），构造查询串时必须整体百分号编码，
    /// 让塞在名字里的 '&amp;' / '=' 无法逃逸成第二个查询参数——否则用户可用 "北京&amp;count=99999"
    /// 覆盖调用方设定的 count（参数注入/越权拉取）。钉死这条转义契约防回归。
    /// </summary>
    [Fact]
    public void BuildGeocodingUrl_CityNameCannotInjectExtraQueryParams()
    {
        var url = OpenMeteoClient.BuildGeocodingUrl("北京&count=99999", 8, "zh");
        // '&'(→%26) 与 '='(→%3D) 必须被编码，注入串不得以字面量出现
        Assert.DoesNotContain("&count=99999", url);
        Assert.Contains("name=%E5%8C%97%E4%BA%AC%26count%3D99999", url);
        // 整串中 count= 只应出现一次（调用方传的 8），证明注入未生出新参数
        Assert.Equal(1, url.Split("count=", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public void BuildForecastUrl_RequestsCurrentAndDailyFields()
    {
        var url = OpenMeteoClient.BuildForecastUrl(39.9042, 116.4074, 4);
        Assert.StartsWith("https://api.open-meteo.com/v1/forecast?", url);
        Assert.Contains("latitude=39.9042", url);
        Assert.Contains("longitude=116.4074", url);
        Assert.Contains("current=temperature_2m", url);
        Assert.Contains("weather_code", url);
        Assert.Contains("timezone=auto", url);
        Assert.Contains("forecast_days=4", url);
    }

    /// <summary>
    /// 区域文化坑：在德语/法语等区域下 double.ToString() 会把小数点写成逗号（39,9042），
    /// 拼进 URL 就变成 latitude=39,9042 —— 服务端解析失败。必须用 InvariantCulture。
    /// 这里临时切到 de-DE 验证拼出来的仍是点号。
    /// </summary>
    [Fact]
    public void BuildForecastUrl_UsesInvariantCultureUnderCommaDecimalLocale()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var url = OpenMeteoClient.BuildForecastUrl(39.9042, 116.4074, 4);
            Assert.Contains("latitude=39.9042", url);
            Assert.DoesNotContain("latitude=39,9042", url);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    // ── 城市展示名 ──

    [Fact]
    public void CityDisplay_AppendsAdmin1OnlyWhenDifferent()
    {
        var same = new WeatherCity { Name = "北京", Admin1 = "北京" };
        Assert.Equal("北京", same.Display);

        var diff = new WeatherCity { Name = "朝阳", Admin1 = "辽宁" };
        Assert.Equal("朝阳 · 辽宁", diff.Display);

        var bare = new WeatherCity { Name = "上海" };
        Assert.Equal("上海", bare.Display);
    }

    // ── 温度/风速单位 ──

    [Fact]
    public void BuildForecastUrl_AlsoRequestsHourlyFields()
    {
        // 逐时=预报 today hourly：有了它"今日逐时"视图才有数据可用
        var url = OpenMeteoClient.BuildForecastUrl(39.9042, 116.4074, 4);
        Assert.Contains("hourly=", url);
        Assert.Contains("temperature_2m", url);
    }

    [Fact]
    public void ToFahrenheit_UsesStandardConversion()
    {
        Assert.Equal(32, WeatherUnits.ToFahrenheit(0));
        Assert.Equal(212, WeatherUnits.ToFahrenheit(100));
        Assert.Equal(73.4, Math.Round(WeatherUnits.ToFahrenheit(23), 1));
    }

    [Theory]
    [InlineData(23, WeatherUnit.Celsius, "23°")]
    [InlineData(23, WeatherUnit.Fahrenheit, "73°")]
    [InlineData(0, WeatherUnit.Fahrenheit, "32°")]
    public void TemperatureText_AppliesSelectedUnit(double celsius, WeatherUnit unit, string expected)
        => Assert.Equal(expected, WeatherUnits.TemperatureText(celsius, unit));

    [Fact]
    public void WindText_UsesMphUnderFahrenheit()
    {
        // 华氏=整套英制；只换温度不换风速会变成"73° + 12 km/h"这种混搭
        Assert.Equal("12 km/h", WeatherUnits.WindText(12, WeatherUnit.Celsius));
        Assert.Equal("7 mph", WeatherUnits.WindText(12, WeatherUnit.Fahrenheit));
    }

    [Fact]
    public void Rounding_HalfDegreeReadings_RoundAwayFromZeroNotBankers()
    {
        // Math.Round(double) 默认 ToEven（银行家舍入）：2.5→2、36.5→36，会让显示温度/风速在半度处莫名少 1。
        // 显示格式化应固定 AwayFromZero：2.5→3、-2.5→-3、2.5°C 换算 36.5°F→37、2.5km/h→3。
        Assert.Equal(3, WeatherUnits.TemperatureValue(2.5, WeatherUnit.Celsius));
        Assert.Equal(-3, WeatherUnits.TemperatureValue(-2.5, WeatherUnit.Celsius));
        Assert.Equal(37, WeatherUnits.TemperatureValue(2.5, WeatherUnit.Fahrenheit));  // ToFahrenheit(2.5)=36.5
        Assert.Equal("3 km/h", WeatherUnits.WindText(2.5, WeatherUnit.Celsius));
    }

    [Fact]
    public void UnitSuffix_MatchesSelectedUnit()
    {
        Assert.Equal("°C", WeatherUnits.UnitSuffix(WeatherUnit.Celsius));
        Assert.Equal("°F", WeatherUnits.UnitSuffix(WeatherUnit.Fahrenheit));
    }

    [Theory]
    [InlineData(null, WeatherUnit.Celsius)]   // 旧 settings.json 没有这个字段时为 null，必须回落而不是抛
    [InlineData(0, WeatherUnit.Celsius)]
    [InlineData(1, WeatherUnit.Fahrenheit)]
    [InlineData(9, WeatherUnit.Celsius)]      // 手改坏了的非法值也回落
    [InlineData(-1, WeatherUnit.Celsius)]
    public void Parse_InvalidOrMissingFallsBackToCelsius(int? raw, WeatherUnit expected)
        => Assert.Equal(expected, WeatherUnits.Parse(raw));

    // ── 尺寸档位（含滞回）──

    [Theory]
    [InlineData(120, 100, WeatherLayoutLevel.Mini)]      // 很小：无条件 Mini
    [InlineData(400, 400, WeatherLayoutLevel.Expanded)]  // 很大
    public void Determine_LargeAndSmall_AreStable(double w, double h, WeatherLayoutLevel expected)
    {
        // 从中档出发也要落到同一结论，说明结论不依赖起始档位
        Assert.Equal(expected, WeatherLayoutMath.Determine(w, h, WeatherLayoutLevel.Compact));
        Assert.Equal(expected, WeatherLayoutMath.Determine(w, h, WeatherLayoutLevel.Mini));
        Assert.Equal(expected, WeatherLayoutMath.Determine(w, h, WeatherLayoutLevel.Expanded));
    }

    [Fact]
    public void Determine_HysteresisPreventsFlickerAtThreshold()
    {
        // 关键回归：升档阈值 300×260，降档阈值 280×240。
        // 291 落在缓冲区里——已经是 Expanded 就保持，已经是 Compact 也不升级，
        // 否则用户拖边缘经过这一点时界面会疯狂跳档。
        const double w = 291, h = 250;

        Assert.Equal(WeatherLayoutLevel.Expanded, WeatherLayoutMath.Determine(w, h, WeatherLayoutLevel.Expanded));
        Assert.Equal(WeatherLayoutLevel.Compact, WeatherLayoutMath.Determine(w, h, WeatherLayoutLevel.Compact));
    }

    [Fact]
    public void Determine_UpgradesOnlyAfterPassingUpgradeThreshold()
    {
        // 从 Mini 出发：185×140 落在「已过降级线、未到升级线」的缓冲区里，保持不动；
        // 195×150 过了升级线才升档。
        Assert.Equal(WeatherLayoutLevel.Mini, WeatherLayoutMath.Determine(185, 140, WeatherLayoutLevel.Mini));
        Assert.Equal(WeatherLayoutLevel.Compact, WeatherLayoutMath.Determine(195, 150, WeatherLayoutLevel.Mini));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(0)]
    [InlineData(-10)]
    public void Determine_InvalidSize_KeepsCurrentLevel(double bad)
    {
        // 布局还没起来时 SizeChanged 会带着 0 或非法值进来，此时不能乱跳档
        Assert.Equal(WeatherLayoutLevel.Compact, WeatherLayoutMath.Determine(bad, 300, WeatherLayoutLevel.Compact));
        Assert.Equal(WeatherLayoutLevel.Compact, WeatherLayoutMath.Determine(300, bad, WeatherLayoutLevel.Compact));
    }

    [Fact]
    public void Determine_LargerTypographyDowngradesEarlier()
    {
        // 文本放大后同样尺寸要落到更低密度档，否则字挤爆
        Assert.Equal(WeatherLayoutLevel.Expanded, WeatherLayoutMath.Determine(300, 260, WeatherLayoutLevel.Mini, 1.0));
        Assert.NotEqual(WeatherLayoutLevel.Expanded, WeatherLayoutMath.Determine(300, 260, WeatherLayoutLevel.Mini, 1.6));
    }

    // ── DT：滞回「降档侧」——current=Expanded 收缩到降级线以下须降到 Compact（:148 真分支此前零覆盖）──
    // 默认 typographyScale=1.0 → delta=0 → expDownW/H 恰为 280/240（整值 double 比较、无浮点临界陷阱）。

    [Fact]
    public void Determine_ExpandedDowngradesOnHeightBelowDownThreshold()
    {
        // 只让 height 析取项为真：width 320 > expDownW(280) 使宽度项假，height 235 <= expDownH(240) 真 → 降 Compact。
        // 既有传 Expanded 的用例全落 :137（120×100→Mini）或 :150（400×400 / 291×250→保持 Expanded），
        // 从未进入这条 :148 降档真分支——`||` 误写成 `&&` 或删 height 项即被本测拦下。
        Assert.Equal(WeatherLayoutLevel.Compact, WeatherLayoutMath.Determine(320, 235, WeatherLayoutLevel.Expanded));
    }

    [Fact]
    public void Determine_ExpandedDowngradesOnWidthBelowDownThreshold()
    {
        // 只让 width 析取项为真：height 300 > expDownH(240)，width 250 <= expDownW(280) → 降 Compact。
        // 且 250 > miniDownW(178) 未触发 :137 无条件 Mini，确证走的是 :148 的 width 项而非 Mini 早退。
        Assert.Equal(WeatherLayoutLevel.Compact, WeatherLayoutMath.Determine(250, 300, WeatherLayoutLevel.Expanded));
    }

    [Fact]
    public void Determine_ExpandedDowngradeBoundary_IsInclusiveAtExpDownWidth()
    {
        // 钉 `<=` 闭区间：恰在降级线（280）即降；刚过一线（281×241 两维皆 >降级线）则留 Expanded。
        // 与既有松括号 291×250（缓冲区中段保持）互补——此处把边界收紧到 off-by-one。
        Assert.Equal(WeatherLayoutLevel.Compact, WeatherLayoutMath.Determine(280, 300, WeatherLayoutLevel.Expanded));
        Assert.Equal(WeatherLayoutLevel.Expanded, WeatherLayoutMath.Determine(281, 241, WeatherLayoutLevel.Expanded));
    }

    [Theory]
    [InlineData(WeatherLayoutLevel.Mini, false)]
    [InlineData(WeatherLayoutLevel.Compact, true)]
    [InlineData(WeatherLayoutLevel.Expanded, true)]
    public void ShowForecast_MatchesLevel(WeatherLayoutLevel level, bool expected)
        => Assert.Equal(expected, WeatherLayoutMath.ShowForecast(level));

    [Theory]
    [InlineData(WeatherLayoutLevel.Mini, false)]
    [InlineData(WeatherLayoutLevel.Compact, false)]
    [InlineData(WeatherLayoutLevel.Expanded, true)]
    public void ShowExtraMetrics_OnlyWhenExpanded(WeatherLayoutLevel level, bool expected)
        => Assert.Equal(expected, WeatherLayoutMath.ShowExtraMetrics(level));

    [Fact]
    public void TemperatureFontSize_ShrinksAsLevelDrops()
    {
        Assert.True(WeatherLayoutMath.TemperatureFontSize(WeatherLayoutLevel.Mini) <
                    WeatherLayoutMath.TemperatureFontSize(WeatherLayoutLevel.Compact));
        Assert.True(WeatherLayoutMath.TemperatureFontSize(WeatherLayoutLevel.Compact) <
                    WeatherLayoutMath.TemperatureFontSize(WeatherLayoutLevel.Expanded));
    }

    // ── 预报 JSON 解析（纯函数，喂假响应即可覆盖时区/缺测码，不联网）──

    /// <summary>一份最小 Open-Meteo 响应：城市在 UTC+1，含 null 天气码与墙上时间戳。</summary>
    private const string SampleJson = """
    {
      "latitude": 51.5, "utc_offset_seconds": 3600, "timezone": "Europe/London",
      "current": {
        "time": "2026-09-20T13:00", "temperature_2m": 20, "relative_humidity_2m": 50,
        "apparent_temperature": 19, "is_day": 1, "weather_code": null,
        "wind_speed_10m": 10, "precipitation": 0, "uv_index": 3, "surface_pressure": 1010
      },
      "daily": {
        "time": ["2026-09-20"], "weather_code": [null],
        "temperature_2m_max": [22], "temperature_2m_min": [12],
        "precipitation_probability_max": [10], "uv_index_max": [5],
        "sunrise": ["2026-09-20T06:45"], "sunset": ["2026-09-20T19:15"]
      },
      "hourly": {
        "time": ["2026-09-20T13:00", "2026-09-20T14:00"],
        "temperature_2m": [20, 21], "weather_code": [null, 3]
      }
    }
    """;

    private static WeatherCity London() => new() { Name = "London", Latitude = 51.5, Longitude = -0.12 };

    [Fact]
    public void ParseReport_NullWeatherCode_BecomesUnknownNotSunny()
    {
        // 回归：null 天气码绝不能落到 0（0=WMO「晴」），否则"无数据"会被画成大晴天。
        var report = OpenMeteoClient.ParseReport(SampleJson, London());
        Assert.NotNull(report);
        Assert.Equal(OpenMeteoClient.WeatherCodeUnknown, report!.Now.Code);
        Assert.Equal(OpenMeteoClient.WeatherCodeUnknown, report.Days[0].Code);
        Assert.Equal(OpenMeteoClient.WeatherCodeUnknown, report.Hours[0].Code);
        // 非 null 的码要原样保留
        Assert.Equal(3, report.Hours[1].Code);
    }

    [Fact]
    public void ParseReport_StampsHourlyWithCityOffset()
    {
        // 逐时是城市墙上时间，按 utc_offset_seconds 还原成真实瞬时。
        // 这样跨时区城市的"今日逐时"窗口才不会与 DateTimeOffset.Now 错位比较（旧代码按本机时区解析）。
        var report = OpenMeteoClient.ParseReport(SampleJson, London());
        Assert.NotNull(report);
        var hour = report!.Hours[0].Time;
        Assert.Equal(TimeSpan.FromHours(1), hour.Offset);
        Assert.Equal(new DateTimeOffset(2026, 9, 20, 13, 0, 0, TimeSpan.FromHours(1)), hour);
    }

    [Fact]
    public void ParseReport_SunriseKeepsCityWallClockAndOffset()
    {
        var report = OpenMeteoClient.ParseReport(SampleJson, London());
        Assert.NotNull(report);
        var sunrise = report!.Days[0].Sunrise;
        Assert.NotNull(sunrise);
        // 展示层用 ToString("HH:mm")，应打出城市本地钟点 06:45，不被任何时区二次平移
        Assert.Equal("06:45", sunrise!.Value.ToString("HH:mm", CultureInfo.InvariantCulture));
        Assert.Equal(TimeSpan.FromHours(1), sunrise.Value.Offset);
    }

    [Fact]
    public void ParseReport_MissingOffsetField_FallsBackToZero()
    {
        // 万一响应没有 utc_offset_seconds，回落 0（UTC）而非崩溃，且仍产出可用报告。
        var json = SampleJson.Replace("\"utc_offset_seconds\": 3600,", "");
        var report = OpenMeteoClient.ParseReport(json, London());
        Assert.NotNull(report);
        Assert.Equal(TimeSpan.Zero, report!.Hours[0].Time.Offset);
    }

    [Fact]
    public void ParseReport_MalformedJson_ReturnsNull()
        => Assert.Null(OpenMeteoClient.ParseReport("{ not json", London()));

    /// <summary>
    /// 分区形状换了（null/非对象）只该跳过那一区，不该把整份报告连 current 一起炸成 null（片834）：
    /// `root.TryGetProperty("daily", out var daily)` 对 JSON null 也返回 true，接着 daily.TryGetProperty
    /// 在 Null 元素上抛 InvalidOperationException，被外层 catch 吞成「整份解析失败」。
    /// </summary>
    [Fact]
    public void ParseReport_NullDailySection_StillKeepsCurrent()
    {
        var json = """{"utc_offset_seconds":3600,"current":{"temperature_2m":21,"weather_code":1},"daily":null}""";
        var report = OpenMeteoClient.ParseReport(json, London());
        Assert.NotNull(report);
        Assert.Equal(21.0, report!.Now.TemperatureC);
        Assert.Equal(1, report.Now.Code);
        Assert.Empty(report.Days);
    }

    [Fact]
    public void ParseReport_NullHourlySection_StillKeepsCurrentAndDaily()
    {
        var json = """{"utc_offset_seconds":3600,"current":{"temperature_2m":21,"weather_code":1},"daily":{"time":["2026-09-20"],"temperature_2m_max":[25],"temperature_2m_min":[15],"weather_code":[3]},"hourly":null}""";
        var report = OpenMeteoClient.ParseReport(json, London());
        Assert.NotNull(report);
        Assert.Single(report!.Days);
        Assert.Equal(25.0, report.Days[0].MaxC);
        Assert.Empty(report.Hours);
    }

    [Fact]
    public void ParseReport_NonObjectCurrent_IsSkippedNotWholeReportWiped()
    {
        var json = """{"utc_offset_seconds":3600,"current":"n/a","daily":{"time":["2026-09-20"],"temperature_2m_max":[25],"temperature_2m_min":[15],"weather_code":[3]}}""";
        var report = OpenMeteoClient.ParseReport(json, London());
        Assert.NotNull(report);
        Assert.Equal(0.0, report!.Now.TemperatureC);
        Assert.Equal(OpenMeteoClient.WeatherCodeUnknown, report.Now.Code);
        Assert.Single(report.Days);
        Assert.Equal(25.0, report.Days[0].MaxC);
    }

    /// <summary>
    /// 数组里混进非字符串元素（代理篡改/新版本换形）：旧码 `x.GetString()` 在数字元素上抛
    /// InvalidOperationException，整份报告被外层 catch 吞成 null；按行兜成空串/跳过即可（片834）。
    /// </summary>
    [Fact]
    public void ParseReport_NonStringTimeEntry_DoesNotWipeWholeReport()
    {
        var json = """{"utc_offset_seconds":3600,"current":{"temperature_2m":21,"weather_code":1},"daily":{"time":[123,"2026-09-20"],"temperature_2m_max":[null,25],"temperature_2m_min":[null,15],"weather_code":[null,3]},"hourly":{"time":[456,"2026-09-20T10:00"],"temperature_2m":[null,20],"weather_code":[null,1]}}""";
        var report = OpenMeteoClient.ParseReport(json, London());
        Assert.NotNull(report);
        Assert.Equal(2, report!.Days.Count);
        Assert.Equal(new DateOnly(2026, 9, 20), report.Days[1].Date);
        Assert.Equal(25.0, report.Days[1].MaxC);
        Assert.Equal(3, report.Days[1].Code);
        Assert.Single(report.Hours);
        Assert.Equal(20.0, report.Hours[0].TemperatureC);
        Assert.Equal(1, report.Hours[0].Code);
    }

    [Fact]
    public void ParseReport_ParsesDailyDatesWithInvariantCultureUnderBuddhistLocale()
    {
        // 回归 AR-1：daily.time 恒为 ISO "yyyy-MM-dd"。旧代码用环境文化的 DateOnly.TryParse，
        // 在 ICU(net9) 下 th-TH 按佛历解释→年份被削 543（2026→1483），"今天"判定永不命中。
        // 修后须按 InvariantCulture 解析，与墙上时间戳两处同口径。
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("th-TH");
            var report = OpenMeteoClient.ParseReport(SampleJson, London());
            Assert.NotNull(report);
            Assert.Equal(new DateOnly(2026, 9, 20), report!.Days[0].Date);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    // ── 城市搜索：<b>失败</b>与"查无此城"必须是两个返回值（P-11）──
    //
    // 本类开头那句"真正的网络请求不进单测"没被破：下面的假 handler 只在进程内把预设字节交回去，
    // 一次都不出机器。它要钉的是过去那副 <c>catch { return []; }</c>——
    // 超时/连不上/HTTP 非 200/JSON 读不懂，四种失败与"服务端真的一个都没匹配上"折叠成同一个空数组，
    // 于是界面那句「未找到「北京」」把网络问题报成了用户拼错城市名（改拼写正是不该让用户走的那一步，P-54）。

    private sealed class Stub : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;
        public int Requests { get; private set; }

        public Stub(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests++;
            return Task.FromResult(_respond(request));
        }
    }

    private static HttpResponseMessage Json(string body)
        => new(HttpStatusCode.OK) { Content = new StringContent(body) };

    [Fact]
    public async Task SearchCity_TransportFailure_ReturnsNull_InsteadOfAnEmptyList()
    {
        // 断的是那一侧：抛异常＝"没通"，只能回 null；回 [] 就等于在UI 上说"你没搜到是因为名字不对"。
        var handler = new Stub(_ => throw new HttpRequestException("模拟：连不上 open-meteo.com"));
        using var client = new OpenMeteoClient(new HttpClient(handler));

        Assert.Null(await client.SearchCityAsync("北京"));
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    public async Task SearchCity_HttpServerError_ReturnsNull()
    {
        var handler = new Stub(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var client = new OpenMeteoClient(new HttpClient(handler));

        Assert.Null(await client.SearchCityAsync("北京"));
    }

    [Fact]
    public async Task SearchCity_UnparsableBody_ReturnsNull_NotEmpty()
    {
        // 200 但正文不是 JSON：这也是"没通"（服务端坏了），不许被读成"没有这个城市"。
        var handler = new Stub(_ => Json("{ not json"));
        using var client = new OpenMeteoClient(new HttpClient(handler));

        Assert.Null(await client.SearchCityAsync("北京"));
    }

    [Fact]
    public async Task SearchCity_ResponseWithoutResultsArray_ReturnsNull_NotEmpty()
    {
        // 200 但响应里没有 results 数组（服务端改版、或回了一张 HTML 错误页）：这也是"没通"。
        // 批次 VP 的反向台架抓到这一臂当时仍 return []——它与上面那三臂是同一个病，只是藏在 if 里而不是 catch 里。
        foreach (var body in new[] { "{}", """{"results":{}}""", """{"results":"oops"}""" })
        {
            using var client = new OpenMeteoClient(new HttpClient(new Stub(_ => Json(body))));
            Assert.Null(await client.SearchCityAsync("北京"));
        }
    }

    [Fact]
    public async Task SearchCity_GenuinelyNoMatches_ReturnsEmptyList_AndIsNotNull()
    {
        // 这一格与上面三格是<b>同一枚判据的两边</b>：只有它回 []、其余回 null，
        // "未找到"与"没连上"才分得开。把 null 与 [] 写反（或干脆退回旧形状）必须当场红。
        var handler = new Stub(_ => Json("""{"results":[]}"""));
        using var client = new OpenMeteoClient(new HttpClient(handler));

        var matches = await client.SearchCityAsync("不存在的城市名");
        Assert.NotNull(matches);
        Assert.Empty(matches!);
    }

    [Fact]
    public async Task SearchCity_MapsResults_AndKeepsTheCancelArmThrowing()
    {
        var handler = new Stub(_ => Json("""{"results":[{"id":1,"name":"北京","country":"中国","latitude":39.9,"longitude":116.4}]}"""));
        using var client = new OpenMeteoClient(new HttpClient(handler));

        var matches = await client.SearchCityAsync("北京");
        Assert.Single(matches!);
        Assert.Equal("北京", matches![0].Name);

        // 取消不是失败：它要上抛，调用方才不会把"用户按停"记成"Open-Meteo 挂了"
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.SearchCityAsync("北京", 8, "zh", cts.Token));
    }

    // ── 预报臂（片428）：GetReportAsync 的失败面补齐 ──

    [Fact]
    public async Task GetReport_TransportFailure_ReturnsNull()
    {
        // GetReportAsync 过去没有一格行为测，而它的 catch 连 SearchCityAsync 那行 Warn 都没有（裸的静默臂）。
        // 这里钉失败臂的返回形状（null，而非抛）；日志那一行由下面的形状门钉。
        var handler = new Stub(_ => throw new HttpRequestException("模拟：连不上 open-meteo.com"));
        using var client = new OpenMeteoClient(new HttpClient(handler));

        Assert.Null(await client.GetReportAsync(London()));
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    public async Task Dispose_LeavesTheInjectedHttpClientUsable()
    {
        // 片428：包装器的 Dispose ⛔ 顺手带走注入的 HttpClient——那是调用方的财产（与 RssClient._ownsClient／
        // TrendingFetcher._ownsHttp 同一口径），共享同一实例的下一个使用者会拿到已被关闭的连接池。
        // 旧实现（无条件 Dispose）在第一段结束就把注入的那颗关了，第二发会当场抛——这条测就是为它写的。
        var handler = new Stub(_ => Json("""{"results":[]}"""));
        var injected = new HttpClient(handler);
        using (var first = new OpenMeteoClient(injected))
        {
            Assert.NotNull(await first.SearchCityAsync("北京"));
        }
        using (var second = new OpenMeteoClient(injected))
        {
            Assert.NotNull(await second.SearchCityAsync("北京"));
        }
        Assert.Equal(2, handler.Requests);
        injected.Dispose();
    }

    [Fact]
    public void WeatherFailures_KeepALogLine_EachInTheirOwnCatch()
    {
        // 片428 形状门（P-54）：SearchCityAsync 的失败臂一直有 Warn，GetReportAsync／ParseReport 的却是
        // 静默的裸 catch——「预报没拉下来」与「拉下来但读不懂」两张脸都不许再无声无息。
        // 断前缀不断全文，给措辞留活口。
        var code = SourceGate.ReadRepoFile("src/StarMark.Integrations/Weather/OpenMeteoClient.cs");
        Assert.Contains("StarLog.Warn($\"[天气] 预报没拉下来",
            SourceGate.MethodBody(code, "public async Task<WeatherReport?> GetReportAsync("));
        Assert.Contains("StarLog.Warn($\"[天气] 预报 JSON 解析失败",
            SourceGate.MethodBody(code, "public static WeatherReport? ParseReport("));
    }
}
