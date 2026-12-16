using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// The Market (The Galaxy's Most Wanted campaign, 16150–16177): campaign-only player cards bought with units between
// scenarios (CampaignRules). Several upgrades do more "if you control the Milano": it is in your play area (the first
// player's, RR Ownership and Control).
internal static class Market
{
    public static bool ControlsMilano(GameState s) => s.Zones[Zone.Supports].Any(c => s.Cards[c].DefinitionId == Milano.Code);
    public static readonly string[] CardTypes = ["ally", "event", "resource", "support", "upgrade", "player_side_scheme"];
    public static List<string> Identities(GameState s) => s.Players.Where(p => !p.Eliminated && p.Area == s.Player.Area).Select(p => p.IdentityId).ToList();
    public static List<(string Value, string Label, List<Effect> Effects)> Choices(GameEngine e, GameState s, IEnumerable<string> ids, Func<string, List<Effect>> effects) =>
        ids.Select(c => (c, e.TargetName(s, c), effects(c))).ToList();
}
// Hero Action (thwart): name a card type, then look at the top card of your deck. If it is of the named type, remove 3
// threat from the main scheme. Place that card on the top or bottom of your deck, then draw 1 card.
[Card("16150")]
internal sealed class Brainstorm : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        e.Pause(s, id, "Brainstorm: name a card type.", Market.CardTypes.Select(t => (t, Title(t).Replace('_', ' '), new List<Effect> { new(EffectKind.Chosen, id, Detail: "type:" + t) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail!.StartsWith("type:", StringComparison.Ordinal))
        {
            if (s.Zones[Zone.PlayerDeck].FirstOrDefault() is not { } top) { e.DrawCards(s, 1); return; }
            var named = effect.Detail[5..]; var match = e.Definition(s, top).Type == named;
            Emit(s, "Reveal", $"Brainstorm: the top card is {e.Definition(s, top).Name}" + (match ? ", a match." : "."), id, top);
            var steps = new List<Effect>();
            if (match && e.SchemeTargets(s, id).Contains(s.MainScheme.CardId)) steps.Add(new(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 3));
            steps.Add(new(EffectKind.Chosen, id, top, Detail: "place"));
            e.Prepend(s, [.. steps]);
            return;
        }
        if (effect.Detail == "place")
        {
            e.Pause(s, id, $"Brainstorm: put {e.Definition(s, effect.TargetId!).Name} on the top or bottom of your deck.",
                [("top", "Top of the deck", [new(EffectKind.Draw, id, Amount: 1)]), ("bottom", "Bottom of the deck", [effect with { Detail = "bottom" }, new(EffectKind.Draw, id, Amount: 1)])]);
            return;
        }
        if (effect.Detail == "bottom" && s.Zones[Zone.PlayerDeck].Remove(effect.TargetId!)) s.Zones[Zone.PlayerDeck].Add(effect.TargetId!);
    }
    static string Title(string type) => char.ToUpperInvariant(type[0]) + type[1..];
}
// Hero Action (attack): place 2 threat on the main scheme. Deal 3 damage to the villain. Draw 1 card.
[Card("16151")]
internal sealed class ByAnyMeans : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        s.Queue.Add(new(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
        if (e.EnemyTargets(s).Contains(s.Villain.CardId)) s.Queue.Add(new(EffectKind.Damage, id, s.Villain.CardId, 3, Detail: "attack"));
        s.Queue.Add(new(EffectKind.Draw, id, Amount: 1));
    }
}
// Hero Action (attack): discard the top 4 cards of your deck. For each different resource type discarded this way, deal
// 1 damage to an enemy. Draw 1 card.
[Card("16152")]
internal sealed class ContingencyPlan : CardScript
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        var types = e.DiscardTopOfDeck(s, 4).SelectMany(c => e.Definition(s, c).Resources.Where(r => r.Amount > 0).Select(r => r.Symbol)).Distinct().Count();
        for (var i = 0; i < types; i++) e.QueueTarget(s, id, EffectKind.Damage, 1, "attack");
        s.Queue.Add(new(EffectKind.Draw, id, Amount: 1));
    }
}
// Hero Interrupt: when an identity would take any amount of damage from an attack, prevent 2 of that damage. Draw 1 card.
[Card("16153")]
internal sealed class InDefiance : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.Amount > 0 && s.Player.Form == Form.Hero && s.Players.Any(p => p.IdentityId == w.TargetId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount = Math.Max(0, w.Amount - 2); e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: 1)); return false;
    }
}
// Hero Action: draw 1 card and choose a player. That player may draw 1 card, then choose and discard 1 card from their hand.
[Card("16154")]
internal sealed class CalculateTheOdds : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        e.DrawCards(s, 1);
        e.ChoosePlayer(s, id, "Calculate the Odds: choose a player.", () => [new Effect(EffectKind.Chosen, id, Detail: "offer")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "offer":
                e.Pause(s, id, "Calculate the Odds: draw 1 card, then discard 1 card?", [("draw", "Draw 1, then discard 1", [new(EffectKind.Draw, id, Amount: 1), effect with { Detail = "discard" }])], true);
                break;
            case "discard":
                if (s.Zones[Zone.Hand].Count > 0) e.Pause(s, id, "Calculate the Odds: discard 1 card from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
                break;
        }
    }
}
// Hero Action: draw 1 card and remove a status card from any character. If the status card removed was tough, deal 3
// damage to an enemy; stun, remove 3 threat from a scheme; confuse, heal 3 damage from an identity.
[Card("16155")]
internal sealed class CreativeSolution : CardScript
{
    static IEnumerable<(string Character, string Kind)> Statuses(GameEngine e, GameState s) =>
        GameEngine.FriendlyCharacters(s).Select(c => (c, GameEngine.CharacterStatus(s, c))).Concat(e.EnemyTargets(s).Select(c => (c, e.EnemyStatus(s, c))))
            .SelectMany(x => new[] { (x.Item1, "tough", x.Item2.Tough), (x.Item1, "stun", x.Item2.Stunned), (x.Item1, "confuse", x.Item2.Confused) }).Where(x => x.Item3 > 0).Select(x => (x.Item1, x.Item2));
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        e.DrawCards(s, 1);
        var options = Statuses(e, s).Select(x => (x.Character + ":" + x.Kind, $"{e.TargetName(s, x.Character)}: {x.Kind}", new List<Effect> { new(EffectKind.Chosen, id, x.Character, Detail: x.Kind) })).ToList();
        if (options.Count > 0) e.Pause(s, id, "Creative Solution: remove a status card.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var character = effect.TargetId!;
        if (effect.Detail is "tough" or "stun" or "confuse")
        {
            var status = e.EnemyTargets(s).Contains(character) ? e.EnemyStatus(s, character) : GameEngine.CharacterStatus(s, character);
            switch (effect.Detail)
            {
                case "tough" when status.Tough > 0: if (GameEngine.CharacterPlayer(s, character) >= 0) e.DiscardTough(s, character); else status.Tough--; e.QueueTarget(s, id, EffectKind.Damage, 3, "damage"); break;
                case "stun" when status.Stunned > 0: status.Stunned--; e.QueueTarget(s, id, EffectKind.RemoveThreat, 3, "scheme"); break;
                case "confuse" when status.Confused > 0:
                    status.Confused--;
                    var hurt = s.Players.Where(p => !p.Eliminated && p.Health < p.MaxHealth).Select(p => s.Players.IndexOf(p)).ToList();
                    if (hurt.Count > 0) e.Pause(s, id, "Creative Solution: heal 3 damage from an identity.", hurt.Select(p => (s.Players[p].IdentityId, e.DisplayName(s, s.Players[p].IdentityId), GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.Heal, id, s.Players[p].IdentityId, 3)))).ToList());
                    break;
            }
            Emit(s, "Status", $"Creative Solution removed {e.TargetName(s, character)}'s {effect.Detail} status card.", id, character);
        }
    }
}
// Hero Action: deal 1 damage to an enemy and stun it (Grapple) or confuse it (Wing It). Stun or confuse your hero. Draw 1.
internal abstract class StatusTrade : CardScript
{
    protected abstract bool Stun { get; }
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is null) return;
        s.Queue.Add(new(EffectKind.Damage, id, target, 1, Detail: "damage"));
        s.Queue.Add(new(EffectKind.Chosen, id, target));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var name = Stun ? "stunned" : "confused";
        if (e.EnemyTargets(s).Contains(effect.TargetId!))
        {
            var status = e.EnemyStatus(s, effect.TargetId!);
            if (Stun) status.Stunned = 1; else status.Confused = 1;
            Emit(s, "Status", $"{e.TargetName(s, effect.TargetId!)} is {name}.", effect.SourceId, effect.TargetId);
        }
        if (Stun) s.Player.Status.Stunned = 1; else s.Player.Status.Confused = 1;
        Emit(s, "Status", $"{e.DisplayName(s, s.Player.IdentityId)} is {name}.", effect.SourceId);
        e.DrawCards(s, 1);
    }
}
[Card("16156")] internal sealed class Grapple : StatusTrade { protected override bool Stun => true; }
[Card("16157")] internal sealed class WingIt : StatusTrade { protected override bool Stun => false; }
// Hero Interrupt: when a boost card is turned faceup, cancel its "Boost" ability and all of its boost icons, then discard
// it. Draw 1 card.
[Card("16158")]
internal sealed class CloseCall : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.BoostRevealed && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount = 0; s.Cards[w.SourceId].Counters["boost:cancelled"] = 1; s.Cards[w.SourceId].Counters["boost:ability-cancelled"] = 1;
        Emit(s, "Interrupt", $"Close Call cancelled {e.Definition(s, w.SourceId).Name}'s boost.", id, w.SourceId);
        e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: 1)); return false;
    }
}
// Hero Action (attack): deal 5 damage to an enemy and discard the top card of the encounter deck. Take 1 damage for each
// boost icon discarded this way.
[Card("16159")]
internal sealed class DefyDanger : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id) || target is null) return;
        s.Queue.Add(new(EffectKind.Damage, id, target, 5, Detail: "attack"));
        s.Queue.Add(new(EffectKind.Chosen, id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "defy") { if (e.TakeEncounter(s, Zone.EncounterDiscard) is { } top) e.CountBoostIconsThen(s, effect.SourceId, [top], "defy"); return; }
        if (effect.Cards is not [var card]) return;
        var icons = e.CountedIcons(s, effect.Cards);
        Emit(s, "Discard", $"Defy Danger discarded {e.Definition(s, card).Name} ({icons} boost icon(s)).", effect.SourceId, card);
        if (icons > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, effect.SourceId, s.Player.IdentityId, icons));
    }
}
// Hero Action (thwart): take 2 damage. Remove 5 threat from a scheme.
[Card("16160")]
internal sealed class InHarmsWay : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        s.Queue.Add(new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 5, "scheme");
    }
}
// Hero Action: look at the top 2 per player cards of the encounter deck. Discard any number of them, then place the rest
// on the top and/or bottom of the encounter deck in any order. Draw 1 card.
[Card("16161")]
internal sealed class TakeTheFightToThem : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var deck = s.Zones[Zone.EncounterDeck]; var n = Math.Min(deck.Count, 2 * GameEngine.PlayerCount(s));
        var top = deck.Take(n).ToList();
        if (top.Count == 0) { e.DrawCards(s, 1); return; }
        Emit(s, "Look", "Take the Fight to Them: " + string.Join(", ", top.Select(c => e.Definition(s, c).Name)) + ".", id);
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "place:" + string.Join(',', top)), new Effect(EffectKind.Draw, id, Amount: 1));
        e.PauseMulti(s, id, "Take the Fight to Them: discard any number of these encounter cards.", top.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard") })).ToList(), 0, top.Count);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var deck = s.Zones[Zone.EncounterDeck];
        if (effect.Detail is null) return; // the multi-pick's own continuation
        if (effect.Detail == "discard") { if (deck.Contains(effect.TargetId!)) Move(s, effect.TargetId!, Zone.EncounterDiscard); return; }
        if (effect.Detail == "bottom") { if (deck.Remove(effect.TargetId!)) deck.Add(effect.TargetId!); return; }
        if (effect.Detail == "top") { if (deck.Remove(effect.TargetId!)) deck.Insert(0, effect.TargetId!); return; }
        // The rest, one at a time: each placed on top goes above the ones placed before it.
        var rest = effect.Detail!["place:".Length..].Split(',', StringSplitOptions.RemoveEmptyEntries).Where(deck.Contains).ToList();
        if (rest.Count == 0) return;
        var next = rest[0]; var later = new Effect(EffectKind.Chosen, id, Detail: "place:" + string.Join(',', rest.Skip(1)));
        e.Pause(s, id, $"Take the Fight to Them: put {e.Definition(s, next).Name} on the top or bottom of the encounter deck.",
            [("top", "Top", [new(EffectKind.Chosen, id, next, Detail: "top"), later]), ("bottom", "Bottom", [new(EffectKind.Chosen, id, next, Detail: "bottom"), later])]);
    }
}
// Hero Interrupt: when an identity would take any amount of damage, exhaust Armor Plating → prevent 1 of that damage (2 if
// you control the Milano).
[Card("16162")]
internal sealed class ArmorPlating : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.Amount > 0 && s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && s.Players.Any(p => p.IdentityId == w.TargetId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id); w.Amount = Math.Max(0, w.Amount - (Market.ControlsMilano(s) ? 2 : 1)); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Armor Plating: prevent 1 damage (2 with the Milano).");
}
// "Hero Action: exhaust this → …": the market's upgrades.
internal abstract class MarketUpgrade : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && Usable(e, s, id);
    protected virtual bool Usable(GameEngine e, GameState s, string id) => true;
}
// Deal 1 damage to each enemy. If you control the Milano, deal 1 additional damage to the villain.
[Card("16163")]
internal sealed class HeavyCannon : MarketUpgrade
{
    protected override bool Usable(GameEngine e, GameState s, string id) => e.EnemyTargets(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Prepend(s, [.. e.EnemyTargets(s).Select(t => new Effect(EffectKind.Damage, id, t, t == s.Villain.CardId && Market.ControlsMilano(s) ? 2 : 1, Detail: "damage"))]);
}
// Remove 1 threat from each scheme. If you control the Milano, remove 1 additional threat from the main scheme.
[Card("16164")]
internal sealed class HyperThrusters : MarketUpgrade
{
    protected override bool Usable(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Prepend(s, [.. e.SchemeTargets(s, id).Select(t => new Effect(EffectKind.RemoveThreat, id, t, t == s.MainScheme.CardId && Market.ControlsMilano(s) ? 2 : 1))]);
}
// Exhaust and discard the top 2 cards of your deck (the top card if you control the Milano) → reduce the resource cost of
// the next event you play this turn by 1.
[Card("16165")]
internal sealed class ReactorCore : MarketUpgrade
{
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.DiscardTopOfDeck(s, Market.ControlsMilano(s) ? 1 : 2);
        GameEngine.AddLastingEffect(s, new(LastingKind.CostReduction, id, 1, Expiry.EndOfTurn, CardType: "event", ConsumeOnPlay: true) { Player = s.Player.Id });
    }
}
// Hero Action: ready a friendly character. Draw 1 card.
[Card("16166")]
internal sealed class ArdentResolve : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var exhausted = GameEngine.FriendlyCharacters(s).Where(c => !s.Cards[c].Ready).ToList();
        s.Queue.Add(new(EffectKind.Draw, id, Amount: 1));
        if (exhausted.Count > 0) e.Pause(s, id, "Ardent Resolve: ready a friendly character.", Market.Choices(e, s, exhausted, c => [new(EffectKind.Chosen, id, c)]));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var c = effect.TargetId!;
        if (!s.Cards[c].Ready && GameEngine.OfCharacter(s, c, () => CanReady(s, c))) { GameEngine.OfCharacter(s, c, () => { Ready(s, c); return 0; }); Emit(s, "Ready", "Ardent Resolve readied " + e.TargetName(s, c) + ".", effect.SourceId, c); }
    }
}
// Hero Interrupt: when a card is revealed from the encounter deck, cancel the effects of that card and discard it.
[Card("16167")]
internal sealed class Onrush : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.EncounterReveal && s.Player.Form == Form.Hero && s.Cards.ContainsKey(w.SourceId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.Queue.RemoveAll(x => x.Kind == EffectKind.FinishReveal && x.SourceId == w.SourceId);
        Emit(s, "Interrupt", $"Onrush cancelled {e.Definition(s, w.SourceId).Name}.", id, w.SourceId);
        e.Discard(s, w.SourceId); w.Cancelled = true; e.FinishWindow(s);
        return true;
    }
}
// Hero Action: give up to 2 friendly characters each a tough status card. Draw 1 card.
[Card("16168")]
internal sealed class Safeguard : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var characters = GameEngine.FriendlyCharacters(s).Where(c => e.CanGainTough(s, c)).ToList();
        s.Queue.Add(new(EffectKind.Draw, id, Amount: 1));
        if (characters.Count > 0) e.PauseMulti(s, id, "Safeguard: give up to 2 friendly characters a tough status card.", Market.Choices(e, s, characters, c => [new(EffectKind.Chosen, id, c)]), 0, 2);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is null) return; // the multi-pick's own continuation
        e.GainTough(s, effect.TargetId); Emit(s, "Status", e.TargetName(s, effect.TargetId!) + " is tough.", effect.SourceId, effect.TargetId);
    }
}
// Hero Action: reduce the resource cost of the next card played this phase by 3.
[Card("16169")]
internal sealed class SureGamble : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        GameEngine.AddLastingEffect(s, new(LastingKind.CostReduction, id, 3, Expiry.EndOfPhase, ConsumeOnPlay: true) { Player = s.Player.Id });
}
// Exhaust Cargo Hold → heal 1 damage from a friendly character. If you control the Milano, heal 1 damage from your identity.
[Card("16170")]
internal sealed class CargoHold : MarketUpgrade
{
    static List<string> Hurt(GameState s) => GameEngine.FriendlyCharacters(s).Where(c => GameEngine.OfCharacter(s, c, () => c == s.Player.IdentityId ? s.Player.Health < s.Player.MaxHealth : s.Cards[c].Damage > 0)).ToList();
    protected override bool Usable(GameEngine e, GameState s, string id) => Hurt(s).Count > 0 || Market.ControlsMilano(s) && s.Player.Health < s.Player.MaxHealth;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (Market.ControlsMilano(s)) e.Prepend(s, new Effect(EffectKind.Heal, id, s.Player.IdentityId, 1));
        if (Hurt(s) is { Count: > 0 } hurt) e.Pause(s, id, "Cargo Hold: heal 1 damage from a friendly character.", Market.Choices(e, s, hurt, c => GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.Heal, id, c, 1))));
    }
}
// Exhaust Mounted Laser → deal 2 damage to an enemy (3 if you control the Milano).
[Card("16171")]
internal sealed class MountedLaser : MarketUpgrade
{
    protected override bool Usable(GameEngine e, GameState s, string id) => e.EnemyTargets(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { e.QueueTarget(s, id, EffectKind.Damage, Market.ControlsMilano(s) ? 3 : 2, "damage"); }
}
// Exhaust Navigation Column and discard 1 card from your hand (the top card of your deck instead if you control the
// Milano) → draw 1 card.
[Card("16172")]
internal sealed class NavigationColumn : MarketUpgrade
{
    protected override bool Usable(GameEngine e, GameState s, string id) => Market.ControlsMilano(s) || s.Zones[Zone.Hand].Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (Market.ControlsMilano(s)) { e.DiscardTopOfDeck(s, 1); e.DrawCards(s, 1); return; }
        e.Pause(s, id, "Navigation Column: discard 1 card from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c), new(EffectKind.Draw, id, Amount: 1) })).ToList());
    }
}
// Exhaust Targeting Screen → remove 2 threat from a scheme (3 if you control the Milano).
[Card("16173")]
internal sealed class TargetingScreen : MarketUpgrade
{
    protected override bool Usable(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { e.QueueTarget(s, id, EffectKind.RemoveThreat, Market.ControlsMilano(s) ? 3 : 2, "scheme"); }
}
// "… Remove this card from the game." (Grand Strategy, Power Unleashed, Tried and True, Triple Threat.)
internal abstract class OnceEvent : CardScript
{
    public override Zone EventDestination(GameEngine e, GameState s, string id) => Zone.Removed;
}
// Hero Action: draw up to your maximum hand size.
[Card("16174")]
internal sealed class GrandStrategy : OnceEvent
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var draw = e.HandSize(s) - s.Zones[Zone.Hand].Count(c => c != id);
        if (draw > 0) e.DrawCards(s, draw);
    }
}
// Hero Action: deal 5 damage to the villain and remove 5 threat from the main scheme.
[Card("16175")]
internal sealed class PowerUnleashed : OnceEvent
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.EnemyTargets(s).Contains(s.Villain.CardId)) s.Queue.Add(new(EffectKind.Damage, id, s.Villain.CardId, 5, Detail: "damage"));
        if (e.SchemeTargets(s, id).Contains(s.MainScheme.CardId)) s.Queue.Add(new(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 5));
    }
}
// Hero Action: choose a player. That player may add up to 3 cards from their discard pile to their hand.
[Card("16176")]
internal sealed class TriedAndTrue : OnceEvent
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.ChoosePlayer(s, id, "Tried and True: choose a player.", () => [new Effect(EffectKind.Chosen, id, Detail: "pick")]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "pick")
        {
            var pile = s.Zones[Zone.PlayerDiscard].Where(c => c != effect.SourceId).ToList();
            if (pile.Count > 0) e.PauseMulti(s, effect.SourceId, "Tried and True: add up to 3 cards from your discard pile to your hand.", pile.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { effect with { TargetId = c, Detail = "take" } })).ToList(), 0, 3);
            return;
        }
        if (effect.Detail == "take" && s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!)) { Move(s, effect.TargetId!, Zone.Hand); Emit(s, "Return", $"Tried and True: {e.Definition(s, effect.TargetId!).Name} to hand.", effect.SourceId); }
    }
}
// Hero Action: ready up to 3 characters.
[Card("16177")]
internal sealed class TripleThreat : OnceEvent
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var exhausted = GameEngine.FriendlyCharacters(s).Where(c => !s.Cards[c].Ready).ToList();
        if (exhausted.Count > 0) e.PauseMulti(s, id, "Triple Threat: ready up to 3 characters.", Market.Choices(e, s, exhausted, c => [new(EffectKind.Chosen, id, c)]), 0, 3);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is not { } c) return; // the multi-pick's own continuation
        if (!s.Cards[c].Ready && GameEngine.OfCharacter(s, c, () => CanReady(s, c))) { GameEngine.OfCharacter(s, c, () => { Ready(s, c); return 0; }); Emit(s, "Ready", "Triple Threat readied " + e.TargetName(s, c) + ".", effect.SourceId, c); }
    }
}
