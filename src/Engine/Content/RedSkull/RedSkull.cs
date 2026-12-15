using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.GreenGoblin;
namespace MarvelChampions.Local.Engine.Content.RedSkull;

// Scenario #5 of The Rise of Red Skull (docs/rules/rise-of-red-skull-rules.md, "Side-scheme deck"). Setup
// tags every encounter side scheme except The Red House as the side-scheme deck's pile; a revealed side
// scheme keeps the tag, so when it is defeated or discarded it lands in that deck's own discard pile, which
// reshuffles into the deck without penalty. Player side schemes never join it (FFG ruling 45).
internal static class SideSchemeDeck
{
    public const string Pile = "sidescheme";
    public static void RevealTop(GameEngine e, GameState s, string source)
    {
        if (e.TakeFromPile(s, Pile) is not { } top) { Emit(s, "SideScheme", "The side-scheme deck is empty.", source); return; }
        Emit(s, "SideScheme", "Revealed " + e.Definition(s, top).Name + " from the side-scheme deck.", top);
        e.Prepend(s, new Effect(EffectKind.RevealCard, top));
    }
    public static int InPlay(GameState s) => s.Zones[Zone.SideSchemes].Count;
    // Characters the player controls that can be exhausted (Bitter Rival).
    public static List<string> Ready(GameState s) => s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Where(c => s.Cards[c].Ready).ToList();
}

// Every stage: Red Skull gets +1 ATK for each side scheme in play. Every encounter side scheme that leaves play goes to the
// side-scheme discard pile (rulebook p. 15: "When a side scheme is defeated or otherwise discarded"), The Red House and
// nemesis side schemes included (user's decision, 2026-10-22); player side schemes and Victory cards do not (ruling,
// April 2025).
internal class RedSkullVillain : CardScript
{
    public override string? SideSchemeDiscardPile(GameEngine e, GameState s, string id) => SideSchemeDeck.Pile;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.Attack ? SideSchemeDeck.InPlay(s) : 0;
}
[Card("04125")] internal sealed class RedSkullI : RedSkullVillain;
// II and III, When Revealed: deal each player an encounter card.
[Card("04126", "04127")]
internal sealed class RedSkullDealing : RedSkullVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        var acting = s.CurrentPlayer;
        foreach (var player in s.Players.Where(p => !p.Eliminated)) { s.CurrentPlayer = s.Players.IndexOf(player); e.DealEncounter(s); }
        s.CurrentPlayer = acting;
    }
}

// The Rise of Red Skull 1A. Setup: put The Red House into play; shuffle every other side scheme into the
// side-scheme deck; set The Sleeper aside, out of play.
[Card("04128a")]
internal sealed class RiseOfRedSkullSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => e.Definition(s, c).Id == "04139") is { } house) e.PutSideSchemeIntoPlay(s, house);
        foreach (var scheme in s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null && e.Definition(s, c).Type == "side_scheme")) s.Cards[scheme].Pile = SideSchemeDeck.Pile;
        foreach (var sleeper in s.Zones[Zone.EncounterDeck].Where(c => e.Definition(s, c).Id == "04130").ToArray()) Move(s, sleeper, Zone.SetAside);
        e.ShuffleEncounterPile(s, SideSchemeDeck.Pile);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// The Rise of the Red Skull 1B and New World Hydra 2B. Forced Response: after step one of the villain phase,
// reveal the top card of the side-scheme deck and put it into play. Completing New World Hydra loses.
[Card("04128b", "04129b")]
internal sealed class RedSkullMainScheme : CardScript
{
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) => SideSchemeDeck.RevealTop(e, s, id);
}
// New World Hydra 2A. When Revealed: reveal the top card of the side-scheme deck and put it into play.
[Card("04129a")]
internal sealed class NewWorldHydraReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => SideSchemeDeck.RevealTop(e, s, id);
}

// Elite. Guard. Retaliate 1. Toughness. When Revealed: The Sleeper engages the first player (solo: it enters
// play engaged). When Defeated: remove The Sleeper from the game, and The Sleeper Awakened with it.
[Card("04130")]
internal sealed class TheSleeper : CardScript
{
    // When Revealed: The Sleeper engages the first player (M1.4).
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => s.Cards[id].AssignedTo = s.Players[s.FirstPlayer].Id;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyDefeated || ev.TargetId != id) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            if (s.Cards[id].Zone != Zone.Removed) { Move(s, id, Zone.Removed); Emit(s, "Remove", "The Sleeper was removed from the game.", id); }
            foreach (var awakened in s.Zones[Zone.SideSchemes].Where(c => e.Definition(s, c).Id == "04140").ToArray())
            { e.Discard(s, awakened); Move(s, awakened, Zone.Removed); Emit(s, "Remove", "The Sleeper Awakened was removed from the game.", awakened); }
        });
    }
}
// Toughness. Boost: give the villain a tough status card and another boost card.
[Card("04131")]
internal sealed class HydraExoSoldier : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var status = e.EnemyStatus(s, s.Villain.CardId);
        if (status.Tough == 0) { status.Tough = 1; Emit(s, "Status", "Hydra Exo-Soldier: the villain is tough.", id); }
        // Another boost card only while the villain activates, not a villainous minion (FFG ruling, Feb 2026).
        if (GameEngine.IsVillain(s, a.EnemyId)) e.GiveBoostCard(s, a);
    }
}
// Attach to Red Skull. Red Skull's attacks gain piercing and ranged; +1 ATK/+1 SCH printed. Hero Action:
// spend [energy][mental][physical] → discard. Boost: attach to Red Skull (it then counts for this activation).
[Card("04132")]
internal sealed class RedSkullsLuger : RemoveAttachment
{
    protected override string Symbols => "Energy,Mental,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword is Keyword.Piercing or Keyword.Ranged && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    { if (s.Activation is { } a && a.EnemyId == s.Cards[id].AttachedTo) a.Amount += a.Attack ? e.Definition(s, id).Attack : e.Definition(s, id).Scheme; }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        Move(s, id, Zone.Attachments); s.Cards[id].AttachedTo = s.Villain.CardId; InitializeInPlay(e, s, id);
        Emit(s, "Attach", "Red Skull's Luger attached to Red Skull.", id);
    }
}
// Attach to Red Skull. Red Skull gains retaliate 1. Hero Action: spend [energy][mental][physical] → discard.
[Card("04133")]
internal sealed class RedSkullsRightHook : RemoveAttachment
{
    protected override string Symbols => "Energy,Mental,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Attach to Red Skull. Forced Interrupt: when Red Skull activates, give him an additional boost card for each
// side scheme in play; then discard this card (max once per activation). Not for an activation without boost
// cards (as Hysteria).
[Card("04134")]
internal sealed class MasterStrategist : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId != s.Cards[id].AttachedTo || ev.Kind is not (EventKind.AttackInitiated or EventKind.SchemeInitiated)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            if (s.Activation is { SkipBaseBoost: false } a) for (var i = 0; i < SideSchemeDeck.InPlay(s); i++) e.GiveBoostCard(s, a);
            Emit(s, "ForcedInterrupt", $"Master Strategist: {SideSchemeDeck.InPlay(s)} additional boost card(s).", id);
            e.Discard(s, id);
        });
    }
}
// Incite 1 (engine; it applies even if this card does not attach — FFG ruling, June 2026). Attach to a side
// scheme. Forced Interrupt (FFG ruling 15): when the attached side scheme is defeated, deal the first player
// an encounter card. Not when The Sleeper Awakened is removed from the game (FFG ruling, Caleb).
[Card("04135")]
internal sealed class TwistedReality : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => s.Zones[Zone.SideSchemes].ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => GameEngine.AsFirstPlayer(s, id, () => e.DealEncounter(s)));
    }
}
// When Revealed: exhaust a character you control for each side scheme in play (several targets; FFG ruling 9).
// Boost: exhaust a character you control.
[Card("04136")]
internal sealed class BitterRival : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Exhaust(e, s, id, SideSchemeDeck.InPlay(s));
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Exhaust(e, s, id, 1);
    static void Exhaust(GameEngine e, GameState s, string id, int count)
    {
        var ready = SideSchemeDeck.Ready(s);
        if (count <= 0 || ready.Count == 0) return;
        if (ready.Count <= count) { foreach (var c in ready) Operations.Exhaust(s, c); Emit(s, "Exhaust", $"Bitter Rival exhausted {ready.Count} character(s).", id); return; }
        e.PauseMulti(s, id, $"Bitter Rival: exhaust {count} character(s) you control.", ready.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList(), count, count);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.TargetId is { } c && s.Cards[c].Ready) Operations.Exhaust(s, c); }
}
// When Revealed: place 2 threat on each scheme in play. Boost: give Red Skull a tough status card.
[Card("04137")]
internal sealed class SpreadingLies : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new[] { s.MainScheme.CardId }.Concat(s.Zones[Zone.SideSchemes]).Select(scheme => new Effect(EffectKind.AddThreat, id, scheme, 2)).ToArray());
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var status = e.EnemyStatus(s, s.Villain.CardId);
        if (status.Tough == 0) { status.Tough = 1; Emit(s, "Status", "Spreading Lies: Red Skull is tough.", id); }
    }
}
// When Revealed: give Red Skull a tough status card; he schemes (alter-ego) or attacks you (hero).
[Card("04138")]
internal sealed class InfinitePower : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var status = e.EnemyStatus(s, s.Villain.CardId);
        if (status.Tough == 0) { status.Tough = 1; Emit(s, "Status", "Infinite Power: Red Skull is tough.", id); }
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: s.Player.Form == Form.Hero ? "attack" : "scheme"));
    }
}
// Red Skull cannot take damage. Interrupt: when a character thwarts this side scheme, they may use their ATK
// instead of their THW; the character must be able to thwart (FFG rulings: not Hulk's dash THW), and
// consequential damage follows ATK (FFG ruling, Black Cat). The hero chooses in the basic-thwart window; an
// ally chooses as it thwarts.
[Card("04139")]
internal sealed class TheRedHouse : CardScript
{
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) => s.Zones[Zone.Villain].Contains(target);
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && w.Detail == "thwart" && w.TargetId == id && e.Value(s, s.Player.IdentityId, Stat.Attack) != e.Value(s, s.Player.IdentityId, Stat.Thwart);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount += e.Value(s, s.Player.IdentityId, Stat.Attack) - e.Value(s, s.Player.IdentityId, Stat.Thwart);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Use your ATK instead of your THW for this thwart.");
    public override bool AllyThwartMayUseAttack(GameEngine e, GameState s, string id, string ally) => e.Value(s, ally, Stat.Attack) > 0;
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var ally = effect.TargetId!; var d = e.Definition(s, ally);
        if (effect.Detail == "ally-atk")
            e.Prepend(s, new Effect(EffectKind.RemoveThreat, ally, effect.SourceId, e.Value(s, ally, Stat.Attack)), new Effect(EffectKind.Consequence, ally, Amount: e.Value(s, ally, Stat.AttackConsequence)));
        else { e.Prepend(s, new Effect(EffectKind.RemoveThreat, ally, effect.SourceId, e.Value(s, ally, Stat.Thwart))); GameEngine.Script(s, ally).QueueThwartConsequence(e, s, ally, d); }
    }
}
// This scheme cannot leave play while The Sleeper is in play. When Revealed: put The Sleeper into play
// engaged with the first player. (The Sleeper's defeat removes both from the game.)
[Card("04140")]
internal sealed class TheSleeperAwakened : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        GameEngine.AsFirstPlayer(s, id, () => { if (s.Zones[Zone.SetAside].FirstOrDefault(c => e.Definition(s, c).Id == "04130") is { } sleeper) e.PutMinionIntoPlay(s, sleeper); });
    }
    public override bool PersistsAtZeroThreat(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].Any(c => e.Definition(s, c).Id == "04130");
}
// When Defeated: the player who defeated this scheme searches their deck and discard pile for an ally, puts it
// into play and shuffles their deck.
[Card("04141")]
internal sealed class PrisonCamps : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "put") { if (e.CanPutAlly(s, effect.TargetId!)) e.PutAlly(s, effect.TargetId!); Shuffle(s, Zone.PlayerDeck, e.Rng); return; }
        var allies = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c => e.CanPutAlly(s, c)).DistinctBy(c => e.Definition(s, c).Id).ToList();
        if (allies.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); return; }
        e.Pause(s, effect.SourceId, "Prison Camps: choose an ally to put into play.", allies.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: "put") })).ToList());
    }
}
// When Defeated: each player chooses up to 3 cards in their discard pile and shuffles them into their deck.
[Card("04142")]
internal sealed class CensorThePast : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: GameEngine.EachPlayerEffects(s, id, () => [new(EffectKind.Chosen, id, Detail: "choose"), new(EffectKind.Chosen, id, Detail: "shuffle")]));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        switch (effect.Detail)
        {
            case "choose":
                e.PauseMulti(s, effect.SourceId, "Censor the Past: choose up to 3 cards in your discard pile to shuffle into your deck.",
                    s.Zones[Zone.PlayerDiscard].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: "return") })).ToList(), 0, 3);
                break;
            case "return": if (s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!)) Move(s, effect.TargetId!, Zone.PlayerDeck); break;
            case "shuffle": Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Shuffle", "Censor the Past: shuffled the chosen cards into your deck.", effect.SourceId); break;
        }
    }
}
// When Defeated: the player who defeated this scheme discards a non-Elite minion.
[Card("04143")]
internal sealed class HydraReinforcements : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } chosen) { if (s.Zones[Zone.Minions].Contains(chosen)) e.Discard(s, chosen); return; }
        var minions = s.Zones[Zone.Minions].Where(m => !e.HasTrait(s, m, "Elite")).ToList();
        if (minions.Count == 1) e.Discard(s, minions[0]);
        else if (minions.Count > 1) e.Pause(s, effect.SourceId, "Hydra Reinforcements: discard a non-Elite minion.", minions.Select(m => (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, m) })).ToList());
    }
}
// When Revealed: discard the top 5 cards of your deck; place 1 threat here for each different resource
// type (energy, mental, physical, wild) among them.
[Card("04144")]
internal sealed class MassChaos : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        // Each player (M1.4).
        GameEngine.EachPlayer(s, id, () =>
        {
            var types = e.DiscardTopOfDeck(s, 5).SelectMany(c => e.Definition(s, c).Resources.Select(r => r.Symbol)).Distinct().Count();
            s.Cards[id].Counters["threat"] += types;
            Emit(s, "WhenRevealed", $"Mass Chaos: {types} resource type(s) discarded.", id, id, types);
        });
    }
}
