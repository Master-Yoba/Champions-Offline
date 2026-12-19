using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WarMachine;

// The War Machine pack's aspect and basic cards (MC23). Reprints share their original's script: Falcon, Goliath, Make the
// Call, Innovation, Mockingbird, Quincarrier and the basic resources.

// The cycle 4 Alliance cards that "exhaust an Avenger character and a Guardian character" (As One!, Stand Together, Problem
// Solvers, Cosmic Alliance): any ready friendly characters, any player's, two different ones.
internal static class AvengerAndGuardian
{
    public static List<string> Ready(GameEngine e, GameState s, string trait) =>
        GameEngine.FriendlyCharacters(s).Where(c => GameEngine.OfCharacter(s, c, () => s.Cards[c].Ready && e.HasTrait(s, c, trait))).ToList();
    public static List<(string Avenger, string Guardian)> Pairs(GameEngine e, GameState s) =>
        Ready(e, s, "Avenger").SelectMany(a => Ready(e, s, "Guardian").Where(g => g != a).Select(g => (a, g))).ToList();
    public static bool Any(GameEngine e, GameState s) => Pairs(e, s).Count > 0;
    // Choose the pair; each option exhausts both, then the card's "pair" continuation reads them (TargetId, Cards[0]).
    public static void Choose(GameEngine e, GameState s, string source, string prompt, string detail = "pair")
    {
        var pairs = Pairs(e, s);
        if (pairs.Count == 0) return;
        e.Pause(s, source, prompt, pairs.Select(p => (p.Avenger + "+" + p.Guardian, e.TargetName(s, p.Avenger) + " and " + e.TargetName(s, p.Guardian),
            new List<Effect> { new(EffectKind.Chosen, source, p.Avenger, Detail: detail, Cards: [p.Guardian]) })).ToList());
    }
    public static void Exhaust(GameState s, string avenger, string guardian)
    {
        foreach (var c in new[] { avenger, guardian }) GameEngine.OfCharacter(s, c, () => { Operations.Exhaust(s, c); return 0; });
    }
    public static int Attack(GameEngine e, GameState s, string c) => GameEngine.OfCharacter(s, c, () => e.Value(s, c, Stat.Attack));
    public static int Thwart(GameEngine e, GameState s, string c) => GameEngine.OfCharacter(s, c, () => e.Value(s, c, Stat.Thwart));
}

// An ally holding an event from your discard pile facedown beneath it: you may play that event as if it were in your hand.
// Response: after the ally enters play, choose a fitting event in your discard pile and attach it facedown. (Not the card that
// put it into play, still resolving: FFG ruling 249; the attached card is out of play: ruling 72.)
internal abstract class AttachedEventAlly : CardScript
{
    protected abstract string Kind { get; }
    protected abstract bool Fits(GameEngine e, GameState s, string card);
    public override bool PlaysAttachedCard(GameEngine e, GameState s, string holder, string card) => s.Zones[Zone.Allies].Contains(holder);
    public override bool DiscardCapturedOnLeave => true;
    List<string> Events(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).Type == "event" && Fits(e, s, c)).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id) && Events(e, s).Count > 0 && !s.Zones[Zone.Captured].Any(c => s.Cards[c].AttachedTo == id))
            yield return new(id, AbilityType.Response, Offer: ($"{e.Definition(s, id).Name}: attach a {Kind} event from your discard pile?", "attach", $"Attach a {Kind} event"), Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var name = e.Definition(s, id).Name;
        if (effect.Detail == "choose")
        {
            var events = Events(e, s).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
            if (events.Count > 0) e.Pause(s, id, $"{name}: choose a {Kind} event to attach facedown.", events.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "attach") })).ToList());
            return;
        }
        if (effect.Detail == "attach" && s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!) && s.Zones[Zone.Allies].Contains(id))
        { Move(s, effect.TargetId!, Zone.Captured); s.Cards[effect.TargetId!].AttachedTo = id; Emit(s, "Attach", e.Definition(s, effect.TargetId!).Name + " is attached facedown to " + name + ".", id); }
    }
}
// Black Panther (Leadership ally, Wakanda): a Leadership event.
[Card("23012")]
internal sealed class BlackPantherAlly : AttachedEventAlly
{
    protected override string Kind => "Leadership";
    protected override bool Fits(GameEngine e, GameState s, string card) => e.Definition(s, card).Aspect == "leadership";
}
// Captain Marvel (Leadership ally). Response: after Captain Marvel enters play, discard the top 4 cards of your deck. If you
// discard a printed [energy] resource, deal 3 damage to an enemy. If you discard more than one, also stun that enemy.
[Card("23013")]
internal sealed class CaptainMarvelAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id))
            yield return new(id, AbilityType.Response, Offer: ("Captain Marvel: discard the top 4 cards of your deck?", "discard", "Discard the top 4 cards"), Effects: [new(EffectKind.Chosen, id, Detail: "discard")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "discard")
        {
            var energy = e.PrintedResources(s, e.DiscardTopOfDeck(s, 4), "Energy");
            if (energy == 0 || e.EnemyTargets(s).Count == 0) return;
            e.Pause(s, id, energy > 1 ? "Captain Marvel: deal 3 damage to an enemy and stun it." : "Captain Marvel: deal 3 damage to an enemy.",
                e.EnemyTargets(s).Select(t => (t, e.TargetName(s, t), energy > 1 ? new List<Effect> { new(EffectKind.Damage, id, t, 3, Detail: "damage"), new(EffectKind.Chosen, id, t, Detail: "stun") } : new List<Effect> { new(EffectKind.Damage, id, t, 3, Detail: "damage") })).ToList());
            return;
        }
        if (effect.Detail == "stun" && e.EnemyTargets(s).Contains(effect.TargetId!)) { e.EnemyStatus(s, effect.TargetId!).Stunned = 1; Emit(s, "Status", "Captain Marvel stuns " + e.TargetName(s, effect.TargetId!) + ".", id, effect.TargetId); }
    }
}
// Command Team. Uses (3 command counters). Action: exhaust Command Team and remove 1 command counter from it → ready an ally.
[Card("23016","50016")]
internal sealed class CommandTeam : CardScript
{
    static List<string> Exhausted(GameState s) => s.Zones[Zone.Allies].Where(a => !s.Cards[a].Ready).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("command") > 0 && Exhausted(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        s.Cards[id].Counters["command"]--;
        e.Pause(s, id, "Command Team: ready an ally.", Exhausted(s).Select(a => (a, e.TargetName(s, a), new List<Effect> { new(EffectKind.Chosen, id, a) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.Allies].Contains(effect.TargetId!)) { Ready(s, effect.TargetId!); Emit(s, "Ready", "Command Team readies " + e.TargetName(s, effect.TargetId!) + ".", effect.SourceId); }
        if (s.Cards[effect.SourceId].Counters.GetValueOrDefault("command") == 0) e.Discard(s, effect.SourceId);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Ready an ally";
}
// Sneak Attack. Action: choose an ally in your hand that shares a trait with your identity → put that ally into play. If that
// ally is still in play at the end of the phase, discard it.
[Card("23017")]
internal sealed class SneakAttack : CardScript
{
    static List<string> Allies(GameEngine e, GameState s)
    {
        var traits = e.Definition(s, s.Player.IdentityId).Traits;
        return s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Type == "ally" && e.CanPutAlly(s, c) && traits.Any(t => e.HasTrait(s, c, t))).ToList();
    }
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Allies(e, s).Any(c => c != id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var allies = Allies(e, s);
        if (allies.Count > 0) e.Pause(s, id, "Sneak Attack: choose an ally to put into play.", allies.DistinctBy(c => s.Cards[c].DefinitionId).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var ally = effect.TargetId!;
        if (!s.Zones[Zone.Hand].Contains(ally) || !e.CanPutAlly(s, ally)) return;
        GameEngine.AddLastingEffect(s, new(LastingKind.Ability, effect.SourceId, 1, Expiry.EndOfPhase, ally));
        e.PutAlly(s, ally);
    }
    public override IEnumerable<Effect> PhaseEnds(GameEngine e, GameState s, LastingEffect effect) =>
        effect.TargetId is { } ally && s.Cards.ContainsKey(ally) && s.Cards[ally].Zone == Zone.Allies ? [new(EffectKind.Discard, effect.SourceId, ally)] : [];
}
// Save the Day (Hero Action) and Go Down Swinging (Hero Action): discard an ally you control → remove threat from a scheme
// (deal damage to an enemy) equal to that ally's printed cost.
internal abstract class AllySacrifice : CardScript
{
    protected abstract bool Threat { get; }
    static List<string> Allies(GameState s) => s.Zones[Zone.Allies].Where(a => Controls(s, a)).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Allies(s).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.Pause(s, id, e.Definition(s, id).Name + ": discard an ally you control.", Allies(s).Select(a => (a, e.TargetName(s, a), new List<Effect> { new(EffectKind.Chosen, id, a, Detail: "ally") })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "ally" || !s.Zones[Zone.Allies].Contains(effect.TargetId!)) return;
        var amount = Math.Max(0, e.Definition(s, effect.TargetId!).Cost);
        e.Discard(s, effect.TargetId!);
        if (amount > 0) e.Prepend(s, new Effect(EffectKind.Target, effect.SourceId, Amount: amount, Detail: Threat ? "scheme" : "damage"));
    }
}
[Card("23018")] internal sealed class SaveTheDay : AllySacrifice { protected override bool Threat => true; }
[Card("23019")] internal sealed class GoDownSwinging : AllySacrifice { protected override bool Threat => false; }
// Two Against the World. Team-Up (Iron Man and War Machine). Max 1 per deck. Hero Action: search your deck for a Tech upgrade
// and put it into play. Shuffle your deck. Ready Iron Man and War Machine.
[Card("23024")]
internal sealed class TwoAgainstTheWorld : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var tech = s.Zones[Zone.PlayerDeck].Where(c => e.Definition(s, c).Type == "upgrade" && e.HasTrait(s, c, "Tech")).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
        if (tech.Count == 0) { Finish(e, s, id); return; }
        e.Pause(s, id, "Two Against the World: put a Tech upgrade into play.", tech.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.PlayerDeck].Contains(effect.TargetId!))
        {
            var card = effect.TargetId!;
            var attaches = GameEngine.Script(s, card).RequiresPlayTarget;
            var host = attaches ? e.PlayTargets(s, card).FirstOrDefault() : null;
            if (!attaches || host is not null)
            { Move(s, card, Zone.Upgrades); s.Cards[card].Ready = true; s.Cards[card].AttachedTo = host; e.EntersPlay(s, card); Emit(s, "Upgrade", "Two Against the World puts " + e.Definition(s, card).Name + " into play.", card); }
        }
        Finish(e, s, effect.SourceId);
    }
    static void Finish(GameEngine e, GameState s, string id)
    {
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        foreach (var c in GameEngine.FriendlyCharacters(s).Where(c => e.Definition(s, c).Name is "Iron Man" or "War Machine").ToList())
            GameEngine.OfCharacter(s, c, () => { Ready(s, c); return 0; });
        Emit(s, "Ready", "Two Against the World readies Iron Man and War Machine.", id);
    }
}
// As One! (Aggression). Alliance. Hero Action (attack): exhaust an Avenger character and a Guardian character → deal X damage
// to an enemy, where X is the combined ATK of those characters. This attack gains overkill.
[Card("23032")]
internal sealed class AsOne : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => AvengerAndGuardian.Any(e, s) && e.EnemyTargets(s, true).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        AvengerAndGuardian.Choose(e, s, id, "As One!: exhaust an Avenger character and a Guardian character.");
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail != "pair") return;
        var x = AvengerAndGuardian.Attack(e, s, effect.TargetId!) + AvengerAndGuardian.Attack(e, s, effect.Cards![0]);
        AvengerAndGuardian.Exhaust(s, effect.TargetId!, effect.Cards[0]);
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return; }
        var targets = e.EnemyTargets(s, true);
        if (targets.Count > 0) e.Pause(s, id, $"As One!: deal {x} damage to an enemy.", targets.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Damage, id, t, x, Detail: "attack-overkill") })).ToList());
    }
}
[Card("23033")] internal sealed class VigilanteTraining : Nebula.AspectTraining { protected override string Aspect => "justice"; }
// Stand Together (Protection). Alliance. Hero Interrupt: when a friendly character would take any amount of damage from an
// attack, exhaust an Avenger character and a Guardian character → prevent all of that damage. Deal that much damage to the
// attacking enemy.
[Card("23034")]
internal sealed class StandTogether : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.Amount > 0 && s.Player.Form == Form.Hero && AvengerAndGuardian.Any(e, s);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var prevented = w.Amount; w.Amount = 0;
        Emit(s, "Prevent", $"Stand Together prevents {prevented} damage.", id, w.TargetId, prevented);
        if (e.EnemyTargets(s).Contains(w.SourceId)) e.Prepend(s, new Effect(EffectKind.Damage, id, w.SourceId, prevented, Detail: "damage"));
        AvengerAndGuardian.Choose(e, s, id, "Stand Together: exhaust an Avenger character and a Guardian character.");
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "pair") AvengerAndGuardian.Exhaust(s, effect.TargetId!, effect.Cards![0]); }
}
// Sidearm (basic). Attach to an ally. Max 1 per ally. Attached ally gets +1 ATK and its attacks gain ranged.
[Card("23035", "40030")]
internal sealed class Sidearm : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Where(a => !s.Zones[Zone.Upgrades].Any(u => s.Cards[u].AttachedTo == a && e.Definition(s, u).Name == e.Definition(s, id).Name)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => s.Cards[source].AttachedTo == target && stat == Stat.Attack ? 1 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Ranged && s.Cards[source].AttachedTo == target ? 1 : 0;
}
