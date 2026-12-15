import { chromium, _android } from 'playwright';
import { strict as assert } from 'node:assert';
import { fileURLToPath } from 'node:url';
import { readFileSync, mkdirSync, writeFileSync } from 'node:fs';
import { execFileSync } from 'node:child_process';

process.chdir(fileURLToPath(new URL('.', import.meta.url)));
const android = process.argv.includes('--android');
const platform = android ? 'android' : 'chromium';
const expected = JSON.parse(readFileSync('dist/native.json'));
const app = 'org.championsoffline.engineprobe';
const adb = (...args) => execFileSync('adb', args, { encoding: 'utf8' }).trim();
let browser, device, page;
async function launch() {
  if (android) {
    adb('shell', 'am', 'start', '-W', '-n', app + '/.MainActivity');
    [device] = await _android.devices({ omitDriverInstall: true });
    assert(device, 'Android emulator unavailable');
    const view = await device.webView({ pkg: app }, { timeout: 60000 });
    page = await view.page();
  } else {
    browser ??= await chromium.launch();
    const context = browser.contexts()[0] ?? await browser.newContext({ viewport: { width: 390, height: 844 } });
    page = await context.newPage();
    // Serve only the APK's static assets. No socket, game API, or ASP.NET Host.
    await page.route('**/*', route => {
      const url = new URL(route.request().url());
      if (url.origin !== 'https://probe.test' || !/^\/(runtime\/[\w.-]+|[\w.-]*)$/.test(url.pathname))
        throw new Error('Unexpected request: ' + url);
      const path = 'dist' + (url.pathname === '/' ? '/index.html' : url.pathname);
      return route.fulfill({ path });
    });
  }
  page.on('console', msg => { if (['error','warning','info'].includes(msg.type())) console.log(msg.text().slice(0, 900)); });
  page.on('pageerror', e => console.error(e));
  if (!android) await page.goto('https://probe.test/');
  return wait('boot');
}
async function wait(type, previous = -1) {
  await page.waitForFunction(([type, previous]) => document.getElementById('error')?.textContent ||
    (window.probeResult?.type === type && (type !== 'act' || window.probeResult.state.revision > previous)),
    [type, previous], { timeout: 180000 });
  const message = await page.locator('#error').textContent();
  if (message) throw new Error(message);
  return page.evaluate(() => window.probeResult);
}
const report = { platform, commands: [] };
mkdirSync('reports', { recursive: true });
try {
  let data = await launch();
  console.log('Boot', data.startup, data.catalog);
  assert.deepEqual(data.catalog, expected.catalog);
  assert.equal(data.state.revision, 0);
  report.boot = { ...data.startup, readyMs: data.readyMs, managedBytes: data.state.heap, wasmBytes: data.memory };
  if (android) await device.screenshot({ path: 'reports/android.png' });
  else await page.screenshot({path: 'reports/chromium.png'});
  async function act(label) {
    assert(data.state.actions.includes(label), label + ': ' + JSON.stringify(data.state.actions));
    await page.getByRole('button', { name: label, exact: true }).first().click();
    data = await wait('act', data.state.revision);
    const { computeMs, saveMs, totalMs, state, memory } = data;
    report.commands.push({ label, computeMs, saveMs, totalMs, managedBytes: state.heap, wasmBytes: memory });
    console.log(state.turn, state.phase, state.revision, state.actions);
  }
  await act('Keep opening hand');
  await act('Change form');
  await act(data.state.actions.find(label => label.startsWith('Attack')));
  const saved = data.state;
  if (android) {
    await device.close();
    adb('shell', 'am', 'force-stop', app);
  } else await page.close();
  data = await launch();
  assert(data.restored);
  assert.deepEqual(data.state.hash, saved.hash);
  report.restoredHash = saved.hash;
  await act('End turn');
  for (let i = 0; i < 40 && !(data.state.turn === 2 && data.state.phase === 'Player'); i++) {
    const options = data.state.actions;
    await act(['ConfirmDiscard', 'Pass', 'Take attack', 'Acknowledge'].find(x => options.includes(x)) ?? options[0]);
  }
  assert.equal(data.state.turn, 2);
  assert.equal(data.state.phase, 'Player');
  await page.locator('#check').click();
  const parity = await wait('check');
  assert.deepEqual(parity.actual, expected);
  const latencies = report.commands.map(c => c.totalMs).sort((a,b) => a - b);
  report.latencyMs = { median: latencies[Math.floor(latencies.length/2)], max: latencies.at(-1) };
  report.parity = parity.actual;
  report.parityMs = parity.elapsed;
  writeFileSync('reports/' + platform + '.json', JSON.stringify(report, null, 2));
  console.log('PASS', platform, report.boot, report.commands.length, 'actions, parity ms', parity.elapsed);
} finally {
  if (android) await device?.close();
  else await browser?.close();
}
