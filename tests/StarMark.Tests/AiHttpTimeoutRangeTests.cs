#nullable enable
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Integrations.Ai;
using Xunit;

namespace StarMark.Tests;

public sealed class AiHttpTimeoutRangeTests
{
    private sealed class OkHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") });
    }

    [Fact]
    public async Task MaxTimeout_IsClamped_InsteadOfOutOfRange()
    {
        using var http = new HttpClient(new OkHandler());

        var transport = await AiHttp.PostAsync(http, "http://example.invalid/v1/chat", "{}", null, int.MaxValue, CancellationToken.None);

        Assert.True(transport.Succeeded);
        Assert.Equal(200, transport.Status);
    }
}