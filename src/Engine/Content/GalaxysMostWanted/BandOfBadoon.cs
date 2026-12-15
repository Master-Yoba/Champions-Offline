using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// The Band of Badoon modular set (Brotherhood of Badoon's recommended set). "This card gets +2 boost icons for this
// activation" adds to the activation's total as the boost ability resolves.

// Forced Response: after Badoon Assassin engages your hero, it attacks you with +2 ATK. Boost: if this activation is an
// attack, this attack gains overkill, piercing, and ranged.
[Card("16117")]
internal sealed class BadoonAssassin : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Minions].Contains(id) && GameEngine.EngagedWithYou(s, id) && s.Player.Form == Form.Hero)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Activate, id, id, 2, Detail: "attack")]);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (!a.Attack) return;
        a.Overkill = a.Piercing = a.Ranged = true;
        Emit(s, "Boost", "Badoon Assassin: the attack gains overkill, piercing and ranged.", id);
    }
}
// Forced Response: after Badoon Grunt engages you, if there are no other minions engaged with you, deal yourself 1 facedown
// encounter card. Boost: put Badoon Grunt into play engaged with you.
[Card("16118")]
internal sealed class BadoonGrunt : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Minions].Contains(id) && GameEngine.EngagedWithYou(s, id)
            && !s.Zones[Zone.Minions].Any(m => m != id && GameEngine.EngagedPlayer(s, m) == s.Player))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.DealEncounter(s));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
}
// Patrol. Boost: if this activation is a scheme, this card gets +2 boost icons for this activation.
[Card("16119")]
internal sealed class BadoonLieutenant : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (!a.Attack) BoostBonus.Add(s, id, a, 2); }
}
// Retaliate 1. Boost: give the villain a tough status card. If the villain already has one, this card gets +2 boost icons.
[Card("16120")]
internal sealed class BadoonSentry : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var status = e.EnemyStatus(s, s.Villain.CardId);
        if (status.Tough > 0) BoostBonus.Add(s, id, a, 2);
        else { status.Tough = 1; Emit(s, "Status", "Badoon Sentry: the villain is tough.", s.Villain.CardId); }
    }
}
// Badoon Warlord's attacks gain overkill. Boost: if this activation is an attack, this card gets +2 boost icons.
[Card("16121")]
internal sealed class BadoonWarlord : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Overkill && source == target && s.Zones[Zone.Minions].Contains(source) ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (a.Attack) BoostBonus.Add(s, id, a, 2); }
}
internal static class BoostBonus
{
    public static void Add(GameState s, string id, Activation a, int icons)
    {
        a.Amount += icons;
        Emit(s, "Boost", $"+{icons} boost icons for this activation.", id);
    }
}
