import test from 'node:test';
import assert from 'node:assert/strict';
import {mkdtemp,rm,writeFile,mkdir} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import path from 'node:path';
import {startHost} from '../../tools/Host/process.mjs';

// G2: The Rise of Red Skull campaign through the real host, as the client's campaign pages call it (shapes captured
// from the live game, docs/progress/g2.md): start a run, launch a chapter with a starter deck, concede and replay,
// decide an interlude choice, resume after a restart, rename, abandon and delete.
test('G2 campaigns: start, launch, concede and replay, interlude choices, restart, abandon and delete',async()=>{
 const directory=await mkdtemp(path.join(tmpdir(),'mc-campaigns-'));let host;
 const start=async()=>{host=await startHost({enginePreview:true,engineSeed:5,dataDirectory:directory});};
 const browser=async()=>{
  const jar=new Map();
  const keep=response=>{for(const raw of response.headers.getSetCookie()){const [pair]=raw.split(';');const [name,value]=pair.split('=');if(value)jar.set(name,value);else jar.delete(name);}return response;};
  const send=async(route,body,method=body===undefined?'GET':'POST')=>keep(await fetch(host.url+route,{method,headers:{Cookie:[...jar].map(([n,v])=>`${n}=${v}`).join('; '),...(body===undefined||body===null?{}:{'Content-Type':'application/json'})},...(body===undefined||body===null?{}:{body:JSON.stringify(body)})}));
  keep(await fetch(host.url+'/',{headers:{Accept:'text/html'}}));
  const json=async(...args)=>{const response=await send(...args);const text=await response.text();assert.ok(response.ok,`${args[0]}: ${response.status} ${text}`);return JSON.parse(text);};
  return {send,json};
 };
 const request={campaignId:'rise-of-red-skull',expert:false,deckRestrictions:false,name:'Test run',standardTier:1,expertTier:0,anotherRun:true};
 const seat=(heroName,deckId)=>({campaignId:'rise-of-red-skull',seats:[{heroName,aspect:'justice',deckId,preconId:null,picks:{}}]});
 try{
  await start();
  const a=await browser();
  const profile=(await a.json('/api/auth/register',{username:'Campaigner',email:'',password:''})).user;
  assert.deepEqual(await a.json('/api/labs'),{campaigns:true});

  // The campaign list and detail.
  const [summary]=await a.json('/api/campaigns');
  assert.equal(summary.id,'rise-of-red-skull');assert.equal(summary.chapterCount,5);assert.equal(summary.run,null);
  assert.deepEqual(summary.villainIds,['crossbones','absorbing-man','taskmaster','zola','red-skull']);
  const detail=await a.json('/api/campaigns/rise-of-red-skull');
  assert.equal(detail.expertDeckLock,'none');assert.ok(detail.introduction.length>100&&detail.campaignRules.length>3);
  assert.deepEqual(detail.chapters.map(c=>[c.number,c.villainName,c.isLocked,c.isCurrent]),[[1,'crossbones',false,false],[2,'absorbing-man',true,false],[3,'taskmaster',true,false],[4,'zola',true,false],[5,'red-skull',true,false]]);
  assert.deepEqual(detail.chapters[0].moduleNames.toSorted(),['hydra-assault','legions-of-hydra','weapon-master'],'The live recommended sets');
  assert.deepEqual(detail.chapters.slice(1).map(c=>c.moduleNames),[['hydra-patrol'],['hydra-patrol','weapon-master'],['under-attack'],['hydra-assault','hydra-patrol']]);

  // Start: only Standard (I) and Expert (I) difficulties exist locally.
  assert.equal((await a.send('/api/campaigns/start',{...request,standardTier:2})).status,400);
  const run=await a.json('/api/campaigns/start',request);
  assert.deepEqual({id:run.id,name:run.name,status:run.status,attempts:run.attempts,seats:run.seats,chapterIndex:run.chapterIndex,isExpert:run.isExpert},{id:1,name:'Test run',status:'Active',attempts:0,seats:[],chapterIndex:0,isExpert:false});
  let interlude=await a.json('/api/campaigns/runs/1/interlude');
  assert.equal(interlude.nextChapter.title,'Crossbones');assert.equal(interlude.chapterInProgress,false);assert.deepEqual(interlude.choices,[]);assert.equal(interlude.market,null);
  assert.equal((await a.json('/api/campaigns/runs/1')).run.id,1);

  // Launch chapter 1 with the Spider-Man starter deck; the hero must match the deck.
  assert.equal((await a.send('/api/campaigns/runs/1/launch',seat('Hulk',31300))).status,400);
  const launched=await a.json('/api/campaigns/runs/1/launch',seat('Spider-Man',31300));
  assert.deepEqual({chapterTitle:launched.chapterTitle,chapterNumber:launched.chapterNumber},{chapterTitle:'Crossbones',chapterNumber:1});
  const game=launched.gameId;assert.equal((await a.send(`/api/game/${game}/state`)).status,200);
  interlude=await a.json('/api/campaigns/runs/1/interlude');assert.equal(interlude.chapterInProgress,true);assert.equal(interlude.run.currentGameId,game);
  assert.equal((await a.send('/api/campaigns/runs/1/launch',seat('Spider-Man',31300))).status,400,'One chapter game at a time');
  assert.deepEqual((await a.json('/api/game/resumable')).map(g=>g.gameId),[game]);

  // Concede (no request body): the chapter is lost and replays; the post-game panel leads back to the campaign.
  assert.equal((await a.send(`/api/game/${game}/concede`,{})).status,400,'Concede has no body');
  const conceded=await a.json(`/api/game/${game}/concede`,null);assert.equal(conceded.currentPhase,'Game Over');
  const post=await a.json(`/api/post-game/${game}`);assert.deepEqual({won:post.won,campaignRunId:post.campaignRunId,campaignTitle:post.campaignTitle},{won:false,campaignRunId:1,campaignTitle:'The Rise of Red Skull'});
  interlude=await a.json('/api/campaigns/runs/1/interlude');
  assert.deepEqual({attempts:interlude.run.attempts,currentGameId:interlude.run.currentGameId,identities:interlude.run.identities,outcome:interlude.run.lastResult.outcome,chapter:interlude.nextChapter.number,inProgress:interlude.chapterInProgress},
   {attempts:1,currentGameId:null,identities:['Spider-Man'],outcome:'replay',chapter:1,inProgress:false});
  assert.deepEqual(interlude.run.seats.map(s=>[s.seatNumber,s.heroName,s.overlay.added.length]),[[1,'Spider-Man',0]]);
  assert.equal((await a.send('/api/campaigns/runs/1/launch',seat('Hulk',31400))).status,400,'The identity is fixed for the campaign');
  assert.equal((await a.json('/api/campaigns/runs')).length,1);assert.equal((await a.json('/api/campaigns'))[0].run.id,1);

  // Another profile cannot see the run; online-only features are refused.
  const b=await browser();await b.json('/api/auth/register',{username:'Other',email:'',password:''});
  assert.equal((await b.send('/api/campaigns/runs/1/interlude')).status,404);assert.deepEqual(await b.json('/api/campaigns/runs'),[]);
  assert.equal((await a.send('/api/campaigns/runs/1/invite',{})).status,400);

  // Restart with a run that won chapter 1 (as its victory steps left it): the TECH choice is pending.
  await host.stop();
  const tech=['04155','04156','04157','04158'];
  await writeFile(path.join(directory,'campaigns','2.json'),JSON.stringify({version:1,owner:`profile:${profile.id}`,gameIds:[],run:{id:2,campaignId:'rise-of-red-skull',name:null,expert:false,standardTier:1,expertTier:0,chapterIndex:1,status:'Active',attempts:1,
   createdAt:'2026-09-30T10:00:00Z',lastPlayedAt:'2026-09-30T11:00:00Z',seats:[{number:1,identity:'spider-man',deckId:'spider-man-justice-core',aspect:'justice',added:[],banned:[]}],
   log:[{key:'identity',value:'spider-man',label:'Spider-Man',seat:1},{key:'experimental',value:'04072',label:'Laser Rifle'}],
   choices:[{key:'tech',seat:1,label:'Choose one of the TECH upgrades.',options:tech.map(c=>({value:c,label:c,cards:[c]})),distinctAcrossSeats:true,optional:false}],
   lastResult:{chapterNumber:1,chapterTitle:'Crossbones',won:true,outcome:'advanced',changes:[{key:'experimental',seat:null,label:'Laser Rifle',before:null,after:'04072'}],deckChanges:[],at:'2026-09-30T11:00:00Z'}}}));
  await start();
  interlude=await a.json('/api/campaigns/runs/1/interlude');assert.equal(interlude.run.attempts,1,'Run 1 persisted');
  interlude=await a.json('/api/campaigns/runs/2/interlude');
  assert.equal(interlude.nextChapter.title,'Absorbing Man');
  assert.deepEqual(interlude.run.lastResult.changes,[{key:'experimental',seat:null,label:'Experimental attachments that entered the game',before:null,after:'Laser Rifle'}]);
  assert.deepEqual(interlude.run.log.map(l=>[l.label,l.value]),[['Experimental attachments that entered the game','Laser Rifle']],'As live: no identity line');
  assert.deepEqual([interlude.run.hostName,interlude.run.seats[0].memberName,interlude.choices[0].deciderName],['Campaigner','Campaigner','Campaigner'],'The profile name, as live');
  const [choice]=interlude.choices;
  assert.deepEqual({key:choice.key,seat:choice.seat,youDecide:choice.youDecide,decision:choice.decision},{key:'tech',seat:1,youDecide:true,decision:null});
  assert.deepEqual(choice.options.map(o=>o.cards[0].name),['Adrenal Stims','Tactical Scanner','Emergency Teleporter','Laser Cannon']);
  // A decision may change or be taken back until the launch; a required choice must be decided.
  assert.equal((await a.send('/api/campaigns/runs/2/interlude/decide',{key:'tech',seat:1,value:'01001'})).status,400);
  assert.equal((await a.json('/api/campaigns/runs/2/interlude/decide',{key:'tech',seat:1,value:'04156'})).choices[0].decision,'04156');
  assert.equal((await a.json('/api/campaigns/runs/2/interlude/decide',{key:'tech',seat:1,value:''})).choices[0].decision,null);
  assert.equal((await a.send('/api/campaigns/runs/2/launch',seat('Spider-Man',31300))).status,400);
  await a.json('/api/campaigns/runs/2/interlude/vote',{key:'tech',seat:1,value:'04156'});
  const chapter2=await a.json('/api/campaigns/runs/2/launch',seat('Spider-Man',31300));
  assert.deepEqual({chapterTitle:chapter2.chapterTitle,chapterNumber:chapter2.chapterNumber},{chapterTitle:'Absorbing Man',chapterNumber:2});
  const state=JSON.stringify(await a.json(`/api/game/${chapter2.gameId}/state`));
  assert.ok(state.includes('/images/cards/04156.jpg'),'Tactical Scanner (Setup) begins in play');
  interlude=await a.json('/api/campaigns/runs/2/interlude');
  assert.deepEqual(interlude.run.seats[0].overlay.added,[{code:'04156',name:'Tactical Scanner',imageUrl:'/images/cards/04156.jpg'}]);assert.deepEqual(interlude.choices,[]);

  // Rename, abandon (confirmed with the run number) and delete.
  assert.equal((await a.json('/api/campaigns/runs/1/rename',{name:'  Renamed  '})).name,'Renamed');
  assert.equal((await a.send('/api/campaigns/runs/1/abandon',{confirm:'2'})).status,400);
  const abandoned=await a.json('/api/campaigns/runs/1/abandon',{confirm:'1'});assert.deepEqual([abandoned.status,abandoned.completed],['Abandoned',true],'As live: an abandoned run is completed');
  assert.equal((await a.send('/api/campaigns/runs/1/launch',seat('Spider-Man',31300))).status,400,'An abandoned run is over');
  await a.json('/api/campaigns/runs/1/delete',{confirm:'1'});
  assert.equal((await a.send('/api/campaigns/runs/1')).status,404);assert.deepEqual((await a.json('/api/campaigns/runs')).map(r=>r.id),[2]);
 }finally{await host?.stop();await rm(directory,{recursive:true,force:true});}
});
