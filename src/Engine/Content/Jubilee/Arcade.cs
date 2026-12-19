namespace MarvelChampions.Local.Engine.Content.Jubilee;

[Card("47030")]
internal sealed class Arcade : CardScript
{
    internal static bool Trap(CardDefinition card) => card.Type == "side_scheme" && card.Traits.Contains("Trap!", StringComparer.OrdinalIgnoreCase);
    internal static void RevealTrap(GameEngine e, GameState s)
    {
        if (e.DiscardUntil(s, Trap) is {} card) e.Prepend(s, new Effect(EffectKind.RevealCard, card));
    }
    public override bool PreventsDamage(GameEngine e, GameState s, string id, string source) =>
        s.Zones[Zone.SideSchemes].Any(c => Trap(e.Definition(s, c)));
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => RevealTrap(e, s);
}

[Card("47031", "47032", "47033")]
internal sealed class TrapScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (s.Cards[id].DefinitionId)
        {
            case "47031":
                e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
                break;
            case "47032":
                if (s.Player.Status.Stunned == 0) { s.Player.Status.Stunned = 1; break; }
                var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Upgrades]).Where(c => e.CanLeavePlay(s, c)).ToList();
                if (cards.Count == 1) e.Discard(s, cards[0]);
                else if (cards.Count > 1)
                    e.Pause(s, id, "Discard an ally or upgrade.", cards.Select(c =>
                        (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
                break;
            case "47033":
                if (s.Player.Status.Confused == 0) s.Player.Status.Confused = 1;
                else e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
                break;
        }
    }
}

[Card("47034")]
internal sealed class ElaborateTrap : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var effects = s.Zones[Zone.SideSchemes].Where(c => Arcade.Trap(e.Definition(s, c)) && GameEngine.Script(s, c) is TrapScheme)
            .Select(c => new Effect(EffectKind.Chosen, c)).ToArray();
        if (effects.Length == 0) Arcade.RevealTrap(e, s);
        else e.Prepend(s, effects);
    }
}
