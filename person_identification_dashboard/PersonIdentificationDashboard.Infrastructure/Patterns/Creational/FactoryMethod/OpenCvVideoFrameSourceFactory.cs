using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;

public sealed class OpenCvVideoFrameSourceFactory : IVideoFrameSourceFactory
{
    // The order matters: the network stream creator accepts whatever the others did not.
    private static readonly VideoSourceCreator[] Creators =
        [new CameraSourceCreator(), new VideoFileSourceCreator(), new NetworkStreamSourceCreator()];

    public static VideoSourceCreator CreatorFor(string source) => Creators.First(c => c.CanOpen(source));

    public IVideoFrameSource Open(string source) => CreatorFor(source).Open(source);
}
