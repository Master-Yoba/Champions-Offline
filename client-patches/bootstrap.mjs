// Applied in memory; vendor files remain byte-for-byte unchanged.
export function patchIndex(source) {
  let html = source.replace(/<script\b[^>]*>[\s\S]*?<\/script>/gi, block => {
    if (/googletagmanager|gtag\(|var kofi =|kofiWidgetOverlay/.test(block)) return '';
    if (/src="js\/(?:account-settings|pwa|card-language)\.js"/.test(block)) return '';
    return block;
  });
  // Set classic before the first-visit script chooses Arena.
  html = html.replace('brandNew ? "on" : "off"', '"off"');
  html = html.replace('</head>', '<script src="/local-bootstrap.js"></script></head>');
  return html;
}

export function bootstrap(assets = []) { return `
// Local M1 bootstrap: no service worker, account, or online engine fallback.
window.updateKofiVisibility = function () {};
// Keep browser preferences local, including when a local profile signs in.
window.mcAccountSettings = { start: () => null, stop() {} };
// The hosted tutorial and first-turn walkthrough do not apply to local setups.
try {
  localStorage.setItem("mc-first-game", "done");
  localStorage.setItem("mc.firstTurnGuide", "done");
  if (localStorage.getItem("mc-arena") !== "on") localStorage.setItem("mc-arena", "off");
} catch {}
// Rewrite only the exact, pinned image URLs from the manifest before load.
const localImages = new Map(${JSON.stringify(assets.map(x => [x.sourceUrl, x.localUrl]))});
function localImage(value) { return localImages.get(value) || value; }
const originalAttribute = Element.prototype.setAttribute;
Element.prototype.setAttribute = function (name, value) {
  return originalAttribute.call(this, name, this instanceof HTMLImageElement && name.toLowerCase() === 'src' ? localImage(value) : value);
};
const imageSource = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'src');
Object.defineProperty(HTMLImageElement.prototype, 'src', { ...imageSource, set(value) { imageSource.set.call(this, localImage(value)); } });
if ('serviceWorker' in navigator) {
  navigator.serviceWorker.getRegistrations().then(rs => Promise.all(rs.map(r => r.unregister())));
}
// The client's sound manager creates a new AudioContext on every initialize (page load, sound
// service, game board) and never closes or suspends them. A running context streams silence to
// the sound device and keeps it awake, which can be heard as constant quiet static. Share one
// context, resume it when a sound starts and suspend it once every scheduled sound has ended.
(() => {
  const Real = window.AudioContext || window.webkitAudioContext;
  if (!Real) return;
  let shared = null, playing = 0, idle = null;
  const status = window.__mcAudio = { created: 0, requested: 0, get state() { return shared ? shared.state : 'none'; } };
  const suspendSoon = () => {
    clearTimeout(idle);
    idle = setTimeout(() => { if (shared && playing === 0 && shared.state === 'running') shared.suspend().catch(() => {}); }, 1500);
  };
  function LocalAudioContext() {
    status.requested++;
    if (!shared) { shared = new Real(); status.created++; suspendSoon(); }
    return shared;
  }
  LocalAudioContext.prototype = Real.prototype;
  window.AudioContext = LocalAudioContext;
  if (window.webkitAudioContext) window.webkitAudioContext = LocalAudioContext;
  const start = AudioScheduledSourceNode.prototype.start;
  AudioScheduledSourceNode.prototype.start = function (...args) {
    if (this.context === shared) {
      playing++; clearTimeout(idle);
      this.addEventListener('ended', () => { playing = Math.max(0, playing - 1); if (playing === 0) suspendSoon(); }, { once: true });
      if (shared.state === 'suspended') shared.resume().catch(() => {});
    }
    return start.apply(this, args);
  };
})();
`; }
