using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Ironheart;

// Ironheart's nemesis set (Rule by Force, Lucia von Bardas, Cyborg Tech, Political Retribution) and the Zzzax modular set
// (Feedback Loop, Zzzax, Haywire, Air Static, Zzzap!), which count [energy] resources: each icon, in hand as Haywire may
// convert them (GameEngine.HandResources), and printed on the cards a player controls.
internal static class Bardas
{
    public const string Lucia = "29030", RuleByForce = "29029";
    public static string? InPlay(GameState s, string code) =>
        s.Zones[Zone.Minions].Concat(s.Zones[Zone.SideSchemes]).FirstOrDefault(c => s.Cards[c].DefinitionId == code);
}
internal static class Static
{
    public static IEnumerable<string> Controlled(GameState s) =>
        s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c));
    public static int OnCards(GameEngine e, GameState s) => Controlled(s).Sum(c => e.Definition(s, c).Resources.Where(r => r.Symbol == "Energy").Sum(r => r.Amount));
    public static int InHand(GameEngine e, GameState s) => s.Zones[Zone.Hand].Sum(c => e.HandResources(s, c).Where(r => r.Symbol == "Energy").Sum(r => r.Amount));
    public static List<string> PrintedEnergy(GameEngine e, GameState s) => Controlled(s).Where(c => e.Definition(s, c).Resources.Any(r => r.Symbol == "Energy")).ToList();
    // "Hero Action: choose to either discard a card you control with a printed [energy] resource or take 2 indirect damage →
    // discard this card" (Haywire, Air Static).
    public static void Remove(GameEngine e, GameState s, string id)
    {
        var options = PrintedEnergy(e, s).Select(c => (c, "Discard " + e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "cost") })).ToList();
        options.Add(("indirect", "Take 2 indirect damage", [new(EffectKind.IndirectDamage, id, Amount: 2), new(EffectKind.Chosen, id, Detail: "cost")]));
        e.Pause(s, id, e.Definition(s, id).Name + ": discard a card with a printed [energy] resource, or take 2 indirect damage.", options);
    }
    public static void Paid(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } card && PrintedEnergy(e, s).Contains(card)) e.Discard(s, card);
        if (s.Cards[effect.SourceId].Zone is Zone.Attachments or Zone.Environments) e.Discard(s, effect.SourceId);
    }
}
// Rule by Force. While Lucia von Bardas is in play, this card gains a hazard icon; while she is not, an acceleration icon.
[Card(Bardas.RuleByForce)]
internal sealed class RuleByForce : CardScript
{
    static bool Active(GameState s, string id) => s.Zones[Zone.SideSchemes].Contains(id);
    public override int HazardIconsGranted(GameEngine e, GameState s, string id) => Active(s, id) && Bardas.InPlay(s, Bardas.Lucia) is not null ? 1 : 0;
    public override int AccelerationIcons(GameEngine e, GameState s, string id) => Active(s, id) && Bardas.InPlay(s, Bardas.Lucia) is null ? 1 : 0;
}
// Lucia von Bardas. While she has a tough status card, she gets +1 SCH and +1 ATK. Forced Response: after the villain phase
// ends, give her a tough status card.
[Card(Bardas.Lucia)]
internal sealed class LuciaVonBardas : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat is Stat.Scheme or Stat.Attack && s.Zones[Zone.Minions].Contains(source) && s.Cards[source].Status.Tough > 0 ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.RoundEnded && s.Zones[Zone.Minions].Contains(id) && s.Cards[id].Status.Tough == 0)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { if (s.Zones[Zone.Minions].Contains(id) && e.GiveTough(s, id)) Emit(s, "Status", "Lucia von Bardas gets a tough status card.", id); });
    }
}
// Cyborg Tech (+1 ATK, printed). Attach to the minion with the most traits; if you cannot, it gains surge. Attached minion gets
// +3 hit points and gains retaliate 1. [star] Boost: deal this card to yourself as a facedown encounter card.
[Card("29031")]
internal sealed class CyborgTech : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var minions = s.Zones[Zone.Minions].ToList();
        if (minions.Count == 0) return [];
        var most = minions.Max(m => e.Traits(s, m).Count());
        return minions.Where(m => e.Traits(s, m).Count() == most).ToList();
    }
    static bool On(GameState s, string source, string target) => s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.HitPoints && On(s, source, target) ? 3 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Retaliate && On(s, source, target) ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].Zone != Zone.Boost) return;
        Move(s, id, Zone.DealtEncounter); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id };
        Emit(s, "Deal", "Cyborg Tech is dealt to you facedown.", id);
    }
}
// Political Retribution. When Revealed: if Lucia von Bardas is in play, she schemes. If Rule by Force is in play, place 3
// threat on it. If neither is in play, this card gains surge.
[Card("29032")]
internal sealed class PoliticalRetribution : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var lucia = Bardas.InPlay(s, Bardas.Lucia); var scheme = Bardas.InPlay(s, Bardas.RuleByForce);
        if (lucia is null && scheme is null) { e.Surge(s, id); return; }
        if (scheme is not null) e.Prepend(s, new Effect(EffectKind.AddThreat, id, scheme, 3));
        if (lucia is not null) e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(GameEngine.EngagedPlayer(s, lucia)), new Effect(EffectKind.Activate, lucia, id, Detail: "scheme"))]);
    }
}
// Feedback Loop. When Revealed: each player places threat here equal to the [energy] resources in their hand and on cards
// they control.
[Card("29036")]
internal sealed class FeedbackLoop : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var total = GameEngine.PlayerOrder(s).Sum(p => AsPlayer(s, s.Players.IndexOf(p), () => Static.InHand(e, s) + Static.OnCards(e, s)));
        if (total > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, total));
        Emit(s, "Threat", $"Feedback Loop: {total} threat from the players' [energy] resources.", id);
    }
}
// Zzzax. [star] He gets +X ATK and +X hit points, X being the [energy] resources on cards the engaged player controls. [star]
// Boost: if you have at least 2 [energy] resources in your hand, put Zzzax into play engaged with you.
[Card("29037")]
internal sealed class Zzzax : CardScript
{
    static int X(GameEngine e, GameState s, string id) => GameEngine.AsEngagedPlayer(s, id, () => Static.OnCards(e, s));
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat is Stat.Attack or Stat.HitPoints && s.Zones[Zone.Minions].Contains(source) ? X(e, s, source) : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].Zone != Zone.Boost || Static.InHand(e, s) < 2) return;
        e.PutMinionIntoPlay(s, id);
    }
}
// Haywire. Attach to your identity. Treat the printed resource of each card in your hand as if it were [energy]. Hero Action:
// discard a card you control with a printed [energy] resource or take 2 indirect damage → discard this card.
[Card("29038")]
internal sealed class Haywire : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override string? HandResourceSymbol(GameEngine e, GameState s, string id) => s.Zones[Zone.Attachments].Contains(id) ? "Energy" : null;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard Haywire";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) => Static.Remove(e, s, id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "cost") Static.Paid(e, s, effect); }
}
// Air Static. Forced Interrupt: when the villain phase begins, deal 2 indirect damage to each player with an [energy] resource
// in their hand and/or on a card they control. Hero Action: discard a card you control with a printed [energy] resource or
// take 2 indirect damage → discard this card.
[Card("29039")]
internal sealed class AirStatic : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.VillainPhaseBegan || !s.Zones[Zone.Environments].Contains(id)) yield break;
        var hit = GameEngine.PlayerOrder(s).Select(p => s.Players.IndexOf(p)).Where(p => AsPlayer(s, p, () => Static.InHand(e, s) + Static.OnCards(e, s)) > 0).ToList();
        if (hit.Count > 0)
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [.. hit.SelectMany(p => GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.IndirectDamage, id, Amount: 2)))]);
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Environments].Contains(id);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard Air Static";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) => Static.Remove(e, s, id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "cost") Static.Paid(e, s, effect); }
}
// Zzzap!. When Revealed: take indirect damage equal to the [energy] resources in your hand. If your identity was dealt 1 or
// fewer damage this way, this card gains surge.
[Card("29040")]
internal sealed class Zzzap : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var x = Static.InHand(e, s);
        if (x == 0) { e.Surge(s, id); return; }
        e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: x), new Effect(EffectKind.Chosen, id, Amount: s.Player.Health, Detail: "check"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "check" && effect.Amount - s.Player.Health <= 1) e.Surge(s, effect.SourceId);
    }
}
