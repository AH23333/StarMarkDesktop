#nullable enable
using StarMark.Abstractions.Ai;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片892：<see cref="AiSettings.IsLocalHost"/> 只该把真正的本机回环地址当本机。
/// 明文豁免与免 Key 豁免都挂在这颗判据上——DNS 名以 "127." 开头
/// （如 127.attacker.example）不是环回地址，不能借前缀白拿明文豁免。
/// </summary>
public sealed class AiLocalHostGateTests
{
    [Theory]
    [InlineData("http://127.attacker.example/v1")]
    [InlineData("http://127.0.0.1.evil.example/v1")]
    public void PrefixOnlyLookalikeHost_IsNotLocalAndCannotSkipHttps(string url)
    {
        Assert.False(AiSettings.IsLocalHost(url));
        var settings = new AiSettings(
            Enabled: true, Provider: AiProviderKind.OpenAiCompatible, Model: "m",
            ApiKey: "sk-secret", BaseUrl: url);
        Assert.Equal("ai.problem.insecureUrl", settings.Problem()!.Key);
    }

    [Theory]
    [InlineData("http://127.0.0.1:1234/v1")]
    [InlineData("http://127.0.0.2:11434")]
    [InlineData("http://127.255.255.254")]
    [InlineData("http://[::1]:1234/v1")]
    [InlineData("http://localhost:11434")]
    public void RealLoopbackHosts_StayLocal(string url)
        => Assert.True(AiSettings.IsLocalHost(url));
}