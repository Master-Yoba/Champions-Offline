using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Bots;

public sealed record VillainReplyEstimate(
    double ExpectedThreatAdded,
    double ThreatAfterReply,
    int SchemeLimit,
    bool SchemeOutRisk,
    double ExpectedDamageToSeat,
    bool HeroLethalRisk);

// Generic state evaluator + expected Villain Phase reply estimator.
// Reads strictly open information (and visible hands outside Peril).
public static class StateEvaluator
{
    public const double VictoryScore = 1_000_000.0;
    public const double DefeatScore = -1_000_000.0;
    private const double ExpectedBoostIcons = 1.3;

    public static VillainReplyEstimate EstimateVillainReply(GameEngine engine, GameState state, int seatIndex)
    {
        var activePlayers = state.Players.Count(p => !p.Eliminated);
        var scheme = state.MainScheme;
        var schemeDef = state.Cards.ContainsKey(scheme.CardId) ? engine.Definition(state, scheme.CardId) : null;
        state.Cards.TryGetValue(scheme.CardId, out var sc);

        // Step 1: base escalation threat per active player + acceleration icons/tokens.
        var baseEscalation = schemeDef is null
            ? activePlayers
            : (schemeDef.EscalationFixed ? schemeDef.EscalationThreat : schemeDef.EscalationThreat * activePlayers);
        var accelTokens = sc?.Counters.GetValueOrDefault("acceleration", 0) ?? 0;
        var accelIcons = 0;
        foreach (var ssId in state.Zones[Zone.SideSchemes])
        {
            if (state.Cards.ContainsKey(ssId))
                accelIcons += engine.Definition(state, ssId).Acceleration;
        }
        double expectedThreat = baseEscalation + accelTokens + accelIcons;

        // Step 2: villain activations (scheme vs. attack) + engaged minion activations.
        var villain = state.Villain;
        var villainStunned = villain.Status.Stunned > 0;
        var villainConfused = villain.Status.Confused > 0;
        var villainAtk = state.Cards.ContainsKey(villain.CardId) ? engine.Value(state, villain.CardId, Stat.Attack) : 2;
        var villainSch = state.Cards.ContainsKey(villain.CardId) ? engine.Value(state, villain.CardId, Stat.Scheme) : 1;
        var villainText = state.Cards.ContainsKey(villain.CardId) ? engine.Definition(state, villain.CardId).Text : "";
        var boostMult = villainText.Contains("additional boost card", StringComparison.OrdinalIgnoreCase)
            || villainText.Contains("two boost cards", StringComparison.OrdinalIgnoreCase) ? 2.0 : 1.0;
        var expectedBoost = ExpectedBoostIcons * boostMult;

        double expectedDamageToSeat = 0;
        for (var i = 0; i < state.Players.Count; i++)
        {
            var pl = state.Players[i];
            if (pl.Eliminated) continue;
            var pz = state.ZonesOf(i);
            var engagedMinions = state.Zones[Zone.Minions]
                .Where(m => state.Cards.TryGetValue(m, out var mi) && (mi.AssignedTo == pl.Id || (mi.AssignedTo is null && i == state.CurrentPlayer)))
                .ToList();

            if (pl.Form == Form.AlterEgo)
            {
                if (!villainConfused)
                    expectedThreat += villainSch + expectedBoost;
                foreach (var mId in engagedMinions)
                {
                    if (state.Cards[mId].Status.Confused == 0)
                        expectedThreat += engine.Value(state, mId, Stat.Scheme);
                }
            }
            else if (i == seatIndex)
            {
                if (!villainStunned)
                {
                    var rawHit = villainAtk + expectedBoost;
                    // Allies AND the hero ready at the end of the Player Phase, so an ally can chump-block
                    // or the hero can defend with its printed DEF to avoid lethal!
                    var hasTough = pl.Status.Tough > 0;
                    var hasChump = pz[Zone.Allies].Count > 0;
                    if (hasTough) rawHit = 0;
                    else if (hasChump) rawHit *= 0.25;
                    expectedDamageToSeat += rawHit;
                }
                foreach (var mId in engagedMinions)
                {
                    if (state.Cards[mId].Status.Stunned == 0)
                        expectedDamageToSeat += engine.Value(state, mId, Stat.Attack);
                }
            }
        }

        var threatAfter = scheme.Threat + expectedThreat;
        var schemeLimit = Math.Max(1, scheme.Limit);
        var schemeOutRisk = threatAfter >= schemeLimit;
        var hero = state.Players[seatIndex];
        var heroLethalRisk = !hero.Eliminated && hero.Form == Form.Hero && expectedDamageToSeat >= hero.Health;

        return new(expectedThreat, threatAfter, schemeLimit, schemeOutRisk, expectedDamageToSeat, heroLethalRisk);
    }

    public static double Evaluate(GameEngine engine, GameState state, int seatIndex, SeatWeights weights)
    {
        if (state.Phase == Phase.GameOver)
            return state.Result == "Victory" ? VictoryScore - state.Turn * 10.0 : DefeatScore + state.Turn * 10.0;

        double score = 0;
        var reply = EstimateVillainReply(engine, state, seatIndex);

        // 1. Progress: villain stage & HP (all active villains).
        // On Stage 2+ (closing out the scenario), race villain HP aggressively!
        foreach (var v in state.Villains)
        {
            if (v.Defeated)
            {
                score += 280.0 * weights.Villain;
                continue;
            }
            score += (v.Stage - 1) * 260.0 * weights.Villain;
            var damageDone = Math.Max(0, v.MaxHealth - v.Health);
            // Stage 1: prioritize setup in early rounds (1-3), then push damage from round 4+; Stage 2+: race to finish!
            var perHp = v.Stage >= 2 ? 12.2 : (state.Round <= 3 ? 5.5 : 8.5);
            score += damageDone * perHp * weights.Villain;
            // Strong finisher push when villain is close to defeat.
            if (v.Health <= 12) score += (13 - v.Health) * 6.0 * weights.Villain;
            if (v.Status.Tough > 0) score -= 16.0 * weights.Villain;
            if (v.Status.Stunned > 0) score += 22.0 * weights.Protect;
            if (v.Status.Confused > 0) score += 20.0 * weights.Threat;
        }

        // Encounter attachments on enemies (e.g., Charge, Armored Rhino Suit, Sonic Converter) are dangerous!
        // Retaliate-only attachments (Solid-Sound Body) are rarely worth burning a whole turn + 3 resources to discard.
        foreach (var attId in state.Zones[Zone.Attachments])
        {
            if (!state.Cards.TryGetValue(attId, out var att)) continue;
            if (att.OwnerId == "encounter")
            {
                var attText = engine.Definition(state, attId).Text;
                var retaliateOnly = attText.Contains("retaliate", StringComparison.OrdinalIgnoreCase)
                    && !attText.Contains("+", StringComparison.Ordinal)
                    && !attText.Contains("overkill", StringComparison.OrdinalIgnoreCase);
                var basePen = retaliateOnly ? 10.0 : 24.0;
                var chip = att.Damage + att.Counters.GetValueOrDefault("damage", 0) + att.Counters.GetValueOrDefault("armor", 0);
                score -= Math.Max(4.0, basePen - chip * 4.5) * weights.Villain;
            }
        }

        // 2. Main scheme threat & safety cliff (safety overrides focus).
        // Keeping threat low prevents surprise Advance / boost-spike scheme-outs.
        var scheme = state.MainScheme;
        var isFinalMainScheme = state.Zones[Zone.MainSchemeDeck].Count == 0;
        var threatRatio = (double)scheme.Threat / Math.Max(1, scheme.Limit);
        score -= scheme.Threat * 9.8 * weights.Threat;
        score -= threatRatio * threatRatio * 85.0 * weights.Threat;
        // Account for expected threat added in the upcoming Villain Phase (so Alter-Ego pays its real threat cost).
        score -= reply.ExpectedThreatAdded * 5.8 * weights.Threat;
        // Safety cliff: risking scheme-out on the upcoming villain phase (include boost/Advance buffer).
        // Scale by how many main schemes remain: final scheme is game-over (1.0), penultimate (0.22), 2+ left (0.06).
        var schemesLeft = state.Zones[Zone.MainSchemeDeck].Count;
        var cliffMult = schemesLeft == 0 ? 1.0 : schemesLeft == 1 ? 0.22 : 0.06;
        if (reply.SchemeOutRisk)
            score -= (340.0 + (reply.ThreatAfterReply - reply.SchemeLimit) * 42.0) * cliffMult;
        else if (reply.ThreatAfterReply + 2.0 >= reply.SchemeLimit)
            score -= 160.0 * cliffMult * weights.Threat;
        else if (reply.ThreatAfterReply + 3.5 >= reply.SchemeLimit)
            score -= 75.0 * cliffMult * weights.Threat;

        // 3. Side schemes (Crisis / Acceleration / Hazard are high priority).
        foreach (var ssId in state.Zones[Zone.SideSchemes])
        {
            if (!state.Cards.TryGetValue(ssId, out var ss)) continue;
            var def = engine.Definition(state, ssId);
            var threat = ss.Counters.GetValueOrDefault("threat", 0);
            var hpBoostPenalty = def.Text.Contains("villain gets +", StringComparison.OrdinalIgnoreCase) ? 32.0 : 0.0;
            var iconPenalty = def.Crisis * 36.0 + def.Acceleration * 38.0 + def.Hazard * 26.0 + hpBoostPenalty;
            score -= (20.0 + iconPenalty + threat * 9.0) * weights.Threat;
        }

        // 4. Engaged minions (danger + Guard/Quickstrike/Overkill).
        foreach (var mId in state.Zones[Zone.Minions])
        {
            if (!state.Cards.TryGetValue(mId, out var m)) continue;
            var atk = engine.Value(state, mId, Stat.Attack);
            var sch = engine.Value(state, mId, Stat.Scheme);
            var hp = Math.Max(1, engine.HitPoints(state, mId) - m.Damage);
            var keywordPenalty = (engine.HasKeyword(state, mId, Keyword.Guard) ? 18.0 : 0.0)
                + (engine.HasKeyword(state, mId, Keyword.Patrol) ? 14.0 : 0.0)
                + (m.Status.Tough > 0 ? 6.0 : 0.0);
            var statusRelief = (m.Status.Stunned > 0 ? 5.0 : 0.0) + (m.Status.Confused > 0 ? 4.0 : 0.0);
            score -= (10.0 + atk * 5.5 + sch * 4.0 + hp * 3.0 + keywordPenalty - statusRelief) * weights.Minions;
        }

        // 5. All players: HP, survival, board presence (allies, upgrades, supports), and hand.
        for (var i = 0; i < state.Players.Count; i++)
        {
            var pl = state.Players[i];
            var isMe = i == seatIndex;
            if (pl.Eliminated)
            {
                score -= 400.0;
                continue;
            }

            var pz = state.ZonesOf(i);
            var hpRatio = (double)pl.Health / Math.Max(1, pl.MaxHealth);
            score += pl.Health * (isMe ? 3.8 : 2.6) * weights.Protect;
            if (hpRatio < 0.50) score -= (0.50 - hpRatio) * 110.0 * weights.Protect;
            if (isMe)
            {
                score -= reply.ExpectedDamageToSeat * 2.8 * weights.Protect;
                if (reply.HeroLethalRisk)
                    score -= 260.0 + (reply.ExpectedDamageToSeat - pl.Health) * 35.0;
                else if (pl.Form == Form.Hero && pl.Health <= 3 && state.Villain.Status.Stunned == 0)
                    score -= (4 - pl.Health) * 26.0 * weights.Protect;
                else if (pl.Form == Form.Hero && pz[Zone.Allies].Count == 0 && pl.Health <= 5 && state.Villain.Status.Stunned == 0)
                    score -= (6 - pl.Health) * 16.0 * weights.Protect;
            }

            if (pl.Status.Tough > 0) score += 16.0 * weights.Protect;
            if (pl.Status.Stunned > 0) score -= 11.0;
            if (pl.Status.Confused > 0) score -= 9.0;

            // Characters ready at the end of the player phase, so unused Ready status has only minor value.
            if (state.Cards.TryGetValue(pl.IdentityId, out var idCard) && idCard.Ready)
                score += 0.4;
            // Constant Hero-form preference (never conditioned on hpRatio, so healing in Alter-Ego is always rewarded!).
            if (pl.Form == Form.AlterEgo && state.Villain.Status.Confused == 0)
            {
                score -= 16.0 * weights.Threat;
                // In multi-handed play, strongly forbid having multiple heroes in Alter-Ego on the same round!
                var otherAlterEgos = state.Players.Count(other => !other.Eliminated && other.Id != pl.Id && other.Form == Form.AlterEgo);
                if (isMe && otherAlterEgos > 0 && state.Round > 1)
                    score -= 85.0 * weights.Threat;
            }

            // Allies: high value (repeated activations + chump-block insurance).
            foreach (var aId in pz[Zone.Allies])
            {
                if (!state.Cards.TryGetValue(aId, out var a)) continue;
                var remHp = Math.Max(1, engine.HitPoints(state, aId) - a.Damage);
                var aAtk = engine.Value(state, aId, Stat.Attack);
                var aThw = engine.Value(state, aId, Stat.Thwart);
                // First ally provides chump-block insurance (via EstimateVillainReply); keep ready bonus tiny so allies activate!
                var allyVal = 10.0 + remHp * 3.2 + (aAtk + aThw) * 2.4 + (a.Ready ? 0.4 : 0.0) + (a.Status.Tough > 0 ? 8.0 : 0.0);
                score += allyVal * weights.Board;
            }

            // Upgrades & supports: build economy/stat engines early, pivot to damage/thwart/allies late.
            var economyDecay = Math.Max(0.30, 1.20 - state.Round * 0.13);
            foreach (var z in new[] { Zone.Upgrades, Zone.Supports })
            {
                foreach (var uId in pz[z])
                {
                    if (!state.Cards.TryGetValue(uId, out var u)) continue;
                    var def = engine.Definition(state, uId);
                    var text = def.Text;
                    var isEconomy = text.Contains("generate a", StringComparison.OrdinalIgnoreCase)
                        || text.Contains("reduce the cost", StringComparison.OrdinalIgnoreCase)
                        || text.Contains("draw 1 card", StringComparison.OrdinalIgnoreCase)
                        || text.Contains("draws 1 card", StringComparison.OrdinalIgnoreCase)
                        || text.Contains("draw 2 card", StringComparison.OrdinalIgnoreCase)
                        || text.Contains("hand size", StringComparison.OrdinalIgnoreCase);
                    var isStatBoost = text.Contains("+1 THW", StringComparison.OrdinalIgnoreCase)
                        || text.Contains("+1 ATK", StringComparison.OrdinalIgnoreCase)
                        || text.Contains("+1 DEF", StringComparison.OrdinalIgnoreCase)
                        || text.Contains("gets +", StringComparison.OrdinalIgnoreCase);
                    var isDisposable = text.Contains("and discard it", StringComparison.OrdinalIgnoreCase)
                        || text.Contains($"discard {def.Name}", StringComparison.OrdinalIgnoreCase);
                    var baseVal = isDisposable
                        ? 3.0
                        : isEconomy ? 26.0 * economyDecay
                        : isStatBoost ? 20.0 * Math.Max(0.55, economyDecay)
                        : 13.0 * economyDecay;
                    if (!isDisposable)
                        baseVal += Math.Min(3, def.Cost) * 1.5 * economyDecay;
                    if (u.Ready) baseVal += 0.2;
                    score += baseVal * weights.Board;
                }
            }

            score += BotHints.ScorePlayer(engine, state, i, weights);

            // During Player Phase, players redraw up to Hand Size at end of turn (low hoard value).
            // During Villain Phase, cards in hand ARE next turn's hand — don't waste Backflip on 1 dmg,
            // while still allowing Backflip on 2+ dmg and Enhanced Spider-Sense / Emergency on real threats.
            var hand = BotVisibility.VisibleHand(engine, state, i);
            var handWeight = state.Phase == Phase.Villain ? 4.2 : 0.5;
            score += hand.Count * handWeight;
        }

        return score;
    }

    // Estimates the keep-value of a card in hand (used for canonical payment ordering,
    // mulligan, and end-of-turn discard). Higher = prefer to keep in hand.
    public static double CardKeepValue(GameEngine engine, GameState state, string cardId, SeatWeights weights)
    {
        if (!state.Cards.ContainsKey(cardId)) return 0;
        var def = engine.Definition(state, cardId);
        var cost = def.Cost;

        // Dedicated resource cards (Energy, Genius, Strength) are meant to be spent as payment.
        if (def.Type == "resource") return 1.5;

        double val = 5.0;
        if (def.Aspect == "hero" && (def.Cost >= 2 || def.Text.Contains("upgrade you control", StringComparison.OrdinalIgnoreCase)))
            val += 2.0; // Protect high-impact hero signature cards (Wakanda Forever!, Gamma Slam, etc.)
        if (def.Type is "upgrade" or "support")
        {
            val += 4.5;
            if (def.Text.Contains("generate a", StringComparison.OrdinalIgnoreCase) || def.Text.Contains("reduce the cost", StringComparison.OrdinalIgnoreCase))
                val += 5.0;
            if (def.Text.Contains("draw 1 card", StringComparison.OrdinalIgnoreCase))
                val += 4.0;
        }
        else if (def.Type == "ally")
        {
            val += 4.0 * weights.Board;
        }
        else if (def.Type == "event")
        {
            if (def.Text.Contains("(thwart)", StringComparison.OrdinalIgnoreCase)) val += 2.5 * weights.Threat;
            if (def.Text.Contains("(attack)", StringComparison.OrdinalIgnoreCase)) val += 2.5 * weights.Villain;
            if (def.Text.Contains("(defense)", StringComparison.OrdinalIgnoreCase)) val += 2.2 * weights.Protect;
            if (def.Text.Contains("ally", StringComparison.OrdinalIgnoreCase) && def.Text.Contains("into play", StringComparison.OrdinalIgnoreCase))
                val += 4.5 * weights.Board;
            if (def.Text.Contains("deal 5", StringComparison.OrdinalIgnoreCase)
                || def.Text.Contains("deal 6", StringComparison.OrdinalIgnoreCase)
                || def.Text.Contains("deal 7", StringComparison.OrdinalIgnoreCase)
                || def.Text.Contains("deal 8", StringComparison.OrdinalIgnoreCase)
                || def.Text.Contains("stun", StringComparison.OrdinalIgnoreCase)
                || def.Text.Contains("confuse", StringComparison.OrdinalIgnoreCase))
                val += 4.0;
        }

        // Compare cost against next turn's hand size (not current end-of-turn leftover count).
        var handSize = Math.Max(4, engine.HandSize(state));
        if (cost >= handSize) val -= 2.5;
        return val;
    }
}
