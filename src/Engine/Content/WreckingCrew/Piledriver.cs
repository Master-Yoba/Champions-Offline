using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WreckingCrew;

// Attach to Piledriver: +3 hit points; players cannot attack other villains.
// Response: after your hero attacks Piledriver, spend [physical][physical] → discard this card.
[Card("07035")]
internal sealed class DistractingTaunts : CrewAttachment
{
    protected override string Key => "piledriver";
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Cards[source].Zone == Zone.Attachments && s.Cards[source].AttachedTo == target ? 3 : 0;
    public override bool PreventsAttack(GameEngine e, GameState s, string source, string target) =>
        s.Cards[source].Zone == Zone.Attachments && GameEngine.IsVillain(s, target) && target != s.Cards[source].AttachedTo;
    public override int WindowAbilityCost => 2;
    public override string WindowAbilityRequiredSymbol => "Physical";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.TargetId == s.Cards[id].AttachedTo && e.CanPaySymbols(s, ["Physical", "Physical"]);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Discard(s, id); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Spend 2 physical resources to discard Distracting Taunts.");
}

// When Revealed: discard the support you control with the highest cost; if none, place 2 threat on the
// active villain's scheme. Boost: discard a support you control.
[Card("07042")]
internal sealed class OversizedHands : CardScript
{
    static List<string> Supports(GameEngine e, GameState s) => s.Zones[Zone.Supports].Where(c => Controls(s, c) && e.CanLeavePlay(s, c)).ToList();
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var supports = Supports(e, s);
        if (supports.Count == 0) { if (Crew.PlaceThreat(e, s, s.Villain.Key, 2, id) is { } threat) e.Prepend(s, threat); return; }
        var highest = supports.Max(c => e.Definition(s, c).Cost);
        Discard(e, s, id, supports.Where(c => e.Definition(s, c).Cost == highest).ToList(), "Oversized Hands: discard the support with the highest cost.");
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { if (Supports(e, s).Count > 0) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "boost")); }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Discard(e, s, effect.SourceId, Supports(e, s), "Oversized Hands: discard a support you control.");
    static void Discard(GameEngine e, GameState s, string id, List<string> options, string prompt)
    {
        if (options.Count == 1) { e.Prepend(s, new Effect(EffectKind.Discard, id, options[0])); return; }
        if (options.Count > 1) e.Pause(s, id, prompt, options.Select(c => (c, e.DisplayName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
}

// When Revealed: you are confused; if you are already confused, Piledriver schemes.
// Boost: give the active villain a tough status card; if they already have one, place 2 threat on their scheme.
[Card("07043")]
internal sealed class EscapePlan : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Confused == 0) { s.Player.Status.Confused = 1; Emit(s, "Status", "You are confused.", id); }
        else if (Crew.Villain(s, "piledriver") is { } v) e.Prepend(s, Crew.Activate(v.CardId, id, attack: false));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var villain = s.Villain;
        if (villain.Status.Tough == 0) { villain.Status.Tough = 1; Emit(s, "Status", e.DisplayName(s, villain.CardId) + " gets a tough status card.", villain.CardId); }
        else if (Crew.PlaceThreat(e, s, villain.Key, 2, id) is { } threat) e.Prepend(s, threat);
    }
}

// When Revealed (Alter-Ego): Piledriver schemes, +2 SCH if tough. (Hero): he attacks you, +2 ATK if tough.
[Card("07044")]
internal sealed class Pummel : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Crew.Villain(s, "piledriver") is not { } v) return;
        e.Prepend(s, Crew.ActivateByForm(s, "piledriver", id, v.Status.Tough > 0 ? 2 : 0)!);
    }
}

// When Revealed: remove each stunned and confused status card from each villain; if none, surge. Boost: you are confused.
[Card("07045")]
internal sealed class UncannyResilience : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var removed = false;
        foreach (var v in GameEngine.VillainsInPlay(s)) { removed |= v.Status.Stunned > 0 || v.Status.Confused > 0; v.Status.Stunned = 0; v.Status.Confused = 0; }
        if (removed) Emit(s, "Status", "Stunned and confused status cards are removed from each villain.", id); else e.Surge(s, id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { s.Player.Status.Confused = 1; Emit(s, "Status", "You are confused.", id); }
}
