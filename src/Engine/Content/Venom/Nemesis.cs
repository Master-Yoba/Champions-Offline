using MarvelChampions.Local.Engine.Content.CoreSet;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Venom;

// Venom's obligation and nemesis set (MC20). Enraged Symbiote's guard and patrol are keywords; each of its 4 copies is his
// nemesis minion (Shadow of the Past puts every set-aside copy into play: rulesheet FAQ).
internal static class Klyntar
{
    public const string EnragedSymbiote = "20025";
}
// Obligation. You may flip to alter-ego form. Choose: exhaust Flash Thompson and take 2 damage → discard this obligation;
// or put 1 set-aside Enraged Symbiote into play engaged with the first player (if you cannot, this card gains surge: the
// option stays available, FFG rulings 183-184), then discard this.
[Card("20023")]
internal sealed class StruggleForControl : ObligationCard
{
    protected override string RemoveLabel(GameEngine e, GameState s, string id) => "Exhaust Flash Thompson and take 2 damage";
    protected override void Remove(GameEngine e, GameState s, string id)
    {
        Exhaust(s, s.Player.IdentityId);
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
    }
    protected override string ConsequenceLabel => "Put a set-aside Enraged Symbiote into play";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == Klyntar.EnragedSymbiote) is not { } symbiote) { e.Surge(s, id); return; }
        AsPlayer(s, s.FirstPlayer, () => e.PutMinionIntoPlay(s, symbiote));
    }
}
// Threat cannot be removed from this scheme while a Symbiote enemy is in play.
[Card("20024")]
internal sealed class KlyntarFrenzy : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => e.EnemyTargets(s).Any(t => e.HasTrait(s, t, "Symbiote"));
}
// Guard. Patrol. Boost [star]: put Enraged Symbiote into play engaged with you.
[Card(Klyntar.EnragedSymbiote)]
internal sealed class EnragedSymbiote : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
}
