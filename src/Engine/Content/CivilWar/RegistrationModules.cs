using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56085", "56089", "56090", "56107", "56110", "56187", "56192")]
internal sealed class RegistrationTreachery : CardScript
{
    static bool Hill(GameState s) => s.Zones[Zone.Minions].Any(c => s.Cards[c].DefinitionId == "56083");
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "56085" && Hill(s)) a.Amount += 3;
    }
    internal static void DealObligation(GameEngine e, GameState s)
    {
        var card = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c => s.Cards[c].DefinitionId is "56106" or "56114");
        if (card != null) e.DealEncounter(s, card);
        e.ShufflePile(s, s.Villain.Pile);
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var count = s.Zones[Zone.Minions].Count;
        switch (s.Cards[id].DefinitionId)
        {
            case "56085":
                if (Hill(s)) e.Surge(s, id);
                RegistrationEvents.Threat(e, s, id);
                break;
            case "56089" or "56187" or "56192":
                if (count == 0) e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "normal", Optional: true));
                else e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => s.Zones[Zone.Minions]
                    .Where(c => GameEngine.EngagedWithYou(s, c)).Select(c => new Effect(EffectKind.Activate, c, id, Detail: "normal")))]);
                break;
            case "56090":
                if (count == 0) e.Surge(s, id);
                else e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, count));
                break;
            case "56107":
                var identities = GameEngine.AreaPlayers(s).Select(p => p.IdentityId).Where(c => s.Cards[c].Ready && e.HasTrait(s, c, "Unregistered")).ToList();
                if (identities.Count == 0) DealObligation(e, s);
                foreach (var target in identities) Exhaust(s, target);
                break;
            case "56110":
                if (e.DiscardUntil(s, d => d.Type == "minion") is not {} minion) return;
                var d = e.Definition(s, minion);
                if (s.Player.Form == Form.Hero && d.Attack > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, d.Attack));
                if (s.Player.Form == Form.AlterEgo && d.Scheme > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, d.Scheme));
                break;
        }
    }
}

[Card("56115", "56117", "56119")]
internal sealed class BountyHunting : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => WhenRevealed(e, s, id);
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Hand].Count == 0) return;
        if (e.HasTrait(s, s.Player.IdentityId, "Unregistered"))
        {
            if (e.RandomDiscard(s) is {} card) Threat(e, s, id, card);
            return;
        }
        e.Pause(s, id, "Choose a card to discard.", s.Zones[Zone.Hand].Select(c => (c, e.TargetName(s, c),
            new List<Effect> { new(EffectKind.DiscardFromHand, id, c), new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Threat(e, s, effect.SourceId, effect.TargetId!);
    static void Threat(GameEngine e, GameState s, string id, string card)
    {
        var icons = e.Definition(s, card).Resources.Sum(r => r.Amount);
        if (s.Cards[id].DefinitionId != "56117" && icons > 0)
            e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, icons));
    }
}

[Card("56118")]
internal sealed class PaladinsPistol : CardScript
{
    public override string AttachmentTarget(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == "56117") ?? s.Villain.CardId;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].AttachedTo == target && keyword is Keyword.Ranged or Keyword.Overkill ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]);
    }
}

[Card("56082", "56086", "56091", "56108", "56116")]
internal sealed class RegistrationSideScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Cards[id].DefinitionId == "56091" && ev.Kind == EventKind.EnemyDefeated && ev.TargetId is {} target &&
            s.Zones[Zone.Minions].Contains(target))
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id, target)]);
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (s.Cards[id].DefinitionId)
        {
            case "56082":
                foreach (var c in GameEngine.EncounterPile(s, Zone.EncounterDiscard, s.Villain.Pile)
                    .Where(c => e.Definition(s, c).Type == "minion" && e.Definition(s, c).Traits.Contains("Avenger")).ToArray())
                    Move(s, c, Zone.EncounterDeck);
                e.ShufflePile(s, s.Villain.Pile);
                break;
            case "56086":
                e.Prepend(s, [.. s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1)),
                    .. s.Zones[Zone.Minions].Where(c => GameEngine.EngagedWithYou(s, c)).Select(c => new Effect(EffectKind.Damage, id, c, 1))]);
                break;
            case "56091" when effect.TargetId is {} minion && s.Zones[Zone.EncounterDiscard].Contains(minion):
                Move(s, minion, Zone.Boost);
                s.Cards[minion].AttachedTo = s.Villain.CardId;
                break;
            case "56108":
                if (RegistrationMinion.Shield(e, s) is {} card) e.DealEncounter(s, card);
                break;
            case "56116": RegistrationTreachery.DealObligation(e, s); break;
        }
    }
}
