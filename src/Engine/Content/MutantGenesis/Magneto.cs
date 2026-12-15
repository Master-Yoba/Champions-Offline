using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// Mutant Genesis scenario #5, Magneto (docs/rules/mutant-genesis-rules.md: Race against Magneto). Magnet counters on the main
// scheme reveal a Magnetic card at 3; Boarding Party, Sabotage Master Mold and Orbital Decay cap the damage Magneto can sustain,
// so he cannot be defeated until the chain ends with Physical Strain attached to him.
internal static class Magnetism
{
    public const string Counter = "magnet", Trait = "Magnetic", Boarding = "32144a", Sabotage = "32144b", Orbital = "32145a", Strain = "32145b", MType = "32146";
    public static bool IsMagnetic(CardDefinition d) => d.Traits.Contains(Trait);
    public static int Counters(GameState s) => s.Cards[s.MainScheme.CardId].Counters.GetValueOrDefault(Counter);
    public static bool IsMagneto(GameEngine e, GameState s, string id) => GameEngine.IsVillain(s, id) && e.Definition(s, id).Name == "Magneto";
    public static string? Magneto(GameEngine e, GameState s) => GameEngine.VillainsInPlay(s).Select(v => v.CardId).FirstOrDefault(v => IsMagneto(e, s, v));
    // Place magnet counters on the main scheme. At 3 or more, its Forced Response follows (Asteroid M, Factory Online, The Rule of
    // Magnus), unless the player placing them was eliminated by the same card (FFG ruling 238).
    public static void Place(GameEngine e, GameState s, int n, string source, bool response = true)
    {
        if (n <= 0) return;
        var scheme = s.MainScheme.CardId;
        var count = s.Cards[scheme].Counters[Counter] = Counters(s) + n;
        Emit(s, "Counter", $"{e.Definition(s, source).Name}: {n} magnet counter{(n == 1 ? "" : "s")} on the main scheme ({count}).", source, scheme, n);
        if (response && count >= 3 && GameEngine.Script(s, scheme) is MagnetScheme && !s.Player.Eliminated) e.Prepend(s, new Effect(EffectKind.Chosen, scheme, Detail: MagnetScheme.Check));
    }
    public static bool InVictory(GameState s, string code) => s.Zones[Zone.VictoryDisplay].Any(c => s.Cards[c].DefinitionId == code);
    // "Each player places the top N cards of their deck facedown under here" (Seized!, Bastion's Machinations).
    public static void PlaceUnder(GameEngine e, GameState s, string scheme, int n)
    {
        GameEngine.EachPlayer(s, scheme, () =>
        {
            var placed = 0;
            for (; placed < n && s.Phase != Phase.GameOver && e.EnsurePlayerDeck(s); placed++)
            {
                var card = s.Zones[Zone.PlayerDeck][0];
                Move(s, card, Zone.Captured); s.Cards[card].AttachedTo = scheme;
            }
            if (s.Phase != Phase.GameOver) e.EnsurePlayerDeck(s);
            Emit(s, "Captive", $"{e.Definition(s, scheme).Name}: {e.DisplayName(s, s.Player.IdentityId)} places {placed} card(s) facedown under it.", scheme, amount: placed);
        });
    }
}
// Magneto (I)–(III). Steady. Toughness. (II, III) When Revealed: deal each player a facedown encounter card. [star] Forced Response:
// after Magneto attacks you, place 1 magnet counter on the main scheme.
[Card("32138", "32139", "32140")]
internal sealed class MagnetoVillain : CardScript
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId != "32138") GameEngine.EachPlayer(s, id, () => e.DealEncounter(s));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Brotherhood.AttackedYou(ev, id) && GameEngine.IsVillain(s, id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Magnetism.Place(e, s, 1, id));
    }
}
// Asteroid M 1A. Setup: set the Orbital Decay side scheme aside (game setup does); reveal the Boarding Party side scheme.
[Card("32141a")]
internal sealed class AsteroidMSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == Magnetism.Boarding) is { } boarding) e.PutSideSchemeIntoPlay(s, boarding);
    }
}
// Asteroid M, Factory Online, The Rule of Magnus (B sides). Forced Response: after you place a magnet counter here, if there are at
// least 3, discard cards from the encounter deck until a Magnetic card is discarded; remove 3 magnet counters, then reveal it (FFG
// rulings 192, July 25, 2025: the counters first; 179: none removed if the deck reset without one).
internal abstract class MagnetScheme : CardScript
{
    public const string Check = "magnet";
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != Check) { base.HandleEffect(e, s, effect); return; }
        var id = effect.SourceId;
        if (s.MainScheme.CardId != id || Magnetism.Counters(s) < 3) return;
        if (e.DiscardUntil(s, Magnetism.IsMagnetic) is not { } found) { Emit(s, "Search", $"{e.Definition(s, id).Name}: no Magnetic card is discarded.", id); return; }
        s.Cards[id].Counters[Magnetism.Counter] = Magnetism.Counters(s) - 3;
        Emit(s, "Counter", $"{e.Definition(s, id).Name}: 3 magnet counters removed; {e.Definition(s, found).Name} is revealed.", id, found);
        e.Prepend(s, new Effect(EffectKind.RevealCard, found));
    }
}
[Card("32141b")] internal sealed class AsteroidM : MagnetScheme;
[Card("32142b")] internal sealed class FactoryOnline : MagnetScheme;
// The Rule of Magnus 3B. If this stage is completed, the players lose (the last stage).
[Card("32143b")] internal sealed class TheRuleOfMagnus : MagnetScheme;
// Factory Online 2A. When Revealed: place 1 magnet counter here. If Sabotage Master Mold is not in the victory display, the first
// player searches the encounter deck and discard pile for an M-Type Sentinel minion and reveals it.
[Card("32142a")]
internal sealed class FactoryOnlineReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        Magnetism.Place(e, s, 1, id);
        if (Magnetism.InVictory(s, Magnetism.Sabotage)) return;
        var found = Sentinels.FindInEncounter(s, Magnetism.MType);
        Emit(s, "Search", found is null ? "Factory Online: no M-Type Sentinel is found." : "Factory Online: an M-Type Sentinel is found and revealed.", id);
        GameEngine.AsFirstPlayer(s, id, () => RedSkull.ZolaLab.Reveal(e, s, found));
    }
}
// The Rule of Magnus 3A. When Revealed: place 2 magnet counters here. If Physical Strain is not attached to Magneto, the first player
// searches the encounter deck and discard pile for a Magnetic attachment and reveals it.
[Card("32143a")]
internal sealed class TheRuleOfMagnusReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        Magnetism.Place(e, s, 2, id);
        if (s.Zones[Zone.Attachments].Any(c => s.Cards[c].DefinitionId == Magnetism.Strain)) return;
        var found = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c => e.Definition(s, c).Type == "attachment" && Magnetism.IsMagnetic(e.Definition(s, c)));
        Emit(s, "Search", found is null ? "The Rule of Magnus: no Magnetic attachment is found." : $"The Rule of Magnus: {e.Definition(s, found).Name} is found and revealed.", id);
        GameEngine.AsFirstPlayer(s, id, () => RedSkull.ZolaLab.Reveal(e, s, found));
    }
}
// Boarding Party, Sabotage Master Mold, Orbital Decay: "Magneto cannot have more than N per player sustained damage." A constant
// on the damage he takes, before interrupts such as Magnetic Bubble (FFG ruling 205): damage past it is not taken.
internal abstract class MagnetoCap : CardScript
{
    protected abstract int PerPlayer { get; }
    public override int? EnemyDamageTakenCap(GameEngine e, GameState s, string source, string target) =>
        s.Zones[Zone.SideSchemes].Contains(source) && Magnetism.IsMagneto(e, s, target) && GameEngine.VillainOf(s, target) is { } v
            ? Math.Max(0, PerPlayer * GameEngine.PlayerCount(s) - (v.MaxHealth - v.Health)) : null;
    // Flip or move this scheme once it is defeated (it is in the encounter discard pile).
    protected abstract void Defeated(GameEngine e, GameState s, string id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Defeated(e, s, id));
    }
    protected static void Reveal(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Resolving);
        e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    }
}
// Boarding Party (6 per player). When Defeated: flip this card and reveal Sabotage Master Mold.
[Card(Magnetism.Boarding)]
internal sealed class BoardingParty : MagnetoCap
{
    protected override int PerPlayer => 6;
    protected override void Defeated(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].Zone != Zone.EncounterDiscard) return;
        s.Cards[id] = s.Cards[id] with { DefinitionId = Magnetism.Sabotage };
        Emit(s, "Flip", "Boarding Party flips: Sabotage Master Mold is revealed.", id);
        Reveal(e, s, id);
    }
}
// Sabotage Master Mold (12 per player). When Defeated: reveal the set-aside Orbital Decay side scheme; add this card to the victory
// display.
[Card(Magnetism.Sabotage)]
internal sealed class SabotageMasterMold : MagnetoCap
{
    protected override int PerPlayer => 12;
    protected override void Defeated(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].Zone == Zone.EncounterDiscard) { Move(s, id, Zone.VictoryDisplay); Emit(s, "Victory", "Sabotage Master Mold goes to the victory display.", id); }
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == Magnetism.Orbital) is { } orbital) Reveal(e, s, orbital);
    }
}
// Orbital Decay (18 per player). When Defeated: flip this card and reveal Physical Strain (attached to Magneto).
[Card(Magnetism.Orbital)]
internal sealed class OrbitalDecay : MagnetoCap
{
    protected override int PerPlayer => 18;
    protected override void Defeated(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].Zone != Zone.EncounterDiscard || Magnetism.Magneto(e, s) is not { } magneto) return;
        s.Cards[id] = s.Cards[id] with { DefinitionId = Magnetism.Strain };
        Emit(s, "Flip", "Orbital Decay flips: Physical Strain is attached to Magneto.", id);
        e.AttachEncounterCard(s, id, magneto);
    }
}
// Physical Strain (Orbital Decay's back). Attach to Magneto. Permanent. Magneto loses steady.
[Card(Magnetism.Strain)]
internal sealed class PhysicalStrain : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Magnetism.Magneto(e, s) is { } m ? [m] : [];
    public override bool RemovesKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Steady && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target;
}
// M-Type Sentinel. Guard. When Defeated: give Magneto a tough status card. [star] Boost: give Magneto a tough status card and a
// boost card (for this activation: FFG ruling 213).
[Card(Magnetism.MType)]
internal sealed class MTypeSentinel : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (Magnetism.Magneto(e, s) is { } m && e.GiveTough(s, m)) Emit(s, "Status", "M-Type Sentinel: Magneto is tough.", id, m);
            });
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (Magnetism.Magneto(e, s) is not { } m) return;
        e.GiveTough(s, m);
        if (a.EnemyId == m) e.GiveBoostCard(s, a);
        else if (e.TakeEncounter(s, Zone.Boost) is { } boost) s.Cards[boost].AttachedTo = m;
        Emit(s, "Boost", "M-Type Sentinel: Magneto is tough and gets another boost card.", id);
    }
}
// Magneto's Helmet (+1 SCH) and Magneto's Armor (+1 ATK). Attach to Magneto. Magneto cannot be confused (stunned). Hero Response:
// after your hero makes a basic attack against Magneto, spend [energy][mental][physical] → discard this card. A status card he had
// before it attached stays (FFG ruling, Steady and Magneto's Helmet); only the ones given after it are refused.
internal abstract class MagnetoArmor : CardScript
{
    protected abstract bool Stun { get; }
    const string Seen = "internal:status-seen";
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Magnetism.Magneto(e, s) is { } m ? [m] : [];
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].AttachedTo is not { } m || GameEngine.VillainOf(s, m) is not { } v) return;
        s.Cards[id].Counters[Seen] = Stun ? v.Status.StunnedTimes : v.Status.ConfusedTimes;
        if (s.Activation is { } a && a.EnemyId == m) a.Amount += a.Attack ? e.Definition(s, id).Attack : e.Definition(s, id).Scheme;
    }
    public override void SweepStatuses(GameEngine e, GameState s, string id)
    {
        if (!s.Zones[Zone.Attachments].Contains(id) || s.Cards[id].AttachedTo is not { } m || GameEngine.VillainOf(s, m) is not { } v) return;
        var status = v.Status; var times = Stun ? status.StunnedTimes : status.ConfusedTimes; var seen = s.Cards[id].Counters.GetValueOrDefault(Seen);
        if (times <= seen) return;
        var held = Stun ? status.HeldStun : status.HeldConfuse;
        if (Stun) { status.Stunned = Math.Max(0, status.Stunned - (times - seen)); status.HeldStun = held; }
        else { status.Confused = Math.Max(0, status.Confused - (times - seen)); status.HeldConfuse = held; }
        s.Cards[id].Counters[Seen] = Stun ? status.StunnedTimes : status.ConfusedTimes;
        Emit(s, "Status", $"{e.Definition(s, id).Name}: Magneto cannot be {(Stun ? "stunned" : "confused")}.", id, m);
    }
    public override int WindowAbilityCost => 3;
    public override string? WindowAbilityRequiredSymbol => "Energy,Mental,Physical";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo is { } m && w.TargetId == m
        && e.CanPaySymbols(s, ["Energy", "Mental", "Physical"]);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Zones[Zone.Attachments].Contains(id)) { e.Discard(s, id); Emit(s, "Response", $"{e.Definition(s, id).Name} is discarded.", id); }
        return false;
    }
}
[Card("32147")] internal sealed class MagnetosHelmet : MagnetoArmor { protected override bool Stun => false; }
[Card("32148")] internal sealed class MagnetosArmor : MagnetoArmor { protected override bool Stun => true; }
// Magnetic Bubble. Attach to Magneto. Magneto gains retaliate 1. Forced Interrupt: when Magneto would take any amount of damage,
// place it here instead; then, with 8 or more damage here, discard this card. After tough and after the sustained-damage caps
// (FFG ruling 205).
[Card("32149")]
internal sealed class MagneticBubble : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Magnetism.Magneto(e, s) is { } m ? [m] : [];
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.DamageWouldBeDealt && ev.Amount > 0 && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == ev.TargetId)
            yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
            {
                s.Cards[id].Damage += ev.Amount;
                Emit(s, "Armor", $"Magnetic Bubble absorbed {ev.Amount} damage ({s.Cards[id].Damage} of 8).", id);
                if (s.Cards[id].Damage >= 8) e.Discard(s, id);
                e.Notify(s, "ForcedInterrupt", "Magnetic Bubble absorbed damage.", id);
            });
    }
}
// Wrapped in Metal. Attach to your identity; max 1 per identity. Attached identity cannot thwart, attack, defend, or recover.
// Action: exhaust your identity and spend a [physical] resource → discard this card (only that identity's player: FFG ruling 319).
[Card("32150")]
internal sealed class WrappedInMetal : CardScript
{
    static bool On(GameState s, string id) => s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId;
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Attachments].Any(a => a != id && s.Cards[a].DefinitionId == "32150" && s.Cards[a].AttachedTo == s.Player.IdentityId) ? [] : [s.Player.IdentityId];
    public override bool PreventsIdentityAttacking(GameState s, string id) => On(s, id);
    public override bool PreventsIdentityDefending(GameState s, string id) => On(s, id);
    public override bool PreventsIdentityThwarting(GameState s, string id) => On(s, id);
    public override bool PreventsIdentityRecovering(GameState s, string id) => On(s, id);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => On(s, id) && s.Cards[s.Player.IdentityId].Ready && e.CanPaySymbol(s, "Physical", id);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => On(s, id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, s.Player.IdentityId); e.Discard(s, id);
        Emit(s, "Action", "Wrapped in Metal is discarded.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust your identity and spend [physical]: discard Wrapped in Metal";
}
// Master of Magnetism. When Revealed: take the topmost Magnetic card in the encounter discard pile and give it to Magneto as a
// facedown boost card. Magneto activates against you.
[Card("32151")]
internal sealed class MasterOfMagnetism : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Magnetism.Magneto(e, s) is not { } m) return;
        if (s.Zones[Zone.EncounterDiscard].LastOrDefault(c => Magnetism.IsMagnetic(e.Definition(s, c))) is { } card)
        {
            Move(s, card, Zone.Boost); s.Cards[card].AttachedTo = m;
            Emit(s, "Boost", "Master of Magnetism: Magneto gets a facedown boost card from the discard pile.", id);
        }
        e.Prepend(s, new Effect(EffectKind.Activate, m, id, Detail: "normal"));
    }
}
// Electric Shock. When Revealed (Alter-Ego): you are confused; place 1 threat on the main scheme for each magnet counter on it.
// When Revealed (Hero): you are stunned; take 1 damage for each magnet counter on the main scheme.
[Card("32152")]
internal sealed class ElectricShock : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var n = Magnetism.Counters(s);
        if (s.Player.Form == Form.Hero)
        {
            s.Player.Status.Stunned = 1; Emit(s, "WhenRevealed", $"Electric Shock: you are stunned and take {n} damage.", id);
            if (n > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, n));
            return;
        }
        s.Player.Status.Confused = 1; Emit(s, "WhenRevealed", $"Electric Shock: you are confused; {n} threat on the main scheme.", id);
        if (n > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, n));
    }
}
// Electromagnetic Blast. When Revealed: exhaust each upgrade and support you control; place 1 magnet counter on the main scheme.
// [star] Boost: exhaust your identity.
[Card("32153")]
internal sealed class ElectromagneticBlast : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        foreach (var c in s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(c => Controls(s, c) && s.Cards[c].Ready).ToList()) Exhaust(s, c);
        Emit(s, "WhenRevealed", "Electromagnetic Blast: your upgrades and supports are exhausted.", id);
        Magnetism.Place(e, s, 1, id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[s.Player.IdentityId].Ready) { Exhaust(s, s.Player.IdentityId); Emit(s, "Boost", "Electromagnetic Blast exhausts your identity.", id); }
    }
}
// Metal Shards. When Revealed: deal 1 damage to each character you control; place 1 magnet counter on the main scheme. [star]
// Boost: if this is an attack that defeats an ally, place 1 magnet counter on the main scheme.
[Card("32154")]
internal sealed class MetalShards : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var characters = s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).ToList();
        e.Prepend(s, [.. characters.Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1)), new Effect(EffectKind.Chosen, id, Detail: "magnet")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "magnet") { Magnetism.Place(e, s, 1, effect.SourceId); return; }
        base.HandleEffect(e, s, effect);
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost && a.Attack && a.Damaged.Any(c => s.Cards.TryGetValue(c, out var card) && e.Definition(s, c).Type == "ally" && card.Zone is not Zone.Allies)) Magnetism.Place(e, s, 1, id);
    }
}
// Magnetic Missile. Surge. When Revealed: defeat a SENTINEL minion in play. Then, take 5 damage; you may discard X cards from your
// hand to prevent X of that damage. "Then": no damage when no Sentinel minion was defeated (as Asteroid M's "then": FFG ruling 179).
[Card("32155")]
internal sealed class MagneticMissile : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var sentinels = s.Zones[Zone.Minions].Where(m => Sentinels.IsMinion(s, m)).ToList();
        if (sentinels.Count == 0) { Emit(s, "WhenRevealed", "Magnetic Missile: no Sentinel minion is in play.", id); return; }
        if (sentinels.Count == 1) { Defeat(e, s, id, sentinels[0]); return; }
        e.Pause(s, id, "Magnetic Missile: defeat a Sentinel minion.", sentinels.Select(m => (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, id, m, Detail: "defeat") })).ToList());
    }
    static void Defeat(GameEngine e, GameState s, string id, string minion)
    {
        e.DefeatByAbility(s, minion, id);
        var hand = s.Zones[Zone.Hand].ToList();
        if (hand.Count == 0) { e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 5)); return; }
        e.PauseMulti(s, id, "Magnetic Missile: discard any number of cards (up to 5) to prevent that much of the 5 damage.",
            hand.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList(), 0, 5);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "defeat") { if (effect.TargetId is { } m && s.Zones[Zone.Minions].Contains(m)) Defeat(e, s, id, m); return; }
        // The multi-select's closing effect: Amount is the number of cards discarded.
        if (effect.Detail is null && effect.TargetId is null)
        {
            var damage = Math.Max(0, 5 - effect.Amount);
            Emit(s, "WhenRevealed", $"Magnetic Missile: {effect.Amount} card(s) discarded, {damage} damage.", id);
            if (damage > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, damage));
            return;
        }
        base.HandleEffect(e, s, effect);
    }
}
// Magnetic Mayhem. When Defeated: the player who defeated it discards the top 4 cards of the encounter deck and places 1 magnet
// counter on the main scheme for each Magnetic card discarded this way.
[Card("32156")]
internal sealed class MagneticMayhem : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                var magnetic = e.DiscardEncounterCards(s, 4).Count(c => Magnetism.IsMagnetic(e.Definition(s, c)));
                Emit(s, "WhenDefeated", $"Magnetic Mayhem: {magnetic} Magnetic card(s) discarded.", id, amount: magnetic);
                Magnetism.Place(e, s, magnetic, id);
            });
    }
}
// Magnetically Sealed. When Revealed: place 2 additional threat here for each ally in play. [star] Boost: exhaust each ally you
// control.
[Card("32157")]
internal sealed class MagneticallySealed : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var allies = s.Players.Select((_, p) => s.ZonesOf(p)[Zone.Allies].Count).Sum();
        s.Cards[id].Counters["threat"] = s.Cards[id].Counters.GetValueOrDefault("threat") + 2 * allies;
        Emit(s, "WhenRevealed", $"Magnetically Sealed: {2 * allies} additional threat ({allies} ally(s) in play).", id, amount: 2 * allies);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        foreach (var ally in s.Zones[Zone.Allies].Where(c => Controls(s, c) && s.Cards[c].Ready).ToList()) Exhaust(s, ally);
        Emit(s, "Boost", "Magnetically Sealed exhausts each ally you control.", id);
    }
}
// Seized! When Revealed: each player places the top 6 cards of their deck facedown under here. When Defeated: Magneto activates
// against the player who defeated it (FFG ruling 296: before effects after the defeat); the cards under here are discarded.
[Card("32158")]
internal sealed class Seized : CardScript
{
    public override bool DiscardCapturedOnLeave => true;
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => Magnetism.PlaceUnder(e, s, id, 6);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id && Magnetism.Magneto(e, s) is { } m)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Activate, m, id, Detail: "normal")]);
    }
}

// The Acolytes modular set (Magneto's recommended set). Teamwork (ACOLYTE) is the engine's keyword.
internal abstract class Acolyte : CardScript
{
    public const string Trait = "Acolyte";
    // The "When Defeated" ability, also resolved by Zeal for the Cause while the minion is engaged with you.
    public abstract void WhenDefeated(GameEngine e, GameState s, string id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => WhenDefeated(e, s, id));
    }
}
// Fabian Cortez. Teamwork (ACOLYTE). Villainous. When Defeated: the player who defeated him discards cards from the encounter deck
// until an ACOLYTE minion is discarded and puts it into play engaged with them (its teamwork after he is discarded: FFG rulings 303,
// June 17, 2025).
[Card("32159")]
internal sealed class FabianCortez : Acolyte
{
    public override void WhenDefeated(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Type == "minion" && d.Traits.Contains(Trait)) is { } minion) e.PutMinionIntoPlay(s, minion);
        else Emit(s, "Search", "Fabian Cortez: no Acolyte minion is discarded.", id);
    }
}
// Amelia Voght. Stalwart. Teamwork (ACOLYTE). When Defeated: the player who defeated her is confused; if already confused, place 2
// threat on the main scheme.
[Card("32160")]
internal sealed class AmeliaVoght : Acolyte
{
    public override void WhenDefeated(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Confused > 0) { Emit(s, "WhenDefeated", "Amelia Voght: you are already confused; 2 threat on the main scheme.", id); e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2)); return; }
        s.Player.Status.Confused = 1; Emit(s, "WhenDefeated", "Amelia Voght: you are confused.", id);
    }
}
// Senyaka. Teamwork (ACOLYTE). [star] Senyaka's attacks gain piercing. When Defeated: the player who defeated him is stunned; if
// already stunned, they take 3 damage.
[Card("32161")]
internal sealed class Senyaka : Acolyte
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Piercing && source == target && s.Zones[Zone.Minions].Contains(source) ? 1 : 0;
    public override void WhenDefeated(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Stunned > 0) { Emit(s, "WhenDefeated", "Senyaka: you are already stunned; 3 damage.", id); e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 3)); return; }
        s.Player.Status.Stunned = 1; Emit(s, "WhenDefeated", "Senyaka: you are stunned.", id);
    }
}
// Delgado. Retaliate 1. Teamwork (ACOLYTE). When Defeated: discard each stunned and confused card from the villain and give it a
// facedown boost card.
[Card("32162")]
internal sealed class Delgado : Acolyte
{
    public override void WhenDefeated(GameEngine e, GameState s, string id)
    {
        var villain = s.Villain; villain.Status.Stunned = 0; villain.Status.Confused = 0; villain.Status.HeldStun = 0; villain.Status.HeldConfuse = 0;
        if (e.TakeEncounter(s, Zone.Boost) is { } boost) s.Cards[boost].AttachedTo = villain.CardId;
        Emit(s, "WhenDefeated", "Delgado: the villain's stunned and confused cards are discarded; it gets a facedown boost card.", id);
    }
}
// Unuscione. Teamwork (ACOLYTE). Toughness. When Defeated: give the villain a tough status card; if it already has one, heal 4
// damage from it.
[Card("32163")]
internal sealed class Unuscione : Acolyte
{
    public override void WhenDefeated(GameEngine e, GameState s, string id)
    {
        var villain = s.Villain.CardId;
        if (e.EnemyStatus(s, villain).Tough > 0) { if (e.HealTargets(s).Contains(villain)) e.Heal(s, villain, 4); Emit(s, "WhenDefeated", "Unuscione: the villain is already tough; it heals 4.", id); return; }
        e.GiveTough(s, villain); Emit(s, "WhenDefeated", "Unuscione: the villain is tough.", id);
    }
}
// Zeal for the Cause. When Revealed: resolve the "When Defeated" ability of each ACOLYTE minion engaged with you. If you are not
// engaged with one, discard cards from the encounter deck until a minion is discarded, then reveal it.
[Card("32164")]
internal sealed class ZealForTheCause : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var acolytes = s.Zones[Zone.Minions].Where(m => GameEngine.EngagedWithYou(s, m) && e.HasTrait(s, m, Acolyte.Trait) && GameEngine.Script(s, m) is Acolyte).ToList();
        if (acolytes.Count == 0)
        {
            if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.Prepend(s, new Effect(EffectKind.RevealCard, minion));
            else Emit(s, "Search", "Zeal for the Cause: no minion is discarded.", id);
            return;
        }
        Emit(s, "WhenRevealed", $"Zeal for the Cause: the When Defeated abilities of {acolytes.Count} Acolyte(s) resolve.", id);
        foreach (var m in acolytes) ((Acolyte)GameEngine.Script(s, m)).WhenDefeated(e, s, m);
    }
}
// The Acolytes (side scheme). Each ACOLYTE minion gains guard. [star] Boost: shuffle each ACOLYTE minion from the encounter discard
// pile into the encounter deck.
[Card("32165")]
internal sealed class TheAcolytes : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Guard && s.Zones[Zone.SideSchemes].Contains(source) && s.Zones[Zone.Minions].Contains(target) && e.HasTrait(s, target, Acolyte.Trait) ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var acolytes = s.Zones[Zone.EncounterDiscard].Where(c => e.Definition(s, c).Type == "minion" && e.Definition(s, c).Traits.Contains(Acolyte.Trait)).ToList();
        foreach (var c in acolytes) Move(s, c, Zone.EncounterDeck);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        Emit(s, "Boost", $"The Acolytes: {acolytes.Count} Acolyte minion(s) shuffled into the encounter deck.", id);
    }
}

// The Future Past modular set (the campaign deck in C14.8; a normal modular set elsewhere).
// Nimrod. Stalwart. Victory 1. Nimrod cannot take more than 3 damage each phase (dealt damage beyond it is still dealt: FFG
// ruling 218).
[Card("32166")]
internal sealed class Nimrod : CardScript
{
    static string Phase(GameState s) => $"internal:taken:{s.Round}:{(s.Phase is MarvelChampions.Local.Engine.Phase.Villain or MarvelChampions.Local.Engine.Phase.VillainBoundary ? "villain" : "player")}";
    public override int? EnemyDamageTakenCap(GameEngine e, GameState s, string source, string target) =>
        source == target && s.Zones[Zone.Minions].Contains(target) ? Math.Max(0, 3 - s.Cards[target].Counters.GetValueOrDefault(Phase(s))) : null;
    public override void TookDamage(GameEngine e, GameState s, string id, int amount)
    {
        var key = Phase(s);
        foreach (var old in s.Cards[id].Counters.Keys.Where(k => k.StartsWith("internal:taken:") && k != key).ToList()) s.Cards[id].Counters.Remove(old);
        s.Cards[id].Counters[key] = s.Cards[id].Counters.GetValueOrDefault(key) + amount;
    }
}
// Bastion. Toughness. Villainous. Victory 1. [star] Boost: deal this card to yourself as a facedown encounter card.
[Card("32167")]
internal sealed class Bastion : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        Move(s, id, Zone.DealtEncounter); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id };
        Emit(s, "Deal", $"Bastion is dealt to {e.DisplayName(s, s.Player.IdentityId)} as a facedown encounter card.", id);
    }
}
// Nimrod's Portal. Victory 1. When Defeated: in player order, each player discards the top 2 cards of the encounter deck and takes
// indirect damage equal to the boost icons discarded this way.
[Card("32168")]
internal sealed class NimrodsPortal : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "portal")])]));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "portal") { e.CountBoostIconsThen(s, id, e.DiscardEncounterCards(s, 2), "burn"); return; }
        if (effect.Detail != "burn") { base.HandleEffect(e, s, effect); return; }
        var icons = e.CountedIcons(s, effect.Cards);
        Emit(s, "WhenDefeated", $"Nimrod's Portal: {icons} boost icon(s), {icons} indirect damage.", id, amount: icons);
        if (icons > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: icons));
    }
}
// Bastion's Machinations. Victory 1. When Revealed: each player places the top 9 cards of their deck facedown under here (discarded
// to their owners when it leaves play).
[Card("32169")]
internal sealed class BastionsMachinations : CardScript
{
    public override bool DiscardCapturedOnLeave => true;
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => Magnetism.PlaceUnder(e, s, id, 9);
}
// Nano-Sentinel Tech. Victory 1. Attached minion gets +4 hit points and gains the SENTINEL trait. When Revealed: search the
// encounter deck, discard pile and set-aside area for your nemesis minion, put it into play engaged with you, and attach this card
// to it. Its host defeated, it goes to the victory display (FFG ruling 222).
[Card(Sentinels.NanoSentinelTech)]
internal sealed class NanoSentinelTech : CardScript
{
    public override bool RevealsOwnHost => true;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 4 : 0;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var nemesis = e.Identity(s).NemesisSet;
        var minion = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c => e.Definition(s, c).Type == "minion" && e.Definition(s, c).SetCode == nemesis);
        if (minion is null) { Emit(s, "Search", "Nano-Sentinel Tech: your nemesis minion is not found.", id); e.Discard(s, id); return; }
        e.PutMinionIntoPlay(s, minion);
        if (s.Zones[Zone.Minions].Contains(minion)) e.AttachEncounterCard(s, id, minion); else e.Discard(s, id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && s.Zones[Zone.Attachments].Contains(id) && ev.TargetId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
            {
                if (!s.Zones[Zone.Attachments].Contains(id)) return;
                Move(s, id, Zone.VictoryDisplay); s.Cards[id].AttachedTo = null;
                Emit(s, "Victory", "Nano-Sentinel Tech goes to the victory display with its minion.", id);
            });
    }
}
