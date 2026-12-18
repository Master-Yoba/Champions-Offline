using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.StarLord;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Gamora;

// The Gamora pack's aspect and basic cards (MC18). Uppercut, Combat Training and Enhanced Reflexes are reprints sharing
// their originals' scripts.

// Forced Response: after Angela enters play under your control, search the top 10 cards of the encounter deck for a minion
// and put it into play engaged with you. Shuffle the encounter deck. If a minion was not put into play this way, discard
// Angela.
[Card("18011", "25015")]
internal sealed class Angela : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "search")
        {
            var minions = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Take(10).Where(c => e.Definition(s, c).Type == "minion").ToList();
            if (minions.Count == 0) { Shuffle(s, Zone.EncounterDeck, e.Rng); Emit(s, "Search", "Angela found no minion and is discarded.", id); if (s.Zones[Zone.Allies].Contains(id)) e.Discard(s, id); return; }
            if (minions.Count == 1) { Engage(e, s, id, minions[0]); return; }
            e.Pause(s, id, "Angela: choose a minion to put into play engaged with you.", Zehoberei.Choices(e, s, minions, id, "minion"));
        }
        else if (effect.Detail == "minion" && effect.TargetId is { } minion) Engage(e, s, id, minion);
    }
    static void Engage(GameEngine e, GameState s, string id, string minion)
    {
        if (s.Zones[Zone.EncounterDeck].Contains(minion)) e.PutMinionIntoPlay(s, minion);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Hero Action (attack): deal 3 damage to an enemy. If this is the first card you have played this round, return this card
// to your hand.
[Card("18012","45046")]
internal sealed class Clobber() : AttackEvent(3)
{
    public override Zone EventDestination(GameEngine e, GameState s, string id) => GameEngine.CardsPlayedThisRound(s) == 1 ? Zone.Hand : Zone.PlayerDiscard;
}
// Action: search the top 4 cards of your deck (top 7 instead if you are in alter-ego form) for an attack event and add it
// to your hand. Shuffle your deck.
[Card("18013")]
internal sealed class PlanOfAttack : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        Zehoberei.SearchDeck(e, s, id, s.Zones[Zone.PlayerDeck].Take(s.Player.Form == Form.AlterEgo ? 7 : 4).ToList(),
            c => e.Definition(s, c).Type == "event" && e.HasTrait(s, c, "Attack"), "Plan of Attack: choose an attack event.");
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "found") Zehoberei.Found(e, s, effect); }
}
// Hero Action (attack): deal 2 damage to the villain. Hero Interrupt (attack): when a minion initiates an attack, deal 2
// damage to that minion.
[Card("18015")]
internal sealed class FirstHit : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true).Contains(s.Villain.CardId) || s.Player.Status.Stunned > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Sting.Stunned(s, id) && e.EnemyTargets(s, true).Contains(s.Villain.CardId)) s.Queue.Add(new(EffectKind.Damage, id, s.Villain.CardId, 2, Detail: "attack"));
    }
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && s.Zones[Zone.Minions].Contains(w.SourceId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (!Sting.Stunned(s, id) && s.Zones[Zone.Minions].Contains(w.SourceId)) e.Prepend(s, new Effect(EffectKind.Damage, id, w.SourceId, 2, Detail: "attack"));
        return false;
    }
}
// Hero Action (thwart): remove 3 threat from the main scheme. If this is the first card you have played this round,
// return this card to your hand.
[Card("18016")]
internal sealed class Impede : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Contains(s.MainScheme.CardId) || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Sting.Confused(s, id) && e.SchemeTargets(s, id).Contains(s.MainScheme.CardId)) s.Queue.Add(new(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 3));
    }
    public override Zone EventDestination(GameEngine e, GameState s, string id) => GameEngine.CardsPlayedThisRound(s) == 1 ? Zone.Hand : Zone.PlayerDiscard;
}
// Restricted. Hero Interrupt: when your hero makes a basic attack against a unique enemy, exhaust Godslayer → your hero gets
// +2 ATK for that attack.
[Card("18018")]
internal sealed class Godslayer : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && w.Detail == "attack" && s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && e.Definition(s, w.TargetId).Unique;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Exhaust(s, id); w.Amount += 2; return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Godslayer: +2 ATK for this attack.");
}
// Play only if your identity has the Guardian trait. Drax cannot attack minions.
[Card("18019")]
internal sealed class DraxAlly : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardians.Guardian(e, s, s.Player.IdentityId);
    public override bool CanAttackTarget(GameEngine e, GameState s, string id, string target) => !s.Zones[Zone.Minions].Contains(target);
}
// Hero Action (attack/thwart): deal 2 damage to an enemy. Remove 2 threat from a scheme. Stunned or confused cancels all of
// it, removing each of those status cards (RR Labeled Ability; FFG ruling July 2023).
[Card("18020","37020","37019","38020")]
internal sealed class HitAndRun : CardScript
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.CancelLabelled(s, id)) return;
        e.QueueTarget(s, id, EffectKind.Damage, s.Cards[id].DefinitionId is "37019" or "38020"?4:2, "attack");
        e.QueueTarget(s, id, EffectKind.RemoveThreat, s.Cards[id].DefinitionId is "37019" or "38020"?4:2, "scheme");
    }
}
// Hero Action (attack): deal 2 damage to the villain (5 instead if there is no threat on the main scheme).
[Card("18029")]
internal sealed class PivotalMoment : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true).Contains(s.Villain.CardId) || s.Player.Status.Stunned > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Sting.Stunned(s, id) && e.EnemyTargets(s, true).Contains(s.Villain.CardId)) s.Queue.Add(new(EffectKind.Damage, id, s.Villain.CardId, s.MainScheme.Threat == 0 ? 5 : 2, Detail: "attack"));
    }
}
// Attach to a Guardian ally. Max 1 per ally. Attached ally gets +1 THW and +1 hit point.
[Card("18030")]
internal sealed class CommsImplant : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Where(a => Guardians.Guardian(e, s, a) && !s.Zones[Zone.Upgrades].Any(u => s.Cards[u].AttachedTo == a && s.Cards[u].DefinitionId == s.Cards[id].DefinitionId)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        s.Cards[source].AttachedTo == target && stat is Stat.Thwart or Stat.HitPoints ? 1 : 0;
}
// Response (thwart): after your hero defends against an enemy attack, remove threat from a scheme equal to your hero's THW.
[Card("18031")]
internal sealed class TrueGrit : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && s.Player.Form == Form.Hero && (e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (!Sting.Confused(s, id)) e.Prepend(s, new Effect(EffectKind.Target, id, Amount: e.Value(s, s.Player.IdentityId, Stat.Thwart), Detail: "scheme"));
        return false;
    }
}
