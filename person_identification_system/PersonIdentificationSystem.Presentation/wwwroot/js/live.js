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
  const sessionEl = document.getElementById('liveSession');

  const resultEmpty = document.getElementById('liveResultEmpty');
  const resultList = document.getElementById('liveResultList');
  const badge = document.getElementById('liveBadge');

  const eventsEmpty = document.getElementById('liveEventsEmpty');
  const eventsList = document.getElementById('liveEvents');
  const presetButtons = document.querySelectorAll('[data-source], [data-camera-id]');

  // Confidence at which a face counts as a match; the server sends it so the page never repeats the number.
  const matchThreshold = Number.parseFloat(resultList.dataset.threshold);

  // A registered camera chosen with a chip; typing in the box goes back to a plain source.
  let selectedCameraId = null;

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
    presetButtons.forEach((button) => {
      button.disabled = running;
    });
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

    const initial = face.isPending ? '…' : face.isMatch ? face.fullName.charAt(0).toUpperCase() : '?';
    const avatar = createElement('face-item__avatar', initial);
    avatar.setAttribute('aria-hidden', 'true');

    // The enrolled face picture of a recognized person. Without one the initial stays.
    if (face.isMatch && face.personId) {
      const picture = document.createElement('img');
      picture.className = 'face-item__picture';
      picture.alt = '';
      picture.addEventListener('error', () => picture.remove());
      picture.src = `/api/persons/${face.personId}/avatar`;
      avatar.append(picture);
    }

    const who = createElement('face-item__who');
    who.append(createElement('face-item__name', face.isPending ? 'New face' : label), createElement('face-item__detail', detail));

    const head = createElement('face-item__head');
    head.append(avatar, who, status);

    const item = createElement(`face-item face-item--${tone}`);
    item.append(head);

    if (!face.isPending) {
      const percent = (value) => (Math.max(0, Math.min(1, value)) * 100).toFixed(1) + '%';

      const fill = createElement(`confidence__fill confidence__fill--${face.isMatch ? 'success' : 'danger'}`);
      fill.style.width = percent(face.confidence);

      const track = createElement('confidence__track');
      track.append(fill);

      if (Number.isFinite(matchThreshold)) {
        const tick = createElement('confidence__tick');
        tick.style.left = percent(matchThreshold);
        tick.title = `Match threshold ${matchThreshold}`;
        track.append(tick);
      }

      const confidence = createElement('confidence');
      confidence.append(track);
      item.append(confidence);
    }

    return item;
  };

  // ---- Session activity: a line when a person is recognized or an unknown face shows up.
  const EVENT_LIMIT = 8;
  const SAME_ARRIVAL_MS = 3000; // a face that drops back to "checking" for a moment has not arrived again
  const lastSeen = new Map();
  let events = [];

  const createEvent = (event) => {
    const time = document.createElement('time');
    time.textContent = event.at;

    const dot = document.createElement('span');
    dot.className = `event__dot event__dot--${event.tone}`;

    const text = document.createElement('span');
    text.className = 'event__text';
    text.textContent = event.text;

    const value = document.createElement('span');
    value.className = 'event__value';
    value.textContent = event.value;

    const item = document.createElement('li');
    item.className = 'event';
    item.append(time, dot, text, value);
    return item;
  };

  const renderEvents = () => {
    eventsEmpty.style.display = events.length ? 'none' : 'block';
    eventsList.replaceChildren(...events.map(createEvent));
  };

  const recordArrival = (key, event) => {
    const now = performance.now();
    const before = lastSeen.get(key);
    lastSeen.set(key, now);
    if (before !== undefined && now - before < SAME_ARRIVAL_MS) return;

    events = [{ at: new Date().toLocaleTimeString('en-GB'), ...event }, ...events].slice(0, EVENT_LIMIT);
    renderEvents();
  };

  const trackEvents = (faces) => {
    faces.forEach((face) => {
      if (face.isPending) return;
      const confidence = face.confidence.toFixed(2);

      if (face.isMatch) {
        recordArrival(`person:${face.fullName}`, { tone: 'match', text: `${face.fullName} recognized`, value: confidence });
      } else {
        recordArrival('unknown', { tone: 'no-match', text: 'Unknown face', value: confidence });
      }
    });
  };

  const resetEvents = () => {
    lastSeen.clear();
    events = [];
    renderEvents();
  };

  const formatElapsed = (ms) => {
    const total = Math.max(0, Math.floor(ms / 1000));
    const pad = (value) => String(value).padStart(2, '0');
    const hours = Math.floor(total / 3600);
    const minutes = Math.floor((total % 3600) / 60);
    return (hours > 0 ? `${hours}:` : '') + `${pad(minutes)}:${pad(total % 60)}`;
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

    const elapsed = formatElapsed(Date.now() - Date.parse(snapshot.startedAtUtc));
    if (sessionEl.textContent !== elapsed) sessionEl.textContent = elapsed;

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
    sessionEl.textContent = '–';
    delayEl.parentElement.dataset.level = 'ok';
  };

  const renderResult = (snapshot) => {
    updateTelemetry(snapshot);

    const leadSeconds = Math.min(snapshot.latestFacesAgeMs / 1000, MAX_LEAD_SECONDS);
    overlay.replaceChildren(...snapshot.latestFaces.map((face) => createFaceBox(face, leadSeconds)));

    trackEvents(snapshot.latestFaces);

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
        body: JSON.stringify(selectedCameraId ? { cameraId: selectedCameraId } : { videoSource: sourceInput.value.trim() }),
      });

      if (!response.ok) {
        const problem = await response.json().catch(() => null);
        showError(problem?.title || `Could not start session (HTTP ${response.status}).`);
        return;
      }

      const body = await response.json();
      sessionId = body.sessionId;
      resetEvents();
      setRunningUi(true);
      showStream();
      startPolling();
    } catch {
      showError('Could not reach the server.');
    }
  });

  presetButtons.forEach((button) => {
    button.addEventListener('click', () => {
      selectedCameraId = button.dataset.cameraId ?? null;
      sourceInput.value = selectedCameraId ? button.dataset.cameraName : button.dataset.source;
      sourceInput.focus();
    });
  });

  sourceInput.addEventListener('input', () => {
    selectedCameraId = null;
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
