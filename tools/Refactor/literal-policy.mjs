const exempt = /^src\/Engine\/Content\/|\/(?:bin|obj)\/|^src\/Compatibility\/(?:BoardDemoAdapter|FixtureScenarioDriver)\.cs$/;
const historical = /\b(?:Rhino|Spider-Man|Peter Parker|Break-In|Justice)\b/g;

// Keep quoted URLs intact while ignoring examples in comments.
const tokens = /@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])'|\/\/[^\n]*|\/\*[\s\S]*?\*\//g;
export function countLiterals(path, source, identifiers) {
  if (exempt.test(path)) return { codes: 0, names: 0 };
  const code = source.replace(tokens, token => token.startsWith('/') ? ' ' : token);
  let names = code.match(historical)?.length ?? 0;
  for (const [, value] of code.matchAll(/"([a-z0-9_-]+)"/g)) {
    if (identifiers.has(value)) names++;
  }
  return { codes: code.match(/"\d{5}[a-c]?"/g)?.length ?? 0, names };
}
