// The trace of a person on a map: a numbered pin for every camera where they were seen, with the
// times in its popup, and a line through the stops of each visit in the order they happened.
(() => {
  const container = document.querySelector('[data-trace-map]');
  if (!container) return;

  if (typeof L === 'undefined') {
    container.textContent = 'The map could not be loaded.';
    return;
  }

  const stops = JSON.parse(container.dataset.stops);

  const map = L.map(container);
  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  }).addTo(map);

  // Stops at the same place share one pin, so the numbers do not hide each other.
  const places = new Map();
  stops.forEach((stop) => {
    const key = `${stop.latitude},${stop.longitude}`;
    if (!places.has(key)) places.set(key, { latlng: L.latLng(stop.latitude, stop.longitude), stops: [] });
    places.get(key).stops.push(stop);
  });

  const text = (tag, content) => {
    const element = document.createElement(tag);
    element.textContent = content;
    return element;
  };

  places.forEach((place) => {
    const numbers = place.stops.map((stop) => stop.number).join(', ');
    const icon = L.divIcon({
      className: 'trace-pin',
      html: `<span>${place.stops.length > 1 ? place.stops[0].number + '…' : place.stops[0].number}</span>`,
      iconSize: [30, 30],
      iconAnchor: [15, 15],
    });

    // Camera names and times come from the server and users: they go in as text, never as HTML.
    const first = place.stops[0];
    const last = place.stops[place.stops.length - 1];
    const sameDay = first.date === last.date;

    const summary = place.stops.length === 1
      ? `Seen once, at ${first.clock}, ${first.date}`
      : sameDay
        ? `Seen ${place.stops.length} times between ${first.clock} and ${last.clock}, ${first.date}`
        : `Seen ${place.stops.length} times, from ${first.date} ${first.clock} to ${last.date} ${last.clock}`;

    const popup = document.createElement('div');
    popup.className = 'trace-popup';
    popup.append(text('strong', first.camera), text('div', summary));

    const list = document.createElement('ol');
    place.stops.forEach((stop) => {
      const item = document.createElement('li');
      item.append(text('span', sameDay ? stop.clock : `${stop.date}, ${stop.clock}`), text('small', ` · stop ${stop.number} of ${stops.length}`));
      list.append(item);
    });
    popup.append(list);

    L.marker(place.latlng, { icon, title: `${first.camera}: stop ${numbers}` }).bindPopup(popup).addTo(map);
  });

  const visits = new Map();
  stops.forEach((stop) => {
    if (!visits.has(stop.session)) visits.set(stop.session, []);
    visits.get(stop.session).push(L.latLng(stop.latitude, stop.longitude));
  });
  visits.forEach((points) => {
    if (points.length > 1) L.polyline(points, { color: '#0b7a75', weight: 3, opacity: 0.7, dashArray: '6 6' }).addTo(map);
  });

  const all = [...places.values()].map((place) => place.latlng);
  if (all.length === 1) {
    map.setView(all[0], 16);
  } else {
    map.fitBounds(L.latLngBounds(all), { padding: [30, 30], maxZoom: 17 });
  }
})();
