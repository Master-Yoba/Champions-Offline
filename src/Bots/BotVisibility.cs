using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Bots;

// Principle 3 visibility guard:
// - Bots may read open board state and (outside Peril) all players' hands.
// - Bots must never read deck order, facedown/boost/dealt-encounter cards, set-aside cards, or GameState.Random.
// - Trial Apply lookahead is permitted only when RNG state is unchanged and no card leaves a hidden zone.
public static class BotVisibility
{
    public static readonly Zone[] HiddenZones =
    [
        Zone.PlayerDeck,
        Zone.EncounterDeck,
        Zone.SetAside,
        Zone.DealtEncounter,
        Zone.Boost,
        Zone.MainSchemeDeck,
        Zone.InvocationDeck,
        Zone.WeatherDeck,
    ];

    public static bool IsHiddenZone(Zone zone) => Array.IndexOf(HiddenZones, zone) >= 0;

    public static bool IsPeril(GameEngine engine, GameState state)
    {
        if (state.Decision is { } d && state.Cards.ContainsKey(d.SourceId) && engine.HasKeyword(state, d.SourceId, Keyword.Peril))
            return true;
        foreach (var id in state.Zones[Zone.Resolving])
            if (state.Cards.ContainsKey(id) && engine.HasKeyword(state, id, Keyword.Peril))
                return true;
        return false;
    }

    // Read a seat's hand only if it is the acting seat or we are not currently resolving a Peril card.
    public static IReadOnlyList<string> VisibleHand(GameEngine engine, GameState state, int seatIndex)
    {
        if (seatIndex != state.CurrentPlayer && IsPeril(engine, state))
            return [];
        return state.ZonesOf(seatIndex)[Zone.Hand];
    }

    public enum TrialOutcome
    {
        Deterministic,
        HiddenBoundary,
        Rejected,
    }

    public sealed record StateSnapshot(Dictionary<(int Seat, Zone Zone), HashSet<string>> HiddenZones);

    public static StateSnapshot CaptureSnapshot(GameEngine engine, GameState state) =>
        new(SnapshotHiddenCounts(state));

    // Safe deterministic trial Apply: distinguishes Rejected from HiddenBoundary (RNG or hidden card revealed).
    // GameEngine.Apply is pure (clones authoritative state internally), so no extra clone is needed.
    public static bool TryApplyDeterministic(GameEngine engine, GameState state, Command command, out GameState next) =>
        TryApply(engine, state, CaptureSnapshot(engine, state), command, out next) == TrialOutcome.Deterministic;

    public static bool TryApplyDeterministic(GameEngine engine, GameState state, StateSnapshot snapshot, Command command, out GameState next) =>
        TryApply(engine, state, snapshot, command, out next) == TrialOutcome.Deterministic;

    public static TrialOutcome TryApply(GameEngine engine, GameState state, StateSnapshot snapshot, Command command, out GameState next)
    {
        var result = engine.TryApply(state, command);
        if (!result.Accepted)
        {
            next = state;
            return TrialOutcome.Rejected;
        }
        if (result.State.Random.State != state.Random.State || result.State.Random.Position != state.Random.Position)
        {
            next = state;
            return TrialOutcome.HiddenBoundary;
        }
        if (HiddenCardLeftZone(state, result.State, snapshot.HiddenZones))
        {
            next = state;
            return TrialOutcome.HiddenBoundary;
        }
        next = result.State;
        return TrialOutcome.Deterministic;
    }

    // Perturbs all hidden information (deck orders, facedown/boost/dealt-encounter orders, RNG state,
    // and non-acting hands during Peril) on a clone so fairness tests can verify a bot's decision is invariant.
    public static GameState PerturbHiddenState(GameEngine engine, GameState state, uint salt = 0x9E3779B9u)
    {
        var clone = engine.Restore(engine.Checkpoint(state));
        var nextRng = clone.Random.State ^ salt;
        clone.Random.State = nextRng == 0 ? 0x13579BDFu : nextRng;

        static void ReverseZone(ZoneView zones, Zone z)
        {
            var list = zones[z];
            if (list.Count > 1) list.Reverse();
        }

        // Reverse player-scoped hidden zones for every seat, and shared/area hidden zones once.
        for (var i = 0; i < clone.Players.Count; i++)
        {
            var pz = clone.ZonesOf(i);
            foreach (var hz in HiddenZones)
            {
                if (GameState.PlayerZones.Contains(hz))
                    ReverseZone(pz, hz);
            }
        }
        foreach (var hz in HiddenZones)
        {
            if (!GameState.PlayerZones.Contains(hz))
                ReverseZone(clone.Zones, hz);
        }

        if (IsPeril(engine, clone))
        {
            for (var i = 0; i < clone.Players.Count; i++)
            {
                if (i == clone.CurrentPlayer) continue;
                clone.ZonesOf(i)[Zone.Hand].Clear();
            }
        }
        return clone;
    }

    private static Dictionary<(int Seat, Zone Zone), HashSet<string>> SnapshotHiddenCounts(GameState s)
    {
        var snap = new Dictionary<(int, Zone), HashSet<string>>();
        foreach (var hz in HiddenZones)
        {
            if (GameState.PlayerZones.Contains(hz))
            {
                for (var i = 0; i < s.Players.Count; i++)
                {
                    var list = s.ZonesOf(i)[hz];
                    if (list.Count > 0) snap[(i, hz)] = [.. list];
                }
            }
            else
            {
                var shared = s.Zones[hz];
                if (shared.Count > 0) snap[(-1, hz)] = [.. shared];
            }
        }
        return snap;
    }

    private static bool HiddenCardLeftZone(GameState before, GameState after, Dictionary<(int Seat, Zone Zone), HashSet<string>> beforeSnap)
    {
        foreach (var ((seat, hz), ids) in beforeSnap)
        {
            var afterList = seat == -1 ? after.Zones[hz] : after.ZonesOf(seat)[hz];
            var afterSet = afterList.ToHashSet();
            foreach (var id in ids)
            {
                if (!afterSet.Contains(id))
                    return true;
            }
        }
        return false;
    }
}
