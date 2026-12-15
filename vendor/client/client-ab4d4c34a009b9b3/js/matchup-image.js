// Matchup image: paints a 16:9 "hero vs villain" card for a video thumbnail or a post,
// from the same card art the table uses. One function, one canvas, no DOM capture:
// everything is drawn by hand so the PNG is exactly what the preview shows, at 2x.
//
// Spec (from Matchup.razor):
//   { hero: { name, art }, aspect: { name, color },
//     villain: { name, art }, difficulty, players, caption,
//     modules: [{ name, art }], scale }
window.mcMatchup = (() => {
  const W = 1280, H = 720;
  const NIGHT = '#0B0E15', INK = '#F2EEE5', INK2 = '#C9C4BA', BOLT = '#F5C518', BOLT_INK = '#1A1404', VILLAIN = '#E05A4C';
  const DISPLAY = '"Big Shoulders Display", "Arial Narrow", sans-serif';
  const BODY = '"IBM Plex Sans", system-ui, sans-serif';
  const cache = new Map();

  // Fetched, not <img>-loaded: a card the site redirects to another host would taint the
  // canvas and block the download. A fetch either yields a same-origin blob or fails, and a
  // failure draws the card face down.
  function load(url) {
    if (!url) return Promise.resolve(null);
    if (cache.has(url)) return cache.get(url);
    const p = fetch(url)
      .then(r => r.ok ? r.blob() : null)
      .then(blob => blob ? createImageBitmap(blob) : null)
      .catch(() => null);
    cache.set(url, p);
    return p;
  }

  function roundRect(ctx, x, y, w, h, r) {
    ctx.beginPath();
    ctx.moveTo(x + r, y);
    ctx.arcTo(x + w, y, x + w, y + h, r);
    ctx.arcTo(x + w, y + h, x, y + h, r);
    ctx.arcTo(x, y + h, x, y, r);
    ctx.arcTo(x, y, x + w, y, r);
    ctx.closePath();
  }

  // A card laid on the table: cover-fit into a rounded portrait frame, tilted, with a
  // cast shadow from the upper left and a hairline edge. A missing image is a face-down back.
  function card(ctx, img, cx, cy, w, h, deg, edge, wide) {
    // Schemes are landscape cards: they get a wide frame of the same size. A scheme scan
    // stored on its side (portrait) is turned a quarter clockwise into that frame, the
    // way the table shows it.
    const turn = !!img && wide && img.height > img.width;
    if (img && (img.width > img.height || turn)) { const t = w; w = h; h = t; }
    const r = Math.min(w, h) * 0.045;
    ctx.save();
    ctx.translate(cx, cy);
    ctx.rotate(deg * Math.PI / 180);
    ctx.shadowColor = 'rgba(0,0,0,.65)';
    ctx.shadowBlur = 44;
    ctx.shadowOffsetX = 10;
    ctx.shadowOffsetY = 26;
    roundRect(ctx, -w / 2, -h / 2, w, h, r);
    ctx.fillStyle = '#15171c';
    ctx.fill();
    ctx.shadowColor = 'transparent';
    ctx.save();
    roundRect(ctx, -w / 2, -h / 2, w, h, r);
    ctx.clip();
    if (img) {
      ctx.imageSmoothingQuality = 'high';
      if (turn) {
        const s = Math.max(w / img.height, h / img.width);
        const dw = img.width * s, dh = img.height * s;
        ctx.rotate(Math.PI / 2);
        ctx.drawImage(img, -dw / 2, -dh / 2, dw, dh);
        ctx.rotate(-Math.PI / 2);
      } else {
        const s = Math.max(w / img.width, h / img.height);
        const dw = img.width * s, dh = img.height * s;
        ctx.drawImage(img, -dw / 2, -dh / 2, dw, dh);
      }
    } else {
      const g = ctx.createLinearGradient(-w / 2, -h / 2, w / 2, h / 2);
      g.addColorStop(0, '#2a2724'); g.addColorStop(1, '#171614');
      ctx.fillStyle = g; ctx.fillRect(-w / 2, -h / 2, w, h);
      ctx.strokeStyle = 'rgba(255,255,255,.12)'; ctx.lineWidth = 2;
      roundRect(ctx, -w / 2 + 14, -h / 2 + 14, w - 28, h - 28, r * 0.7); ctx.stroke();
    }
    ctx.restore();
    roundRect(ctx, -w / 2, -h / 2, w, h, r);
    ctx.lineWidth = 2;
    ctx.strokeStyle = edge || 'rgba(255,255,255,.14)';
    ctx.stroke();
    ctx.restore();
  }

  function fitFont(ctx, text, weight, family, size, min, maxWidth) {
    for (let s = size; s >= min; s -= 2) {
      ctx.font = `${weight} ${s}px ${family}`;
      if (ctx.measureText(text).width <= maxWidth) return s;
    }
    ctx.font = `${weight} ${min}px ${family}`;
    return min;
  }

  // Small-caps chip. Returns its width so a row can be laid out either way.
  function chipWidth(ctx, text, size) {
    ctx.font = `600 ${size}px ${BODY}`;
    const label = text.toUpperCase();
    return Math.ceil(ctx.measureText(label).width + size * 0.18 * label.length + 26);
  }

  function chip(ctx, text, x, y, opts) {
    const { fill, color, stroke, align, size = 15 } = opts;
    const label = text.toUpperCase();
    const w = chipWidth(ctx, text, size), h = 32;
    ctx.font = `600 ${size}px ${BODY}`;
    const left = align === 'right' ? x - w : x;
    roundRect(ctx, left, y, w, h, 4);
    if (fill) { ctx.fillStyle = fill; ctx.fill(); }
    if (stroke) { ctx.strokeStyle = stroke; ctx.lineWidth = 1.5; ctx.stroke(); }
    ctx.fillStyle = color;
    ctx.textBaseline = 'middle';
    ctx.textAlign = 'left';
    ctx.letterSpacing = '0.18em';
    ctx.fillText(label, left + 13, y + h / 2 + 1);
    ctx.letterSpacing = '0px';
    return w;
  }

  /** Display text with a dark outline and a cast shadow, so it reads over the cards. */
  function headline(ctx, text, x, y, size, align) {
    ctx.save();
    ctx.font = `800 ${size}px ${DISPLAY}`;
    ctx.textAlign = align; ctx.textBaseline = 'alphabetic';
    ctx.letterSpacing = '0.01em';
    ctx.lineJoin = 'round';
    ctx.shadowColor = 'rgba(0,0,0,.75)'; ctx.shadowBlur = 18; ctx.shadowOffsetY = 8;
    ctx.lineWidth = Math.max(6, size * 0.1); ctx.strokeStyle = NIGHT;
    ctx.strokeText(text, x, y);
    ctx.shadowColor = 'transparent';
    ctx.fillStyle = INK;
    ctx.fillText(text, x, y);
    ctx.restore();
  }

  function tracked(ctx, text, x, y, font, color, align, spacing) {
    ctx.save();
    ctx.font = font;
    ctx.fillStyle = color;
    ctx.textAlign = align || 'left';
    ctx.textBaseline = 'alphabetic';
    ctx.letterSpacing = spacing || '0px';
    ctx.shadowColor = 'rgba(0,0,0,.7)'; ctx.shadowBlur = 8; ctx.shadowOffsetY = 2;
    ctx.fillText(text, x, y);
    ctx.restore();
  }

  /** A column (or two) of whole small cards between the top line and the name band. */
  function stack(ctx, items, xs, cols) {
    if (!items.length) return;
    const top = 96, bottom = 566, gap = 14;
    const wide = items.map(it => !!it.img && (it.img.width > it.img.height || it.wide));
    const rows = [];
    for (let i = 0; i < items.length; i += cols) rows.push([...Array(Math.min(cols, items.length - i)).keys()].map(k => i + k));
    // A row is as tall as its tallest card (a side scheme on its side is 5/7 of a portrait).
    const unitsOf = row => Math.max(...row.map(i => wide[i] ? 5 / 7 : 1));
    const units = rows.reduce((sum, row) => sum + unitsOf(row), 0);
    const maxH = cols === 2 ? 176 : 224;
    const H = Math.min(maxH, (bottom - top - gap * (rows.length - 1)) / units);
    const total = units * H + gap * (rows.length - 1);
    const W = H * 5 / 7;
    let y = top + (bottom - top - total) / 2;
    rows.forEach((row, r) => {
      const rowH = unitsOf(row) * H;
      row.forEach((i, c) => {
        const x = row.length === 1 && cols === 2 ? (xs[0] + xs[1]) / 2 : xs[c];
        card(ctx, items[i].img, x, y + rowH / 2, W, H, (r + c) % 2 ? -3 : 3, items[i].edge, items[i].wide);
      });
      y += rowH + gap;
    });
  }

  /** A small-caps line of names, wrapped to two lines when it must, fitted to `room`. */
  function capsLine(ctx, names, x, y, room, align) {
    if (!names.length) return;
    const sep = '   \u00B7   ';
    const widthOf = (text, px) => { ctx.font = `700 ${px}px ${BODY}`; return ctx.measureText(text).width + px * 0.16 * text.length; };
    let lines = [names.join(sep)], size = 15;
    while (size > 12 && widthOf(lines[0], size) > room) size -= 1;
    if (widthOf(lines[0], size) > room && names.length > 1) {
      const half = Math.ceil(names.length / 2);
      lines = [names.slice(0, half).join(sep), names.slice(half).join(sep)];
      size = 15;
      while (size > 11 && Math.max(...lines.map(l => widthOf(l, size))) > room) size -= 1;
    }
    const y0 = lines.length === 1 ? y : y - 9;
    lines.forEach((l, i) => tracked(ctx, l, x, y0 + i * (size + 6), `700 ${size}px ${BODY}`, INK2, align, '0.16em'));
  }

  async function render(canvas, spec) {
    const scale = spec.scale || 2;
    canvas.width = W * scale;
    canvas.height = H * scale;
    const ctx = canvas.getContext('2d');
    ctx.setTransform(scale, 0, 0, scale, 0, 0);

    await Promise.all([
      document.fonts.load(`800 80px ${DISPLAY}`),
      document.fonts.load(`600 16px ${BODY}`),
      document.fonts.load(`500 16px ${BODY}`),
    ]).catch(() => {});

    const hero = spec.hero || {}, villain = spec.villain || {}, aspect = spec.aspect || {};
    const modules = (spec.modules || []).slice(0, 4);
    const others = (spec.others || []).slice(0, 3);
    const [heroImg, villainImg, ...rest] = await Promise.all([
      load(hero.art), load(villain.art), ...others.map(o => load(o.art)), ...modules.map(m => load(m.art)),
    ]);
    const otherImgs = rest.slice(0, others.length), modImgs = rest.slice(others.length);
    const accent = aspect.color || '#A8A29A';

    // ---- the night: graphite, one glow per side, a fine rain of diagonal streaks, a vignette.
    ctx.fillStyle = NIGHT;
    ctx.fillRect(0, 0, W, H);
    let g = ctx.createRadialGradient(250, 280, 20, 250, 280, 620);
    g.addColorStop(0, hex(accent, .42)); g.addColorStop(.55, hex(accent, .10)); g.addColorStop(1, 'rgba(0,0,0,0)');
    ctx.fillStyle = g; ctx.fillRect(0, 0, W, H);
    g = ctx.createRadialGradient(1030, 280, 20, 1030, 280, 620);
    g.addColorStop(0, hex(VILLAIN, .40)); g.addColorStop(.55, hex(VILLAIN, .10)); g.addColorStop(1, 'rgba(0,0,0,0)');
    ctx.fillStyle = g; ctx.fillRect(0, 0, W, H);
    ctx.save();
    ctx.strokeStyle = 'rgba(220,230,255,.055)';
    ctx.lineWidth = 1;
    ctx.rotate(-15 * Math.PI / 180);
    for (let x = -400; x < W + 400; x += 34) { ctx.beginPath(); ctx.moveTo(x, -200); ctx.lineTo(x, H + 400); ctx.stroke(); }
    ctx.restore();
    g = ctx.createRadialGradient(W / 2, H / 2, 300, W / 2, H / 2, 820);
    g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,.55)');
    ctx.fillStyle = g; ctx.fillRect(0, 0, W, H);

    // ---- the seam: a lightning-yellow slash down the middle, glowing.
    ctx.save();
    ctx.shadowColor = hex(BOLT, .55); ctx.shadowBlur = 36;
    ctx.fillStyle = BOLT;
    ctx.beginPath(); ctx.moveTo(668, -10); ctx.lineTo(684, -10); ctx.lineTo(612, H + 10); ctx.lineTo(596, H + 10); ctx.closePath(); ctx.fill();
    ctx.restore();

    // ---- the cards. One face each side (the first hero, the villain stage the difficulty
    //      starts on), and a column of whole smaller cards beside it: the other heroes on
    //      the left, the modular sets on the right. One column for one or two, two abreast
    //      for three or four, with the face moved inward to make room.
    const hcols = others.length > 2 ? 2 : 1, mcols = modules.length > 2 ? 2 : 1;
    if (others.length) card(ctx, heroImg, hcols === 2 ? 428 : 408, 352, 300, 420, -5, hex(accent, .8));
    else card(ctx, heroImg, 330, 340, 330, 462, -5, hex(accent, .8));
    stack(ctx, others.map((o, i) => ({ img: otherImgs[i], wide: false, edge: hex((o.aspect && o.aspect.color) || '#A8A29A', .8) })), hcols === 2 ? [218, 94] : [140], hcols);
    card(ctx, villainImg, mcols === 2 ? 852 : 872, 352, 300, 420, 5, hex(VILLAIN, .8));
    stack(ctx, modules.map((m, i) => ({ img: modImgs[i], wide: !!m.wide, edge: 'rgba(255,255,255,.22)' })), mcols === 2 ? [1062, 1186] : [1140], mcols);

    // ---- VS
    ctx.save();
    ctx.shadowColor = 'rgba(0,0,0,.7)'; ctx.shadowBlur = 30; ctx.shadowOffsetY = 12;
    ctx.beginPath(); ctx.arc(640, 330, 74, 0, Math.PI * 2);
    ctx.fillStyle = NIGHT; ctx.fill();
    ctx.restore();
    ctx.beginPath(); ctx.arc(640, 330, 74, 0, Math.PI * 2);
    ctx.lineWidth = 5; ctx.strokeStyle = BOLT; ctx.stroke();
    ctx.font = `800 84px ${DISPLAY}`;
    ctx.fillStyle = BOLT; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.fillText('VS', 640, 336);

    // ---- the bottom band: names and chips on a fade to black.
    g = ctx.createLinearGradient(0, 500, 0, H);
    g.addColorStop(0, 'rgba(11,14,21,0)'); g.addColorStop(.42, 'rgba(11,14,21,.86)'); g.addColorStop(1, 'rgba(11,14,21,1)');
    ctx.fillStyle = g; ctx.fillRect(0, 500, W, H - 500);

    // Top line: the game, the table size, and the caption (an episode, a series, a date).
    const top = ['MARVEL CHAMPIONS'];
    if (spec.players > 1) top.push(`${spec.players} PLAYERS`);
    tracked(ctx, top.join('   \u00B7   '), 64, 62, `600 16px ${BODY}`, INK2, 'left', '0.2em');
    if (spec.caption) tracked(ctx, String(spec.caption).toUpperCase(), 1216, 62, `700 16px ${BODY}`, BOLT, 'right', '0.2em');

    // Hero: the name big, the aspect as a chip.
    const nameSize = 72;
    const heroName = (hero.name || 'Your hero').toUpperCase();
    let s = fitFont(ctx, heroName, 800, DISPLAY, nameSize, 40, 520);
    headline(ctx, heroName, 62, 652, s, 'left');
    let after = 64;
    if (aspect.name) after += chip(ctx, aspect.name, 64, 668, { fill: accent, color: BOLT_INK, align: 'left' }) + 16;
    capsLine(ctx, others.map(o => o.name.toUpperCase() + (o.aspect ? ` (${o.aspect.name.toUpperCase()})` : '')), after, 689, 596 - after, 'left');

    // Villain: right-aligned, difficulty in villain red, each modular set as a chip.
    const villainName = (villain.name || 'The villain').toUpperCase();
    s = fitFont(ctx, villainName, 800, DISPLAY, nameSize, 40, 520);
    headline(ctx, villainName, 1218, 652, s, 'right');
    // Under the villain: the difficulty as the one chip, and the sets as a quiet small-caps
    // line beside it (two lines when four long names need it), so the corner stays short.
    let left = 1216;
    if (spec.difficulty) left -= chip(ctx, spec.difficulty, 1216, 668, { fill: VILLAIN, color: BOLT_INK, align: 'right' }) + 16;
    capsLine(ctx, modules.map(m => m.name.toUpperCase()), left, 689, left - 690, 'right');
  }

  function hex(color, alpha) {
    const c = color.replace('#', '');
    const n = parseInt(c.length === 3 ? c.split('').map(ch => ch + ch).join('') : c, 16);
    return `rgba(${(n >> 16) & 255},${(n >> 8) & 255},${n & 255},${alpha})`;
  }

  function download(canvas, filename) {
    canvas.toBlob(blob => {
      const a = document.createElement('a');
      a.href = URL.createObjectURL(blob);
      a.download = filename || 'matchup.png';
      document.body.appendChild(a);
      a.click();
      setTimeout(() => { URL.revokeObjectURL(a.href); a.remove(); }, 1000);
    }, 'image/png');
  }

  async function copy(canvas) {
    if (!navigator.clipboard || !window.ClipboardItem) return false;
    const blob = await new Promise(r => canvas.toBlob(r, 'image/png'));
    await navigator.clipboard.write([new ClipboardItem({ 'image/png': blob })]);
    return true;
  }

  return {
    render: (id, spec) => render(document.getElementById(id), spec),
    download: (id, filename) => download(document.getElementById(id), filename),
    copy: (id) => copy(document.getElementById(id)),
  };
})();
