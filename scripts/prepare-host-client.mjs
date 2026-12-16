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
const i18nPatch = await readFile(path.join(root, 'client-patches/i18n.js'));
const script = bootstrap(JSON.parse(assetsBytes).resources) + '\n' + i18nPatch.toString();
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
// Extract the client's full villain and modular-set IDs so the local host can dynamically disable
// unimplemented entries in /api/randomizer/config as new content is added to the engine.
const clientVillains = new Set();
const clientModules = new Set();
try {
  const oc = await readFile(path.join(root, 'src/Client/Client/MarvelChampions.Web.Client.Services/OfficialCatalog.cs'), 'utf8');
  const vStart = oc.indexOf('List<SimpleVillain> Villains');
  const mStart = oc.indexOf('List<SimpleModule> Modules');
  if (vStart >= 0 && mStart > vStart) {
    for (const m of oc.slice(vStart, mStart).matchAll(/\bId\s*=\s*"([^"]+)"/g)) clientVillains.add(m[1]);
    const mEnd = oc.indexOf('public static bool IsCustomModule', mStart);
    for (const m of oc.slice(mStart, mEnd > mStart ? mEnd : undefined).matchAll(/\bId\s*=\s*"([^"]+)"/g)) clientModules.add(m[1]);
  }
} catch {}
try {
  const vt = JSON.parse(await readFile(path.join(folder, 'data/vt-challenges.json'), 'utf8'));
  for (const c of vt.challenges ?? []) {
    if (c.villainId) clientVillains.add(c.villainId);
    for (const mod of c.moduleIds ?? []) clientModules.add(mod);
  }
} catch {}
await writeFile(path.join(destination, 'client-catalog.json'), JSON.stringify({
  villains: [...clientVillains].sort(),
  modules: [...clientModules].sort()
}, null, 2) + '\n');
await writeFile(path.join(destination, 'prepared.json'), JSON.stringify({ schemaVersion: 1, snapshotId: current.snapshotId,
  snapshotManifestSha256: hash(snapshotBytes), assetMapSha256: hash(assetsBytes), patchSourceSha256: hash(patchBytes),
  indexSha256: hash(index), bootstrapSha256: hash(script), demoPatchSha256: hash(demoPatch), demoBootstrapSha256: hash(demoScript), continuityPatchSha256: hash(continuityPatch), i18nPatchSha256: hash(i18nPatch), engineBootstrapSha256: hash(engineScript) }, null, 2) + '\n');
console.log(`Prepared unchanged client + bootstrap overlays for ${current.snapshotId}`);
