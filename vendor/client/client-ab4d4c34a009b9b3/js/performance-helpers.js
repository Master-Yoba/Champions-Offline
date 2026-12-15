// Performance monitoring and optimization helpers

window.performanceHelpers = {
    // Frame rate monitoring
    frameRateData: {
        lastTime: performance.now(),
        frames: 0,
        fps: 60
    },
    
    // Initialize performance monitoring
    initialize: function() {
        // Start frame rate monitoring
        this.monitorFrameRate();
        
        // Monitor memory if available
        if (performance.memory) {
            setInterval(() => this.checkMemoryPressure(), 30000);
        }
        
        console.log('Performance monitoring initialized');
    },
    
    // Get device information
    getDeviceInfo: function() {
        const info = {
            isMobile: /Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini/i.test(navigator.userAgent),
            deviceMemory: navigator.deviceMemory || 4,
            hardwareConcurrency: navigator.hardwareConcurrency || 4,
            connectionType: this.getConnectionType(),
            prefersReducedMotion: window.matchMedia('(prefers-reduced-motion: reduce)').matches,
            screenResolution: window.devicePixelRatio || 1
        };
        
        return info;
    },
    
    // Get network connection type
    getConnectionType: function() {
        const connection = navigator.connection || navigator.mozConnection || navigator.webkitConnection;
        if (connection) {
            // Return effective type (slow-2g, 2g, 3g, 4g)
            return connection.effectiveType || '4g';
        }
        return '4g'; // Default to good connection
    },
    
    // Monitor frame rate
    monitorFrameRate: function() {
        const now = performance.now();
        const delta = now - this.frameRateData.lastTime;
        
        this.frameRateData.frames++;
        
        // Calculate FPS every second
        if (delta >= 1000) {
            this.frameRateData.fps = Math.round((this.frameRateData.frames * 1000) / delta);
            this.frameRateData.frames = 0;
            this.frameRateData.lastTime = now;
            
            // Log if FPS is low
            if (this.frameRateData.fps < 30) {
                console.warn(`Low FPS detected: ${this.frameRateData.fps}`);
            }
        }
        
        requestAnimationFrame(() => this.monitorFrameRate());
    },
    
    // Get current frame rate
    getFrameRate: function() {
        return this.frameRateData.fps;
    },
    
    // Get memory usage
    getMemoryUsage: function() {
        if (performance.memory) {
            return performance.memory.usedJSHeapSize;
        }
        return 0;
    },
    
    // Check for memory pressure
    checkMemoryPressure: function() {
        if (performance.memory) {
            const used = performance.memory.usedJSHeapSize;
            const limit = performance.memory.jsHeapSizeLimit;
            const usage = (used / limit) * 100;
            
            if (usage > 90) {
                console.warn(`High memory usage: ${usage.toFixed(1)}%`);
                this.clearCaches();
            }
        }
    },
    
    // Clear caches and unused resources
    clearCaches: function() {
        // Clear image cache
        const images = document.querySelectorAll('img[src]');
        images.forEach(img => {
            if (!img.offsetParent) {
                // Image is not visible, clear it
                img.src = '';
            }
        });
        
        // Clear any custom caches
        if ('caches' in window) {
            caches.keys().then(names => {
                names.forEach(name => {
                    if (name.includes('temp')) {
                        caches.delete(name);
                    }
                });
            });
        }
        
        console.log('Caches cleared');
    },
    
    // Set rendering quality
    setQuality: function(quality) {
        const body = document.body;
        
        // Remove all quality classes
        body.classList.remove('quality-low', 'quality-normal', 'quality-high');
        
        // Add appropriate class
        body.classList.add(`quality-${quality}`);
        
        // Adjust CSS variables based on quality
        const root = document.documentElement;
        
        switch(quality) {
            case 'low':
                // Reduce visual effects
                root.style.setProperty('--animation-speed', '0');
                root.style.setProperty('--shadow-intensity', '0');
                root.style.setProperty('--blur-amount', '0');
                root.style.setProperty('--particle-count', '0');
                break;
            case 'normal':
                // Standard settings
                root.style.setProperty('--animation-speed', '1');
                root.style.setProperty('--shadow-intensity', '0.5');
                root.style.setProperty('--blur-amount', '5px');
                root.style.setProperty('--particle-count', '50');
                break;
            case 'high':
                // Maximum quality
                root.style.setProperty('--animation-speed', '1');
                root.style.setProperty('--shadow-intensity', '1');
                root.style.setProperty('--blur-amount', '10px');
                root.style.setProperty('--particle-count', '100');
                break;
        }
        
        console.log(`Quality set to: ${quality}`);
    },
    
    // Lazy load images
    lazyLoadImages: function() {
        const imageObserver = new IntersectionObserver((entries, observer) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    const img = entry.target;
                    const src = img.dataset.src;
                    if (src) {
                        img.src = src;
                        img.removeAttribute('data-src');
                        observer.unobserve(img);
                    }
                }
            });
        });
        
        // Observe all images with data-src
        document.querySelectorAll('img[data-src]').forEach(img => {
            imageObserver.observe(img);
        });
    },
    
    // Debounce function for performance
    debounce: function(func, wait) {
        let timeout;
        return function executedFunction(...args) {
            const later = () => {
                clearTimeout(timeout);
                func(...args);
            };
            clearTimeout(timeout);
            timeout = setTimeout(later, wait);
        };
    },
    
    // Throttle function for performance
    throttle: function(func, limit) {
        let inThrottle;
        return function(...args) {
            if (!inThrottle) {
                func.apply(this, args);
                inThrottle = true;
                setTimeout(() => inThrottle = false, limit);
            }
        };
    },
    
    // Request idle callback with fallback
    requestIdleCallback: function(callback) {
        if ('requestIdleCallback' in window) {
            window.requestIdleCallback(callback);
        } else {
            setTimeout(callback, 1);
        }
    },
    
    // Measure operation performance
    measurePerformance: function(operationName, operation) {
        const startMark = `${operationName}-start`;
        const endMark = `${operationName}-end`;
        const measureName = `${operationName}-duration`;
        
        performance.mark(startMark);
        
        const result = operation();
        
        performance.mark(endMark);
        performance.measure(measureName, startMark, endMark);
        
        const measure = performance.getEntriesByName(measureName)[0];
        console.log(`${operationName} took ${measure.duration.toFixed(2)}ms`);
        
        // Clean up
        performance.clearMarks(startMark);
        performance.clearMarks(endMark);
        performance.clearMeasures(measureName);
        
        return result;
    },
    
    // Virtual scrolling helper
    virtualScroll: function(container, items, itemHeight, renderItem) {
        const scrollTop = container.scrollTop;
        const containerHeight = container.clientHeight;
        
        const startIndex = Math.floor(scrollTop / itemHeight);
        const endIndex = Math.min(
            items.length - 1,
            Math.ceil((scrollTop + containerHeight) / itemHeight)
        );
        
        // Clear container
        container.innerHTML = '';
        
        // Add spacer for items above
        if (startIndex > 0) {
            const spacer = document.createElement('div');
            spacer.style.height = `${startIndex * itemHeight}px`;
            container.appendChild(spacer);
        }
        
        // Render visible items
        for (let i = startIndex; i <= endIndex; i++) {
            const element = renderItem(items[i], i);
            container.appendChild(element);
        }
        
        // Add spacer for items below
        if (endIndex < items.length - 1) {
            const spacer = document.createElement('div');
            spacer.style.height = `${(items.length - endIndex - 1) * itemHeight}px`;
            container.appendChild(spacer);
        }
    }
};

// Auto-initialize
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', function() {
        performanceHelpers.initialize();
    });
} else {
    performanceHelpers.initialize();
}

// Add performance-related CSS
(function() {
    const style = document.createElement('style');
    style.textContent = `
        /* Low performance mode optimizations */
        .low-performance-mode * {
            animation: none !important;
            transition: none !important;
        }

        .low-performance-mode .card-display {
            box-shadow: none !important;
        }

        .low-performance-mode .blur {
            backdrop-filter: none !important;
            filter: none !important;
        }

        /* Quality settings */
        .quality-low img {
            image-rendering: pixelated;
        }

        .quality-high img {
            image-rendering: -webkit-optimize-contrast;
            image-rendering: crisp-edges;
        }

        /* Reduce motion preference */
        @media (prefers-reduced-motion: reduce) {
            * {
                animation-duration: 0.01ms !important;
                animation-iteration-count: 1 !important;
                transition-duration: 0.01ms !important;
            }
        }
    `;
    document.head.appendChild(style);
})();