using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56023")]
internal sealed class InTooDeep : CoreSet.ObligationCard
{
    protected override string ConsequenceLabel => "Activate each engaged minion. If none activate, gain surge.";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        var minions = s.Zones[Zone.Minions].Where(c => GameEngine.EngagedPlayer(s, c) == s.Player).ToList();
        if (minions.Count == 0) e.Surge(s, id);
        else e.Prepend(s, [.. minions.Select(m => new Effect(EffectKind.Activate, m, id, Detail: "normal"))]);
    }
}

[Card("56025")]
internal sealed class CriminalUnderworld : CardScript
{
    internal static string? Scheme(GameState s) =>
        s.Zones[Zone.SideSchemes].FirstOrDefault(c => s.Cards[c].DefinitionId == "56025");
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) =>
        s.Zones[Zone.Minions].Contains(target) && e.HasTrait(s, target, "Criminal");
}

[Card("56024", "56028")]
internal sealed class CriminalAttack : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != id || CriminalUnderworld.Scheme(s) is not {} scheme) yield break;
        if (s.Cards[id].DefinitionId == "56024")
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.AddThreat, id, scheme, 1)]);
    }
    public override void AfterAttacking(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId != "56028" || CriminalUnderworld.Scheme(s) is not {} scheme) return;
        e.Prepend(s, [.. a.Damaged.Select(_ => new Effect(EffectKind.AddThreat, id, scheme, 2))]);
    }
}

[Card("56026")]
internal sealed class HoodsMantle : MadTitansShadow.BasicAttackDiscard
{
    protected override string Symbols => "Energy,Physical";
    public override string AttachmentTarget(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == "56024") ?? s.Villain.CardId;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.AttachEncounterCard(s, id, AttachmentTarget(e, s, id));
}

[Card("56027")]
internal sealed class MadameMasque : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (CriminalUnderworld.Scheme(s) is {} scheme)
        {
            e.Prepend(s, new Effect(EffectKind.AddThreat, id, scheme, 2));
            return;
        }
        var card = new[] { Zone.SetAside, Zone.EncounterDiscard, Zone.EncounterDeck }
            .SelectMany(z => s.Zones[z]).FirstOrDefault(c => s.Cards[c].DefinitionId == "56025");
        if (card == null) return;
        var deck = s.Cards[card].Zone == Zone.EncounterDeck;
        Move(s, card, Zone.Resolving);
        if (deck) e.ShufflePile(s, s.Villain.Pile);
        e.Prepend(s, new Effect(EffectKind.RevealCard, card));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (CriminalUnderworld.Scheme(s) is {} scheme) e.Prepend(s, new Effect(EffectKind.AddThreat, id, scheme, 2));
        else a.Amount += 2;
    }
}
