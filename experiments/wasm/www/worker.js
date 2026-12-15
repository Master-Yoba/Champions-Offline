// Import before registering onmessage so .NET recognizes a standalone worker.
import { dotnet } from './runtime/dotnet.js';
const begin = performance.now();
let runtime, api, catalog, db, startup, checkpoint;

function store(value) {
  return new Promise((resolve, reject) => {
    const tx = db.transaction('game', value === undefined ? 'readonly' : 'readwrite');
    const slots = tx.objectStore('game');
    const request = value === undefined ? slots.get('current') : slots.put(value, 'current');
    tx.oncomplete = () => resolve(request.result);
    tx.onabort = () => reject(tx.error);
  });
}

async function boot() {
  console.info("Loading .NET");
  runtime = await dotnet.withDiagnosticTracing(false).create();
  api = (await runtime.getAssemblyExports('Browser.dll')).Program;
  const ready = performance.now();
  console.info("Loading catalog");
  catalog = JSON.parse(api.Load());
  startup = { runtimeMs: ready - begin, catalogMs: performance.now() - ready };
  db = await new Promise((resolve, reject) => {
    const request = indexedDB.open('champions-engine-lab', 1);
    request.onupgradeneeded = () => request.result.createObjectStore('game');
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}

async function handle({ type, index }) {
  if (type === 'boot') await boot();
  if (type === 'check') {
    const expected = await (await fetch('./native.json')).json();
    const start = performance.now();
    const actual = JSON.parse(api.Oracle());
    const elapsed = performance.now() - start;
    if (JSON.stringify(actual) !== JSON.stringify(expected)) {
      throw new Error('Native parity failed: ' + JSON.stringify(actual));
    }
    return { type, actual, elapsed };
  }
  const saved = type === 'boot' ? await store() : null;
  if (saved && saved.fingerprint !== catalog.fingerprint) throw new Error('Catalog changed. Start a new game.');
  const start = performance.now();
  const view = JSON.parse(type === 'act' ? api.Act(index) : api.Start(saved?.checkpoint ?? ''));
  const computed = performance.now();
  const { checkpoint: next, ...state } = view;
  try {
    if (!saved) await store({ checkpoint: next, fingerprint: catalog.fingerprint });
  } catch (error) {
    if (checkpoint) api.Start(checkpoint);
    throw error;
  }
  checkpoint = next;
  return { type, state, catalog, startup, restored: !!saved, computeMs: computed - start,
    saveMs: performance.now() - computed, memory: runtime.Module.HEAPU8?.byteLength };
}

self.onmessage = async ({ data }) => {
  try { postMessage(await handle(data)); }
  catch (error) { postMessage({ error: String(error) }); }
};
