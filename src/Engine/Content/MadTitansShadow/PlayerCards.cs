using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// The Mad Titan's Shadow's aspect and basic cards (C10.6): Spectrum's Leadership and basic precon cards and the four-aspect
// cards of Adam Warlock's precon. Reprints share their original's script (Moxie, Avengers Tower, Avengers Mansion, Uppercut,
// Combat Training, For Justice!, Heroic Intuition, Make the Call, Inspired, Counter-Punch, Armored Vest).
internal static class BoxCards
{
    public static bool Mystic(GameEngine e, GameState s) => e.HasTrait(s, s.Player.IdentityId, "Mystic");
    // The villain's stage number (Hela A1 is stage 1: FFG ruling 11); null when it has none.
    public static int? StageNumber(GameEngine e, GameState s)
    {
        var stage = e.Definition(s, s.Villain.CardId).Stage;
        if (stage.Length > 0 && char.IsDigit(stage[^1])) return stage[^1] - '0';
        return stage switch { "I" => 1, "II" => 2, "III" => 3, "IV" => 4, _ => null };
    }
    public static int PhysicalIn(GameEngine e, GameState s, string card) => e.CanSpendFromHand(s, card) ? e.Definition(s, card).Resources.Where(r => r.Symbol is "Physical" or "Wild").Sum(r => r.Amount) : 0;
}

// Captain America (Steve Rogers). Toughness. Reduce the cost to play him by 1 for each Avenger character you control.
[Card("21011")]
internal sealed class CaptainAmericaAlly : CardScript
{
    public override int OwnCostModifier(GameEngine e, GameState s, string id) =>
        -s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Count(c => (c == s.Player.IdentityId || Controls(s, c)) && e.HasTrait(s, c, "Avenger"));
}
// Power Man (Victor Alvarez). He enters play with 2 chi counters. Action: discard any number of chi counters → he gets +2 ATK
// for each until the end of the phase.
[Card("21012")]
internal sealed class PowerMan : CardScript
{
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters["chi"] = 2;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id) && Controls(s, id) && s.Cards[id].Counters.GetValueOrDefault("chi") > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Power Man: discard how many chi counters?", Enumerable.Range(1, s.Cards[id].Counters["chi"]).Select(n => (n.ToString(), $"{n} (+{2 * n} ATK)", new List<Effect> { new(EffectKind.Chosen, id, Amount: n) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var n = Math.Min(effect.Amount, s.Cards[id].Counters.GetValueOrDefault("chi"));
        if (n <= 0) return;
        s.Cards[id].Counters["chi"] -= n;
        s.LastingEffects.Add(new(LastingKind.StatModifier, id, 2 * n, Expiry.EndOfPhase, id, Stat.Attack));
        Emit(s, "Ability", $"Power Man discards {n} chi counter(s): +{2 * n} ATK until the end of the phase.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard chi counters → +2 ATK each this phase";
}
// White Tiger (Ava Ayala). Response: after you play her from your hand, draw X cards (at most 3), X the villain's stage number
// (1 when it has none).
[Card("21013")]
internal sealed class WhiteTigerAlly : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.AllyPlayed && w.SourceId == id;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var x = Math.Min(3, BoxCards.StageNumber(e, s) ?? 1);
        e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: x));
        Emit(s, "Response", $"White Tiger: draw {x} card(s).", id); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "White Tiger: draw cards equal to the villain's stage number.");
}
// Kaluu. Response: after Kaluu enters play, search the top 5 cards of your deck for an event → add it to your hand. Shuffle.
[Card("21014")]
internal sealed class Kaluu : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.PlayerDeck].Count > 0)
            yield return new(id, AbilityType.Response, Offer: ("Kaluu: search the top 5 cards of your deck for an event?", "search", "Search"), Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "search") Gamora.Zehoberei.SearchDeck(e, s, effect.SourceId, s.Zones[Zone.PlayerDeck].Take(5).ToList(), c => e.Definition(s, c).Type == "event", "Kaluu: choose an event.");
        else if (effect.Detail == "found") Gamora.Zehoberei.Found(e, s, effect);
    }
}
// Mighty Avengers (Team). Play under any player's control. Max 1 Team per player. If each of your characters has the Avenger
// trait, each ally you control gets +1 THW and +1 ATK.
[Card("21015")]
internal sealed class MightyAvengers : CardScript
{
    public override bool CanControl(GameEngine e, GameState s, string id) => !s.Zones[Zone.Supports].Any(c => c != id && Controls(s, c) && e.HasTrait(s, c, "Team"));
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => CanControl(e, s, id);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat)
    {
        if (stat is not (Stat.Attack or Stat.Thwart) || !s.Zones[Zone.Supports].Contains(source) || !s.Cards.TryGetValue(target, out var card) || card.Zone != Zone.Allies) return 0;
        var controller = s.Cards[source].ControllerId ?? s.Cards[source].OwnerId;
        if ((card.ControllerId ?? card.OwnerId) != controller || PlayerIndex(s, controller) is not { } p) return 0;
        var zones = s.ZonesOf(p);
        return zones[Zone.Identity].Concat(zones[Zone.Allies]).All(c => e.HasTrait(s, c, "Avenger")) ? 1 : 0;
    }
}
// Mass Attack. Hero Action (attack): exhaust 3 allies you control that share a trait with your hero → deal X damage to an
// enemy, X the total ATK of those allies and your hero.
[Card("21016")]
internal sealed class MassAttack : CardScript
{
    static List<string> Allies(GameEngine e, GameState s)
    {
        var traits = e.Definition(s, s.Player.IdentityId).Traits;
        return s.Zones[Zone.Allies].Where(a => Controls(s, a) && s.Cards[a].Ready && traits.Any(t => e.HasTrait(s, a, t))).ToList();
    }
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Allies(e, s).Count >= 3 && e.EnemyTargets(s, true).Count > 0;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var allies = Allies(e, s);
        if (allies.Count == 3) { Exhaust3(e, s, id, allies); return; }
        e.PauseMulti(s, id, "Mass Attack: choose 3 allies to exhaust.", allies.Select(a => (a, e.TargetName(s, a), new List<Effect> { new(EffectKind.Chosen, id, a, Detail: "ally") })).ToList(), 3, 3);
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "attack"));
    }
    static void Exhaust3(GameEngine e, GameState s, string id, List<string> allies)
    {
        foreach (var a in allies) { Exhaust(s, a); s.Cards[id].Counters["mass:" + a] = 1; }
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "attack"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "ally") { Exhaust(s, effect.TargetId!); s.Cards[id].Counters["mass:" + effect.TargetId] = 1; return; }
        var chosen = s.Cards[id].Counters.Keys.Where(k => k.StartsWith("mass:")).ToList();
        var x = chosen.Sum(k => s.Cards.ContainsKey(k[5..]) ? e.Value(s, k[5..], Stat.Attack) : 0) + e.Value(s, s.Player.IdentityId, Stat.Attack);
        foreach (var k in chosen) s.Cards[id].Counters.Remove(k);
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: x, Detail: "attack"));
        Emit(s, "Attack", $"Mass Attack: {x} damage.", id);
    }
}
// Band Together. This card generates a [wild] resource for each ally you control (at most 3).
[Card("21018")]
internal sealed class BandTogether : CardScript
{
    public override Resource[]? DynamicResources(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Count(a => Controls(s, a)) is var n and > 0 ? [new("Wild", Math.Min(3, n))] : [];
}
// Blade (Eric Brooks). [star] Forced Response: after Blade thwarts or attacks, spend a [physical] resource from your hand or
// discard Blade.
[Card("21019")]
internal sealed class Blade : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId != id || ev.Kind is not (EventKind.AttackResolved or EventKind.AllyThwarted)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "upkeep")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "spend") { if (s.Zones[Zone.Hand].Contains(effect.TargetId!)) { Move(s, effect.TargetId!, Zone.PlayerDiscard); Emit(s, "Spend", "Blade: spent " + e.Definition(s, effect.TargetId!).Name + ".", id); } return; }
        if (!s.Zones[Zone.Allies].Contains(id)) return;
        var cards = s.Zones[Zone.Hand].Where(c => BoxCards.PhysicalIn(e, s, c) > 0).ToList();
        if (cards.Count == 0) { e.Discard(s, id); return; }
        e.Pause(s, id, "Blade: spend a [physical] resource from your hand, or discard Blade.",
            [.. cards.Select(c => (c, "Spend " + e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "spend") })), ("discard", "Discard Blade", [new(EffectKind.Discard, id, id)])]);
    }
}
// Ready to Rumble. Play under any player's control. Max 1 per player. Hero Response: after you change form, discard this card →
// ready your hero.
[Card("21022", "32051")]
internal sealed class ReadyToRumble : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id); Ready(s, s.Player.IdentityId);
        Emit(s, "Response", "Ready to Rumble: your hero readies.", id); return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard Ready to Rumble to ready your hero.");
}
// Marvel Boy (Noh-Varr). Interrupt: when Marvel Boy attacks, spend a [physical] resource → this attack gains piercing and ranged.
[Card("21041")]
internal sealed class MarvelBoy : CardScript
{
    public override int WindowAbilityCost => 1;
    public override string? WindowAbilityRequiredSymbol => "Physical";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.AllyAttacking && w.SourceId == id && e.CanPayPhysical(s);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.Cards[id].Counters["piercing"] = 1; s.Cards[id].Counters["ranged"] = 1; w.After.Add(new(EffectKind.Chosen, id, Detail: "clear"));
        Emit(s, "Interrupt", "Marvel Boy: this attack gains piercing and ranged.", id); return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { s.Cards[effect.SourceId].Counters.Remove("piercing"); s.Cards[effect.SourceId].Counters.Remove("ranged"); }
    public override CardPresentation Presentation => new(OfferDescription: "Spend a [physical] resource: Marvel Boy's attack gains piercing and ranged.");
}
// The Cosmic Entity events. Action: shuffle this card into the encounter deck (without looking). When Revealed: an effect,
// then remove this card from the game; it cannot be canceled. Dealt as a boost card, it goes to its owner's discard pile.
internal abstract class CosmicEntity : CardScript
{
    protected abstract void Revealed(GameEngine e, GameState s, string id);
    public override bool CannotBeCanceled => true;
    public override Zone EventDestination(GameEngine e, GameState s, string id) => Zone.EncounterDeck;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        Emit(s, "Event", e.Definition(s, id).Name + " will be shuffled into the encounter deck.", id);
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Revealed(e, s, id);
        Move(s, id, Zone.Removed);
        Emit(s, "Removed", e.Definition(s, id).Name + " is removed from the game.", id);
    }
}
// In-Betweener. When Revealed: deal 2 damage to the villain.
[Card("21042")]
internal sealed class InBetweener : CosmicEntity
{
    protected override void Revealed(GameEngine e, GameState s, string id) { if (e.EnemyTargets(s).Contains(s.Villain.CardId)) e.Prepend(s, new Effect(EffectKind.Damage, id, s.Villain.CardId, 2, Detail: "damage")); }
}
// Living Tribunal. When Revealed: remove 2 threat from the main scheme.
[Card("21048")]
internal sealed class LivingTribunal : CosmicEntity
{
    protected override void Revealed(GameEngine e, GameState s, string id) { if (e.SchemeTargets(s, id).Contains(s.MainScheme.CardId)) e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 2)); }
}
// Eternity. When Revealed: draw 1 card.
[Card("21054")]
internal sealed class Eternity : CosmicEntity
{
    protected override void Revealed(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: 1));
}
// The Gardener. When Revealed: heal 2 damage from your identity.
[Card("21060")]
internal sealed class TheGardener : CosmicEntity
{
    protected override void Revealed(GameEngine e, GameState s, string id) { if (s.Player.Health < s.Player.MaxHealth) e.Heal(s, s.Player.IdentityId, 2); }
}
// Magic Attack. Play only if your identity has the Mystic trait. Hero Action (attack): choose an enemy and discard up to 5 cards
// from the top of your deck → 1 damage to it for each card discarded (the number is chosen first: FFG ruling).
[Card("21043")]
internal sealed class MagicAttack : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => BoxCards.Mystic(e, s);
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        var most = Math.Min(5, s.Zones[Zone.PlayerDeck].Count);
        if (most == 0 || target is null) return;
        e.Pause(s, id, "Magic Attack: discard how many cards from the top of your deck?", Enumerable.Range(1, most).Select(n => (n.ToString(), $"{n} ({n} damage)", new List<Effect> { new(EffectKind.Chosen, id, target, n) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var n = e.DiscardTopOfDeck(s, effect.Amount).Count;
        if (n > 0 && e.EnemyTargets(s, true).Contains(effect.TargetId!)) e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, effect.TargetId, n, Detail: "attack"));
    }
}
// Zone of Silence. Play only if your identity has the Mystic trait. Hero Action (thwart): choose a scheme and discard up to 4
// cards from the top of your deck → remove 1 threat from it for each card discarded.
[Card("21050")]
internal sealed class ZoneOfSilence : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => BoxCards.Mystic(e, s);
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        var most = Math.Min(4, s.Zones[Zone.PlayerDeck].Count);
        if (most == 0 || target is null) return;
        e.Pause(s, id, "Zone of Silence: discard how many cards from the top of your deck?", Enumerable.Range(1, most).Select(n => (n.ToString(), $"{n} ({n} threat)", new List<Effect> { new(EffectKind.Chosen, id, target, n) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var n = e.DiscardTopOfDeck(s, effect.Amount).Count;
        if (n > 0 && e.SchemeTargets(s, effect.SourceId).Contains(effect.TargetId!)) e.Prepend(s, new Effect(EffectKind.RemoveThreat, effect.SourceId, effect.TargetId, n));
    }
}
// Summoning Spell. Play only if your identity has the Mystic trait. Hero Action: discard cards from the top of your deck until
// you discard an ally → put that ally into play under your control.
[Card("21055")]
internal sealed class SummoningSpell : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => BoxCards.Mystic(e, s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!e.EnsurePlayerDeck(s)) return;
        for (var count = s.Zones[Zone.PlayerDeck].Count; count > 0; count--)
        {
            var top = s.Zones[Zone.PlayerDeck][0]; Move(s, top, Zone.PlayerDiscard);
            Emit(s, "Discard", "Summoning Spell: discarded " + e.Definition(s, top).Name + ".", top);
            if (e.Definition(s, top).Type != "ally") continue;
            if (e.CanPutAlly(s, top)) e.PutAlly(s, top); else Emit(s, "Summon", e.Definition(s, top).Name + " cannot enter play.", top);
            break;
        }
        if (s.Zones[Zone.PlayerDeck].Count == 0) e.EnsurePlayerDeck(s);
    }
}
// Shield Spell. Play only if your identity has the Mystic trait. Hero Interrupt (defense): when you would take any amount of
// damage from an attack, discard that many cards from the top of your deck → prevent all damage from this attack.
[Card("21061")]
internal sealed class ShieldSpell : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.Amount > 0 && w.TargetId == s.Player.IdentityId && s.Player.Form == Form.Hero && BoxCards.Mystic(e, s) && s.Zones[Zone.PlayerDeck].Count >= w.Amount;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.DiscardTopOfDeck(s, w.Amount); w.Amount = 0;
        Emit(s, "Interrupt", "Shield Spell prevents all damage from this attack.", id); return false;
    }
}
// Audacity, Determination, Innovation, Preservation. Max 1 per deck. Hero Response: after you spend this card, an effect.
internal abstract class SpentResponse : CardScript
{
    protected abstract bool Useful(GameEngine e, GameState s, string id);
    protected abstract void Use(GameEngine e, GameState s, string id);
    protected abstract string Label { get; }
    public override void OnSpent(GameEngine e, GameState s, string id, string payingFor)
    {
        if (s.Player.Form == Form.Hero && Useful(e, s, id)) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "offer"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "offer") { if (Useful(e, s, effect.SourceId)) e.Pause(s, effect.SourceId, e.Definition(s, effect.SourceId).Name + ": " + Label + "?", [("use", Label, [effect with { Detail = "use" }])], true); return; }
        if (effect.Detail == "use") Use(e, s, effect.SourceId); else HandleOther(e, s, effect);
    }
    protected virtual void HandleOther(GameEngine e, GameState s, Effect effect) { }
}
[Card("21046", "25021", "56018")]
internal sealed class Audacity : SpentResponse
{
    protected override string Label => "Deal 1 damage to the villain";
    protected override bool Useful(GameEngine e, GameState s, string id) => e.EnemyTargets(s).Contains(s.Villain.CardId);
    protected override void Use(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.Damage, id, s.Villain.CardId, 1, Detail: "damage"));
}
[Card("21052", "22016")]
internal sealed class Determination : SpentResponse
{
    protected override string Label => "Remove 1 threat from the main scheme";
    protected override bool Useful(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Contains(s.MainScheme.CardId);
    protected override void Use(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 1));
}
[Card("21058", "23021")]
internal sealed class Innovation : SpentResponse
{
    // Heal only allies Heal will accept: Heal re-checks HealTargets, which drops a character whose healing a card effect
    // blocks (Protect the Senator: Robert Kelly cannot be healed by player cards).
    static List<string> Damaged(GameEngine e, GameState s) => s.Zones[Zone.Allies].Where(a => Controls(s, a) && s.Cards[a].Damage > 0 && e.HealTargets(s).Contains(a)).ToList();
    protected override string Label => "Heal 1 damage from an ally you control";
    protected override bool Useful(GameEngine e, GameState s, string id) => Damaged(e, s).Count > 0;
    protected override void Use(GameEngine e, GameState s, string id) =>
        e.Pause(s, id, "Innovation: heal 1 damage from which ally?", Damaged(e, s).Select(a => (a, e.TargetName(s, a), new List<Effect> { new(EffectKind.Chosen, id, a, Detail: "heal") })).ToList());
    protected override void HandleOther(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "heal" && s.Zones[Zone.Allies].Contains(effect.TargetId!)) e.Heal(s, effect.TargetId!, 1); }
}
[Card("21064","26021", "56051")]
internal sealed class Preservation : SpentResponse
{
    protected override string Label => "Heal 1 damage from your hero";
    protected override bool Useful(GameEngine e, GameState s, string id) => s.Player.Health < s.Player.MaxHealth;
    protected override void Use(GameEngine e, GameState s, string id) => e.Heal(s, s.Player.IdentityId, 1);
}
// Quasar (Wendell Vaughn). Response: after Quasar enters play, remove 1 threat from each scheme in play.
[Card("21047")]
internal sealed class Quasar : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && e.SchemeTargets(s, id).Count > 0)
            yield return new(id, AbilityType.Response, Offer: ("Quasar: remove 1 threat from each scheme?", "remove", "Remove threat"), Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        e.Prepend(s, [.. e.SchemeTargets(s, effect.SourceId).Select(t => new Effect(EffectKind.RemoveThreat, effect.SourceId, t, 1))]);
}
// Major Victory (Vance Astro). Interrupt: when Major Victory is defeated, choose a friendly Guardian character → ready it.
[Card("21053")]
internal sealed class MajorVictory : CardScript
{
    static List<string> Guardians(GameEngine e, GameState s, string id) => GameEngine.FriendlyCharacters(s).Where(c => c != id && !s.Cards[c].Ready && e.HasTrait(s, c, "Guardian")).ToList();
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.CharacterDefeat && w.TargetId == id && Guardians(e, s, id).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Pause(s, id, "Major Victory: ready which Guardian character?", Guardians(e, s, id).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { Ready(s, effect.TargetId!); Emit(s, "Interrupt", "Major Victory readies " + e.TargetName(s, effect.TargetId!) + ".", effect.SourceId); }
    public override CardPresentation Presentation => new(OfferDescription: "Major Victory: ready a friendly Guardian character.");
}
// Martinex (T'Naga). Reduce his cost by 1 if your identity has the Guardian trait.
[Card("21065")]
internal sealed class Martinex : CardScript
{
    public override int OwnCostModifier(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Guardian") ? -1 : 0;
}
