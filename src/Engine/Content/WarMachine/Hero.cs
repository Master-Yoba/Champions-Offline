using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WarMachine;

// War Machine (MC23, Leadership starter). Ammo counters sit on his identity: 5 placed as he changes to hero form, all
// discarded as he changes to alter-ego. His events remove ammo as part of their cost; a Gauntlet Gun spent for one of them
// places the ammo it may then use (FFG ruling 28).
internal static class Ammo
{
    public const string Counter = "ammo";
    public static int Count(GameState s) => s.Cards[s.Player.IdentityId].Counters.GetValueOrDefault(Counter);
    public static void Place(GameState s, int amount, string source)
    {
        var id = s.Player.IdentityId;
        s.Cards[id].Counters[Counter] = Count(s) + amount;
        Emit(s, "Counter", $"{amount} ammo counter(s) placed on War Machine ({Count(s)}).", source, id, amount);
    }
    public static bool Remove(GameState s, int amount, string source)
    {
        if (Count(s) < amount) return false;
        s.Cards[s.Player.IdentityId].Counters[Counter] = Count(s) - amount;
        Emit(s, "Counter", $"{amount} ammo counter(s) removed from War Machine ({Count(s)}).", source, s.Player.IdentityId, amount);
        return true;
    }
    // A War Machine card: his signature cards (Gauntlet Gun: "a War Machine event"; James Rhodes's action).
    public static bool Card(GameEngine e, GameState s, string id) => e.Definition(s, id).SetCode == "warm" && e.Definition(s, id).Aspect == "hero";
    // Ready Gauntlet Guns that could supply ammo while paying for a War Machine event.
    public static int Guns(GameState s) => s.Zones[Zone.Upgrades].Count(u => s.Cards[u].DefinitionId == GauntletGun.Code && s.Cards[u].Ready && Controls(s, u));
}

// Locked and Loaded — Response: after you change to this form, place 5 ammo counters on War Machine.
[Card("23001a")]
internal sealed class WarMachineHero : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.FormChanged || ev.Amount != 0 || ev.SourceId != id || s.Player.IdentityId != id || s.Player.Form != Form.Hero) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Locked and Loaded: place 5 ammo counters?", "load", "Place 5 ammo counters"), Effects: [new(EffectKind.Chosen, id, Detail: "load")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "load") Ammo.Place(s, 5, effect.SourceId); }
}
// James Rhodes. Action: choose a War Machine card in your discard pile and shuffle it into your deck (limit once per phase:
// Caleb's ruling). Forced Response: after you change to this form, discard each ammo counter from your identity.
[Card("23001b")]
internal sealed class JamesRhodes : CardScript
{
    static string Limit(GameState s) => "james-rhodes:" + s.Player.Id + ":" + s.Phase;
    static List<string> Cards(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => Ammo.Card(e, s, c)).ToList();
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && Cards(e, s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit(s));
        e.Pause(s, id, "James Rhodes: shuffle a War Machine card from your discard pile into your deck.", Cards(e, s).DistinctBy(c => s.Cards[c].DefinitionId).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "shuffle") })).ToList());
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.FormChanged && ev.Amount == 0 && ev.SourceId == id && s.Player.IdentityId == id && s.Player.Form == Form.AlterEgo && Ammo.Count(s) > 0)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { var n = Ammo.Count(s); Ammo.Remove(s, n, id); });
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "shuffle" || !s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!)) return;
        Move(s, effect.TargetId!, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Shuffle", "James Rhodes shuffles " + e.Definition(s, effect.TargetId!).Name + " into his deck.", effect.SourceId);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Shuffle a War Machine card from your discard pile into your deck";
}

// Iron Man (ally). Response: after Iron Man enters play, search your deck and discard pile for a Tech upgrade and add it
// to your hand. Shuffle your deck.
[Card("23002")]
internal sealed class IronManAlly : CardScript
{
    static List<string> Tech(GameEngine e, GameState s) => s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c => e.Definition(s, c).Type == "upgrade" && e.HasTrait(s, c, "Tech")).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id))
            yield return new(id, AbilityType.Response, Offer: ("Iron Man: search for a Tech upgrade?", "search", "Search your deck and discard pile"), Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "search")
        {
            var found = Tech(e, s).DistinctBy(c => (s.Cards[c].DefinitionId, s.Cards[c].Zone)).ToList();
            if (found.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", "Iron Man found no Tech upgrade.", id); return; }
            e.Pause(s, id, "Iron Man: add a Tech upgrade to your hand.", found.Select(c => (c, e.Definition(s, c).Name + (s.Cards[c].Zone == Zone.PlayerDiscard ? " (discard pile)" : " (deck)"), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "take") })).ToList());
            return;
        }
        if (effect.Detail == "take" && s.Cards[effect.TargetId!].Zone is Zone.PlayerDeck or Zone.PlayerDiscard) { Move(s, effect.TargetId!, Zone.Hand); Emit(s, "Search", "Iron Man adds " + e.Definition(s, effect.TargetId!).Name + " to your hand.", id); }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}
// Munitions Bunker. Alter-Ego Action: exhaust Munitions Bunker → place 2 ammo counters here. Hero Action: exhaust Munitions
// Bunker → move each ammo counter here to War Machine.
[Card("23003")]
internal sealed class MunitionsBunker : CardScript
{
    public override string CounterType => Ammo.Counter;
    public override int AbilityCount => 2;
    public override bool CanUseAbility(GameEngine e, GameState s, string id, int index) =>
        s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready && (index == 0 ? s.Player.Form == Form.AlterEgo : s.Player.Form == Form.Hero && s.Cards[id].Counters.GetValueOrDefault(Ammo.Counter) > 0);
    public override void ActivateAbility(GameEngine e, GameState s, string id, int index, string? target)
    {
        Exhaust(s, id);
        if (index == 0) { s.Cards[id].Counters[Ammo.Counter] = s.Cards[id].Counters.GetValueOrDefault(Ammo.Counter) + 2; Emit(s, "Counter", "Munitions Bunker: 2 ammo counters placed here.", id); return; }
        var moved = s.Cards[id].Counters.GetValueOrDefault(Ammo.Counter); s.Cards[id].Counters.Remove(Ammo.Counter);
        Ammo.Place(s, moved, id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => index == 0 ? "Place 2 ammo counters here" : "Move the ammo counters here to War Machine";
}
// Upgraded Chassis. War Machine gains the Aerial trait. Hero Response: after you change to hero form, exhaust Upgraded
// Chassis → give War Machine a tough status card.
[Card("23004")]
internal sealed class UpgradedChassis : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Zones[Zone.Upgrades].Contains(source) && s.Players.Any(p => p.IdentityId == target && p.Id == (s.Cards[source].ControllerId ?? s.Cards[source].OwnerId) && p.Form == Form.Hero) ? ["Aerial"] : [];
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.FormChanged && ev.Amount == 0 && ev.SourceId == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready && s.Player.Status.Tough == 0)
            yield return new(id, AbilityType.Response, Offer: ("Upgraded Chassis: exhaust for a tough status card?", "tough", "Gain a tough status card"), Effects: [new(EffectKind.Chosen, id, Detail: "tough")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "tough" || !s.Cards[effect.SourceId].Ready) return;
        Exhaust(s, effect.SourceId); s.Player.Status.Tough = 1; Emit(s, "Status", "Upgraded Chassis: War Machine gains a tough status card.", effect.SourceId);
    }
}
// Gauntlet Gun. Resource: exhaust Gauntlet Gun → generate a [wild] resource for a War Machine event and place 1 ammo counter
// on War Machine (only toward a War Machine event: FFG rulings 48, 87; even when it overpays: ruling, January 2026).
[Card(Code)]
internal sealed class GauntletGun : CardScript
{
    public const string Code = "23005";
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) => payingFor is not null && e.Definition(s, payingFor).Type == "event" && Ammo.Card(e, s, payingFor);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) { Exhaust(s, id); Ammo.Place(s, 1, id); }
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Generate a [wild] resource for a War Machine event and place 1 ammo counter.", "Requires a War Machine event payment and a ready Gauntlet Gun."));
}
// A War Machine weapon upgrade's Hero Action (attack): exhaust it (and remove ammo) → damage to an enemy. Stunned, the costs
// are paid and the status card replaces the damage.
internal abstract class WeaponUpgrade : CardScript
{
    protected abstract int AmmoCost { get; }
    protected abstract int Damage { get; }
    protected virtual string Detail => "attack";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready && Ammo.Count(s) >= AmmoCost && (e.EnemyTargets(s, true).Count > 0 || s.Player.Status.Stunned > 0);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Ammo.Remove(s, AmmoCost, id);
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        e.Pause(s, id, $"{e.Definition(s, id).Name}: deal {Damage} damage to an enemy.", e.EnemyTargets(s, true).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Damage, id, t, Damage, Detail: Detail), new(EffectKind.Chosen, id, Detail: "after") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => After(e, s, effect.SourceId);
    protected virtual void After(GameEngine e, GameState s, string id) { }
}
// Missile Launcher. Hero Action (attack): exhaust Missile Launcher and remove 1 ammo counter from War Machine → deal 2
// damage to an enemy. This attack gains ranged.
[Card("23006")]
internal sealed class MissileLauncher : WeaponUpgrade
{
    protected override int AmmoCost => 1;
    protected override int Damage => 2;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Ranged && source == target ? 1 : 0;
}
// Shoulder Cannon. Hero Action (attack): exhaust Shoulder Cannon → deal 1 damage to an enemy. You may remove 1 ammo from War
// Machine to ready Shoulder Cannon.
[Card("23007")]
internal sealed class ShoulderCannon : WeaponUpgrade
{
    protected override int AmmoCost => 0;
    protected override int Damage => 1;
    protected override void After(GameEngine e, GameState s, string id)
    {
        if (Ammo.Count(s) == 0 || s.Cards[id].Ready || !s.Zones[Zone.Upgrades].Contains(id)) return;
        e.Pause(s, id, "Shoulder Cannon: remove 1 ammo counter to ready it?", [("ready", "Remove 1 ammo: ready Shoulder Cannon", [new(EffectKind.Chosen, id, Detail: "ready")])], optional: true);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "ready") { if (Ammo.Remove(s, 1, effect.SourceId)) { Ready(s, effect.SourceId); Emit(s, "Ready", "Shoulder Cannon readies.", effect.SourceId); } return; }
        base.HandleEffect(e, s, effect);
    }
}
// A War Machine event whose cost removes ammo counters: playable when his ammo, with what ready Gauntlet Guns could add,
// covers it; checked once the resources are spent (FFG ruling 28).
internal abstract class AmmoEvent : CardScript
{
    protected abstract int AmmoCost { get; }
    public override bool HasPaidRequirement => true;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Ammo.Count(s) + Ammo.Guns(s) >= AmmoCost;
    public override bool PaidRequirementMet(GameEngine e, GameState s, string id) => Ammo.Count(s) >= AmmoCost;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        Ammo.Remove(s, AmmoCost, id);
        Resolve(e, s, id, target);
    }
    protected abstract void Resolve(GameEngine e, GameState s, string id, string? target);
}
// Repulsor Beam. Hero Action (attack): remove 1 ammo counter from War Machine → deal 4 damage to an enemy.
[Card("23008")]
internal sealed class RepulsorBeam : AmmoEvent
{
    protected override int AmmoCost => 1;
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    protected override void Resolve(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        e.QueueTarget(s, id, EffectKind.Damage, 4, "attack", target);
    }
}
// Targeted Strike. Hero Action (thwart): remove 1 ammo counter from War Machine → remove 3 threat from a scheme.
[Card("23009")]
internal sealed class TargetedStrike : AmmoEvent
{
    protected override int AmmoCost => 1;
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    protected override void Resolve(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 3, "scheme", target);
    }
}
// Scorched Earth. Hero Action: remove 3 ammo counters from War Machine → deal 3 damage to each enemy in play.
[Card("23010")]
internal sealed class ScorchedEarth : AmmoEvent
{
    protected override int AmmoCost => 3;
    protected override void Resolve(GameEngine e, GameState s, string id, string? target)
    {
        foreach (var enemy in e.EnemyTargets(s).ToList()) s.Queue.Add(new(EffectKind.Damage, id, enemy, 3, Detail: "damage"));
    }
}
// Full Auto. Hero Action (attack): remove 4 ammo counters from War Machine and choose an enemy → deal 8 damage to that
// enemy. This attack gains overkill.
[Card("23011")]
internal sealed class FullAuto : AmmoEvent
{
    protected override int AmmoCost => 4;
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    protected override void Resolve(GameEngine e, GameState s, string id, string? target)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        e.QueueTarget(s, id, EffectKind.Damage, 8, "attack-overkill", target);
    }
}
