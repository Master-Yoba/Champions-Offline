import { webFixture } from './web-checks.mjs';
import { execFileSync } from 'node:child_process';
import { chromium, firefox, webkit, _android } from 'playwright';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../../.local/wasm-board/', import.meta.url));
const android = process.argv.includes('--android');
const app = 'org.championsoffline.board';
const adb = (...args) => execFileSync('adb', args, { encoding: 'utf8' });
let browser, device, page;
async function launch() {
  if (android) {
    adb('shell', 'am', 'start', '-W', '-n', app + '/.MainActivity');
    [device] = await _android.devices({ omitDriverInstall: true });
    const view = await device.webView({ pkg: app }, { timeout: 90000 });
    page = await view.page();
  } else {
    const engine = process.argv.includes('--webkit') ? webkit : process.argv.includes('--firefox') ? firefox : chromium;
    browser = await engine.launchPersistentContext('', process.argv.includes('--phone')
      ? { viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true }
      : { viewport: { width: 1600, height: 1000 } });
    page = await browser.newPage();
  }
  page.setDefaultTimeout(android ? 180000 : web ? 60000 : 30000);
  page.on('pageerror', e => errors.push(e.message));
  page.on('websocket', socket => errors.push(socket.url()));
  page.on('console', m => { if (/Unhandled exception|JSException|^crit:/.test(m.text())) errors.push(m.text()); });
  if (android) page.on('console', m => { if (m.type() === 'error') console.error(m.text().slice(0, 400)); });
}
const errors = [];
const web = process.argv.includes('--web') ? await webFixture(errors) : null;
const url = web?.url ?? 'https://board.test/?ui=v2';
await launch();
if (!android && !web) await page.route('**/*', route => {
  const { origin, pathname } = new URL(route.request().url());
  if (origin !== 'https://board.test' || /^\/(api|gamehub|__local)\b/.test(pathname)) {
    errors.push(route.request().url());
    return route.abort();
  }
  const path = root + (pathname === '/' ? 'index.html' : pathname.slice(1));
  if (existsSync(path)) return route.fulfill({ path });
  // Client-side routes (e.g. /cards) have no file on disk; serve the app shell like the host does.
  if (!/\.[a-z0-9]+$/i.test(pathname)) return route.fulfill({ path: root + 'index.html' });
  if (!pathname.startsWith('/images/')) errors.push(pathname);
  return route.fulfill({ status: 404 });
});
try {
  if (!android) await page.goto(url);
  if (web) await web.ready(page);
  if (process.env.BOARD_ART_ZIP) {
    const install = async () => {
      await page.setInputFiles('#card-zip', process.env.BOARD_ART_ZIP);
      await page.waitForFunction(() => !document.querySelector('#card-zip').disabled &&
        /Ready for offline play|failed|repair/.test(document.querySelector('#offline-settings output').value), null, { timeout: 240000 });
      assert.match(await page.locator('#offline-settings output').innerText(), /Ready for offline play/);
    };
    await install();
    await page.evaluate(async () => {
      const storage = await caches.open('champions-art-v1');
      const [first, second] = await storage.keys();
      await storage.delete(first);
      await storage.put(second, new Response('damaged'));
    });
    await install();
    await page.reload();
    await page.waitForFunction(async () => {
      const image = new Image();
      image.src = '/images/cards/01001A.webp';
      document.body.append(image);
      return new Promise(resolve => {
        image.onload = () => { if (image.src.startsWith('blob:')) { image.remove(); resolve(true); } };
      });
    });
  }
  const button = name => page.getByRole('button', { name, exact: true }).filter({ visible: true }).first();
  const villain = async name => {
    const dialog = page.getByRole('dialog', { name: 'Choose a villain', exact: true });
    await dialog.getByRole('searchbox').fill(name);
    await dialog.getByRole('button', { name, exact: true }).click();
    await page.locator('.build__picked').filter({ hasText: name }).first().waitFor();
  };
  if (process.env.BOARD_CAMPAIGN) {
    await button('Build one').waitFor();
    await page.goto(new URL('/campaigns', url).href);
    await page.getByRole('link', { name: /Agents of S.H.I.E.L.D./ }).first().click();
    await button('Start this campaign').click();
    const dossier = page.getByText('Investigation dossier', { exact: true }).first();
    await dossier.waitFor();
    await page.reload();
    await dossier.waitFor();
    await page.goto(url);
  }
  for (const name of ['Build one', 'Choose a precon', process.env.BOARD_HERO || 'Spider-Man', 'Choose', process.env.BOARD_SCENARIO || 'Rhino', 'Start this scenario']) {
    if (name === 'Start this scenario' && process.env.BOARD_SCHEMES) {
      const pair = process.env.BOARD_SCHEMES.split('+');
      assert.equal(pair.length, 2);
      for (const [index, title] of pair.entries()) {
        const picker = page.locator('.field').filter({ hasText: `Stage ${index + 1} main scheme` }).locator('select');
        const choices = picker.locator('option:not([data-mc-excluded])');
        await choices.nth(4).waitFor({ state: 'attached' });
        assert.equal(await choices.count(), 5);
        await picker.selectOption('random');
        const rolled = await picker.inputValue();
        assert.notEqual(rolled, 'random');
        assert.ok((await choices.allTextContents()).includes(rolled));
        await picker.selectOption(title);
      }
    }
    if (name === 'Start this scenario' && process.env.BOARD_MODULES) {
      await page.locator('.build__row', { has: page.locator('.build__label', { hasText: 'Modular sets' }) }).getByRole('button').first().click();
      const sheet = page.getByRole('dialog', { name: 'Modular sets' });
      for (const module of process.env.BOARD_MODULES.split('+'))
        await sheet.locator('.picker__item:visible', { has: page.getByText(module, { exact: true }) }).click();
      await sheet.focus();
      await page.keyboard.press('Escape');
      await sheet.waitFor({ state: 'hidden' });
    }
    if (name === 'Start this scenario' && process.env.BOARD_STANDARD_III)
      await page.locator('.build__diff').filter({ hasText: 'Standard' }).getByRole('button', { name: 'III', exact: true }).click();
    // The landing page also has a quick-play picker above the custom scenario.
    if (name === 'Choose a precon') await page.getByRole('button', { name, exact: true }).last().click();
    else if (name === (process.env.BOARD_SCENARIO || 'Rhino')) await villain(name);
    else await button(name).click();
  }
  await button('Keep this hand').waitFor();
  if (await button('Got it').isVisible()) await button('Got it').click();
  const state = () => page.evaluate(async () =>
    (await fetch('/api/game/' + location.pathname.split('/').at(-1) + '/state')).json());
  const before = await state();
  if (process.env.BOARD_SCHEMES) {
    const [stageOne, stageTwo] = process.env.BOARD_SCHEMES.split('+');
    assert.ok(before.mainSchemes[0].name.includes(stageOne));
    assert.equal(before.mainSchemes[0].totalStages, 2);
    const later = before.setAside.find(group => group.label === 'Main Scheme Stages');
    assert.equal(later.cards.length, 1, stageTwo);
    if (process.env.BOARD_STAGE_TWO_ID) assert.equal(later.cards[0].cardId, process.env.BOARD_STAGE_TWO_ID);
    if (process.env.BOARD_SCENARIO === 'Spider-Woman (Civil War)')
      assert.ok(before.villain.attachments.some(card => card.cardId === '56174'));
    if (process.env.BOARD_SCENARIO === 'Captain Marvel (Civil War)')
      assert.ok(before.villain.attachments.some(card => card.cardId === '56098'));
  }
  if (process.env.BOARD_SCENARIO === "God of Lies") {
    assert.match(before.villain.name, /^Loki the /);
    assert.equal(before.villain.health, 15);
    assert.equal(before.environments.length, 4);
    assert.equal(new Set(JSON.stringify(before).match(/550(29|30|31|32)a/gi)?.map(id => id.toLowerCase())).size, 1);
  }
  if (process.env.BOARD_SCENARIO === "Enchantress") {
    const gaze = Object.values(before.players)[0].identityAttachments.find(c => c.name === "Hypnotic Gaze");
    assert.equal(gaze.cardId, "55007a");
    assert.equal(gaze.hideFlipSide, true);
  }
  if (process.env.BOARD_SCENARIO === "Baron Zemo") {
    assert.equal(before.evidence.aimSealed, 3);
    assert.equal(before.evidence.shieldRemaining, 6);
    assert.equal(before.evidence.rows.length, 3);
    assert.ok(!before.evidence.moleName);
    await page.getByText(/^Evidence$/i).first().waitFor();
  }
  if (process.env.BOARD_SCENARIO === "M.O.D.O.K.") {
    assert.equal(before.holdingCellDeckCount, 4);
    assert.equal(before.environments.filter(c => c.name === "Holding Cell").length, 1);
  }
  if (process.env.BOARD_SCENARIO === 'En Sabah Nur') {
    assert.match(before.villain.imageUrl, /45184a/);
    assert.ok(before.villain.activeKeywords.includes('Overkill'));
  }
  if (process.env.BOARD_STANDARD_III) assert.ok(before.environments.some(c => c.name === 'Pursued by the Past'));
  await button('Keep this hand').click();
  if (process.env.BOARD_SCENARIO === "M.O.D.O.K.") {
    await page.getByText(/^Holding Cell$/i).first().waitFor();
    await button("Continue").click();
    await page.getByText(/^Adaptoid resolved\.$/i).first().waitFor();
    await button("Continue").click();
  }
  if (process.env.BOARD_HERO === 'Nick Fury') {
    await page.getByText(/^Assault$/i).first().waitFor();
    assert.ok(Object.values((await state()).players)[0].upgrades.some(c => c.cardId === '50035a'));
    await button('Ability').click();
    await page.getByText(/^Stealth$/i).first().waitFor();
  }
  if (process.env.BOARD_HERO === 'Maria Hill') {
    assert.equal(Object.values(before.players)[0].identityCardId, '50001b');
    await button('Ability').click();
    await page.getByText('Choose a S.H.I.E.L.D. support to add to your hand.', { exact:true }).first().waitFor();
    await page.getByText(/^The (Iliad|Circe|Bellerophon|Douglass|Pericles)$/i).first().click();
  }
  await button('Hero').click();
  if (process.env.BOARD_HERO === 'Maria Hill') {
    // The support search exhausts Maria, so there is no basic Attack button.
    await page.getByText('Changed to Hero form.', { exact:true }).first().waitFor();
  } else await button('Attack').waitFor();
  const after = await state();
  if (process.env.BOARD_HERO === 'Maria Hill') {
    assert.equal(Object.values(after.players)[0].identityCardId, '50001a');
    assert.equal(Object.values(after.players)[0].handCount, 7);
  }
  if (process.env.BOARD_HERO === 'Nick Fury') {
    const suits = Object.values(after.players)[0].upgrades.filter(c => c.cardId === '50035b');
    assert.equal(suits.length, 1, 'Stealth persists through the hero flip');
    await page.getByText(/^Stealth$/i).first().waitFor();
  }
  if (process.env.BOARD_HERO === 'Magik') {
    assert.ok(after.players[Object.keys(after.players)[0]].revealedTopCard?.uniqueId);
    await page.locator('[aria-label^="Top of deck: "]').first().waitFor();
  }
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
  const game = before.gameId;
  const journey = await page.evaluate(async () => (await fetch('/api/endeavor/create', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ starterHero: 'Spider-Man', startingBand: 0 })
  })).json());
  assert.ok(journey.hasProfile);
  const progress = await page.evaluate(async () => {
    const db = await new Promise(resolve => {
      const open = indexedDB.open('champions-board');
      open.onsuccess = () => resolve(open.result);
    });
    const data = await new Promise(resolve => {
      const read = db.transaction('profiles').objectStore('profiles').get('Default');
      read.onsuccess = () => resolve(read.result);
    });
    db.close();
    return JSON.parse(JSON.parse(data.snapshot)['endeavor.json']).local;
  });
  const checkProfile = async expected => {
    await button('Build one').waitFor();
    const saved = await page.evaluate(async id => {
      const get = async path => (await fetch(path)).json();
      const games = await get('/api/game/resumable');
      return { journey: await get('/api/endeavor/state'), games,
        revision: games.length ? (await get('/api/game/' + id + '/state')).localRevision : null };
    }, game);
    assert.equal(saved.journey.hasProfile, expected);
    assert.equal(saved.games.length, expected ? 1 : 0);
    if (expected) {
      assert.equal(saved.revision, undo.localRevision);
      if (process.env.BOARD_STANDARD_III) {
        const restored = await page.evaluate(async id => (await fetch('/api/game/' + id + '/state')).json(), game);
        assert.ok(restored.environments.some(c => c.name === 'Pursued by the Past'));
      }
      assert.deepEqual(saved.journey.shopOffers, journey.shopOffers);
    }
  };
  if (android) {
    await device.close();
    adb('shell', 'am', 'force-stop', app);
    await launch();
  } else await page.goto(url);
  await checkProfile(true);
  await page.click('#offline-open');
  await page.fill('#new-profile input', 'Second');
  await Promise.all([page.waitForEvent('load'), page.click('#new-profile button')]);
  await checkProfile(false);
  const importProgress = () => page.evaluate(async data =>
    (await fetch('/__local/import-endeavor', { method: 'POST', body: JSON.stringify(data) })).status, progress);
  assert.equal(await importProgress(), 200);
  await page.reload();
  await button('Build one').waitFor();
  assert.equal(await importProgress(), 409);
  const migrated = await page.evaluate(async () => (await fetch('/api/endeavor/state')).json());
  assert.deepEqual(migrated.shopOffers, journey.shopOffers);
  if (process.env.BOARD_SAVE) {
    const envelope = JSON.parse(readFileSync(process.env.BOARD_SAVE, 'utf8'));
    const current = JSON.parse(JSON.parse(envelope.payload).session.current);
    const invalid = await page.evaluate(async input => {
      try {
        const response = await fetch('/__local/import-save', { method: 'POST', body: JSON.stringify(input) });
        return !response.ok;
      } catch { return true; }
    }, { ...envelope, sha256: 'invalid' });
    assert.ok(invalid);
    await Promise.all([page.waitForEvent('load'), page.setInputFiles('#game-file', process.env.BOARD_SAVE)]);
    await button('Build one').waitFor();
    const restored = await page.evaluate(async id =>
      (await fetch('/api/game/' + id + '/state')).json(), current.GameId);
    assert.equal(restored.localRevision, current.Revision);
    if (current.Mission && current.Decision) {
      assert.ok(restored.pendingDecision);
      assert.ok(restored.mission.allies[0].icons.length && restored.mission.enemies[0].isOverseer);
      await page.goto(new URL('/game/' + current.GameId + '?ui=v2', page.url()).href);
      await page.locator('.mission').first().waitFor();
      await page.reload();
      await page.locator('.mission').first().waitFor();
      const reverted = await page.evaluate(async id =>
        (await fetch('/api/game/' + id + '/undo', { method: 'POST' })).json(), current.GameId);
      assert.equal(reverted.localRevision, current.Revision + 1);
      assert.ok(!reverted.pendingDecision);
      await page.goto(url);
      await button('Build one').waitFor();
      console.log('Mission assignment restored and undone');
    }
    console.log('Desktop game migrated at revision', restored.localRevision);
  }
  await page.click('#offline-open');
  await Promise.all([page.waitForEvent('load'), page.selectOption('#profiles', 'Default')]);
  await checkProfile(true);
  if (web) {
    const upgrade = !process.argv.includes('--webkit') && !process.argv.includes('--firefox');
    if (upgrade) await web.exercise(page, game);
    await web.offline(page, browser, game, upgrade);
  }
  if (!android && !web) {
    // Regression guard: the offline presentation patch must not hide the card library. Every tile
    // links to a query route (/cards?hero=…); if the allowlist regex misses the "?", board-demo.js
    // marks them data-mc-excluded and the whole grid renders empty beneath the counters.
    await page.goto(new URL('/cards', page.url()).href);
    try {
      await page.waitForSelector('.clx-tile', { timeout: 60000 });
    } catch {
      assert.fail('Cards library tiles never became visible');
    }
    const cards = await page.evaluate(() => {
      const tiles = [...document.querySelectorAll('.clx-tile')];
      return { total: tiles.length,
        visible: tiles.filter(t => t.getBoundingClientRect().height > 0 && getComputedStyle(t).display !== 'none').length,
        excluded: tiles.filter(t => t.hasAttribute('data-mc-excluded')).length };
    });
    assert.ok(cards.total > 0 && cards.visible === cards.total && cards.excluded === 0,
      'Cards tiles must all render visible and unexcluded: ' + JSON.stringify(cards));
    // Regression guard: only the top Invocation spell renders faceup; the rest of the deck is hidden
    // information and must show as facedown backs (the pile sheet once rendered all five faceup).
    await page.goto(url);
    for (const name of ['Build one', 'Choose a precon', 'Doctor Strange', 'Choose', 'Rhino', 'Start this scenario']) {
      if (name === 'Choose a precon') await page.getByRole('button', { name, exact: true }).last().click();
      else if (name === 'Rhino') await villain(name);
      else await button(name).click();
    }
    await button('Keep this hand').waitFor();
    if (await button('Got it').isVisible()) await button('Got it').click();
    await button('Keep this hand').click();
    await button('Hero').click();
    await button('Attack').waitFor();
    const invocation = await page.evaluate(async () => {
      const state = await (await fetch('/api/game/' + location.pathname.split('/').at(-1) + '/state')).json();
      const seat = Object.values(state.players ?? {})[0];
      return { count: seat.invocationDeckCount, top: seat.invocationDeck?.[0]?.name ?? null };
    });
    assert.ok(invocation.count > 1, 'Doctor Strange starts with a multi-card Invocation deck, got ' + invocation.count);
    await page.locator('button.stacks__item--hero[title*="Invocation"]').first().click();
    await page.waitForSelector('section.pile', { timeout: 60000 });
    const groups = await page.evaluate(() => [...document.querySelectorAll('section.pile')].map(sec => ({
      label: (sec.querySelector('h3')?.textContent ?? '').replace(/\d+\s*$/, '').trim(),
      faceUp: sec.querySelectorAll('.card-obj:not(.card-back)').length,
      faceDown: sec.querySelectorAll('.card-back').length,
      named: sec.querySelectorAll('.card__name').length })));
    const next = groups.find(g => g.label === 'Next spell');
    const under = groups.find(g => g.label === 'Facedown under it');
    assert.ok(next && next.faceUp === 1 && next.faceDown === 0 && next.named === 1,
      'exactly the top spell renders faceup: ' + JSON.stringify(groups));
    assert.ok(under && under.faceUp === 0 && under.faceDown === invocation.count - 1 && under.named === 0,
      'the rest of the deck stays facedown and unnamed: ' + JSON.stringify(groups));
  }
  assert.deepEqual(errors, []);
  console.log('Persistent board passed', before.localRevision, after.localRevision, undo.localRevision, challenges.length);
} catch (error) {
  if (android) {
    const { mkdirSync } = await import('node:fs');
    mkdirSync('experiments/wasm/reports', { recursive: true });
    await page.screenshot({ path: 'experiments/wasm/reports/board.png' });
  }
  console.error(errors, page.isClosed() ? '' : (await page.locator('body').innerText()).slice(-1200));
  throw error;
} finally {
  web?.close();
  await device?.close();
  await browser?.close();
}
