// Shows the source fields that fit the kind of camera and, for a network camera, the URL they make.
// The server builds the real URL; the password is never written on the page.
(() => {
  const root = document.querySelector('[data-camera-source]');
  if (!root) return;

  const form = root.closest('form');
  const kind = form.querySelector('[data-camera-kind]');
  const preview = root.querySelector('[data-url-preview]');
  const value = (name) => root.querySelector(`[data-part="${name}"]`).value.trim();
  const defaults = {
    Rtsp: { scheme: 'rtsp', port: '554', path: 'stream' },
    HttpStream: { scheme: 'http', port: '8080', path: 'video' },
  };

  const update = () => {
    const network = defaults[kind.value];
    root.querySelectorAll('[data-for]').forEach((group) => {
      group.hidden = !group.dataset.for.split(' ').includes(kind.value);
    });
    if (!network) return;

    root.querySelector('[data-part="port"]').placeholder = network.port;
    root.querySelector('[data-part="path"]').placeholder = network.path;

    const host = value('host');
    const user = value('user');
    preview.textContent = host
      ? `${network.scheme}://${user ? `${user}:••••@` : ''}${host}:${value('port') || network.port}/${(value('path') || network.path).replace(/^\/+/, '')}`
      : 'Leave these fields empty to keep the current source.';
  };

  kind.addEventListener('change', update);
  root.addEventListener('input', update);
  update();
})();
