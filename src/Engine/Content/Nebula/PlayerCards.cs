using MarvelChampions.Local.Engine.Content.StarLord;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nebula;

// The Nebula pack's aspect and basic cards (MC22). Reprints share their original's script: Determination, The Power of
// Justice, Heroic Intuition, Cosmo, Knowhere, First Aid and the basic resources.

// Eros. Response: after you play Eros from your hand, confuse a minion for each [mental] resource you used to pay for him
// (one minion each: FFG rulings 9, September 2024, and 19, October 2024).
[Card("22011")]
internal sealed class Eros : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        // A wild resource can be declared [mental] as it is generated (RR Wild Resource; Q3.3 P19).
        var mental = symbols.Count(x => x is "Mental" or "Wild");
        if (mental > 0) s.Queue.Add(new(EffectKind.Chosen, id, Amount: mental, Detail: "confuse"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var minions = s.Zones[Zone.Minions].Where(m => e.EnemyStatus(s, m).Confused == 0 && !e.HasKeyword(s, m, Keyword.Stalwart)).ToList();
        if (effect.Detail == "confuse")
        {
            if (minions.Count == 0) return;
            e.PauseMulti(s, effect.SourceId, $"Eros: confuse up to {effect.Amount} minion(s).", minions.Select(m => (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, m, Detail: "one") })).ToList(), 1, effect.Amount);
            return;
        }
        if (effect.Detail == "one" && s.Zones[Zone.Minions].Contains(effect.TargetId!))
        { e.EnemyStatus(s, effect.TargetId!).Confused = 1; Emit(s, "Status", "Eros confuses " + e.TargetName(s, effect.TargetId!) + ".", effect.SourceId, effect.TargetId); }
    }
}
// Wraith. Hero Interrupt: when a boost card is turned faceup, exhaust Wraith and deal 1 damage to him → cancel that card's
// "Boost" effect (only in hero form: FFG ruling 33).
[Card("22012")]
internal sealed class Wraith : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BoostRevealed && s.Player.Form == Form.Hero && s.Zones[Zone.Allies].Contains(id) && Controls(s, id) && s.Cards[id].Ready
        && s.Cards.ContainsKey(w.SourceId) && e.Definition(s, w.SourceId).BoostStar;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id); s.Cards[w.SourceId].Counters["boost:ability-cancelled"] = 1;
        Emit(s, "Interrupt", $"Wraith cancels {e.Definition(s, w.SourceId).Name}'s boost ability.", id, w.SourceId);
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, id, 1));
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Wraith: exhaust and take 1 damage to cancel the boost ability.");
}
// Venom (Guardian ally). While there is no threat on the main scheme, reduce all consequential damage Venom takes by 1.
[Card("22013")]
internal sealed class VenomAlly : CardScript
{
    public override int ConsequentialDamageReduction(GameEngine e, GameState s, string id) => GameEngine.MainSchemes(s).All(m => m.Threat == 0) ? 1 : 0;
}
// Justice Served. Play under any player's control. Max 1 per player. Hero Response: after you thwart and remove the last
// threat from a scheme, discard Justice Served → ready your hero.
[Card("22014")]
internal sealed class JusticeServed : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.SchemeCleared && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && !s.Cards[s.Player.IdentityId].Ready;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id); Ready(s, s.Player.IdentityId);
        Emit(s, "Ready", "Justice Served readies " + e.DisplayName(s, s.Player.IdentityId) + ".", id);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard Justice Served: ready your hero.");
}
// One Way or Another. Max 1 per round. Hero Action: search the encounter deck for a side scheme. Reveal that side scheme →
// draw 3 cards (shuffle the encounter deck). With no side scheme to find, the cost cannot be paid (FFG ruling 29, October
// 2024); a revealed side scheme whose effects are cancelled still counts (ruling 163).
[Card("22015", "30017")]
internal sealed class OneWayOrAnother : CardScript
{
    static string Limit(GameState s) => "one-way-or-another:" + s.Player.Id;
    static List<string> Schemes(GameEngine e, GameState s) => GameEngine.EncounterPile(s, Zone.EncounterDeck, s.Villain.Pile).Where(c => e.Definition(s, c).Type == "side_scheme").ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && Schemes(e, s).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        UseLimit(s.RoundUses, Limit(s));
        var schemes = Schemes(e, s).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
        if (schemes.Count == 1) { Reveal(e, s, id, schemes[0]); return; }
        e.Pause(s, id, "One Way or Another: choose a side scheme to reveal.", schemes.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (s.Zones[Zone.EncounterDeck].Contains(effect.TargetId!)) Reveal(e, s, effect.SourceId, effect.TargetId!); }
    static void Reveal(GameEngine e, GameState s, string id, string scheme)
    {
        Move(s, scheme, Zone.Resolving);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        e.Prepend(s, new Effect(EffectKind.RevealCard, scheme), new Effect(EffectKind.Draw, id, Amount: 3));
    }
}
// Brains Over Brawn. Hero Response (attack): after your hero makes a basic thwart, deal damage to an enemy equal to your
// hero's THW (after the thwart: "for this thwart" bonuses have ended, constant ones count: FFG ruling, May 2025).
[Card("22018")]
internal sealed class BrainsOverBrawn : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroThwartResolved && s.Player.Form == Form.Hero && (e.EnemyTargets(s, true).Count > 0 || s.Player.Status.Stunned > 0);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return false; }
        var amount = e.Value(s, s.Player.IdentityId, Stat.Thwart);
        var targets = e.EnemyTargets(s, true);
        e.Pause(s, id, $"Brains Over Brawn: deal {amount} damage to an enemy.", targets.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Damage, id, t, amount, Detail: "attack") })).ToList());
        return false;
    }
}
// Daughters of Thanos. Team-Up (Gamora and Nebula). Max 1 per deck. Hero Action: draw 3 cards. (Both named characters in
// play in any form, as hero or ally: FFG ruling 295.)
[Card("22022")]
internal sealed class DaughtersOfThanos : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.DrawCards(s, 3);
}

// Energy Spear (Aggression). Attach to a Guardian ally. Max 1 per ally. Attached ally gets +2 ATK and gains piercing.
[Card("22032")]
internal sealed class EnergySpear : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Where(a => Guardians.Guardian(e, s, a) && !s.Zones[Zone.Upgrades].Any(u => s.Cards[u].AttachedTo == a && s.Cards[u].DefinitionId == s.Cards[id].DefinitionId)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => s.Cards[source].AttachedTo == target && stat == Stat.Attack ? 2 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Guardians of the Galaxy (Leadership, Team). Play under any player's control. Max 1 Team card per player. If each of your
// characters has the Guardian trait, this card gains: "Response: after you play an upgrade on an ally, draw 1 card."
[Card("22033")]
internal sealed class GuardiansOfTheGalaxy : CardScript
{
    public override bool CanControl(GameEngine e, GameState s, string id) => !s.Zones[Zone.Supports].Any(c => c != id && Controls(s, c) && e.HasTrait(s, c, "Team"));
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => CanControl(e, s, id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.Amount != 1 || ev.SourceId is not { } played || !s.Zones[Zone.Supports].Contains(id) || !Controls(s, id)) yield break;
        if (e.Definition(s, played).Type != "upgrade" || !Controls(s, played) || s.Cards[played].AttachedTo is not { } host || !s.Zones[Zone.Allies].Contains(host)) yield break;
        if (!Guardians.Yours(s).All(c => Guardians.Guardian(e, s, c))) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Guardians of the Galaxy: draw 1 card?", "draw", "Draw 1 card"), Effects: [new(EffectKind.Draw, id, Amount: 1)]);
    }
}
// Defensive Training (Protection, Condition). Uses (2 training counters). Alter-Ego Action: exhaust this card and remove 1
// training counter from it → choose a Protection event in your discard pile and shuffle it into your deck.
// (Vigilante, Leadership and Assault Training are the same for their aspects.)
internal abstract class AspectTraining : CardScript
{
    protected abstract string Aspect { get; }
    List<string> Events(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).Type == "event" && e.Definition(s, c).Aspect == Aspect).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("training") > 0 && Events(e, s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        s.Cards[id].Counters["training"]--;
        e.Pause(s, id, e.Definition(s, id).Name + ": shuffle an event from your discard pile into your deck.", Events(e, s).DistinctBy(c => s.Cards[c].DefinitionId).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!)) return;
        Move(s, effect.TargetId!, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Shuffle", e.Definition(s, effect.SourceId).Name + " shuffles " + e.Definition(s, effect.TargetId!).Name + " into the deck.", effect.SourceId);
        if (s.Cards[effect.SourceId].Counters.GetValueOrDefault("training") == 0) e.Discard(s, effect.SourceId);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Shuffle an event from your discard pile into your deck";
}
[Card("22034")] internal sealed class DefensiveTraining : AspectTraining { protected override string Aspect => "protection"; }
// Honorary Guardian (basic, Title). Play only if your identity has the Guardian trait. Attach to a friendly character.
// Max 1 per character. Attached character gets +1 hit point and gains the Guardian trait.
[Card("22035")]
internal sealed class HonoraryGuardian : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardians.Guardian(e, s, s.Player.IdentityId);
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        GameEngine.FriendlyCharacters(s).Where(c => !s.Zones[Zone.Upgrades].Any(u => s.Cards[u].AttachedTo == c && s.Cards[u].DefinitionId == s.Cards[id].DefinitionId)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => s.Cards[source].AttachedTo == target && stat == Stat.HitPoints ? 1 : 0;
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) => s.Cards[source].AttachedTo == target ? ["Guardian"] : [];
}
