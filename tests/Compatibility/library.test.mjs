import test from 'node:test';
import assert from 'node:assert/strict';
import http from 'node:http';
import {mkdtemp,rm,readFile} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import path from 'node:path';
import {startHost} from '../../tools/Host/process.mjs';

// G4: the client's Decks and History tabs through the real host (docs/progress/g4.md). A local stub stands in for
// MarvelCDB; the host is never pointed at the internet. Field names follow the live captures of 2026-10-01.
async function stubMarvelCdb(routes){
 const server=http.createServer((req,res)=>{const body=routes[req.url];if(body===undefined){res.writeHead(404);res.end('Not found');return;}res.writeHead(200,{'Content-Type':'application/json'});res.end(body);});
 await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
 return {url:`http://127.0.0.1:${server.address().port}/`,close:()=>new Promise(resolve=>{server.closeAllConnections();server.close(resolve);})};
}
const keys=o=>Object.keys(o).sort();

test('G4 decks and history: catalog, drafts, legality at use, import, edit, delete; finished games with filters and statistics; restart',async()=>{
 const json=JSON.parse(await readFile('fixtures/decks/marvelcdb-31300.json','utf8'));
 const stub=await stubMarvelCdb({'/api/public/decklist/4242.json':JSON.stringify({...json,id:4242,name:'Web Warrior',slots:{...json.slots,'99999':2}})});
 const directory=await mkdtemp(path.join(tmpdir(),'mc-library-'));let host;
 const start=async()=>{host=await startHost({enginePreview:true,sandbox:true,engineSeed:4,dataDirectory:directory,marvelCdbUrl:stub.url});};
 const browser=async()=>{
  const jar=new Map();
  const keep=r=>{for(const raw of r.headers.getSetCookie()){const [p]=raw.split(';');const [n,v]=p.split('=');if(v)jar.set(n,v);else jar.delete(n);}return r;};
  const send=async(route,body,method=body===undefined?'GET':'POST')=>keep(await fetch(host.url+route,{method,headers:{Cookie:[...jar].map(([n,v])=>`${n}=${v}`).join('; '),...(body===undefined||body===null?{}:{'Content-Type':'application/json'})},...(body===undefined||body===null?{}:{body:JSON.stringify(body)})}));
  keep(await fetch(host.url+'/',{headers:{Accept:'text/html'}}));
  const json=async(...args)=>{const r=await send(...args);const t=await r.text();assert.ok(r.ok,`${args[0]}: ${r.status} ${t}`);return JSON.parse(t);};
  return {send,json};
 };
 const setup=JSON.parse(await readFile('fixtures/board-demo/setup-request.json','utf8'));
 try{
  await start();
  const a=await browser();await a.json('/api/auth/register',{username:'Librarian',email:'',password:''});

  // Catalog: the supported heroes with their identity kits; aspect and basic cards once each (reprints merged).
  const catalog=await a.json('/api/deck-builder/catalog');
  assert.deepEqual(keys(catalog.cards[0]),['allIds','aspect','campaignBox','cost','cycle','cycleName','eventTypes','id','imageUrl','isPermanent','isUnique','isUnreleased','maxPerDeck','name','resources','signatureQuantity','traits','type']);
  assert.ok(catalog.heroes.length>=13&&catalog.heroes.some(h=>h.name==='Spider-Woman'));
  const spidey=catalog.heroes.find(h=>h.name==='Spider-Man');
  assert.equal(spidey.signatureCards.reduce((n,c)=>n+c.signatureQuantity,0),15);assert.deepEqual(spidey.faces.map(f=>f.kind),['Hero','Alter-Ego']);
  const printings=catalog.cards.flatMap(c=>c.allIds);assert.equal(new Set(printings).size,printings.length,'Each printing belongs to one entry');
  assert.equal(catalog.cards.filter(c=>c.name==='Avengers Mansion').length,1,'Reprints are one entry');
  const mansion=catalog.cards.find(c=>c.name==='Avengers Mansion');assert.ok(mansion.allIds.length>1&&mansion.allIds[0]===mansion.id,'Reprints listed under one entry');
  assert.ok(!catalog.cards.some(c=>c.aspect==='Hero'||c.aspect==='Campaign'),'Identity kits and campaign cards are not in the pool');

  // Import a starter deck (no network) and validate it as the builder does.
  const imported=await a.json('/api/deck-builder/import',{deckId:31300});
  assert.equal(imported.error,null);assert.equal(imported.draft.heroName,'Spider-Man');assert.equal(imported.sourceName,'MarvelCDB #31300');
  // The new client sends an empty side pool on every draft. Never silently drop saved cards.
  const legality=await a.json('/api/deck-builder/validate',{...imported.draft,draftSlots:{}});
  const withDraft={...imported.draft,draftSlots:{'01084':1}};
  assert.equal((await a.send('/api/deck-builder/validate',withDraft)).status,400);
  assert.equal((await a.send('/api/deck-builder/decks',{draft:withDraft})).status,400);
  assert.deepEqual(await a.json('/api/cards/custom-heroes'),[]);
  assert.deepEqual(await a.json('/api/user-preferences/settings'),{});
  assert.equal(await a.json('/api/library/encounter?villain=Rhino'),null);
  assert.deepEqual({isLegal:legality.isLegal,countedCards:legality.countedCards,signatureCards:legality.signatureCards,slotCards:legality.slotCards,minDeckSize:legality.minDeckSize,maxDeckSize:legality.maxDeckSize},{isLegal:true,countedCards:40,signatureCards:15,slotCards:25,minDeckSize:40,maxDeckSize:50});
  assert.equal(Object.values(legality.costCurve).reduce((a,b)=>a+b,0),40);
  const empty=await a.json('/api/deck-builder/validate',{...imported.draft,slots:{}});
  assert.equal(empty.isLegal,false);assert.deepEqual(empty.problems.map(p=>[p.severity,p.code]),[[0,'size']]);

  // A draft may be saved illegal; it cannot be played until it is legal. Editing keeps the deck.
  let deck=await a.json('/api/deck-builder/decks',{id:null,draft:{...imported.draft,name:'Work in progress',slots:{}}});
  assert.deepEqual(keys(deck),['aspect','aspects','countedCards','createdAt','deckRef','heroImageUrl','heroName','id','isLegal','isPublic','modifiedAt','name','shareCode','slots']);
  assert.deepEqual({isLegal:deck.isLegal,countedCards:deck.countedCards,slots:deck.slots},{isLegal:false,countedCards:15,slots:{}});
  assert.equal((await a.json('/api/challenge/validate-deck',{deckId:deck.deckRef})).isValid,false);
  assert.equal((await a.send('/api/challenge/play-preset',{...setup,deckId:deck.deckRef})).status,400,'An illegal deck does not play');
  const edited=await a.json('/api/deck-builder/decks',{id:deck.id,draft:{...imported.draft,name:'Finished'}});
  assert.deepEqual({deckRef:edited.deckRef,isLegal:edited.isLegal,name:edited.name},{deckRef:deck.deckRef,isLegal:true,name:'Finished'});
  assert.deepEqual(edited.slots,imported.draft.slots,'Slots leave out the identity kit');
  const played=(await a.json('/api/challenge/play-preset',{...setup,deckId:edited.deckRef})).gameSessionId;assert.ok(played);

  // A MarvelCDB import lists the cards the engine cannot play; a held MarvelCDB deck becomes the owner's own copy when edited.
  const web=await a.json('/api/deck-builder/import',{deckId:4242});
  assert.deepEqual(web.skipped.map(s=>[s.code,s.copies,s.reason]),[['99999',2,'Not playable locally yet']]);assert.ok(!('99999' in web.draft.slots));
  assert.match((await a.json('/api/deck-builder/import',{deckId:1})).error,/./,'A deck MarvelCDB does not have is an error');
  assert.equal((await a.json('/api/challenge/validate-deck',{deckId:4242})).isValid,false,'The fixture with an unknown card is not legal');
  assert.equal((await a.send('/api/deck-builder/decks/'+deck.id+'/share',{})).status,400,'Sharing is online-only');

  // Delete by the builder's ID.
  const spare=await a.json('/api/deck-builder/decks',{id:null,draft:imported.draft});
  assert.deepEqual((await a.json('/api/deck-builder/decks/'+spare.id,undefined,'DELETE')),{deleted:true});
  assert.deepEqual((await a.json('/api/deck-builder/decks')).map(d=>d.name),['Finished']);

  // History: finished games only (conceded ones included, the one in progress not), newest first.
  const first=(await a.json('/api/challenge/play-preset',setup)).gameSessionId;await a.json(`/api/game/${first}/concede`,null);
  const klaw=(await a.json('/api/challenge/play-preset',{...setup,villainId:'klaw',moduleIds:['Standard','masters-of-evil']})).gameSessionId;await a.json(`/api/game/${klaw}/concede`,null);
  let page=await a.json('/api/games?page=1&pageSize=20&scope=mine');
  assert.deepEqual(page.games.map(g=>g.gameSessionId),[klaw,first]);assert.equal(page.totalCount,2);assert.equal(page.isAdmin,false);
  assert.deepEqual(keys(page.games[0]),['aspectName','challengeLinkId','completedAt','deckName','difficulty','difficultyLabel','gameDuration','gameSessionId','heroName','heroNames','id','marvelCdbDeckId','modules','modulesJson','playerCount','replayId','result','resultMessage','totalDamageDealt','totalThreatRemoved','totalTurns','username','villainName']);
  assert.deepEqual({result:page.games[0].result,resultMessage:page.games[0].resultMessage,villainName:page.games[0].villainName,modules:page.games[0].modules,username:page.games[0].username,aspectName:page.games[0].aspectName},
   {result:'Defeat',resultMessage:'You conceded.',villainName:'Klaw',modules:['Masters of Evil'],username:'Librarian',aspectName:'Justice'});
  assert.match(page.games[0].gameDuration,/^\d\d:\d\d:\d\d/);
  assert.deepEqual((await a.json('/api/games?page=1&pageSize=20&scope=mine&villainName=Rhino')).games.map(g=>g.gameSessionId),[first]);
  assert.equal((await a.json('/api/games?page=1&pageSize=20&scope=mine&result=Victory')).totalCount,0);
  assert.equal((await a.json('/api/games?page=2&pageSize=1&scope=mine')).games[0].gameSessionId,first);
  const stats=await a.json('/api/games/stats?page=1&pageSize=20&scope=mine');
  assert.deepEqual({totalGames:stats.totalGames,wins:stats.wins,losses:stats.losses,winRate:stats.winRate,mostPlayedHero:stats.mostPlayedHero},{totalGames:2,wins:0,losses:2,winRate:0,mostPlayedHero:'Spider-Man'});
  const filters=await a.json('/api/games/filters?scope=mine');
  assert.deepEqual({heroes:filters.heroes,villains:filters.villains,modules:filters.modules.map(m=>m.id)},{heroes:['Spider-Man'],villains:['Klaw','Rhino'],modules:['bomb-scare','masters-of-evil']});
  const detail=await a.json('/api/games/'+first);
  for(const key of ['finalHeroHealth','maxHeroHealth','villainStage','villainHealth','villainMaxHealth','mainSchemeStage','mainSchemeThreat','totalAttacks','attacksDefended','attacksUndefended','totalCardsPlayed','totalCardsDrawn','eventsPlayed','upgradesPlayed','supportsPlayed','alliesPlayed','encounterCardsDrawn','minionsDefeated','sideSchemesDefeated','boostCardsDrawn','timesStunned','timesConfused','timesTough','timesFlipped','alliesDefeated','heroCardStats','villainCardStats'])
   assert.ok(key in detail,key);
  assert.deepEqual({villainName:detail.villainName,finalHeroHealth:detail.finalHeroHealth,maxHeroHealth:detail.maxHeroHealth},{villainName:'Rhino',finalHeroHealth:10,maxHeroHealth:10});

  // The post-game record comes from History: a loss, then a win from a staged position (Rhino one hit from defeat).
  let post=await a.json('/api/post-game/'+first);
  assert.deepEqual({totalWins:post.totalWins,currentWinStreak:post.currentWinStreak,isFirstWinVsVillain:post.isFirstWinVsVillain,isNewPersonalBest:post.isNewPersonalBest},{totalWins:0,currentWinStreak:0,isFirstWinVsVillain:false,isNewPersonalBest:false});
  const won=(await a.json('/__local/sandbox/rhino-final-blow',{})).gameId;
  const staged=await a.json(`/api/game/${won}/state`);const me=Object.values(staged.players)[0];
  const attack=staged.availableActions.find(x=>x.actionType==='Attack');
  const over=await a.json(`/api/game/${won}/action`,{actionType:'Attack',playerId:me.playerId,actAsPlayerId:null,sourceCardId:null,targetCardId:attack.validTargets?.[0]??staged.villain.uniqueId,resourceCardIds:null,abilityIndex:null,parameters:null});
  assert.equal(over.result,'Victory');
  post=await a.json('/api/post-game/'+won);
  assert.deepEqual({won:post.won,totalWins:post.totalWins,winsThisWeek:post.winsThisWeek,currentWinStreak:post.currentWinStreak,isFirstWinVsVillain:post.isFirstWinVsVillain,isNewPersonalBest:post.isNewPersonalBest,priorBestTurns:post.priorBestTurns,heroWinCount:post.heroWinCount},
   {won:true,totalWins:1,winsThisWeek:1,currentWinStreak:1,isFirstWinVsVillain:true,isNewPersonalBest:true,priorBestTurns:null,heroWinCount:1});
  assert.deepEqual((await a.json('/api/games/stats?page=1&pageSize=20&scope=mine')).winRate,33.3);

  // Another profile sees neither; the forgotten game stays in history; everything survives a restart.
  const b=await browser();await b.json('/api/auth/register',{username:'Other',email:'',password:''});
  assert.deepEqual(await b.json('/api/deck-builder/decks'),[]);assert.equal((await b.json('/api/games?page=1&pageSize=20&scope=mine')).totalCount,0);
  assert.equal((await b.send('/api/games/'+first)).status,404);
  await a.json(`/api/game/resumable/${played}`,undefined,'DELETE');
  await host.stop();await start();
  assert.deepEqual((await a.json('/api/deck-builder/decks')).map(d=>[d.name,d.isLegal]),[['Finished',true]]);
  page=await a.json('/api/games?page=1&pageSize=20&scope=mine');
  assert.deepEqual(page.games.map(g=>g.gameSessionId),[won,klaw,first]);assert.equal(page.games[0].username,'Librarian');

  // Card Library scenarios use canonical scenario names (no duplicate "Arclight" or "Collector" entries)
  // and match their detail page card counts.
  const library=await a.json('/api/library');
  const names=library.villains.map(v=>v.name);
  assert.equal(new Set(names).size,names.length,'all scenario names in /api/library must be unique');
  const morlock=library.villains.find(v=>v.id==='morlock-siege');
  const onTheRun=library.villains.find(v=>v.id==='on-the-run');
  assert.equal(morlock?.name,'Morlock Siege');
  assert.equal(onTheRun?.name,'On the Run');
  assert.equal(library.villains.find(v=>v.id==='collector-infiltrate')?.name,'Infiltrate the Museum');
  assert.equal(library.villains.find(v=>v.id==='collector-escape')?.name,'Escape the Museum');
  const morlockDetail=await a.json('/api/library/villain/morlock-siege');
  assert.equal(morlockDetail.name,'Morlock Siege');
  assert.equal(morlockDetail.kind,'villain');
  const heroDetail=await a.json('/api/library/hero?name=Spider-Man');
  assert.equal(heroDetail.kind,'hero');
  assert.ok(heroDetail.sections[0].cards.length>=2,'hero detail exposes both hero and alter-ego faces for the 2-card cover fan');
 }finally{await host?.stop();await stub.close();await rm(directory,{recursive:true,force:true});}
});
