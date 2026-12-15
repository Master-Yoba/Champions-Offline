import { cpSync, rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
process.chdir(fileURLToPath(new URL('.', import.meta.url)));
rmSync('dist', { recursive: true, force: true });
cpSync('www', 'dist', { recursive: true });
// Android asset packaging can omit underscore-prefixed directories. Ship raw assets only.
cpSync('Browser/bin/Release/net10.0/publish/wwwroot/_framework', 'dist/runtime', {
  recursive: true, filter: path => !/\.(br|gz|map)$/.test(path)
});
