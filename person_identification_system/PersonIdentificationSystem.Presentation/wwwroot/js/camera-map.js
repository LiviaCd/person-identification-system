// The camera edit page: a full-page map where a click (or dragging the pin) says where the camera
// stands and fills the two hidden inputs of the form. The map is Leaflet, with OpenStreetMap tiles.
(() => {
  const container = document.querySelector('[data-map-picker]');
  if (!container) return;

  const root = container.closest('[data-camera-edit]');
  const bar = root.querySelector('.map-screen__bar');
  const panel = root.querySelector('.map-screen__side');
  const keepTop = () => root.style.setProperty('--trace-top', `${bar.offsetHeight}px`);
  new ResizeObserver(keepTop).observe(bar);
  keepTop();

  const fullscreen = root.querySelector('[data-fullscreen]');
  fullscreen.hidden = !document.fullscreenEnabled;
  fullscreen.addEventListener('click', () => {
    if (document.fullscreenElement) document.exitFullscreen();
    else root.requestFullscreen();
  });
  document.addEventListener('fullscreenchange', () => {
    fullscreen.setAttribute('aria-pressed', Boolean(document.fullscreenElement));
    fullscreen.textContent = document.fullscreenElement ? 'Exit full screen' : 'Full screen';
  });

  if (typeof L === 'undefined') {
    container.textContent = 'The map could not be loaded. The camera can still be saved without a position.';
    return;
  }

  const latInput = document.getElementById(container.dataset.latInput);
  const lonInput = document.getElementById(container.dataset.lonInput);
  const text = document.querySelector('[data-map-text]');
  const clearButton = document.querySelector('[data-map-clear]');

  const hasPosition = container.dataset.hasPosition === 'true';
  const center = [Number.parseFloat(container.dataset.centerLat), Number.parseFloat(container.dataset.centerLon)];

  const map = L.map(container, { zoomControl: false });
  L.control.zoom({ position: 'bottomleft' }).addTo(map);
  L.control.scale({ imperial: false, position: 'bottomright' }).addTo(map);
  new ResizeObserver(() => map.invalidateSize()).observe(container);

  // Puts a point in the middle of the part of the map that the form does not cover.
  const show = (latlng, zoom) => {
    const covered = window.matchMedia('(min-width: 1081px)').matches ? panel.offsetWidth : 0;
    const middle = map.project(latlng, zoom).add([covered / 2, 0]);
    map.setView(map.unproject(middle, zoom), zoom);
  };
  show(L.latLng(center), hasPosition ? 16 : 13);

  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  }).addTo(map);

  let marker = null;

  const describe = (latlng) => {
    text.textContent = latlng
      ? `${latlng.lat.toFixed(6)}, ${latlng.lng.toFixed(6)}`
      : 'Click the map to place the camera.';
  };

  const write = (latlng) => {
    // The server reads these with a dot as the decimal sign, whatever the language of the browser.
    latInput.value = latlng ? latlng.lat.toFixed(6) : '';
    lonInput.value = latlng ? latlng.lng.toFixed(6) : '';
    describe(latlng);
  };

  const place = (latlng) => {
    if (marker) {
      marker.setLatLng(latlng);
    } else {
      marker = L.marker(latlng, { draggable: true }).addTo(map);
      marker.on('dragend', () => write(marker.getLatLng()));
    }
    write(marker.getLatLng());
  };

  const lat = Number.parseFloat(latInput.value);
  const lon = Number.parseFloat(lonInput.value);
  if (Number.isFinite(lat) && Number.isFinite(lon)) {
    marker = L.marker([lat, lon], { draggable: true }).addTo(map);
    marker.on('dragend', () => write(marker.getLatLng()));
    describe(marker.getLatLng());
  }

  map.on('click', (event) => place(event.latlng));

  const goTo = root.querySelector('[data-go-to-pin]');
  goTo.addEventListener('click', () => show(marker ? marker.getLatLng() : L.latLng(center), 16));

  clearButton.addEventListener('click', () => {
    if (marker) {
      marker.remove();
      marker = null;
    }
    write(null);
  });
})();
