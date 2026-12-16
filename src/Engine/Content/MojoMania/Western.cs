using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

[Card("39066")]
internal sealed class WildWildMojo : Show
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Overkill && s.Cards[target].Zone is Zone.Minions or Zone.Villain ? 1 : 0;
    public override int FriendlyDamageIncrease(GameEngine e, GameState s, string id, string target) => 1;
    public override int EnemyDamageIncrease(GameEngine e, GameState s, string id, string target) => 1;
}

[Card("39067")]
internal sealed class DeadOrAlive : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var minions = s.Zones[Zone.Minions];
        var max = minions.Select(m => e.Definition(s, m).Health).DefaultIfEmpty().Max();
        return minions.Where(m => e.Definition(s, m).Health == max).ToList();
    }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Cards[source].AttachedTo == target ? 3 * GameEngine.PlayerCount(s) : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedInterrupt, Effects: GameEngine.EachPlayerEffects(s, id,
                () => [new(EffectKind.Chosen, id)]));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (x.TargetId is {} card) { Move(s, card, Zone.Hand); return; }
        var options = s.Zones[Zone.PlayerDiscard].Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { x with { TargetId = c } })).ToList();
        if (options.Count > 0) e.Pause(s, x.SourceId, "Return a discarded card to hand.", options);
    }
}

[Card("39069")]
internal sealed class Gunslinger : CardScript
{
    public override int WindowAbilityCost => 2;
    public override string WindowAbilityRequiredSymbol => "Energy";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.MinionEngaging && w.SourceId == id && s.Player.Form == Form.Hero &&
        e.ResourceAbilities(s, id).Count(a => a.Symbol is "Energy" or "Wild") +
        s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c)).Sum(c =>
            e.HandResources(s, c).Where(r => r.Symbol is "Energy" or "Wild").Sum(r => r.Amount)) >= 2;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Prepend(s, new Effect(EffectKind.Damage, id, id, e.Value(s, s.Player.IdentityId, Stat.Attack)));
        return false;
    }
}

[Card("39068","39070")]
internal sealed class WesternCards : CardScript
{
    static int Symbols(GameEngine e, GameState s, IEnumerable<string> cards) =>
        cards.SelectMany(c => e.Definition(s, c).Resources).Select(r => r.Symbol).Distinct().Count();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "shark")]);
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: 5), new Effect(EffectKind.Chosen, id, Detail: "hand"));

    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        var id = x.SourceId;
        switch (x.Detail)
        {
            case "shark":
                var damage = Symbols(e, s, e.DiscardTopOfDeck(s, 3));
                if (damage > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: damage));
                return;
            case "hand":
                var choices = s.Zones[Zone.Hand].Where(c => e.Discardable(s, c)).Select(c =>
                    (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard") })).ToList();
                var n = Math.Min(5, choices.Count);
                if (n > 0) e.PauseMulti(s, id, "Discard five cards.", choices, n, n);
                return;
            case "discard":
                foreach (var r in e.Definition(s, x.TargetId!).Resources) s.Cards[id].Counters["printed:" + r.Symbol] = 1;
                Move(s, x.TargetId!, Zone.PlayerDiscard);
                return;
            case "lose": e.Discard(s, x.TargetId!); return;
        }
        var counters = s.Cards[id].Counters;
        var symbols = counters.Keys.Where(k => k.StartsWith("printed:", StringComparison.Ordinal)).ToList();
        foreach (var key in symbols) counters.Remove(key);
        if (symbols.Count == 0) return;
        var options = s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(c =>
            e.Definition(s, c).Type is "upgrade" or "support" && !e.HasKeyword(s, c, Keyword.Permanent))
            .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "lose") })).ToList();
        var count = Math.Min(options.Count, symbols.Count);
        if (count > 0) e.PauseMulti(s, id, "Discard upgrades or supports.", options, count, count);
    }
}
