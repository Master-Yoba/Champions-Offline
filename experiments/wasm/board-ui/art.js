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
      const url = requests.get(image);
      if (url) display(image, url);
    }
  }

  // Resolve card aliases before the client initiates a request. Keep the original
  // image element and its event handlers when a verified cached image is available.
  const source = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'src');
  const attribute = Element.prototype.setAttribute;
  const requests = new WeakMap();
  async function display(image, url) {
    requests.set(image, url);
    const card = (await index).get(url);
    if (!card || requests.get(image) !== url) return;
    const saved = await (await cache)?.match(key(card));
    const blob = saved && await saved.blob();
    if (requests.get(image) !== url) return;
    if (!blob) {
      if ((await manifest).bundled) source.set.call(image, card.localUrl);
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
  function cardImage(image, value) {
    const url = new URL(value, location.href);
    // mcUpright swaps portrait scans for a rotated data: URL on load. That happens
    // while display() is still resolving (the placeholder itself is portrait), so a
    // data: assignment is part of the resolution, not a new card request: let it
    // through without cancelling the pending lookup, or the image keeps the placeholder.
    if (url.protocol === 'data:') return false;
    requests.delete(image);
    if (url.origin !== location.origin || !/^\/images\/cards\/[^/]+\.(jpg|webp)$/i.test(url.pathname)) return false;
    source.set.call(image, '/card-back.svg');
    display(image, url.pathname.toLowerCase().replace(/\.webp$/, '.jpg'));
    return true;
  }
  Object.defineProperty(HTMLImageElement.prototype, 'src', { ...source, set(value) {
    if (!cardImage(this, value)) source.set.call(this, value);
  } });
  Element.prototype.setAttribute = function(name, value) {
    if (this instanceof HTMLImageElement && name.toLowerCase() === 'src' && cardImage(this, value)) return;
    return attribute.call(this, name, value);
  };
  document.addEventListener('DOMContentLoaded', () => {
    const panel = document.querySelector('#art-panel');
    panel.innerHTML = `<label>Install or repair card art<input type="file" accept=".zip" id="card-zip"></label>
      <button>Verify images</button> <a style="color:#9edbff" target="_blank" rel="noopener"
      href="https://github.com/Master-Yoba/Champions-Offline/releases/tag/assets-v1">Get ZIP</a>`;
    const input = panel.querySelector('input'), check = panel.querySelector('button');
    async function run(file) {
      const status = panel.parentNode.querySelector('output');
      input.disabled = check.disabled = true;
      try { await install(file, status); }
      catch (error) { status.value = 'Card art check failed. ' + (error.name === 'QuotaExceededError'
        ? 'Free storage and reselect the ZIP to resume.' : error.message); }
      finally { input.value = ''; input.disabled = check.disabled = false; }
    }
    input.onchange = () => input.files.length && run(input.files[0]);
    check.onclick = () => run();
  });
})();
