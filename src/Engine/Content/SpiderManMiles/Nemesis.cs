using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SpiderManMiles;

// Spider-Man (Miles Morales)'s nemesis set: Tracking Prey, Prowler, Razor Claws, Slice and Dice.

// Tracking Prey. When Revealed: if you are in alter-ego form, place 1 acceleration token here. A token on another card still
// adds threat to the main scheme in step one (RR Acceleration Token), while this card is in play.
[Card("27057")]
internal sealed class TrackingPrey : CardScript
{
    const string Token = "acceleration";
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form != Form.AlterEgo) return;
        s.Cards[id].Counters[Token] = s.Cards[id].Counters.GetValueOrDefault(Token) + 1;
        Emit(s, "Acceleration", "Tracking Prey: 1 acceleration token placed here.", id);
    }
    public override int AccelerationIcons(GameEngine e, GameState s, string id) => s.Zones[Zone.SideSchemes].Contains(id) ? s.Cards[id].Counters.GetValueOrDefault(Token) : 0;
}
// Prowler. Stalwart (printed). When Revealed: if you are in alter-ego form, give him a tough status card.
[Card(Prowler.Code)]
internal sealed class Prowler : CardScript
{
    public const string Code = "27058";
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (s.Player.Form != Form.AlterEgo) return;
        s.Cards[id].Status.Tough = 1; Emit(s, "Status", "Prowler is tough.", id);
    }
}
// Razor Claws (+2 ATK, printed). Attach to the minion with the highest printed hit points; if you cannot, it gains surge.
// [star] Attached minion's attacks gain piercing.
[Card("27059")]
internal sealed class RazorClaws : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var minions = s.Zones[Zone.Minions].ToList();
        if (minions.Count == 0) return [];
        var most = minions.Max(m => e.Definition(s, m).Health); return minions.Where(m => e.Definition(s, m).Health == most).ToList();
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Piercing && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Slice and Dice. When Revealed: Prowler attacks the player with the fewest remaining hit points (even in alter-ego form;
// a tie is the revealing player's to choose). If that attack defeats a character, or no attack was made, it gains surge.
[Card("27060")]
internal sealed class SliceAndDice : CardScript
{
    const string Attacked = "internal:slice-attacked", Defeated = "internal:slice-defeated";
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var prowler = s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == Prowler.Code);
        if (prowler is null) { e.Surge(s, id); return; }
        var players = GameEngine.PlayerOrder(s).ToList(); var fewest = players.Min(p => p.Health);
        var targets = players.Where(p => p.Health == fewest).ToList();
        if (targets.Count == 1) { Attack(e, s, id, prowler, s.Players.IndexOf(targets[0])); return; }
        e.Pause(s, id, "Slice and Dice: Prowler attacks the player with the fewest hit points.", targets
            .Select(p => ("player:" + s.Players.IndexOf(p), e.DisplayName(s, p.IdentityId), new List<Effect> { new(EffectKind.Chosen, id, prowler, s.Players.IndexOf(p), Detail: "attack") })).ToList());
    }
    static void Attack(GameEngine e, GameState s, string id, string prowler, int player) =>
        e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, player, new Effect(EffectKind.Activate, prowler, id, Detail: "attack")), new Effect(EffectKind.Chosen, id, Detail: "check")]);
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a) => s.Cards[id].Counters[Attacked] = 1;
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost || !a.Attack) return;
        var attacked = a.Home is { } home ? s.Players[home] : s.Player;
        if (attacked.Health == 0 || a.Damaged.Any(c => s.Cards.TryGetValue(c, out var card) && card.Zone != Zone.Allies && card.Zone != Zone.Identity)) s.Cards[id].Counters[Defeated] = 1;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "attack" && s.Zones[Zone.Minions].Contains(effect.TargetId!)) { Attack(e, s, id, effect.TargetId!, effect.Amount); return; }
        if (effect.Detail != "check") return;
        var attacked = s.Cards[id].Counters.Remove(Attacked); var defeated = s.Cards[id].Counters.Remove(Defeated);
        if (!attacked || defeated) e.Surge(s, id);
    }
}
