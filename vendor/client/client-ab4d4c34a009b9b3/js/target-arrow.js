/*
 * target-arrow.js: an arrow from the card asking a board-pick question to the card the
 * player is about to pick.
 *
 * Point-and-click had no origin: a lit minion said "you can click me" but not "because
 * Swinging Web Kick asked". BoardV2 arms this once when a pick goes live and disarms it when
 * the pick ends. Everything per-frame (pointer, layout, scroll) stays here, because a
 * Blazor interop call per pointer move from WASM lags.
 *
 * Legal targets are read from the DOM, not from ids: every zone already renders what
 * BoardTargeting says is pickable as .is-targetable (schemes) or .card-obj--targetable
 * (cards), so whatever the board lights is exactly what the arrow treats as legal.
 *
 * Source: the first selector in `sources` that matches a visible element. BoardV2 passes
 * the card on the table first, then fallbacks (the prompt's source art, its "from" line),
 * because an event has usually left the hand before its target is asked for.
 *
 * Desktop (hover): a solid arrow to the hovered legal card, a faint dashed one following
 * the pointer otherwise. Touch (no hover): faint lines to every legal target (when there
 * are only a few), and a solid one to the card under the finger as it goes down.
 *
 * The SVG lives on <body>, fixed to the viewport, pointer-events none: it never takes a
 * click and never depends on hover to let one through.
 */
window.mcArrow = (function () {
    'use strict';

    var LEGAL = '.is-targetable, .card-obj--targetable';
    var NS = 'http://www.w3.org/2000/svg';
    var TOUCH_FAN_MAX = 4;
    // The box a prompt draws. Inside .prompt-hint and .tpanel--strip the caption itself is
    // display: contents (no box of its own), so the wrapper is the thing on screen.
    var CAPTION = '.caption, .prompt-hint, .tpanel--strip';

    var svg = null, layer = null;
    var st = null; // { sources, tone, hot, px, py, lastHot, timer, raf, handlers }

    function ensureSvg() {
        if (svg && document.body.contains(svg)) return;
        svg = document.createElementNS(NS, 'svg');
        svg.setAttribute('class', 'mc-arrow');
        svg.setAttribute('aria-hidden', 'true');
        svg.innerHTML =
            '<defs>' +
            '<marker id="mcArrowHead" class="mc-arrow__head" viewBox="0 0 10 10" refX="6" refY="5" markerWidth="5" markerHeight="5" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z"/></marker>' +
            '<marker id="mcArrowHeadFaint" class="mc-arrow__head mc-arrow__head--faint" viewBox="0 0 10 10" refX="6" refY="5" markerWidth="5" markerHeight="5" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z"/></marker>' +
            '<marker id="mcArrowHeadVillain" class="mc-arrow__head mc-arrow__head--villain" viewBox="0 0 10 10" refX="6" refY="5" markerWidth="5" markerHeight="5" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z"/></marker>' +
            '</defs><g></g>';
        layer = svg.querySelector('g');
        document.body.appendChild(svg);
    }

    function visible(el) {
        if (!el || !el.isConnected) return null;
        var r = el.getBoundingClientRect();
        if (r.width < 2 || r.height < 2) return null;
        if (r.bottom < 0 || r.right < 0 || r.top > innerHeight || r.left > innerWidth) return null;
        return r;
    }

    function firstVisible(selector) {
        var list;
        try { list = document.querySelectorAll(selector); } catch (e) { return null; }
        for (var i = 0; i < list.length; i++) if (visible(list[i])) return list[i];
        return null;
    }

    /* The outermost legal element around a node: a scheme row that is pickable and holds a
       pickable card face counts once, as the row legalEls() keeps. */
    function legalAt(node) {
        var h = node && node.closest ? node.closest(LEGAL) : null;
        while (h && h.parentElement) {
            var up = h.parentElement.closest(LEGAL);
            if (!up) break;
            h = up;
        }
        return h;
    }

    function sourceEl() {
        for (var i = 0; i < st.sources.length; i++) {
            var el = firstVisible(st.sources[i]);
            if (el) return el;
        }
        return null;
    }

    /* Covered by something else at its centre (a caption over the table on a phone, a
       pinned card): not a place to point at, the player cannot see it. */
    function occluded(el) {
        var r = el.getBoundingClientRect();
        var hit = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
        return !!hit && !el.contains(hit) && !hit.contains(el);
    }

    function legalEls(src) {
        var out = [], list = document.querySelectorAll(LEGAL);
        for (var i = 0; i < list.length; i++) {
            var el = list[i];
            // An ancestor that is itself legal already counts (a zone card wrapping its art).
            if (el.parentElement && el.parentElement.closest(LEGAL)) continue;
            if (src && (src.contains(el) || el.contains(src))) continue;
            if (visible(el) && !occluded(el)) out.push(el);
        }
        return out;
    }

    function startPoint(src, to) {
        var r = src.getBoundingClientRect();
        var cx = r.left + r.width / 2, cy = r.top + r.height / 2;
        // Leave by the edge facing the target.
        var dx = to.x - cx, dy = to.y - cy;
        var tx = dx ? (r.width / 2) / Math.abs(dx) : Infinity;
        var ty = dy ? (r.height / 2) / Math.abs(dy) : Infinity;
        var t = Math.min(tx, ty, 1);
        return { x: cx + dx * t, y: cy + dy * t };
    }

    function endPoint(el, from) {
        var r = el.getBoundingClientRect();
        var cx = r.left + r.width / 2, cy = r.top + r.height / 2;
        var dx = cx - from.x, dy = cy - from.y;
        var tx = dx ? (r.width / 2 + 6) / Math.abs(dx) : Infinity;
        var ty = dy ? (r.height / 2 + 6) / Math.abs(dy) : Infinity;
        var t = Math.min(tx, ty, 1);
        return { x: cx - dx * t, y: cy - dy * t };
    }

    function centre(el) {
        var r = el.getBoundingClientRect();
        return { x: r.left + r.width / 2, y: r.top + r.height / 2 };
    }

    /* How much of the curve runs through the caption: sampled, so an arrow can bend
       around the question instead of striking through its words. */
    function crossing(s, c, e, boxes) {
        if (!boxes || !boxes.length) return 0;
        var n = 0;
        for (var i = 1; i < 20; i++) {
            var t = i / 20, u = 1 - t;
            var x = u * u * s.x + 2 * u * t * c.x + t * t * e.x;
            var y = u * u * s.y + 2 * u * t * c.y + t * t * e.y;
            for (var j = 0; j < boxes.length; j++) {
                var box = boxes[j];
                if (x > box.left - 8 && x < box.right + 8 && y > box.top - 8 && y < box.bottom + 8) { n++; break; }
            }
        }
        return n;
    }

    function control(s, e) {
        var dx = e.x - s.x, dy = e.y - s.y;
        var len = Math.hypot(dx, dy) || 1;
        var mx = (s.x + e.x) / 2, my = (s.y + e.y) / 2;
        var best = null, bestHits = Infinity;
        // A gentle curve first; deeper ones only when the gentle one runs through a caption.
        // A quadratic's apex sits half way to its control point, hence the large offsets.
        [0.2, -0.2, 0.45, -0.45, 0.8, -0.8, 1.2, -1.2].forEach(function (k) {
            if (bestHits === 0) return;
            var bend = Math.sign(k) * Math.min(Math.abs(k) * len, 60 + Math.abs(k) * 260);
            var c = { x: mx - (dy / len) * bend, y: my + (dx / len) * bend };
            var hits = crossing(s, c, e, st && st.avoid);
            if (hits < bestHits) { best = c; bestHits = hits; }
        });
        return best;
    }

    function path(s, e, kind, animate) {
        var c = control(s, e);
        var cx = c.x, cy = c.y;
        var p = document.createElementNS(NS, 'path');
        p.setAttribute('d', 'M' + s.x.toFixed(1) + ',' + s.y.toFixed(1) + ' Q' + cx.toFixed(1) + ',' + cy.toFixed(1) + ' ' + e.x.toFixed(1) + ',' + e.y.toFixed(1));
        var cls = 'mc-arrow__line mc-arrow__line--' + kind;
        p.setAttribute('class', cls);
        p.setAttribute('marker-end', 'url(#' + (kind === 'faint' ? 'mcArrowHeadFaint' : kind === 'villain' ? 'mcArrowHeadVillain' : 'mcArrowHead') + ')');
        layer.appendChild(p);
        if (animate) {
            var L = p.getTotalLength();
            p.style.setProperty('--len', L.toFixed(0));
            p.setAttribute('class', cls + ' is-drawing');
        }
    }

    function hoverCapable() {
        return window.matchMedia && window.matchMedia('(hover: hover)').matches;
    }

    function render() {
        if (!st) return;
        st.raf = 0;
        ensureSvg();
        while (layer.firstChild) layer.removeChild(layer.firstChild);

        var src = sourceEl();
        if (!src) return;
        // Every caption on screen (the pick prompt is drawn in more than one place, by
        // layout), except one the arrow leaves from: an event that has left the hand starts
        // at its own caption, and there is nothing to steer around there.
        st.avoid = [];
        var caps = document.querySelectorAll(CAPTION);
        for (var ci = 0; ci < caps.length; ci++) {
            var cr = visible(caps[ci]);
            if (cr && !caps[ci].contains(src)) st.avoid.push(cr);
        }
        var legal = legalEls(src);
        if (legal.length === 0) return;

        var solid = st.tone === 'villain' ? 'villain' : 'solid';
        var hot = st.hot && legal.indexOf(st.hot) >= 0 ? st.hot : null;
        var animate = hot !== st.lastHot && hot !== null;
        st.lastHot = hot;

        var to = function (el, kind, anim) {
            var s = startPoint(src, centre(el));
            path(s, endPoint(el, s), kind, anim);
        };

        if (!hoverCapable()) {
            if (legal.length <= TOUCH_FAN_MAX)
                legal.forEach(function (el) { if (el !== hot) to(el, 'faint', false); });
            if (hot) to(hot, solid, animate);
            return;
        }

        if (hot) { to(hot, solid, animate); return; }
        if (st.px === null) return;
        // Over the caption (its buttons, its "or choose" names) the pointer is answering
        // there, not on the table: no line chasing it.
        if (st.overCaption) return;
        var p = { x: st.px, y: st.py };
        var s = startPoint(src, p);
        if (Math.hypot(p.x - s.x, p.y - s.y) > 40) path(s, p, 'faint', false);
    }

    function schedule() {
        if (st && !st.raf) st.raf = requestAnimationFrame(render);
    }

    function onMove(e) {
        if (!st) return;
        if (e.pointerType === 'touch') return;
        st.px = e.clientX; st.py = e.clientY;
        var t = e.target && e.target.closest ? e.target : null;
        st.hot = legalAt(t);
        st.overCaption = !!(t && t.closest(CAPTION));
        schedule();
    }

    function onDown(e) {
        if (!st || e.pointerType !== 'touch') return;
        var t = e.target && e.target.closest ? e.target : null;
        st.hot = legalAt(t);
        schedule();
    }

    function onLeave() {
        if (!st) return;
        st.hot = null; st.px = st.py = null;
        schedule();
    }

    function onFocus(e) {
        if (!st) return;
        var t = e.target && e.target.closest ? e.target : null;
        var hot = legalAt(t);
        if (hot) { st.hot = hot; st.px = st.py = null; schedule(); }
    }

    function arm(sources, tone) {
        disarm();
        if (!sources || !sources.length) return;
        st = { sources: sources, tone: tone || 'player', hot: null, px: null, py: null, lastHot: null, raf: 0, overCaption: false };
        document.addEventListener('pointermove', onMove, { passive: true });
        document.addEventListener('pointerdown', onDown, { passive: true });
        document.documentElement.addEventListener('pointerleave', onLeave);
        document.addEventListener('focusin', onFocus);
        addEventListener('scroll', schedule, { capture: true, passive: true });
        addEventListener('resize', schedule, { passive: true });
        // The board re-renders under a live pick (a state push, a card lifting on hover):
        // a slow tick keeps the arrow on its cards without a per-frame loop.
        st.timer = setInterval(schedule, 250);
        schedule();
    }

    function disarm() {
        if (st) {
            if (st.raf) cancelAnimationFrame(st.raf);
            clearInterval(st.timer);
            document.removeEventListener('pointermove', onMove);
            document.removeEventListener('pointerdown', onDown);
            document.documentElement.removeEventListener('pointerleave', onLeave);
            document.removeEventListener('focusin', onFocus);
            removeEventListener('scroll', schedule, { capture: true });
            removeEventListener('resize', schedule);
            st = null;
        }
        if (layer) while (layer.firstChild) layer.removeChild(layer.firstChild);
    }

    return { arm: arm, disarm: disarm };
})();
