using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56092", "56093", "56094", "56095")]
internal sealed class CaptainMarvelSetup : CivilWarLeader
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (FinalStage(e, s, id)) return;
        var channel = s.Zones[Zone.EncounterDeck].Single(c => s.Cards[c].DefinitionId == "56098");
        e.AttachEncounterCard(s, channel, id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && ev.Amount > 0 &&
            ev.TargetId is {} target && (s.Zones[Zone.PlayerDiscard].Contains(target) || target == s.Player.IdentityId && s.Player.Health <= 0))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => EnergyChannel.Add(s, 1));
    }
}

[Card("56098")]
internal sealed class EnergyChannel : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackResolved || s.Cards[id].AttachedTo != ev.TargetId) yield break;
        // A hero attack may have an event as its source. Preserve the character through
        // the response so an ally leaving play cannot redirect the attack to its owner.
        var attacker = ev.ByIdentity ? s.Player.IdentityId : ev.SourceId;
        yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, attacker)]);
    }

    internal static int Add(GameState s, int amount)
    {
        var id = s.Zones[Zone.Attachments].FirstOrDefault(c => s.Cards[c].DefinitionId == "56098");
        if (id == null) return 0;
        var counters = s.Cards[id].Counters;
        Emit(s, "Counter", "Energy Channel gains energy.", id, s.Villain.CardId, amount);
        return counters["energy"] = counters.GetValueOrDefault("energy") + amount;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var channel = s.Cards[effect.SourceId];
        if (channel.Zone != Zone.Attachments || channel.AttachedTo is not {} leader) return;
        if (Add(s, 1) < 4) return;
        // RRG 1.8 erratum. Removal is an effect even if the attack cannot resolve.
        channel.Counters.Remove("energy");
        if (effect.TargetId is {} target && (target == s.Player.IdentityId || s.Zones[Zone.Allies].Contains(target)))
            e.Prepend(s, new Effect(EffectKind.Activate, leader, channel.Id, Detail: "attack-overkill", Cards: [target]));
    }
}
