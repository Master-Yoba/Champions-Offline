namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Bomb Scare modular set (Core Set, set bomb_scare).

[Card(Code)]
internal sealed class BombScare : CardScript
{
    public const string Code = "01109";
    public override int InitialThreatPerPlayer => 1;
}

[Card("01110")]
internal sealed class HydraBomber : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) =>
        e.Pause(s, id, "Hydra Bomber: choose damage or threat.", [("damage", "Take 2 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2)]), ("threat", "Place 1 threat on the main scheme", [new(EffectKind.AddThreat, id, s.MainScheme.CardId, 1)])]);
}

[Card("01111")]
internal sealed class Explosion : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var bomb = s.Zones[Zone.SideSchemes].FirstOrDefault(x => s.Cards[x].DefinitionId == BombScare.Code);
        if (bomb is null) e.Surge(s, id); else e.AssignDamage(s, id, s.Cards[bomb].Counters.GetValueOrDefault("threat"));
    }
}

[Card("01112")]
internal sealed class FalseAlarm : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Confused > 0) e.Surge(s, id); else s.Player.Status.Confused = 1;
    }
}
