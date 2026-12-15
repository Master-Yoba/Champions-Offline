// Drag to rearrange the hand on a touch screen (HandFan.razor). The mouse uses HTML5 drag
// (zone-drag.js cancels its dragover), which phones do badly or not at all.
//
// The phone's hand scrolls sideways, so a plain swipe has to stay a scroll. A card is picked
// up by holding it still for a moment and THEN moving: moving at once scrolls as before, and
// holding without moving still opens the card big (the long press in Card.razor).
(function () {
    const HOLD_MS = 250;
    const SLOP = 8;

    function attach(root, dotnet) {
        if (!root || root._mcHandDrag) return;
        let st = null;

        function card(el) { return el && el.closest ? el.closest('.hand__card[draggable="true"]') : null; }
        function clearDrop() {
            root.querySelectorAll('.hand__card.is-drop').forEach(c => c.classList.remove('is-drop'));
        }
        function reset() {
            if (st && st.timer) clearTimeout(st.timer);
            if (st && st.el) st.el.classList.remove('is-dragging');
            clearDrop();
            st = null;
        }

        function down(e) {
            if (e.pointerType !== 'touch') return;
            const el = card(e.target);
            if (!el) return;
            st = { el, uid: el.dataset.uid, x: e.clientX, y: e.clientY, armed: false, dragging: false, id: e.pointerId };
            st.timer = setTimeout(() => { if (st) st.armed = true; }, HOLD_MS);
        }

        function move(e) {
            if (!st || e.pointerId !== st.id) return;
            const far = Math.abs(e.clientX - st.x) > SLOP || Math.abs(e.clientY - st.y) > SLOP;
            if (!st.dragging) {
                if (!far) return;
                if (!st.armed) { reset(); return; }          // moved straight away: a scroll
                st.dragging = true;
                st.el.classList.add('is-dragging');
                // The long press that opens the card big is waiting on this same touch.
                const obj = st.el.querySelector('.card-obj');
                if (obj) obj.dispatchEvent(new PointerEvent('pointercancel', { bubbles: true, pointerId: e.pointerId, pointerType: 'touch' }));
            }
            clearDrop();
            const over = card(document.elementFromPoint(e.clientX, e.clientY));
            if (over && over !== st.el) over.classList.add('is-drop');
        }

        function up(e) {
            if (!st || e.pointerId !== st.id) return;
            if (st.dragging) {
                const over = card(document.elementFromPoint(e.clientX, e.clientY));
                const from = st.uid, onto = over && over !== st.el ? over.dataset.uid : null;
                // The finger lifting is also a tap on whatever it is over: not a play.
                const eat = ev => { ev.stopPropagation(); ev.preventDefault(); };
                window.addEventListener('click', eat, { capture: true, once: true });
                setTimeout(() => window.removeEventListener('click', eat, { capture: true }), 400);
                if (onto) dotnet.invokeMethodAsync('HandDrop', from, onto);
            }
            reset();
        }

        // Non-passive, so the hand does not scroll under a card being carried.
        function touchmove(e) { if (st && (st.armed || st.dragging)) e.preventDefault(); }
        // A touch hold can start the browser's own HTML5 drag; this file handles touch.
        function dragstart(e) { if (st) e.preventDefault(); }

        root.addEventListener('pointerdown', down);
        root.addEventListener('pointermove', move);
        root.addEventListener('pointerup', up);
        root.addEventListener('pointercancel', e => { if (st && e.pointerId === st.id && !st.dragging) reset(); });
        root.addEventListener('touchmove', touchmove, { passive: false });
        root.addEventListener('dragstart', dragstart);
        root.addEventListener('contextmenu', e => { if (st && st.dragging) e.preventDefault(); });
        root._mcHandDrag = true;
    }

    window.mcHandDrag = { attach };
})();
