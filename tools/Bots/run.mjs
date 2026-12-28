import { spawnSync } from 'node:child_process';
import path from 'node:path';

const root = process.cwd();
const dotnet = path.join(root, 'scripts/dotnet.sh');
const proj = path.join(root, 'tests/Bots/BotHarness.csproj');
const config = process.env.MC_BUILD_CONFIG || 'Release';
const dll = path.join(root, `tests/Bots/bin/${config}/net10.0/BotHarness.dll`);

function run(cmd, args) {
  const res = spawnSync(cmd, args, { stdio: 'inherit', cwd: root });
  if (res.status !== 0) process.exit(res.status ?? 1);
}

run(dotnet, ['restore', proj, '--locked-mode', '--nologo']);
run(dotnet, ['build', proj, '-c', config, '--no-restore', '--maxcpucount:1', '--nologo']);
run(dotnet, [dll, root, ...process.argv.slice(2)]);
