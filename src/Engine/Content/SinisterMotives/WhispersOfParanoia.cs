using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// The Whispers of Paranoia modular set (Sinister Motives; recommended with Mysterio).

internal static class Paranoia
{
    // "Search the encounter deck, discard pile, and set-aside area for your nemesis [type], then reveal it" (shuffle): the
    // card revealed, or null. A nemesis card already in play is not found (FFG ruling, January 2025: Analysis Paralysis).
    public static string? RevealNemesis(GameEngine e, GameState s, string type, string source)
    {
        var set = e.Identity(s).NemesisSet;
        var found = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c => e.Definition(s, c) is var d && d.Type == type && d.SetCode == set);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        if (found is null) { Emit(s, "Search", $"{e.Definition(s, source).Name} finds no nemesis {type.Replace('_', ' ')}.", source); return null; }
        Move(s, found, Zone.Resolving);
        Emit(s, "Search", $"{e.Definition(s, source).Name} reveals {e.Definition(s, found).Name}.", source, found);
        e.RevealEffects(s, found);
        return found;
    }
    public static bool PersonaOrAlly(GameEngine e, GameState s, string card) =>
        s.Zones[Zone.Allies].Contains(card) || s.Zones[Zone.Supports].Contains(card) && e.HasTrait(s, card, "Persona");
}
// Delusion of Collusion. Attach to your identity. You cannot ready allies or Persona supports you control. Alter-Ego Action:
// discard an ally or Persona support you control → discard this card. [star] Boost: if any ally is defeated by this attack,
// take indirect damage equal to that ally's printed cost.
[Card("27170")]
internal sealed class DelusionOfCollusion : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override bool BlocksReadying(GameState s, string id, string target)
    {
        if (!s.Zones[Zone.Attachments].Contains(id) || s.Cards[id].AttachedTo is not { } identity || !s.Cards.TryGetValue(target, out var card)) return false;
        var owner = s.Players.FirstOrDefault(p => p.IdentityId == identity);
        if (owner is null || (card.ControllerId ?? card.OwnerId) != owner.Id) return false;
        return card.Zone == Zone.Allies || card.Zone == Zone.Supports && GameEngine.Printed(card.DefinitionId) is { } d && d.Traits.Contains("Persona");
    }
    List<string> Discardable(GameEngine e, GameState s) => s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Where(c => Controls(s, c) && Paranoia.PersonaOrAlly(e, s, c)).ToList();
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId && Discardable(e, s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Delusion of Collusion: discard an ally or Persona support you control.", Discardable(e, s).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard") })).ToList());
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard an ally or Persona support: discard Delusion of Collusion";
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "discard") { base.HandleEffect(e, s, effect); return; }
        if (effect.TargetId is not { } card || !Paranoia.PersonaOrAlly(e, s, card) || !s.Zones[Zone.Attachments].Contains(effect.SourceId)) return;
        e.Discard(s, card); e.Discard(s, effect.SourceId);
        Emit(s, "Discard", $"Delusion of Collusion is discarded with {e.Definition(s, card).Name}.", effect.SourceId, card);
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (!asBoost || !a.Attack || a.Damaged.FirstOrDefault(c => s.Cards.TryGetValue(c, out var card) && e.Definition(s, c).Type == "ally" && card.Zone != Zone.Allies) is not { } ally) return;
        var cost = Math.Max(0, GameEngine.Printed(s.Cards[ally].DefinitionId)?.Cost ?? 0);
        if (cost > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: cost));
    }
}
// Manipulated Mind. When Revealed: attach to the ally you control with the lowest cost; attached ally engages its controller
// (RR v1.5 erratum). Otherwise, this card gains surge. Treat attached ally as a minion with a blank text box (except for
// traits); its SCH is its printed THW and it takes no consequential damage. It counts toward no ally limit (FFG ruling,
// December 2023). The card stays its owner's (a CardInstance.MinionSourceId role, as Fallen Warrior's).
[Card("27171")]
internal sealed class ManipulatedMind : CardScript
{
    public override bool RevealsOwnHost => true;
    public override CardDefinition? MinionDefinition(CardDefinition printed) => printed with
    {
        Type = "minion", Text = "", Scheme = printed.Thwart, Thwart = 0, Printed = null, Resources = [], Boost = 0, BoostStar = false,
        AttackConsequence = 0, ThwartConsequence = 0, Cost = 0, HealthPerHero = false
    };
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var allies = s.Zones[Zone.Allies].Where(c => Controls(s, c)).ToList();
        if (allies.Count == 0) { e.Surge(s, id); Move(s, id, Zone.EncounterDiscard); Emit(s, "Attach", "Manipulated Mind: you control no ally.", id); return; }
        var lowest = allies.Min(c => e.Definition(s, c).Cost);
        var tied = allies.Where(c => e.Definition(s, c).Cost == lowest).ToList();
        if (tied.Count == 1) { Turn(e, s, id, tied[0]); return; }
        e.Pause(s, id, "Manipulated Mind: choose your ally with the lowest cost.", tied.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "ally") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "ally" && effect.TargetId is { } ally && s.Zones[Zone.Allies].Contains(ally) && s.Cards[effect.SourceId].Zone == Zone.Resolving) Turn(e, s, effect.SourceId, ally);
        else if (effect.Detail != "ally") base.HandleEffect(e, s, effect);
    }
    static void Turn(GameEngine e, GameState s, string id, string ally)
    {
        var name = e.Definition(s, ally).Name;
        foreach (var upgrade in s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Attachments]).Where(c => s.Cards[c].AttachedTo == ally).ToList()) e.Discard(s, upgrade);
        Move(s, ally, Zone.Minions);
        s.Cards[ally] = s.Cards[ally] with { AssignedTo = s.Player.Id };
        s.Cards[ally].Counters.Clear(); s.Cards[ally].Ready = true; s.Cards[ally].AttachedTo = null;
        Move(s, id, Zone.Attachments); s.Cards[id].AttachedTo = ally; s.Cards[ally].MinionSourceId = id;
        Emit(s, "Minion", $"Manipulated Mind: {name} becomes a minion engaged with {e.DisplayName(s, s.Player.IdentityId)}.", ally);
    }
}
// Old Grudge. Attached minion gets +1 hit point. When Revealed: search the encounter deck, discard pile and set-aside area for
// your nemesis minion, reveal it and attach Old Grudge to it (shuffle); none found, it is discarded. [star] Boost: deal 1
// damage to each character you control.
[Card("27172")]
internal sealed class OldGrudge : CardScript
{
    public override bool RevealsOwnHost => true;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Paranoia.RevealNemesis(e, s, "minion", id) is { } minion && s.Zones[Zone.Minions].Contains(minion)) { e.AttachEncounterCard(s, id, minion); return; }
        Move(s, id, Zone.EncounterDiscard);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, [.. s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1))]);
}
// Analysis Paralysis (amplify). When Revealed: search the encounter deck, discard pile and set-aside area for your nemesis side
// scheme and reveal it; place X additional threat here, X the threat on that side scheme (0 if it was already in play).
[Card("27173")]
internal sealed class AnalysisParalysis : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (Paranoia.RevealNemesis(e, s, "side_scheme", id) is { } scheme && s.Zones[Zone.SideSchemes].Contains(scheme))
            s.Cards[id].Counters["threat"] += s.Cards[scheme].Counters.GetValueOrDefault("threat");
    }
}
