// The position of a camera, which is optional. A click, dragging the pin or choosing a search result
// fills the two hidden inputs. Leaflet with OpenStreetMap tiles; the search is OpenStreetMap's Nominatim.
(() => {
  const root = document.querySelector('[data-camera-edit]');
  if (!root) return;

  const find = (selector) => root.querySelector(selector);
  const container = find('[data-map-picker]');
  const clearButton = find('[data-map-clear]');
  const text = find('[data-map-text]');
  const latInput = document.getElementById(container.dataset.latInput);
  const lonInput = document.getElementById(container.dataset.lonInput);

  let map = null;
  let marker = null;

  const position = () => {
    const lat = Number.parseFloat(latInput.value);
    const lon = Number.parseFloat(lonInput.value);
    return Number.isFinite(lat) && Number.isFinite(lon) ? [lat, lon] : null;
  };

  const describe = () => {
    const at = position();
    text.textContent = at ? `${latInput.value}, ${lonInput.value}` : 'No position yet';
    text.classList.toggle('is-set', Boolean(at));
    clearButton.hidden = !at;
  };

  const write = (latlng) => {
    // The server reads these with a dot as the decimal sign, whatever the language of the browser.
    latInput.value = latlng ? latlng.lat.toFixed(6) : '';
    lonInput.value = latlng ? latlng.lng.toFixed(6) : '';
    describe();
  };

  const pin = (latlng) => {
    if (marker) {
      marker.setLatLng(latlng);
      return;
    }
    const icon = L.divIcon({ className: 'camera-pin', html: '<span></span>', iconSize: [30, 30], iconAnchor: [15, 36] });
    marker = L.marker(latlng, { draggable: true, icon, title: 'Camera position' }).addTo(map);
    marker.on('dragend', () => write(marker.getLatLng()));
  };

  const createMap = () => {
    if (typeof L === 'undefined') {
      container.textContent = 'The map could not be loaded. The camera can still be saved without a position.';
      return;
    }
    const at = position();
    const center = [Number.parseFloat(container.dataset.centerLat), Number.parseFloat(container.dataset.centerLon)];
    // The search box floats over the top of the map, so the controls sit at the bottom.
    map = L.map(container, { zoomControl: false }).setView(at ?? center, at ? 16 : 13);
    L.control.zoom({ position: 'bottomright' }).addTo(map);
    L.control.scale({ imperial: false, position: 'bottomleft' }).addTo(map);
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
    }).addTo(map);
    new ResizeObserver(() => map.invalidateSize()).observe(container);
    if (at) pin(L.latLng(at));
    map.on('click', (event) => {
      pin(event.latlng);
      write(marker.getLatLng());
    });
  };

  clearButton.addEventListener('click', () => {
    marker?.remove();
    marker = null;
    write(null);
  });

  // Search: only when asked for, never while typing, as Nominatim's usage policy requires.
  const query = find('[data-map-query]');
  const searchButton = find('[data-map-search]');
  const results = find('[data-map-results]');
  const status = find('[data-map-search-status]');
  let lastSearch = 0;

  const choose = (place) => {
    const at = L.latLng(Number(place.lat), Number(place.lon));
    map.setView(at, 17);
    pin(at);
    write(at);
    results.hidden = true;
    status.textContent = 'Position set. Drag the pin to adjust it.';
  };

  const search = async () => {
    const text = query.value.trim();
    if (!text || !map || Date.now() - lastSearch < 1000) return;
    lastSearch = Date.now();
    results.hidden = true;
    results.replaceChildren();
    status.textContent = 'Searching…';
    const bounds = map.getBounds();
    const parameters = new URLSearchParams({
      format: 'jsonv2',
      limit: '5',
      q: text,
      viewbox: [bounds.getWest(), bounds.getNorth(), bounds.getEast(), bounds.getSouth()].join(','),
    });
    try {
      const response = await fetch(`https://nominatim.openstreetmap.org/search?${parameters}`);
      if (!response.ok) throw new Error(response.statusText);
      // The same address is often mapped twice (a building and a point in it), with the same name: one is enough.
      const found = await response.json();
      const places = found.filter((place, i) => found.findIndex((other) => other.display_name === place.display_name) === i);
      places.forEach((place) => {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = place.display_name;
        button.addEventListener('click', () => choose(place));
        const item = document.createElement('li');
        item.append(button);
        results.append(item);
      });
      results.hidden = !places.length;
      status.textContent = places.length ? `${places.length} result(s).` : 'Nothing found. Try another name.';
    } catch {
      status.textContent = 'The search is not available. Click the map instead.';
    }
  };

  searchButton.addEventListener('click', search);
  query.addEventListener('keydown', (event) => {
    if (event.key === 'Enter') {
      // Enter searches; it must not save the camera.
      event.preventDefault();
      search();
    } else if (event.key === 'Escape') {
      results.hidden = true;
    }
  });

  createMap();
  describe();
})();
