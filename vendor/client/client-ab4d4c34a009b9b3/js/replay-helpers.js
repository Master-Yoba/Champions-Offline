window.downloadFile = function(filename, content) {
    const blob = new Blob([content], { type: 'application/json' });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
};

window.uploadReplay = function(callback) {
    const input = document.createElement('input');
    input.type = 'file';
    input.accept = '.json';
    
    input.onchange = async function(e) {
        const file = e.target.files[0];
        if (file) {
            const reader = new FileReader();
            reader.onload = function(event) {
                callback(event.target.result);
            };
            reader.readAsText(file);
        }
    };
    
    input.click();
};

window.replayControls = {
    init: function() {
        // Keyboard shortcuts for replay controls
        document.addEventListener('keydown', function(e) {
            if (document.querySelector('.replay-viewer')) {
                switch(e.key) {
                    case ' ':
                        e.preventDefault();
                        document.querySelector('.btn-play-pause')?.click();
                        break;
                    case 'ArrowLeft':
                        e.preventDefault();
                        document.querySelector('.btn-replay[title="Previous Frame"]')?.click();
                        break;
                    case 'ArrowRight':
                        e.preventDefault();
                        document.querySelector('.btn-replay[title="Next Frame"]')?.click();
                        break;
                    case 'Home':
                        e.preventDefault();
                        document.querySelector('.btn-replay[title="Jump to Start"]')?.click();
                        break;
                    case 'End':
                        e.preventDefault();
                        document.querySelector('.btn-replay[title="Jump to End"]')?.click();
                        break;
                }
            }
        });
    },
    
    formatDuration: function(seconds) {
        const hours = Math.floor(seconds / 3600);
        const minutes = Math.floor((seconds % 3600) / 60);
        const secs = seconds % 60;
        
        if (hours > 0) {
            return `${hours}:${minutes.toString().padStart(2, '0')}:${secs.toString().padStart(2, '0')}`;
        } else {
            return `${minutes}:${secs.toString().padStart(2, '0')}`;
        }
    },
    
    showReplayToast: function(message, type = 'info') {
        const toast = document.createElement('div');
        toast.className = `replay-toast replay-toast-${type}`;
        toast.textContent = message;
        
        toast.style.cssText = `
            position: fixed;
            top: 80px;
            right: 20px;
            padding: 12px 20px;
            background: rgba(26, 26, 46, 0.95);
            border: 2px solid ${type === 'success' ? '#28a745' : type === 'error' ? '#dc3545' : '#ffd700'};
            border-radius: 8px;
            color: white;
            z-index: 10000;
            animation: slideIn 0.3s ease-out;
        `;
        
        document.body.appendChild(toast);
        
        setTimeout(() => {
            toast.style.animation = 'slideOut 0.3s ease-out';
            setTimeout(() => document.body.removeChild(toast), 300);
        }, 3000);
    }
};

// Initialize on page load
document.addEventListener('DOMContentLoaded', window.replayControls.init);