using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// The Mad Titan's Shadow, scenario #1: Ebony Maw (rulebook pp. 6–7). His Spell environments enter the revealing player's own
// play area (the shared environment zone, assigned to that player) with invocation counters; Ebony Maw's activation against
// a player removes one from each of that player's Spells, and the last counter resolves the Spell.
internal static class Invocation
{
    public const string Counter = "invocation";
    public static List<string> Spells(GameEngine e, GameState s) =>
        s.Zones[Zone.Environments].Where(c => s.Cards[c].AssignedTo == s.Player.Id && e.HasTrait(s, c, "Spell")).ToList();
    // Remove one invocation counter from each of the player acting now's Spells; a Spell left with none resolves its forced
    // response before what removed the counter goes on (rulebook p. 6).
    public static void RemoveFromEach(GameEngine e, GameState s, string source)
    {
        var spells = Spells(e, s);
        foreach (var spell in spells) s.Cards[spell].Counters[Counter] = Math.Max(0, s.Cards[spell].Counters.GetValueOrDefault(Counter) - 1);
        if (spells.Count > 0) Emit(s, "Counter", $"An invocation counter is removed from {spells.Count} Spell(s).", source);
        e.Prepend(s, [.. spells.Where(c => s.Cards[c].Counters.GetValueOrDefault(Counter) == 0).Select(c => new Effect(EffectKind.Chosen, c, Detail: "invoked"))]);
    }
    // "Each player discards cards from the top of the encounter deck until they discard a Spell card and puts that card into
    // play in their play area": put into play, not revealed, so no surge (rulebook clarification). A player whose search
    // empties the encounter deck finds nothing; the next player searches the reshuffled deck (FFG ruling 122).
    public static void EachPlayerFetches(GameEngine e, GameState s, string source)
    {
        for (var p = 0; p < s.Players.Count; p++)
        {
            if (s.Players[p].Eliminated) continue;
            AsPlayer(s, p, () => Fetch(e, s, source));
        }
    }
    public static void ShuffleDiscardIntoDeck(GameEngine e, GameState s, string source)
    {
        foreach (var card in s.Zones[Zone.EncounterDiscard].ToArray()) Move(s, card, Zone.EncounterDeck);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        Emit(s, "Shuffle", "The encounter discard pile is shuffled into the encounter deck.", source);
    }
    public static void Fetch(GameEngine e, GameState s, string source)
    {
        if (e.DiscardUntil(s, d => d.Type == "environment" && d.Traits.Contains("Spell")) is { } spell) e.PutEnvironmentIntoPlay(s, spell);
        else Emit(s, "Search", "No Spell was found.", source);
    }
}
// Spell environments: surge; enter play with invocation counters, in the play area of the player acting now. Forced Response:
// after the last invocation counter is removed, discard it → its effect, for that player. With nothing left to affect, the
// Spell is still discarded (FFG ruling, June 2025, on Pacification: the cost arrow may be read as a period).
internal abstract class Spell : CardScript
{
    protected abstract int Invocations { get; }
    protected abstract void Invoked(GameEngine e, GameState s, string id);
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    {
        if (!s.Zones[Zone.Environments].Contains(id)) return;
        s.Cards[id].AssignedTo = s.Player.Id;
        s.Cards[id].Counters[Invocation.Counter] = Invocations;
        Emit(s, "Environment", $"{e.Definition(s, id).Name} enters {e.DisplayName(s, s.Player.IdentityId)}'s play area with {Invocations} invocation counter(s).", id);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Environments].Contains(id) || s.Cards[id].AssignedTo is not { } owner || PlayerIndex(s, owner) is not { } p) return;
        AsPlayer(s, p, () =>
        {
            e.Discard(s, id);
            Emit(s, "Spell", e.Definition(s, id).Name + " resolves.", id);
            Invoked(e, s, id);
        });
    }
}
// Fireball: 4 invocation counters. Deal 4 damage to your identity.
[Card("21076")]
internal sealed class Fireball : Spell
{
    protected override int Invocations => 4;
    protected override void Invoked(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 4));
}
// Manipulation: 2 invocation counters. Discard 1 card at random from your hand. You are confused.
[Card("21077")]
internal sealed class Manipulation : Spell
{
    protected override int Invocations => 2;
    protected override void Invoked(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Hand].Count > 0) e.RandomDiscard(s);
        s.Player.Status.Confused = 1; Emit(s, "Status", e.DisplayName(s, s.Player.IdentityId) + " is confused.", id);
    }
}
// Pacification: 3 invocation counters. Exhaust each upgrade you control. You are stunned.
[Card("21078")]
internal sealed class Pacification : Spell
{
    protected override int Invocations => 3;
    protected override void Invoked(GameEngine e, GameState s, string id)
    {
        foreach (var upgrade in s.Zones[Zone.Upgrades]) s.Cards[upgrade].Ready = false;
        s.Player.Status.Stunned = 1; Emit(s, "Status", e.DisplayName(s, s.Player.IdentityId) + "'s upgrades are exhausted; stunned.", id);
    }
}
// Rubblestorm: 3 invocation counters. Deal 2 damage to each character you control.
[Card("21079")]
internal sealed class Rubblestorm : Spell
{
    protected override int Invocations => 3;
    protected override void Invoked(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 2))]);
}
// Ebony Maw (I–III). Forced Interrupt: when Ebony Maw activates against you, remove an invocation counter from each Spell
// card in your play area (not when a status card replaces the activation: rulebook clarification). (II, III) When Revealed:
// each player discards until a Spell and puts it into play in their play area.
[Card("21071", "21072", "21073")]
internal sealed class EbonyMaw : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.AttackInitiated or EventKind.SchemeInitiated && ev.SourceId == id && Invocation.Spells(e, s).Count > 0)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => Invocation.RemoveFromEach(e, s, id));
    }
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId != "21071") Invocation.EachPlayerFetches(e, s, id);
    }
}
// Attack on Knowhere (1B). When Revealed: each player discards until a Spell and puts it into play in their play area.
// Shuffle the encounter discard pile into the encounter deck.
[Card("21074b")]
internal sealed class AttackOnKnowhere : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        Invocation.EachPlayerFetches(e, s, id);
        Invocation.ShuffleDiscardIntoDeck(e, s, id);
    }
}
// The Power Stone (2A). When Revealed: shuffle the encounter discard pile into the encounter deck; each player discards until
// a Spell and puts it into play in their play area. (2B: if this stage is completed, the players lose.)
[Card("21075a")]
internal sealed class ThePowerStone : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        Invocation.ShuffleDiscardIntoDeck(e, s, id);
        Invocation.EachPlayerFetches(e, s, id);
    }
}
// When Revealed (Alter-Ego): place 1 threat on the main scheme for each Spell in your play area; (Hero): deal 1 damage to your
// hero for each. Check for surge after prevention, including status cards and interrupts.
[Card("21080")]
internal sealed class AgentOfThanos : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var spells = Invocation.Spells(e, s).Count;
        if (spells == 0) { e.Surge(s, id); return; }
        var hero = s.Player.Form == Form.Hero;
        e.Prepend(s, hero ? new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, spells) : new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, spells),
            new Effect(EffectKind.Chosen, id, hero ? s.Player.IdentityId : null, s.Events.Count));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        // Count actual damage or placement, even if a response subsequently heals
        // the hero or the threat completes the stage.
        if (!s.Events.Skip(effect.Amount).Any(ev => ev.Amount > 0 && (effect.TargetId is { } hero
            ? ev.Kind == "Damage" && ev.TargetId == hero
            : ev.Kind == "Threat" && ev.SourceId == effect.SourceId)))
            e.Surge(s,effect.SourceId);
    }
}
// When Revealed: remove 1 invocation counter from each Spell in your play area. If you have no Spells in your play area,
// discard until a Spell and put it into play in your play area. (Sentence by sentence: the check follows the removal.)
[Card("21081")]
internal sealed class ChannelingTrance : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "check"));
        Invocation.RemoveFromEach(e, s, id);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (Invocation.Spells(e, s).Count == 0) Invocation.Fetch(e, s, effect.SourceId);
    }
}
// Attach to Ebony Maw. Prevent all damage to Ebony Maw (a constant ability: before status cards). Forced Response: after
// Abjuration prevents 2 or more damage from a single attack, discard it.
[Card("21082")]
internal sealed class Abjuration : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || ev.Amount <= 0 || s.Cards[id].AttachedTo != ev.TargetId || !s.Zones[Zone.Attachments].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, BeforeStatusCards: true, Resolve: () =>
        {
            Emit(s, "Prevent", $"Abjuration prevents {ev.Amount} damage to {e.TargetName(s, ev.TargetId!)}.", id);
            if (ev.Attack && ev.Amount >= 2) { e.Discard(s, id); Emit(s, "Discard", "Abjuration is discarded.", id); }
        });
    }
}
// Attach to a friendly character with the highest ATK and exhaust it (an alter-ego has no ATK: FFG ruling, April 2025).
// Attached character cannot ready. Hero Action: spend [energy][physical] resources → discard this card (any player: ruling 48).
[Card("21083")]
internal sealed class Restrained : RemoveAttachment
{
    protected override string Symbols => "Energy,Physical";
    static List<string> Candidates(GameEngine e, GameState s) =>
        GameEngine.FriendlyCharacters(s).Where(c => s.Cards[c].Zone == Zone.Allies || GameEngine.OfCharacter(s, c, () => s.Player.Form == Form.Hero)).ToList();
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var candidates = Candidates(e, s);
        if (candidates.Count == 0) return [];
        var top = candidates.Max(c => e.Value(s, c, Stat.Attack));
        return candidates.Where(c => e.Value(s, c, Stat.Attack) == top).ToList();
    }
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].AttachedTo is { } host && s.Cards.ContainsKey(host)) { s.Cards[host].Ready = false; Emit(s, "Exhaust", e.TargetName(s, host) + " is restrained and exhausted.", id, host); }
    }
    public override bool PreventsReady => true;
}
// Side scheme. When Revealed: each player must choose to either take 2 damage or place 2 threat here.
[Card("21084")]
internal sealed class ReactorOverload : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "choose")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        e.Pause(s, id, "Reactor Overload: take 2 damage or place 2 threat here.",
            [("damage", "Take 2 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2)]), ("threat", "Place 2 threat on Reactor Overload", [new(EffectKind.AddThreat, id, id, 2)])]);
    }
}
