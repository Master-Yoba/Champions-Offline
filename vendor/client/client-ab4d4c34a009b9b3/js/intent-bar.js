/*
 * Intent bar (Phase 4).
 *
 * Compact, always-visible chip that surfaces the current pending
 * action ("Choose a target", "Pay 3 resources") above the command
 * deck on mobile. The existing modal/overlay components (TargetSelectionPrompt,
 * CardChoicePanel, ResourcePaymentModal, DiscardPhaseModal,
 * attack-confirmation-overlay) keep their full UI; the intent bar is
 * a thin parallel layer that gives the player a persistent "what am I
 * being asked" reminder even when their attention drifts to the board.
 *
 * Implementation: a MutationObserver watches for prompt elements
 * appearing/disappearing in the DOM and pulls a short summary into
 * the bar. Mobile-only. No Razor changes.
 */

window.intentBar = {
    MOBILE_BREAKPOINT_PX: 1024,

    /*
     * Selectors → label format.
     *
     * Order matters — the first match wins, so put more specific
     * selectors first (e.g. attack confirmation before generic
     * card choice).
     */
    /* M4 fix: '.resource-payment-modal', '.card-choice-panel' and
     * '.discard-phase-modal' never existed in the DOM — the real root
     * classes are below, verified against the components. */
    PROMPT_SELECTORS: [
        { sel: '.attack-confirmation-overlay', label: 'Confirm attack' },
        { sel: '.target-selection-prompt',     label: 'Choose a target' },
        { sel: '.payment-modal-overlay',       label: 'Pay resources' },
        { sel: '.choice-overlay .choice-panel', label: 'Choose a card' },
        { sel: '.discard-overlay',             label: 'Discard from hand' },
        { sel: '.deck-viewer-modal[data-required="true"]', label: 'Review deck' }
    ],

    bar: null,
    labelEl: null,
    detailEl: null,
    observer: null,

    isMobile: function() {
        return window.innerWidth < this.MOBILE_BREAKPOINT_PX;
    },

    initialize: function() {
        this.bar = document.getElementById('intent-bar');
        if (!this.bar) return;

        this.labelEl = this.bar.querySelector('.intent-bar-label');
        this.detailEl = this.bar.querySelector('.intent-bar-detail');

        // First sweep on load in case a prompt is already open.
        this.sync();

        // MutationObserver fires on subtree add/remove and on attribute
        // changes (so toggling display:none also re-triggers).
        this.observer = new MutationObserver(() => {
            // Coalesce bursts with rAF to avoid thrashing on every keystroke.
            if (this._raf) return;
            this._raf = requestAnimationFrame(() => {
                this._raf = null;
                this.sync();
            });
        });

        this.observer.observe(document.body, {
            childList: true,
            subtree: true,
            attributes: true,
            attributeFilter: ['class', 'style', 'aria-hidden']
        });

        // Re-evaluate on viewport changes — desktop hides this layer entirely.
        window.addEventListener('resize', () => this.sync());
    },

    sync: function() {
        if (!this.isMobile()) {
            this.hide();
            return;
        }

        for (const entry of this.PROMPT_SELECTORS) {
            const el = document.querySelector(entry.sel);
            if (el && this.isVisible(el)) {
                this.show(entry.label, this.extractDetail(el));
                return;
            }
        }

        this.hide();
    },

    isVisible: function(el) {
        if (!el) return false;
        if (el.getAttribute('aria-hidden') === 'true') return false;
        const style = window.getComputedStyle(el);
        if (style.display === 'none' || style.visibility === 'hidden') return false;
        const rect = el.getBoundingClientRect();
        return rect.width > 0 && rect.height > 0;
    },

    extractDetail: function(promptEl) {
        // Grab the most player-meaningful text the prompt is showing —
        // the title, header, or a description block — without pulling
        // the entire panel body.
        const candidates = [
            '.attack-title',
            '.prompt-title',
            '.modal-title',
            'h2', 'h3', 'h4'
        ];
        for (const sel of candidates) {
            const t = promptEl.querySelector(sel);
            if (t && t.textContent.trim()) {
                return t.textContent.trim();
            }
        }
        return '';
    },

    show: function(label, detail) {
        if (!this.bar) return;
        if (this.labelEl) this.labelEl.textContent = label;
        if (this.detailEl) {
            this.detailEl.textContent = detail;
            this.detailEl.style.display = detail ? '' : 'none';
        }
        this.bar.classList.add('visible');
        this.bar.setAttribute('aria-hidden', 'false');
    },

    hide: function() {
        if (!this.bar) return;
        this.bar.classList.remove('visible');
        this.bar.setAttribute('aria-hidden', 'true');
    }
};

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', function() {
        intentBar.initialize();
    });
} else {
    intentBar.initialize();
}
