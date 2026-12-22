#nullable enable
using Xunit;
using static StarMark.Tests.SourceGate;

namespace StarMark.Tests;

/// <summary>
/// 识字换语言重试成功后，回报的生效语言必须取引擎实际回报的 <c>EngineLanguage</c>，
/// 而不是重试请求的 tag；否则语言标签与实际识别语言会分岔（与首轮路径 :76 的口径也不一致）。
/// </summary>
public sealed class OcrPipelineLanguageFallbackTests
{
    [Fact]
    public void SwappedLanguage_ComesFromEngineReportedLanguage_WithRequestedTagFallback()
    {
        var text = ReadRepoFile("src/StarMark.Core/Ocr/OcrPipeline.cs");

        Assert.Contains("(alt.EngineLanguage ?? tag, altText, altChars, true)", text, System.StringComparison.Ordinal);
        Assert.DoesNotContain("(usedLanguage, text, chars, swapped) = (tag, altText, altChars, true)", text, System.StringComparison.Ordinal);
    }
}