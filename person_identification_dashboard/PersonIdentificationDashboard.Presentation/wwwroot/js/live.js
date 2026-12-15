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

  const facesEl = document.getElementById('liveFaces');
  const framesProcessedEl = document.getElementById('liveFramesProcessed');
  const rateEl = document.getElementById('liveRate');
  const delayEl = document.getElementById('liveDelay');

  const resultEmpty = document.getElementById('liveResultEmpty');
  const resultList = document.getElementById('liveResultList');
  const badge = document.getElementById('liveBadge');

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
    badge.className = `badge badge-${running ? 'success' : 'neutral'}`;
    badge.textContent = running ? 'Live' : 'Stopped';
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

  const STATUS = {
    pending: { badge: 'warning', text: 'Checking' },
    match: { badge: 'success', text: 'Matched' },
    'no-match': { badge: 'danger', text: 'No match' },
  };

  const createFaceResult = (face) => {
    const { tone, label } = faceState(face);

    let detail = 'No enrolled person matched this face.';
    if (face.isPending) detail = pendingText(face);
    else if (face.isMatch) detail = 'Confidence ' + face.confidence.toFixed(3);
    else if (face.similarTo) detail = 'That name is already given to another face.';

    const status = document.createElement('span');
    status.className = `badge badge-${STATUS[tone].badge}`;
    status.textContent = STATUS[tone].text;

    const head = createElement('face-item__head');
    head.append(createElement('face-item__name', face.isPending ? 'New face' : label), status);

    const item = createElement('face-item');
    item.append(head, createElement('face-item__detail', detail));

    if (!face.isPending) {
      const fill = createElement(`confidence__fill confidence__fill--${face.isMatch ? 'success' : 'danger'}`);
      fill.style.width = (Math.max(0, Math.min(1, face.confidence)) * 100).toFixed(1) + '%';
      const track = createElement('confidence__track');
      track.append(fill);
      const confidence = createElement('confidence');
      confidence.append(track);
      item.append(confidence);
    }

    return item;
  };

  // Analysis rate over the last second or more, so it does not jump with every poll.
  let rateSample = null;

  const updateRate = (framesProcessed) => {
    const now = performance.now();
    if (!rateSample) {
      rateSample = { frames: framesProcessed, at: now };
      return;
    }
    const elapsed = now - rateSample.at;
    if (elapsed < 1000) return;
    rateEl.textContent = (((framesProcessed - rateSample.frames) * 1000) / elapsed).toFixed(1);
    rateSample = { frames: framesProcessed, at: now };
  };

  // Green up to 250 ms, amber up to 500 ms, red beyond: the delay between the camera and the boxes.
  const delayLevel = (ms) => (ms > 500 ? 'slow' : ms > 250 ? 'warn' : 'ok');

  const updateTelemetry = (snapshot) => {
    facesEl.textContent = snapshot.latestFaces.length;
    framesProcessedEl.textContent = snapshot.framesProcessed;
    updateRate(snapshot.framesProcessed);

    if (snapshot.framesProcessed > 0) {
      const delay = Math.round(snapshot.latestFacesAgeMs);
      delayEl.textContent = delay;
      delayEl.parentElement.dataset.level = delayLevel(delay);
    }
  };

  const resetTelemetry = () => {
    rateSample = null;
    facesEl.textContent = '0';
    rateEl.textContent = '–';
    delayEl.textContent = '–';
    delayEl.parentElement.dataset.level = 'ok';
  };

  const renderResult = (snapshot) => {
    updateTelemetry(snapshot);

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
    resetTelemetry();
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
