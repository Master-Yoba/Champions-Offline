using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// Rocket Raccoon (The Galaxy's Most Wanted, Aggression starter: rulebook p. 20). His upgrades enter play with charge
// counters but have no uses keyword: one with none left stays in play (rulebook FAQ).
internal static class Rocket
{
    public const string Charge = "charge";
    public static bool Tech(GameEngine e, GameState s, string id) => e.HasTrait(s, id, "Tech");
    public static List<string> TechUpgrades(GameEngine e, GameState s) => s.Zones[Zone.Upgrades].Where(u => Tech(e, s, u)).ToList();
    // Damage "you" deal: your identity's, your events' and your cards' other than allies; not damage a player deals through
    // a scheme's text (FFG ruling 124, November 2023).
    public static bool Yours(GameEngine e, GameState s, string? source) =>
        source == s.Player.IdentityId || source is not null && s.Cards.TryGetValue(source, out var card) && card.OwnerId == s.Player.Id && e.Definition(s, source).Type is "event" or "upgrade" or "support";
    // Schadenfreude: until the end of the turn, heal 2 damage from Rocket Raccoon each time you deal damage to an enemy.
    public static IEnumerable<Trigger> Schadenfreude(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyDealtDamage || id != s.Player.IdentityId || !Yours(e, s, ev.SourceId)) yield break;
        var heal = s.LastingEffects.Where(l => l.Kind == LastingKind.Ability && l.TargetId == id && l.SourceId is { } source && s.Cards.TryGetValue(source, out var c) && c.DefinitionId == SchadenfreudeEvent.Code).Sum(l => l.Amount);
        if (heal > 0) yield return new(id, AbilityType.ForcedResponse, Resolve: () => { if (s.Player.Health < s.Player.MaxHealth) { e.Heal(s, id, heal); Emit(s, "Heal", $"Schadenfreude: Rocket Raccoon healed {heal} damage.", id); } });
    }
}
// "Murdered You!" — Response: after you deal excess damage to an enemy, draw 1 card. Excess dealt, not taken (FFG ruling,
// January 2026); once for each target of each damage effect (ruling 46.5, June 2022).
[Card("16029a")]
internal sealed class RocketHero : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        foreach (var t in Rocket.Schadenfreude(e, s, id, ev)) yield return t;
        if (ev.Kind != EventKind.ExcessDamageDealt || id != s.Player.IdentityId || !Rocket.Yours(e, s, ev.SourceId)) yield break;
        yield return new(id, AbilityType.Response, Offer: ("\"Murdered You!\": draw 1 card?", "draw", "Draw 1 card"), Effects: [new(EffectKind.Draw, id, Amount: 1)]);
    }
}
// Tinkering — Action: choose and discard a Tech upgrade you control → draw 2 cards. (Limit once per round.) The cards are
// drawn even when The Collection takes the upgrade (rulebook FAQ 1.4: the cost was paid).
[Card("16029b")]
internal sealed class RocketAlterEgo : CardScript
{
    static string Limit(GameState s) => "tinkering:" + s.Player.Id;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev) => Rocket.Schadenfreude(e, s, id, ev);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && Rocket.TechUpgrades(e, s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit(s));
        e.Pause(s, id, "Tinkering: choose a Tech upgrade to discard.", Rocket.TechUpgrades(e, s).Select(u => (u, e.Definition(s, u).Name, new List<Effect> { new(EffectKind.Chosen, id, u) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Upgrades].Contains(effect.TargetId!)) return;
        e.Discard(s, effect.TargetId!); e.DrawCards(s, 2);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Tinkering: discard a Tech upgrade, draw 2";
}
// Hero Response: after you make a basic thwart (using your THW), ready Rocket Raccoon. He gets +1 THW while in hero form
// until the end of the phase.
[Card("16030")]
internal sealed class IveGotAPlan : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.HeroThwartResolved && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var hero = s.Player.IdentityId;
        if (!s.Cards[hero].Ready && CanReady(s, hero)) { Ready(s, hero); Emit(s, "Ready", "I've Got a Plan readied " + e.DisplayName(s, hero) + ".", id); }
        s.LastingEffects.Add(new(LastingKind.StatModifier, id, 1, Expiry.EndOfPhase, hero, Stat.Thwart));
        return false;
    }
}
// Hero Action: ready each Tech upgrade you control.
[Card("16031")]
internal sealed class Reload : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Rocket.TechUpgrades(e, s).Any(u => !s.Cards[u].Ready);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        foreach (var upgrade in Rocket.TechUpgrades(e, s).Where(u => !s.Cards[u].Ready && CanReady(s, u))) Ready(s, upgrade);
        Emit(s, "Ready", "Reload readied each Tech upgrade.", id);
    }
}
// Hero Action: until the end of the turn, heal 2 damage from Rocket Raccoon each time you deal any amount of damage to an
// enemy (Rocket.Schadenfreude).
[Card(Code)]
internal sealed class SchadenfreudeEvent : CardScript
{
    public const string Code = "16032";
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        s.LastingEffects.Add(new(LastingKind.Ability, id, 2, Expiry.EndOfTurn, s.Player.IdentityId));
        Emit(s, "Action", "Schadenfreude: until the end of the turn, Rocket Raccoon heals 2 damage each time you damage an enemy.", id);
    }
}
// Response: after you spend this card, put a Tech upgrade from your discard pile on top of your deck.
[Card("16033")]
internal sealed class Salvage : CardScript
{
    static List<string> Choices(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).Type == "upgrade" && Rocket.Tech(e, s, c)).ToList();
    public override void OnSpent(GameEngine e, GameState s, string id, string payingFor)
    {
        if (Choices(e, s).Count > 0) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "offer"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "offer")
        {
            var choices = Choices(e, s);
            if (choices.Count > 0) e.Pause(s, effect.SourceId, "Salvage: put a Tech upgrade from your discard pile on top of your deck?", choices.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { effect with { TargetId = c, Detail = "top" } })).ToList(), true);
            return;
        }
        var card = effect.TargetId!;
        if (!s.Zones[Zone.PlayerDiscard].Contains(card)) return;
        Move(s, card, Zone.PlayerDeck); s.Zones[Zone.PlayerDeck].Remove(card); s.Zones[Zone.PlayerDeck].Insert(0, card);
        Emit(s, "Response", $"Salvage put {e.Definition(s, card).Name} on top of the deck.", effect.SourceId);
    }
}
// "Enters play with N charge counters on it."
internal abstract class ChargedUpgrade : CardScript
{
    protected abstract int Charges { get; }
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters[Rocket.Charge] = Charges;
    protected static bool Charged(GameState s, string id) => s.Zones[Zone.Upgrades].Contains(id) && s.Cards[id].Counters.GetValueOrDefault(Rocket.Charge) > 0;
}
// Action: exhaust Battery Pack → move a charge counter from this card to another Tech upgrade you control.
[Card("16034")]
internal sealed class BatteryPack : ChargedUpgrade
{
    protected override int Charges => 2;
    static List<string> Others(GameEngine e, GameState s, string id) => Rocket.TechUpgrades(e, s).Where(u => u != id).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && Charged(s, id) && Others(e, s, id).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Battery Pack: move a charge counter to which Tech upgrade?", Others(e, s, id).Select(u => (u, e.Definition(s, u).Name, new List<Effect> { new(EffectKind.Chosen, id, u) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var to = effect.TargetId!;
        if (!Charged(s, effect.SourceId) || !s.Zones[Zone.Upgrades].Contains(to)) return;
        e.SpendCounter(s, effect.SourceId, Rocket.Charge, discardWhenEmpty: false);
        s.Cards[to].Counters[Rocket.Charge] = s.Cards[to].Counters.GetValueOrDefault(Rocket.Charge) + 1;
        Emit(s, "Counters", $"Battery Pack moved a charge counter to {e.Definition(s, to).Name}.", effect.SourceId, to);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Move a charge counter to another Tech upgrade";
}
// You get +3 hit points. While in hero form, Rocket Raccoon gets +1 ATK.
[Card("16035")]
internal sealed class CyberneticSkeleton : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target != s.Player.IdentityId || !s.Zones[Zone.Upgrades].Contains(source) ? 0 : stat switch { Stat.HitPoints => 3, Stat.Attack when s.Player.Form == Form.Hero => 1, _ => 0 };
}
// Restricted. Enters play with N charge counters. Hero Action: exhaust this and remove 1 charge counter from it → its effect.
internal abstract class RocketWeapon : ChargedUpgrade
{
    // The weapon's damage: an attack (stunned replaces it) against a chosen enemy, unless it says otherwise.
    protected virtual bool Attack => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, Attack);
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready && Charged(s, id) && e.EnemyTargets(s, Attack).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.SpendCounter(s, id, Rocket.Charge, discardWhenEmpty: false);
        if (Attack && Sting.Stunned(s, id)) return;
        Fire(e, s, id);
    }
    protected abstract void Fire(GameEngine e, GameState s, string id);
}
// Hero Action (attack): … → deal 4 damage to an enemy. This attack gains overkill and ranged.
[Card("16036")]
internal sealed class ParticleCannon : RocketWeapon
{
    protected override int Charges => 2;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Ranged && target == source ? 1 : 0;
    protected override void Fire(GameEngine e, GameState s, string id) => e.QueueTarget(s, id, EffectKind.Damage, 4, "attack-overkill");
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Particle Cannon: 4 damage (overkill, ranged)";
}
// Hero Action: … → choose a player. Deal 2 damage to the villain and each minion engaged with that player. Not an attack.
[Card("16037")]
internal sealed class RocketLauncher : RocketWeapon
{
    protected override int Charges => 2;
    protected override bool Attack => false;
    protected override void Fire(GameEngine e, GameState s, string id) =>
        e.ChoosePlayer(s, id, "Rocket Launcher: choose a player.", () => [.. e.EnemyTargets(s).Where(t => t == s.Villain.CardId || !GameEngine.IsVillain(s, t) && GameEngine.EngagedPlayer(s, t) == s.Player).Select(t => new Effect(EffectKind.Damage, id, t, 2, Detail: "damage"))]);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Rocket Launcher: 2 damage to the villain and a player's minions";
}
// Hero Action (attack): … → deal 2 damage to an enemy.
[Card("16038")]
internal sealed class RocketsPistol : RocketWeapon
{
    protected override int Charges => 3;
    protected override void Fire(GameEngine e, GameState s, string id) => e.QueueTarget(s, id, EffectKind.Damage, 2, "attack");
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Rocket's Pistol: 2 damage";
}
// While in hero form, Rocket Raccoon gets +1 THW and gains the Aerial trait.
[Card("16039")]
internal sealed class ThrusterBoots : CardScript
{
    static bool Active(GameState s, string source, string target) => target == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(source);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.Thwart && Active(s, source, target) ? 1 : 0;
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) => Active(s, source, target) ? ["Aerial"] : [];
}
// Obligation. You may flip to alter-ego form. Choose: exhaust your alter-ego → remove this from the game; or discard the
// highest cost upgrade you control (if none was discarded, this card gains surge), then discard this.
[Card("16053")]
internal sealed class CrisisOnHalfworld : MarvelChampions.Local.Engine.Content.CoreSet.ObligationCard
{
    protected override string ConsequenceLabel => "Discard your highest cost upgrade";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        var upgrades = s.Zones[Zone.Upgrades].Where(u => s.Cards[u].OwnerId == s.Player.Id).ToList();
        if (upgrades.Count == 0) { e.Surge(s, id); return; }
        var top = upgrades.Max(u => e.Definition(s, u).Cost);
        var highest = upgrades.Where(u => e.Definition(s, u).Cost == top).ToList();
        if (highest.Count == 1) { e.Discard(s, highest[0]); return; }
        e.Pause(s, id, "Crisis on Halfworld: choose the upgrade to discard.", highest.Select(u => (u, e.Definition(s, u).Name, new List<Effect> { new(EffectKind.Discard, id, u) })).ToList());
    }
}
// Attach to Blackjack O'Hare, if able; if you cannot, attach to the villain. Hero Action: spend [mental][mental][mental]
// resources → discard this card.
[Card("16056")]
internal sealed class BlackjacksBazooka : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].Where(m => s.Cards[m].DefinitionId == "16055").ToList() is { Count: > 0 } blackjack ? blackjack : [s.Villain.CardId];
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && e.CanPaySymbols(s, ["Mental", "Mental", "Mental"]);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override string? AbilityRequiredSymbol => "Mental";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => e.Discard(s, id);
}
// When Revealed: discard cards from the top of the encounter deck until you discard a minion. Reveal that minion, then give
// it a tough status card.
[Card("16057")]
internal sealed class PlanetaryInvasion : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion)
            e.Prepend(s, new Effect(EffectKind.RevealCard, minion), new Effect(EffectKind.Chosen, id, minion));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } minion && s.Zones[Zone.Minions].Contains(minion) && e.GiveTough(s, minion)) { Emit(s, "Status", e.Definition(s, minion).Name + " is tough.", minion); }
    }
}
