using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// Scenario #4 of The Galaxy's Most Wanted, Nebula (docs/rules/galaxys-most-wanted-rules.md). Technique attachments carry a
// "Special" ability that Nebula resolves as she activates against you; evasion counters on Nebula's Ship set the main
// schemes' acceleration.
internal static class Evasion
{
    public const string Ship = "16093";
    public static string? Card(GameState s) => s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId == Ship);
    public static int Count(GameState s) => Card(s) is { } ship ? s.Cards[ship].Counters.GetValueOrDefault("evasion") : 0;
    public static void Add(GameState s, int amount, string source)
    {
        if (Card(s) is not { } ship || amount == 0) return;
        var now = s.Cards[ship].Counters["evasion"] = Math.Max(0, s.Cards[ship].Counters.GetValueOrDefault("evasion") + amount);
        Emit(s, "Evasion", $"Nebula's Ship: {now} evasion counter(s).", ship, source);
    }
}
internal static class Techniques
{
    public static bool Is(GameEngine e, GameState s, string id) => e.Definition(s, id).Traits.Contains("Technique");
    public static List<string> InPlay(GameEngine e, GameState s) => s.Zones[Zone.Attachments].Where(c => Is(e, s, c)).ToList();
    public static string? Nebula(GameState s) => GameEngine.VillainsInPlay(s).Select(v => v.CardId).FirstOrDefault(v => GameEngine.Script(s, v) is NebulaVillain);
    // Resolve each Technique's Special, then the villain's discard step (as a continuation once the Specials have resolved).
    public static void Resolve(GameEngine e, GameState s, string villain, List<string> techniques) =>
        e.Prepend(s, [.. techniques.Select(t => new Effect(EffectKind.Chosen, t, Detail: "special")), new Effect(EffectKind.Chosen, villain, Detail: "discard", Cards: techniques)]);
}
// The first Technique attachment revealed each round gains surge. Forced Interrupt: when Nebula initiates an activation
// against you, resolve the "Special" ability on each Technique attachment in play, then discard (I) each of them, (II) one of
// them, (III) one of them if you remove the top card of your deck from the game.
internal abstract class NebulaVillain : CardScript
{
    public override void OnAttachmentRevealed(GameEngine e, GameState s, string id, string card)
    {
        if (!Techniques.Is(e, s, card) || s.RoundUses.GetValueOrDefault("nebula:technique-surge") > 0) return;
        UseLimit(s.RoundUses, "nebula:technique-surge"); e.Surge(s, card);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId != id || ev.Kind is not (EventKind.AttackInitiated or EventKind.SchemeInitiated)) yield break;
        var techniques = Techniques.InPlay(e, s);
        if (techniques.Count == 0) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => Techniques.Resolve(e, s, id, techniques));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var left = (effect.Cards ?? []).Where(c => s.Zones[Zone.Attachments].Contains(c)).ToList();
        if (effect.Detail == "remove-top") { if (e.EnsurePlayerDeck(s)) { var top = s.Zones[Zone.PlayerDeck][0]; Move(s, top, Zone.Removed); Emit(s, "Remove", e.Definition(s, top).Name + " is removed from the game.", top); } return; }
        if (effect.Detail != "discard" || left.Count == 0) return;
        Discard(e, s, effect.SourceId, left);
    }
    protected abstract void Discard(GameEngine e, GameState s, string id, List<string> techniques);
    protected static List<(string, string, List<Effect>)> Choices(GameEngine e, GameState s, string id, List<string> techniques, Effect? cost = null) =>
        techniques.Select(t => (t, "Discard " + e.Definition(s, t).Name, (List<Effect>)[.. cost is null ? [] : new[] { cost }, new(EffectKind.Discard, id, t)])).ToList();
}
[Card("16088")]
internal sealed class NebulaI : NebulaVillain
{
    protected override void Discard(GameEngine e, GameState s, string id, List<string> techniques) { foreach (var t in techniques) e.Discard(s, t); }
}
[Card("16089")]
internal sealed class NebulaII : NebulaVillain
{
    protected override void Discard(GameEngine e, GameState s, string id, List<string> techniques)
    {
        if (techniques.Count == 1) { e.Discard(s, techniques[0]); return; }
        e.Pause(s, id, "Nebula: choose a Technique to discard.", Choices(e, s, id, techniques));
    }
}
[Card("16090")]
internal sealed class NebulaIII : NebulaVillain
{
    protected override void Discard(GameEngine e, GameState s, string id, List<string> techniques) =>
        e.Pause(s, id, "Nebula: you may remove the top card of your deck from the game to discard a Technique.",
            Choices(e, s, id, techniques, new Effect(EffectKind.Chosen, id, Detail: "remove-top")), optional: true);
}
// The Art of Evasion 1A. Setup: put Nebula's Ship and the Milano into play; attach the Power Stone to Nebula (its Setup
// keyword); discard the top 2 per player encounter cards and attach each Technique discarded this way to Nebula.
[Card("16091a")]
internal sealed class ArtOfEvasionSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == Evasion.Ship) is { } ship) e.PutEnvironmentIntoPlay(s, ship);
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == Milano.Code) is { } milano) e.PutEncounterSupportIntoPlay(s, milano);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        foreach (var card in e.DiscardEncounterCards(s, 2 * GameEngine.PlayerCount(s)).Where(c => Techniques.Is(e, s, c) && s.Cards[c].Zone == Zone.EncounterDiscard))
            e.AttachEncounterCard(s, card, s.Villain.CardId);
    }
}
// The Art of Evasion 1B and Warp Drive Initiated 2B: acceleration +X per player, X the evasion counters on Nebula's Ship
// (corrected from MarvelCDB's -1 to 0; content/card-corrections.json).
[Card("16091b", "16092b")]
internal sealed class EvasionScheme : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => source == target && stat == Stat.EscalationThreat ? Evasion.Count(s) : 0;
}
// Warp Drive Initiated 2A. When Revealed: place 2 evasion counters on Nebula's Ship; for each, discard the top 2 cards of
// each player deck and of the encounter deck.
[Card("16092a")]
internal sealed class WarpDriveReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        Evasion.Add(s, 2, id);
        var cards = 2 * Evasion.Count(s);
        GameEngine.EachPlayer(s, id, () => e.DiscardTopOfDeck(s, cards));
        e.DiscardEncounterCards(s, cards);
        Emit(s, "Discard", $"Warp Drive Initiated: {cards} cards from each deck.", id);
    }
}
// Forced Interrupt: when the villain phase begins, place 1 evasion counter here. Shoot the Thrusters! — First Player Action:
// exhaust the Milano and spend up to 2 resources → remove 1 evasion counter for each resource spent.
[Card(Evasion.Ship)]
internal sealed class NebulasShip : MilanoPaidAction
{
    protected override int Resources => 1;
    public override bool VariableAbilityCost => true;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => base.CanUseAbility(e, s, id) && Evasion.Count(s) > 0;
    protected override void Resolve(GameEngine e, GameState s, string id) { }
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols)
    {
        Milano.Exhaust(s, id);
        Evasion.Add(s, -Math.Min(2, symbols.Count), id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Shoot the Thrusters! Exhaust the Milano, spend up to 2 resources";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.VillainPhaseBegan && s.Zones[Zone.Environments].Contains(id))
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => Evasion.Add(s, 1, id));
    }
}

// Attach to Nebula. Special: … Boost: after this activation ends, attach this card to Nebula and resolve its Special.
internal abstract class Technique : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Techniques.Nebula(s) is { } nebula ? [nebula] : [];
    protected bool On(GameState s, string id, string target) => s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == target;
    protected abstract void Special(GameEngine e, GameState s, string id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "special") Special(e, s, effect.SourceId); }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (!asBoost || s.Cards[id].Zone != Zone.EncounterDiscard || Techniques.Nebula(s) is not { } nebula) return;
        e.AttachEncounterCard(s, id, nebula);
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "special"));
    }
}
// Nebula cannot take more than 5 damage from a single attack. Special: place 1 threat on the main scheme.
[Card("16094")]
internal sealed class CutthroatAmbition : Technique
{
    public override int? AttackDamageCap(GameEngine e, GameState s, string id, string target) => On(s, id, target) ? 5 : null;
    protected override void Special(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
}
// Nebula gains stalwart. Special: you are stunned; if you are already stunned, give Nebula 1 facedown boost card.
[Card("16095")]
internal sealed class EvasiveManeuvering : Technique
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Stalwart && On(s, source, target) ? 1 : 0;
    protected override void Special(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Stunned > 0) e.GiveFacedownBoost(s);
        else { s.Player.Status.Stunned = 1; Emit(s, "Status", "Evasive Maneuvering: you are stunned.", id); }
    }
}
// Nebula gains stalwart. Special: give Nebula a tough status card; if she already has one, give her 1 facedown boost card.
[Card("16096")]
internal sealed class UnyieldingPersistence : Technique
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Stalwart && On(s, source, target) ? 1 : 0;
    protected override void Special(GameEngine e, GameState s, string id)
    {
        if (Techniques.Nebula(s) is not { } nebula) return;
        var status = e.EnemyStatus(s, nebula);
        if (status.Tough > 0) e.GiveFacedownBoost(s); else { status.Tough = 1; Emit(s, "Status", "Unyielding Persistence: Nebula is tough.", id); }
    }
}
// Nebula gains retaliate 1. Special: take 1 damage.
[Card("16097")]
internal sealed class WeaponMastery : Technique
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Retaliate && On(s, source, target) ? 1 : 0;
    protected override void Special(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
}
// Reduce the amount of damage Nebula takes from each attack by 1. Special: discard 1 card at random from your hand.
[Card("16098")]
internal sealed class WideStance : Technique
{
    public override int AttackDamageReduction(GameEngine e, GameState s, string id, string target) => On(s, id, target) ? 1 : 0;
    protected override void Special(GameEngine e, GameState s, string id) => e.RandomDiscard(s);
}
// When Revealed: discard cards from the top of the encounter deck until a Technique attachment is discarded; reveal it.
[Card("16099")]
internal sealed class LethalIntent : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Traits.Contains("Technique") && d.Type == "attachment") is { } technique) e.Prepend(s, new Effect(EffectKind.RevealCard, technique));
    }
}
// Incite 1. Surge. When Revealed and Boost: place 1 evasion counter on Nebula's Ship.
[Card("16100")]
internal sealed class BarrelRoll : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Evasion.Add(s, 1, id);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Evasion.Add(s, 1, id);
}
// When Revealed: discard cards from the top of the encounter deck until a Technique attachment is discarded; reveal it, then
// resolve its Special ability.
[Card("16101")]
internal sealed class CombatReady : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Traits.Contains("Technique") && d.Type == "attachment") is { } technique)
            e.Prepend(s, new Effect(EffectKind.RevealCard, technique), new Effect(EffectKind.Chosen, technique, Detail: "special"));
    }
}
// When Revealed (Alter-Ego): Nebula schemes; if threat is placed, place 1 evasion counter. (Hero): Nebula attacks you; if
// damage is dealt, place 1 evasion counter.
[Card("16102")]
internal sealed class Ruthless : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: s.Player.Form == Form.Hero ? "attack" : "scheme"));
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (!asBoost && (a.Attack ? a.AmountDealt : a.ThreatPlaced) > 0) Evasion.Add(s, 1, id);
    }
}

// The Power Stone modular set: Setup. Attach to the villain. Permanent. +1 SCH/THW and +1 ATK (card corrections; THW here,
// SCH and ATK through the attachment rules). Forced Response: after a hero or villain deals 3 or more damage to attached
// character with a single attack (overkill included; "deals", whatever the target takes: FFG rulings, Dec 2022, May
// 2023), attach the Power Stone to the attacking hero or villain.
[Card(PowerStone.Code)]
internal sealed class PowerStone : CardScript
{
    public const string Code = "16149";
    public static string? Card(GameState s) => s.Cards.Values.FirstOrDefault(c => c.DefinitionId == Code && c.Zone == Zone.Attachments)?.Id;
    public static bool HeldBy(GameState s, string character) => Card(s) is { } stone && s.Cards[stone].AttachedTo == character;
    // "Attach the Power Stone to …" (Ronan's cards, Interception Imminent's setup).
    public static void AttachTo(GameEngine e, GameState s, string host) { if (Card(s) is { } stone) Move(e, s, stone, host); }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.Thwart && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        var holder = s.Cards[id].AttachedTo;
        if (s.Cards[id].Zone != Zone.Attachments || holder is null) yield break;
        // A hero's attack on the villain holding it: the identity's basic attack or an attack event the player played.
        if (ev.Kind == EventKind.EnemyDealtDamage && ev.Attack && ev.TargetId == holder && ev.Amount >= 3 && ev.SourceId is { } source
            && (source == s.Player.IdentityId || s.Cards.TryGetValue(source, out var card) && card.OwnerId == s.Player.Id && e.Definition(s, source).Type != "ally"))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Move(e, s, id, s.Player.IdentityId));
        // A villain's attack on the identity holding it.
        if (ev.Kind == EventKind.EnemyAttacked && ev.TargetId == holder && ev.Dealt >= 3 && ev.SourceId is { } villain && GameEngine.IsVillain(s, villain))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Move(e, s, id, villain));
    }
    static void Move(GameEngine e, GameState s, string id, string host)
    {
        if (s.Cards[id].AttachedTo == host) return;
        // Superior Tactics: "The Power Stone cannot be unattached from Ronan the Accuser."
        if (s.Zones[Zone.SideSchemes].Any(c => s.Cards[c].DefinitionId == SuperiorTactics.Code) && s.Cards[id].AttachedTo is { } held && GameEngine.IsVillain(s, held))
        { Emit(s, "Attach", "The Power Stone cannot leave Ronan the Accuser.", id); return; }
        s.Cards[id].AttachedTo = host;
        Emit(s, "Attach", "The Power Stone attaches to " + e.TargetName(s, host) + ".", id);
    }
}

// The Space Pirates modular set. Quickstrike. Forced Response: after this minion attacks and damages you, remove a card from
// the game. Boost: give the villain 1 additional boost card for this activation (the villain's only: FFG ruling, Feb 2026).
internal abstract class Pirate : CardScript
{
    protected abstract void Remove(GameEngine e, GameState s, string id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && ev.Amount > 0 && ev.TargetId == s.Player.IdentityId)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Remove(e, s, id));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (GameEngine.IsVillain(s, a.EnemyId)) e.GiveBoostCard(s, a); }
    protected static void ToRemoved(GameEngine e, GameState s, string card, string source) { Move(s, card, Zone.Removed); Emit(s, "Remove", e.Definition(s, card).Name + " is removed from the game.", card, source); }
}
// … remove 1 card at random in your hand from the game.
[Card("16138")]
internal sealed class PirateCommander : Pirate
{
    protected override void Remove(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Hand].Count == 0) return;
        ToRemoved(e, s, s.Zones[Zone.Hand][e.Rng.Next(s.Random, s.Zones[Zone.Hand].Count)], id);
    }
}
// … remove the top card of your deck from the game.
[Card("16139")]
internal sealed class PirateLackey : Pirate
{
    protected override void Remove(GameEngine e, GameState s, string id) { if (e.EnsurePlayerDeck(s)) ToRemoved(e, s, s.Zones[Zone.PlayerDeck][0], id); }
}
// Each enemy gets +1 ATK. Boost: reveal this card.
[Card("16140")]
internal sealed class SoundTheAlarms : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && s.Zones[Zone.SideSchemes].Contains(source) && e.EnemyTargets(s).Contains(target) ? 1 : 0;
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.Prepend(s, new Effect(EffectKind.RevealCard, id));
}
// When Revealed: discard cards from the top of the encounter deck until a Criminal minion is discarded; reveal it (its
// quickstrike included), then give it a tough status card and the villain 1 facedown boost card (FFG ruling, Dec 2025).
[Card("16141")]
internal sealed class HonorAmongThieves : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Type == "minion" && d.Traits.Contains("Criminal")) is { } minion)
            e.Prepend(s, new Effect(EffectKind.RevealCard, minion), new Effect(EffectKind.Chosen, id, minion));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        // RR v1.8 "Then": if the Criminal minion's reveal was cancelled, skip both tough and the villain boost card.
        if (effect.TargetId is { } m && (s.Cards[m].Counters.Remove("internal:reveal-cancelled") || s.Cards[m].Counters.ContainsKey("internal:effects-cancelled"))) return;
        if (effect.TargetId is { } minion && s.Zones[Zone.Minions].Contains(minion) && e.GiveTough(s, minion)) { Emit(s, "Status", e.Definition(s, minion).Name + " is tough.", minion); }
        e.GiveFacedownBoost(s);
    }
}
