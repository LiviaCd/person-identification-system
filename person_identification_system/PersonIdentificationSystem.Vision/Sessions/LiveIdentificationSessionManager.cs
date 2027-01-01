using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Vision.Sessions;

/// <summary>
/// Runs three activities per session. The capture loop reads the video source at its own speed
/// and publishes every frame for the preview. The detection loop takes only the newest frame and
/// locates every face in it. Identification, which is much slower, runs beside it for one face at
/// a time, so neither the video nor the face positions wait for it. Sessions live only in memory.
///
/// History rows are limited to one per person per <see cref="HistoryInterval"/>, so the short
/// identification interval does not flood <c>IdentificationAttempts</c>.
/// </summary>
public sealed class LiveIdentificationSessionManager(
    IVideoFrameSourceFactory frameSourceFactory,
    IFaceLocator faceLocator,
    TrackIdentifier identifier,
    ILogger<LiveIdentificationSessionManager> logger) : ILiveIdentificationSessionManager, IDisposable
{
    private static readonly TimeSpan DetectionInterval = TimeSpan.FromMilliseconds(40);
    private static readonly TimeSpan HistoryInterval = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan SlowFrameRead = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(5);

    private readonly ConcurrentDictionary<Guid, Session> _sessions = new();

    // One gate per camera: opening a source takes seconds, and until then the session is not listed.
    private readonly ConcurrentDictionary<Guid, object> _cameraGates = new();

    public Guid StartSession(string videoSource, Guid? cameraId = null, string? label = null, Guid organizationId = default)
    {
        if (cameraId is not { } id)
        {
            return OpenSession(videoSource, null, label, organizationId);
        }

        // A camera is connected to once: whoever asks while it is opening waits and gets the same session.
        lock (_cameraGates.GetOrAdd(id, _ => new object()))
        {
            return FindRunningSession(id) ?? OpenSession(videoSource, id, label, organizationId);
        }
    }

    private Guid OpenSession(string videoSource, Guid? cameraId, string? label, Guid organizationId)
    {
        var frameSource = frameSourceFactory.Open(videoSource);

        var sessionId = Guid.NewGuid();
        var session = new Session(frameSource, new CancellationTokenSource(), DateTimeOffset.UtcNow, new FaceTracker(logger), label ?? CameraLabel.From(videoSource), cameraId, organizationId);
        _sessions[sessionId] = session;

        session.LoopTask = Task.Run(() => RunSessionAsync(sessionId, session));

        return sessionId;
    }

    private async Task RunSessionAsync(Guid sessionId, Session session)
    {
        // Holds only the newest frame: older ones are dropped while recognition is busy.
        var pending = Channel.CreateBounded<CapturedFrame>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest });
        var token = session.Cts.Token;

        // Reading blocks, so capture gets its own thread.
        var capture = Task.Factory.StartNew(
            () => RunCaptureLoop(session, pending.Writer, token),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

        try
        {
            await RunRecognitionLoopAsync(session, pending.Reader, token);
            await capture; // surfaces capture errors
        }
        catch (OperationCanceledException)
        {
            // Expected when StopSession cancels the token.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Live identification session {SessionId} stopped unexpectedly", sessionId);
            session.ErrorMessage = ex.Message;
            await session.Cts.CancelAsync();
        }
        finally
        {
            // The source is released only after the capture loop has stopped reading from it.
            await capture.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            session.FrameSource.Dispose();
            session.CompleteFrames();
            session.IsRunning = false;
        }
    }

    private void RunCaptureLoop(Session session, ChannelWriter<CapturedFrame> pending, CancellationToken cancellationToken)
    {
        var frameInterval = session.FrameSource.FrameInterval;
        var clock = Stopwatch.StartNew();
        var nextFrameDue = TimeSpan.Zero;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var readStarted = clock.Elapsed;
                if (!session.FrameSource.TryReadFrame(out var frame))
                {
                    break; // end of stream (e.g. a video file finished)
                }

                var readTime = clock.Elapsed - readStarted;
                if (readTime > SlowFrameRead)
                {
                    logger.LogInformation("Timing: reading a video frame took {ElapsedMs:F0} ms", readTime.TotalMilliseconds);
                }

                session.PublishFrame(frame.JpegBytes);
                pending.TryWrite(new CapturedFrame(frame.Raw, DateTimeOffset.UtcNow));

                if (frameInterval is { } interval)
                {
                    nextFrameDue += interval;
                    var wait = nextFrameDue - clock.Elapsed;
                    if (wait > TimeSpan.Zero)
                    {
                        cancellationToken.WaitHandle.WaitOne(wait);
                    }
                }
            }
        }
        finally
        {
            pending.TryComplete();
        }
    }

    private async Task RunRecognitionLoopAsync(Session session, ChannelReader<CapturedFrame> pending, CancellationToken cancellationToken)
    {
        var identification = Task.CompletedTask;

        try
        {
            while (await pending.WaitToReadAsync(cancellationToken))
            {
                if (!pending.TryRead(out var captured))
                {
                    continue;
                }

                var (frame, capturedAt) = captured;
                var elapsed = Stopwatch.StartNew();
                session.Tracker.Update(await faceLocator.DetectFacesAsync(frame, cancellationToken), capturedAt);
                session.LatestFaces = session.Tracker.Visible(frame.Width, frame.Height);
                session.LatestResultAtUtc = DateTimeOffset.UtcNow;
                session.LatestCapturedAtUtc = capturedAt;
                session.FramesProcessedCount++;

                logger.LogDebug(
                    "Live frame with {FaceCount} face(s) processed in {ElapsedMs} ms",
                    session.LatestFaces.Count, elapsed.ElapsedMilliseconds);

                if (identification.IsCompleted)
                {
                    await identification; // surfaces its errors

                    var request = session.Tracker.NextToIdentify(
                        DateTimeOffset.UtcNow, face => FaceQuality.IsGoodEnough(frame, face));
                    identifier.ReportHidden(
                        frame, session.Tracker, session.HistoryThrottle, session.Camera, session.CameraId, session.OrganizationId);

                    if (request is not null)
                    {
                        identification = Task.Run(
                            () => identifier.IdentifyAsync(
                                frame, session.Tracker, request, session.HistoryThrottle, session.Camera, session.CameraId, session.OrganizationId, cancellationToken),
                            cancellationToken);
                    }
                }

                var wait = DetectionInterval - elapsed.Elapsed;
                if (wait > TimeSpan.Zero)
                {
                    await Task.Delay(wait, cancellationToken);
                }
            }

            await identification;
        }
        finally
        {
            // Never leave identification running after the session has ended.
            await identification.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    public LiveSessionSnapshot? GetSnapshot(Guid sessionId)
    {
        if (!_sessions.TryGetValue(sessionId, out var session))
        {
            return null;
        }

        return new LiveSessionSnapshot(
            sessionId,
            session.IsRunning,
            session.ErrorMessage,
            session.StartedAtUtc,
            session.FramesProcessedCount,
            session.LatestFrame is not null,
            session.LatestFaces,
            session.LatestResultAtUtc,
            session.LatestCapturedAtUtc is { } captured ? (DateTimeOffset.UtcNow - captured).TotalMilliseconds : 0);
    }

    public byte[]? GetLatestFrame(Guid sessionId) =>
        _sessions.TryGetValue(sessionId, out var session) ? session.LatestFrame : null;

    public async IAsyncEnumerable<byte[]> StreamFramesAsync(
        Guid sessionId,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (!_sessions.TryGetValue(sessionId, out var session))
        {
            yield break;
        }

        while (await session.NextFrame.WaitAsync(cancellationToken) is { } jpeg)
        {
            yield return jpeg;
        }
    }

    public Guid? FindOrganization(Guid sessionId) =>
        _sessions.TryGetValue(sessionId, out var session) ? session.OrganizationId : null;

    public Guid? FindRunningSession(Guid cameraId) =>
        _sessions.FirstOrDefault(s => s.Value.CameraId == cameraId && s.Value.IsRunning) is { Value: not null } found
            ? found.Key
            : null;

    public int StopSessionsOfCamera(Guid cameraId)
    {
        var stopped = 0;
        foreach (var (sessionId, session) in _sessions.ToList())
        {
            if (session.CameraId == cameraId && StopSession(sessionId))
            {
                stopped++;
            }
        }

        return stopped;
    }

    public bool StopSession(Guid sessionId)
    {
        if (!_sessions.TryRemove(sessionId, out var session))
        {
            return false;
        }

        session.Cts.Cancel();

        // Wait so the camera is free before a new session tries to open it. If a read hangs
        // (e.g. a dead network stream), the session task still releases the source later.
        if (session.LoopTask.Wait(StopTimeout))
        {
            session.Cts.Dispose();
        }

        return true;
    }

    public void Dispose()
    {
        foreach (var sessionId in _sessions.Keys.ToList())
        {
            StopSession(sessionId);
        }
    }

    private sealed record CapturedFrame(RawImageFrame Raw, DateTimeOffset CapturedAtUtc);

    private sealed class Session(IVideoFrameSource frameSource, CancellationTokenSource cts, DateTimeOffset startedAtUtc, FaceTracker tracker, string camera, Guid? cameraId, Guid organizationId)
    {
        private volatile TaskCompletionSource<byte[]?> _nextFrame = NewFrameSignal();

        public Guid OrganizationId { get; } = organizationId;

        public IVideoFrameSource FrameSource { get; } = frameSource;

        public CancellationTokenSource Cts { get; } = cts;

        public DateTimeOffset StartedAtUtc { get; } = startedAtUtc;

        public Task LoopTask { get; set; } = Task.CompletedTask;

        public bool IsRunning { get; set; } = true;

        public string? ErrorMessage { get; set; }

        public int FramesProcessedCount { get; set; }

        public byte[]? LatestFrame { get; private set; }

        /// <summary>Completes with the next captured frame, or null once the session has ended.</summary>
        public Task<byte[]?> NextFrame => _nextFrame.Task;

        public IReadOnlyList<TrackedFaceDto> LatestFaces { get; set; } = [];

        public FaceTracker Tracker { get; } = tracker;

        public string Camera { get; } = camera;

        public Guid? CameraId { get; } = cameraId;

        public AttemptLogThrottle HistoryThrottle { get; } = new(HistoryInterval);

        public DateTimeOffset? LatestResultAtUtc { get; set; }

        public DateTimeOffset? LatestCapturedAtUtc { get; set; }

        public void PublishFrame(byte[] jpeg)
        {
            LatestFrame = jpeg;
            var current = _nextFrame;
            _nextFrame = NewFrameSignal();
            current.TrySetResult(jpeg);
        }

        public void CompleteFrames() => _nextFrame.TrySetResult(null);

        private static TaskCompletionSource<byte[]?> NewFrameSignal() =>
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
