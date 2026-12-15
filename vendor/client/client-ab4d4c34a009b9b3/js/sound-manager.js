window.soundManager = {
    enabled: true,
    volume: 0.5,
    sounds: {},
    audioContext: null,
    
    // Sound file mappings - using free sound alternatives
    soundFiles: {
        // Card actions
        'card-play': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=', // Placeholder
        'card-draw': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'shuffle': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        
        // Combat
        'attack': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'defend': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'damage': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'thwart': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        
        // Status
        'heal': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'exhaust': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'ready': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'stun': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        
        // Phase
        'phase-change': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'turn-start': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        
        // Game events
        'victory': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'defeat': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'alert': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        
        // UI
        'click': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'hover': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA=',
        'error': 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAABCxAgAEABAAZGF0YQAAAAA='
    },
    
    initialize: function() {
        // Try to create Web Audio API context for better performance
        try {
            const AudioContext = window.AudioContext || window.webkitAudioContext;
            this.audioContext = new AudioContext();
        } catch (e) {
            console.log('Web Audio API not supported, falling back to HTML5 audio');
        }
        
        // Load volume preference from localStorage
        const savedVolume = localStorage.getItem('gameVolume');
        if (savedVolume !== null) {
            this.volume = parseFloat(savedVolume);
        }
        
        const savedEnabled = localStorage.getItem('soundEnabled');
        if (savedEnabled !== null) {
            this.enabled = savedEnabled === 'true';
        }
        
        // Create audio elements for better browser compatibility
        this.createSyntheticSounds();
        
        console.log('Sound manager initialized');
    },
    
    createSyntheticSounds: function() {
        // Create simple synthetic sounds using Web Audio API
        if (!this.audioContext) return;
        
        // Define sound characteristics
        const soundDefinitions = {
            'card-play': { frequency: 800, duration: 0.1, type: 'sine' },
            'card-draw': { frequency: 600, duration: 0.15, type: 'sine' },
            'shuffle': { frequency: 400, duration: 0.3, type: 'sawtooth', volume: 0.1 },
            'attack': { frequency: 200, duration: 0.2, type: 'sawtooth' },
            'defend': { frequency: 500, duration: 0.2, type: 'square', volume: 0.3 },
            'damage': { frequency: 150, duration: 0.3, type: 'sawtooth' },
            'thwart': { frequency: 1000, duration: 0.2, type: 'sine' },
            'heal': { frequency: 700, duration: 0.3, type: 'sine' },
            'exhaust': { frequency: 300, duration: 0.2, type: 'triangle' },
            'ready': { frequency: 900, duration: 0.15, type: 'sine' },
            'stun': { frequency: 100, duration: 0.4, type: 'square', volume: 0.2 },
            'phase-change': { frequency: 440, duration: 0.3, type: 'sine' },
            'turn-start': { frequency: 880, duration: 0.2, type: 'sine' },
            'victory': { frequency: 1200, duration: 0.5, type: 'sine' },
            'defeat': { frequency: 200, duration: 0.5, type: 'sawtooth', volume: 0.3 },
            'alert': { frequency: 1500, duration: 0.1, type: 'square', volume: 0.2 },
            'click': { frequency: 1000, duration: 0.05, type: 'sine', volume: 0.3 },
            'hover': { frequency: 2000, duration: 0.03, type: 'sine', volume: 0.1 },
            'error': { frequency: 300, duration: 0.3, type: 'square', volume: 0.3 },
            
            // New special effects
            'power-up': { frequency: 400, duration: 0.4, type: 'sine', sweep: true },
            'critical-hit': { frequency: 100, duration: 0.5, type: 'sawtooth', volume: 0.5 },
            'scheme-advance': { frequency: 250, duration: 0.4, type: 'triangle', reverse: true },
            'minion-spawn': { frequency: 150, duration: 0.3, type: 'square', volume: 0.2 },
            'boost-reveal': { frequency: 500, duration: 0.2, type: 'sine', sweep: true },
            'surge': { frequency: 1500, duration: 0.3, type: 'square', pulse: true },
            'achievement': { frequency: 800, duration: 0.6, type: 'sine', arpeggio: true },
            
            // Combo sounds
            'combo-1': { frequency: 600, duration: 0.1, type: 'sine' },
            'combo-2': { frequency: 800, duration: 0.1, type: 'sine' },
            'combo-3': { frequency: 1000, duration: 0.15, type: 'sine' },
            'combo-4': { frequency: 1200, duration: 0.15, type: 'sine' },
            'combo-5': { frequency: 1500, duration: 0.2, type: 'sine', volume: 0.5 }
        };
        
        this.soundDefinitions = soundDefinitions;
    },
    
    play: function(soundName) {
        if (!this.enabled) return;
        
        // Use Web Audio API if available
        if (this.audioContext && this.soundDefinitions[soundName]) {
            this.playWebAudioSound(soundName);
        } else {
            // Fallback to HTML5 audio
            this.playHTML5Sound(soundName);
        }
    },
    
    playWebAudioSound: function(soundName) {
        const def = this.soundDefinitions[soundName];
        if (!def) return;
        
        const context = this.audioContext;
        // The context is made at page load, before any click, so browsers start it
        // suspended and every tone was silent. Any click on the page since lets it resume;
        // a sound that arrives on its own (the turn coming round) needs exactly that.
        if (context.state === 'suspended') {
            try { context.resume().catch(function () { }); } catch (e) { }
        }
        const oscillator = context.createOscillator();
        const gainNode = context.createGain();

        oscillator.connect(gainNode);
        gainNode.connect(context.destination);
        
        oscillator.type = def.type;
        
        // Handle special effects
        if (def.sweep) {
            // Frequency sweep effect
            oscillator.frequency.setValueAtTime(def.frequency, context.currentTime);
            oscillator.frequency.exponentialRampToValueAtTime(def.frequency * 2, context.currentTime + def.duration);
        } else if (def.reverse) {
            // Reverse frequency sweep
            oscillator.frequency.setValueAtTime(def.frequency * 2, context.currentTime);
            oscillator.frequency.exponentialRampToValueAtTime(def.frequency, context.currentTime + def.duration);
        } else if (def.pulse) {
            // Pulsing effect
            oscillator.frequency.setValueAtTime(def.frequency, context.currentTime);
            for (let i = 0; i < 3; i++) {
                const time = context.currentTime + (def.duration / 3) * i;
                oscillator.frequency.setValueAtTime(def.frequency, time);
                oscillator.frequency.setValueAtTime(def.frequency * 0.8, time + def.duration / 6);
            }
        } else if (def.arpeggio) {
            // Arpeggio effect (musical notes)
            const notes = [1, 1.25, 1.5, 2]; // Major chord
            const noteLength = def.duration / notes.length;
            notes.forEach((multiplier, index) => {
                const time = context.currentTime + noteLength * index;
                oscillator.frequency.setValueAtTime(def.frequency * multiplier, time);
            });
        } else {
            oscillator.frequency.setValueAtTime(def.frequency, context.currentTime);
        }
        
        const volume = (def.volume || 1) * this.volume;
        gainNode.gain.setValueAtTime(volume, context.currentTime);
        gainNode.gain.exponentialRampToValueAtTime(0.01, context.currentTime + def.duration);
        
        oscillator.start(context.currentTime);
        oscillator.stop(context.currentTime + def.duration);
    },
    
    playHTML5Sound: function(soundName) {
        // Create a simple beep sound as fallback
        const audio = new Audio();
        audio.volume = this.volume;
        
        // Use a simple data URL for a beep sound
        audio.src = 'data:audio/wav;base64,UklGRnoGAABXQVZFZm10IBAAAAABAAEAQB8AAEAfAAABAAgAZGF0YQoGAACBhYqFbF1fdJivrJBhNjVgodDbq2EcBj+a2/LDciUFLIHO8tiJNwgZaLvt559NEAxQp+PwtmMcBjiR1/LMeSwFJHfH8N2QQAoUXrTp66hVFApGn+DyvmwhBSuBzvLZiTYIGGS48OScTgwOUarm7blmFgU7k9n1unEiBC13yO/eizEIHWq+8+OWT' + 
                      'AkPVqzn77VlGAUvg8/w2IcyCg9WreL0r2gZBTGJ0/fTgC0HGmW58eiZTAkOVKvt8rhiGgUuhM/12YcyCBdnufHsnkwHDlOq7PK5YRsFK4PO9diJOQcZZ7jw5qNQCg1VqOr1s2MdBSmBzvXajTkJH2m98+OWTAcLU6Xr8LJlHAY1jdT22';  
        
        audio.play().catch(() => {
            // Silently fail if audio doesn't play
        });
    },
    
    setEnabled: function(enabled) {
        this.enabled = enabled;
        localStorage.setItem('soundEnabled', enabled.toString());
    },
    
    setVolume: function(volume) {
        this.volume = Math.max(0, Math.min(1, volume));
        localStorage.setItem('gameVolume', this.volume.toString());
    },
    
    preloadAll: function() {
        // In a real implementation, this would preload all sound files
        console.log('Sounds preloaded');
    },
    
    // Ambient music system
    ambientGainNode: null,
    ambientOscillator: null,
    ambientInterval: null,
    
    playAmbient: function(theme = 'default') {
        if (!this.audioContext || !this.enabled) return;
        
        this.stopAmbient();
        
        const context = this.audioContext;
        
        // Create ambient sound nodes
        this.ambientGainNode = context.createGain();
        this.ambientGainNode.connect(context.destination);
        this.ambientGainNode.gain.setValueAtTime(this.volume * 0.2, context.currentTime);
        
        // Define theme patterns
        const themes = {
            'default': { baseFreq: 110, pattern: [1, 1.25, 1.5, 1.33], tempo: 2000 },
            'battle': { baseFreq: 82.41, pattern: [1, 1.125, 1.33, 1.5], tempo: 1500 },
            'victory': { baseFreq: 130.81, pattern: [1, 1.25, 1.5, 2], tempo: 1000 },
            'tension': { baseFreq: 73.42, pattern: [1, 1.06, 1.125, 1.06], tempo: 3000 }
        };
        
        const selectedTheme = themes[theme] || themes['default'];
        let noteIndex = 0;
        
        // Play ambient notes
        const playAmbientNote = () => {
            if (!this.enabled || !this.ambientGainNode) return;
            
            const oscillator = context.createOscillator();
            const noteGain = context.createGain();
            
            oscillator.connect(noteGain);
            noteGain.connect(this.ambientGainNode);
            
            oscillator.type = 'sine';
            const frequency = selectedTheme.baseFreq * selectedTheme.pattern[noteIndex];
            oscillator.frequency.setValueAtTime(frequency, context.currentTime);
            
            noteGain.gain.setValueAtTime(0, context.currentTime);
            noteGain.gain.linearRampToValueAtTime(0.1, context.currentTime + 0.1);
            noteGain.gain.exponentialRampToValueAtTime(0.01, context.currentTime + 2);
            
            oscillator.start(context.currentTime);
            oscillator.stop(context.currentTime + 2);
            
            noteIndex = (noteIndex + 1) % selectedTheme.pattern.length;
        };
        
        // Start the ambient loop
        playAmbientNote();
        this.ambientInterval = setInterval(playAmbientNote, selectedTheme.tempo);
    },
    
    stopAmbient: function() {
        if (this.ambientInterval) {
            clearInterval(this.ambientInterval);
            this.ambientInterval = null;
        }
        
        if (this.ambientGainNode) {
            this.ambientGainNode.gain.exponentialRampToValueAtTime(0.01, this.audioContext.currentTime + 0.5);
            setTimeout(() => {
                if (this.ambientGainNode) {
                    this.ambientGainNode.disconnect();
                    this.ambientGainNode = null;
                }
            }, 500);
        }
    },
    
    setAmbientVolume: function(volume) {
        if (this.ambientGainNode) {
            this.ambientGainNode.gain.setValueAtTime(volume * 0.2, this.audioContext.currentTime);
        }
    }
};

// Auto-initialize on page load
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
        window.soundManager.initialize();
    });
} else {
    window.soundManager.initialize();
}