using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.AntMan;

// Ant-Man's obligation and nemesis set (Yellowjacket).

// Obligation. You may flip to alter-ego form. Choose: exhaust Scott Lang → remove this card from the game; or choose and
// discard 1 card from your hand, and you cannot change form until your next turn ends.
[Card("12025")]
internal sealed class CareForCassie : ObligationCard
{
    protected override string ConsequenceLabel => "Discard a card; no form change until your next turn ends";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        // Until the end of the player's next turn: the next round's turn (this round's, if it has not begun yet).
        s.Counters[GameEngine.PlayerLock(s, GameEngine.FormLock)] = s.Phase is Phase.Mulligan ? s.Turn : s.Turn + 1;
        Emit(s, "Obligation", "Care for Cassie: you cannot change form until your next turn ends.", id);
        if (s.Zones[Zone.Hand].Count > 0)
            e.Pause(s, id, "Care for Cassie: choose a card to discard.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
    }
}
// Treat the printed text box of each Tech player card as if it were blank (GameEngine.TextBlanked).
[Card("12026")]
internal sealed class TechTheft : CardScript
{
    public override bool BlanksPrintedText(CardDefinition card) => card.Aspect != "encounter" && card.Traits.Contains("Tech");
}
// While you are in Giant form, Yellowjacket gains the Giant trait and retaliate 1. While you are in Tiny form, Yellowjacket
// gains the Tiny trait and gets +1 ATK.
[Card("12027")]
internal sealed class Yellowjacket : CardScript
{
    // "You": the player he is engaged with (minions are shared by the game area).
    static bool Giant(GameEngine e, GameState s, string id) => GameEngine.AsEngagedPlayer(s, id, () => Size.Giant(e, s));
    static bool Tiny(GameEngine e, GameState s, string id) => GameEngine.AsEngagedPlayer(s, id, () => Size.Tiny(e, s));
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        source == target && s.Zones[Zone.Minions].Contains(source) ? Giant(e, s, source) ? ["Giant"] : Tiny(e, s, source) ? ["Tiny"] : [] : [];
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && keyword == Keyword.Retaliate && s.Zones[Zone.Minions].Contains(source) && Giant(e, s, source) ? 1 : 0;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.Attack && s.Zones[Zone.Minions].Contains(source) && Tiny(e, s, source) ? 1 : 0;
    // During his attack another player defended, "you" is the defending player (RR Defend; Q3.4 a).
    public override int ActivationAttackBonus(GameEngine e, GameState s, string id) => s.Activation is { Attack: true, DefenderId: not null } a && a.EnemyId == id && a.Home is not null
        ? (Size.Tiny(e, s) ? 1 : 0) - (Tiny(e, s, id) ? 1 : 0) : 0;
}
// Attach to Yellowjacket, if able; if you cannot, attach to the villain. Uses (3 size counters). Its printed +2 SCH and
// +2 ATK apply through the host's values.
// Forced Response: after the attached enemy activates, remove 1 size counter from here (discarded with none left).
[Card("12028")]
internal sealed class SizeIncrease : CardScript
{
    const string Counter = "size";
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].Where(m => s.Cards[m].DefinitionId == "12027").ToList() is { Count: > 0 } jackets ? jackets : [s.Villain.CardId];
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters[Counter] = 3;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == ev.SourceId && s.Cards[id].Counters.GetValueOrDefault(Counter) > 0)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                e.SpendCounter(s, id, Counter);
                Emit(s, "ForcedResponse", s.Zones[Zone.Attachments].Contains(id) ? "Size Increase: 1 size counter removed." : "Size Increase: its last size counter is removed; discarded.", id);
            });
    }
}
// When Revealed: discard cards from the encounter deck until a card from the Ant-Man nemesis set is discarded; reveal it.
[Card("12029")]
internal sealed class YellowjacketsPlan : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.SetCode == "ant_nemesis") is { } card) e.Prepend(s, new Effect(EffectKind.RevealCard, card));
        else Emit(s, "Fizzle", "Yellowjacket's Plan: no Ant-Man nemesis card was discarded.", id);
    }
}
