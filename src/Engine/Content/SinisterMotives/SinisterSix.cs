using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// Sinister Motives scenario #4, The Sinister Six (MC27; docs/rules/sinister-motives-rules.md, "The active counter",
// "Activation order"). Six one-stage villains (content/scenarios.json "villains", villainsReturn): players + 1 start in play,
// the others set aside. A defeated villain is set aside (EnemyState.Defeated, its card in Zone.SetAside) and can come back
// through Ambush!; the players may have no villain in play, and win only by escaping on Light at the End.
internal static class Six
{
    public const string Light = "27102a", Escape = "27102b", Taunting = "27104", TakeOne = "27106";
    public static bool Expert(GameState s) => s.Setup.Difficulty == "expert";
    public static IEnumerable<EnemyState> InPlay(GameState s) => GameEngine.VillainsInPlay(s);
    public static List<EnemyState> SetAside(GameState s) => s.Villains.Where(v => v.Defeated && s.Cards[v.CardId].Zone == Zone.SetAside).ToList();
    public static string? LightAtTheEnd(GameState s) => s.Zones[Zone.SideSchemes].FirstOrDefault(c => s.Cards[c].DefinitionId is Light or Escape);
    // A set-aside villain enters play at full hit points (it stays one villain whose card moves between areas).
    public static void Enter(GameEngine e, GameState s, EnemyState villain, bool active, string source)
    {
        Move(s, villain.CardId, Zone.Villain); villain.Defeated = false; villain.Status = new();
        villain.MaxHealth = villain.Health = e.VillainHitPoints(s, villain.CardId);
        e.EntersPlay(s, villain.CardId);
        if (active) GameEngine.SetActiveVillain(s, villain);
        Emit(s, "Villain", $"{e.Definition(s, source).Name}: {e.Definition(s, villain.CardId).Name} enters play{(active ? " with the active counter" : "")}.", villain.CardId);
    }
    // Ambush! (the main scheme's Special): a set-aside villain chosen at random enters play with the active counter; in expert
    // mode, 2 threat on Light at the End. Returns the villain that entered, or null.
    public static EnemyState? Ambush(GameEngine e, GameState s, string source)
    {
        var aside = SetAside(s);
        EnemyState? entered = null;
        if (aside.Count > 0) { entered = aside[e.Rng.Next(s.Random, aside.Count)]; Enter(e, s, entered, true, source); }
        else Emit(s, "Special", "Ambush!: no villain is set aside.", source);
        if (Expert(s) && LightAtTheEnd(s) is { } light) { s.Cards[light].Counters["threat"] = s.Cards[light].Counters.GetValueOrDefault("threat") + 2; Emit(s, "Threat", "Ambush! (expert): 2 threat on Light at the End.", light); }
        return entered;
    }
    // "Move the active counter to the next villain in the activation order": the next ascending order value among villains in
    // play, else the lowest; with no other villain it stays (rulebook FAQ).
    public static void MoveCounter(GameEngine e, GameState s, string source)
    {
        var inPlay = InPlay(s).OrderBy(v => v.Order).ToList();
        if (inPlay.Count == 0) return;
        var next = inPlay.FirstOrDefault(v => v.Order > s.Villain.Order) ?? inPlay[0];
        if (next == s.Villain) return;
        GameEngine.SetActiveVillain(s, next);
        Emit(s, "Active", $"The active counter moves to {e.Definition(s, next.CardId).Name}.", next.CardId);
    }
    // A villain set aside instead of defeated: its attachments and boost cards are discarded and it loses its status cards. If
    // it held the active counter, the counter moves to the next villain in the activation order, or is set aside with it.
    public static void SetVillainAside(GameEngine e, GameState s, EnemyState villain)
    {
        var id = villain.CardId; var wasActive = s.Villain == villain;
        foreach (var attached in s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Attachments]).Where(c => s.Cards[c].AttachedTo == id).ToList()) e.LeavePlayWithHost(s, id, attached);
        foreach (var boost in s.Zones[Zone.Boost].Where(c => s.Cards[c].AttachedTo == id).ToList()) { s.Cards[boost].AttachedTo = null; Move(s, boost, Zone.EncounterDiscard); }
        s.LastingEffects.RemoveAll(l => l.TargetId == id);
        villain.Status = new(); s.Cards[id].Counters.Clear();
        var others = InPlay(s).Where(v => v != villain).OrderBy(v => v.Order).ToList();
        if (wasActive && others.Count > 0) GameEngine.SetActiveVillain(s, others.FirstOrDefault(v => v.Order > villain.Order) ?? others[0]);
        Move(s, id, Zone.SetAside); villain.Defeated = true; villain.Health = villain.MaxHealth;
        Emit(s, "Villain", $"{e.Definition(s, id).Name} is set aside.", id);
    }
    // Threat removed by a villain's When Defeated, which Taunting Presence does not stop (FFG ruling 158).
    public const string DefeatRemoval = "internal:six-defeat-removal";
    public static List<string> Villains(GameState s, Func<EnemyState, int> key, bool highest)
    {
        var inPlay = InPlay(s).ToList(); if (inPlay.Count == 0) return [];
        var best = highest ? inPlay.Max(key) : inPlay.Min(key);
        return inPlay.Where(v => key(v) == best).Select(v => v.CardId).ToList();
    }
}
// The six villains. [star] Forced Response: after this villain attacks and damages you (your identity: Boggs), its effect;
// then move the active counter to the next villain in the activation order. When Defeated: remove 4 threat from a side scheme
// (7 instead if no other villain is in play); set this villain aside (it does not leave the game).
internal abstract class SixVillain : CardScript
{
    public override bool RotatingActiveCounter => true;
    protected abstract void Punish(GameEngine e, GameState s, string id);
    public override void AfterAttacking(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.AtAlly) return;
        var attacked = a.Home is { } home ? s.Players[home].IdentityId : s.Player.IdentityId;
        if (a.Damaged.Contains(attacked)) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "punish"), new Effect(EffectKind.Chosen, id, Detail: "move"));
    }
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id)
    {
        if (GameEngine.VillainOf(s, id) is not { } villain) return false;
        var alone = !Six.InPlay(s).Any(v => v != villain);
        Six.SetVillainAside(e, s, villain);
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Amount: alone ? 7 : 4, Detail: "defeated"));
        return true;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "punish": Punish(e, s, id); break;
            case "move": if (GameEngine.IsVillain(s, id) && s.Villain.CardId == id) Six.MoveCounter(e, s, id); break;
            case "defeated":
                s.Counters[Six.DefeatRemoval] = 1;
                var schemes = e.SchemeTargets(s, id).Where(c => s.Zones[Zone.SideSchemes].Contains(c)).ToList();
                s.Counters.Remove(Six.DefeatRemoval);
                if (schemes.Count == 0) { Emit(s, "Threat", $"{e.Definition(s, id).Name}: no side scheme has threat.", id); break; }
                e.Pause(s, id, $"{e.Definition(s, id).Name} is defeated: remove {effect.Amount} threat from a side scheme.",
                    schemes.Select(c => (c, $"{e.Definition(s, c).Name} ({s.Cards[c].Counters.GetValueOrDefault("threat")})", new List<Effect> { new(EffectKind.Chosen, id, c, effect.Amount, Detail: "remove") })).ToList());
                break;
            case "remove":
                if (effect.TargetId is not { } scheme || !s.Zones[Zone.SideSchemes].Contains(scheme)) break;
                s.Counters[Six.DefeatRemoval] = 1;
                try { if (e.SchemeTargets(s, id).Contains(scheme)) e.RemoveSchemeThreat(s, scheme, effect.Amount, id); } finally { s.Counters.Remove(Six.DefeatRemoval); }
                break;
            default: base.HandleEffect(e, s, effect); break;
        }
    }
}
// Doctor Octopus (order 1): place 1 threat on each scheme.
[Card("27094")]
internal sealed class DoctorOctopusVillain : SixVillain
{
    protected override void Punish(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.MainSchemes(s).Select(m => m.CardId).Concat(s.Zones[Zone.SideSchemes]).Select(c => new Effect(EffectKind.AddThreat, id, c, 1))]);
}
// Electro (order 2): discard the top 7 cards of your deck.
[Card("27095")]
internal sealed class ElectroVillain : SixVillain
{
    protected override void Punish(GameEngine e, GameState s, string id) => e.DiscardTopOfDeck(s, 7);
}
// Hobgoblin (order 3): take 2 indirect damage.
[Card("27096")]
internal sealed class HobgoblinVillain : SixVillain
{
    protected override void Punish(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2));
}
// Kraven the Hunter (order 4): choose and discard 1 support or upgrade you control.
[Card("27097")]
internal sealed class KravenVillain : SixVillain
{
    protected override void Punish(GameEngine e, GameState s, string id)
    {
        var cards = s.Zones[Zone.Supports].Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        if (cards.Count > 0) e.Pause(s, id, "Kraven the Hunter: discard a support or upgrade you control.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
}
// Scorpion (order 5): stun a character you control.
[Card("27098")]
internal sealed class ScorpionVillain : SixVillain
{
    protected override void Punish(GameEngine e, GameState s, string id)
    {
        var characters = s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).ToList();
        e.Pause(s, id, "Scorpion: stun a character you control.", characters.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "stun") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "stun") { base.HandleEffect(e, s, effect); return; }
        if (effect.TargetId is { } c && (c == s.Player.IdentityId || s.Zones[Zone.Allies].Contains(c))) { GameEngine.CharacterStatus(s, c).Stunned = 1; Emit(s, "Status", $"Scorpion: {e.TargetName(s, c)} is stunned.", effect.SourceId, c); }
    }
}
// Vulture (order 6): choose and discard 1 card from your hand.
[Card("27099")]
internal sealed class VultureVillain : SixVillain
{
    protected override void Punish(GameEngine e, GameState s, string id)
    {
        var hand = s.Zones[Zone.Hand].Where(c => e.Discardable(s, c)).ToList();
        if (hand.Count > 0) e.Pause(s, id, "Vulture: discard a card from your hand.", hand.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
    }
}
// Sinister Synchronization 1A. Setup: choose X villains at random (X: 1 more than the players), put them into play with the
// active counter on the lowest activation order, set the others aside; put Light at the End into play, Trap! side faceup, with
// its hinder threat (FFG ruling 8, May 2022: Hinder applies as it is first put into play).
[Card("27100a")]
internal sealed class SinisterSynchronizationSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        var pool = s.Villains.ToList(); var keep = new List<EnemyState>();
        for (var n = Math.Min(pool.Count, GameEngine.PlayerCount(s) + 1); n > 0; n--) { var v = pool[e.Rng.Next(s.Random, pool.Count)]; pool.Remove(v); keep.Add(v); }
        GameEngine.SetActiveVillain(s, keep.OrderBy(v => v.Order).First());
        foreach (var v in pool) { Move(s, v.CardId, Zone.SetAside); v.Defeated = true; }
        Emit(s, "Setup", $"Sinister Synchronization: {string.Join(", ", keep.OrderBy(v => v.Order).Select(v => e.Definition(s, v.CardId).Name))} in play; the others are set aside.", id);
        // Putting a side scheme into play places its hinder threat too.
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == Six.Light) is { } light) e.PutSideSchemeIntoPlay(s, light);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Sinister Synchronization 1B and Sinister Beatdown 2B. Ambush! (Special) and its Forced Interrupt: when a villain would activate
// and no villain is in play, resolve Ambush! and continue that activation. Sinister Beatdown: if completed, the players lose.
[Card("27100b", "27101b")]
internal sealed class SinisterMainScheme : CardScript
{
    public override string? VillainWouldActivate(GameEngine e, GameState s, string id) => Six.Ambush(e, s, id)?.CardId;
    // Light at the End's Chase! side: "when the last threat is removed from this scheme, the players escape and win the game".
    public override string? WinCondition(GameEngine e, GameState s, string id) =>
        Six.LightAtTheEnd(s) is { } light && s.Cards[light].DefinitionId == Six.Escape && s.Cards[light].Counters.GetValueOrDefault("threat") == 0 ? "The players escape the Sinister Six. You win!" : null;
}
// Sinister Beatdown 2A. When Revealed: a set-aside villain at random enters play with the active counter (even if another has
// it). If none did, or in expert mode, deal the first player 1 facedown encounter card.
[Card("27101a")]
internal sealed class SinisterBeatdownReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        var aside = Six.SetAside(s); EnemyState? entered = null;
        if (aside.Count > 0) { entered = aside[e.Rng.Next(s.Random, aside.Count)]; Six.Enter(e, s, entered, true, id); }
        if (entered is null || Six.Expert(s)) GameEngine.AsFirstPlayer(s, id, () => e.DealEncounter(s));
    }
}
// Light at the End, Trap! side. Permanent; Hinder 10 per player; the players cannot win unless they escape (the villains are
// set aside, never defeated, so only the escape wins). Forced Interrupt: when its last threat is removed, resolve Ambush! and
// flip it (its Chase! side's printed threat; expert Ambush!'s 2 threat lands there: FFG ruling 43).
[Card(Six.Light)]
internal sealed class LightAtTheEnd : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => Blocked(s);
    internal static bool Blocked(GameState s) => !s.Counters.ContainsKey(Six.DefeatRemoval) &&
        s.Zones[Zone.Attachments].Any(a => s.Cards[a].DefinitionId == Six.Taunting && GameEngine.IsVillain(s, s.Cards[a].AttachedTo));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id && s.Zones[Zone.SideSchemes].Contains(id))
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
            {
                e.FlipEncounter(s, id, Six.Escape);
                s.Cards[id].Counters["threat"] = e.Definition(s, id).BaseThreat;
                Emit(s, "Flip", "Light at the End flips to its Chase! side: the players can escape.", id);
                Six.Ambush(e, s, s.MainScheme.CardId);
            });
    }
}
// Light at the End, Chase! side (hazard). Forced Interrupt: when its last threat is removed, the players escape and win.
[Card(Six.Escape)]
internal sealed class LightAtTheEndEscape : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => LightAtTheEnd.Blocked(s);
    // Permanent: at no threat it stays, and the main scheme's WinCondition reads it.
    public override bool PersistsAtZeroThreat(GameEngine e, GameState s, string id) => true;
}
