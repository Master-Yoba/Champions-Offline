using MarvelChampions.Local.Engine.Content.CoreSet;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WarMachine;

// War Machine's obligation and nemesis set (MC23).

// Equipment Malfunction (obligation). You may flip to your alter-ego form. Choose: exhaust James Rhodes → remove Equipment
// Malfunction from the game; or remove all ammo counters from your identity. If 2 or fewer ammo counters were removed this
// way, this card gains surge. Discard this obligation.
[Card("23028")]
internal sealed class EquipmentMalfunction : ObligationCard
{
    protected override string ConsequenceLabel => "Remove all ammo counters (surge if 2 or fewer)";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        var removed = Ammo.Count(s);
        if (removed > 0) Ammo.Remove(s, removed, id);
        if (removed <= 2) e.Surge(s, id);
    }
}
// Living Laser. Quickstrike. [star] Living Laser's attacks gain piercing.
[Card("23029")]
internal sealed class LivingLaser : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && source == target ? 1 : 0;
}
// Deadly Light Show. Hinder 1 per hero. When Defeated: deal 1 damage to each identity.
[Card("23030")]
internal sealed class DeadlyLightShow : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)]));
    }
}
// Laser Strike. When Revealed: discard an upgrade you control. If you cannot, this card gains surge. [star] Boost: if this
// resolves during an undefended attack, discard an upgrade you control.
[Card("23031")]
internal sealed class LaserStrike : CardScript
{
    static List<string> Upgrades(GameEngine e, GameState s) => s.Zones[Zone.Upgrades].Where(u => Controls(s, u) && e.CanLeavePlay(s, u)).ToList();
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Upgrades(e, s).Count == 0) { e.Surge(s, id); return; }
        Choose(e, s, id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.Attack && a.DefenderId is null && Upgrades(e, s).Count > 0) Choose(e, s, id);
    }
    static void Choose(GameEngine e, GameState s, string id) =>
        e.Pause(s, id, "Laser Strike: discard an upgrade you control.", Upgrades(e, s).Select(u => (u, e.Definition(s, u).Name, new List<Effect> { new(EffectKind.Discard, id, u) })).ToList());
}
