import { dotnet } from './runtime/dotnet.js';

async function boot() {
  const runtime = await dotnet.create();
  const api = (await runtime.getAssemblyExports('Board.dll')).Program;
  api.Load();
  return api;
}

let api;
let queue = Promise.resolve();
self.onmessage = ({ data: { id, request } }) => {
  queue = queue.then(async () => {
    try {
      const board = await (api ??= boot());
      const reply = JSON.parse(await board.Request(JSON.stringify(request)));
      postMessage({ id, reply });
    } catch (error) {
      postMessage({ id, error: String(error) });
    }
  });
};
