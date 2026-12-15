// Game Log Helper Functions
window.scrollToBottom = function(elementId) {
    const element = document.getElementById(elementId);
    if (element) {
        element.scrollTop = element.scrollHeight;
    }
};

// Keep a live list pinned to its newest row — but never yank the view away from someone who
// has deliberately scrolled up to re-read an earlier one. Takes the element itself, because
// the caller holds a Blazor ElementReference rather than an id.
window.stickToBottom = function (element, force, slackPx) {
    if (!element) return;
    // force: the first paint of an already-long list (a phase resumed or re-rendered from
    // scratch) opens at the top, where the sticky test would decline to move and strand the
    // reader at beat one.
    if (force) {
        element.scrollTop = element.scrollHeight;
        return;
    }
    const slack = typeof slackPx === 'number' ? slackPx : 56;
    const distanceFromBottom = element.scrollHeight - element.scrollTop - element.clientHeight;
    if (distanceFromBottom <= slack) {
        element.scrollTop = element.scrollHeight;
    }
};

window.scrollToElement = function(elementId) {
    const element = document.getElementById(elementId);
    if (element) {
        element.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }
};

// Scroll a field into view and put the cursor in it (a card far down the Play page sending
// the player back to the shared deck box).
window.scrollToAndFocus = function(elementId) {
    const element = document.getElementById(elementId);
    if (element) {
        element.scrollIntoView({ behavior: 'smooth', block: 'center' });
        element.focus({ preventScroll: true });
    }
};