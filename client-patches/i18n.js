// Offline-first localization runtime (I18N.1).
// Replaces upstream js/card-language.js (which pointed at an external S3 server)
// with a local /i18n/<lang>/*.json loader and safe sibling Settings UI controls.
(() => {
  if (window.__mcI18nLoaded) return;
  window.__mcI18nLoaded = true;

  const UI_KEY = 'mc-ui-lang';
  const CARD_KEY = 'mc-card-lang';
  const FALLBACK_LANGS = [
    { code: 'en', name: 'English', nativeName: 'English', bundled: true },
    {
      code: 'ru',
      name: 'Russian',
      nativeName: 'Русский',
      bundled: true,
      files: {
        glossary: '/i18n/ru/glossary.json',
        ui: '/i18n/ru/ui.json',
        catalog: '/i18n/ru/catalog.json',
        cards: '/i18n/ru/cards.json'
      }
    }
  ];

  const readStore = (key, fallback) => {
    try { return localStorage.getItem(key) || fallback; } catch { return fallback; }
  };
  const writeStore = (key, value) => {
    try { localStorage.setItem(key, value); } catch {}
  };

  let languages = FALLBACK_LANGS.slice();
  const validCodes = () => new Set(languages.map(l => l.code));
  const normalize = code => (code && validCodes().has(code) ? code : 'en');

  let uiLang = normalize(readStore(UI_KEY, 'en'));
  let cardLang = normalize(readStore(CARD_KEY, uiLang));
  const bundles = new Map();
  const loading = new Map();
  const listeners = new Set();

  function applyDocumentLang() {
    try {
      document.documentElement.lang = uiLang;
      document.documentElement.dataset.mcUiLang = uiLang;
      document.documentElement.dataset.mcCardLang = cardLang;
    } catch {}
  }

  async function fetchJson(url) {
    try {
      const res = await fetch(url, { cache: 'no-cache' });
      if (!res.ok) return null;
      return await res.json();
    } catch {
      return null;
    }
  }

  async function loadManifest() {
    const manifest = await fetchJson('/i18n/languages.json');
    if (manifest && Array.isArray(manifest.languages) && manifest.languages.length > 0) {
      languages = manifest.languages;
      uiLang = normalize(uiLang);
      cardLang = normalize(cardLang);
    }
    applyDocumentLang();
    await Promise.all([load(uiLang), load(cardLang)]);
    return languages;
  }

  async function load(lang) {
    const code = normalize(lang);
    if (code === 'en') return null;
    if (bundles.has(code)) return bundles.get(code);
    if (loading.has(code)) return loading.get(code);
    const entry = languages.find(l => l.code === code);
    const files = entry?.files ?? {
      glossary: `/i18n/${code}/glossary.json`,
      ui: `/i18n/${code}/ui.json`,
      catalog: `/i18n/${code}/catalog.json`,
      cards: `/i18n/${code}/cards.json`
    };
    const task = Promise.all([
      fetchJson(files.glossary),
      fetchJson(files.ui),
      fetchJson(files.catalog),
      fetchJson(files.cards)
    ]).then(([glossary, ui, catalog, cards]) => {
      const bundle = {
        code,
        glossary: glossary ?? null,
        ui: ui ?? { strings: {}, patterns: [] },
        catalog: catalog ?? {},
        cards: cards?.cards ?? {},
        exactMap: buildExactMap(ui, catalog),
        nameMap: buildNameMap(catalog, cards?.cards),
        compiledPatterns: compilePatterns(ui)
      };
      bundles.set(code, bundle);
      loading.delete(code);
      return bundle;
    });
    loading.set(code, task);
    return task;
  }

  function buildExactMap(ui, catalog) {
    const map = new Map();
    if (ui && ui.strings && typeof ui.strings === 'object') {
      for (const [k, v] of Object.entries(ui.strings)) {
        if (typeof v === 'string' && v.length > 0) map.set(k, v);
      }
    }
    if (catalog && typeof catalog === 'object') {
      for (const section of ['identities', 'scenarios', 'campaigns', 'tutorials']) {
        const group = catalog[section];
        if (!group || typeof group !== 'object') continue;
        for (const item of Object.values(group)) {
          if (item && typeof item.en === 'string' && typeof item.name === 'string') {
            if (!map.has(item.en)) map.set(item.en, item.name);
          }
        }
      }
    }
    return map;
  }

  function buildNameMap(catalog, cardsMap) {
    const map = new Map();
    if (catalog && typeof catalog === 'object') {
      for (const section of ['identities', 'scenarios', 'campaigns', 'tutorials']) {
        const group = catalog[section];
        if (!group || typeof group !== 'object') continue;
        for (const item of Object.values(group)) {
          if (item && typeof item.en === 'string' && typeof item.name === 'string') {
            map.set(item.en, item.name);
          }
        }
      }
    }
    if (cardsMap && typeof cardsMap === 'object') {
      for (const item of Object.values(cardsMap)) {
        if (item && typeof item.enName === 'string' && typeof item.name === 'string' && !map.has(item.enName)) {
          map.set(item.enName, item.name);
        }
      }
    }
    return map;
  }

  function compilePatterns(ui) {
    const out = [];
    if (!ui || !Array.isArray(ui.patterns)) return out;
    for (const p of ui.patterns) {
      if (!p || typeof p.regex !== 'string' || typeof p.replace !== 'string') continue;
      try {
        out.push({ re: new RegExp(p.regex), replace: p.replace, translateCaptures: !!p.translateCaptures });
      } catch {}
    }
    return out;
  }

  function translateText(raw) {
    if (uiLang === 'en' || !raw) return raw;
    const bundle = bundles.get(uiLang);
    if (!bundle) return raw;
    const str = String(raw);
    const trimmed = str.trim();
    if (!trimmed) return raw;
    const norm = trimmed.replace(/\s+/g, ' ');
    let translated = bundle.exactMap?.get(trimmed) ?? (norm !== trimmed ? bundle.exactMap?.get(norm) : undefined);
    if (translated === undefined && bundle.compiledPatterns) {
      for (const { re, replace, translateCaptures } of bundle.compiledPatterns) {
        const m = re.exec(norm);
        if (m) {
          if (translateCaptures && bundle.nameMap) {
            translated = replace.replace(/\$(\d+)/g, (_, idx) => {
              const cap = m[Number(idx)] ?? '';
              return bundle.nameMap.get(cap) ?? bundle.exactMap?.get(cap) ?? cap;
            });
          } else {
            translated = norm.replace(re, replace);
          }
          break;
        }
      }
    }
    if (translated === undefined || translated === trimmed || translated === norm) return raw;
    const lead = str.slice(0, str.indexOf(trimmed));
    const trail = str.slice(str.indexOf(trimmed) + trimmed.length);
    return lead + translated + trail;
  }

  const originalTextNodes = new WeakMap();
  const translatedNodes = new Set();
  const translatedAttrElements = new Set();
  const SKIP_TAGS = new Set(['SCRIPT', 'STYLE', 'NOSCRIPT', 'CODE', 'PRE', 'TEXTAREA']);
  let translatingDom = false;

  function shouldSkipElement(el) {
    if (!el || !(el instanceof Element)) return true;
    if (SKIP_TAGS.has(el.tagName)) return true;
    if (el.closest('#mc-i18n-inspector, #mc-i18n-search-results, [data-mc-i18n-skip], [data-mc-i18n-row], [data-mc-i18n-profile], [data-mc-i18n-nav]')) return true;
    return false;
  }

  function restoreDomTranslations() {
    translatingDom = true;
    try {
      for (const node of translatedNodes) {
        const orig = originalTextNodes.get(node);
        if (orig !== undefined && node.isConnected) node.nodeValue = orig;
      }
      translatedNodes.clear();
      for (const el of translatedAttrElements) {
        if (!el.isConnected) continue;
        for (const attr of ['placeholder', 'title', 'aria-label']) {
          const key = 'data-mc-i18n-orig-' + attr;
          const orig = el.getAttribute(key);
          if (orig !== null) {
            el.setAttribute(attr, orig);
            el.removeAttribute(key);
          }
        }
      }
      translatedAttrElements.clear();
    } finally {
      translatingDom = false;
    }
  }

  function translateDom(rootNode) {
    if (translatingDom) return;
    if (uiLang === 'en') {
      if (translatedNodes.size > 0 || translatedAttrElements.size > 0) restoreDomTranslations();
      return;
    }
    const target = rootNode || document.body;
    if (!target || !bundles.has(uiLang)) return;
    translatingDom = true;
    try {
      const walker = document.createTreeWalker(target, NodeFilter.SHOW_TEXT);
      let node;
      while ((node = walker.nextNode())) {
        const parent = node.parentElement;
        if (!parent || shouldSkipElement(parent)) continue;
        const current = node.nodeValue;
        if (!current || !current.trim()) continue;
        const knownOrig = originalTextNodes.get(node);
        const source = (knownOrig !== undefined && current === translateText(knownOrig)) ? knownOrig : current;
        const next = translateText(source);
        if (next !== source) {
          originalTextNodes.set(node, source);
          translatedNodes.add(node);
          if (!parent.dataset.mcEnText) parent.dataset.mcEnText = source.trim();
          if (node.nodeValue !== next) node.nodeValue = next;
        }
      }
      const elements = target instanceof Element ? [target, ...target.querySelectorAll('[placeholder], [title], [aria-label]')] : [];
      for (const el of elements) {
        if (shouldSkipElement(el)) continue;
        for (const attr of ['placeholder', 'title', 'aria-label']) {
          const val = el.getAttribute(attr);
          if (!val || !val.trim()) continue;
          const key = 'data-mc-i18n-orig-' + attr;
          const orig = el.getAttribute(key);
          const source = (orig !== null && val === translateText(orig)) ? orig : val;
          const next = translateText(source);
          if (next !== source) {
            el.setAttribute(key, source);
            el.setAttribute(attr, next);
            translatedAttrElements.add(el);
          }
        }
      }
    } finally {
      translatingDom = false;
    }
  }

  let domSweepQueued = false;
  function scheduleDomSweep() {
    if (domSweepQueued) return;
    domSweepQueued = true;
    requestAnimationFrame(() => {
      domSweepQueued = false;
      translateDom(document.body);
    });
  }

  // Layer 2: Local-first localized card image swapping (/images/cards/<lang>/<code>.jpg with English fallback).
  const ENGLISH_CARD_RE = /\/images\/cards\/(\d{5}[A-Za-z]?)\.(?:jpg|jpeg|webp|png)$/;
  function tagCardImage(img) {
    if (!img || img.tagName !== 'IMG') return null;
    const existing = img.getAttribute('data-mc-card-code');
    if (existing) return existing;
    const src = img.getAttribute('data-mc-en') || img.getAttribute('src');
    const code = extractCardCode(src);
    if (code) img.setAttribute('data-mc-card-code', code);
    return code;
  }

  function swapCardImage(img) {
    if (!img || img.tagName !== 'IMG') return;
    tagCardImage(img);
    if (cardLang === 'en') return;
    const src = img.getAttribute('src');
    if (!src || src.startsWith('data:') || src.startsWith('blob:')) return;
    const clean = src.split('?')[0];
    if (clean.includes(`/images/cards/${cardLang}/`)) return;
    const m = ENGLISH_CARD_RE.exec(clean);
    if (!m) return;
    const code = m[1].toLowerCase();
    img.setAttribute('data-mc-card-code', code);
    img.setAttribute('data-mc-en', src);
    img.setAttribute('src', `/images/cards/${cardLang}/${code}.jpg`);
  }

  function restoreCardImages() {
    document.querySelectorAll('img[data-mc-en]').forEach(img => {
      const orig = img.getAttribute('data-mc-en');
      img.removeAttribute('data-mc-en');
      if (orig) img.setAttribute('src', orig);
    });
  }

  function sweepCardImages(rootNode) {
    if (!rootNode) return;
    if (rootNode.tagName === 'IMG') { swapCardImage(rootNode); return; }
    if (rootNode.querySelectorAll) {
      rootNode.querySelectorAll('img[src*="/images/cards/"], img[data-mc-en*="/images/cards/"]').forEach(swapCardImage);
    }
  }

  function notify(changed) {
    applyDocumentLang();
    refreshSettingsControls();
    if (changed === 'ui') translateDom(document.body);
    if (changed === 'card') {
      restoreCardImages();
      if (cardLang !== 'en') sweepCardImages(document.body);
    }
    const detail = { uiLang, cardLang, changed };
    for (const fn of listeners) {
      try { fn(detail); } catch {}
    }
    try {
      window.dispatchEvent(new CustomEvent('mc-i18n-change', { detail }));
    } catch {}
  }

  function t(key, fallback) {
    if (uiLang === 'en') return fallback ?? key;
    const strings = bundles.get(uiLang)?.ui?.strings;
    if (strings && Object.prototype.hasOwnProperty.call(strings, key)) return strings[key];
    return fallback ?? key;
  }

  function card(code) {
    if (cardLang === 'en' || !code) return null;
    const map = bundles.get(cardLang)?.cards;
    if (!map) return null;
    const lower = String(code).toLowerCase();
    return map[lower] ?? map[String(code)] ?? null;
  }

  function extractCardCode(value) {
    if (!value) return null;
    const m = /\/images\/cards\/(?:[a-z]{2}\/)?(\d{5}[a-z]?)\.(?:jpg|jpeg|webp|png)/i.exec(String(value).split('?')[0]);
    return m ? m[1].toLowerCase() : null;
  }

  const ICON_TOKENS = {
    mental: { label: 'М', title: 'Mental / Ментальный', cls: 'mc-i18n-tok--mental' },
    physical: { label: 'Ф', title: 'Physical / Физический', cls: 'mc-i18n-tok--physical' },
    energy: { label: 'Э', title: 'Energy / Энергетический', cls: 'mc-i18n-tok--energy' },
    wild: { label: 'У', title: 'Wild / Универсальный', cls: 'mc-i18n-tok--wild' },
    star: { label: '★', title: 'Special / Особый', cls: 'mc-i18n-tok--symbol' },
    per_hero: { label: '👤', title: 'Per player / На игрока', cls: 'mc-i18n-tok--symbol' },
    boost: { label: '★', title: 'Boost / Усиление', cls: 'mc-i18n-tok--symbol' },
    unique: { label: '✦', title: 'Unique / Уникальная', cls: 'mc-i18n-tok--symbol' },
    acceleration: { label: '⏩', title: 'Acceleration / Ускорение', cls: 'mc-i18n-tok--symbol' },
    crisis: { label: '⚠', title: 'Crisis / Кризис', cls: 'mc-i18n-tok--symbol' },
    hazard: { label: '☢', title: 'Hazard / Опасность', cls: 'mc-i18n-tok--symbol' },
    amplify: { label: '⚡', title: 'Amplify / Усиление', cls: 'mc-i18n-tok--symbol' }
  };

  function appendInlineTokens(parent, text) {
    const tokenRe = /\[\[([^\]]+)\]\]|\[([a-z_]+)\]/gi;
    let last = 0, match;
    while ((match = tokenRe.exec(text)) !== null) {
      if (match.index > last) parent.appendChild(document.createTextNode(text.slice(last, match.index)));
      if (match[1]) {
        const trait = document.createElement('span');
        trait.className = 'mc-i18n-trait';
        trait.textContent = match[1];
        parent.appendChild(trait);
      } else {
        const key = match[2].toLowerCase();
        const def = ICON_TOKENS[key];
        if (def) {
          const badge = document.createElement('span');
          badge.className = 'mc-i18n-tok ' + def.cls;
          badge.title = def.title;
          badge.textContent = def.label;
          parent.appendChild(badge);
        } else {
          parent.appendChild(document.createTextNode(match[0]));
        }
      }
      last = tokenRe.lastIndex;
    }
    if (last < text.length) parent.appendChild(document.createTextNode(text.slice(last)));
  }

  function formatCardText(text) {
    const frag = document.createDocumentFragment();
    if (!text) return frag;
    const lines = String(text).split(/\r?\n/);
    lines.forEach((line, idx) => {
      if (/^\s*<hr\s*\/?>\s*$/i.test(line)) {
        const hr = document.createElement('hr');
        hr.className = 'mc-i18n-hr';
        frag.appendChild(hr);
        return;
      }
      if (idx > 0 && !/^\s*<hr\s*\/?>\s*$/i.test(lines[idx - 1])) frag.appendChild(document.createElement('br'));
      const tagRe = /<(b|i)>([\s\S]*?)<\/\1>/gi;
      let last = 0, match;
      while ((match = tagRe.exec(line)) !== null) {
        if (match.index > last) appendInlineTokens(frag, line.slice(last, match.index));
        const el = document.createElement(match[1].toLowerCase() === 'b' ? 'strong' : 'em');
        appendInlineTokens(el, match[2]);
        frag.appendChild(el);
        last = tagRe.lastIndex;
      }
      if (last < line.length) appendInlineTokens(frag, line.slice(last));
    });
    return frag;
  }

  function ensureStyles() {
    if (document.getElementById('mc-i18n-style')) return;
    const style = document.createElement('style');
    style.id = 'mc-i18n-style';
    style.textContent = `
      #mc-i18n-inspector {
        position: fixed; right: 16px; bottom: 16px; width: min(340px, calc(100vw - 32px));
        max-height: min(62vh, 520px); overflow-y: auto; z-index: 9500;
        background: rgba(16, 20, 29, 0.96); color: #eef2f8;
        border: 1px solid rgba(158, 219, 255, 0.28); border-radius: 10px;
        box-shadow: 0 12px 32px rgba(0, 0, 0, 0.55); padding: 12px 14px;
        font: 13px/1.45 system-ui, -apple-system, sans-serif; display: none;
      }
      #mc-i18n-inspector.mc-i18n-left { right: auto; left: 16px; }
      #mc-i18n-inspector.mc-i18n-visible { display: block; }
      .mc-i18n-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 8px; margin-bottom: 6px; }
      .mc-i18n-title { font-size: 15px; font-weight: 700; color: #fff; line-height: 1.25; }
      .mc-i18n-sub { font-size: 12px; color: #9fb3cc; }
      .mc-i18n-close { background: none; border: 0; color: #9fb3cc; cursor: pointer; font-size: 16px; line-height: 1; padding: 0 2px; }
      .mc-i18n-close:hover { color: #fff; }
      .mc-i18n-meta { font-size: 11px; color: #8ec5ff; text-transform: uppercase; letter-spacing: .04em; margin-bottom: 6px; }
      .mc-i18n-traits { font-size: 12px; font-style: italic; font-weight: 600; color: #d6e2f2; margin-bottom: 6px; }
      .mc-i18n-body ~ .mc-i18n-body { margin-top: 10px; padding-top: 8px; border-top: 1px solid rgba(255,255,255,0.2); }
      .mc-i18n-body { color: #edf2fa; white-space: normal; }
      .mc-i18n-hr { border: 0; border-top: 1px solid rgba(255,255,255,0.16); margin: 6px 0; }
      .mc-i18n-flavor { margin-top: 8px; padding-top: 6px; border-top: 1px solid rgba(255,255,255,0.1); font-size: 12px; font-style: italic; color: #aab7c9; }
      .mc-i18n-trait { font-weight: 700; font-style: italic; color: #d8e9ff; }
      .mc-i18n-tok { display: inline-flex; align-items: center; justify-content: center; min-width: 17px; height: 17px; padding: 0 4px; margin: 0 1px; border-radius: 999px; font-size: 11px; font-weight: 700; vertical-align: baseline; color: #fff; }
      .mc-i18n-tok--mental { background: #1e78c8; }
      .mc-i18n-tok--physical { background: #8c4a27; }
      .mc-i18n-tok--energy { background: #c49000; color: #111; }
      .mc-i18n-tok--wild { background: #2e8b57; }
      .mc-i18n-tok--symbol { background: rgba(255,255,255,0.16); color: #ffe082; }
      #mc-i18n-search-results {
        position: fixed; z-index: 9600; background: #141925; color: #eef2f8;
        border: 1px solid rgba(158, 219, 255, 0.32); border-radius: 8px;
        box-shadow: 0 10px 26px rgba(0, 0, 0, 0.5); max-height: 280px; overflow-y: auto;
        font: 13px/1.35 system-ui, -apple-system, sans-serif; display: none;
      }
      .mc-i18n-search-item { display: flex; justify-content: space-between; gap: 10px; padding: 7px 10px; cursor: pointer; border-bottom: 1px solid rgba(255,255,255,0.06); }
      .mc-i18n-search-item:last-child { border-bottom: 0; }
      .mc-i18n-search-item:hover { background: rgba(158, 219, 255, 0.14); }
      .mc-i18n-search-en { color: #9fb3cc; font-size: 12px; }
    `;
    document.head.appendChild(style);
  }

  let inspectorEl = null;
  let inspectedCode = null;
  let inspectorDismissedCode = null;
  let inspectorHideTimer = null;
  let inspectorHovered = false;

  function cancelInspectorHide() {
    if (inspectorHideTimer) {
      clearTimeout(inspectorHideTimer);
      inspectorHideTimer = null;
    }
  }

  function hasOpenCardModal() {
    return !!document.querySelector('.clv img, .peek--pinned img, .peek--hover img, .card-zoom-overlay img, .card-viewer img');
  }

  function scheduleInspectorHide() {
    cancelInspectorHide();
    inspectorHideTimer = setTimeout(() => {
      inspectorHideTimer = null;
      if (inspectorHovered || hasOpenCardModal()) return;
      hideInspector();
    }, 220);
  }

  function ensureInspector() {
    if (inspectorEl && inspectorEl.isConnected) return inspectorEl;
    ensureStyles();
    inspectorEl = document.createElement('aside');
    inspectorEl.id = 'mc-i18n-inspector';
    inspectorEl.setAttribute('aria-live', 'polite');
    inspectorEl.addEventListener('mouseenter', () => {
      inspectorHovered = true;
      cancelInspectorHide();
    });
    inspectorEl.addEventListener('mouseleave', () => {
      inspectorHovered = false;
      scheduleInspectorHide();
    });
    document.body.appendChild(inspectorEl);
    return inspectorEl;
  }

  function hideInspector() {
    cancelInspectorHide();
    inspectedCode = null;
    if (inspectorEl) inspectorEl.classList.remove('mc-i18n-visible');
  }

  function inspectCard(code, opts = {}) {
    const normalized = code ? String(code).toLowerCase() : null;
    if (!normalized || cardLang === 'en') {
      hideInspector();
      return false;
    }
    if (!opts.force && inspectorDismissedCode === normalized) return false;
    const entry = card(normalized);
    if (!entry) {
      hideInspector();
      return false;
    }
    cancelInspectorHide();
    const panel = ensureInspector();
    inspectedCode = normalized;
    panel.dataset.cardCode = normalized;
    const hoverPeek = document.querySelector('.peek--hover');
    if (hoverPeek) {
      // Place inspector opposite the enlarged hover peek so they never overlap.
      panel.classList.toggle('mc-i18n-left', !hoverPeek.classList.contains('peek--left'));
    } else if (typeof opts.clientX === 'number' && window.innerWidth > 0) {
      panel.classList.toggle('mc-i18n-left', opts.clientX > window.innerWidth * 0.55);
    }
    panel.textContent = '';

    const head = document.createElement('div');
    head.className = 'mc-i18n-head';
    const titleWrap = document.createElement('div');
    const title = document.createElement('div');
    title.className = 'mc-i18n-title';
    title.textContent = entry.name || normalized;
    titleWrap.appendChild(title);
    if (entry.subname || entry.enName) {
      const sub = document.createElement('div');
      sub.className = 'mc-i18n-sub';
      sub.textContent = [entry.subname, entry.enName].filter(Boolean).join(' · ');
      titleWrap.appendChild(sub);
    }
    const closeBtn = document.createElement('button');
    closeBtn.type = 'button';
    closeBtn.className = 'mc-i18n-close';
    closeBtn.setAttribute('aria-label', 'Close');
    closeBtn.textContent = '×';
    closeBtn.addEventListener('click', () => {
      inspectorDismissedCode = normalized;
      hideInspector();
    });
    head.append(titleWrap, closeBtn);
    panel.appendChild(head);

    if (entry.type || entry.aspect) {
      const meta = document.createElement('div');
      meta.className = 'mc-i18n-meta';
      const glossary = bundles.get(cardLang)?.glossary;
      const typeText = (glossary?.cardTypes?.[entry.type]) || entry.type || '';
      const aspectText = (glossary?.aspects?.[entry.aspect]) || entry.aspect || '';
      meta.textContent = [typeText, aspectText].filter(Boolean).join(' · ');
      if (meta.textContent) panel.appendChild(meta);
    }

    if (entry.traits) {
      const traits = document.createElement('div');
      traits.className = 'mc-i18n-traits';
      traits.textContent = Array.isArray(entry.traits) ? entry.traits.join('. ') + '.' : entry.traits;
      panel.appendChild(traits);
    }

    for (const [rules, flavorText] of [[entry.text, entry.flavor], [entry.back_text, entry.back_flavor]]) {
      if (rules) {
        const body = document.createElement('div');
        body.className = 'mc-i18n-body';
        body.appendChild(formatCardText(rules));
        panel.appendChild(body);
      }

      if (flavorText) {
        const flavor = document.createElement('div');
        flavor.className = 'mc-i18n-flavor';
        flavor.textContent = flavorText;
        panel.appendChild(flavor);
      }
    }

    panel.classList.add('mc-i18n-visible');
    return true;
  }

  function codeFromImg(img) {
    if (!img) return null;
    return img.getAttribute('data-mc-card-code')
      || extractCardCode(img.getAttribute('data-mc-en'))
      || extractCardCode(img.getAttribute('src'));
  }

  function codeFromElement(el) {
    if (!el || !(el instanceof Element)) return null;
    if (el.tagName === 'IMG') return codeFromImg(el);
    const direct = el.getAttribute('data-mc-card-code');
    if (direct) return direct;
    const container = el.closest?.('.card, .card-obj, [data-peek], .clv__figure, .peek__card, .peek, .db__card, .cl__card, .card-tile');
    if (container) {
      const containerCode = container.getAttribute('data-mc-card-code') || extractCardCode(container.getAttribute('data-peek'));
      if (containerCode) return containerCode;
      const cImg = container.querySelector('img[data-mc-card-code], img[data-mc-en*="/images/cards/"], img[src*="/images/cards/"]');
      if (cImg) return codeFromImg(cImg);
    }
    const img = el.querySelector('img[data-mc-card-code], img[data-mc-en*="/images/cards/"], img[src*="/images/cards/"]');
    if (img) return codeFromImg(img);
    return null;
  }

  let modalWasOpen = false;
  function syncModalInspector() {
    if (cardLang === 'en') {
      modalWasOpen = false;
      hideInspector();
      return;
    }
    const modalImg = document.querySelector('.clv img, .peek--pinned img, .peek--hover img, .card-zoom-overlay img, .card-viewer img');
    if (modalImg) {
      modalWasOpen = true;
      tagCardImage(modalImg);
      const code = codeFromImg(modalImg);
      if (code && code !== inspectedCode) {
        inspectorDismissedCode = null;
        inspectCard(code);
      } else if (code && inspectorEl) {
        const hoverPeek = document.querySelector('.peek--hover');
        if (hoverPeek) inspectorEl.classList.toggle('mc-i18n-left', !hoverPeek.classList.contains('peek--left'));
      }
    } else if (modalWasOpen) {
      modalWasOpen = false;
      scheduleInspectorHide();
    }
  }

  // Bilingual RU+EN search helper for Deckbuilder (/decks*) and Card Library (/cards*).
  let searchDropdown = null;
  let activeSearchInput = null;

  function ensureSearchDropdown() {
    if (searchDropdown && searchDropdown.isConnected) return searchDropdown;
    ensureStyles();
    searchDropdown = document.createElement('div');
    searchDropdown.id = 'mc-i18n-search-results';
    document.body.appendChild(searchDropdown);
    return searchDropdown;
  }

  function hideSearchDropdown() {
    if (searchDropdown) searchDropdown.style.display = 'none';
  }

  function searchLocalCards(query, langCode) {
    const q = String(query || '').trim().toLowerCase();
    if (q.length < 2) return [];
    const targetLang = langCode && langCode !== 'en' ? langCode : (cardLang !== 'en' ? cardLang : uiLang !== 'en' ? uiLang : 'ru');
    const map = bundles.get(targetLang)?.cards;
    if (!map) return [];
    const hits = [];
    for (const [code, entry] of Object.entries(map)) {
      if (!entry) continue;
      const hay = [entry.name, entry.subname, entry.enName, Array.isArray(entry.traits) ? entry.traits.join(' ') : entry.traits]
        .filter(Boolean).join(' ').toLowerCase();
      if (hay.includes(q)) {
        hits.push({ code, name: entry.name || code, enName: entry.enName || '' });
        if (hits.length >= 8) break;
      }
    }
    return hits;
  }

  function applySearchValue(input, value) {
    const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')?.set;
    if (setter) setter.call(input, value);
    else input.value = value;
    input.dispatchEvent(new Event('input', { bubbles: true }));
    input.dispatchEvent(new Event('change', { bubbles: true }));
  }

  function handleSearchInput(e) {
    const input = e.target;
    if (!(input instanceof HTMLInputElement)) return;
    if (input.type !== 'search' && input.type !== 'text') return;
    if (!/^\/(cards|decks)/.test(location.pathname)) return;
    const val = input.value.trim();
    const hasCyrillic = /[\u0400-\u04FF]/.test(val);
    if (!hasCyrillic && cardLang === 'en' && uiLang === 'en') {
      hideSearchDropdown();
      return;
    }
    if (!hasCyrillic) {
      hideSearchDropdown();
      return;
    }
    const targetLang = cardLang !== 'en' ? cardLang : uiLang !== 'en' ? uiLang : 'ru';
    load(targetLang).then(() => {
      const hits = searchLocalCards(val, targetLang);
      if (hits.length === 0) {
        hideSearchDropdown();
        return;
      }
      const box = ensureSearchDropdown();
      activeSearchInput = input;
      const rect = input.getBoundingClientRect();
      box.style.left = rect.left + 'px';
      box.style.top = (rect.bottom + 4) + 'px';
      box.style.width = Math.max(240, rect.width) + 'px';
      box.textContent = '';
      for (const hit of hits) {
        const row = document.createElement('div');
        row.className = 'mc-i18n-search-item';
        const left = document.createElement('span');
        left.textContent = hit.name;
        const right = document.createElement('span');
        right.className = 'mc-i18n-search-en';
        right.textContent = hit.enName || hit.code;
        row.append(left, right);
        row.addEventListener('mouseenter', ev => inspectCard(hit.code, { clientX: ev.clientX, force: true }));
        row.addEventListener('mousedown', ev => {
          ev.preventDefault();
          if (hit.enName) applySearchValue(input, hit.enName);
          hideSearchDropdown();
        });
        box.appendChild(row);
      }
      box.style.display = 'block';
    });
  }

  async function setUiLang(next, opts = {}) {
    const code = normalize(next);
    const prevUi = uiLang;
    writeStore(UI_KEY, code);
    if (code === uiLang) return code;
    uiLang = code;
    await load(code);
    notify('ui');
    // Keep card language synced when user changes UI language, unless card language was customized independently.
    if (opts.syncCard !== false && cardLang === prevUi) {
      await setCardLang(code);
    }
    return code;
  }

  async function setCardLang(next) {
    const code = normalize(next);
    writeStore(CARD_KEY, code);
    if (code === cardLang) return code;
    cardLang = code;
    await load(code);
    notify('card');
    return code;
  }

  function buildSelect(kind, currentValue) {
    const select = document.createElement('select');
    select.className = 'field__input';
    select.style.maxWidth = '12rem';
    select.dataset.mcI18nSelect = kind;
    select.setAttribute('aria-label', kind === 'ui' ? t('Interface language') : t('Card language'));
    for (const lang of languages) {
      const opt = document.createElement('option');
      opt.value = lang.code;
      opt.textContent = lang.nativeName || lang.name || lang.code;
      select.appendChild(opt);
    }
    select.value = currentValue;
    select.addEventListener('change', () => {
      if (kind === 'ui') setUiLang(select.value);
      else setCardLang(select.value);
    });
    return select;
  }

  function populateRow(row, kind) {
    const isUi = kind === 'ui';
    const nameEl = row.querySelector('.set__name');
    const subEl = row.querySelector('.set__sub');
    const select = row.querySelector('select');
    if (nameEl) nameEl.textContent = isUi ? t('Interface language') : t('Card language');
    if (subEl) {
      subEl.textContent = isUi
        ? t('Saved on this device. Works completely offline.')
        : t('Shows translated card text in the inspector and uses local translated card images when installed (otherwise falls back to English).');
    }
    if (select) {
      select.setAttribute('aria-label', isUi ? t('Interface language') : t('Card language'));
      select.value = isUi ? uiLang : cardLang;
    }
  }

  function createSettingsRow(kind) {
    const row = document.createElement('div');
    row.className = 'set__row';
    row.dataset.mcI18nRow = kind;
    const info = document.createElement('div');
    const name = document.createElement('div');
    name.className = 'set__name';
    const sub = document.createElement('div');
    sub.className = 'set__sub';
    info.append(name, sub);
    const select = buildSelect(kind, kind === 'ui' ? uiLang : cardLang);
    row.append(info, select);
    populateRow(row, kind);
    return row;
  }

  function createProfileSection() {
    const section = document.createElement('section');
    section.className = 'set__group';
    section.dataset.mcI18nProfile = '1';
    const h3 = document.createElement('h3');
    h3.className = 't-label';
    h3.dataset.mcI18nHeading = '1';
    const note = document.createElement('p');
    note.className = 't-small t-ink-2';
    note.dataset.mcI18nNote = '1';
    const uiRow = createSettingsRow('ui');
    const cardRow = createSettingsRow('card');
    section.append(h3, note, uiRow, cardRow);
    populateProfileSection(section);
    return section;
  }

  function populateProfileSection(section) {
    const h3 = section.querySelector('[data-mc-i18n-heading]');
    const note = section.querySelector('[data-mc-i18n-note]');
    if (h3) h3.textContent = t('Language');
    if (note) note.textContent = t('Saved on this device. Works completely offline.');
    const uiRow = section.querySelector('[data-mc-i18n-row="ui"]');
    const cardRow = section.querySelector('[data-mc-i18n-row="card"]');
    if (uiRow) populateRow(uiRow, 'ui');
    if (cardRow) populateRow(cardRow, 'card');
  }

  function populateNavToggle(btn) {
    const nextCode = uiLang === 'ru' ? 'en' : 'ru';
    const currentLabel = uiLang.toUpperCase();
    btn.textContent = currentLabel;
    btn.title = uiLang === 'ru'
      ? 'Язык: Русский (нажмите для переключения на English)'
      : 'Language: English (click to switch to Русский)';
    btn.setAttribute('aria-label', btn.title);
    btn.dataset.mcNextLang = nextCode;
  }

  function refreshSettingsControls() {
    document.querySelectorAll('[data-mc-i18n-row="ui"]').forEach(r => populateRow(r, 'ui'));
    document.querySelectorAll('[data-mc-i18n-row="card"]').forEach(r => populateRow(r, 'card'));
    document.querySelectorAll('[data-mc-i18n-profile]').forEach(populateProfileSection);
    document.querySelectorAll('[data-mc-i18n-nav]').forEach(populateNavToggle);
  }

  function enTextOf(el) {
    return (el?.dataset?.mcEnText ?? el?.textContent ?? '').trim();
  }

  function injectSettingsControls() {
    // 1. Game Settings modal: insert local UI + Card language rows next to the excluded upstream Card language row.
    document.querySelectorAll('.set__row').forEach(row => {
      if (row.dataset.mcI18nRow) return;
      if (enTextOf(row.querySelector('.set__name')) !== 'Card language') return;
      const parent = row.parentElement;
      if (!parent || parent.querySelector('[data-mc-i18n-row="ui"]')) return;
      const uiRow = createSettingsRow('ui');
      const cardRow = createSettingsRow('card');
      row.insertAdjacentElement('afterend', cardRow);
      row.insertAdjacentElement('afterend', uiRow);
    });

    // 2. Profile Edit page: insert local Language section next to the excluded upstream Card language section.
    document.querySelectorAll('section.set__group').forEach(group => {
      if (group.dataset.mcI18nProfile) return;
      if (enTextOf(group.querySelector(':scope > h3')) !== 'Card language') return;
      const parent = group.parentElement;
      if (!parent || parent.querySelector('[data-mc-i18n-profile]')) return;
      group.insertAdjacentElement('afterend', createProfileSection());
    });

    // 3. Top navigation bar: quick EN/RU toggle button in .nav__end.
    document.querySelectorAll('.nav__end').forEach(navEnd => {
      if (navEnd.querySelector('[data-mc-i18n-nav]')) return;
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'btn btn--quiet btn--sm';
      btn.dataset.mcI18nNav = '1';
      btn.style.fontWeight = '700';
      btn.style.letterSpacing = '0.04em';
      btn.addEventListener('click', async () => {
        const next = uiLang === 'ru' ? 'en' : 'ru';
        await setUiLang(next, { syncCard: false });
        await setCardLang(next);
      });
      populateNavToggle(btn);
      navEnd.insertAdjacentElement('afterbegin', btn);
    });
  }

  // Preserve card code before upstream mcUpright rotates wide cards into data: URLs.
  function wrapMcUpright() {
    if (typeof window.mcUpright === 'function' && !window.mcUpright.__mcI18nWrapped) {
      const orig = window.mcUpright;
      const wrapped = function(img) {
        tagCardImage(img);
        return orig.apply(this, arguments);
      };
      wrapped.__mcI18nWrapped = true;
      window.mcUpright = wrapped;
    }
  }

  const ready = loadManifest().then(() => {
    refreshSettingsControls();
    translateDom(document.body);
    if (cardLang !== 'en') sweepCardImages(document.body);
    return { uiLang, cardLang, languages };
  });

  // Compatibility shim for upstream Blazor interop (mcCardLang.get / mcCardLang.set).
  window.mcCardLang = {
    get: () => cardLang,
    set: value => {
      const code = normalize(value);
      setCardLang(code);
      return code;
    }
  };

  window.mcI18n = {
    ready,
    getUiLang: () => uiLang,
    setUiLang,
    getCardLang: () => cardLang,
    setCardLang,
    languages: () => languages.slice(),
    load,
    t,
    translateText,
    translateDom,
    card,
    extractCardCode,
    formatCardText,
    inspectCard,
    hideInspector,
    searchCards: searchLocalCards,
    glossary: () => bundles.get(uiLang)?.glossary ?? bundles.get(cardLang)?.glossary ?? null,
    catalog: () => bundles.get(uiLang)?.catalog ?? null,
    onChange: fn => { if (typeof fn === 'function') listeners.add(fn); },
    offChange: fn => { listeners.delete(fn); }
  };

  listeners.add(() => {
    if (cardLang === 'en') hideInspector();
    else if (inspectedCode) inspectCard(inspectedCode, { force: true });
  });

  applyDocumentLang();
  wrapMcUpright();
  const observer = new MutationObserver(mutations => {
    if (translatingDom) return;
    wrapMcUpright();
    for (const m of mutations) {
      if (m.type === 'attributes' && m.target?.tagName === 'IMG') {
        swapCardImage(m.target);
      } else if (m.type === 'childList') {
        for (const n of m.addedNodes) {
          if (n instanceof Element) sweepCardImages(n);
        }
      }
    }
    injectSettingsControls();
    syncModalInspector();
    if (uiLang !== 'en') scheduleDomSweep();
  });
  const start = () => {
    if (!document.body) return;
    wrapMcUpright();
    observer.observe(document.body, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ['src'] });
    injectSettingsControls();
    syncModalInspector();
    sweepCardImages(document.body);
    if (uiLang !== 'en') translateDom(document.body);
    document.addEventListener('mouseover', e => {
      if (cardLang === 'en') return;
      const target = e.target;
      if (inspectorEl && target instanceof Node && inspectorEl.contains(target)) return;
      const code = codeFromElement(target);
      if (code) {
        if (code !== inspectedCode) inspectorDismissedCode = null;
        inspectCard(code, { clientX: e.clientX });
      } else if (inspectedCode && !hasOpenCardModal()) {
        scheduleInspectorHide();
      }
    }, true);
    document.addEventListener('click', e => {
      if (cardLang === 'en') return;
      const target = e.target;
      if (inspectorEl && target instanceof Node && inspectorEl.contains(target)) return;
      const code = codeFromElement(target);
      if (code) {
        inspectorDismissedCode = null;
        inspectCard(code, { clientX: e.clientX, force: true });
      }
    }, true);
    document.addEventListener('keydown', e => {
      if (e.key === 'Escape') {
        hideInspector();
        hideSearchDropdown();
      }
    });
    document.addEventListener('input', handleSearchInput, true);
    document.addEventListener('click', e => {
      if (searchDropdown && e.target instanceof Node && !searchDropdown.contains(e.target) && e.target !== activeSearchInput) {
        hideSearchDropdown();
      }
    }, true);
  };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
  else start();
})();
