using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

internal static class Luck
{
    internal static List<string> Discard(GameEngine e, GameState s) =>
        e.DiscardTopOfDeck(s, 1).SelectMany(c => e.Definition(s, c).Resources)
            .SelectMany(r => Enumerable.Repeat(r.Symbol, GameEngine.Script(s, s.Player.IdentityId).DiscardedResourceCount(e, s, r))).ToList();

    internal static void Top(GameState s, string card)
    {
        Move(s, card, Zone.PlayerDeck);
        var deck = s.Zones[Zone.PlayerDeck];
        deck.Remove(card);
        deck.Insert(0, card);
    }

    internal static List<(string, string, List<Effect>)> Choices(GameEngine e, GameState s, string id, IEnumerable<string> cards, string detail) =>
        cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: detail) })).ToList();
}

[Card("40037a", "40037b")]
internal sealed class Domino : CardScript
{
    static bool Hero(GameState s) => s.Player.Form == Form.Hero;
    static string Limit(GameState s) => "swap:" + s.Player.IdentityId + ":" + s.Player.Form;
    static string? Top(GameState s) => Hero(s) ? s.Zones[Zone.PlayerDeck].FirstOrDefault() : s.Zones[Zone.PlayerDiscard].LastOrDefault();

    public override int DiscardedResourceCount(GameEngine e, GameState s, Resource resource) =>
        resource.Amount * (Hero(s) && resource.Symbol == "Wild" ? 2 : 1);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        !s.RoundUses.ContainsKey(Limit(s)) && s.Zones[Zone.Hand].Count > 0 && Top(s) != null;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        "Swap a card from hand with the top card of your " + (Hero(s) ? "deck" : "discard pile");
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, AbilityDescription(e, s, id, 0), Luck.Choices(e, s, id, s.Zones[Zone.Hand], "swap"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (Top(s) is not {} top || effect.TargetId is not {} hand || !s.Zones[Zone.Hand].Contains(hand)) return;
        UseLimit(s.RoundUses, Limit(s));
        Move(s, top, Zone.Hand);
        if (Hero(s)) Luck.Top(s, hand);
        else Move(s, hand, Zone.PlayerDiscard);
        Emit(s, "Swap", "Swapped one card.", effect.SourceId);
    }
}

[Card("40043", "40057", "40060")]
internal sealed class TopDiscardResponse : CardScript
{
    public override bool RespondsFromDiscard => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DeckDiscard || ev.SourceId != id || !s.Zones[Zone.PlayerDiscard].Contains(id)) yield break;
        if (s.Cards[id].DefinitionId == "40057" && !e.CanPutAlly(s, id)) yield break;
        string label = s.Cards[id].DefinitionId switch {
            "40043" => "Shuffle back into your deck",
            "40057" => "Put into play",
            _ => "Add to hand"
        };
        yield return new(id, AbilityType.Response, Offer: (e.Definition(s, id).Name + " was discarded.", "recover", label),
            Effects: [new(EffectKind.Chosen, id, Detail: "recover")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.PlayerDiscard].Contains(id)) return;
        switch (s.Cards[id].DefinitionId)
        {
            case "40043": Move(s, id, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng); e.AfterPlayerAbility(s, id); break;
            case "40057": if (e.CanPutAlly(s, id)) e.PutAlly(s, id); break;
            case "40060": Move(s, id, Zone.Hand); break;
        }
    }
}

[Card("40044")]
internal sealed class Pip : CardScript
{
    static IEnumerable<string> Candidates(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).SetCode == "domino" || e.HasTrait(s, c, "Posse"));
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && Candidates(e, s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Pip the Pug: choose a card to put on top of your deck.", Luck.Choices(e, s, id, Candidates(e, s), "top"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Luck.Top(s, effect.TargetId!);
}

[Card("40045")]
internal sealed class PaintedLady : CardScript
{
    static IEnumerable<string> Held(GameState s, string id) => s.Zones[Zone.Captured].Where(c => s.Cards[c].AttachedTo == id);
    public override bool RespondsFromDiscard => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.DeckDiscard && s.Zones[Zone.Supports].Contains(id) && ev.SourceId is {} card && s.Zones[Zone.PlayerDiscard].Contains(card) && Held(s, id).Count() < 3)
            yield return new(id, AbilityType.Response, Offer: ("The Painted Lady", "store", "Attach " + e.Definition(s, card).Name + " facedown"),
                Effects: [new(EffectKind.Chosen, id, card, Detail: "store")]);
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && Held(s, id).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "The Painted Lady: add a card to hand.", Luck.Choices(e, s, id, Held(s, id), "take"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!;
        bool store = effect.Detail == "store";
        if (store && (!s.Zones[Zone.PlayerDiscard].Contains(card) || Held(s, effect.SourceId).Count() >= 3)) return;
        Move(s, card, store ? Zone.Captured : Zone.Hand);
        s.Cards[card].AttachedTo = store ? effect.SourceId : null;
    }
}

[Card("40038")]
internal sealed class Diamondback : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Ready && s.Zones[Zone.PlayerDeck].Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.DamageCharacter(s, id, 1);
        var amount = Luck.Discard(e, s).Count;
        if (amount > 0)
            foreach (var enemy in e.EnemyTargets(s))
                s.Queue.Add(new(EffectKind.Damage, id, enemy, amount, Detail: "damage"));
    }
}

[Card("40039")]
internal sealed class Outlaw : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyAttacking && w.SourceId == id && s.Zones[Zone.PlayerDeck].Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount += Luck.Discard(e, s).Count;
        return false;
    }
}

[Card("40040")]
internal sealed class GoodWorkout : CoreSet.AttackEvent
{
    public GoodWorkout() : base(4) { }
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Wasp.Sting.Stunned(s, id)) return;
        e.QueueTarget(s, id, EffectKind.Damage, 4, "attack", target);
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "discard"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        foreach (var _ in Luck.Discard(e, s))
            s.Queue.Add(new(EffectKind.Target, effect.SourceId, Amount: 1, Detail: "attack"));
    }
}

[Card("40041")]
internal sealed class LuckBeALady : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        foreach (var symbol in Luck.Discard(e, s))
            s.Queue.Add(new(EffectKind.Chosen, id, Detail: symbol));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        Effect Resolve(string symbol) => symbol switch {
            "Energy" => new(EffectKind.Target, id, Amount: 2, Detail: "heal"),
            "Mental" => new(EffectKind.Target, id, Amount: 2, Detail: "scheme"),
            _ => new(EffectKind.Target, id, Amount: 3, Detail: "damage")
        };
        if (effect.Detail != "Wild") { e.Prepend(s, Resolve(effect.Detail!)); return; }
        var options = new List<(string, string, List<Effect>)>();
        if (e.HealTargets(s).Count > 0) options.Add(("heal", "Heal 2 damage", [Resolve("Energy")]));
        if (e.SchemeTargets(s, id).Count > 0) options.Add(("scheme", "Remove 2 threat", [Resolve("Mental")]));
        if (e.EnemyTargets(s).Count > 0) options.Add(("damage", "Deal 3 damage", [Resolve("Physical")]));
        if (options.Count > 0) e.Pause(s, id, "Luck Be a Lady: choose an effect for a wild resource.", options);
    }
}

[Card("40042")]
internal sealed class RightPlaceRightTime : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Wasp.Sting.Confused(s, id)) return;
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 3 + Luck.Discard(e, s).Count, "scheme", target);
    }
}

[Card("40046")]
internal sealed class DominosPistol : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && keyword == Keyword.Ranged ? 1 : 0;
    static IEnumerable<string> Targets(GameEngine e, GameState s, string id) =>
        e.EnemyTargets(s, true).Where(c => s.Player.Status.Stunned > 0 || e.CanDamage(s, id, c));
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.PlayerDeck].Count > 0 && Targets(e, s, id).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var options = Targets(e, s, id).Select(c => (c, e.TargetName(s, c),
            new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard") })).ToList();
        e.Pause(s, id, "Domino's Pistol: choose an enemy.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "discard")
        {
            var n = Luck.Discard(e, s).Count;
            // All costs before the arrow are still paid when stunned (RR v1.8).
            if (Wasp.Sting.Stunned(s, effect.SourceId)) return;
            s.Queue.Add(new(EffectKind.Chosen, effect.SourceId, effect.TargetId, n, Detail: "attack"));
        }
        else UpgradeAttack.Attack(e, s, effect.SourceId, effect.TargetId!, effect.Amount);
    }
}

[Card("40047")]
internal sealed class LuckyAndGood : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BoostRevealed && s.Player.Form == Form.Hero && s.Cards[id].Ready &&
        s.Activation is { Attack: true } a && a.TargetId == s.Player.IdentityId;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        if (s.Activation is { DefenderId: null } a) a.TargetId = a.DefenderId = s.Player.IdentityId;
        w.Amount = 0;
        s.Cards[w.SourceId].Counters["boost:cancelled"] = 1;
        s.Cards[w.SourceId].Counters["boost:ability-cancelled"] = 1;
        if (e.TakeEncounter(s, Zone.Boost) is {} next) s.Activation!.BoostIds.Add(next);
        return false;
    }
}

[Card("40048")]
internal sealed class LuckyBreak : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EncounterReveal && s.Player.Form == Form.Hero && ConcernsYou(s);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        s.Queue.RemoveAll(x => x.Kind == EffectKind.FinishReveal && x.SourceId == w.SourceId);
        e.Discard(s, w.SourceId);
        w.Cancelled = true;
        e.FinishWindow(s);
        if (e.TakeEncounter(s, Zone.Resolving) is {} next) e.Prepend(s, new Effect(EffectKind.RevealCard, next));
        return true;
    }
}

[Card("40049")]
internal sealed class ProbabilityField : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Zones[Zone.PlayerDeck].Count > 0 &&
        (w.Kind == WindowKind.BasicPower || w.Kind == WindowKind.HeroDefending && s.Activation?.DefenderId == s.Player.IdentityId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var n = Luck.Discard(e, s).Count;
        if (w.Kind == WindowKind.BasicPower) w.Amount += n;
        else if (s.Activation is {} a) { if (a.Defense > 0) a.Defense += n; a.DefenseBonus += n; }
        return false;
    }
}
