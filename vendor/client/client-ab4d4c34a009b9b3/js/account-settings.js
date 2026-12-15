// Settings that follow a signed-in account across devices.
//
// Every setting in the app is a localStorage key, written from C#, from the page script in
// index.html or from the other scripts here. Rather than touch each writer, this wraps
// localStorage.setItem/removeItem: a change to a synced key (the list is
// Shared/Models/AccountSettings.cs, handed over by Services/AccountSettingsSync.cs) is pushed
// to the account, debounced. Loaded in <head> before the page script so its writes are seen too.
//
// At start, when signed in, the account's saved values are written into storage before the
// app reads them, and the before-first-paint attributes (theme, motion, mat, card size) are
// re-applied. A key changed in this browser before that happens (a ?labs= or ?ui= link)
// keeps the local value. Signed out, nothing here does anything.
(function () {
  var proto = Storage.prototype;
  var rawSet = proto.setItem, rawRemove = proto.removeItem, rawGet = proto.getItem;

  var keys = null;        // synced keys, once .NET hands them over
  var synced = {};
  var changedEarly = {};  // keys changed in this page before start()
  var ref = null;         // DotNetObjectReference while signed in
  var applying = false;
  var timer = null;

  function isLocal(s) { try { return s === window.localStorage; } catch (e) { return false; } }
  function get(k) { try { return rawGet.call(window.localStorage, k); } catch (e) { return null; } }
  function put(k, v) { try { rawSet.call(window.localStorage, k, v); } catch (e) {} }

  function changed(k) {
    if (applying) return;
    if (!keys) { changedEarly[k] = true; return; }
    if (synced[k] && ref) schedule();
  }

  function snapshot() {
    var o = {};
    if (!keys) return o;
    for (var i = 0; i < keys.length; i++) {
      var v = get(keys[i]);
      if (v !== null) o[keys[i]] = v;
    }
    return o;
  }

  function schedule() {
    clearTimeout(timer);
    timer = setTimeout(flush, 1500);
  }

  function flush() {
    timer = null;
    if (!ref) return;
    try { ref.invokeMethodAsync("Push", JSON.stringify(snapshot())).catch(function () {}); } catch (e) {}
  }

  proto.setItem = function (k, v) {
    var local = isLocal(this);
    var before = local ? rawGet.call(this, k) : null;
    rawSet.call(this, k, v);
    if (local && before !== String(v)) changed(String(k));
  };
  proto.removeItem = function (k) {
    var local = isLocal(this);
    var before = local ? rawGet.call(this, k) : null;
    rawRemove.call(this, k);
    if (local && before !== null) changed(String(k));
  };

  // A pushed change should not wait out the debounce if the tab is closing.
  window.addEventListener("pagehide", function () { if (timer) { clearTimeout(timer); flush(); } });

  // Apply one value the way its own setter would, so the page reflects it without a reload.
  function applyLive(k, v) {
    try {
      if (k === "mc-theme" && window.mcTheme) window.mcTheme.set(v);
      else if (k === "mc-motion" && window.mcMotion) window.mcMotion.set(v);
      else if (k === "mc-mat" && window.mcMat) window.mcMat.set(v);
      else if (k === "mc-cards" && window.mcCards) window.mcCards.set(v);
      else if (k === "mc-card-lang" && window.mcCardLang) window.mcCardLang.set(v);
    } catch (e) {}
  }

  window.mcAccountSettings = {
    // Signed in. syncedKeys: the whitelist. accountJson: the saved settings, or null when the
    // account has none yet. Returns the settings to upload (JSON), or null when the account
    // already matches this browser.
    start: function (dotnetRef, syncedKeys, accountJson) {
      keys = syncedKeys || [];
      synced = {};
      for (var i = 0; i < keys.length; i++) synced[keys[i]] = true;
      ref = dotnetRef;

      var account = null;
      try { account = accountJson ? JSON.parse(accountJson) : null; } catch (e) { account = null; }
      if (!account || typeof account !== "object") return JSON.stringify(snapshot());

      var uiBefore = get("mc-ui");
      applying = true;
      try {
        for (var j = 0; j < keys.length; j++) {
          var k = keys[j];
          if (changedEarly[k]) continue;
          var v = account[k];
          if (typeof v !== "string" || get(k) === v) continue;
          put(k, v);
          applyLive(k, v);
        }
      } finally { applying = false; }

      // The stylesheet set is picked before the app boots, so another UI version needs a reload.
      // After it the stored value matches, so this happens once.
      var uiAfter = get("mc-ui");
      var running = window.mcUi && window.mcUi.current ? window.mcUi.current() : null;
      if (uiAfter !== uiBefore && running && (uiAfter === "v1" ? "v1" : "v2") !== running) {
        location.reload();
        return null;
      }

      var mine = snapshot();
      for (var m in mine) if (account[m] !== mine[m]) return JSON.stringify(mine);
      return null;
    },

    // Push now and resolve once the account has it. A setting that reloads the page (mc-ui)
    // cannot wait out the debounce, or the next load pulls the old value back.
    flushNow: function () {
      clearTimeout(timer);
      timer = null;
      if (!ref) return Promise.resolve();
      try { return ref.invokeMethodAsync("Push", JSON.stringify(snapshot())).catch(function () {}); }
      catch (e) { return Promise.resolve(); }
    },

    // Signed out: stop pushing. What is in storage stays as it is.
    stop: function () {
      clearTimeout(timer);
      timer = null;
      ref = null;
    }
  };
})();
