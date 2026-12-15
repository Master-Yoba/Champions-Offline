window.playAchievementSound = function() {
    try {
        // Create a simple achievement unlock sound using Web Audio API
        const audioContext = new (window.AudioContext || window.webkitAudioContext)();
        
        // Create a more elaborate achievement sound
        const notes = [523.25, 659.25, 783.99, 1046.50]; // C5, E5, G5, C6
        const duration = 0.15;
        
        notes.forEach((frequency, index) => {
            const oscillator = audioContext.createOscillator();
            const gainNode = audioContext.createGain();
            
            oscillator.connect(gainNode);
            gainNode.connect(audioContext.destination);
            
            oscillator.type = 'sine';
            oscillator.frequency.value = frequency;
            
            // Create envelope
            const startTime = audioContext.currentTime + (index * 0.1);
            gainNode.gain.setValueAtTime(0, startTime);
            gainNode.gain.linearRampToValueAtTime(0.3, startTime + 0.01);
            gainNode.gain.exponentialRampToValueAtTime(0.001, startTime + duration);
            
            oscillator.start(startTime);
            oscillator.stop(startTime + duration);
        });
        
        // Add a bell-like sound at the end
        setTimeout(() => {
            const bellOscillator = audioContext.createOscillator();
            const bellGain = audioContext.createGain();
            
            bellOscillator.connect(bellGain);
            bellGain.connect(audioContext.destination);
            
            bellOscillator.type = 'triangle';
            bellOscillator.frequency.value = 1318.51; // E6
            
            bellGain.gain.setValueAtTime(0.2, audioContext.currentTime);
            bellGain.gain.exponentialRampToValueAtTime(0.001, audioContext.currentTime + 0.5);
            
            bellOscillator.start(audioContext.currentTime);
            bellOscillator.stop(audioContext.currentTime + 0.5);
        }, 400);
        
    } catch (error) {
        console.log('Could not play achievement sound:', error);
    }
};

window.achievementEffects = {
    // Visual effects for achievement unlocks
    showConfetti: function() {
        const colors = ['#ED1D24', '#FFD700', '#28a745', '#00ff00', '#ff00ff'];
        const confettiCount = 50;
        
        for (let i = 0; i < confettiCount; i++) {
            const confetti = document.createElement('div');
            confetti.className = 'confetti-piece';
            confetti.style.cssText = `
                position: fixed;
                width: 10px;
                height: 10px;
                background: ${colors[Math.floor(Math.random() * colors.length)]};
                left: ${Math.random() * 100}%;
                top: -10px;
                opacity: ${0.5 + Math.random() * 0.5};
                transform: rotate(${Math.random() * 360}deg);
                animation: confettiFall ${2 + Math.random() * 2}s linear;
                z-index: 10001;
            `;
            
            document.body.appendChild(confetti);
            
            setTimeout(() => confetti.remove(), 4000);
        }
    },
    
    // Streak tracking
    trackStreak: function(type) {
        const streakKey = `achievement_streak_${type}`;
        const lastDate = localStorage.getItem(`${streakKey}_date`);
        const today = new Date().toDateString();
        
        let currentStreak = parseInt(localStorage.getItem(streakKey) || '0');
        
        if (lastDate === today) {
            // Already tracked today
            return currentStreak;
        }
        
        const yesterday = new Date();
        yesterday.setDate(yesterday.getDate() - 1);
        
        if (lastDate === yesterday.toDateString()) {
            // Continuing streak
            currentStreak++;
        } else {
            // New streak
            currentStreak = 1;
        }
        
        localStorage.setItem(streakKey, currentStreak.toString());
        localStorage.setItem(`${streakKey}_date`, today);
        
        return currentStreak;
    },
    
    // Achievement statistics
    getStats: function() {
        const stats = {
            totalUnlocked: parseInt(localStorage.getItem('achievement_total_unlocked') || '0'),
            totalPoints: parseInt(localStorage.getItem('achievement_total_points') || '0'),
            favoriteCategory: localStorage.getItem('achievement_favorite_category') || 'None',
            lastUnlock: localStorage.getItem('achievement_last_unlock') || 'Never',
            dailyStreak: parseInt(localStorage.getItem('achievement_streak_daily') || '0')
        };
        
        return stats;
    },
    
    updateStats: function(category, points) {
        const stats = this.getStats();
        stats.totalUnlocked++;
        stats.totalPoints += points;
        stats.lastUnlock = new Date().toISOString();
        
        // Track category preferences
        const categoryCount = JSON.parse(localStorage.getItem('achievement_category_counts') || '{}');
        categoryCount[category] = (categoryCount[category] || 0) + 1;
        
        const maxCategory = Object.entries(categoryCount)
            .reduce((a, b) => a[1] > b[1] ? a : b)[0];
        stats.favoriteCategory = maxCategory;
        
        localStorage.setItem('achievement_total_unlocked', stats.totalUnlocked.toString());
        localStorage.setItem('achievement_total_points', stats.totalPoints.toString());
        localStorage.setItem('achievement_favorite_category', stats.favoriteCategory);
        localStorage.setItem('achievement_last_unlock', stats.lastUnlock);
        localStorage.setItem('achievement_category_counts', JSON.stringify(categoryCount));
    }
};

// CSS for confetti animation
(function() {
    const style = document.createElement('style');
    style.textContent = `
        @keyframes confettiFall {
            0% {
                transform: translateY(0) rotate(0deg);
            }
            100% {
                transform: translateY(100vh) rotate(720deg);
            }
        }

        .confetti-piece {
            pointer-events: none;
        }
    `;
    document.head.appendChild(style);
})();