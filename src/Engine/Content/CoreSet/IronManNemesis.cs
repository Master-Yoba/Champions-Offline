using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Iron Man's nemesis set: Whiplash (Core Set, set iron_man_nemesis). C3b.
// Whiplash himself has only Retaliate 1, which the core applies.

[Card("01171")]
internal sealed class ImminentOverload : CardScript
{
    // When Revealed: place an additional 1 [per_hero] threat here.
    public override int InitialThreatPerPlayer => 1;
}

[Card("01173")]
internal sealed class ElectricWhipAttack : CardScript
{
    // When Revealed: choose to either deal 1 damage to your hero for each upgrade you control, or choose
    // and discard an upgrade you control. RR Choose (Option): in alter-ego the damage option
    // has no valid hero target, so the player must choose the discard option if able.
    // Boost: if the villain is making an undefended attack, choose and discard an upgrade you control.
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var upgrades = s.Zones[Zone.Upgrades].Count;
        if (upgrades == 0) { Emit(s, "WhenRevealed", "Electric Whip Attack has no effect.", id); return; }
        if (s.Player.Form == Form.AlterEgo) { HandleEffect(e, s, new(EffectKind.Chosen, id, Detail: "discard")); return; }
        // Only permanent upgrades (SP//dr): none can be discarded, so the damage is the option that can resolve.
        List<(string, string, List<Effect>)> options = [("damage", $"Take {upgrades} damage (1 per upgrade)", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, upgrades)])];
        if (s.Zones[Zone.Upgrades].Any(u => e.CanLeavePlay(s, u))) options.Add(("discard", "Discard an upgrade you control", [new(EffectKind.Chosen, id, Detail: "discard")]));
        e.Pause(s, id, "Electric Whip Attack: take damage or discard an upgrade.", options);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.EnemyId == s.Villain.CardId && a.Attack && a.DefenderId is null && s.Zones[Zone.Upgrades].Any(u => e.CanLeavePlay(s, u)))
            e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "discard"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var upgrades = s.Zones[Zone.Upgrades].Where(u => e.CanLeavePlay(s, u)).ToList();
        if (upgrades.Count == 0) return;
        e.Pause(s, effect.SourceId, "Electric Whip Attack: choose an upgrade to discard.",
            upgrades.Select(u => (u, e.TargetName(s, u), new List<Effect> { new(EffectKind.Discard, effect.SourceId, u) })).ToList());
    }
}

[Card("01174")]
internal sealed class ElectromagneticBacklash : CardScript
{
    // When Revealed: each player discards the top 5 cards of their deck. For each printed [energy]
    // resource a player discards this way, that player takes 1 damage.
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        GameEngine.EachPlayer(s, id, () =>
        {
            var energy = e.PrintedResources(s, e.DiscardTopOfDeck(s, 5), "Energy");
            if (energy > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, energy));
        });
    }
}
