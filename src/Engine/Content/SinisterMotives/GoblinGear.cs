using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// Goblin Gear (Venom Goblin's default modular set). Advanced Glider, three bombs with Uses, Limitless Supply and Remote
// Navigation.

// Advanced Glider. Attach to the villain. Forced Response: after attached villain activates against you, it activates
// against you again (limit once per round per player). Hero Action: discard any number of [[attack]] cards from your hand
// with a combined resource cost of 3 or more → discard this card.
[Card(Glider.AdvancedGlider)]
internal sealed class AdvancedGlider : CardScript
{
    static string Limit(GameState s) => "advanced-glider:" + s.Player.Id;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is not (EventKind.EnemyAttacked or EventKind.EnemySchemed) || !s.Zones[Zone.Attachments].Contains(id) || ev.SourceId != s.Cards[id].AttachedTo
            || !GameEngine.IsVillain(s, ev.SourceId) || s.RoundUses.GetValueOrDefault(Limit(s)) > 0) yield break;
        var villain = ev.SourceId!;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            UseLimit(s.RoundUses, Limit(s));
            Emit(s, "ForcedResponse", $"Advanced Glider: {e.TargetName(s, villain)} activates against you again.", id);
            e.Prepend(s, new Effect(EffectKind.Activate, villain, Detail: "normal"));
        });
    }
    static List<string> AttackCards(GameEngine e, GameState s) => s.Zones[Zone.Hand].Where(c => e.HasTrait(s, c, "Attack")).ToList();
    static int Cost(GameEngine e, GameState s, IEnumerable<string> cards) => cards.Sum(c => Math.Max(0, e.Definition(s, c).Cost));
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id) && Cost(e, s, AttackCards(e, s)) >= 3;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard attack cards costing 3 or more: discard Advanced Glider";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) => Pick(e, s, id, []);
    static void Pick(GameEngine e, GameState s, string id, List<string> chosen)
    {
        var total = Cost(e, s, chosen);
        if (total >= 3)
        {
            foreach (var card in chosen.Where(c => s.Zones[Zone.Hand].Contains(c))) Move(s, card, Zone.PlayerDiscard);
            if (s.Zones[Zone.Attachments].Contains(id)) e.Discard(s, id);
            Emit(s, "Discard", $"Advanced Glider is discarded ({chosen.Count} attack card(s) costing {total}).", id);
            return;
        }
        e.Pause(s, id, $"Advanced Glider: discard attack cards with a combined cost of 3 or more ({total} so far).", AttackCards(e, s).Except(chosen)
            .Select(c => (c, $"{e.Definition(s, c).Name} (cost {e.Definition(s, c).Cost})", new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "pick", Cards: [.. chosen]) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "pick") Pick(e, s, effect.SourceId, [.. effect.Cards ?? [], effect.TargetId!]);
        else base.HandleEffect(e, s, effect);
    }
}
// The bombs. Attach to the villain. Uses (2 bomb counters). [star] Forced Response: after the villain attacks you, remove 1
// bomb counter from here → the effect; the last counter removed discards the card (RR Uses). Removing the counter is the
// cost, so the response needs a target for its effect (FFG ruling, April 2025, on Concussive Bombs). "Attacks you" includes
// an attack an ally of yours defends (FFG ruling, December 2025).
internal abstract class Bomb : CardScript
{
    const string Counter = "bomb";
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters[Counter] = 2;
    protected abstract bool HasTarget(GameEngine e, GameState s);
    protected abstract void Detonate(GameEngine e, GameState s, string id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || !GameEngine.IsVillain(s, ev.SourceId) || !s.Zones[Zone.Attachments].Contains(id)
            || s.Cards[id].Counters.GetValueOrDefault(Counter) == 0 || !HasTarget(e, s)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            if (!s.Zones[Zone.Attachments].Contains(id) || s.Cards[id].Counters.GetValueOrDefault(Counter) == 0 || !HasTarget(e, s)) return;
            e.SpendCounter(s, id, Counter);
            Emit(s, "Counter", $"{e.Definition(s, id).Name}: 1 bomb counter removed.", id);
            Detonate(e, s, id);
        });
    }
}
// Concussive Bombs: exhaust 1 upgrade and 1 support you control.
[Card("27137")]
internal sealed class ConcussiveBombs : Bomb
{
    static List<string> Ready(GameState s, Zone zone) => s.Zones[zone].Where(c => Controls(s, c) && s.Cards[c].Ready).ToList();
    protected override bool HasTarget(GameEngine e, GameState s) => Ready(s, Zone.Upgrades).Count + Ready(s, Zone.Supports).Count > 0;
    protected override void Detonate(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: nameof(Zone.Upgrades)), new Effect(EffectKind.Chosen, id, Detail: nameof(Zone.Supports)));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "exhaust") { if (s.Cards[effect.TargetId!].Ready) { Exhaust(s, effect.TargetId!); Emit(s, "Exhaust", $"Concussive Bombs exhausts {e.TargetName(s, effect.TargetId!)}.", effect.SourceId, effect.TargetId); } return; }
        if (!Enum.TryParse<Zone>(effect.Detail, out var zone)) { base.HandleEffect(e, s, effect); return; }
        var ready = Ready(s, zone);
        if (ready.Count == 1) e.Prepend(s, new Effect(EffectKind.Chosen, effect.SourceId, ready[0], Detail: "exhaust"));
        else if (ready.Count > 1)
            e.Pause(s, effect.SourceId, $"Concussive Bombs: exhaust 1 {(zone == Zone.Upgrades ? "upgrade" : "support")} you control.", ready
                .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: "exhaust") })).ToList());
    }
}
// Incendiary Bombs: take 2 indirect damage.
[Card("27138")]
internal sealed class IncendiaryBombs : Bomb
{
    protected override bool HasTarget(GameEngine e, GameState s) => true;
    protected override void Detonate(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2));
}
// Smoke Bombs: discard 1 event from your hand with the lowest cost (a tie is yours to choose).
[Card("27139")]
internal sealed class SmokeBombs : Bomb
{
    static List<string> Lowest(GameEngine e, GameState s)
    {
        var events = s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Type == "event").ToList();
        return events.Count == 0 ? [] : events.Where(c => e.Definition(s, c).Cost == events.Min(x => e.Definition(s, x).Cost)).ToList();
    }
    protected override bool HasTarget(GameEngine e, GameState s) => Lowest(e, s).Count > 0;
    protected override void Detonate(GameEngine e, GameState s, string id)
    {
        var lowest = Lowest(e, s);
        if (lowest.Count == 1) e.Prepend(s, new Effect(EffectKind.DiscardFromHand, id, lowest[0]));
        else e.Pause(s, id, "Smoke Bombs: discard 1 event with the lowest cost.", lowest.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
    }
}
// Limitless Supply. Each [[Tech]] attachment gains surge (as it is revealed). [star] Boost icons only.
[Card("27140")]
internal sealed class LimitlessSupply : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Surge && s.Zones[Zone.SideSchemes].Contains(source) && s.Cards.ContainsKey(target) && e.Definition(s, target).Type == "attachment" && e.HasTrait(s, target, "Tech") ? 1 : 0;
}
// Remote Navigation. When Revealed: if Advanced Glider is in play, the villain activates against you; if not, search the
// encounter deck and discard pile for Advanced Glider and reveal it. [star] Boost: give the villain 2 additional boost cards
// for this activation.
[Card("27141")]
internal sealed class RemoteNavigation : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Attachments].Any(c => s.Cards[c].DefinitionId == Glider.AdvancedGlider))
        {
            Emit(s, "Activate", "Remote Navigation: the villain activates against you.", id);
            e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "normal"));
            return;
        }
        var glider = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Glider.AdvancedGlider);
        Emit(s, "Search", glider is null ? "Remote Navigation: no Advanced Glider found." : "Remote Navigation: Advanced Glider is found and revealed.", id);
        RedSkull.ZolaLab.Reveal(e, s, glider);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        e.GiveBoostCard(s, a); e.GiveBoostCard(s, a);
        Emit(s, "Boost", "Remote Navigation: the villain gets 2 additional boost cards.", id);
    }
}
