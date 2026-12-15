// Card language: show official card images in another language where a community server
// carries them. Today that is Italian, hosted by Nickfilth (the same server DragnCards uses),
// laid out as official/<CODE>.jpg, code upper-cased.
//
// Every card image in the app is an <img> whose address ends in the card code, in
// /images/cards. Rather than thread a language through every component, this
// swaps those addresses in place as they appear. A card the server does not carry (custom
// heroes, a pack not uploaded yet) fails to load and goes straight back to the English image,
// and is remembered so it is not asked for again this session.
//
// Off (English) changes nothing. Stored per browser, like the theme.
(function () {
  var KEY = "mc-card-lang";
  var SERVERS = {
    it: "https://carte-marvel-championslcg.s3.eu-north-1.amazonaws.com/official/"
  };
  // The app's own copies of official cards (5-digit code, optional side letter).
  // Alt art lives under /images/cards/alt/ and is never matched.
  var LOCAL = /\/images\/cards\/(\d{5}[A-Za-z]?)\.(?:webp|jpg|jpeg|png)$/;
  var missing = {};

  function read() { try { return localStorage.getItem(KEY) || "en"; } catch (e) { return "en"; } }
  function store(v) { try { localStorage.setItem(KEY, v); } catch (e) {} }

  var lang = read();
  if (!SERVERS[lang]) lang = "en";

  function codeOf(src) {
    if (!src) return null;
    var m = LOCAL.exec(src.split("?")[0]);
    return m ? m[1].toUpperCase() : null;
  }

  function onError() {
    var img = this;
    var original = img.getAttribute("data-mc-en");
    if (!original) return;
    var code = codeOf(original);
    if (code) missing[code] = true;
    img.removeEventListener("error", onError);
    img.removeAttribute("data-mc-en");
    img.setAttribute("src", original);
  }

  function translate(img) {
    if (lang === "en" || !img || img.tagName !== "IMG") return;
    var src = img.getAttribute("src");
    if (!src || img.getAttribute("data-mc-en") === src) return;
    if (src.indexOf(SERVERS[lang]) === 0) return;
    var code = codeOf(src);
    if (!code || missing[code]) return;
    img.setAttribute("data-mc-en", src);
    img.addEventListener("error", onError);
    img.setAttribute("src", SERVERS[lang] + code + ".jpg");
  }

  function restore(img) {
    var original = img.getAttribute("data-mc-en");
    if (!original) return;
    img.removeEventListener("error", onError);
    img.removeAttribute("data-mc-en");
    img.setAttribute("src", original);
  }

  function sweep(root) {
    if (lang === "en" || !root) return;
    if (root.tagName === "IMG") { translate(root); return; }
    if (root.querySelectorAll) {
      var imgs = root.querySelectorAll("img");
      for (var i = 0; i < imgs.length; i++) translate(imgs[i]);
    }
  }

  // Blazor rewrites src on re-render (a card flips, a zone redraws), so attribute changes are
  // watched as well as new nodes. Our own swap sets data-mc-en first, which translate() reads to
  // skip it; a Blazor re-render that sets the English address again is swapped again.
  var observer = new MutationObserver(function (mutations) {
    if (lang === "en") return;
    for (var i = 0; i < mutations.length; i++) {
      var m = mutations[i];
      if (m.type === "attributes") {
        var img = m.target;
        var src = img.getAttribute("src");
        // A re-render to a different card clears the old swap before judging the new address.
        if (img.getAttribute("data-mc-en") && src && src.indexOf(SERVERS[lang]) !== 0) {
          img.removeEventListener("error", onError);
          img.removeAttribute("data-mc-en");
        }
        translate(img);
      } else {
        for (var j = 0; j < m.addedNodes.length; j++) sweep(m.addedNodes[j]);
      }
    }
  });

  function start() {
    observer.observe(document.documentElement, { subtree: true, childList: true, attributes: true, attributeFilter: ["src"] });
    sweep(document.body);
  }
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", start);
  else start();

  window.mcCardLang = {
    get: function () { return lang; },
    set: function (v) {
      v = SERVERS[v] ? v : "en";
      store(v);
      if (v === lang) return v;
      var imgs = document.querySelectorAll("img[data-mc-en]");
      for (var i = 0; i < imgs.length; i++) restore(imgs[i]);
      lang = v;
      sweep(document.body);
      return v;
    }
  };
})();
