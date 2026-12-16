// stage-web.mjs prefixes the exact file hashes and a content-derived version.
const prefix = 'champions-app-';
const current = prefix + version;

async function download(cache, path) {
  const response = await fetch(path, { cache: 'no-store', redirect: 'error' });
  if (!response.ok) throw new Error('Missing ' + path);
  const bytes = await response.clone().arrayBuffer();
  const digest = new Uint8Array(await crypto.subtle.digest('SHA-256', bytes));
  if (Array.from(digest, n => n.toString(16).padStart(2, '0')).join('') !== assets[path])
    throw new Error('Unexpected contents for ' + path);
  await cache.put(path, response.clone());
  return response;
}

async function populate(repair) {
  const cache = await caches.open(current);
  const paths = Object.keys(assets);
  const jobs = Array.from({ length: 6 }, async () => {
    while (paths.length) {
      const path = paths.pop();
      if (!repair || !await cache.match(path)) await download(cache, path);
    }
  });
  const result = await Promise.allSettled(jobs);
  const failure = result.find(job => job.status === 'rejected');
  if (failure) {
    if (!repair) await caches.delete(current);
    throw failure.reason;
  }
}

// Let the browser wait for every tab using the old release to close. Never
// change either .NET runtime underneath a running board.
self.addEventListener('install', event => event.waitUntil(populate(false)));
self.addEventListener('activate', event => event.waitUntil((async () => {
  for (const key of await caches.keys())
    if (key.startsWith(prefix) && key !== current) await caches.delete(key);
  await self.clients.claim();
})()));

self.addEventListener('fetch', event => {
  const url = new URL(event.request.url);
  if (url.origin !== location.origin || event.request.method !== 'GET' ||
      /^\/(api|gamehub|__local)\b/.test(url.pathname)) return;
  const path = event.request.mode === 'navigate' ? '/index.html' : url.pathname;
  if (!Object.hasOwn(assets, path)) return;
  event.respondWith((async () => {
    const cache = await caches.open(current);
    return await cache.match(path, { ignoreSearch: true }) || download(cache, path);
  })());
});

self.addEventListener('message', event => {
  if (event.data !== 'repair') return;
  event.waitUntil(populate(true).then(() => event.ports[0].postMessage(true),
    () => event.ports[0].postMessage(false)));
});
