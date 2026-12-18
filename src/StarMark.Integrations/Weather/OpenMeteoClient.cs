#nullable enable
using StarMark.Abstractions;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;

namespace StarMark.Integrations.Weather;

/// <summary>地理编码命中的城市（Open-Meteo geocoding 结果）。</summary>
public sealed class WeatherCity
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Country { get; set; } = string.Empty;
    /// <summary>一级行政区（中国的省/直辖市）。可能为空。</summary>
    public string Admin1 { get; set; } = string.Empty;
    public string Timezone { get; set; } = string.Empty;

    /// <summary>展示名：同名城市补上行政区，避免「北京」和别处北京分不清。</summary>
    public string Display =>
        string.IsNullOrWhiteSpace(Admin1) || Admin1 == Name ? Name : $"{Name} · {Admin1}";
}

/// <summary>当前天气实况。</summary>
public sealed class WeatherNow
{
    public double TemperatureC { get; set; }
    public double FeelsLikeC { get; set; }
    public int Humidity { get; set; }
    public double WindSpeedKmh { get; set; }
    /// <summary>WMO 天气解释码（Open-Meteo 原生，可直接喂给 WeatherCode）。</summary>
    public int Code { get; set; }
    /// <summary>是否白天。需要区分日/夜图标（太阳 vs 月亮）。</summary>
    public bool IsDay { get; set; }

    // ── 以下三项只在「大尺寸」档位展示（见 WeatherLayoutLevel.Expanded）──
    /// <summary>当前降水量（mm）。</summary>
    public double PrecipitationMm { get; set; }
    /// <summary>紫外线指数。</summary>
    public double UvIndex { get; set; }
    /// <summary>地面气压（hPa）。</summary>
    public double PressureHpa { get; set; }
}

/// <summary>单日预报。</summary>
public sealed class WeatherDay
{
    public DateOnly Date { get; set; }
    public int Code { get; set; }
    public double MaxC { get; set; }
    public double MinC { get; set; }
    /// <summary>当日降水概率上限（0–100）。</summary>
    public int PrecipitationProbabilityMax { get; set; }
    /// <summary>当日紫外线指数上限。</summary>
    public double UvIndexMax { get; set; }
    /// <summary>日出时刻。缺测时为 null。</summary>
    public DateTimeOffset? Sunrise { get; set; }
    /// <summary>日落时刻。极昼/极夜时为 null。</summary>
    public DateTimeOffset? Sunset { get; set; }
}

/// <summary>逐小时预报的一个点。</summary>
public sealed class WeatherHour
{
    public DateTimeOffset Time { get; set; }
    public double TemperatureC { get; set; }
    /// <summary>WMO 天气码。逐时也带code，"今日逐时"视图据此显示图标。</summary>
    public int Code { get; set; }
}

/// <summary>
/// 温度/风速的展示单位。设置里持久化成 int（0=摄氏 1=华氏），枚举只是为了代码可读。
/// <para>华氏模式下风速一并换成 mph —— 华氏用户期望的是整套英制，只换温度会很怪。</para>
/// </summary>
public enum WeatherUnit
{
    Celsius = 0,
    Fahrenheit = 1,
}

/// <summary>预报的两种视图：多日概览 / 今日逐时。</summary>
public enum WeatherForecastView
{
    Daily = 0,
    Hourly = 1,
}

/// <summary>
/// 组件尺寸档位。DeskBox 的天气组件按 Mini / Compact / Expanded 三档切换信息密度，
/// 这里照搬同一套分级（阈值也沿用），只是档位名换成更直白的「小/中/大」语义。
/// </summary>
public enum WeatherLayoutLevel
{
    /// <summary>小：只给温度 + 图标 + 天气描述。再塞就是互相挤压。</summary>
    Mini = 0,
    /// <summary>中：加体感/湿度/风，并显示预报。</summary>
    Compact = 1,
    /// <summary>大：再加降水概率 / 紫外线 / 气压 / 日出日落。</summary>
    Expanded = 2,
}

/// <summary>
/// 尺寸 → 档位的纯计算。抽出来是为了能脱离 UI 单测（含<b>滞回</b>这一容易写错的部分）。
/// </summary>
public static class WeatherLayoutMath
{
    /// <summary>
    /// 判定档位。带滞回：升档用较高阈值、降档用较低阈值，中间留一段缓冲区。
    /// <para>
    /// 为什么必须滞回：组件边缘可以连续拖拽，如果只有一个阈值，用户在临界尺寸上
    /// 来回拖几像素就会看到界面反复跳档（DeskBox 注释里叫 "almost fits" 抖动）。
    /// </para>
    /// </summary>
    /// <param name="typographyScale">文本缩放系数，1 = 默认。字越大越早降到低密度档。</param>
    public static WeatherLayoutLevel Determine(
        double width,
        double height,
        WeatherLayoutLevel current,
        double typographyScale = 1.0)
    {
        if (!double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0)
            return current;

        var delta = Math.Max(0.0, typographyScale - 1.0);
        var miniUpW = 190 + 42 * delta;
        var miniUpH = 145 + 58 * delta;
        var miniDownW = 178 + 38 * delta;
        var miniDownH = 134 + 52 * delta;
        var expUpW = 300 + 110 * delta;
        var expUpH = 260 + 150 * delta;
        var expDownW = 280 + 96 * delta;
        var expDownH = 240 + 132 * delta;

        // 极小尺寸无条件降档：滞回在这里不能救场，否则小窗口里会塞爆
        if (width <= miniDownW || height <= miniDownH) return WeatherLayoutLevel.Mini;

        return current switch
        {
            WeatherLayoutLevel.Mini when width >= expUpW && height >= expUpH => WeatherLayoutLevel.Expanded,
            WeatherLayoutLevel.Mini when width >= miniUpW && height >= miniUpH => WeatherLayoutLevel.Compact,
            WeatherLayoutLevel.Mini => WeatherLayoutLevel.Mini,

            WeatherLayoutLevel.Compact when width >= expUpW && height >= expUpH => WeatherLayoutLevel.Expanded,
            WeatherLayoutLevel.Compact => WeatherLayoutLevel.Compact,

            _ => width <= expDownW || height <= expDownH
                ? WeatherLayoutLevel.Compact
                : WeatherLayoutLevel.Expanded,
        };
    }

    /// <summary>该档位下是否显示体感/湿度/风那一行。</summary>
    public static bool ShowSecondaryMetrics(WeatherLayoutLevel level) => level >= WeatherLayoutLevel.Compact;

    /// <summary>该档位下是否显示预报区（多日 / 逐时）。</summary>
    public static bool ShowForecast(WeatherLayoutLevel level) => level >= WeatherLayoutLevel.Compact;

    /// <summary>该档位下是否显示附加指标网格。</summary>
    public static bool ShowExtraMetrics(WeatherLayoutLevel level) => level >= WeatherLayoutLevel.Expanded;

    /// <summary>主温度字号：档位越低字越小，避免小窗口里 40px 温度把描述挤出可视区。</summary>
    public static double TemperatureFontSize(WeatherLayoutLevel level) => level switch
    {
        WeatherLayoutLevel.Mini => 28,
        WeatherLayoutLevel.Compact => 36,
        _ => 40,
    };
}

/// <summary>
/// 单位换算与格式化。全部是纯函数、无关网络和外设，因此可脱离 UI 单测。
/// </summary>
public static class WeatherUnits
{
    public static double ToFahrenheit(double celsius) => celsius * 9.0 / 5.0 + 32.0;

    public static double ToMilesPerHour(double kmPerHour) => kmPerHour / 1.609344;

    /// <summary>显示用整数温度字符串，已含单位符号（23° / 73°）。</summary>
    public static string TemperatureText(double celsius, WeatherUnit unit) =>
        $"{TemperatureValue(celsius, unit)}°";

    /// <summary>显示用整数温度数值（不带符号），给需要自己排版的地方用。</summary>
    public static long TemperatureValue(double celsius, WeatherUnit unit) =>
        (long)Math.Round(unit == WeatherUnit.Fahrenheit ? ToFahrenheit(celsius) : celsius, MidpointRounding.AwayFromZero);

    /// <summary>单位后缀（°C / °F），给"23° / 14°"这种区间排版配文字说明时用。</summary>
    public static string UnitSuffix(WeatherUnit unit) => unit == WeatherUnit.Fahrenheit ? "°F" : "°C";

    /// <summary>风速串。摄氏=km/h，华氏=mph。</summary>
    public static string WindText(double kmPerHour, WeatherUnit unit) =>
        unit == WeatherUnit.Fahrenheit
            ? $"{Math.Round(ToMilesPerHour(kmPerHour), MidpointRounding.AwayFromZero)} mph"
            : $"{Math.Round(kmPerHour, MidpointRounding.AwayFromZero)} km/h";

    /// <summary>解析持久化的单位，非法值一律回落摄氏（参考 SettingsStore 可空字段坑：先 is 判断再取值）。</summary>
    public static WeatherUnit Parse(int? raw) =>
        raw is { } v && Enum.IsDefined(typeof(WeatherUnit), v) ? (WeatherUnit)v : WeatherUnit.Celsius;
}

/// <summary>一次完整的天气查询结果（实况 + 多日预报）。</summary>
public sealed class WeatherReport
{
    public WeatherCity City { get; set; } = new();
    public WeatherNow Now { get; set; } = new();
    public List<WeatherDay> Days { get; set; } = [];
    /// <summary>逐小时预报（按时间升序）。"今日逐时"视图用它。</summary>
    public List<WeatherHour> Hours { get; set; } = [];
    public DateTimeOffset FetchedAt { get; set; }
}

/// <summary>
/// Open-Meteo 天气客户端。
/// <para>
/// 选它的理由：forecast 与 geocoding 两个端点都<b>免费、无需 API Key、无需注册</b>，
/// 对桌面小组件这种低频请求最省心。DeskBox 默认走的是 MSN Weather（内嵌一个私有 key
/// 并回落到 Open-Meteo），那种做法把第三方凭证硬编码进客户端，StarMark 不照搬——
/// 只用 Open-Meteo 一条链路。
/// </para>
/// </summary>
public sealed class OpenMeteoClient : IDisposable
{
    private const string ForecastUrl = "https://api.open-meteo.com/v1/forecast";
    private const string GeocodingUrl = "https://geocoding-api.open-meteo.com/v1/search";

    /// <summary>
    /// 缺测天气码哨兵。刻意与 <c>StarMark.Core.Widgets.WeatherCode.Unknown</c> 取同一值（int.MinValue），
    /// 这样展示层 Describe/Emoji 会落到「未知」分支，而不是被 0 误判成晴天。
    /// Integrations 层不引用 Core，故这里以常量而非类型引用维持约定，改值时两处需同步。
    /// </summary>
    public const int WeatherCodeUnknown = int.MinValue;

    private readonly HttpClient _http;
    private readonly bool _ownsHttp;
    private bool _disposed;

    public OpenMeteoClient(HttpClient? http = null)
    {
        // 注入与否决定归属（片428）：调用方递进来的 HttpClient 是他的财产，本类的 Dispose ⛔ 顺手带走；
        // 只有「没人给、自己 new 的」那一颗才随本类释放——与 RssClient._ownsClient／TrendingFetcher._ownsHttp 同一口径。
        _ownsHttp = http is null;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
    }

    /// <summary>
    /// 构造地理查询 URL。抽出来是为了能脱离网络单测（只校验拼串，不真的发请求）。
    /// </summary>
    public static string BuildGeocodingUrl(string query, int count, string language) =>
        $"{GeocodingUrl}?name={Uri.EscapeDataString(query)}&count={count}&language={Uri.EscapeDataString(language)}&format=json";

    /// <summary>构造预报 URL。<paramref name="forecastDays"/> 含今天。</summary>
    public static string BuildForecastUrl(double latitude, double longitude, int forecastDays)
    {
        var lat = latitude.ToString("G", CultureInfo.InvariantCulture);
        var lon = longitude.ToString("G", CultureInfo.InvariantCulture);
        // current 只取展示需要的字段，少传一点省带宽也省解析
        const string current = "temperature_2m,relative_humidity_2m,apparent_temperature,is_day,weather_code,wind_speed_10m,precipitation,uv_index,surface_pressure";
        const string daily = "weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max,uv_index_max,sunrise,sunset";
        // 逐时只取温度与天气码：够画"今日逐时"的图标+温度，不多传一列省解析
        const string hourly = "temperature_2m,weather_code";
        return $"{ForecastUrl}?latitude={lat}&longitude={lon}" +
               $"&current={Uri.EscapeDataString(current)}&daily={Uri.EscapeDataString(daily)}" +
               $"&hourly={Uri.EscapeDataString(hourly)}" +
               $"&timezone=auto&forecast_days={forecastDays}";
    }

    /// <summary>
    /// 按城市名查询（中文可直接查）。<b>失败返回 <c>null</c>，"服务端确实一个都没匹配上"返回空列表</b>——
    /// 两者过去被同一句 <c>catch { return []; }</c> 折叠成一个空数组，于是离线／超时／Open-Meteo 抖动的那一次，
    /// 界面上长成「未找到「北京」」＝把网络问题说成用户拼错了城市名，而"改拼写再试"恰好是不该让用户做的那一步
    /// （P-11；P-54 那一族：失败要说得出是谁失败的）。形状照兄弟 <see cref="GetReportAsync"/>（失败也是 null）。
    /// <para>"没通"一共有三张脸，全部回 <c>null</c>：传输/超时、HTTP 非 200、200 但响应里没有 <c>results</c> 数组。
    /// <c>{"results":[]}</c> 是第四张脸，也是唯一一张"服务端答上了、只是没人匹配上"——它回空列表，
    /// 界面据此才配说「未找到」。空查询不算搜过，同样回空列表。</para>
    /// </summary>
    public async Task<List<WeatherCity>?> SearchCityAsync(
        string query, int count = 8, string language = "zh", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];
        try
        {
            var json = await _http.GetStringAsync(BuildGeocodingUrl(query, count, language), ct);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("results", out var arr) ||
                arr.ValueKind != JsonValueKind.Array)
                // 200 但响应里没有 results 数组：这是服务端换了形状或回了一张错误页，与「一个城市都没匹配上」
                // 不是一回事——把它读成空列表，界面就又只能说"你名字写错了"（P-11 剩下的那一臂）。
                return null;

            var list = new List<WeatherCity>();
            foreach (var e in arr.EnumerateArray())
            {
                list.Add(new WeatherCity
                {
                    Id = GetLong(e, "id"),
                    Name = GetString(e, "name"),
                    Latitude = GetDouble(e, "latitude"),
                    Longitude = GetDouble(e, "longitude"),
                    Country = GetString(e, "country"),
                    Admin1 = GetString(e, "admin1"),
                    Timezone = GetString(e, "timezone"),
                });
            }
            return list;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // 日志留原因（超时？连不上？HTTP 非 200？），界面留出口（WeatherWidget 那两个分支）
            StarLog.Warn($"[天气] 城市搜索没通：{ex.GetType().Name} — 这不是「{query}」这个名字写错了");
            return null;
        }
    }

    /// <summary>拉取指定城市的实况 + 多日预报。失败返回 null（调用方据此显示「暂时无法获取」）。</summary>
    public async Task<WeatherReport?> GetReportAsync(
        WeatherCity city, int forecastDays = 4, CancellationToken ct = default)
    {
        if (city is null) return null;
        try
        {
            var url = BuildForecastUrl(city.Latitude, city.Longitude, forecastDays);
            var json = await _http.GetStringAsync(url, ct);
            return ParseReport(json, city);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // 日志留原因（P-54，与 SearchCityAsync 同口径）：界面只会显示「暂时无法获取」，
            // 超时／断网／HTTP 非 200 到底是哪一张脸，排查时全靠这一行——过去它是裸 catch 的静默臂。
            StarLog.Warn($"[天气] 预报没拉下来：{ex.GetType().Name} — {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 解析 Open-Meteo 预报 JSON（纯函数，不发网络，可离线单测）。
    /// 关键：所有时间戳都是「城市本地墙上时间」，必须按 <c>utc_offset_seconds</c> 还原成真实瞬时，
    /// 否则跨时区城市（查询城市 ≠ 本机时区）的"今日逐时"窗口会错位甚至全空。
    /// </summary>
    public static WeatherReport? ParseReport(string json, WeatherCity city)
    {
        if (city is null) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // timezone=auto 一定回该字段；万一缺失回落 0（当作 UTC），至少是自洽的一致的偏移。
            var cityOffset = root.TryGetProperty("utc_offset_seconds", out var off) &&
                             off.ValueKind == JsonValueKind.Number
                ? TimeSpan.FromSeconds(off.GetDouble())
                : TimeSpan.Zero;

            var now = new WeatherNow();
            if (root.TryGetProperty("current", out var cur) && cur.ValueKind == JsonValueKind.Object)
            {
                now.TemperatureC = GetDouble(cur, "temperature_2m");
                now.FeelsLikeC = GetDouble(cur, "apparent_temperature");
                now.Humidity = (int)GetDouble(cur, "relative_humidity_2m");
                now.WindSpeedKmh = GetDouble(cur, "wind_speed_10m");
                now.Code = GetCode(cur, "weather_code");
                now.IsDay = GetDouble(cur, "is_day") >= 1;
                now.PrecipitationMm = GetDouble(cur, "precipitation");
                now.UvIndex = GetDouble(cur, "uv_index");
                now.PressureHpa = GetDouble(cur, "surface_pressure");
            }
            else
            {
                // 整区缺/坏：缺测天气码不能落到默认 0（WMO「晴」），与逐时码表同一条判据（片834）。
                now.Code = WeatherCodeUnknown;
            }

            var days = new List<WeatherDay>();
            // 分区先验形状（片834）：TryGetProperty 对 JSON null 也返回 true，Non-Object 的 TryGetProperty/GetString
            // 抛 InvalidOperationException，被外层 catch 吞成「整份解析失败」——把 current 与另一区一起抹掉。
            if (root.TryGetProperty("daily", out var daily) && daily.ValueKind == JsonValueKind.Object)
            {
                var times = ReadStringArray(daily, "time");
                var codes = ReadCodeArray(daily, "weather_code");
                var maxs = ReadNumberArray(daily, "temperature_2m_max");
                var mins = ReadNumberArray(daily, "temperature_2m_min");
                var pops = ReadNumberArray(daily, "precipitation_probability_max");
                var uvs = ReadNumberArray(daily, "uv_index_max");
                var sunrises = ReadStringArray(daily, "sunrise");
                var sunsets = ReadStringArray(daily, "sunset");

                for (var i = 0; i < times.Count; i++)
                {
                    // 数组长度理论上一致，但任一缺失都按 0/未知兜底，绝不因越界崩 UI
                    days.Add(new WeatherDay
                    {
                        // Open-Meteo 的 daily.time 恒为 ISO "yyyy-MM-dd"。必须按不变文化解析：
                        // DateOnly.TryParse 走环境文化时，ICU(net9) 会按该文化默认日历解释——
                        // th-TH(佛历 -543y)/fa-IR(波斯历 +621y) 直接错位年份，ar-SA 更因超范围解析失败回落 default(0001-01-01)，
                        // 于是「今天」判定(WeatherWidget.xaml.cs 比 DateOnly.FromDateTime(Now))永不命中。与下方 407/451 两处墙上时间同口径。
                        Date = DateOnly.TryParse(times[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : default,
                        Code = i < codes.Count ? codes[i] : WeatherCodeUnknown,
                        MaxC = i < maxs.Count ? maxs[i] : 0,
                        MinC = i < mins.Count ? mins[i] : 0,
                        PrecipitationProbabilityMax = i < pops.Count ? (int)Math.Round(pops[i]) : 0,
                        UvIndexMax = i < uvs.Count ? uvs[i] : 0,
                        // 极昼/极夜时 Open-Meteo 给 null，保持 null 让展示层跳过这一项
                        Sunrise = i < sunrises.Count ? ParseLocalStamp(sunrises[i], cityOffset) : null,
                        Sunset = i < sunsets.Count ? ParseLocalStamp(sunsets[i], cityOffset) : null,
                    });
                }
            }

            var hours = new List<WeatherHour>();
            if (root.TryGetProperty("hourly", out var hourly) && hourly.ValueKind == JsonValueKind.Object)
            {
                var stamps = ReadStringArray(hourly, "time");
                var hourTemps = ReadNumberArray(hourly, "temperature_2m");
                var hourCodes = ReadCodeArray(hourly, "weather_code");

                for (var i = 0; i < stamps.Count; i++)
                {
                    // 逐时时间是城市本地墙上时间：按城市偏移还原，跨时区才不会与 DateTimeOffset.Now 错位比较
                    if (!DateTime.TryParse(stamps[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out var wall)) continue;
                    hours.Add(new WeatherHour
                    {
                        Time = new DateTimeOffset(wall, cityOffset),
                        TemperatureC = i < hourTemps.Count ? hourTemps[i] : 0,
                        Code = i < hourCodes.Count ? hourCodes[i] : WeatherCodeUnknown,
                    });
                }
            }
            hours.Sort((a, b) => a.Time.CompareTo(b.Time));

            return new WeatherReport
            {
                City = city,
                Now = now,
                Days = days,
                Hours = hours,
                FetchedAt = DateTimeOffset.Now,
            };
        }
        catch (Exception ex)
        {
            // 纯函数照旧不抛（界面拿 null 走「暂时无法获取」），但解析炸了也是一次真实失败（P-54）：
            // 网络通了、拿到了 200，却在自己手里读不懂——这一张脸只有日志里那一行能指出来。
            StarLog.Warn($"[天气] 预报 JSON 解析失败：{ex.GetType().Name}");
            return null;
        }
    }

    private static List<string> ReadStringArray(JsonElement parent, string name)
    {
        var list = new List<string>();
        if (parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var e in arr.EnumerateArray())
        {
            list.Add(e.ValueKind == JsonValueKind.String ? e.GetString() ?? string.Empty : string.Empty);
        }
        return list;
    }

    /// <summary>
    /// 日出/日落是"城市本地墙上时间"字符串（不含时区后缀）。按 unspecified 解析后套上<b>城市</b>偏移，
    /// 与逐时口径一致——展示层 ToString("HH:mm") 打出的就是该城市的墙上钟点，不会被本机时区二次平移。
    /// </summary>
    private static DateTimeOffset? ParseLocalStamp(string raw, TimeSpan cityOffset)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var when)
            ? new DateTimeOffset(when, cityOffset)
            : null;
    }

    private static List<double> ReadNumberArray(JsonElement parent, string name)
    {
        var list = new List<double>();
        if (parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var e in arr.EnumerateArray())
        {
            // 缺测值 Open-Meteo 会给 null，用 0 兜底（展示层再判空意义不大，0℃ 也不误导）
            list.Add(e.ValueKind == JsonValueKind.Number ? e.GetDouble() : 0);
        }
        return list;
    }

    /// <summary>
    /// 天气码专用数组读取。不能复用 <see cref="ReadNumberArray"/>：那里 null→0 对温度无害，
    /// 但 0 是 WMO「晴」——缺测天气码若落到 0 会把"无数据"伪装成晴天。故 null 一律映射到
    /// <see cref="WeatherCodeUnknown"/>（与 Core 层 WeatherCode.Unknown 同一约定值，展示为「未知」）。
    /// </summary>
    private static List<int> ReadCodeArray(JsonElement parent, string name)
    {
        var list = new List<int>();
        if (parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var e in arr.EnumerateArray())
        {
            list.Add(e.ValueKind == JsonValueKind.Number ? (int)e.GetDouble() : WeatherCodeUnknown);
        }
        return list;
    }

    private static string GetString(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? string.Empty : string.Empty;

    private static double GetDouble(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;

    /// <summary>当前天气码：缺测（字段缺失或非数字/null）返回未知哨兵，而不是 0（晴）。</summary>
    private static int GetCode(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? (int)v.GetDouble() : WeatherCodeUnknown;

    private static long GetLong(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? (long)v.GetDouble() : 0;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        // 只有自己 new 的那颗才有权释放；注入实例是调用方的财产（见构造函数注释）。
        if (_ownsHttp) _http.Dispose();
    }
}
