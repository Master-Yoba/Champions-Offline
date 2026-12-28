(() => {
  const manifest = fetch('/art.json').then(response => response.json());
  const cache = window.caches?.open('champions-art-v1').catch(() => null);
  const key = card => '/art-by-hash/' + card.sha256;
  const index = manifest.then(({ cards }) => new Map(cards.map(card => [card.localUrl, card])));
  const digest = async bytes => Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256', bytes)),
    byte => byte.toString(16).padStart(2, '0')).join('');

  // The release packager writes uncompressed ZIP entries without data descriptors.
  // Read only headers and one requested image at a time, even on a phone.
  async function entries(file) {
    const files = new Map();
    for (let offset = 0; offset < file.size;) {
      const header = new DataView(await file.slice(offset, offset + 30).arrayBuffer());
      const signature = header.getUint32(0, true);
      if (signature === 0x02014b50) return files;
      if (signature !== 0x04034b50 || header.getUint16(6, true) & 9 || header.getUint16(8, true))
        throw new Error('Select the original uncompressed card-assets ZIP.');
      const size = header.getUint32(18, true);
      const length = header.getUint16(26, true);
      const name = await file.slice(offset + 30, offset + 30 + length).text();
      offset += 30 + length + header.getUint16(28, true);
      files.set(name, { offset, size });
      offset += size;
      if (files.size > 20000) throw new Error('Unexpected archive size.');
    }
    throw new Error('Incomplete archive.');
  }

  async function install(file, status) {
    const { cards, bundled } = await manifest;
    const store = await cache;
    status.value = file ? 'Reading archive…' : 'Checking images…';
    if (!store) throw new Error('Card storage needs HTTPS or localhost and available browser storage.');
    const files = file && await entries(file);
    const space = await navigator.storage?.estimate?.();
    let remaining = space ? space.quota - space.usage : Infinity;
    let valid = 0;
    for (const card of cards) {
      const id = key(card);
      const saved = await store.match(id);
      const response = saved || (bundled && await fetch(card.localUrl, { cache: 'no-store' }));
      if (response && response.ok && await digest(await response.arrayBuffer()) === card.sha256) {
        valid++;
      } else {
        if (saved) await store.delete(id);
        const item = files?.get(card.path);
        if (item && item.size === card.bytes) {
          const image = file.slice(item.offset, item.offset + item.size, card.contentType);
          if (await digest(await image.arrayBuffer()) === card.sha256) {
            if (remaining < image.size + 32 * 1024 * 1024)
              throw new Error('Free storage for art and saves, then reselect the ZIP to resume.');
            remaining -= image.size;
            await store.put(id, new Response(image));
            valid++;
          }
        }
      }
      if (valid % 25 === 0) status.value = valid + ' of ' + cards.length + ' verified';
    }
    status.value = valid + ' of ' + cards.length + ' verified. ' +
      (valid === cards.length ? 'Ready for offline play.' : 'Select the original ZIP to repair missing images.');
    if (file) await navigator.storage?.persist?.();
    for (const image of document.images) {
      const req = requests.get(image);
      if (req) display(image, req.url, req.lang, req.code);
    }
    document.querySelectorAll('[data-mc-art-bg]').forEach(el => displayBackground(el, el.dataset.mcArtBg));
  }

  // Localized card art lives in a separate per-language Cache Storage bucket (partial packs allowed).
  const localizedCaches = new Map();
  const localizedCache = lang => {
    if (!localizedCaches.has(lang)) {
      localizedCaches.set(lang, window.caches?.open('champions-art-' + lang + '-v1').catch(() => null));
    }
    return localizedCaches.get(lang);
  };
  const localizedKey = code => '/art-by-code/' + code;

  async function installLocalized(file, lang, status) {
    const store = await localizedCache(lang);
    if (!store) throw new Error('Card storage needs HTTPS or localhost and available browser storage.');
    status.value = `Reading ${lang.toUpperCase()} art archive…`;
    const files = await entries(file);
    let savedCount = 0;
    const cardNameRe = /(?:^|\/)(\d{5}[a-z]?)\.(jpg|jpeg|webp|png)$/i;
    for (const [name, item] of files) {
      const m = cardNameRe.exec(name);
      if (!m) continue;
      const code = m[1].toLowerCase();
      const ext = m[2].toLowerCase();
      const mime = ext === 'png' ? 'image/png' : ext === 'webp' ? 'image/webp' : 'image/jpeg';
      const image = file.slice(item.offset, item.offset + item.size, mime);
      await store.put(localizedKey(code), new Response(image, { headers: { 'Content-Type': mime } }));
      savedCount++;
      if (savedCount % 25 === 0) status.value = `Installed ${savedCount} ${lang.toUpperCase()} card images…`;
    }
    status.value = savedCount > 0
      ? `Installed ${savedCount} ${lang.toUpperCase()} card images. Missing cards fall back to English.`
      : `No card images found in archive (expected <code>.jpg).`;
    await navigator.storage?.persist?.();
    for (const image of document.images) {
      const req = requests.get(image);
      if (req) display(image, req.url, req.lang, req.code);
    }
    document.querySelectorAll('[data-mc-art-bg]').forEach(el => displayBackground(el, el.dataset.mcArtBg));
  }

  // Resolve card aliases before the client initiates a request. Keep the original
  // image element and its event handlers when a verified cached image is available.
  const source = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'src');
  const attribute = Element.prototype.setAttribute;
  const requests = new WeakMap();
  const bgUrls = new WeakMap();
  const BG_CARD_RE = /background-image\s*:\s*url\(\s*['"]?(\/images\/cards\/[^'")\s]+)['"]?\s*\)/i;

  function parseCardPath(pathname) {
    const locMatch = /^\/images\/cards\/([a-z]{2}(?:-[a-z]{2})?)\/([^/]+)\.(jpg|jpeg|webp|png)$/i.exec(pathname);
    if (locMatch && locMatch[1].toLowerCase() !== 'alt' && locMatch[1].toLowerCase() !== 'en') {
      const lang = locMatch[1].toLowerCase();
      const code = locMatch[2].toLowerCase();
      return { url: `/images/cards/${code}.jpg`, lang, code };
    }
    const baseMatch = /^\/images\/cards\/([^/]+)\.(jpg|webp|jpeg|png)$/i.exec(pathname);
    if (baseMatch) {
      const code = baseMatch[1].toLowerCase();
      return { url: `/images/cards/${code}.jpg`, lang: null, code };
    }
    return null;
  }

  async function resolveBlob(url, lang, code) {
    let blob = null;
    if (lang && code) {
      const locSaved = await (await localizedCache(lang))?.match(localizedKey(code));
      blob = locSaved && await locSaved.blob();
    }
    const card = (await index).get(url);
    if (!blob && card) {
      const saved = await (await cache)?.match(key(card));
      blob = saved && await saved.blob();
    }
    return { blob, card };
  }

  async function display(image, url, lang, code) {
    const req = { url, lang, code };
    requests.set(image, req);
    const { blob, card } = await resolveBlob(url, lang, code);
    if (requests.get(image) !== req) return;
    if (!blob) {
      if (card && (await manifest).bundled) source.set.call(image, card.localUrl);
      return;
    }
    const objectUrl = URL.createObjectURL(blob);
    const release = () => {
      URL.revokeObjectURL(objectUrl);
      image.removeEventListener('load', release);
      image.removeEventListener('error', release);
    };
    image.addEventListener('load', release);
    image.addEventListener('error', release);
    source.set.call(image, objectUrl);
  }

  async function displayBackground(el, rawPath) {
    const parsed = parseCardPath(rawPath);
    if (!parsed) return;
    const req = { ...parsed, rawPath };
    requests.set(el, req);
    el.dataset.mcArtBg = rawPath;
    const { blob, card } = await resolveBlob(parsed.url, parsed.lang, parsed.code);
    if (requests.get(el) !== req) return;
    const prev = bgUrls.get(el);
    if (prev) { URL.revokeObjectURL(prev); bgUrls.delete(el); }
    if (!blob) {
      if (card && (await manifest).bundled) el.style.backgroundImage = `url("${card.localUrl}")`;
      return;
    }
    const objectUrl = URL.createObjectURL(blob);
    bgUrls.set(el, objectUrl);
    el.style.backgroundImage = `url("${objectUrl}")`;
  }

  function cardImage(image, value) {
    const url = new URL(value, location.href);
    // mcUpright swaps portrait scans for a rotated data: URL on load. That happens
    // while display() is still resolving (the placeholder itself is portrait), so a
    // data: assignment is part of the resolution, not a new card request: let it
    // through without cancelling the pending lookup, or the image keeps the placeholder.
    if (url.protocol === 'data:') return false;
    requests.delete(image);
    if (url.origin !== location.origin) return false;
    const parsed = parseCardPath(url.pathname);
    if (!parsed) return false;
    if (parsed.code) {
      attribute.call(image, 'data-mc-card-code', parsed.code);
      if (!parsed.lang) attribute.call(image, 'data-mc-en', parsed.url);
    }
    const activeCardLang = !parsed.lang && window.mcI18n?.getCardLang?.();
    const effectiveLang = parsed.lang || (activeCardLang && activeCardLang !== 'en' ? activeCardLang : null);
    source.set.call(image, '/card-back.svg');
    display(image, parsed.url, effectiveLang, parsed.code);
    return true;
  }

  function cardStyle(el, value) {
    if (typeof value !== 'string') return false;
    const match = BG_CARD_RE.exec(value);
    if (!match) return false;
    const rawPath = match[1];
    const parsed = parseCardPath(rawPath);
    if (!parsed) return false;
    if (parsed.code) attribute.call(el, 'data-mc-card-code', parsed.code);
    const stripped = value.replace(BG_CARD_RE, 'background-image: none');
    attribute.call(el, 'style', stripped);
    displayBackground(el, rawPath);
    return true;
  }

  Object.defineProperty(HTMLImageElement.prototype, 'src', { ...source, set(value) {
    if (!cardImage(this, value)) source.set.call(this, value);
  } });
  Element.prototype.setAttribute = function(name, value) {
    const lower = name.toLowerCase();
    if (this instanceof HTMLImageElement && lower === 'src' && cardImage(this, value)) return;
    if (lower === 'style' && cardStyle(this, value)) return;
    return attribute.call(this, name, value);
  };
  document.addEventListener('DOMContentLoaded', () => {
    const panel = document.querySelector('#art-panel');
    panel.innerHTML = `<label>Install or repair card art<input type="file" accept=".zip" id="card-zip"></label>
      <label>Localized art ZIP (RU)<input type="file" accept=".zip" id="card-zip-ru"></label>
      <button>Verify images</button> <a style="color:#9edbff" target="_blank" rel="noopener"
      href="https://github.com/Master-Yoba/Champions-Offline/releases/tag/assets-v2">Get ZIP</a>`;
    const input = panel.querySelector('#card-zip'), ruInput = panel.querySelector('#card-zip-ru'), check = panel.querySelector('button');
    async function run(file, lang) {
      const status = panel.parentNode.querySelector('output');
      input.disabled = ruInput.disabled = check.disabled = true;
      try {
        if (lang) await installLocalized(file, lang, status);
        else await install(file, status);
      }
      catch (error) { status.value = 'Card art check failed. ' + (error.name === 'QuotaExceededError'
        ? 'Free storage and reselect the ZIP to resume.' : error.message); }
      finally { input.value = ''; ruInput.value = ''; input.disabled = ruInput.disabled = check.disabled = false; }
    }
    input.onchange = () => input.files.length && run(input.files[0]);
    ruInput.onchange = () => ruInput.files.length && run(ruInput.files[0], 'ru');
    check.onclick = () => run();
  });
})();
