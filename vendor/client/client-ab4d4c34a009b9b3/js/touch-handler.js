// Marvel Champions Touch Handler
// Provides touch gesture support for mobile devices

window.touchHandler = {
    // Track touch state
    touchState: {
        startX: 0,
        startY: 0,
        startTime: 0,
        element: null,
        isLongPress: false,
        longPressTimer: null
    },
    
    // Initialize touch handlers
    initialize: function() {
        // Prevent default touch behaviors that interfere with the game
        document.addEventListener('touchstart', this.handleTouchStart.bind(this), { passive: false });
        document.addEventListener('touchmove', this.handleTouchMove.bind(this), { passive: false });
        document.addEventListener('touchend', this.handleTouchEnd.bind(this), { passive: false });
        document.addEventListener('touchcancel', this.handleTouchCancel.bind(this), { passive: false });
        
        // Prevent double-tap zoom on game elements
        let lastTouchEnd = 0;
        document.addEventListener('touchend', function(e) {
            const now = Date.now();
            if (now - lastTouchEnd <= 300) {
                e.preventDefault();
            }
            lastTouchEnd = now;
        }, false);
        
        // Add touch-device class to body
        if ('ontouchstart' in window) {
            document.body.classList.add('touch-device');
        }
        
        console.log('Touch handler initialized');
    },
    
    // Handle touch start
    handleTouchStart: function(e) {
        // Only handle single touch
        if (e.touches.length > 1) return;
        
        const touch = e.touches[0];
        const element = document.elementFromPoint(touch.clientX, touch.clientY);
        
        // Store touch state
        this.touchState.startX = touch.clientX;
        this.touchState.startY = touch.clientY;
        this.touchState.startTime = Date.now();
        this.touchState.element = element;
        this.touchState.isLongPress = false;
        
        // Check if element is a card
        const card = element?.closest('.card-display, .hand-card');
        if (card) {
            // Start long press detection (500ms)
            this.touchState.longPressTimer = setTimeout(() => {
                this.touchState.isLongPress = true;
                this.handleLongPress(card);
            }, 500);
            
            // Add visual feedback
            card.classList.add('touch-active');
        }
    },
    
    // Handle touch move
    handleTouchMove: function(e) {
        if (!this.touchState.element) return;
        
        const touch = e.touches[0];
        const deltaX = Math.abs(touch.clientX - this.touchState.startX);
        const deltaY = Math.abs(touch.clientY - this.touchState.startY);
        
        // Cancel long press if moved too far (10px threshold)
        if (deltaX > 10 || deltaY > 10) {
            this.cancelLongPress();
        }
        
        // Handle drag for cards in hand
        const handCard = this.touchState.element.closest('.hand-card');
        if (handCard && (deltaX > 5 || deltaY > 5)) {
            this.handleCardDrag(handCard, touch);
            e.preventDefault();
        }
        
        // Handle horizontal scroll in scrollable containers
        const scrollContainer = this.touchState.element.closest('.hand-cards, .minions-row, .allies-section');
        if (scrollContainer) {
            // Allow native scroll
            return;
        }
        
        // Prevent scroll on other game elements
        const gameElement = this.touchState.element.closest('.game-board');
        if (gameElement) {
            e.preventDefault();
        }
    },
    
    // Handle touch end
    handleTouchEnd: function(e) {
        const element = this.touchState.element;

        // Clear long press timer
        this.cancelLongPress();

        // Remove visual feedback
        const card = element?.closest('.card-display, .hand-card');
        if (card) {
            card.classList.remove('touch-active');
        }

        // No synthetic-click dispatch.
        // Modern mobile browsers fire a native click after touchend on
        // their own. We used to ALSO dispatch via handleTap() here as a
        // workaround for iOS's old 300ms tap delay, but that means every
        // tap delivered TWO click events to Blazor — broken for toggle-
        // style handlers like ToggleCardSelection in the mulligan panel,
        // which would add and immediately remove the card on a single
        // tap. (The bug was dormant on idempotent handlers — context
        // menus, target selection — so it went unnoticed for a while.)
        // handleTap is left defined below in case any caller invokes it
        // directly, just not auto-fired from touchend anymore.

        // Reset state
        this.resetTouchState();
    },
    
    // Handle touch cancel
    handleTouchCancel: function(e) {
        this.cancelLongPress();
        this.resetTouchState();
    },
    
    // Handle tap gesture
    handleTap: function(element) {
        // Simulate click on the element
        const clickEvent = new MouseEvent('click', {
            bubbles: true,
            cancelable: true,
            view: window
        });
        element.dispatchEvent(clickEvent);
    },
    
    // Handle long press gesture
    handleLongPress: function(card) {
        // Trigger card zoom or context menu
        if (card.classList.contains('hand-card')) {
            // Show context menu for hand cards
            this.showCardContextMenu(card);
        } else {
            // Show zoom for other cards
            this.showCardZoom(card);
        }
        
        // Haptic feedback if available
        if (navigator.vibrate) {
            navigator.vibrate(50);
        }
    },
    
    // Handle card drag
    handleCardDrag: function(card, touch) {
        // Visual feedback for drag
        card.style.transform = `translate(${touch.clientX - this.touchState.startX}px, ${touch.clientY - this.touchState.startY}px) scale(1.1)`;
        card.style.zIndex = '1000';
        
        // Check for drop targets
        const dropTarget = document.elementFromPoint(touch.clientX, touch.clientY);
        if (dropTarget && dropTarget !== card) {
            const validTarget = dropTarget.closest('.villain-card, .main-scheme, .minion-card');
            if (validTarget) {
                validTarget.classList.add('drop-hover');
            }
        }
    },
    
    // Show card context menu
    showCardContextMenu: function(card) {
        const event = new CustomEvent('cardlongpress', {
            detail: { card: card },
            bubbles: true
        });
        card.dispatchEvent(event);
    },
    
    // Show card zoom
    showCardZoom: function(card) {
        const event = new CustomEvent('cardzoom', {
            detail: { card: card },
            bubbles: true
        });
        card.dispatchEvent(event);
    },
    
    // Cancel long press
    cancelLongPress: function() {
        if (this.touchState.longPressTimer) {
            clearTimeout(this.touchState.longPressTimer);
            this.touchState.longPressTimer = null;
        }
    },
    
    // Reset touch state
    resetTouchState: function() {
        this.touchState = {
            startX: 0,
            startY: 0,
            startTime: 0,
            element: null,
            isLongPress: false,
            longPressTimer: null
        };
        
        // Clean up any drag styles
        document.querySelectorAll('.hand-card').forEach(card => {
            card.style.transform = '';
            card.style.zIndex = '';
        });
        
        // Remove drop hover states
        document.querySelectorAll('.drop-hover').forEach(el => {
            el.classList.remove('drop-hover');
        });
    },
    
    // Enable swipe gestures for navigation
    enableSwipeNavigation: function() {
        let touchStartX = 0;
        let touchStartY = 0;
        
        document.addEventListener('touchstart', function(e) {
            touchStartX = e.touches[0].clientX;
            touchStartY = e.touches[0].clientY;
        });
        
        document.addEventListener('touchend', function(e) {
            const touchEndX = e.changedTouches[0].clientX;
            const touchEndY = e.changedTouches[0].clientY;
            
            const deltaX = touchEndX - touchStartX;
            const deltaY = touchEndY - touchStartY;
            
            // Detect horizontal swipe (threshold: 50px)
            if (Math.abs(deltaX) > 50 && Math.abs(deltaY) < 30) {
                if (deltaX > 0) {
                    // Swipe right - could open settings
                    const event = new CustomEvent('swiperight');
                    document.dispatchEvent(event);
                } else {
                    // Swipe left - could open game log
                    const event = new CustomEvent('swipeleft');
                    document.dispatchEvent(event);
                }
            }
        });
    },
    
    // Add pinch-to-zoom for cards
    enablePinchZoom: function() {
        let initialDistance = 0;
        let currentScale = 1;
        
        document.addEventListener('touchstart', function(e) {
            if (e.touches.length === 2) {
                initialDistance = Math.hypot(
                    e.touches[0].clientX - e.touches[1].clientX,
                    e.touches[0].clientY - e.touches[1].clientY
                );
            }
        });
        
        document.addEventListener('touchmove', function(e) {
            if (e.touches.length === 2 && initialDistance > 0) {
                const currentDistance = Math.hypot(
                    e.touches[0].clientX - e.touches[1].clientX,
                    e.touches[0].clientY - e.touches[1].clientY
                );
                
                currentScale = currentDistance / initialDistance;
                
                // Find card between fingers
                const centerX = (e.touches[0].clientX + e.touches[1].clientX) / 2;
                const centerY = (e.touches[0].clientY + e.touches[1].clientY) / 2;
                const element = document.elementFromPoint(centerX, centerY);
                const card = element?.closest('.card-display');
                
                if (card && currentScale > 1.5) {
                    // Show zoomed card
                    const event = new CustomEvent('pinchzoom', {
                        detail: { card: card, scale: currentScale },
                        bubbles: true
                    });
                    card.dispatchEvent(event);
                }
            }
        });
    }
};

/*
 * Command deck controller (Phase 2).
 *
 * Marvel Champions mobile collapses the hand to a "peek" by default
 * (CSS handles the layout). This module wires the interactions:
 *
 *   - Tap the top ~28px of the hand area (the grip zone) → toggle.
 *   - Swipe up on the hand area → expand.
 *   - Swipe down on the hand area when expanded → collapse.
 *   - Tap anywhere outside the hand area while expanded → collapse,
 *     so the player isn't trapped staring at their hand.
 *
 * All state lives on `body.deck-expanded`. CSS reacts; the controller
 * is responsible only for owning the class. Desktop viewports never
 * see the class because the CSS rules are mobile-only.
 */
window.commandDeck = {
    GRIP_ZONE_PX: 28,
    SWIPE_THRESHOLD_PX: 32,
    MOBILE_BREAKPOINT_PX: 1024, // includes tablet — desktop is ≥1024 in our CSS

    isMobile: function() {
        return window.innerWidth < this.MOBILE_BREAKPOINT_PX;
    },

    isExpanded: function() {
        return document.body.classList.contains('deck-expanded');
    },

    expand: function() {
        document.body.classList.add('deck-expanded');
    },

    collapse: function() {
        document.body.classList.remove('deck-expanded');
    },

    toggle: function() {
        if (this.isExpanded()) {
            this.collapse();
        } else {
            this.expand();
        }
    },

    initialize: function() {
        // Tap grip → toggle. Swipe inside hand → expand / collapse.
        let startY = 0;
        let startX = 0;
        let startedInHand = false;
        let startedInGrip = false;

        document.addEventListener('touchstart', (e) => {
            if (!this.isMobile()) return;
            const t = e.touches[0];
            const hand = (e.target.closest && e.target.closest('.hand-area')) || null;
            startedInHand = !!hand;
            if (hand) {
                const rect = hand.getBoundingClientRect();
                startedInGrip = (t.clientY - rect.top) <= this.GRIP_ZONE_PX;
                startY = t.clientY;
                startX = t.clientX;
            }
        }, { passive: true });

        document.addEventListener('touchend', (e) => {
            if (!this.isMobile()) return;
            const t = (e.changedTouches && e.changedTouches[0]) || null;
            if (!t) return;

            const dy = t.clientY - startY;
            const dx = t.clientX - startX;
            const movedY = Math.abs(dy);
            const movedX = Math.abs(dx);

            // Tap on the grip zone → toggle.
            if (startedInGrip && movedY < 10 && movedX < 10) {
                this.toggle();
                startedInHand = false;
                startedInGrip = false;
                return;
            }

            // Swipe up inside the hand → expand. Down → collapse.
            if (startedInHand && movedY > this.SWIPE_THRESHOLD_PX && movedY > movedX) {
                if (dy < 0) this.expand();
                else this.collapse();
            }

            startedInHand = false;
            startedInGrip = false;
        }, { passive: true });

        // Outside tap → collapse so the player can dismiss the deck
        // without aiming at the grip.
        document.addEventListener('pointerdown', (e) => {
            if (!this.isMobile() || !this.isExpanded()) return;
            if (e.target.closest && e.target.closest('.hand-area')) return;
            this.collapse();
        });
    }
};

// Auto-initialize when DOM is ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', function() {
        touchHandler.initialize();
        commandDeck.initialize();
    });
} else {
    touchHandler.initialize();
    commandDeck.initialize();
}