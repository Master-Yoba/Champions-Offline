using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WreckingCrew;

// Cards found in several villain decks. Each villain deck has its own copy (its own code).

[Card("07005", "07021", "07036", "07050")]
internal sealed class HeldHostage : CardScript
{
    // "Attach to the active villain's side scheme. Threat cannot be removed from attached scheme by
    // thwarting." (MarvelCDB prints "attacked scheme" on Wrecker's copy; the card says "attached".)
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Crew.SideScheme(e, s, s.Villain.Key) is { } scheme ? [scheme] : [];
    public override bool BlocksThwarting => true;
    public override bool AbilityExhausts => false;
    // Hero Action: the villain corresponding to the attached side scheme attacks you, then discard this card.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].AttachedTo is { } scheme && Crew.Owner(e, s, scheme) is not null;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var owner = Crew.Owner(e, s, s.Cards[id].AttachedTo!)!;
        // RR v1.8 "Then", "Stun", "Resolve": if a stun replaces the attack, the pre-"Then" text did not resolve.
        if (owner.Status.Stunned > 0) e.Prepend(s, Crew.Activate(owner.CardId, id, attack: true));
        else e.Prepend(s, Crew.Activate(owner.CardId, id, attack: true), new Effect(EffectKind.Discard, id, id));
    }
}

[Card("07008", "07023", "07037", "07052")]
internal sealed class CorruptPrisonGuard : CardScript;   // Guard is a core keyword.

// Escaped Convict. Surge is a core keyword. Boost: move the active counter to the villain whose side
// scheme has the least threat; in hero form, that villain attacks you after this attack, without a boost card.
[Card("07009", "07024", "07038", "07053")]
internal sealed class EscapedConvict : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "boost"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "boost") { Crew.ChooseVillain(e, s, effect.SourceId, false, "move", "Escaped Convict: choose the villain whose side scheme has the least threat."); return; }
        Crew.MoveCounter(s, effect.TargetId!);
        // "You": the defending player (RR Defend, boost "you"), whom the follow-up attack targets after play returns to the
        // attacked player (Q3.4 a).
        if (s.Player.Form == Form.Hero && s.Activation is { } a)
        {
            var attack = Crew.Activate(effect.TargetId!, effect.SourceId, attack: true, noBoost: true);
            a.Then.AddRange(a.Home is null ? [attack] : [GameEngine.AsPerspective(s.CurrentPlayer, effect.SourceId), attack, GameEngine.EndPerspective(effect.SourceId)]);
        }
    }
}

// Boost: move the active counter to the villain whose side scheme has the least threat.
internal abstract class MoveLeastBoost : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "boost"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "boost") Crew.ChooseVillain(e, s, effect.SourceId, false, "boost-move", e.Definition(s, effect.SourceId).Name + ": choose the villain whose side scheme has the least threat.");
        else if (effect.Detail == "boost-move") AfterBoostMove(e, s, effect);
        else Resolve(e, s, effect);
    }
    protected virtual void AfterBoostMove(GameEngine e, GameState s, Effect effect) => Crew.MoveCounter(s, effect.TargetId!);
    protected virtual void Resolve(GameEngine e, GameState s, Effect effect) { }
}

// When Revealed: choose the villain whose side scheme has the least threat; reveal the top card of his
// deck (top 2 cards if he is the only villain in play).
[Card("07010", "07025", "07039", "07054")]
internal sealed class BuddySystem : MoveLeastBoost
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        Crew.ChooseVillain(e, s, id, false, "reveal", "Buddy System: choose the villain whose side scheme has the least threat.");
    protected override void Resolve(GameEngine e, GameState s, Effect effect)
    {
        var villain = GameEngine.VillainOf(s, effect.TargetId)!;
        var count = GameEngine.VillainsInPlay(s).Count() == 1 ? 2 : 1;
        var cards = new List<string>();
        for (var i = 0; i < count; i++) if (e.TakeEncounter(s, Zone.Resolving, villain.Pile) is { } card) cards.Add(card);
        e.Prepend(s, cards.Select(c => new Effect(EffectKind.RevealCard, c, Detail: "surge")).ToArray());
    }
}

// When Revealed: discard an upgrade you control, or place 1 threat on the active villain's side scheme
// for each upgrade you control; with no upgrades, surge. Boost: if this attack is undefended, discard an upgrade.
[Card("07011", "07026", "07056")]
internal sealed class ChaosInThePrison : CardScript
{
    static List<string> Upgrades(GameState s) => s.Zones[Zone.Upgrades].Where(c => Controls(s, c)).ToList();
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var upgrades = Upgrades(s);
        if (upgrades.Count == 0) { e.Surge(s, id); return; }
        var choices = upgrades.Where(c => e.CanLeavePlay(s, c)).Select(c => (c, "Discard " + e.DisplayName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList();
        if (Crew.PlaceThreat(e, s, s.Villain.Key, upgrades.Count, id) is { } threat)
            choices.Add(("threat", $"Place {upgrades.Count} threat on {e.DisplayName(s, threat.TargetId!)}", [threat]));
        e.Pause(s, id, "Chaos in the Prison: discard an upgrade, or place threat for each upgrade you control.", choices);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { if (a.Attack && a.DefenderId is null && Upgrades(s).Any(c => e.CanLeavePlay(s, c))) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "boost")); }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        e.Pause(s, effect.SourceId, "Chaos in the Prison: the attack is undefended; discard an upgrade you control.",
            Upgrades(s).Where(c => e.CanLeavePlay(s, c)).Select(c => (c, e.DisplayName(s, c), new List<Effect> { new(EffectKind.Discard, effect.SourceId, c) })).ToList());
}

// When Revealed (Alter-Ego): the villain whose side scheme has the most threat schemes.
// When Revealed (Hero): the villain whose side scheme has the least threat attacks you.
[Card("07013", "07028", "07040", "07057")]
internal sealed class GetWrecked : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hero = s.Player.Form == Form.Hero;
        Crew.ChooseVillain(e, s, id, !hero, hero ? "attack" : "scheme", hero ? "Get Wrecked!: choose the villain whose side scheme has the least threat." : "Get Wrecked!: choose the villain whose side scheme has the most threat.");
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => e.Prepend(s, Crew.Activate(effect.TargetId!, effect.SourceId, effect.Detail == "attack"));
}

// When Revealed: the active villain heals 3 and gets a tough status card.
// Boost: move the active counter to the villain with the least threat on his side scheme; that villain schemes.
[Card("07014", "07029", "07041")]
internal sealed class IveBeenWaiting : MoveLeastBoost
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var villain = s.Villain;
        if (e.HealTargets(s).Contains(villain.CardId)) e.Heal(s, villain.CardId, 3);
        villain.Status.Tough = 1; Emit(s, "Status", e.DisplayName(s, villain.CardId) + " gets a tough status card.", villain.CardId);
    }
    protected override void AfterBoostMove(GameEngine e, GameState s, Effect effect)
    { Crew.MoveCounter(s, effect.TargetId!); e.Prepend(s, Crew.Activate(effect.TargetId!, effect.SourceId, attack: false)); }
}
