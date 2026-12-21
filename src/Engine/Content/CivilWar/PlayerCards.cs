using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56013", "56046")]
internal sealed class Conditioning : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat)
    {
        if (target != s.Player.IdentityId) return 0;
        if (stat == Stat.HitPoints) return 3;
        var power = s.Cards[source].DefinitionId == "56013" ? Stat.Attack : Stat.Defense;
        return s.Player.Form == Form.Hero && stat == power ? 1 : 0;
    }
}

[Card("56017")]
internal sealed class SavageStrike : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Player.Form == Form.Hero && w.Kind == WindowKind.BasicPower && w.Detail == "attack";
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount += 6;
        w.Piercing = true;
        return false;
    }
}

[Card("56019")]
internal sealed class Yellowjacket : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "search")],
                Offer: ("Use Yellowjacket?", "search", "Search the top 5 cards for an upgrade"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "search")
            Gamora.Zehoberei.SearchDeck(e, s, effect.SourceId, s.Zones[Zone.PlayerDeck].Take(5),
                c => e.Definition(s, c).Type == "upgrade", "Yellowjacket: choose an upgrade.");
        else Gamora.Zehoberei.Found(e, s, effect);
    }
}

[Card("56041")]
internal sealed class Patriot : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.MinionEntered && GameEngine.EngagedPlayer(s, w.TargetId) == s.Player &&
        s.Zones[Zone.Allies].Contains(id) && e.CanGainTough(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.GainTough(s, id);
        return false;
    }
}

[Card("56043")]
internal sealed class HiddenBase : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && s.Player.Form == Form.AlterEgo && s.Cards[id].Ready &&
        s.Cards[id].Counters.GetValueOrDefault("stronghold") > 0 && e.CanGainTough(s, s.Player.IdentityId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        e.SpendCounter(s, id, "stronghold");
        e.GainTough(s, s.Player.IdentityId);
        return false;
    }
}

[Card("56045")]
internal sealed class Excelsior : CardScript
{
    public override int WindowAbilityCost => 1;
    public override string WindowAbilityRequiredSymbol => "Energy";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && s.Player.Form == Form.Hero && e.EnemyTargets(s).Count > 0 &&
        e.CanPaySymbol(s, "Energy", id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 2, Detail: "damage"));
        return false;
    }
}

// A defense ability establishes the defender. Only an explicit declaration
// also completes the basic defense choice (Rules Reference, Defense).
internal abstract class AttackDefense : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero &&
        s.Activation is { Attack: true } a && a.EnemyId == w.SourceId && e.EnemyTargets(s).Contains(w.SourceId) &&
        (a.DefenderId == null || a.DefenderId == s.Player.IdentityId);

    public sealed override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var attack = s.Activation!;
        attack.DefenderId = attack.TargetId = s.Player.IdentityId;
        Defend(e, s, id, attack);
        return false;
    }
    protected abstract void Defend(GameEngine e, GameState s, string id, Activation attack);
}

[Card("56047", "56050")]
internal sealed class DefensiveInterrupt : AttackDefense
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        base.InterruptEligible(e, s, id, w) && (s.Cards[id].DefinitionId != "56047" || !s.Activation!.DefenderSelected);

    protected override void Defend(GameEngine e, GameState s, string id, Activation attack)
    {
        if (s.Cards[id].DefinitionId == "56047")
        {
            attack.DefenderSelected = true;
            attack.Defense = e.Value(s, s.Player.IdentityId, Stat.Defense);
        }
        else GameEngine.AddLastingEffect(s, new(LastingKind.Ability, id, 1, Expiry.EndOfPhase, s.Player.IdentityId));
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].DefinitionId == "56050" ? 1 : 0;
}

[Card("56010")]
internal sealed class TwoGunKid : CardScript
{
    static IEnumerable<string> Others(GameEngine e, GameState s, string id, string first) =>
        e.AllyAttackTargets(s, id).Where(c => c != first);
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyAttacking && w.SourceId == id && Others(e, s, id, w.TargetId).Any();

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Pause(s, id, "Choose the second enemy.", Others(e, s, id, w.TargetId).Select(c =>
            (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
        return false;
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != null)
        {
            if (e.EnemyTargets(s).Contains(effect.TargetId!))
                e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, effect.TargetId, effect.Amount, Detail: effect.Detail));
            return;
        }
        var w = GameEngine.PendingWindow(s)!;
        w.After.Insert(0, effect with { Amount = w.Amount, Detail = w.Overkill || e.HasKeyword(s, effect.SourceId, Keyword.Overkill)
            ? "ally-attack-overkill" : "ally-attack" });
    }
}

[Card("56012")]
internal sealed class AirCover : CardScript
{
    static IEnumerable<string> Tactics(GameEngine e, GameState s, string minion) =>
        s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c =>
            e.Definition(s, c).Type == "upgrade" && e.HasTrait(s, c, "Tactic") && e.PlayTargets(s, c).Contains(minion))
            .DistinctBy(c => s.Cards[c].DefinitionId);

    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.MinionEntered && s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("fuel") > 0 &&
        s.Zones[Zone.Minions].Contains(w.TargetId) && Tactics(e, s, w.TargetId).Any();

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        e.SpendCounter(s, id, "fuel");
        e.Pause(s, id, "Choose a Tactic upgrade.", Tactics(e, s, w.TargetId).Select(c =>
            (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
        return false;
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s, effect.TargetId!, Zone.Hand);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}

[Card("56016")]
internal sealed class CoupDeGrace : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.EnemyTargets(s, true).Where(m => s.Zones[Zone.Minions].Contains(m) && !e.HasTrait(s, m, "Elite") &&
            s.Cards.Values.Any(c => c.Zone == Zone.Upgrades && c.AttachedTo == m)).ToList();

    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; return; }
        if (target == null)
        {
            e.Pause(s, id, "Choose a minion to defeat.", PlayTargets(e, s, id).Select(m =>
                (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, id, m) })).ToList());
            return;
        }
        e.DefeatByAbility(s, target, id, attack: true, ignoreWhenDefeated: true);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        OnPlayed(e, s, effect.SourceId, effect.TargetId, []);
}

[Card("56052")]
internal sealed class IronLad : CardScript
{
    static IEnumerable<string> Allies(GameEngine e, GameState s, string id, Stat stat) =>
        s.Zones[Zone.Allies].Where(c => c != id && s.Cards[c].Ready && Controls(s, c) &&
            e.HasTrait(s, c, "Avenger") && e.Value(s, c, stat) > 0);
    static Stat Power(InterruptWindow w) => w.Kind == WindowKind.AllyAttacking ? Stat.Attack : Stat.Thwart;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AllyAttacking or WindowKind.AllyThwarting && w.SourceId == id && Allies(e, s, id, Power(w)).Any();
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Pause(s, id, "Choose an Avenger ally to exhaust.", Allies(e, s, id, Power(w)).Select(c =>
            (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, e.Value(s, c, Power(w))) })).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Exhaust(s, effect.TargetId!);
        GameEngine.PendingWindow(s)!.Amount += effect.Amount;
    }
}
