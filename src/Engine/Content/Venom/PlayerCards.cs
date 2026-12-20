using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.StarLord;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Venom;

// The Venom pack's aspect and basic cards (MC20). The Power of Justice and Resourceful are reprints sharing their
// originals' scripts.

// Response: after Jack Flag thwarts, place 1 ammo counter on him. Hero Action: exhaust Jack Flag and remove 1 ammo counter
// from him → deal 2 damage to an enemy.
[Card("20011")]
internal sealed class JackFlag : CardScript
{
    const string Ammo = "ammo";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyThwarted && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id))
            yield return new(id, AbilityType.Response, Offer: ("Jack Flag: place an ammo counter on him?", "ammo", "Place an ammo counter"), Effects: [new(EffectKind.Chosen, id, Detail: "ammo")]);
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Counters.GetValueOrDefault(Ammo) > 0 && e.EnemyTargets(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.SpendCounter(s, id, Ammo, discardWhenEmpty: false);
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 2, Detail: "damage"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Allies].Contains(effect.SourceId)) return;
        s.Cards[effect.SourceId].Counters[Ammo] = s.Cards[effect.SourceId].Counters.GetValueOrDefault(Ammo) + 1;
        Emit(s, "Counter", "Jack Flag gains an ammo counter.", effect.SourceId);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Jack Flag: spend ammo, 2 damage";
}
// Hero Action (attack): deal 3 damage to a confused enemy.
[Card("20012")]
internal sealed class ScareTactic() : AttackEvent(3)
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true).Where(t => e.EnemyStatus(s, t).Confused > 0).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => PlayTargets(e, s, id).Count > 0;
}
// Hero Interrupt: when your hero makes a basic thwart, it gets +2 THW for that thwart. After that thwart ends, if your hero
// removed all threat from a scheme that way, heal 2 damage from your hero.
[Card("20013", "30016")]
internal sealed class MakingAnEntrance : CardScript
{
    static int Threat(GameState s, string scheme) => scheme == s.MainScheme.CardId ? s.MainScheme.Threat : s.Cards[scheme].Counters.GetValueOrDefault("threat");
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.BasicPower && w.Detail == "thwart" && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount += 2;
        w.After.Add(new(EffectKind.Chosen, id, w.TargetId, Threat(s, w.TargetId)));
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var scheme = effect.TargetId!;
        var cleared = effect.Amount > 0 && (s.Cards[scheme].Zone is not (Zone.SideSchemes or Zone.MainScheme) || Threat(s, scheme) == 0);
        if (cleared && s.Player.Health < s.Player.MaxHealth) e.Heal(s, s.Player.IdentityId, 2);
    }
}
// Restricted. Uses (2 charge counters). Hero Action: exhaust Sonic Rifle and remove 1 charge counter from it → confuse an
// enemy, or deal 3 damage to an already confused enemy (not to one that cannot be confused: FFG ruling, November 2022).
[Card("20015","51020")]
internal sealed class SonicRifle : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && s.Cards[id].Counters.GetValueOrDefault("charge") > 0 && e.EnemyTargets(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var enemies = e.EnemyTargets(s);
        Exhaust(s, id); e.SpendCounter(s, id, "charge");
        e.Pause(s, id, "Sonic Rifle: confuse an enemy, or deal 3 damage to a confused one.", enemies.Select(t => (t, e.TargetName(s, t) + (e.EnemyStatus(s, t).Confused > 0 ? ": 3 damage" : ": confuse"), new List<Effect> { new(EffectKind.Chosen, id, t) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var enemy = effect.TargetId!;
        if (!e.EnemyTargets(s).Contains(enemy)) return;
        if (e.EnemyStatus(s, enemy).Confused > 0) e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, enemy, 3, Detail: "damage"));
        else { e.EnemyStatus(s, enemy).Confused = 1; Emit(s, "Status", e.TargetName(s, enemy) + " is confused.", effect.SourceId, enemy); }
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Sonic Rifle: confuse (or 3 damage to a confused enemy)";
}
// Star-Lord's attacks gain ranged. Forced Response: after Star-Lord enters play under your control, deal yourself 1
// facedown encounter card.
[Card("20016")]
internal sealed class StarLordAlly : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Ranged && source == target ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { e.DealEncounter(s); Emit(s, "Deal", "Star-Lord deals you a facedown encounter card.", id); });
    }
}
// Play under any player's control. Max 1 per player. You can control 1 additional weapon upgrade that has the restricted
// keyword.
[Card("20021")]
internal sealed class SideHolster : CardScript
{
    public override int RestrictedWeaponBonus(GameEngine e, GameState s, string id) => s.Zones[Zone.Upgrades].Contains(id) ? 1 : 0;
}
// Restricted. Uses (3 charge counters). Hero Action: exhaust Plasma Pistol and remove 1 charge counter from it → deal 1
// damage to an enemy.
[Card("20022")]
internal sealed class PlasmaPistol : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && s.Cards[id].Counters.GetValueOrDefault("charge") > 0 && e.EnemyTargets(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, id); e.SpendCounter(s, id, "charge");
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: "damage"));
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Plasma Pistol: 1 damage";
}
// Hero Action (attack): exhaust a weapon upgrade you control → deal 5 damage to an enemy. (The exhaust is a cost: a stun
// replaces only the damage.)
[Card("20026")]
internal sealed class Fusillade : CardScript
{
    static List<string> Ready(GameEngine e, GameState s) => Symbiote.Weapons(e, s).Where(w => s.Cards[w].Ready).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Ready(e, s).Count > 0 && (e.EnemyTargets(s, true).Count > 0 || s.Player.Status.Stunned > 0);
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var weapons = Ready(e, s);
        if (weapons.Count == 1) { Fire(e, s, id, weapons[0]); return; }
        if (weapons.Count > 1) e.Pause(s, id, "Fusillade: exhaust a weapon upgrade.", Symbiote.Choices(e, s, weapons, id, "weapon"));
    }
    static void Fire(GameEngine e, GameState s, string id, string weapon)
    {
        Exhaust(s, weapon);
        if (Sting.Stunned(s, id)) return;
        s.Queue.Insert(0, new Effect(EffectKind.Target, id, Amount: 5, Detail: "attack"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "weapon" && s.Cards[effect.TargetId!].Ready) Fire(e, s, effect.SourceId, effect.TargetId!); }
}
// Play only if your identity has the Guardian trait. Max 1 per round. Hero Action: reduce the resource cost of the next ally
// played this phase by 2.
[Card("20027")]
internal sealed class WelcomeAboard : CardScript
{
    const string Limit = "welcome-aboard";
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardians.Guardian(e, s, s.Player.IdentityId) && s.RoundUses.GetValueOrDefault(Limit) == 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        UseLimit(s.RoundUses, Limit);
        GameEngine.AddLastingEffect(s, new(LastingKind.CostReduction, id, 2, Expiry.EndOfPhase, CardType: "ally", ConsumeOnPlay: true));
        Emit(s, "Discount", "The next ally played this phase costs 2 less.", id);
    }
}
// Hero Response: after a Guardian character takes any amount of damage from an attack, give that character a tough status
// card.
[Card("20028")]
internal sealed class ShakeItOff : CardScript
{
    static List<string> Damaged(GameEngine e, GameState s, InterruptWindow w) =>
        (w.Detail ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Where(c => s.Cards.TryGetValue(c, out var card) && card.Zone is Zone.Identity or Zone.Allies
            && GameEngine.OfCharacter(s, c, () => e.HasTrait(s, c, "Guardian")) && Status(s, c).Tough == 0).ToList();
    static Statuses Status(GameState s, string c) => s.Players.FirstOrDefault(p => p.IdentityId == c) is { } p ? p.Status : s.Cards[c].Status;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.EnemyAttackResolved && s.Player.Form == Form.Hero && Damaged(e, s, w).Count > 0;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var damaged = Damaged(e, s, w);
        if (damaged.Count == 1) Tough(e, s, id, damaged[0]);
        else e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: string.Join(",", damaged)));
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } chosen) { Tough(e, s, effect.SourceId, chosen); return; }
        e.Pause(s, effect.SourceId, "Shake it Off: give a Guardian character a tough status card.", Symbiote.Choices(e, s, effect.Detail!.Split(','), effect.SourceId));
    }
    static void Tough(GameEngine e, GameState s, string id, string c) { Status(s, c).Tough = 1; Emit(s, "Status", e.TargetName(s, c) + " is tough.", id, c); }
}
// Play under any player's control. Max 1 per player. Alter-Ego Action: exhaust Crew Quarters → heal 1 damage from an
// alter-ego.
[Card("20029")]
internal sealed class CrewQuarters : CardScript
{
    static List<int> Hurt(GameState s) => s.Players.Where(p => !p.Eliminated && p.Form == Form.AlterEgo && p.Health < p.MaxHealth).Select(p => s.Players.IndexOf(p)).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id) && Hurt(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Crew Quarters: heal 1 damage from an alter-ego.", Hurt(s).Select(p => (s.Players[p].IdentityId, e.DisplayName(s, s.Players[p].IdentityId), GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.Heal, id, s.Players[p].IdentityId, 1)))).ToList());
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Crew Quarters: heal 1 from an alter-ego";
}
