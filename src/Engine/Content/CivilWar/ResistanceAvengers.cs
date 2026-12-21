using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56150", "56151", "56152", "56155", "56156")]
internal sealed class ResistanceAvenger : CardScript
{
    internal static void ExhaustCharacter(GameEngine e, GameState s, string id)
    {
        var choices = s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready)
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "exhaust") })).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Choose a character to exhaust.", choices);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "boost")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "exhaust") Exhaust(s, effect.TargetId!);
        else if (s.Zones[Zone.EncounterDiscard].Contains(effect.SourceId))
        {
            Move(s, effect.SourceId, Zone.Boost);
            s.Cards[effect.SourceId].AttachedTo = s.Villain.CardId;
        }
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "56150":
                if (s.Player.Status.Confused > 0) a.Amount += 2;
                else s.Player.Status.Confused = 1;
                break;
            case "56151":
                if (s.Player.Status.Stunned > 0) a.Amount += 2;
                else s.Player.Status.Stunned = 1;
                break;
            case "56152": if (!e.GiveTough(s, s.Villain.CardId)) a.Amount += 2; break;
            case "56155":
                foreach (var c in s.Zones[Zone.Upgrades].Where(c => s.Cards[c].Ready)) Exhaust(s, c);
                break;
            case "56156": ExhaustCharacter(e, s, id); break;
        }
    }
}

[Card("56153", "56157")]
internal sealed class FreedomFighters : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Resolve(e, s, id, false);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Resolve(e, s, id, true);
    static void Resolve(GameEngine e, GameState s, string id, bool boost)
    {
        var cards = s.Zones[Zone.Minions].Where(c => (!boost || GameEngine.EngagedWithYou(s, c)) && e.Definition(s, c).BoostStar)
            .Select(c => new Effect(EffectKind.Chosen, id, c, Detail: boost ? "boost" : "reveal")).ToArray();
        if (!boost && cards.Length == 0) e.Surge(s, id);
        else e.Prepend(s, cards);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Minions].Contains(effect.TargetId!)) return;
        var activation = effect.Detail == "boost" ? s.Activation : null;
        e.ResolveBoostAbility(s, effect.TargetId!, activation ?? new Activation { EnemyId = s.Villain.CardId, TargetId = s.Player.IdentityId });
    }
}

[Card("56154", "56158", "56159", "56198")]
internal sealed class ResistanceSupport : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Allies].Count == 0) e.Surge(s, id);
        else RegistrationEvents.DiscardChoice(e, s, id, Zone.Allies);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.TargetId is {} target)
        {
            Move(s, target, Zone.Boost);
            s.Cards[target].AttachedTo = s.Villain.CardId;
            e.ShufflePile(s, s.Villain.Pile);
            return;
        }
        switch (s.Cards[id].DefinitionId)
        {
            case "56154":
                foreach (var card in GameEngine.EncounterPile(s, Zone.EncounterDiscard, s.Villain.Pile)
                    .Where(c => e.Definition(s, c).Type == "minion").ToArray()) Move(s, card, Zone.EncounterDeck);
                e.ShufflePile(s, s.Villain.Pile);
                break;
            case "56159":
                var cards = GameEngine.EncounterPile(s, Zone.EncounterDeck, s.Villain.Pile).Take(5)
                    .Select(c => (c, e.TargetName(s, c), new List<Effect> { effect with { TargetId = c } })).ToList();
                if (cards.Count > 0) e.Pause(s, id, "Choose a facedown boost card.", cards);
                break;
            case "56198":
                if (s.Villain.Health < s.Villain.MaxHealth) e.Heal(s, s.Villain.CardId, 3);
                e.GiveTough(s, s.Villain.CardId);
                break;
        }
    }
}
