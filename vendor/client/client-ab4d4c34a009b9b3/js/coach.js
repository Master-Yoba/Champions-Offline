// Learn-to-play coach: a ring drawn around the part of the board a lesson is about.
// Fixed-position and pointer-events:none, so it never takes a click from the board.
// It follows its target (a layout shift, a scroll, a resize) by re-measuring on a timer;
// the board moves rarely and the ring is one element, so a timer is cheaper than observers.
window.mcCoach = (function () {
    let ring = null;
    let selector = null;
    let timer = null;

    // On screen, not merely laid out: the arena's log rail is a drawer slid off the right
    // edge, so its End turn had a size, was picked, and the coach parked itself over the
    // bar's End turn - the button the lesson was asking the player to press.
    function visible(el) {
        const r = el.getBoundingClientRect();
        return r.width > 0 && r.height > 0
            && r.right > 0 && r.bottom > 0 && r.left < window.innerWidth && r.top < window.innerHeight
            && getComputedStyle(el).visibility !== "hidden";
    }

    // "a || b": a, if any of it is on screen, else b. The same control lives in two places
    // by width (End turn is in the rail on a wide screen and in the bar below it).
    function target() {
        if (!selector) return null;
        for (const sel of selector.split("||")) {
            for (const el of document.querySelectorAll(sel.trim())) if (visible(el)) return el;
        }
        return null;
    }

    // The coach card sits beside what it is talking about, never on it: to the right of
    // the target, else left, above or below, whichever fits on screen first. With nothing
    // to point at (or on a phone, where CSS docks it to the top) it keeps its CSS spot.
    function placeCoach(r) {
        const coach = document.querySelector(".coach:not(.is-min)");
        if (!coach) return;
        if (!r || window.innerWidth <= 700) {
            coach.style.left = coach.style.top = coach.style.bottom = "";
            return;
        }
        const gap = 18, edge = 12;
        const w = coach.offsetWidth, h = coach.offsetHeight;
        const vw = window.innerWidth, vh = window.innerHeight;
        const clampY = y => Math.max(edge, Math.min(y, vh - h - edge));
        const clampX = x => Math.max(edge, Math.min(x, vw - w - edge));
        const options = [
            { x: r.right + gap, y: clampY(r.top), fits: r.right + gap + w <= vw - edge },
            { x: r.left - gap - w, y: clampY(r.top), fits: r.left - gap - w >= edge },
            { x: clampX(r.left), y: r.top - gap - h, fits: r.top - gap - h >= edge },
            { x: clampX(r.left), y: r.bottom + gap, fits: r.bottom + gap + h <= vh - edge },
        ];
        // Nothing fits cleanly (a target as big as the table): take whichever spot covers
        // the least of it, never the default corner, which can sit right on the target.
        const overlap = o => {
            const x = Math.max(edge, Math.min(o.x, vw - w - edge)), y = Math.max(edge, Math.min(o.y, vh - h - edge));
            return Math.max(0, Math.min(x + w, r.right) - Math.max(x, r.left))
                 * Math.max(0, Math.min(y + h, r.bottom) - Math.max(y, r.top));
        };
        const pick = options.find(o => o.fits)
            ?? options.map(o => ({ ...o, x: clampX(o.x), y: clampY(o.y) }))
                      .sort((a, b) => overlap(a) - overlap(b))[0];
        coach.style.left = pick.x + "px";
        coach.style.top = pick.y + "px";
        coach.style.bottom = "auto";
    }

    function place() {
        const el = target();
        if (!el) { if (ring) ring.style.opacity = "0"; placeCoach(null); return; }
        if (!ring) {
            ring = document.createElement("div");
            ring.className = "coach-ring";
            ring.setAttribute("aria-hidden", "true");
            document.body.appendChild(ring);
        }
        const r = el.getBoundingClientRect();
        const pad = 6;
        ring.style.left = (r.left - pad) + "px";
        ring.style.top = (r.top - pad) + "px";
        ring.style.width = (r.width + pad * 2) + "px";
        ring.style.height = (r.height + pad * 2) + "px";
        ring.style.opacity = "1";
        placeCoach(r);
    }

    return {
        // The first-turn guide's device class (FirstTurnGuide.razor) reads the viewport width.
        width() { return window.innerWidth; },
        spot(sel) {
            if (sel === selector) { place(); return; }
            selector = sel || null;
            if (!selector) { this.clear(); placeCoach(null); return; }
            place();
            if (!timer) {
                timer = setInterval(place, 300);
                window.addEventListener("resize", place);
                window.addEventListener("scroll", place, true);
            }
        },
        clear() {
            selector = null;
            if (timer) {
                clearInterval(timer);
                timer = null;
                window.removeEventListener("resize", place);
                window.removeEventListener("scroll", place, true);
            }
            if (ring) { ring.remove(); ring = null; }
        }
    };
})();
