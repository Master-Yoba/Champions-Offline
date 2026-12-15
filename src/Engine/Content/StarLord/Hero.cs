using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.StarLord;

// Star-Lord (MC17, Leadership starter). Several of his cards count the facedown encounter cards in front of him: the cards
// dealt to his player and not yet revealed (his own "What could go wrong?" and Daring Escape deal them).
internal static class Quill
{
    public const string ElementGun = "17007";
    public static int Dealt(GameState s) => s.Zones[Zone.DealtEncounter].Count(c => s.Cards[c].AssignedTo == s.Player.Id);
    public static bool ControlsElementGun(GameState s) => s.Zones[Zone.Upgrades].Any(c => s.Cards[c].DefinitionId == ElementGun);
    public static void DealYourself(GameEngine e, GameState s, string source)
    {
        e.DealEncounter(s);
        Emit(s, "Deal", e.DisplayName(s, s.Player.IdentityId) + " deals themself a facedown encounter card.", source);
    }
}
// Each ally you control gains the Guardian trait. "What could go wrong?" — Interrupt: when you play a card from your hand,
// deal yourself 1 facedown encounter card → reduce the cost to play that card by 3. (Limit once per round.)
[Card("17001a")]
internal sealed class StarLordHero : CardScript
{
    static string Limit(GameState s) => "what-could-go-wrong:" + s.Player.Id;
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        source == s.Player.IdentityId && s.Zones[Zone.Allies].Contains(target) ? ["Guardian"] : [];
    public override int PlayDiscountOffer(GameEngine e, GameState s, string id, string card) =>
        s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && e.Cost(s, card) > 0 ? 3 : 0;
    public override string PlayDiscountLabel(GameEngine e, GameState s, string id, int discount) => "\"What could go wrong?\": deal yourself an encounter card, reduce the cost by 3";
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "play-discount") return;
        UseLimit(s.RoundUses, Limit(s));
        Quill.DealYourself(e, s, effect.SourceId);
    }
}
// Setup: search your deck and discard pile for a copy of the Element Gun upgrade and add it to your hand. Smooth Talker —
// Action: choose a card in your hand; swap that card with the top card of your deck. (Limit once per round.)
[Card("17001b")]
internal sealed class PeterQuill : CardScript
{
    static string Limit(GameState s) => "smooth-talker:" + s.Player.Id;
    public override void PlayerSetup(GameEngine e, GameState s, string id)
    {
        var gun = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Quill.ElementGun);
        if (gun is not null) { Move(s, gun, Zone.Hand); Emit(s, "Setup", "Peter Quill adds Element Gun to his hand.", id); }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && s.Zones[Zone.Hand].Count > 0 && s.Zones[Zone.PlayerDeck].Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit(s));
        e.Pause(s, id, "Smooth Talker: choose a card in your hand to swap with the top card of your deck.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = effect.TargetId!; var deck = s.Zones[Zone.PlayerDeck];
        if (!s.Zones[Zone.Hand].Contains(card) || deck.Count == 0) return;
        var top = deck[0];
        Move(s, top, Zone.Hand); Move(s, card, Zone.PlayerDeck); deck.Remove(card); deck.Insert(0, card);
        Emit(s, "Swap", $"Smooth Talker: {e.Definition(s, card).Name} goes on top of the deck; the top card comes to hand.", effect.SourceId);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Smooth Talker: swap a card in hand with the top of your deck";
}
// Response: after you play Nova Prime from your hand, defeat a non-Elite minion.
[Card("17002")]
internal sealed class NovaPrime : CardScript
{
    static List<string> Minions(GameEngine e, GameState s) => s.Zones[Zone.Minions].Where(m => !e.HasTrait(s, m, "Elite")).ToList();
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.AllyPlayed && w.SourceId == id && Minions(e, s).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Pause(s, id, "Nova Prime: defeat a non-Elite minion.", Minions(e, s).Select(m => (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, id, m) })).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.Minions].Contains(effect.TargetId!)) e.DefeatByAbility(s, effect.TargetId!, effect.SourceId);
    }
    public override CardPresentation Presentation => new(OfferDescription: "Defeat a non-Elite minion.");
}
// Hero Action: deal yourself 1 facedown encounter card → ready your hero and draw 1 card.
[Card("17003")]
internal sealed class DaringEscape : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        Quill.DealYourself(e, s, id);
        if (!s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId);
        e.DrawCards(s, 1);
    }
}
// Hero Action (thwart): remove 2 threat from a scheme, and 2 more for each facedown encounter card in front of you.
[Card("17004")]
internal sealed class GutsyMove : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 2 + 2 * Quill.Dealt(s), "scheme");
    }
}
// Play only if you control an Element Gun. Hero Action (attack): deal 5 damage to an enemy, and 2 more for each facedown
// encounter card in front of you.
[Card("17005")]
internal sealed class SlidingShot : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Quill.ControlsElementGun(s);
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        e.QueueTarget(s, id, EffectKind.Damage, 5 + 2 * Quill.Dealt(s), "attack");
    }
}
// Hero Interrupt: when you would take any amount of damage from the villain's attack, discard this card → prevent all of
// that damage. Change to alter-ego form and draw 2 cards.
[Card("17006")]
internal sealed class BadBoy : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero && GameEngine.IsVillain(s, w.SourceId) && s.Zones[Zone.Supports].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id); w.Amount = 0;
        Emit(s, "Interrupt", "Bad Boy: all of the damage is prevented.", id);
        e.SetForm(s, Form.AlterEgo); e.DrawCards(s, 2);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard Bad Boy: prevent all of the damage, change to alter-ego, draw 2.");
}
// Restricted. Hero Action (attack): exhaust Element Gun and spend 1 resource of any type → deal 3 damage to an enemy. This
// attack gains piercing.
[Card(Quill.ElementGun)]
internal sealed class ElementGun : CardScript
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && source == target ? 1 : 0;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e, s, id) && e.EnemyTargets(s, true).Count > 0 && e.CanAfford(s, id, 1);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, id);
        if (Sting.Stunned(s, id)) return;
        e.QueueTarget(s, id, EffectKind.Damage, 3, "attack");
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Element Gun: 3 damage (piercing)";
}
// Star-Lord gains the Aerial trait. Hero Interrupt: when Star-Lord would take any amount of damage, exhaust Jet Boots →
// prevent 1 of that damage for each facedown encounter card in front of you.
[Card("17008")]
internal sealed class JetBoots : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) ? ["Aerial"] : [];
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero
        && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && Quill.Dealt(s) > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id); w.Amount = Math.Max(0, w.Amount - Quill.Dealt(s)); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust Jet Boots: prevent 1 damage for each facedown encounter card in front of you.");
}
// Each Guardian character you control gets +1 THW.
[Card("17009")]
internal sealed class LeaderOfTheGuardians : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Thwart && s.Zones[Zone.Upgrades].Contains(source) && (target == s.Player.IdentityId || s.Zones[Zone.Allies].Contains(target)) && e.HasTrait(s, target, "Guardian") ? 1 : 0;
}
// While you are in hero form, you get +1 hand size for each facedown encounter card in front of you (to a maximum of +3).
[Card("17010")]
internal sealed class StarLordsHelmet : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HandSize && target == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(source) ? Math.Min(3, Quill.Dealt(s)) : 0;
}
// Obligation. You may flip to alter-ego form. Choose: exhaust Peter Quill → remove Banishment from the game; or discard an
// Element Gun from play (if you cannot, place 3 threat on the main scheme), then discard this.
[Card("17024")]
internal sealed class Banishment : ObligationCard
{
    protected override string ConsequenceLabel => "Discard an Element Gun (or place 3 threat on the main scheme)";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Upgrades].FirstOrDefault(c => s.Cards[c].DefinitionId == Quill.ElementGun) is { } gun) e.Discard(s, gun);
        else e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 3));
    }
}
// Retaliate 1. The first treachery the engaged player reveals each villain phase gains surge.
[Card("17026")]
internal sealed class MisterKnife : CardScript
{
    public override void OnEncounterRevealed(GameEngine e, GameState s, string id, string revealed)
    {
        if (e.Definition(s, revealed).Type != "treachery" || !s.Zones[Zone.Minions].Contains(id) || GameEngine.EngagedPlayer(s, id) != s.Player || s.Phase != Phase.Villain) return;
        var key = "mister-knife:" + s.Player.Id;
        if (s.RoundUses.GetValueOrDefault(key) > 0) return;
        UseLimit(s.RoundUses, key);
        e.Surge(s, revealed);
    }
}
// When Revealed: discard 1 card at random from your hand, take 1 damage, and place 1 threat on the main scheme.
[Card("17027")]
internal sealed class SpartoiCunning : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Hand].Count > 0) e.RandomDiscard(s);
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1), new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
    }
}
