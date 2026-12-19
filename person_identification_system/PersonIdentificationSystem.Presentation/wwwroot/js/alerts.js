// Keeps the alert list current. Every few seconds it fetches the list on its own, swaps it in,
// keeps the chosen filter, and marks alerts that are new or have a new sighting.
(() => {
  const REFRESH_MS = 3000;
  const HIGHLIGHT_MS = 4000;

  const content = document.getElementById('alertContent');
  const updated = document.getElementById('alertUpdated');
  const listUrl = content.dataset.listUrl;

  let filter = 'all';
  let known = null; // key -> sightings seen so far; null until the first render

  const rows = () => [...content.querySelectorAll('.sighting')];

  const applyFilter = () => {
    // A filter whose type has disappeared falls back to "all" instead of showing an empty list.
    const chips = [...content.querySelectorAll('[data-filter]')];
    if (!chips.some((chip) => chip.dataset.filter === filter)) filter = 'all';

    chips.forEach((chip) => {
      const active = chip.dataset.filter === filter;
      chip.classList.toggle('is-active', active);
      chip.setAttribute('aria-pressed', String(active));
    });

    rows().forEach((row) => {
      row.hidden = filter !== 'all' && row.dataset.type !== filter;
    });

    const none = content.querySelector('[data-filter-empty]');
    if (none) none.hidden = rows().some((row) => !row.hidden);
  };

  const markNew = () => {
    const current = new Map(rows().map((row) => [row.dataset.key, Number(row.dataset.sightings)]));

    if (known) {
      rows().forEach((row) => {
        const before = known.get(row.dataset.key);
        if (before === undefined || before < Number(row.dataset.sightings)) {
          row.classList.add('is-new');
          setTimeout(() => row.classList.remove('is-new'), HIGHLIGHT_MS);
        }
      });
    }

    known = current;
  };

  const showUpdateTime = () => {
    updated.textContent = new Date().toLocaleTimeString('en-GB');
  };

  content.addEventListener('click', (event) => {
    const chip = event.target.closest('[data-filter]');
    if (!chip) return;
    filter = chip.dataset.filter;
    applyFilter();
  });

  const refresh = async () => {
    // No point asking while nobody is looking at the page.
    if (!document.hidden) {
      try {
        const response = await fetch(listUrl, { cache: 'no-store' });
        if (response.redirected) {
          // The sign-in has expired: show the login page.
          location.reload();
          return;
        }
        if (response.ok) {
          content.innerHTML = await response.text();
          markNew();
          applyFilter();
          showUpdateTime();
        }
      } catch {
        // The server may be restarting: try again on the next tick.
      }
    }
    setTimeout(refresh, REFRESH_MS);
  };

  markNew();
  applyFilter();
  showUpdateTime();
  setTimeout(refresh, REFRESH_MS);
})();
