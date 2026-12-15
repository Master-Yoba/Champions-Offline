using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.RedSkull;

// Scenario #4 of The Rise of Red Skull (docs/rules/rise-of-red-skull-rules.md). Test counters are a
// main-scheme card counter ("test"); they leave with the stage when it advances (FFG ruling, Caleb).
internal static class ZolaLab
{
    public const string Counter = "test";
    public static int Tests(GameState s) => s.Cards[s.MainScheme.CardId].Counters.GetValueOrDefault(Counter);
    public static void AddTest(GameState s, string source)
    {
        var count = s.Cards[s.MainScheme.CardId].Counters[Counter] = Tests(s) + 1;
        Emit(s, "Counter", $"{count} test counter{(count == 1 ? "" : "s")} on the main scheme.", source);
    }
    // "Search the encounter deck and discard pile for a minion and reveal it. Shuffle the encounter deck."
    // Several different minions: the player chooses; the search always shuffles.
    // Each player searches, in player order, as that player (M1.4); solo, at once.
    public const string EachSearch = "each-search";
    public static void SearchEach(GameEngine e, GameState s, string source)
    {
        if (s.Players.Count == 1) { SearchMinion(e, s, source); return; }
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, source, () => [new Effect(EffectKind.Chosen, source, Detail: EachSearch)])]);
    }
    public static void SearchMinion(GameEngine e, GameState s, string source)
    {
        var minions = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard])
            .Where(c => e.Definition(s, c).Type == "minion").DistinctBy(c => e.Definition(s, c).Id).ToList();
        if (minions.Count <= 1) { Reveal(e, s, minions.FirstOrDefault()); return; }
        e.Pause(s, source, e.Definition(s, source).Name + ": choose a minion to reveal.",
            minions.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, source, c, Detail: "search-minion") })).ToList());
    }
    public static void Reveal(GameEngine e, GameState s, string? card)
    {
        if (card is not null) Move(s, card, Zone.Resolving);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        if (card is not null) e.Prepend(s, new Effect(EffectKind.RevealCard, card));
    }
    // "Attach that card to [a minion]": the attachment's own "attach to" text is ignored (FFG rulings 32, 53).
    public static void AttachTo(GameEngine e, GameState s, string attachment, string minion)
    {
        Move(s, attachment, Zone.Attachments); s.Cards[attachment].AttachedTo = minion; GameEngine.Script(s, attachment).InitializeInPlay(e, s, attachment);
        Emit(s, "Attach", $"{e.Definition(s, attachment).Name} attached to {e.TargetName(s, minion)}.", attachment);
    }
    public static bool Tech(GameEngine e, GameState s, string card) => e.Definition(s, card).Type == "attachment" && e.Definition(s, card).Traits.Contains("Tech");
}

// Every stage: Retaliate 1 (printed keyword).
[Card("04109")] internal sealed class ZolaI : CardScript;
// When Revealed: search the encounter deck and discard pile for the Test Subjects side scheme and reveal it.
[Card("04110")]
internal sealed class ZolaII : CardScript
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        var scheme = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => e.Definition(s, c).Id == "04123");
        if (s.Phase == Phase.Mulligan) { if (scheme is not null) Move(s, scheme, Zone.Resolving); Shuffle(s, Zone.EncounterDeck, e.Rng); if (scheme is not null) e.RevealEffects(s, scheme); }
        else ZolaLab.Reveal(e, s, scheme);
    }
}
// When Revealed: each player searches the encounter deck and discard pile for a minion and reveals it.
[Card("04111")]
internal sealed class ZolaIII : CardScript
{
    public override void OnStageEntered(GameEngine e, GameState s, string id) => ZolaLab.SearchEach(e, s, id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == ZolaLab.EachSearch) ZolaLab.SearchMinion(e, s, effect.SourceId); else ZolaLab.Reveal(e, s, effect.TargetId); }
}

// The Island of Dr. Zola 1A. Setup: search the encounter deck for Hydra Prison and reveal it; each player
// searches for a copy of Ultimate Bio-Servant and puts it into play engaged with them; shuffle.
[Card("04112a")]
internal sealed class IslandOfDrZolaSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => e.Definition(s, c).Id == "04122") is { } prison) e.RevealEffects(s, prison);
        // An Ultimate Bio-Servant engaged with each player (M1.4).
        GameEngine.EachPlayer(s, id, () => { if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => e.Definition(s, c).Id == "04114") is { } servant) e.PutMinionIntoPlay(s, servant); });
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// The Island of Dr. Zola 1B and The Mad Doctor 2B. Forced Response: after step one of the villain phase,
// place 1 test counter here; then with 3 or more, discard encounter cards until a minion, put it into play
// engaged with the first player and remove 3 test counters. The Mad Doctor's completion loses (last stage).
[Card("04112b", "04113b")]
internal sealed class ZolaMainScheme : CardScript
{
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id)
    {
        ZolaLab.AddTest(s, id);
        if (ZolaLab.Tests(s) < 3) return;
        GameEngine.AsFirstPlayer(s, id, () => { if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.PutMinionIntoPlay(s, minion); });
        s.Cards[id].Counters[ZolaLab.Counter] = ZolaLab.Tests(s) - 3;
        Emit(s, "Counter", $"Removed 3 test counters; {ZolaLab.Tests(s)} left.", id);
    }
    // The Mad Doctor 2A's minion search (each player's, then the one chosen).
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == ZolaLab.EachSearch) ZolaLab.SearchMinion(e, s, effect.SourceId); else ZolaLab.Reveal(e, s, effect.TargetId); }
}
// The Mad Doctor 2A. When Revealed: each player searches the encounter deck and discard pile for a minion and reveals it.
[Card("04113a")]
internal sealed class TheMadDoctorReveal : CardScript
{
    // The choice continues on the card in play (the B side's script).
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => ZolaLab.SearchEach(e, s, id);
}

// Toughness. Ultimate Bio-Servant gets +1 ATK for each attachment on it (upgrades are not attachments;
// FFG ruling, Caleb). Boost: give the villain a tough status card.
[Card("04114")]
internal sealed class UltimateBioServant : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.Attack ? s.Zones[Zone.Attachments].Count(a => s.Cards[a].AttachedTo == source) : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var status = e.EnemyStatus(s, s.Villain.CardId);
        if (status.Tough == 0) { status.Tough = 1; Emit(s, "Status", "Ultimate Bio-Servant: the villain is tough.", id); }
    }
}
// When Revealed: discard until a Tech attachment is discarded and attach it to this minion.
// Boost: shuffle this card into the encounter deck (it is not discarded).
[Card("04115")]
internal sealed class ZolasMutate : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (e.DiscardUntil(s, d => d.Type == "attachment" && d.Traits.Contains("Tech")) is { } tech && s.Zones[Zone.Minions].Contains(id)) ZolaLab.AttachTo(e, s, tech, id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        Move(s, id, Zone.EncounterDeck); Shuffle(s, Zone.EncounterDeck, e.Rng);
        Emit(s, "Boost", "Zola's Mutate was shuffled into the encounter deck.", id);
    }
}
// Quickstrike. Boost: place 1 test counter on the main scheme; for each test counter there, Zola gets
// +1 SCH and +1 ATK for this activation.
[Card("04116")]
internal sealed class BerserkMutate : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        ZolaLab.AddTest(s, id);
        a.Amount += ZolaLab.Tests(s);
        Emit(s, "Boost", $"Berserk Mutate: +{ZolaLab.Tests(s)} for this activation.", id);
    }
}

// Tech attachments. Attach to the minion with the most remaining hit points without another copy of this
// card; if you cannot, this card gains surge. Attached minion gets +2 hit points.
internal abstract class ZolaTech : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var code = e.Definition(s, id).Id;
        var eligible = s.Zones[Zone.Minions].Where(m => !s.Zones[Zone.Attachments].Any(a => a != id && s.Cards[a].AttachedTo == m && e.Definition(s, a).Id == code)).ToList();
        if (eligible.Count == 0) return [];
        int Remaining(string m) => e.HitPoints(s, m) - s.Cards[m].Damage;
        var most = eligible.Max(Remaining);
        return eligible.Where(m => Remaining(m) == most).ToList();
    }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Cards[source].AttachedTo == target && s.Zones[Zone.Minions].Contains(target) ? 2 : 0;
}
// Attached minion gains guard.
[Card("04117")]
internal sealed class DefensiveProgramming : ZolaTech
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Guard && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Attached minion gains retaliate 1.
[Card("04118")]
internal sealed class PainInhibitors : ZolaTech
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// +2 ATK and +2 SCH printed (applied through the host's values).
[Card("04119")] internal sealed class NeurologicalImplants : ZolaTech;

// When Revealed (Alter-Ego): Zola schemes; you are confused. (Hero): Zola attacks you; you are stunned.
[Card("04120")]
internal sealed class MindRay : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hero = s.Player.Form == Form.Hero;
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: hero ? "attack" : "scheme"), new Effect(EffectKind.Chosen, id, Detail: hero ? "stun" : "confuse"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "stun") s.Player.Status.Stunned = 1; else s.Player.Status.Confused = 1;
        Emit(s, "Status", effect.Detail == "stun" ? "Mind Ray: you are stunned." : "Mind Ray: you are confused.", effect.SourceId);
    }
}
// Incite 1 (engine). When Revealed and Boost: place 1 test counter on the main scheme.
[Card("04121")]
internal sealed class TechnologicalEnhancements : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => ZolaLab.AddTest(s, id);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => ZolaLab.AddTest(s, id);
}

// When Revealed: each player searches their deck, discard pile and hand for a hero-specific ally and places
// it facedown beneath this scheme; X threat here, X the total cost of those allies; each player shuffles
// their deck. When Defeated: remove this scheme from the game and return each ally beneath it to its
// owner's hand. At setup no choice can pause, so a player with several hero-specific allies places the first.
[Card("04122")]
internal sealed class HydraPrison : CardScript
{
    // Each player (M1.4).
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => GameEngine.EachPlayer(s, id, () => Capture(e, s, id));
    private static void Capture(GameEngine e, GameState s, string id)
    {
        var ally = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Concat(s.Zones[Zone.Hand])
            .FirstOrDefault(c => s.Cards[c].OwnerId == s.Player.Id && e.Definition(s, c).Type == "ally" && e.Definition(s, c).Aspect == "hero");
        if (ally is not null)
        {
            Move(s, ally, Zone.Captured); s.Cards[ally].AttachedTo = id;
            s.Cards[id].Counters["threat"] += Math.Max(0, e.Definition(s, ally).Cost);
            Emit(s, "Captive", $"Hydra Prison holds {e.Definition(s, ally).Name}.", ally);
        }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
    public override bool DefeatedRemovesFromGame(GameEngine e, GameState s, string id)
    {
        foreach (var ally in s.Zones[Zone.Captured].Where(c => s.Cards[c].AttachedTo == id).ToArray())
        {
            Move(s, ally, Zone.Hand); s.Cards[ally].AttachedTo = null;
            Emit(s, "ReturnCard", $"{e.Definition(s, ally).Name} returns to your hand from Hydra Prison.", ally);
        }
        return true;
    }
}
// When Defeated: the first player discards encounter cards until a minion is discarded and reveals it.
[Card("04123")]
internal sealed class TestSubjects : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => GameEngine.AsFirstPlayer(s, id, () => { if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.Prepend(s, new Effect(EffectKind.RevealCard, minion)); }));
    }
}
// Forced Response: after a minion enters play, attach the topmost Tech attachment in the encounter discard pile to it.
[Card("04124")]
internal sealed class ZolasExperiments : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.SourceId is not { } minion || !s.Zones[Zone.Minions].Contains(minion)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            // The discard pile's top is its last card.
            var tech = s.Zones[Zone.EncounterDiscard].LastOrDefault(c => ZolaLab.Tech(e, s, c));
            if (tech is not null && s.Zones[Zone.Minions].Contains(minion)) ZolaLab.AttachTo(e, s, tech, minion);
        });
    }
}
