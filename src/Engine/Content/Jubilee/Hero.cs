using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Jubilee;

[Card("47001b")]
internal sealed class JubilationLee : CardScript
{
    private static string Limit(GameState s, string id) => DoctorStrange.Mystic.PhaseKey(s, "mall-rat:"+id);
    private static string? Scheme(GameState s) => s.Zones[Zone.PlayerDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == "47003");
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.RoundUses.GetValueOrDefault(Limit(s,id)) == 0 && Scheme(s) != null;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Mall Rat: put Shopping Spree into play.";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit(s,id));
        e.PutSideSchemeIntoPlay(s, Scheme(s)!);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}

[Card("47002")]
internal sealed class WolverineAlly : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && keyword == Keyword.Piercing ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.FormChanged && ev.SourceId == s.Player.IdentityId && s.Player.Form == Form.AlterEgo &&
            s.Zones[Zone.Allies].Contains(id) && e.HealTargets(s).Contains(id))
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Heal,id,id,3,Optional:true)]);
    }
}

[Card("47003")]
internal sealed class ShoppingSpree : CardScript
{
    public override bool AllowsThreatRemovalFrom(GameEngine e, GameState s, string source) =>
        !s.Cards.ContainsKey(source) || e.Definition(s, source).Type is not ("hero" or "ally" or "event" or "upgrade");
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready && e.SchemeTargets(s, id).Contains(id);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust your identity to remove 1 threat.";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId);
        e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, id, 1));
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "search")
        {
            var options = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard])
                .Where(c => e.HasTrait(s, c, "Item") && e.CanPutPermanent(s, c))
                .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "item") })).ToList();
            options.Add(("done", "Finish search", [new(EffectKind.Chosen, id, Detail: "item")]));
            e.Pause(s, id, "Shopping Spree: put an Item into play.", options);
            return;
        }
        if (effect.TargetId is {} item)
        {
            if (effect.Detail == "item" && GameEngine.Script(s, item).RequiresPlayTarget)
            {
                e.Pause(s, id, "Choose an attachment target.", e.PlayTargets(s, item).Select(t =>
                    (t, e.TargetName(s, t), new List<Effect> { effect with { Detail = "attach", Cards = [t] } })).ToList());
                return;
            }
            e.PutPlayerCard(s, item, effect.Cards?.FirstOrDefault());
        }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}
