/*
 * mobile-hover-gate.js
 *
 * On touch devices, browsers synthesize mouseover / mouseenter events
 * from the initial touchstart. That fires Blazor's @onmouseenter
 * handlers immediately, which makes the GameCardPreview "big image"
 * pop up the moment a finger touches a card — and obscure the card
 * the user is actually trying to interact with.
 *
 * This module gates those synthesized events:
 *   • Capture-phase listener blocks mouseenter / mouseover any time
 *     a touch is in progress (or within ~400 ms after touchend, since
 *     synthesized mouse events can fire a bit later than the touch).
 *   • A long-press timer (500 ms with no significant finger movement)
 *     fires once the user clearly wants the preview, at which point we
 *     temporarily lift the suppression and re-dispatch a fresh
 *     mouseenter on the touched card. Blazor's existing @onmouseenter
 *     wiring then runs unchanged.
 *
 * Desktop devices (no touch) are completely untouched — the existing
 * hover-to-preview flow keeps working as before.
 *
 * Cards we care about (anything that surfaces an OnCardHover callback):
 *   .hand-card, .hand-card-wrapper, .board-card, .villain-card,
 *   .scheme-card, .minion-card, .ally-card, .support-card,
 *   .upgrade-card, .featured-slot, .featured-slot__thumb,
 *   .attached-mini-card, .attachment-card
 */

(function () {
    'use strict';

    if (!('ontouchstart' in window)) {
        // Not a touch device — nothing to gate.
        return;
    }

    const CARD_SELECTOR = [
        '.hand-card',
        '.hand-card-wrapper',
        '.board-card',
        '.villain-card',
        '.scheme-card',
        '.minion-card',
        '.ally-card',
        '.support-card',
        '.upgrade-card',
        '.featured-slot',
        '.featured-slot__thumb',
        '.attached-mini-card',
        '.attachment-card',
        '.mulligan-card',
        '.card-selection-wrapper'
    ].join(', ');

    const LONG_PRESS_MS = 500;
    const MOVE_THRESHOLD_PX = 10;
    // Synthesized mouse events can fire ~300 ms after touchend on some
    // mobile browsers. Cover that window.
    const POST_TOUCH_SUPPRESS_MS = 400;

    let suppressUntil = 0;
    let allowDispatched = false; // bypass for our own re-dispatched mouseenter

    let pressTarget = null;
    let pressTimer = null;
    let pressStartX = 0;
    let pressStartY = 0;
    let pressMoved = false;

    function shouldSuppress(e) {
        if (allowDispatched) return false;
        return Date.now() < suppressUntil;
    }

    function gate(e) {
        if (shouldSuppress(e)) {
            // stopImmediatePropagation kills any other listeners on the same
            // target — including Blazor's @onmouseenter handler attached
            // directly to the element (mouseenter doesn't bubble).
            e.stopImmediatePropagation();
            e.preventDefault();
        }
    }

    // Capture phase so we run before Blazor's element-level listeners.
    document.addEventListener('mouseenter', gate, true);
    document.addEventListener('mouseover', gate, true);

    document.addEventListener('touchstart', function (e) {
        // Keep suppression on as long as a touch is in progress.
        suppressUntil = Date.now() + 10000;

        if (e.touches.length !== 1) {
            // Multi-touch — cancel any pending long-press.
            cancelPress();
            return;
        }

        const touch = e.touches[0];
        const card = touch.target && touch.target.closest
            ? touch.target.closest(CARD_SELECTOR)
            : null;
        // Fallback to elementFromPoint for cases where touch.target is the
        // touch surface rather than the visual element.
        const target = card || (function () {
            const el = document.elementFromPoint(touch.clientX, touch.clientY);
            return el && el.closest ? el.closest(CARD_SELECTOR) : null;
        })();

        cancelPress();
        if (!target) return;

        pressTarget = target;
        pressStartX = touch.clientX;
        pressStartY = touch.clientY;
        pressMoved = false;

        pressTimer = setTimeout(function () {
            if (!pressTarget || pressMoved) return;
            // Long-press confirmed — temporarily lift the gate and dispatch
            // a fresh mouseenter on the target so Blazor's @onmouseenter
            // handler runs and surfaces the preview.
            allowDispatched = true;
            try {
                const evt = new MouseEvent('mouseenter', {
                    bubbles: false,
                    cancelable: false,
                    clientX: pressStartX,
                    clientY: pressStartY
                });
                pressTarget.dispatchEvent(evt);
            } finally {
                allowDispatched = false;
            }
        }, LONG_PRESS_MS);
    }, { passive: true, capture: true });

    document.addEventListener('touchmove', function (e) {
        if (!pressTarget || pressMoved) return;
        const touch = e.touches[0];
        if (!touch) return;
        const dx = Math.abs(touch.clientX - pressStartX);
        const dy = Math.abs(touch.clientY - pressStartY);
        if (dx > MOVE_THRESHOLD_PX || dy > MOVE_THRESHOLD_PX) {
            pressMoved = true;
            cancelPress();
        }
    }, { passive: true, capture: true });

    function onTouchSettle() {
        // Keep blocking briefly after touchend so the trailing synthesized
        // mouseenter (300 ms-ish on some browsers) is still rejected.
        suppressUntil = Date.now() + POST_TOUCH_SUPPRESS_MS;
        cancelPress();
    }

    document.addEventListener('touchend', onTouchSettle, { passive: true, capture: true });
    document.addEventListener('touchcancel', onTouchSettle, { passive: true, capture: true });

    function cancelPress() {
        if (pressTimer) {
            clearTimeout(pressTimer);
            pressTimer = null;
        }
        pressTarget = null;
    }
})();
