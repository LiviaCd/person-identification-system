using System.Collections.Concurrent;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PersonIdentificationDashboard.Application.Common.Exceptions;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Application.Identification;
using PersonIdentificationDashboard.Application.Identification.Commands.IdentifyPersonFromRawFrame;
using PersonIdentificationDashboard.Application.LiveIdentification;

namespace PersonIdentificationDashboard.Infrastructure.Video;

/// <summary>
/// Samples a video source on a fixed interval and runs each sampled frame through the same
/// identification/matching/logging logic used for single-photo identification (via
/// <see cref="IdentifyPersonFromRawFrameCommand"/>, which skips the JPEG round trip a photo
/// upload needs since the frame is already decoded). Sessions live only in memory: a
/// background <see cref="Task"/> per session reads frames in a loop and a request thread polls
/// <see cref="GetSnapshot"/>/<see cref="GetLatestFrame"/> for the result.
///
/// Each sampled identification still runs through the normal MediatR pipeline, so every
/// sampled frame (matched or not) is written to <c>IdentificationAttempts</c> exactly like a
/// single-photo identification would be -- a live session run for a long time will keep adding
/// rows at roughly one per <see cref="IdentificationInterval"/>.
/// </summary>
public sealed class LiveIdentificationSessionManager(
    IVideoFrameSourceFactory frameSourceFactory,
    IServiceScopeFactory scopeFactory,
    ILogger<LiveIdentificationSessionManager> logger) : ILiveIdentificationSessionManager, IDisposable
{
    private static readonly TimeSpan IdentificationInterval = TimeSpan.FromSeconds(1);

    private readonly ConcurrentDictionary<Guid, Session> _sessions = new();

    public Guid StartSession(string videoSource)
    {
        var frameSource = frameSourceFactory.Open(videoSource);

        var sessionId = Guid.NewGuid();
        var cts = new CancellationTokenSource();
        var session = new Session(frameSource, cts, DateTimeOffset.UtcNow);
        _sessions[sessionId] = session;

        session.LoopTask = Task.Run(() => RunLoopAsync(sessionId, session, cts.Token));

        return sessionId;
    }

    private async Task RunLoopAsync(Guid sessionId, Session session, CancellationToken cancellationToken)
    {
        var lastIdentifiedAt = DateTimeOffset.MinValue;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (!session.FrameSource.TryReadFrame(out var frame))
                {
                    break; // end of stream (e.g. a video file finished)
                }

                session.LatestFrame = frame.JpegBytes;

                var now = DateTimeOffset.UtcNow;
                if (now - lastIdentifiedAt >= IdentificationInterval)
                {
                    lastIdentifiedAt = now;
                    await IdentifyFrameAsync(session, frame.Raw, cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when StopSession cancels the token.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Live identification session {SessionId} stopped unexpectedly", sessionId);
            session.ErrorMessage = ex.Message;
        }
        finally
        {
            session.IsRunning = false;
        }
    }

    private async Task IdentifyFrameAsync(Session session, RawImageFrame rawFrame, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        try
        {
            var result = await sender.Send(new IdentifyPersonFromRawFrameCommand(rawFrame), cancellationToken);
            session.LatestResult = result;
            session.LatestResultAtUtc = DateTimeOffset.UtcNow;
        }
        catch (FaceNotDetectedException)
        {
            // Most sampled frames won't have a clear, detectable face; just skip this tick.
        }

        session.FramesProcessedCount++;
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
            session.LatestResult,
            session.LatestResultAtUtc);
    }

    public byte[]? GetLatestFrame(Guid sessionId) =>
        _sessions.TryGetValue(sessionId, out var session) ? session.LatestFrame : null;

    public bool StopSession(Guid sessionId)
    {
        if (!_sessions.TryRemove(sessionId, out var session))
        {
            return false;
        }

        session.Cts.Cancel();
        session.FrameSource.Dispose();
        session.Cts.Dispose();
        return true;
    }

    public void Dispose()
    {
        foreach (var sessionId in _sessions.Keys.ToList())
        {
            StopSession(sessionId);
        }
    }

    private sealed class Session(IVideoFrameSource frameSource, CancellationTokenSource cts, DateTimeOffset startedAtUtc)
    {
        public IVideoFrameSource FrameSource { get; } = frameSource;

        public CancellationTokenSource Cts { get; } = cts;

        public DateTimeOffset StartedAtUtc { get; } = startedAtUtc;

        public Task LoopTask { get; set; } = Task.CompletedTask;

        public bool IsRunning { get; set; } = true;

        public string? ErrorMessage { get; set; }

        public int FramesProcessedCount { get; set; }

        public byte[]? LatestFrame { get; set; }

        public IdentificationResultDto? LatestResult { get; set; }

        public DateTimeOffset? LatestResultAtUtc { get; set; }
    }
}
