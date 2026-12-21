using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.AntMan;
namespace MarvelChampions.Local.Engine.Content.ScarletWitch;

// Scarlet Witch (Cycle 2, C7.6). Her cards count boost icons on encounter cards (rulesheet: whenever a game step or card
// ability determines the exact number); Chaos Control and her Crest change a count (rulings 115, 203, 221, 222).
internal static class Chaos
{
    // Each counted card's window, then the source's continuation (EffectKind.Chosen with Detail and the counted Cards).
    public static void Count(GameState s, string source, List<string> cards, string detail, string? target = null)
    {
        s.Queue.AddRange(GameEngine.CountBoostEffects(source, cards));
        s.Queue.Add(new(EffectKind.Chosen, source, target, Detail: detail, Cards: cards));
    }
    public static int Counted(GameEngine e, GameState s, IEnumerable<string>? cards) => (cards ?? []).Where(s.Cards.ContainsKey).Sum(c => e.CountedBoostIcons(s, c));
    public static bool Counting(InterruptWindow w) => w.Kind is WindowKind.BoostRevealed or WindowKind.BoostCounted;
}

// Scarlet Witch. "Chaos Control" — Interrupt: when boost icons on an encounter card would be counted, discard the top card
// of the encounter deck and count the boost icons on that card instead. (Limit once per phase.)
[Card("15001a")]
internal sealed class ScarletWitchHero : CardScript
{
    static string Limit(GameState s) => "chaos-control:" + (s.Phase is Phase.Villain or Phase.VillainBoundary ? "villain" : "player");
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        Chaos.Counting(w) && s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && s.Cards.ContainsKey(w.SourceId) && (s.Zones[Zone.EncounterDeck].Count > 0 || s.Zones[Zone.EncounterDiscard].Count > 0);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        UseLimit(s.RoundUses, Limit(s));
        if (e.DiscardEncounterCards(s, 1).FirstOrDefault() is not { } top) return false;
        var icons = e.BoostIcons(s, top); s.Cards[w.SourceId].Counters[GameEngine.CountOverride] = icons; w.Amount = icons;
        Emit(s, "Interrupt", $"Chaos Control: {e.Definition(s, top).Name} is counted instead ({icons} boost icon(s)).", id, top);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Chaos Control: count the top card of the encounter deck instead.");
}

// Action: ready Quicksilver. (Limit once per phase.)
[Card("15002")]
internal sealed class QuicksilverAlly : CardScript
{
    static string Limit(GameState s, string id) => "quicksilver-ally:" + id + ":" + (s.Phase is Phase.Villain or Phase.VillainBoundary ? "villain" : "player");
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id) && !s.Cards[id].Ready && CanReady(s, id) && s.RoundUses.GetValueOrDefault(Limit(s, id)) == 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { UseLimit(s.RoundUses, Limit(s, id)); Ready(s, id); Emit(s, "Action", "Quicksilver readies.", id); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Ready Quicksilver";
}
// Hero Action: play a card from your hand, ignoring its resource cost. Discard cards from the top of the encounter deck
// equal to that card's printed resource cost.
[Card("15003")]
internal sealed class ChaosMagic : CardScript
{
    static IEnumerable<string> Playable(GameEngine e, GameState s, string id) => s.Zones[Zone.Hand].Where(c => c != id && e.Definition(s, c).Type != "resource"
        && (e.CanPlay(s, c, out var why, ignorePayment: true) || why == "Insufficient available resources.") && !(GameEngine.Script(s, c).RequiresPlayTarget && e.PlayTargets(s, c).Count != 1));
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Playable(e, s, id).Any();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var cards = Playable(e, s, id).ToList();
        if (cards.Count == 0) { Emit(s, "Fizzle", "Chaos Magic: no card to play.", id); return; }
        e.Pause(s, id, "Chaos Magic: play a card from your hand, ignoring its resource cost.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!; if (!s.Zones[Zone.Hand].Contains(card)) return;
        var cost = Math.Max(0, e.Definition(s, card).Cost);
        var discarded = e.DiscardEncounterCards(s, cost);
        Emit(s, "Action", $"Chaos Magic: {discarded.Count} encounter card(s) discarded; {e.Definition(s, card).Name} is played for free.", effect.SourceId);
        e.OpenPayment(s, card, int.MaxValue / 2);
    }
}
// Hero Action: discard the top 3 cards of the encounter deck. For each, by its counted boost icons: 0, deal 2 damage to an
// enemy; 1, remove 2 threat from a scheme; 2, draw 1 card; 3 or more, place a status card on a character. Each is resolved
// separately (ruling 9; counts: ruling 115).
[Card("15004")]
internal sealed class HexBolt : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        Chaos.Count(s, id, e.DiscardEncounterCards(s, 3), "resolve");
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "resolve")
        {
            var results = (effect.Cards ?? []).Where(s.Cards.ContainsKey).Select(c => e.CountedBoostIcons(s, c)).ToList();
            Emit(s, "Action", "Hex Bolt counts " + string.Join(", ", results) + " boost icon(s).", id);
            // Resolve them in order: each prepended effect runs before the previous one.
            foreach (var icons in Enumerable.Reverse(results))
                e.Prepend(s, icons switch
                {
                    0 => new Effect(EffectKind.Target, id, Amount: 2, Detail: "damage"),
                    1 => new Effect(EffectKind.Target, id, Amount: 2, Detail: "scheme"),
                    2 => new Effect(EffectKind.Draw, id, Amount: 1),
                    _ => new Effect(EffectKind.Chosen, id, Detail: "status"),
                });
            return;
        }
        if (effect.Detail == "status")
        {
            var options = new List<(string, string, List<Effect>)>();
            foreach (var enemy in e.EnemyTargets(s))
            {
                options.Add(("stun:" + enemy, "Stun " + e.TargetName(s, enemy), [new(EffectKind.Chosen, id, enemy, Detail: "stun")]));
                options.Add(("confuse:" + enemy, "Confuse " + e.TargetName(s, enemy), [new(EffectKind.Chosen, id, enemy, Detail: "confuse")]));
            }
            foreach (var friend in GameEngine.FriendlyCharacters(s)) // "a character": a team-mate's too (Q2 LC-80)
                options.Add(("tough:" + friend, "Tough on " + e.TargetName(s, friend), [new(EffectKind.Chosen, id, friend, Detail: "tough")]));
            e.Pause(s, id, "Hex Bolt: place a status card on a character.", options); return;
        }
        var target = effect.TargetId!;
        var status = GameEngine.CharacterPlayer(s, target) >= 0 ? GameEngine.CharacterStatus(s, target) : e.EnemyStatus(s, target);
        if (effect.Detail == "stun") status.Stunned = 1; else if (effect.Detail == "confuse") status.Confused = 1; else if (GameEngine.CharacterPlayer(s, target) >= 0) e.GainTough(s, target); else status.Tough = 1;
        Emit(s, "Status", $"Hex Bolt: {e.TargetName(s, target)} gets a {effect.Detail} status card.", id, target);
    }
}
// Hero Action (attack): deal 5 damage to an enemy and discard the top 2 cards of the encounter deck; 1 more damage for
// each boost icon discarded this way.
[Card("15005")]
internal sealed class MolecularDecay : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        Chaos.Count(s, id, e.DiscardEncounterCards(s, 2), "damage", target);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var icons = Chaos.Counted(e, s, effect.Cards);
        if (effect.TargetId is { } t && e.EnemyTargets(s, true).Contains(t)) e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, t, 5 + icons, Detail: "attack"));
    }
}
// Hero Interrupt: when an encounter card is revealed from the encounter deck, cancel all of its effects and discard it.
// Discard cards from the top of the encounter deck equal to its boost icons.
[Card("15006")]
internal sealed class WarpReality : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.EncounterReveal && s.Player.Form == Form.Hero && s.Cards.ContainsKey(w.SourceId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var card = w.SourceId;
        s.Queue.RemoveAll(x => x.Kind == EffectKind.FinishReveal && x.SourceId == card);
        e.Discard(s, card); w.Cancelled = true; e.FinishWindow(s);
        Emit(s, "Interrupt", "Warp Reality cancels " + e.Definition(s, card).Name + ".", id, card);
        e.Prepend(s, [.. GameEngine.CountBoostEffects(id, [card]), new Effect(EffectKind.Chosen, id, card, Detail: "discard")]);
        return true;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var n = e.CountedBoostIcons(s, effect.TargetId!);
        Emit(s, "Interrupt", $"Warp Reality: {e.DiscardEncounterCards(s, n).Count} encounter card(s) discarded.", effect.SourceId);
    }
}
// Alter-Ego Action: exhaust Agatha Harkness → look at the top 3 cards of your deck; add 1 to your hand and place the rest
// on the bottom of your deck.
[Card("15007")]
internal sealed class AgathaHarkness : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id) && s.Zones[Zone.PlayerDeck].Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Agatha Harkness: add 1 card to your hand; the others go to the bottom of your deck.", s.Zones[Zone.PlayerDeck].Take(3).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var top = s.Zones[Zone.PlayerDeck].Take(3).ToList(); if (!top.Contains(effect.TargetId!)) return;
        Move(s, effect.TargetId!, Zone.Hand);
        foreach (var c in top.Where(c => c != effect.TargetId)) { s.Zones[Zone.PlayerDeck].Remove(c); s.Zones[Zone.PlayerDeck].Add(c); }
        Emit(s, "Search", "Agatha Harkness: 1 card added to your hand.", effect.SourceId);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Look at the top 3 cards; take 1";
}
// Hero Interrupt: when a friendly character would take any amount of damage, discard Magic Shield → prevent 3 of it.
[Card("15008")]
internal sealed class MagicShield : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.Amount > 0 && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id)
        && GameEngine.FriendlyCharacters(s).Contains(w.TargetId); // any player's (RR "Friendly"; Q2 LC-81)
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    { e.Discard(s, id); w.Amount = Math.Max(0, w.Amount - 3); Emit(s, "Interrupt", "Magic Shield prevented 3 damage.", id); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Magic Shield: discard it to prevent 3 damage.");
}
// Interrupt: when boost icons on an encounter card are counted, exhaust Scarlet Witch's Crest → increase or decrease them
// by 1 for this count (one card at a time: ruling 115).
[Card("15009")]
internal sealed class ScarletWitchsCrest : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => Chaos.Counting(w) && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && s.Cards.ContainsKey(w.SourceId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        // The direction is asked as the window closes, before the count is used.
        w.After.Insert(0, new Effect(EffectKind.Chosen, id, w.SourceId, Detail: "direction"));
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var card = effect.TargetId!;
        if (effect.Detail == "direction")
        {
            e.Pause(s, id, $"Scarlet Witch's Crest: {e.Definition(s, card).Name} counts as 1 more or 1 less boost icon?",
                [("more", "1 more", [new(EffectKind.Chosen, id, card, 1, Detail: "adjust")]), ("less", "1 less", [new(EffectKind.Chosen, id, card, -1, Detail: "adjust")])]);
            return;
        }
        s.Cards[card].Counters[GameEngine.CountDelta] = s.Cards[card].Counters.GetValueOrDefault(GameEngine.CountDelta) + effect.Amount;
        Emit(s, "Interrupt", $"Scarlet Witch's Crest: {(effect.Amount > 0 ? "+1" : "-1")} boost icon for this count.", id, card);
    }
    public override CardPresentation Presentation => new(OfferDescription: "Scarlet Witch's Crest: exhaust to count 1 more or 1 less boost icon.");
}

// Response: after Speed thwarts, ready him. (Limit once per round.)
[Card("15010")]
internal sealed class SpeedAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyThwarted && ev.SourceId == id && s.RoundUses.GetValueOrDefault("speed:" + id) == 0)
            yield return new(id, AbilityType.Response, Offer: ("Speed: ready him?", "ready", "Ready Speed"), Effects: [new(EffectKind.Chosen, id, Detail: "ready")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    { if (s.Zones[Zone.Allies].Contains(effect.SourceId)) { UseLimit(s.RoundUses, "speed:" + effect.SourceId); Ready(s, effect.SourceId); } }
}
// Response: after Wiccan thwarts, discard the top card of the encounter deck; 1 damage to an enemy per boost icon.
[Card("15011")]
internal sealed class Wiccan : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyThwarted && ev.SourceId == id)
            yield return new(id, AbilityType.Response, Offer: ("Wiccan: discard the top encounter card for damage?", "discard", "Discard and deal damage"), Effects: [new(EffectKind.Chosen, id, Detail: "discard")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "discard")
        {
            var cards = e.DiscardEncounterCards(s, 1);
            e.Prepend(s, [.. GameEngine.CountBoostEffects(id, cards), new Effect(EffectKind.Chosen, id, Detail: "damage", Cards: cards)]); return;
        }
        var icons = Chaos.Counted(e, s, effect.Cards);
        if (icons > 0) e.Prepend(s, new Effect(EffectKind.Target, id, Amount: icons, Detail: "damage"));
    }
}
// Hero Action (thwart): remove 6 threat from the main scheme; paid with a [mental] resource, this thwart ignores crisis.
[Card("15012")]
internal sealed class CrisisAverted : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.MainScheme.Threat > 0 || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        if (symbols.Contains("Mental")) s.Cards[id].Counters[GameEngine.IgnoreCrisis] = 1;
        if (e.SchemeTargets(s, id).Contains(s.MainScheme.CardId)) e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 6), new Effect(EffectKind.Chosen, id));
        else { s.Cards[id].Counters.Remove(GameEngine.IgnoreCrisis); Emit(s, "Fizzle", "Crisis Averted: a crisis icon protects the main scheme.", id); }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => s.Cards[effect.SourceId].Counters.Remove(GameEngine.IgnoreCrisis);
}
// Hero Action (thwart): remove 2 threat from a scheme; paid with a [mental] resource, 2 more from a different scheme.
[Card("15013")]
internal sealed class Multitasking : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        if (target is null) return;
        s.Queue.Add(new(EffectKind.RemoveThreat, id, target, 2));
        if (symbols.Contains("Mental")) s.Queue.Add(new(EffectKind.Chosen, id, target));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var others = e.SchemeTargets(s, effect.SourceId).Where(t => t != effect.TargetId).ToList();
        if (others.Count > 0) e.Pause(s, effect.SourceId, "Multitasking: remove 2 threat from a different scheme.", others.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.RemoveThreat, effect.SourceId, t, 2) })).ToList());
    }
}
// Hero Action (attack): the villain schemes. Deal 4 damage to the villain. Guard is checked as the attack is initiated:
// a guard minion entering during the villain's scheme does not stop the damage (FFG ruling, May 2023).
[Card("15014","34019")]
internal sealed class SwiftRetribution : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        var attackable = e.EnemyTargets(s, true).Contains(s.Villain.CardId);
        s.Queue.Add(new(EffectKind.Activate, s.Villain.CardId, Detail: "scheme"));
        if (attackable) s.Queue.Add(new(EffectKind.Chosen, id, s.Villain.CardId));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    { if (e.EnemyTargets(s).Contains(effect.TargetId!)) e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, effect.TargetId, 4, Detail: "attack")); }
}
// Response (attack): after your hero thwarts and removes all threat from a scheme, deal 3 damage to an enemy.
[Card("15015")]
internal sealed class TurnTheTide : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.SchemeCleared && (s.Player.Form == Form.Hero || GameEngine.Script(s, w.SourceId) is CivilWar.Impersonation) && (e.EnemyTargets(s, true).Count > 0 || s.Player.Status.Stunned > 0);
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return false; }
        e.QueueTarget(s, id, EffectKind.Damage, 3, "attack"); return false;
    }
}
// Play only if your identity has the Mystic trait. Action: draw 2 cards; choose and discard 1 card from your hand.
[Card("15019","45052")]
internal sealed class SpiritualMeditation : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Mystic");
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) { s.Queue.Add(new(EffectKind.Draw, id, Amount: 2)); s.Queue.Add(new(EffectKind.Chosen, id)); }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is not null || s.Zones[Zone.Hand].Count == 0) return;
        e.Pause(s, effect.SourceId, "Spiritual Meditation: discard 1 card from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, effect.SourceId, c) })).ToList());
    }
}
// Play only if your identity has the Avenger trait. Hero Action (attack): deal 2 damage to the villain, and X more (to a
// maximum of 3), where X is the villain's stage number.
[Card("15028")]
internal sealed class Browbeat : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && Size.Avenger(e, s) && (e.EnemyTargets(s, true).Contains(s.Villain.CardId) || s.Player.Status.Stunned > 0);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        e.Prepend(s, new Effect(EffectKind.Damage, id, s.Villain.CardId, 2 + Math.Min(3, Size.VillainStage(e, s)), Detail: "attack"));
    }
}
// Hero Interrupt: when an ally you control attacks, it gets +3 ATK for that attack. After that attack resolves, discard
// that ally.
[Card("15029")]
internal sealed class LastStand : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.AllyAttacking && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount += 3; w.After.Add(new(EffectKind.Discard, id, w.SourceId));
        Emit(s, "Interrupt", "Last Stand: +3 ATK for this attack; the ally is discarded after it.", id); return false;
    }
}
// Hero Action (thwart): the villain attacks you. Remove 4 threat from the main scheme.
[Card("15030", "27013", "32015")]
internal sealed class BaitAndSwitch : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        s.Queue.Add(new(EffectKind.Activate, s.Villain.CardId, Detail: "attack"));
        s.Queue.Add(new(EffectKind.Chosen, id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    { if (e.SchemeTargets(s, effect.SourceId).Contains(s.MainScheme.CardId)) e.Prepend(s, new Effect(EffectKind.RemoveThreat, effect.SourceId, s.MainScheme.CardId, 4)); }
}
// Alter-Ego Action: heal damage from your alter-ego equal to your REC.
[Card("15031", "46022")]
internal sealed class Recuperation : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Health < s.Player.MaxHealth;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.Heal(s, s.Player.IdentityId, e.Value(s, s.Player.IdentityId, Stat.Recovery));
}
