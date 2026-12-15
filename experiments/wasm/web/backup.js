// Run each operation in an isolated worker. A bad import must never mutate
// the running engine or replace an existing IndexedDB record.
import { dotnet } from './runtime/dotnet.js';

const format = 'champions-profile-v1';
async function checksum(text) {
  const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(text));
  return Array.from(new Uint8Array(digest), byte => byte.toString(16).padStart(2, '0')).join('');
}

async function validate(snapshot) {
  const files = JSON.parse(snapshot);
  if (!files || typeof files !== 'object' || Array.isArray(files)) throw new Error('Invalid snapshot.');
  for (const [path, contents] of Object.entries(files)) {
    if (!/^[\w.-]+(?:\/[\w.-]+)*$/.test(path) || path.split('/').some(part => /^\.+$/.test(part))
        || typeof contents !== 'string') throw new Error('Invalid backup entry.');
    if (path.endsWith('.json')) JSON.parse(contents);
  }
  const runtime = await dotnet.create();
  const api = (await runtime.getAssemblyExports('Board.dll')).Program;
  api.Load(snapshot);
  for (const path of ['/api/game/resumable', '/api/endeavor/state']) {
    const reply = JSON.parse(await api.Request(JSON.stringify({ method: 'GET', path })));
    if (reply.status !== 200) throw new Error('Incompatible game data.');
  }
  return api.Snapshot();
}

async function transfer(profile, file) {
  const db = await new Promise((resolve, reject) => {
    const open = indexedDB.open('champions-board', 1);
    open.onupgradeneeded = () => open.result.createObjectStore('profiles');
    open.onsuccess = () => resolve(open.result);
    open.onerror = () => reject(open.error);
  });
  const saved = await new Promise((resolve, reject) => {
    const read = db.transaction('profiles').objectStore('profiles').get(profile);
    read.onsuccess = () => resolve(read.result);
    read.onerror = () => reject(read.error);
  });
  if (!file) {
    if (!saved) throw new Error('There is no saved progress in this profile yet.');
    const payload = JSON.stringify({ profile, snapshot: saved.snapshot });
    return new Blob([JSON.stringify({ format, payload, sha256: await checksum(payload) })],
      { type: 'application/json' });
  }
  if (saved) throw new Error('Choose a new profile name.');
  const backup = JSON.parse(await file.text());
  if (backup.format !== format || typeof backup.payload !== 'string' ||
      await checksum(backup.payload) !== backup.sha256) throw new Error('Invalid backup or checksum mismatch.');
  const snapshot = await validate(JSON.parse(backup.payload).snapshot);
  await new Promise((resolve, reject) => {
    const tx = db.transaction('profiles', 'readwrite');
    tx.objectStore('profiles').add({ version: 1, snapshot }, profile);
    tx.oncomplete = resolve;
    tx.onabort = () => reject(tx.error);
  });
}

self.onmessage = async ({ data: { profile, file } }) => {
  try { postMessage({ backup: await transfer(profile, file) }); }
  catch (error) { postMessage({ error: error.message }); }
};
