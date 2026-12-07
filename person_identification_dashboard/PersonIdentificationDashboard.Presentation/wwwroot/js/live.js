// Client for the live identification page: starts/stops a server-side video session and
// shows its MJPEG stream and polls it for the latest identification result.
(() => {
  const startForm = document.getElementById('startForm');
  const startBtn = document.getElementById('startBtn');
  const stopBtn = document.getElementById('stopBtn');
  const sourceInput = document.getElementById('videoSource');
  const errorBanner = document.getElementById('liveError');

  const frameImg = document.getElementById('liveFrame');
  const frameEmpty = document.getElementById('liveFrameEmpty');
  const overlay = document.getElementById('liveOverlay');

  const statusEl = document.getElementById('liveStatus');
  const framesProcessedEl = document.getElementById('liveFramesProcessed');

  const resultEmpty = document.getElementById('liveResultEmpty');
  const resultList = document.getElementById('liveResultList');

  const CHECK_ICON = '<svg width="22" height="22" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M5 13l4 4L19 7" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/></svg>';
  const CROSS_ICON = '<svg width="22" height="22" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M6 6l12 12M18 6 6 18" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/></svg>';

  let sessionId = null;
  let pollHandle = null;
  let polling = false;
  let renderedFaces = '';

  const showError = (message) => {
    errorBanner.textContent = message;
    errorBanner.style.display = message ? 'flex' : 'none';
  };

  const setRunningUi = (running) => {
    startBtn.style.display = running ? 'none' : 'inline-flex';
    sourceInput.disabled = running;
    stopBtn.style.display = running ? 'inline-flex' : 'none';
  };

  const createElement = (className, text) => {
    const element = document.createElement('div');
    element.className = className;
    if (text) element.textContent = text;
    return element;
  };

  const MAX_LEAD_SECONDS = 0.25;
  const STILL_SPEED = 0.03; // frame sizes per second; slower is treated as detector jitter

  const pendingText = (face) => (face.isLowQuality ? 'Need a clearer view' : 'Identifying…');

  const faceState = (face) => {
    if (face.isPending) return { tone: 'pending', label: pendingText(face) };
    if (face.isMatch) return { tone: 'match', label: face.fullName };
    if (face.similarTo) return { tone: 'no-match', label: `Looks like ${face.similarTo}` };
    return { tone: 'no-match', label: 'Unknown' };
  };

  // The video is ahead of the detection, so draw each box where the face should be by now.
  const createFaceBox = (face, leadSeconds) => {
    const { tone, label } = faceState(face);
    const shift = (speed) => (Math.abs(speed) < STILL_SPEED ? 0 : speed * leadSeconds);
    const box = createElement(`face-box face-box--${tone}`);
    box.style.left = (face.box.x + shift(face.velocity.x)) * 100 + '%';
    box.style.top = (face.box.y + shift(face.velocity.y)) * 100 + '%';
    box.style.width = face.box.width * 100 + '%';
    box.style.height = face.box.height * 100 + '%';
    box.append(createElement('face-box__label', label));
    return box;
  };

  const createFaceResult = (face) => {
    if (face.isPending) {
      return createElement('field__hint', pendingText(face));
    }

    const tone = face.isMatch ? 'match' : 'no-match';
    const banner = createElement(`result-panel result-panel--${tone}`);
    const icon = createElement('result-panel__icon');
    icon.innerHTML = face.isMatch ? CHECK_ICON : CROSS_ICON;

    let title = 'No match found';
    let subtitle = 'No enrolled person matched this face.';
    if (face.isMatch) {
      title = 'Matched — ' + face.fullName;
      subtitle = 'Same person, high confidence.';
    } else if (face.similarTo) {
      title = `Looks like ${face.similarTo}`;
      subtitle = 'That name is already given to another face.';
    }

    const text = createElement('');
    text.append(createElement('result-panel__title', title), createElement('result-panel__subtitle', subtitle));
    banner.append(icon, text);

    const fill = createElement(`confidence__fill confidence__fill--${face.isMatch ? 'success' : 'danger'}`);
    fill.style.width = (Math.max(0, Math.min(1, face.confidence)) * 100).toFixed(1) + '%';
    const track = createElement('confidence__track');
    track.append(fill);
    const confidence = createElement('confidence');
    confidence.append(track, createElement('confidence__value', 'confidence ' + face.confidence.toFixed(3)));

    const item = createElement('');
    item.style.marginBottom = 'var(--space-md)';
    item.append(banner, confidence);
    return item;
  };

  const renderResult = (snapshot) => {
    statusEl.style.display = 'block';
    framesProcessedEl.textContent = snapshot.framesProcessed;

    const leadSeconds = Math.min(snapshot.latestFacesAgeMs / 1000, MAX_LEAD_SECONDS);
    overlay.replaceChildren(...snapshot.latestFaces.map((face) => createFaceBox(face, leadSeconds)));

    // Redraw the list only when something other than a position changes, to avoid flicker.
    const serialized = JSON.stringify(snapshot.latestFaces.map(({ box, velocity, ...face }) => face));
    if (serialized === renderedFaces) return;
    renderedFaces = serialized;

    resultEmpty.style.display = snapshot.latestFaces.length ? 'none' : 'block';
    resultList.replaceChildren(...snapshot.latestFaces.map(createFaceResult));
  };

  const pollSnapshot = async () => {
    if (!sessionId) return;

    const requestedId = sessionId;
    const snapshotResp = await fetch(`/api/live-sessions/${requestedId}/snapshot`);
    if (requestedId !== sessionId) return; // stopped while the request was pending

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

  // Skips a tick while the previous request is still pending.
  const pollOnce = async () => {
    if (polling) return;
    polling = true;
    try {
      await pollSnapshot();
    } finally {
      polling = false;
    }
  };

  const showStream = () => {
    frameImg.src = `/api/live-sessions/${sessionId}/stream`;
    frameImg.style.display = 'block';
    frameEmpty.style.display = 'none';
  };

  const startPolling = () => {
    pollOnce();
    pollHandle = setInterval(pollOnce, 50);
  };

  const stopPolling = async () => {
    if (pollHandle) {
      clearInterval(pollHandle);
      pollHandle = null;
    }
    sessionId = null;
    overlay.replaceChildren();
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
      showStream();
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
