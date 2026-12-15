import test from 'node:test';
import assert from 'node:assert/strict';
import {mkdtemp,rm,readFile,writeFile,mkdir,readdir} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import path from 'node:path';
import {startHost} from '../../tools/Host/process.mjs';

// G1: local profiles through the real host. No email, optional passwords, sign-in by name;
// games and imported decks follow the profile; everything persists across restarts.
const fixture=name=>readFile(path.join('fixtures/decks',name),'utf8');

test('G1 profiles: create without email, adopt games and decks, sign in by name or password, survive restart',async()=>{
 const directory=await mkdtemp(path.join(tmpdir(),'mc-profiles-'));let host;
 // A deck imported before profiles existed (no owners), as C4 stored it.
 const legacy=JSON.parse(JSON.stringify({ref:2000000050,name:'Old Deck',identity:'spider-man',aspect:'justice',cards:{},source:'file:txt',importedAt:'2026-09-01T00:00:00Z'}));
 const setup=JSON.parse(await readFile('fixtures/board-demo/setup-request.json'));
 const start=async()=>{host=await startHost({enginePreview:true,engineSeed:3,dataDirectory:directory});};
 // A browser: its own cookie jar (browser cookie plus, once signed in, the profile cookie).
 const browser=async()=>{
  const jar=new Map();
  const keep=response=>{for(const raw of response.headers.getSetCookie()){const [pair,...attributes]=raw.split(';');const [name,value]=pair.split('=');
   if(attributes.some(a=>/max-age=0|expires=thu, 01 jan 1970/i.test(a.trim()))||value==='')jar.delete(name);else jar.set(name,value);}return response;};
  const cookie=()=>[...jar].map(([n,v])=>`${n}=${v}`).join('; ');
  const send=async(route,body,method=body===undefined?'GET':'POST',type='application/json')=>keep(await fetch(host.url+route,{method,redirect:'manual',
   headers:{Cookie:cookie(),...(body===undefined?{}:{'Content-Type':type})},...(body===undefined?{}:{body:type==='application/json'?JSON.stringify(body):body})}));
  keep(await fetch(host.url+'/',{headers:{Accept:'text/html'}}));
  const json=async(...args)=>(await send(...args)).json();
  return {jar,send,json,me:()=>json('/api/auth/me'),games:async()=>(await json('/api/game/resumable')).map(g=>g.gameId),decks:async()=>(await json('/api/deck-builder/decks')).map(d=>d.deckRef)};
 };
 try{
  // The legacy deck needs real cards: take the Spider-Man precon's.
  const precon=JSON.parse(await readFile('content/decks.json','utf8')).decks.find(d=>d.identity==='spider-man'&&d.aspect==='justice');
  legacy.cards=precon.cards;await mkdir(path.join(directory,'decks'),{recursive:true});
  await writeFile(path.join(directory,'decks','2000000050.json'),JSON.stringify(legacy));
  await start();

  // Signed out: play and import as before. The legacy deck is visible to everyone until adopted.
  const a=await browser();
  assert.deepEqual(await a.me(),{success:false,message:'Not authenticated',user:null});
  const created=await a.json('/api/challenge/play-preset',setup);const game=created.gameId??created.gameSessionId;assert.ok(game,JSON.stringify(created));
  const file=(await a.json('/__local/decks/import?name=marvelcdb-31300.txt',await fixture('marvelcdb-31300.txt'),'POST','text/plain')).deckId;assert.ok(file>2000000050);
  assert.deepEqual((await a.decks()).sort(),[2000000050,file].sort());

  // Validation: a name is required, names are unique, a password is empty or 6+ characters; email is ignored.
  for(const [body,message] of [[{username:' ',email:'',password:''},/Enter a profile name/],[{username:'Alex',email:'',password:'12345'},/at least 6 characters/],[{username:'x'.repeat(41),email:'',password:''},/at most 40/]]){
   const response=await a.send('/api/auth/register',body);assert.equal(response.status,400);const reply=await response.json();assert.equal(reply.success,false);assert.match(reply.message,message);
  }
  // Creating the first profile signs this browser in and brings its game and decks, including the legacy one.
  let reply=await a.json('/api/auth/register',{username:'  Alex   Doe ',email:'ignored@example.com',password:''});
  assert.equal(reply.success,true);assert.equal(reply.user.displayName,'Alex Doe');assert.equal(reply.user.email,'');
  assert.ok(a.jar.has('mc-local-profile'));assert.equal((await a.me()).user.displayName,'Alex Doe');
  assert.deepEqual(await a.games(),[game]);assert.deepEqual((await a.decks()).sort(),[2000000050,file].sort());
  assert.equal((await a.send('/api/auth/register',{username:'alex doe',email:'',password:''})).status,400,'Names are unique, ignoring case');
  assert.equal((await a.send(`/api/game/${game}/state`)).status,200,'The profile owns the adopted game');
  assert.equal((await a.send('/records')).headers.get('location'),'/','Online account pages lead home');

  // Another browser: signed out it sees nothing; signed in by name (no password) it sees the profile's games and decks.
  const b=await browser();
  assert.deepEqual(await b.games(),[]);assert.deepEqual(await b.decks(),[],'The legacy deck now belongs to the first profile');
  assert.equal((await b.send(`/api/game/${game}/state`)).status,404);
  reply=await(await b.send('/api/auth/login',{email:'Nobody',password:'',rememberMe:false})).json();assert.equal(reply.success,false);assert.match(reply.message,/no profile with that name/);
  reply=await b.json('/api/auth/login',{email:'ALEX DOE',password:'',rememberMe:true});assert.equal(reply.success,true);
  assert.deepEqual(await b.games(),[game]);assert.deepEqual((await b.decks()).sort(),[2000000050,file].sort());

  // A second profile has its own decks; a deck file imported there is not visible to the first.
  const c=await browser();
  assert.equal((await c.json('/api/auth/register',{username:'Sam',email:'',password:'secret1'})).success,true);
  assert.deepEqual(await c.games(),[]);assert.deepEqual(await c.decks(),[],'Only the first profile adopts legacy decks');
  const samDeck=(await c.json('/__local/decks/import?name=marvelcdb-31300.o8d',await fixture('marvelcdb-31300.o8d'),'POST','text/plain')).deckId;
  assert.deepEqual(await c.decks(),[samDeck]);assert.equal((await a.json('/api/challenge/validate-deck',{deckId:samDeck})).isValid,false);
  assert.equal((await a.send('/__local/decks/'+samDeck,undefined,'DELETE')).status,404,'Another profile cannot delete it');

  // Passwords: required once set; the wrong one is refused; changing needs the current one.
  await c.send('/api/auth/logout',{});assert.equal((await c.me()).success,false);assert.ok(!c.jar.has('mc-local-profile'));
  reply=await(await c.send('/api/auth/login',{email:'Sam',password:'',rememberMe:false})).json();assert.equal(reply.success,false);assert.match(reply.message,/password is not correct/);
  assert.equal((await c.json('/api/auth/login',{email:'sam',password:'secret1',rememberMe:false})).success,true);
  assert.deepEqual(await c.json('/api/auth/password-status'),{hasPassword:true});
  assert.equal((await c.send('/api/auth/change-password',{currentPassword:'wrong',newPassword:'secret2'})).status,400);
  assert.equal((await c.json('/api/auth/change-password',{currentPassword:'secret1',newPassword:'secret2'})).success,true);
  assert.deepEqual(await a.json('/api/auth/password-status'),{hasPassword:false});
  assert.equal((await a.json('/api/auth/change-password',{currentPassword:'',newPassword:'alexpw1'})).success,true,'A profile without a password can set one');

  // Profile page and preferences.
  assert.deepEqual(await a.json('/api/profile/me'),{slug:null,displayName:'Alex Doe',bio:null,isPublic:false});
  assert.equal((await a.send('/api/profile/me',{displayName:'Sam',bio:'',isPublic:false},'PUT')).status,400,'Names stay unique');
  assert.deepEqual(await a.json('/api/profile/me',{displayName:'Alex',bio:'Solo Spider-Man player',isPublic:true},'PUT'),{slug:null,displayName:'Alex',bio:'Solo Spider-Man player',isPublic:false});
  assert.deepEqual(await a.json('/api/user-preferences/difficulty',{standardDifficulty:'Standard II',expertDifficulty:'Expert I'}),{standardDifficulty:'Standard II',expertDifficulty:'Expert I'});
  assert.equal((await a.send('/api/user-preferences/difficulty',{standardDifficulty:'Heroic'})).status,400);
  assert.equal((await b.send('/api/profile/me')).status,200);
  for(const route of ['/api/profile/me','/api/auth/password-status','/api/user-preferences/difficulty'])assert.equal((await (await browser()).send(route)).status,401,route);

  // Restart: profiles, sessions, ownership and preferences persist. Passwords are stored hashed.
  await host.stop();await start();
  assert.equal((await a.me()).user.displayName,'Alex');assert.deepEqual(await a.games(),[game]);
  assert.deepEqual(await a.json('/api/user-preferences/difficulty'),{standardDifficulty:'Standard II',expertDifficulty:'Expert I'});
  assert.equal((await c.me()).user.displayName,'Sam');assert.deepEqual(await c.decks(),[samDeck]);
  const stored=await readdir(path.join(directory,'profiles'));assert.ok(stored.includes('sessions.json')&&stored.includes('adopted-legacy'));
  for(const name of stored){const text=await readFile(path.join(directory,'profiles',name),'utf8');assert.ok(!/secret2|alexpw1/.test(text),'No plain password in '+name);
   if(name==='sessions.json')for(const [,token] of [...a.jar,...c.jar].filter(([n])=>n==='mc-local-profile'))assert.ok(!text.includes(token),'No plain session token');}
  assert.deepEqual(JSON.parse(await readFile(path.join(directory,'decks',file+'.json'),'utf8')).owners,[`profile:${(await a.me()).user.id}`]);
 }finally{await host?.stop();await rm(directory,{recursive:true,force:true});}
});
