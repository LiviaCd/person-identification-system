using System.Net;
using System.Net.Sockets;
using PersonIdentificationSystem.Infrastructure.Patterns.Structural.Adapter;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class CameraProbeTests
{
    [Fact]
    public async Task The_file_adapter_finds_an_existing_file_and_misses_another()
    {
        var path = Path.GetTempFileName();
        try
        {
            Assert.True((await new FileCameraProbe().CheckAsync(path, default)).Reachable);
            Assert.False((await new FileCameraProbe().CheckAsync(path + ".missing", default)).Reachable);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task The_tcp_adapter_reaches_an_open_port_and_not_a_closed_one()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        Assert.True((await new TcpCameraProbe().CheckAsync($"rtsp://127.0.0.1:{port}/live", default)).Reachable);

        listener.Stop();
        var closed = await new TcpCameraProbe().CheckAsync($"rtsp://127.0.0.1:{port}/live", default);

        Assert.False(closed.Reachable);
        Assert.DoesNotContain("127.0.0.1", closed.Message);
    }

    [Fact]
    public async Task The_http_adapter_reports_the_status_code_without_the_address()
    {
        var probe = new HttpCameraProbe(new HttpClient(new FixedHandler(HttpStatusCode.Unauthorized)));

        var result = await probe.CheckAsync("http://user:secret@cam.local/live", default);

        Assert.False(result.Reachable);
        Assert.Equal("The camera answered with HTTP 401.", result.Message);
        Assert.True((await new HttpCameraProbe(new HttpClient(new FixedHandler(HttpStatusCode.OK))).CheckAsync("http://cam.local/live", default)).Reachable);
    }

    [Fact]
    public async Task The_http_adapter_sends_the_credentials_of_the_url_as_basic_authentication()
    {
        var handler = new FixedHandler(HttpStatusCode.OK);

        await new HttpCameraProbe(new HttpClient(handler)).CheckAsync("http://ana:p%40ss@cam.local:8080/video", default);

        var request = Assert.Single(handler.Requests);
        Assert.Equal("Basic", request.Headers.Authorization!.Scheme);
        Assert.Equal("ana:p@ss", System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization.Parameter!)));
        Assert.Equal("http://cam.local:8080/video", request.RequestUri!.ToString());
    }

    private sealed class FixedHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(status));
        }
    }
}
