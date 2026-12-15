window.cardPreview = {
    dotNetRef: null,
    container: null,
    currentCard: null,
    hideTimeout: null,
    isVisible: false,
    
    initialize: function(dotNetReference) {
        this.dotNetRef = dotNetReference;
        this.container = document.getElementById('card-preview-container');
        
        // Set up global hover listeners
        this.setupHoverListeners();
    },
    
    setupHoverListeners: function() {
        // Add hover listeners to all card elements
        document.addEventListener('mouseenter', (e) => {
            const cardElement = e.target.closest('[data-card-id]');
            if (cardElement && !cardElement.classList.contains('no-preview')) {
                this.handleCardHover(cardElement, e);
            }
        }, true);
        
        document.addEventListener('mouseleave', (e) => {
            const cardElement = e.target.closest('[data-card-id]');
            if (cardElement && this.currentCard === cardElement) {
                this.scheduleHide();
            }
        }, true);
        
        // Keep preview visible when hovering over it
        if (this.container) {
            this.container.addEventListener('mouseenter', () => {
                this.cancelHide();
            });
            
            this.container.addEventListener('mouseleave', () => {
                this.scheduleHide();
            });
        }
        
        // Touch support for mobile
        document.addEventListener('touchstart', (e) => {
            const cardElement = e.target.closest('[data-card-id]');
            if (cardElement && !cardElement.classList.contains('no-preview')) {
                e.preventDefault();
                this.handleCardTouch(cardElement, e.touches[0]);
            }
        });
    },
    
    handleCardHover: function(cardElement, event) {
        // Cancel any pending hide
        this.cancelHide();
        
        // Don't show if already showing for this card
        if (this.currentCard === cardElement && this.isVisible) {
            return;
        }
        
        this.currentCard = cardElement;
        
        // Get card data
        const cardData = this.getCardData(cardElement);
        if (!cardData) return;
        
        // Calculate position
        const rect = cardElement.getBoundingClientRect();
        const position = this.calculatePosition(rect, event);
        
        // Delay showing to prevent flashing on quick mouse movements
        setTimeout(() => {
            if (this.currentCard === cardElement) {
                this.showPreviewAtPosition(cardData, position.x, position.y, false);
            }
        }, 200);
    },
    
    handleCardTouch: function(cardElement, touch) {
        // Toggle preview on touch
        if (this.currentCard === cardElement && this.isVisible) {
            this.hide();
        } else {
            this.currentCard = cardElement;
            const cardData = this.getCardData(cardElement);
            if (cardData) {
                const position = this.calculatePosition(cardElement.getBoundingClientRect(), touch);
                this.showPreviewAtPosition(cardData, position.x, position.y, true);
            }
        }
    },
    
    getCardData: function(cardElement) {
        // Extract card data from element attributes or dataset
        const cardId = cardElement.dataset.cardId;
        const cardName = cardElement.dataset.cardName || cardElement.title || cardElement.alt;
        const cardType = cardElement.dataset.cardType;
        const cardCost = cardElement.dataset.cardCost;
        const cardText = cardElement.dataset.cardText;
        const cardAspect = cardElement.dataset.cardAspect;
        
        // Build card DTO
        return {
            Id: cardId,
            Name: cardName,
            CardType: cardType,
            Cost: cardCost ? parseInt(cardCost) : null,
            Text: cardText,
            Aspect: cardAspect,
            ImageUrl: cardElement.querySelector('img')?.src,
            Attack: cardElement.dataset.cardAttack ? parseInt(cardElement.dataset.cardAttack) : null,
            Thwart: cardElement.dataset.cardThwart ? parseInt(cardElement.dataset.cardThwart) : null,
            Defense: cardElement.dataset.cardDefense ? parseInt(cardElement.dataset.cardDefense) : null,
            Recovery: cardElement.dataset.cardRecovery ? parseInt(cardElement.dataset.cardRecovery) : null,
            HitPoints: cardElement.dataset.cardHitpoints ? parseInt(cardElement.dataset.cardHitpoints) : null,
            Traits: cardElement.dataset.cardTraits ? cardElement.dataset.cardTraits.split(',') : [],
            Tags: cardElement.dataset.cardTags ? cardElement.dataset.cardTags.split(',') : [],
            FlavorText: cardElement.dataset.cardFlavor,
            MarvelCdbId: cardElement.dataset.marvelcdbId
        };
    },
    
    calculatePosition: function(rect, mouseEvent) {
        const previewWidth = 600;
        const previewHeight = 400;
        const offset = 20;
        const viewportWidth = window.innerWidth;
        const viewportHeight = window.innerHeight;
        
        let x = rect.right + offset;
        let y = rect.top;
        
        // If preview would go off right edge, show on left
        if (x + previewWidth > viewportWidth) {
            x = rect.left - previewWidth - offset;
        }
        
        // If preview would go off left edge, show above/below
        if (x < 0) {
            x = Math.max(offset, Math.min(viewportWidth - previewWidth - offset, mouseEvent.clientX - previewWidth / 2));
            y = rect.bottom + offset;
        }
        
        // If preview would go off bottom, adjust up
        if (y + previewHeight > viewportHeight) {
            y = Math.max(offset, viewportHeight - previewHeight - offset);
        }
        
        // For mobile, center horizontally
        if (window.innerWidth <= 768) {
            x = (viewportWidth - Math.min(previewWidth, viewportWidth * 0.9)) / 2;
            y = Math.max(offset, Math.min(viewportHeight - previewHeight - offset, mouseEvent.clientY - previewHeight / 2));
        }
        
        return { x, y };
    },
    
    showPreviewAtPosition: async function(cardData, x, y, showActions) {
        if (this.dotNetRef) {
            await this.dotNetRef.invokeMethodAsync('ShowPreview', cardData, x, y, showActions);
        }
    },
    
    show: function(x, y) {
        if (this.container) {
            this.container.style.left = x + 'px';
            this.container.style.top = y + 'px';
            this.container.style.display = 'block';
            this.isVisible = true;
            
            // Add animation
            this.container.classList.remove('fade-out');
            this.container.classList.add('fade-in');
        }
    },
    
    hide: function() {
        if (this.container && this.isVisible) {
            this.container.classList.remove('fade-in');
            this.container.classList.add('fade-out');
            
            setTimeout(() => {
                if (this.container) {
                    this.container.style.display = 'none';
                    this.isVisible = false;
                    this.currentCard = null;
                }
            }, 200);
        }
    },
    
    scheduleHide: function() {
        this.cancelHide();
        this.hideTimeout = setTimeout(() => {
            this.hide();
        }, 300);
    },
    
    cancelHide: function() {
        if (this.hideTimeout) {
            clearTimeout(this.hideTimeout);
            this.hideTimeout = null;
        }
    },
    
    // Quick action handlers
    triggerPlay: function(cardId) {
        const event = new CustomEvent('card-preview-play', { detail: { cardId } });
        window.dispatchEvent(event);
    },
    
    triggerDiscard: function(cardId) {
        const event = new CustomEvent('card-preview-discard', { detail: { cardId } });
        window.dispatchEvent(event);
    },
    
    // Enhanced preview for specific card types
    showEnhancedPreview: function(cardElement) {
        const cardData = this.getCardData(cardElement);
        
        // Add special effects based on card type
        if (cardData.CardType === 'hero') {
            this.addHeroGlow(cardElement);
        } else if (cardData.CardType === 'villain') {
            this.addVillainPulse(cardElement);
        } else if (cardData.Tags?.includes('unique')) {
            this.addUniqueShine(cardElement);
        }
    },
    
    addHeroGlow: function(element) {
        element.classList.add('hero-glow');
        setTimeout(() => element.classList.remove('hero-glow'), 2000);
    },
    
    addVillainPulse: function(element) {
        element.classList.add('villain-pulse');
        setTimeout(() => element.classList.remove('villain-pulse'), 2000);
    },
    
    addUniqueShine: function(element) {
        element.classList.add('unique-shine');
        setTimeout(() => element.classList.remove('unique-shine'), 2000);
    }
};

// Add CSS for preview animations
(function() {
    const style = document.createElement('style');
    style.textContent = `
        .fade-in {
            animation: fadeIn 0.2s ease-out forwards;
        }

        .fade-out {
            animation: fadeOut 0.2s ease-out forwards;
        }

        @keyframes fadeIn {
            from {
                opacity: 0;
                transform: scale(0.95);
            }
            to {
                opacity: 1;
                transform: scale(1);
            }
        }

        @keyframes fadeOut {
            from {
                opacity: 1;
                transform: scale(1);
            }
            to {
                opacity: 0;
                transform: scale(0.95);
            }
        }

        .hero-glow {
            box-shadow: 0 0 20px rgba(255, 215, 0, 0.8) !important;
        }

        .villain-pulse {
            animation: villainPulse 1s ease-in-out infinite;
        }

        @keyframes villainPulse {
            0%, 100% {
                box-shadow: 0 0 10px rgba(139, 0, 0, 0.5);
            }
            50% {
                box-shadow: 0 0 30px rgba(139, 0, 0, 1);
            }
        }

        .unique-shine {
            background: linear-gradient(45deg, transparent 30%, rgba(255,255,255,0.5) 50%, transparent 70%);
            background-size: 200% 200%;
            animation: shine 2s linear;
        }

        @keyframes shine {
            0% {
                background-position: 200% 0;
            }
            100% {
                background-position: -200% 0;
            }
        }

        /* Ensure cards are hoverable */
        [data-card-id] {
            cursor: pointer;
            transition: transform 0.2s ease;
        }

        [data-card-id]:hover {
            transform: translateY(-2px);
            z-index: 100;
        }
    `;
    document.head.appendChild(style);
})();