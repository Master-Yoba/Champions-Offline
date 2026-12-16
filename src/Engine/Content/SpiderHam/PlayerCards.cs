using MarvelChampions.Local.Engine.Content.SinisterMotives;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SpiderHam;

// The Spider-Ham pack's aspect and basic cards (C13.3): Justice and basic Web-Warrior cards. Great Responsibility, Making an
// Entrance, One Way or Another, Followed, Team-Building Exercise and Web of Life and Destiny are reprints (their originals'
// scripts).
internal static class Webs
{
    // A [[Web-Warrior]] card you control other than `except` (Lady Spider: "another").
    public static bool AnotherWebWarrior(GameEngine e, GameState s, string except) => Box.Yours(s).Any(c => c != except && Box.WebWarrior(e, s, c));
    public static int Threat(GameState s, string scheme) => GameEngine.MainSchemeOf(s, scheme) is { } main ? main.Threat : s.Cards[scheme].Counters.GetValueOrDefault("threat");
    // "Remove an equal amount of threat from a different scheme" (Lady Spider, Overwatch): the schemes you may remove threat
    // from now, other than `from`, each with its choice.
    public static List<(string, string, List<Effect>)> Elsewhere(GameEngine e, GameState s, string id, string from, int amount, string detail) =>
        [.. e.SchemeTargets(s, id).Where(t => t != from).Select(t => (t, $"Remove {amount} threat from {e.TargetName(s, t)}", new List<Effect> { new(EffectKind.Chosen, id, t, amount, Detail: detail) })),
         ("pass", "Pass", [])];
}
// Lady Spider. [star] Response: after Lady Spider thwarts and removes threat from a scheme, if you control another
// [[Web-Warrior]] card, remove an equal amount of threat from a different scheme.
[Card("30012")]
internal sealed class LadySpider : CardScript
{
    const string Removed = "internal:thwart-removed";
    public override void ThreatThwarted(GameEngine e, GameState s, string id, string source, string scheme, int removed)
    {
        if (source == id) s.Cards[id].Counters[Removed] = removed;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyThwarted && ev.SourceId == id && ev.TargetId is { } scheme)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, scheme, Detail: "thwarted")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "thwarted")
        {
            if (!s.Cards[id].Counters.Remove(Removed, out var removed) || removed == 0 || !Webs.AnotherWebWarrior(e, s, id)) return;
            var choices = Webs.Elsewhere(e, s, id, effect.TargetId!, removed, "remove");
            if (choices.Count > 1) e.Pause(s, id, $"Lady Spider: remove {removed} threat from a different scheme?", choices);
        }
        else if (effect.Detail == "remove" && e.SchemeTargets(s, id).Contains(effect.TargetId!)) e.RemoveSchemeThreat(s, effect.TargetId!, effect.Amount, id);
    }
}
// Spider-Man (Pavitr Prabhakar). Response: after Spider-Man enters play, remove 1 threat from a scheme for each
// [[Web-Warrior]] card you control (including Spider-Man).
[Card("30013")]
internal sealed class SpiderManPavitr : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id) && e.SchemeTargets(s, id).Count > 0)
            yield return new(id, AbilityType.Response, Offer: ("Spider-Man: remove threat from a scheme?", "use", "Remove threat"), Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var amount = Box.WebWarriors(e, s);
        if (effect.Detail == "choose" && amount > 0 && e.SchemeTargets(s, id).Count > 0)
            e.Pause(s, id, $"Spider-Man: remove {amount} threat from a scheme.", e.SchemeTargets(s, id).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.RemoveThreat, id, t, amount) })).ToList());
    }
}
// Even the Odds. Requirement ([energy]). Hero Action (thwart): remove 1[per_hero] threat from each side scheme. Deal 1 damage to
// the villain for each side scheme defeated this way.
[Card("30014")]
internal sealed class EvenTheOdds : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Sting.Confused(s, id)) s.Queue.Add(new(EffectKind.Chosen, id, Detail: "odds"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail != "odds") return;
        var amount = GameEngine.PlayerCount(s); var defeated = 0;
        foreach (var scheme in e.SchemeTargets(s, id).Where(t => s.Zones[Zone.SideSchemes].Contains(t)).ToList())
        {
            if (e.RemoveSchemeThreat(s, scheme, amount, id) > 0 && Webs.Threat(s, scheme) == 0 && s.Queue.Any(q => q.Kind == EffectKind.DefeatScheme && q.TargetId == scheme)) defeated++;
        }
        if (defeated > 0 && GameEngine.VillainsInPlay(s).Any())
        {
            s.Queue.Add(new(EffectKind.Damage, id, s.Villain.CardId, defeated, Detail: "damage"));
            Emit(s, "Damage", $"Even the Odds: {defeated} side scheme(s) defeated, {defeated} damage to the villain.", id);
        }
    }
}
// Overwatch. Attach to a scheme. Max 1 per scheme. Hero Interrupt: when any amount of threat is removed from attached scheme by
// a thwart, discard this card → remove an equal amount of threat from a different scheme. One instance of removal at a time
// (FFG ruling, November 2024); a confused hero's thwart is not one (FFG ruling, May 2023).
[Card("30019", "40055")]
internal sealed class Overwatch : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]).Where(t => !s.Zones[Zone.Upgrades].Any(a => a != id && s.Cards[a].AttachedTo == t && e.Definition(s, a).Name == e.Definition(s, id).Name)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override void ThreatThwarted(GameEngine e, GameState s, string id, string source, string scheme, int removed)
    {
        if (s.Cards[id].AttachedTo == scheme && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Player.Form == Form.Hero && e.SchemeTargets(s, id).Any(t => t != scheme))
            e.Prepend(s, new Effect(EffectKind.Chosen, id, scheme, removed, Detail: "offer"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "offer" && s.Zones[Zone.Upgrades].Contains(id))
        {
            var choices = Webs.Elsewhere(e, s, id, effect.TargetId!, effect.Amount, "remove");
            if (choices.Count > 1) e.Pause(s, id, $"Overwatch: discard it to remove {effect.Amount} threat from a different scheme?", choices);
        }
        else if (effect.Detail == "remove" && s.Zones[Zone.Upgrades].Contains(id) && e.SchemeTargets(s, id).Contains(effect.TargetId!))
        {
            e.Discard(s, id);
            e.RemoveSchemeThreat(s, effect.TargetId!, effect.Amount, id);
        }
    }
}
// Scarlet Spider. Play only if you control a [[Web-Warrior]] card. Interrupt: when you would reveal an encounter card, name a
// card type, then look at that card. If that card is of the named type, deal 1 damage to Scarlet Spider and draw 1 card.
[Card("30020")]
internal sealed class ScarletSpider : CardScript
{
    static readonly (string Type, string Label)[] Types = [("treachery", "Treachery"), ("minion", "Minion"), ("attachment", "Attachment"), ("side_scheme", "Side scheme"), ("environment", "Environment"), ("obligation", "Obligation")];
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Box.Yours(s).Any(c => Box.WebWarrior(e, s, c));
    public override bool BeforeEncounterReveal(GameEngine e, GameState s, string id, string card)
    {
        if (!s.Zones[Zone.Allies].Contains(id) || !Controls(s, id)) return false;
        e.Pause(s, id, "Scarlet Spider: name a card type before you reveal the encounter card?",
            [.. Types.Select(x => (x.Type, x.Label, new List<Effect> { new(EffectKind.Chosen, id, card, Detail: "named:" + x.Type) })), ("pass", "Pass", [])]);
        return true;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail?.StartsWith("named:", StringComparison.Ordinal) != true) return;
        var named = effect.Detail[6..]; var card = effect.TargetId!;
        Emit(s, "Look", $"Scarlet Spider names {Types.First(x => x.Type == named).Label.ToLowerInvariant()}: the card is {e.Definition(s, card).Name}.", id, card);
        if (e.Definition(s, card).Type != named || !s.Zones[Zone.Allies].Contains(id)) return;
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, id, 1), new Effect(EffectKind.Draw, id, Amount: 1));
    }
}
// SP//dr. Play only if you control a [[Web-Warrior]] card. When Defeated: add SP//dr to your hand if she was defeated by taking
// excess consequential damage: damage beyond her remaining hit points (FFG ruling, January 2025).
[Card("30021")]
internal sealed class SpdrAlly : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Box.Yours(s).Any(c => Box.WebWarrior(e, s, c));
    public override void WhenDefeated(GameEngine e, GameState s, string id, bool excessConsequential)
    {
        if (!excessConsequential) return;
        Move(s, id, Zone.Hand); Emit(s, "ReturnCard", "SP//dr returns to your hand: excess consequential damage defeated her.", id);
    }
}
// Warrior of the Great Web. Attach to a character with "Spider" in its title. Max 1 per character. Attached character gains the
// [[Web-Warrior]] trait. Response: after a [[Web-Warrior]] ally leaves play, attached character gets +1 ATK until the end of the
// phase (in alter-ego form too, for after a change to hero form: FFG ruling, April 2025).
[Card("30029")]
internal sealed class WarriorOfTheGreatWeb : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Where(c => e.DisplayName(s, c).Contains("Spider", StringComparison.Ordinal)
            && !s.Zones[Zone.Upgrades].Any(a => a != id && s.Cards[a].AttachedTo == c && e.Definition(s, a).Name == e.Definition(s, id).Name)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Zones[Zone.Upgrades].Contains(source) && s.Cards[source].AttachedTo == target ? ["Web-Warrior"] : [];
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AllyLeftPlay || !s.Zones[Zone.Upgrades].Contains(id) || !Controls(s, id) || s.Cards[id].AttachedTo is not { } host
            || ev.SourceId is not { } ally || !Box.WebWarrior(e, s, ally)) yield break;
        yield return new(id, AbilityType.Response, Offer: ($"Warrior of the Great Web: {e.TargetName(s, host)} gets +1 ATK this phase?", "use", "+1 ATK this phase"),
            Effects: [new(EffectKind.Chosen, id, host, Detail: "attack")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "attack" || s.Cards[effect.SourceId].AttachedTo != effect.TargetId) return;
        GameEngine.AddLastingEffect(s, new(LastingKind.StatModifier, effect.SourceId, 1, Expiry.EndOfPhase, effect.TargetId, Stat.Attack));
        Emit(s, "Lasting", $"Warrior of the Great Web: {e.TargetName(s, effect.TargetId!)} gets +1 ATK until the end of the phase.", effect.SourceId, effect.TargetId);
    }
}
