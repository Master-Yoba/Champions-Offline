using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.Quicksilver;

// Quicksilver's obligation and nemesis set (Avalanche).
internal static class Quake
{
    // Exhaust your identity, if it is ready.
    public static void ExhaustIdentity(GameState s) { if (s.Cards[s.Player.IdentityId].Ready) Exhaust(s, s.Player.IdentityId); }
}

// Obligation. You may flip to alter-ego form. Choose: exhaust Pietro Maximoff → remove this card from the game; or
// exhaust your identity, which cannot ready until your next turn ends.
[Card("14024")]
internal sealed class NeedForSpeed : ObligationCard
{
    protected override string ConsequenceLabel => "Exhaust your identity; it cannot ready until your next turn ends";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        Quake.ExhaustIdentity(s);
        s.Counters[GameEngine.PlayerLock(s, GameEngine.ReadyLock)] = s.Phase is Phase.Mulligan ? s.Turn : s.Turn + 1;
        Emit(s, "Obligation", "Need for Speed: your identity cannot ready until your next turn ends.", id);
    }
}
// Incite 1 (keyword only).
[Card("14025")] internal sealed class ExtortionOfSeismicProportion : CardScript;
// Incite 2. When Revealed: each player chooses to take 2 indirect damage or exhaust their identity.
[Card("14026")]
internal sealed class Avalanche : CardScript
{
    // Each player chooses, in player order (M1.4).
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (s.Players.Count == 1) { Choose(e, s, id, "Avalanche"); return; }
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "choose")])]);
    }
    public static void Choose(GameEngine e, GameState s, string id, string name)
    {
        var options = new List<(string, string, List<Effect>)> { ("indirect", "Take 2 indirect damage", [new(EffectKind.IndirectDamage, id, Amount: 2)]) };
        if (s.Cards[s.Player.IdentityId].Ready) options.Add(("exhaust", "Exhaust your identity", [new(EffectKind.Chosen, id, Detail: "exhaust")]));
        e.Pause(s, id, name + ": take 2 indirect damage or exhaust your identity.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "exhaust") Quake.ExhaustIdentity(s); else if (effect.Detail == "choose") Choose(e, s, effect.SourceId, "Avalanche"); }
}
// Attach to Avalanche, if able; if you cannot, attach to the villain. The attached enemy takes 1 less damage from each
// attack. Hero Action: exhaust your hero → discard this card.
[Card("14027")]
internal sealed class VibrationResistance : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].Where(m => s.Cards[m].DefinitionId == "14026").ToList() is { Count: > 0 } found ? found : [s.Villain.CardId];
    public override int AttackDamageReduction(GameEngine e, GameState s, string id, string target) => s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == target ? 1 : 0;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.Attachments].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { Quake.ExhaustIdentity(s); e.Discard(s, id); Emit(s, "Action", "Vibration Resistance discarded.", id); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust your hero → discard Vibration Resistance";
}
// Incite 1. When Revealed: discard 2 cards from your hand and exhaust your identity. Boost: spend [physical][physical] or
// exhaust your identity.
[Card("14028")]
internal sealed class Earthquake : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Quake.ExhaustIdentity(s);
        var hand = s.Zones[Zone.Hand].ToList();
        if (hand.Count <= 2) { foreach (var c in hand) Move(s, c, Zone.PlayerDiscard); Emit(s, "Discard", $"Earthquake: {hand.Count} card(s) discarded; your identity is exhausted.", id); return; }
        e.PauseMulti(s, id, "Earthquake: discard 2 cards from your hand.", hand.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList(), 2, 2);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "boost"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "boost")
        {
            var physical = s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c)).Sum(c => e.Definition(s, c).Resources.Where(r => r.Symbol is "Physical" or "Wild").Sum(r => r.Amount));
            var options = new List<(string, string, List<Effect>)> { ("exhaust", "Exhaust your identity", [new(EffectKind.Chosen, id, Detail: "exhaust")]) };
            if (physical >= 2) options.Add(("spend", "Spend [physical][physical]", [new(EffectKind.Chosen, id, Detail: "spend")]));
            if (options.Count == 1) { Quake.ExhaustIdentity(s); return; }
            e.Pause(s, id, "Earthquake: spend [physical][physical] or exhaust your identity.", options); return;
        }
        if (effect.Detail == "exhaust") { Quake.ExhaustIdentity(s); return; }
        if (effect.Detail == "spend")
        {
            var paid = 0;
            foreach (var c in s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c) && e.Definition(s, c).Resources.Any(r => r.Symbol is "Physical" or "Wild")).ToArray())
            {
                if (paid >= 2) break;
                paid += e.Definition(s, c).Resources.Where(r => r.Symbol is "Physical" or "Wild").Sum(r => r.Amount);
                Move(s, c, Zone.PlayerDiscard); GameEngine.Script(s, c).OnSpent(e, s, c, id);
            }
            Emit(s, "Boost", "Earthquake: [physical][physical] spent.", id);
        }
    }
}
