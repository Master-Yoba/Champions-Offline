using MarvelChampions.Local.Engine.Content.CoreSet;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AdamWarlock;

// Adam Warlock (The Mad Titan's Shadow, C10.7). Avatar of Life: his deck holds an equal number of cards from all four aspects
// and at most one copy of any card that is not his (DeckRules.FourAspects, aspectCount 4); he is offered with his printed
// precon only. Battle Mage discards a card by its aspect; Warlock's Cape and Mystic Senses answer it (EventKind.AbilityResolved).
internal static class Warlock
{
    // The different aspects among these cards (Karmic Blast, Cosmic Awareness, Regeneration Cycle).
    public static int DifferentAspects(GameEngine e, GameState s, IEnumerable<string> cards) => cards.Select(c => e.Definition(s, c).Aspect).Where(DeckRules.Aspects.Contains).Distinct().Count();
    public static void Resolved(GameEngine e, GameState s, string identity) =>
        e.QueueTriggers(s, e.CollectTriggers(s, new GameEvent(EventKind.AbilityResolved, identity)), prepend: true);
    // "Discard up to 4 cards" as a cost: at least 1 (RR Costs). The deck is never empty here; an emptied deck resets.
    public static IEnumerable<int> DiscardCounts(GameState s) => Enumerable.Range(1, Math.Max(1, Math.Min(4, s.Zones[Zone.PlayerDeck].Count)));
    public static bool IsYourBattleMage(GameState s, GameEvent ev) => ev.Kind == EventKind.AbilityResolved && ev.SourceId == s.Player.IdentityId && s.Cards[ev.SourceId].DefinitionId == "21031a";
}
// Adam Warlock. Battle Mage — Action: discard 1 card from your hand (limit once per phase). If that card is Aggression: deal
// 2 damage to an enemy; Justice: remove 2 threat from a scheme; Protection: heal 1 damage from an ally; Leadership: give a
// hero +1 THW, +1 ATK and +1 DEF this round.
[Card("21031a")]
internal sealed class AdamWarlockHero : CardScript
{
    static string Limit(GameState s, string id) => "battle-mage:" + id + ":" + (s.Phase is Phase.Villain or Phase.VillainBoundary ? "villain" : "player");
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Hand].Any(c => e.Discardable(s, c)) && s.RoundUses.GetValueOrDefault(Limit(s, id)) == 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit(s, id));
        e.Pause(s, id, "Battle Mage: discard a card from your hand.", s.Zones[Zone.Hand].Where(c => e.Discardable(s, c)).Select(c => (c, e.Definition(s, c).Name + " (" + e.Definition(s, c).Aspect + ")", new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "discard":
                var card = effect.TargetId!; if (!s.Zones[Zone.Hand].Contains(card)) return;
                Move(s, card, Zone.PlayerDiscard); var aspect = e.Definition(s, card).Aspect;
                Emit(s, "Ability", "Battle Mage discards " + e.Definition(s, card).Name + ".", id);
                var follow = new List<Effect>();
                switch (aspect)
                {
                    case "aggression" when e.EnemyTargets(s).Count > 0: follow.Add(new(EffectKind.Target, id, Amount: 2, Detail: "damage")); break;
                    case "justice" when e.SchemeTargets(s, id).Count > 0: follow.Add(new(EffectKind.Target, id, Amount: 2, Detail: "scheme")); break;
                    case "protection": follow.Add(new(EffectKind.Chosen, id, Detail: "heal-ally")); break;
                    case "leadership": follow.Add(new(EffectKind.Chosen, id, Detail: "inspire")); break;
                }
                e.Prepend(s, [.. follow, new Effect(EffectKind.Chosen, id, Detail: "resolved")]);
                return;
            case "heal-ally":
                // Offer only allies Heal will accept: Heal re-checks HealTargets, which drops a character whose healing a
                // card effect blocks (Protect the Senator: Robert Kelly cannot be healed by player cards). Offering a
                // blocked ally would let the player pick a choice the engine then rejects.
                var healable = e.HealTargets(s);
                var allies = GameEngine.FriendlyCharacters(s).Where(c => s.Cards[c].Zone == Zone.Allies && s.Cards[c].Damage > 0 && healable.Contains(c)).ToList();
                if (allies.Count > 0) e.Pause(s, id, "Battle Mage: heal 1 damage from which ally?", allies.Select(a => (a, e.TargetName(s, a), new List<Effect> { new(EffectKind.Chosen, id, a, Detail: "heal") })).ToList());
                return;
            case "heal": e.Heal(s, effect.TargetId!, 1); return;
            case "inspire":
                var heroes = s.Players.Where(p => !p.Eliminated && p.Form == Form.Hero).Select(p => p.IdentityId).ToList();
                if (heroes.Count == 1) Inspire(e, s, id, heroes[0]);
                else if (heroes.Count > 1) e.Pause(s, id, "Battle Mage: which hero gets +1 THW, +1 ATK and +1 DEF this round?", heroes.Select(h => (h, e.TargetName(s, h), new List<Effect> { new(EffectKind.Chosen, id, h, Detail: "inspired") })).ToList());
                return;
            case "inspired": Inspire(e, s, id, effect.TargetId!); return;
            case "resolved": Warlock.Resolved(e, s, id); return;
        }
    }
    static void Inspire(GameEngine e, GameState s, string id, string hero)
    {
        foreach (var stat in new[] { Stat.Thwart, Stat.Attack, Stat.Defense }) s.LastingEffects.Add(new(LastingKind.StatModifier, id, 1, Expiry.EndOfRound, hero, stat));
        Emit(s, "Ability", "Battle Mage: " + e.TargetName(s, hero) + " gets +1 THW, +1 ATK and +1 DEF this round.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Battle Mage: discard a card, by its aspect";
}
// Adam Warlock (alter-ego). Action: discard a card from your hand → remove a status card from Adam Warlock.
[Card("21031b")]
internal sealed class AdamWarlockAlterEgo : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Hand].Any(c => e.Discardable(s, c)) && (s.Player.Status.Stunned > 0 || s.Player.Status.Confused > 0 || s.Player.Status.Tough > 0);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Discard a card from your hand to remove a status card.", s.Zones[Zone.Hand].Where(c => e.Discardable(s, c)).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard") })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "discard")
        {
            if (!s.Zones[Zone.Hand].Contains(effect.TargetId!)) return;
            Move(s, effect.TargetId!, Zone.PlayerDiscard);
            var statuses = new[] { ("stunned", s.Player.Status.Stunned), ("confused", s.Player.Status.Confused), ("tough", s.Player.Status.Tough) }.Where(x => x.Item2 > 0).Select(x => x.Item1).ToList();
            if (statuses.Count == 1) Remove(s, id, statuses[0]);
            else e.Pause(s, id, "Remove which status card?", statuses.Select(x => (x, x, new List<Effect> { new(EffectKind.Chosen, id, Detail: "status:" + x) })).ToList());
            return;
        }
        if (effect.Detail?.StartsWith("status:") == true) Remove(s, id, effect.Detail[7..]);
    }
    static void Remove(GameState s, string id, string status)
    {
        if (status == "stunned") s.Player.Status.Stunned = 0; else if (status == "confused") s.Player.Status.Confused = 0; else s.Player.Status.Tough = 0;
        Emit(s, "Status", "Adam Warlock removes his " + status + " status card.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard a card → remove a status card";
}
// Pip the Troll. Toughness. While in your hand: Interrupt: when a player is attacked, spend [energy][mental] → put Pip into
// play under that player's control.
[Card("21032")]
internal sealed class PipTheTroll : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override string? WindowAbilityRequiredSymbol => "Energy,Mental";
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Zones[Zone.Hand].Contains(id) && s.Activation is { Attack: true, AtAlly: false } && e.CanPaySymbols(s, ["Energy", "Mental"]);
}
// Soul World. Response: after your deck runs out of cards, place 1 soul counter here. Alter-Ego Action: exhaust Soul World and
// remove 1 soul counter from it → heal all damage from your identity.
[Card("21033")]
internal sealed class SoulWorld : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerDeckReset && ev.SourceId == s.Player.IdentityId && s.Zones[Zone.Supports].Contains(id) && Controls(s, id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { s.Cards[id].Counters["soul"] = s.Cards[id].Counters.GetValueOrDefault("soul") + 1; Emit(s, "Counter", "Soul World gains a soul counter.", id); });
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("soul") > 0 && s.Player.Health < s.Player.MaxHealth;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        s.Cards[id].Counters["soul"]--; e.Heal(s, s.Player.IdentityId, s.Player.MaxHealth - s.Player.Health);
        Emit(s, "Ability", "Soul World heals all damage from Adam Warlock.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Remove a soul counter → heal all damage";
}
// Karmic Staff. Resource: exhaust Karmic Staff → generate a [wild] resource.
[Card("21034")]
internal sealed class KarmicStaff : CardScript
{
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
}
// Warlock's Cape. Hero Response: after you resolve Battle Mage, exhaust Warlock's Cape → ready Adam Warlock.
[Card("21035")]
internal sealed class WarlocksCape : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Warlock.IsYourBattleMage(s, ev) && s.Zones[Zone.Upgrades].Contains(id) && s.Cards[id].Ready && !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId))
            yield return new(id, AbilityType.Response, Offer: ("Warlock's Cape: exhaust it to ready Adam Warlock?", "ready", "Ready Adam Warlock"), Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Cards[effect.SourceId].Ready) return;
        Exhaust(s, effect.SourceId); Ready(s, s.Player.IdentityId); Emit(s, "Response", "Warlock's Cape readies Adam Warlock.", effect.SourceId);
    }
}
// Cosmic Ward. Forced Interrupt: when you reveal a treachery card, cancel its "When Revealed" effects and discard it. Then,
// discard Cosmic Ward.
[Card("21036")]
internal sealed class CosmicWard : CardScript
{
    public override void OnEncounterRevealed(GameEngine e, GameState s, string id, string card)
    {
        if (!s.Zones[Zone.Upgrades].Contains(id) || !Controls(s, id) || e.Definition(s, card).Type != "treachery" || s.Cards[card].Counters.ContainsKey("internal:effects-cancelled")) return;
        s.Cards[card].Counters["internal:effects-cancelled"] = 1;
        Emit(s, "Cancel", "Cosmic Ward cancels " + e.Definition(s, card).Name + "'s When Revealed effects.", id, card);
        e.Discard(s, id);
    }
}
// Mystic Senses. Hero Response: after you resolve Battle Mage, draw 1 card.
[Card("21037")]
internal sealed class MysticSenses : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Warlock.IsYourBattleMage(s, ev) && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id))
            yield return new(id, AbilityType.Response, Offer: ("Mystic Senses: draw 1 card?", "draw", "Draw 1 card"), Effects: [new(EffectKind.Draw, id, Amount: 1)]);
    }
}
// Karmic Blast. Hero Action (attack): deal 4 damage to an enemy and discard up to 4 cards from the top of your deck → 1 more
// damage for each different aspect discarded. The damage and the discard are the cost: at least 1 card, chosen first and
// discarded together; stunned, the 4 damage is still dealt (not an attack) and only the more damage is replaced (FFG rulings).
[Card("21038")]
internal sealed class KarmicBlast : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is null) return;
        e.Pause(s, id, "Karmic Blast: discard how many cards from the top of your deck?", Warlock.DiscardCounts(s).Select(n => (n.ToString(), n.ToString(), new List<Effect> { new(EffectKind.Chosen, id, target, n) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        // Check the status at initiation. A deck reset while paying the cost
        // can give the hero a new stun, which belongs to the next attack.
        var stunned = s.Player.Status.Stunned > 0;
        if (stunned) s.Player.Status.Stunned--;
        var bonus = Warlock.DifferentAspects(e, s, e.DiscardTopOfDeck(s, effect.Amount));
        if (!e.EnemyTargets(s, true).Contains(effect.TargetId!)) return;
        if (stunned)
        {
            Emit(s, "Status", "Stunned replaced the attack; the cost's 4 damage is still dealt.", effect.SourceId);
            e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, effect.TargetId, 4));
        }
        else e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, effect.TargetId, 4 + bonus, Detail: "attack"));
    }
}
// Cosmic Awareness. Hero Action (thwart): remove 3 threat from a scheme and discard up to 4 cards from the top of your deck →
// 1 more threat for each different aspect discarded. The cost needs a scheme with at least 3 threat; confused, the 3 threat
// is still removed (not a thwart) and only the more threat is replaced (FFG rulings 114, 311).
[Card("21039")]
internal sealed class CosmicAwareness : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.SchemeTargets(s, id).Where(x => (GameEngine.MainSchemeOf(s, x) is { } main ? main.Threat : s.Cards[x].Counters.GetValueOrDefault("threat")) >= 3).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is null) return;
        e.Pause(s, id, "Cosmic Awareness: discard how many cards from the top of your deck?", Warlock.DiscardCounts(s).Select(n => (n.ToString(), n.ToString(), new List<Effect> { new(EffectKind.Chosen, id, target, n) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var bonus = Warlock.DifferentAspects(e, s, e.DiscardTopOfDeck(s, effect.Amount));
        if (!e.SchemeTargets(s, effect.SourceId).Contains(effect.TargetId!)) return;
        if (s.Player.Status.Confused > 0)
        {
            s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart; the cost's 3 threat is still removed.", effect.SourceId);
            e.Prepend(s, new Effect(EffectKind.RemoveThreat, effect.SourceId, effect.TargetId, 3));
        }
        else e.Prepend(s, new Effect(EffectKind.RemoveThreat, effect.SourceId, effect.TargetId, 3 + bonus));
    }
}
// Quantum Magic. Action: choose a card in your discard pile → add it to your hand.
[Card("21040")]
internal sealed class QuantumMagic : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Zones[Zone.PlayerDiscard].Any(c => c != id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var choices = s.Zones[Zone.PlayerDiscard].Where(c => c != id).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Quantum Magic: add a card from your discard pile to your hand.", choices.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!)) return;
        Move(s, effect.TargetId!, Zone.Hand); Emit(s, "Search", "Quantum Magic returns " + e.Definition(s, effect.TargetId!).Name + " to your hand.", effect.SourceId);
    }
}
// Regeneration Cycle (obligation). Give to the Adam Warlock player. You may flip to alter-ego. Choose: exhaust your alter-ego
// → remove this card from the game; or discard the top 5 cards of your deck and place 1 threat on the main scheme for each
// different aspect discarded, then discard this obligation.
[Card("21066")]
internal sealed class RegenerationCycle : ObligationCard
{
    protected override string ConsequenceLabel => "Discard the top 5 cards of your deck: 1 threat per different aspect";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        var aspects = Warlock.DifferentAspects(e, s, e.DiscardTopOfDeck(s, 5));
        if (aspects > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, aspects));
    }
}
// The Magus. Quickstrike. Toughness. [star] Forced Response: after The Magus activates against you, discard the top 5 cards of
// your deck.
[Card("21067")]
internal sealed class TheMagus : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && ev.SourceId == id && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.DiscardTopOfDeck(s, 5));
    }
}
// Universal Church of Truth. Forced Response: after a player resets their deck, exhaust that player's identity and stun it.
// Threat cannot be removed from it while a Zealot of Truth is in play. [star] Boost: reveal this card (after the activation).
[Card(Code)]
internal sealed class UniversalChurchOfTruth : CardScript
{
    public const string Code = "21068";
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].Any(m => s.Cards[m].DefinitionId == ZealotOfTruth.Code);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.PlayerDeckReset || !s.Zones[Zone.SideSchemes].Contains(id) || ev.SourceId != s.Player.IdentityId) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            s.Cards[s.Player.IdentityId].Ready = false; s.Player.Status.Stunned = 1;
            Emit(s, "Status", "Universal Church of Truth: " + e.DisplayName(s, s.Player.IdentityId) + " is exhausted and stunned.", id);
        });
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost && s.Cards[id].Zone == Zone.EncounterDiscard) e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    }
}
// Zealot of Truth. [star] Boost: put Zealot of Truth into play engaged with you.
[Card(Code)]
internal sealed class ZealotOfTruth : CardScript
{
    public const string Code = "21069";
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
}
// Cosmic Inquisition. Incite 2. When Revealed: with the Universal Church of Truth in play, discard the top 10 cards of your deck;
// otherwise search the encounter deck, discard pile and set-aside area for it and reveal it. Shuffle the encounter deck.
[Card("21070")]
internal sealed class CosmicInquisition : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.SideSchemes].Any(c => s.Cards[c].DefinitionId == UniversalChurchOfTruth.Code)) { e.DiscardTopOfDeck(s, 10); return; }
        var church = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c => s.Cards[c].DefinitionId == UniversalChurchOfTruth.Code);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        if (church is not null) e.Prepend(s, new Effect(EffectKind.RevealCard, church));
    }
}
