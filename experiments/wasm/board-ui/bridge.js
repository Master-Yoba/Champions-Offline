// Install before local-bootstrap so its revision and continuity hooks see local traffic.
(() => {
  if (location.pathname === '/' && !location.search) history.replaceState(null, '', '/?ui=v2');
  const worker = new Worker('/board-worker.js', { type: 'module' });
  const profile = localStorage.getItem('board-profile') || 'Default';
  const pending = new Map(), sockets = new Set();
  let sequence = 0, failure;
  function call(request) {
    return new Promise((resolve, reject) => {
      if (failure) return reject(failure);
      const id = ++sequence;
      pending.set(id, { resolve, reject });
      worker.postMessage({ id, request, profile });
    });
  }
  worker.onerror = event => {
    failure = new Error(event.message || 'Board worker failed');
    for (const { reject } of pending.values()) reject(failure);
    pending.clear();
  };
  worker.onmessage = ({ data: { id, reply, error, fatal } }) => {
    const { resolve, reject } = pending.get(id);
    pending.delete(id);
    if (fatal) alert("Save failed. Reopen the app before continuing. " + error);
    if (error) return reject(new Error(error));
    for (const { gameId, snapshot } of reply.updates)
      for (const socket of sockets)
        if (socket.games.has(gameId)) socket.state(snapshot);
    resolve(reply);
  };

  const fetchStatic = window.fetch.bind(window);
  window.fetch = async (input, init) => {
    const url = new URL(input instanceof Request ? input.url : input, location.href);
    const path = url.pathname;
    if (url.origin === location.origin && path === '/api/auth/me')
      return Response.json({ success: true, message: '', user: { id: profile, displayName: profile, email: '', isAdmin: false } });
    if (url.origin === location.origin && path === '/api/auth/logout') {
      document.querySelector('#offline-settings').showModal();
      return Response.json({ success: false });
    }
    if (url.origin === location.origin && path === '/data/vt-challenges.json') {
      const file = await fetchStatic(input, init);
      if (!file.ok) return file;
      const { body } = await call({ method: 'GET', path, body: await file.json() });
      return Response.json(body);
    }
    if (path === '/__local/decks/import' && url.origin === location.origin)
      return Response.json((await call({ method: 'POST', path, body: await new Request(input, init).text() })).body);
    if (url.origin !== location.origin || !/^\/(api|__local|gamehub)\//.test(path))
      return fetchStatic(input, init);
    if (path === '/gamehub/negotiate') {
      const connectionId = String(++sequence);
      return Response.json({ negotiateVersion: 1, connectionId, connectionToken: connectionId,
        availableTransports: [{ transport: 'WebSockets', transferFormats: ['Text'] }] });
    }
    const request = new Request(input, init);
    const text = await request.text();
    const revision = request.headers.get('X-Local-Revision');
    if (revision !== null && !/^\d+$/.test(revision)) return Response.json({}, { status: 400 });
    const { status, body } = await call({ method: request.method, path, ownerName: profile,
      query: Object.fromEntries(url.searchParams), expectedRevision: revision && Number(revision),
      body: text ? JSON.parse(text) : null });
    return new Response(status === 204 ? null : JSON.stringify(body), { status,
      headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' } });
  };

  // Only the JSON SignalR subset used by the frozen board's GameHubService.
  const separator = '\x1e';
  class LocalHub extends EventTarget {
    readyState = 0;
    bufferedAmount = 0;
    games = new Set();
    constructor(url) {
      super();
      this.url = url;
      sockets.add(this);
      setTimeout(() => {
        if (this.readyState !== 0) return;
        this.readyState = 1;
        this.dispatchEvent(new Event('open'));
      });
    }
    receive(message) {
      if (this.readyState === 1)
        this.dispatchEvent(new MessageEvent('message', { data: JSON.stringify(message) + separator }));
    }
    state(snapshot) {
      this.receive({ type: 1, target: 'StateUpdated', arguments: [snapshot] });
    }
    send(data) {
      const text = typeof data === 'string' ? data : new TextDecoder().decode(data);
      for (const frame of text.split(separator).filter(Boolean))
        queueMicrotask(() => this.handle(JSON.parse(frame)));
    }
    async handle(message) {
      if (message.protocol === 'json') return this.receive({});
      if (message.type === 6) return this.receive({ type: 6 });
      if (message.type !== 1) return;
      const { target, arguments: args, invocationId } = message;
      const completion = { type: 3, invocationId };
      try {
        if (target === 'LeaveGame') this.games.delete(args[0]);
        else if (target === 'JoinGame' || target === 'GetGameState') {
          const result = await call({ method: target, path: '/gamehub', body: args });
          if (result.status !== 200) throw new Error(result.body);
          if (target === 'JoinGame') this.games.add(args[0]);
          this.state(result.body);
        } else throw new Error('Unsupported local hub method ' + target);
      } catch (error) {
        completion.error = String(error);
      }
      if (invocationId != null) this.receive(completion);
    }
    close(code = 1000, reason = '') {
      if (this.readyState === 3) return;
      sockets.delete(this);
      this.readyState = 3;
      queueMicrotask(() => this.dispatchEvent(new CloseEvent('close', { code, reason, wasClean: true })));
    }
  }
  window.WebSocket = new Proxy(window.WebSocket, {
    construct(target, args) {
      const url = new URL(args[0], location.href);
      return url.host === location.host && url.pathname === '/gamehub'
        ? new LocalHub(url.href) : new target(...args);
    }
  });
})();
