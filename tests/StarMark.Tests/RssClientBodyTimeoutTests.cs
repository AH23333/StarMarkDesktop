#nullable enable
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Integrations.Feed;
using Xunit;

namespace StarMark.Tests;

public sealed class RssClientBodyTimeoutTests
{
    private sealed class HeaderThenStallHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new StallStream()) });
    }

    private sealed class StallStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => new(Task.Delay(Timeout.Infinite, cancellationToken).ContinueWith(_ => 0, cancellationToken));
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => Task.Delay(Timeout.Infinite, cancellationToken).ContinueWith(_ => 0, cancellationToken);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Fact]
    public async Task BodyStall_UsesClientTimeout_AndReportsTimeoutFailure()
    {
        using var http = new HttpClient(new HeaderThenStallHandler()) { Timeout = TimeSpan.FromMilliseconds(200) };
        using var client = new RssClient(http);
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var result = await client.FetchAsync("https://example.com/feed.xml", null, null, guard.Token);

        Assert.Equal(RssFetchStatus.Failure, result.Status);
        Assert.NotNull(result.Error);
        Assert.Equal("rss.fetch.err.timeout", result.Error!.Key);
    }
}