/*
 * PWA bootstrap (Phase 6).
 *
 *   - Registers the service worker.
 *   - Captures `beforeinstallprompt` and surfaces a discreet "Install"
 *     chip so users don't have to dig through the browser menu.
 *   - Watches the online/offline events and shows a reconnect banner
 *     so dropped SignalR connections aren't a silent dead-end.
 */

window.pwa = {
    deferredInstall: null,
    installChipDismissedKey: 'mc-install-dismissed',

    initialize: function() {
        this.registerServiceWorker();
        this.setupInstallPrompt();
        this.setupConnectivityBanner();
    },

    // Local development is the one place the service worker only ever hurts.
    // Blazor asset file names are content-hashed per build, so every rebuild
    // invalidates the runtime cache — but the precached shell (/index.html)
    // keeps being served until the SW's VERSION constant changes. The result
    // is a page built against one set of asset hashes trying to load another:
    // 404s on _framework files, a shell old enough to predate the doctype fix
    // (which drops the page into Quirks Mode), and a half-rendered board.
    // A hard refresh does NOT fix this — the SW intercepts the fetch and
    // answers from its own cache — which makes it a genuinely confusing hour.
    isLocalHost: function() {
        const h = location.hostname;
        return h === 'localhost' || h === '127.0.0.1' || h === '[::1]' || h.endsWith('.localhost');
    },

    registerServiceWorker: function() {
        if (!('serviceWorker' in navigator)) return;

        if (this.isLocalHost()) {
            // Don't register, and clean up anything a previous build left behind
            // so an already-poisoned profile heals itself on the next load.
            this.unregisterServiceWorker('local development');
            return;
        }

        // Wait for window load so SW registration doesn't compete with
        // first paint or the Blazor bootstrap.
        window.addEventListener('load', () => {
            navigator.serviceWorker.register('/service-worker.js')
                .then((reg) => {
                    console.log('[PWA] Service worker registered, scope:', reg.scope);
                })
                .catch((err) => {
                    console.warn('[PWA] Service worker registration failed:', err);
                });
        });
    },

    // Tear down any registered worker and drop its caches. Exposed on window.pwa
    // so it can also be run by hand from the console when a profile is stuck.
    unregisterServiceWorker: function(reason) {
        if (!('serviceWorker' in navigator)) return Promise.resolve(false);

        return navigator.serviceWorker.getRegistrations()
            .then((regs) => Promise.all(regs.map((r) => r.unregister())).then(() => regs.length))
            .then((count) => {
                const dropCaches = ('caches' in window)
                    ? caches.keys().then((keys) => Promise.all(
                        keys.filter((k) => k.startsWith('mc-')).map((k) => caches.delete(k))))
                    : Promise.resolve();

                return dropCaches.then(() => {
                    if (count > 0) {
                        console.log(`[PWA] Unregistered ${count} service worker(s) and cleared caches (${reason}).`
                            + ' Reload once to pick up the current build.');
                    }
                    return count > 0;
                });
            })
            .catch((err) => {
                console.warn('[PWA] Service worker cleanup failed:', err);
                return false;
            });
    },

    setupInstallPrompt: function() {
        if (localStorage.getItem(this.installChipDismissedKey)) return;

        window.addEventListener('beforeinstallprompt', (e) => {
            // Stash the event; we'll trigger it from the install chip.
            e.preventDefault();
            this.deferredInstall = e;
            this.showInstallChip();
        });

        window.addEventListener('appinstalled', () => {
            this.hideInstallChip();
            this.deferredInstall = null;
            localStorage.setItem(this.installChipDismissedKey, '1');
        });
    },

    showInstallChip: function() {
        const chip = document.getElementById('install-chip');
        if (!chip) return;
        chip.classList.add('visible');
        chip.setAttribute('aria-hidden', 'false');

        const installBtn = chip.querySelector('.install-chip-action');
        const dismissBtn = chip.querySelector('.install-chip-dismiss');

        if (installBtn && !installBtn._wired) {
            installBtn._wired = true;
            installBtn.addEventListener('click', async () => {
                if (!this.deferredInstall) return;
                this.deferredInstall.prompt();
                try {
                    await this.deferredInstall.userChoice;
                } catch (err) {
                    // userChoice can reject if the user dismisses by closing
                    // the prompt; treat the same as dismiss.
                }
                this.deferredInstall = null;
                this.hideInstallChip();
            });
        }

        if (dismissBtn && !dismissBtn._wired) {
            dismissBtn._wired = true;
            dismissBtn.addEventListener('click', () => {
                this.hideInstallChip();
                localStorage.setItem(this.installChipDismissedKey, '1');
            });
        }
    },

    hideInstallChip: function() {
        const chip = document.getElementById('install-chip');
        if (!chip) return;
        chip.classList.remove('visible');
        chip.setAttribute('aria-hidden', 'true');
    },

    setupConnectivityBanner: function() {
        const banner = document.getElementById('offline-banner');
        if (!banner) return;

        const apply = () => {
            if (navigator.onLine) {
                banner.classList.remove('visible');
                banner.setAttribute('aria-hidden', 'true');
            } else {
                banner.classList.add('visible');
                banner.setAttribute('aria-hidden', 'false');
            }
        };

        window.addEventListener('online', apply);
        window.addEventListener('offline', apply);
        apply();
    }
};

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', function() {
        pwa.initialize();
    });
} else {
    pwa.initialize();
}
