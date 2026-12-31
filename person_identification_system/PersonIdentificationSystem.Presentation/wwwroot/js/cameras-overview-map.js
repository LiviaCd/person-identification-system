// The Cameras page: every camera with a position on a full-page map, coloured by its status, with
// the list beside it. While a camera is being registered, a click on the map places it.
// Names come from users: they go into the page as text, never as HTML.
(() => {
  const root = document.querySelector('[data-cameras-page]');
  if (!root) return;

  const find = (selector) => root.querySelector(selector);
  const element = (tag, content) => {
    const node = document.createElement(tag);
    if (content !== undefined) node.textContent = content;
    return node;
  };

  const listPanel = find('[data-list-panel]');
  const registerPanel = find('[data-register-panel]');
  const listToggle = find('[data-toggle-list]');
  const bar = find('.map-screen__bar');
  const keepTop = () => root.style.setProperty('--trace-top', `${bar.offsetHeight}px`);
  new ResizeObserver(keepTop).observe(bar);
  keepTop();

  let map = null;
  const markers = new Map();

  // The room the floating panels take, so that pins are never placed under them.
  function padding() {
    const floating = window.matchMedia('(min-width: 1081px)').matches;
    const panel = registerPanel && !registerPanel.hidden ? registerPanel : listPanel;
    const panelWidth = floating ? panel.offsetWidth : 0;
    return {
      paddingTopLeft: [floating ? 200 : 40, (floating ? bar.offsetHeight : 0) + 60],
      // The names open to the right of the pins, so that side gets more room.
      paddingBottomRight: [panelWidth + 160, 60],
    };
  }

  // Panels
  listToggle.addEventListener('click', () => {
    const hidden = root.classList.toggle('is-list-hidden');
    listToggle.setAttribute('aria-pressed', !hidden);
  });

  function showRegister(open) {
    if (!registerPanel) return;
    registerPanel.hidden = !open;
    listPanel.hidden = open;
    listToggle.disabled = open;
    root.classList.toggle('is-placing', open);
  }
  find('[data-register-open]')?.addEventListener('click', () => {
    showRegister(true);
    registerPanel.querySelector('input:not([type="hidden"])').focus();
  });
  find('[data-register-close]')?.addEventListener('click', () => showRegister(false));
  showRegister(root.dataset.registering === 'true');

  const fullscreen = find('[data-fullscreen]');
  fullscreen.hidden = !document.fullscreenEnabled;
  fullscreen.addEventListener('click', () => {
    if (document.fullscreenElement) document.exitFullscreen();
    else root.requestFullscreen();
  });
  document.addEventListener('fullscreenchange', () => {
    fullscreen.setAttribute('aria-pressed', Boolean(document.fullscreenElement));
    fullscreen.textContent = document.fullscreenElement ? 'Exit full screen' : 'Full screen';
  });

  // Status filter: the list and the pins show the same cameras.
  root.querySelectorAll('[data-status]').forEach((chip) => {
    chip.addEventListener('click', () => {
      const status = chip.dataset.status;
      root.querySelectorAll('[data-status]').forEach((other) => {
        other.classList.toggle('is-active', other === chip);
        other.setAttribute('aria-pressed', other === chip);
      });
      root.querySelectorAll('[data-camera]').forEach((card) => {
        card.hidden = status !== '' && card.dataset.cameraStatus !== status;
      });
      markers.forEach(({ marker, camera }) => {
        if (status === '' || camera.status === status) marker.addTo(map);
        else marker.remove();
      });
    });
  });

  const container = find('[data-map]');
  if (typeof L === 'undefined') {
    container.textContent = 'The map could not be loaded. A camera can still be saved without a position.';
    return;
  }

  const cameras = JSON.parse(root.dataset.cameras);
  const colours = { Online: '#17794a', Failed: '#b3261e', Connecting: '#e0a100', Offline: '#5d6775' };

  map = L.map(container, { zoomControl: false })
    .setView([Number.parseFloat(root.dataset.centerLat), Number.parseFloat(root.dataset.centerLon)], 12);
  L.control.zoom({ position: 'bottomleft' }).addTo(map);
  L.control.scale({ imperial: false, position: 'bottomright' }).addTo(map);
  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  }).addTo(map);
  new ResizeObserver(() => map.invalidateSize()).observe(container);

  const markSelected = (id) => {
    root.querySelectorAll('[data-camera]').forEach((card) => card.classList.toggle('is-selected', card.dataset.camera === id));
  };

  const popup = (camera) => {
    const box = element('div');
    box.className = 'camera-popup';
    box.append(element('strong', camera.name), element('div', camera.status + (camera.monitored ? ', watched all the time' : '')));
    if (camera.editUrl) {
      const link = element('a', 'Edit camera');
      link.href = camera.editUrl;
      box.append(link);
    }
    return box;
  };

  cameras.forEach((camera) => {
    // A neighbour within 300 m takes the other side for its name, so both names can be read.
    const crowded = [...markers.values()].some(({ marker }) => map.distance(marker.getLatLng(), [camera.latitude, camera.longitude]) < 300);
    const side = crowded ? -1 : 1;
    const marker = L.circleMarker([camera.latitude, camera.longitude], {
      radius: 12,
      color: '#ffffff',
      weight: 3,
      fillColor: colours[camera.status] ?? colours.Offline,
      fillOpacity: 1,
      bubblingMouseEvents: false,
    })
      .bindPopup(popup(camera), { offset: [0, -8] })
      .bindTooltip(element('span', camera.name), { permanent: true, direction: crowded ? 'left' : 'right', offset: [12 * side, 0], className: 'trace-label' })
      .on('click', () => {
        markSelected(camera.id);
        find(`[data-camera="${camera.id}"]`)?.scrollIntoView({ block: 'nearest' });
      })
      .addTo(map);
    markers.set(camera.id, { marker, camera });
  });

  const fit = () => {
    const points = [...markers.values()].filter(({ marker }) => map.hasLayer(marker)).map(({ marker }) => marker.getLatLng());
    if (points.length) map.fitBounds(L.latLngBounds(points), { ...padding(), maxZoom: 16, animate: false });
  };
  const showAll = find('[data-fit]');
  showAll.hidden = !cameras.length;
  showAll.addEventListener('click', fit);
  fit();

  root.querySelectorAll('[data-locate]').forEach((button) => {
    button.addEventListener('click', () => {
      const { id } = button.closest('[data-camera]').dataset;
      const found = markers.get(id);
      if (!found) return;
      markSelected(id);
      const point = found.marker.getLatLng();
      map.once('moveend', () => found.marker.openPopup());
      map.flyToBounds([point, point], { ...padding(), maxZoom: 16, duration: 0.6 });
    });
  });

  // Placing a new camera
  if (!registerPanel) return;

  const latInput = document.getElementById('NewCamera_Latitude');
  const lonInput = document.getElementById('NewCamera_Longitude');
  const text = find('[data-map-text]');
  let pin = null;

  const write = (latlng) => {
    // The server reads these with a dot as the decimal sign, whatever the language of the browser.
    latInput.value = latlng ? latlng.lat.toFixed(6) : '';
    lonInput.value = latlng ? latlng.lng.toFixed(6) : '';
    text.textContent = latlng ? `${latInput.value}, ${lonInput.value}` : 'Click the map to place the camera.';
  };
  const place = (latlng) => {
    if (pin) {
      pin.setLatLng(latlng);
    } else {
      pin = L.marker(latlng, { draggable: true, title: 'New camera' }).addTo(map);
      pin.on('dragend', () => write(pin.getLatLng()));
    }
    write(pin.getLatLng());
  };
  const clear = () => {
    pin?.remove();
    pin = null;
    write(null);
  };

  const lat = Number.parseFloat(latInput.value);
  const lon = Number.parseFloat(lonInput.value);
  if (Number.isFinite(lat) && Number.isFinite(lon)) place(L.latLng(lat, lon));

  map.on('click', (event) => {
    if (!registerPanel.hidden) place(event.latlng);
  });
  find('[data-map-clear]').addEventListener('click', clear);
  find('[data-register-close]').addEventListener('click', clear);
})();
