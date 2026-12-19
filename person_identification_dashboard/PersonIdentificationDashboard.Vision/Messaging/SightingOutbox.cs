using System.Threading.Channels;
using PersonIdentificationDashboard.Contracts.Vision;

namespace PersonIdentificationDashboard.Vision.Messaging;

/// <summary>
/// Sightings waiting for the broker. Held in memory: a restart of Vision during a broker outage
/// loses them, and so does an outage long enough to fill the buffer.
/// </summary>
public sealed class SightingOutbox : ISightingOutbox
{
    private readonly Channel<SightingRecorded> _sightings = Channel.CreateBounded<SightingRecorded>(
        new BoundedChannelOptions(10_000) { FullMode = BoundedChannelFullMode.DropOldest });

    public ChannelReader<SightingRecorded> Sightings => _sightings.Reader;

    public void Add(SightingRecorded sighting) => _sightings.Writer.TryWrite(sighting);
}
