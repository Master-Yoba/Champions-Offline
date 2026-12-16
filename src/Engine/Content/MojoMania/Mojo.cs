using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

[Card("39025a","39025b","39026a","39026b")]
internal sealed class Wheel : CardScript
{
    static string WheelId(GameState s) => s.Zones[Zone.Environments].Single(c => s.Cards[c].DefinitionId is "39026a" or "39026b");
    static List<string> Shows(GameState s) => s.Zones[Zone.SetAside].Where(c => Mojoverse.IsShow(s, c)).ToList();
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        e.PutEnvironmentIntoPlay(s, s.Zones[Zone.EncounterDeck].Single(c => s.Cards[c].DefinitionId == "39026a"));
        Spin(e, s, true);
    }
    static void Spin(GameEngine e, GameState s, bool initial)
    {
        var shows = Shows(s);
        if (shows.Count == 0) { s.Counters["genres-exhausted"] = 1; return; }
        var show = shows[e.Rng.Next(s.Random, shows.Count)];
        var genre = e.Definition(s, show).SetCode;
        var rest = s.Zones[Zone.SetAside].Where(c => c != show && e.Definition(s, c).SetCode == genre).ToList();
        if (initial)
        {
            e.PutEnvironmentIntoPlay(s, show);
            foreach (var card in rest) Move(s, card, Zone.EncounterDeck);
            Shuffle(s, Zone.EncounterDeck, e.Rng);
            return;
        }
        var wheel = WheelId(s);
        s.Cards[wheel] = s.Cards[wheel] with { DefinitionId = "39026a" };
        e.Prepend(s, new Effect(EffectKind.RevealCard, show), new(EffectKind.Chosen, wheel, Cards: rest),
            new(EffectKind.DealEncounters, s.Villain.CardId, Detail: "after-wheel"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        var cards = x.Cards!;
        for (var i = cards.Count - 1; i > 0; i--)
        {
            var j = e.Rng.Next(s.Random, i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
        foreach (var card in cards)
        {
            Move(s, card, Zone.EncounterDeck);
            s.Zones[Zone.EncounterDeck].Remove(card);
            s.Zones[Zone.EncounterDeck].Insert(0, card);
        }
        GameEngine.AsFirstPlayer(s, x.SourceId, () => { e.DealEncounter(s); e.DealEncounter(s); });
    }
    public override void EncounterDeckReset(GameEngine e, GameState s)
    {
        var wheel = WheelId(s);
        if (s.Cards[wheel].DefinitionId != "39026a") return;
        if (Shows(s).Count == 0) s.Counters["genres-exhausted"] = 1;
        else s.Cards[wheel] = s.Cards[wheel] with { DefinitionId = "39026b" };
    }
    public override string? LossCondition(GameEngine e, GameState s, string id) =>
        s.Counters.ContainsKey("genres-exhausted") ? "The Wheel of Genres has no sets left." : null;
    public override bool BeforeDealing(GameEngine e, GameState s)
    {
        if (s.Cards[WheelId(s)].DefinitionId != "39026b") return false;
        Spin(e, s, false);
        return true;
    }
    public override void CharacterLeavingOrFlipping(GameEngine e, GameState s, string character) => Transfer(e, s, character);
    internal static void Transfer(GameEngine e, GameState s, string card)
    {
        if (s.Cards[card].Counters.Remove("threat", out var n) && n > 0)
            e.Prepend(s, new Effect(EffectKind.AddThreat, s.MainScheme.CardId, s.MainScheme.CardId, n));
    }
    internal static void Place(GameState s, string id, int n) =>
        s.Cards[id].Counters["threat"] = s.Cards[id].Counters.GetValueOrDefault("threat") + n;
}

[Card("39022","39023","39024")]
internal sealed class Mojo : CardScript
{
    static int Level(GameState s, string id) => s.Cards[id].DefinitionId switch { "39022" => 1, "39023" => 2, _ => 3 };
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (Level(s, id) > 1)
            foreach (var card in GameEngine.FriendlyCharacters(s)) Wheel.Place(s, card, Level(s, id));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnEnded && ev.SourceId == s.Player.IdentityId && s.Player.Form == Form.Hero)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                var count = e.DiscardEncounterCards(s, Level(s, id) + 2).Count(c => e.Definition(s, c).SetCode != "mojo");
                if (count > 0) Wheel.Place(s, s.Player.IdentityId, count);
            });
    }
    public override bool ChooseDamageReplacement(GameEngine e, GameState s, Effect packet)
    {
        if (s.Counters.ContainsKey("damage-order") || s.Villain.Status.Tough > 0) return false;
        if (!s.Zones[Zone.Attachments].Any(c => s.Cards[c].DefinitionId == "39028") ||
            !s.Zones[Zone.SideSchemes].Any(c => s.Cards[c].DefinitionId == "39031")) return false;
        e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer,
            new Effect(EffectKind.Chosen, s.Villain.CardId, Detail: "order")), packet,
            new Effect(EffectKind.Chosen, s.Villain.CardId, Detail: "clear")]);
        return true;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (x.Detail == "clear") { s.Counters.Remove("damage-order"); return; }
        if (x.Detail == "select") { s.Counters["damage-order"] = x.Amount; return; }
        e.Pause(s, x.SourceId, "Which interrupt resolves first?", [
            ("tail", "Stinger Tail", [x with { Detail = "select", Amount = 1 }]),
            ("undercover", "Undercover Mojo", [x with { Detail = "select", Amount = 2 }])]);
    }
}

[Card("39028","39031")]
internal sealed class MojoProtection : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? 2 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "39028") e.AttachEncounterCard(s, id, s.Villain.CardId);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || ev.TargetId != s.Villain.CardId || ev.Amount <= 0) yield break;
        var tail = s.Cards[id].DefinitionId == "39028";
        if (tail && s.Counters.GetValueOrDefault("damage-order") == 2) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, BeforeStatusCards: tail, Resolve: () =>
        {
            if (!tail)
            {
                if (e.SchemeTargets(s, id, true).Contains(id)) e.RemoveSchemeThreat(s, id, ev.Amount, id, ignoreThwart: true);
                return;
            }
            s.Cards[id].Damage += ev.Amount;
            if (s.Cards[id].Damage >= 5) e.Discard(s, id);
        });
    }
}

[Card("39027")]
internal sealed class MajorDomo : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Cards[id].AttachedTo && ev.Dealt > 0)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.DiscardEncounterCards(s, ev.Dealt));
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && e.CanPaySymbols(s, AbilityRequiredSymbol.Split(','));
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override string AbilityRequiredSymbol => "Energy,Mental,Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => e.Discard(s, id);
}

[Card("39029","39030")]
internal sealed class Paparazzi : CardScript
{
    public override bool AbilityExhausts => false;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports);
        s.Cards[id].Counters["threat"] = 10;
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "39029")
            foreach (var c in s.Zones[Zone.Allies].Prepend(s.Player.IdentityId)) Wheel.Place(s, c, 1);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Wheel.Place(s, id, 2));
        if (ev.Kind == EventKind.PlayerTurnEnded && s.Cards[id].Zone == Zone.Supports && ev.SourceId == s.Player.IdentityId)
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id, Detail: "end")]);
    }
    static IEnumerable<string> Costs(GameEngine e, GameState s) =>
        s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready)
            .Concat(s.Zones[Zone.Hand].Where(c => e.Discardable(s, c)));
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Zone == Zone.Supports && s.Cards[id].Counters.GetValueOrDefault("threat") > 0 && Costs(e, s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Exhaust a character or discard a card.", Costs(e, s).Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (x.Detail == "end") { Wheel.Transfer(e, s, x.SourceId); e.Discard(s, x.SourceId); return; }
        if (s.Cards[x.TargetId!].Zone == Zone.Hand) Move(s, x.TargetId!, Zone.PlayerDiscard);
        else Exhaust(s, x.TargetId!);
        var counters = s.Cards[x.SourceId].Counters;
        counters["threat"] = Math.Max(0, counters["threat"] - (s.Player.Form == Form.Hero ? 2 : 3));
    }
}

[Card("39032","39033","39034")]
internal sealed class Studio : CardScript
{
    static IEnumerable<string> Controlled(GameState s) => s.Zones[Zone.Allies].Prepend(s.Player.IdentityId);
    static int Threat(GameState s, string card) => s.Cards[card].Counters.GetValueOrDefault("threat");
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "39032") e.Prepend(s, new Effect(EffectKind.RevealCard, id));
        if (s.Cards[id].DefinitionId == "39034") foreach (var card in Controlled(s)) Wheel.Place(s, card, 1);
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "39032":
                var characters = GameEngine.FriendlyCharacters(s).Concat(s.Zones[Zone.Minions]).Append(s.Villain.CardId).ToList();
                var max = characters.Max(c => Threat(s, c));
                if (max == 0) { foreach (var c in Controlled(s)) Wheel.Place(s, c, 1); return; }
                var options = characters.Where(c => Threat(s, c) == max).Select(c => (c, e.Definition(s, c).Name,
                    new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "transfer") })).ToList();
                if (options.Count == 1) Wheel.Transfer(e, s, options[0].Item1);
                else e.Pause(s, id, "Move threat from a character.", options);
                break;
            case "39033":
                var actions = new List<(string, string, List<Effect>)>();
                if (e.CanPayDifferent(s)) actions.Add(("pay", "Spend two different resources", [new(EffectKind.Chosen, id, Detail: "pay")]));
                actions.Add(("scheme", "Mojo schemes", [new(EffectKind.Activate, s.Villain.CardId, id, Detail: "scheme")]));
                actions.Add(("damage", "Take damage equal to threat on your identity", [
                    new(EffectKind.DamageFriendly, id, s.Player.IdentityId, Threat(s, s.Player.IdentityId)),
                    new(EffectKind.Chosen, id, Amount: s.Player.Health, Detail: "check")]));
                e.Pause(s, id, "Director's Directions", actions);
                break;
            default:
                foreach (var c in Controlled(s).ToList())
                {
                    if (e.HealTargets(s).Contains(c)) e.Heal(s, c, 1);
                    Wheel.Place(s, c, 2);
                }
                break;
        }
    }
    static void Pay(GameEngine e, GameState s, string id)
    {
        var sources = e.ResourceAbilities(s, id).GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.Select(a => a.Symbol).ToList());
        foreach (var card in s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c)))
            sources[card] = e.HandResources(s, card).SelectMany(r => Enumerable.Repeat(r.Symbol, r.Amount)).ToList();
        var choices = new List<(string, string, List<Effect>)>();
        var ids = sources.Keys.ToList();
        for (var i = 0; i < ids.Count; i++)
            for (var j = i; j < ids.Count; j++)
            {
                List<string> pair = i == j ? [ids[i]] : [ids[i], ids[j]];
                if (!GameEngine.DifferentResources(pair.SelectMany(c => sources[c]))) continue;
                choices.Add((string.Join("+", pair), string.Join(" + ", pair.Select(c => e.TargetName(s, GameEngine.ResourceCard(c)))),
                    [new(EffectKind.Chosen, id, Detail: "spend", Cards: pair)]));
            }
        if (choices.Count > 0) e.Pause(s, id, "Spend two different resources.", choices);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        switch (x.Detail)
        {
            case "transfer": Wheel.Transfer(e, s, x.TargetId!); break;
            case "pay": Pay(e, s, x.SourceId); break;
            case "spend": e.SpendDifferent(s, x.SourceId, x.Cards!); break;
            case "check": if (x.Amount - s.Player.Health < 2) e.Surge(s, x.SourceId); break;
        }
    }
}
