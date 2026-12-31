using System.Globalization;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

/// <summary>
/// Builds the URL of a network camera from the fields of the form, so nobody has to write it by hand.
/// The user name and password are escaped, so characters such as @ or : can be part of them.
/// </summary>
public static class CameraSourceInput
{
    public const int RtspPort = 554;
    public const int HttpPort = 8080;
    public const string RtspPath = "stream";
    public const string HttpPath = "video";

    /// <summary>
    /// False when the fields cannot make a URL. With every field empty the URL is null: the camera keeps its source.
    /// </summary>
    public static bool TryBuildUrl(
        CameraKind kind, string? host, string? port, string? path, string? userName, string? password,
        out string? url, out string? error)
    {
        url = null;
        error = null;

        if (new[] { host, port, path, userName, password }.All(string.IsNullOrWhiteSpace))
        {
            return true;
        }

        var cleanHost = host?.Trim() ?? string.Empty;
        var hostType = Uri.CheckHostName(cleanHost);
        if (hostType == UriHostNameType.Unknown)
        {
            error = cleanHost.Length == 0
                ? "Enter the IP address of the camera, or leave every source field empty to keep the source."
                : "Enter only the IP address or host name, without http://, port or path.";
            return false;
        }

        var rtsp = kind == CameraKind.Rtsp;
        var number = rtsp ? RtspPort : HttpPort;
        if (!string.IsNullOrWhiteSpace(port)
            && (!int.TryParse(port.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out number) || number is < 1 or > 65535))
        {
            error = "The port is a number from 1 to 65535.";
            return false;
        }

        if (string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(password))
        {
            error = "A password needs a user name.";
            return false;
        }

        var credentials = string.IsNullOrEmpty(userName)
            ? string.Empty
            : $"{Uri.EscapeDataString(userName.Trim())}:{Uri.EscapeDataString(password ?? string.Empty)}@";
        var address = hostType == UriHostNameType.IPv6 ? $"[{cleanHost.Trim('[', ']')}]" : cleanHost;
        var route = string.IsNullOrWhiteSpace(path) ? (rtsp ? RtspPath : HttpPath) : path.Trim().TrimStart('/');

        url = $"{(rtsp ? "rtsp" : "http")}://{credentials}{address}:{number}/{route}";
        return true;
    }
}
