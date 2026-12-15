using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.AntMan;
namespace MarvelChampions.Local.Engine.Content.Quicksilver;

// Quicksilver (Cycle 2, C7.5). He repeats basic powers by readying (Super Speed, Always Be Running).
internal static class Speed
{
    // A sibling in play (Superpowered Siblings): an ally with that subtitle (Scarlet Witch / Wanda Maximoff, Quicksilver /
    // Pietro Maximoff) or that identity.
    public static bool InPlay(GameEngine e, GameState s, string name) =>
        s.Zones[Zone.Allies].Any(a => e.Definition(s, a).Subname == name) || e.Definition(s, s.Player.IdentityId) is var d && (d.Name == name || d.Subname == name);
    public static bool QuicksilverCard(GameEngine e, GameState s, string card) => e.Definition(s, card).SetCode == e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode;
    public static void ReadyHero(GameState s, string source)
    {
        if (s.Cards[s.Player.IdentityId].Ready || !CanReady(s, s.Player.IdentityId)) return;
        Ready(s, s.Player.IdentityId); Emit(s, "Ready", "Quicksilver readies.", source);
    }
}

// Quicksilver. "Super Speed" — Response: after you use one of Quicksilver's basic powers (THW, ATK or DEF), ready him
// (limit once per phase). After the basic action concludes; not when a status card replaced it (rulings 182, FAQ 1.4).
[Card("14001a")]
internal sealed class QuicksilverHero : CardScript
{
    static string Limit(GameState s) => "super-speed:" + (s.Phase is Phase.Villain or Phase.VillainBoundary ? "villain" : "player");
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.BasicPowerUsed || ev.SourceId != s.Player.IdentityId || s.RoundUses.GetValueOrDefault(Limit(s)) > 0) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Super Speed: ready Quicksilver?", "ready", "Ready Quicksilver"), Effects: [new(EffectKind.Chosen, id, Detail: "super-speed")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "super-speed" || s.Cards[s.Player.IdentityId].Ready) return;
        UseLimit(s.RoundUses, Limit(s)); Speed.ReadyHero(s, effect.SourceId);
    }
}
// Pietro Maximoff and Wanda Maximoff. "Superpowered Siblings" — Action: discard 2 cards from your hand → draw 2 cards (3 if
// the other sibling, Wanda or Pietro Maximoff, is in play). (Limit once per round.)
[Card("14001b", "15001b")]
internal sealed class SuperpoweredSiblings : CardScript
{
    const string Limit = "superpowered-siblings";
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit) == 0 && s.Zones[Zone.Hand].Count >= 2;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit);
        e.PauseMulti(s, id, "Superpowered Siblings: discard 2 cards from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList(), 2, 2);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        e.Prepend(s, new Effect(EffectKind.Draw, effect.SourceId, Amount: Speed.InPlay(e, s, s.Cards[effect.SourceId].DefinitionId == "14001b" ? "Wanda Maximoff" : "Pietro Maximoff") ? 3 : 2));
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Superpowered Siblings: discard 2, draw 2";
}

// Interrupt: when you use one of Scarlet Witch's basic powers, discard the top card of the encounter deck; she gets +1 to
// that power for each boost icon discarded.
[Card("14002")]
internal sealed class ScarletWitchAlly : CardScript
{
    public override int AllyPowerBonus(GameEngine e, GameState s, string id, bool attack)
    {
        var icons = e.DiscardEncounterCards(s, 1).Sum(c => e.BoostIcons(s, c));
        Emit(s, "Interrupt", $"Scarlet Witch: +{icons} for this use.", id); return icons;
    }
}
// Hero Action: ready Quicksilver.
[Card("14003")]
internal sealed class AlwaysBeRunning : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Speed.ReadyHero(s, id);
}
// Hero Action: choose two of the following (the same twice allowed): deal 2 damage to an enemy; remove 2 threat from a
// scheme. The options are chosen first, then resolved as separate sentences (ruling 175).
[Card("14004")]
internal sealed class DoubleTime : CardScript
{
    static List<(string, string, List<Effect>)> Options(GameEngine e, GameState s, string id, string step)
    {
        var options = new List<(string, string, List<Effect>)>();
        if (e.EnemyTargets(s).Count > 0) options.Add(("damage", "Deal 2 damage to an enemy", [new(EffectKind.Chosen, id, Detail: step + ":damage")]));
        if (e.SchemeTargets(s, id).Count > 0) options.Add(("threat", "Remove 2 threat from a scheme", [new(EffectKind.Chosen, id, Detail: step + ":threat")]));
        return options;
    }
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Options(e, s, id, "").Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.Pause(s, id, "Double Time: choose the first option.", Options(e, s, id, "first"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var parts = effect.Detail!.Split(':');
        if (parts[0] == "first") { e.Pause(s, id, "Double Time: choose the second option.", Options(e, s, id, "second:" + parts[1])); return; }
        // Both chosen: resolve the first, then the second.
        foreach (var option in new[] { parts[2], parts[1] })
            e.Prepend(s, option == "damage" ? new Effect(EffectKind.Target, id, Amount: 2, Detail: "damage") : new Effect(EffectKind.Target, id, Amount: 2, Detail: "scheme"));
    }
}
// Max 1 per phase. Hero Action: you get +2 THW, +2 ATK and +2 DEF until the end of the round.
[Card("14005")]
internal sealed class MaximumVelocity : CardScript
{
    const string Limit = "maximum-velocity";
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.TurnUses.GetValueOrDefault(Limit) == 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        UseLimit(s.TurnUses, Limit);
        foreach (var stat in new[] { Stat.Thwart, Stat.Attack, Stat.Defense }) s.LastingEffects.Add(new(LastingKind.StatModifier, id, 2, Expiry.EndOfRound, s.Player.IdentityId, stat));
        Emit(s, "Action", "Maximum Velocity: +2 THW, +2 ATK and +2 DEF until the end of the round.", id);
    }
}
// Cost X. Hero Action: stun X enemies (X: the resources paid).
[Card("14006")]
internal sealed class SpeedCyclone : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var enemies = e.EnemyTargets(s).Where(t => e.EnemyStatus(s, t).Stunned == 0).ToList(); var x = Math.Min(symbols.Count, enemies.Count);
        if (x == 0) { Emit(s, "Fizzle", "Speed Cyclone stuns no enemy.", id); return; }
        if (x == enemies.Count) { foreach (var t in enemies) Stun(e, s, id, t); return; }
        e.PauseMulti(s, id, $"Speed Cyclone: stun {x} enemies.", enemies.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t) })).ToList(), x, x);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.TargetId is { } t && e.EnemyTargets(s).Contains(t)) Stun(e, s, effect.SourceId, t); }
    static void Stun(GameEngine e, GameState s, string id, string t) { e.EnemyStatus(s, t).Stunned = 1; Emit(s, "Status", $"Speed Cyclone: {e.TargetName(s, t)} is stunned.", id, t); }
}
// Alter-Ego Action: exhaust Serval Industries → shuffle 2 Quicksilver cards from your discard pile into your deck.
[Card("14007")]
internal sealed class ServalIndustries : CardScript
{
    static List<string> Cards(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => Speed.QuicksilverCard(e, s, c)).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id) && Cards(e, s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var cards = Cards(e, s);
        e.PauseMulti(s, id, "Serval Industries: shuffle 2 Quicksilver cards into your deck.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList(), Math.Min(2, cards.Count), Math.Min(2, cards.Count));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } card) { if (s.Zones[Zone.PlayerDiscard].Contains(card)) Move(s, card, Zone.PlayerDeck); return; }
        Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Shuffle", "Serval Industries: cards shuffled into your deck.", effect.SourceId);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Shuffle 2 Quicksilver cards into your deck";
}
// Quicksilver gets +1 DEF / +1 THW / +1 ATK.
internal abstract class QuicksilverStat(Stat stat) : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat which) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero && which == stat && s.Zones[Zone.Upgrades].Contains(source) ? 1 : 0;
}
[Card("14008")] internal sealed class AcceleratedReflex() : QuicksilverStat(Stat.Defense);
[Card("14010")] internal sealed class HyperPerception() : QuicksilverStat(Stat.Thwart);
[Card("14011")] internal sealed class ReinforcedSinew() : QuicksilverStat(Stat.Attack);
// Hero Response: after you ready Quicksilver, ready this card. Resource: exhaust Friction Resistance → generate a
// [physical] resource.
[Card("14009")]
internal sealed class FrictionResistance : CardScript
{
    public override bool ReadiesWithHero => true;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) ? ["Physical"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Physical", "Exhaust to generate a [physical] resource.", "Friction Resistance is exhausted."));
}

// Response: after Multiple Man enters play, search your deck and hand for a copy of Multiple Man and put it into play.
// Shuffle your deck if it was searched.
[Card("14012")]
internal sealed class MultipleMan : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Duplicate(e, s, id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Duplicate(e, s, effect.SourceId);
    static void Duplicate(GameEngine e, GameState s, string id)
    {
        if (!s.Zones[Zone.Allies].Contains(id)) return;
        var copy = s.Zones[Zone.Hand].Concat(s.Zones[Zone.PlayerDeck]).FirstOrDefault(c => s.Cards[c].DefinitionId == s.Cards[id].DefinitionId && c != id);
        if (s.Zones[Zone.PlayerDeck].Count > 0) Shuffle(s, Zone.PlayerDeck, e.Rng);
        if (copy is null) { Emit(s, "Search", "Multiple Man: no other copy found.", id); return; }
        Move(s, copy, Zone.Allies); s.Cards[copy].Ready = true; s.Cards[copy].Damage = 0; e.EntersPlay(s, copy);
        Emit(s, "Response", "Multiple Man puts another Multiple Man into play.", copy);
        // The new copy's own response, then the ally limit.
        e.Prepend(s, new Effect(EffectKind.Chosen, copy), new Effect(EffectKind.AllyLimit, copy));
    }
}
// Action: spend a [mental] resource → heal up to 2 damage from Warlock.
[Card("14013")]
internal sealed class Warlock : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Damage > 0 && e.CanPaySymbol(s, "Mental", id);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Mental";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => e.Heal(s, id, 2);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Spend [mental] → heal 2 damage";
}
// Hero Interrupt (defense): when you defend against an attack, you get +2 DEF for it; if you take no damage from it,
// stun the attacking enemy.
[Card("14014")]
internal sealed class NeverBackDown : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.HeroDefending && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    { if (s.Activation is { } a) { if (a.Defense > 0) a.Defense += 2; a.DefenseBonus += 2; a.StunIfUndamaged = true; } return false; }
}
// Hero Interrupt (defense): when you would take any amount of damage, prevent 3 of it. If you paid with an [energy]
// resource, deal 1 damage to that enemy.
[Card("14015","26019")]
internal sealed class SideStep : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w, List<string> symbols)
    {
        w.Amount = Math.Max(0, w.Amount - 3);
        // Part of this interrupt's resolution, before the attack's damage: a minion it defeats was still defended against.
        if (symbols.Contains("Energy") && w.Kind == WindowKind.AttackDamage && e.EnemyTargets(s).Contains(w.SourceId)) e.Prepend(s, new Effect(EffectKind.Damage, id, w.SourceId, 1, Detail: "damage"));
        return false;
    }
}
// Resource: exhaust Nerves of Steel → generate an [energy] resource for a Defense event.
[Card("14017")]
internal sealed class NervesOfSteel : CardScript
{
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) => payingFor is not null && e.Definition(s, payingFor).Type == "event" && e.Definition(s, payingFor).Traits.Contains("Defense");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) ? ["Energy"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Energy", "Generate an [energy] resource for a Defense event.", "Requires a Defense event payment and a ready Nerves of Steel."));
}
// Team-Up (Quicksilver and Scarlet Witch). Hero Interrupt: when a treachery is revealed from the encounter deck, cancel its
// When Revealed effects, then deal 2 damage to the villain.
[Card("14018", "15018")]
internal sealed class OrderAndChaos : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.Treachery && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Cancelled = true; e.FinishWindow(s);
        if (e.EnemyTargets(s).Contains(s.Villain.CardId)) e.Prepend(s, new Effect(EffectKind.Damage, id, s.Villain.CardId, 2, Detail: "damage"));
        return true;
    }
}
// Hero Action: discard this → your hero gets +1 ATK (Adrenaline Rush) / +1 THW (Civic Duty) until the end of the phase.
internal abstract class DiscardForStat(Stat stat) : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id);
    public override bool AbilityExhausts => false;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.Discard(s, id);
        s.LastingEffects.Add(new(LastingKind.StatModifier, id, 1, Expiry.EndOfPhase, s.Player.IdentityId, stat));
        Emit(s, "Action", $"{e.Definition(s, id).Name}: +1 {(stat == Stat.Attack ? "ATK" : "THW")} until the end of the phase.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => $"Discard → +1 {(stat == Stat.Attack ? "ATK" : "THW")} this phase";
}
[Card("14022")] internal sealed class AdrenalineRush() : DiscardForStat(Stat.Attack);
[Card("14023")] internal sealed class CivicDuty() : DiscardForStat(Stat.Thwart);
// Your hero gets +1 ATK and your basic attacks gain piercing. Forced Response: after you make a basic attack, discard this.
[Card("14029")]
internal sealed class BruteForce : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && stat == Stat.Attack && s.Zones[Zone.Upgrades].Contains(source) ? 1 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        target == s.Player.IdentityId && keyword == Keyword.Piercing && s.Zones[Zone.Upgrades].Contains(source) ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackResolved && ev.SourceId == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { if (s.Zones[Zone.Upgrades].Contains(id)) { e.Discard(s, id); Emit(s, "ForcedResponse", "Brute Force is discarded.", id); } });
    }
}
// Resource: exhaust Sense of Justice → generate a [mental] resource for a Thwart event.
[Card("14030")]
internal sealed class SenseOfJustice : CardScript
{
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) => payingFor is not null && e.Definition(s, payingFor).Type == "event" && e.Definition(s, payingFor).Traits.Contains("Thwart");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) ? ["Mental"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Mental", "Generate a [mental] resource for a Thwart event.", "Requires a Thwart event payment and a ready Sense of Justice."));
}
// Play only if your identity has the Avenger trait. Hero Action: heal 1 damage from up to X friendly characters (to a
// maximum of 3), where X is the villain's stage number.
[Card("14031")]
internal sealed class UnitedWeStand : CardScript
{
    // Every player's characters (RR "Friendly"; Q2 LC-80).
    static List<string> Hurt(GameState s) => GameEngine.FriendlyCharacters(s).Where(c => GameEngine.OfCharacter(s, c, () => c == s.Player.IdentityId ? s.Player.Health < s.Player.MaxHealth : s.Cards[c].Damage > 0)).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && Size.Avenger(e, s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var x = Math.Min(3, Size.VillainStage(e, s)); var hurt = Hurt(s);
        if (x == 0 || hurt.Count == 0) { Emit(s, "Fizzle", "United We Stand heals no one.", id); return; }
        e.PauseMulti(s, id, $"United We Stand: heal 1 damage from up to {x} friendly character(s).", hurt.Select(c => (c, e.TargetName(s, c), GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.Heal, id, c, 1)))).ToList(), 1, Math.Min(x, hurt.Count));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { }
}
// Hero Action: deal 1 damage to the villain and each minion engaged with you.
[Card("14032")]
internal sealed class BeatEmUp : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        s.Queue.AddRange(new[] { s.Villain.CardId }.Concat(s.Zones[Zone.Minions].Where(m => GameEngine.EngagedWithYou(s, m))).Where(t => e.EnemyTargets(s).Contains(t)).Select(t => new Effect(EffectKind.Damage, id, t, 1, Detail: "damage")));
}
