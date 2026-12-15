using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// Mutant Genesis scenario #2, Project Wideawake (docs/rules/mutant-genesis-rules.md), with the Zero Tolerance set it requires and
// the recommended Sentinels set. Operation Zero Tolerance holds allies the enemies defeat and cards from the players' decks
// facedown; X such cards (3 more than the number of players) lose the game.
internal static class ZeroTolerance
{
    public const string Scheme = "32104", EnergyBarrier = "32103", Night = "32087b";
    public static string? Card(GameState s) => s.Zones[Zone.SideSchemes].FirstOrDefault(c => s.Cards[c].DefinitionId == Scheme);
    public static int Under(GameState s, string ozt) => s.Zones[Zone.Captured].Count(c => s.Cards[c].AttachedTo == ozt);
    public static int Limit(GameState s) => 3 + GameEngine.PlayerCount(s);
    // Place a card facedown under Operation Zero Tolerance, wherever it is (FFG rulings 160 and 169: an ally defeated anywhere,
    // 136: Jubilee and Magneto too); then check its loss.
    public static void Place(GameEngine e, GameState s, string card, string source)
    {
        if (Card(s) is not { } ozt || !s.Cards.ContainsKey(card) || s.Cards[card].Zone is Zone.Captured) return;
        Move(s, card, Zone.Captured); s.Cards[card].AttachedTo = ozt; s.Cards[card].Counters.Clear(); s.Cards[card].Damage = 0; s.Cards[card].Status = new();
        var count = Under(s, ozt);
        Emit(s, "Captive", $"{e.Definition(s, source).Name}: a card is placed facedown under Operation Zero Tolerance ({count} of {Limit(s)}).", source, ozt, count);
        if (count >= Limit(s)) e.EndGame(s, "Defeat", $"Operation Zero Tolerance holds {count} facedown cards. {e.Definition(s, s.Villain.CardId).Name} wins.");
    }
    // "Place the top card of your deck facedown under Operation Zero Tolerance."
    public static void PlaceTopOfDeck(GameEngine e, GameState s, string source)
    {
        if (Card(s) is null || !e.EnsurePlayerDeck(s)) return;
        Place(e, s, s.Zones[Zone.PlayerDeck][0], source);
        if (s.Phase != Phase.GameOver) e.EnsurePlayerDeck(s);
    }
}
// Every SENTINEL minion of the box (Targeted for Elimination checks them without the catalog), and Nano-Sentinel Tech, which
// gives the trait to the minion it is attached to.
internal static class Sentinels
{
    public const string Trait = "Sentinel", NanoSentinelTech = "32170", Abduction = "32100", Targeted = "32107";
    static readonly HashSet<string> Minions = ["32093", "32101", "32102", "32105", "32106", "32114", "32146", "32166", "32167"];
    public static bool IsMinion(GameState s, string id) => s.Zones[Zone.Minions].Contains(id)
        && (Minions.Contains(s.Cards[id].DefinitionId) || s.Zones[Zone.Attachments].Any(a => s.Cards[a].AttachedTo == id && s.Cards[a].DefinitionId == NanoSentinelTech));
    public static bool EngagedWith(GameState s, PlayerState player) => s.Zones[Zone.Minions].Any(m => IsMinion(s, m) && s.Cards[m].AssignedTo == player.Id);
    public static string? FindInEncounter(GameState s, string code) =>
        s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == code);
}
// Sentinel (I)–(III). Toughness (II: steady; III: stalwart). When Revealed: the first player searches the encounter deck and
// discard pile for a copy of the Abduction Protocols side scheme and reveals it (shuffle). (II, III): deal each other player a
// facedown encounter card. Revealed at setup, it waits for the mulligans (its reveal may ask the players something).
[Card("32084", "32085", "32086")]
internal sealed class SentinelVillain : CardScript
{
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (s.Phase == Phase.Mulligan) { s.Cards[id].Counters[GameEngine.RevealAfterMulligan] = 1; return; }
        if (s.Cards[id].DefinitionId != "32084")
        {
            var acting = s.CurrentPlayer;
            foreach (var player in s.Players.Where(p => !p.Eliminated && s.Players.IndexOf(p) != acting)) { s.CurrentPlayer = s.Players.IndexOf(player); e.DealEncounter(s); }
            s.CurrentPlayer = acting;
        }
        var found = Sentinels.FindInEncounter(s, Sentinels.Abduction);
        Emit(s, "Search", found is null ? "Sentinel: no Abduction Protocols is found." : "Sentinel: Abduction Protocols is found and revealed.", id);
        GameEngine.AsFirstPlayer(s, id, () => RedSkull.ZolaLab.Reveal(e, s, found));
    }
}
// Night of the Sentinels 1A. Setup: set each Captive ally aside (game setup does); reveal the Operation Zero Tolerance and
// Mutants at the Mall side schemes.
[Card("32087a")]
internal sealed class NightOfTheSentinelsSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == ZeroTolerance.Scheme) is { } ozt) e.PutSideSchemeIntoPlay(s, ozt);
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == "32088a") is { } mall) e.PutSideSchemeIntoPlay(s, mall);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Night of the Sentinels 1B. No threat limit. Operation Zero Tolerance gains permanent. Forced Response: after threat is placed
// here, if there is at least 5 per player threat here, the first player places the top card of their deck facedown under
// Operation Zero Tolerance; then remove 5 per player threat from this scheme.
[Card(ZeroTolerance.Night)]
internal sealed class NightOfTheSentinels : CardScript
{
    public override bool NoThreatLimit => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.ThreatPlaced && ev.TargetId == id && s.MainScheme.CardId == id && s.MainScheme.Threat >= 5 * GameEngine.PlayerCount(s))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                var amount = 5 * GameEngine.PlayerCount(s);
                if (s.MainScheme.Threat < amount) return;
                GameEngine.AsFirstPlayer(s, id, () => ZeroTolerance.PlaceTopOfDeck(e, s, id));
                if (s.Phase == Phase.GameOver) return;
                s.MainScheme.Threat -= amount;
                Emit(s, "Threat", $"Night of the Sentinels: {amount} threat removed.", id, id, amount);
            });
    }
}
// Mutants at the Mall (acceleration). When Defeated: the first player searches the encounter deck and discard pile for a
// SENTINEL minion and reveals it. Flip this card and put Jubilee into play, discarding any other version of Jubilee from play.
[Card("32088a")]
internal sealed class MutantsAtTheMall : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                var minion = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard])
                    .FirstOrDefault(c => e.Definition(s, c).Type == "minion" && e.HasTrait(s, c, Sentinels.Trait));
                Emit(s, "Search", minion is null ? "Mutants at the Mall: no Sentinel minion is found." : $"Mutants at the Mall: {e.Definition(s, minion).Name} is found and revealed.", id);
                if (s.Cards[id].Zone == Zone.EncounterDiscard)
                {
                    var first = s.Players[s.FirstPlayer];
                    s.Cards[id] = s.Cards[id] with { DefinitionId = "32088b", ControllerId = first.Id };
                    Move(s, id, Zone.Allies); s.Cards[id].Ready = true; e.EntersPlay(s, id);
                    Emit(s, "Ally", $"Jubilee enters play under {e.DisplayName(s, first.IdentityId)}'s control.", id);
                }
                GameEngine.AsFirstPlayer(s, id, () => RedSkull.ZolaLab.Reveal(e, s, minion));
            });
    }
}
// Jubilee (Mutants at the Mall's back). Victory -1. The first player controls her; she does not count against your ally limit.
// Action: exhaust Jubilee and spend a [energy] resource → deal 2 damage to an enemy.
[Card("32088b")]
internal sealed class JubileeAlly : CardScript
{
    // RR Double-Sided Card: leaving play, she is removed from the game (Operation Zero Tolerance still takes her: FFG ruling 136).
    public override bool LeavesPlayRemoved => true;
    public override bool FollowsFirstPlayer => true;
    public override bool IgnoresAllyLimit => true;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Contains(id) && Controls(s, id) && s.Cards[id].Ready && e.EnemyTargets(s).Count > 0 && e.CanPaySymbol(s, "Energy", id);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Energy";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Ready;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, id);
        e.QueueTarget(s, id, EffectKind.Damage, 2, "damage");
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust Jubilee and spend [energy]: 2 damage to an enemy";
}
// The Captive allies, set aside at setup; Abduction Protocols puts one into play.
// Rictor. [star] Response: after Rictor attacks, deal 1 damage to the villain and each minion engaged with you.
[Card("32089")]
internal sealed class Rictor : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackResolved && ev.SourceId == id && !ev.ByIdentity && s.Zones[Zone.Allies].Contains(id))
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "rictor")]);
    }
    // The targets as it resolves, once the minion his attack defeated has left play.
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "rictor") { base.HandleEffect(e, s, effect); return; }
        e.Prepend(s, [.. GameEngine.VillainsInPlay(s).Where(v => v.Health > 0).Select(v => v.CardId)
            .Concat(s.Zones[Zone.Minions].Where(m => s.Cards[m].AssignedTo == s.Player.Id)).Where(t => e.EnemyTargets(s).Contains(t)).Select(t => new Effect(EffectKind.Damage, effect.SourceId, t, 1))]);
    }
}
// Boom Boom. [star] Response: after Boom Boom attacks an enemy, place 1 bomb counter on it. At the end of the player phase, remove
// all bomb counters from play and deal 2 damage to each enemy for each bomb counter removed from it this way.
[Card("32090")]
internal sealed class BoomBoom : CardScript
{
    public const string Bomb = "bomb";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackResolved && ev.SourceId == id && !ev.ByIdentity && ev.TargetId is { } enemy && s.Zones[Zone.Allies].Contains(id))
            yield return new(id, AbilityType.Response, Resolve: () =>
            {
                if (!e.EnemyTargets(s).Contains(enemy)) return;
                s.Cards[enemy].Counters[Bomb] = s.Cards[enemy].Counters.GetValueOrDefault(Bomb) + 1;
                Emit(s, "Counter", $"Boom Boom places a bomb counter on {e.TargetName(s, enemy)}.", id, enemy);
            });
        if (ev.Kind == EventKind.PlayerTurnEnded && s.Cards.Values.Any(c => c.Counters.GetValueOrDefault(Bomb) > 0))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                var bombed = s.Cards.Values.Where(c => c.Counters.GetValueOrDefault(Bomb) > 0).Select(c => (c.Id, Count: c.Counters[Bomb])).ToList();
                foreach (var (enemy, _) in bombed) s.Cards[enemy].Counters.Remove(Bomb);
                e.Prepend(s, [.. bombed.Where(b => e.EnemyTargets(s).Contains(b.Id)).Select(b => new Effect(EffectKind.Damage, id, b.Id, 2 * b.Count))]);
                Emit(s, "Counter", $"Boom Boom's bomb counters go off: {string.Join(", ", bombed.Select(b => $"{2 * b.Count} damage to {e.TargetName(s, b.Id)}"))}.", id);
            });
    }
}
// Cannonball. [star] Cannonball takes 1 less consequential damage after he attacks and defeats a minion.
[Card("32091")]
internal sealed class Cannonball : CardScript
{
    public override int ConsequentialDamageReduction(GameEngine e, GameState s, string id) => s.Cards[id].Counters.ContainsKey(GameEngine.DefeatedMinionByAttack) ? 1 : 0;
}
// Wolfsbane. [star] Wolfsbane's attacks gain piercing.
[Card("32092")]
internal sealed class Wolfsbane : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Piercing && source == target && s.Zones[Zone.Allies].Contains(source) ? 1 : 0;
}
// Sentinel Mark IV. Guard. Patrol. [star] Boost: put Sentinel Mark IV into play engaged with you.
[Card("32093")]
internal sealed class SentinelMarkIV : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
}
// Gauntlet Beam. Attach to the villain (+1 ATK printed). The villain's attacks gain piercing and ranged. Hero Action: spend
// [physical][physical][physical] → discard this card. [star] Boost: exhaust your identity.
[Card("32094")]
internal sealed class GauntletBeam : RemoveAttachment
{
    protected override string Symbols => "Physical,Physical,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword is Keyword.Piercing or Keyword.Ranged && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[s.Player.IdentityId].Ready) { Exhaust(s, s.Player.IdentityId); Emit(s, "Boost", "Gauntlet Beam exhausts your identity.", id); }
    }
}
// Learning A.I. Attach to the villain (+1 SCH printed). The villain gains retaliate 1. Hero Action: spend [mental][mental][mental] →
// discard this card. [star] Boost: attach this card to the villain.
[Card("32095")]
internal sealed class LearningAI : RemoveAttachment
{
    protected override string Symbols => "Mental,Mental,Mental";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    { if (s.Activation is { } a && a.EnemyId == s.Cards[id].AttachedTo && !a.Attack) a.Amount += e.Definition(s, id).Scheme; }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.AttachEncounterCard(s, id, s.Villain.CardId);
}
// Adaptive Armor. Attach to the villain. The villain gets +8 hit points. Hero Action: spend [energy][energy][energy] → discard
// this card. [star] Boost: attach this card to the villain.
[Card("32096")]
internal sealed class AdaptiveArmor : RemoveAttachment
{
    protected override string Symbols => "Energy,Energy,Energy";
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 8 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.AttachEncounterCard(s, id, s.Villain.CardId);
}
// Self-Repair. When Revealed: discard each status card from the villain; give it a tough status card and heal 5 damage from it.
// [star] Boost: give the villain a tough status card.
[Card("32097")]
internal sealed class SelfRepair : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var villain = s.Villain.CardId; var status = e.EnemyStatus(s, villain);
        status.Stunned = 0; status.Confused = 0; status.Tough = 0; status.HeldStun = 0; status.HeldConfuse = 0;
        e.GiveTough(s, villain);
        if (e.HealTargets(s).Contains(villain)) e.Heal(s, villain, 5);
        Emit(s, "WhenRevealed", "Self-Repair: the villain's status cards are discarded; it is tough and heals 5.", id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (e.GiveTough(s, s.Villain.CardId)) Emit(s, "Boost", "Self-Repair: the villain is tough.", id);
    }
}
// Mutant Detected. When Revealed: choose: place the top card of your deck facedown under Operation Zero Tolerance, or the villain
// and each minion engaged with you attack you (even in alter-ego form).
[Card("32098")]
internal sealed class MutantDetected : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var options = new List<(string, string, List<Effect>)>();
        if (ZeroTolerance.Card(s) is not null) options.Add(("deck", "Place the top card of your deck under Operation Zero Tolerance", [new(EffectKind.Chosen, id, Detail: "deck")]));
        options.Add(("attack", "The villain and each minion engaged with you attack you", [new(EffectKind.Chosen, id, Detail: "attack")]));
        e.Pause(s, id, "Mutant Detected: choose one.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "deck") { ZeroTolerance.PlaceTopOfDeck(e, s, id); return; }
        if (effect.Detail != "attack") { base.HandleEffect(e, s, effect); return; }
        e.Prepend(s, [new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"),
            .. s.Zones[Zone.Minions].Where(m => s.Cards[m].AssignedTo == s.Player.Id).Select(m => new Effect(EffectKind.Activate, m, id, Detail: "attack"))]);
    }
}
// Warn the Others (obligation, in the Project Wideawake set). It stays in your play area. Forced Response: after your turn ends,
// place this card facedown under Operation Zero Tolerance. Alter-Ego Action: exhaust your identity → discard this card.
[Card("32099")]
internal sealed class WarnTheOthers : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports); s.Cards[id].Ready = true; e.EntersPlay(s, id);
        Emit(s, "Obligation", "Warn the Others stays in your play area.", id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnEnded && s.Zones[Zone.Supports].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (!s.Zones[Zone.Supports].Contains(id)) return;
                if (ZeroTolerance.Card(s) is null) { e.Discard(s, id); Emit(s, "Discard", "Warn the Others: Operation Zero Tolerance is not in play; it is discarded.", id); return; }
                ZeroTolerance.Place(e, s, id, id);
            });
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId); e.Discard(s, id);
        Emit(s, "Action", "Warn the Others is discarded.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust your identity: discard Warn the Others";
}
// Abduction Protocols (crisis). Hinder 2 per player. Victory 2. When Defeated: the player who defeated this scheme takes 1 random
// set-aside CAPTIVE ally and puts it into play under their control.
[Card(Sentinels.Abduction)]
internal sealed class AbductionProtocols : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                var captives = RedSkull.Captives.SetAside(e, s);
                if (captives.Count == 0) { Emit(s, "Captive", "Abduction Protocols: no Captive ally is set aside.", id); return; }
                var ally = captives[e.Rng.Next(s.Random, captives.Count)];
                // A scenario-specific player card under your control (RR Ownership and Control), as Captured by Hydra's.
                s.Cards[ally] = s.Cards[ally] with { OwnerId = s.Player.Id };
                Move(s, ally, Zone.Allies); s.Cards[ally].Ready = true; e.EntersPlay(s, ally);
                Emit(s, "Rescue", $"Abduction Protocols: {e.Definition(s, ally).Name} enters play under your control.", ally);
                if (e.CountedAllies(s) > e.AllyLimit(s)) e.Prepend(s, new Effect(EffectKind.AllyLimit, ally));
            });
    }
}
// Sentinel Mark II. When Revealed: if Operation Zero Tolerance is in play, Sentinel Mark II gains surge. Otherwise, search the
// encounter deck and discard pile for the Operation Zero Tolerance side scheme and reveal it (shuffle).
[Card("32101")]
internal sealed class SentinelMarkII : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (ZeroTolerance.Card(s) is not null) { e.Surge(s, id); return; }
        var found = Sentinels.FindInEncounter(s, ZeroTolerance.Scheme);
        Emit(s, "Search", found is null ? "Sentinel Mark II: Operation Zero Tolerance is not found." : "Sentinel Mark II: Operation Zero Tolerance is found and revealed.", id);
        RedSkull.ZolaLab.Reveal(e, s, found);
    }
}
// Sentinel Mark III. Toughness. When Revealed: search the encounter deck and discard pile for the Energy Barrier attachment and
// attach it to this minion (its "attach to" text ignored: no tough status card; FFG ruling 53). [star] Boost: you are stunned. If
// you are already stunned, take 2 damage.
[Card("32102")]
internal sealed class SentinelMarkIII : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        var barrier = Sentinels.FindInEncounter(s, ZeroTolerance.EnergyBarrier);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        if (barrier is null) { Emit(s, "Search", "Sentinel Mark III: no Energy Barrier is found.", id); return; }
        s.Cards[barrier].Counters[SentinelEnergyBarrier.ByEffect] = 1; e.AttachEncounterCard(s, barrier, id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Player.Status.Stunned > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
        else { s.Player.Status.Stunned = 1; Emit(s, "Status", "Sentinel Mark III: you are stunned.", id); }
    }
}
// Energy Barrier. Attach to a SENTINEL minion without Energy Barrier attached and give it a tough status card; otherwise this card
// gains surge. +2 ATK (printed). [star] Forced Response: after attached minion attacks, give it a tough status card.
[Card(ZeroTolerance.EnergyBarrier)]
internal sealed class SentinelEnergyBarrier : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        [.. s.Zones[Zone.Minions].Where(m => e.HasTrait(s, m, Sentinels.Trait) && !s.Zones[Zone.Attachments].Any(a => s.Cards[a].AttachedTo == m && s.Cards[a].DefinitionId == ZeroTolerance.EnergyBarrier))];
    // Attached by another card's ability (Sentinel Mark III, Mark VIII), its "attach to" text is ignored: no tough status card
    // (FFG rulings 53, 66).
    public const string ByEffect = "internal:attached-by-effect";
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    {
        if (!s.Cards[id].Counters.Remove(ByEffect) && s.Cards[id].AttachedTo is { } m && s.Zones[Zone.Minions].Contains(m) && e.GiveTough(s, m))
            Emit(s, "Status", $"Energy Barrier gives {e.TargetName(s, m)} a tough status card.", id, m);
        if (s.Activation is { Attack: true } a && a.EnemyId == s.Cards[id].AttachedTo) a.Amount += e.Definition(s, id).Attack;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && s.Zones[Zone.Attachments].Contains(id) && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (s.Cards[id].AttachedTo is { } m && s.Zones[Zone.Minions].Contains(m) && e.GiveTough(s, m)) Emit(s, "Status", $"Energy Barrier gives {e.TargetName(s, m)} a tough status card.", id, m);
            });
    }
}
// Operation Zero Tolerance (Zero Tolerance set). Forced Response: after an enemy attacks and defeats an ally, place that ally
// facedown under this scheme. If there are X facedown cards under it, the players lose (X = 3 + players). Night of the Sentinels
// gives it permanent: it stays in play at 0 threat. Leaving play, its facedown cards go to their owners' discard piles.
[Card(ZeroTolerance.Scheme)]
internal sealed class OperationZeroTolerance : CardScript
{
    public override bool DiscardCapturedOnLeave => true;
    public override bool PersistsAtZeroThreat(GameEngine e, GameState s, string id) => s.MainScheme.CardId is { } m && s.Cards[m].DefinitionId == ZeroTolerance.Night;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyLeftPlay && ev.Amount == 1 && s.Activation is { Attack: true } && ev.SourceId is { } ally && s.Zones[Zone.SideSchemes].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => ZeroTolerance.Place(e, s, ally, id));
    }
}
// Sentinel Mark V. When Revealed: if Targeted for Elimination is attached to your identity, Sentinel Mark V attacks you (even in
// alter-ego form). Otherwise, search the encounter deck and discard pile for Targeted for Elimination and reveal it.
[Card("32105")]
internal sealed class SentinelMarkV : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (s.Zones[Zone.Attachments].Any(a => s.Cards[a].DefinitionId == Sentinels.Targeted && s.Cards[a].AttachedTo == s.Player.IdentityId))
        { Emit(s, "WhenRevealed", "Sentinel Mark V attacks you.", id); e.Prepend(s, new Effect(EffectKind.Activate, id, Detail: "attack")); return; }
        var found = Sentinels.FindInEncounter(s, Sentinels.Targeted);
        Emit(s, "Search", found is null ? "Sentinel Mark V: Targeted for Elimination is not found." : "Sentinel Mark V: Targeted for Elimination is found and revealed.", id);
        RedSkull.ZolaLab.Reveal(e, s, found);
    }
}
// Sentinel Mark VI. Quickstrike. [star] Boost: if Targeted for Elimination is attached to an identity, deal this card to that
// player as a facedown encounter card.
[Card("32106")]
internal sealed class SentinelMarkVI : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Zones[Zone.Attachments].FirstOrDefault(c => s.Cards[c].DefinitionId == Sentinels.Targeted && s.Players.Any(p => p.IdentityId == s.Cards[c].AttachedTo)) is not { } targeted) return;
        var player = s.Players.First(p => p.IdentityId == s.Cards[targeted].AttachedTo);
        Move(s, id, Zone.DealtEncounter); s.Cards[id] = s.Cards[id] with { AssignedTo = player.Id };
        Emit(s, "Deal", $"Sentinel Mark VI is dealt to {e.DisplayName(s, player.IdentityId)} as a facedown encounter card.", id);
    }
}
// Targeted for Elimination. Attach to your identity if a copy is not attached to you; otherwise this card gains surge. While you are
// engaged with a SENTINEL minion, you cannot change from hero form to alter-ego form. Action: exhaust your identity → discard this
// card.
[Card(Sentinels.Targeted)]
internal sealed class TargetedForElimination : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Attachments].Any(a => a != id && s.Cards[a].DefinitionId == Sentinels.Targeted && s.Cards[a].AttachedTo == s.Player.IdentityId) ? [] : [s.Player.IdentityId];
    public override bool BlocksAlterEgoChange(GameState s, string id) =>
        s.Cards[id].AttachedTo is { } identity && s.Players.FirstOrDefault(p => p.IdentityId == identity) is { } player && Sentinels.EngagedWith(s, player);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].AttachedTo == s.Player.IdentityId && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId); e.Discard(s, id);
        Emit(s, "Action", "Targeted for Elimination is discarded.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust your identity: discard Targeted for Elimination";
}
// Relentless Robots (hazard). Each player engaged with a SENTINEL minion cannot thwart this scheme.
[Card("32108")]
internal sealed class RelentlessRobots : CardScript
{
    public override bool ThwartCostPayable(GameEngine e, GameState s, string id) => !Sentinels.EngagedWith(s, s.Player);
}
