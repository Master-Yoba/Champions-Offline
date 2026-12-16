using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40032")]
internal sealed class StryfeMinion : CardScript
{
    public override bool CounterPlayedEvent(GameEngine e, GameState s, string source, string card)
    {
        if (!e.HasTrait(s, card, "Psionic")) return false;
        Emit(s, "Cancel", "Stryfe canceled " + e.Definition(s, card).Name + ".", source, card);
        e.Prepend(s, new Effect(EffectKind.Damage, source, source, 1, Detail: "damage"));
        return true;
    }
}

[Card("40033")]
internal sealed class BackToTheFuture : CardScript
{
    static bool IsCable(GameState s, PlayerState player) => s.Cards[player.IdentityId].DefinitionId is "40001a" or "40001b";
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => !IsCable(s, s.Player);
    public override bool BlocksOtherSchemesThreatRemoval(GameEngine e, GameState s, string id, string other) => IsCable(s, s.Player);

    static bool Restricted(GameState s, PlayerState player, string target)
    {
        var engaged = s.Zones[Zone.Minions].Contains(target) && IsCable(s, GameEngine.EngagedPlayer(s, target));
        return IsCable(s, player) != engaged;
    }
    public override bool PreventsAttack(GameEngine e, GameState s, string source, string target) => Restricted(s, s.Player, target);
    public override bool BlocksDamageFrom(GameEngine e, GameState s, string id, string source, string target) =>
        (GameEngine.IsVillain(s, target) || s.Zones[Zone.Minions].Contains(target)) &&
        s.Cards.TryGetValue(source, out var c) && PlayerIndex(s, c.ControllerId ?? c.OwnerId) is {} seat && Restricted(s, s.Players[seat], target);
}

[Card("40034")]
internal sealed class StryfeForceField : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        [s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == "40032") ?? s.Villain.CardId];

    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.AttachEncounterCard(s, id, a.EnemyId);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.DamageWouldBeDealt && ev.Amount > 0 && s.Cards[id].AttachedTo == ev.TargetId)
            yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
            {
                if (ev.Amount >= 2) e.Discard(s, id);
                Emit(s, "Prevent", $"Telekinetic Force Field prevented {ev.Amount} damage.", id);
            });
    }
}

[Card("40035", "40036")]
internal sealed class StryfeTreachery : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var amount = 2 + e.VictorySchemes(s);
        e.Prepend(s, s.Cards[id].DefinitionId == "40035"
            ? new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, amount)
            : new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, amount));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "40035") s.Player.Status.Confused = 1;
        else s.Player.Status.Stunned = 1;
    }
}
