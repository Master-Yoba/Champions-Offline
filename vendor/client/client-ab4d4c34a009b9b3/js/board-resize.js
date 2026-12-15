// Draggable divider between the villain area and the player area on the game board.
// Lets players reallocate vertical space — by default the villain area shrinks first and
// can get cramped when it holds lots of content (minions, side schemes, attachments).
//
// Owns the --villain-pane-height CSS variable on .board-main. The board CSS activates a
// fixed-height / internal-scroll layout for the villain area whenever that variable is
// present, so Blazor never has to manage it (no re-render fights, survives board updates).
(function () {
    'use strict';

    var STORAGE_KEY = 'boardVillainPaneHeight';

    function clamp(v, min, max) { return Math.max(min, Math.min(max, v)); }

    window.boardResize = {
        // Called from Blazor once the board DOM exists. Idempotent — safe to call again.
        // Returns true once the handle is bound so the caller can stop retrying.
        init: function (mainSelector, handleSelector) {
            var main = document.querySelector(mainSelector);
            var handle = document.querySelector(handleSelector);
            if (!main || !handle) return false;

            // Restore any saved height (applies even if the handle is already bound, so a
            // board that was torn down and rebuilt gets its size back).
            try {
                var saved = localStorage.getItem(STORAGE_KEY);
                if (saved) {
                    main.style.setProperty('--villain-pane-height', parseInt(saved, 10) + 'px');
                } else {
                    main.style.removeProperty('--villain-pane-height');
                }
            } catch (e) { /* localStorage unavailable */ }

            if (handle.dataset.resizeBound === '1') return true;
            handle.dataset.resizeBound = '1';

            handle.addEventListener('pointerdown', function (e) {
                e.preventDefault();
                var villain = main.querySelector('.villain-area');
                if (!villain) return;

                var startY = e.clientY;
                var startHeight = villain.getBoundingClientRect().height;
                var mainRect = main.getBoundingClientRect();
                var minH = 90;
                // Leave room for the player area (and the divider) below the villain.
                var maxH = Math.max(minH, mainRect.height - 150);
                var latest = clamp(startHeight, minH, maxH);

                document.body.classList.add('board-resizing');

                function onMove(ev) {
                    latest = clamp(startHeight + (ev.clientY - startY), minH, maxH);
                    main.style.setProperty('--villain-pane-height', latest + 'px');
                }
                function onUp() {
                    window.removeEventListener('pointermove', onMove);
                    window.removeEventListener('pointerup', onUp);
                    document.body.classList.remove('board-resizing');
                    try { localStorage.setItem(STORAGE_KEY, String(Math.round(latest))); } catch (e) { }
                }

                window.addEventListener('pointermove', onMove);
                window.addEventListener('pointerup', onUp);
            });

            // Double-click restores the automatic layout.
            handle.addEventListener('dblclick', function () {
                main.style.removeProperty('--villain-pane-height');
                try { localStorage.removeItem(STORAGE_KEY); } catch (e) { }
            });

            return true;
        }
    };
})();
