// Hover and keyboard-focus readout for the dashboard charts. Every value is also in the
// "View as table" list under each chart, so the readout only adds convenience.
(() => {
  const columns = document.querySelectorAll('.chart__col[data-tip-title]');
  if (columns.length === 0) return;

  const tip = document.createElement('div');
  tip.className = 'chart-tip';
  tip.setAttribute('role', 'tooltip');
  tip.hidden = true;
  document.body.append(tip);

  const element = (className, text) => {
    const node = document.createElement('span');
    node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
  };

  const row = (kind, count, name) => {
    const line = element('chart-tip__row');
    line.append(
      element(`chart-tip__key chart-tip__key--${kind}`),
      element('chart-tip__value', count),
      element('chart-tip__name', name)
    );
    return line;
  };

  const show = (column) => {
    const { tipTitle, tipMatched, tipNomatch } = column.dataset;
    const title = element('chart-tip__title', tipTitle);
    title.style.display = 'block';
    tip.replaceChildren(title, row('match', tipMatched, 'Matched'), row('nomatch', tipNomatch, 'No match'));
    tip.hidden = false;

    // Above the column and centred on it, kept inside the window.
    const target = column.getBoundingClientRect();
    const box = tip.getBoundingClientRect();
    const margin = 8;
    const left = Math.min(Math.max(margin, target.left + target.width / 2 - box.width / 2), window.innerWidth - box.width - margin);
    const above = target.top - box.height - margin;
    tip.style.left = `${left}px`;
    tip.style.top = `${above >= margin ? above : target.bottom + margin}px`;
  };

  const hide = () => {
    tip.hidden = true;
  };

  columns.forEach((column) => {
    column.addEventListener('pointerenter', () => show(column));
    column.addEventListener('pointerleave', hide);
    column.addEventListener('focus', () => show(column));
    column.addEventListener('blur', hide);
  });

  window.addEventListener('scroll', hide, { passive: true });
})();
