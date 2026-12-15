using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// The Ship Command modular set of The Galaxy's Most Wanted (docs/rules/galaxys-most-wanted-rules.md). Its Milano is an
// encounter support that begins the game in play (Setup) under the first player's control and moves with the first
// player token ("The first player controls the Milano": RR Ownership and Control, control changes only as an ability
// says, and this one names the first player).
internal static class Milano
{
    public const string Code = "16142";
    public static string? Card(GameState s) => s.Cards.Values.FirstOrDefault(c => c.DefinitionId == Code && c.Zone == Zone.Supports)?.Id;
    public static bool Ready(GameState s) => Card(s) is { } id && s.Cards[id].Ready;
    public static void Exhaust(GameState s, string source)
    {
        var id = Card(s) ?? throw new RuleViolation("The Milano is not in play");
        Operations.Exhaust(s, id); Emit(s, "Exhaust", "Exhausted the Milano.", id, source);
    }
    // "First Player Action": only the player holding the first player token may use it.
    public static bool FirstPlayerActs(GameState s) => s.CurrentPlayer == s.FirstPlayer;
}
// Permanent. Setup. Piloting — Resource: exhaust the Milano → generate a [wild] resource for any player. Not as part of an
// ability whose cost exhausts the Milano itself (Rogue Vessel: "Exhaust the Milano and spend 2 resources").
[Card(Milano.Code)]
internal sealed class MilanoSupport : CardScript
{
    public override bool FollowsFirstPlayer => true;
    public override bool ResourceForAnyPlayer => true;
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) => payingFor is null || GameEngine.Script(s, payingFor) is not (MilanoPaidAction or KreeCommandShip);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Milano.Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Piloting: exhaust the Milano → a wild resource for any player.", "Requires a ready Milano."));
}
// "First Player Action: Exhaust the Milano → …" on an encounter card in play.
internal abstract class MilanoAction : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => Milano.FirstPlayerActs(s) && Milano.Ready(s) && Usable(e, s, id);
    protected abstract bool Usable(GameEngine e, GameState s, string id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) { Milano.Exhaust(s, id); Resolve(e, s, id); }
    protected abstract void Resolve(GameEngine e, GameState s, string id);
}
// "First Player Action: Exhaust the Milano → remove 3 threat from this scheme." The scheme's own ability removes the threat,
// not a player and not a thwart: neither patrol nor crisis stops it (FFG ruling, Nov 2024, on Library Labyrinth, by analogy).
internal class MilanoThwart : MilanoAction
{
    protected override bool Usable(GameEngine e, GameState s, string id) => Threat(s, id) > 0;
    public static int Threat(GameState s, string id) => id == s.MainScheme.CardId ? s.MainScheme.Threat : s.Cards[id].Counters.GetValueOrDefault("threat");
    protected override void Resolve(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, id, 3, Detail: GameEngine.ByEncounterCard));
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust the Milano: remove 3 threat from " + e.Definition(s, id).Name;
}
// "First Player Action: Exhaust the Milano and spend N resources → …": the resources are paid, then the Milano exhausts.
internal abstract class MilanoPaidAction : CardScript
{
    protected abstract int Resources { get; }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => Milano.FirstPlayerActs(s) && Milano.Ready(s) && e.CanAfford(s, id, Resources);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => Resources;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => Milano.FirstPlayerActs(s) && Milano.Ready(s) && s.Cards[id].Zone == Zone.Environments;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) { Milano.Exhaust(s, id); Resolve(e, s, id); }
    protected abstract void Resolve(GameEngine e, GameState s, string id);
}
// Surge. Forced Interrupt: when the villain phase ends, deal 1 damage to each player. First Player Action: exhaust the
// Milano and spend 2 resources of any type → discard this card.
[Card("16143")]
internal sealed class RogueVessel : MilanoPaidAction
{
    protected override int Resources => 2;
    protected override void Resolve(GameEngine e, GameState s, string id) => e.Discard(s, id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.RoundEnded || s.Cards[id].Zone != Zone.Environments) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Effects: GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)]));
    }
}
// Hinder 3 per player; an amplify icon. First Player Action: exhaust the Milano → remove 3 threat from this scheme.
[Card("16144")] internal sealed class Cannonade : MilanoThwart;

// Peril. When Revealed: choose one: exhaust the Milano; spend the printed resources; or a consequence for the first
// player. The player may exhaust the Milano without controlling it (rulebook FAQ: the option is given to them).
internal abstract class ShipCommandTreachery : EncounterPayment
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Offer(e, s, id);
    protected override IEnumerable<(string, string, List<Effect>)> OtherChoices(GameEngine e, GameState s, string id) =>
        Milano.Ready(s) ? [("milano", "Exhaust the Milano", [new(EffectKind.Chosen, id, Detail: "milano")])] : [];
    protected override List<Effect> Alternative(GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "first-player")];
    protected override void ResolveAlternative(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "milano") { Milano.Exhaust(s, effect.SourceId); return; }
        GameEngine.AsFirstPlayer(s, effect.SourceId, () => FirstPlayer(e, s, effect.SourceId));
    }
    protected abstract void FirstPlayer(GameEngine e, GameState s, string id);
}
[Card("16145")]
internal sealed class BlindSide : ShipCommandTreachery
{
    protected override string[] Required => ["Physical", "Physical"];
    protected override string AlternativeLabel => "Stun the first player";
    protected override void FirstPlayer(GameEngine e, GameState s, string id) { s.Player.Status.Stunned = 1; Emit(s, "Status", "Blind Side: " + e.DisplayName(s, s.Player.IdentityId) + " is stunned.", id); }
}
[Card("16146")]
internal sealed class HullBreach : ShipCommandTreachery
{
    protected override string[] Required => ["Mental", "Mental"];
    protected override string AlternativeLabel => "Deal 3 damage to the first player";
    protected override void FirstPlayer(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 3));
}
[Card("16147")]
internal sealed class PowerSiphon : ShipCommandTreachery
{
    protected override string[] Required => ["Energy", "Energy"];
    protected override string AlternativeLabel => "Discard 1 card at random from the first player's hand";
    protected override void FirstPlayer(GameEngine e, GameState s, string id) => e.RandomDiscard(s);
}
// When Revealed (Alter-Ego): you may exhaust the Milano; if you do not, the villain schemes with +1 SCH. (Hero): you may
// exhaust the Milano; if you do not, the villain attacks you with +1 ATK.
[Card("16148")]
internal sealed class SpecialDelivery : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hero = s.Player.Form == Form.Hero;
        var activation = new Effect(EffectKind.Activate, s.Villain.CardId, id, 1, Detail: hero ? "attack" : "scheme");
        if (!Milano.Ready(s)) { e.Prepend(s, activation); return; }
        e.Pause(s, id, "Special Delivery: exhaust the Milano, or the villain " + (hero ? "attacks you with +1 ATK." : "schemes with +1 SCH."),
            [("milano", "Exhaust the Milano", [new(EffectKind.Chosen, id, Detail: "milano")]), ("villain", hero ? "The villain attacks with +1 ATK" : "The villain schemes with +1 SCH", [activation])]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Milano.Exhaust(s, effect.SourceId);
}
