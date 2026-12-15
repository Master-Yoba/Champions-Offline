import { mkdir, readFile, writeFile } from 'node:fs/promises';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { root } from './serve-local.mjs';
import { patchIndex, bootstrap } from '../client-patches/bootstrap.mjs';
const hash = bytes => createHash('sha256').update(bytes).digest('hex');
const current = JSON.parse(await readFile(path.join(root, 'vendor/client/current.json')));
const folder = path.join(root, 'vendor/client', current.snapshotId);
const assetsBytes = await readFile(path.join(root, 'assets/mvp/asset-map.json'));
const snapshotBytes = await readFile(path.join(folder, 'snapshot.json'));
const patchBytes = await readFile(path.join(root, 'client-patches/bootstrap.mjs'));
const index = patchIndex(await readFile(path.join(folder, 'index.html'), 'utf8'));
const script = bootstrap(JSON.parse(assetsBytes).resources);
const demoPatch = await readFile(path.join(root, 'client-patches/board-demo.js'));
const demoScript = script + '\n' + demoPatch.toString();
const continuityPatch = await readFile(path.join(root, 'client-patches/continuity.js'));
const engineScript = script + '\n' + continuityPatch.toString() + '\nwindow.__mcEnginePreview = true;\n' + demoPatch.toString();
const destination = path.join(root, '.local/host-client');
await mkdir(destination, { recursive: true });
await writeFile(path.join(destination, 'index.html'), index);
await writeFile(path.join(destination, 'local-bootstrap.js'), script);
await writeFile(path.join(destination, 'demo-bootstrap.js'), demoScript);
await writeFile(path.join(destination, 'engine-bootstrap.js'), engineScript);
await writeFile(path.join(destination, 'prepared.json'), JSON.stringify({ schemaVersion: 1, snapshotId: current.snapshotId,
  snapshotManifestSha256: hash(snapshotBytes), assetMapSha256: hash(assetsBytes), patchSourceSha256: hash(patchBytes),
  indexSha256: hash(index), bootstrapSha256: hash(script), demoPatchSha256: hash(demoPatch), demoBootstrapSha256: hash(demoScript), continuityPatchSha256: hash(continuityPatch), engineBootstrapSha256: hash(engineScript) }, null, 2) + '\n');
console.log(`Prepared unchanged client + bootstrap overlays for ${current.snapshotId}`);
