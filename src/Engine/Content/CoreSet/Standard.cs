namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Standard encounter set (Core Set, set standard).

[Card("01186")]
internal sealed class Advance : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "scheme"));
}

[Card("01187")] internal sealed class Assault() : VillainAttackTreachery("attack");

[Card("01188")]
internal sealed class CaughtOffGuard : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        // Permanent cards cannot leave play (RR Permanent), so they are not choices: the campaign's condition upgrades.
        var targets = s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(t => !e.Definition(s, t).Rules.Has(Keyword.Permanent)).ToList();
        if (targets.Count == 0) e.Surge(s, id);
        else e.Pause(s, id, "Caught Off Guard: discard an upgrade or support.", targets.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Discard, id, t) })).ToList());
    }
}

[Card("01189","02039")]
internal sealed class GangUp : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo) e.Surge(s, id);
        else e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"), new Effect(EffectKind.Chosen,id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        // Finish the villain attack before determining which minions are engaged.
        e.Prepend(s,s.Zones[Zone.Minions].Where(m=>GameEngine.EngagedWithYou(s,m))
            .Select(m=>new Effect(EffectKind.Activate,m,effect.SourceId,Detail:"attack")).ToArray());
    }
}

[Card("01190", "24053")]
internal sealed class ShadowOfThePast : CardScript
{
    // When Revealed: reveal your set-aside nemesis minion and put it into play engaged with you.
    // Reveal your set-aside nemesis side scheme and put it into play. Shuffle the rest of your
    // nemesis set into the encounter deck. If no nemesis minion was revealed, this card gains surge.
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var nemesis = s.Zones[Zone.SetAside].Where(x => e.Definition(s, x).SetCode == e.Identity(s).NemesisSet).ToList();
        var minion = nemesis.FirstOrDefault(x => e.Definition(s, x).Type == "minion");
        // A nemesis minion matching a unique card in play (Black Widow's Taskmaster against the villain Taskmaster) cannot
        // enter: it is discarded and you are dealt a facedown encounter card (FFG ruling, December 2025, replacing the Rise
        // of Red Skull rulebook's "stays set aside"); this card then gains no surge (FFG ruling, September 25, 2026).
        var blocked = minion is not null && e.MatchesUniqueInPlay(s, minion) ? minion : null;
        if (blocked is not null) { e.UniqueClash(s, blocked); minion = null; }
        var side = nemesis.FirstOrDefault(x => e.Definition(s, x).Type == "side_scheme");
        var quickstrike = minion is not null && e.HasKeyword(s, minion, Keyword.Quickstrike);
        // Complete the parent revelation before its resulting Quickstrike decision.
        // Both nemesis cards and the captured hand card are visible at that boundary.
        if (minion is not null) e.RevealEffects(s, minion, deferQuickstrike: true); else if (blocked is null) e.Surge(s, id);
        // Each copy of the nemesis minion is one (Venom rulesheet: all set-aside Enraged Symbiotes enter play).
        if (minion is not null)
            foreach (var copy in nemesis.Where(x => x != minion && s.Cards[x].DefinitionId == s.Cards[minion].DefinitionId && s.Zones[Zone.SetAside].Contains(x)).ToList())
                e.RevealEffects(s, copy, deferQuickstrike: true);
        if (side is not null) e.RevealEffects(s, side);
        e.ShuffleNemesis(s);
        s.Cards[id].Counters.Remove("dealt-reveal"); e.Discard(s, id);
        if (quickstrike && s.Player.Form == Form.Hero)
        {
            for (var i = 0; i < s.Queue.Count; i++) if (s.Queue[i].Kind == EffectKind.FinishReveal && s.Queue[i].SourceId == id) s.Queue[i] = s.Queue[i] with { Detail = "without-art" };
            e.Prepend(s, new Effect(EffectKind.Activate, minion!, id, Detail: "quickstrike"));
        }
    }
}
