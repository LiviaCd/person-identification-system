// The Cameras page: every camera with a position on a full-page map, coloured by its status, with
// the list beside it.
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
    const panelWidth = floating ? listPanel.offsetWidth : 0;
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

  // Status filter and search: the list and the pins show the same cameras.
  const search = find('[data-camera-search]');
  const noMatches = [...root.querySelectorAll('[data-no-match]')];
  const cards = [...root.querySelectorAll('[data-camera]')];
  // Without diacritics, so "tirsitei" finds "Tîrșiței".
  const plain = (value) => value.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();
  const placeInfo = find('[data-place-info]');
  let status = '';
  // Set while an address is shown on the map: the text is then a place, not a filter of the cameras.
  let place = null;

  const forgetPlace = () => {
    place?.remove();
    place = null;
    placeInfo.hidden = true;
  };

  const applyFilters = () => {
    const wanted = place ? '' : plain(search.value.trim());
    let shown = 0;
    cards.forEach((card) => {
      const matches = (status === '' || card.dataset.cameraStatus === status) && plain(card.dataset.search).includes(wanted);
      card.hidden = !matches;
      shown += matches ? 1 : 0;
      const pin = markers.get(card.dataset.camera)?.marker;
      if (pin && matches) pin.addTo(map);
      else pin?.remove();
    });
    noMatches.forEach((message) => {
      message.hidden = shown > 0 || !cards.length;
    });
  };

  root.querySelectorAll('[data-status]').forEach((chip) => {
    chip.addEventListener('click', () => {
      status = chip.dataset.status;
      root.querySelectorAll('[data-status]').forEach((other) => {
        other.classList.toggle('is-active', other === chip);
        other.setAttribute('aria-pressed', other === chip);
      });
      applyFilters();
    });
  });
  // As on the Persons page, "/" goes to the search box of the table.
  document.addEventListener('keydown', (event) => {
    if (event.key !== '/' || !root.classList.contains('is-table') || event.target.closest('input, textarea, select')) return;
    event.preventDefault();
    search.focus();
  });
  search.addEventListener('input', () => {
    forgetPlace();
    applyFilters();
  });

  // Map or table. The choice is remembered in this browser.
  const viewButtons = [...root.querySelectorAll('[data-view]')];
  const showView = (view) => {
    root.classList.toggle('is-table', view === 'table');
    viewButtons.forEach((button) => button.setAttribute('aria-pressed', button.dataset.view === view));
    localStorage.setItem('camerasView', view);
  };
  let whenMapFirstShown = null;
  viewButtons.forEach((button) => button.addEventListener('click', () => {
    showView(button.dataset.view);
    if (button.dataset.view === 'map') whenMapFirstShown?.();
  }));
  const savedView = localStorage.getItem('camerasView') === 'table' ? 'table' : 'map';

  const container = find('[data-map]');
  if (typeof L === 'undefined') {
    container.textContent = 'The map could not be loaded. The list still works.';
    showView(savedView);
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
  // All of them, so a status filter is dropped first: the filtered cameras may have no position at all.
  showAll.addEventListener('click', () => {
    search.value = '';
    forgetPlace();
    find('[data-status=""]').click();
    fit();
  });
  fit();

  // A street address is looked up only when asked for, never while typing (Nominatim's usage policy).
  let lastSearch = 0;
  const findAddress = async () => {
    const text = search.value.trim();
    if (!text || Date.now() - lastSearch < 1000) return;
    lastSearch = Date.now();
    showView('map');
    map.invalidateSize();
    const say = (message) => {
      placeInfo.textContent = message;
      placeInfo.hidden = false;
    };
    say('Searching…');
    const bounds = map.getBounds();
    const parameters = new URLSearchParams({
      format: 'jsonv2',
      limit: '1',
      q: text,
      viewbox: [bounds.getWest(), bounds.getNorth(), bounds.getEast(), bounds.getSouth()].join(','),
    });
    try {
      const response = await fetch(`https://nominatim.openstreetmap.org/search?${parameters}`);
      if (!response.ok) throw new Error(response.statusText);
      const [result] = await response.json();
      if (search.value.trim() !== text) return;
      if (!result) {
        say('No such address was found.');
        return;
      }
      forgetPlace();
      const at = L.latLng(Number(result.lat), Number(result.lon));
      place = L.marker(at, { title: result.display_name }).addTo(map);
      applyFilters();
      const nearest = [...markers.values()]
        .map(({ marker, camera }) => ({ camera, metres: map.distance(at, marker.getLatLng()) }))
        .sort((a, b) => a.metres - b.metres)[0];
      const distance = (metres) => (metres < 1000 ? `${Math.round(metres)} m` : `${(metres / 1000).toFixed(1)} km`);
      say(`${result.display_name}. ${nearest ? `Nearest camera: ${nearest.camera.name}, ${distance(nearest.metres)}.` : 'No camera has a position yet.'}`);
      map.setView(at, 17);
    } catch {
      say('The address search is not available.');
    }
  };
  find('[data-find-address]').addEventListener('click', findAddress);

  // Enter goes to the first camera found that is on the map; with no camera found, it looks for an address.
  search.addEventListener('keydown', (event) => {
    if (event.key !== 'Enter') return;
    const found = cards.filter((card) => !card.hidden);
    if (place || !found.length) findAddress();
    else found.find((card) => markers.has(card.dataset.camera))?.querySelector('[data-locate]')?.click();
  });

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

  // The pins were fitted while the map was visible. Coming from the table, they are fitted again once it has a size.
  showView(savedView);
  if (savedView === 'table') {
    whenMapFirstShown = () => {
      whenMapFirstShown = null;
      map.invalidateSize();
      fit();
    };
  }
})();
