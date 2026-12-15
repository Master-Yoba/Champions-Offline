using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WreckingCrew;

// The Wrecking Crew (docs/rules/wrecking-crew-insert.md). Each villain's key is his card set
// code: his encounter deck and his signature side scheme carry the same set code.
internal static class Crew
{
    public static EnemyState? Villain(GameState s, string key) => s.Villains.FirstOrDefault(v => v.Key == key && !v.Defeated);
    public static string? SideScheme(GameEngine e, GameState s, string key) =>
        s.Zones[Zone.SideSchemes].FirstOrDefault(id => e.Definition(s, id).SetCode == key);
    public static EnemyState? Owner(GameEngine e, GameState s, string scheme) => Villain(s, e.Definition(s, scheme).SetCode);
    public static int Threat(GameState s, string scheme) => s.Cards[scheme].Counters.GetValueOrDefault("threat");
    static int SchemeThreat(GameEngine e, GameState s, EnemyState v) => SideScheme(e, s, v.Key) is { } scheme ? Threat(s, scheme) : 0;

    // "The villain whose side scheme has the most/least threat" and "the side scheme with the
    // most/least threat": ties go to the first player's choice. The pick continues as a Chosen
    // effect on `source` with TargetId = the villain or scheme card and Detail = `then`.
    public static void ChooseVillain(GameEngine e, GameState s, string source, bool most, string then, string prompt)
    {
        var villains = GameEngine.VillainsInPlay(s).ToList(); if (villains.Count == 0) return;
        var best = most ? villains.Max(v => SchemeThreat(e, s, v)) : villains.Min(v => SchemeThreat(e, s, v));
        Pick(e, s, source, villains.Where(v => SchemeThreat(e, s, v) == best).Select(v => v.CardId).ToList(), then, prompt);
    }
    public static void ChooseScheme(GameEngine e, GameState s, string source, bool most, string then, string prompt, string? except = null)
    {
        var schemes = s.Zones[Zone.SideSchemes].Where(id => id != except).ToList(); if (schemes.Count == 0) return;
        var best = most ? schemes.Max(id => Threat(s, id)) : schemes.Min(id => Threat(s, id));
        Pick(e, s, source, schemes.Where(id => Threat(s, id) == best).ToList(), then, prompt);
    }
    static void Pick(GameEngine e, GameState s, string source, List<string> ids, string then, string prompt)
    {
        if (ids.Count == 1) { e.Prepend(s, new Effect(EffectKind.Chosen, source, ids[0], Detail: then)); return; }
        e.Pause(s, source, prompt, ids.Select(id => (id, e.DisplayName(s, id), new List<Effect> { new(EffectKind.Chosen, source, id, Detail: then) })).ToList());
    }
    public static void MoveCounter(GameState s, string villainCard) { if (GameEngine.VillainOf(s, villainCard) is { } v) GameEngine.SetActiveVillain(s, v); }
    public static Effect Activate(string villainCard, string cause, bool attack, int bonus = 0, bool noBoost = false) =>
        new(EffectKind.Activate, villainCard, cause, bonus, Detail: attack ? "attack" : "scheme", Optional: noBoost);
    // "X attacks you" in hero form, "X schemes" in alter-ego form (Crowbar Toss, Pummel, Bull Rush).
    public static Effect? ActivateByForm(GameState s, string key, string cause, int bonus = 0) =>
        Villain(s, key) is { } v ? Activate(v.CardId, cause, s.Player.Form == Form.Hero, bonus) : null;
    public static Effect? PlaceThreat(GameEngine e, GameState s, string key, int amount, string source) =>
        amount > 0 && SideScheme(e, s, key) is { } scheme ? new Effect(EffectKind.AddThreat, source, scheme, amount) : null;
    // "Each character you control" (Thunderball, Energy Projectiles).
    public static IEnumerable<string> FriendlyCharacters(GameState s) => s.Zones[Zone.Allies].Prepend(s.Player.IdentityId);
    public static Effect[] DamageEach(GameState s, string source, int amount) =>
        FriendlyCharacters(s).Select(t => new Effect(EffectKind.DamageFriendly, source, t, amount)).ToArray();
    // "Each friendly character": every player's (RR "Friendly", D039), each player's part resolved as that player.
    public static Effect[] DamageEachFriendly(GameState s, string source, int amount) =>
        [.. GameEngine.EachPlayerEffects(s, source, () => DamageEach(s, source, amount))];
}

[Card("07001a")]
internal sealed class BreakoutSetup : CardScript
{
    // Setup: put each villain's side scheme into play; the active counter starts on Wrecker
    // (the first villain in activation order).
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        foreach (var villain in s.Villains)
            if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].Pile == villain.Pile && e.Definition(s, c).Type == "side_scheme") is { } scheme)
            { Move(s, scheme, Zone.SideSchemes); s.Cards[scheme].Counters["threat"] = e.SideSchemeStartingThreat(s, scheme); }
    }
}
[Card("07001b")]
internal sealed class Breakout : CardScript
{
    // After step one: 1 threat on each side scheme, then the counter moves to the villain whose
    // scheme has the most threat (first player breaks ties).
    public override void AfterPhaseThreat(GameEngine e, GameState s, string id) =>
        e.Prepend(s, s.Zones[Zone.SideSchemes].Select(scheme => new Effect(EffectKind.AddThreat, id, scheme, 1))
            .Append(new Effect(EffectKind.Chosen, id, Detail: "most")).ToArray());
    // Insert: a defeated villain's side scheme is removed from the game; when the active villain
    // is defeated, the counter moves to the villain whose side scheme has the most threat.
    public override void VillainDefeated(GameEngine e, GameState s, string villainKey, bool wasActive)
    {
        if (Crew.SideScheme(e, s, villainKey) is { } scheme)
        {
            foreach (var attached in s.Zones[Zone.Attachments].Where(c => s.Cards[c].AttachedTo == scheme).ToArray()) e.Discard(s, attached);
            Move(s, scheme, Zone.Removed); s.Cards[scheme].Counters.Clear();
            Emit(s, "Removed", e.Definition(s, scheme).Name + " is removed from the game.", scheme);
        }
        if (wasActive) Crew.ChooseVillain(e, s, id(s), true, "move", "Move the active counter: choose the villain whose side scheme has the most threat.");
    }
    static string id(GameState s) => s.MainScheme.CardId;
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "most") Crew.ChooseVillain(e, s, effect.SourceId, true, "move", "Breakout: choose the villain whose side scheme has the most threat.");
        else Crew.MoveCounter(s, effect.TargetId!);
    }
}

internal abstract class CrewVillain : CardScript
{
    protected abstract string Key { get; }
    // "When [he] schemes, place the threat on his side scheme instead of the main scheme."
    public override string? SchemeRedirect(GameEngine e, GameState s, string id) => Crew.SideScheme(e, s, Key);
}
[Card("07002", "07003")]
internal sealed class Wrecker : CrewVillain
{
    protected override string Key => "wrecker";
    public override int ActivationAttackBonus(GameEngine e, GameState s, string id) =>
        s.Activation is { Attack: true, DefenderSelected: true, DefenderId: null } a && a.EnemyId == id ? 2 : 0;
}
[Card("07017", "07018")]
internal sealed class Thunderball : CrewVillain
{
    protected override string Key => "thunderball";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    { if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && !ev.AtAlly) yield return new(id, AbilityType.ForcedResponse, Effects: Crew.DamageEach(s, id, 1).ToList()); }
}
[Card("07032", "07033")]
internal sealed class Piledriver : CrewVillain { protected override string Key => "piledriver"; }
[Card("07046", "07047")]
internal sealed class Bulldozer : CrewVillain
{
    protected override string Key => "bulldozer";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && keyword == Keyword.Overkill ? 1 : 0;   // only attacks use overkill
}

// Signature side schemes. "This card cannot leave play while [its villain] is in play": they stay
// at zero threat. At 10 or more threat after threat is placed, their effect resolves, then all
// but 3 threat is removed. (Pile It On!'s MarvelCDB text names Wrecker; the printed card names
// Piledriver, as each scheme names its own villain.)
internal abstract class SignatureScheme : CardScript
{
    protected abstract string Key { get; }
    protected abstract Effect[] Payoff(GameEngine e, GameState s, string id);
    public override bool PersistsAtZeroThreat(GameEngine e, GameState s, string id) => Crew.Villain(s, Key) is not null;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.ThreatPlaced && ev.TargetId == id && Crew.Threat(s, id) >= 10)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "payoff")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "payoff") { if (s.Zones[Zone.SideSchemes].Contains(id) && Crew.Threat(s, id) >= 10) e.Prepend(s, Payoff(e, s, id).Append(new Effect(EffectKind.Chosen, id, Detail: "reset")).ToArray()); }
        else if (effect.Detail == "reset") { if (s.Zones[Zone.SideSchemes].Contains(id) && Crew.Threat(s, id) > 3) { s.Cards[id].Counters["threat"] = 3; Emit(s, "Threat", e.Definition(s, id).Name + ": all but 3 threat removed.", id); } }
        else Resolve(e, s, effect);
    }
    protected virtual void Resolve(GameEngine e, GameState s, Effect effect) { }
}
[Card("07004")]
internal sealed class DayOfReckoning : SignatureScheme
{
    protected override string Key => "wrecker";
    protected override Effect[] Payoff(GameEngine e, GameState s, string id) => Crew.DamageEachFriendly(s, id, 2);
}
[Card("07019")]
internal sealed class Thunderstruck : SignatureScheme
{
    protected override string Key => "thunderball";
    protected override Effect[] Payoff(GameEngine e, GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "stun")];
    protected override void Resolve(GameEngine e, GameState s, Effect effect)
    {
        foreach (var c in GameEngine.FriendlyCharacters(s)) GameEngine.CharacterStatus(s, c).Stunned = 1; // every player's (D039)
        Emit(s, "Status", "Gamma Blast stuns each friendly character.", effect.SourceId);
    }
}
[Card("07034")]
internal sealed class PileItOn : SignatureScheme
{
    protected override string Key => "piledriver";
    protected override Effect[] Payoff(GameEngine e, GameState s, string id) => [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "pile-drive")])];
    protected override void Resolve(GameEngine e, GameState s, Effect effect)
    {
        var cards = s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(c => Controls(s, c)).ToList();
        if (cards.Count == 0) return;
        var highest = cards.Max(c => e.Definition(s, c).Cost);
        var tied = cards.Where(c => e.Definition(s, c).Cost == highest).ToList();
        if (tied.Count == 1) { e.Prepend(s, new Effect(EffectKind.Discard, effect.SourceId, tied[0])); return; }
        e.Pause(s, effect.SourceId, "Pile Drive: discard the upgrade or support with the highest cost.",
            tied.Select(c => (c, e.DisplayName(s, c), new List<Effect> { new(EffectKind.Discard, effect.SourceId, c) })).ToList());
    }
}
[Card("07048")]
internal sealed class ClearTheRoad : SignatureScheme
{
    protected override string Key => "bulldozer";
    protected override Effect[] Payoff(GameEngine e, GameState s, string id) => [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "charge")])];
    protected override void Resolve(GameEngine e, GameState s, Effect effect) => e.DiscardTopOfDeck(s, 10);
}
