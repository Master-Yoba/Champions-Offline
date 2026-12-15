using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// Sinister Motives scenario #1, Sandman (MC27; docs/rules/sinister-motives-rules.md). Hapless Pedestrians puts City Streets
// into play with 4 sand counters; its "Surging Sands" Special is resolved by Sandman, his attachments, minions, side schemes
// and treacheries.
internal static class Sands
{
    public const string Set = "sandman";
    public const string Streets = "27065";
    public const string Counter = "sand";
    public static string? CityStreets(GameState s) => s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId == Streets);
    public static int Count(GameState s) => CityStreets(s) is { } c ? s.Cards[c].Counters.GetValueOrDefault(Counter) : 0;
    public static void Place(GameEngine e, GameState s, int amount, string source)
    {
        if (CityStreets(s) is not { } streets || amount <= 0) return;
        var counters = s.Cards[streets].Counters; counters[Counter] = counters.GetValueOrDefault(Counter) + amount;
        Emit(s, "Counter", $"{e.Definition(s, source).Name}: {amount} sand counter(s) on City Streets ({counters[Counter]}).", source, streets, amount);
    }
    // "Surging Sands" — Special: place 1 sand counter here; discard cards from the top of the encounter deck equal to the
    // number of sand counters here (through a deck reset, as a fixed count). Returns the discarded cards (Sandslide).
    public static List<string> Surge(GameEngine e, GameState s, string source)
    {
        if (CityStreets(s) is not { } streets) { Emit(s, "Special", "Surging Sands: City Streets is not in play.", source); return []; }
        Place(e, s, 1, source);
        var discarded = e.DiscardEncounterCards(s, s.Cards[streets].Counters[Counter]);
        Emit(s, "Discard", $"Surging Sands discards {discarded.Count} encounter card(s): {string.Join(", ", discarded.Select(c => e.Definition(s, c).Name))}.", streets);
        return discarded;
    }
    // A Surging Sands queued behind other effects: Chosen with this detail on the source, handled by Handle.
    public const string Queued = "surging-sands";
    public static Effect After(string source) => new(EffectKind.Chosen, source, Detail: Queued);
    public static bool Handle(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != Queued) return false;
        Surge(e, s, effect.SourceId); return true;
    }
}
// Sandman (I) "Sand Blast", (II) the same, (III) "Sand Wave". Forced Interrupt: when Sandman attacks you, that attack deals
// indirect damage (III: gains overkill). If your identity takes any amount of damage from that attack, resolve Surging Sands.
// "You" is the player he attacked, even when another player defends: the defender's player assigns the indirect damage, and
// the attacked identity takes none (FFG rulings 58, 74).
internal abstract class SandmanStage : CardScript
{
    protected virtual bool Overkill => false;
    static bool AgainstYou(GameState s, string id) => s.Activation is { Attack: true, AtAlly: false } a && a.EnemyId == id;
    public override bool AttackDealsIndirect(GameEngine e, GameState s, string id) => !Overkill && AgainstYou(s, id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // Collected before the activation exists; it is checked as the interrupt resolves (as Charge's).
        if (Overkill && ev.Kind == EventKind.AttackInitiated && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { if (AgainstYou(s, id)) s.Activation!.Overkill = true; });
    }
    public override void AfterAttacking(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.AtAlly) return;
        var attacked = a.Home is { } home ? s.Players[home].IdentityId : s.Player.IdentityId;
        if (a.Damaged.Contains(attacked)) e.Prepend(s, Sands.After(id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (!Sands.Handle(e, s, effect)) base.HandleEffect(e, s, effect); }
}
[Card("27061")] internal sealed class SandmanI : SandmanStage;
// Sandman (II). When Revealed: resolve Surging Sands (at setup too, when expert mode starts with him).
[Card("27062")]
internal sealed class SandmanII : SandmanStage
{
    public override void OnStageEntered(GameEngine e, GameState s, string id) => Sands.Surge(e, s, id);
}
// Sandman (III). When Revealed: place 1 sand counter on City Streets; resolve its Surging Sands.
[Card("27063")]
internal sealed class SandmanIII : SandmanStage
{
    protected override bool Overkill => true;
    public override void OnStageEntered(GameEngine e, GameState s, string id) { Sands.Place(e, s, 1, id); Sands.Surge(e, s, id); }
}
// Hapless Pedestrians 1A. Setup: search the encounter deck for City Streets, put it into play and place 4 sand counters on it.
[Card("27064a")]
internal sealed class HaplessPedestriansSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == Sands.Streets) is { } streets)
        { e.PutEnvironmentIntoPlay(s, streets); Sands.Place(e, s, 4, id); }
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Hapless Pedestrians 1B. Forced Response: after an acceleration token is placed on this scheme, deal 3 indirect damage to the
// first player (once per token). If this stage is completed, the players lose (the last stage).
[Card("27064b")]
internal sealed class HaplessPedestrians : CardScript
{
    public override void AccelerationTokensPlaced(GameEngine e, GameState s, string id, int count)
    {
        for (var i = 0; i < count; i++)
            e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, new Effect(EffectKind.IndirectDamage, id, Amount: 3))]);
        Emit(s, "Forced Response", $"Hapless Pedestrians: {3 * count} indirect damage to the first player.", id);
    }
}
// City Streets. Surging Sands (Sands.Surge). Hero Action: exhaust a character you control → remove sand counters from here
// equal to that character's ATK (limit once per round per player).
[Card(Sands.Streets)]
internal sealed class CityStreets : CardScript
{
    static string Limit(GameState s) => "city-streets:" + s.Player.Id;
    static List<string> Characters(GameState s) =>
        s.Zones[Zone.Allies].Where(c => Controls(s, c) && s.Cards[c].Ready).Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready).ToList();
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Environments].Contains(id) && s.Cards[id].Counters.GetValueOrDefault(Sands.Counter) > 0
        && s.RoundUses.GetValueOrDefault(Limit(s)) == 0 && Characters(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit(s));
        e.Pause(s, id, "City Streets: exhaust a character you control.", Characters(s)
            .Select(c => (c, $"{e.TargetName(s, c)} (ATK {e.Value(s, c, Stat.Attack)})", new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "exhaust") })).ToList());
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust a character: remove sand counters equal to its ATK";
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "exhaust" || effect.TargetId is not { } character || !s.Cards[character].Ready) { base.HandleEffect(e, s, effect); return; }
        var atk = e.Value(s, character, Stat.Attack); Exhaust(s, character);
        var counters = s.Cards[effect.SourceId].Counters; var removed = Math.Min(atk, counters.GetValueOrDefault(Sands.Counter));
        counters[Sands.Counter] -= removed;
        Emit(s, "Counter", $"City Streets: {e.TargetName(s, character)} removes {removed} sand counter(s) ({counters[Sands.Counter]} left).", effect.SourceId, character, removed);
    }
}
// Sand Form. Attach to Sandman. Forced Interrupt: when you would deal any amount of damage to Sandman, discard Sand Form
// instead → resolve Surging Sands. [star] Boost: reveal this card.
[Card("27066")]
internal sealed class SandForm : CardScript
{
    public override bool BoostRevealsCard => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // "You": damage from the players' cards, not the encounter's (a "would deal" interrupt, before tough: RR Damage).
        if (ev.Kind != EventKind.DamageWouldBeDealt || ev.Amount <= 0 || !s.Zones[Zone.Attachments].Contains(id) || ev.TargetId != s.Cards[id].AttachedTo
            || ev.SourceId is not { } source || !s.Cards.TryGetValue(source, out var card) || card.OwnerId == "encounter") yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, BeforeStatusCards: true, Resolve: () =>
        {
            Emit(s, "Prevent", $"Sand Form is discarded instead of {ev.Amount} damage to Sandman.", id);
            e.Discard(s, id);
            Sands.Surge(e, s, id);
        });
    }
}
// Sand Clone. ATK X: the sand counters on City Streets. When Defeated: resolve Surging Sands.
[Card("27067")]
internal sealed class SandClone : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => source == target && stat == Stat.Attack ? Sands.Count(s) : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id) yield return new(id, AbilityType.ForcedResponse, Resolve: () => Sands.Surge(e, s, id));
    }
}
// Dirt Trap (crisis). When Defeated: resolve Surging Sands; resolve it again.
[Card("27068")]
internal sealed class DirtTrap : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { Sands.Surge(e, s, id); Sands.Surge(e, s, id); });
    }
}
// Tidal Sands (hazard). When Revealed: place X additional threat here, X the sand counters on City Streets.
[Card("27069")]
internal sealed class TidalSands : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => s.Cards[id].Counters["threat"] += Sands.Count(s);
}
// Sandslide. When Revealed: place 2 sand counters on City Streets, then resolve its Surging Sands; if at least 1 Sandman card
// was discarded this way, you are stunned. [star] Boost: resolve this card's When Revealed.
[Card("27070")]
internal sealed class Sandslide : CardScript
{
    static void Resolve(GameEngine e, GameState s, string id)
    {
        Sands.Place(e, s, 2, id);
        if (!Sands.Surge(e, s, id).Any(c => e.Definition(s, c).SetCode == Sands.Set)) return;
        s.Player.Status.Stunned = 1; Emit(s, "Status", "Sandslide: you are stunned.", id);
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Resolve(e, s, id);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Resolve(e, s, id);
}
// Sand Storm. When Revealed: deal X indirect damage among players (divided as you choose), X the sand counters on City
// Streets. If there are none, place 3 sand counters on it and shuffle this card into the encounter deck.
[Card("27071")]
internal sealed class SandStorm : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Sands.Count(s) is var x and > 0) { e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: x, Detail: GameEngine.AmongPlayers)); return; }
        Sands.Place(e, s, 3, id);
        if (s.Cards[id].Zone == Zone.Resolving) { Move(s, id, Zone.EncounterDeck); Shuffle(s, Zone.EncounterDeck, e.Rng); Emit(s, "Shuffle", "Sand Storm is shuffled into the encounter deck.", id); }
    }
}
// Sand Smash. When Revealed (Alter-Ego): resolve Surging Sands; this card gains surge. (Hero): Sandman attacks you with +1 ATK.
[Card("27072")]
internal sealed class SandSmash : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.Hero) { e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, 1, Detail: "attack")); return; }
        Sands.Surge(e, s, id); e.Surge(s, id);
    }
}
