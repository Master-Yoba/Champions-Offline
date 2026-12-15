using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// The Core obligations share one shape: "You may flip to alter-ego form. Choose:
// • Exhaust <alter ego> → remove <obligation> from the game. • <consequence>".
// Exhausting is only possible while the alter ego is ready.
internal abstract class ObligationCard : CardScript
{
    protected virtual bool ConsequenceAvailable(GameEngine e, GameState s) => true;
    // Most obligations offer the flip to alter-ego form first; some do not (Uncertain Loyalties).
    protected virtual bool OffersFlip => true;
    protected abstract string ConsequenceLabel { get; }
    protected abstract void Consequence(GameEngine e, GameState s, string id);
    // The first option: most obligations exhaust the alter-ego to remove themselves from the game (Struggle for Control
    // differs).
    protected virtual string RemoveLabel(GameEngine e, GameState s, string id) => "Exhaust " + AlterEgoName(e, s) + " and remove " + e.Definition(s, id).Name;
    protected virtual void Remove(GameEngine e, GameState s, string id) { Exhaust(s, s.Player.IdentityId); Move(s, id, Zone.Removed); }
    // The first option's further cost can be paid ("and remove 1 toon counter from him": "I Really Want a Hot Dog!").
    protected virtual bool RemoveAvailable(GameEngine e, GameState s) => true;

    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.Hero && OffersFlip)
            e.Pause(s, id, e.Definition(s, id).Name + ": you may flip to alter-ego form.",
                [("flip", "Flip to " + AlterEgoName(e, s), [new(EffectKind.ObligationResolve, id, Detail: "flip")]), ("stay", "Stay in hero form", [new(EffectKind.ObligationChoice, id)])]);
        else Choice(e, s, id);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Kind == EffectKind.ObligationChoice) { Choice(e, s, id); return; }
        if (effect.Detail == "flip") { e.SetForm(s, Form.AlterEgo); e.Prepend(s, new Effect(EffectKind.ObligationChoice, id)); }
        else if (effect.Detail == "remove") Remove(e, s, id);
        else Consequence(e, s, id);
    }
    private void Choice(GameEngine e, GameState s, string id)
    {
        var choices = new List<(string, string, List<Effect>)>();
        if (s.Player.Form == Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready && RemoveAvailable(e, s))
            choices.Add(("remove", RemoveLabel(e, s, id), [new(EffectKind.ObligationResolve, id, Detail: "remove")]));
        if(ConsequenceAvailable(e,s))choices.Add(("discard", ConsequenceLabel, [new(EffectKind.ObligationResolve, id, Detail: "discard")]));
        e.Pause(s, id, e.Definition(s, id).Name + ": choose an option.", choices);
    }
    protected static string AlterEgoName(GameEngine e, GameState s) => e.Catalog.Definitions[e.Identity(s).AlterEgoFace].Name;
}
