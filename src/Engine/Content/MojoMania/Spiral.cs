using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

[Card("39012a","39012b","39013a","39013b","39014a","39014b")]
internal sealed class Spiral : CardScript
{
    internal static bool Escaped(GameState s) => s.Cards[s.Villain.CardId].DefinitionId.EndsWith('a');
    public override bool SchemesInsteadOfAttacking(GameState s, string id) => Escaped(s);
    public override bool PreventsDamage(GameEngine e, GameState s, string id, string source) => Escaped(s);
    public override void SweepStatuses(GameEngine e, GameState s, string id)
    {
        if (Escaped(s)) s.Villain.Status.Stunned = 0;
    }
    public override string NextStageFace(string current, string next) => next[..^1] + current[^1];
    internal static void Teleport(GameEngine e, GameState s)
    {
        var card = s.Cards[s.Villain.CardId];
        var n = card.Counters["teleport"] = card.Counters.GetValueOrDefault("teleport") + 1;
        if (n >= (card.DefinitionId == "39013b" ? 2 : 3) * GameEngine.PlayerCount(s))
        {
            card.Counters.Remove("teleport");
            Flip(e, s);
        }
    }
    internal static void Flip(GameEngine e, GameState s)
    {
        var id = s.Villain.CardId;
        var card = s.Cards[id];
        s.Cards[id] = card with { DefinitionId = card.DefinitionId[..^1] + (Escaped(s) ? "b" : "a") };
        Emit(s, "Flip", Escaped(s) ? "Spiral escaped." : "Spiral is cornered.", id);
        GameEngine.Script(s, id).OnStageEntered(e, s, id);
    }
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId == "39014b")
            e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new(EffectKind.Activate, id, Detail: "attack")])]);
        if (!Escaped(s) && s.Cards[id].Counters.GetValueOrDefault("teleport") >=
            (s.Cards[id].DefinitionId == "39013b" ? 2 : 3) * GameEngine.PlayerCount(s))
        {
            s.Cards[id].Counters.Remove("teleport");
            Flip(e, s);
        }
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!Escaped(s) && ev.SourceId == id && ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Teleport(e, s));
    }
}

[Card("39015a","39015b")]
internal sealed class Mojoverse : CardScript
{
    internal static bool IsShow(GameState s, string card) => GameEngine.Script(s, card) is Show;
    internal static List<string> Deck(GameState s) =>
        s.Zones[Zone.SetAside].Where(c => IsShow(s, c) || s.Cards[c].DefinitionId == "39017").ToList();
    internal static void Mix(GameEngine e, GameState s)
    {
        var deck = Deck(s);
        for (var i = deck.Count - 1; i > 0; i--)
        {
            var j = e.Rng.Next(s.Random, i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
        foreach (var card in deck) Move(s, card, Zone.SetAside);
    }
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => Spiral.Escaped(s);
    public override bool SetAsideOnDiscard(GameEngine e, GameState s, string source, string card) => IsShow(s, card);
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        var search = s.Zones[Zone.EncounterDeck].Single(c => s.Cards[c].DefinitionId == "39016");
        e.PutSideSchemeIntoPlay(s, search);
        var shows = s.Zones[Zone.EncounterDeck].Where(c => IsShow(s, c)).ToList();
        var initial = shows[e.Rng.Next(s.Random, shows.Count)];
        foreach (var show in shows) Move(s, show, Zone.SetAside);
        e.PutEnvironmentIntoPlay(s, initial);
        Move(s, s.Zones[Zone.EncounterDeck].Single(c => s.Cards[c].DefinitionId == "39017"), Zone.SetAside);
        Mix(e, s);
    }
}

[Card("39016")]
internal sealed class SearchForSpiral : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool PersistsAtZeroThreat(GameEngine e, GameState s, string id) => true;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Player.Health >= 2 && e.SchemeTargets(s, id).Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2), new(EffectKind.RemoveThreat, id, id, 3));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.ThreatCleared && ev.TargetId == id && Mojoverse.Deck(s).FirstOrDefault() is {} top)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.RevealCard, top), new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x) =>
        s.Cards[x.SourceId].Counters["threat"] = 3 * GameEngine.PlayerCount(s);
}

[Card("39017")]
internal sealed class Cornered : CardScript
{
    public override bool CannotBeCanceled => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        e.Prepend(s, new Effect(EffectKind.RevealCard, Mojoverse.Deck(s).First()), new(EffectKind.Chosen, id));
        if (Spiral.Escaped(s)) Spiral.Flip(e, s);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        Move(s, x.SourceId, Zone.SetAside);
        Mojoverse.Mix(e, s);
    }
}

[Card("39018")]
internal sealed class Swords : CardScript
{
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters["sword"] = 3;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && target == s.Villain.CardId ? s.Cards[source].Counters.GetValueOrDefault("sword") : 0;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string AbilityRequiredSymbol => "Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => !Spiral.Escaped(s) && s.Player.Form == Form.Hero;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        CanResolvePaidAbility(e, s, id) && e.ResourceAbilities(s, id).Count(a => a.Symbol is "Physical" or "Wild") +
        s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c)).Sum(c =>
            e.HandResources(s, c).Where(r => r.Symbol is "Physical" or "Wild").Sum(r => r.Amount)) >= 2;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        if (--s.Cards[id].Counters["sword"] == 0) e.Discard(s, id);
    }
}

[Card("39019","39020","39021")]
internal sealed class SpiralEncounter : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "39019":
                if (!Spiral.Escaped(s)) { Spiral.Teleport(e, s); return; }
                var options = e.SingleResourceSources(s, id, "Mental").Select(r => (r.Id, r.Label,
                    new List<Effect> { new(EffectKind.Chosen, id, r.Id, Detail: "look") })).ToList();
                if (options.Count > 0) e.Pause(s, id, "Spend a mental resource to inspect the show deck.", options, optional: true);
                break;
            case "39020":
                e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new(EffectKind.Chosen, id, Detail: "search")])]);
                break;
            default:
                if (s.Zones[Zone.Attachments].Any(c => s.Cards[c].DefinitionId == "39018"))
                    e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"));
                else
                {
                    if (s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == "39018") is {} sword)
                    {
                        Move(s, sword, Zone.Attachments);
                        s.Cards[sword].AttachedTo = s.Villain.CardId;
                        e.EntersPlay(s, sword);
                    }
                    Shuffle(s, Zone.EncounterDeck, e.Rng);
                }
                break;
        }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        switch (x.Detail)
        {
            case "look":
                if (s.Zones[Zone.Hand].Contains(x.TargetId!)) e.SpendOne(s, x.SourceId, x.TargetId!, "Mental");
                else e.SpendAbilityResource(s, x.TargetId!);
                var top = Mojoverse.Deck(s).First();
                e.Pause(s, x.SourceId, e.Definition(s, top).Name, [("top", "Keep on top", []),
                    ("bottom", "Move to bottom", [x with { TargetId = top, Detail = "bottom" }])]);
                break;
            case "bottom": Move(s, x.TargetId!, Zone.SetAside); break;
            case "search":
                var show = s.Zones[Zone.Environments].FirstOrDefault(c => Mojoverse.IsShow(s, c));
                if (show == null) return;
                var options = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
                    .Where(c => e.Definition(s, c).SetCode == e.Definition(s, show).SetCode)
                    .OrderBy(c => e.Definition(s, c).Name, StringComparer.Ordinal).Select(c => (c, e.Definition(s, c).Name,
                        new List<Effect> { x with { TargetId = c, Detail = "deal" } })).ToList();
                if (options.Count > 0) e.Pause(s, x.SourceId, "Deal a card from the current Show.", options);
                else Shuffle(s, Zone.EncounterDeck, e.Rng);
                break;
            case "deal":
                Move(s, x.TargetId!, Zone.DealtEncounter);
                Shuffle(s, Zone.EncounterDeck, e.Rng);
                break;
        }
    }
}
