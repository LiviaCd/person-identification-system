// Drag-and-drop / click-to-pick preview for photo upload dropzones.
document.querySelectorAll('[data-dropzone]').forEach((zone) => {
  const input = zone.querySelector('input[type="file"]');
  const preview = zone.querySelector('[data-dropzone-preview]');
  const title = zone.querySelector('[data-dropzone-title]');
  const submitBtn = zone.closest('form')?.querySelector('[data-submit-on-file]');

  const showPreview = (file) => {
    if (!file || !file.type.startsWith('image/')) return;
    const reader = new FileReader();
    reader.onload = (e) => {
      if (preview) {
        preview.src = e.target.result;
      }
      zone.classList.add('dropzone--has-preview');
      if (title) {
        title.textContent = file.name;
      }
      if (submitBtn) {
        submitBtn.disabled = false;
      }
    };
    reader.readAsDataURL(file);
  };

  input?.addEventListener('change', () => showPreview(input.files?.[0]));

  ['dragenter', 'dragover'].forEach((evt) =>
    zone.addEventListener(evt, (e) => {
      e.preventDefault();
      zone.classList.add('dropzone--active');
    })
  );

  ['dragleave', 'drop'].forEach((evt) =>
    zone.addEventListener(evt, (e) => {
      e.preventDefault();
      zone.classList.remove('dropzone--active');
    })
  );

  zone.addEventListener('drop', (e) => {
    const file = e.dataTransfer?.files?.[0];
    if (file && input) {
      input.files = e.dataTransfer.files;
      showPreview(file);
    }
  });
});

// A tile that sends its form as soon as a photo is chosen or dropped on it.
document.querySelectorAll('[data-autosubmit]').forEach((tile) => {
  const input = tile.querySelector('input[type="file"]');
  const label = tile.querySelector('[data-autosubmit-label]');
  const form = tile.closest('form');

  const send = () => {
    if (!input?.files?.length || tile.classList.contains('is-busy')) return;
    tile.classList.add('is-busy');
    if (label) label.textContent = 'Uploading…';
    form.requestSubmit();
  };

  input?.addEventListener('change', send);

  ['dragenter', 'dragover'].forEach((name) =>
    tile.addEventListener(name, (e) => {
      e.preventDefault();
      tile.classList.add('is-active');
    })
  );

  ['dragleave', 'drop'].forEach((name) =>
    tile.addEventListener(name, (e) => {
      e.preventDefault();
      tile.classList.remove('is-active');
    })
  );

  tile.addEventListener('drop', (e) => {
    const files = e.dataTransfer?.files;
    if (files?.length && input) {
      input.files = files;
      send();
    }
  });
});

// Destructive forms (data-confirm) are asked about in the app's own dialog before they are sent.
const createConfirmDialog = () => {
  const dialog = document.createElement('dialog');
  dialog.className = 'confirm';
  dialog.setAttribute('role', 'alertdialog');
  dialog.setAttribute('aria-labelledby', 'confirmTitle');
  dialog.setAttribute('aria-describedby', 'confirmMessage');
  dialog.innerHTML = `
    <form method="dialog" class="confirm__body">
      <span class="confirm__icon" aria-hidden="true">
        <svg viewBox="0 0 24 24"><path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3" /></svg>
      </span>
      <h2 class="confirm__title" id="confirmTitle">Confirm deletion</h2>
      <p class="confirm__message" id="confirmMessage"></p>
      <div class="confirm__actions">
        <button type="submit" class="btn btn-secondary" value="cancel" autofocus>Cancel</button>
        <button type="submit" class="btn btn-destructive" value="delete">Delete</button>
      </div>
    </form>`;
  // A click on the backdrop lands on the dialog itself, not on anything inside it.
  dialog.addEventListener('click', (e) => {
    if (e.target === dialog) dialog.close();
  });
  document.body.append(dialog);
  return dialog;
};

let confirmDialog = null;
const confirmedForms = new WeakSet();

document.addEventListener('submit', (e) => {
  const form = e.target;
  const message = form.getAttribute('data-confirm');
  if (!message || confirmedForms.delete(form)) return;
  e.preventDefault();

  const { submitter } = e;
  confirmDialog ??= createConfirmDialog();
  confirmDialog.querySelector('.confirm__message').textContent = message;
  // Escape closes without setting a value, so an earlier "delete" must not be left over.
  confirmDialog.returnValue = '';
  confirmDialog.addEventListener(
    'close',
    () => {
      if (confirmDialog.returnValue !== 'delete') return;
      confirmedForms.add(form);
      form.requestSubmit(submitter);
    },
    { once: true }
  );
  confirmDialog.showModal();
});

// A form that takes a while (data-loading) shows it on its button, which cannot be pressed twice.
const stopLoading = [];
document.addEventListener('submit', (e) => {
  const label = e.target.getAttribute('data-loading');
  const button = e.submitter;
  if (!label || e.defaultPrevented || !button) return;
  const before = button.getAttribute('aria-label');
  button.classList.add('is-loading');
  button.setAttribute('aria-busy', 'true');
  button.setAttribute('aria-label', label);
  // Disabled only after the browser has taken the form.
  setTimeout(() => (button.disabled = true));
  stopLoading.push(() => {
    button.classList.remove('is-loading');
    button.removeAttribute('aria-busy');
    if (before === null) button.removeAttribute('aria-label');
    else button.setAttribute('aria-label', before);
    button.disabled = false;
  });
});
// Coming back with the Back button shows the page as it was left: the buttons are freed.
window.addEventListener('pageshow', () => stopLoading.splice(0).forEach((stop) => stop()));

// Light/dark theme, remembered on this browser.
document.querySelector('[data-theme-toggle]')?.addEventListener('click', () => {
  const root = document.documentElement;
  const next = root.dataset.theme === 'dark' ? 'light' : 'dark';
  root.dataset.theme = next;
  localStorage.setItem('theme', next);
});

// The persons list as boxes or as a table, remembered on this browser.
const showSavedView = () => {
  const view = localStorage.getItem('personsView') === 'table' ? 'table' : 'boxes';
  document.querySelectorAll('[data-view-switch] [data-view]').forEach((button) =>
    button.setAttribute('aria-pressed', button.dataset.view === view)
  );
  const list = document.querySelector('[data-people]');
  if (list) list.dataset.people = view;
};
document.querySelectorAll('[data-view-switch] [data-view]').forEach((button) =>
  button.addEventListener('click', () => {
    localStorage.setItem('personsView', button.dataset.view);
    showSavedView();
  })
);
showSavedView();

// Search while typing: the server renders the page, and only the marked parts of it are replaced.
document.querySelectorAll('[data-live-search]').forEach((form) => {
  const input = form.querySelector('input[type="search"]');
  let timer = null;
  let request = null;
  let shown = input.value.trim();

  const search = async () => {
    clearTimeout(timer);
    const term = input.value.trim();
    if (term === shown) return;
    request?.abort();
    request = new AbortController();
    const url = new URL(location.pathname, location.origin);
    if (term) url.searchParams.set('q', term);
    try {
      const response = await fetch(url, { signal: request.signal });
      // A sign-in page instead of the list means the session ended: let the browser go there.
      if (!response.ok || response.redirected) throw new Error(response.statusText);
      const page = new DOMParser().parseFromString(await response.text(), 'text/html');
      document.querySelectorAll('[data-live-region]').forEach((region) => {
        const fresh = page.querySelector(`[data-live-region="${region.dataset.liveRegion}"]`);
        if (fresh) region.innerHTML = fresh.innerHTML;
      });
      history.replaceState(null, '', url);
      shown = term;
      showSavedView();
    } catch (error) {
      if (error.name !== 'AbortError') location.assign(url);
    }
  };

  input.addEventListener('input', () => {
    clearTimeout(timer);
    timer = setTimeout(search, 250);
  });
  form.addEventListener('submit', (e) => {
    e.preventDefault();
    search();
  });
  document.addEventListener('keydown', (e) => {
    if (e.key !== '/' || e.target.closest('input, textarea, select, dialog')) return;
    e.preventDefault();
    input.focus();
    input.select();
  });
});

// A face picture opens larger; Escape, the button or a click outside the card closes it.
document.querySelectorAll('.face-view').forEach((view) => {
  document.addEventListener('click', (e) => {
    const button = e.target.closest('[data-face-zoom]');
    if (!button) return;
    view.querySelector('img').src = button.dataset.faceZoom;
    view.querySelector('p').textContent = button.dataset.caption;
    view.showModal();
  });
  view.addEventListener('click', (e) => {
    if (e.target === view) view.close();
  });
});
