import {EVIDENCE} from '../../tools/evidence.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import {mkdtemp,mkdir,rm,readFile,writeFile} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import path from 'node:path';
import {startHost} from '../../tools/Host/process.mjs';

test('M8 real host restarts retain every supported pending boundary, guarded undo, terminal state and browser ownership',async()=>{
 const directory=await mkdtemp(path.join(tmpdir(),'mc-restart-'));let host;let cookie,gameId;const boundaries=[];
 const start=async()=>host=await startHost({enginePreview:true,engineSeed:2,dataDirectory:directory});
 const request=async(route,body,revision,method='POST')=>fetch(host.url+route,{method,headers:{Cookie:cookie,...(body===undefined?{}:{'Content-Type':'application/json'}),...(revision===undefined?{}:{'X-Local-Revision':String(revision)})},...(body===undefined?{}:{body:JSON.stringify(body)})});
 const state=async()=>await(await request('/api/game/'+gameId+'/state',undefined,undefined,'GET')).json();
 const checkpoint=async()=>await(await request('/__local/engine/'+gameId+'/checkpoint',undefined,undefined,'GET')).json();
 const post=async(route,body)=>{const old=await state(),response=await request('/api/game/'+gameId+'/'+route,body,old.localRevision);assert.equal(response.status,200,await response.clone().text());return response.json();};
 const action=async(kind,extra={})=>{const s=await state();return post('action',{ActionType:kind,PlayerId:Object.values(s.players)[0].playerId,...extra});};
 const restart=async(label)=>{
  const before=await checkpoint(),view=await state();await host.stop();await start();assert.deepEqual(await checkpoint(),before,label+' full checkpoint');assert.deepEqual(await state(),view,label+' snapshot');
  boundaries.push({label,revision:before.Revision,phase:before.Phase,decision:view.pendingDecision?.decisionType??null,payment:!!view.pendingCardPayment});
 };
 try{
  await start();const home=await fetch(host.url+'/');cookie=home.headers.get('set-cookie').split(';')[0];assert.match(home.headers.get('set-cookie'),/max-age=/i);
  const setup=JSON.parse(await readFile('fixtures/board-demo/setup-request.json'));let response=await request('/api/challenge/play-preset',setup);assert.equal(response.status,200);gameId=(await response.json()).gameSessionId;
  await restart('mulligan');await post('mulligan',{CardIdsToMulligan:[]});await restart('quiet player turn');
  let s=await state(),p=Object.values(s.players)[0],nick=p.hand.find(c=>c.cardId==='01084');await action('InitiatePlayCard',{SourceCardId:nick.uniqueId});await restart('resource payment');
  const payment=[];let total=0;for(const card of p.hand.filter(c=>c.uniqueId!==nick.uniqueId)){if(total>=4)break;payment.push(card.uniqueId);total+=card.resources.reduce((n,r)=>n+r.amount,0);}
  await action('PlayCard',{SourceCardId:nick.uniqueId,ResourceCardIds:payment});await restart('Nick Fury response');
  s=await state();await post('choice',{ChoiceId:s.pendingDecision.cardChoiceOptions.find(c=>c.description.startsWith('Deal 4')).choiceId});await restart('nested target');
  const prior=await state(),choice=prior.pendingDecision.cardChoiceOptions[0].choiceId;
  const resolved=await post('choice',{ChoiceId:choice});assert.equal(resolved.villain.health,10);
  assert.equal((await request('/api/game/'+gameId+'/undo?steps=2',undefined,prior.localRevision)).status,409);
  for(const count of ['0','-1','1.5','33','9999999999999999','bad'])
   assert.equal((await request('/api/game/'+gameId+'/undo?steps='+count,undefined,resolved.localRevision)).status,400);
  assert.equal((await request('/api/game/'+gameId+'/undo?steps=32',undefined,resolved.localRevision)).status,409);
  assert.deepEqual(await state(),{...resolved,undoneSteps:0});
  s=await post('undo?steps=1');assert.equal(s.undoneSteps,1);
  assert.deepEqual(s.beats,[],'Undo must not replay the preceding command');
  assert.equal(s.stateSequence,resolved.stateSequence+1,'Undo advances the client sequence');
  assert.equal(s.stateSequence,(await state()).stateSequence,'Reading state preserves its sequence');
  assert.equal((await state()).undoneSteps,0);
  assert.equal(s.villain.health,14);assert.notEqual(s.pendingDecision.decisionId,prior.pendingDecision.decisionId);await restart('undo restored target');
  const beforeStale=await checkpoint();assert.equal((await request('/api/game/'+gameId+'/choice',{ChoiceId:choice})).status,409);assert.deepEqual(await checkpoint(),beforeStale);
  s=await state();await post('choice',{ChoiceId:s.pendingDecision.cardChoiceOptions[0].choiceId});assert.equal((await state()).villain.health,10);
  const latest=await state();
  assert.equal(latest.undoHistory[0].description,latest.undoDescription);
  assert.ok(latest.undoHistory.every(step=>step.seat===1 && !('checkpoint' in step)));
  const rewound=await post('undo?steps=2');
  assert.equal(rewound.undoneSteps,2);assert.equal(rewound.localRevision,latest.localRevision+1);
  assert.deepEqual(rewound.undoHistory,latest.undoHistory.slice(2));assert.deepEqual(rewound.beats,[]);
  assert.equal(rewound.villain.health,14);assert.equal((await state()).undoneSteps,0);
  await restart('two-step rewind to Nick Fury response');
  s=await post('choice',{ChoiceId:rewound.pendingDecision.cardChoiceOptions.find(c=>c.description.startsWith('Deal 4')).choiceId});
  assert.notEqual(s.pendingDecision.cardChoiceOptions[0].choiceId,choice);
  await post('choice',{ChoiceId:s.pendingDecision.cardChoiceOptions[0].choiceId});assert.equal((await state()).villain.health,10);
  await action('ChangeForm');await action('Pass');await restart('discard');await action('ConfirmDiscard');await restart('villain acknowledgment');
  const paused=await state();await post('villain-phase/continue');assert.equal((await request('/api/game/'+gameId+'/villain-phase/continue',undefined,paused.localRevision)).status,409);
  await restart('Spider-Sense interrupt');s=await state();await post('interrupt',{InterruptId:s.pendingDecision.interruptOptions[0].interruptId});await restart('defender');
  await post('defend',{DefenderId:'identity'});await restart('boost confirmation');await post('defend',{DefenderId:'confirm'});
  // Ordinary legal policy to a terminal state; no debug state injection.
  for(let i=0;i<160;i++){
   s=await state();if(s.gameOver)break;
   const d=s.pendingDecision;
   if(d?.decisionType==='InterruptSelection')await post('interrupt',{InterruptId:null});
   else if(d?.decisionType==='DefendDecision')await post('defend',{DefenderId:d.defenderSelected?'confirm':'no_defend'});
   else if(d?.decisionType==='VillainPhaseStep')await post('villain-phase/continue');
   else if(d?.decisionType==='CardChoice')await post('choice',{ChoiceId:d.cardChoiceOptions.find(o=>/pass/i.test(o.description))?.choiceId??d.cardChoiceOptions[0].choiceId});
   else if(s.currentPhase==='Discard Phase'){
    p=Object.values(s.players)[0];if(p.hand.length>p.handSize)await action('DiscardCard',{SourceCardId:p.hand[0].uniqueId});else await action('ConfirmDiscard');
   }else await action('Pass');
  }
  assert.equal((await state()).gameOver,true);await restart('terminal');assert.equal((await state()).canUndo,false);assert.equal((await request('/api/game/'+gameId+'/undo')).status,409);
  assert.deepEqual(await(await request('/api/game/resumable',undefined,undefined,'GET')).json(),[]);
  assert.equal((await fetch(host.url+'/api/game/'+gameId+'/state')).status,404);
  const terminalId=gameId;response=await request('/api/challenge/play-preset',setup);gameId=(await response.json()).gameSessionId;assert.notEqual(gameId,terminalId);
  const games=await(await request('/api/game/resumable',undefined,undefined,'GET')).json();assert.deepEqual(games.map(g=>g.gameId),[gameId]);
  assert.equal((await request('/api/game/'+terminalId+'/state',undefined,undefined,'GET')).status,200,'New game retains old terminal save');
  const savePath=path.join(directory,gameId+'.json'),bytes=await readFile(savePath),beforeFailure=await checkpoint();
  await mkdir(savePath+'.bak');
  assert.equal((await request('/api/game/'+gameId+'/mulligan',{CardIdsToMulligan:[]})).status,503,'Storage failure must not acknowledge an action');
  assert.deepEqual(await checkpoint(),beforeFailure);assert.deepEqual(await readFile(savePath),bytes);
  await rm(savePath+'.bak',{recursive:true});await post('mulligan',{CardIdsToMulligan:[]});
  assert.equal((await request('/api/game/resumable/'+gameId,undefined,undefined,'DELETE')).status,200);await host.stop();await start();assert.deepEqual(await(await request('/api/game/resumable',undefined,undefined,'GET')).json(),[]);assert.equal((await request('/api/game/'+gameId+'/state',undefined,undefined,'GET')).status,404);
  await writeFile(EVIDENCE+'/'+(process.env.MC_EVIDENCE_MILESTONE??'M8').toLowerCase()+'-restart-tests.json',JSON.stringify({checkedAtUtc:new Date().toISOString(),passed:true,boundaries,terminalPreserved:true,newGamePreservesPrevious:true,forgottenPersists:true,foreignBrowserRejected:true,staleRevisionAndChoiceRejected:true,failedDiskWriteRejectedAtomically:true},null,2)+'\n');
 }finally{if(host)await host.stop();await rm(directory,{recursive:true,force:true});}
});

test('M8 unsupported save versions fail startup explicitly without replacing files',async()=>{
 const directory=await mkdtemp(path.join(tmpdir(),'mc-version-'));const file=path.join(directory,'00000000-0000-0000-0000-000000000001.json');
 try{const bytes=JSON.stringify({version:999,payload:'keep',sha256:'unknown'});await writeFile(file,bytes);await assert.rejects(startHost({enginePreview:true,dataDirectory:directory}),/Unsupported local save version/);assert.equal(await readFile(file,'utf8'),bytes);}finally{await rm(directory,{recursive:true,force:true});}
});
