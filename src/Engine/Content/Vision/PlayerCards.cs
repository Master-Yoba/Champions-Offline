using MarvelChampions.Local.Engine.Content.WarMachine;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Vision;

// Jocasta (Protection ally): a Defense event, which can be played from beneath her in an interrupt window too.
[Card("26013")]
internal sealed class Jocasta : AttachedEventAlly
{
    protected override string Kind => "Defense";
    protected override bool Fits(GameEngine e, GameState s, string card) => e.HasTrait(s, card, "Defense");
}
// Protector. Interrupt: when Protector would take any amount of damage, spend a [mental] resource → reduce that amount by 1.
// (Limit once per round.)
[Card("26014")]
internal sealed class Protector : CardScript
{
    static string Key(string id) => "protector:" + id;
    public override int WindowAbilityCost => 1;
    public override string? WindowAbilityRequiredSymbol => "Mental";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId == id && w.Amount > 0 && s.Zones[Zone.Allies].Contains(id) && Controls(s, id) && s.RoundUses.GetValueOrDefault(Key(id)) == 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        UseLimit(s.RoundUses, Key(id)); w.Amount--;
        Emit(s, "Reduce", "Protector takes 1 less damage.", id);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Protector: spend [mental] to take 1 less damage (once per round).");
}
// Victor Mancha. Reduce the amount of damage Victor Mancha takes from each attack by 1.
[Card("26015")]
internal sealed class VictorMancha : CardScript
{
    public override int FriendlyAttackDamageReduction(GameEngine e, GameState s, string id, string target) => id == target && s.Zones[Zone.Allies].Contains(id) ? 1 : 0;
}
// Flow Like Water. Play under any player's control. Max 1 per player. Response: after you play a Defense card, deal 1 damage to
// the attacking enemy: during an attack only (FFG ruling, June 24, 2022: with no attacking enemy it changes nothing).
[Card("26016")]
internal sealed class FlowLikeWater : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && e.HasTrait(s, w.SourceId, "Defense") && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id)
        && s.Activation is { Attack: true } a && e.EnemyTargets(s).Contains(a.EnemyId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Activation is { } a) e.Prepend(s, new Effect(EffectKind.Damage, id, a.EnemyId, 1, Detail: "damage"));
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Flow Like Water: deal 1 damage to the attacking enemy.");
}
// Defiance. Hero Interrupt (defense): when a boost card on an enemy attacking you would be turned faceup, discard it instead.
// "You" is your identity: not while your ally defends (FFG ruling, March 15, 2024). Discarded facedown: no icons, no boost
// ability (FFG ruling, June 4, 2022).
[Card("26018")]
internal sealed class Defiance : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BoostTurning && w.Detail == "attack" && s.Player.Form == Form.Hero && s.Activation is { Attack: true } a && a.TargetId == s.Player.IdentityId && s.Cards[w.SourceId].Zone == Zone.Boost;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (s.Cards[w.SourceId].Zone != Zone.Boost) return false;
        s.Cards[w.SourceId].AttachedTo = null; e.Discard(s, w.SourceId);
        Emit(s, "Discard", "Defiance discards a boost card before it is turned faceup.", id, w.SourceId);
        return false;
    }
}
// Machine Man (basic ally). Interrupt: when Machine Man attacks or thwarts, spend up to 3 resources of any type → Machine Man
// gets +1 THW and +1 ATK for this use for each resource spent this way (that use only: FFG ruling, Caleb). Offered before he
// exhausts; a cancelled payment leaves him unused.
[Card("26022")]
internal sealed class MachineMan : CardScript
{
    const string Spent = "internal:machine-man", Chosen = "internal:machine-man-chosen", Attacking = "internal:machine-man-attack";
    public override bool OffersPowerCost(GameEngine e, GameState s, string id, string target, bool attack)
    {
        foreach (var counter in new[] { Spent, Chosen, Attacking }) s.Cards[id].Counters.Remove(counter);
        var status = s.Cards[id].Status;
        if (attack ? status.Stunned > 0 : status.Confused > 0) return false;
        var most = Enumerable.Range(1, 3).LastOrDefault(n => e.CanAfford(s, id, n));
        if (most == 0) return false;
        var power = attack ? "attack" : "thwart";
        e.Pause(s, id, $"Machine Man {(attack ? "attacks" : "thwarts")}: spend up to 3 resources for +1 each?",
            Enumerable.Range(0, most + 1).Select(n => ($"spend:{n}", n == 0 ? $"Spend none" : $"Spend {n} (+{n} to this {power})", new List<Effect> { new(EffectKind.Chosen, id, target, n, Detail: power) })).ToList());
        return true;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var attack = effect.Detail == "attack";
        if (!s.Zones[Zone.Allies].Contains(id) || !s.Cards[id].Ready) return;
        if (effect.Amount == 0) { e.ResumeAllyPower(s, id, effect.TargetId!, attack); return; }
        s.Cards[id].Counters[Attacking] = attack ? 1 : 0; s.Cards[id].Counters[Chosen] = effect.Amount;
        s.Payment = new(NextId(s), s.Player.Id, id, effect.Amount, effect.TargetId, Ability: true);
        Emit(s, "Payment", $"Machine Man: spend {effect.Amount} resources.", id);
    }
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Ready;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols, string target)
    {
        // The resources spent this way are the number chosen (a card with two resources may pay for two of them).
        var attack = s.Cards[id].Counters.Remove(Attacking, out var a) && a == 1;
        s.Cards[id].Counters[Spent] = s.Cards[id].Counters.Remove(Chosen, out var n) ? n : 0;
        e.ResumeAllyPower(s, id, target, attack);
    }
    // The bonus for this use, read once as the power resolves.
    public override int AllyPowerBonus(GameEngine e, GameState s, string id, bool attack) => s.Cards[id].Counters.Remove(Spent, out var n) ? n : 0;
}
// Reboot. Action: ready a friendly Android character and heal 1 damage from it.
[Card("26024")]
internal sealed class Reboot : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => GameEngine.FriendlyCharacters(s).Where(c => e.HasTrait(s, c, "Android")).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is null || !PlayTargets(e, s, id).Contains(target)) return;
        if (CanReady(s, target)) { Ready(s, target); Emit(s, "Ready", "Reboot readies " + e.TargetName(s, target) + ".", id, target); }
        if (GameEngine.OfCharacter(s, target, () => target == s.Player.IdentityId ? s.Player.Health < s.Player.MaxHealth : s.Cards[target].Damage > 0))
            e.Prepend(s, [.. GameEngine.AsCharacterPlayer(s, target, new Effect(EffectKind.Heal, id, target, 1))]);
    }
}
[Card("26025", "26026", "26027")] internal sealed class BasicResources : CardScript;
[Card("26033")] internal sealed class AssaultTraining : Nebula.AspectTraining { protected override string Aspect => "aggression"; }
// Chance Encounter (Justice, Condition). Attach to a side scheme. Max 1 per scheme. Interrupt: when attached side scheme is
// defeated, search your deck and discard pile for an ally and add it to your hand. Shuffle your deck.
[Card("26034")]
internal sealed class ChanceEncounter : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.SideSchemes].Where(t => !s.Players.SelectMany((_, p) => s.ZonesOf(p)[Zone.Upgrades]).Any(u => s.Cards[u].AttachedTo == t && s.Cards[u].DefinitionId == s.Cards[id].DefinitionId)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == s.Cards[id].AttachedTo && s.Zones[Zone.Upgrades].Contains(id))
            yield return new(id, AbilityType.Interrupt, Offer: ("Chance Encounter: search for an ally?", "search", "Search your deck and discard pile for an ally"), Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "search")
        {
            var allies = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c => e.Definition(s, c).Type == "ally").DistinctBy(c => s.Cards[c].DefinitionId).ToList();
            if (allies.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", "Chance Encounter found no ally.", id); return; }
            e.Pause(s, id, "Chance Encounter: choose an ally to add to your hand.", allies.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "take") })).ToList());
            return;
        }
        if (effect.TargetId is { } ally && s.Cards[ally].Zone is Zone.PlayerDeck or Zone.PlayerDiscard)
        { Move(s, ally, Zone.Hand); Emit(s, "Search", "Chance Encounter adds " + e.Definition(s, ally).Name + " to your hand.", id, ally); }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}
// Joining Forces (Leadership). Alliance. Hero Action: as a group, the players put a total of 1 Avenger ally and 1 Guardian ally
// into play from their hand(s): each under its owner's control. The player playing it chooses for the group.
[Card("26035")]
internal sealed class JoiningForces : CardScript
{
    static IEnumerable<(int Player, string Card)> Candidates(GameEngine e, GameState s, string trait, string? taken) =>
        GameEngine.AreaPlayers(s).Select(p => s.Players.IndexOf(p)).SelectMany(p => s.ZonesOf(p)[Zone.Hand].Where(c => c != taken && e.Definition(s, c).Type == "ally" && e.HasTrait(s, c, trait)
            && AsPlayer(s, p, () => e.CanPutAlly(s, c))).Select(c => (p, c)));
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => s.Queue.Add(new(EffectKind.Chosen, id, Detail: "ask:Avenger"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail?.StartsWith("ask:") == true)
        {
            var trait = effect.Detail[4..];
            var options = Candidates(e, s, trait, effect.TargetId).Select(x => (x.Card, e.Definition(s, x.Card).Name + (x.Player == s.CurrentPlayer ? "" : " (" + e.TargetName(s, s.Players[x.Player].IdentityId) + ")"),
                new List<Effect> { new(EffectKind.Chosen, id, x.Card, Detail: "put:" + trait) })).ToList();
            if (options.Count == 0) { Next(s, id, trait, effect.TargetId); return; }
            options.Add(("none", "No " + trait + " ally", [new(EffectKind.Chosen, id, effect.TargetId, Detail: "none:" + trait)]));
            e.Pause(s, id, $"Joining Forces: put an {trait} ally into play from a hand?", options);
            return;
        }
        var chosen = effect.Detail!.StartsWith("put:") ? effect.TargetId : null;
        var kind = effect.Detail![(effect.Detail.IndexOf(':') + 1)..];
        if (chosen is not null && PlayerIndex(s, s.Cards[chosen].OwnerId) is { } owner && s.ZonesOf(owner)[Zone.Hand].Contains(chosen))
            GameEngine.AsPlayerFor(s, owner, id, () => { if (e.CanPutAlly(s, chosen)) e.PutAlly(s, chosen); });
        Next(s, id, kind, chosen ?? effect.TargetId);
    }
    static void Next(GameState s, string id, string trait, string? taken) { if (trait == "Avenger") s.Queue.Insert(0, new(EffectKind.Chosen, id, taken, Detail: "ask:Guardian")); }
}
// Meditation. Alter-Ego Action: exhaust your alter-ego → play a card from your hand, reducing its resource cost by 3 (as the
// Crystal Ball does; a card that needs a choice of several targets is not offered). Not another Meditation: the alter-ego it
// would exhaust already is.
[Card(Code)]
internal sealed class Meditation : CardScript
{
    const string Code = "26036";
    static IEnumerable<string> Playable(GameEngine e, GameState s) => GalaxysMostWanted.CrystalBall.Playable(e, s, except: Code);
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready && Playable(e, s).Any();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        Exhaust(s, s.Player.IdentityId);
        var cards = Playable(e, s).ToList();
        if (cards.Count == 0) { Emit(s, "Fizzle", "Meditation: no card can be played now.", id); return; }
        e.Pause(s, id, "Meditation: play a card from your hand, reducing its cost by 3.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } card && s.Zones[Zone.Hand].Contains(card)) e.OpenPayment(s, card, 3);
    }
}
