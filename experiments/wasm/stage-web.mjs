import { createHash } from 'node:crypto';
import { cpSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
process.chdir(fileURLToPath(new URL('../..', import.meta.url)));

const board = '.local/wasm-board';
const out = '.local/wasm-web';
if (JSON.parse(readFileSync(board + '/art.json')).bundled)
  throw new Error('Rebuild without --with-art before staging the public web bundle.');
const boot = readFileSync(board + '/_framework/blazor.boot.json', 'utf8');
rmSync(out, { recursive: true, force: true });
cpSync(board, out, { recursive: true, filter: path => {
  const name = path.split(/[\\/]/).at(-1);
  // Only the rebuilt client is referenced by blazor.boot.json.
  return !/^MarvelChampions\.Web\..+\.(dll|pdb)$/.test(name) || boot.includes(name);
} });
cpSync('experiments/wasm/web', out, { recursive: true });
for (const size of [192, 512])
  cpSync(`.local/web-icons/${size}x${size}.png`, `${out}/icon-${size}.png`);
const html = readFileSync(out + '/index.html', 'utf8')
  .replace(/<title>.*?<base href="\/" \/>/s, '<title>Champions Offline</title>\n    <base href="/" />')
  .replace('</head>', '<script defer src="/web.js"></script></head>');
writeFileSync(out + '/index.html', html);

// Only the browser edition owns a service worker. Keep the host bootstrap intact.
const bootstrap = readFileSync(out + '/local-bootstrap.js', 'utf8');
const patched = bootstrap.replace(/if \('serviceWorker' in navigator\) \{\s*navigator\.serviceWorker\.getRegistrations\(\)[^\n]*\n\}/, '');
if (bootstrap === patched || patched.includes('.unregister()'))
  throw new Error('Review the service worker policy in the client bootstrap.');
writeFileSync(out + '/local-bootstrap.js', patched);

const hash = data => createHash('sha256').update(data).digest('hex');
const assets = {};
for (const name of readdirSync(out, { recursive: true, withFileTypes: true })) {
  if (!name.isFile() || name.name === 'sw.js') continue;
  const path = name.parentPath + '/' + name.name;
  const url = path.replaceAll('\\', '/').slice(out.length);
  assets[encodeURI(url)] = hash(readFileSync(path));
}
const files = JSON.stringify(assets, Object.keys(assets).sort());
const worker = readFileSync(out + '/sw.js', 'utf8');
const version = hash(worker + files);
writeFileSync(out + '/sw.js', 'const version = "' + version + '";\nconst assets = ' + files + ';\n' + worker);
console.log('Browser edition', version.slice(0, 12), Object.keys(assets).length, 'files');
