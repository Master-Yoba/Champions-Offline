window.animationHelpers = {
    playAnimation: function (elementId, animationClass, duration) {
        const element = document.getElementById(elementId);
        if (!element) {
            console.warn(`Element ${elementId} not found for animation`);
            return;
        }

        // Remove any existing animation classes
        element.classList.remove(animationClass);
        
        // Force reflow to restart animation
        void element.offsetWidth;
        
        // Add the animation class
        element.classList.add(animationClass);

        // Remove class after animation completes (if duration > 0)
        if (duration > 0) {
            setTimeout(() => {
                element.classList.remove(animationClass);
            }, duration);
        }
    },

    showPopup: function (targetElementId, text, popupClass, duration) {
        const targetElement = document.getElementById(targetElementId);
        if (!targetElement) {
            console.warn(`Target element ${targetElementId} not found for popup`);
            return;
        }

        // Create popup element
        const popup = document.createElement('div');
        popup.className = popupClass;
        popup.textContent = text;
        
        // Position popup relative to target
        const rect = targetElement.getBoundingClientRect();
        popup.style.position = 'fixed';
        popup.style.left = `${rect.left + rect.width / 2}px`;
        popup.style.top = `${rect.top}px`;
        popup.style.transform = 'translateX(-50%)';
        popup.style.zIndex = '9999';
        
        document.body.appendChild(popup);

        // Remove popup after animation
        setTimeout(() => {
            popup.remove();
        }, duration);
    },

    // Batch animation for multiple cards
    playSequentialAnimations: async function (animations, delay = 100) {
        for (const anim of animations) {
            this.playAnimation(anim.elementId, anim.className, anim.duration);
            await new Promise(resolve => setTimeout(resolve, delay));
        }
    },

    // Highlight element with glow
    addGlow: function (elementId) {
        const element = document.getElementById(elementId);
        if (element) {
            element.classList.add('glow-animation');
        }
    },

    removeGlow: function (elementId) {
        const element = document.getElementById(elementId);
        if (element) {
            element.classList.remove('glow-animation');
        }
    },

    // Shake effect for invalid actions
    shakeElement: function (elementId) {
        const element = document.getElementById(elementId);
        if (!element) return;

        element.style.animation = 'shake 0.3s';
        setTimeout(() => {
            element.style.animation = '';
        }, 300);
    },
    
    // New enhanced animation methods
    animationSpeed: 1.0,
    
    addPersistentAnimation: function(elementId, animationClass) {
        const element = document.getElementById(elementId);
        if (!element) return;
        
        element.classList.add(animationClass);
    },
    
    removePersistentAnimation: function(elementId, animationClass) {
        const element = document.getElementById(elementId);
        if (!element) return;
        
        element.classList.remove(animationClass);
    },
    
    addClass: function(elementId, className) {
        const element = document.getElementById(elementId);
        if (!element) return;
        
        element.classList.add(className);
    },
    
    removeClass: function(elementId, className) {
        const element = document.getElementById(elementId);
        if (!element) return;
        
        element.classList.remove(className);
    },
    
    showFloatingNumber: function(targetElementId, number, popupClass, x, y) {
        const targetElement = document.getElementById(targetElementId);
        if (!targetElement) return;
        
        const popup = document.createElement('div');
        popup.className = popupClass;
        popup.textContent = number > 0 ? '+' + number : number.toString();
        popup.style.position = 'absolute';
        popup.style.left = x + 'px';
        popup.style.top = y + 'px';
        popup.style.zIndex = '10000';
        
        targetElement.appendChild(popup);
        
        // Remove popup after animation
        setTimeout(() => {
            popup.remove();
        }, 1500 * this.animationSpeed);
    },
    
    showConfetti: function() {
        const colors = ['#ff0000', '#00ff00', '#0000ff', '#ffff00', '#ff00ff', '#00ffff', '#ffa500', '#800080'];
        const confettiCount = 50;
        
        for (let i = 0; i < confettiCount; i++) {
            setTimeout(() => {
                const confetti = document.createElement('div');
                confetti.className = 'confetti';
                confetti.style.backgroundColor = colors[Math.floor(Math.random() * colors.length)];
                confetti.style.left = Math.random() * 100 + '%';
                confetti.style.animationDelay = Math.random() * 0.5 + 's';
                confetti.style.animationDuration = (2 + Math.random() * 2) + 's';
                document.body.appendChild(confetti);
                
                // Remove confetti after animation
                setTimeout(() => {
                    confetti.remove();
                }, 4000);
            }, i * 50);
        }
    },
    
    setAnimationSpeed: function(speed) {
        this.animationSpeed = speed;
        document.documentElement.style.setProperty('--animation-speed', speed);
    },
    
    preloadAnimations: function() {
        // Force browser to parse all animation keyframes
        const testDiv = document.createElement('div');
        testDiv.style.position = 'absolute';
        testDiv.style.visibility = 'hidden';
        testDiv.style.width = '1px';
        testDiv.style.height = '1px';
        document.body.appendChild(testDiv);
        
        const animationClasses = [
            'card-play-animation', 'draw-animation', 'discard-animation',
            'exhaust-animation', 'ready-animation', 'attack-animation',
            'phase-transition', 'boost-reveal-animation', 'encounter-reveal-animation',
            'surge-animation', 'threat-animation', 'flip-animation',
            'resource-animation', 'status-animation', 'minion-spawn-animation',
            'scheme-advance-animation', 'victory-animation', 'defeat-animation',
            'victory-burst', 'defeat-fade', 'turn-indicator', 'combo-animation',
            'upgrade-animation', 'crisis-animation', 'glow-animation'
        ];
        
        animationClasses.forEach(className => {
            testDiv.classList.add(className);
            void testDiv.offsetWidth; // Force reflow
            testDiv.classList.remove(className);
        });
        
        setTimeout(() => {
            testDiv.remove();
        }, 100);
    },
    
    // Particle effects for special moments
    createParticleExplosion: function(x, y, color, count) {
        for (let i = 0; i < count; i++) {
            const particle = document.createElement('div');
            particle.style.position = 'fixed';
            particle.style.width = '4px';
            particle.style.height = '4px';
            particle.style.backgroundColor = color;
            particle.style.borderRadius = '50%';
            particle.style.left = x + 'px';
            particle.style.top = y + 'px';
            particle.style.pointerEvents = 'none';
            particle.style.zIndex = '10000';
            
            const angle = (Math.PI * 2 / count) * i;
            const velocity = 100 + Math.random() * 100;
            const lifetime = 1000 + Math.random() * 500;
            
            document.body.appendChild(particle);
            
            let startTime = Date.now();
            
            const animate = () => {
                const elapsed = Date.now() - startTime;
                const progress = elapsed / lifetime;
                
                if (progress >= 1) {
                    particle.remove();
                    return;
                }
                
                const distance = velocity * progress;
                const opacity = 1 - progress;
                
                particle.style.transform = `translate(${Math.cos(angle) * distance}px, ${Math.sin(angle) * distance + progress * 100}px)`;
                particle.style.opacity = opacity;
                
                requestAnimationFrame(animate);
            };
            
            requestAnimationFrame(animate);
        }
    },
    
    // Screen shake effect for big impacts
    shakeScreen: function(intensity, duration) {
        const body = document.body;
        const originalTransform = body.style.transform;
        let startTime = Date.now();
        
        const shake = () => {
            const elapsed = Date.now() - startTime;
            
            if (elapsed >= duration) {
                body.style.transform = originalTransform;
                return;
            }
            
            const x = (Math.random() - 0.5) * intensity;
            const y = (Math.random() - 0.5) * intensity;
            
            body.style.transform = `translate(${x}px, ${y}px)`;
            
            requestAnimationFrame(shake);
        };
        
        requestAnimationFrame(shake);
    },
    
    // Highlight element with glow
    highlightElement: function(elementId, color, duration) {
        const element = document.getElementById(elementId);
        if (!element) return;
        
        const originalBoxShadow = element.style.boxShadow;
        element.style.boxShadow = `0 0 20px ${color}, 0 0 40px ${color}`;
        element.style.transition = 'box-shadow 0.3s ease-in-out';
        
        setTimeout(() => {
            element.style.boxShadow = originalBoxShadow;
        }, duration);
    }
};

// Add shake animation CSS dynamically
(function() {
    const style = document.createElement('style');
    style.textContent = `
        @keyframes shake {
            0%, 100% { transform: translateX(0); }
            25% { transform: translateX(-5px); }
            75% { transform: translateX(5px); }
        }
    `;
    document.head.appendChild(style);
})();