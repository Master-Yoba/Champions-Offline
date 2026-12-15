#!/usr/bin/env node
// Guardrail for the refactor (docs/architecture.md, "Tests and guardrails"): card codes and
// matchup names must not spread through the rules engine or the client
// projection. Card-specific code belongs under src/Engine/Content/.
// Fails when any file has more literals than recorded in the ratchet file;
// run with --update after deliberately removing literals to lower the ratchet.
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import path from 'node:path';

const ROOTS = ['src/Engine', 'src/Compatibility'];
const EXEMPT = [/^src\/Engine\/Content\//, /\/(bin|obj)\//, /^src\/Compatibility\/(BoardDemoAdapter|FixtureScenarioDriver)\.cs$/];
const CARD_CODE = /"\d{5}[a-c]?"/g;
const NAMES = /\b(Rhino|Spider-Man|Peter Parker|Break-In|Justice)\b/g;
const ratchetPath = 'tools/Refactor/content-literals.json';

const files = [];
const walk = (dir) => {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const p = path.posix.join(dir, entry.name);
    if (entry.isDirectory()) walk(p);
    else if (p.endsWith('.cs') && !EXEMPT.some((re) => re.test(p))) files.push(p);
  }
};
ROOTS.forEach(walk);

const counts = {};
for (const f of files.sort()) {
  const text = readFileSync(f, 'utf8');
  const codes = text.match(CARD_CODE)?.length ?? 0;
  const names = text.match(NAMES)?.length ?? 0;
  if (codes || names) counts[f] = { codes, names };
}

if (process.argv.includes('--update')) {
  writeFileSync(ratchetPath, JSON.stringify(counts, null, 2) + '\n');
  console.log(`Content-literal ratchet written: ${Object.keys(counts).length} files`);
  process.exit(0);
}

const ratchet = JSON.parse(readFileSync(ratchetPath, 'utf8'));
const over = [];
for (const [f, c] of Object.entries(counts)) {
  const allowed = ratchet[f] ?? { codes: 0, names: 0 };
  if (c.codes > allowed.codes || c.names > allowed.names) over.push(`${f}: ${c.codes} card codes / ${c.names} names (allowed ${allowed.codes} / ${allowed.names})`);
}
const total = (o) => Object.values(o).reduce((a, c) => ({ codes: a.codes + c.codes, names: a.names + c.names }), { codes: 0, names: 0 });
if (over.length) {
  console.error('Content literals grew outside src/Engine/Content:\n  ' + over.join('\n  '));
  process.exit(1);
}
const t = total(counts);
const r = total(ratchet);
console.log(`Content literals: ${t.codes} card codes / ${t.names} names in core and projection (ratchet ${r.codes} / ${r.names})`);
