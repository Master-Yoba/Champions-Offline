using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Bots;

public sealed record SeatWeights(
    double Threat,
    double Villain,
    double Minions,
    double Protect,
    double Board);

// Computes a seat's default weights from its own decklist, identity stats, and seat order,
// then applies the player's BotFocus as multipliers (never overriding safety cliffs).
public static class DeckRole
{
    public static SeatWeights Compute(GameEngine engine, GameState state, int seatIndex, BotFocus focus)
    {
        var player = state.Players[seatIndex];
        var identityId = player.IdentityId;
        var zones = state.ZonesOf(seatIndex);

        // Inspect visible cards belonging to this seat (hand, discard, play) plus deck composition
        // from the seat's known starting recipe (GameSetup) without peeking at deck order.
        var cardIds = new List<string>();
        foreach (var z in new[] { Zone.Hand, Zone.PlayerDiscard, Zone.Allies, Zone.Upgrades, Zone.Supports })
            cardIds.AddRange(zones[z]);

        double attackCards = 0, thwartCards = 0, defenseCards = 0, allyCards = 0, total = 0;
        foreach (var id in cardIds)
        {
            if (!state.Cards.ContainsKey(id)) continue;
            var def = engine.Definition(state, id);
            total += 1;
            if (def.Type == "ally") allyCards += 1;
            var text = def.Text;
            if (text.Contains("(attack)", StringComparison.OrdinalIgnoreCase) || text.Contains("deal ", StringComparison.OrdinalIgnoreCase))
                attackCards += 1;
            if (text.Contains("(thwart)", StringComparison.OrdinalIgnoreCase) || text.Contains("remove ", StringComparison.OrdinalIgnoreCase) && text.Contains("threat", StringComparison.OrdinalIgnoreCase))
                thwartCards += 1;
            if (text.Contains("(defense)", StringComparison.OrdinalIgnoreCase) || text.Contains("prevent", StringComparison.OrdinalIgnoreCase) || text.Contains("heal ", StringComparison.OrdinalIgnoreCase))
                defenseCards += 1;
        }

        var denom = Math.Max(1.0, total);
        var thwStat = state.Cards.ContainsKey(identityId) ? engine.Value(state, identityId, Stat.Thwart) : 2;
        var atkStat = state.Cards.ContainsKey(identityId) ? engine.Value(state, identityId, Stat.Attack) : 2;
        var defStat = state.Cards.ContainsKey(identityId) ? engine.Value(state, identityId, Stat.Defense) : 2;

        // Base balanced weights tilted gently by deck composition and identity stats.
        var threat = 1.0 + 0.35 * (thwartCards / denom) + 0.08 * (thwStat - 2);
        var villain = 1.0 + 0.35 * (attackCards / denom) + 0.08 * (atkStat - 2);
        var minions = 1.0 + 0.25 * (attackCards / denom);
        var protect = 1.0 + 0.35 * (defenseCards / denom) + 0.08 * (defStat - 2);
        var board = 1.0 + 0.30 * (allyCards / denom);

        // Multi-seat role split: in 2+ player games when Balanced, specialize seats by their actual
        // thwart vs. attack capability (so the Justice / high-THW seat controls threat while the
        // Aggression / high-ATK seat drives Villain damage).
        if (state.Players.Count > 1 && focus == BotFocus.Balanced)
        {
            var myThw = thwStat + (thwartCards / denom) * 4.0;
            var myAtk = atkStat + (attackCards / denom) * 4.0;
            var bestThwSeat = 0;
            var bestThwVal = double.NegativeInfinity;
            for (var i = 0; i < state.Players.Count; i++)
            {
                if (state.Players[i].Eliminated) continue;
                var id = state.Players[i].IdentityId;
                var sThw = state.Cards.ContainsKey(id) ? engine.Value(state, id, Stat.Thwart) : 2;
                var z = state.ZonesOf(i);
                var cards = BotVisibility.VisibleHand(engine, state, i).Concat(z[Zone.PlayerDiscard]).Concat(z[Zone.Allies]).Concat(z[Zone.Upgrades]).Concat(z[Zone.Supports]).ToList();
                var tCards = cards.Count(c => state.Cards.ContainsKey(c) && (engine.Definition(state, c).Text.Contains("(thwart)", StringComparison.OrdinalIgnoreCase) || engine.Definition(state, c).Text.Contains("remove ", StringComparison.OrdinalIgnoreCase) && engine.Definition(state, c).Text.Contains("threat", StringComparison.OrdinalIgnoreCase)));
                var score = sThw + (tCards / Math.Max(1.0, cards.Count)) * 4.0;
                if (score > bestThwVal) { bestThwVal = score; bestThwSeat = i; }
            }

            if (seatIndex == bestThwSeat)
            {
                threat *= 1.24;
                villain *= 1.04;
            }
            else
            {
                villain *= 1.24;
                minions *= 1.10;
            }
        }

        // Apply player focus multipliers (Principle 5: nudges weights, never overrides safety cliffs).
        switch (focus)
        {
            case BotFocus.Threat:
                threat *= 1.85;
                break;
            case BotFocus.Villain:
                villain *= 2.15;
                break;
            case BotFocus.Minions:
                minions *= 1.95;
                break;
            case BotFocus.Protect:
                protect *= 1.85;
                board *= 1.25;
                break;
        }

        return new(threat, villain, minions, protect, board);
    }
}
