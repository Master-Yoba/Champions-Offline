using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// Sinister Motives scenario #2, Venom (MC27; docs/rules/sinister-motives-rules.md). Boost cards placed on an identity are
// held facedown beneath it (Zone.Captured, hidden from every player: "do not look at it") until "Leave Us Alone!" moves them
// to Venom as he activates against that player. The Bell Tower turns attack damage to Venom into chime counters (Quiet),
// then makes him take more and spends them against his attacks (Ringing).
internal static class VenomScenario
{
    public const string TowerQuiet = "27077a", TowerRinging = "27077b", ToothAndNail = "27081", Chime = "chime";
    const string Held = "internal:held-boost";
    static bool IsVenom(GameEngine e, GameState s, string id) => GameEngine.IsVillain(s, id) && e.Definition(s, id).Name == "Venom";
    public static bool Venom(GameEngine e, GameState s, string id) => IsVenom(e, s, id);
    // The facedown boost cards held on your identity.
    public static List<string> HeldBy(GameState s) => s.Zones[Zone.Captured].Where(c => s.Cards[c].AttachedTo == s.Player.IdentityId && s.Cards[c].Counters.ContainsKey(Held)).ToList();
    // "Place N facedown boost cards on your identity": the top cards of the encounter deck, unseen.
    public static void Place(GameEngine e, GameState s, int count, string source)
    {
        var placed = 0;
        for (; placed < count && e.TakeEncounter(s, Zone.Captured) is { } card; placed++) { s.Cards[card].AttachedTo = s.Player.IdentityId; s.Cards[card].Counters[Held] = 1; }
        Emit(s, "Boost", $"{e.Definition(s, source).Name}: {placed} facedown boost card(s) on {e.DisplayName(s, s.Player.IdentityId)} ({HeldBy(s).Count} held).", source, s.Player.IdentityId, placed);
    }
    // "Leave Us Alone!": each held card goes to Venom as a facedown boost card for this activation.
    public static void MoveToVenom(GameEngine e, GameState s, string source)
    {
        var held = HeldBy(s); if (held.Count == 0) return;
        foreach (var card in held) { s.Cards[card].Counters.Remove(Held); Move(s, card, Zone.Boost); s.Cards[card].AttachedTo = s.Villain.CardId; }
        Emit(s, "Boost", $"\"Leave Us Alone!\": {held.Count} facedown boost card(s) move from {e.DisplayName(s, s.Player.IdentityId)} to Venom.", source, s.Villain.CardId, held.Count);
    }
    public static string? Tower(GameState s) => s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId is TowerQuiet or TowerRinging);
    public static int Chimes(GameState s) => Tower(s) is { } t ? s.Cards[t].Counters.GetValueOrDefault(Chime) : 0;
    // The Bell Tower's constant flips: Quiet at 3 per player chime counters or more, Ringing with none. A blank Bell Tower
    // (Guard the Bell Tower) does not flip.
    public static void CheckFlip(GameEngine e, GameState s)
    {
        if (Tower(s) is not { } tower || GameEngine.TextBlanked(s, tower)) return;
        var chimes = Chimes(s); var face = s.Cards[tower].DefinitionId;
        if (face == TowerQuiet && chimes >= 3 * GameEngine.PlayerCount(s)) Flip(e, s, tower, TowerRinging);
        else if (face == TowerRinging && chimes == 0) Flip(e, s, tower, TowerQuiet);
    }
    public static void Flip(GameEngine e, GameState s, string tower, string face)
    {
        s.Cards[tower] = s.Cards[tower] with { DefinitionId = face };
        Emit(s, "Flip", "The Bell Tower flips to its " + (face == TowerRinging ? "Ringing" : "Quiet") + " side.", tower);
    }
    public static void RemoveChimes(GameEngine e, GameState s, int count, string source)
    {
        if (Tower(s) is not { } tower) return;
        var counters = s.Cards[tower].Counters; var removed = Math.Min(count, counters.GetValueOrDefault(Chime));
        counters[Chime] = counters.GetValueOrDefault(Chime) - removed;
        Emit(s, "Counter", $"{e.Definition(s, source).Name}: {removed} chime counter(s) removed from the Bell Tower ({counters[Chime]} left).", source, tower, removed);
        CheckFlip(e, s);
    }
    // "You or an ally you control attacks and damages Venom": damage from an attack against him by the acting player's
    // identity, an ally they control, or a card of theirs (an attack event). Overkill rolling onto him is no attack against
    // him (RR Overkill; Boggs).
    public static bool AttackedAndDamaged(GameEngine e, GameState s, string venom, GameEvent ev) =>
        ev.Kind == EventKind.EnemyDamaged && ev.TargetId == venom && ev.Against && ev.Amount > 0 && ev.SourceId is { } source
        && (source == s.Player.IdentityId || Controls(s, source));
    // "After Venom takes any amount of damage from an attack" (overkill included: RR v1.8 Overkill).
    public static bool TookAttackDamage(GameEngine e, GameState s, GameEvent ev) =>
        ev.Kind == EventKind.EnemyDamaged && ev.Attack && ev.Amount > 0 && ev.TargetId is { } t && IsVenom(e, s, t);
}
// Venom (I) and (II). Toughness; (II) also steady (printed). Vengeance — Forced Response: after you or an ally you control
// attacks and damages Venom, place 1 facedown boost card on your identity.
internal abstract class VenomStage : CardScript
{
    protected virtual int Placed(GameState s) => 1;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (VenomScenario.AttackedAndDamaged(e, s, id, ev))
        { var count = Placed(s); yield return new(id, AbilityType.ForcedResponse, Resolve: () => VenomScenario.Place(e, s, count, id)); }
    }
}
[Card("27073")] internal sealed class VenomI : VenomStage;
// Venom (II). When Revealed: search the encounter deck and discard pile for Tooth and Nail and put it into play (shuffle).
[Card("27074")]
internal sealed class VenomII : VenomStage
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == VenomScenario.ToothAndNail) is { } scheme)
            e.PutSideSchemeIntoPlay(s, scheme);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Venom (III). Retaliate 1, steady, toughness (printed). When Revealed: place 2 facedown boost cards on each identity.
// Retribution: as Vengeance, 2 cards instead if this is the first attack this turn.
[Card("27075")]
internal sealed class VenomIII : VenomStage
{
    protected override int Placed(GameState s) => s.TurnUses.GetValueOrDefault(GameEngine.PlayerAttacks) <= 1 ? 2 : 1;
    public override void OnStageEntered(GameEngine e, GameState s, string id) => GameEngine.EachPlayer(s, id, () => VenomScenario.Place(e, s, 2, id));
}
// "Leave Us Alone!" 1A. Setup: put the Bell Tower into play, Quiet side faceup.
[Card("27076a")]
internal sealed class LeaveUsAloneSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == VenomScenario.TowerQuiet) is { } tower) e.PutEnvironmentIntoPlay(s, tower);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// "Leave Us Alone!" 1B. Forced Interrupt: when Venom activates against you, move each facedown boost card from your identity
// to Venom (they are his boost cards for that activation). If this stage is completed, the players lose (the last stage).
[Card("27076b")]
internal sealed class LeaveUsAlone : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.AttackInitiated or EventKind.SchemeInitiated && ev.SourceId is { } venom && VenomScenario.Venom(e, s, venom) && VenomScenario.HeldBy(s).Count > 0)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => VenomScenario.MoveToVenom(e, s, id));
    }
}
// Bell Tower, Quiet. If there are at least 3 per player chime counters here, flip this card. Interrupt: when any amount of
// damage would be dealt to Venom by an attack, (you may) place that many chime counters here instead. Venom is still
// attacked (FFG ruling 34), and the damage is not excess damage (rulebook FAQ).
[Card(VenomScenario.TowerQuiet)]
internal sealed class BellTowerQuiet : CardScript
{
    public override string? AttackDamageOffer(GameEngine e, GameState s, string id, string target) =>
        s.Zones[Zone.Environments].Contains(id) && VenomScenario.Venom(e, s, target) ? "Place that many chime counters here instead" : null;
    public override void ReplaceAttackDamage(GameEngine e, GameState s, string id, string target, int amount)
    {
        var counters = s.Cards[id].Counters; counters[VenomScenario.Chime] = counters.GetValueOrDefault(VenomScenario.Chime) + amount;
        Emit(s, "Counter", $"The Bell Tower takes {amount} chime counter(s) instead of Venom's damage ({counters[VenomScenario.Chime]}).", id, target, amount);
        VenomScenario.CheckFlip(e, s);
    }
}
// Bell Tower, Ringing. Increase all damage Venom takes by 1. If there are no chime counters here, flip this card. Forced
// Interrupt: when Venom's attack would deal any amount of damage to an identity, remove that many chime counters from here;
// prevent 1 of that damage for each.
[Card(VenomScenario.TowerRinging)]
internal sealed class BellTowerRinging : CardScript
{
    public override int EnemyDamageIncrease(GameEngine e, GameState s, string id, string target) =>
        s.Zones[Zone.Environments].Contains(id) && VenomScenario.Venom(e, s, target) ? 1 : 0;
    public override int PreventEnemyAttackDamage(GameEngine e, GameState s, string id, string enemy, int amount)
    {
        if (!s.Zones[Zone.Environments].Contains(id) || !VenomScenario.Venom(e, s, enemy)) return 0;
        var removed = Math.Min(amount, VenomScenario.Chimes(s));
        if (removed > 0) VenomScenario.RemoveChimes(e, s, removed, id);
        return removed;
    }
}
// "Now We're Angry!" Attach to Venom (+1 ATK, printed). Uses (2 rage counters). [star] Venom's attacks gain overkill. Forced
// Response: after Venom takes any amount of damage from an attack, remove 1 rage counter from here (discarded when empty).
// [star] Boost: reveal this card.
[Card("27078")]
internal sealed class NowWereAngry : CardScript
{
    public override bool BoostRevealsCard => true;
    // Uses: an attachment's counters are its own to place, as it enters play attached (as Fanaticism's).
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters["rage"] = 2;
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => GameEngine.VillainsInPlay(s).Select(v => v.CardId).FirstOrDefault(v => VenomScenario.Venom(e, s, v));
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Overkill && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Zones[Zone.Attachments].Contains(id) && ev.TargetId == s.Cards[id].AttachedTo && VenomScenario.TookAttackDamage(e, s, ev))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { if (s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].Counters.GetValueOrDefault("rage") > 0) e.SpendCounter(s, id, "rage"); });
    }
}
// Guard the Bell Tower. Treat the Bell Tower's printed text box as blank (except for traits). When Revealed: remove each chime
// counter from the Bell Tower and flip it to its Quiet side.
[Card("27079")]
internal sealed class GuardTheBellTower : CardScript
{
    public override bool BlanksPrintedText(CardDefinition card) => card.Id is VenomScenario.TowerQuiet or VenomScenario.TowerRinging;
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (VenomScenario.Tower(s) is not { } tower) return;
        s.Cards[tower].Counters[VenomScenario.Chime] = 0;
        if (s.Cards[tower].DefinitionId == VenomScenario.TowerRinging) VenomScenario.Flip(e, s, tower, VenomScenario.TowerQuiet);
        Emit(s, "Counter", "Guard the Bell Tower: the Bell Tower loses its chime counters.", id, tower);
    }
}
// Lashing Out (acceleration) and Tooth and Nail (hazard). Response: after Venom takes any amount of damage from an attack,
// remove an equal amount of threat from here (the scheme's ability, not the identity's: FFG ruling 6, August 2024). [star]
// Boost: if this activation is an attack, take 2 indirect damage (Lashing Out) or it gains piercing (Tooth and Nail).
internal abstract class VenomSideScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Zones[Zone.SideSchemes].Contains(id) && s.Cards[id].Counters.GetValueOrDefault("threat") > 0 && VenomScenario.TookAttackDamage(e, s, ev))
            yield return new(id, AbilityType.Response, Offer: ($"{e.Definition(s, id).Name}: remove {ev.Amount} threat from it?", "use", $"Remove {ev.Amount} threat"),
                Effects: [new(EffectKind.RemoveThreat, id, id, ev.Amount, Detail: GameEngine.ByEncounterCard)]);
    }
}
[Card("27080")]
internal sealed class LashingOut : VenomSideScheme
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (a.Attack) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2)); }
}
[Card(VenomScenario.ToothAndNail)]
internal sealed class ToothAndNail : VenomSideScheme
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (a.Attack) a.Piercing = true; }
}
// Biting Retort. When Revealed: Venom activates against you; each boost card turned faceup during that activation gets +1
// boost icon. [star] Boost: remove 1 chime counter from the Bell Tower.
[Card("27082")]
internal sealed class BitingRetort : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "normal"));
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a) { if (GameEngine.IsVillain(s, a.EnemyId)) a.ExtraBoostIcons++; }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => VenomScenario.RemoveChimes(e, s, 1, id);
}
// For Whom the Bell Tolls. When Revealed: remove 2 chime counters from the Bell Tower. If it is on its Quiet side, take 1
// damage; if on its Ringing side, remove 1 threat from the main scheme. Its constant flip applies first (no counters left:
// Quiet). [star] Boost: resolve its When Revealed.
[Card("27083")]
internal sealed class ForWhomTheBellTolls : CardScript
{
    static void Resolve(GameEngine e, GameState s, string id)
    {
        VenomScenario.RemoveChimes(e, s, 2, id);
        if (VenomScenario.Tower(s) is not { } tower) return;
        if (s.Cards[tower].DefinitionId == VenomScenario.TowerQuiet) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
        else e.RemoveMainSchemeThreat(s, id, 1);
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Resolve(e, s, id);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Resolve(e, s, id);
}
