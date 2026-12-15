using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// Groot (The Galaxy's Most Wanted, Protection starter: rulebook p. 20). Growth counters sit on his identity card in both
// forms. "To a maximum of 10" applies to each ability on its own (FFG ruling, March 2026): an ability does not raise the
// count above 10, and a count already above 10 stays.
internal static class Growth
{
    public static bool IsGroot(GameState s, string id) => s.Cards.TryGetValue(id, out var c) && c.DefinitionId is "16001a" or "16001b";
    // Groot in play as an identity: yours, else another player's (Flora and Fauna from Rocket Raccoon).
    public static string? Groot(GameState s) => IsGroot(s, s.Player.IdentityId) ? s.Player.IdentityId : s.Players.Where(p => !p.Eliminated).Select(p => p.IdentityId).FirstOrDefault(i => IsGroot(s, i));
    public static int Count(GameState s, string? groot) => groot is null ? 0 : s.Cards[groot].Counters.GetValueOrDefault("growth");
    public static void Place(GameState s, string groot, int amount, string source)
    {
        var now = Count(s, groot); var next = now >= 10 ? now : Math.Min(10, now + amount);
        if (next == now) return;
        s.Cards[groot].Counters["growth"] = next;
        Emit(s, "Growth", $"Groot: {next} growth counter(s).", groot, source);
    }
    public static int Remove(GameState s, string groot, int amount, string source)
    {
        var now = Count(s, groot); var removed = Math.Min(now, amount);
        if (removed == 0) return 0;
        if (now - removed == 0) s.Cards[groot].Counters.Remove("growth"); else s.Cards[groot].Counters["growth"] = now - removed;
        Emit(s, "Growth", $"Groot: {removed} growth counter(s) removed, {now - removed} left.", groot, source);
        return removed;
    }
}
// Flora Colossus — Forced Interrupt: when Groot would take any amount of damage, remove that many growth counters from him;
// for each counter removed, prevent 1 of that damage (as much as there are; a tough status card comes first: rulebook FAQ).
[Card("16001a")]
internal sealed class GrootHero : CardScript
{
    public override int PreventIdentityDamage(GameEngine e, GameState s, string id, int amount) => Growth.Remove(s, id, amount, id);
}
// Growth Spurt — Action: place 2 growth counters on Groot (to a maximum of 10). (Limit once per round.)
[Card("16001b")]
internal sealed class GrootAlterEgo : CardScript
{
    static string Limit(GameState s) => "growth-spurt:" + s.Player.Id;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && Growth.Count(s, id) < 10;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { UseLimit(s.RoundUses, Limit(s)); Growth.Place(s, id, 2, id); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Growth Spurt: 2 growth counters";
}
// Action: place 2 growth counters on Groot (to a maximum of 10).
[Card("16002")]
internal sealed class Fruition : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Growth.IsGroot(s, s.Player.IdentityId) && Growth.Count(s, s.Player.IdentityId) < 10;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Growth.Place(s, s.Player.IdentityId, 2, id);
}
// Hero Action (thwart): remove threat from a scheme equal to the number of growth counters on Groot.
[Card("16003")]
internal sealed class IAmGroot : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Growth.IsGroot(s, s.Player.IdentityId);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        e.QueueTarget(s, id, EffectKind.RemoveThreat, Growth.Count(s, s.Player.IdentityId), "scheme", target);
    }
}
// Hero Action (attack): deal damage to an enemy equal to the number of growth counters on Groot.
[Card("16004")]
internal sealed class IAmGrootShout : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Growth.IsGroot(s, s.Player.IdentityId);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        e.QueueTarget(s, id, EffectKind.Damage, Growth.Count(s, s.Player.IdentityId), "attack", target);
    }
}
// Hero Action (attack): deal 5 damage to an enemy. If this attack defeats that enemy, place 1 growth counter on Groot.
[Card("16005")]
internal sealed class RootStomp : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id) || target is null) return;
        var villain = s.Cards[target].Zone == Zone.Villain ? s.Villains.FirstOrDefault(v => v.CardId == target) : null;
        var stage = villain?.Stage;
        s.Queue.Add(new(EffectKind.Damage, id, target, 5, Detail: "attack"));
        s.Queue.Add(new(EffectKind.Chosen, id, target, stage ?? 0));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var target = effect.TargetId!;
        // Defeated: a minion left play; a villain stage left (another stage, or the villain is out).
        var defeated = s.Cards[target].Zone is not (Zone.Minions or Zone.Villain);
        if (defeated && Growth.IsGroot(s, s.Player.IdentityId)) Growth.Place(s, s.Player.IdentityId, 1, effect.SourceId);
    }
}
// Hero Action: remove up to 4 growth counters from Groot → choose that many friendly characters; give each a tough status
// card.
[Card("16006")]
internal sealed class WeAreGroot : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Growth.Count(s, s.Player.IdentityId) > 0 && Growth.IsGroot(s, s.Player.IdentityId);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var max = Math.Min(4, Growth.Count(s, s.Player.IdentityId));
        var friends = GameEngine.FriendlyCharacters(s);
        e.PauseMulti(s, id, $"\"We Are Groot\": choose up to {max} friendly characters for a tough status card.",
            friends.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "tough") })).ToList(), 1, Math.Min(max, friends.Count));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "tough" && effect.TargetId is { } c) { e.GainTough(s, c); Emit(s, "Status", e.TargetName(s, c) + " is tough.", c); return; }
        if (effect.Amount > 0) Growth.Remove(s, s.Player.IdentityId, effect.Amount, effect.SourceId);
    }
}
// Alter-Ego Action: exhaust Fertile Ground → place 1 growth counter on Groot (to a maximum of 10) and draw 1 card.
[Card("16007")]
internal sealed class FertileGround : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { if (Growth.IsGroot(s, s.Player.IdentityId)) Growth.Place(s, s.Player.IdentityId, 1, id); e.DrawCards(s, 1); }
}
// Hero Interrupts on Groot's basic powers and defense: remove growth counters and exhaust the upgrade for a bonus.
internal abstract class Vines : CardScript
{
    protected virtual int Cost => 1;
    protected bool Usable(GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && Growth.Count(s, s.Player.IdentityId) >= Cost;
    protected void Pay(GameState s, string id) { Growth.Remove(s, s.Player.IdentityId, Cost, id); Exhaust(s, id); }
}
// Entangling Vines: when Groot makes a basic thwart → +2 THW for that thwart.
[Card("16008")]
internal sealed class EntanglingVines : Vines
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.BasicPower && w.Detail == "thwart" && Usable(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Pay(s, id); w.Amount += 2; return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Remove 1 growth counter, exhaust Entangling Vines: +2 THW.");
}
// Lashing Vines — Hero Response: after Groot uses a basic power, remove 2 growth counters and exhaust it → ready Groot.
[Card("16009")]
internal sealed class LashingVines : Vines
{
    protected override int Cost => 2;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.BasicPowerUsed || ev.SourceId != s.Player.IdentityId || !Usable(s, id) || s.Cards[s.Player.IdentityId].Ready || !CanReady(s, s.Player.IdentityId)) yield break;
        yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id)], Offer: ("Lashing Vines: remove 2 growth counters to ready Groot?", "use", "Ready Groot"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (!Usable(s, effect.SourceId)) return; Pay(s, effect.SourceId); Ready(s, s.Player.IdentityId); }
}
// Vine Shield: when Groot defends against an attack → +3 DEF for that attack.
[Card("16010")]
internal sealed class VineShield : Vines
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.HeroDefending && Usable(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Pay(s, id); if (s.Activation is { } a) { if (a.Defense > 0) a.Defense += 3; a.DefenseBonus += 3; }
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Remove 1 growth counter, exhaust Vine Shield: +3 DEF.");
}
// Vine Spikes: when Groot makes a basic attack → +2 ATK for that attack.
[Card("16011")]
internal sealed class VineSpikes : Vines
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.BasicPower && w.Detail == "attack" && Usable(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Pay(s, id); w.Amount += 2; return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Remove 1 growth counter, exhaust Vine Spikes: +2 ATK.");
}
// Wilt (obligation). You may flip to alter-ego form. Choose: exhaust your alter-ego → remove Wilt from the game; or remove 3
// growth counters from Groot (if none were removed, this card gains surge). Discard this obligation.
[Card("16025")]
internal sealed class Wilt : MarvelChampions.Local.Engine.Content.CoreSet.ObligationCard
{
    protected override string ConsequenceLabel => "Remove 3 growth counters from Groot";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        if (Growth.Remove(s, s.Player.IdentityId, 3, id) == 0) e.Surge(s, id);
    }
}
// Blazing Inferno. Forced Response: after the villain phase begins, deal 2 indirect damage to each player.
[Card("16026")]
internal sealed class BlazingInferno : CardScript
{
    public const string Code = "16026";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.VillainPhaseBegan && s.Zones[Zone.SideSchemes].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Effects: GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.IndirectDamage, id, Amount: 2)]));
    }
}
// Furnax. Forced Response: after Furnax activates, deal 2 indirect damage to each player.
[Card("16027")]
internal sealed class Furnax : CardScript
{
    public const string Code = "16027";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId == id && ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed)
            yield return new(id, AbilityType.ForcedResponse, Effects: GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.IndirectDamage, id, Amount: 2)]));
    }
}
// Fan the Flames. When Revealed: take 2 indirect damage, 1 more if Blazing Inferno is in play and 1 more if Furnax is.
[Card("16028")]
internal sealed class FanTheFlames : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var amount = 2 + (s.Zones[Zone.SideSchemes].Any(c => s.Cards[c].DefinitionId == BlazingInferno.Code) ? 1 : 0) + (s.Zones[Zone.Minions].Any(c => s.Cards[c].DefinitionId == Furnax.Code) ? 1 : 0);
        e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: amount));
    }
}
