using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.StarLord;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Drax;

// The Drax pack's aspect and basic cards (MC19). Counter-Punch, Indomitable, Athletic Conditioning and Enhanced Physique
// are reprints sharing their originals' scripts.

// Response: after Martyr takes consequential damage from performing an attack, if that attack defeated an enemy, give her a
// tough status card. (Taken: not if tough prevented it; FFG ruling 273.)
[Card("19012")]
internal sealed class Martyr : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.ConsequentialDamage && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Status.Tough == 0)
            yield return new(id, AbilityType.Response, Offer: ("Martyr: give her a tough status card?", "tough", "Give Martyr tough"), Effects: [new(EffectKind.Chosen, id, Detail: "tough")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.Allies].Contains(effect.SourceId)) { s.Cards[effect.SourceId].Status.Tough = 1; Emit(s, "Status", "Martyr is tough.", effect.SourceId); }
    }
}
// Action: exhaust and discard Moondragon → choose a minion. That minion attacks another enemy of your choice: it deals
// damage equal to its ATK (a stunned minion's attack only removes the stun).
[Card("19013")]
internal sealed class Moondragon : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Zones[Zone.Allies].Contains(id) && s.Zones[Zone.Minions].Count > 0 && e.EnemyTargets(s).Count > 1;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, id); e.Discard(s, id);
        e.Pause(s, id, "Moondragon: choose a minion to attack another enemy.", Destroyer.Choices(e, s, s.Zones[Zone.Minions], id, "minion"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "minion" && effect.TargetId is { } minion && s.Zones[Zone.Minions].Contains(minion))
        {
            if (e.EnemyTargets(s).Where(t => t != minion).ToList() is { Count: > 0 } others)
                e.Pause(s, id, e.TargetName(s, minion) + " attacks: choose another enemy.", Destroyer.Choices(e, s, others, id, "attacks:" + minion));
        }
        else if (effect.Detail?.StartsWith("attacks:", StringComparison.Ordinal) == true && effect.TargetId is { } target)
        {
            var attacker = effect.Detail["attacks:".Length..];
            if (!s.Zones[Zone.Minions].Contains(attacker) || !e.EnemyTargets(s).Contains(target)) return;
            if (s.Cards[attacker].Status.Stunned > 0) { s.Cards[attacker].Status.Stunned--; Emit(s, "Status", e.TargetName(s, attacker) + " is stunned: its attack is replaced.", attacker); return; }
            var amount = e.Value(s, attacker, Stat.Attack);
            Emit(s, "Attack", $"{e.TargetName(s, attacker)} attacks {e.TargetName(s, target)}.", attacker, target);
            // An attack, not an activation (user's decision, 2026-10-22): no boost card, but the attacked enemy's retaliate
            // answers it (RR Retaliate; Q3.3 P3).
            e.Prepend(s, [.. amount > 0 ? [new Effect(EffectKind.Damage, attacker, target, amount, Detail: "enemy-attack")] : Array.Empty<Effect>(), new Effect(EffectKind.Chosen, id, target, Detail: "retaliate:" + attacker)]);
        }
        else if (effect.Detail?.StartsWith("retaliate:", StringComparison.Ordinal) == true && effect.TargetId is { } attacked)
        {
            var attacker = effect.Detail["retaliate:".Length..];
            if (e.EnemyTargets(s).Contains(attacked) && e.EnemyTargets(s).Contains(attacker) && e.KeywordValue(s, attacked, Keyword.Retaliate) is var x and > 0)
                e.Prepend(s, new Effect(EffectKind.Damage, attacked, attacker, x, Detail: "damage"));
        }
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Moondragon: a minion attacks another enemy";
}
// Hero Interrupt: when an identity would take any amount of damage from an attack, prevent up to 5 of that damage. Discard
// cards from the top of your deck equal to the amount prevented. (As much as it can: up to 5.)
[Card("19015")]
internal sealed class Deflection : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.Amount > 0 && s.Player.Form == Form.Hero && s.Players.Any(p => !p.Eliminated && p.IdentityId == w.TargetId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var prevented = Math.Min(5, w.Amount); w.Amount -= prevented;
        Emit(s, "Interrupt", $"Deflection prevents {prevented} damage.", id);
        e.DiscardTopOfDeck(s, prevented);
        return false;
    }
}
// Hero Action (attack): deal 4 damage to an enemy. If that enemy is defeated by this attack, give your hero a tough status
// card. (Sentence by sentence: responses to the attack resolve first; FFG ruling July 2025.)
[Card("19016")]
internal sealed class HardKnocks() : AttackEvent(4)
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        if (target is null) { if (PlayTargets(e, s, id) is { Count: > 0 } targets) e.Pause(s, id, "Hard Knocks: choose an enemy.", Destroyer.Choices(e, s, targets, id, "target")); return; }
        Attack(s, id, target);
    }
    // The damage, then the check of its second sentence.
    static void Attack(GameState s, string id, string target) =>
        s.Queue.InsertRange(0, [new Effect(EffectKind.Damage, id, target, 4, Detail: "attack"), new Effect(EffectKind.Chosen, id, target, Detail: "check:" + s.Cards[target].DefinitionId)]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "target") { if (e.EnemyTargets(s, true).Contains(effect.TargetId!)) Attack(s, effect.SourceId, effect.TargetId!); return; }
        if (effect.Detail?.StartsWith("check:", StringComparison.Ordinal) != true || !Destroyer.Defeated(s, effect.TargetId!, effect.Detail[6..]) || s.Phase == Phase.GameOver) return;
        e.GainTough(s, s.Player.IdentityId); Emit(s, "Status", "Hard Knocks: your hero is tough.", effect.SourceId);
    }
}
// Hero Interrupt: when your hero makes a basic attack, discard the top card of the encounter deck → reduce your hero's ATK
// for that attack by the number of printed boost icons on that card. If that attack still deals damage, ready your hero.
[Card("19017")]
internal sealed class LeadingBlow : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.BasicPower && w.Detail == "attack" && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (e.TakeEncounter(s, Zone.EncounterDiscard) is { } top)
        {
            var icons = e.Definition(s, top).Boost; w.Amount = Math.Max(0, w.Amount - icons);
            Emit(s, "Discard", $"Leading Blow discarded {e.Definition(s, top).Name} ({icons} boost icon(s)).", id, top);
        }
        // Damage dealt includes damage a tough status card prevents (Q3.4 b), so the tough count is kept too.
        w.After.Add(new(EffectKind.Chosen, id, w.TargetId, Destroyer.Health(e, s, w.TargetId), Detail: s.Cards[w.TargetId].DefinitionId + "|" + e.EnemyStatus(s, w.TargetId).Tough));
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var target = effect.TargetId!;
        var parts = effect.Detail!.Split('|'); var tough = parts.Length > 1 ? int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) : 0;
        var dealt = Destroyer.Defeated(s, target, parts[0]) || Destroyer.Health(e, s, target) < effect.Amount || s.Cards.ContainsKey(target) && e.EnemyTargets(s).Contains(target) && e.EnemyStatus(s, target).Tough < tough;
        if (dealt && !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId)) { Ready(s, s.Player.IdentityId); Emit(s, "Ready", "Leading Blow readies your hero.", effect.SourceId); }
    }
}
// Hero Interrupt: when an enemy initiates an attack, that enemy gets -3 ATK for that attack.
[Card("19018")]
internal sealed class Subdue : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && s.Activation is { } a && a.EnemyId == w.SourceId;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Activation is { } a) { a.Amount = Math.Max(0, a.Amount - 3); Emit(s, "Interrupt", $"Subdue: {e.TargetName(s, a.EnemyId)} gets -3 ATK for this attack.", id); }
        return false;
    }
}
// Play only if your identity has the Guardian trait. Hero Response: after Gamora attacks or thwarts, discard cards from the
// top of your deck until you discard an event, then add that card to your hand.
[Card("19020")]
internal sealed class GamoraAlly : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardians.Guardian(e, s, s.Player.IdentityId);
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.AllyAttackResolved && w.SourceId == id && s.Player.Form == Form.Hero && s.Zones[Zone.PlayerDeck].Count + s.Zones[Zone.PlayerDiscard].Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Dig(e, s, id); return false; }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyThwarted && ev.SourceId == id && s.Player.Form == Form.Hero)
            yield return new(id, AbilityType.Response, Offer: ("Gamora: discard from your deck until an event, and take it?", "dig", "Find an event"), Effects: [new(EffectKind.Chosen, id, Detail: "dig")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Dig(e, s, effect.SourceId);
    // It stops at a deck reset (RR Player Deck).
    static void Dig(GameEngine e, GameState s, string id)
    {
        if (e.DigPlayerDeck(s, c => e.Definition(s, c).Type == "event") is { } card) Emit(s, "Search", "Gamora found " + e.Definition(s, card).Name + ".", id, card);
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard from your deck until an event; add it to your hand.");
}
// Max 1 per phase. Hero Action: draw 1 card for each minion engaged with you.
[Card("19030", "56015")]
internal sealed class BringIt : CardScript
{
    static string Limit(GameState s) => "bring-it:" + s.Phase;
    static int Engaged(GameState s) => s.Zones[Zone.Minions].Count(m => GameEngine.EngagedPlayer(s, m) == s.Player);
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && Engaged(s) > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        UseLimit(s.RoundUses, Limit(s));
        e.DrawCards(s, Engaged(s));
    }
}
// Play only if your identity has the Guardian trait. Hero Action: take 1 damage. Confuse the villain.
[Card("19031")]
internal sealed class ThinkFast : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardians.Guardian(e, s, s.Player.IdentityId);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        s.Queue.Add(new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
        e.EnemyStatus(s, s.Villain.CardId).Confused = 1; Emit(s, "Status", e.TargetName(s, s.Villain.CardId) + " is confused.", id, s.Villain.CardId);
    }
}
// Interrupt: when an ally is defeated by an enemy attack, return it to its owner's hand instead of discarding it. Forced
// Interrupt: when the round ends, discard this card.
[Card("19032")]
internal sealed class Regroup : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.CharacterDefeat && s.Zones[Zone.Supports].Contains(id) && s.Cards.TryGetValue(w.TargetId, out var ally) && ally.Zone == Zone.Allies && s.Activation is { Attack: true };
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var owner = GameEngine.CharacterPlayer(s, w.TargetId);
        AsPlayer(s, owner < 0 ? s.CurrentPlayer : owner, () => e.ReturnToHand(s, w.TargetId));
        return false;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.RoundEnded && s.Zones[Zone.Supports].Contains(id)) yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => e.Discard(s, id));
    }
    public override CardPresentation Presentation => new(OfferDescription: "Return the defeated ally to its owner's hand.");
}
