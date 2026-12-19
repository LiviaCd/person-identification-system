namespace PersonIdentificationDashboard.Application.Identification;

/// <summary>A name for a video source that is safe to show and store: stream URLs often carry a password.</summary>
public static class CameraLabel
{
    public static string From(string videoSource)
    {
        var source = videoSource.Trim();
        if (int.TryParse(source, out var index))
        {
            return $"camera {index}";
        }

        if (Uri.TryCreate(source, UriKind.Absolute, out var uri) && !uri.IsFile)
        {
            // Authority has no user name or password, and the query (often a token) is left out.
            return $"{uri.Scheme}://{uri.Authority}{uri.AbsolutePath}";
        }

        return Path.GetFileName(source);
    }
}
