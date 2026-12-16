using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// The Sinister Six's encounter cards, Guerrilla Tactics (part of the scenario; a modular set elsewhere) and Sinister Assault.

// The attachments: "Attach to the villain with the highest/lowest …. If you cannot, resolve Ambush!, then attach this card to
// the active villain." Ties: the revealing player chooses (FAQ: the first player selects among eligible targets).
internal abstract class SixAttachment : CardScript
{
    protected abstract List<string> Hosts(GameEngine e, GameState s);
    public override bool RevealsOwnHost => true;
    // The legal hosts, which the engine also checks as a tied choice attaches it.
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Hosts(e, s);
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hosts = Hosts(e, s);
        if (hosts.Count == 0) { Six.Ambush(e, s, s.MainScheme.CardId); if (GameEngine.VillainsInPlay(s).Any()) e.AttachEncounterCard(s, id, s.Villain.CardId); else Move(s, id, Zone.EncounterDiscard); return; }
        if (hosts.Count == 1) { e.AttachEncounterCard(s, id, hosts[0]); return; }
        e.Pause(s, id, $"Attach {e.Definition(s, id).Name} to which villain?", hosts.Select(h => (h, e.Definition(s, h).Name, new List<Effect> { new(EffectKind.AttachEncounter, id, h) })).ToList());
    }
    protected static bool On(GameState s, string source, string target) => s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target;
}
// Heightened Morale (Condition). Highest activation order. +X ATK, X the villains in play.
[Card("27103")]
internal sealed class HeightenedMorale : SixAttachment
{
    protected override List<string> Hosts(GameEngine e, GameState s) => Six.Villains(s, v => v.Order, true);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.Attack && On(s, source, target) ? Six.InPlay(s).Count() : 0;
}
// Taunting Presence (Condition). Most remaining hit points. Threat cannot be removed from Light at the End (printed; see
// LightAtTheEnd.Blocked), except by a villain's When Defeated (FFG ruling 158).
[Card(Six.Taunting)]
internal sealed class TauntingPresence : SixAttachment
{
    protected override List<string> Hosts(GameEngine e, GameState s) => Six.Villains(s, v => v.Health, true);
}
// Team Leader (Title; crisis icon). Lowest activation order.
[Card("27105")]
internal sealed class TeamLeader : SixAttachment
{
    protected override List<string> Hosts(GameEngine e, GameState s) => Six.Villains(s, v => v.Order, false);
}
// Take One for the Team. Highest ATK. You cannot attack villains who do not have an attached copy of it.
[Card(Six.TakeOne)]
internal sealed class TakeOneForTheTeam : SixAttachment
{
    protected override List<string> Hosts(GameEngine e, GameState s) => Six.Villains(s, v => e.Value(s, v.CardId, Stat.Attack), true);
    public override bool PreventsAttack(GameEngine e, GameState s, string source, string target) =>
        s.Zones[Zone.Attachments].Contains(source) && GameEngine.IsVillain(s, target) && !s.Zones[Zone.Attachments].Any(a => s.Cards[a].DefinitionId == Six.TakeOne && s.Cards[a].AttachedTo == target);
}
// Brute Force Barricade. Victory 1. Threat cannot be removed from other side schemes. [star] Boost: give the villain 1
// additional boost card for this activation.
[Card("27107")]
internal sealed class BruteForceBarricade : CardScript
{
    public override bool BlocksOtherSchemesThreatRemoval(GameEngine e, GameState s, string id, string other) => s.Cards[other].Zone == Zone.SideSchemes;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (GameEngine.IsVillain(s, a.EnemyId)) e.GiveBoostCard(s, a); }
}
// Frequent Flyers, High Fashion, Robotic Enhancements. In expert mode, incite 1 and cannot be canceled. When Revealed: put the
// two set-aside villains into play (not active); for each already in play, its penalty.
internal abstract class SixPair : CardScript
{
    protected abstract (string Name, Action<GameEngine, GameState, string> Penalty)[] Pair { get; }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Six.Expert(s)) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
        foreach (var (name, penalty) in Pair)
        {
            var villain = s.Villains.FirstOrDefault(v => e.Definition(s, v.CardId).Name == name);
            if (villain is null) continue;
            if (villain.Defeated && s.Cards[villain.CardId].Zone == Zone.SetAside) Six.Enter(e, s, villain, !GameEngine.VillainsInPlay(s).Any(), id);
            else if (!villain.Defeated) penalty(e, s, id);
        }
    }
}
[Card("27108")]
internal sealed class FrequentFlyers : SixPair
{
    protected override (string, Action<GameEngine, GameState, string>)[] Pair =>
        [("Hobgoblin", (e, s, id) => e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2))), ("Vulture", (e, s, id) => e.RandomDiscard(s))];
}
[Card("27109")]
internal sealed class HighFashion : SixPair
{
    static void Cost(GameEngine e, GameState s, string id, bool highest)
    {
        var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        if (cards.Count == 0) return;
        var best = highest ? cards.Max(c => e.Definition(s, c).Cost) : cards.Min(c => e.Definition(s, c).Cost);
        var tied = cards.Where(c => e.Definition(s, c).Cost == best).ToList();
        e.Pause(s, id, $"High Fashion: discard the {(highest ? "highest" : "lowest")}-cost card you control.", tied.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
    protected override (string, Action<GameEngine, GameState, string>)[] Pair =>
        [("Electro", (e, s, id) => Cost(e, s, id, true)), ("Kraven the Hunter", (e, s, id) => Cost(e, s, id, false))];
}
[Card("27110")]
internal sealed class RoboticEnhancements : SixPair
{
    protected override (string, Action<GameEngine, GameState, string>)[] Pair =>
        [("Doctor Octopus", (e, s, id) => Status(e, s, id, false)), ("Scorpion", (e, s, id) => Status(e, s, id, true))];
    static void Status(GameEngine e, GameState s, string id, bool stun)
    {
        var characters = s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).ToList();
        e.Pause(s, id, $"Robotic Enhancements: {(stun ? "stun" : "confuse")} a character you control.", characters.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: stun ? "stun" : "confuse") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail is not ("stun" or "confuse") || effect.TargetId is not { } c) { base.HandleEffect(e, s, effect); return; }
        var status = GameEngine.CharacterStatus(s, c); if (effect.Detail == "stun") status.Stunned = 1; else status.Confused = 1;
        Emit(s, "Status", $"Robotic Enhancements: {e.TargetName(s, c)} is {(effect.Detail == "stun" ? "stunned" : "confused")}.", effect.SourceId, c);
    }
}
// Partnership of Pain. When Revealed (Alter-Ego): the villain with the lowest activation order schemes with +X SCH, X the
// other villains' total SCH. (Hero): the highest attacks you with +X ATK, X the others' total ATK.
[Card("27111")]
internal sealed class PartnershipOfPain : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hero = s.Player.Form == Form.Hero; var inPlay = Six.InPlay(s).ToList();
        if (inPlay.Count == 0) { Six.Ambush(e, s, s.MainScheme.CardId); inPlay = Six.InPlay(s).ToList(); if (inPlay.Count == 0) return; }
        var villain = hero ? inPlay.OrderBy(v => v.Order).Last() : inPlay.OrderBy(v => v.Order).First();
        var bonus = inPlay.Where(v => v != villain).Sum(v => e.Value(s, v.CardId, hero ? Stat.Attack : Stat.Scheme));
        e.Prepend(s, new Effect(EffectKind.Activate, villain.CardId, id, bonus, Detail: hero ? "attack" : "scheme"));
    }
}
// Surprise! In expert mode, surge and cannot be canceled. When Revealed: resolve Ambush!; if no villain entered, place 3 threat
// on Light at the End.
[Card("27112")]
internal sealed class Surprise : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Six.Expert(s)) e.Surge(s, id);
        if (Six.Ambush(e, s, s.MainScheme.CardId) is null && Six.LightAtTheEnd(s) is { } light) e.Prepend(s, new Effect(EffectKind.AddThreat, id, light, 3));
    }
}

// --- Guerrilla Tactics ---------------------------------------------------------------------------------------------------

// Life-Size Decoy. In expert mode, toughness. The engaged player cannot thwart side schemes. [star] Boost: put it into play
// engaged with you.
[Card("27142")]
internal sealed class LifeSizeDecoy : CardScript
{
    public override void InitializeInPlay(GameEngine e, GameState s, string id) { if (Six.Expert(s) && s.Zones[Zone.Minions].Contains(id)) s.Cards[id].Status.Tough = 1; }
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) { if (Six.Expert(s)) s.Cards[id].Status.Tough = 1; }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
    public override bool BlocksSideSchemeThwarts => true;
}
// Coordinated Effort. Each enemy gains 1 acceleration icon. [star] Boost: place 1 threat on each scheme (expert: 1 more on the
// main scheme).
[Card("27143")]
internal sealed class CoordinatedEffort : CardScript
{
    public override int AccelerationIcons(GameEngine e, GameState s, string id) => s.Zones[Zone.SideSchemes].Contains(id) ? e.EnemyTargets(s).Count : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var effects = GameEngine.MainSchemes(s).Select(m => m.CardId).Concat(s.Zones[Zone.SideSchemes]).Select(c => new Effect(EffectKind.AddThreat, id, c, 1)).ToList();
        if (Six.Expert(s)) effects.Add(new(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
        e.Prepend(s, [.. effects]);
    }
}
// Hidden in Shadow. Each enemy gains 1 hazard icon. [star] Boost: deal 1 indirect damage to each player (expert: 1 more to the
// first player).
[Card("27144")]
internal sealed class HiddenInShadow : CardScript
{
    public override int HazardIconsGranted(GameEngine e, GameState s, string id) => e.EnemyTargets(s).Count;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var effects = GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.IndirectDamage, id, Amount: 1)]);
        if (Six.Expert(s)) effects.AddRange(GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, new Effect(EffectKind.IndirectDamage, id, Amount: 1)));
        e.Prepend(s, [.. effects]);
    }
}
// Teamwork Makes the Dream Work. Each enemy gets +1 SCH and +1 ATK. [star] Boost: in expert mode, +2 boost icons.
[Card("27145")]
internal sealed class TeamworkMakesTheDreamWork : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat is Stat.Attack or Stat.Scheme && s.Zones[Zone.SideSchemes].Contains(source) && e.EnemyTargets(s).Contains(target) ? 1 : 0;
    public override int BoostIconBonus(GameEngine e, GameState s, string id) => Six.Expert(s) && s.Activation is { } a && a.BoostIds.Contains(id) ? 2 : 0;
}
// From Every Direction. In expert mode, surge. When Revealed: place 1 threat on the main scheme for each enemy in play.
[Card("27146")]
internal sealed class FromEveryDirection : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Six.Expert(s)) e.Surge(s, id);
        e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, e.EnemyTargets(s).Count));
    }
}

// --- Sinister Assault (the six as Villainous minions) ----------------------------------------------------------------------

internal abstract class AssaultMinion : CardScript
{
    protected static bool AgainstYou(GameState s, string id, GameEvent ev, EventKind kind) => ev.Kind == kind && ev.SourceId == id && !ev.AtAlly && GameEngine.EngagedWithYou(s, id);
}
// Doctor Octopus. Incite 2. Villainous. Forced Response: after he activates against you, place 1 threat on each scheme.
[Card("27158")]
internal sealed class DoctorOctopusMinion : AssaultMinion
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (AgainstYou(s, id, ev, EventKind.EnemyAttacked) || AgainstYou(s, id, ev, EventKind.EnemySchemed))
            yield return new(id, AbilityType.ForcedResponse, Effects: [.. GameEngine.MainSchemes(s).Select(m => m.CardId).Concat(s.Zones[Zone.SideSchemes]).Select(c => new Effect(EffectKind.AddThreat, id, c, 1))]);
    }
}
// Electro. Retaliate 1. Villainous. Forced Response: after he engages you or activates against you, discard cards from the top
// of your deck until you discard an [energy] or [wild] resource.
[Card("27159")]
internal sealed class ElectroMinion : AssaultMinion
{
    static void Dig(GameEngine e, GameState s, string id)
    {
        var found = e.DigPlayerDeck(s, c => e.Definition(s, c).Resources.Any(r => r.Symbol is "Energy" or "Wild"));
        if (found is not null && s.Zones[Zone.Hand].Contains(found)) Move(s, found, Zone.PlayerDiscard);
        Emit(s, "Discard", "Electro: discarded down to an [energy] or [wild] resource.", id);
    }
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => Dig(e, s, id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (AgainstYou(s, id, ev, EventKind.EnemyAttacked) || AgainstYou(s, id, ev, EventKind.EnemySchemed)) yield return new(id, AbilityType.ForcedResponse, Resolve: () => Dig(e, s, id));
    }
}
// Hobgoblin. Patrol. Villainous. Forced Response: after he attacks you, take 2 indirect damage.
[Card("27160")]
internal sealed class HobgoblinMinion : AssaultMinion
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (AgainstYou(s, id, ev, EventKind.EnemyAttacked)) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.IndirectDamage, id, Amount: 2)]);
    }
}
// Kraven the Hunter. Steady. Villainous. Forced Response: after he attacks and damages a character you control, discard 1
// upgrade or support you control.
[Card("27161")]
internal sealed class KravenMinion : AssaultMinion
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != id || ev.Amount <= 0) yield break;
        var cards = s.Zones[Zone.Supports].Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        if (cards.Count > 0) yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            e.Pause(s, id, "Kraven the Hunter: discard an upgrade or support you control.", cards.Where(c => s.Cards[c].Zone is Zone.Supports or Zone.Upgrades).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Discard, id, c) })).ToList()));
    }
}
// Scorpion. Toughness. Villainous. Forced Response: after he attacks and damages a character, stun it; if it is already
// stunned, deal 2 damage to it.
[Card("27162")]
internal sealed class ScorpionMinion : AssaultMinion
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != id || ev.Amount <= 0 || ev.TargetId is not { } hit) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            if (hit != s.Player.IdentityId && !s.Zones[Zone.Allies].Contains(hit)) return;
            var status = GameEngine.CharacterStatus(s, hit);
            if (status.Stunned > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, hit, 2)); else { status.Stunned = 1; Emit(s, "Status", $"Scorpion: {e.TargetName(s, hit)} is stunned.", id, hit); }
        });
    }
}
// Vulture. Quickstrike. Villainous. Forced Response: after he activates against you, discard 1 random card from your hand.
[Card("27163")]
internal sealed class VultureMinion : AssaultMinion
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (AgainstYou(s, id, ev, EventKind.EnemyAttacked) || AgainstYou(s, id, ev, EventKind.EnemySchemed)) yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.RandomDiscard(s));
    }
}
