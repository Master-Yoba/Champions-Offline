using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56054")]
internal sealed class ComplicatedLineage : CoreSet.ObligationCard
{
    protected override string ConsequenceLabel => "Discard all your Shapeshift upgrades.";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        foreach (var shape in s.Zones[Zone.Upgrades].Where(c => Controls(s, c) && e.HasTrait(s, c, "Shapeshift")).ToArray())
            e.Discard(s, shape);
    }
}

[Card("56058")]
internal sealed class ComingWithMe : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var cards = e.DiscardTopOfDeck(s, 3);
        var icons = cards.SelectMany(c => e.Definition(s, c).Resources).Select(r => r.Symbol).Distinct().Count();
        if (icons > 0)
            e.Prepend(s, s.Player.Form == Form.Hero
                ? new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, icons)
                : new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, icons));
    }
}

[Card("56055")]
internal sealed class SuperSkrull : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == id && !ev.AtAlly)
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id)]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (e.DiscardTopOfDeck(s, 1).FirstOrDefault() is not {} card) return;
        var symbols = e.Definition(s, card).Resources.Select(r => r.Symbol).ToHashSet();
        if (symbols.Contains("Energy") && s.Activation is {} attack) attack.Amount += 2;
        if (symbols.Contains("Physical")) e.GiveTough(s, id);
        var hand = symbols.Contains("Mental") ? s.Zones[Zone.Hand].Where(c => e.Discardable(s, c)).ToList() : [];
        var upgrades = symbols.Contains("Wild") ? s.Zones[Zone.Upgrades].Where(c => Controls(s, c) && e.CanLeavePlay(s, c)).ToList() : [];
        if (hand.Count == 0 && upgrades.Count == 0) return;
        var options = new List<(string, string, List<Effect>)>();
        foreach (var h in hand.DefaultIfEmpty())
        foreach (var u in upgrades.DefaultIfEmpty())
        {
            var picks = new[] { h, u }.OfType<string>().ToList();
            options.Add((string.Join("+", picks), string.Join(" and ", picks.Select(c => e.TargetName(s, c))),
                picks.Select(c => new Effect(c == h ? EffectKind.DiscardFromHand : EffectKind.Discard, id, c)).ToList()));
        }
        e.Pause(s, id, "Super Skrull: choose what to discard.", options);
    }
}

[Card("56056")]
internal sealed class SkrullBusiness : CardScript
{
    public override bool RespondsFromDiscard => true;
    public override bool DiscardCapturedOnLeave => true;

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.DeckDiscard && ev.SourceId is {} card && s.Zones[Zone.PlayerDiscard].Contains(card))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                Move(s, card, Zone.Captured);
                s.Cards[card].AttachedTo = id;
                Emit(s, "Capture", "A discarded card was placed facedown under Skrull Business.", id);
            });
    }
}

[Card("56057")]
internal sealed class FantasticPowers : CardScript
{
    public override bool RevealsOwnHost => true;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Cards[source].AttachedTo == target ? 3 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? 1 : 0;

    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var host = new[] { Zone.Minions, Zone.SetAside, Zone.EncounterDiscard, Zone.EncounterDeck }
            .SelectMany(z => s.Zones[z]).FirstOrDefault(c => s.Cards[c].DefinitionId == "56055");
        if (host == null) return;
        e.Prepend(s, new Effect(EffectKind.Chosen, id, host));
        if (s.Cards[host].Zone == Zone.Minions) return;
        var deck = s.Cards[host].Zone == Zone.EncounterDeck;
        e.PutMinionIntoPlay(s, host);
        if (deck) e.ShufflePile(s, s.Villain.Pile);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var host = effect.TargetId!;
        if (!s.Zones[Zone.Minions].Contains(host)) return;
        e.AttachEncounterCard(s, effect.SourceId, host);
        if (s.Player.Form == Form.Hero) e.Prepend(s, new Effect(EffectKind.Activate, host, effect.SourceId, Detail: "attack"));
    }
}
