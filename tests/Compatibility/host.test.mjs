import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { WebSocket } from 'ws';
import { createHash, randomUUID } from 'node:crypto';
import { mkdtemp, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { startHost } from '../../tools/Host/process.mjs';
import { root } from '../../scripts/serve-local.mjs';

// Only the test client handles protocol framing; ASP.NET implements the server.
async function connectHub(origin, route, cookie = '') {
  const response = await fetch(origin + route + '/negotiate?negotiateVersion=1', { method: 'POST', headers: { Cookie: cookie } });
  assert.equal(response.status, 200);
  const negotiation = await response.json();
  assert.ok(negotiation.availableTransports.some(t => t.transport === 'WebSockets'));
  const socket = new WebSocket(origin.replace('http:', 'ws:') + route + '?id=' + encodeURIComponent(negotiation.connectionToken), { headers: { Cookie: cookie } });
  const events = [], calls = new Map();
  let buffer = '', counter = 0, resolveHandshake, rejectHandshake;
  const handshake = new Promise((resolve, reject) => { resolveHandshake = resolve; rejectHandshake = reject; });
  const timer = setTimeout(() => rejectHandshake(new Error('Handshake timed out')), 5000);
  socket.on('error', error => { rejectHandshake(error); for (const call of calls.values()) call.reject(error); });
  socket.on('message', bytes => {
    buffer += bytes.toString(); const parts = buffer.split('\x1e'); buffer = parts.pop();
    for (const part of parts) {
      const message = JSON.parse(part);
      if (message.type === undefined) message.error ? rejectHandshake(new Error(message.error)) : resolveHandshake();
      if (message.type === 1) events.push(message);
      if (message.type === 3) {
        const call = calls.get(message.invocationId);
        if (call) { calls.delete(message.invocationId); message.error ? call.reject(new Error(message.error)) : call.resolve(message.result); }
      }
    }
  });
  socket.on('open', () => socket.send(JSON.stringify({ protocol: 'json', version: 1 }) + '\x1e'));
  try { await handshake; } catch (error) { socket.terminate(); throw error; } finally { clearTimeout(timer); }
  return {
    events,
    async invoke(target, ...args) {
      const invocationId = String(++counter);
      return await new Promise((resolve, reject) => {
        const deadline = setTimeout(() => { calls.delete(invocationId); reject(new Error('Invocation timed out')); }, 5000);
        calls.set(invocationId, { resolve: value => { clearTimeout(deadline); resolve(value); }, reject: error => { clearTimeout(deadline); reject(error); } });
        socket.send(JSON.stringify({ type: 1, invocationId, target, arguments: args }) + '\x1e');
      });
    },
    async close() {
      if (socket.readyState === WebSocket.CLOSED) return;
      await new Promise(resolve => { socket.once('close', resolve); socket.close(); });
    }
  };
}

test('ASP.NET serves verified original bytes, safe SPA fallback, and explicit pending APIs with fixtures off', async () => {
  const host = await startHost(); let hub;
  try {
    const status = await (await fetch(host.url + '/__local/status')).json();
    assert.equal(status.milestone, 'M3'); assert.equal(status.fixtureMode, false); assert.equal(status.gameplayImplemented, false);
    const home = await fetch(host.url + '/'); const html = await home.text();
    assert.match(html, /blazor.webassembly.js/); assert.match(html, /local-bootstrap.js/); assert.doesNotMatch(html, /googletagmanager/);
    assert.doesNotMatch(html, /js\/account-settings\.js/);
    assert.match(html, /store\("mc-arena", "off"\)/);
    assert.match(home.headers.get('content-security-policy'), /connect-src 'self'/);
    assert.equal(await (await fetch(host.url + '/game/future-id', { headers: { accept: 'text/html' } })).text(), html);
    for (const endpoint of ['/_framework/missing.dll', '/images/missing', '/data/missing', '/__dev/scenarios', '/service-worker.js', '/snapshot.json']) {
      assert.equal((await fetch(host.url + endpoint, { headers: { accept: 'text/html' } })).status, 404, endpoint);
    }
    assert.equal((await fetch(host.url + '/__dev/fixturehub/negotiate', { method: 'POST' })).status, 404);
    const boot = await fetch(host.url + '/_framework/blazor.boot.json');
    const bytes = Buffer.from(await boot.arrayBuffer());
    assert.equal(boot.status, 200);
    const digest = value => createHash('sha256').update(value).digest('hex');
    assert.equal(digest(bytes), digest(await readFile(path.join(root, 'vendor/client', status.snapshotId, '_framework/blazor.boot.json'))));
    const manifest = JSON.parse(await readFile(path.join(root, 'vendor/client', status.snapshotId, 'snapshot.json')));
    const wasm = manifest.resources.find(r => r.path.endsWith('.wasm'));
    const wasmHead = await fetch(host.url + '/' + wasm.path, { method: 'HEAD' });
    assert.equal(wasmHead.headers.get('content-type'), 'application/wasm'); assert.equal(Number(wasmHead.headers.get('content-length')), wasm.bytes);
    for (const endpoint of ['/api/auth/me', '/api/game', '/api/game/future-id/action']) {
      const result = await fetch(host.url + endpoint, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{"unverified":true}' });
      assert.equal(result.status, 501); assert.equal((await result.json()).gameplayImplemented, false);
    }
    assert.equal((await fetch(host.url + '/api/game', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: 'broken' })).status, 400);
    assert.equal((await fetch(host.url + '/api/game', { method: 'POST', body: 'unknown-format' })).status, 415);
    assert.equal((await fetch(host.url + '/api/game', { method: 'POST', headers: { Origin: 'https://example.invalid' } })).status, 403);
    hub = await connectHub(host.url, '/gamehub');
    await assert.rejects(hub.invoke('OpenFixture', 'transport-smoke-v1'), /does not exist/i);
    await assert.rejects(hub.invoke('GetGameState', 'unverified-id'), /disabled/i);
  } finally { if (hub) await hub.close(); await host.stop(); }
});

test('fixture hub preserves payloads and event order, rejects stale/wrong inputs, and isolates connections', async () => {
  const host = await startHost({ fixtures: true }); let a, b, reconnected, game;
  try {
    const definitions = await (await fetch(host.url + '/__dev/scenarios')).json();
    const scenario = definitions.find(x => x.fixtureId === 'transport-smoke-v1');
    assert.equal(scenario.evidenceClass, 'local-synthetic'); assert.equal(scenario.clientCompatible, false);
    a = await connectHub(host.url, '/__dev/fixturehub'); b = await connectHub(host.url, '/__dev/fixturehub');
    const cursor = await a.invoke('OpenFixture', scenario.fixtureId);
    assert.equal(cursor.nextStepId, 'setup');
    await assert.rejects(b.invoke('Advance', cursor.sessionId, 'setup', { testCommand: 'setup' }), /Unknown fixture session/);
    await assert.rejects(a.invoke('Advance', cursor.sessionId, 'action', { testCommand: 'action', card: 'card-a' }), /Unexpected or stale/);
    await assert.rejects(a.invoke('Advance', cursor.sessionId, 'setup', { testCommand: 'setup', extra: true }), /differs/);
    assert.equal(a.events.length, 0);
    let current;
    for (const step of scenario.steps) current = await a.invoke('Advance', cursor.sessionId, step.stepId, step.expectedInput);
    assert.equal(current.completed, true); assert.equal(current.nextStepId, null);
    assert.deepEqual(a.events.map(e => e.target), ['GameStarted', 'StateUpdated', 'StateUpdated', 'DecisionRequired', 'DecisionRequired', 'StateUpdated']);
    assert.deepEqual(a.events[1].arguments[0], { Synthetic: true, Marker: 'mulligan', Order: ['card-b', 'card-a', 'card-b'], ExplicitNull: null, EnumProbe: 2 });
    assert.equal(a.events[4].arguments[0].TestParentDecisionId, 'choice-1');
    assert.equal(b.events.length, 0);
    await assert.rejects(a.invoke('Advance', cursor.sessionId, 'target', scenario.steps.at(-1).expectedInput), /already complete/);
    await a.close(); a = null;
    reconnected = await connectHub(host.url, '/__dev/fixturehub');
    await assert.rejects(reconnected.invoke('Advance', cursor.sessionId, 'setup', { testCommand: 'setup' }), /Unknown fixture session/);
    const fresh = await reconnected.invoke('OpenFixture', scenario.fixtureId);
    assert.notEqual(fresh.sessionId, cursor.sessionId); assert.equal(fresh.nextStepId, 'setup');
    game = await connectHub(host.url, '/gamehub');
    await assert.rejects(game.invoke('OpenFixture', scenario.fixtureId), /does not exist/i);
    assert.equal((await fetch(host.url + '/api/game/synthetic/action', { method: 'POST' })).status, 501);
  } finally { for (const client of [a, b, reconnected, game]) if (client) await client.close(); await host.stop(); }
});

test('fixture flag is rejected in Production rather than silently exposing development methods', async () => {
  await assert.rejects(startHost({ fixtures: true, environment: 'Production' }), /requires Development/);
});

test('board fixture uses exact commands, ordered updates, browser ownership and rejoin without advancing', async () => {
  const host = await startHost({ boardDemo: true }); const hubs = [];
  const fixture = JSON.parse(await readFile(path.join(root, 'fixtures/board-demo/scenario.json')));
  const setup = JSON.parse(await readFile(path.join(root, 'fixtures/board-demo/setup-request.json')));
  try {
    const home = await fetch(host.url+'/'); const cookie = home.headers.get('set-cookie').split(';')[0];
    const send = (route, body, owner = cookie) => fetch(host.url+route,{method:'POST',headers:{'Content-Type':'application/json',Cookie:owner},body:JSON.stringify(body)});
    const created = await send('/api/challenge/play-preset',setup); assert.equal(created.status,200);
    const {gameSessionId:id}=await created.json(); const base='/api/game/'+id;
    assert.equal((await fetch(host.url+base+'/state')).status,404);
    assert.equal((await send(base+'/action',fixture.steps[1].expectedInput,'mc-local-demo=other')).status,404);
    const hub=await connectHub(host.url,'/gamehub',cookie);hubs.push(hub);
    const stranger=await connectHub(host.url,'/gamehub','mc-local-demo=other');hubs.push(stranger);
    await assert.rejects(stranger.invoke('JoinGame',id,fixture.playerId,''),/not found/);
    await hub.invoke('JoinGame',id,fixture.playerId,'');
    assert.equal(hub.events[0].arguments[0].currentPhase,'Mulligan Phase');
    const initial=await (await fetch(host.url+base+'/state',{headers:{Cookie:cookie}})).json();
    assert.equal(initial.pendingDecision.decisionType,'Mulligan');
    assert.equal(typeof initial.accelerationTokens,'number');
    assert.equal((await send(base+'/action',fixture.steps[1].expectedInput)).status,409);
    for(const [i,step] of fixture.steps.entries()){
      const result=await send(base+'/'+step.route,step.expectedInput);assert.equal(result.status,200,JSON.stringify(await result.clone().json()));
      const state=await result.json();assert.equal(state.gameId,id);
      await hub.invoke('GetGameState',id); // A round trip flushes preceding hub publication.
      assert.deepEqual(hub.events.at(-1).arguments[0],state);
      assert.equal((await send(base+'/'+step.route,step.expectedInput)).status,409,'duplicate must not advance');
      if(i===1){
        const wrong=structuredClone(fixture.steps[2].expectedInput);wrong.ResourceCardIds.reverse();
        assert.equal((await send(base+'/action',wrong)).status,409,'resource array order is preserved');
        const reconnect=await connectHub(host.url,'/gamehub',cookie);hubs.push(reconnect);
        await reconnect.invoke('JoinGame',id,fixture.playerId,'');
        assert.equal(reconnect.events[0].arguments[0].pendingCardPayment.cardName,'Heroic Intuition');
      }
    }
    assert.equal(stranger.events.length,0);
    const progress=await(await fetch(host.url+'/__local/demo/'+id,{headers:{Cookie:cookie}})).json();assert.equal(progress.complete,true);
    assert.equal((await send('/api/challenge/play-preset',{...setup,villainId:'klaw'})).status,400);
    assert.equal((await send('/api/challenge/play-preset',setup)).status,200);
    assert.equal((await fetch(host.url+base+'/state',{headers:{Cookie:cookie}})).status,404,'new demo releases old session');
  } finally {for(const hub of hubs)await hub.close();await host.stop();}
  await assert.rejects(startHost({boardDemo:true,environment:'Production'}),/requires Development/);
});

test('computed engine validates wire mutations, rejects stale choices and isolates browser sessions', async () => {
  const host=await startHost({enginePreview:true,engineSeed:2});let hub;
  try{
    const cookie=(await fetch(host.url+'/')).headers.get('set-cookie').split(';')[0];
    const setup=JSON.parse(await readFile(path.join(root,'fixtures/board-demo/setup-request.json')));
    const send=(url,body,owner=cookie)=>fetch(host.url+url,{method:'POST',headers:{'Content-Type':'application/json',Cookie:owner},body:JSON.stringify(body)});
    for(const extra of [{deckSlots:{'01084':1}},{oneShotId:'challenge'},{oneShotScenarioId:'scenario'}]){
      assert.equal((await send('/api/challenge/play-preset',{...setup,...extra})).status,400);
    }
    Object.assign(setup,{deckSlots:null,oneShotId:null,oneShotScenarioId:null});
    const created=await send('/api/challenge/play-preset',setup);assert.equal(created.status,200);const id=(await created.json()).gameSessionId,base='/api/game/'+id;
    const get=async()=>await(await fetch(host.url+base+'/state',{headers:{Cookie:cookie}})).json();
    const initial=await get();const player=Object.values(initial.players)[0];
    hub=await connectHub(host.url,'/gamehub',cookie);await hub.invoke('JoinGame',id,player.playerId,'');
    assert.deepEqual(hub.events.at(-1).arguments[0],initial);
    assert.equal((await send('/api/challenge/validate-deck',{deckId:'bad'})).status,200);
    assert.equal((await send(base+'/mulligan',{CardIdsToMulligan:[]},'mc-local-demo=other')).status,404);
    const replaced=player.hand.filter(c=>c.name!=='Nick Fury').slice(0,1).map(c=>c.uniqueId);
    const kept=await send(base+'/mulligan',{CardIdsToMulligan:replaced});assert.equal(kept.status,200);
    let state=await get();assert.equal(state.localRevision,1);assert.deepEqual(Object.values(state.players)[0].discardPile.map(c=>c.uniqueId),replaced);
    const nick=Object.values(state.players)[0].hand.find(c=>c.name==='Nick Fury');
    const action=(type,source=null,resources=null)=>({ActionType:type,PlayerId:player.playerId,ActAsPlayerId:null,SourceCardId:source,TargetCardId:null,ResourceCardIds:resources,AbilityIndex:null,Parameters:null});
    assert.equal((await send(base+'/action',action('InitiatePlayCard',nick.uniqueId))).status,200);
    const payment=await get();assert.equal(payment.pendingCardPayment.cardName,'Nick Fury');
    assert.equal((await send(base+'/action',action('PlayCard',nick.uniqueId,[]))).status,409);assert.deepEqual(await get(),payment);
    assert.equal((await send(base+'/action',{...action('PlayCard',nick.uniqueId,[]),Parameters:{unsupported:true}})).status,400);assert.deepEqual(await get(),payment);
    const resources=Object.values(payment.players)[0].hand.filter(c=>c.uniqueId!==nick.uniqueId).map(c=>c.uniqueId);
    assert.equal((await send(base+'/action',action('PlayCard',nick.uniqueId,resources))).status,200);
    state=await get();assert.equal(state.pendingDecision.decisionType,'CardChoice');
    const first=state.pendingDecision.cardChoiceOptions.find(o=>o.description==='Deal 4 damage to an enemy').choiceId;
    assert.equal((await send(base+'/choice',{ChoiceId:first,PlayerId:null})).status,200);
    const nested=await get();assert.notEqual(nested.pendingDecision.decisionId,state.pendingDecision.decisionId);
    assert.equal((await send(base+'/choice',{ChoiceId:first,PlayerId:null})).status,409);assert.deepEqual(await get(),nested);
    const target=nested.pendingDecision.cardChoiceOptions[0].choiceId;
    const race=await Promise.all([send(base+'/choice',{ChoiceId:target,PlayerId:null}),send(base+'/choice',{ChoiceId:target,PlayerId:null})]);
    assert.deepEqual(race.map(r=>r.status).sort(),[200,409]);
    const result=await get();assert.equal(result.villain.health,10);assert.equal(result.pendingDecision,null);
    await hub.invoke('GetGameState',id);assert.deepEqual(hub.events.at(-1).arguments[0],result);
    const checkpoint=await(await fetch(host.url+'/__local/engine/'+id+'/checkpoint',{headers:{Cookie:cookie}})).json();
    assert.equal(checkpoint.Commands.length,checkpoint.Revision);assert.equal(checkpoint.Revision,result.localRevision);
    assert.equal((await fetch(host.url+'/__local/engine/'+id+'/checkpoint')).status,404);
    assert.equal((await fetch(host.url+'/__dev/scenarios')).status,404);
  }finally{if(hub)await hub.close();await host.stop();}
  await assert.rejects(startHost({enginePreview:true,environment:'Production'}),/requires Development/);
});

test('M6 bodyless continuations and observed defense identifiers drive a computed round', async () => {
  const host=await startHost({enginePreview:true,engineSeed:2});
  try {
    const cookie=(await fetch(host.url+'/')).headers.get('set-cookie').split(';')[0];
    const send=(route,body)=>fetch(host.url+route,{method:'POST',headers:{Cookie:cookie,...(body===undefined?{}:{'Content-Type':'application/json'})},...(body===undefined?{}:{body:JSON.stringify(body)})});
    const setup=JSON.parse(await readFile(path.join(root,'fixtures/board-demo/setup-request.json')));
    const id=(await(await send('/api/challenge/play-preset',setup)).json()).gameSessionId,base='/api/game/'+id;
    const get=async()=>await(await fetch(host.url+base+'/state',{headers:{Cookie:cookie}})).json();
    let state=await get();const player=Object.values(state.players)[0].playerId;
    const action=(type,source=null)=>({ActionType:type,PlayerId:player,SourceCardId:source,TargetCardId:null,ResourceCardIds:null,AbilityIndex:null,ActAsPlayerId:null,Parameters:null});
    const playback=[];
    assert.deepEqual(state.beats,[]);
    const ok=async(route,body)=>{
      const response=await send(base+route,body);
      assert.equal(response.status,200,await response.clone().text());
      state=await response.json();
      for(const beat of state.beats){
        assert.ok(beat.seq>(playback.at(-1)?.seq??0));
        assert.equal(beat.villainPhase,true);
        assert.equal(Math.floor(beat.seq/65536),state.localRevision);
        if(beat.reveal?.kind==='boost-deal'){
          assert.equal(beat.reveal.name,state.villain.name);
          assert.equal(beat.reveal.cardId,state.villain.uniqueId);
          assert.ok(!beat.reveal.abilityText);
        }
        if(beat.reveal?.kind==='boost'){
          assert.equal(beat.reveal.cardId,state.revealedBoostCards[beat.reveal.index].uniqueId);
        }
        playback.push(beat);
      }
    };
    await ok('/mulligan',{CardIdsToMulligan:[]});await ok('/action',action('ChangeForm'));await ok('/action',action('Pass'));
    await ok('/action',action('DiscardCard',Object.values(state.players)[0].hand[0].uniqueId));await ok('/action',action('ConfirmDiscard'));
    assert.equal(state.pendingDecision.decisionType,'VillainPhaseStep');
    assert.equal((await send(base+'/villain-phase/continue',{})).status,400);assert.deepEqual(await get(),state);
    assert.equal((await send(base+'/defend',{DefenderId:'identity'})).status,409);assert.deepEqual(await get(),state);
    let defended=false,confirmed=false,spiderSense=false;
    for(let i=0;i<80&&state.turnNumber===1&&!state.gameOver;i++) {
      const d=state.pendingDecision;assert.ok(d,'Round stalled without a prompt');
      if(d.decisionType==='VillainPhaseStep')await ok('/villain-phase/continue');
      else if(d.decisionType==='CardChoice')await ok('/choice',{ChoiceId:d.cardChoiceOptions.find(o=>o.description==='Pass')?.choiceId??d.cardChoiceOptions[0].choiceId,PlayerId:null});
      else if(d.decisionType==='InterruptSelection') {
        const spider=d.interruptOptions.find(o=>o.sourceCardId==='01001a');
        if(spider&&!spiderSense) {
          const before=Object.values(state.players)[0].handCount;
          const request={InterruptId:spider.interruptId,ResourceCardIds:null,ResourceAbilityIds:null,TargetId:null};
          assert.equal((await send(base+'/interrupt',{...request,ResourceCardIds:[Object.values(state.players)[0].hand[0].uniqueId]})).status,400);assert.deepEqual(await get(),state);
          await ok('/interrupt',request);assert.equal(Object.values(state.players)[0].handCount,before+1);spiderSense=true;
          assert.equal((await send(base+'/interrupt',request)).status,409);assert.deepEqual(await get(),state);
        } else await ok('/interrupt',{InterruptId:null,ResourceCardIds:null,ResourceAbilityIds:null,TargetId:null});
      }
      else if(d.decisionType==='DefendDecision') {
        if(!d.defenderSelected) {
          assert.ok(d.options.some(o=>o.id==='identity'));assert.ok(d.options.some(o=>o.id==='no_defend'));
          await ok('/defend',{DefenderId:'identity'});defended=true;
          assert.equal(state.pendingDecision.defenderSelected,true);assert.equal(state.pendingAcknowledgment,null);assert.equal(state.revealedBoostCards.length,1);
          assert.equal((await send(base+'/defend',{DefenderId:'identity'})).status,409);assert.deepEqual(await get(),state);
        } else {await ok('/defend',{DefenderId:'confirm'});confirmed=true;assert.equal((await send(base+'/defend',{DefenderId:'confirm'})).status,409);assert.deepEqual(await get(),state);}
      } else assert.fail('Unknown decision '+d.decisionType);
    }
    const reveals=playback.flatMap(b=>b.reveal?[b.reveal.kind]:[]);
    assert.ok(reveals.includes('boost-deal')&&reveals.includes('boost')&&reveals.includes('encounter'),JSON.stringify(playback));
    assert.ok(reveals.indexOf('boost-deal')<reveals.indexOf('boost'));
    assert.ok(playback.some(b=>b.changes.some(c=>c.kind==='threat'&&c.delta>0)));
    assert.ok(defended&&confirmed&&spiderSense);assert.equal(state.turnNumber,2);assert.equal(state.currentPhase,'Player Phase');assert.equal(state.pendingDecision,null);
    assert.equal((await send(base+'/villain-phase/continue')).status,409);assert.deepEqual(await get(),state);
  } finally {await host.stop();}
});

test('M1.2 multi-handed setup: the client-picked game, local_N seats, the acting seat, the hub and a reload', async () => {
  const directory=await mkdtemp(path.join(tmpdir(),'mc-multi-'));let host,hub;
  const start=async()=>host=await startHost({enginePreview:true,engineSeed:5,dataDirectory:directory});
  try{
    await start();
    const cookie=(await fetch(host.url+'/')).headers.get('set-cookie').split(';')[0];
    const send=(url,body,owner=cookie)=>fetch(host.url+url,{method:'POST',headers:{'Content-Type':'application/json',Cookie:owner},body:JSON.stringify(body)});
    const precons=await(await fetch(host.url+'/api/precons/catalog',{headers:{Cookie:cookie}})).json();
    const deck=hero=>precons.find(p=>p.heroName===hero).deckId;
    const seat=(n,heroId,aspect)=>({playerId:'local_'+n,heroId,aspect,marvelCdbDeckId:deck(heroId),preconId:null});
    const gameId=randomUUID(),request={gameId,players:[seat(1,'Spider-Man','justice'),seat(2,'She-Hulk','aggression')],villainId:'rhino',modules:['Standard','bomb-scare'],difficulty:'Standard'};
    // Refusals: one hero, the same hero twice, five heroes, a game ID that is not a GUID.
    assert.equal((await send('/api/game/local',{...request,players:request.players.slice(0,1)})).status,400);
    assert.equal((await send('/api/game/local',{...request,players:[request.players[0],{...request.players[0],playerId:'local_2'}]})).status,400);
    const five=['Spider-Man','She-Hulk','Iron Man','Black Panther','Captain Marvel'].map((h,i)=>({...seat(i+1,h,null),aspect:null}));
    assert.match(await(await send('/api/game/local',{...request,players:five})).text(),/at most four heroes/);
    assert.equal((await send('/api/game/local',{...request,gameId:'../x'})).status,400);
    const created=await send('/api/game/local',request);assert.equal(created.status,200,await created.clone().text());
    let state=await created.json();
    assert.deepEqual(Object.values(state.players).map(p=>p.aspect),['justice','aggression']);
    assert.deepEqual(Object.values(state.players).map(p=>p.heroTitle),['Spider-Man (Peter Parker)','She-Hulk (Jennifer Walters)']);
    assert.equal(state.gameId,gameId);assert.equal(state.isLocalMultiplayer,true);assert.equal(state.viewerPlayerId,null);
    assert.deepEqual(Object.keys(state.players),['local_1','local_2']);assert.deepEqual(Object.values(state.players).map(p=>p.heroName),['Peter Parker','Jennifer Walters']);
    assert.equal(state.currentPlayerNumber,1);assert.equal(state.pendingDecision.ownerPlayerNumber,1);
    assert.equal((await send('/api/game/local',request)).status,409,'A game ID is used once');
    assert.equal((await fetch(host.url+'/api/game/'+gameId+'/state',{headers:{Cookie:'mc-local-demo=other'}})).status,404);
    // The board joins as any seat of this game, not as a seat it lacks.
    hub=await connectHub(host.url,'/gamehub',cookie);await hub.invoke('JoinGame',gameId,'local_2','');
    await assert.rejects(hub.invoke('JoinGame',gameId,'local_3',''),/not found/);
    // Commands act for the current seat: player 1 keeps, then player 2; an action named for the other seat is refused.
    const base='/api/game/'+gameId,get=async()=>await(await fetch(host.url+base+'/state',{headers:{Cookie:cookie}})).json();
    const ok=async(route,body)=>{const r=await send(base+route,body);assert.equal(r.status,200,await r.clone().text());state=await r.json();};
    await ok('/mulligan',{CardIdsToMulligan:[]});assert.equal(state.currentPlayerNumber,2);assert.equal(state.pendingDecision.ownerPlayerNumber,2);
    await ok('/mulligan',{CardIdsToMulligan:[]});assert.equal(state.currentPhase,'Player Phase');assert.equal(state.activePlayerId,'local_1');
    const action=(player,type)=>({ActionType:type,PlayerId:player,ActAsPlayerId:null,SourceCardId:null,TargetCardId:null,ResourceCardIds:null,AbilityIndex:null,Parameters:null});
    assert.equal((await send(base+'/action',action('local_2','ChangeForm'))).status,400);assert.deepEqual(await get(),state);
    await ok('/action',action('local_1','ChangeForm'));assert.equal(state.players.local_1.isHeroForm,true);assert.equal(state.players.local_2.isHeroForm,false);
    await ok('/action',action('local_1','Pass'));assert.equal(state.activePlayerId,'local_2');assert.equal(state.players.local_2.isActivePlayer,true);
    const resumable=await(await fetch(host.url+'/api/game/resumable',{headers:{Cookie:cookie}})).json();
    assert.deepEqual(resumable.map(g=>[g.gameId,g.playerCount,g.isLocalMultiplayer]),[[gameId,2,true]]);
    // A reload keeps both seats and whose turn it is.
    await hub.close();hub=null;const before=await get();await host.stop();await start();
    const after=await(await fetch(host.url+base+'/state',{headers:{Cookie:cookie}})).json();
    assert.deepEqual(after,before);
    hub=await connectHub(host.url,'/gamehub',cookie);await hub.invoke('JoinGame',gameId,'local_1','');
    // The live client's play-preset shape with extra seats starts the same kind of game.
    const setup=JSON.parse(await readFile(path.join(root,'fixtures/board-demo/setup-request.json')));
    const preset=await send('/api/challenge/play-preset',{...setup,extraSeats:[{heroId:'She-Hulk',aspect:'aggression',deckId:deck('She-Hulk')}]});
    assert.equal(preset.status,200);const other=await(await fetch(host.url+'/api/game/'+(await preset.json()).gameSessionId+'/state',{headers:{Cookie:cookie}})).json();
    assert.deepEqual(Object.keys(other.players),['local_1','local_2']);
    // Conceded by seat 2 (whose turn it is), the game ends for both; post-game and history name both heroes.
    assert.equal((await fetch(host.url+base+'/concede',{method:'POST',headers:{Cookie:cookie}})).status,200);
    const json=async url=>await(await fetch(host.url+url,{headers:{Cookie:cookie}})).json();
    assert.deepEqual((await json('/api/post-game/'+gameId)).heroNames,['Spider-Man','She-Hulk']);
    const finished=(await json('/api/games?page=1&pageSize=20&scope=mine')).games.find(g=>g.gameSessionId===gameId);
    assert.deepEqual([finished.heroName,finished.heroNames,finished.playerCount,finished.result],['Spider-Man',['Spider-Man','She-Hulk'],2,'Defeat']);
  }finally{if(hub)await hub.close();await host?.stop();await rm(directory,{recursive:true,force:true});}
});
