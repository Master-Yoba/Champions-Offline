import { createServer } from 'node:http';
import { createServer as createTLS } from 'node:https';
import { readFileSync, createReadStream, statSync } from 'node:fs';
import { extname, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../../.local/wasm-web/', import.meta.url));
const types = {
  '.html': 'text/html', '.css': 'text/css', '.js': 'text/javascript', '.mjs': 'text/javascript',
  '.json': 'application/json', '.webmanifest': 'application/manifest+json', '.wasm': 'application/wasm',
  '.svg': 'image/svg+xml', '.png': 'image/png', '.webp': 'image/webp', '.jpg': 'image/jpeg',
  '.woff2': 'font/woff2', '.woff': 'font/woff'
};

export function serve(request, response) {
  function reject(code) { response.writeHead(code).end(); }
  if (!['GET', 'HEAD'].includes(request.method)) return reject(405);
  let path;
  try { path = decodeURIComponent(new URL(request.url, 'http://localhost').pathname); }
  catch { return reject(400); }
  if (/^\/(api|gamehub|__local)\b/.test(path) || path.includes('\0')) return reject(404);
  if (path === '/' || (!extname(path) && request.headers.accept?.includes('text/html'))) path = '/index.html';
  const file = resolve(root, '.' + path);
  if (!file.startsWith(resolve(root) + sep) || !statSync(file, { throwIfNoEntry: false })?.isFile())
    return reject(404);
  response.writeHead(200, {
    'Content-Type': types[extname(file)] || 'application/octet-stream',
    'Cache-Control': 'no-cache', 'X-Content-Type-Options': 'nosniff'
  });
  if (request.method === 'HEAD') return response.end();
  createReadStream(file).on('error', () => response.destroy()).pipe(response);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const { WEB_CERT, WEB_KEY, WEB_HOST = '127.0.0.1', WEB_PORT = '8080' } = process.env;
  if (!!WEB_CERT !== !!WEB_KEY) throw new Error('Specify both WEB_CERT and WEB_KEY.');
  const server = WEB_CERT ? createTLS({ cert: readFileSync(WEB_CERT), key: readFileSync(WEB_KEY) }, serve)
    : createServer(serve);
  server.listen(Number(WEB_PORT), WEB_HOST, () =>
    console.log('Champions Offline at ' + (WEB_CERT ? 'https' : 'http') + '://' + WEB_HOST + ':' + WEB_PORT));
}
