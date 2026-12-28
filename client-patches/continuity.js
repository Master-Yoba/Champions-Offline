// Local revision guard for the frozen client's bodyless commands, and an Undo button for while a
// choice is open: the frozen client hides its own Undo during prompts (hand picks, staged panels),
// though the server accepts undo there. No rule decisions here.
(() => {
  const revisions=new Map();
  let latest=null;
  const remember=state=>{if(state?.gameId&&Number.isInteger(state.localRevision)){revisions.set(state.gameId,Math.max(revisions.get(state.gameId)??-1,state.localRevision));if(state.localRevision>=(latest?.gameId===state.gameId?latest.localRevision:-1))latest=state;}};
  const originalFetch=window.fetch;
  window.fetch=async function(input,init){
    const url=new URL(input instanceof Request?input.url:input,location.href);
    const match=url.pathname.match(/^\/api\/game\/([a-f0-9-]+)\//);
    const method=init?.method??(input instanceof Request?input.method:'GET');
    // B1.6: attach Computer seat flags and starting focus onto multi-handed game creation requests
    // (both /api/game/local players[] and /api/challenge/play-preset extraSeats[]).
    // Blazor WASM HttpClient sends JSON bodies as Uint8Array/ArrayBuffer, not just strings.
    if(url.origin===location.origin&&(url.pathname==='/api/game/local'||url.pathname==='/api/challenge/play-preset')&&method.toUpperCase()==='POST'&&init?.body&&window.__mcBotSeatConfig){
      try{
        const raw=typeof init.body==='string'?init.body:(init.body instanceof ArrayBuffer||ArrayBuffer.isView(init.body))?new TextDecoder().decode(init.body):null;
        if(raw){
          const payload=JSON.parse(raw);
          let changed=false;
          if(Array.isArray(payload?.players)){
            for(let i=1;i<payload.players.length;i++){
              const cfg=window.__mcBotSeatConfig[i+1];
              if(cfg?.isBot){payload.players[i].isBot=true;payload.players[i].botFocus=cfg.botFocus||'Balanced';changed=true;}
            }
          }else if(Array.isArray(payload?.extraSeats)){
            for(let i=0;i<payload.extraSeats.length;i++){
              const cfg=window.__mcBotSeatConfig[i+2];
              if(cfg?.isBot){payload.extraSeats[i].isBot=true;payload.extraSeats[i].botFocus=cfg.botFocus||'Balanced';changed=true;}
            }
          }
          if(changed)init={...init,body:JSON.stringify(payload)};
        }
      }catch{/* Leave non-JSON bodies untouched. */}
    }
    if(url.origin===location.origin&&match&&method.toUpperCase()==='POST'&&revisions.has(match[1])){
      const headers=new Headers(init?.headers??(input instanceof Request?input.headers:undefined));headers.set('X-Local-Revision',String(revisions.get(match[1])));init={...init,headers};
    }
    const response=await originalFetch.call(this,input,init);
    if(url.origin===location.origin&&match&&response.ok&&response.headers.get('content-type')?.includes('application/json')){
      try{remember(await response.clone().json());}catch{/* Non-state replies do not alter the guard. */}
    }
    return response;
  };
  const Socket=window.WebSocket;
  window.WebSocket=new Proxy(Socket,{construct(target,args){const socket=new target(...args);socket.addEventListener('message',event=>{
    if(typeof event.data!=='string')return;
    for(const part of event.data.split('\x1e').filter(Boolean)){try{const message=JSON.parse(part);if(message.target==='StateUpdated')remember(message.arguments?.[0]);}catch{/* SignalR handles its own protocol errors. */}}
  });return socket;}});
  // Shown only when the server allows undo and no usable native Undo button is on screen.
  const undoButtons=()=>[...document.querySelectorAll('button')].filter(b=>b.id!=='mc-local-undo'&&b.textContent.trim()==='Undo'&&b.offsetParent!==null);
  const nativeUndo=()=>undoButtons().some(b=>!b.disabled&&!b.closest('.is-inert'));
  let button=null;
  const update=()=>{
    const onGame=latest&&location.pathname.endsWith('/'+latest.gameId);
    const show=onGame&&latest.canUndo&&!document.querySelector('.beats-catch')&&!nativeUndo();
    if(show&&!button){
      button=document.createElement('button');button.id='mc-local-undo';button.type='button';button.textContent='Undo';
      // Above prompts and sheets, below the card preview (--z-zoom), which it must not cover.
      button.style.cssText='position:fixed;box-sizing:border-box;z-index:calc(var(--z-zoom,90) - 1);padding:8px 14px;border-radius:8px;border:1px solid rgba(255,255,255,.35);background:rgba(20,24,33,.92);color:#fff;font:600 14px system-ui,sans-serif;cursor:pointer;box-shadow:0 2px 10px rgba(0,0,0,.4)';
      button.addEventListener('click',async()=>{if(!latest)return;button.disabled=true;try{const r=await window.fetch('/api/game/'+latest.gameId+'/undo',{method:'POST'});if(r.ok)remember(await r.json());}finally{if(button)button.disabled=false;update();}});
      document.body.appendChild(button);
    }
    if(button){
      if(!show){button.remove();button=null;return;}
      button.title=latest.undoDescription?'Undo: '+latest.undoDescription:'Undo';
      // Over the client's own (disabled) Undo when it is on screen, else the bottom-right corner.
      const covered=undoButtons().find(b=>b.disabled||b.closest('.is-inert'))??undoButtons()[0];const r=covered?.getBoundingClientRect();
      Object.assign(button.style,r&&r.width>0?{left:r.left+'px',top:r.top+'px',width:r.width+'px',height:r.height+'px',right:'',bottom:''}:{left:'',top:'',width:'',height:'',right:'16px',bottom:'16px'});
    }
  };
  setInterval(update,400);
  // "Spend X" payments (Lightning Strike): the client's tally counts only resources, so show X
  // beside it as they are picked. X counts the named symbol (or wild) beyond the cost.
  const style=document.createElement('style');style.textContent='.hand__tally[data-local-x]::after{content:" · X = " attr(data-local-x)}';
  (document.head??document.documentElement).appendChild(style);
  const showX=()=>{
    // The hand and the table panel both render a payment tally.
    const tallies=document.querySelectorAll('.hand__tally');if(!tallies.length)return;
    const symbol=latest?.pendingCardPayment?.localSpendX?.toLowerCase();const paid=tallies[0].textContent.match(/^(\d+) of (\d+) paid/);
    if(!symbol||!paid){for(const tally of tallies)if(tally.hasAttribute('data-local-x'))tally.removeAttribute('data-local-x');return;}
    let counted=0;
    for(const card of document.querySelectorAll('.hand .card-obj--target')){
      // Hand cards show their symbol as an icon; spendable sources name it ("God of Thunder, 1 energy").
      const kind=card.querySelector('[aria-label$=" resource"]')?.getAttribute('aria-label').split(' ')[0]??card.getAttribute('aria-label')?.match(/, \d+ (\w+)/)?.[1];
      if(kind===symbol||kind==='wild')counted+=Number(card.querySelector('.hand__worth')?.textContent)||0;
    }
    const x=String(Math.max(0,Math.min(counted,Number(paid[1])-Number(paid[2]))));
    for(const tally of tallies)if(tally.dataset.localX!==x)tally.dataset.localX=x;
  };
  new MutationObserver(showX).observe(document.documentElement,{childList:true,subtree:true,characterData:true,attributes:true,attributeFilter:['class','aria-label']});
  // Paid abilities that accept one resource symbol (Jarnbjorn: physical). The client's interrupt
  // payment counts any resource and the server then refuses the payment, which looks like nothing
  // happened, so resources of another symbol are dimmed and cannot be picked. Cards are matched to
  // the hand by their art; resource abilities name their symbol ("God of Thunder, 1 energy").
  style.textContent+='[data-local-blocked]{opacity:.35;filter:grayscale(1);cursor:not-allowed}[data-local-required]::after{content:" Only " attr(data-local-required) " (or wild) resources count here."}';
  const blockWrongResources=()=>{
    const group=[...document.querySelectorAll(':is(.tpanel,[role=dialog]) .caption')].find(g=>/^Pay \d+ to use this/.test(g.querySelector('.caption__text')?.textContent??''));
    const source=group?.querySelector('.caption__from')?.textContent.trim();
    const option=source&&(latest?.pendingDecision?.interruptOptions??[]).find(o=>o.localRequired&&o.sourceCardName===source);
    const dialog=option?group.closest(':is(.tpanel,[role=dialog])'):null;
    const payment=latest?.pendingCardPayment;
    const hand=Object.values(latest?.players??{})[0]?.hand??[];
    const pool=payment?document.querySelector('.hand'):null;
    for(const stale of document.querySelectorAll('[data-local-blocked],[data-local-required]'))if(!dialog?.contains(stale)&&!pool?.contains(stale)){stale.removeAttribute('data-local-blocked');stale.removeAttribute('data-local-required');}
    if(pool)for(const card of pool.querySelectorAll('.card-obj[role=button]')){
      const art=card.querySelector('img')?.getAttribute('src');
      const required=payment.localRequired?.toLowerCase();
      const generated=card.getAttribute('aria-label')?.match(/, \d+ (\w+)/)?.[1];
      const blocked=hand.some(c=>c.imageUrl===art&&c.localUnspendable)||!!(required&&generated&&generated!==required&&generated!=='wild');
      if(blocked!==card.hasAttribute('data-local-blocked'))card.toggleAttribute('data-local-blocked',blocked);
    }
    if(!dialog)return;
    const required=option.localRequired.toLowerCase();const note=group.querySelector('.caption__hint');
    if(note&&note.dataset.localRequired!==required)note.dataset.localRequired=required;
    for(const card of dialog.querySelectorAll('.card-obj[role=button]')){
      const art=card.querySelector('img')?.getAttribute('src');const printed=hand.find(c=>c.imageUrl===art)?.resources?.map(r=>r.symbol.toLowerCase());
      const generated=card.getAttribute('aria-label')?.match(/, \d+ (\w+)/)?.[1];const symbols=printed??(generated?[generated]:null);
      if(!symbols)continue;
      const blocked=hand.some(c=>c.imageUrl===art&&c.localUnspendable)||!symbols.includes(required)&&!symbols.includes('wild');
      if(blocked!==card.hasAttribute('data-local-blocked'))card.toggleAttribute('data-local-blocked',blocked);
    }
  };
  document.addEventListener('click',event=>{if(event.target.closest?.('[data-local-blocked]')){event.stopImmediatePropagation();event.preventDefault();}},true);
  new MutationObserver(blockWrongResources).observe(document.documentElement,{childList:true,subtree:true,characterData:true,attributes:true,attributeFilter:['class','aria-label']});
})();
