using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// The Menagerie Medley modular set (the museum scenarios' recommended set).

// When Revealed: you are confused. If you are already confused, take 1 damage. Boost: put Psionic Ghost into play engaged
// with you.
[Card("16135")]
internal sealed class PsionicGhost : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (s.Player.Status.Confused > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
        else { s.Player.Status.Confused = 1; Emit(s, "Status", "Psionic Ghost: you are confused.", id); }
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
}
// Guard. Patrol. (Keywords the engine applies.)
[Card("16136")] internal sealed class ServantBot : CardScript;
// Quickstrike. Starshark's attacks deal indirect damage. Boost: deal 1 damage to each character you control.
[Card("16137")]
internal sealed class Starshark : CardScript
{
    public override bool AttackDealsIndirect(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].Contains(id);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, [.. s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1))]);
}
