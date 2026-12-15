using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.RedSkull;

// Scenario #1 of The Rise of Red Skull (docs/rules/rise-of-red-skull-rules.md). The Experimental
// Weapons set forms a separate deck (content/scenarios.json separateDecks): a revealed card leaves
// the deck and is part of the encounter deck from then on (rulebook p. 5).
internal static class ExperimentalDeck
{
    public const string Pile = "experimental";
    public static void RevealTop(GameEngine e, GameState s, string source)
    {
        var top = s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].Pile == Pile);
        if (top is null) { Emit(s, "Experimental", "The Experimental Weapons deck is empty.", source); return; }
        s.Cards[top].Pile = null;
        e.Prepend(s, new Effect(EffectKind.RevealCard, top));
    }
}

// Every stage: while Crossbones has a Weapon attachment, his attacks gain piercing.
internal class CrossbonesVillain : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Piercing && source == target && Weapons.Armed(e, s, source) ? 1 : 0;
}
[Card("04058")] internal sealed class CrossbonesI : CrossbonesVillain;
// When Revealed: search the encounter deck and discard pile for Crossbones' Machine Gun and attach
// it to Crossbones. Shuffle the encounter deck. (Attaching is not revealing.)
[Card("04059")]
internal sealed class CrossbonesII : CrossbonesVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        var gun = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => e.Definition(s, c).Id == MachineGun.Code);
        if (gun is not null)
        {
            Move(s, gun, Zone.Attachments); s.Cards[gun].AttachedTo = id; GameEngine.Script(s, gun).InitializeInPlay(e, s, gun);
            Emit(s, "Attach", "Crossbones' Machine Gun attached to Crossbones.", gun);
        }
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// When Revealed: reveal the top card of the Experimental Weapons deck.
[Card("04060")]
internal sealed class CrossbonesIII : CrossbonesVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id) => ExperimentalDeck.RevealTop(e, s, id);
}
// The Infinity Stone and The Getaway, When Revealed: reveal the top card of the Experimental Weapons
// deck. Completing The Getaway, the last stage, loses the game.
[Card("04062b", "04063b")]
internal sealed class ExperimentalStage : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => ExperimentalDeck.RevealTop(e, s, id);
}

// Attach to Crossbones. Uses (2 per hero ammo counters). Forced Interrupt: when Crossbones attacks
// you, remove 1 ammo counter from this card and discard the top card of the encounter deck → take
// indirect damage equal to its boost icons. With no ammo left it is discarded (Uses; ruling 147).
[Card(Code)]
internal sealed class MachineGun : CardScript
{
    public const string Code = "04064";
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters["ammo"] = 2 * GameEngine.PlayerCount(s);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackInitiated || ev.SourceId != s.Cards[id].AttachedTo || ev.AtAlly || s.Cards[id].Counters.GetValueOrDefault("ammo") <= 0) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { --s.Cards[id].Counters["ammo"]; e.CountBoostIconsThen(s, id, e.DiscardEncounterCards(s, 1), "ammo"); });
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "ammo") return;
        var id = effect.SourceId; var left = s.Cards[id].Counters.GetValueOrDefault("ammo"); var icons = e.CountedIcons(s, effect.Cards);
        Emit(s, "Ammo", $"Crossbones' Machine Gun: {left} ammo left; {icons} indirect damage.", id);
        var effects = new List<Effect>();
        if (icons > 0) effects.Add(new(EffectKind.IndirectDamage, id, Amount: icons));
        if (left == 0 && s.Zones[Zone.Attachments].Contains(id)) effects.Add(new(EffectKind.Discard, id, id));
        if (effects.Count > 0) e.Prepend(s, effects.ToArray());
    }
}

// When Revealed: choose to either take 2 damage or place 1 threat on the main scheme. A tough player
// may choose the damage; tough prevents it (FFG ruling 149, March 2024).
[Card("04066")]
internal sealed class HydraBomber : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) =>
        e.Pause(s, id, "Hydra Bomber: take 2 damage or place 1 threat on the main scheme.",
            [("damage", "Take 2 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2)]),
             ("threat", "Place 1 threat on the main scheme", [new(EffectKind.AddThreat, id, s.MainScheme.CardId, 1)])]);
}
// When Revealed (Alter-Ego): surge. (Hero): discard X cards from the top of the encounter deck,
// where X is Crossbones' ATK; take 1 indirect damage for each boost icon discarded.
[Card("04067")]
internal sealed class FullAuto : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo) { e.Surge(s, id); return; }
        e.CountBoostIconsThen(s, id, e.DiscardEncounterCards(s, e.Value(s, s.Villain.CardId, Stat.Attack)), "full-auto");
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "full-auto") return;
        var icons = e.CountedIcons(s, effect.Cards);
        Emit(s, "WhenRevealed", $"Full Auto: {icons} boost icons discarded.", effect.SourceId);
        if (icons > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, effect.SourceId, Amount: icons));
    }
}
// When Revealed and Boost: give the villain a tough status card; if you cannot, heal 3 damage from it.
[Card("04068")]
internal sealed class HardAsNails : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Resolve(e, s);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Resolve(e, s);
    private static void Resolve(GameEngine e, GameState s)
    {
        var villain = s.Villain.CardId; var status = e.EnemyStatus(s, villain);
        if (status.Tough == 0) { status.Tough = 1; Emit(s, "Status", "Hard as Nails: the villain is tough.", villain); }
        else if (e.HealTargets(s).Contains(villain)) e.Heal(s, villain, 3);
    }
}
// Incite 1. When Revealed: discard cards from the top of the encounter deck until a Weapon
// attachment is discarded, then reveal that card.
[Card("04069")]
internal sealed class RaidTheArmory : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Type == "attachment" && d.Traits.Contains("Weapon")) is { } weapon) e.Prepend(s, new Effect(EffectKind.RevealCard, weapon));
    }
}
// When Defeated: Crossbones activates against the player who defeated this scheme.
[Card("04070")]
internal sealed class CrossbonesAssault : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Activate, s.Villain.CardId, id, Detail: "normal")]);
    }
}
// When Revealed: discard 1 per player cards from the top of the encounter deck; place 1 additional
// threat here for each boost icon discarded this way.
[Card("04071")]
internal sealed class CorneredStaff : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        e.CountBoostIconsThen(s, id, e.DiscardEncounterCards(s, GameEngine.PlayerCount(s)), "staff");
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "staff" && e.CountedIcons(s, effect.Cards) is var icons and > 0 && s.Zones[Zone.SideSchemes].Contains(effect.SourceId))
            e.Prepend(s, new Effect(EffectKind.AddThreat, effect.SourceId, effect.SourceId, icons));
    }
}

// Attack on Mount Athena 1A. Setup: create the Experimental Weapons deck and set it next to the main
// scheme deck. Game setup builds it from the scenario's separateDecks (content/scenarios.json).
[Card("04061a")] internal sealed class AttackOnMountAthenaSetup : CardScript;
