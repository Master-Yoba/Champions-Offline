// Injected only by --self-test on a temporary origin. Exercise the installed
// webview, both .NET runtimes and a real IndexedDB restore after reloading.
(() => {
  const report = result => {
    document.title = 'Test result: ' + result;
    return fetch('/__smoke/' + encodeURIComponent(result.slice(0, 500)));
  };
  let stage = 'starting';
  window.addEventListener('error', event => { if (event.message) report(stage + ': ' + event.message); });
  setInterval(() => {
    document.title = 'Testing ' + stage + ' at ' + Math.round(performance.now() / 1000) + 's';
  }, 10000);
  // Each navigation gets a budget. A reload timeout must never look like a cold start.
  const navigation = sessionStorage.getItem('test-game') ? 'reload' : 'initial';
  setTimeout(() => report('timeout: ' + navigation + ' ' + stage), window.__boardTestTimeoutMs || 150000);
  window.addEventListener('DOMContentLoaded', async () => {
    try {
      stage = 'Blazor render';
      document.title = stage;
      while (![...document.querySelectorAll('#app button')].some(b => b.textContent.trim() === 'Build one'))
        await new Promise(resolve => setTimeout(resolve, 200));
      stage = 'worker';
      const json = async (path, body) => {
        const response = await fetch(path, body && {
          method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body)
        });
        if (!response.ok) throw new Error(path + ' ' + response.status + ' ' + await response.text());
        return response.json();
      };
      const saved = sessionStorage.getItem('test-game');
      if (!saved) {
        stage = 'create game';
        const game = await json('/api/challenge/play-preset', {
          name: 'Desktop test', heroId: 'Spider-Man', villainId: 'rhino',
          moduleIds: ['Standard', 'bomb-scare'], difficulty: 'Standard', deckId: 31300, aspect: 'justice'
        });
        if (!game.gameSessionId) throw new Error('Missing game session');
        sessionStorage.setItem('test-game', game.gameSessionId);
        location.reload();
        return;
      }
      stage = 'restore';
      const games = await json('/api/game/resumable');
      const state = await json('/api/game/' + saved + '/state');
      if (!games.some(game => game.gameId === saved) || state.gameId !== saved)
        throw new Error('Game did not resume');
      await caches.open('champions-art-v1');
      await report('passed');
    } catch (error) {
      await report(stage + ': ' + error.message);
    }
  });
})();
