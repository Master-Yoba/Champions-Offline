using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Ironheart;

// The Ironheart pack's aspect and basic cards (C13.2): its Leadership precon cards, Champion allies, and one ally each for
// Aggression, Justice and Protection. Morale Boost, The Power of Leadership, Agent 13 and Helicarrier are reprints (their
// originals' scripts).
internal static class Champions
{
    public static bool Champion(GameEngine e, GameState s) => e.HasTrait(s, s.Player.IdentityId, "Champion");
    // The Champion characters you control: your identity (in hero form) and your allies.
    public static List<string> Characters(GameEngine e, GameState s) =>
        GameEngine.FriendlyCharacters(s).Where(c => (c == s.Player.IdentityId || s.Zones[Zone.Allies].Contains(c)) && e.HasTrait(s, c, "Champion")).ToList();
}
// Cloud 9 (Abby Boylen). Hero Action: exhaust Cloud 9 → choose a player. Until the end of the phase, each Aerial character that
// player controls gets +1 THW.
[Card("29014","53016")]
internal sealed class Cloud9 : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Allies].Contains(id) && Controls(s, id) && s.Cards[id].Ready;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "A player's Aerial characters get +1 THW this phase";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.ChoosePlayer(s, id, "Cloud 9: choose a player.", () => [new Effect(EffectKind.Chosen, id, s.Player.Id, Detail: "aerial")]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        GameEngine.AddLastingEffect(s, new(LastingKind.StatModifier, effect.SourceId, 1, Expiry.EndOfPhase, Stat: Stat.Thwart, FriendlyCharacters: true, Trait: "Aerial") { Player = effect.TargetId });
        Emit(s, "Lasting", "Cloud 9: that player's Aerial characters get +1 THW until the end of the phase.", effect.SourceId);
    }
}
// Falcon (Joaquin Torres). Hero Response: after Falcon attacks or thwarts, spend an [energy] resource → ready another Champion
// character you control.
[Card("29015")]
internal sealed class FalconJoaquin : CardScript
{
    static List<string> Exhausted(GameEngine e, GameState s, string id) => Champions.Characters(e, s).Where(c => c != id && !s.Cards[c].Ready && CanReady(s, c)).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if ((ev.Kind == EventKind.AttackResolved && !ev.ByIdentity || ev.Kind == EventKind.AllyThwarted) && ev.SourceId == id && s.Player.Form == Form.Hero
            && s.Zones[Zone.Allies].Contains(id) && Exhausted(e, s, id).Count > 0 && e.SingleResourceSources(s, id, "Energy").Count > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "choose":
                e.Pause(s, id, "Falcon: ready another Champion character you control (spend an [energy] resource).",
                    [.. Exhausted(e, s, id).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "pay") })), ("pass", "Pass", [])]);
                break;
            case "pay":
                var sources = e.SingleResourceSources(s, id, "Energy");
                if (sources.Count == 0) break;
                e.Pause(s, id, "Falcon: spend an [energy] resource.", sources.Select(x => (x.Id, x.Label, new List<Effect> { new(EffectKind.Chosen, id, effect.TargetId, Detail: "ready:" + x.Id) })).ToList());
                break;
            default:
                if (effect.Detail?.StartsWith("ready:", StringComparison.Ordinal) != true) break;
                var source = effect.Detail[6..];
                if (!e.SingleResourceSources(s, id, "Energy").Any(x => x.Id == source)) break;
                e.SpendOne(s, id, source, "Energy");
                if (CanReady(s, effect.TargetId!)) { Ready(s, effect.TargetId!); Emit(s, "Ready", $"Falcon readies {e.TargetName(s, effect.TargetId!)}.", id, effect.TargetId); }
                break;
        }
    }
    public override CardPresentation Presentation => new(OfferDescription: "Spend an [energy] resource: ready another Champion character you control.");
}
// Patriot (Rayshaun Lucas). Hero Response: after Patriot enters play, choose a Champion character → that character gets +1 to
// each of its basic powers until the end of the round.
[Card("29016")]
internal sealed class Patriot : CardScript
{
    static List<string> Targets(GameEngine e, GameState s) => GameEngine.FriendlyCharacters(s).Concat(s.Zones[Zone.Minions]).Where(c => e.HasTrait(s, c, "Champion")).Distinct().ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id) && s.Player.Form == Form.Hero && Targets(e, s).Count > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "choose")
            e.Pause(s, id, "Patriot: a Champion character gets +1 to each basic power this round.", Targets(e, s).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "boost") })).ToList());
        else if (effect.Detail == "boost")
        {
            foreach (var stat in new[] { Stat.Thwart, Stat.Attack, Stat.Defense }) GameEngine.AddLastingEffect(s, new(LastingKind.StatModifier, id, 1, Expiry.EndOfRound, effect.TargetId, stat));
            Emit(s, "Lasting", $"Patriot: {e.TargetName(s, effect.TargetId!)} gets +1 THW, ATK and DEF this round.", id, effect.TargetId);
        }
    }
    public override CardPresentation Presentation => new(OfferDescription: "A Champion character gets +1 to each basic power this round.");
}
// Go All Out (attack, Requirement [energy]) and Push Ahead (thwart, Requirement [mental]). Hero Action: exhaust your hero →
// deal damage to an enemy / remove threat from a scheme equal to the total of your hero's THW, ATK and DEF.
internal abstract class AllOut : CardScript
{
    protected abstract bool Attack { get; }
    static int Total(GameEngine e, GameState s) => new[] { Stat.Thwart, Stat.Attack, Stat.Defense }.Sum(stat => e.Value(s, s.Player.IdentityId, stat));
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Cards[s.Player.IdentityId].Ready;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        Exhaust(s, s.Player.IdentityId);
        if (Attack ? Sting.Stunned(s, id) : Sting.Confused(s, id)) return;
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: Total(e, s), Detail: Attack ? "attack" : "scheme"));
    }
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => Attack ? e.EnemyTargets(s, true) : [];
}
[Card("29017")] internal sealed class GoAllOut : AllOut { protected override bool Attack => true; }
[Card("29018")] internal sealed class PushAhead : AllOut { protected override bool Attack => false; }
// R&D Facility. Requirement ([mental][mental]). Uses (3 research counters). Hero Action: exhaust R&D Facility and remove 1
// research counter from it → choose a friendly character in play. That character gets +1 THW and +1 ATK until the end of the
// phase.
[Card("29020")]
internal sealed class RAndDFacility : CardScript
{
    const string Research = "research";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault(Research) > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "A friendly character gets +1 THW and +1 ATK this phase";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var characters = GameEngine.FriendlyCharacters(s).ToList();
        e.SpendCounter(s, id, Research);
        e.Pause(s, id, "R&D Facility: choose a friendly character.", characters.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        foreach (var stat in new[] { Stat.Thwart, Stat.Attack }) GameEngine.AddLastingEffect(s, new(LastingKind.StatModifier, effect.SourceId, 1, Expiry.EndOfPhase, effect.TargetId, stat));
        Emit(s, "Lasting", $"R&D Facility: {e.TargetName(s, effect.TargetId!)} gets +1 THW and +1 ATK this phase.", effect.SourceId, effect.TargetId);
    }
}
// Snowguard (Amka Aliyak). Response: after Snowguard enters play, place up to 3 shift counters here. While the shift counters
// here are equal to 1: +3 ATK and her attacks gain overkill; 2: +3 THW and the Aerial trait; 3: +5 hit points and retaliate 1.
[Card("29023")]
internal sealed class Snowguard : CardScript
{
    const string Shift = "shift";
    static int Count(GameState s, string id) => s.Zones[Zone.Allies].Contains(id) ? s.Cards[id].Counters.GetValueOrDefault(Shift) : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id))
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "choose")
            e.Pause(s, id, "Snowguard: place up to 3 shift counters.", [
                ("1", "1: +3 ATK, her attacks gain overkill", [new(EffectKind.Chosen, id, Amount: 1, Detail: "place")]),
                ("2", "2: +3 THW, Aerial", [new(EffectKind.Chosen, id, Amount: 2, Detail: "place")]),
                ("3", "3: +5 hit points, retaliate 1", [new(EffectKind.Chosen, id, Amount: 3, Detail: "place")]),
                ("pass", "None", [])]);
        else if (effect.Detail == "place" && s.Zones[Zone.Allies].Contains(id))
        { s.Cards[id].Counters[Shift] = effect.Amount; e.RefreshPlayerHitPoints(s); Emit(s, "Counter", $"Snowguard: {effect.Amount} shift counter(s).", id, id, effect.Amount); }
    }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => source != target ? 0 : (Count(s, source), stat) switch
    {
        (1, Stat.Attack) => 3, (2, Stat.Thwart) => 3, (3, Stat.HitPoints) => 5, _ => 0,
    };
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && (Count(s, source) == 1 && keyword == Keyword.Overkill || Count(s, source) == 3 && keyword == Keyword.Retaliate) ? 1 : 0;
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) => source == target && Count(s, source) == 2 ? ["Aerial"] : [];
}
// Vivian. Hero Response: after Vivian enters play, choose an attachment, non-Elite minion or non-permanent side scheme. Until
// the end of the round, treat its printed text box as blank, except for traits (icons, Victory and restrictions included:
// FFG rulings, June 2022 and August 2023; an attachment's printed stat modifiers stay: ruling, April 30, 2026).
[Card("29024")]
internal sealed class VivianAlly : CardScript
{
    static List<string> Targets(GameEngine e, GameState s) =>
        s.Zones[Zone.Attachments].Concat(s.Zones[Zone.Minions].Where(m => !e.HasTrait(s, m, "Elite"))).Concat(s.Zones[Zone.SideSchemes].Where(c => !e.HasKeyword(s, c, Keyword.Permanent)))
            .Where(c => !s.RoundUses.ContainsKey(GameEngine.BlankedThisRound + c)).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id) && s.Player.Form == Form.Hero && Targets(e, s).Count > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "choose")
            e.Pause(s, id, "Vivian: blank a card's text box until the end of the round.", Targets(e, s).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "blank") })).ToList());
        else if (effect.Detail == "blank" && s.Cards.ContainsKey(effect.TargetId!))
        {
            UseLimit(s.RoundUses, GameEngine.BlankedThisRound + effect.TargetId);
            e.RefreshPlayerHitPoints(s);
            Emit(s, "Blank", $"Vivian: {e.TargetName(s, effect.TargetId!)}'s text box is blank until the end of the round.", id, effect.TargetId);
        }
    }
    public override CardPresentation Presentation => new(OfferDescription: "Blank an attachment's, non-Elite minion's or side scheme's text box this round.");
}
// "Go for Champions!". Max 1 per deck. Play only if your identity has the Champion trait. Hero Action: remove it from the game
// → each Champion character in play cannot take damage until the end of the round (a lasting ability of the removed card). A
// Champion with a tough status card keeps it: no damage would be taken (RR v1.8 Tough, over the January 2023 ruling's
// planned "dealt" wording).
[Card("29025")]
internal sealed class GoForChampions : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Champions.Champion(e, s);
    public override Zone EventDestination(GameEngine e, GameState s, string id) => Zone.Removed;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        GameEngine.AddLastingEffect(s, new(LastingKind.Ability, id, 1, Expiry.EndOfRound));
        Emit(s, "Lasting", "\"Go for Champions!\": each Champion character cannot take damage until the end of the round.", id);
    }
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) =>
        s.Cards.ContainsKey(target) && (s.Cards[target].Zone is Zone.Identity or Zone.Allies or Zone.Minions || GameEngine.VillainOf(s, target) is not null) && e.HasTrait(s, target, "Champion");
}
// Ingenuity. Play only if your identity has the Genius trait. Max 1 per player. Resource: exhaust Ingenuity → generate a
// [mental] resource.
[Card("29027")]
internal sealed class Ingenuity : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Genius");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) ? ["Mental"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Mental", "Exhaust: generate a mental resource.", "Requires a ready Ingenuity."));
}
// Bombshell (Lana Baumgartner). Play only if your identity has the Champion trait. [star] Divide damage from Bombshell's
// attack among each enemy as evenly as possible: the enemies she may attack (FFG ruling, January 11, 2026); the attacked enemy
// takes a remainder first.
[Card("29033")]
internal sealed class BombshellAlly : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Champions.Champion(e, s);
    public override bool InterceptsAllyAttack(GameEngine e, GameState s, string id, string target)
    {
        var enemies = e.AllyAttackTargets(s, id);
        if (enemies.Count <= 1) return false;
        enemies.Remove(target); enemies.Insert(0, target);
        var amount = e.Value(s, id, Stat.Attack); var share = amount / enemies.Count; var extra = amount % enemies.Count;
        var detail = e.HasKeyword(s, id, Keyword.Overkill) ? "ally-attack-overkill" : "ally-attack";
        e.Prepend(s, [.. enemies.Select((enemy, i) => (enemy, damage: share + (i < extra ? 1 : 0))).Where(x => x.damage > 0)
            .Select(x => new Effect(EffectKind.Damage, id, x.enemy, x.damage, Detail: detail)),
            new Effect(EffectKind.Consequence, id, Amount: e.Value(s, id, Stat.AttackConsequence))]);
        Emit(s, "Attack", $"Bombshell divides {amount} damage among {enemies.Count} enemies.", id);
        return true;
    }
}
// Wasp (Nadia Van Dyne). Play only if your identity has the Champion trait. Wasp ignores the guard keyword, patrol keyword and
// crisis icon.
[Card("29034")]
internal sealed class WaspNadia : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Champions.Champion(e, s);
    public override bool IgnoresGuard => true;
    public override bool IgnoresPatrol => true;
    public override bool IgnoresCrisis => true;
}
// Pinpoint (Qureshi Gupta). Play only if your identity has the Champion trait. Hero Interrupt: when a player card would be
// placed into a discard pile from play, exhaust Pinpoint → shuffle that card into its owner's deck instead (used whenever she
// is ready).
[Card("29035")]
internal sealed class Pinpoint : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Champions.Champion(e, s);
    public override bool ReplacesDiscardFromPlay(GameEngine e, GameState s, string id, string card)
    {
        if (!s.Zones[Zone.Allies].Contains(id) || !s.Cards[id].Ready || s.Player.Form != Form.Hero || !Controls(s, id)) return false;
        Exhaust(s, id); Emit(s, "Interrupt", $"Pinpoint shuffles {e.Definition(s, card).Name} into its owner's deck.", id, card);
        return true;
    }
}
