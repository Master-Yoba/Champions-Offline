/*
 * Mobile card inspector (Phase 3).
 *
 * Long-press on any card (hand, board, ally, support, upgrade, minion,
 * villain, scheme) opens a bottom sheet with the enlarged art and
 * basic metadata. Tap another card while the sheet is open and it
 * swaps to the new card. Swipe down or tap outside to close.
 *
 * Listens for `cardlongpress` events emitted by touch-handler.js — no
 * Razor markup changes required. The sheet itself lives as a hidden
 * <div> in index.html so it's always available without Blazor init.
 *
 * Mobile-only: bails out on viewports ≥ 1024px so the existing desktop
 * hover preview (CardPreview.razor) stays the source of truth there.
 */

window.cardInspector = {
    MOBILE_BREAKPOINT_PX: 1024,
    SWIPE_DOWN_THRESHOLD_PX: 60,

    sheet: null,
    image: null,
    name: null,
    type: null,
    cost: null,
    isOpen: false,
    swipeStartY: 0,
    swipeStartX: 0,

    isMobile: function() {
        return window.innerWidth < this.MOBILE_BREAKPOINT_PX;
    },

    initialize: function() {
        this.sheet = document.getElementById('card-inspector-sheet');
        if (!this.sheet) return;

        this.image = this.sheet.querySelector('.card-inspector-image');
        this.name = this.sheet.querySelector('.card-inspector-name');
        this.type = this.sheet.querySelector('.card-inspector-type');
        this.cost = this.sheet.querySelector('.card-inspector-cost');

        // Long-press from touch-handler.js — also fires when the player
        // taps a card after long-pressing somewhere else, which is what
        // gives us "tap another card to swap" for free.
        document.addEventListener('cardlongpress', (e) => {
            if (!this.isMobile()) return;
            const card = e.detail && e.detail.card;
            if (card) this.open(card);
        });

        // Tap-to-inspect (one-screen dashboard): board tiles are too small
        // to read, so a plain tap that Blazor doesn't turn into a context
        // menu / choice / targeting action opens the sheet instead. Defer
        // briefly and yield to whatever UI the tap actually opened.
        document.addEventListener('touchend', (e) => {
            if (!this.isMobile()) return;
            if (this.sheet.contains(e.target)) return;
            const card = e.target.closest && e.target.closest(
                '.hand-card, .hand-card-wrapper, .minion-card, .environment-card, ' +
                '.attachment-card, .obligation-card, .collection-card, .board-card, ' +
                '.featured-slot, .attached-mini-card, .scheme-attachment-card, .attach-thumb'
            );
            if (!card) return;
            if (document.querySelector('.game-board.targeting-active')) return;
            setTimeout(() => {
                if (document.querySelector('.context-menu')) return;
                if (document.querySelector('.choice-overlay')) return;
                if (document.querySelector('.target-selection-prompt')) return;
                if (document.querySelector('.payment-modal-overlay')) return;
                if (document.querySelector('.discard-overlay')) return;
                this.open(card);
            }, 350);
        }, true);

        // Tapping a card while the inspector is open should swap to it.
        document.addEventListener('click', (e) => {
            if (!this.isMobile() || !this.isOpen) return;
            const card = e.target.closest && e.target.closest(
                '.hand-card, .card-display, .villain-card, .scheme-card, .minion-card, .ally-card, .support-card, .upgrade-card'
            );
            if (card && !this.sheet.contains(card)) {
                this.open(card);
            }
        }, true);

        // Swipe-down inside the sheet → close.
        this.sheet.addEventListener('touchstart', (e) => {
            const t = e.touches[0];
            this.swipeStartY = t.clientY;
            this.swipeStartX = t.clientX;
        }, { passive: true });

        this.sheet.addEventListener('touchend', (e) => {
            const t = e.changedTouches[0];
            const dy = t.clientY - this.swipeStartY;
            const dx = Math.abs(t.clientX - this.swipeStartX);
            if (dy > this.SWIPE_DOWN_THRESHOLD_PX && dy > dx) {
                this.close();
            }
        }, { passive: true });

        // Tap on the dim/backdrop area outside the sheet → close.
        document.addEventListener('pointerdown', (e) => {
            if (!this.isMobile() || !this.isOpen) return;
            if (this.sheet.contains(e.target)) return;
            // Don't fight other interactive elements — only the backdrop.
            if (e.target.closest && e.target.closest(
                '.hand-card, .card-display, .villain-card, .scheme-card, .minion-card, .ally-card, .support-card, .upgrade-card'
            )) return;
            this.close();
        });

        // Grip tap closes — give the user a hit target other than swipe.
        const grip = this.sheet.querySelector('.card-inspector-grip');
        if (grip) {
            grip.addEventListener('click', () => this.close());
        }
    },

    extractCardData: function(el) {
        // Cards consistently have an <img> for art and an alt for the
        // name. Fall back to data attributes or text content if the
        // element shape varies.
        const img = el.querySelector && el.querySelector('img');
        const data = {
            imageUrl: img ? img.getAttribute('src') : null,
            name: (img && img.getAttribute('alt'))
                || el.getAttribute('data-name')
                || (el.querySelector && el.querySelector('.card-name') &&
                    el.querySelector('.card-name').textContent.trim())
                || '',
            type: el.getAttribute('data-type')
                || (el.querySelector && el.querySelector('.card-type') &&
                    el.querySelector('.card-type').textContent.trim())
                || '',
            cost: el.getAttribute('data-cost')
                || (el.querySelector && el.querySelector('.card-cost-overlay') &&
                    el.querySelector('.card-cost-overlay').textContent.trim())
                || (el.querySelector && el.querySelector('.cost-badge') &&
                    el.querySelector('.cost-badge').textContent.trim())
                || ''
        };
        return data;
    },

    open: function(srcCardEl) {
        const data = this.extractCardData(srcCardEl);

        if (this.image) {
            if (data.imageUrl) {
                this.image.setAttribute('src', data.imageUrl);
                this.image.style.display = '';
            } else {
                this.image.removeAttribute('src');
                this.image.style.display = 'none';
            }
            this.image.setAttribute('alt', data.name || 'Card');
        }
        if (this.name) this.name.textContent = data.name;
        if (this.type) this.type.textContent = data.type;
        if (this.cost) {
            this.cost.textContent = data.cost ? `${data.cost}` : '';
            this.cost.style.display = data.cost ? '' : 'none';
        }

        this.sheet.classList.add('open');
        this.sheet.setAttribute('aria-hidden', 'false');
        this.isOpen = true;

        // Subtle haptic when supported.
        if (navigator.vibrate) navigator.vibrate(20);
    },

    close: function() {
        if (!this.sheet) return;
        this.sheet.classList.remove('open');
        this.sheet.setAttribute('aria-hidden', 'true');
        this.isOpen = false;
    }
};

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', function() {
        cardInspector.initialize();
    });
} else {
    cardInspector.initialize();
}
