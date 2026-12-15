import { chromium } from 'playwright';
import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../../.local/wasm-board/', import.meta.url));
const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 1600, height: 1000 } });
const errors = [];
page.on('pageerror', e => errors.push(e.message));
page.on('websocket', socket => errors.push(socket.url()));
page.on('console', m => { if (/Unhandled exception|JSException|^crit:/.test(m.text())) errors.push(m.text()); });
await page.route('**/*', route => {
  const { origin, pathname } = new URL(route.request().url());
  if (origin !== 'https://board.test' || /^\/(api|gamehub|__local)\b/.test(pathname)) {
    errors.push(route.request().url());
    return route.abort();
  }
  const path = root + (pathname === '/' ? 'index.html' : pathname.slice(1));
  if (!existsSync(path)) {
    if (!pathname.startsWith('/images/')) errors.push(pathname);
    return route.fulfill({ status: 404 });
  }
  return route.fulfill({ path });
});
try {
  page.setDefaultTimeout(30000);
  await page.goto('https://board.test/?ui=v2');
  const button = name => page.getByRole('button', { name, exact: true }).filter({ visible: true }).first();
  for (const name of ['Build one', 'Choose a precon', 'Spider-Man', 'Choose', 'Rhino', 'Start this scenario']) {
    // The landing page also has a quick-play picker above the custom scenario.
    if (name === 'Choose a precon') await page.getByRole('button', { name, exact: true }).last().click();
    else await button(name).click();
  }
  await button('Keep this hand').waitFor();
  if (await button('Got it').isVisible()) await button('Got it').click();
  const state = () => page.evaluate(async () =>
    (await fetch('/api/game/' + location.pathname.split('/').at(-1) + '/state')).json());
  const before = await state();
  await button('Keep this hand').click();
  await button('Hero').click();
  await button('Attack').waitFor();
  const after = await state();
  assert.ok(after.localRevision >= before.localRevision + 2);
  // The client didn't issue this command. Only a pushed StateUpdated can flip the UI.
  const undo = await page.evaluate(async () => {
    const path = '/api/game/' + location.pathname.split('/').at(-1) + '/undo';
    const response = await fetch(path, { method: 'POST' });
    return response.json();
  });
  assert.equal(undo.localRevision, after.localRevision + 1);
  await button('Hero').waitFor();
  const challenges = await page.evaluate(async () =>
    (await (await fetch('/data/vt-challenges.json')).json()).challenges);
  assert.ok(challenges.length > 0 && challenges.every(item => !item.isCustomContent));
  assert.deepEqual(errors, []);
  console.log('W2 board passed', before.localRevision, after.localRevision, undo.localRevision, challenges.length);
} catch (error) {
  console.error(errors, (await page.locator('body').innerText()).slice(-1200));
  throw error;
} finally {
  await browser.close();
}
