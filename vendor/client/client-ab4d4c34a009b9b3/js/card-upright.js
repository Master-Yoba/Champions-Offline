// Schemes are landscape cards, but some scans are stored portrait (the card turned on its
// side). Every place that draws a scheme sizes a landscape box, so such a scan showed up
// sideways. Called from the image's onload: a portrait scan is redrawn turned a quarter
// clockwise and swapped in, and every layout gets a landscape picture.
window.mcUpright = function (img) {
    if (!img || img.src.startsWith('data:')) return;         // already turned
    if (!(img.naturalHeight > img.naturalWidth)) return;      // landscape: nothing to do
    try {
        const c = document.createElement('canvas');
        c.width = img.naturalHeight;
        c.height = img.naturalWidth;
        const ctx = c.getContext('2d');
        ctx.translate(c.width, 0);
        ctx.rotate(Math.PI / 2);
        ctx.drawImage(img, 0, 0);
        img.src = c.toDataURL('image/webp', 0.92);
    } catch (e) {
        // A cross-origin scan taints the canvas; it stays as it is.
    }
};
