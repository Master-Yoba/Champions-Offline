/*
 * Marvel Champions service worker (Phase 6).
 *
 * Goals:
 *   - Make the site installable as a PWA.
 *   - Render an offline shell when the network is unavailable instead
 *     of the browser's "cannot connect" error.
 *   - Cache static assets opportunistically so the shell starts fast
 *     on repeat visits.
 *
 * Non-goals:
 *   - Offline gameplay. The engine lives on the server and SignalR is
 *     required for state. Any /api/*, /hubs/*, or signalr/* request
 *     bypasses the cache entirely so we never serve stale game state.
 *   - Aggressive precaching of Blazor WASM. The framework file names
 *     are content-hashed per build, so a precache list would be stale
 *     immediately. Instead we runtime-cache /_framework on first hit.
 */

// Bump on every release that changes client assets: the cache names derive from
// this, so an unchanged VERSION keeps serving the previous build's shell.
const VERSION = 'v6';
const PRECACHE = `mc-precache-${VERSION}`;
const RUNTIME  = `mc-runtime-${VERSION}`;
const OFFLINE_URL = '/offline.html';

// Card art lives in its own cache that survives releases. It is ~5000 files, so
// wiping it with RUNTIME on every deploy made every player download every card again.
// Cache-first never re-asks the server: the server stamps each url with ?v= (the
// file's size and mtime), so a replaced image arrives under a new url. v2: every url
// gained that stamp, so the v1 entries (unstamped) would never be read again.
const CARD_ART = 'mc-card-art-v2';
const CARD_ART_PREFIX = '/images/cards/';

const PRECACHE_URLS = [
    '/',
    '/index.html',
    OFFLINE_URL,
    '/manifest.webmanifest',
    '/favicon.png',
    '/icon-192.png',
    '/css/app.css',
    '/css/mobile.css',
    '/css/animations.css',
    '/css/card-hover.css'
];

// Anything matching these prefixes is always network — never cache.
const NETWORK_ONLY_PREFIXES = ['/api/', '/hubs/', '/signalr', '/_blazor'];

// Curated data files (e.g. the VT challenge pool) change with deploys and
// drive the deterministic daily/weekly picks — stale-while-revalidate would
// show last deploy's data for one full visit. Network first, cache only as
// an offline fallback.
//
// /_framework and /css are network-first too: their file names are stable
// (MarvelChampions.Web.Client.dll, app.css), so stale-while-revalidate served
// the PREVIOUS build on every first visit after a deploy/rebuild. Network
// first still costs almost nothing on repeat visits (ETag/304 revalidation)
// and the cached copy remains as the offline fallback.
const NETWORK_FIRST_PREFIXES = ['/data/', '/_framework', '/css/'];

self.addEventListener('install', (event) => {
    event.waitUntil(
        caches.open(PRECACHE).then((cache) => {
            // Use add for each so one missing file doesn't fail install.
            return Promise.all(
                PRECACHE_URLS.map((url) =>
                    cache.add(url).catch((err) => {
                        // Log but don't throw — the SW should still install.
                        console.warn('[SW] Precache miss:', url, err);
                    })
                )
            );
        }).then(() => self.skipWaiting())
    );
});

self.addEventListener('activate', (event) => {
    event.waitUntil(
        caches.keys()
            .then((keys) => Promise.all(
                keys
                    .filter((k) => k !== PRECACHE && k !== RUNTIME && k !== CARD_ART)
                    .map((k) => caches.delete(k))
            ))
            .then(() => self.clients.claim())
    );
});

function isNetworkOnly(url) {
    return NETWORK_ONLY_PREFIXES.some((p) => url.pathname.startsWith(p));
}

self.addEventListener('fetch', (event) => {
    const req = event.request;
    if (req.method !== 'GET') return;
    const url = new URL(req.url);

    // Only handle same-origin requests. Cross-origin (Discord, MarvelCDB,
    // ko-fi) goes straight to the network.
    if (url.origin !== self.location.origin) return;

    if (isNetworkOnly(url)) {
        // Don't intercept — the browser handles it normally.
        return;
    }

    // Navigation requests → network first, fall back to cached shell,
    // then to the offline page.
    if (req.mode === 'navigate' || (req.destination === 'document')) {
        event.respondWith((async () => {
            try {
                const fresh = await fetch(req);
                // Stash the shell so we can serve it offline next time.
                const cache = await caches.open(RUNTIME);
                cache.put(req, fresh.clone());
                return fresh;
            } catch (err) {
                const cache = await caches.open(PRECACHE);
                const cachedShell = await cache.match('/index.html');
                if (cachedShell) return cachedShell;
                const offline = await cache.match(OFFLINE_URL);
                if (offline) return offline;
                throw err;
            }
        })());
        return;
    }

    // Card art → cache first, network only on a miss. Stale-while-revalidate
    // re-downloaded every card on every view just to refresh a file that never
    // changes. Only a 200 is kept, so a card with no art yet is retried next time.
    if (url.pathname.startsWith(CARD_ART_PREFIX)) {
        event.respondWith((async () => {
            const cache = await caches.open(CARD_ART);
            const cached = await cache.match(req);
            if (cached) return cached;
            const resp = await fetch(req);
            if (resp && resp.status === 200 && resp.type === 'basic') {
                cache.put(req, resp.clone());
            }
            return resp;
        })());
        return;
    }

    // Data files → network first, cached copy only when offline.
    if (NETWORK_FIRST_PREFIXES.some((p) => url.pathname.startsWith(p))) {
        event.respondWith((async () => {
            const cache = await caches.open(RUNTIME);
            try {
                const fresh = await fetch(req);
                if (fresh && fresh.status === 200 && fresh.type === 'basic') {
                    cache.put(req, fresh.clone());
                }
                return fresh;
            } catch (err) {
                const cached = await cache.match(req);
                if (cached) return cached;
                throw err;
            }
        })());
        return;
    }

    // Static assets → stale-while-revalidate.
    event.respondWith((async () => {
        const cache = await caches.open(RUNTIME);
        const cached = await cache.match(req);
        const network = fetch(req)
            .then((resp) => {
                // Only cache successful, basic responses (200 + opaque-safe).
                if (resp && resp.status === 200 && resp.type === 'basic') {
                    cache.put(req, resp.clone());
                }
                return resp;
            })
            .catch(() => null);
        return cached || (await network) || new Response('Network error', { status: 504 });
    })());
});
