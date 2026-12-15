using MarvelChampions.Local.Engine.Content.CoreSet;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Valkyrie;

// Valkyrie (MC25, Aggression starter). Death-Glow starts set aside (Brunnhilde's Setup) and is played from there by Death
// Perception; attached to an enemy, it is set aside again when that enemy is defeated, readying Valkyrie if she defeated
// it. An enemy discarded without being defeated sends it to her discard pile (FFG ruling, November 23, 2024).
internal static class DeathGlow
{
    public const string Code = "25002", Hero = "25001a", AlterEgo = "25001b";
    // Death-Glow in play, attached to an enemy (any player's upgrade zone).
    public static string? Card(GameState s) =>
        s.Players.SelectMany((_, p) => s.ZonesOf(p)[Zone.Upgrades]).FirstOrDefault(c => s.Cards[c].DefinitionId == Code && s.Cards[c].AttachedTo is not null);
    // "The enemy with Death-Glow attached".
    public static bool On(GameState s, string? enemy) => enemy is not null && Card(s) is { } glow && s.Cards[glow].AttachedTo == enemy;
    // The identity of the card's owner (Valkyrie's upgrades say "Valkyrie"; "you" on Aragorn: FFG ruling, June 9, 2022).
    public static string? OwnerIdentity(GameState s, string id) => s.Players.FirstOrDefault(p => p.Id == s.Cards[id].OwnerId)?.IdentityId;
    public static bool IsValkyrie(GameState s, string? identity) => identity is not null && s.Cards.TryGetValue(identity, out var card) && card.DefinitionId == Hero;
    // Valkyrie defeated the enemy: the damage came from her hero, or from an event her player played as her (Have at Thee!).
    public static bool DefeatedBy(GameEngine e, GameState s, string? source, string identity) =>
        source is not null && IsValkyrie(s, identity) && (source == identity || s.Cards.TryGetValue(source, out var card) && card.OwnerId == s.Cards[identity].OwnerId && e.Definition(s, source).Type == "event");
    public static void SetAside(GameEngine e, GameState s, string id, string why)
    {
        Move(s, id, Zone.SetAside); s.Cards[id].AttachedTo = null; s.Cards[id].Counters.Clear();
        Emit(s, "SetAside", "Death-Glow is set aside, out of play" + why + ".", id);
    }
    // An enemy being defeated: a minion, or a villain stage (RR Villain Defeat).
    public static bool Defeat(GameEvent ev) => ev.Kind is EventKind.EnemyDefeated or EventKind.VillainStageDefeated;
}

// Death Perception — Hero Action: play the set-aside Death-Glow upgrade as if it were in your hand (shown in hand).
[Card(DeathGlow.Hero)]
internal sealed class ValkyrieHero : CardScript
{
    public override bool PlaysSetAsideCard(GameEngine e, GameState s, string identity, string card) =>
        s.Player.Form == Form.Hero && s.Cards[card].DefinitionId == DeathGlow.Code;
}
// Setup: set the Death-Glow upgrade aside, out of play, wherever it is (FFG ruling, July 2023; a deck it was found in is
// shuffled: August 2023). RR v1.8 order: after the opening hands and mulligans, not before shuffling (the August 2022 ruling
// only allowed that).
// "Not this Day." — Action: detach Death-Glow and set it aside; also from her discard pile (FFG ruling, July 20, 2023).
[Card(DeathGlow.AlterEgo)]
internal sealed class Brunnhilde : CardScript
{
    public override void PlayerSetup(GameEngine e, GameState s, string id)
    {
        foreach (var zone in new[] { Zone.Hand, Zone.PlayerDiscard, Zone.PlayerDeck })
            if (s.Zones[zone].FirstOrDefault(c => s.Cards[c].DefinitionId == DeathGlow.Code) is { } glow)
            {
                DeathGlow.SetAside(e, s, glow, " (Brunnhilde's Setup)");
                if (zone == Zone.PlayerDeck) Shuffle(s, Zone.PlayerDeck, e.Rng);
                return;
            }
    }
    static string? Glow(GameState s) => s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == DeathGlow.Code);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.IdentityId == id && Glow(s) is not null;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (Glow(s) is { } glow) DeathGlow.SetAside(e, s, glow, " (Not this Day.)");
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Not this Day.: set Death-Glow aside";
}
// Attach to an enemy. Forced Interrupt: when attached enemy is defeated, set this card aside, out of play. If Valkyrie
// defeated that enemy, ready her.
[Card(DeathGlow.Code)]
internal sealed class DeathGlowCard : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!DeathGlow.Defeat(ev) || ev.TargetId is null || s.Cards[id].AttachedTo != ev.TargetId || !s.Zones[Zone.Upgrades].Contains(id)) yield break;
        var valkyrie = s.Player.IdentityId; var by = DeathGlow.DefeatedBy(e, s, ev.SourceId, valkyrie);
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            DeathGlow.SetAside(e, s, id, "");
            if (by && CanReady(s, valkyrie)) { Ready(s, valkyrie); Emit(s, "Ready", "Death-Glow: Valkyrie defeated that enemy and readies.", valkyrie); }
        });
    }
}
// Alter-Ego Action: exhaust Annabelle Riggs → search the top 5 cards of your deck for a Valkyrie card and add it to your
// hand. Shuffle the rest back into your deck.
[Card("25003")]
internal sealed class AnnabelleRiggs : CardScript
{
    public static bool ValkyrieCard(GameEngine e, GameState s, string c) => e.Definition(s, c).SetCode == "valk";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && s.Zones[Zone.Allies].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var found = s.Zones[Zone.PlayerDeck].Take(5).Where(c => ValkyrieCard(e, s, c)).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
        if (found.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", "Annabelle Riggs found no Valkyrie card.", id); return; }
        e.Pause(s, id, "Annabelle Riggs: choose a Valkyrie card.", found.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    { if (s.Zones[Zone.PlayerDeck].Contains(effect.TargetId!)) Move(s, effect.TargetId!, Zone.Hand); Shuffle(s, Zone.PlayerDeck, e.Rng); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Search the top 5 cards for a Valkyrie card";
}
// Response: after Valkyrie attacks and defeats the enemy that has Death-Glow attached, exhaust Valhalla → draw 1 card and
// heal 1 damage from Valkyrie. (Read as the enemy is defeated, while Death-Glow is still attached.)
[Card("25004")]
internal sealed class Valhalla : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!DeathGlow.Defeat(ev) || !ev.Attack || !DeathGlow.On(s, ev.TargetId) || !s.Zones[Zone.Supports].Contains(id) || !s.Cards[id].Ready
            || !DeathGlow.DefeatedBy(e, s, ev.SourceId, s.Player.IdentityId)) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Valhalla: exhaust it to draw 1 card and heal 1 damage from Valkyrie?", "valhalla", "Draw 1 and heal 1"), Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Supports].Contains(id) || !s.Cards[id].Ready) return;
        Exhaust(s, id); e.DrawCards(s, 1);
        if (e.HealTargets(s).Contains(s.Player.IdentityId)) e.Heal(s, s.Player.IdentityId, 1);
    }
}
// Restricted. Valkyrie gets +1 DEF (+2 DEF instead while defending against the enemy with Death-Glow attached).
[Card("25005")]
internal sealed class ValkyriesSpear : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat != Stat.Defense || !s.Zones[Zone.Upgrades].Contains(source) || DeathGlow.OwnerIdentity(s, source) != target || !DeathGlow.IsValkyrie(s, target) ? 0
        : s.Activation is { Attack: true } a && a.DefenderId == target && DeathGlow.On(s, a.EnemyId) ? 2 : 1;
}
// Restricted. Valkyrie gets +1 ATK (+2 ATK instead while attacking the enemy with Death-Glow attached).
[Card("25006")]
internal sealed class Dragonfang : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat != Stat.Attack || !s.Zones[Zone.Upgrades].Contains(source) || DeathGlow.OwnerIdentity(s, source) != target || !DeathGlow.IsValkyrie(s, target) ? 0
        : DeathGlow.On(s, s.AttackingTarget) ? 2 : 1;
}
// You get +4 hit points and gain the Aerial trait (RR v1.8 errata: "you", in both forms).
[Card("25007")]
internal sealed class Aragorn : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Zones[Zone.Upgrades].Contains(source) && DeathGlow.OwnerIdentity(s, source) == target ? 4 : 0;
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Cards[source].Zone == Zone.Upgrades && DeathGlow.OwnerIdentity(s, source) == target ? ["Aerial"] : [];
}
// Response: after the enemy with Death-Glow is defeated, discard Flight of the Valkyrior → remove 5 threat from a scheme.
[Card("25008")]
internal sealed class FlightOfTheValkyrior : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!DeathGlow.Defeat(ev) || !DeathGlow.On(s, ev.TargetId) || !s.Zones[Zone.Upgrades].Contains(id)) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Flight of the Valkyrior: discard it to remove 5 threat from a scheme?", "flight", "Remove 5 threat"), Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Upgrades].Contains(id)) return;
        e.Discard(s, id);
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 5, Detail: "scheme"));
    }
}
// Alter-Ego Action: return a Valkyrie card from your discard pile to your hand.
[Card("25009")]
internal sealed class VisitValhalla : CardScript
{
    static List<string> Cards(GameEngine e, GameState s, string id) => s.Zones[Zone.PlayerDiscard].Where(c => c != id && AnnabelleRiggs.ValkyrieCard(e, s, c)).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Cards(e, s, id).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var cards = Cards(e, s, id).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
        if (cards.Count == 1) { Return(e, s, cards[0]); return; }
        if (cards.Count > 1) e.Pause(s, id, "Visit Valhalla: choose a Valkyrie card to return to your hand.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Return(e, s, effect.TargetId!);
    static void Return(GameEngine e, GameState s, string card)
    {
        if (!s.Zones[Zone.PlayerDiscard].Contains(card)) return;
        Move(s, card, Zone.Hand); Emit(s, "Return", "Visit Valhalla returned " + e.Definition(s, card).Name + " to your hand.", card);
    }
}
// Hero Action: search the encounter deck and discard pile for a minion and put it into play engaged with you → draw 2 cards.
// The search is a cost: with no minion found, or one that does not engage you (Target Spotter), no cards are drawn (FFG
// ruling, April 2025). The encounter deck is shuffled.
[Card("25010")]
internal sealed class ChooserOfTheSlain : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var minions = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard].Where(c => s.Cards[c].Pile == null))
            .Where(c => e.Definition(s, c).Type == "minion").DistinctBy(c => s.Cards[c].DefinitionId).ToList();
        if (minions.Count == 0) { Shuffle(s, Zone.EncounterDeck, e.Rng); Emit(s, "Search", "Chooser of the Slain found no minion.", id); return; }
        if (minions.Count == 1) { Engage(e, s, id, minions[0]); return; }
        e.Pause(s, id, "Chooser of the Slain: choose a minion to put into play engaged with you.", minions.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Engage(e, s, effect.SourceId, effect.TargetId!);
    static void Engage(GameEngine e, GameState s, string id, string minion)
    {
        if (s.Zones[Zone.EncounterDeck].Contains(minion) || s.Zones[Zone.EncounterDiscard].Contains(minion)) e.PutMinionIntoPlay(s, minion);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        if (s.Zones[Zone.Minions].Contains(minion) && GameEngine.EngagedPlayer(s, minion) == s.Player) e.DrawCards(s, 2);
    }
}
// Hero Interrupt (defense): when the enemy with Death-Glow attached attacks, declare Valkyrie the defender without
// exhausting her. She gets +2 DEF for this attack (RR v1.8 errata: Defense trait; FFG ruling, August 26, 2022: she has
// defended). Local limit: only an attack against Valkyrie's own player.
[Card("25011")]
internal sealed class Shieldmaiden : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && DeathGlow.IsValkyrie(s, s.Player.IdentityId)
        && s.Activation is { Attack: true, AtAlly: false, DefenderSelected: false } a && a.EnemyId == w.SourceId && a.TargetId == s.Player.IdentityId && DeathGlow.On(s, a.EnemyId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Activation is not { Attack: true, DefenderSelected: false } a) return false;
        var valkyrie = s.Player.IdentityId;
        a.DefenderSelected = true; a.DefenderId = valkyrie; a.TargetId = valkyrie; a.DefenseBonus += 2; a.Defense = e.Value(s, valkyrie, Stat.Defense);
        Emit(s, "Defend", "Shieldmaiden: Valkyrie defends without exhausting, with +2 DEF.", id, valkyrie);
        return false;
    }
}
// Hero Action (attack): deal 7 damage to an enemy. If that enemy has Death-Glow attached, this attack gains overkill (read
// before the damage: FFG ruling, June 16, 2022).
[Card("25012")]
internal sealed class HaveAtThee() : AttackEvent(7)
{
    public override bool OverkillAgainst(GameEngine e, GameState s, string id, string target) => DeathGlow.On(s, target);
}
