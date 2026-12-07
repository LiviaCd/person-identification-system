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

// Confirm destructive actions (e.g. deleting a person) before the form submits.
document.querySelectorAll('[data-confirm]').forEach((form) => {
  form.addEventListener('submit', (e) => {
    const message = form.getAttribute('data-confirm');
    if (message && !window.confirm(message)) {
      e.preventDefault();
    }
  });
});

// Light/dark theme, remembered on this browser.
document.querySelector('[data-theme-toggle]')?.addEventListener('click', () => {
  const root = document.documentElement;
  const next = root.dataset.theme === 'dark' ? 'light' : 'dark';
  root.dataset.theme = next;
  localStorage.setItem('theme', next);
});
