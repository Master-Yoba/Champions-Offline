import { dotnet } from './runtime/dotnet.js';

let database, snapshot, version, failure;
async function boot(profile) {
  database = await new Promise((resolve, reject) => {
    const open = indexedDB.open('champions-board', 1);
    open.onupgradeneeded = () => open.result.createObjectStore('profiles');
    open.onsuccess = () => resolve(open.result);
    open.onerror = () => reject(open.error);
  });
  const saved = await new Promise((resolve, reject) => {
    const read = database.transaction('profiles').objectStore('profiles').get(profile);
    read.onsuccess = () => resolve(read.result);
    read.onerror = () => reject(read.error);
  });
  snapshot = saved?.snapshot ?? '{}';
  version = saved?.version ?? 0;
  const runtime = await dotnet.create();
  const api = (await runtime.getAssemblyExports('Board.dll')).Program;
  api.Load(snapshot);
  return api;
}

// Compare inside the write transaction so a stale tab cannot overwrite another session.
function commit(profile, next) {
  return new Promise((resolve, reject) => {
    const tx = database.transaction('profiles', 'readwrite');
    const profiles = tx.objectStore('profiles');
    const read = profiles.get(profile);
    read.onsuccess = () => {
      if ((read.result?.version ?? 0) !== version) return tx.abort();
      profiles.put({ snapshot: next, version: version + 1 }, profile);
    };
    tx.oncomplete = () => { version++; snapshot = next; resolve(); };
    tx.onabort = () => reject(tx.error ?? new Error('Profile changed in another window. Reload to continue.'));
  });
}

let api;
let queue = Promise.resolve();
self.onmessage = ({ data: { id, request, profile } }) => {
  queue = queue.then(async () => {
    try {
      if (failure) throw failure;
      const board = await (api ??= boot(profile));
      const reply = JSON.parse(await board.Request(JSON.stringify(request)));
      try {
        // Avoid serializing the profile on each progress poll or hub read.
        // Other GET routes can apply rewards, so keep them in the transaction.
        if (request.path !== '/gamehub' && !request.path.startsWith('/__local/engine/')) {
          const next = board.Snapshot();
          if (next !== snapshot) await commit(profile, next);
        }
      } catch (error) {
        failure = error;
        throw error;
      }
      postMessage({ id, reply });
    } catch (error) {
      postMessage({ id, error: String(error), fatal: !!failure });
    }
  });
};
