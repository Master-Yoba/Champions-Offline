using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56029a", "56029b", "56040")]
internal sealed class ChosenShape : CardScript
{
    static bool Shape(GameEngine e, GameState s, string id) =>
        e.Definition(s, id).Type == "upgrade" && e.HasTrait(s, id, "Shapeshift");

    static IEnumerable<string> Choices(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c => Shape(e, s, c));

    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "56029b" && !s.RoundUses.ContainsKey(id) && Choices(e, s).Any();

    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, id);
        Search(e, s, id);
    }

    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Choices(e, s).Any();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Search(e, s, id);
    static void Search(GameEngine e, GameState s, string id)
    {
        var options = Choices(e, s).Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList();
        if (options.Count == 0) Shuffle(s, Zone.PlayerDeck, e.Rng);
        else e.Pause(s, id, "Choose a Shapeshift upgrade to add to your hand.", options);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!;
        Move(s, card, Zone.Hand);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Search", $"{e.Definition(s, card).Name} added to hand.", effect.SourceId, card);
    }

    public override bool PreventsPlaying(GameEngine e, GameState s, string id, string card) =>
        s.Player.IdentityId == id && s.Player.Form == Form.AlterEgo && Shape(e, s, card) &&
        s.Zones[Zone.Upgrades].Any(c => Controls(s, c) && Shape(e, s, c));

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.SourceId is not {} entered || s.Player.IdentityId != id ||
            s.Player.Form != Form.Hero || !Controls(s, entered) || !Shape(e, s, entered)) yield break;
        var discard = s.Zones[Zone.Upgrades].Where(c => c != entered && Controls(s, c) && Shape(e, s, c))
            .Select(c => new Effect(EffectKind.Discard, id, c));
        yield return new(id, AbilityType.ForcedResponse, Effects: [..discard, new(EffectKind.ReadyHero, id)]);
    }
}

[Card("56032", "56033", "56034", "56035")]
internal sealed class ShapeUpgrade : CardScript
{
    static bool Hero(GameState s, string source, string target) =>
        s.Cards[target].DefinitionId == "56029a" && s.Cards[target].OwnerId == (s.Cards[source].ControllerId ?? s.Cards[source].OwnerId);

    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        !Hero(s, source, target) ? 0 : (s.Cards[source].DefinitionId, stat) switch
        {
            ("56032", Stat.Attack or Stat.Thwart or Stat.Defense) => 1,
            ("56033", Stat.Attack) or ("56034", Stat.Defense) or ("56035", Stat.Thwart) => 2,
            ("56033", Stat.Defense) or ("56034", Stat.Attack) => 1,
            _ => 0
        };

    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Cards[source].DefinitionId == "56032" && Hero(s, source, target) ? ["Aerial"] : [];

    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].DefinitionId == "56034" && Hero(s, source, target) ? 1 : 0;

    public override bool RedirectAttackToScheme(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "56035" && Controls(s, id);

    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && s.Player.Form == Form.Hero && Controls(s, id) &&
        s.Zones[Zone.Upgrades].Contains(id) && s.Cards[id].Ready && s.Cards[id].DefinitionId switch
        {
            "56032" => e.SchemeTargets(s, id).Count > 0,
            "56033" => e.EnemyTargets(s).Count > 0,
            "56034" => e.HealTargets(s).Contains(s.Player.IdentityId),
            _ => true
        };

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        switch (s.Cards[id].DefinitionId)
        {
            case "56032": e.QueueTarget(s, id, EffectKind.RemoveThreat, 2, "scheme"); break;
            case "56033": e.QueueTarget(s, id, EffectKind.Damage, 2, "damage"); break;
            case "56034": e.Prepend(s, new Effect(EffectKind.Heal, id, s.Player.IdentityId, 2)); break;
            case "56035": e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: 1)); break;
        }
        return false;
    }
}

[Card("56030")]
internal sealed class Wiccan : CardScript
{
    static IEnumerable<string> Events(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c =>
            e.Definition(s, c).Type == "event" && e.Definition(s, c).SetCode == e.Definition(s, s.Player.IdentityId).SetCode)
            .DistinctBy(c => s.Cards[c].DefinitionId);

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && ev.Amount == 1 &&
            !s.PlayingOutsideHand && Events(e, s).Any())
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id)],
                Offer: ("Use Wiccan?", "search", "Search for an identity-specific event"));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} target)
        {
            Move(s, target, Zone.Hand);
            Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Search", $"Wiccan added {e.Definition(s, target).Name} to hand.", effect.SourceId, target);
            return;
        }
        var options = Events(e, s).Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { effect with { TargetId = c } })).ToList();
        if (options.Count > 0) e.Pause(s, effect.SourceId, "Choose an identity-specific event.", options);
        else Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}

[Card("56031")]
internal sealed class AltmanResidence : CardScript
{
    static IEnumerable<string> Cards(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).SetCode == "hulkling");
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Player.Form == Form.AlterEgo && (e.HealTargets(s).Contains(s.Player.IdentityId) || Cards(e, s).Any());

    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (e.HealTargets(s).Contains(s.Player.IdentityId)) e.Heal(s, s.Player.IdentityId, 2);
        var choices = Cards(e, s).Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Choose a Hulkling card to shuffle into your deck.", choices);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s, effect.TargetId!, Zone.PlayerDeck);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}

[Card("56036")]
internal sealed class AlienPhysiology : CardScript
{
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready ? ["Wild"] : [];
    public override IEnumerable<string> ResourcesForPayment(GameEngine e, GameState s, string id, string? payingFor) =>
        !s.Cards[id].Ready ? [] : payingFor != null && e.Definition(s, payingFor).SetCode == "hulkling" ? ["Wild", "Wild"] : ["Wild"];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
}

[Card("56037")]
internal sealed class ShapeshifterStrike : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; return; }
        e.QueueTarget(s, id, EffectKind.Damage, 5, "attack", target);
        s.Queue.Add(new(EffectKind.Chosen, id));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.Upgrades].FirstOrDefault(c => Controls(s, c) && e.HasTrait(s, c, "Shapeshift")) is {} shape)
            Ready(s, shape);
    }
}

[Card("56038")]
internal sealed class ArmoredDefense : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && e.EnemyTargets(s).Contains(w.SourceId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Prepend(s, new Effect(EffectKind.Damage, id, w.SourceId, e.Value(s, s.Player.IdentityId, Stat.Defense), Detail: "damage"),
            new(EffectKind.Chosen, id, s.Player.IdentityId, Detail: "after-damage"));
        return false;
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        // A defeated attacker ends its activation without the usual finish step.
        if (effect.Detail == "after-damage" && s.Activation is {} attack && e.EnemyTargets(s).Contains(attack.EnemyId))
            attack.Then.Add(effect with { Detail = "tough" });
        else e.GainTough(s, effect.TargetId!);
    }
}

[Card("56039")]
internal sealed class Impersonation : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; return; }
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 4, target == null ? "scheme" : GameEngine.Thwarting, target);
    }
    public override void ClearedByThwart(GameEngine e, GameState s, string id, string scheme)
    {
        if (s.Player.Form == Form.Hero && GameEngine.CanChangeFormByEffect(s))
            e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "offer"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "offer")
            e.Pause(s, effect.SourceId, "Change to alter-ego form?",
                [("flip", "Change to Teddy Altman", [effect with { Detail = "flip" }]), ("stay", "Stay in hero form", [])]);
        else if (GameEngine.CanChangeFormByEffect(s)) e.SetForm(s, Form.AlterEgo);
    }
}
