(() => {
  const dialog = document.querySelector('#offline-settings');
  const profile = localStorage.getItem('board-profile') || 'Default';
  const panel = document.createElement('section');
  panel.innerHTML = `
    <style>
      #offline-settings { max-height:90dvh; overflow:auto }
      #offline-settings section { margin:18px 0; border-block:1px solid #536985; padding:12px 0 }
      #offline-settings details { margin-top:10px }
      #offline-settings summary { cursor:pointer; font-weight:bold }
      #offline-settings [role=status] { font-size:14px; color:#b5ddff }
      #offline-settings [role=alert] { color:#ffd08c }
    </style>
    <div id="app-status" role="status">Preparing offline files…</div>
    <button id="install-app" hidden>Install app</button>
    <button id="repair-app">Check for updates and repair</button>
    <div id="space"></div><small role="alert" id="space-warning"></small>
    <button id="persist">Request persistent storage</button>
    <details id="backups"><summary>Portable profile backup</summary>
      <small>Back up this profile’s games, decks, campaigns and Endeavor progress. Artwork and browser preferences are separate. Only open backups you trust.</small>
      <br><button id="export-profile">Download backup</button>
      <form id="restore-profile">
        <label>New profile name<input required maxlength="32" name="name"></label>
        <label>Backup file<input required type="file" accept=".json" name="file"></label>
        <button>Restore as new profile</button>
      </form>
      <div id="backup-status" role="status"></div>
    </details>`;
  dialog.querySelector('#art-panel').before(panel);
  const el = id => panel.querySelector('#' + id);
  const status = text => { el('app-status').textContent = text; };
  const supported = isSecureContext && 'serviceWorker' in navigator && 'caches' in window;
  if (!supported) {
    status('Use HTTPS or localhost for offline installation, card storage and backups.');
    for (const id of ['persist', 'repair-app', 'backups']) el(id).hidden = true;
    return;
  }

  async function storage() {
    const usage = await navigator.storage?.estimate?.();
    const persistent = await navigator.storage?.persisted?.();
    const mib = value => Math.round(value / 1048576);
    el('space').textContent = usage?.quota ? mib(usage.usage) + ' of ' + mib(usage.quota) + ' MiB used' : 'Storage estimate unavailable';
    el('persist').hidden = persistent || !navigator.storage?.persist;
    el('space-warning').textContent = usage?.quota - usage?.usage < 128 * 1048576
      ? 'Low space. Back up your profiles and free storage before playing.'
      : persistent ? 'Persistent storage enabled. Keep a backup before clearing site data.'
        : 'Your browser may remove local data. Keep a backup.';
  }
  el('persist').onclick = async () => {
    const granted = await navigator.storage.persist();
    await storage();
    if (!granted) el('space-warning').textContent = 'Persistence was not granted. Keep a backup.';
  };
  new MutationObserver(() => { if (dialog.open) storage(); }).observe(dialog, { attributes: true, attributeFilter: ['open'] });
  storage();

  async function transfer(name, file) {
    const worker = new Worker('/backup.js', { type: 'module' });
    el('backup-status').textContent = 'Checking profile…';
    try {
      const blob = await new Promise((resolve, reject) => {
        worker.onmessage = ({ data }) => data.error ? reject(new Error(data.error)) : resolve(data.backup);
        worker.onerror = event => reject(new Error(event.message || 'Backup worker unavailable.'));
        worker.postMessage({ profile: name, file });
      });
      if (file) {
        const names = new Set(JSON.parse(localStorage.getItem('board-names') || '[]'));
        names.add(name);
        localStorage.setItem('board-names', JSON.stringify([...names]));
        localStorage.setItem('board-profile', name);
        location.replace('/?ui=v2');
      } else {
        const link = document.createElement('a');
        link.download = 'champions-' + name.replace(/[^\w-]/g, '_') + '.json';
        link.href = URL.createObjectURL(blob);
        link.click();
        setTimeout(() => URL.revokeObjectURL(link.href), 60000);
        el('backup-status').textContent = 'Backup prepared. Check your downloads.';
      }
    } catch (error) { el('backup-status').textContent = 'Backup failed. ' + error.message; }
    finally { worker.terminate(); }
  }
  el('export-profile').onclick = () => transfer(profile);
  el('restore-profile').onsubmit = event => {
    event.preventDefault();
    const fields = new FormData(event.target);
    const name = fields.get('name').trim();
    if (!name || [...dialog.querySelector('#profiles').options].some(option => option.value === name))
      return el('backup-status').textContent = 'Choose a new profile name.';
    transfer(name, fields.get('file'));
  };

  window.addEventListener('beforeinstallprompt', event => {
    event.preventDefault();
    el('install-app').hidden = false;
    el('install-app').onclick = async () => {
      el('install-app').hidden = true;
      await event.prompt();
    };
  });

  async function start() {
    const registration = await navigator.serviceWorker.register('/sw.js', { updateViaCache: 'none' });
    const describe = () => {
      if (registration.waiting && registration.active)
        status('Update ready. Close all game windows and reopen to apply it.');
      else if (registration.installing) status('Downloading verified offline files…');
      else if (registration.active) status('Offline files ready.');
      else status('Offline installation failed. Reconnect and retry.');
    };
    const watch = () => {
      registration.installing?.addEventListener('statechange', describe);
      describe();
    };
    registration.addEventListener('updatefound', watch);
    navigator.serviceWorker.addEventListener('controllerchange', describe);
    watch();
    const update = () => registration.update().catch(() => status('Update check unavailable. Try again online.'));
    window.addEventListener('online', update);
    setInterval(() => { if (!document.hidden && navigator.onLine) update(); }, 3600000);
    el('repair-app').onclick = async () => {
      await update();
      if (!registration.active || registration.waiting || registration.installing) return describe();
      status('Checking cached files…');
      const channel = new MessageChannel();
      channel.port1.onmessage = event => {
        if (event.data) describe();
        else status('Repair incomplete. Reconnect or free storage, then retry.');
      };
      registration.active.postMessage('repair', [channel.port2]);
    };
  }
  start().catch(error => status('Offline setup unavailable. ' + error.message));
})();
