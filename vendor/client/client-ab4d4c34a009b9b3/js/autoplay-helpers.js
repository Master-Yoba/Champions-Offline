window.autoplayHelpers = {
    // Simulate playing a card by triggering click events
    simulateCardPlay: function(cardId, targetId) {
        // Find and click the card
        const cardElement = document.querySelector(`[data-card-id="${cardId}"]`);
        if (cardElement) {
            // Add visual feedback
            cardElement.classList.add('glow-animation');
            
            // Simulate click
            cardElement.click();
            
            // If target is required, click the target after a delay
            if (targetId) {
                setTimeout(() => {
                    const targetElement = document.querySelector(`[data-target-id="${targetId}"]`);
                    if (targetElement) {
                        targetElement.classList.add('glow-animation');
                        targetElement.click();
                        
                        setTimeout(() => {
                            targetElement.classList.remove('glow-animation');
                        }, 1000);
                    }
                }, 500);
            }
            
            setTimeout(() => {
                cardElement.classList.remove('glow-animation');
            }, 1000);
        }
    },
    
    // Simulate clicking a button
    simulateButtonClick: function(elementId) {
        const button = document.getElementById(elementId);
        if (button) {
            // Add visual feedback
            button.classList.add('button-press');
            
            // Simulate click
            button.click();
            
            setTimeout(() => {
                button.classList.remove('button-press');
            }, 150);
        }
    },
    
    // Simulate making a choice from options
    simulateChoice: function(choiceIndex) {
        const choiceButtons = document.querySelectorAll('.choice-button');
        if (choiceButtons && choiceButtons[choiceIndex]) {
            const button = choiceButtons[choiceIndex];
            
            // Add visual feedback
            button.classList.add('glow-animation');
            
            // Simulate click
            button.click();
            
            setTimeout(() => {
                button.classList.remove('glow-animation');
            }, 1000);
        }
    },
    
    // Simulate drag and drop for card movement
    simulateDragDrop: function(sourceId, targetId) {
        const source = document.getElementById(sourceId);
        const target = document.getElementById(targetId);
        
        if (source && target) {
            // Create drag event
            const dragStartEvent = new DragEvent('dragstart', {
                dataTransfer: new DataTransfer(),
                bubbles: true,
                cancelable: true
            });
            
            const dropEvent = new DragEvent('drop', {
                dataTransfer: dragStartEvent.dataTransfer,
                bubbles: true,
                cancelable: true
            });
            
            // Visual feedback
            source.classList.add('dragging');
            target.classList.add('drag-over');
            
            // Dispatch events
            source.dispatchEvent(dragStartEvent);
            
            setTimeout(() => {
                target.dispatchEvent(dropEvent);
                
                source.classList.remove('dragging');
                target.classList.remove('drag-over');
            }, 500);
        }
    },
    
    // Highlight an element to draw attention
    highlightElement: function(elementId, duration = 2000) {
        const element = document.getElementById(elementId);
        if (element) {
            element.classList.add('glow-animation');
            
            setTimeout(() => {
                element.classList.remove('glow-animation');
            }, duration);
        }
    },
    
    // Show a tooltip/commentary bubble
    showCommentary: function(text, x, y, duration = 3000) {
        const commentary = document.createElement('div');
        commentary.className = 'autoplay-commentary';
        commentary.textContent = text;
        commentary.style.cssText = `
            position: fixed;
            left: ${x || '50%'}px;
            top: ${y || '20'}px;
            transform: translateX(-50%);
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 15px 25px;
            border-radius: 25px;
            font-size: 16px;
            font-weight: 600;
            box-shadow: 0 10px 30px rgba(0,0,0,0.3);
            z-index: 10000;
            animation: slideInFromTop 0.5s ease-out;
            max-width: 400px;
            text-align: center;
        `;
        
        document.body.appendChild(commentary);
        
        setTimeout(() => {
            commentary.style.animation = 'fadeOut 0.5s ease-out';
            setTimeout(() => {
                commentary.remove();
            }, 500);
        }, duration - 500);
    },
    
    // Create a pointer/arrow to guide attention
    createPointer: function(fromX, fromY, toX, toY) {
        const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
        svg.style.cssText = `
            position: fixed;
            left: 0;
            top: 0;
            width: 100%;
            height: 100%;
            pointer-events: none;
            z-index: 9999;
        `;
        
        const arrow = document.createElementNS('http://www.w3.org/2000/svg', 'path');
        const d = `M ${fromX} ${fromY} L ${toX} ${toY}`;
        arrow.setAttribute('d', d);
        arrow.setAttribute('stroke', '#FFD700');
        arrow.setAttribute('stroke-width', '3');
        arrow.setAttribute('marker-end', 'url(#arrowhead)');
        arrow.style.animation = 'pulse 1s ease-in-out infinite';
        
        // Create arrowhead marker
        const defs = document.createElementNS('http://www.w3.org/2000/svg', 'defs');
        const marker = document.createElementNS('http://www.w3.org/2000/svg', 'marker');
        marker.setAttribute('id', 'arrowhead');
        marker.setAttribute('markerWidth', '10');
        marker.setAttribute('markerHeight', '7');
        marker.setAttribute('refX', '9');
        marker.setAttribute('refY', '3.5');
        marker.setAttribute('orient', 'auto');
        
        const polygon = document.createElementNS('http://www.w3.org/2000/svg', 'polygon');
        polygon.setAttribute('points', '0 0, 10 3.5, 0 7');
        polygon.setAttribute('fill', '#FFD700');
        
        marker.appendChild(polygon);
        defs.appendChild(marker);
        svg.appendChild(defs);
        svg.appendChild(arrow);
        
        document.body.appendChild(svg);
        
        // Remove after 2 seconds
        setTimeout(() => {
            svg.remove();
        }, 2000);
    },
    
    // Simulate mouse hover for tooltips
    simulateHover: function(elementId, duration = 2000) {
        const element = document.getElementById(elementId);
        if (element) {
            const mouseEnter = new MouseEvent('mouseenter', {
                bubbles: true,
                cancelable: true,
                view: window
            });
            
            const mouseLeave = new MouseEvent('mouseleave', {
                bubbles: true,
                cancelable: true,
                view: window
            });
            
            element.dispatchEvent(mouseEnter);
            
            setTimeout(() => {
                element.dispatchEvent(mouseLeave);
            }, duration);
        }
    },
    
    // Control panel for autoplay
    createControlPanel: function() {
        const panel = document.createElement('div');
        panel.id = 'autoplay-control-panel';
        panel.innerHTML = `
            <style>
                #autoplay-control-panel {
                    position: fixed;
                    bottom: 20px;
                    right: 20px;
                    background: rgba(26, 26, 46, 0.95);
                    border: 2px solid #FFD700;
                    border-radius: 10px;
                    padding: 15px;
                    z-index: 10000;
                    display: flex;
                    gap: 10px;
                    align-items: center;
                    box-shadow: 0 5px 20px rgba(0,0,0,0.5);
                }
                
                #autoplay-control-panel button {
                    background: #ED1D24;
                    color: white;
                    border: none;
                    border-radius: 5px;
                    padding: 8px 15px;
                    cursor: pointer;
                    font-weight: bold;
                    transition: all 0.2s;
                }
                
                #autoplay-control-panel button:hover {
                    background: #ff3333;
                    transform: scale(1.05);
                }
                
                #autoplay-control-panel .speed-control {
                    display: flex;
                    align-items: center;
                    gap: 5px;
                    color: white;
                }
                
                #autoplay-control-panel input[type="range"] {
                    width: 100px;
                }
                
                .autoplay-status {
                    color: #FFD700;
                    font-weight: bold;
                    margin-right: 10px;
                }
                
                @keyframes slideInFromTop {
                    from {
                        transform: translateX(-50%) translateY(-20px);
                        opacity: 0;
                    }
                    to {
                        transform: translateX(-50%) translateY(0);
                        opacity: 1;
                    }
                }
                
                @keyframes fadeOut {
                    from { opacity: 1; }
                    to { opacity: 0; }
                }
                
                @keyframes pulse {
                    0%, 100% { opacity: 1; }
                    50% { opacity: 0.5; }
                }
            </style>
            <span class="autoplay-status">🤖 Auto-Play</span>
            <button id="autoplay-play-pause">⏸️ Pause</button>
            <button id="autoplay-stop">⏹️ Stop</button>
            <div class="speed-control">
                <label>Speed:</label>
                <input type="range" id="autoplay-speed" min="0.5" max="3" step="0.5" value="1">
                <span id="speed-display">1x</span>
            </div>
        `;
        
        document.body.appendChild(panel);
        
        // Add event listeners
        document.getElementById('autoplay-play-pause').onclick = function() {
            const isPaused = this.textContent.includes('Pause');
            this.textContent = isPaused ? '▶️ Play' : '⏸️ Pause';
            window.dispatchEvent(new CustomEvent('autoplay-toggle', { detail: !isPaused }));
        };
        
        document.getElementById('autoplay-stop').onclick = function() {
            window.dispatchEvent(new CustomEvent('autoplay-stop'));
            panel.remove();
        };
        
        document.getElementById('autoplay-speed').oninput = function() {
            const speed = parseFloat(this.value);
            document.getElementById('speed-display').textContent = speed + 'x';
            window.dispatchEvent(new CustomEvent('autoplay-speed', { detail: speed }));
        };
        
        return panel;
    },
    
    // Remove control panel
    removeControlPanel: function() {
        const panel = document.getElementById('autoplay-control-panel');
        if (panel) {
            panel.remove();
        }
    }
};

// Add CSS for autoplay-specific animations
(function() {
    const style = document.createElement('style');
    style.textContent = `
        .dragging {
            opacity: 0.5;
            transform: scale(1.05);
            transition: all 0.2s;
        }

        .drag-over {
            background-color: rgba(255, 215, 0, 0.2);
            border: 2px dashed #FFD700;
        }
    `;
    document.head.appendChild(style);
})();