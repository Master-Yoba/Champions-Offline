using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Aggression aspect cards used by the Core She-Hulk starter (Core Set, faction aggression).

[Card("01050")]
internal sealed class Hulk : CardScript
{
    public override bool HasStat(GameState s,string id,Stat stat) => stat != Stat.Thwart;
    // Forced Response: after Hulk attacks, discard the top card of your deck. If its printed
    // resource has [physical] deal 2 damage to an enemy; [energy] deal 1 damage to each
    // character; [mental] discard Hulk; [wild] all of the above.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackResolved || ev.SourceId != id) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () => Smash(e, s, id));
    }
    private static void Smash(GameEngine e, GameState s, string id)
    {
        if (!e.EnsurePlayerDeck(s)) return;
        var top = s.Zones[Zone.PlayerDeck][0]; Move(s, top, Zone.PlayerDiscard);
        var symbols = e.Definition(s, top).Resources.Select(r => r.Symbol).ToHashSet();
        bool Has(string symbol) => symbols.Contains(symbol) || symbols.Contains("Wild");
        Emit(s, "Discard", "Hulk discarded " + e.Definition(s, top).Name + " from the top of the deck.", top);
        var results = new[] { "Physical", "Energy", "Mental" }.Where(Has).ToList();
        // RR v1.8 FAQ (Salvage): the resources are checked at once and their effects resolve in the order Hulk's controller
        // chooses (Q3.3 P9).
        if (results.Count > 1) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: Order + string.Join(",", results)));
        else e.Prepend(s, results.SelectMany(r => Result(e, s, id, r)).ToArray());
    }
    const string Order = "order:";
    static readonly Dictionary<string, string> Labels = new() { ["Physical"] = "Deal 2 damage to an enemy", ["Energy"] = "Deal 1 damage to each character", ["Mental"] = "Discard Hulk" };
    static IEnumerable<Effect> Result(GameEngine e, GameState s, string id, string symbol) => symbol switch
    {
        "Physical" when e.EnemyTargets(s).Count > 0 => [new(EffectKind.Target, id, Amount: 2, Detail: "damage")],
        // Each character is counted when the damage resolves: an enemy Hulk's attack defeated has left play by then.
        "Energy" => [new(EffectKind.Chosen, id, Detail: "each-character")],
        "Mental" when s.Zones[Zone.Allies].Contains(id) => [new(EffectKind.Discard, id, id)],
        _ => []
    };
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail?.StartsWith(Order) == true)
        {
            var left = effect.Detail[Order.Length..].Split(',').ToList();
            if (left.Count == 1) { e.Prepend(s, Result(e, s, id, left[0]).ToArray()); return; }
            e.Pause(s, id, "Hulk: choose the effect to resolve next.", left.Select(r => (r, Labels[r],
                Result(e, s, id, r).Append(new Effect(EffectKind.Chosen, id, Detail: Order + string.Join(",", left.Where(x => x != r)))).ToList())).ToList());
            return;
        }
        // Each character: every player's identity and allies in this game area (D039; Q3.3 E15), Hulk too, and every enemy.
        e.Prepend(s, GameEngine.FriendlyCharacters(s).SelectMany(c => GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.DamageFriendly, id, c, 1)))
            .Concat(e.EnemyTargets(s).Select(enemy => new Effect(EffectKind.Damage, id, enemy, 1, Detail: "damage"))).ToArray());
    }
}

[Card("01051")]
internal sealed class Tigra : CardScript
{
    // Response: after Tigra attacks and defeats a minion, heal 1 damage from her.
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyAttackResolved && w.SourceId == id && w.Defeated && e.Definition(s, w.TargetId).Type == "minion"
        && s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Damage > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.Cards[id].Damage--; Emit(s, "Heal", "Tigra healed 1 damage.", id, id, 1); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Heal 1 damage from Tigra.");
}

[Card("01052","06013","16041","28011")]
internal sealed class ChaseThemDown : CardScript
{
    // Response (thwart): after your hero attacks and defeats an enemy, remove 2 threat from a scheme.
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Defeated && (e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); }
        else e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 2, Detail: "scheme"));
        return false;
    }
}

// Relentless Assault: deal 5 damage to a minion; paid with a [physical] resource, it gains overkill.
[Card("01053","16044")]
internal sealed class RelentlessAssault() : AttackEvent(5)
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].ToList();
    protected override DamageSpec Attack(List<string> symbols) => new(DamageOrigin.Ability, Overkill: symbols.Any(x => x is "Physical" or "Wild"));
}

[Card("01054","18014","21044")] internal sealed class Uppercut() : AttackEvent(5);

[Card("01055","06016","10017","13015","25022","28015","45047")]
internal sealed class ThePowerOfAggression : CardScript
{
    public override (string Aspect, int Multiplier)? ResourceBonus => ("aggression", 2);
}

[Card("01056","04042")]
internal sealed class TacTeam : CardScript
{
    // Action: exhaust Tac Team and remove 1 attack counter from it → deal 2 damage to an enemy.
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("attack") > 0 && e.EnemyTargets(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.SpendCounter(s, id, "attack");
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 2, Detail: "damage"));
    }
}

[Card("01057","04041","18017","21045","25017")]
internal sealed class CombatTraining : CardScript
{
    // Your hero gets +1 ATK.
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && stat == Stat.Attack ? 1 : 0;
}
