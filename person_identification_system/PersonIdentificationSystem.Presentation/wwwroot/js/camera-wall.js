// The camera wall: one tile per camera, each joined to the video session of its camera.
// The tiles ask for single frames, one after the other, because a browser opens only a few
// connections to a server and a continuous stream per camera would use them all. An enlarged
// tile takes the continuous stream, which is smoother.
(() => {
  const wall = document.querySelector('[data-wall]');
  if (!wall) return;

  const FRAME_PAUSE_MS = 150;
  const SNAPSHOT_MS = 200;
  const RETRY_MS = 10000;
  const MAX_LEAD_SECONDS = 0.25;
  const STILL_SPEED = 0.03; // frame sizes per second; slower is treated as detector jitter

  const grid = wall.querySelector('[data-grid]');

  const faceState = (face) => {
    if (face.isPending) return { tone: 'pending', label: face.isLowQuality ? 'Need a clearer view' : 'Identifying…' };
    if (face.isMatch) return { tone: 'match', label: face.fullName };
    if (face.similarTo) return { tone: 'no-match', label: `Looks like ${face.similarTo}` };
    return { tone: 'no-match', label: 'Unknown' };
  };

  // The video is ahead of the detection, so each box is drawn where the face should be by now.
  const createFaceBox = (face, leadSeconds) => {
    const { tone, label } = faceState(face);
    const shift = (speed) => (Math.abs(speed) < STILL_SPEED ? 0 : speed * leadSeconds);
    const box = document.createElement('div');
    box.className = `face-box face-box--${tone}`;
    box.style.left = `${(face.box.x + shift(face.velocity.x)) * 100}%`;
    box.style.top = `${(face.box.y + shift(face.velocity.y)) * 100}%`;
    box.style.width = `${face.box.width * 100}%`;
    box.style.height = `${face.box.height * 100}%`;
    const name = document.createElement('div');
    name.className = 'face-box__label';
    name.textContent = label;
    box.append(name);
    return box;
  };

  const createTile = (element) => {
    const find = (selector) => element.querySelector(selector);
    const video = find('.tile__video');
    const overlay = find('[data-overlay]');
    const message = find('[data-message]');
    const badge = find('[data-state]');
    const faces = find('[data-faces]');
    const startButton = find('[data-start]');
    const stopButton = find('[data-stop]');
    const enlargeButton = find('[data-enlarge]');
    const monitored = element.dataset.monitored === 'true';

    let sessionId = null;
    let connecting = false;
    let enlarged = false;
    let frameNumber = 0;
    let frameTimer = null;
    let snapshotTimer = null;
    let retryTimer = null;

    const show = (state, text) => {
      const [tone, label] = {
        stopped: ['neutral', 'Stopped'],
        connecting: ['warning', 'Connecting'],
        live: ['success', 'Live'],
        failed: ['danger', 'No video'],
      }[state];
      badge.className = `badge badge-${tone}`;
      badge.textContent = label;
      message.textContent = text ?? '';
      message.parentElement.hidden = state === 'live';
      startButton.hidden = !(state === 'stopped' || state === 'failed');
      startButton.textContent = state === 'failed' ? 'Try again' : 'Start';
      if (stopButton) stopButton.hidden = !sessionId;
      if (state !== 'live') {
        video.hidden = true;
        faces.textContent = '';
        overlay.replaceChildren();
      }
    };

    // The picture is letterboxed inside its stage; the boxes are relative to the picture.
    const fitOverlay = () => {
      const { naturalWidth, naturalHeight, clientWidth, clientHeight } = video;
      if (!naturalWidth || !clientWidth) return;
      const scale = Math.min(clientWidth / naturalWidth, clientHeight / naturalHeight);
      const width = naturalWidth * scale;
      const height = naturalHeight * scale;
      overlay.style.left = `${(clientWidth - width) / 2}px`;
      overlay.style.top = `${(clientHeight - height) / 2}px`;
      overlay.style.width = `${width}px`;
      overlay.style.height = `${height}px`;
    };
    new ResizeObserver(fitOverlay).observe(video);

    const nextFrame = () => {
      clearTimeout(frameTimer);
      if (!sessionId || enlarged) return;
      if (document.hidden) {
        frameTimer = setTimeout(nextFrame, 1000);
        return;
      }
      video.src = `/api/live-sessions/${sessionId}/frame?n=${++frameNumber}`;
    };
    video.addEventListener('load', () => {
      if (!sessionId) return;
      video.hidden = false;
      show('live');
      fitOverlay();
      if (!enlarged) frameTimer = setTimeout(nextFrame, FRAME_PAUSE_MS);
    });
    // There is no frame in the first moments of a session.
    video.addEventListener('error', () => {
      if (sessionId) frameTimer = setTimeout(nextFrame, 1000);
    });

    const end = () => {
      sessionId = null;
      clearTimeout(frameTimer);
      clearTimeout(snapshotTimer);
      video.removeAttribute('src');
    };

    const fail = (text) => {
      end();
      show('failed', text);
      // The server opens a watched camera again by itself, so the tile follows.
      if (monitored) retryTimer = setTimeout(start, RETRY_MS);
    };

    const readSnapshot = async () => {
      const asked = sessionId;
      if (!asked) return;
      try {
        if (!document.hidden) {
          const response = await fetch(`/api/live-sessions/${asked}/snapshot`);
          if (asked !== sessionId) return;
          if (response.status === 404) {
            fail('The video stopped.');
            return;
          }
          if (response.ok) {
            const snapshot = await response.json();
            if (asked !== sessionId) return;
            if (!snapshot.isRunning) {
              fail(snapshot.errorMessage || 'The video stopped.');
              return;
            }
            const names = snapshot.latestFaces.filter((face) => face.isMatch).map((face) => face.fullName);
            const others = snapshot.latestFaces.length - names.length;
            const summary = [...names, others ? `${others} other face(s)` : ''].filter(Boolean).join(', ');
            if (faces.textContent !== summary) faces.textContent = summary;
            const leadSeconds = Math.min(snapshot.latestFacesAgeMs / 1000, MAX_LEAD_SECONDS);
            overlay.replaceChildren(...(video.hidden ? [] : snapshot.latestFaces.map((face) => createFaceBox(face, leadSeconds))));
          }
        }
      } catch {
        // The next round tries again.
      }
      snapshotTimer = setTimeout(readSnapshot, SNAPSHOT_MS);
    };

    async function start() {
      clearTimeout(retryTimer);
      if (sessionId || connecting) return;
      connecting = true;
      show('connecting', 'Connecting…');
      try {
        const response = await fetch('/api/live-sessions', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ cameraId: element.dataset.cameraId }),
        });
        if (!response.ok) {
          const problem = await response.json().catch(() => null);
          fail(problem?.title || `The video could not be started (HTTP ${response.status}).`);
          return;
        }
        sessionId = (await response.json()).sessionId;
        if (stopButton) stopButton.hidden = false;
        if (enlarged) video.src = `/api/live-sessions/${sessionId}/stream`;
        else nextFrame();
        readSnapshot();
      } catch {
        fail('Could not reach the server.');
      } finally {
        connecting = false;
      }
    }

    const stop = (keepalive = false) => {
      clearTimeout(retryTimer);
      const id = sessionId;
      if (!id) return;
      end();
      show('stopped', 'Not watched. Start it to see the video.');
      fetch(`/api/live-sessions/${id}`, { method: 'DELETE', keepalive });
    };

    const enlarge = (on) => {
      if (enlarged === on) return;
      enlarged = on;
      element.classList.toggle('is-enlarged', on);
      enlargeButton.setAttribute('aria-pressed', on);
      enlargeButton.textContent = on ? 'Back to all' : 'Enlarge';
      clearTimeout(frameTimer);
      if (!sessionId) return;
      if (on) video.src = `/api/live-sessions/${sessionId}/stream`;
      else nextFrame();
    };

    startButton.addEventListener('click', start);
    stopButton?.addEventListener('click', () => stop());

    return { element, monitored, start, stop, enlarge, enlargeButton, video, isEnlarged: () => enlarged };
  };

  const tiles = [...wall.querySelectorAll('[data-tile]')].map(createTile);

  const enlargeOnly = (chosen) => {
    tiles.forEach((tile) => tile.enlarge(tile === chosen));
    grid.classList.toggle('has-enlarged', Boolean(chosen));
  };
  tiles.forEach((tile) => {
    const toggle = () => enlargeOnly(tile.isEnlarged() ? null : tile);
    tile.enlargeButton.addEventListener('click', toggle);
    tile.video.addEventListener('click', toggle);
  });
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') enlargeOnly(null);
  });

  const columns = wall.querySelector('[data-columns]');
  const applyColumns = () => {
    const automatic = tiles.length <= 1 ? 1 : tiles.length <= 4 ? 2 : 3;
    grid.style.setProperty('--columns', columns.value || automatic);
  };
  columns.value = localStorage.getItem('wallColumns') ?? '';
  columns.addEventListener('change', () => {
    localStorage.setItem('wallColumns', columns.value);
    applyColumns();
  });
  applyColumns();

  wall.querySelector('[data-start-all]').addEventListener('click', () => tiles.forEach((tile) => tile.start()));

  // Sessions this page started for cameras that are not watched all the time end with the page.
  window.addEventListener('pagehide', () => tiles.filter((tile) => !tile.monitored).forEach((tile) => tile.stop(true)));

  // Watched cameras are running already, so joining them costs nothing extra.
  tiles.filter((tile) => tile.monitored).forEach((tile) => tile.start());
})();
