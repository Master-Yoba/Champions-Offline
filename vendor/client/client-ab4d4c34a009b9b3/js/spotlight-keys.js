// Spotlight (admin preview table): number keys for the numbered buttons it draws.
//
// Any visible, enabled element carrying data-spot-key="1".."9", "Enter" or "Esc" inside a
// Spotlight board is pressed by that key. The innermost open surface owns the keys: an
// open card menu first (it handles its own keys while focused), then a question on the
// table (a target ask over it included), then the table itself. Nothing happens while
// typing in a field.
(function () {
  function visible(el) {
    return !el.disabled && el.getAttribute("aria-disabled") !== "true" && el.getClientRects().length > 0;
  }
  document.addEventListener("keydown", function (e) {
    if (e.defaultPrevented || e.ctrlKey || e.metaKey || e.altKey) return;
    var t = e.target, tag = t && t.tagName ? t.tagName.toLowerCase() : "";
    if (tag === "input" || tag === "textarea" || tag === "select" || (t && t.isContentEditable)) return;
    if (!document.querySelector(".board.is-spotlight")) return;
    // The villain phase playing itself out: any key skips to where it ends.
    var playing = document.querySelector(".board.is-spotlight .tpanel.is-playing");
    if (playing && playing.getClientRects().length && !/^(Shift|Control|Meta|Tab|CapsLock)$/.test(e.key)) {
      e.preventDefault(); playing.click(); return;
    }
    var key = e.key === "Escape" ? "Esc" : e.key;
    if (!/^[1-9]$/.test(key) && key !== "Enter" && key !== "Esc") return;
    // Enter on a focused button already presses that button.
    if (key === "Enter" && (tag === "button" || tag === "a")) return;
    if (document.querySelector(".cmenu")) return;
    // An answer already on its way: a second Enter would land on the same step again.
    if (document.querySelector(".board.is-spotlight .tpanel.is-sent")) { e.preventDefault(); return; }
    // The villain-phase page (TablePanel) is a question on the table too; its strip form over
    // the hand is not, so a payment's Enter/Esc are found at the table.
    var scopes = [".peek--pinned", ".prompt-stage:not(.prompt-stage--waiting)",
                  ".tpanel:not(.tpanel--strip):not(.is-playing)",
                  ".board.is-spotlight > .board__table > .prompt-hint", ".board.is-spotlight"];
    for (var i = 0; i < scopes.length; i++) {
      var root = document.querySelector(scopes[i]);
      // a hint over the table with nothing numbered in it is only a caption
      if (!root || (/prompt-hint/.test(scopes[i]) && !root.querySelector("[data-spot-key]"))) continue;
      var hits = root.querySelectorAll('[data-spot-key="' + key + '"]');
      for (var j = 0; j < hits.length; j++) {
        if (visible(hits[j])) { e.preventDefault(); hits[j].click(); return; }
      }
      // an open question keeps the keys: the table under it is not live
      if (i < scopes.length - 1) return;
    }
  });

  // Releasing Alt after a See-board hold must not hand focus to the browser's menu bar.
  document.addEventListener("keyup", function (e) {
    if (e.key === "Alt" && document.querySelector(".board.is-spotlight")) e.preventDefault();
  });

  // A press on the villain phase page answers at once: the page shows it was taken while
  // the server works (about 0.7 s), instead of looking as if nothing happened. It clears
  // when the page redraws, or after 1.5 s if it never does.
  document.addEventListener("click", function (e) {
    var btn = e.target && e.target.closest && e.target.closest(
      ".board.is-spotlight .tpanel:not(.tpanel--strip) :is(.tpanel__ask .btn, .prompt__option, .resp .btn)");
    if (!btn || btn.disabled) return;
    var page = btn.closest(".tpanel");
    page.classList.add("is-sent");
    btn.classList.add("is-pressed");
    function clear() { obs.disconnect(); clearTimeout(timer); page.classList.remove("is-sent"); btn.classList.remove("is-pressed"); }
    // Anything the board redraws in the page (not our own two classes) means the answer landed.
    var obs = new MutationObserver(function (list) {
      for (var i = 0; i < list.length; i++) {
        var m = list[i];
        if (m.type === "attributes" && m.attributeName === "class" && (m.target === page || m.target === btn)) continue;
        clear(); return;
      }
    });
    obs.observe(page, { subtree: true, childList: true, characterData: true, attributes: true });
    var timer = setTimeout(clear, 1500);
  }, true);
})();
