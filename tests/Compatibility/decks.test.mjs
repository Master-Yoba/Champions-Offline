import test from 'node:test';
import assert from 'node:assert/strict';
import http from 'node:http';
import {mkdtemp,rm,readFile,readdir} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import path from 'node:path';
import {startHost} from '../../tools/Host/process.mjs';

// C4: deck import through the real host. A local stub stands in for MarvelCDB; the
// host is never pointed at the internet.
const fixture=name=>readFile(path.join('fixtures/decks',name),'utf8');

async function stubMarvelCdb(routes){
 const requests=[];
 const server=http.createServer((req,res)=>{requests.push(req.url);const body=routes[req.url];
  if(body===undefined){res.writeHead(404,{'Content-Type':'text/html'});res.end('<html>Not found</html>');return;}
  res.writeHead(200,{'Content-Type':body.startsWith('{')?'application/json':'text/html'});res.end(body);});
 await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
 return {url:`http://127.0.0.1:${server.address().port}/`,requests,close:()=>new Promise(resolve=>{server.closeAllConnections();server.close(resolve);})};
}

test('C4 decks: MarvelCDB ID import is cached for offline play; files import without network; invalid decks are never stored',async()=>{
 const json=await fixture('marvelcdb-31300.json');
 const renamed=JSON.stringify({...JSON.parse(json),id:4242,name:'Web Warrior'});
 const illegal=JSON.stringify({...JSON.parse(json),id:777,slots:{...JSON.parse(json).slots,'01041':1}});
 const stub=await stubMarvelCdb({'/api/public/decklist/4242.json':renamed,'/api/public/decklist/777.json':illegal,'/api/public/deck/123.json':renamed,'/api/public/decklist/555.json':'<html>private</html>'});
 const directory=await mkdtemp(path.join(tmpdir(),'mc-decks-'));let host,cookie;
 const request=async(route,body,method='POST',type='application/json')=>fetch(host.url+route,{method,headers:{Cookie:cookie,...(body===undefined?{}:{'Content-Type':type})},...(body===undefined?{}:{body:type==='application/json'?JSON.stringify(body):body})});
 const validate=async deckId=>(await(await request('/api/challenge/validate-deck',{deckId})).json());
 const saved=async()=>await(await request('/api/deck-builder/decks',undefined,'GET')).json();
 // The same browser across restarts: it keeps its cookie, so it keeps its decks (G1 ownership).
 const start=async url=>{host=await startHost({enginePreview:true,engineSeed:3,dataDirectory:directory,marvelCdbUrl:url});cookie??=(await fetch(host.url+'/')).headers.get('set-cookie').split(';')[0];};
 try{
  await start(stub.url);
  // A starter deck ID never touches the network: MarvelCDB's published precon IDs and the
  // earlier local IDs (still in browsers' recent-deck lists) resolve to the same deck.
  assert.equal((await validate(31300)).isValid,true);
  for(const id of [31501,900029])assert.deepEqual({...(await validate(id))},{...(await validate(31501)),deckName:'Iron Man Precon (Core Set)'});
  assert.equal((await validate(900029)).heroName,'Iron Man');assert.deepEqual(stub.requests,[]);
  let v=await validate(4242);
  assert.deepEqual({isValid:v.isValid,deckName:v.deckName,heroName:v.heroName,aspect:v.aspect},{isValid:true,deckName:'Web Warrior',heroName:'Spider-Man',aspect:'justice'});
  assert.deepEqual(stub.requests,['/api/public/decklist/4242.json']);
  v=await validate(500000123);assert.equal(v.isValid,true);assert.equal(stub.requests.at(-1),'/api/public/deck/123.json','Shared decks use the deck endpoint');
  v=await validate(777);assert.equal(v.isValid,false);assert.match(v.error,/Shuri \(01041\) cannot be included in a Spider-Man deck/);
  v=await validate(555);assert.equal(v.isValid,false);assert.match(v.error,/Deck not found on MarvelCDB/);
  assert.deepEqual(stub.requests.slice(-2),['/api/public/decklist/555.json','/api/public/deck/555.json'],'A decklist miss falls back to the shared-deck endpoint');
  const before=stub.requests.length;v=await validate(1000000005);assert.equal(v.isValid,false);assert.match(v.error,/MC4DB/);assert.equal(stub.requests.length,before,'MC4DB is never contacted');
  assert.equal((await validate(2000000999)).isValid,false);

  // Offline file import: both MarvelCDB website downloads.
  const imports={};
  for(const file of ['marvelcdb-31300.txt','marvelcdb-31300.o8d']){
   const response=await request('/__local/decks/import?name='+file,await fixture(file),'POST','text/plain');assert.equal(response.status,200);
   const result=await response.json();assert.equal(result.validation.isValid,true,JSON.stringify(result));assert.ok(result.deckId>2000000000);imports[file]=result.deckId;
   assert.equal((await validate(result.deckId)).isValid,true);
  }
  assert.equal(stub.requests.length,before,'File import needs no network');
  const bad=await(await request('/__local/decks/import?name=bad.txt','Just notes','POST','text/plain')).json();assert.equal(bad.deckId,null);assert.match(bad.validation.error,/Not a MarvelCDB text deck/);
  const list=await saved();
  assert.deepEqual(list.map(d=>d.deckRef).sort(),[4242,500000123,imports['marvelcdb-31300.txt'],imports['marvelcdb-31300.o8d']].sort(),'Only legal decks are stored');
  const shown=list.find(d=>d.deckRef===4242);assert.deepEqual({name:shown.name,heroName:shown.heroName,aspect:shown.aspect,countedCards:shown.countedCards,isLegal:shown.isLegal},{name:'Web Warrior',heroName:'Spider-Man',aspect:'Justice',countedCards:40,isLegal:true});

  // An imported deck plays any offered scenario choice.
  const setup={...JSON.parse(await readFile('fixtures/board-demo/setup-request.json')),villainId:'klaw',moduleIds:['Standard','masters-of-evil'],deckId:imports['marvelcdb-31300.o8d']};
  let response=await request('/api/challenge/play-preset',setup);assert.equal(response.status,200,await response.clone().text());
  const gameId=(await response.json()).gameSessionId;const checkpoint=await host.readSavedCheckpoint(gameId);
  assert.equal(checkpoint.Setup.Deck,String(imports['marvelcdb-31300.o8d']));assert.equal(Object.values(checkpoint.Setup.DeckList.Cards).reduce((a,b)=>a+b),40);
  assert.equal((await request('/api/challenge/play-preset',{...setup,heroId:'Iron Man'})).status,400,'The deck belongs to its own hero');
  // Spider-Woman's two-aspect starter reports its second aspect (the client shows "Aggression/Justice").
  v=await validate(900701);assert.equal(v.isValid,true);assert.equal(v.aspect,'aggression');assert.equal(v.aspect2,'justice');
  // Ant-Man (C7.3): his starter plays; the client's change-form action names the form (a target option) to change to.
  v=await validate(900801);assert.equal(v.isValid,true);assert.equal(v.aspect,'leadership');
  response=await request('/api/challenge/play-preset',{...setup,heroId:'Ant-Man',aspect:'leadership',deckId:900801});assert.equal(response.status,200,await response.clone().text());
  const antGame=(await response.json()).gameSessionId;let ant=await(await request(`/api/game/${antGame}/state`,undefined,'GET')).json();
  const antPlayer=Object.values(ant.players)[0];
  assert.equal((await request(`/api/game/${antGame}/mulligan`,{CardIdsToMulligan:[]})).status,200);
  ant=await(await request(`/api/game/${antGame}/state`,undefined,'GET')).json();
  const forms=ant.availableActions.find(a=>a.actionType==='ChangeForm');
  assert.deepEqual(forms?.targetOptions?.map(o=>o.targetName),['Ant-Man (Tiny)','Ant-Man (Giant)'],JSON.stringify(ant.availableActions.map(a=>a.actionType)));
  response=await request(`/api/game/${antGame}/action`,{actionType:'ChangeForm',playerId:antPlayer.playerId,targetCardId:'12001c'});assert.equal(response.status,200,await response.clone().text());
  assert.equal(Object.values((await response.json()).players)[0].identityCardId,'12001c');
  // Taskmaster: the client always sends its required Hydra Patrol (OfficialCatalog DefaultModules) with the one chosen set.
  response=await request('/api/challenge/play-preset',{...setup,villainId:'taskmaster',moduleIds:['Standard','hydra-patrol','weapon-master']});assert.equal(response.status,200,await response.clone().text());
  assert.deepEqual((await host.readSavedCheckpoint((await response.json()).gameSessionId)).Setup.Modules,['weap_master']);
  response=await request('/api/challenge/play-preset',{...setup,villainId:'taskmaster',moduleIds:['Standard','hydra-patrol','weapon-master','bomb-scare']});
  assert.equal(response.status,400);assert.match(await response.text(),/Taskmaster uses exactly 1 modular set; 2 are chosen/);
  // The Hood (C11.3): any seven modular sets, checked by rule rather than listed; Standard II and Expert II instead of
  // Standard and Expert (the setup screen's "II" buttons); Standard III is not offered.
  const seven=['beasty-boys','brothers-grimm','mister-hyde','legions-of-hydra','temporal','power-drain','band-of-badoon'];
  response=await request('/api/challenge/play-preset',{...setup,villainId:'hood',moduleIds:['Standard II',...seven]});assert.equal(response.status,200,await response.clone().text());
  const hood=(await host.readSavedCheckpoint((await response.json()).gameSessionId)).Setup;
  assert.deepEqual(hood.AlternativeSets,['standard_ii']);assert.deepEqual([...hood.Modules].sort(),['band_of_badoon','beasty_boys','brothers_grimm','legions_of_hydra','mister_hyde','power_drain','temporal']);
  response=await request('/api/challenge/play-preset',{...setup,villainId:'hood',moduleIds:['Standard',...seven.slice(1)]});
  assert.equal(response.status,400);assert.match(await response.text(),/The Hood uses exactly 7 modular sets; 6 are chosen/);
  response=await request('/api/challenge/play-preset',{...setup,difficulty:'Expert',moduleIds:['Standard','Expert II','masters-of-evil']});assert.equal(response.status,200,await response.clone().text());
  assert.deepEqual((await host.readSavedCheckpoint((await response.json()).gameSessionId)).Setup.AlternativeSets,['expert_ii']);
  assert.equal((await request('/api/challenge/play-preset',{...setup,moduleIds:['Standard III','masters-of-evil']})).status,400,'Standard III is not offered');

  // Offline afterwards: MarvelCDB unreachable, the cached deck still validates and plays.
  await host.stop();await stub.close();await start(stub.url);
  v=await validate(4242);assert.equal(v.isValid,true);assert.match(v.warnings[0],/MarvelCDB is unavailable; using the copy saved on/);
  assert.equal((await request('/api/challenge/play-preset',{...setup,deckId:4242})).status,200);
  v=await validate(4343);assert.equal(v.isValid,false);assert.match(v.error,/could not be reached.*import that file instead/);
  assert.equal((await request('/__local/decks/4242',undefined,'DELETE')).status,200);assert.ok(!(await saved()).some(d=>d.deckRef===4242));
  assert.ok(!(await readdir(path.join(directory,'decks'))).includes('4242.json'));
  await host.stop();

  // With MarvelCDB turned off, only cached and imported decks work.
  await start(undefined);
  assert.match((await validate(4343)).error,/turned off on this host/);assert.equal((await validate(500000123)).isValid,true);
 }finally{if(host)await host.stop();await stub.close().catch(()=>{});await rm(directory,{recursive:true,force:true});}
});
