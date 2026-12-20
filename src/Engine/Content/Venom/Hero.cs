using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Venom;

// Venom (MC20, Justice starter). Both faces let him control 1 more restricted upgrade. Several of his events check which
// resources paid for them: "using only [type]" resources, wild ones standing in (as Hulk's).
internal static class Symbiote
{
    public static bool Weapon(GameEngine e, GameState s, string id) => e.HasTrait(s, id, "Weapon");
    public static List<string> Weapons(GameEngine e, GameState s) => s.Zones[Zone.Upgrades].Where(u => Weapon(e, s, u)).ToList();
    public static bool Only(List<string> symbols, string symbol) => symbols.Count > 0 && symbols.All(v => v == symbol || v == "Wild");
    public static List<(string, string, List<Effect>)> Choices(GameEngine e, GameState s, IEnumerable<string> ids, string source, string? detail = null) =>
        ids.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, source, c, Detail: detail) })).ToList();
    // Discard from the top of the deck until a card matches, then add it to hand; it stops at a deck reset.
    public static string? DigFor(GameEngine e, GameState s, Func<string, bool> match) => e.DigPlayerDeck(s, match);
    // Search the whole deck for one card (one per name offered), add it to hand, shuffle.
    public static void Search(GameEngine e, GameState s, string source, Func<string, bool> match, string prompt)
    {
        var found = s.Zones[Zone.PlayerDeck].Where(match).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
        if (found.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", e.Definition(s, source).Name + " found nothing.", source); return; }
        e.Pause(s, source, prompt, found.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, source, c, Detail: "found") })).ToList());
    }
    public static void Found(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.PlayerDeck].Contains(effect.TargetId!)) { Move(s, effect.TargetId!, Zone.Hand); Emit(s, "Search", e.Definition(s, effect.SourceId).Name + " added " + e.Definition(s, effect.TargetId!).Name + " to your hand.", effect.SourceId, effect.TargetId); }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}
// You can control 1 additional upgrade that has the restricted keyword. Symbiotic Bond — Resource: take 1 damage → generate a
// [wild] resource. (Limit once per phase.) Costs are paid together: at 1 hit point he can still use it (FFG ruling).
[Card("20001a")]
internal sealed class VenomHero : CardScript
{
    static string Limit(GameState s) => $"symbiotic-bond:{s.Player.Id}:{s.Phase}";
    public override int RestrictedBonus(GameEngine e, GameState s, string id) => id == s.Player.IdentityId ? 1 : 0;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit(s)) == 0 ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id)
    {
        UseLimit(s.RoundUses, Limit(s));
        s.Queue.Insert(0, new Effect(EffectKind.DamageFriendly, id, id, 1));
        Emit(s, "Resource", "Symbiotic Bond: Venom takes 1 damage for a wild resource.", id);
    }
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Symbiotic Bond: take 1 damage, generate a wild resource.", "Once per phase."));
}
// You can control 1 additional upgrade that has the restricted keyword. Armed and Ready — Setup: discard cards from the top
// of your deck until you discard a weapon upgrade, then add that card to your hand.
[Card("20001b")]
internal sealed class FlashThompson : CardScript
{
    public override int RestrictedBonus(GameEngine e, GameState s, string id) => id == s.Player.IdentityId ? 1 : 0;
    public override void PlayerSetup(GameEngine e, GameState s, string id)
    {
        if (Symbiote.DigFor(e, s, c => e.Definition(s, c).Type == "upgrade" && Symbiote.Weapon(e, s, c)) is { } weapon)
            Emit(s, "Setup", "Armed and Ready: Flash Thompson adds " + e.Definition(s, weapon).Name + " to his hand.", id, weapon);
    }
}
// Hero Action (thwart): remove 3 threat from a scheme. If you paid for this card using only [mental] resources, confuse an
// enemy.
[Card("20002")]
internal sealed class BehindEnemyLines : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 3, "scheme");
        if (Symbiote.Only(symbols, "Mental") && e.EnemyTargets(s).Where(t => e.EnemyStatus(s, t).Confused == 0).ToList() is { Count: > 0 } enemies)
            s.Queue.Add(new(EffectKind.Chosen, id, Detail: "confuse"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "confuse") { if (e.EnemyTargets(s).Where(t => e.EnemyStatus(s, t).Confused == 0).ToList() is { Count: > 0 } enemies) e.Pause(s, effect.SourceId, "Behind Enemy Lines: confuse an enemy.", Symbiote.Choices(e, s, enemies, effect.SourceId, "confused")); return; }
        if (effect.TargetId is { } enemy && e.EnemyTargets(s).Contains(enemy)) { e.EnemyStatus(s, enemy).Confused = 1; Emit(s, "Status", e.TargetName(s, enemy) + " is confused.", effect.SourceId, enemy); }
    }
}
// Hero Interrupt (defense): when the villain initiates an attack against you, cancel that attack. If you paid for this card
// using only [physical] resources, stun the villain. (He has still defended: FFG ruling 114.)
[Card("20003")]
internal sealed class GraspingTendrils : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && GameEngine.IsVillain(s, w.SourceId) && s.Activation is { Attack: true, AtAlly: false } a && a.EnemyId == w.SourceId && a.TargetId == s.Player.IdentityId;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w, List<string> symbols)
    {
        if (s.Activation is { } a) a.Cancelled = true;
        if (Symbiote.Only(symbols, "Physical") && e.EnemyTargets(s).Contains(w.SourceId)) { e.EnemyStatus(s, w.SourceId).Stunned = 1; Emit(s, "Status", e.TargetName(s, w.SourceId) + " is stunned.", id, w.SourceId); }
        return false;
    }
}
// Action: search your deck for a weapon upgrade and add it to your hand. Shuffle your deck.
[Card("20004")]
internal sealed class LockedAndLoaded : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        Symbiote.Search(e, s, id, c => e.Definition(s, c).Type == "upgrade" && Symbiote.Weapon(e, s, c), "Locked and Loaded: choose a weapon upgrade.");
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "found") Symbiote.Found(e, s, effect); }
}
// Hero Action: ready Venom and each weapon upgrade you control.
[Card("20005")]
internal sealed class RunAndGun : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId);
        foreach (var weapon in Symbiote.Weapons(e, s)) s.Cards[weapon].Ready = true;
        Emit(s, "Ready", "Run and Gun readies Venom and his weapons.", id);
    }
}
// Hero Action (attack): deal 5 damage to an enemy. If you paid for this card using only [energy] resources, this attack
// gains overkill.
[Card("20006")]
internal sealed class SavageAttack() : AttackEvent(5)
{
    protected override DamageSpec Attack(List<string> symbols) => new(DamageOrigin.Ability, Overkill: Symbiote.Only(symbols, "Energy"));
}
// Alter-Ego Action: exhaust Project Rebirth 2.0 → choose to either draw 1 card or heal 3 damage from Flash Thompson.
[Card("20007")]
internal sealed class ProjectRebirth : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var options = new List<(string, string, List<Effect>)> { ("draw", "Draw 1 card", [new(EffectKind.Draw, id, Amount: 1)]) };
        if (s.Player.Health < s.Player.MaxHealth) options.Add(("heal", "Heal 3 damage from Flash Thompson", [new(EffectKind.Heal, id, s.Player.IdentityId, 3)]));
        e.Pause(s, id, "Project Rebirth 2.0: choose one.", options);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Project Rebirth 2.0: draw 1 or heal 3";
}
// Restricted. Hero Action: exhaust Multi-Gun → choose one: deal 2 damage to an enemy; or choose a player, deal 1 damage to
// each minion engaged with that player; or remove 2 threat from a scheme. (Not labelled: neither an attack nor a thwart.)
[Card("20008")]
internal sealed class MultiGun : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && (e.EnemyTargets(s).Count > 0 || e.SchemeTargets(s, id).Count > 0);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var options = new List<(string, string, List<Effect>)>();
        if (e.EnemyTargets(s).Count > 0) options.Add(("damage", "Deal 2 damage to an enemy", [new(EffectKind.Target, id, Amount: 2, Detail: "damage")]));
        if (s.Zones[Zone.Minions].Count > 0) options.Add(("minions", "Deal 1 damage to each minion engaged with a player", [new(EffectKind.Chosen, id, Detail: "minions")]));
        if (e.SchemeTargets(s, id).Count > 0) options.Add(("threat", "Remove 2 threat from a scheme", [new(EffectKind.Target, id, Amount: 2, Detail: "scheme")]));
        e.Pause(s, id, "Multi-Gun: choose one.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        e.ChoosePlayer(s, effect.SourceId, "Multi-Gun: choose a player.", () => s.Zones[Zone.Minions].Where(m => GameEngine.EngagedPlayer(s, m) == s.Player).Select(m => new Effect(EffectKind.Damage, effect.SourceId, m, 1, Detail: "damage")).ToList());
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Multi-Gun: 2 damage, 1 to each minion, or 2 threat";
}
// Hero Interrupt: when the villain initiates an attack against you, draw 1 card.
[Card("20009")]
internal sealed class SpiderSense : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && GameEngine.IsVillain(s, w.SourceId) && s.Activation is { AtAlly: false } a && a.TargetId == s.Player.IdentityId;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.DrawCards(s, 1); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Draw 1 card.");
}
// Restricted. Hero Interrupt: when you use one of Venom's basic powers, exhaust Venom's Pistol → Venom gets +1 to that power
// for this use.
[Card("20010")]
internal sealed class VenomsPistol : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Exhaust(s, id); w.Amount += 1; return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Venom's Pistol: +1 to this basic power.");
}
