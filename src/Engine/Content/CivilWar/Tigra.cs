using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56001a")]
internal sealed class OnTheHunt : CardScript
{
    public override string UniqueAlterEgo => "Greer Grant Nelson";
    public override bool RemovesKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Guard && s.Zones[Zone.Minions].Contains(target) &&
        s.Players.Any(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades].Any(c =>
            s.Cards[c].DefinitionId == "56007" && s.Cards[c].AttachedTo == target));

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.PlayerPhaseBegan || s.Player.IdentityId != id) yield break;
        var count = Math.Min(3, s.Zones[Zone.Minions].Count(m => GameEngine.EngagedPlayer(s, m) == s.Player));
        if (count > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Draw, id, Amount: count)],
                Offer: ("Use On the Hunt?", "draw", count == 1 ? "Draw 1 card" : $"Draw {count} cards"));
    }
}

[Card("56007")]
internal sealed class Hunted : CardScript
{
    internal static IEnumerable<string> Minions(GameEngine e, GameState s) =>
        GameEngine.EncounterPile(s, Zone.EncounterDeck, s.Villain.Pile)
            .Concat(GameEngine.EncounterPile(s, Zone.EncounterDiscard, s.Villain.Pile))
            .Where(c => e.Definition(s, c).Type == "minion" && !e.MatchesUniqueInPlay(s, c))
            .DistinctBy(c => s.Cards[c].DefinitionId);

    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Minions(e, s).Any();

    public override bool BeginAdditionalCost(GameEngine e, GameState s, string id, List<string> symbols)
    {
        var options = Minions(e, s).Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "engage", Symbols: symbols) })).ToList();
        if (options.Count == 0) throw new RuleViolation("No minion available for Hunted.");
        Operations.Move(s, id, Zone.Resolving);
        e.Pause(s, id, "Choose a minion to put into play engaged with you.", options);
        return true;
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var target = effect.TargetId!;
        if (effect.Detail == "engage")
        {
            Operations.Move(s, target, Zone.Resolving);
            e.ShufflePile(s, s.Villain.Pile);
            e.Prepend(s, effect with { Detail = "attach" });
            e.PutMinionIntoPlay(s, target);
            return;
        }
        if (!s.Zones[Zone.Minions].Contains(target))
        {
            Operations.Move(s, effect.SourceId, Zone.PlayerDiscard);
            return;
        }
        e.FinishPaidPlay(s, effect.SourceId, target, effect.Symbols ?? []);
    }

    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        s.Cards[id].AttachedTo = target;
        e.Prepend(s, new Effect(EffectKind.Stun, id, target));
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        var hero = s.Player.IdentityId;
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == s.Cards[id].AttachedTo &&
            s.Cards[hero].DefinitionId == "56001a" && !s.Cards[hero].Ready && Operations.CanReady(s, hero))
            yield return new(id, AbilityType.Interrupt, Effects: [new(EffectKind.ReadyHero, id)],
                Offer: ("Use Hunted?", "ready", "Ready Tigra"));
    }
}

[Card("56001b")]
internal sealed class UndercoverWork : CardScript
{
    static string? Find(GameState s) => s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard])
        .FirstOrDefault(c => s.Cards[c].DefinitionId == "56007");
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => !s.RoundUses.ContainsKey(id) && Find(s) != null;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, id);
        var hunted = Find(s)!;
        Move(s, hunted, Zone.Hand);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Search", "Greer Nelson added Hunted to hand.", id, hunted);
    }
}

[Card("56002")]
internal sealed class MoonKnight : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "search")
        {
            var options = Hunted.Minions(e, s).Select(c => (c, e.TargetName(s, c),
                new List<Effect> { effect with { TargetId = c, Detail = "engage" } })).ToList();
            if (options.Count > 0) e.Pause(s, id, "Choose a minion for Moon Knight.", options);
            else e.ShufflePile(s, s.Villain.Pile);
            return;
        }
        var target = effect.TargetId!;
        if (effect.Detail == "engage")
        {
            Move(s, target, Zone.Resolving);
            e.ShufflePile(s, s.Villain.Pile);
            e.Prepend(s, new Effect(EffectKind.Stun, id, target, Optional: true), effect with { Detail = "confuse" });
            e.PutMinionIntoPlay(s, target);
        }
        else if (s.Zones[Zone.Minions].Contains(target) && !e.HasKeyword(s, target, Keyword.Stalwart))
            e.EnemyStatus(s, target).Confused = 1;
    }
}

[Card("56003", "56004")]
internal sealed class HuntGear : CardScript
{
    static int Count(GameState s) => s.Zones[Zone.Minions].Count(c => GameEngine.EngagedPlayer(s, c) == s.Player);
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "56003" && s.Cards[id].Ready && s.Player.Form == Form.AlterEgo && e.SchemeTargets(s, id).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 1 + Count(s), "scheme", target);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "56004" && s.Cards[id].Ready ? Enumerable.Repeat("Physical", Math.Min(3, Count(s))) : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
}

[Card("56005")]
internal sealed class SharpClaws : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && w.Detail == "attack" && Controls(s, id) && s.Cards[id].Ready;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        w.Amount++;
        e.Pause(s, id, "Choose a keyword for this attack.",
            [("overkill", "Overkill", [new(EffectKind.Chosen, id, Detail: "overkill")]),
             ("piercing", "Piercing", [new(EffectKind.Chosen, id, Detail: "piercing")])]);
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var w = GameEngine.PendingWindow(s)!;
        if (effect.Detail == "overkill") w.Overkill = true;
        else w.Piercing = true;
    }
}

[Card("56006")]
internal sealed class CatLikeReflexes : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && s.Player.Form == Form.Hero &&
        w.TargetId == s.Player.IdentityId && w.Amount > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        w.Amount = Math.Max(0, w.Amount - 3);
        var choices = s.Zones[Zone.Minions].Where(c => GameEngine.EngagedPlayer(s, c) == s.Player &&
            !e.HasKeyword(s, c, Keyword.Stalwart) && e.EnemyStatus(s, c).Confused == 0)
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Confuse an engaged minion?", choices, true);
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => e.EnemyStatus(s, effect.TargetId!).Confused = 1;
}

[Card("56008")]
internal sealed class ToothAndClaw : CardScript
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override int OwnCostModifier(GameEngine e, GameState s, string id) =>
        -s.Zones[Zone.Minions].Count(c => GameEngine.EngagedPlayer(s, c) == s.Player);
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && e.EnemyTargets(s, true).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; return; }
        e.QueueTarget(s, id, EffectKind.Damage, 4, "attack");
        e.QueueTarget(s, id, EffectKind.Damage, 4, "attack");
    }
}

[Card("56009")]
internal sealed class FelineSenses : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; return; }
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 3, target == null ? "scheme" : GameEngine.Thwarting, target);
    }
    public override void ClearedByThwart(GameEngine e, GameState s, string id, string scheme)
    {
        var choices = s.Zones[Zone.Minions].Where(c => !e.HasKeyword(s, c, Keyword.Stalwart) && e.EnemyStatus(s, c).Stunned == 0)
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Stun, id, c) })).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Choose a minion to stun.", choices);
    }
}
