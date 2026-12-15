// Drag to rearrange cards within a play-area zone (PermanentZones.razor).
//
// The browser only fires "drop" on a target that cancelled "dragover". Blazor's
// @ondragover:preventDefault never ran here: with no @ondragover handler Blazor attaches no
// dragover listener at all, so no drop ever arrived and every drag snapped back. Cancelling
// it here, per event, also avoids a Blazor render on each of the dozens of dragover events a
// drag fires. Firefox will not start a drag without data, so dragstart sets some.
(function () {
    function zoneCard(e) {
        return e.target && e.target.closest ? e.target.closest('.zone__card[draggable="true"], .hand__card[draggable="true"]') : null;
    }
    document.addEventListener('dragstart', function (e) {
        if (zoneCard(e) && e.dataTransfer) {
            e.dataTransfer.effectAllowed = 'move';
            try { e.dataTransfer.setData('text/plain', ''); } catch (_) { }
        }
    });
    document.addEventListener('dragover', function (e) {
        if (zoneCard(e)) {
            e.preventDefault();
            if (e.dataTransfer) e.dataTransfer.dropEffect = 'move';
        }
    });
    // A card's art is an image: an uncancelled drop on it lets the browser open the image.
    document.addEventListener('drop', function (e) {
        if (zoneCard(e)) e.preventDefault();
    });
})();
