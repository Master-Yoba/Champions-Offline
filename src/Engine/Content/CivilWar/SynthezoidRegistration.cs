using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("57001", "57002", "57003", "57004")]
internal sealed class SheHulkLeader : CivilWarLeader
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (FinalStage(e, s, id)) return;
        var strength = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c => s.Cards[c].DefinitionId == "57007");
        if (strength != null) e.AttachEncounterCard(s, strength, id);
        e.ShufflePile(s, s.Villain.Pile);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // Forced Response: After an alter-ego changes to hero form, deal 1 damage to that hero.
        // Hero-to-hero form changes (Ant-Man/Wasp Tiny <-> Giant) have FromAlterEgo == false (Q4 #372).
        if (ev.Kind == EventKind.FormChanged && ev.Amount == 0 && ev.FromAlterEgo &&
            ev.SourceId == s.Player.IdentityId && s.Player.Form == Form.Hero)
            yield return new(id, AbilityType.ForcedResponse,
                Effects: [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)]);
    }
}

[Card("57007")]
internal sealed class SuperhumanStrength : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Overkill && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]);
    }
}

[Card("57008")]
internal sealed class FocusedRage : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Stalwart && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemySchemed && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]);
    }
}

[Card("57009", "57010", "57011")]
internal sealed class SheHulkTreachery : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "57009":
                e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "normal"),
                    new(EffectKind.Chosen, id, Detail: "tough"));
                break;
            case "57010":
                var ready = s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready).ToList();
                if (ready.Count == 0) e.Surge(s, id);
                else foreach (var c in ready) Exhaust(s, c);
                break;
            case "57011":
                var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports])
                    .Where(c => !e.Definition(s, c).Permanent).ToList();
                if (cards.Count == 0) { e.Surge(s, id); return; }
                var max = cards.Max(c => e.Definition(s, c).Cost);
                var choices = cards.Where(c => e.Definition(s, c).Cost == max)
                    .Select(c => (c, e.TargetName(s, c), new List<Effect>
                    {
                        new(EffectKind.Discard, id, c),
                        new(EffectKind.Chosen, id, c, Amount: max, Detail: "slam")
                    })).ToList();
                if (choices.Count == 1) e.Prepend(s, [.. choices[0].Item3]);
                else e.Pause(s, id, "Choose the highest-cost ally or support to discard.", choices);
                break;
        }
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "57010") ResistanceAvenger.ExhaustCharacter(e, s, id);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "tough":
                e.GiveTough(s, s.Villain.CardId);
                break;
            case "exhaust":
                if (effect.TargetId is {} target) s.Cards[target].Ready = false;
                break;
            case "slam":
                if (effect.Amount <= 0) { e.Surge(s, id); return; }
                e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, effect.Amount));
                break;
        }
    }
}

[Card("57012")]
internal sealed class LegalPractice : CardScript
{
    public override bool BlocksThwarting => true;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && s.Player.Form == Form.AlterEgo &&
        s.Zones[Zone.SideSchemes].Contains(id) && s.Cards[s.Player.IdentityId].Ready &&
        s.Cards[id].Counters.GetValueOrDefault("threat") > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, s.Player.IdentityId);
        e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, id, 3, Detail: GameEngine.ByEncounterCard));
        return false;
    }
    public override CardPresentation Presentation =>
        new(OfferDescription: "Exhaust your identity to remove 3 threat from Legal Practice.");
}
