using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Angel;

[Card("42022","53028")]
internal sealed class PowerOfFlight : CardScript
{
    public override int ResourceMultiplier(GameEngine e, GameState s, string id, string payingFor) =>
        e.HasTrait(s, payingFor, "Aerial") ? 2 : 1;
}

[Card("42011", "42012")]
internal sealed class XForceAllies : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Cards[id].DefinitionId == "42012" ||
        e.HasTrait(s, s.Player.IdentityId, "X-Men") || e.HasTrait(s, s.Player.IdentityId, "X-Force");
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId != id) yield break;
        if (s.Cards[id].DefinitionId == "42012")
        {
            if (ev.Kind == EventKind.AttackResolved && s.Zones[Zone.Minions].Count > 0)
                yield return new(id, AbilityType.Response, Offer: ("Siryn: stun a minion?", "stun", "Stun"),
                    Effects: [new(EffectKind.Chosen, id, Detail: "stun")]);
        }
        else if (ev.Kind is EventKind.AttackResolved or EventKind.AllyThwarted)
            yield return new(id, AbilityType.Response, Offer: ("Elixir: heal another character?", "heal", "Heal"),
                Effects: [new(EffectKind.Chosen, id, Detail: "heal")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        var choices = effect.Detail == "stun"
            ? s.Zones[Zone.Minions].Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Stun, id, c) })).ToList()
            : GameEngine.FriendlyCharacters(s).Where(c => c != id && MedicalAid.Hurt(e, s, c))
                .Select(c => (c, e.TargetName(s, c), GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.Heal, id, c, 1)))).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Choose a target", choices);
    }
}

[Card("42013")]
internal sealed class Warpath : CardScript
{
    static IEnumerable<string> Events(GameEngine e, GameState s) => s.Zones[Zone.Hand].Where(c =>
        e.Definition(s, c).Type == "event" && e.Definition(s, c).Text.Contains("Hero Action") && e.CanPlayByEffect(s, c));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.Defender == id && s.Player.Form == Form.Hero && Events(e, s).Any())
            yield return new(id, AbilityType.Response, Offer: ("Warpath: play a Hero Action event?", "play", "Play an event"),
                Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} card)
        {
            var target = effect.Detail;
            s.Payment = new(NextId(s), s.Player.Id, card, e.Cost(s, card, target), target,
                Variable: e.Definition(s, card).Cost < 0) { ByEffect = true };
            return;
        }
        var choices = Events(e, s).SelectMany(c => (GameEngine.Script(s, c).RequiresPlayTarget
            ? e.PlayTargets(s, c).Cast<string?>() : new string?[] { null }).Select(t =>
            (c + t, e.TargetName(s, c) + (t == null ? "" : " — " + e.TargetName(s, t)),
                new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: t) }))).ToList();
        if (choices.Count > 0) e.Pause(s, effect.SourceId, "Play a Hero Action event", choices);
    }
}

internal static class Aerial
{
    internal static List<string> ReadyCharacters(GameEngine e, GameState s) =>
        s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready && e.HasTrait(s, c, "Aerial")).ToList();
    internal static void ExhaustOne(GameEngine e, GameState s, string id)
    {
        var cards = ReadyCharacters(e, s);
        if (cards.Count == 1) Exhaust(s, cards[0]);
        else e.Pause(s, id, "Exhaust an Aerial character", cards.Select(c =>
            (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
}

[Card("42014")]
internal sealed class Intervention : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.Amount > 0 && Aerial.ReadyCharacters(e, s).Count > 0;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Aerial.ExhaustOne(e, s, id);
        w.Amount = Math.Max(0, w.Amount - 3);
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Exhaust(s, effect.TargetId!);
}

[Card("42016", "56048")]
internal sealed class Taunt : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        s.Queue.Add(new(EffectKind.Activate, s.Villain.CardId, Detail: "attack-self"));
        s.Queue.Add(new(EffectKind.Draw, id, Amount: 3));
    }
}

[Card("42017")]
internal sealed class MedicalAid : CardScript
{
    internal static bool Hurt(GameEngine e, GameState s, string c) => GameEngine.OfCharacter(s, c, () => e.HealTargets(s).Contains(c));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: GameEngine.AreaPlayers(s).SelectMany(p =>
                GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(p), new Effect(EffectKind.Chosen, id, Amount: 5))).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var cards = s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => Hurt(e, s, c)).ToList();
        if (cards.Count == 0 || effect.Amount == 0) return;
        if (cards.Count == 1) { e.Heal(s, cards[0], effect.Amount); return; }
        e.Pause(s, effect.SourceId, $"Heal 1 damage ({effect.Amount} remaining)", cards.Select(c =>
            (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Heal, effect.SourceId, c, 1),
                effect with { Amount = effect.Amount - 1 } })).ToList());
    }
}

[Card("42018")]
internal sealed class Aerie : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && w.TargetId == s.Player.IdentityId && Controls(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var counters = s.Cards[id].Counters;
        counters["fatigue"] = counters.GetValueOrDefault("fatigue") + 1;
        return false;
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo &&
        e.HealTargets(s).Contains(s.Player.IdentityId) && s.Cards[id].Counters.GetValueOrDefault("fatigue") > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Cards[id].Counters.Remove("fatigue", out var amount)) e.Heal(s, s.Player.IdentityId, amount);
    }
}

[Card("42019")]
internal sealed class Containment : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.SideSchemes].Where(t => !e.HasKeyword(s, t, Keyword.Permanent) &&
            !s.Players.SelectMany((_, p) => s.ZonesOf(p)[Zone.Upgrades]).Any(u => s.Cards[u].AttachedTo == t &&
                s.Cards[u].DefinitionId == s.Cards[id].DefinitionId)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.HeroDefended && s.Cards[id].AttachedTo is {} scheme && e.SchemeTargets(s,id).Contains(scheme))
            yield return new(id, AbilityType.Response, Offer: ("Containment Strategy: remove threat?", "remove", "Remove threat"),
                Effects: [new(EffectKind.RemoveThreat, id, scheme, ev.Amount == 0 ? 2 : 1)]);
    }
}

[Card("42020")]
internal sealed class Cannonball : CardScript
{
    public override int ConsequentialDamageReduction(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Hand].Count(c => e.HasTrait(s, c, "Aerial"));
}

[Card("42023")]
internal sealed class Acrobatics : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && Controls(s, id) &&
        (w.Kind == WindowKind.HeroDefending ? s.Activation is { Defense: > 0 } && e.HasTrait(s, s.Player.IdentityId, "Aerial")
            : w.Kind is WindowKind.BasicPower or WindowKind.AllyAttacking or WindowKind.AllyThwarting && e.HasTrait(s, w.SourceId, "Aerial"));
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        if (w.Kind == WindowKind.HeroDefending) { s.Activation!.DefenseBonus++; s.Activation.Defense++; }
        else w.Amount++;
        return false;
    }
}

[Card("42029")]
internal sealed class BombsAway : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Aerial.ReadyCharacters(e, s).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        Aerial.ExhaustOne(e, s, id);
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "player"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} c) { Exhaust(s, c); return; }
        e.ChoosePlayer(s, effect.SourceId, "Choose a player", () =>
            s.Zones[Zone.Minions].Where(m => GameEngine.EngagedPlayer(s, m) == s.Player).Prepend(s.Villain.CardId)
                .Select(t => new Effect(EffectKind.Damage, effect.SourceId, t, 3)).ToList());
    }
}

[Card("42030")]
internal sealed class EyesInTheSky : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EncounterReveal && w.TargetId == s.Player.IdentityId && s.Player.Form == Form.Hero &&
        e.Definition(s, w.SourceId).Type == "minion" && !e.HasTrait(s, w.SourceId, "Elite") &&
        Aerial.ReadyCharacters(e, s).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.Queue.RemoveAll(x => x.Kind == EffectKind.FinishReveal && x.SourceId == w.SourceId);
        w.Cancelled = true;
        e.FinishWindow(s);
        Aerial.ExhaustOne(e, s, id);
        e.Prepend(s, new Effect(EffectKind.Chosen, id, w.SourceId, Detail: "replace"));
        return true;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "replace") { Exhaust(s, effect.TargetId!); return; }
        e.Discard(s, effect.SourceId);
        e.Discard(s, effect.TargetId!);
        if (e.TakeEncounter(s, Zone.Resolving) is {} next) e.Prepend(s, new Effect(EffectKind.RevealCard, next));
    }
}

[Card("42031")]
internal sealed class FlyingFormation : CardScript
{
    static IEnumerable<string> Targets(GameEngine e, GameState s) => GameEngine.FriendlyCharacters(s)
        .Where(c => !s.Cards[c].Ready && e.HasTrait(s, c, "Aerial") && GameEngine.OfCharacter(s, c, () => CanReady(s, c)));
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Targets(e, s).Any();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        HandleEffect(e, s, new(EffectKind.Chosen, id, Amount: 3));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} target) AsPlayer(s, GameEngine.CharacterPlayer(s, target), () => Ready(s, target));
        if (effect.Amount == 0) return;
        var choices = Targets(e, s).Select(c => (c, e.TargetName(s, c), new List<Effect>
            { effect with { TargetId = c, Amount = effect.Amount - 1 } })).ToList();
        if (choices.Count > 0) e.Pause(s, effect.SourceId, "Ready an Aerial character", choices, optional: true);
    }
}
