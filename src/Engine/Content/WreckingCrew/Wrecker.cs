using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.GreenGoblin;
namespace MarvelChampions.Local.Engine.Content.WreckingCrew;

// "Attach to [villain]": nothing to attach to once that villain is defeated (the card gains surge).
internal abstract class CrewAttachment : CardScript
{
    protected abstract string Key { get; }
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Crew.Villain(s, Key) is { } v ? [v.CardId] : [];
    protected bool AttachedAttacked(GameState s, string id, GameEvent ev) => ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Cards[id].AttachedTo;
}
// "Hero Action: Exhaust your hero and discard 1 card at random from your hand → discard this card."
internal abstract class ExhaustDiscardAttachment : CrewAttachment
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.Hand].Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    { Exhaust(s, s.Player.IdentityId); e.RandomDiscard(s); e.Discard(s, id); }
}

[Card("07006")]
internal sealed class MagicCrowbar : ExhaustDiscardAttachment
{
    protected override string Key => "wrecker";
    // After Wrecker attacks, place 1 threat on the side scheme with the least threat.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    { if (AttachedAttacked(s, id, ev)) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "least")]); }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "least") Crew.ChooseScheme(e, s, effect.SourceId, false, "place", "Magic Crowbar: choose the side scheme with the least threat.");
        else e.Prepend(s, new Effect(EffectKind.AddThreat, effect.SourceId, effect.TargetId, 1));
    }
}
[Card("07007")]
internal sealed class WreckersCommand : RemoveAttachment
{
    protected override string Symbols => "Physical,Physical";
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Crew.Villain(s, "wrecker") is { } v ? [v.CardId] : [];
    // After Wrecker schemes, place 1 threat on each other villain's side scheme.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemySchemed && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedResponse, Effects: GameEngine.VillainsInPlay(s).Where(v => v.Key != "wrecker")
                .Select(v => Crew.PlaceThreat(e, s, v.Key, 1, id)).OfType<Effect>().ToList());
    }
}

// When Revealed (Alter-Ego): Wrecker schemes. (Hero): Wrecker attacks you. Then move the active
// counter to the villain whose side scheme has the least threat.
[Card("07012")]
internal sealed class CrowbarToss : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var wrecker = Crew.Villain(s, "wrecker");
        if (wrecker is null) return;
        var activate = Crew.Activate(wrecker.CardId, id, s.Player.Form == Form.Hero);
        var blocked = s.Player.Form == Form.Hero ? wrecker.Status.Stunned > 0 : wrecker.Status.Confused > 0;
        // RR v1.8 "Then": move the active villain counter only if Wrecker's activation resolves.
        if (blocked) e.Prepend(s, activate);
        else e.Prepend(s, activate, new Effect(EffectKind.Chosen, id, Detail: "least"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "least") Crew.ChooseVillain(e, s, effect.SourceId, false, "move", "Crowbar Toss: choose the villain whose side scheme has the least threat.");
        else Crew.MoveCounter(s, effect.TargetId!);
    }
}

// When Revealed: place 2 threat on each side scheme.
// Boost: Wrecker gets +3 ATK for this activation unless you place 2 threat on his side scheme.
[Card("07015")]
internal sealed class MysticalLink : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, s.Zones[Zone.SideSchemes].Select(scheme => new Effect(EffectKind.AddThreat, id, scheme, 2)).ToArray());
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { if (a.Attack && Crew.Villain(s, "wrecker")?.CardId == a.EnemyId) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "boost")); }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "boost")
        {
            var choices = new List<(string, string, List<Effect>)> { ("attack", "Wrecker gets +3 ATK for this attack", [new(EffectKind.Chosen, id, Detail: "attack")]) };
            if (Crew.PlaceThreat(e, s, "wrecker", 2, id) is { } threat) choices.Insert(0, ("threat", "Place 2 threat on " + e.DisplayName(s, threat.TargetId!), [threat]));
            e.Pause(s, id, "Mystical Link: place 2 threat on Wrecker's side scheme, or he gets +3 ATK for this attack.", choices);
        }
        else if (s.Activation is { } a) { a.Amount += 3; Emit(s, "Boost", "Wrecker gets +3 ATK for this attack.", id); }
    }
}

// When Revealed: deal 1 damage to the hero or ally with the fewest remaining hit points. If that
// character is defeated this way, place 3 threat on Wrecker's side scheme.
[Card("07016")]
internal sealed class YoureDeadMeat : CardScript
{
    static int Remaining(GameEngine e, GameState s, string id) => id == s.Player.IdentityId ? s.Player.Health : e.HitPoints(s, id) - s.Cards[id].Damage;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var targets = s.Zones[Zone.Allies].ToList(); if (s.Player.Form == Form.Hero) targets.Insert(0, s.Player.IdentityId);
        if (targets.Count == 0) return;
        var fewest = targets.Min(t => Remaining(e, s, t));
        var tied = targets.Where(t => Remaining(e, s, t) == fewest).ToList();
        if (tied.Count == 1) { e.Prepend(s, new Effect(EffectKind.Chosen, id, tied[0], Detail: "hit")); return; }
        e.Pause(s, id, "You're Dead Meat!: choose the character with the fewest remaining hit points.",
            tied.Select(t => (t, e.DisplayName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "hit") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var target = effect.TargetId!;
        if (effect.Detail == "hit") { e.Prepend(s, new Effect(EffectKind.DamageFriendly, effect.SourceId, target, 1), new Effect(EffectKind.Chosen, effect.SourceId, target, Detail: "defeated")); return; }
        var defeated = target == s.Player.IdentityId ? s.Player.Health == 0 : !s.Zones[Zone.Allies].Contains(target);
        if (defeated && Crew.PlaceThreat(e, s, "wrecker", 3, effect.SourceId) is { } threat) e.Prepend(s, threat);
    }
}
