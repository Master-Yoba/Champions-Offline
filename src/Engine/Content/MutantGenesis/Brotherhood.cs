using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// The Brotherhood modular set (Mutant Genesis; required in Mansion Attack, recommended with Sabretooth).
internal static class Brotherhood
{
    public const string Trait = "Brotherhood of Mutants", Scheme = "32079";
    public static bool IsMinion(GameEngine e, GameState s, string id) => s.Cards.ContainsKey(id) && e.Definition(s, id).Type == "minion" && e.HasTrait(s, id, Trait);
    // "Exhaust a character you control": the player acting chooses one of their ready characters (none: nothing).
    public static void ExhaustCharacter(GameEngine e, GameState s, string source, string name)
    {
        var ready = s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready).ToList();
        if (ready.Count == 0) { Emit(s, "Exhaust", $"{name}: you control no ready character.", source); return; }
        if (ready.Count == 1) { Exhaust(s, ready[0]); Emit(s, "Exhaust", $"{name} exhausts {e.TargetName(s, ready[0])}.", source, ready[0]); return; }
        e.Pause(s, source, $"{name}: exhaust a character you control.", ready.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, source, c, Detail: "exhaust") })).ToList());
    }
    public static bool HandleExhaust(GameEngine e, GameState s, Effect effect, string name)
    {
        if (effect.Detail != "exhaust" || effect.TargetId is not { } c) return false;
        if (s.Cards[c].Ready) { Exhaust(s, c); Emit(s, "Exhaust", $"{name} exhausts {e.TargetName(s, c)}.", effect.SourceId, c); }
        return true;
    }
    // "After [this enemy] attacks you" (an attack against you, also when an ally defended: RR v1.8 Attacks Against Allies).
    public static bool AttackedYou(GameEvent ev, string id) => ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && !ev.AtAlly;
    // "After [this enemy] attacks and damages a character": the character it damaged.
    public static string? Damaged(GameState s, GameEvent ev, string id) =>
        ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && ev.Amount > 0 && ev.TargetId is { } t && GameEngine.CharacterPlayer(s, t) >= 0 ? t : null;
}
// Avalanche (minion). [star] Forced Response: after Avalanche attacks you, exhaust a character you control. [star] Boost: exhaust a
// character you control.
[Card("32073")]
internal sealed class AvalancheMinion : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Brotherhood.AttackedYou(ev, id) && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Brotherhood.ExhaustCharacter(e, s, id, "Avalanche"));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Brotherhood.ExhaustCharacter(e, s, id, "Avalanche");
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (!Brotherhood.HandleExhaust(e, s, effect, "Avalanche")) base.HandleEffect(e, s, effect); }
}
// Blob (minion). Guard. [star] Forced Response: after Blob attacks and damages a character, stun that character.
[Card("32074")]
internal sealed class BlobMinion : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Brotherhood.Damaged(s, ev, id) is { } hit)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (GameEngine.CharacterPlayer(s, hit) < 0) return;
                GameEngine.CharacterStatus(s, hit).Stunned = 1; Emit(s, "Status", $"Blob stuns {e.TargetName(s, hit)}.", id, hit);
            });
    }
}
// Pyro (minion). [star] Forced Response: after Pyro attacks you, discard the top 2 cards of your deck. Take 1 indirect damage for
// each printed resource icon discarded this way.
[Card("32075")]
internal sealed class PyroMinion : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Brotherhood.AttackedYou(ev, id) && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Pyro.Burn(e, s, id));
    }
}
internal static class Pyro
{
    public static void Burn(GameEngine e, GameState s, string source)
    {
        var icons = e.DiscardTopOfDeck(s, 2).Sum(c => e.Definition(s, c).Resources.Sum(r => r.Amount));
        Emit(s, "ForcedResponse", $"Pyro: {icons} printed resource icon(s) discarded.", source, amount: icons);
        if (icons > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, source, Amount: icons));
    }
}
// Toad (minion). [star] Forced Response: after Toad attacks and damages a character you control, discard 1 random card from your
// hand. [star] Boost: discard 1 random card from your hand.
[Card("32076")]
internal sealed class ToadMinion : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Brotherhood.Damaged(s, ev, id) is { } hit && GameEngine.CharacterPlayer(s, hit) == s.CurrentPlayer)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.RandomDiscard(s));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.RandomDiscard(s);
}
// Homo Superior. Attach to a minion and give it a tough status card; otherwise this card gains surge. Attached minion gets +5 hit
// points. [star] Boost: attach this card to a minion and give it a tough status card.
[Card("32077")]
internal sealed class HomoSuperior : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [.. s.Zones[Zone.Minions]];
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].AttachedTo is { } minion && s.Zones[Zone.Minions].Contains(minion) && e.GiveTough(s, minion))
            Emit(s, "Status", $"Homo Superior gives {e.TargetName(s, minion)} a tough status card.", id, minion);
    }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 5 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var minions = s.Zones[Zone.Minions].ToList();
        if (minions.Count == 0) { Emit(s, "Boost", "Homo Superior: no minion to attach to.", id); return; }
        if (minions.Count == 1) { e.AttachEncounterCard(s, id, minions[0]); return; }
        e.Pause(s, id, "Homo Superior: attach to which minion?", minions.Select(m => (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, id, m, Detail: "attach") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "attach") { base.HandleEffect(e, s, effect); return; }
        if (effect.TargetId is { } m && s.Zones[Zone.Minions].Contains(m) && s.Cards[effect.SourceId].Zone is Zone.Boost or Zone.Resolving) e.AttachEncounterCard(s, effect.SourceId, m);
    }
}
// Mutant Terrorists. When Revealed: search the encounter deck and discard pile for The Brotherhood side scheme and reveal it
// (shuffle). If it did not enter play this way, discard cards from the top of the encounter deck until a Brotherhood of Mutants
// minion is discarded and reveal it.
[Card("32078")]
internal sealed class MutantTerrorists : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var scheme = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Brotherhood.Scheme);
        if (scheme is not null) { Emit(s, "Search", "Mutant Terrorists: The Brotherhood is found and revealed.", id); RedSkull.ZolaLab.Reveal(e, s, scheme); return; }
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        var minion = e.DiscardUntil(s, d => d.Type == "minion" && d.Traits.Contains(Brotherhood.Trait));
        Emit(s, "Discard", minion is null ? "Mutant Terrorists: no Brotherhood of Mutants minion was discarded." : $"Mutant Terrorists: {e.Definition(s, minion).Name} is discarded and revealed.", id);
        if (minion is not null) RedSkull.ZolaLab.Reveal(e, s, minion);
    }
}
// The Brotherhood. Hinder 2 per player. Each Brotherhood of Mutants minion gains quickstrike.
[Card(Brotherhood.Scheme)]
internal sealed class TheBrotherhood : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Quickstrike && s.Zones[Zone.SideSchemes].Contains(source) && Brotherhood.IsMinion(e, s, target) ? 1 : 0;
}
