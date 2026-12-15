// Debug helper for checking replay storage
window.checkReplays = function() {
    console.log("=== Checking localStorage for replays ===");
    let replayCount = 0;
    
    for (let i = 0; i < localStorage.length; i++) {
        const key = localStorage.key(i);
        if (key && key.startsWith("replay_")) {
            replayCount++;
            const value = localStorage.getItem(key);
            try {
                const replay = JSON.parse(value);
                console.log(`Found replay: ${key}`);
                console.log(`  Game: ${replay.Metadata?.GameName || 'Unknown'}`);
                console.log(`  Villain: ${replay.Metadata?.Villain || 'Unknown'}`);
                console.log(`  Frames: ${replay.Frames?.length || 0}`);
                console.log(`  Date: ${replay.Metadata?.RecordedAt || 'Unknown'}`);
            } catch (e) {
                console.error(`Failed to parse replay ${key}:`, e);
            }
        }
    }
    
    console.log(`Total replays found: ${replayCount}`);
    return replayCount;
};

// Also add a function to manually save a test replay
window.saveTestReplay = function() {
    const testReplay = {
        Metadata: {
            GameId: "test-" + Date.now(),
            GameName: "Test Game",
            RecordedAt: new Date().toISOString(),
            Players: ["Test Player"],
            Villain: "Test Villain",
            TotalTurns: 5,
            Duration: "PT5M",
            Outcome: "Victory"
        },
        Frames: [
            { TurnNumber: 1, CurrentPhase: "Player Phase", GameOver: false },
            { TurnNumber: 2, CurrentPhase: "Villain Phase", GameOver: false },
            { TurnNumber: 3, CurrentPhase: "Player Phase", GameOver: false },
            { TurnNumber: 4, CurrentPhase: "Villain Phase", GameOver: false },
            { TurnNumber: 5, CurrentPhase: "Player Phase", GameOver: true }
        ],
        Events: []
    };
    
    const key = "replay_" + testReplay.Metadata.GameId;
    localStorage.setItem(key, JSON.stringify(testReplay));
    console.log(`Test replay saved with key: ${key}`);
    return key;
};

console.log("Replay debug functions loaded. Use window.checkReplays() to see all replays, or window.saveTestReplay() to add a test replay.");