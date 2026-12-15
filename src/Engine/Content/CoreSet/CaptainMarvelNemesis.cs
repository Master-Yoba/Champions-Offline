using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

[Card(Code)]
internal sealed class ThePsycheMagnitron : CardScript
{
    public const string Code = "01176";
    public override int InitialThreatPerPlayer => 1;
}

[Card("01177")]
internal sealed class YonRogg : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != id) yield break;
        var scheme = s.Zones[Zone.SideSchemes].FirstOrDefault(x => s.Cards[x].DefinitionId == ThePsycheMagnitron.Code);
        if (scheme is not null) yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.AddThreat, id, scheme, 1)]);
    }
}

[Card("01178")]
internal sealed class KreeManipulator : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.EnemyId == s.Villain.CardId && a.Attack && a.DefenderId is null) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
    }
}

[Card("01179")]
internal sealed class YonRoggsTreason : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        // Printed energy resources: wild is not an energy icon for this discard effect.
        var cards = s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Resources.Any(r => r.Symbol == "Energy")).ToList();
        foreach (var card in cards) { Move(s, card, Zone.PlayerDiscard); Emit(s, "Discard", "Yon-Rogg's Treason discarded " + e.Definition(s, card).Name + ".", id, card); }
        if (cards.Count == 0) e.Surge(s, id);
    }
}
