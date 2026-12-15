using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Spdr;

// Iron Spider's Sinister Six, the modular set of the SP//dr hero pack (C13.4): six Criminal minions, Grand Larceny and Surge in
// Crime.
internal static class Six
{
    public static bool CriminalInPlay(GameEngine e, GameState s) => s.Zones[Zone.Minions].Any(m => e.HasTrait(s, m, "Criminal"));
    public static void DiscardSeven(GameEngine e, GameState s, string id)
    {
        var discarded = e.DiscardEncounterCards(s, 7);
        Emit(s, "Discard", $"{e.Definition(s, id).Name}: {discarded.Count} encounter card(s) discarded.", id);
    }
}
// Grand Larceny. Threat cannot be removed from this scheme while a [[Criminal]] minion is in play.
[Card("31030")]
internal sealed class GrandLarceny : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => Six.CriminalInPlay(e, s);
}
// Bombshell. [star] Divide damage from Bombshell's attack among each character the attacked player controls as evenly as
// possible. [star] Boost: deal 1 indirect damage to each player. Exhaust each character damaged this way.
[Card("31031")]
internal sealed class BombshellMinion : CardScript
{
    public override bool DividesAttackAmongCharacters => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "pick")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "pick")
        {
            var characters = s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).ToList();
            if (characters.Count == 1) Hit(s, id, characters[0]);
            else e.Pause(s, id, "Bombshell: assign 1 indirect damage to a character you control (it is exhausted if damaged).",
                characters.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "hit") })).ToList());
        }
        else if (effect.Detail == "hit") Hit(s, id, effect.TargetId!);
        else if (effect.Detail == "exhaust")
        {
            var c = effect.TargetId!;
            var damaged = c == s.Player.IdentityId ? s.Player.Health < effect.Amount : s.Zones[Zone.Allies].Contains(c) && s.Cards[c].Damage > effect.Amount;
            if (damaged && s.Cards[c].Ready) { Exhaust(s, c); Emit(s, "Exhaust", $"Bombshell exhausts {e.TargetName(s, c)}.", id, c); }
        }
    }
    static void Hit(GameState s, string id, string c) =>
        s.Queue.InsertRange(0, [new(EffectKind.DamageFriendly, id, c, 1), new(EffectKind.Chosen, id, c, c == s.Player.IdentityId ? s.Player.Health : s.Cards[c].Damage, Detail: "exhaust")]);
}
// Electro. [star] Electro gets +1 hit point for each [energy] resource attached to her. [star] Forced Response: after Electro
// engages you or activates against you, choose 1 card from your hand with a printed [energy] resource and attach it to her. Those
// cards are not in play (FFG ruling 77) and go to their owner's discard pile with her; a paid card attached to her (Spider-Tracer)
// counts too.
[Card("31032")]
internal sealed class Electro : CardScript
{
    static List<string> Charged(GameEngine e, GameState s) => s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Resources.Any(r => r.Symbol == "Energy" && r.Amount > 0)).ToList();
    public override bool HoldsFaceUp => true;
    public override bool DiscardCapturedOnLeave => true;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && source == target && s.Zones[Zone.Minions].Contains(source)
            ? s.Zones[Zone.Captured].Concat(s.Players.SelectMany((_, p) => s.ZonesOf(p)[Zone.Upgrades])).Where(c => s.Cards[c].AttachedTo == source)
                .Sum(c => e.Definition(s, c).Resources.Where(r => r.Symbol == "Energy").Sum(r => r.Amount)) : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!s.Zones[Zone.Minions].Contains(id) || !GameEngine.EngagedWithYou(s, id) || Charged(e, s).Count == 0) yield break;
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id || ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "charge")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Minions].Contains(id)) return;
        if (effect.Detail == "charge")
        {
            var cards = Charged(e, s);
            if (cards.Count == 1) Attach(e, s, id, cards[0]);
            else if (cards.Count > 1) e.Pause(s, id, "Electro: attach a card with a printed [energy] resource from your hand to her.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "attach") })).ToList());
        }
        else if (effect.Detail == "attach" && Charged(e, s).Contains(effect.TargetId!)) Attach(e, s, id, effect.TargetId!);
    }
    static void Attach(GameEngine e, GameState s, string id, string card)
    {
        Move(s, card, Zone.Captured); s.Cards[card].AttachedTo = id;
        Emit(s, "Attach", $"Electro takes {e.Definition(s, card).Name} from your hand.", id, card);
    }
}
// Hobgoblin. [star] Forced Interrupt: when Hobgoblin would attack you, discard cards from the top of the encounter deck equal to
// his ATK instead. Take 1 indirect damage for each boost icon discarded this way.
[Card("31033")]
internal sealed class Hobgoblin : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackInitiated || ev.SourceId != id || !s.Zones[Zone.Minions].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
        {
            var discarded = e.DiscardEncounterCards(s, e.Value(s, id, Stat.Attack));
            var icons = discarded.Sum(c => e.BoostIcons(s, c));
            Emit(s, "Discard", $"Hobgoblin: {discarded.Count} encounter card(s) discarded instead of his attack, {icons} boost icon(s).", id);
            if (icons > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: icons));
        });
    }
}
// Iron Spider. Guard. Patrol. Retaliate 1. Toughness. [star] Iron Spider's attacks gain overkill.
[Card("31034")]
internal sealed class IronSpider : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Overkill && source == target && s.Zones[Zone.Minions].Contains(source) ? 1 : 0;
}
// Sandman (minion). Forced Response: after Sandman takes any amount of damage from an attack, discard the top 7 cards of the
// encounter deck (not once the damage has defeated him: FFG ruling, June 8, 2023). [star] Boost: discard the top 7 cards of the
// encounter deck.
[Card("31035")]
internal sealed class SandmanMinion : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDamaged && ev.TargetId == id && ev.Attack && ev.Amount > 0 && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Six.DiscardSeven(e, s, id));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Six.DiscardSeven(e, s, id);
}
// Spot. When Defeated: if Spot was defeated without excess damage, shuffle him into the encounter deck. [star] Boost: put this
// minion into play engaged with you.
[Card("31036")]
internal sealed class Spot : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id && s.Cards[id].Damage <= e.HitPoints(s, id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (s.Cards[id].Zone != Zone.EncounterDiscard) return;
                Move(s, id, Zone.EncounterDeck); Shuffle(s, Zone.EncounterDeck, e.Rng);
                Emit(s, "Shuffle", "Spot was defeated without excess damage: shuffled into the encounter deck.", id);
            });
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
}
// Surge in Crime. Surge. Each [[Criminal]] minion gains surge. Hero Action: if there are no [[Criminal]] minions in play, spend 2
// resources of any type → discard this card.
[Card("31037")]
internal sealed class SurgeInCrime : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Surge && s.Zones[Zone.Environments].Contains(source) && e.Definition(s, target).Type == "minion" && e.Definition(s, target).Traits.Contains("Criminal") ? 1 : 0;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Environments].Contains(id) && !Six.CriminalInPlay(e, s) && e.CanAfford(s, id, 2);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Environments].Contains(id) && s.Player.Form == Form.Hero;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) { e.Discard(s, id); Emit(s, "Discard", "Surge in Crime is discarded.", id); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Spend 2 resources: discard Surge in Crime";
}
