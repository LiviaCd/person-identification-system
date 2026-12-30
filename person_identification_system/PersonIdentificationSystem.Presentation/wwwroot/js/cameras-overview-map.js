// A map with every camera that has a position. The colour of a pin is the status of the camera.
(() => {
  const container = document.querySelector('[data-overview-map]');
  if (!container) return;

  if (typeof L === 'undefined') {
    container.textContent = 'The map could not be loaded.';
    return;
  }

  const cameras = JSON.parse(container.dataset.cameras);
  const colours = { Online: '#17794a', Failed: '#b3261e', Connecting: '#e0a100', Offline: '#5d6775' };

  const map = L.map(container);
  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  }).addTo(map);

  // Names come from users: they are put in the popup as text, never as HTML.
  const popup = (camera) => {
    const root = document.createElement('div');
    const name = document.createElement('strong');
    name.textContent = camera.name;
    const status = document.createElement('div');
    status.textContent = camera.status + (camera.monitored ? ', watched all the time' : '');
    root.append(name, status);

    if (camera.editUrl) {
      const link = document.createElement('a');
      link.href = camera.editUrl;
      link.textContent = 'Edit';
      root.append(link);
    }
    return root;
  };

  const points = cameras.map((camera) => {
    const point = L.latLng(camera.latitude, camera.longitude);
    L.circleMarker(point, {
      radius: 9,
      color: '#ffffff',
      weight: 2,
      fillColor: colours[camera.status] ?? colours.Offline,
      fillOpacity: 1,
    }).bindPopup(popup(camera)).bindTooltip(camera.name).addTo(map);
    return point;
  });

  if (points.length === 1) {
    map.setView(points[0], 16);
  } else {
    map.fitBounds(L.latLngBounds(points), { padding: [30, 30], maxZoom: 17 });
  }
})();
