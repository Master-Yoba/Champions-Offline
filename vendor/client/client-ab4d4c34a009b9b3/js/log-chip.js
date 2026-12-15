/*
 * Game log chip (Phase 5).
 *
 * Marvel Champions is interruption-heavy — players constantly need to
 * verify "what just triggered, where did that threat come from, did I
 * already resolve boost." Hiding the log on mobile (the prior default
 * carried over from the original mobile CSS) destroys that audit
 * trail.
 *
 * Re-surface it on mobile as a compact pulsing chip above the command
 * deck that shows the most recent event. Tap to expand into a
 * scrollable timeline overlay; tap an entry or the backdrop to close.
 *
 * Pulls entries from any existing .log-entry node in the DOM — works
 * with the existing GameLog / GameLogViewer / ControlBar log surfaces
 * without touching them.
 */

window.logChip = {
    MOBILE_BREAKPOINT_PX: 1024,
    MAX_TIMELINE_ENTRIES: 50,

    chip: null,
    chipText: null,
    timeline: null,
    timelineList: null,
    isOpen: false,
    observer: null,
    lastSeenText: '',

    isMobile: function() {
        return window.innerWidth < this.MOBILE_BREAKPOINT_PX;
    },

    initialize: function() {
        this.chip = document.getElementById('log-chip');
        this.timeline = document.getElementById('log-timeline');
        if (!this.chip || !this.timeline) return;

        this.chipText = this.chip.querySelector('.log-chip-text');
        this.timelineList = this.timeline.querySelector('.log-timeline-list');

        this.chip.addEventListener('click', () => this.toggle());

        // Tap on backdrop (anywhere outside the timeline panel) → close.
        this.timeline.addEventListener('click', (e) => {
            if (e.target === this.timeline) this.close();
        });

        this.observer = new MutationObserver(() => {
            if (this._raf) return;
            this._raf = requestAnimationFrame(() => {
                this._raf = null;
                this.sync();
            });
        });

        this.observer.observe(document.body, {
            childList: true,
            subtree: true,
            characterData: true
        });

        // Initial state in case entries exist before the observer attaches.
        this.sync();
        window.addEventListener('resize', () => this.sync());
    },

    sync: function() {
        if (!this.isMobile()) {
            this.chip.classList.remove('visible');
            this.chip.setAttribute('aria-hidden', 'true');
            if (this.isOpen) this.close();
            return;
        }

        const entries = this.collectEntries();
        if (entries.length === 0) {
            this.chip.classList.remove('visible');
            this.chip.setAttribute('aria-hidden', 'true');
            return;
        }

        const latest = entries[entries.length - 1].text;
        if (latest && latest !== this.lastSeenText) {
            this.lastSeenText = latest;
            if (this.chipText) this.chipText.textContent = latest;
            this.chip.classList.add('visible');
            this.chip.setAttribute('aria-hidden', 'false');
            this.flashUpdate();
        }

        if (this.isOpen) this.renderTimeline(entries);
    },

    collectEntries: function() {
        // Dedupe by (text + index) so multiple log surfaces (ControlBar,
        // GameLog, ActionPanel) emitting the same entries don't double-up.
        const nodes = document.querySelectorAll('.log-entry');
        const seen = new Set();
        const out = [];
        for (const node of nodes) {
            const text = node.textContent.replace(/\s+/g, ' ').trim();
            if (!text || text.length < 2) continue;
            if (seen.has(text)) continue;
            seen.add(text);
            const isImportant = node.classList.contains('important');
            out.push({ text, isImportant });
        }
        return out.slice(-this.MAX_TIMELINE_ENTRIES);
    },

    renderTimeline: function(entries) {
        if (!this.timelineList) return;
        // Newest first.
        const html = entries.slice().reverse().map((e) => {
            const cls = e.isImportant ? 'log-timeline-entry important' : 'log-timeline-entry';
            // Naive escape — entries are plain text and we're feeding them
            // back into innerText below, not HTML, but keep belt+braces.
            const text = e.text.replace(/[&<>"']/g, (c) => ({
                '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
            }[c]));
            return `<li class="${cls}">${text}</li>`;
        }).join('');
        this.timelineList.innerHTML = html;
    },

    flashUpdate: function() {
        this.chip.classList.remove('flash');
        // Force reflow so the animation restarts.
        void this.chip.offsetWidth;
        this.chip.classList.add('flash');
    },

    open: function() {
        this.isOpen = true;
        this.timeline.classList.add('open');
        this.timeline.setAttribute('aria-hidden', 'false');
        this.renderTimeline(this.collectEntries());
    },

    close: function() {
        this.isOpen = false;
        this.timeline.classList.remove('open');
        this.timeline.setAttribute('aria-hidden', 'true');
    },

    toggle: function() {
        if (this.isOpen) this.close();
        else this.open();
    }
};

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', function() {
        logChip.initialize();
    });
} else {
    logChip.initialize();
}
