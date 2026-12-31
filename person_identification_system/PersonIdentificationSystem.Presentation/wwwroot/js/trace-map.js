// The trace of a person: a map with one pin per place, a list of stays, and a time line with one lane
// per place. Selecting in any of them selects in all of them.
// Camera names come from the server and users: they go into the page as text, never as HTML.
(() => {
  // The filters apply by themselves. The slider waits until it stops moving; a typed value
  // applies on Enter or when the box is left.
  const form = document.querySelector('[data-trace-filter]');
  if (form) {
    const slider = form.elements.minConfidence;
    const typed = form.querySelector('#confidenceValue');
    const applied = slider.value;
    let pending;
    const apply = (wait) => {
      clearTimeout(pending);
      if (slider.value !== applied) pending = setTimeout(() => form.requestSubmit(), wait);
    };

    slider.addEventListener('input', () => {
      clearTimeout(pending);
      typed.value = slider.value;
    });
    slider.addEventListener('change', () => apply(500));

    // The slider carries the value that is sent, so it follows every valid keystroke.
    typed.addEventListener('input', () => {
      clearTimeout(pending);
      if (typed.value !== '' && typed.validity.valid) slider.value = typed.value;
    });
    typed.addEventListener('change', () => {
      if (typed.value === '' || !typed.validity.valid) {
        typed.reportValidity();
        return;
      }
      apply(0);
    });
    typed.addEventListener('keydown', (event) => {
      if (event.key !== 'Enter') return;
      event.preventDefault();
      if (typed.reportValidity()) apply(0);
    });
  }

  const root = document.querySelector('[data-trace]');
  if (!root) return;

  const NEAR_KM = 0.3; // cameras this close are one place, so their pins do not cover each other
  const MAX_KMH = 150; // faster than this between two places is not possible
  const VISIT_GAP_S = 900;
  const COLORS = ['#0b7a75', '#3b4cca', '#9a5b00', '#7b3fa0', '#1f6f3f', '#a3266b'];

  const find = (selector) => root.querySelector(selector);
  const element = (tag, className, content) => {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (content !== undefined) node.textContent = content;
    return node;
  };
  const button = (className, content) => {
    const node = element('button', className, content);
    node.type = 'button';
    return node;
  };
  const positioned = (place) => place.latitude != null;
  const km = (a, b) => {
    const rad = (degrees) => (degrees * Math.PI) / 180;
    const h = Math.sin(rad(b.latitude - a.latitude) / 2) ** 2
      + Math.cos(rad(a.latitude)) * Math.cos(rad(b.latitude)) * Math.sin(rad(b.longitude - a.longitude) / 2) ** 2;
    return 12742 * Math.asin(Math.sqrt(h));
  };
  const distance = (value) => (value < 10 ? `${value.toFixed(1)} km` : `${Math.round(value)} km`);
  const duration = (seconds) => (seconds < 60 ? `${seconds} s` : `${Math.round(seconds / 60)} min`);

  const stops = JSON.parse(root.dataset.stops);

  // Places
  const places = [];
  const placeOf = new Map();
  stops.forEach((stop) => {
    let place = placeOf.get(stop.camera);
    if (!place) {
      place = stop.latitude != null
        ? places.find((candidate) => positioned(candidate) && km(candidate, stop) < NEAR_KM)
        : undefined;
      if (!place) {
        place = { latitude: stop.latitude, longitude: stop.longitude, cameras: [] };
        places.push(place);
      }
      place.cameras.push(stop.camera);
      placeOf.set(stop.camera, place);
    }
    stop.place = place;
  });
  let letter = 0;
  places.forEach((place) => {
    // The shortest camera name stands for the place.
    place.name = [...place.cameras].sort((a, b) => a.length - b.length)[0];
    place.key = positioned(place) ? String.fromCharCode(65 + (letter % 26)) : '?';
    place.color = positioned(place) ? COLORS[letter++ % COLORS.length] : '#5d6775';
  });

  // Jumps
  stops.forEach((stop, i) => {
    const previous = stops[i - 1];
    stop.index = i;
    stop.jump = null;
    if (!previous || previous.place === stop.place || !positioned(previous.place) || !positioned(stop.place)) return;
    const length = km(previous.place, stop.place);
    const seconds = stop.at - previous.at;
    if (length / (Math.max(seconds, 1) / 3600) > MAX_KMH) stop.jump = { km: length, seconds, from: previous };
  });

  // Blocks: a stay in one place, or a run of sightings that jump between places.
  const blocks = [];
  stops.forEach((stop, i) => {
    const block = blocks[blocks.length - 1];
    const gap = block && stop.at - block.stops[block.stops.length - 1].at > VISIT_GAP_S;
    const newVisit = !block || gap || stop.visit !== block.stops[0].visit;
    const jumping = Boolean(stop.jump || stops[i + 1]?.jump);
    if (!newVisit && block.jumping === jumping && (jumping || block.place === stop.place)) block.stops.push(stop);
    else blocks.push({ place: stop.place, jumping, newVisit, stops: [stop] });
    stop.block = blocks.length - 1;
  });

  let current = 0;
  let timer = null;
  let map = null;
  let jumpLayer = null;
  const markers = new Map();
  const play = find('[data-play]');
  const time = find('[data-time]');

  // The room the floating panels take, so that pins are never placed under them.
  function padding() {
    const page = root.getBoundingClientRect();
    const floating = window.matchMedia('(min-width: 1081px)').matches;
    const size = (selector) => (floating ? find(selector)?.getBoundingClientRect() : null);
    const bar = size('.map-screen__bar');
    const list = size('.map-screen__side');
    const strip = size('.trace-strip');
    const tools = size('.map-screen__tools');
    return {
      paddingTopLeft: [(tools ? tools.right - page.left : 0) + 40, (bar ? bar.bottom - page.top : 0) + 60],
      // The pin names open to the right, so that side gets more room.
      paddingBottomRight: [(list?.width ? page.right - list.left : 0) + 140, (strip?.height ? page.bottom - strip.top : 0) + 60],
    };
  }

  function zoomTo(place) {
    if (!map || !positioned(place)) return;
    const point = [place.latitude, place.longitude];
    map.flyToBounds([point, point], { ...padding(), maxZoom: 16, duration: 0.6 });
  }

  function stopPlaying() {
    clearInterval(timer);
    timer = null;
    if (play) play.textContent = 'Play';
  }

  function select(i, move = true) {
    const stop = stops[i];
    if (!stop) return;
    current = i;
    time.value = i;
    time.setAttribute('aria-valuetext', `${stop.date} ${stop.clock}, ${stop.camera}`);
    find('[data-now]').replaceChildren(
      element('strong', '', stop.camera),
      element('span', '', `${stop.date} ${stop.clock}, confidence ${stop.confidence.toFixed(2)}, ${i + 1} of ${stops.length}`),
    );
    find('[data-zoom]').disabled = !map || !positioned(stop.place);

    root.querySelectorAll('[data-block], [data-stop]').forEach((node) => node.removeAttribute('aria-current'));
    root.querySelectorAll('[data-detail]').forEach((node) => { node.hidden = Number(node.dataset.detail) !== stop.block; });
    find(`[data-block="${stop.block}"]`).setAttribute('aria-current', 'true');
    const row = find(`[data-stop="${i}"]`);
    row.setAttribute('aria-current', 'true');
    if (move) row.scrollIntoView({ block: 'nearest' });

    markers.forEach((marker, place) => {
      marker.getElement()?.firstChild.classList.toggle('is-selected', place === stop.place);
      marker.setZIndexOffset(place === stop.place ? 1000 : 0);
    });
    // Pan only when the place is outside the view, so the map stays still while it is being read.
    if (map && move && positioned(stop.place)) {
      map.panInside([stop.place.latitude, stop.place.longitude], padding());
    }
  }

  function renderSummary() {
    if (!stops.length) return;
    const box = find('[data-trace-summary]');
    const last = stops[stops.length - 1];
    box.append(
      element('strong', '', `Last seen: ${last.place.name}, ${last.date} ${last.clock.slice(0, 5)}`),
      element('div', 'muted', `${stops.length} sighting(s) in ${places.length} place(s)`),
    );

    const jumps = stops.filter((stop) => stop.jump);
    if (jumps.length) {
      const warning = button('alert alert-danger', `${jumps.length} impossible jump(s) between distant places. Check for a false match or a wrong camera position.`);
      warning.addEventListener('click', () => {
        stopPlaying();
        select(jumps[0].jump.from.index);
      });
      box.append(warning);
    }

    const unplaced = places.filter((place) => !positioned(place));
    if (unplaced.length) {
      const note = element('div', 'alert alert-warning', `Not on the map, no camera position: ${unplaced.map((place) => place.name).join(', ')}. `);
      const link = element('a', 'link-accent', 'Set it on Cameras');
      link.href = '/Cameras';
      note.append(link);
      box.append(note);
    }
  }

  function renderList() {
    const list = find('[data-trace-list]');
    let visit = 0;
    blocks.forEach((block, k) => {
      const first = block.stops[0];
      const last = block.stops[block.stops.length - 1];
      if (block.newVisit) list.append(element('h2', 'trace-visit', `Visit ${++visit}, ${first.date} from ${first.clock.slice(0, 5)}`));

      const item = button('trace-item');
      item.dataset.block = k;
      const kind = block.jumping ? ' trace-badge--jump' : positioned(block.place) ? '' : ' trace-badge--none';
      const badge = element('span', `trace-badge${kind}`, block.jumping ? '!' : block.place.key);
      badge.style.setProperty('--c', block.place.color);

      let title = block.place.name;
      let detail = `${block.stops.length} sighting(s), best ${Math.max(...block.stops.map((stop) => stop.confidence)).toFixed(2)}`;
      if (block.jumping) {
        title = [...new Set(block.stops.map((stop) => stop.place.name))].join(' and ');
        const jumps = block.stops.filter((stop) => stop.jump);
        if (jumps.length === 1) detail = `${distance(jumps[0].jump.km)} in ${duration(jumps[0].jump.seconds)}, not possible`;
        else if (jumps.length) detail = `${jumps.length} impossible jumps, up to ${distance(Math.max(...jumps.map((stop) => stop.jump.km)))}`;
      }

      const middle = element('span');
      middle.append(element('b', '', title), element('small', '', detail));
      const when = element('span', 'trace-item__when', first.clock.slice(0, 5));
      when.append(element('br'), element('small', '', duration(last.at - first.at)));
      item.append(badge, middle, when);
      item.addEventListener('click', () => {
        stopPlaying();
        select(first.index);
      });

      const rows = element('div', 'trace-detail');
      rows.dataset.detail = k;
      rows.hidden = true;
      block.stops.forEach((stop) => {
        const row = button('');
        row.dataset.stop = stop.index;
        row.append(element('span', '', `${stop.clock}  ${stop.camera}`), element('span', '', stop.confidence.toFixed(2)));
        row.addEventListener('click', () => {
          stopPlaying();
          select(stop.index);
        });
        rows.append(row);
      });
      list.append(item, rows);
    });
  }

  function renderLanes() {
    const box = find('[data-trace-lanes]');
    const start = stops[0].at;
    const span = Math.max(stops[stops.length - 1].at - start, 1);
    const percent = (seconds) => `${(seconds / span) * 100}%`;

    places.forEach((place) => {
      const lane = element('div', 'trace-lane');
      const track = element('div', 'trace-track');
      const label = element('span', '', `${place.key}  ${place.name}`);
      label.title = place.name;
      lane.append(label, track);
      blocks.filter((block) => block.jumping).forEach((block) => {
        const shade = element('em');
        shade.style.left = percent(block.stops[0].at - start);
        shade.style.width = percent(block.stops[block.stops.length - 1].at - block.stops[0].at);
        track.append(shade);
      });
      stops.filter((stop) => stop.place === place).forEach((stop) => {
        const tick = element('i');
        tick.style.left = percent(stop.at - start);
        tick.style.setProperty('--c', place.color);
        tick.title = `${stop.date} ${stop.clock}, ${stop.camera}`;
        tick.addEventListener('click', () => {
          stopPlaying();
          select(stop.index);
        });
        track.append(tick);
      });
      box.append(lane);
    });
  }

  function renderMap() {
    const container = find('[data-trace-map]');
    if (typeof L === 'undefined') {
      container.textContent = 'The map could not be loaded.';
      return;
    }

    const onMap = places.filter(positioned);
    map = L.map(container, { zoomControl: false, center: [47.0, 28.8], zoom: 7 });
    L.control.zoom({ position: 'bottomleft' }).addTo(map);
    L.control.scale({ imperial: false, position: 'bottomright' }).addTo(map);
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
    }).addTo(map);
    new ResizeObserver(() => map.invalidateSize()).observe(container);
    jumpLayer = L.layerGroup().addTo(map);

    const fit = () => {
      if (onMap.length) {
        map.fitBounds(L.latLngBounds(onMap.map((place) => [place.latitude, place.longitude])), { ...padding(), maxZoom: 16, animate: false });
      }
    };
    fit();

    // One line per pair of places, however many times the person went between them.
    const drawn = new Set();
    stops.forEach((stop, i) => {
      const previous = stops[i - 1];
      if (!previous || previous.place === stop.place || previous.visit !== stop.visit) return;
      if (!positioned(previous.place) || !positioned(stop.place)) return;
      const key = `${[places.indexOf(previous.place), places.indexOf(stop.place)].sort()}:${Boolean(stop.jump)}`;
      if (drawn.has(key)) return;
      drawn.add(key);
      const length = distance(km(previous.place, stop.place));
      L.polyline(
        [[previous.place.latitude, previous.place.longitude], [stop.place.latitude, stop.place.longitude]],
        stop.jump ? { color: '#b3261e', weight: 3, dashArray: '3 8' } : { color: '#0b7a75', weight: 4 },
      )
        .bindTooltip(stop.jump ? `${length}, not possible in this time` : length, { sticky: true })
        .addTo(stop.jump ? jumpLayer : map);
    });

    onMap.forEach((place) => {
      const own = stops.filter((stop) => stop.place === place);
      const size = Math.round(40 + Math.min(Math.sqrt(own.length) * 2, 16));
      const pin = element('div', 'trace-pin', place.key);
      pin.style.setProperty('--c', place.color);
      const tip = element('div');
      tip.append(element('div', '', place.name), element('small', '', `${own.length} sighting(s)`));
      const marker = L.marker([place.latitude, place.longitude], {
        icon: L.divIcon({ className: '', html: pin, iconSize: [size, size], iconAnchor: [size / 2, size / 2] }),
        title: place.name,
      })
        .bindTooltip(tip, { direction: 'right', offset: [size / 2, 0], permanent: true, className: 'trace-label' })
        .on('click', () => {
          stopPlaying();
          select(own[own.length - 1].index);
          zoomTo(place);
        })
        .addTo(map);
      markers.set(place, marker);
    });

    const showAll = find('[data-fit]');
    showAll.hidden = !onMap.length;
    showAll.addEventListener('click', fit);
    const jumps = find('[data-jumps]');
    jumps.hidden = !stops.some((stop) => stop.jump);
    jumps.addEventListener('click', () => {
      const show = !map.hasLayer(jumpLayer);
      if (show) jumpLayer.addTo(map);
      else jumpLayer.remove();
      jumps.setAttribute('aria-pressed', show);
    });
  }

  new ResizeObserver(([entry]) => {
    root.style.setProperty('--trace-top', `${entry.target.offsetHeight}px`);
  }).observe(find('.map-screen__bar'));
  root.style.setProperty('--trace-top', `${find('.map-screen__bar').offsetHeight}px`);

  root.querySelectorAll('[data-toggle]').forEach((toggle) => {
    toggle.addEventListener('click', () => {
      const hidden = root.classList.toggle(`is-${toggle.dataset.toggle}-hidden`);
      toggle.setAttribute('aria-pressed', !hidden);
    });
  });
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

  renderMap();
  if (!stops.length) return;

  renderSummary();
  renderList();
  renderLanes();
  find('[data-fit]').click();
  time.max = stops.length - 1;
  select(stops.length - 1, false);

  time.addEventListener('input', () => {
    stopPlaying();
    select(Number(time.value));
  });
  const step = (by) => {
    stopPlaying();
    select(Math.max(0, Math.min(stops.length - 1, current + by)));
  };
  find('[data-previous]').addEventListener('click', () => step(-1));
  find('[data-next]').addEventListener('click', () => step(1));
  find('[data-zoom]').addEventListener('click', () => zoomTo(stops[current].place));
  play.addEventListener('click', () => {
    if (timer) {
      stopPlaying();
      return;
    }
    if (current >= stops.length - 1) select(0);
    play.textContent = 'Pause';
    timer = setInterval(() => (current < stops.length - 1 ? select(current + 1) : stopPlaying()), 350);
  });
  document.addEventListener('keydown', (event) => {
    if (event.key !== 'ArrowUp' && event.key !== 'ArrowDown') return;
    if (event.target.matches('input') || (event.target !== document.body && !root.contains(event.target))) return;
    if (event.target.closest('[data-trace-map]')) return;
    event.preventDefault();
    step(event.key === 'ArrowDown' ? 1 : -1);
  });
})();
