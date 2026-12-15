import http from 'node:http';
import { readFile, stat } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { patchIndex, bootstrap } from '../client-patches/bootstrap.mjs';

export const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const types = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.json': 'application/json',
  '.webmanifest': 'application/manifest+json', '.css': 'text/css', '.wasm': 'application/wasm',
  '.dll': 'application/octet-stream', '.dat': 'application/octet-stream', '.pdb': 'application/octet-stream',
  '.png': 'image/png', '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg', '.svg': 'image/svg+xml',
  '.webp': 'image/webp', '.ico': 'image/x-icon', '.woff2': 'font/woff2', '.woff': 'font/woff',
  '.ttf': 'font/ttf', '.mp3': 'audio/mpeg', '.wav': 'audio/wav', '.ogg': 'audio/ogg' };

export async function createLocalServer({ snapshotDir } = {}) {
  const current = snapshotDir ? null : JSON.parse(await readFile(path.join(root, 'vendor/client/current.json')));
  const folder = snapshotDir || path.join(root, 'vendor/client', current.snapshotId);
  const index = patchIndex(await readFile(path.join(folder, 'index.html'), 'utf8'));
  let assets = { resources: [] };
  try { assets = JSON.parse(await readFile(path.join(root, 'assets/mvp/asset-map.json'))); } catch (e) { if (e.code !== 'ENOENT') throw e; }
  const mapped = new Map(assets.resources.filter(x => x.localUrl).map(x => [x.localUrl, x.path]));
  return http.createServer(async (req, res) => {
    res.setHeader('Cache-Control', 'no-store');
    res.setHeader('X-Content-Type-Options', 'nosniff');
    // The preserved client invokes JS eval through interop; this is required to boot.
    res.setHeader('Content-Security-Policy', "default-src 'self'; script-src 'self' 'unsafe-inline' 'unsafe-eval' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; media-src 'self' data: blob:; connect-src 'self'; worker-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'self'");
    const send = (status, type, data) => { res.writeHead(status, { 'Content-Type': type }); res.end(req.method === 'HEAD' ? undefined : data); };
    try {
      const raw = decodeURIComponent(req.url.split('?')[0]);
      if (raw.includes('..') || raw.includes('\\') || raw.includes('\0')) return send(400, 'text/plain', 'Invalid path');
      if (/^\/(api(?:\/|$)|gamehub(?:\/|$))/.test(raw)) {
        return send(501, 'application/problem+json', JSON.stringify({ title: 'Backend not implemented', status: 501, milestone: 'M3', path: raw }));
      }
      if (!['GET', 'HEAD'].includes(req.method)) return send(405, 'text/plain', 'Method not allowed');
      if (raw === '/local-bootstrap.js') return send(200, 'text/javascript', bootstrap(assets.resources));
      if (raw === '/service-worker.js') return send(404, 'text/plain', 'Service workers disabled locally');
      if (raw === '/' || raw === '/index.html') return send(200, types['.html'], index);
      const target = mapped.has(raw) ? path.join(root, mapped.get(raw)) : path.join(folder, raw);
      try {
        if ((await stat(target)).isFile()) return send(200, types[path.extname(target)] || 'application/octet-stream', await readFile(target));
      } catch (e) { if (e.code !== 'ENOENT' && e.code !== 'ENOTDIR') throw e; }
      // SPA fallback is limited to actual document navigation, never assets/API.
      if (!path.extname(raw) && !/^\/(_framework|images|css|js|fonts|sounds|_content)(\/|$)/.test(raw) && req.headers.accept?.includes('text/html')) {
        return send(200, types['.html'], index);
      }
      send(404, 'text/plain', 'Not found');
    } catch (e) { send(e instanceof URIError ? 400 : 500, 'text/plain', 'Local host error'); }
  });
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const server = await createLocalServer();
  const port = Number(process.env.PORT || 4173);
  server.listen(port, '127.0.0.1', () => console.log(`Preserved client: http://127.0.0.1:${server.address().port}/ — backend pending M3`));
}
