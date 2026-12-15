const byId = id => document.getElementById(id);
const text = (id, value) => { byId(id).textContent = value; };
const worker = new Worker('./worker.js', { type: 'module' });
const lock = busy => document.querySelectorAll('button').forEach(button => button.disabled = busy);
let sent;
function send(type, index) {
  lock(true);
  text('error', '');
  sent = performance.now();
  worker.postMessage({ type, index });
}
const mib = n => (n / 1048576).toFixed(1);
function fail(error) {
  text('error', error);
  lock(false);
  console.error(error);
}
worker.onerror = event => fail(event.message);
worker.onmessage = ({ data }) => {
  if (data.error) return fail(data.error);
  lock(false);
  const { state: s, catalog: c, startup, memory } = data;
  if (data.type === 'check') {
    text('result', 'Parity passed · ' + data.actual.hashes.length + ' checkpoints · ' +
      data.actual.games.reduce((n, game) => n + game.Commands, 0) + ' simulated commands');
  } else {
    byId('board').hidden = false;
    text('turn', s.phase === 'GameOver' ? s.result : 'Round ' + s.turn + ' / ' + s.phase);
    text('save', (data.restored ? 'Restored' : 'Saved') + ' · ' + s.revision);
    text('form', s.form);
    text('player', s.player);
    text('health', s.hp + ' HP');
    text('enemy', s.enemy);
    text('enemyHealth', s.enemyHp + ' HP');
    text('scheme', 'Main scheme · ' + s.threat + ' / ' + s.limit + ' threat');
    text('prompt', s.prompt);
    byId('hand').replaceChildren(...s.hand.map(name => {
      const span = document.createElement('span');
      span.textContent = name;
      return span;
    }));
    byId('actions').replaceChildren(...s.actions.map((label, index) => {
      const button = document.createElement('button');
      button.textContent = label;
      button.onclick = () => send('act', index);
      return button;
    }));
    text('catalog', c.heroes + ' heroes · ' + c.scenarios + ' scenarios · ' + c.setups.toLocaleString() + ' listed setups');
    text('metrics', 'Runtime ' + Math.round(startup.runtimeMs) + ' ms · Catalog ' + Math.round(startup.catalogMs) +
      ' ms · Managed heap ' + mib(s.heap) + ' MiB' + (memory ? ' · WASM ' + mib(memory) + ' MiB' : '') +
      ' · Last action ' + data.computeMs.toFixed(1) + ' ms · Storage ' + data.saveMs.toFixed(1) + ' ms');
  }
  // The smoke runner reads the same rendered action results on desktop and Android.
  window.probeResult = { ...data, totalMs: performance.now() - sent, readyMs: performance.now() };
};
byId('check').onclick = () => { text('result', 'Running two seeded games…'); send('check'); };
byId('reset').onclick = () => { if (confirm('Replace the saved lab game?')) send('reset'); };
send('boot');
