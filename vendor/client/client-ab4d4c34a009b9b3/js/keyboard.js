// Keyboard interop for Marvel Champions
window.keyboardInterop = {
    dotNetRef: null,
    isInitialized: false,
    isZoomKeyHeld: false,
    
    initialize: function(dotNetRef) {
        if (this.isInitialized) {
            return;
        }
        
        this.dotNetRef = dotNetRef;
        this.isInitialized = true;
        
        // Add keyboard event listeners
        document.addEventListener('keydown', this.handleKeyDown.bind(this));
        document.addEventListener('keyup', this.handleKeyUp.bind(this));
        
        // Handle window blur to reset zoom state
        window.addEventListener('blur', () => {
            this.isZoomKeyHeld = false;
            document.body.classList.remove('card-zoom-enabled');
        });
        
        console.log('Keyboard interop initialized');
    },
    
    handleKeyDown: function(event) {
        // Don't handle if user is typing in an input field
        const tagName = event.target.tagName.toLowerCase();
        if (tagName === 'input' || tagName === 'textarea' || tagName === 'select') {
            return;
        }
        
        // Handle Z key for card zoom
        if ((event.key === 'z' || event.key === 'Z') && !this.isZoomKeyHeld) {
            this.isZoomKeyHeld = true;
            document.body.classList.add('card-zoom-enabled');
        }
        
        if (!this.dotNetRef) {
            return;
        }
        
        // Get the key info
        const key = event.key;
        const ctrlKey = event.ctrlKey || event.metaKey; // metaKey for Mac
        const shiftKey = event.shiftKey;
        const altKey = event.altKey;
        
        // Special keys that should prevent default
        const preventDefaultKeys = ['Tab', 'Enter', ' ', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'];
        if (preventDefaultKeys.includes(key)) {
            event.preventDefault();
        }
        
        // Send to .NET
        this.dotNetRef.invokeMethodAsync('OnKeyPress', key, ctrlKey, shiftKey, altKey)
            .catch(error => console.error('Error invoking OnKeyPress:', error));
    },
    
    handleKeyUp: function(event) {
        // Handle Z key release for card zoom
        if (event.key === 'z' || event.key === 'Z') {
            this.isZoomKeyHeld = false;
            document.body.classList.remove('card-zoom-enabled');
        }
    },
    
    dispose: function() {
        if (this.isInitialized) {
            document.removeEventListener('keydown', this.handleKeyDown.bind(this));
            this.dotNetRef = null;
            this.isInitialized = false;
        }
    }
};