import test from 'node:test';
import assert from 'node:assert/strict';
import { countLiterals } from '../../tools/Refactor/literal-policy.mjs';

const scan = (source, path = 'src/Engine/Resolution.cs') =>
  countLiterals(path, source, new Set(['future-hero', 'futurevillain']));
const clean = { codes: 0, names: 0 };
test('exact new catalog identifiers and printed codes are restricted', () => {
  assert.deepEqual(scan('"future-hero" + "futurevillain" + "01001a"'), { codes: 1, names: 2 });
  assert.deepEqual(scan('"future-hero-stage" + "attack" + "villain"'), clean);
  assert.equal(scan('"Rhino"').names, 1);
});
test('ignore comments without hiding literals after URLs', () => {
  assert.deepEqual(scan('// "01001a" Rhino\n /* "future-hero" */ "hero"'), clean);
  assert.equal(scan('"https://localhost" + "01086"').codes, 1);
});
test('only content and named compatibility fixtures are exempt in source', () => {
  for (const path of ['Engine/Content/Shared/Test.cs','Compatibility/BoardDemoAdapter.cs','Compatibility/FixtureScenarioDriver.cs'])
    assert.deepEqual(scan('"01001a"', 'src/' + path), clean);
  assert.equal(scan('"01001a"', 'src/Compatibility/EngineProjection.cs').codes, 1);
});
