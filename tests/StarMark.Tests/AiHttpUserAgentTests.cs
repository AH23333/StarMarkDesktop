#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using StarMark.Integrations.Ai;
using Xunit;

namespace StarMark.Tests;

/// <summary>
/// 片356·P-311 第四刀的传输层半刀：<see cref="AiHttp"/> 默认 User-Agent。
/// <para>起因是实锤过的故障形态：.NET HttpClient 出门<b>不带 UA</b>，而 Cloudflare 前置的
/// OpenAI 兼容端点（Bailu 这类）把无名客户端 403/1010 拦在门外——应用侧一切配置正确，
/// 到得了网关、进不了模型，界面上只看得见一句 403。这一族钉两件事：①默认带上
/// （浏览器形＋StarMarkDesktop 标识的复合串，对 Bailu 实测 200）；②调用方已给 UA 时不覆盖
/// ——默认只兜「没有」的那一途，不是抢别人的表态。</para>
/// <para><b>断言的是线上原始字节里那一行</b>，不是 <c>HttpRequestHeaders</c> 的解析表示：
/// UA 是已知头，.NET 会把长串解析成产品/注释分段存，从集合侧拼回来会看到逗号——
/// 而这道门要守的是「Cloudflare 看到什么」，只有 raw TCP 上那半行才作数。</para>
/// </summary>
public sealed class AiHttpUserAgentTests
{
    /// <summary>起一只一次性 TCP 桩：收完请求头（POST 连 Content-Length 的体一起收干）回一句 200，
    /// 把线上那一行 <c>User-Agent:</c> 的值整段交回来。</summary>
    private static async Task<string?> CaptureWireUserAgentAsync(Func<int, Task<AiTransport>> send)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var capture = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            using var stream = client.GetStream();
            var received = new StringBuilder();
            var buffer = new byte[8192];
            // 头收到空行为止；POST 的体按 Content-Length 收干再回——半途回包会让发送侧撞上连接重置
            while (received.ToString().IndexOf("\r\n\r\n", StringComparison.Ordinal) < 0)
            {
                var got = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (got == 0) break;
                received.Append(Encoding.ASCII.GetString(buffer, 0, got));
            }
            var all = received.ToString();
            var headEnd = all.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (headEnd < 0) return null;
            var head = all[..headEnd];
            var body = all[(headEnd + 4)..];
            var contentLength = 0;
            foreach (var line in head.Split(new[] { "\r\n" }, StringSplitOptions.None))
            {
                var colon = line.IndexOf(':');
                if (colon > 0 && line[..colon].Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                    contentLength = int.Parse(line[(colon + 1)..].Trim());
            }
            while (body.Length < contentLength)
            {
                var got = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (got == 0) break;
                body += Encoding.ASCII.GetString(buffer, 0, got);
            }
            var reply = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
            await stream.WriteAsync(reply, 0, reply.Length);
            foreach (var line in head.Split(new[] { "\r\n" }, StringSplitOptions.None))
            {
                if (!line.StartsWith("User-Agent:", StringComparison.OrdinalIgnoreCase)) continue;
                return line["User-Agent:".Length..].Trim();
            }
            return null;
        });
        try
        {
            var transport = await send(port);
            Assert.True(transport.Succeeded, "桩没接住这一发：" + transport.Status);
            return await capture;
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public async Task DefaultUserAgentRidesAlongOnTheWireOnEveryPost()
    {
        var ua = await CaptureWireUserAgentAsync(port => AiHttp.PostAsync(new HttpClient(),
            $"http://127.0.0.1:{port}/v1/chat/completions", "{}",
            new Dictionary<string, string> { ["Authorization"] = "Bearer k" }, 5, CancellationToken.None));
        Assert.Equal(AiHttp.DefaultUserAgent, ua);
        // 复合串两半都在：过墙的那半（浏览器形）＋表明身份的那半（服务方看日志认得出这是桌面应用）
        Assert.Contains("Mozilla/5.0", ua);
        Assert.Contains("StarMarkDesktop", ua);
    }

    [Fact]
    public async Task GetCarriesTheSameDefaultUserAgent()
    {
        var ua = await CaptureWireUserAgentAsync(port => AiHttp.GetAsync(new HttpClient(),
            $"http://127.0.0.1:{port}/v1/models", null, 5, CancellationToken.None));
        Assert.Equal(AiHttp.DefaultUserAgent, ua);
    }

    [Fact]
    public async Task CallerSuppliedUserAgentIsNeverOverridden()
    {
        var ua = await CaptureWireUserAgentAsync(port => AiHttp.PostAsync(new HttpClient(),
            $"http://127.0.0.1:{port}/v1/chat/completions", "{}",
            new Dictionary<string, string>
            {
                ["Authorization"] = "Bearer k",
                ["User-Agent"] = "MyCustomAgent/9",
            }, 5, CancellationToken.None));
        Assert.Equal("MyCustomAgent/9", ua);
    }
}
