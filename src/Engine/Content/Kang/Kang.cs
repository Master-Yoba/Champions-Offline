using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Kang;

// The Once and Future Kang scenario (pack toafk, set kang; docs/rules/once-and-future-kang-insert.md). Solo: one game
// area. Kang (I) → stage 2 (The Master of Time) reveals a random stage 3A with its Kang (II) → Kang (III) at stage 4A.
// Counters on the game state (s.Counters):
//   kang:advance-at-end  Kang (I) was defeated: advance to stage 2 at the end of the phase.
//   kang:stage3          index (1–4) of the stage 3A revealed; its Kang (II) is the next villain stage.
//   kang:join-at-end     Kang (II) was defeated or stage 3B completed: go to stage 4A at the end of the phase.
//   kang:stage4          stage 4A was reached: Kang (III) is the next villain stage.
//   kang:held-acceleration  acceleration tokens on The Master of Time (stage 2B), which affect the players again at 4A.
internal static class KangScenario
{
    public const string Dominion = "11023";
    public static readonly string[] Stage3B = ["11009b", "11010b", "11011b", "11012b"];
    public static readonly string[] Standard2 = ["11002", "11003", "11004", "11005"], Expert2 = ["11035", "11036", "11037", "11038"];
    public static bool Expert(GameState s) => s.Setup.Difficulty == "expert";
    public static string[] KangII(GameState s) => Expert(s) ? Expert2 : Standard2;
    public static int Obligations(GameEngine e, GameState s) => s.Zones[Zone.Supports].Count(id => e.Definition(s, id).Type == "obligation");
    // The end of the player phase (the last player's turn) or of the round.
    public static bool AtEndOfPhase(GameEvent ev) => ev.Kind == EventKind.RoundEnded || ev.Kind == EventKind.PlayerTurnEnded && ev.Amount == 1;

    // Stage 2A: tokens and side schemes go to The Master of Time; a random stage 3A replaces it as your main scheme.
    public static void AdvanceToStageTwo(GameEngine e, GameState s)
    {
        s.Counters.Remove("kang:advance-at-end");
        e.AdvanceMainSchemeStage(s);
    }
    // The end of the phase after Kang (II) fell or stage 3B completed: Kang's Wrath (stage 4A).
    public static void AdvanceToStageFour(GameEngine e, GameState s)
    {
        s.Counters.Remove("kang:join-at-end"); s.Counters["kang:stage4"] = 1;
        if (s.Counters.Remove("kang:held-acceleration", out var held)) s.Counters["acceleration"] = s.Counters.GetValueOrDefault("acceleration") + held;
        Emit(s, "Kang", s.Players.Count == 1 ? "You join The Master of Time's game area; the main scheme advances to Kang's Wrath." : "All the players have joined The Master of Time's game area; the main scheme advances to Kang's Wrath.");
        e.AdvanceMainSchemeStage(s);
    }

    // --- several players: separate game areas (M1.5) ---------------------------------------------------------------
    public const string Areas = "kang:areas";
    public static bool SeparateAreas(GameState s) => s.Players.Count > 1;
    public static string JoinAtEnd(string scheme) => "kang:join-at-end:" + scheme;
    // Stage 2A: each player in turn order reveals a random stage 3A: their own game area with its Kang (II), and an
    // encounter card dealt to them. Kang (I) stays, defeated, in The Master of Time's (central) area until stage 4A.
    public static void CreateAreas(GameEngine e, GameState s, string id)
    {
        s.Counters[Areas] = 1; s.Villain.Stage = 2;
        var left = Enumerable.Range(0, Stage3B.Length).ToList();
        foreach (var player in GameEngine.PlayerOrder(s).ToList())
        {
            var index = left[e.Rng.Next(s.Random, left.Count)]; left.Remove(index);
            var scheme = s.Zones[Zone.SetAside].First(c => s.Cards[c].DefinitionId == Stage3B[index]);
            var kang = s.Zones[Zone.SetAside].First(c => s.Cards[c].DefinitionId == KangII(s)[index]);
            var p = s.Players.IndexOf(player);
            e.CreateGameArea(s, p, scheme, kang, 2);
            GameEngine.AsPlayerFor(s, p, id, () => e.DealEncounter(s));
        }
        foreach (var unused in s.Zones[Zone.SetAside].Where(c => Stage3B.Contains(s.Cards[c].DefinitionId) || KangII(s).Contains(s.Cards[c].DefinitionId)).ToArray()) Move(s, unused, Zone.Removed);
    }
    // A Kang's Dominion facedown under stage 4A.
    public static void DominionUnderStageFour(GameState s)
    {
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == Dominion && !s.Cards[c].Counters.ContainsKey("kang:under-4a")) is { } dominion)
            s.Cards[dominion].Counters["kang:under-4a"] = 1;
    }
    // The end of the phase: this game area joins another stage 3 area (its first player chooses when several remain),
    // else The Master of Time's; when every player has joined it, stage 4A.
    public static void Leave(GameEngine e, GameState s, string scheme)
    {
        s.Counters.Remove(JoinAtEnd(scheme));
        // The scheme's own game area, whoever is acting when the phase ends.
        if (s.Cards[scheme].Area is not { } from || s.Areas is null) return;
        var options = GameEngine.OpenGameAreas(s, from);
        if (options.Count > 1)
        {
            e.Pause(s, scheme, "Choose the game area to join.", options.Select(a => ("area:" + a, e.Definition(s, s.Areas![a].MainScheme.CardId).Name + " (" + string.Join(", ", s.Players.Where(p => p.Area == a).Select(p => e.Definition(s, p.IdentityId).Name)) + ")",
                new List<Effect> { new(EffectKind.Chosen, scheme, a.ToString(System.Globalization.CultureInfo.InvariantCulture), Detail: "join") })).ToList());
            return;
        }
        Join(e, s, from, options.Count == 1 ? options[0] : null);
    }
    public static void Join(GameEngine e, GameState s, int from, int? to)
    {
        e.JoinGameArea(s, from, to);
        if (s.Areas is null && s.StoredMainScheme.CardId is { } central && e.Definition(s, central).Id == "11008b") AdvanceToStageFour(e, s);
    }
}

// Kang (I) and Kang (III), standard and expert. Toughness. Forced Interrupt: when Kang attacks you, either place 1 threat
// on the main scheme, or he gets +2 ATK for this attack (the player chooses).
internal abstract class KangConqueror : CardScript
{
    public override bool KeepsStateOnStageChange => false;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == id && !ev.AtAlly && s.Zones[Zone.Villain].Contains(id))
            // The choice is a queued continuation, so another interrupt to the same attack (Spider-Sense) waits for it.
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id, id, Detail: "ask")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "ask")
            e.Pause(s, id, "Kang attacks you: place 1 threat on the main scheme, or he gets +2 ATK for this attack.",
                [("threat", "Place 1 threat on the main scheme", [new(EffectKind.AddThreat, id, s.MainScheme.CardId, 1)]),
                 ("attack", "Kang gets +2 ATK for this attack", [new(EffectKind.Chosen, id, id, Detail: "plus-two")])]);
        else if (effect.Detail == "plus-two" && s.Activation is { Attack: true } a && a.EnemyId == effect.SourceId)
        { a.Amount += 2; Emit(s, "Kang", "Kang gets +2 ATK for this attack.", effect.SourceId); }
    }
}
// When Defeated: advance the main scheme to stage 2 at the end of the phase. He stays, defeated, until then; the stage
// 3A revealed then names the Kang (II) who replaces him.
[Card("11001", "11034")]
internal sealed class KangI : KangConqueror
{
    public override bool DefersVillainAdvance(GameEngine e, GameState s, string id)
    {
        if (s.Counters.ContainsKey("kang:stage3") || s.Counters.ContainsKey(KangScenario.Areas)) return false;
        if (s.Counters.TryAdd("kang:advance-at-end", 1)) Emit(s, "Kang", "Kang (The Conqueror) is defeated: the main scheme advances to stage 2 at the end of the phase.", id);
        return true;
    }
    public override string NextStageFace(GameEngine e, GameState s, string current, string next) =>
        s.Counters.TryGetValue("kang:stage3", out var index) ? KangScenario.KangII(s)[index - 1] : next;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        foreach (var trigger in base.Triggers(e, s, id, ev)) yield return trigger;
        if (KangScenario.AtEndOfPhase(ev) && s.Counters.ContainsKey("kang:advance-at-end") && s.Zones[Zone.Villain].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => KangScenario.AdvanceToStageTwo(e, s));
    }
}
// When Defeated: the players win the game (the last villain stage).
[Card("11006", "11039")] internal sealed class KangIII : KangConqueror;

// Kang (II): Toughness. When Defeated: remove your stage 3B from the game; at the end of the phase, join another game area
// (solo: The Master of Time's, which advances to stage 4A).
internal abstract class KangTwo : CardScript
{
    public override bool KeepsStateOnStageChange => false;
    public override bool DefersVillainAdvance(GameEngine e, GameState s, string id)
    {
        if (s.Counters.ContainsKey("kang:stage4")) return false;
        // In a game area of its own: that area joins another at the end of the phase (M1.5).
        if (s.Area is not null)
        {
            if (s.Counters.TryAdd(KangScenario.JoinAtEnd(s.MainScheme.CardId), 1)) Emit(s, "Kang", e.Definition(s, id).Name + " is defeated: at the end of the phase this game area joins another.", id);
            s.Counters["kang:two-defeated:" + s.MainScheme.CardId] = 1;
            return true;
        }
        if (s.Counters.TryAdd("kang:join-at-end", 1)) Emit(s, "Kang", e.Definition(s, id).Name + " is defeated: at the end of the phase you join The Master of Time's game area.", id);
        s.Counters["kang:two-defeated"] = 1;
        return true;
    }
}
// This villain cannot take damage while a minion is in play.
[Card("11002", "11035")]
internal sealed class KangImmortus : KangTwo
{
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) => target == id && s.Zones[Zone.Villain].Contains(id) && s.Zones[Zone.Minions].Count > 0;
}
// Retaliate 1 (keyword).
[Card("11003", "11036")] internal sealed class KangIronLad : KangTwo;
// This villain gets +1 ATK for each obligation in play.
[Card("11004", "11037")]
internal sealed class KangRamaTut : KangTwo
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.Attack && s.Zones[Zone.Villain].Contains(source) ? KangScenario.Obligations(e, s) : 0;
}
// This villain's attacks gain piercing.
[Card("11005", "11038")]
internal sealed class KangScarletCenturion : KangTwo
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && source == target ? 1 : 0;
}

// --- main scheme stages -------------------------------------------------------------------------------------------
// 1A Setup: set each Kang (II), Kang (III) and Kang's Dominion aside (scenario data); remove each player's obligation
// cards from the game; shuffle the encounter deck. The other difficulty's Kang (II) cards leave the set-aside area.
[Card("11007a")]
internal sealed class KangsArrivalSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        // Each player's obligation (M1.4).
        GameEngine.EachPlayer(s, id, () =>
        {
            var obligation = e.Identity(s).Obligation;
            foreach (var card in s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].DefinitionId == obligation).ToArray()) Move(s, card, Zone.Removed);
        });
        var other = KangScenario.Expert(s) ? KangScenario.Standard2 : KangScenario.Expert2;
        foreach (var card in s.Zones[Zone.SetAside].Where(c => other.Contains(s.Cards[c].DefinitionId)).ToArray()) Move(s, card, Zone.Removed);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// 1B. When Revealed: deal each player an encounter card. If this stage is completed, the players lose the game.
[Card("11007b")]
internal sealed class KangsArrival : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => GameEngine.EachPlayer(s, id, () => e.DealEncounter(s));
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id) => e.EndGame(s, "Defeat", "Kang's Arrival is completed. Kang wins.");
}
// 2A. When Revealed: place 1 acceleration token here for each side scheme in play, then discard each side scheme. Each
// player reveals a random stage 3A; remove any unused stage 3 schemes from the game. 2B (Forced Interrupt: acceleration
// tokens for other schemes go here instead) is a game area of its own until 4A (FFG ruling, Aug 2023), so its tokens are
// held aside: those already on the main scheme and one per side scheme.
[Card("11008a")]
internal sealed class TheMasterOfTimeReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        var sides = s.Zones[Zone.SideSchemes].ToArray();
        s.Counters["kang:held-acceleration"] = s.Counters.GetValueOrDefault("acceleration") + sides.Length; s.Counters.Remove("acceleration");
        foreach (var side in sides) e.Discard(s, side);
        if (KangScenario.SeparateAreas(s)) { KangScenario.CreateAreas(e, s, id); Emit(s, "Kang", $"The Master of Time: {s.Counters["kang:held-acceleration"]} acceleration token(s) placed here; each player is sent to a game area of their own.", id); return; }
        var index = e.Rng.Next(s.Random, KangScenario.Stage3B.Length);
        var chosen = s.Zones[Zone.SetAside].First(c => s.Cards[c].DefinitionId == KangScenario.Stage3B[index]);
        foreach (var unused in s.Zones[Zone.SetAside].Where(c => c != chosen && KangScenario.Stage3B.Contains(s.Cards[c].DefinitionId)).ToArray()) Move(s, unused, Zone.Removed);
        s.Counters["kang:stage3"] = index + 1;
        Emit(s, "Kang", $"The Master of Time: {s.Counters["kang:held-acceleration"]} acceleration token(s) placed here; you reveal {e.Definition(s, chosen).Name}.", id);
        Move(s, chosen, Zone.MainSchemeDeck); s.Zones[Zone.MainSchemeDeck].Remove(chosen); s.Zones[Zone.MainSchemeDeck].Insert(0, chosen);
        e.AdvanceMainSchemeStage(s);
    }
}
// 2B. Forced Interrupt: when an acceleration token would be placed on another scheme, place it here instead. Players cannot
// join this game area unless there are no other game areas remaining; when all the players have joined it, advance to 4A.
// Solo, 2B never stays the main scheme: stage 2A replaces it at once with the stage 3B revealed, its tokens are held in
// kang:held-acceleration, and joining it is the advance to 4A (KangScenario.AdvanceToStageFour).
[Card("11008b")] internal sealed class TheMasterOfTime : CardScript;
// 3A (each of the four). When Revealed: create your own game area and place this scheme in it; add the matching Kang (II)
// to the game area and deal yourself an encounter card.
[Card("11009a", "11010a", "11011a", "11012a")]
internal sealed class SeparateGameAreaReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        // The unused Kang (II) cards stay set aside, out of play; the stage card takes the revealed one's face.
        foreach (var unused in s.Zones[Zone.SetAside].Where(c => KangScenario.KangII(s).Skip(1).Contains(s.Cards[c].DefinitionId)).ToArray()) Move(s, unused, Zone.Removed);
        e.AdvanceVillain(s, s.Villain);
        e.DealEncounter(s);
    }
}
// 3B (each of the four). Forced Response: after this stage is completed, place 1 set-aside Kang's Dominion facedown under
// stage 4A; at the end of the phase, remove Kang (II) and this stage from the game and combine your game area with another
// (solo: advance to stage 4A). If all the players at this stage are defeated, this stage is completed (solo: the game is lost).
[Card("11009b", "11010b", "11011b", "11012b")]
internal sealed class SeparateGameArea : CardScript
{
    // The Master of Time (2B) takes every acceleration token while the stage 3 schemes are in play (Forced Interrupt: "When
    // an acceleration token would be placed on another scheme, place it here instead"); they come back at 4A.
    public override string? AccelerationCounter(GameEngine e, GameState s, string id) => "kang:held-acceleration";
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id)
    {
        if (s.Area is not null)
        {
            if (s.Counters.ContainsKey("kang:two-defeated:" + id) || !s.Counters.TryAdd("kang:stage3-completed:" + id, 1)) return;
            KangScenario.DominionUnderStageFour(s); s.Counters[KangScenario.JoinAtEnd(id)] = 1;
            Emit(s, "Kang", e.Definition(s, id).Name + " is completed: a Kang's Dominion waits under stage 4A; at the end of the phase Kang (II) leaves and this game area joins another.", id);
            return;
        }
        if (s.Counters.ContainsKey("kang:two-defeated") || !s.Counters.TryAdd("kang:stage3-completed", 1)) return;
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == KangScenario.Dominion && !s.Cards[c].Counters.ContainsKey("kang:under-4a")) is { } dominion)
            s.Cards[dominion].Counters["kang:under-4a"] = 1;
        s.Counters["kang:join-at-end"] = 1;
        Emit(s, "Kang", e.Definition(s, id).Name + " is completed: a Kang's Dominion waits under stage 4A; at the end of the phase Kang (II) leaves and you join The Master of Time's game area.", id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (KangScenario.AtEndOfPhase(ev) && s.Area is not null && s.Counters.ContainsKey(KangScenario.JoinAtEnd(id)) && s.MainScheme.CardId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "leave")]);
        if (KangScenario.AtEndOfPhase(ev) && s.Area is null && s.Counters.ContainsKey("kang:join-at-end") && s.MainScheme.CardId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => KangScenario.AdvanceToStageFour(e, s));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "leave") KangScenario.Leave(e, s, effect.SourceId);
        else if (effect.Detail == "join" && s.Cards[effect.SourceId].Area is { } from) KangScenario.Join(e, s, from, int.Parse(effect.TargetId!, System.Globalization.CultureInfo.InvariantCulture));
    }
    // If all the players at this stage are defeated, this stage is completed: a Dominion under 4A, and the game area
    // (its remaining cards) joins another.
    public override void AreaAbandoned(GameEngine e, GameState s, string id)
    {
        var from = s.Areas!.FindIndex(a => a.MainScheme.CardId == id);
        if (from < 0) return;
        if (!s.Counters.ContainsKey("kang:two-defeated:" + id) && s.Counters.TryAdd("kang:stage3-completed:" + id, 1)) KangScenario.DominionUnderStageFour(s);
        s.Counters.Remove(KangScenario.JoinAtEnd(id));
        var options = GameEngine.OpenGameAreas(s, from);
        KangScenario.Join(e, s, from, options.Count > 0 ? options[0] : null);
    }
}
// 4A. When Revealed: reveal Kang (III) and add him to the game area; reveal each facedown Kang's Dominion under this stage.
[Card("11013a")]
internal sealed class KangsWrathReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        e.AdvanceVillain(s, s.Villain);
        foreach (var dominion in s.Zones[Zone.SetAside].Where(c => s.Cards[c].Counters.Remove("kang:under-4a")).ToArray()) e.PutSideSchemeIntoPlay(s, dominion);
    }
}
// 4B. When Revealed: each player searches the encounter deck, discard pile and set-aside area for their nemesis minion and
// puts it into play engaged with them; shuffle the encounter deck. If this stage is completed, the players lose (last stage).
[Card("11013b")]
internal sealed class KangsWrath : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        // Each player's nemesis minion, engaged with them (M1.4).
        GameEngine.EachPlayer(s, id, () =>
        {
            var set = e.Identity(s).NemesisSet;
            var nemesis = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
                .FirstOrDefault(c => e.Definition(s, c).SetCode == set && e.Definition(s, c).Type == "minion");
            if (nemesis is not null) e.PutMinionIntoPlay(s, nemesis);
        });
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}

// --- attachments --------------------------------------------------------------------------------------------------
// Attach to Kang. Forced Interrupt: when Kang is attacked, discard Temporal Shield → prevent all damage from this attack and
// deal 1 damage to the attacker. (Max 1 per attack.)
[Card("11014")]
internal sealed class TemporalShield : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || !ev.Attack || ev.Amount <= 0 || ev.TargetId != s.Cards[id].AttachedTo) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, BeforeStatusCards: true, Resolve: () =>
        {
            var attacker = ev.SourceId is { } source && s.Zones[Zone.Allies].Contains(source) ? source : s.Player.IdentityId;
            Emit(s, "ForcedInterrupt", $"Temporal Shield prevents {ev.Amount} damage and deals 1 damage to {e.TargetName(s, attacker)}.", id, ev.TargetId, ev.Amount);
            e.Discard(s, id);
            e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, attacker, 1));
        });
    }
}
// Attach to Kang (+2 ATK printed). Forced Interrupt: when Kang attacks, the attack gains overkill. If this attack damages a
// hero, that hero is stunned. After this attack, discard Future Weapon.
[Card("11015")]
internal sealed class FutureWeapon : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && s.Cards[id].AttachedTo == ev.SourceId)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
            {
                // StunDamaged: a hero this attack damages is stunned (as Rhino's Stampede).
                if (s.Activation is { } a && a.EnemyId == ev.SourceId) { a.Overkill = true; a.StunDamaged = true; a.ChargeIds.Add(id); }
            });
    }
}
// Attach to your identity. Forced Interrupt: when attached character would ready, discard this card instead.
// Boost: attach to your identity.
[Card("11016")]
internal sealed class FrozenInTime : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [s.Player.IdentityId];
    public override bool DiscardedInsteadOfReady => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        Move(s, id, Zone.Attachments); s.Cards[id].AttachedTo = s.Player.IdentityId;
        Emit(s, "Attach", "Frozen in Time attached to you.", id);
    }
}

// --- minion -------------------------------------------------------------------------------------------------------
// Guard. Retaliate 1 (keywords). Boost: give Kang a tough status card.
[Card("11017")]
internal sealed class Macrobots : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    { e.EnemyStatus(s, s.Villain.CardId).Tough = 1; Emit(s, "Status", "Macrobots: Kang gets a tough status card.", id); }
}

// --- obligations: they stay in your play area until an Alter-Ego Action discards them ------------------------------
internal abstract class KangObligation : CardScript
{
    public const string Under = "kang:under";
    // The hand cards that pay the Alter-Ego Action's discard.
    protected abstract bool Pays(GameEngine e, GameState s, string card);
    protected abstract string CostText { get; }
    // The discard is a random card from your hand (Fear of Kang), not one you choose.
    protected virtual bool RandomCost => false;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports); s.Cards[id].Ready = true; e.EntersPlay(s, id);
        Emit(s, "Obligation", e.Definition(s, id).Name + " stays in your play area.", id);
        Revealed(e, s, id);
    }
    protected virtual void Revealed(GameEngine e, GameState s, string id) { }
    // Corrupted Timestream: players cannot trigger "Alter-Ego Action" abilities on obligations.
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && s.Zones[Zone.Hand].Any(c => Pays(e, s, c))
        && !s.Zones[Zone.SideSchemes].Any(c => s.Cards[c].DefinitionId == CorruptedTimestream.Code);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (RandomCost) { e.RandomDiscard(s); Release(e, s, id); e.Discard(s, id); return; }
        e.Pause(s, id, $"{e.Definition(s, id).Name}: discard {CostText} from your hand.",
            s.Zones[Zone.Hand].Where(c => Pays(e, s, c)).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Hand].Contains(effect.TargetId!) || !s.Zones[Zone.Supports].Contains(id)) return;
        Move(s, effect.TargetId!, Zone.PlayerDiscard); Emit(s, "Discard", $"Discarded {e.Definition(s, effect.TargetId!).Name} for {e.Definition(s, id).Name}.", effect.TargetId);
        Release(e, s, id);
        e.Discard(s, id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => $"Discard {CostText} → discard this obligation";
    // The facedown player cards under this obligation go to their owner's discard pile.
    protected static void Release(GameEngine e, GameState s, string id)
    {
        foreach (var card in s.Zones[Zone.Captured].Where(c => s.Cards[c].AttachedTo == id).ToArray())
        { s.Cards[card].AttachedTo = null; s.Cards[card].Counters.Remove(Under); Move(s, card, Zone.PlayerDiscard); }
    }
    protected static void PlaceUnder(GameState s, string obligation, string card)
    { Move(s, card, Zone.Captured); s.Cards[card].AttachedTo = obligation; s.Cards[card].Counters[Under] = 1; }
    // A printed resource of that type: a wild resource counts as another type only when spent (FFG ruling 186).
    protected static bool HasResource(GameEngine e, GameState s, string card, string symbol) =>
        e.Definition(s, card).Resources.Any(r => r.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));
}
// Forced Response: after you use a basic hero power, take 1 damage. Alter-Ego Action: discard a [physical] resource → discard.
[Card("11018")]
internal sealed class Weakened : KangObligation
{
    protected override bool Pays(GameEngine e, GameState s, string card) => HasResource(e, s, card, "physical");
    protected override string CostText => "a [physical] resource";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // "After you use a basic hero power": its own player's (Q3.4 a).
        if (ev.Kind == EventKind.BasicPowerUsed && ev.SourceId == s.Player.IdentityId && s.Zones[Zone.Supports].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)]);
    }
}
// When Revealed: place the top 8 cards of your deck facedown under this card. Alter-Ego Action: discard a [mental]
// resource → discard this obligation (and each facedown card under it).
[Card("11019")]
internal sealed class StolenMemories : KangObligation
{
    protected override bool Pays(GameEngine e, GameState s, string card) => HasResource(e, s, card, "mental");
    protected override string CostText => "a [mental] resource";
    protected override void Revealed(GameEngine e, GameState s, string id)
    {
        // With fewer than 8 cards, the deck reshuffles as usual (and deals the encounter card) and placing continues
        // from the new deck (FFG ruling 68, July 2022).
        var placed = 0;
        for (; placed < 8; placed++)
        {
            if (s.Zones[Zone.PlayerDeck].Count == 0 && !e.EnsurePlayerDeck(s)) break;
            if (s.Zones[Zone.PlayerDeck].Count == 0) break;
            PlaceUnder(s, id, s.Zones[Zone.PlayerDeck][0]);
        }
        Emit(s, "Obligation", $"Stolen Memories: {placed} cards from the top of your deck placed facedown under it.", id);
    }
}
// You cannot play hero-specific cards. Alter-Ego Action: discard a hero-specific card from your hand → discard this obligation.
[Card("11020")]
internal sealed class Depowered : KangObligation
{
    static bool HeroSpecific(GameEngine e, GameState s, string card) =>
        e.Definition(s, card).SetCode is { Length: > 0 } set && set == e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode;
    protected override bool Pays(GameEngine e, GameState s, string card) => HeroSpecific(e, s, card);
    protected override string CostText => "a hero-specific card";
    public override bool PreventsPlaying(GameEngine e, GameState s, string id, string card) => s.Zones[Zone.Supports].Contains(id) && HeroSpecific(e, s, card);
}
// When Revealed: discard the highest-cost card you control, then place it facedown under this card. Alter-Ego Action:
// discard an [energy] resource → discard this obligation (and each facedown card under it).
[Card("11021")]
internal sealed class TimeTravelHijinks : KangObligation
{
    protected override bool Pays(GameEngine e, GameState s, string card) => HasResource(e, s, card, "energy");
    protected override string CostText => "an [energy] resource";
    static IEnumerable<string> Controlled(GameEngine e, GameState s) =>
        s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c) && e.Definition(s, c).Type != "obligation");
    protected override void Revealed(GameEngine e, GameState s, string id)
    {
        var cards = Controlled(e, s).ToList();
        if (cards.Count == 0) { Emit(s, "Obligation", "Time-Travel Hijinks: you control no card.", id); return; }
        var top = cards.Max(c => Math.Max(0, e.Definition(s, c).Cost));
        var highest = cards.Where(c => Math.Max(0, e.Definition(s, c).Cost) == top).ToList();
        if (highest.Count == 1) { Take(e, s, id, highest[0]); return; }
        e.Pause(s, id, "Time-Travel Hijinks: choose the highest-cost card you control to discard.",
            highest.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "take") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "take") { Take(e, s, effect.SourceId, effect.TargetId!); return; }
        if (effect.Detail == "tuck")
        {
            if (s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!))
            {
                PlaceUnder(s, effect.SourceId, effect.TargetId!);
                Emit(s,"Obligation",$"Time-Travel Hijinks: {e.Definition(s,effect.TargetId!).Name} placed facedown under it.",effect.SourceId);
            }
            return;
        }
        base.HandleEffect(e, s, effect);
    }
    static void Take(GameEngine e, GameState s, string obligation, string card)
    {
        e.Prepend(s,new Effect(EffectKind.Discard,obligation,card),
            new Effect(EffectKind.Chosen,obligation,card,Detail:"tuck"));
    }
}

// --- side schemes -------------------------------------------------------------------------------------------------
// Players cannot trigger "Alter-Ego Action" abilities on obligations (KangObligation). When Revealed: each player either
// discards 1 random card from hand, or places 2 threat here.
[Card("11022")]
internal sealed class CorruptedTimestream : CardScript
{
    public const string Code = "11022";
    // Each player chooses, in player order (M1.4).
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "choose")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (s.Zones[Zone.Hand].Count == 0) { e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, 2)); return; }
        e.Pause(s, id, "Corrupted Timestream: discard 1 random card from your hand, or place 2 threat here.",
            [("discard", "Discard 1 random card", [new(EffectKind.RandomDiscard, id)]), ("threat", "Place 2 threat here", [new(EffectKind.AddThreat, id, id, 2)])]);
    }
}
// Kang cannot take damage. When Defeated: deal the player who defeated this scheme an encounter card.
[Card("11023")]
internal sealed class KangsDominion : CardScript
{
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) => s.Zones[Zone.SideSchemes].Contains(id) && s.Zones[Zone.Villain].Contains(target);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.DealEncounter(s));
    }
}
// When Revealed: place 2 threat here for each obligation in play.
[Card("11024")]
internal sealed class PinnedDown : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var obligations = KangScenario.Obligations(e, s);
        if (obligations > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, 2 * obligations));
    }
}
// When Defeated: discard cards from the top of the encounter deck until a minion is discarded; put that minion into play
// engaged with the player who defeated this scheme.
[Card("11025")]
internal sealed class Rampage : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.PutMinionIntoPlay(s, minion);
                else Emit(s, "WhenDefeated", "Rampage: no minion was discarded.", id);
            });
    }
}

// --- treacheries --------------------------------------------------------------------------------------------------
// When Revealed (Alter-Ego): discard an ally or support you control; if you cannot, this card gains surge.
// When Revealed (Hero): Kang attacks you.
[Card("11026")]
internal sealed class EnergyBlast : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.Hero) { e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack")); return; }
        var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Where(c => Controls(s, c) && e.Definition(s, c).Type is "ally" or "support").ToList();
        if (cards.Count == 0) { e.Surge(s, id); return; }
        e.Pause(s, id, "Energy Blast: discard an ally or support you control.", cards.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
}
// When Revealed: discard each event from your hand. If no events are discarded this way, this card gains surge.
[Card("11027")]
internal sealed class ManipulatedTimestream : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var events = s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Type == "event").ToArray();
        if (events.Length == 0) { e.Surge(s, id); return; }
        foreach (var card in events) Move(s, card, Zone.PlayerDiscard);
        Emit(s, "Discard", $"Manipulated Timestream: {events.Length} event(s) discarded from your hand.", id);
    }
}
// Surge (keyword). When Revealed: each player takes 1 indirect damage for each obligation in their play area.
// Boost: this card gains [boost] for each obligation in your play area.
[Card("11028")]
internal sealed class TimeTravelTactics : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        // Each player, for the obligations in their own play area (M1.4).
        if (s.Players.Count > 1) { e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => KangScenario.Obligations(e, s) is var count && count > 0 ? [new Effect(EffectKind.IndirectDamage, id, Amount: count)] : [])]); return; }
        var obligations = KangScenario.Obligations(e, s);
        if (obligations > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: obligations));
        else Emit(s, "WhenRevealed", "Time-Travel Tactics: you have no obligation in play.", id);
    }
    public override int BoostIconBonus(GameEngine e, GameState s, string id) => KangScenario.Obligations(e, s);
}
// Incite 1 (keyword). When Revealed: each player searches the encounter deck and discard pile for a different obligation
// and reveals it. Shuffle the encounter deck.
[Card("11029")]
internal sealed class PastMachinations : CardScript
{
    // Each player searches and reveals one (M1.4); each player's obligation differs.
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "search")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => e.SearchAndReveal(s, d => d.Type == "obligation", discardPile: true);
}
