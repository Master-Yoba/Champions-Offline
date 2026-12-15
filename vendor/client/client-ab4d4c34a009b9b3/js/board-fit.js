/*
 * board-fit.js — phone one-screen guarantee (mobile plan M10).
 *
 * The phone board is a viewport-locked flex column (GameBoard.razor
 * ≤767px block): the villain zone and the player zone each get a bounded
 * box and can never grow the page. This module watches both zones and,
 * whenever a zone's natural content is taller than its box (busy states:
 * many minions, side schemes, multi-villain scenarios), scales the
 * content down to fit — width-compensated so it still fills the row.
 *
 * Readability at small scales is handled by tap-to-inspect
 * (card-inspector.js), so there is no minimum readable size to protect —
 * but scale is floored at 0.45 as a sanity stop; below that the zone
 * scrolls internally rather than becoming un-tappable.
 *
 * Desktop (≥768px) is untouched: styles are cleared and the module
 * goes dormant.
 */

(function () {
    'use strict';

    var MOBILE_BREAKPOINT_PX = 768;
    var MIN_SCALE = 0.45;

    var ZONES = [
        { container: '.board-main > .villain-area',       content: '.villain-grid' },
        { container: '.board-main > .my-player-section',  content: '.player-board-area' }
    ];

    var rafPending = false;

    function isMobile() {
        return window.innerWidth < MOBILE_BREAKPOINT_PX;
    }

    function fitZone(zone) {
        var cont = document.querySelector(zone.container);
        if (!cont) return;
        var content = cont.querySelector(zone.content);
        if (!content) return;

        // Reset to natural size before measuring.
        content.style.transform = '';
        content.style.width = '';
        content.style.transformOrigin = '';
        cont.style.overflowY = '';

        if (!isMobile()) return;

        var avail = cont.clientHeight;
        var cs = getComputedStyle(cont);
        avail -= (parseFloat(cs.paddingTop) || 0) + (parseFloat(cs.paddingBottom) || 0);
        if (avail <= 0) return;

        var natural = content.scrollHeight;
        if (natural <= avail + 2) return; // fits as-is

        // Two-pass fixpoint: widening the content (width compensation)
        // lets rows fit more tiles and shortens it, so re-measure once.
        var scale = Math.max(MIN_SCALE, Math.min(1, avail / natural));
        for (var i = 0; i < 2; i++) {
            content.style.width = (100 / scale) + '%';
            natural = content.scrollHeight;
            scale = Math.max(MIN_SCALE, Math.min(1, avail / natural));
        }

        content.style.width = (100 / scale) + '%';
        content.style.transform = 'scale(' + scale + ')';
        content.style.transformOrigin = 'top left';

        // At the floor the content may still overflow — allow internal
        // scroll as the last resort instead of clipping cards away.
        if (natural * scale > avail + 2) {
            cont.style.overflowY = 'auto';
        }
    }

    function fitAll() {
        if (rafPending) return;
        rafPending = true;
        requestAnimationFrame(function () {
            rafPending = false;
            for (var i = 0; i < ZONES.length; i++) fitZone(ZONES[i]);
        });
    }

    // Blazor re-renders on every game-state change → childList mutations.
    // (attributes are deliberately NOT observed so our own style writes
    // don't loop the observer.)
    var observer = new MutationObserver(fitAll);

    function start() {
        observer.observe(document.body, { childList: true, subtree: true });
        window.addEventListener('resize', fitAll);
        window.addEventListener('orientationchange', fitAll);
        fitAll();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', start);
    } else {
        start();
    }
})();
