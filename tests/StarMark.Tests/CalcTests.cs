#nullable enable
using System;
using System.Globalization;
using System.Linq;
using Xunit;
using StarMark.Abstractions.I18n;
using StarMark.Core.Calc;

namespace StarMark.Tests;

/// <summary>
/// 计算器求值器测试：优先级、结合性、百分号语义、输入鲁棒性（不抛异常是硬契约）、显示格式。
/// </summary>
public sealed class ExpressionEvaluatorTests
{
    private static double Ok(string text)
    {
        var r = ExpressionEvaluator.Evaluate(text);
        Assert.True(r.Ok, $"应当成功却失败：{text} ⇒ {r.Error}");
        return r.Value;
    }

    /// <summary>失败那一句<b>交出来的键</b>（批次 WI-55c：求值器交 LocMessage，这里就钉那颗键）。</summary>
    private static LocMessage Fail(string text)
    {
        var r = ExpressionEvaluator.Evaluate(text);
        Assert.False(r.Ok, $"应当失败却成功：{text} ⇒ {r.Value}");
        Assert.NotNull(r.Error);
        return r.Error!;
    }

    /// <summary>那颗键在不在表里——不在＝界面上是 ⟨key⟩，比句子写错更糟。</summary>
    private static string KeyOf(string text)
    {
        var key = Fail(text).Key;
        Assert.True(UiStrings.TryGet(key, out _), $"那颗键没登记在表里：{key}");
        return key;
    }

    private static string[] ArgsOf(LocMessage message)
        => (message.Args ?? Array.Empty<object?>()).Select(a => a?.ToString() ?? string.Empty).ToArray();

    // ────────── 优先级与结合性 ──────────

    [Fact]
    public void Multiplication_BindsTighterThanAddition() => Assert.Equal(7, Ok("1+2*3"));

    [Fact]
    public void Parentheses_OverridePrecedence() => Assert.Equal(9, Ok("(1+2)*3"));

    [Fact]
    public void Power_IsRightAssociative() => Assert.Equal(512, Ok("2^3^2"));

    [Fact]
    public void UnaryMinus_BindsLooserThanPower() => Assert.Equal(-4, Ok("-2^2"));

    [Fact]
    public void Exponent_CanCarryItsOwnSign() => Assert.Equal(0.5, Ok("2^-1"));

    [Fact]
    public void Division_IsLeftAssociative() => Assert.Equal(8, Ok("64/4/2"));

    [Fact]
    public void Subtraction_IsLeftAssociative() => Assert.Equal(20, Ok("100-50-30"));

    [Theory]
    [InlineData("2*(3+4)^2", 98)]
    [InlineData("(2+3)*(4-1)", 15)]
    [InlineData("10/4", 2.5)]
    [InlineData("  7 - 2 ", 5)]
    public void CommonExpressions(string text, double expected) => Assert.Equal(expected, Ok(text), 10);

    // ────────── 常量与全角 ──────────

    [Fact]
    public void Constants_PiAndE()
    {
        Assert.Equal(Math.PI, Ok("pi"), 10);
        Assert.Equal(Math.PI, Ok("π"), 10);
        Assert.Equal(Math.PI, Ok("PI"), 10);
        Assert.Equal(Math.E, Ok("e"), 10);
        Assert.Equal(Math.PI * 2, Ok("pi*2"), 10);
    }

    [Theory]
    [InlineData("2×3", 6)]
    [InlineData("6÷2", 3)]
    [InlineData("（1＋2）×3", 9)]
    [InlineData("5－2", 3)]
    public void FullWidthAndImeOperators_AreAccepted(string text, double expected)
        => Assert.Equal(expected, Ok(text), 10);

    [Fact]
    public void ScientificNotation_WhenExponentActuallyFollows() => Assert.Equal(2000, Ok("2e3"));

    [Fact]
    public void LetterE_AfterNumberWithoutDigits_IsNotAnExponent()
    {
        // "2e" 里的 e 是常量 e ⇒ 裸的 "2e" 是"多余的内容"，不能被当成 2 静默算掉
        Assert.Equal("calc.expr.trailing", KeyOf("2e"));
        Assert.Equal(2 * Math.E, Ok("2*e"), 10);
    }

    // ────────── 千分位 ──────────

    [Theory]
    [InlineData("1,234+1", 1235)]
    [InlineData("1,234,567-1", 1234566)]
    public void ThousandsSeparators_AreAccepted(string text, double expected) => Assert.Equal(expected, Ok(text), 6);

    [Theory]
    [InlineData("1,23")]
    [InlineData("1,2345")]
    [InlineData("1.2.3")]
    [InlineData("1.")]
    public void MalformedNumbers_AreRejectedNotSilentlyRounded(string text)
        => Assert.Equal("calc.expr.badNumber", KeyOf(text));

    [Fact]
    public void LeadingComma_IsReportedAsUnsupportedCharacter()
    {
        // 逗号只在数字内部有意义；开头一个逗号是"没见过的符号"，说"数字写法无法识别"反而误导
        var error = Fail(",5");
        Assert.Equal("calc.expr.unsupportedChar", error.Key);
        Assert.Equal([","], ArgsOf(error));
    }

    // ────────── 百分号语义（计算器惯例，非纯数学） ──────────

    [Theory]
    [InlineData("200+10%", 220)]
    [InlineData("200-10%", 180)]
    [InlineData("200*10%", 20)]
    [InlineData("200/50%", 400)]
    [InlineData("50%", 0.5)]
    public void Percent_FollowsCalculatorConvention(string text, double expected)
        => Assert.Equal(expected, Ok(text), 10);

    [Fact]
    public void Percent_ChainedAddition_UsesEachIntermediateTotal()
    {
        // 逐次累加：200 → +10% ⇒ 220 → +10% ⇒ 242（与桌面计算器一致）
        Assert.Equal(242, Ok("200+10%+10%"), 10);
    }

    [Fact]
    public void Percent_BoundByMultiplicationPrecedence()
    {
        // "200+10%*2" 的右操作数是 (10%)*2 = 0.2 ⇒ 200.2，而不是 200+20*2
        Assert.Equal(200.2, Ok("200+10%*2"), 10);
    }

    // ────────── 错误路径：只给原因，绝不抛 ──────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("2+")]
    [InlineData("*3")]
    [InlineData("(1+2")]
    [InlineData("1+2)")]
    [InlineData("2 3")]
    [InlineData("@")]
    [InlineData("%")]
    public void InvalidInput_ReturnsReason(string text)
    {
        var error = Fail(text);
        Assert.False(string.IsNullOrWhiteSpace(error.Key), $"「{text}」失败却没给键");
        Assert.True(UiStrings.TryGet(error.Key, out _), $"「{text}」的键没登记在表里：{error.Key}");
    }

    [Fact]
    public void EmptyInput_ExplainsItself() => Assert.Equal("calc.expr.empty", KeyOf(""));

    [Fact]
    public void MissingCloseParen_SaysSo() => Assert.Equal("calc.expr.missingRParen", KeyOf("(1+2"));

    [Fact]
    public void TrailingOperator_SaysWhatIsMissing() => Assert.Equal("calc.expr.incomplete", KeyOf("2+"));

    [Fact]
    public void DivideByZero_IsNamedNotNaN()
    {
        Assert.Equal("calc.expr.divZero", KeyOf("1/0"));
        Assert.Equal("calc.expr.divZero", KeyOf("1/(3-3)"));
        // 0÷0 同样报"除数为 0"而不是"无定义"：用户按下去的动机是"除以了 0"，这条信息更可行动
        Assert.Equal("calc.expr.divZero", KeyOf("0/0"));
    }

    [Fact]
    public void ZeroToNegativePower_IsAlsoDivideByZero()
    {
        // 0^-1 数学上就是 1÷0，报"除数为 0"比"结果超出可表示范围"更可行动
        Assert.Equal("calc.expr.divZero", KeyOf("0^-1"));
    }

    [Fact]
    public void Overflow_IsReportedAsRange()
    {
        Assert.Equal("calc.expr.overflow", KeyOf("1e308*10"));
        Assert.Equal("calc.expr.overflow", KeyOf("10^400"));
    }

    [Fact]
    public void TooLong_IsBoundedAndNamed()
    {
        var error = Fail(new string('1', ExpressionEvaluator.MaxLength + 1));
        Assert.Equal("calc.expr.tooLong", error.Key);
        // 那句里的上限数字接的是这颗常量本身（⛔ 在表里抄一个看起来顺眼的数，✅WI-50 那颗"计数⛔ 是凭据"同一条界线）
        Assert.Equal([ExpressionEvaluator.MaxLength.ToString()], ArgsOf(error));
    }

    [Fact]
    public void DeepNesting_IsStoppedAtTheDepthLimit()
    {
        // 递归下降的递归深度＝括号层数；不设上限时这一串会把进程直接崩掉（栈溢出不可捕获）
        var inside = string.Concat(Enumerable.Repeat("(", ExpressionEvaluator.MaxDepth + 5)) + "1"
                   + string.Concat(Enumerable.Repeat(")", ExpressionEvaluator.MaxDepth + 5));
        Assert.True(inside.Length <= ExpressionEvaluator.MaxLength, "用例本身要落在长度上限内，否则测不到深度闸门");
        var error = Fail(inside);
        Assert.Equal("calc.expr.deepNest", error.Key);
        Assert.Equal([ExpressionEvaluator.MaxDepth.ToString()], ArgsOf(error));
    }

    [Fact]
    public void AnyGarbageInput_NeverThrows()
    {
        // 逐键求值路径：一次抛出＝一次崩溃弹窗。这里穷举单字符与短串，确保全部走"返回原因"。
        var samples = new[] { "(", ")", "%", "^", "*", "/", "+", "-", ".", ",", "e", "π", "２", "０^０", "1^", "()", "%%" };
        foreach (var s in samples)
        {
            var r = ExpressionEvaluator.Evaluate(s);
            Assert.False(r.Ok && double.IsNaN(r.Value), $"「{s}」返回了 NaN 却标记成功");
            Assert.False(r.Ok && double.IsInfinity(r.Value), $"「{s}」返回了无穷却标记成功");
            if (!r.Ok) Assert.True(UiStrings.TryGet(r.Error!.Key, out _), $"「{s}」的原因那颗键没登记：{r.Error!.Key}");
        }
    }

    // ────────── 显示格式 ──────────

    [Fact]
    public void Format_TrimsBinaryFloatingNoise()
    {
        // 0.1+0.2 的二值和是 0.30000000000000004；G15 把它收成 0.3
        Assert.Equal("0.3", Ok("0.1+0.2").ToString("G15", CultureInfo.InvariantCulture));
        Assert.Equal("0.3", ExpressionEvaluator.Format(Ok("0.1+0.2")));
    }

    [Theory]
    [InlineData("1000000", "1,000,000")]
    [InlineData("1234567.89", "1,234,567.89")]
    [InlineData("-4500", "-4,500")]
    [InlineData("2.5", "2.5")]
    [InlineData("1e30", "1E+30")]
    public void Format_GroupsThousandsAndRoundTrips(string text, string expected)
    {
        var shown = ExpressionEvaluator.Evaluate(text).Display;
        Assert.Equal(expected, shown);
        // 分节号能被自己的解析器吃回去 ⇒ "复制结果 → 粘回输入框"不断链
        Assert.True(ExpressionEvaluator.Evaluate(shown).Ok, $"显示串应可再解析：{shown}");
    }

    [Fact]
    public void Format_DropsTrailingZeroOfWholeNumbers()
    {
        Assert.Equal("5", ExpressionEvaluator.Format(5d));
        Assert.Equal("5", ExpressionEvaluator.Format(5.0d));
        Assert.Equal("0", ExpressionEvaluator.Format(0d));
        Assert.Equal("0", ExpressionEvaluator.Format(-0d));
    }
}

/// <summary>单位换算静态表测试：已知换算率、往返一致性、温度仿射、错误路径。</summary>
public sealed class UnitTablesTests
{
    private static decimal Convert(string category, string from, string to, decimal value)
    {
        Assert.True(UnitTables.TryConvert(category, from, to, value, out var result, out var error),
            $"换算应当成功：{value}{from}→{to} ⇒ {error}");
        return result;
    }

    [Fact]
    public void KnownLengthRates()
    {
        Assert.Equal(1609.344m, Convert(UnitTables.LengthKey, "mi", "m", 1m), 6);
        Assert.Equal(0.0254m, Convert(UnitTables.LengthKey, "in", "m", 1m), 8);
        Assert.Equal(500m, Convert(UnitTables.LengthKey, "li", "m", 1m), 6);
        Assert.Equal(2000m, Convert(UnitTables.LengthKey, "km", "m", 2m), 6);
        // 反向（大单位→小单位之外）也要成立：米→千米要缩
        Assert.Equal(2m, Convert(UnitTables.LengthKey, "m", "km", 2000m), 6);
    }

    [Fact]
    public void KnownMassRates()
    {
        Assert.Equal(0.45359237m, Convert(UnitTables.MassKey, "lb", "kg", 1m), 8);
        Assert.Equal(100m, Convert(UnitTables.MassKey, "jin", "liang", 10m), 6);   // 1 斤 = 10 两
        Assert.Equal(1000m, Convert(UnitTables.MassKey, "kg", "g", 1m), 6);
    }

    [Fact]
    public void KnownAreaRates()
    {
        Assert.Equal(10000m, Convert(UnitTables.AreaKey, "ha", "m2", 1m), 6);
        // 1 亩 = 2000/3 平方米；1 公顷 = 15 亩
        Assert.Equal(15m, Convert(UnitTables.AreaKey, "ha", "mu", 1m), 4);
    }

    [Fact]
    public void KnownVolumeAndSpeedRates()
    {
        Assert.Equal(3.785411784m, Convert(UnitTables.VolumeKey, "galus", "l", 1m), 8);
        Assert.Equal(1m / 3.6m, Convert(UnitTables.SpeedKey, "kmh", "mps", 1m), 6);
        Assert.Equal(0.5144444444m, Convert(UnitTables.SpeedKey, "kn", "mps", 1m), 8);
    }

    [Fact]
    public void Storage_IsBinaryBased()
    {
        Assert.Equal(1024m, Convert(UnitTables.StorageKey, "kb", "b", 1m), 6);
        Assert.Equal(1073741824m, Convert(UnitTables.StorageKey, "gb", "b", 1m), 6);
        Assert.Equal(8m, Convert(UnitTables.StorageKey, "b", "bit", 1m), 6);
    }

    [Theory]
    [InlineData(0d, 32d)]      // 冰点
    [InlineData(100d, 212d)]   // 沸点
    [InlineData(-40d, -40d)]   // 两标度唯一交点：只有仿射定义正确时才成立
    [InlineData(37d, 98.6d)]
    public void Temperature_IsAffineNotLinear(double celsius, double fahrenheit)
    {
        var got = Convert(UnitTables.TemperatureKey, "c", "f", (decimal)celsius);
        Assert.Equal(fahrenheit, (double)got, 4);
    }

    [Fact]
    public void Temperature_KelvinRoundTrip()
    {
        var k = Convert(UnitTables.TemperatureKey, "c", "k", 25m);
        Assert.Equal(298.15m, k, 6);
        Assert.Equal(25m, Convert(UnitTables.TemperatureKey, "k", "c", k), 4);
    }

    [Fact]
    public void EveryUnit_RoundTripsToItself()
    {
        foreach (var cat in UnitTables.Categories)
        foreach (var unit in cat.Units)
        {
            var back = Convert(cat.Key, unit.Key, unit.Key, 123.456m);
            Assert.Equal(123.456m, decimal.Round(back, 3));   // 同单位往返必须保持不变
        }
    }

    [Fact]
    public void EveryUnit_RoundTripsThroughBase()
    {
        foreach (var cat in UnitTables.Categories)
        foreach (var unit in cat.Units)
        {
            var there = Convert(cat.Key, unit.Key, cat.Units[0].Key, 7m);
            var back = Convert(cat.Key, cat.Units[0].Key, unit.Key, there);
            Assert.Equal(7m, decimal.Round(back, 4));   // 经基准量往返必须回到原值
        }
    }

    [Fact]
    public void Category_KeysAreUniqueAndUnitsAreNamed()
    {
        var keys = UnitTables.Categories.Select(c => c.Key).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        foreach (var cat in UnitTables.Categories)
        {
            // 类别与单位的"念法"交的是那颗键（批次 WI-55a／P-182b）：这里钉的是"键真在表里"，
            // ⛔ 回到"非空字符串"那一版——那会把成品字重新当成合法形状放回来。
            Assert.True(UiStrings.TryGet(cat.LabelKey, out _), $"{cat.Key} 的类别名没进表：{cat.LabelKey}");
            Assert.True(cat.Units.Count >= 2, $"{cat.Key} 至少要有两个单位才谈得上换算");
            var unitKeys = cat.Units.Select(u => u.Key).ToList();
            Assert.Equal(unitKeys.Count, unitKeys.Distinct().Count());
            foreach (var unit in cat.Units)
                Assert.True(UiStrings.TryGet(unit.LabelKey, out _), $"{unit.Key} 的单位名没进表：{unit.LabelKey}");
        }
    }

    [Fact]
    public void ExactlyOneBaseUnitPerCategory()
    {
        foreach (var cat in UnitTables.Categories)
        {
            var bases = cat.Units.Count(u => u.ToBase == 1m && u.BaseOffset == 0m);
            Assert.Equal(1, bases);
        }
    }

    [Fact]
    public void UnknownInputs_ReturnReasonNotException()
    {
        // 钉的是**哪颗键**（批次 WI-55a）：⛔ 钉屏幕上那句话的中文——措辞一改就红，而红得毫无信息量。
        Assert.False(UnitTables.TryConvert("nope", "m", "km", 1m, out _, out var e1));
        Assert.Equal("calc.convert.noCategory", e1!.Key);
        Assert.False(UnitTables.TryConvert(UnitTables.LengthKey, "zz", "km", 1m, out _, out var e2));
        Assert.Equal("calc.convert.badUnit", e2!.Key);
        Assert.False(UnitTables.TryConvert(null, "m", "km", 1m, out _, out _));
    }

    /// <summary>
    /// 合法 decimal（<c>1e28</c> 在 7.9e28 的量程里）乘上换算率或除以小于 1 的换算率会越过 decimal 上界
    /// （片831）：旧码的乘/除都不设防，<c>OverflowException</c> 从 <c>RecalcUnit</c> 的逐键回调里穿出去
    /// （全局兜底记 ERROR、结果格停在上一笔旧数）。<c>TryConvert</c> 的契约写着「不抛异常」，这一格必须
    /// 回 false＋兜底键，结果归零。
    /// </summary>
    [Theory]
    [InlineData(UnitTables.LengthKey, "km", "mm", "10000000000000000000000000000")]    // 1e28 × 1000
    [InlineData(UnitTables.LengthKey, "m", "mm", "10000000000000000000000000000")]     // 1e28 ÷ 0.001
    [InlineData(UnitTables.MassKey, "t", "kg", "-10000000000000000000000000000")]      // 负向 × 1000
    public void ValidNumberWhoseConversionOverflows_IsRefusedNotThrown(string category, string from, string to, string raw)
    {
        var value = decimal.Parse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
        Assert.False(UnitTables.TryConvert(category, from, to, value, out var result, out var error));
        Assert.Equal(0m, result);
        Assert.Equal("calc.convert.failed", error!.Key);
    }

    [Fact]
    public void Format_TrimsDecimalTailFromFractionalFactors()
    {
        // 表里 5/9 这类分数在 decimal 下有 28 位尾巴；显示必须收干净
        // （100℃ 转 ℉ 是 212，不是 212.0000000000000000000000000）
        Assert.Equal("212", UnitTables.Format(Convert(UnitTables.TemperatureKey, "c", "f", 100m)));
        Assert.StartsWith("0.310685", UnitTables.Format(Convert(UnitTables.LengthKey, "li", "mi", 1m)));
        Assert.Equal("1609.344", UnitTables.Format(Convert(UnitTables.LengthKey, "mi", "m", 1m)));
    }
}
