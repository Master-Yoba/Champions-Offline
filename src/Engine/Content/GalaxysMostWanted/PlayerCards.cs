using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// The Galaxy's Most Wanted's aspect and basic cards (both starters'). Reprints share their originals' scripts (Desperate
// Defense, The Power of Protection, Indomitable, Chase Them Down, Into the Fray, Relentless Assault, the resources).
internal static class Guardian
{
    // "Play only if your identity has the Guardian trait."
    public static bool Yours(GameEngine e, GameState s) => e.HasTrait(s, s.Player.IdentityId, "Guardian");
}
// Starhawk. Interrupt: when Starhawk takes damage exactly equal to his remaining hit points, return him to your hand.
[Card("16012")]
internal sealed class Starhawk : CardScript
{
    public override bool ReplacesAllyDamage(GameEngine e, GameState s, string id, int amount)
    {
        if (amount != e.HitPoints(s, id) - s.Cards[id].Damage) return false;
        e.ReturnToHand(s, id); return true;
    }
}
// Hero Action (attack): deal 2 damage to the villain (5 instead if your hero's remaining hit points are equal to or greater
// than your hero's starting hit points).
[Card("16014")]
internal sealed class FightingFit : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true).Contains(s.Villain.CardId) || s.Player.Status.Stunned > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        e.Prepend(s, new Effect(EffectKind.Damage, id, s.Villain.CardId, s.Player.Health >= GameEngine.StartingHitPoints(s) ? 5 : 2, Detail: "attack"));
    }
}
// Play under any player's control. Max 1 per player. While your hero's remaining hit points are equal to or greater than
// your hero's starting hit points, your hero gains retaliate 1.
[Card("16016")]
internal sealed class Dauntless : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword)
    {
        if (keyword != Keyword.Retaliate || !s.Zones[Zone.Upgrades].Contains(source)) return 0;
        var controller = s.Cards[source].ControllerId ?? s.Cards[source].OwnerId;
        var player = s.Players.FirstOrDefault(p => p.Id == controller && p.IdentityId == target);
        return player is not null && player.Form == Form.Hero && player.Health >= (player.StartingHealth > 0 ? player.StartingHealth : player.MaxHealth) ? 1 : 0;
    }
}
// Hero Response: after your hero defends against an attack and takes no damage, exhaust Hard to Ignore → remove 1 threat from
// the main scheme.
[Card("16017")]
internal sealed class HardToIgnore : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && w.Detail == "undamaged" && s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && e.SchemeTargets(s, id).Contains(s.MainScheme.CardId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id); e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 1)); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Hard to Ignore: remove 1 threat from the main scheme.");
}
// Rocket Raccoon (ally). Play only if your identity has the Guardian trait. Interrupt: when Rocket Raccoon attacks a minion,
// he gets +3 ATK for that attack; that attack gains overkill.
[Card("16019")]
internal sealed class RocketRaccoonAlly : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardian.Yours(e, s);
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyAttacking && w.SourceId == id && s.Zones[Zone.Minions].Contains(w.TargetId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { w.Amount += 3; w.Overkill = true; return false; }
    public override CardPresentation Presentation => new(OfferDescription: "+3 ATK and overkill against the minion.");
}
// Team-Up (Groot and Rocket Raccoon). Max 1 per deck. Hero Action: place 2 growth counters on Groot (to a maximum of 10) and
// ready him, or place 2 charge counters on a Rocket Raccoon upgrade and ready that upgrade.
[Card("16020", "16048")]
internal sealed class FloraAndFauna : CardScript
{
    static IEnumerable<string> RocketUpgrades(GameEngine e, GameState s) => s.Players.Where(p => !p.Eliminated).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades]).Where(u => e.Definition(s, u).SetCode == "rocket");
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Growth.Groot(s) is not null || RocketUpgrades(e, s).Any();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var choices = new List<(string, string, List<Effect>)>();
        if (Growth.Groot(s) is { } groot) choices.Add(("groot", "2 growth counters on Groot and ready him", [new(EffectKind.Chosen, id, groot, Detail: "groot")]));
        choices.AddRange(RocketUpgrades(e, s).Select(u => (u, $"2 charge counters on {e.Definition(s, u).Name} and ready it", new List<Effect> { new(EffectKind.Chosen, id, u, Detail: "rocket") })));
        if (choices.Count == 1) { e.Prepend(s, choices[0].Item3.ToArray()); return; }
        e.Pause(s, id, "Flora and Fauna: choose one.", choices);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!;
        if (effect.Detail == "groot")
        {
            Growth.Place(s, card, 2, effect.SourceId);
            var owner = s.Players.FindIndex(p => p.IdentityId == card);
            if (owner >= 0) AsPlayer(s, owner, () => { if (!s.Cards[card].Ready && CanReady(s, card)) Ready(s, card); });
            return;
        }
        if (s.Cards[card].Zone != Zone.Upgrades) return;
        s.Cards[card].Counters["charge"] = s.Cards[card].Counters.GetValueOrDefault("charge") + 2; s.Cards[card].Ready = true;
        Emit(s, "Charge", $"{e.Definition(s, card).Name}: 2 charge counters, readied.", card);
    }
}
// Max 1 per player. Hero Action: exhaust Deft Focus → reduce the resource cost of the next Superpower card you play this
// turn by 1.
[Card("16024","49023")]
internal sealed class DeftFocus : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        GameEngine.AddLastingEffect(s, new(LastingKind.CostReduction, id, 1, Expiry.EndOfTurn, Trait: "Superpower", ConsumeOnPlay: true) { Player = s.Player.Id });
}
// Bug. Hero Response: after your hero makes a basic attack, heal 1 damage from Bug.
[Card("16040")]
internal sealed class Bug : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Damage > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Heal(s, id, 1); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Heal 1 damage from Bug.");
}
// Hero Action (thwart): discard cards from the top of the encounter deck until you discard a minion. Put that minion into play
// engaged with you → remove 3 threat from the main scheme.
[Card("16043", "46017")]
internal sealed class LookingForTrouble : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Contains(s.MainScheme.CardId) || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        if (e.DiscardUntil(s, d => d.Type == "minion") is not { } minion) { Emit(s, "Fizzle", "Looking for Trouble: no minion found.", id); return; }
        e.PutMinionIntoPlay(s, minion);
        // The minion is the cost; a patrol minion (Enraged Symbiote) or a crisis it brings stops the thwart, which then fails.
        if (!e.SchemeTargets(s, id).Contains(s.MainScheme.CardId)) { Emit(s, "Fizzle", "Looking for Trouble: the main scheme can no longer be thwarted.", id); return; }
        e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 3));
    }
}
// Hero Interrupt: when your hero's attack deals any amount of excess damage, increase that amount by 1.
[Card("16045")]
internal sealed class FollowThrough : CardScript
{
    public override int ExcessDamageBonus(GameEngine e, GameState s, string id) => s.Zones[Zone.Upgrades].Contains(id) && s.Player.Form == Form.Hero ? 1 : 0;
}
// Restricted. Uses (3 charge counters). Hero Interrupt: when your hero makes a basic attack, exhaust Hand Cannon and remove 1
// charge counter from it → your hero gets +2 ATK for that attack; that attack gains overkill.
[Card("16046")]
internal sealed class HandCannon : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && w.Detail == "attack" && s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && s.Cards[id].Counters.GetValueOrDefault("charge") > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id); w.Amount += 2; w.Overkill = true; e.SpendCounter(s, id, "charge"); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Hand Cannon, remove 1 charge: +2 ATK and overkill.");
}
// Groot (ally). Play only if your identity has the Guardian trait. Response: after Groot defends against an attack, heal 2
// damage from him.
[Card("16047")]
internal sealed class GrootAlly : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardian.Yours(e, s);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.TargetId == id && !ev.Undefended && s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Damage > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Heal, id, id, 2)], Offer: ("Groot: heal 2 damage from him?", "use", "Heal 2"));
    }
}
// Play only if your identity has the Guardian trait. Max 1 per player. Hero Interrupt: when you would take any amount of damage
// from an attack, exhaust Booster Boots and discard the top card of your deck → prevent 1 of that damage.
[Card("16052")]
internal sealed class BoosterBoots : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardian.Yours(e, s);
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && s.Zones[Zone.PlayerDeck].Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id); e.DiscardTopOfDeck(s, 1); w.Amount = Math.Max(0, w.Amount - 1); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Booster Boots, discard your top card: prevent 1 damage.");
}
