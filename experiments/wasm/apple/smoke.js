// Simulator-only script, injected before startup on explicit --self-test launches.
(() => {
  const report = value => window.webkit.messageHandlers.boardTest.postMessage(value);
  let stage = 'starting';
  const step = value => { stage = value; report('running ' + stage); };
  window.addEventListener('error', event => { if (event.message) report('error ' + event.message); });
  const image = ICON_BYTES;
  const card = { path: 'fixture.png', sha256: 'ICON_HASH', bytes: image,
    localUrl: '/images/cards/fixture.jpg', contentType: 'image/png' };
  const fetchStatic = window.fetch.bind(window);
  // Exercise the real ZIP reader with an app icon instead of shipping card art.
  window.fetch = (input, init) => input === '/art.json'
    ? Promise.resolve(Response.json({ bundled: false, cards: [card] }))
    : fetchStatic(input, init);

  async function json(path, body) {
    const response = await fetch(path, body && {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body)
    });
    if (!response.ok) throw new Error(path + ' ' + response.status + ' ' + await response.text());
    return response.json();
  }

  window.addEventListener('DOMContentLoaded', async () => {
    try {
      step('Blazor render');
      while (![...document.querySelectorAll('#app button')].some(b => b.textContent.trim() === 'Build one'))
        await new Promise(resolve => setTimeout(resolve, 200));
      const saved = localStorage.getItem('ios-test-game');
      if (!saved) {
        step('art install');
        const zip = Uint8Array.from(atob('ICON_ZIP'), c => c.charCodeAt(0));
        const transfer = new DataTransfer();
        transfer.items.add(new File([zip], 'fixture.zip', { type: 'application/zip' }));
        const picker = document.querySelector('#card-zip');
        picker.files = transfer.files;
        picker.dispatchEvent(new Event('change'));
        while (picker.disabled) await new Promise(resolve => setTimeout(resolve, 100));
        const status = document.querySelector('#offline-settings output').value;
        if (!status.includes('Ready for offline play')) throw new Error(status);
        step('create game');
        const { gameSessionId } = await json('/api/challenge/play-preset', {
          name: 'iOS test', heroId: 'Spider-Man', villainId: 'rhino',
          moduleIds: ['Standard', 'bomb-scare'], difficulty: 'Standard', deckId: 31300, aspect: 'justice'
        });
        step('keep hand');
        await json('/api/game/' + gameSessionId + '/mulligan', { cardIdsToMulligan: [] });
        step('Endeavor');
        const progress = await json('/api/endeavor/create', { starterHero: 'Spider-Man', startingBand: 0 });
        if (!progress.hasProfile) throw new Error('No journey');
        localStorage.setItem('ios-test-game', gameSessionId);
      }
      step('verify game, journey and art');
      const id = localStorage.getItem('ios-test-game');
      const games = await json('/api/game/resumable');
      const state = await json('/api/game/' + id + '/state');
      if (!games.some(game => game.gameId === id) || state.gameId !== id || state.localRevision !== 1)
        throw new Error('Game revision mismatch');
      if (!(await json('/api/endeavor/state')).hasProfile) throw new Error('Missing journey');
      const cache = await caches.open('champions-art-v1');
      const result = await cache.match('/art-by-hash/' + card.sha256);
      if (!result || (await result.blob()).size !== image) throw new Error('Missing art');
      report(saved ? 'restored' : 'created');
    } catch (error) { report('error ' + stage + ' ' + error.message); }
  });
})();
