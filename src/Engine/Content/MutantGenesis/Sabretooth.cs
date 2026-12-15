using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// Mutant Genesis scenario #1, Sabretooth (MC32; docs/rules/mutant-genesis-rules.md). Robert Kelly, a scenario ally, begins
// attached to Find the Senator, in play but under no player's control and with a blank text box; defeating that side scheme
// gives him to the first player. If he leaves play, the players lose.
internal static class Senator
{
    public const string Kelly = "32066", FindTheSenator = "32065a", ProtectTheSenator = "32065b";
    public static string? Card(GameState s) => s.Cards.Values.FirstOrDefault(c => c.DefinitionId == Kelly && c.Zone is Zone.Allies or Zone.Attachments)?.Id;
    // Attached to Find the Senator: no player's character, so encounter cards damage and heal him directly.
    public static bool Attached(GameState s, string kelly) => s.Cards[kelly].Zone == Zone.Attachments;
    // "If Robert Kelly leaves play, the players lose the game": once he has entered play (he is set aside until setup).
    public static string? Lost(GameState s) =>
        s.Cards.Values.FirstOrDefault(c => c.DefinitionId == Kelly) is { } kelly && kelly.Zone is not (Zone.SetAside or Zone.Allies or Zone.Attachments)
            ? "Robert Kelly left play. Sabretooth wins." : null;
    public static void Damage(GameEngine e, GameState s, int amount, string source)
    {
        if (Card(s) is not { } kelly || amount <= 0) return;
        if (!Attached(s, kelly)) { e.Prepend(s, [.. GameEngine.AsCharacterPlayer(s, kelly, new Effect(EffectKind.DamageFriendly, source, kelly, amount))]); return; }
        var card = s.Cards[kelly]; card.Damage += amount;
        Emit(s, "Damage", $"Robert Kelly took {amount} damage.", source, kelly, amount);
        if (card.Damage >= e.HitPoints(s, kelly)) e.Discard(s, kelly, defeated: true);
    }
    // Encounter cards heal him (Medical Emergency), whatever Protect the Senator forbids player cards.
    public static void Heal(GameEngine e, GameState s, int amount, string source)
    {
        if (Card(s) is not { } kelly || s.Cards[kelly].Damage == 0) return;
        var healed = Math.Min(amount, s.Cards[kelly].Damage); s.Cards[kelly].Damage -= healed;
        Emit(s, "Heal", $"Robert Kelly healed {healed} damage.", source, kelly, healed);
    }
    public static bool IsSabretooth(GameEngine e, GameState s, string id) => GameEngine.IsVillain(s, id) && e.Definition(s, id).SetCode == "sabretooth";
}
// Sabretooth (I)–(III). Forced Response: after Sabretooth activates against you, discard the top card of the encounter deck.
// Heal damage from Sabretooth equal to the number of boost icons discarded this way (counted, as Luminous's).
[Card("32060", "32061", "32062")]
internal sealed class SabretoothStage : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && ev.SourceId == id && !ev.AtAlly)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "discard")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "discard") { e.CountBoostIconsThen(s, id, e.DiscardEncounterCards(s, 1), "heal"); return; }
        if (effect.Detail != "heal") { base.HandleEffect(e, s, effect); return; }
        var icons = e.CountedIcons(s, effect.Cards);
        Emit(s, "ForcedResponse", $"Sabretooth discards {icons} boost icon(s).", id, amount: icons);
        if (icons > 0 && e.HealTargets(s).Contains(id)) e.Heal(s, id, icons);
    }
}
// Stalked by Sabretooth 1A. Setup: put the Find the Senator side scheme into play and attach Robert Kelly to it. While attached,
// he is in play but under no player's control.
[Card("32063a")]
internal sealed class StalkedBySabretoothSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        var scheme = s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == Senator.FindTheSenator);
        var kelly = s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == Senator.Kelly);
        if (scheme is null || kelly is null) return;
        e.PutSideSchemeIntoPlay(s, scheme);
        e.AttachEncounterCard(s, kelly, scheme);
    }
}
// Stalked by Sabretooth 1B. No threat limit (it advances when Find the Senator is defeated). Forced Response: after resolving step 1 of the villain phase, deal 2 damage to Robert Kelly (3
// instead if there is at least 6 per player threat here). While he is attached to Find the Senator, his text box is blank. If
// he leaves play, the players lose.
[Card("32063b")]
internal sealed class StalkedBySabretooth : CardScript
{
    public override bool NoThreatLimit => true;
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id)
    {
        var amount = s.MainScheme.Threat >= 6 * GameEngine.PlayerCount(s) ? 3 : 2;
        Emit(s, "ForcedResponse", $"Stalked by Sabretooth: {amount} damage to Robert Kelly.", id);
        Senator.Damage(e, s, amount, id);
    }
    public override string? LossCondition(GameEngine e, GameState s, string id) => Senator.Lost(s);
}
// The Injured Senator 2A. When Revealed: deal each player a facedown encounter card.
[Card("32064a")]
internal sealed class TheInjuredSenatorReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => GameEngine.EachPlayer(s, id, () => e.DealEncounter(s));
}
// The Injured Senator 2B. When Completed: defeat Robert Kelly (the last stage: the players lose). If he leaves play, the players
// lose.
[Card("32064b")]
internal sealed class TheInjuredSenator : CardScript
{
    public override string? LossCondition(GameEngine e, GameState s, string id) => Senator.Lost(s);
}
// Find the Senator. Robert Kelly cannot be healed by player card effects and cannot have upgrades attached (attached, he is no
// player's to heal or attach to). When Defeated: the first player detaches him and takes control of him; advance to main
// scheme 2A; flip this card (Protect the Senator) and place it next to the main scheme.
[Card(Senator.FindTheSenator)]
internal sealed class FindTheSenator : CardScript
{
    // Before the scheme leaves play, so Robert Kelly is not discarded with it.
    public override bool DefeatedRemovesFromGame(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Attachments].FirstOrDefault(c => s.Cards[c].DefinitionId == Senator.Kelly && s.Cards[c].AttachedTo == id) is { } kelly)
        {
            var first = s.Players[s.FirstPlayer];
            s.Cards[kelly] = s.Cards[kelly] with { ControllerId = first.Id, AttachedTo = null };
            Move(s, kelly, Zone.Allies); s.Cards[kelly].Ready = true;
            Emit(s, "Control", $"Robert Kelly is detached and under {e.DisplayName(s, first.IdentityId)}'s control.", id, kelly);
        }
        return false;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                // Advance only from stage 1 (the main scheme may have advanced already).
                if (s.Cards[s.MainScheme.CardId].DefinitionId == "32063b") e.AdvanceMainSchemeStage(s);
                if (s.Phase == Phase.GameOver || s.Cards[id].Zone != Zone.EncounterDiscard) return;
                s.Cards[id] = s.Cards[id] with { DefinitionId = Senator.ProtectTheSenator };
                e.PutEnvironmentIntoPlay(s, id);
            });
    }
}
// Protect the Senator. Robert Kelly cannot be healed by player card effects and cannot have upgrades attached. Hero Response:
// after your hero defends against an attack from Sabretooth, spend 2 resources of any type → ready your hero. Only the player who
// controls Robert Kelly can trigger this ability.
[Card(Senator.ProtectTheSenator)]
internal sealed class ProtectTheSenator : CardScript
{
    // RR Double-Sided Card: leaving play, it is removed from the game.
    public override bool LeavesPlayRemoved => true;
    public override bool BlocksHealing(GameEngine e, GameState s, string id, string target) =>
        s.Zones[Zone.Environments].Contains(id) && s.Cards.TryGetValue(target, out var card) && card.DefinitionId == Senator.Kelly;
    public override int WindowAbilityCost => 2;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && s.Zones[Zone.Environments].Contains(id) && Senator.IsSabretooth(e, s, w.SourceId)
        && Senator.Card(s) is { } kelly && !Senator.Attached(s, kelly) && Controls(s, kelly) && s.Player.Form == Form.Hero
        && !s.Cards[s.Player.IdentityId].Ready && e.CanAfford(s, id, 2);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Ready(s, s.Player.IdentityId);
        Emit(s, "Response", $"Protect the Senator readies {e.TargetName(s, s.Player.IdentityId)}.", id);
        return false;
    }
}
// Robert Kelly. The first player controls him; he does not count against your ally limit and cannot have player cards
// attached. Forced Interrupt: when an enemy resolves an undefended attack against you, deal that damage to him (all of it, even
// indirect damage, up to his remaining hit points: FFG rulings 41 and 221). Attached to Find the Senator, his text box is blank.
[Card(Senator.Kelly)]
internal sealed class RobertKelly : CardScript
{
    public override bool FollowsFirstPlayer => true;
    public override bool IgnoresAllyLimit => true;
    public override bool RefusesPlayerAttachments(GameEngine e, GameState s, string id) => true;
    public override bool TakesUndefendedAttacks(GameEngine e, GameState s, string id) => s.Cards[id].Zone == Zone.Allies;
}
// Adamantium Claws. Attach to Sabretooth (+1 ATK printed). Sabretooth's attacks gain piercing. Hero Action: spend
// [energy][mental][physical] → discard this card. [star] Boost: attach this card to Sabretooth (it counts for this activation).
[Card("32067")]
internal sealed class AdamantiumClaws : RemoveAttachment
{
    protected override string Symbols => "Energy,Mental,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Piercing && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    { if (s.Activation is { } a && a.EnemyId == s.Cards[id].AttachedTo) a.Amount += a.Attack ? e.Definition(s, id).Attack : e.Definition(s, id).Scheme; }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.AttachEncounterCard(s, id, s.Villain.CardId);
}
// Animal Ferocity. Attach to Sabretooth. Sabretooth gains stalwart. Hero Action: spend [energy][mental][physical] → discard this
// card. [star] Boost: attach this card to Sabretooth.
[Card("32068")]
internal sealed class AnimalFerocity : RemoveAttachment
{
    protected override string Symbols => "Energy,Mental,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Stalwart && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.AttachEncounterCard(s, id, s.Villain.CardId);
}
// Sabretooth Strikes. When Revealed: deal 1 damage to Robert Kelly. You may exhaust your hero to prevent this. [star] Boost: if
// this attack defeats an ally, place 2 threat on the main scheme.
[Card("32069")]
internal sealed class SabretoothStrikes : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Senator.Card(s) is null) return;
        var options = new List<(string, string, List<Effect>)> { ("damage", "Robert Kelly takes 1 damage", [new(EffectKind.Chosen, id, Detail: "damage")]) };
        if (s.Player.Form == Form.Hero && s.Cards[s.Player.IdentityId].Ready) options.Add(("exhaust", "Exhaust your hero to prevent it", [new(EffectKind.Chosen, id, Detail: "exhaust")]));
        e.Pause(s, id, "Sabretooth Strikes: deal 1 damage to Robert Kelly.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "damage") Senator.Damage(e, s, 1, effect.SourceId);
        else if (effect.Detail == "exhaust") { Exhaust(s, s.Player.IdentityId); Emit(s, "Prevent", "Sabretooth Strikes: you exhaust your hero to protect Robert Kelly.", effect.SourceId); }
        else base.HandleEffect(e, s, effect);
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (!asBoost || !a.Attack || a.DefenderId is not { } defender || defender == s.Player.IdentityId || !s.Cards.TryGetValue(defender, out var ally)
            || e.Definition(s, defender).Type != "ally" || ally.Zone == Zone.Allies) return;
        Emit(s, "Boost", "Sabretooth Strikes: the attack defeated an ally; 2 threat on the main scheme.", id);
        e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
    }
}
// Unrelenting Savage. When Revealed (Alter-Ego): Sabretooth schemes; if he has no sustained damage, +1 SCH for this activation.
// When Revealed (Hero): Sabretooth attacks you; if he has no sustained damage, +1 ATK for this activation.
[Card("32070")]
internal sealed class UnrelentingSavage : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: s.Player.Form == Form.Hero ? "attack" : "scheme"));
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a)
    {
        if (GameEngine.IsVillain(s, a.EnemyId) && GameEngine.VillainOf(s, a.EnemyId) is { } v && v.Health == v.MaxHealth)
        { a.Amount++; Emit(s, "Activation", $"Unrelenting Savage: Sabretooth has no damage; +1 {(a.Attack ? "ATK" : "SCH")}.", id); }
    }
}
// Medical Emergency. Hinder 2 per player. Victory 1. When Defeated: heal 2 damage from Robert Kelly.
[Card("32071")]
internal sealed class MedicalEmergency : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Senator.Heal(e, s, 2, id));
    }
}
// Feral Rage. When Defeated: Sabretooth attacks the player who defeated this scheme (even in alter-ego form).
[Card("32072")]
internal sealed class FeralRage : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack")]);
    }
}
