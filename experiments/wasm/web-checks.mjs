import { createServer } from 'node:http';
import { readFileSync } from 'node:fs';
import { once } from 'node:events';
import assert from 'node:assert/strict';
import { serve } from './serve-web.mjs';

export async function webFixture(errors) {
  let release = 'initial';
  const sw = readFileSync(new URL('../../.local/wasm-web/sw.js', import.meta.url), 'utf8');
  const server = createServer((request, response) => {
    if (/^\/(api|gamehub|__local)\b/.test(request.url)) errors.push(request.url);
    if (release !== 'initial' && request.url === '/sw.js') {
      let script = sw.replace('const version = ', 'const version = "' + release + '-" + ');
      if (release === 'broken') script = script.replace('"/index.html":"', '"/index.html":"wrong');
      response.writeHead(200, { 'Content-Type': 'text/javascript', 'Cache-Control': 'no-cache' });
      return response.end(script);
    }
    serve(request, response);
  });
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  const url = 'http://127.0.0.1:' + server.address().port + '/?ui=v2';
  return {
    url,
    close() { server.close(); server.closeAllConnections(); },
    async ready(page) {
      await page.waitForFunction(() => navigator.serviceWorker?.controller &&
        document.querySelector('#app-status')?.textContent.includes('Offline files ready'), null, { timeout: 90000 });
      console.log('Offline cache installed');
    },
    async offline(page, browser, game, upgraded) {
      // Close the live tab before tearing down the HTTP server so in-flight
      // background fetches (e.g. vt-challenges.json) aren't aborted mid-flight
      // and reported as WebKit pageerrors.
      await page.close();
      server.close();
      server.closeAllConnections();
      const cold = await browser.newPage();
      cold.setDefaultTimeout(60000);
      cold.on('pageerror', e => errors.push(e.message));
      await cold.goto(url);
      await cold.getByRole('button', { name: 'Build one', exact: true }).waitFor();
      const result = await cold.evaluate(async () => [
        (await (await fetch('/api/game/resumable')).json())[0]?.gameId,
        (await (await fetch('/api/endeavor/state')).json()).hasProfile
      ]);
      assert.deepEqual(result, [game, true]);
      if (upgraded) await cold.waitForFunction(async () => {
        const keys = (await caches.keys()).filter(k => k.startsWith('champions-app-'));
        return keys.length === 1 && keys[0].startsWith('champions-app-next-');
      });
      console.log('Offline launch passed');
    },
    async exercise(page, game) {
      const session = await page.context().newCDPSession(page);
      await session.send('Page.enable');
      assert.deepEqual((await session.send('Page.getAppManifest')).errors, []);
      assert.deepEqual((await session.send('Page.getInstallabilityErrors')).installabilityErrors, []);
      await session.detach();
      const open = async () => {
        await page.click('#offline-open');
        await page.click('#backups summary');
      };
      await open();
      const [download] = await Promise.all([page.waitForEvent('download'), page.click('#export-profile')]);
      const data = readFileSync(await download.path());
      const backup = JSON.parse(data);
      assert.equal(backup.format, 'champions-profile-v1');
      const restore = async (name, buffer) => {
        await page.fill('#restore-profile input[name=name]', name);
        await page.setInputFiles('#restore-profile input[type=file]', { name: 'profile.json', mimeType: 'application/json', buffer });
        await page.click('#restore-profile button');
      };
      await restore('Default', data);
      await page.getByText('Choose a new profile name.', { exact: true }).waitFor();
      await restore('Transferred', Buffer.from(JSON.stringify({ ...backup, sha256: 'invalid' })));
      await page.locator('#backup-status').filter({ hasText: 'checksum mismatch' }).waitFor();
      await Promise.all([page.waitForEvent('load'), restore('Transferred', data)]);
      await page.getByRole('button', { name: 'Offline · Transferred' }).waitFor();
      async function verify() {
        await page.getByRole('button', { name: 'Build one', exact: true }).waitFor();
        const result = await page.evaluate(async () => [
          (await (await fetch('/api/game/resumable')).json())[0]?.gameId,
          (await (await fetch('/api/endeavor/state')).json()).hasProfile
        ]);
        assert.deepEqual(result, [game, true]);
      }
      await verify();
      console.log('Backup restored into a separate profile');
      const update = () => page.evaluate(async () => {
        const registration = await navigator.serviceWorker.getRegistration();
        await registration.update();
        const worker = registration.installing || registration.waiting;
        if (!worker) return 'absent';
        return new Promise(resolve => {
          const check = () => {
            if (['installed', 'redundant', 'activated'].includes(worker.state)) resolve(worker.state);
          };
          worker.addEventListener('statechange', check);
          check();
        });
      });
      // Lose one file, repair the active release, then reject a mixed deployment.
      await page.evaluate(async () => {
        const key = (await caches.keys()).find(k => k.startsWith('champions-app-'));
        await (await caches.open(key)).delete('/runtime/Board.wasm');
      });
      await page.click('#offline-open');
      await page.click('#repair-app');
      await page.waitForFunction(async () => !!await caches.match('/runtime/Board.wasm'));
      release = 'broken';
      assert.equal(await update(), 'redundant');
      await verify();
      release = 'next';
      assert.equal(await update(), 'installed');
      await page.waitForFunction(() => document.querySelector('#app-status')?.textContent.includes('Update ready'));
      await verify();
      console.log('Incomplete update rejected, complete update waiting');
    }
  };
}
