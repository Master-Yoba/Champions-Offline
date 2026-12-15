using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Spdr;

// SP//dr's nemesis set: Giant Monster Attack, M.O.R.B.I.U.S., Energy Drain.
internal static class Energy
{
    // The resources of `symbol` (wild included) each source in hand or play can give, for "spend [energy][energy]".
    public static List<(string Id, string Label, int Amount)> Sources(GameEngine e, GameState s, string payingFor, string symbol) =>
        s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c)).Select(c => (c, e.TargetName(s, c), e.HandResources(s, c).Where(r => r.Symbol == symbol || r.Symbol == "Wild").Sum(r => r.Amount)))
            .Concat(e.ResourceAbilities(s, payingFor).GroupBy(a => a.Id).Select(g => (g.Key, e.TargetName(s, g.Key) + "'s resource", g.Count(a => a.Symbol == symbol || a.Symbol == "Wild"))))
            .Where(x => x.Item3 > 0).ToList();
    public static int Available(GameEngine e, GameState s, string payingFor, string symbol) => Sources(e, s, payingFor, symbol).Sum(x => x.Amount);
    // Spend `left` resources of `symbol`, one source at a time (a source giving two pays two).
    public static void Spend(GameEngine e, GameState s, string id, string symbol, int left, string prompt)
    {
        var sources = Sources(e, s, id, symbol);
        if (left <= 0 || sources.Count == 0) return;
        e.Pause(s, id, $"{prompt} ({left} left).", sources.Select(x => (x.Id, $"Spend {x.Label}", new List<Effect> { new(EffectKind.Chosen, id, x.Id, left, Detail: "spend:" + symbol) })).ToList());
    }
    // The continuation of Spend: true when it handled the effect.
    public static bool Spent(GameEngine e, GameState s, Effect effect, string prompt)
    {
        if (effect.Detail?.StartsWith("spend:", StringComparison.Ordinal) != true) return false;
        var symbol = effect.Detail[6..]; var source = effect.TargetId!;
        if (Sources(e, s, effect.SourceId, symbol).FirstOrDefault(x => x.Id == source) is not { Id: not null } chosen) return true;
        e.SpendOne(s, effect.SourceId, source, symbol);
        Spend(e, s, effect.SourceId, symbol, effect.Amount - chosen.Amount, prompt);
        return true;
    }
}
// Giant Monster Attack. As an additional cost to thwart this scheme, you must spend a [energy] resource: it is not a target of a
// thwart without one, and the resource is spent as the thwart removes its threat.
[Card("31026")]
internal sealed class GiantMonsterAttack : CardScript
{
    public override bool ThwartCostPayable(GameEngine e, GameState s, string id) => Energy.Available(e, s, id, "Energy") > 0;
    public override void ThreatThwarted(GameEngine e, GameState s, string id, string source, string scheme, int removed)
    {
        if (scheme == id) e.Prepend(s, new Effect(EffectKind.Chosen, id, Amount: 1, Detail: "pay"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "pay") Energy.Spend(e, s, effect.SourceId, "Energy", 1, "Giant Monster Attack: spend a [energy] resource to thwart it");
        else Energy.Spent(e, s, effect, "Giant Monster Attack: spend a [energy] resource to thwart it");
    }
}
// M.O.R.B.I.U.S. Forced Response: after the engaged player generates any number of resources, deal an equal amount of damage to
// that player's hero (RR v1.8 errata). Paying a cost with hand cards or resource abilities generates them (FFG ruling, April 4,
// 2025); in alter-ego form there is no hero to damage.
[Card("31027")]
internal sealed class Morbius : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.ResourcesGenerated && ev.Amount > 0 && s.Zones[Zone.Minions].Contains(id) && GameEngine.EngagedWithYou(s, id) && s.Player.Form == Form.Hero)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, ev.Amount)]);
    }
}
// Energy Drain. When Revealed (Alter-Ego): choose to either spend [energy][energy] resources or exhaust your identity. When
// Revealed (Hero): choose to either spend [energy][energy] or take 3 damage. An option that cannot be resolved cannot be chosen
// (FFG ruling, May 18, 2023): an exhausted identity, or a tough status card that would prevent the damage.
[Card("31028")]
internal sealed class EnergyDrain : CardScript
{
    const string Prompt = "Energy Drain: spend [energy][energy]";
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hero = s.Player.Form == Form.Hero;
        var spend = Energy.Available(e, s, id, "Energy") >= 2;
        var other = hero ? s.Player.Status.Tough == 0 : s.Cards[s.Player.IdentityId].Ready;
        var choices = new List<(string, string, List<Effect>)>();
        if (spend) choices.Add(("spend", "Spend [energy][energy]", [new(EffectKind.Chosen, id, Amount: 2, Detail: "spend")]));
        if (other || !spend) choices.Add(hero ? ("damage", "Take 3 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 3)]) : ("exhaust", "Exhaust your identity", [new(EffectKind.Chosen, id, Detail: "exhaust")]));
        e.Pause(s, id, "Energy Drain: choose.", choices);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "spend") Energy.Spend(e, s, effect.SourceId, "Energy", effect.Amount, Prompt);
        else if (effect.Detail == "exhaust") { if (s.Cards[s.Player.IdentityId].Ready) Exhaust(s, s.Player.IdentityId); Emit(s, "Exhaust", "Energy Drain: your identity is exhausted.", effect.SourceId); }
        else Energy.Spent(e, s, effect, Prompt);
    }
}
