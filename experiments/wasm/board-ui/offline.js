(() => {
  const active = localStorage.getItem('board-profile') || 'Default';
  const names = new Set(['Default', active, ...JSON.parse(localStorage.getItem('board-names') || '[]')]);
  const dialog = document.createElement('dialog');
  dialog.id = 'offline-settings';
  dialog.innerHTML = `
    <style>
      #offline-settings { color:#eff6ff; background:#142036; border:1px solid #536985; border-radius:14px;
        width:min(390px,92vw); margin:auto; padding:22px; font:16px/1.5 system-ui; }
      #offline-settings::backdrop { background:#070e1bcc; }
      #offline-settings :is(input,select,button) { max-width:100%; margin:5px 0; padding:9px; color:#fff;
        background:#263c59; border:1px solid #6280a1; border-radius:6px; font-size:16px; }
      #offline-settings label {display:block; margin-top:14px}
      #offline-settings output {display:block; overflow-wrap:anywhere}
      #offline-settings button {cursor:pointer}
      #offline-open {position:fixed; z-index:2147483640; bottom:max(6px,env(safe-area-inset-bottom)); left:6px;
        border-radius:18px; padding:7px 12px; color:#fff; background:#142036; border:1px solid #6280a1; cursor:pointer}
    </style>
    <form method="dialog"><button style="float:right">Close</button></form>
    <strong>Offline settings</strong>
    <label>Local profile<br><select id="profiles"></select></label>
    <form id="new-profile"><input required maxlength="32" size="15" placeholder="Profile name"> <button>Add</button></form>
    <small>Anyone using this device can switch profiles.</small>
    <label>Import a desktop game (.json or .json.bak)<input type="file" id="game-file" accept=".json,.bak"></label>
    <label>Import Endeavor progress (endeavor.json)<input type="file" id="journey-file" accept=".json"></label>
    <div id="journey-picker" hidden><select aria-label="Saved Endeavor"></select> <button>Import progress</button></div>
    <div id="art-panel"></div><output role="status"></output>`;
  const open = document.createElement('button');
  open.id = 'offline-open';
  open.textContent = 'Offline · ' + active;
  open.onclick = () => dialog.showModal();
  document.body.append(open, dialog);
  const select = dialog.querySelector('select');
  for (const name of names) select.add(new Option(name, name, false, name === active));
  function activate(name) {
    names.add(name);
    localStorage.setItem('board-names', JSON.stringify([...names]));
    localStorage.setItem('board-profile', name);
    location.replace('/?ui=v2');
  }
  select.onchange = () => activate(select.value);
  dialog.querySelector('#new-profile').onsubmit = event => {
    event.preventDefault();
    const name = event.target.querySelector('input').value.trim();
    if (name) activate(name);
  };
  const status = dialog.querySelector('output');
  const picker = dialog.querySelector('#journey-picker');
  dialog.querySelector('#journey-file').onchange = async event => {
    picker.hidden = true;
    const file = event.target.files[0];
    if (!file) return;
    try {
      const journeys = Object.values(JSON.parse(await file.text())).filter(entry => entry.heroes?.length);
      if (!journeys.length) throw new Error('No Endeavor progress found.');
      const choice = picker.querySelector('select');
      choice.replaceChildren();
      journeys.forEach((entry, i) =>
        choice.add(new Option((i + 1) + '. ' + entry.heroes.join(', ') + ' · ' + entry.wins + ' wins', i)));
      picker.hidden = false;
      picker.querySelector('button').onclick = async () => {
        try {
          const response = await fetch('/__local/import-endeavor', { method: 'POST', body: JSON.stringify(journeys[choice.value]) });
          if (!response.ok) throw new Error(await response.json());
          activate(active);
        } catch (error) { status.value = 'Import failed. ' + error.message; }
      };
    } catch (error) { status.value = 'Import failed. ' + error.message; }
  };
  dialog.querySelector('#game-file').onchange = async event => {
    const file = event.target.files[0];
    if (!file) return;
    try {
      const response = await fetch('/__local/import-save', { method: 'POST', body: await file.text() });
      if (!response.ok) throw new Error(await response.json());
      activate(active);
    } catch (error) { status.value = 'Import failed. ' + error.message; }
  };
})();
