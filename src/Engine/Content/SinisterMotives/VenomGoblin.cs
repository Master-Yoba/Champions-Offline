using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// Venom Goblin, scenario #5 (rulebook p. 17). Lower, Midtown and Upper Manhattan are main schemes at once; the glider
// counter marks the one encounter cards call "the main scheme" (s.MainScheme; the others are s.GliderlessMainSchemes):
// threat from enemy activations, acceleration icons and encounter cards goes there, as do acceleration tokens. Each
// scheme gains its own acceleration and keeps its own tokens; player cards may affect any of them (FAQ). A completed
// scheme flips to its Symbiote environment; two of those lose the game.
internal static class Glider
{
    public const string Lower = "27117a", Midtown = "27118a", Upper = "27119a", FesteringMass = "27124", AdvancedGlider = "27136";
    public static int Environments(GameEngine e, GameState s) => s.Zones[Zone.Environments].Count(c => e.HasTrait(s, c, "Symbiote"));
    // "If a [symbiote] environment is in play": Festering Mass is one while there is no other.
    public static bool EnvironmentInPlay(GameEngine e, GameState s) =>
        Environments(e, s) > 0 || s.Zones[Zone.SideSchemes].Any(c => s.Cards[c].DefinitionId == FesteringMass);
    // "Move the glider counter to the main scheme with the least (most) threat": it stays on a scheme that alone has it;
    // tied with another, it moves to the other (FFG ruling 38, July 2023); among several, the first player chooses (FAQ).
    static List<SchemeState> Candidates(GameState s, bool most)
    {
        var schemes = GameEngine.MainSchemes(s).ToList();
        var best = most ? schemes.Max(m => m.Threat) : schemes.Min(m => m.Threat);
        return schemes.Where(m => m.Threat == best && m != s.MainScheme).ToList();
    }
    public static void Move(GameEngine e, GameState s, string source, bool most)
    {
        if (s.GliderlessMainSchemes is null) return;
        var to = Candidates(s, most);
        if (to.Count == 0) Emit(s, "Glider", $"The glider counter stays on {e.Definition(s, s.MainScheme.CardId).Name}.", s.MainScheme.CardId);
        else if (to.Count == 1) e.MoveGlider(s, to[0].CardId);
        else e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, new Effect(EffectKind.Chosen, source, Detail: most ? "glider-most" : "glider-least"))]);
    }
    public static void ChooseTie(GameEngine e, GameState s, string source, bool most) =>
        e.Pause(s, source, $"Move the glider counter to the main scheme with the {(most ? "most" : "least")} threat.", Candidates(s, most)
            .Select(m => (m.CardId, $"{e.Definition(s, m.CardId).Name} ({m.Threat} threat)", new List<Effect> { new(EffectKind.Chosen, source, m.CardId, Detail: "glider-to") })).ToList());
    // The "Special" of the scheme with the glider counter, as the player resolving it.
    public static void Special(GameEngine e, GameState s, string source)
    {
        var scheme = s.MainScheme.CardId; var environment = EnvironmentInPlay(e, s);
        Emit(s, "Special", $"{e.Definition(s, scheme).Name}'s Special resolves.", source, scheme);
        switch (s.Cards[scheme].DefinitionId)
        {
            // "Place 1 threat on each scheme. If a [symbiote] environment is in play, place 1 additional threat on this scheme."
            case Lower:
                var each = GameEngine.MainSchemes(s).Select(m => m.CardId).Concat(s.Zones[Zone.SideSchemes]).Select(t => new Effect(EffectKind.AddThreat, scheme, t, 1)).ToList();
                if (environment) each.Add(new Effect(EffectKind.AddThreat, scheme, scheme, 1));
                e.Prepend(s, [.. each]);
                break;
            // "Take 2 indirect damage. If a [symbiote] environment is in play, take 1 additional indirect damage."
            case Midtown: e.Prepend(s, new Effect(EffectKind.IndirectDamage, scheme, Amount: environment ? 3 : 2)); break;
            // "Discard 1 card from your hand. If a [symbiote] environment is in play, discard the top 4 cards of your deck."
            case Upper:
                e.Prepend(s, environment ? [new Effect(EffectKind.Chosen, scheme, Detail: "discard-hand"), new Effect(EffectKind.Chosen, scheme, Detail: "discard-deck")] : [new Effect(EffectKind.Chosen, scheme, Detail: "discard-hand")]);
                break;
        }
    }
    public static Effect MoveEffect(string source, bool most) => new(EffectKind.Chosen, source, Detail: most ? "move-most" : "move-least");
    public static Effect SpecialEffect(string source) => new(EffectKind.Chosen, source, Detail: "special");
    public static Effect ThreatEffect(string source, int amount) => new(EffectKind.Chosen, source, Detail: "threat", Amount: amount);
}
// Cards that move the glider counter or resolve a Special: the queued steps read the glider's scheme when they resolve.
internal abstract class GliderCard : CardScript
{
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        switch (effect.Detail)
        {
            case "move-least" or "move-most": Glider.Move(e, s, effect.SourceId, effect.Detail == "move-most"); break;
            case "glider-least" or "glider-most": Glider.ChooseTie(e, s, effect.SourceId, effect.Detail == "glider-most"); break;
            case "glider-to": e.MoveGlider(s, effect.TargetId!); break;
            case "special": Glider.Special(e, s, effect.SourceId); break;
            case "threat": e.Prepend(s, new Effect(EffectKind.AddThreat, effect.SourceId, s.MainScheme.CardId, effect.Amount)); break;
            default: Handle(e, s, effect); break;
        }
    }
    protected virtual void Handle(GameEngine e, GameState s, Effect effect) => base.HandleEffect(e, s, effect);
}
// Venom Goblin (I–III). Steady; (II) toughness, (III) retaliate 1, stalwart, toughness (printed). (II) and (III) When
// Revealed: deal 2 (3) facedown encounter cards to each player. [star] Forced Response: after Venom Goblin activates
// against you, move the glider counter to the main scheme with the least threat; then (I) choose 2 threat on that scheme
// or its Special, (II) its Special, (III) 1 threat on it and its Special. The second sentence resolves even if the glider
// stayed (FFG ruling 39, July 2023).
[Card("27113", "27114", "27115")]
internal sealed class VenomGoblin : GliderCard
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is not (EventKind.EnemyAttacked or EventKind.EnemySchemed) || ev.SourceId != id) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: s.Cards[id].DefinitionId switch
        {
            "27113" => [Glider.MoveEffect(id, false), new(EffectKind.Chosen, id, Detail: "infest")],
            "27114" => [Glider.MoveEffect(id, false), Glider.SpecialEffect(id)],
            _ => [Glider.MoveEffect(id, false), Glider.ThreatEffect(id, 1), Glider.SpecialEffect(id)],
        });
    }
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        var dealt = s.Cards[id].DefinitionId switch { "27114" => 2, "27115" => 3, _ => 0 };
        if (dealt == 0) return;
        GameEngine.EachPlayer(s, id, () => { for (var i = 0; i < dealt; i++) e.DealEncounter(s); });
        Emit(s, "Deal", $"Venom Goblin: {dealt} facedown encounter cards to each player.", id);
    }
    protected override void Handle(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "infest") { base.Handle(e, s, effect); return; }
        var scheme = e.Definition(s, s.MainScheme.CardId).Name;
        e.Pause(s, effect.SourceId, "Infest the City: choose.", [
            ("threat", $"Place 2 threat on {scheme}", [Glider.ThreatEffect(effect.SourceId, 2)]),
            ("special", $"Resolve {scheme}'s Special", [Glider.SpecialEffect(effect.SourceId)])]);
    }
}
// Lower, Midtown and Upper Manhattan (A sides, main schemes). Midtown starts the game: Skies Over New York's Setup puts the
// other two into play beside it with the glider counter on Midtown, and is set aside (its B side is reminder text).
// Completed, a scheme flips to its Symbiote environment: When Revealed, move the glider counter and each acceleration token
// from here to the main scheme with the least threat (the first player breaks ties); with 2 Symbiote environments in play,
// the players lose.
[Card(Glider.Lower, Glider.Midtown, Glider.Upper)]
internal sealed class Manhattan : GliderCard
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        foreach (var code in new[] { Glider.Lower, Glider.Upper })
            if (s.Zones[Zone.MainSchemeDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == code) is { } scheme) e.PutGliderlessMainSchemeIntoPlay(s, scheme);
        Emit(s, "Glider", "Skies Over New York: the glider counter is on Midtown Manhattan.", id);
    }
    // Acceleration tokens placed on "the main scheme" go on this scheme, the glider's, and stay here (rulebook p. 17).
    public override void AccelerationTokensPlaced(GameEngine e, GameState s, string id, int count)
    {
        if (s.GliderlessMainSchemes is null) return;
        s.Counters["acceleration"] = s.Counters.GetValueOrDefault("acceleration") - count;
        if (s.Counters["acceleration"] <= 0) s.Counters.Remove("acceleration");
        s.Cards[id].Counters[GameEngine.SchemeAcceleration] = s.Cards[id].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) + count;
    }
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override bool? CompletionLoses(GameEngine e, GameState s, string id) => Glider.Environments(e, s) >= 1;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id)
    {
        if (!s.Queue.Any(q => q.SourceId == id && q.Detail == "complete")) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "complete"));
    }
    static List<SchemeState> Least(GameState s, string id)
    {
        var others = GameEngine.MainSchemes(s).Where(m => m.CardId != id).ToList();
        return others.Count == 0 ? [] : others.Where(m => m.Threat == others.Min(o => o.Threat)).ToList();
    }
    protected override void Handle(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "complete":
                if (GameEngine.MainSchemeOf(s, id) is null) return;
                var least = Least(s, id);
                if (least.Count <= 1) Flip(e, s, id, least.FirstOrDefault()?.CardId);
                else e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, new Effect(EffectKind.Chosen, id, Detail: "complete-tie"))]);
                break;
            case "complete-tie":
                e.Pause(s, id, $"{e.Definition(s, id).Name} flips: choose the main scheme with the least threat.", Least(s, id)
                    .Select(m => (m.CardId, $"{e.Definition(s, m.CardId).Name} ({m.Threat} threat)", new List<Effect> { new(EffectKind.Chosen, id, m.CardId, Detail: "flip") })).ToList());
                break;
            case "flip": if (GameEngine.MainSchemeOf(s, id) is not null) Flip(e, s, id, effect.TargetId); break;
            case "discard-hand":
                if (s.Zones[Zone.Hand].Count == 0) return;
                e.Pause(s, id, "Upper Manhattan: discard 1 card from your hand.", s.Zones[Zone.Hand]
                    .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
                break;
            case "discard-deck":
                var cards = e.DiscardTopOfDeck(s, 4);
                Emit(s, "Discard", $"Upper Manhattan: the top {cards.Count} cards of your deck are discarded.", id);
                break;
            default: base.Handle(e, s, effect); break;
        }
    }
    static void Flip(GameEngine e, GameState s, string id, string? to)
    {
        var name = e.Definition(s, id).Name;
        var tokens = s.Cards[id].Counters.Remove(GameEngine.SchemeAcceleration, out var held) ? held : 0;
        // RR Main Scheme: cards attached to a completed stage are discarded.
        foreach (var attached in s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Attachments]).Where(c => s.Cards[c].AttachedTo == id).ToArray()) e.Discard(s, attached);
        if (to is null) { e.EndGame(s, "Defeat", $"{name} is completed with no main scheme left. {e.OpponentName(s)} wins."); return; }
        if (s.MainScheme.CardId == id) e.MoveGlider(s, to);
        e.RemoveGliderlessMainScheme(s, id);
        Move(s, id, Zone.Environments); e.FlipEncounter(s, id, s.Cards[id].DefinitionId[..^1] + "b");
        if (tokens > 0) s.Cards[to].Counters[GameEngine.SchemeAcceleration] = s.Cards[to].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) + tokens;
        Emit(s, "MainSchemeStage", $"{name} is completed: it flips to its Symbiote environment" + (tokens > 0 ? $", its {tokens} acceleration token(s) moving to {e.Definition(s, to).Name}." : "."), id);
        if (Glider.Environments(e, s) >= 2) e.EndGame(s, "Defeat", $"Two Symbiote environments are in play. {e.OpponentName(s)} wins.");
    }
}
// We Are One. Attach to Venom Goblin (+3 SCH, +3 ATK, printed). Hero Action: spend [energy][mental][physical] printed
// resources → discard this card. (A resource ability's resource counts: FFG ruling 88.)
[Card("27120")]
internal sealed class WeAreOne : GreenGoblin.RemoveAttachment
{
    protected override string Symbols => "Energy,Mental,Physical";
}
// Symbiotic Berserker. [star] While a [symbiote] environment is in play, it gains quickstrike. [star] Boost: move the glider
// counter to the main scheme with the most threat; place 1 threat on that scheme.
[Card("27121")]
internal sealed class SymbioticBerserker : GliderCard
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Quickstrike && source == target && s.Zones[Zone.Minions].Contains(source) && Glider.EnvironmentInPlay(e, s) ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.Prepend(s, Glider.MoveEffect(id, true), Glider.ThreatEffect(id, 1));
}
// Symbiotic Monstrosity. Retaliate 1. Steady. Toughness. [star] While a [symbiote] environment is in play, it gets +3 hit
// points. [star] Boost: if this activation is an attack, it deals indirect damage.
[Card("27122")]
internal sealed class SymbioticMonstrosity : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && source == target && s.Zones[Zone.Minions].Contains(source) && Glider.EnvironmentInPlay(e, s) ? 3 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (a.Attack) a.Indirect = true; }
}
// Symbiotic Thrall. Guard. While a [symbiote] environment is in play, it gains patrol. [star] Boost: place 1 threat on each
// main scheme without the glider counter.
[Card("27123")]
internal sealed class SymbioticThrall : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Patrol && source == target && s.Zones[Zone.Minions].Contains(source) && Glider.EnvironmentInPlay(e, s) ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, [.. (s.GliderlessMainSchemes ?? []).Select(m => new Effect(EffectKind.AddThreat, id, m.CardId, 1))]);
}
// Festering Mass. While there are no other [symbiote] environments in play, it is one (Glider.EnvironmentInPlay). [star]
// Boost: reveal this card.
[Card(Glider.FesteringMass)]
internal sealed class FesteringMass : CardScript
{
    public override bool BoostRevealsCard => true;
}
// Joy Ride. Hinder 2 per player. When Revealed: move the glider counter to the main scheme with the most threat; resolve
// that scheme's Special.
[Card("27125")]
internal sealed class JoyRide : GliderCard
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => e.Prepend(s, Glider.MoveEffect(id, true), Glider.SpecialEffect(id));
}
// Spreading Panic. Surge. When Revealed: resolve the Special of the scheme with the glider counter. [star] Boost: the same.
[Card("27126")]
internal sealed class SpreadingPanic : GliderCard
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, Glider.SpecialEffect(id));
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.Prepend(s, Glider.SpecialEffect(id));
}
