using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Infrastructure.Video;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;

// Factory Method: VideoSourceCreator holds what is common to opening any source, and each
// subclass decides which frame source to create.

public abstract class VideoSourceCreator
{
    /// <summary>Whether this creator handles the given source.</summary>
    public abstract bool CanOpen(string source);

    public IVideoFrameSource Open(string source)
    {
        var frameSource = CreateSource(source);
        if (!frameSource.IsOpened)
        {
            frameSource.Dispose();
            throw new VideoSourceNotAvailableException(source);
        }

        return frameSource;
    }

    /// <summary>The factory method.</summary>
    protected abstract OpenCvVideoFrameSource CreateSource(string source);
}
