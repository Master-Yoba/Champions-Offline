using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

// Two main schemes at once (Tower Defense, C10.2; rulebook p. 10): both gain threat in step one of the villain phase and
// from acceleration and crisis icons; each villain schemes on its own; encounter cards that place threat on "the main
// scheme" place it on both; players choose either one to thwart. s.MainScheme stays the one holding Focused Defense.
public sealed partial class GameEngine
{
    public static IEnumerable<SchemeState> MainSchemes(GameState s)
    {
        yield return s.MainScheme;
        if (s.OtherMainScheme is { } other) yield return other;
        foreach (var more in s.GliderlessMainSchemes ?? []) yield return more;
    }
    public static SchemeState? MainSchemeOf(GameState s, string? id) =>
        id is null ? null : s.MainScheme.CardId == id ? s.MainScheme : s.OtherMainScheme?.CardId == id ? s.OtherMainScheme : s.GliderlessMainSchemes?.FirstOrDefault(m => m.CardId == id);
    // A main scheme encounter cards do not refer to (Venom Goblin's without the glider counter): no acceleration icons or
    // global tokens in step one, no crisis or patrol (rulebook p. 17; FAQ).
    public bool CompletionLoses(GameState s, string scheme) => Script(s, scheme).CompletionLoses(this, s, scheme) ?? s.Zones[Zone.MainSchemeDeck].Count == 0;
    public static bool Gliderless(GameState s, SchemeState scheme) => s.GliderlessMainSchemes?.Contains(scheme) == true;
    // Venom Goblin: further main schemes put into play beside the current one, from the main scheme deck.
    internal SchemeState PutGliderlessMainSchemeIntoPlay(GameState s, string card)
    {
        Move(s, card, Zone.MainScheme);
        var d = Definition(s, card);
        var scheme = new SchemeState { CardId = card, Limit = d.TargetThreat * PlayerCount(s), Threat = StartingThreat(s, d) };
        (s.GliderlessMainSchemes ??= []).Add(scheme);
        Emit(s, "MainSchemeStage", $"{d.Name} is a main scheme too.", card);
        return scheme;
    }
    // The glider counter moves: that scheme becomes "the main scheme", and the one it left joins the others.
    internal void MoveGlider(GameState s, string card)
    {
        if (s.GliderlessMainSchemes is not { } others || others.FirstOrDefault(m => m.CardId == card) is not { } to) return;
        others[others.IndexOf(to)] = s.MainScheme; s.MainScheme = to;
        Emit(s, "Glider", $"The glider counter moves to {Definition(s, card).Name}.", card);
    }
    // A main scheme leaves play (flipped to an environment); the glider moves first if it was on it.
    internal void RemoveGliderlessMainScheme(GameState s, string card)
    {
        if (s.GliderlessMainSchemes?.FirstOrDefault(m => m.CardId == card) is { } scheme) s.GliderlessMainSchemes.Remove(scheme);
    }
    // A main scheme printing no threat limit ("—": Stalked by Sabretooth) is never completed by threat: int.MaxValue, which the
    // client draws as unlimited.
    public int MainSchemeLimit(GameState s, SchemeState scheme) => Script(s, scheme.CardId).NoThreatLimit ? int.MaxValue :
        scheme.Limit + s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Attachments]).Where(c => s.Cards[c].AttachedTo == scheme.CardId).Sum(c => Script(s, c).TargetThreatModifier(this, s, c));
    // Put the next main-scheme stage into play beside the current one (Under Siege 1A: "so there are two main schemes").
    internal SchemeState PutSecondMainSchemeIntoPlay(GameState s)
    {
        var next = s.Zones[Zone.MainSchemeDeck][0]; Move(s, next, Zone.MainScheme);
        var d = Definition(s, next);
        s.OtherMainScheme = new SchemeState { CardId = next, Limit = d.TargetThreat * PlayerCount(s), Threat = StartingThreat(s, d) };
        Emit(s, "MainSchemeStage", $"{d.Name} {d.Stage} is a second main scheme.", next);
        return s.OtherMainScheme;
    }
    // The other main scheme becomes "the main scheme" (Focused Defense moved to it), and its villain the active villain.
    internal void SwapMainSchemes(GameState s)
    {
        if (s.OtherMainScheme is not { } other) return;
        (s.MainScheme, s.OtherMainScheme) = (other, s.MainScheme);
        if (VillainsInPlay(s).FirstOrDefault(v => Script(s, other.CardId).PairedWith(this, s, other.CardId, v.CardId)) is { } villain) SetActiveVillain(s, villain);
    }
    // A main scheme reached its threat limit. The other main scheme never advances (Tower Defense's stages take completion
    // over); the main scheme's stages go on as before.
    private void CheckSchemeCompletion(GameState s, SchemeState scheme)
    {
        var interrupts = CollectTriggers(s, new(EventKind.MainSchemeWouldComplete, scheme.CardId, scheme.CardId))
            .Where(t => t.Type is AbilityType.Interrupt or AbilityType.ForcedInterrupt).ToList();
        if (interrupts.Count == 0) { CompleteMainSchemeStage(s, scheme); return; }
        Prepend(s, new Effect(EffectKind.RecheckCompletion, scheme.CardId));
        QueueTriggers(s, interrupts, prepend: true);
    }

    private void CompleteMainSchemeStage(GameState s, SchemeState scheme)
    {
        if (scheme == s.MainScheme) { CompleteMainSchemeStage(s); return; }
        if (Script(s, scheme.CardId).TakesOverCompletion(this, s, scheme.CardId)) Script(s, scheme.CardId).MainSchemeCompleted(this, s, scheme.CardId);
    }
}
