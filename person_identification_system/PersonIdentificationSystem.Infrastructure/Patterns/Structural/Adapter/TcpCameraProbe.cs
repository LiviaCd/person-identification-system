using System.Net.Sockets;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Infrastructure.Patterns.Structural.Adapter;

/// <summary>Adapter: makes <see cref="TcpClient"/> answer "can this RTSP camera be reached?" by opening its port.</summary>
public sealed class TcpCameraProbe : ICameraProbe
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    public CameraKind Kind => CameraKind.Rtsp;

    public async Task<CameraProbeResult> CheckAsync(string address, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri))
        {
            return new CameraProbeResult(false, "The address is not a valid URL.");
        }

        var port = uri.Port > 0 ? uri.Port : uri.Scheme == "rtsps" ? 322 : 554;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(uri.Host, port, timeout.Token);
            return new CameraProbeResult(true);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new CameraProbeResult(false, "The camera did not answer in time.");
        }
        catch (Exception ex) when (ex is SocketException or IOException)
        {
            return new CameraProbeResult(false, "The camera could not be reached.");
        }
    }
}
