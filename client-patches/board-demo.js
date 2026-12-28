// Development-only presentation restrictions for the pinned client. No game logic.
(() => {
  const engine = window.__mcEnginePreview === true;
  const css = document.createElement('style');
  css.textContent = `
    .front__code,.front__score,.livegames,${engine?'#oneshot-card,':'.front__rotating,.newdeck,'}.front__cols,
    .db__draft,.db__target,.encdeck-btn,
    ${engine?'':'.build__seats button:not(:first-child),'}.build__go select,
    ${engine?'':'.build__deckentry input,.build__deckentry > button:not(.precon-pick__open),'}
    .build__head p,.app__footer,.site-footer,${engine?'.cmps__join,.crun__modes,':'.journeys,.build__row:has(.playmode__opts),'}[data-mc-excluded] { display:none!important; }
    /* I9: Watch live (the board's eye chip and its callout) lists games publicly online. */
    .watch-at,.watch-float,
    /* Local multiplayer (M1.2): Solo and Multi-handed are offered; Online play is not. */
    .playmode__opts > :nth-child(3) { display:none!important; }
    /* Campaigns (M1.6): solo or multi-handed runs; online tables are not offered. */
    .cmp__style .crun__mode:nth-of-type(3) { display:none!important; }
    .mc-deckfile { display:flex;gap:10px;align-items:center;flex-wrap:wrap;margin-top:8px;font:13px/1.4 system-ui; }
    .mc-deckfile__status { color:#b3261e; }
    .mc-deckfile__status.is-ok { color:inherit;opacity:.75; }
    .mc-bot-setup { display:inline-flex;align-items:center;gap:8px;margin-left:8px;font:13px/1.3 system-ui; }
    .mc-bot-setup label { display:inline-flex;align-items:center;gap:4px;cursor:pointer;white-space:nowrap; }
    .mc-bot-setup select,.mc-bot-focus { background:rgba(20,24,33,.92);color:#fff;border:1px solid rgba(255,255,255,.28);border-radius:4px;padding:2px 6px;font:12px/1.3 system-ui;cursor:pointer; }
    .mc-bot-setup select:disabled { opacity:.4;cursor:not-allowed; }
    .mc-bot-focus { margin-top:3px;max-width:100%; }
    #mc-demo-guide { position:fixed;top:0;left:0;right:0;z-index:100000;background:#17263b;color:#fff;
      padding:9px 18px;font:14px/1.4 system-ui;border-bottom:2px solid #e1b85c;display:flex;gap:16px;align-items:center; }
    #mc-demo-guide a { color:#f4d48b;white-space:nowrap; }
    #mc-demo-guide a:first-of-type { margin-left:auto; }
    body { padding-top:58px!important; }
    /* Leave the local banner outside the Arena viewport so scrolling cannot cover More. */
    .app--flush:has(.board.is-arena) { min-height:0; height:calc(100dvh - var(--mc-guide-room, 58px)); }
    #mc-demo-guide button.mc-demo-dismiss { background:transparent;border:1px solid rgba(255,255,255,.3);color:#fff;border-radius:4px;padding:1px 8px;cursor:pointer;font:inherit;line-height:1.4; }
    #mc-demo-guide button.mc-demo-dismiss:hover { background:rgba(255,255,255,.15); }
    #mc-demo-step { flex:1; }
    ${engine?'.db__mode-note,':''} .mc-none { display:none; }
  `;
  document.head.append(css);
  // Suppress art for excluded online catalog entries before any fetch is attempted.
  const placeholder='data:image/gif;base64,R0lGODlhAQABAAD/ACwAAAAAAQABAAACADs=';
  // In non-engine demo mode, villain art for hidden challenge cards is suppressed; in engine mode, the host maps .webp -> local .jpg.
  const approved=value=>{ const mapped=localImage(value);return /^https?:/.test(mapped)||(!engine&&/^\/images\/cards\/[^/]+\.webp$/.test(mapped))?placeholder:mapped; };
  const set=Element.prototype.setAttribute;
  Element.prototype.setAttribute=function(name,value){return set.call(this,name,this instanceof HTMLImageElement&&name.toLowerCase()==='src'?approved(value):value);};
  const descriptor=Object.getOwnPropertyDescriptor(HTMLImageElement.prototype,'src');
  Object.defineProperty(HTMLImageElement.prototype,'src',{...descriptor,set(value){descriptor.set.call(this,approved(value));}});
  let guide,step,lastPath,lastStage,canEndTurn=false;
  // Heroes, villains and modules the local host supports (engine modes); the scripted demo is Rhino-only.
  let supported={heroes:['Spider-Man'],villains:['Rhino'],modules:[],moduleNames:[],difficulties:['Standard']};
  if(engine)fetch('/__local/supported').then(r=>r.ok?r.json():null).then(v=>{if(v){supported=v;lastPath=null;update();}}).catch(()=>{});
  const exclude=x=>{if(!x.hasAttribute('data-mc-excluded'))x.setAttribute('data-mc-excluded','');};
  // The guide wraps as the supported villains grow (C12.2: four lines covered the header's Sign in): the page keeps room
  // for its actual height, 58px at the least. Set only when it changes (no ResizeObserver: its loop error reaches the
  // client's error handler).
  const dismissKey='mc-offline-guide-dismissed';
  const isDismissed=()=>{if(!engine)return false;try{return localStorage.getItem(dismissKey)==='1';}catch{return false;}};
  function fitGuide(){
    if(!guide||!document.body)return;
    const room=guide.hidden?'0px':Math.max(44,guide.offsetHeight)+'px';
    if(document.body.style.getPropertyValue('--mc-guide-room')!==room)document.body.style.setProperty('--mc-guide-room',room);
    if(document.body.style.getPropertyValue('padding-top')!==room)document.body.style.setProperty('padding-top',room,'important');
  }
  function update(){
    if(!document.body)return;
    if(!guide){
      guide=document.createElement('aside');guide.id='mc-demo-guide';guide.setAttribute('aria-label','Local demonstration');
      const label=document.createElement('strong');label.textContent=engine?'Offline Edition':'M3 · Scripted demo';
      step=document.createElement('span');step.id='mc-demo-step';step.setAttribute('aria-live','polite');
      const restart=document.createElement('a');restart.href='/?ui=v2';restart.textContent=engine?'New game':'New demo';
      guide.append(label,step,restart);
      if(engine){
        const dismiss=document.createElement('button');dismiss.type='button';dismiss.id='mc-demo-dismiss';dismiss.className='mc-demo-dismiss';dismiss.setAttribute('aria-label','Dismiss notice');dismiss.title='Dismiss';dismiss.textContent='×';
        dismiss.addEventListener('click',()=>{try{localStorage.setItem(dismissKey,'1');}catch{}guide.hidden=true;fitGuide();});
        guide.append(dismiss);
        if(isDismissed())guide.hidden=true;
      }
      document.body.append(guide);
      addEventListener('resize',fitGuide);
      // Playtest hosts (--sandbox) also offer starting from a staged position.
      if(engine)fetch('/__local/sandbox/positions').then(r=>r.ok?r.json():[]).then(positions=>{if(!positions.length)return;const link=document.createElement('a');link.href='/__local/sandbox';link.textContent='Sandbox';restart.before(link);}).catch(()=>{});
    }
    if(engine)document.querySelectorAll('.build__deckentry,.newdeck .startline').forEach(deckFileImport);
    if(engine){botSetupControls();botBoardControls();}
    if(location.pathname!==lastPath){lastPath=location.pathname;lastStage=null;canEndTurn=false;step.textContent=location.pathname.startsWith('/game/')?'Loading…':engine?'Choose a precon, paste a MarvelCDB deck link, or import a deck file, then pick any scenario to play solo or multi-handed.':'Choose Spider-Man, then Rhino. Fixed solo setup: Justice · Standard I · Bomb Scare. No game engine yet.';}
    fitGuide();
    // Local profiles (G1, engine modes): sign in, profile page, Cards library, Records, Trophies and Nameplates.
    const allowed=['/','/test','/?ui=v2','#main',...(engine?['/play','/endeavor','/learn','/login','/profile/edit','/cards','/records','/achievements','/nameplates']:[])];
    // Campaigns (G2, engine modes): the campaign pages, sign-in on the way to them, and a chapter game from its run.
    const campaignLink=href=>engine&&(/^\/campaigns(\/|$)/.test(href)||href.startsWith('/login?')||location.pathname.startsWith('/campaigns/run/')&&/^\/game\/[\w-]+$/.test(href));
    // Decks, Cards and History (G4, engine modes): deck builder, card library detail routes, and game history.
    // Card library detail routes are query-based (/cards?hero=…, ?villain=…, ?set=…), so the cards
    // match must allow "?" like the decks one; otherwise every /cards tile is excluded and hidden.
    const libraryLink=href=>engine&&(/^\/decks(\/new|\/edit\/[\w-]+)?(\?.*)?$/.test(href)||/^\/cards(\/|\?|$)/.test(href)||/^\/\?villain=/.test(href)||href==='/history');
    document.querySelectorAll('#app a[href]').forEach(a=>{const href=a.getAttribute('href');if(!allowed.includes(href)&&!campaignLink(href)&&!libraryLink(href))exclude(a);});
    // The home page's journeys keep Endeavor, Learn to play, Campaigns, and Your decks; the others lead to online-only features.
    if(engine)document.querySelectorAll('.journeys').forEach(section=>{
      const cards=[...section.querySelectorAll('article.journey')];
      cards.forEach(card=>card.toggleAttribute('data-mc-excluded',!/^\/(campaigns|decks|learn|endeavor)(\/|$)/.test(card.querySelector('.journey__next')?.getAttribute('href')??'')));
      section.toggleAttribute('data-mc-excluded',!cards.some(card=>!card.hasAttribute('data-mc-excluded')));
    });
    // Campaign runs are solo (the CSS above hides invite codes, play modes and extra hands): no Friends panel, and
    // only the first Standard set and Expert set.
    // Decks page: a deck file imports offline beside the client's import button ("Import a deck" since I9, which also
    // takes a pasted card list; "Import from MarvelCDB" before). The saved deck joins the list.
    const enText=el=>(el?.dataset?.mcEnText??el?.textContent??'').trim();
    if(engine&&location.pathname==='/decks')document.querySelectorAll('#app button').forEach(b=>{if(['import a deck','import from marvelcdb'].includes(enText(b).toLowerCase()))deckListFileImport(b);});
    // The deck builder offers no Pool aspect locally (no card has it).
    if(engine)document.querySelectorAll('.db__aspect').forEach(b=>{if(enText(b)==='Pool')exclude(b);});
    if(engine&&location.pathname.startsWith('/campaigns')){
      document.querySelectorAll('section.panel').forEach(panel=>{if(enText(panel.querySelector('.panel__head h2'))==='Friends')exclude(panel);});
      document.querySelectorAll('.rnd__diff label').forEach(label=>{
        const keep=/Standard set/.test(enText(label))?['1']:/Expert set/.test(enText(label))?['0','1']:null;
        if(keep)label.querySelectorAll('option').forEach(o=>o.toggleAttribute('data-mc-excluded',!keep.includes(o.value)));
      });
    }
    if(engine)profilePages();
    // Language-specific remote art and the online table finder depend on remote services; local i18n controls stay visible.
    document.querySelectorAll('.set__row').forEach(row=>{if(!row.dataset.mcI18nRow&&/^(Card language|Show open online tables)/.test(enText(row.querySelector('.set__name'))))exclude(row);});
    document.querySelectorAll('section.set__group').forEach(group=>{if(!group.dataset.mcI18nProfile&&enText(group.querySelector(':scope > h3'))==='Card language')exclude(group);});
    document.querySelectorAll('#app button').forEach(b=>{
      const text=enText(b).toLowerCase(), label=b.getAttribute('data-mc-i18n-orig-aria-label')||b.getAttribute('aria-label');
      if(engine&&(text.startsWith('next up')&&!text.includes('back to the campaign')&&!text.includes('endeavor')||['share','share as a challenge','export log','make private','copy link'].includes(text)))exclude(b);
      if(engine&&text.startsWith('end turn'))b.toggleAttribute('data-mc-excluded',!canEndTurn);
      if(['invite a friend','invite viewers','chat','use the old design'].includes(text)||text==='sign in'&&!(engine&&location.pathname==='/login')||(!engine&&['end turn','undo'].includes(text))||label==='Report something')exclude(b);
      // The modular set row: hidden in the scripted demo; in engine modes shown once a villain has
      // preselected its set, or once a villain taking sets without a preselection (The Hood: seven) is chosen. Before a
      // villain its button would also read "Choose", like the villain's; a villain without sets (The Wrecking Crew)
      // keeps it hidden.
      const moduleRow=enText(b.closest('.build__row')?.querySelector('.build__label'))==='Modular sets';
      if(moduleRow){
        const villain=enText([...document.querySelectorAll('.build__row')].find(r=>enText(r.querySelector('.build__label'))==='Villain')?.querySelector('.build__picked'));
        const none=enText(b.closest('.build__row').querySelector('.build__picked'))==='None chosen';
        b.toggleAttribute('data-mc-excluded',!engine||none&&!(supported.moduleCounts?.[villain]>0));
      }
    });
    // The custom builder's Modes (Heroic, Escalation, Skirmish, Unseen sets, Team-Up swaps) and "More setup options"
    // (starting environments) are live variants the local engine does not play.
    document.querySelectorAll('.build__row').forEach(row=>{if(enText(row.querySelector(':scope > .build__label'))==='Modes')exclude(row);});
    document.querySelectorAll('details.build__more').forEach(exclude);
    // The pinned picker also lists schemes from later packs. Keep Blazor's option nodes
    // intact, and let the adapter validate the exact titles submitted by either launcher.
    if(engine&&supported.mainSchemeOptions){
      const options=supported.mainSchemeOptions[chosenVillain()];
      for(const field of document.querySelectorAll('.field,.setup-group')){
        const stage=/^Stage ([12]) main scheme$/i.exec(enText(field.querySelector('.t-label,.setup-label')))?.[1];
        const allowed=options?.['stage'+stage];
        if(!allowed)continue;
        for(const item of field.querySelectorAll('select option'))
          item.toggleAttribute('data-mc-excluded',item.value!=='random'&&!allowed.includes(item.value));
      }
      // A roll draws from the full frozen catalog. Discard out-of-pool rolls before
      // launch, so the displayed pair and modules always match the saved game.
      for(const panel of document.querySelectorAll('.rotate__body,.random-panel')){
        const name=enText(panel.querySelector('.rotate__name,.daily-name'));
        const pool=supported.mainSchemeOptions[name];
        if(!pool)continue;
        const modern=panel.matches('.rotate__body');
        const stages=modern?enText(panel.querySelector('.rotate__notes')).split(' → '):[...panel.querySelectorAll('.daily-tag.theme')].map(enText);
        const mods=modern?enText(panel.querySelector('.rotate__villain')).split(', '):[...panel.querySelectorAll('.daily-module')].map(enText);
        if(!pool.stage1.includes(stages[0])||!pool.stage2.includes(stages[1])||mods.some(m=>!supported.modulePools[name]?.includes(m)))
          [...panel.querySelectorAll(modern?'.rotate__acts button':'.btn-daily.ghost')].find(b=>enText(b)==='Re-roll')?.click();
      }
    }
    // The preserved difficulty controls already send Standard + Expert sets correctly.
    // The host lists the supported alternative editions of each difficulty set.
    document.querySelectorAll('.build__diff').forEach(group=>{
      const label=group.querySelector('span')?.textContent.trim(),expert=label==='Expert';
      group.toggleAttribute('data-mc-excluded',expert&&(!engine||!supported.difficulties?.includes('Expert')));
      group.querySelectorAll('button').forEach(button=>{const edition=button.textContent.trim();button.toggleAttribute('data-mc-excluded',edition!=='I'&&!(engine&&supported.editions?.includes(label+' '+edition)));});
    });
    // The villain and module catalogs are compiled into the client: keep only supported entries.
    const name=b=>(b.querySelector('.picker__name')??b).textContent.trim();
    document.querySelectorAll('[aria-label="Modular sets"] .picker__item').forEach(b=>b.toggleAttribute('data-mc-excluded',!moduleAllowed(name(b))));
    document.querySelectorAll('[aria-label="Modular sets"] .picker__toggle').forEach(exclude);
    document.querySelectorAll('.picker__items .picker__item').forEach(b=>{if(!b.closest('[aria-label="Modular sets"]'))b.toggleAttribute('data-mc-excluded',!supported.villains.includes(name(b)));});
    // Precon choices come from the host catalog already; hide any other hero entries the client lists.
    document.querySelectorAll('[aria-label="Choose a preconstructed deck"] button').forEach(b=>{const t=b.textContent.trim();if(t&&!['Close','Cancel'].includes(t)&&supported.heroes.every(h=>!t.startsWith(h)))exclude(b);});
  }
  // Local profiles (G1): a profile is a name with an optional password; there is no email. The
  // client's form keeps working: register ignores the hidden email, and sign-in sends the profile
  // name in its email field. Wording is replaced by local elements beside hidden originals, so
  // Blazor's own nodes are never edited.
  function localText(original,text){
    if(!original)return;
    let mine=original.nextElementSibling;
    if(!mine?.hasAttribute('data-mc-local')){mine=original.cloneNode(false);mine.removeAttribute('id');mine.setAttribute('data-mc-local','');mine.mcFor=original;original.after(mine);}
    if(mine.textContent!==text)mine.textContent=text;
    exclude(original);
  }
  function profilePages(){
    document.querySelectorAll('[data-mc-local]').forEach(m=>{if(!m.mcFor?.isConnected||m.previousElementSibling!==m.mcFor)m.remove();});
    if(location.pathname==='/profile/edit')profileEdit();
    if(location.pathname!=='/login')return;
    const field=id=>document.getElementById(id), label=id=>document.querySelector(`label[for="${id}"]`);
    const attr=(el,name,value)=>{if(!el)return;if(value===null){if(el.hasAttribute(name))el.removeAttribute(name);}else if(el.getAttribute(name)!==value)el.setAttribute(name,value);};
    const register=!!field('v2-username'),email=field('v2-email'),password=field('v2-password');
    const form=document.querySelector('.login2__form');if(!form)return;
    localText(form.querySelector('.page__eyebrow'),register?'New profile':'Profile');
    localText(form.querySelector('.page__title'),register?'Create a profile':'Sign in');
    localText(form.querySelector('.page__sub'),register
      ?'Pick a profile name. A password is optional: set one to keep other people on this computer out of your profile. Your in-progress games and imported decks move into the new profile.'
      :'Sign into a profile on this computer. Its games and imported decks follow it to any browser here.');
    document.querySelectorAll('.login2__aside').forEach(exclude);
    if(register){
      localText(label('v2-username'),'Profile name');
      if(email){attr(email,'required',null);exclude(email.closest('.field'));}
      attr(password,'required',null);attr(password,'placeholder','Optional · at least 6 characters');
      localText(form.querySelector('button[type=submit] span'),'Create profile');
    }else{
      localText(label('v2-email'),'Profile name');
      attr(email,'type','text');attr(email,'autocomplete','username');attr(email,'placeholder','Your profile name');
      attr(password,'required',null);attr(password,'minlength',null);attr(password,'placeholder','Only if the profile has one');
    }
  }
  // The profile page: a name, a bio and an optional password. Public handles, email reminders
  // and the design switch belong to the online service.
  function profileEdit(){
    const main=document.querySelector('main');if(!main)return;
    localText(main.querySelector('.page__eyebrow'),'Your profile');
    main.querySelectorAll('label.field').forEach(l=>{if(l.querySelector('.t-label')?.textContent.trim()==='Handle')exclude(l);});
    main.querySelectorAll('label.set__row').forEach(l=>{if(l.querySelector('.set__name')?.textContent.trim()==='Let anyone see this profile')exclude(l);});
    main.querySelectorAll('section.set__group').forEach(section=>{
      const title=section.querySelector('h3')?.textContent.trim();
      if(title==='Email reminders'||title==='Design')exclude(section);
      if(title==='Set a password'||title==='Change password')localText(section.querySelector(':scope > p'),title==='Set a password'
        ?'This profile has no password, so anyone on this computer can sign into it by its name. Set a password of at least 6 characters to protect it.'
        :'At least 6 characters. You stay signed in on this device.');
    });
  }
  // Offline deck import (C4): MarvelCDB's "Text file" (.txt) and "Octgn file" (.o8d) downloads.
  // The host stores a legal deck under a local deck ID, typed into the deck box; the client
  // validates and selects it like a pasted MarvelCDB ID (since I8, by itself after a short pause).
  function deckListFileImport(button){
    if(button.parentElement?.querySelector('.mc-deckfile'))return;
    const box=document.createElement('span');box.className='mc-deckfile';
    const file=document.createElement('input');file.type='file';file.accept='.txt,.o8d,.json,text/plain,application/xml';file.hidden=true;
    const pick=document.createElement('button');pick.type='button';pick.className='btn btn--quiet btn--sm';pick.textContent='Import deck file';
    pick.title='MarvelCDB deck page → Download → Text file or Octgn file';
    const status=document.createElement('span');status.className='mc-deckfile__status';status.setAttribute('role','status');
    pick.addEventListener('click',()=>file.click());
    file.addEventListener('change',async()=>{
      const chosen=file.files?.[0];file.value='';if(!chosen)return;
      status.className='mc-deckfile__status is-ok';status.textContent='Importing '+chosen.name+'…';
      try{
        if(chosen.size>256*1024)throw new Error('The deck file is too large.');
        const response=await fetch('/__local/decks/import?name='+encodeURIComponent(chosen.name),{method:'POST',headers:{'Content-Type':'text/plain'},body:await chosen.text()});
        const result=response.ok?await response.json():null;
        if(!result?.deckId)throw new Error(result?.validation?.error??'That file could not be imported.');
        location.reload();
      }catch(error){status.className='mc-deckfile__status';status.textContent=error.message;}
    });
    box.append(pick,file,status);button.after(box);
  }
  function deckFileImport(entry){
    if(entry.nextElementSibling?.classList.contains('mc-deckfile'))return;
    const box=document.createElement('div');box.className='mc-deckfile';
    const file=document.createElement('input');file.type='file';file.accept='.txt,.o8d,.json,text/plain,application/xml';file.hidden=true;
    const pick=document.createElement('button');pick.type='button';pick.className='btn btn--quiet btn--sm';pick.textContent='Import deck file';
    pick.title='MarvelCDB deck page → Download → Text file or Octgn file';
    const status=document.createElement('span');status.className='mc-deckfile__status';status.setAttribute('role','status');
    pick.addEventListener('click',()=>file.click());
    file.addEventListener('change',async()=>{
      const chosen=file.files?.[0];file.value='';if(!chosen)return;
      status.className='mc-deckfile__status is-ok';status.textContent='Importing '+chosen.name+'…';
      try{
        if(chosen.size>256*1024)throw new Error('The deck file is too large.');
        const response=await fetch('/__local/decks/import?name='+encodeURIComponent(chosen.name),{method:'POST',headers:{'Content-Type':'text/plain'},body:await chosen.text()});
        const result=response.ok?await response.json():null;
        if(!result?.deckId)throw new Error(result?.validation?.error??'That file could not be imported.');
        const input=entry.querySelector('input.field__input');
        const setter=Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set;setter.call(input,String(result.deckId));
        input.dispatchEvent(new Event('input',{bubbles:true}));
        status.textContent='Imported '+result.validation.deckName+' ('+result.validation.heroName+'). It is also under Your decks.';
      }catch(error){status.className='mc-deckfile__status';status.textContent=error.message;}
    });
    box.append(pick,file,status);entry.after(box);
  }
  // B1.6: Computer-controlled extra seats on the setup screen (seat 1 stays human) and in-game focus picker on SeatBar.
  const botFocuses=['Balanced','Threat','Villain','Minions','Protect'];
  window.__mcBotSeatConfig=window.__mcBotSeatConfig||{};
  let botCache={gameId:null,bots:[],loading:false};
  function botSetupControls(){
    const buildRows=[...document.querySelectorAll('.build__seat')];
    const v2Rows=[...document.querySelectorAll('.hand-seat:not(.is-friend)')];
    const legacyRows=[...document.querySelectorAll('.extra-seat')];
    const seen=new Set();
    const attach=(row,seat)=>{
      seen.add(seat);
      if(row.querySelector('.mc-bot-setup'))return;
      const cfg=window.__mcBotSeatConfig[seat]??{isBot:false,botFocus:'Balanced'};
      window.__mcBotSeatConfig[seat]=cfg;
      const wrap=document.createElement('span');wrap.className='mc-bot-setup';wrap.dataset.mcBotSeat=String(seat);
      const lbl=document.createElement('label');
      const cb=document.createElement('input');cb.type='checkbox';cb.checked=!!cfg.isBot;cb.setAttribute('aria-label',`Hero ${seat} Computer`);
      const txt=document.createElement('span');txt.textContent='Computer';
      lbl.append(cb,txt);
      const sel=document.createElement('select');sel.setAttribute('aria-label',`Hero ${seat} focus`);sel.disabled=!cb.checked;
      for(const f of botFocuses){const opt=document.createElement('option');opt.value=f;opt.textContent=f;if(f===cfg.botFocus)opt.selected=true;sel.append(opt);}
      cb.addEventListener('change',()=>{cfg.isBot=cb.checked;sel.disabled=!cb.checked;});
      sel.addEventListener('change',()=>{cfg.botFocus=sel.value;});
      wrap.append(lbl,sel);
      (row.querySelector('.hand-seat__acts')??row).append(wrap);
    };
    buildRows.forEach((row,idx)=>attach(row,idx+2));
    v2Rows.forEach((row,idx)=>attach(row,idx+2));
    for(const row of legacyRows){
      const label=row.querySelector('.extra-seat-label')?.textContent?.trim()??'';
      const m=/^Hero\s+([234])$/i.exec(label);
      if(m)attach(row,Number(m[1]));
    }
    if(buildRows.length>0||v2Rows.length>0||legacyRows.length>0){
      for(const k of Object.keys(window.__mcBotSeatConfig))if(!seen.has(Number(k)))delete window.__mcBotSeatConfig[k];
    }
  }
  function botBoardControls(){
    const match=location.pathname.match(/^\/game\/([a-f0-9-]+)$/);
    if(!match){botCache={gameId:null,bots:[],loading:false};return;}
    const gameId=match[1];
    if(botCache.gameId!==gameId&&!botCache.loading){
      botCache={gameId,bots:[],loading:true};
      fetch('/__local/game/'+gameId+'/bots').then(r=>r.ok?r.json():null).then(data=>{
        if(botCache.gameId!==gameId)return;
        botCache={gameId,bots:data?.bots??[],loading:false};
        botBoardControls();
      }).catch(()=>{if(botCache.gameId===gameId)botCache.loading=false;});
      return;
    }
    if(!botCache.bots.length)return;
    const seatNodes=[...document.querySelectorAll('.seatbar .seat, .seats .seat, [class*="seatbar"] [class*="seat"]')].filter(el=>el.querySelector('.seat__who,.seat__player-name'));
    const byBot=new Map(botCache.bots.map(b=>[b.seat,b]));
    seatNodes.forEach((node,idx)=>{
      const seatNum=idx+1;
      const bot=byBot.get(seatNum);
      if(!bot)return;
      const host=node.querySelector('.seat__who')??node;
      let sel=host.querySelector('.mc-bot-focus');
      if(!sel){
        sel=document.createElement('select');sel.className='mc-bot-focus';sel.dataset.mcBotFocusSeat=String(bot.seat);
        sel.setAttribute('aria-label',`Seat ${bot.seat} computer focus`);
        for(const f of botFocuses){const opt=document.createElement('option');opt.value=f;opt.textContent=f;sel.append(opt);}
        sel.addEventListener('click',e=>e.stopPropagation());
        sel.addEventListener('pointerdown',e=>e.stopPropagation());
        sel.addEventListener('change',async e=>{
          e.stopPropagation();
          const chosen=sel.value;
          sel.disabled=true;
          try{
            const r=await fetch('/__local/game/'+gameId+'/bot-focus',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({seat:bot.seat,focus:chosen})});
            if(r.ok){const updated=await r.json();botCache={gameId,bots:updated?.bots??botCache.bots,loading:false};}
          }finally{sel.disabled=false;}
        });
        host.append(sel);
      }
      if(document.activeElement!==sel&&sel.value!==bot.focus)sel.value=bot.focus;
    });
  }
  new MutationObserver(update).observe(document.documentElement,{childList:true,subtree:true});
  const optionalModule=name=>supported.optionalModules?.includes(name);
  const moduleAllowed=name=>optionalModule(name)||(supported.modulePools?.[chosenVillain()]??supported.moduleNames).includes(name);
  const requiredModules=villain=>(supported.moduleCounts?.[villain]??1)+
    (supported.extraModulePerSeat?.includes(villain)?document.querySelectorAll('.build__seat').length:0);
  // With one, picking another replaces the current one; with several (Crossbones: three), picking
  // beyond the count is blocked with a note. The client preselects the recommended sets.
  const chosenVillain=()=>[...document.querySelectorAll('.build__row')].find(r=>r.querySelector('.build__label')?.textContent.trim()==='Villain')?.querySelector('.build__picked')?.textContent.trim();
  // Resolve the builder's random option within the offered set before Blazor binds it.
  document.addEventListener('change',event=>{
    const select=event.target;
    if(!engine||select.value!=='random'||!select.matches?.('select'))return;
    const field=select.closest('.field,.setup-group');
    const stage=/^Stage ([12]) main scheme$/i.exec(field?.querySelector('.t-label,.setup-label')?.textContent.trim())?.[1];
    const allowed=supported.mainSchemeOptions?.[chosenVillain()]?.['stage'+stage];
    if(allowed?.length)select.value=allowed[Math.floor(Math.random()*allowed.length)];
  },true);
  document.addEventListener('click',event=>{
    const item=event.target.closest?.('[aria-label="Modular sets"] .picker__item');
    if(!engine||!item||item.classList.contains('is-picked'))return;
    const sheet=item.closest('[aria-label="Modular sets"]'),villain=chosenVillain(),count=requiredModules(villain);
    const optional=b=>optionalModule((b.querySelector('.picker__name')??b).textContent.trim());
    if(optional(item))return;
    // Sets the client always adds (the Infinity Gauntlet for Thanos and Loki) are locked and do not count.
    const picked=[...sheet.querySelectorAll('.picker__item.is-picked:not([disabled])')].filter(b=>!optional(b));
    if(count<=1){picked.forEach(other=>other.click());return;}
    if(picked.length<count)return;
    event.preventDefault();event.stopPropagation();
    let note=sheet.querySelector('.mc-module-note');
    if(!note){note=document.createElement('p');note.className='mc-module-note';note.setAttribute('role','status');note.style.cssText='margin:8px 0;font:13px/1.4 system-ui;color:#e1b85c';sheet.prepend(note);}
    note.textContent=`${villain} uses exactly ${count} modular sets. Unpick one before choosing another.`;
  },true);
  // The card preview (Peek) is cleared only by its source element's mouseleave. When a prompt
  // closes under the pointer, that element is removed without a mouseleave and the preview stays
  // until another card is hovered. Clear it through another preview source's own handler.
  // Sources are option buttons ([data-peek]) and cards (.card__art, as in card choices). The next
  // choice can reuse the clicked card's element for another card, so a changed label counts too.
  const peekable='[data-peek],.card__art';let peekSource=null,peekLabel=null;
  document.addEventListener('pointerover',event=>{peekSource=event.target.closest?.(peekable)??null;peekLabel=peekSource?.getAttribute('aria-label')??null;},true);
  new MutationObserver(()=>{
    if(!peekSource||peekSource.isConnected&&peekSource.getAttribute('aria-label')===peekLabel)return;
    const stale=peekSource;peekSource=null;
    if(document.querySelector('.peek--hover'))(stale.isConnected?stale:document.querySelector(peekable))?.dispatchEvent(new MouseEvent('mouseleave'));
  }).observe(document.documentElement,{childList:true,subtree:true,attributes:true,attributeFilter:['aria-label']});
  document.addEventListener('DOMContentLoaded',update);update();
  async function progress(){
    const match=location.pathname.match(/^\/game\/([a-f0-9-]+)$/);
    if(!match)return;
    try{
      const response=await fetch('/__local/'+(engine?'engine':'demo')+'/'+match[1]);if(!response.ok){step.textContent='Unable to read the saved game. Reload to reconnect.';return;}
      const value=await response.json();lastStage=value.stage;
      canEndTurn=value.canEndTurn===true;step.textContent=(engine&&value.saved?'Saved locally · ':'')+value.instruction;update();fitGuide();
    }catch{step.textContent='Disconnected. Your last accepted action is saved; reload after the host restarts.';}
  }
  setInterval(progress,500);
})();
