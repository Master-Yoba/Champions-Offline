using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

internal abstract class CivilWarLeader : CardScript
{
    protected static bool FinalStage(GameEngine e, GameState s, string id)
    {
        if (e.Definition(s, id).Stage is not ("II" or "IV")) return false;
        GameEngine.AddLastingEffect(s, new(LastingKind.Ability, id, 1, Expiry.EndOfPhase, id));
        GameEngine.EachPlayer(s, id, () => e.DealEncounter(s));
        return true;
    }
    public override bool PreventsDamage(GameEngine e, GameState s, string id, string source) =>
        s.LastingEffects.Any(x => x.SourceId == id && x.TargetId == id && x.Until == Expiry.EndOfPhase);
    public override int ActivationAttackBonus(GameEngine e, GameState s, string id) =>
        s.Cards[s.MainScheme.CardId].DefinitionId is "56142b" or "57006b" ? s.Activation?.DefenderId == null ? 2 : 1 : 0;
}

[Card("56059", "56060", "56061", "56062", "56072")]
internal sealed class IronMan : CivilWarLeader
{
    internal static int Tech(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Attachments].Count(c => s.Cards[c].AttachedTo == id && e.HasTrait(s, c, "Tech"));
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Scheme && source == target ? Math.Min(3, Tech(e, s, source)) : 0;
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (FinalStage(e, s, id)) return;
        if (s.Phase == Phase.Mulligan) s.Cards[id].Counters[GameEngine.RevealAfterMulligan] = 1;
        else Search(e, s, id, false);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Search(e, s, effect.SourceId, true);
    static void Search(GameEngine e, GameState s, string id, bool discard)
    {
        var options = s.Zones[Zone.EncounterDeck].Concat(discard ? s.Zones[Zone.EncounterDiscard] : [])
            .Where(c => e.Definition(s, c) is { SetCode: "iron_man_leader", Type: "attachment" })
            .DistinctBy(c => s.Cards[c].DefinitionId)
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.RevealCard, c) })).ToList();
        e.ShufflePile(s, s.Villain.Pile);
        if (options.Count > 0) e.Pause(s, id, "Choose an Iron Man attachment to reveal.", options);
    }
    public override void OnAttachmentRevealed(GameEngine e, GameState s, string id, string card)
    {
        if (s.Cards[card].DefinitionId is "56067" or "56068") e.GiveTough(s, id);
    }
}

[Card("56065", "56066")]
internal class LeaderGear : MadTitansShadow.BasicAttackDiscard
{
    protected override string Symbols => "Energy,Physical";
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (BoostRevealsCard) e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    }
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        On(s, source, target) && s.Cards[source].DefinitionId == "56066" ? ["Aerial"] : [];
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        On(s, source, target) && (s.Cards[source].DefinitionId, keyword) is ("56065", Keyword.Ranged)
            or ("56067" or "56099" or "56144", Keyword.Stalwart) or ("56068", Keyword.Retaliate) ? 1 : 0;
}

[Card("56067", "56068")]
internal sealed class IronManDefense : LeaderGear
{
    protected override string Symbols => "Mental,Physical";
    public override bool BoostRevealsCard => false;
}

[Card("56099", "56144")]
internal sealed class LeaderHelmet : LeaderGear
{
    public override int WindowAbilityCost => 3;
    public override string WindowAbilityRequiredSymbol => "Same";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && s.Player.Form == Form.Hero &&
        On(s, id, w.TargetId) && e.CanPaySame(s, 3);
    public override CardPresentation Presentation => new(OfferDescription: "Spend three resources of the same type to discard this card.");
}

[Card("56069", "56100")]
internal class DefensiveAttachment : CardScript
{
    public override int AttackDamageInterruptReduction(GameEngine e, GameState s, string id, string target, int amount)
    {
        if (s.Cards[id].DefinitionId != "56100" || s.Cards[id].AttachedTo != target || amount <= 3) return 0;
        e.Discard(s, id);
        return amount - 3;
    }
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (BoostRevealsCard) e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || ev.Amount <= 0 || s.Cards[id].AttachedTo != ev.TargetId) yield break;
        var armor = s.Cards[id].DefinitionId == "56069";
        if (!armor && (s.Cards[id].DefinitionId != "56084" || !ev.Attack)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
        {
            if (armor && (s.Cards[id].Damage += ev.Amount) < 5) return;
            e.Discard(s, id);
        });
    }
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId != "56084" ? base.AttachmentTargets(e, s, id) :
        s.Zones[Zone.Minions].Append(s.Villain.CardId).Where(t => !s.Zones[Zone.Attachments]
            .Any(c => s.Cards[c].DefinitionId == "56084" && s.Cards[c].AttachedTo == t)).ToList();
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].DefinitionId == "56084" && s.Cards[source].AttachedTo == target && keyword == Keyword.Stalwart ? 1 : 0;
}

[Card("56084")]
internal sealed class LifeModelDecoy : DefensiveAttachment
{
    public override bool BoostRevealsCard => false;
}
