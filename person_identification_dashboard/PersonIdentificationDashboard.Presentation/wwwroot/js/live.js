// Client for the live identification page: starts/stops a server-side video session and
// polls it for the latest frame + identification result.
(() => {
  const startForm = document.getElementById('startForm');
  const startBtn = document.getElementById('startBtn');
  const stopBtn = document.getElementById('stopBtn');
  const sourceInput = document.getElementById('videoSource');
  const errorBanner = document.getElementById('liveError');

  const frameImg = document.getElementById('liveFrame');
  const frameEmpty = document.getElementById('liveFrameEmpty');

  const statusEl = document.getElementById('liveStatus');
  const framesProcessedEl = document.getElementById('liveFramesProcessed');

  const resultEmpty = document.getElementById('liveResultEmpty');
  const resultPanel = document.getElementById('liveResultPanel');
  const resultBanner = document.getElementById('liveResultBanner');
  const resultIcon = document.getElementById('liveResultIcon');
  const resultTitle = document.getElementById('liveResultTitle');
  const resultSubtitle = document.getElementById('liveResultSubtitle');
  const confidenceFill = document.getElementById('liveConfidenceFill');
  const confidenceValue = document.getElementById('liveConfidenceValue');

  const CHECK_ICON = '<svg width="22" height="22" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M5 13l4 4L19 7" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/></svg>';
  const CROSS_ICON = '<svg width="22" height="22" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M6 6l12 12M18 6 6 18" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/></svg>';

  let sessionId = null;
  let pollHandle = null;
  let currentFrameUrl = null;

  const showError = (message) => {
    errorBanner.textContent = message;
    errorBanner.style.display = message ? 'flex' : 'none';
  };

  const setRunningUi = (running) => {
    startBtn.style.display = running ? 'none' : 'inline-flex';
    sourceInput.disabled = running;
    stopBtn.style.display = running ? 'inline-flex' : 'none';
  };

  const renderResult = (snapshot) => {
    statusEl.style.display = 'block';
    framesProcessedEl.textContent = snapshot.framesProcessed;

    const result = snapshot.latestResult;
    if (!result) {
      resultEmpty.style.display = 'block';
      resultPanel.style.display = 'none';
      return;
    }

    resultEmpty.style.display = 'none';
    resultPanel.style.display = 'block';

    const pct = Math.max(0, Math.min(1, result.confidence)) * 100;

    if (result.isMatch) {
      resultBanner.className = 'result-panel result-panel--match';
      resultIcon.innerHTML = CHECK_ICON;
      resultTitle.textContent = 'Matched — ' + result.fullName;
      resultSubtitle.textContent = 'Same person, high confidence.';
      confidenceFill.className = 'confidence__fill confidence__fill--success';
    } else {
      resultBanner.className = 'result-panel result-panel--no-match';
      resultIcon.innerHTML = CROSS_ICON;
      resultTitle.textContent = 'No match found';
      resultSubtitle.textContent = 'No enrolled person matched this frame.';
      confidenceFill.className = 'confidence__fill confidence__fill--danger';
    }

    confidenceFill.style.width = pct.toFixed(1) + '%';
    confidenceValue.textContent = 'confidence ' + result.confidence.toFixed(3);
  };

  const pollOnce = async () => {
    if (!sessionId) return;

    const [frameResp, snapshotResp] = await Promise.all([
      fetch(`/api/live-sessions/${sessionId}/frame`),
      fetch(`/api/live-sessions/${sessionId}/snapshot`),
    ]);

    if (frameResp.ok) {
      const blob = await frameResp.blob();
      const url = URL.createObjectURL(blob);
      if (currentFrameUrl) URL.revokeObjectURL(currentFrameUrl);
      currentFrameUrl = url;
      frameImg.src = url;
      frameImg.style.display = 'block';
      frameEmpty.style.display = 'none';
    }

    if (snapshotResp.ok) {
      const snapshot = await snapshotResp.json();
      renderResult(snapshot);

      if (!snapshot.isRunning) {
        if (snapshot.errorMessage) {
          showError(snapshot.errorMessage);
        }
        await stopPolling();
      }
    } else if (snapshotResp.status === 404) {
      await stopPolling();
    }
  };

  const startPolling = () => {
    pollOnce();
    pollHandle = setInterval(pollOnce, 500);
  };

  const stopPolling = async () => {
    if (pollHandle) {
      clearInterval(pollHandle);
      pollHandle = null;
    }
    sessionId = null;
    setRunningUi(false);
  };

  startForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    showError('');

    try {
      const response = await fetch('/api/live-sessions', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ videoSource: sourceInput.value.trim() }),
      });

      if (!response.ok) {
        const problem = await response.json().catch(() => null);
        showError(problem?.title || `Could not start session (HTTP ${response.status}).`);
        return;
      }

      const body = await response.json();
      sessionId = body.sessionId;
      setRunningUi(true);
      startPolling();
    } catch {
      showError('Could not reach the server.');
    }
  });

  stopBtn.addEventListener('click', async () => {
    if (sessionId) {
      await fetch(`/api/live-sessions/${sessionId}`, { method: 'DELETE' });
    }
    await stopPolling();
  });

  window.addEventListener('beforeunload', () => {
    if (sessionId) {
      fetch(`/api/live-sessions/${sessionId}`, { method: 'DELETE', keepalive: true });
    }
  });
})();
