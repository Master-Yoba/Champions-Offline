using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// Scenario #3 of The Mad Titan's Shadow (rulebook pp. 16–17): Thanos with the Infinity Gauntlet set (InfinityGauntlet.cs).
// Every stage: Stalwart (II and III: Toughness). Forced Response: after the Infinity Stone deck runs out, give Thanos 1
// facedown boost card (InfinityStones.Taken).
internal class ThanosVillain : CardScript;
[Card("21111")] internal sealed class ThanosI : ThanosVillain;
// When Revealed: search the encounter deck and discard pile for Thanos's Helmet and reveal it. Shuffle. (A helmet already in
// play is not found: stage III after II.)
[Card("21112", "21113")]
internal sealed class ThanosHelmeted : ThanosVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id) => e.SearchAndReveal(s, d => d.Id == ThanosHelmet.Code, discardPile: true);
}
// The Infinity Stones 1B. When Revealed: put the top card of the Infinity Stone deck into play. Search the encounter deck for
// the Sanctuary side scheme and reveal it. Shuffle the encounter deck.
[Card("21114b")]
internal sealed class TheInfinityStones : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        InfinityStones.PutTopIntoPlay(e, s, id);
        e.SearchAndReveal(s, d => d.Id == Sanctuary.Code, discardPile: false);
    }
}
// Balance the Scales 2B. When Revealed: each player shuffles their discard pile into their deck, then removes the top half of
// their deck (rounded down) from the game. (2A: completing this stage loses the game, as the last stage.)
[Card("21115b")]
internal sealed class BalanceTheScales : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => GameEngine.EachPlayer(s, id, () =>
    {
        foreach (var card in s.Zones[Zone.PlayerDiscard].ToArray()) Move(s, card, Zone.PlayerDeck);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        var half = s.Zones[Zone.PlayerDeck].Count / 2;
        foreach (var card in s.Zones[Zone.PlayerDeck].Take(half).ToArray()) Move(s, card, Zone.Removed);
        Emit(s, "Removed", $"Balance the Scales: {e.DisplayName(s, s.Player.IdentityId)} shuffles their discard pile into their deck and removes {half} cards from the game.", id);
    });
}
// Sanctuary. Hinder 1 per player. Victory 1. Thanos cannot take damage from player cards. When Defeated: each player may
// spend up to 3 [physical] resources from their hand; deal 2 damage to Thanos for each one spent this way, ignoring the tough
// status card (one damage once every player has spent; FFG ruling 84: the When Defeated ability resolves).
[Card(Code)]
internal sealed class Sanctuary : CardScript
{
    public const string Code = "21116";
    const string Spent = "internal:sanctuary-spent";
    public override bool BlocksDamageFrom(GameEngine e, GameState s, string id, string source, string target) =>
        s.Zones[Zone.SideSchemes].Contains(id) && GameEngine.IsVillain(s, target) && s.Cards.TryGetValue(source, out var card) && card.OwnerId != "encounter";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "spend")]), new Effect(EffectKind.Chosen, id, Detail: "damage")]));
    }
    static int Physical(GameEngine e, GameState s, string card) =>
        e.CanSpendFromHand(s, card) ? e.Definition(s, card).Resources.Where(r => r.Symbol is "Physical" or "Wild").Sum(r => r.Amount) : 0;
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "spend":
                // effect.Amount: the physical resources this player has spent so far.
                var cards = s.Zones[Zone.Hand].Where(c => Physical(e, s, c) > 0).ToList();
                if (effect.Amount >= 3 || cards.Count == 0) return;
                e.Pause(s, id, $"Sanctuary: spend up to {3 - effect.Amount} more [physical] resources from your hand (2 damage to Thanos each).",
                    [.. cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, effect.Amount, Detail: "spent") })), ("done", "Spend no more", new List<Effect>())]);
                return;
            case "spent":
                var card = effect.TargetId!;
                var spent = Math.Min(Physical(e, s, card), 3 - effect.Amount);
                Move(s, card, Zone.PlayerDiscard);
                s.Counters[Spent] = s.Counters.GetValueOrDefault(Spent) + spent;
                Emit(s, "Spend", $"Spent {e.Definition(s, card).Name} for {spent} [physical] resource(s).", card);
                e.Prepend(s, new Effect(EffectKind.Chosen, id, Amount: effect.Amount + spent, Detail: "spend"));
                return;
            case "damage":
                if (s.Counters.Remove(Spent, out var total) && total > 0 && e.EnemyTargets(s).Contains(s.Villain.CardId))
                    e.Prepend(s, new Effect(EffectKind.Damage, id, s.Villain.CardId, 2 * total, Detail: "damage-ignoring-tough"));
                return;
        }
    }
}
// An attachment on a villain (Thanos, Loki). Hero Response: after a hero makes a basic attack against that villain, spend
// the symbols → discard this card.
internal abstract class BasicAttackDiscard : CardScript
{
    protected abstract string Symbols { get; }
    protected bool On(GameState s, string id, string target) => s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == target;
    public override int WindowAbilityCost => Symbols.Split(',').Length;
    public override string? WindowAbilityRequiredSymbol => Symbols;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && s.Player.Form == Form.Hero && On(s, id, w.TargetId) && e.CanPaySymbols(s, [.. Symbols.Split(',')]);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Discard(s, id); return false; }
    public override CardPresentation Presentation => new(OfferDescription: $"Spend {Symbols.Replace(",", " and ").ToLowerInvariant()} to discard this card.");
}
// Thanos's Armor. Forced Interrupt: when Thanos would take any amount of damage, reduce that amount by 1. Hero Response:
// spend [energy][physical] → discard this card.
[Card("21117")]
internal sealed class ThanosArmor : BasicAttackDiscard
{
    protected override string Symbols => "Energy,Physical";
    public override int EnemyDamageReduction(GameEngine e, GameState s, string id, string target) => On(s, id, target) ? 1 : 0;
}
// Thanos's Helmet. Thanos gains retaliate 1. Hero Response: spend [mental][physical] → discard this card. (Stage I defeated by
// an attack, stage II revealing the helmet: no retaliate, ruling 220.)
[Card(Code)]
internal sealed class ThanosHelmet : BasicAttackDiscard
{
    public const string Code = "21118";
    protected override string Symbols => "Mental,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Retaliate && On(s, source, target) ? 1 : 0;
}
// Master of the Stones (+1 ATK, +1 SCH). [star] Forced Interrupt: when Thanos activates, put the top card of the Infinity
// Stone deck into play. At the end of this activation, discard Master of the Stones (a cancelled attack ends it too: FFG
// ruling 153).
[Card("21119")]
internal sealed class MasterOfTheStones : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is not (EventKind.AttackInitiated or EventKind.SchemeInitiated) || ev.SourceId != s.Cards[id].AttachedTo || !s.Zones[Zone.Attachments].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            InfinityStones.PutTopIntoPlay(e, s, id);
            if (s.Activation is { } a && a.EnemyId == ev.SourceId) a.ChargeIds.Add(id);
        });
    }
}
// When Revealed (Alter-Ego): Thanos schemes. (Hero): Thanos attacks you; that attack gains overkill and piercing.
[Card("21120")]
internal sealed class AvatarOfDeath : CardScript
{
    public override bool ResolvesAfterAttackInitiation => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: s.Player.Form == Form.Hero ? "attack" : "scheme"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "attack-initiated" || s.Activation is not { } a) return;
        a.Overkill = a.Piercing = true;
        Emit(s, "Attack", "Avatar of Death: the attack gains overkill and piercing.", effect.SourceId);
    }
}
// Incite 1. When Revealed: give Thanos a tough status card; if you cannot, place 2 threat on the main scheme. [star] Boost: give
// Thanos a tough status card.
[Card("21121")]
internal sealed class DeviantSyndrome : CardScript
{
    static bool Toughen(GameEngine e, GameState s, string id)
    {
        var thanos = s.Villain.CardId;
        if (!e.EnemyTargets(s).Contains(thanos) || e.EnemyStatus(s, thanos).Tough > 0) return false;
        e.EnemyStatus(s, thanos).Tough = 1; Emit(s, "Status", e.TargetName(s, thanos) + " gains a tough status card.", id, thanos);
        return true;
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id) { if (!Toughen(e, s, id)) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2)); }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Toughen(e, s, id);
}
// "I Am Inevitable". When Revealed: give Thanos 1 facedown boost card. [star] Boost: discard the top card of the Infinity Stone
// deck and apply its boost icons for this activation as if it were a boost card (abilities on boost cards apply to it: FFG
// ruling, September 2024), so it joins this activation's boost cards.
[Card("21122")]
internal sealed class IAmInevitable : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    { e.GiveFacedownBoost(s); Emit(s, "Boost", e.TargetName(s, s.Villain.CardId) + " is given 1 facedown boost card.", id); }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (InfinityStones.DiscardTop(e, s, id) is { } stone) a.BoostIds.Add(stone);
    }
}
// The Mad Titan. When Revealed: put the top card of the Infinity Stone deck into play. [star] Boost: if damage from this
// attack defeats an ally, put the top card of the Infinity Stone deck into play.
[Card("21123")]
internal sealed class TheMadTitan : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => InfinityStones.PutTopIntoPlay(e, s, id);
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost && a.Attack && a.Damaged.Any(c => e.Definition(s, c).Type == "ally" && s.Cards[c].Zone != Zone.Allies)) InfinityStones.PutTopIntoPlay(e, s, id);
    }
}
// The Titan's Throne. When Revealed: choose and discard an Infinity Stone from play.
[Card("21124")]
internal sealed class TheTitansThrone : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var stones = InfinityStones.InPlay(e, s);
        if (stones.Count > 0)
            e.Pause(s, id, "The Titan's Throne: choose an Infinity Stone to discard.", stones.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => InfinityStones.Discard(e, s, effect.TargetId!);
}
// Tribute (Children of Thanos). When Defeated: deal the player who defeated this scheme a facedown encounter card.
[Card("21128")]
internal sealed class Tribute : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id) yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.DealEncounter(s));
    }
}
// Corvus Glaive (Children of Thanos). Retaliate 1. Toughness. [star] Boost: discard an ally or support you control.
[Card("21125")]
internal sealed class CorvusGlaiveMinion : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        InfinityStone.DiscardYours(e, s, id, "Corvus Glaive: discard an ally or support you control.", Zone.Allies, Zone.Supports);
}
// Proxima Midnight (Children of Thanos). [star] Her attacks gain piercing. [star] Boost: discard an ally or upgrade you control.
[Card("21126")]
internal sealed class ProximaMidnightMinion : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && source == target ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        InfinityStone.DiscardYours(e, s, id, "Proxima Midnight: discard an ally or upgrade you control.", Zone.Allies, Zone.Upgrades);
}
// Ebony Maw (Children of Thanos). Villainous. [star] Boost: give this enemy 1 additional boost card.
[Card("21127")]
internal sealed class EbonyMawMinion : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.GiveBoostCard(s, a);
}
