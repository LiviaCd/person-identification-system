namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

/// <summary>What the map picker needs: which inputs hold the coordinates and where to look first.</summary>
public sealed record MapPickerModel(string LatitudeInputId, string LongitudeInputId, double CenterLatitude, double CenterLongitude, bool HasPosition)
{
    /// <summary>Where the map opens when nothing else tells: Chisinau.</summary>
    public const double FallbackLatitude = 47.0105;
    public const double FallbackLongitude = 28.8638;

    public static MapPickerModel For(string latitudeInputId, string longitudeInputId, double? latitude, double? longitude, IEnumerable<(double? Latitude, double? Longitude)> others)
    {
        if (latitude is { } lat && longitude is { } lon)
        {
            return new MapPickerModel(latitudeInputId, longitudeInputId, lat, lon, true);
        }

        var near = others.FirstOrDefault(o => o.Latitude is not null && o.Longitude is not null);
        return near.Latitude is { } nearLat && near.Longitude is { } nearLon
            ? new MapPickerModel(latitudeInputId, longitudeInputId, nearLat, nearLon, false)
            : new MapPickerModel(latitudeInputId, longitudeInputId, FallbackLatitude, FallbackLongitude, false);
    }
}
