using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.GreenGoblin;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// The City in Chaos modular set (Sinister Motives): required with Sandman, a modular set elsewhere.

// Panic in the Streets (acceleration). Treat the printed text box of each Location and each Persona support as blank
// (except for traits).
[Card("27127")]
internal sealed class PanicInTheStreets : CardScript
{
    public override bool BlanksPrintedText(CardDefinition card) =>
        card.Type == "support" && card.Aspect != "encounter" && (card.Traits.Contains("Location") || card.Traits.Contains("Persona"));
}
// Rhino. Steady (printed). [star] Rhino's attacks gain overkill and piercing.
[Card(Rhino)]
internal sealed class RhinoMinion : CardScript
{
    public const string Rhino = "27128";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && s.Zones[Zone.Minions].Contains(source) && keyword is Keyword.Overkill or Keyword.Piercing ? 1 : 0;
}
// Calling in Favors. When Revealed: Rhino schemes with +2 SCH (any enemy named Rhino: the villain too, in the Rhino scenario).
// If Rhino is not in play, search the encounter deck and discard pile for the Rhino minion and put him into play engaged
// with you (shuffle).
[Card("27129")]
internal sealed class CallingInFavors : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var rhino = GameEngine.VillainsInPlay(s).Select(v => v.CardId).Concat(s.Zones[Zone.Minions]).FirstOrDefault(c => e.Definition(s, c).Name == "Rhino");
        if (rhino is not null) { e.Prepend(s, new Effect(EffectKind.Activate, rhino, id, 2, Detail: "scheme")); return; }
        var found = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == RhinoMinion.Rhino);
        if (found is not null) e.PutMinionIntoPlay(s, found);
        else Emit(s, "Search", "Calling in Favors finds no Rhino.", id);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Now or Never. Peril. When Revealed: choose: place 1 acceleration token on the main scheme; or exhaust a character you
// control and spend 1 resource of any type.
[Card("27130")]
internal sealed class NowOrNever : EncounterPayment
{
    protected override string[] Required => ["Any"];
    protected override bool OffersPlainPayment => false;
    protected override string AlternativeLabel => "Place 1 acceleration token on the main scheme";
    protected override List<Effect> Alternative(GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "acceleration")];
    static List<string> Characters(GameState s) =>
        s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready).ToList();
    protected override IEnumerable<(string, string, List<Effect>)> OtherChoices(GameEngine e, GameState s, string id) =>
        CanPay(e, s) ? Characters(s).Select(c => ("exhaust:" + c, $"Exhaust {e.TargetName(s, c)} and spend 1 resource", new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "exhaust") })) : [];
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Offer(e, s, id);
    protected override void ResolveAlternative(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "acceleration") { e.PlaceAccelerationToken(s); Emit(s, "Acceleration", "Now or Never: 1 acceleration token on the main scheme.", effect.SourceId); return; }
        if (effect.Detail != "exhaust" || effect.TargetId is not { } character) return;
        Exhaust(s, character); Emit(s, "Exhaust", $"Now or Never: {e.TargetName(s, character)} is exhausted.", effect.SourceId, character);
        HandleEffect(e, s, new Effect(EffectKind.Chosen, effect.SourceId, Detail: "payment", Cards: []));
    }
}
