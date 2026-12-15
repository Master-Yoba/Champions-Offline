import { cpSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
process.chdir(fileURLToPath(new URL('../..', import.meta.url)));
const out = '.local/wasm-board';
const { snapshotId } = JSON.parse(readFileSync('vendor/client/current.json'));
rmSync(out, { recursive: true, force: true });
cpSync('vendor/client/' + snapshotId, out, { recursive: true,
  filter: path => !/\/(service-worker.js|snapshot.json)$/.test(path) });
cpSync('.local/rebuilt-client/_framework', out + '/_framework', { recursive: true });
cpSync('.local/host-client/engine-bootstrap.js', out + '/local-bootstrap.js');
cpSync('experiments/wasm/board-ui', out, { recursive: true });
cpSync('experiments/wasm/Board/bin/Release/net10.0/publish/wwwroot/_framework', out + '/runtime', {
  recursive: true, filter: path => !/\.(br|gz|map)$/.test(path)
});
const html = readFileSync('.local/host-client/index.html', 'utf8');
const anchor = '<script src="/local-bootstrap.js">';
if (!html.includes(anchor)) throw new Error('Missing local bootstrap');
writeFileSync(out + '/index.html', html.replace(anchor, '<script src="/bridge.js"></script>' + anchor));
if (process.argv.includes('--with-art'))
  cpSync('assets/mvp/cards', out + '/images/cards', { recursive: true });
