namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

[Card("32026")]
internal sealed class Juggernaut : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.Attack) a.Overkill = a.Piercing = true;
    }
}

[Card("32027")]
internal sealed class RampagingJuggernaut : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var count = GameEngine.FriendlyCharacters(s).Sum(c => e.DiscardTough(s, c, int.MaxValue));
        if (count > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, count * 2));
    }
}

[Card("32028")]
internal sealed class Unstoppable : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        e.EnemyTargets(s).Where(c => !s.Zones[Zone.Attachments].Any(a =>
            s.Cards[a].AttachedTo == c && s.Cards[a].DefinitionId == "32028"))
            .GroupBy(c => e.Definition(s, c).Attack).OrderByDescending(g => g.Key).FirstOrDefault()?.ToList() ?? [];

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId != s.Cards[id].AttachedTo) yield break;
        if (ev.Kind == EventKind.AttackInitiated)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
            {
                if (s.Activation is {} a) a.Overkill = a.Piercing = true;
            });
        if (ev.Kind == EventKind.EnemyAttacked)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]);
    }
}

[Card("32029")]
internal sealed class Slammed : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Stunned == 0) s.Player.Status.Stunned = 1;
        else e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
    }
}
