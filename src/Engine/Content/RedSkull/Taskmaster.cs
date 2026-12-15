using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.RedSkull;

// Scenario #3 of The Rise of Red Skull (docs/rules/rise-of-red-skull-rules.md). The four Captive
// allies start set aside (content/scenarios.json setAside); Captured by Hydra holds one facedown and
// the player who defeats it takes that ally into hand as its owner (RR Ownership and Control:
// a scenario-specific player card with a player card back).
internal static class Captives
{
    public const string Trait = "Captive";
    public static List<string> SetAside(GameEngine e, GameState s) =>
        s.Zones[Zone.SetAside].Where(c => e.Definition(s, c).Type == "ally" && e.Definition(s, c).Traits.Contains(Trait)).ToList();
}

// Every stage. Forced Response: after a player changes to hero form, they discard the top card of the
// encounter deck and take damage equal to the number of boost icons on that card.
internal class TaskmasterVillain : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.FormChanged || ev.Amount != 0 || ev.SourceId != s.Player.IdentityId || s.Player.Form != Form.Hero) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.CountBoostIconsThen(s, id, e.DiscardEncounterCards(s, 1), "taskmaster"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "taskmaster") return;
        var icons = e.CountedIcons(s, effect.Cards);
        Emit(s, "ForcedResponse", $"Taskmaster: {icons} boost icons discarded.", effect.SourceId);
        if (icons > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, effect.SourceId, s.Player.IdentityId, icons));
    }
}
[Card("04093")] internal sealed class TaskmasterI : TaskmasterVillain;
// II and III, When Revealed: deal each player an encounter card.
[Card("04094", "04095")]
internal sealed class TaskmasterDealing : TaskmasterVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        var acting = s.CurrentPlayer;
        foreach (var player in s.Players.Where(p => !p.Eliminated)) { s.CurrentPlayer = s.Players.IndexOf(player); e.DealEncounter(s); }
        s.CurrentPlayer = acting;
    }
}

// Hunting Down Heroes 1A. Setup: set each Captive ally aside (game setup does, from the scenario's
// setAside list); search the encounter deck for Hydra Patrol and put it into play; shuffle.
[Card("04096a")]
internal sealed class HuntingDownHeroesSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].Pile == null && e.Definition(s, c).Id == "04154") is { } patrol) e.PutSideSchemeIntoPlay(s, patrol);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Hunting Down Heroes 1B. Forced Response: after resolving step one of the villain phase, each player in
// hero form chooses to place 1 threat here or take 1 damage. A tough player may choose the damage, which
// tough prevents (as FFG ruling 149 for Hydra Bomber). Completing this stage loses the game.
[Card("04096b")]
internal sealed class HuntingDownHeroes : CardScript
{
    public override bool UsesVillainPhaseStepOne => true;
    // Each player in hero form chooses (M1.4).
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) => e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => s.Player.Form == Form.Hero ? [new Effect(EffectKind.Chosen, id, Detail: "choose")] : [])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (s.Player.Form != Form.Hero) return;
        e.Pause(s, id, "Hunting Down Heroes: place 1 threat here or take 1 damage.",
            [("threat", "Place 1 threat on Hunting Down Heroes", [new(EffectKind.AddThreat, id, id, 1)]),
             ("damage", "Take 1 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)])]);
    }
}

// Captive allies. Response: after you play this ally from your hand, spend a resource of the printed
// type (any source; FFG ruling on Moon Knight's wild) → its effect.
internal abstract class CaptiveAlly : CardScript
{
    protected abstract string Symbol { get; }
    protected abstract bool Possible(GameEngine e, GameState s);
    protected abstract Effect Effect(string id);
    public override int WindowAbilityCost => 1;
    public override string WindowAbilityRequiredSymbol => Symbol;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyPlayed && w.SourceId == id && e.CanPaySymbol(s, Symbol, id) && Possible(e, s);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Prepend(s, Effect(id)); return false; }
}
[Card("04097")]
internal sealed class MoonKnightCaptive : CaptiveAlly
{
    protected override string Symbol => "Wild";
    protected override bool Possible(GameEngine e, GameState s) => true;
    protected override Effect Effect(string id) => new(EffectKind.Draw, id, Amount: 2);
    public override CardPresentation Presentation => new(OfferDescription: "Spend a wild resource to draw 2 cards.");
}
[Card("04098")]
internal sealed class ShangChiCaptive : CaptiveAlly
{
    protected override string Symbol => "Energy";
    protected override bool Possible(GameEngine e, GameState s) => e.EnemyTargets(s).Any(t => e.EnemyStatus(s, t).Stunned == 0);
    protected override Effect Effect(string id) => new(EffectKind.Target, id, Amount: 1, Detail: "stun");
    public override CardPresentation Presentation => new(OfferDescription: "Spend an energy resource to stun an enemy.");
}
[Card("04099")]
internal sealed class WhiteTigerCaptive : CaptiveAlly
{
    protected override string Symbol => "Mental";
    protected override bool Possible(GameEngine e, GameState s) => e.SchemeTargets(s, s.Player.IdentityId).Count > 0;
    protected override Effect Effect(string id) => new(EffectKind.Target, id, Amount: 3, Detail: "scheme");
    public override CardPresentation Presentation => new(OfferDescription: "Spend a mental resource to remove 3 threat from a scheme.");
}
[Card("04100")]
internal sealed class ElektraCaptive : CaptiveAlly
{
    protected override string Symbol => "Physical";
    protected override bool Possible(GameEngine e, GameState s) => e.EnemyTargets(s).Count > 0;
    protected override Effect Effect(string id) => new(EffectKind.Target, id, Amount: 3, Detail: "damage");
    public override CardPresentation Presentation => new(OfferDescription: "Spend a physical resource to deal 3 damage to an enemy.");
}

// Hydra Hunter's attacks gain piercing and ranged. Boost: hero form, take 1 damage; otherwise place 1
// threat on the main scheme.
[Card("04101")]
internal sealed class HydraHunter : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && keyword is Keyword.Piercing or Keyword.Ranged ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, s.Player.Form == Form.Hero ? new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1) : new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
}

// Attach to Taskmaster. Hero Action: exhaust your hero and spend [mental][physical] → discard this card.
internal abstract class TaskmasterGear : CardScript
{
    static readonly List<string> Cost = ["Mental", "Physical"];
    static bool Usable(GameState s) => s.Player.Form == Form.Hero && s.Cards[s.Player.IdentityId].Ready;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => Usable(s) && e.CanPaySymbols(s, Cost);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string? AbilityRequiredSymbol => "Mental,Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => Usable(s) && s.Zones[Zone.Attachments].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) { Exhaust(s, s.Player.IdentityId); e.Discard(s, id); }
}
// Taskmaster's attacks gain piercing (+1 ATK printed).
[Card("04102")]
internal sealed class TaskmastersSword : TaskmasterGear
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Piercing && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Taskmaster gains retaliate 1.
[Card("04103")]
internal sealed class TaskmastersShield : TaskmasterGear
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Attach to Taskmaster. Forced Interrupt: when a player attacks Taskmaster, prevent all damage that
// would be dealt to him and deal an equal amount to that player's identity; then discard this card
// (max once per attack). It resolves as the attack's damage would be dealt, before tough status cards:
// the attack initiated it, not the damage. One copy answers an attack; a second stays for the next.
[Card("04104")]
internal sealed class PhotographicReflexes : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || !ev.Attack || ev.Amount <= 0 || ev.TargetId != s.Cards[id].AttachedTo) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, BeforeStatusCards: true, Resolve: () =>
        {
            Emit(s, "ForcedInterrupt", $"Photographic Reflexes prevents {ev.Amount} damage and deals it to your identity.", id, ev.TargetId, ev.Amount);
            e.Discard(s, id);
            e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, ev.Amount));
        });
    }
}

// When Revealed (Alter-Ego): discard the top 5 cards of your deck; if a Thwart card was discarded,
// Taskmaster schemes. (Hero): the same with an Attack card, and Taskmaster attacks you.
[Card("04105")]
internal sealed class Mimicry : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hero = s.Player.Form == Form.Hero; var trait = hero ? "Attack" : "Thwart";
        var discarded = e.DiscardTopOfDeck(s, 5);
        if (discarded.Any(c => e.Definition(s, c).Traits.Contains(trait)))
            e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: hero ? "attack" : "scheme"));
        else Emit(s, "WhenRevealed", $"Mimicry: no {trait} card discarded.", id);
    }
}
// Incite 1 (engine). When Revealed: each player in hero form takes 1 damage and discards 1 card at random.
[Card("04106")]
internal sealed class HuntedByHydra : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        GameEngine.EachPlayer(s, id, () => { if (s.Player.Form == Form.Hero) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1), new Effect(EffectKind.RandomDiscard, id)); });
    }
}
// When Revealed: place 1 random set-aside Captive ally facedown beneath this scheme. When this scheme is
// defeated, the player who defeated it takes that ally into their hand and removes this scheme from the game.
[Card("04107")]
internal sealed class CapturedByHydra : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var captives = Captives.SetAside(e, s);
        if (captives.Count == 0) { Emit(s, "WhenRevealed", "Captured by Hydra: no Captive ally is set aside.", id); return; }
        var ally = captives[e.Rng.Next(s.Random, captives.Count)];
        Move(s, ally, Zone.Captured); s.Cards[ally].AttachedTo = id;
        Emit(s, "Captive", "Captured by Hydra holds a Captive ally facedown.", id);
    }
    public override bool DefeatedRemovesFromGame(GameEngine e, GameState s, string id)
    {
        foreach (var ally in s.Zones[Zone.Captured].Where(c => s.Cards[c].AttachedTo == id).ToArray())
        {
            // Campaign log: the event names each rescued ally (G2 reads it at victory).
            s.Cards[ally] = s.Cards[ally] with { OwnerId = s.Player.Id };
            Move(s, ally, Zone.Hand); s.Cards[ally].AttachedTo = null;
            Emit(s, "Rescue", $"Rescued {e.Definition(s, ally).Name}: taken into your hand.", ally);
        }
        return true;
    }
}
// Forced Response: after a minion enters play, give it a tough status card.
[Card("04108")]
internal sealed class TaskmastersTrainingCamp : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId is { } minion && s.Zones[Zone.Minions].Contains(minion))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (!s.Zones[Zone.Minions].Contains(minion) || !e.GiveTough(s, minion)) return;
                Emit(s, "Status", e.Definition(s, minion).Name + " is tough (Taskmaster's Training Camp).", minion);
            });
    }
}
