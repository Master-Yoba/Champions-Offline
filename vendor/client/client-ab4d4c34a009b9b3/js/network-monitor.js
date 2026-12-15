window.networkMonitor = {
    dotNetRef: null,
    isOnline: navigator.onLine,
    lastPingTime: Date.now(),
    connectionSpeed: null,
    
    initialize: function(dotNetReference) {
        this.dotNetRef = dotNetReference;
        
        // Monitor online/offline events
        window.addEventListener('online', () => {
            this.handleConnectionChange(true);
        });
        
        window.addEventListener('offline', () => {
            this.handleConnectionChange(false);
        });
        
        // Monitor connection changes
        if ('connection' in navigator) {
            navigator.connection.addEventListener('change', () => {
                this.checkConnectionQuality();
            });
            this.connectionSpeed = navigator.connection.effectiveType;
        }
        
        // Check initial status
        this.handleConnectionChange(navigator.onLine);
        
        console.log('Network monitor initialized');
    },
    
    handleConnectionChange: function(isOnline) {
        this.isOnline = isOnline;
        if (this.dotNetRef) {
            this.dotNetRef.invokeMethodAsync('HandleOnlineStatusChange', isOnline);
        }
    },
    
    pingServer: async function() {
        try {
            const controller = new AbortController();
            const timeoutId = setTimeout(() => controller.abort(), 5000);
            
            const startTime = performance.now();
            const response = await fetch('/api/ping', {
                method: 'GET',
                signal: controller.signal,
                cache: 'no-cache'
            });
            
            clearTimeout(timeoutId);
            const endTime = performance.now();
            
            this.lastPingTime = endTime - startTime;
            
            return response.ok;
        } catch (error) {
            console.error('Ping failed:', error);
            return false;
        }
    },
    
    checkConnectionQuality: function() {
        if (!navigator.connection) return;
        
        const connection = navigator.connection;
        const quality = {
            effectiveType: connection.effectiveType,
            downlink: connection.downlink,
            rtt: connection.rtt,
            saveData: connection.saveData
        };
        
        console.log('Connection quality:', quality);
        
        // Notify about significant changes
        if (this.connectionSpeed !== connection.effectiveType) {
            this.connectionSpeed = connection.effectiveType;
            this.notifyQualityChange(connection.effectiveType);
        }
    },
    
    notifyQualityChange: function(type) {
        const qualityMap = {
            'slow-2g': 'Poor',
            '2g': 'Poor',
            '3g': 'Fair',
            '4g': 'Good'
        };
        
        const quality = qualityMap[type] || 'Unknown';
        
        if (this.dotNetRef) {
            // This would need a corresponding method in the C# service
            console.log('Connection type changed to:', type, '- Quality:', quality);
        }
    },
    
    // Get current network information
    getNetworkInfo: function() {
        const info = {
            online: navigator.onLine,
            lastPing: this.lastPingTime,
            connectionType: null,
            downlink: null,
            rtt: null,
            saveData: false
        };
        
        if ('connection' in navigator) {
            const conn = navigator.connection;
            info.connectionType = conn.effectiveType;
            info.downlink = conn.downlink;
            info.rtt = conn.rtt;
            info.saveData = conn.saveData;
        }
        
        return info;
    },
    
    // Simulate network conditions for testing
    simulateCondition: function(condition) {
        console.log('Simulating network condition:', condition);
        
        switch (condition) {
            case 'offline':
                this.handleConnectionChange(false);
                break;
            case 'online':
                this.handleConnectionChange(true);
                break;
            case 'slow':
                this.lastPingTime = 2000;
                break;
            case 'fast':
                this.lastPingTime = 50;
                break;
        }
    },
    
    // Create a visual network indicator
    createIndicator: function() {
        const indicator = document.createElement('div');
        indicator.id = 'network-indicator';
        indicator.style.cssText = `
            position: fixed;
            bottom: 20px;
            left: 20px;
            padding: 10px 15px;
            background: rgba(0, 0, 0, 0.8);
            border-radius: 20px;
            color: white;
            font-size: 12px;
            z-index: 10000;
            display: flex;
            align-items: center;
            gap: 8px;
            transition: all 0.3s ease;
        `;
        
        const updateIndicator = () => {
            const info = this.getNetworkInfo();
            let status = '';
            let color = '';
            
            if (!info.online) {
                status = 'Offline';
                color = '#ff4444';
            } else if (info.lastPing < 100) {
                status = 'Excellent';
                color = '#44ff44';
            } else if (info.lastPing < 300) {
                status = 'Good';
                color = '#ffff44';
            } else {
                status = 'Poor';
                color = '#ff8844';
            }
            
            indicator.innerHTML = `
                <div style="width: 10px; height: 10px; border-radius: 50%; background: ${color}; animation: pulse 2s infinite;"></div>
                <span>${status}</span>
                ${info.lastPing ? `<span style="opacity: 0.7">${Math.round(info.lastPing)}ms</span>` : ''}
            `;
        };
        
        document.body.appendChild(indicator);
        updateIndicator();
        setInterval(updateIndicator, 5000);
        
        // Add pulse animation
        const style = document.createElement('style');
        style.textContent = `
            @keyframes pulse {
                0%, 100% { opacity: 1; }
                50% { opacity: 0.5; }
            }
        `;
        document.head.appendChild(style);
    },
    
    // Implement offline queue for actions
    offlineQueue: [],
    
    queueAction: function(action) {
        if (!this.isOnline) {
            console.log('Queuing action for when online:', action);
            this.offlineQueue.push(action);
            return false;
        }
        return true;
    },
    
    processOfflineQueue: function() {
        if (this.isOnline && this.offlineQueue.length > 0) {
            console.log('Processing offline queue:', this.offlineQueue.length, 'actions');
            while (this.offlineQueue.length > 0) {
                const action = this.offlineQueue.shift();
                // Process the action
                console.log('Processing queued action:', action);
            }
        }
    },
    
    // Performance monitoring
    measureLatency: async function(url) {
        const measurements = [];
        
        for (let i = 0; i < 5; i++) {
            const start = performance.now();
            try {
                await fetch(url, { method: 'HEAD', cache: 'no-cache' });
                const latency = performance.now() - start;
                measurements.push(latency);
            } catch (error) {
                measurements.push(null);
            }
            await new Promise(resolve => setTimeout(resolve, 100));
        }
        
        const validMeasurements = measurements.filter(m => m !== null);
        if (validMeasurements.length === 0) return null;
        
        return {
            average: validMeasurements.reduce((a, b) => a + b, 0) / validMeasurements.length,
            min: Math.min(...validMeasurements),
            max: Math.max(...validMeasurements),
            packetLoss: ((measurements.length - validMeasurements.length) / measurements.length) * 100
        };
    }
};

// Auto-initialize when document is ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
        // Network monitor will be initialized by the service
    });
} else {
    // Document already loaded
}