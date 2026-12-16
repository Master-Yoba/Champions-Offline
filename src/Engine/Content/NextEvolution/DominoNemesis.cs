using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40065")]
internal sealed class MemoriesOfArmageddon : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.AttachEncounterCard(s, id, s.Player.IdentityId);
    public override bool BlanksAttachedIdentity => true;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].AttachedTo == s.Player.IdentityId && s.Player.Form == Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId);
        e.Discard(s, id);
    }
}

[Card("40066")]
internal sealed class Topaz : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        var pool = GameEngine.EncounterPile(s, Zone.EncounterDeck, s.Villain.Pile)
            .Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside]);
        if (pool.FirstOrDefault(c => s.Cards[c].DefinitionId == "40069") is {} feedback)
            e.AttachEncounterCard(s, feedback, s.Player.IdentityId);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}

[Card("40067")]
internal sealed class NotMyLuckyDay : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.AreaPlayers(s).SelectMany(p =>
            GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(p), new Effect(EffectKind.Chosen, id)))]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        e.Pause(s, id, "Not My Lucky Day: choose one.", [
            ("damage", "Take 1 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)]),
            ("threat", "Place 2 threat here", [new(EffectKind.AddThreat, id, id, 2)])]);
    }
}

[Card("40068")]
internal sealed class Prototype : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.HitPoints ? s.Cards[source].Counters.GetValueOrDefault("luck") : 0;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) =>
        s.Cards[id].Counters["luck"] = s.Player.MaxHealth - s.Player.Health;
}

[Card("40069")]
internal sealed class SuperpowerFeedback : CardScript
{
    static bool Signature(GameEngine e, GameState s, string card) =>
        e.Definition(s, card).SetCode == e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode;
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [s.Player.IdentityId];
    public override void AfterPlayerAbility(GameEngine e, GameState s, string id, string source)
    {
        if (s.Cards[id].AttachedTo == s.Player.IdentityId && (source == s.Player.IdentityId || Signature(e, s, source)))
            s.Queue.Add(new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].AttachedTo == s.Player.IdentityId && s.Zones[Zone.Hand].Any(c => Signature(e, s, c));
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Superpower Feedback: discard an identity-specific card.",
            Luck.Choices(e, s, id, s.Zones[Zone.Hand].Where(c => Signature(e, s, c)), "discard"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s, effect.TargetId!, Zone.PlayerDiscard);
        e.Discard(s, effect.SourceId);
    }
}
