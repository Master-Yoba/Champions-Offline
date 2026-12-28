using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Bots;

// Measured hero and card hints (Principle 4: keyed by identity/card code in src/Bots, never in src/Engine).
public static class BotHints
{
    private static readonly HashSet<string> BlackPantherUpgrades = ["01046", "01047", "01048", "01049"];

    public static double ScorePlayer(GameEngine engine, GameState state, int seatIndex, SeatWeights weights)
    {
        var pl = state.Players[seatIndex];
        if (pl.Eliminated) return 0;

        var pz = state.ZonesOf(seatIndex);
        var identity = pl.Identity ?? state.Setup.Identity;
        double bonus = 0;

        // Generic counter value on player upgrades & supports (Web-Shooter, Surveillance Team, Tac Team, Energy Channel, etc.).
        foreach (var z in new[] { Zone.Upgrades, Zone.Supports })
        {
            foreach (var id in pz[z])
            {
                if (!state.Cards.TryGetValue(id, out var card)) continue;
                var totalCounters = card.Counters.Values.Sum();
                if (totalCounters <= 0) continue;

                // Energy Channel (01016): each energy counter deals 2 damage (up to 10!).
                if (card.DefinitionId == "01016")
                    bonus += totalCounters * 8.5 * weights.Villain;
                else
                    bonus += Math.Min(6, totalCounters) * 2.5 * weights.Board;
            }
        }

        // Iron Man (01029): Tech upgrades expand Hero hand size (1 + Tech count, max 7).
        // Stay in Alter-Ego building Tech until at least 3 Tech upgrades are in play!
        if (identity == "iron-man")
        {
            var techCount = pz[Zone.Upgrades].Count(id => engine.HasTrait(state, id, "Tech"));
            bonus += Math.Min(6, techCount) * 14.0 * weights.Board;
            if (pl.Form == Form.Hero && techCount < 3)
                bonus -= (3 - techCount) * 28.0;
            // Credit Aerial (Rocket Boots) so it survives Depth-0 beam pruning to unlock 8-dmg Supersonic Punch & 2-dmg Gauntlets.
            if (pl.Form == Form.Hero && engine.HasTrait(state, pl.IdentityId, "Aerial"))
                bonus += 6.5;
        }

        // Black Panther (01040): each of the 4 Black Panther upgrades scales Wakanda Forever!
        if (identity == "black-panther")
        {
            var bpUpgrades = pz[Zone.Upgrades].Count(id => state.Cards.TryGetValue(id, out var c) && BlackPantherUpgrades.Contains(c.DefinitionId));
            bonus += bpUpgrades * 18.0 * weights.Board;
        }

        // She-Hulk (01019): 6-card Alter-Ego hand vs 4-card Hero hand + 2 free damage on flip to Hero + I Object! (-1 threat).
        // Encourage flipping to Alter-Ego when safe (no other player in Alter-Ego) to fuel her draw/flip engine.
        if (identity == "she-hulk" && pl.Form == Form.AlterEgo)
        {
            var otherAlterEgos = state.Players.Count(other => !other.Eliminated && other.Id != pl.Id && other.Form == Form.AlterEgo);
            if (otherAlterEgos == 0)
                bonus += 15.0;
        }

        return bonus;
    }
}
