using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

// Players and villains as lists (roadmap R7). A game still has one player: per-player zones,
// turns and seats arrive with local multiplayer (M1). Several villains are complete: each can
// be attacked, damaged and defeated; the active villain counter picks "the villain" of card
// text, the villain that activates and whose encounter deck is dealt from.
public sealed partial class GameEngine
{
    // --- villains ----------------------------------------------------------------------------
    public static IEnumerable<EnemyState> VillainsInPlay(GameState s) => s.Villains.Where(v => !v.Defeated);
    public static EnemyState? VillainOf(GameState s, string? id) => id is null ? null : s.Villains.FirstOrDefault(v => !v.Defeated && v.CardId == id);
    public static bool IsVillain(GameState s, string? id) => VillainOf(s, id) is not null;
    public int VillainAttack(GameState s, string id) => Value(s, id, Stat.Attack);
    // What the game is called: the scenario's name when several villains share it, else the villain.
    public string OpponentName(GameState s) => Scenario(s).VillainList.Count > 1 && Scenario(s).Name is { } name ? name : DisplayName(s, s.Villain.CardId);
    private List<string> VillainStages(GameState s, EnemyState villain) => Scenario(s).VillainList.Single(v => v.Key == villain.Key).Stages[s.Setup.Difficulty];
    // RR Villain Defeat: when the next stage has the same title, it is the same character as the defeated stage. An
    // ability aimed at the defeated stage ("the attacked enemy", Superhuman Strength) finds that character's current
    // stage (FFG ruling 34, Nov 2024: "A stage was defeated, but the character was not"). Other ids are returned as is.
    public string CurrentCharacter(GameState s, string id)
    {
        if (!s.Cards.TryGetValue(id, out var card) || card.Zone != Zone.Removed || Definition(s, id).Type != "villain" || !Script(s, id).KeepsStateOnStageChange) return id;
        static string Printed(string code) => code.TrimEnd('a', 'b', 'c');
        var villain = s.Villains.FirstOrDefault(v => !v.Defeated && v.CardId != id && VillainStages(s, v).Any(stage => Printed(stage) == Printed(card.DefinitionId)));
        return villain?.CardId ?? id;
    }

    // Moves the active villain counter (The Wrecking Crew: "move the active counter to …").
    internal static void SetActiveVillain(GameState s, EnemyState villain)
    {
        if (villain.Defeated) throw new RuleViolation("A defeated villain cannot hold the active counter");
        var index = s.Villains.IndexOf(villain); if (index == s.ActiveVillain) return;
        s.ActiveVillain = index;
        Emit(s, "ActiveVillain", "The active counter moves to " + villain.Key[..1].ToUpperInvariant() + villain.Key[1..] + ".", villain.CardId);
    }

    // The final stage of a villain was defeated. With other villains still in play, this one
    // leaves play and the game continues; defeating the last villain wins.
    private void DefeatVillain(GameState s, EnemyState villain)
    {
        var d = Definition(s, villain.CardId);
        if (VillainsInPlay(s).All(v => v == villain)) { EndGame(s, "Victory", $"{d.Name} {d.Stage} was defeated. You win!"); return; }
        Script(s, s.MainScheme.CardId).CharacterLeavingOrFlipping(this, s, villain.CardId);
        villain.Defeated = true; villain.Health = 0;
        DetachFromHost(s, villain.CardId);
        foreach (var boost in s.Zones[Zone.Boost].Where(c => s.Cards[c].AttachedTo == villain.CardId).ToArray()) { s.Cards[boost].AttachedTo = null; Move(s, boost, Zone.EncounterDiscard); }
        s.LastingEffects.RemoveAll(l => l.TargetId == villain.CardId);
        Move(s, villain.CardId, Zone.Removed);
        Emit(s, "VillainDefeated", $"{d.Name} was defeated.", villain.CardId);
        // RR FAQ (active counter): with the active villain gone, the counter goes to the
        // remaining villain with the lowest activation order.
        var wasActive = s.Villain == villain;
        if (wasActive) SetActiveVillain(s, VillainsInPlay(s).OrderBy(v => v.Order).First());
        Script(s, s.MainScheme.CardId).VillainDefeated(this, s, villain.Key, wasActive);
    }

    private void ValidateSides(GameState s, ScenarioDefinition scenario)
    {
        if (s.Players.Count == 0 || s.FirstPlayer < 0 || s.FirstPlayer >= s.Players.Count || s.CurrentPlayer < 0 || s.CurrentPlayer >= s.Players.Count
            || s.Players.Select(p => p.Id).Distinct().Count() != s.Players.Count || s.Phase != Phase.GameOver && (s.Players[s.FirstPlayer].Eliminated || s.Player.Eliminated))
            throw new InvalidDataException("Invalid players");
        if (s.Players.Where((p, i) => !p.Eliminated && !s.ZonesOf(i)[Zone.Identity].Contains(p.IdentityId)).Any()) throw new InvalidDataException("Missing identity, villain or scheme");
        var keys = scenario.VillainList.Select(v => v.Key).ToList();
        if (s.Villains.Count != keys.Count || !s.Villains.Select(v => v.Key).ToHashSet().SetEquals(keys) || s.ActiveVillain < 0 || s.ActiveVillain >= s.Villains.Count
            || s.Phase != Phase.GameOver && s.Villain.Defeated && !scenario.VillainsReturn) throw new InvalidDataException("Invalid villains");
        if (s.Villains.Any(v => v.Defeated ? s.Zones[Zone.Villain].Contains(v.CardId) : !s.Zones[Zone.Villain].Contains(v.CardId))) throw new InvalidDataException("Missing identity, villain or scheme");
        // A set-aside card's pile names a set-aside deck of its own (the Infinity Stone deck and its discard pile, C10.3).
        if (s.Cards.Values.Any(c => c.Pile is { } pile && c.Zone != Zone.SetAside && !s.Villains.Any(v => v.Pile == pile) && scenario.SeparateDecks?.ContainsKey(pile) != true)) throw new InvalidDataException("Unknown encounter pile");
    }

    // Where a scheme activation places its threat: the main scheme, unless the enemy redirects it.
    // With two main schemes, a villain schemes on its own (rulebook p. 10: "When either of the two villains schemes, place
    // the threat on their matching main scheme card only"); minions on the one holding Focused Defense.
    private string SchemeActivationTarget(GameState s, string enemy) =>
        Script(s, enemy).SchemeRedirect(this, s, enemy) is { } scheme && s.Zones[Zone.SideSchemes].Contains(scheme) ? scheme
        : s.OtherMainScheme is { } other && IsVillain(s, enemy) && Script(s, other.CardId).PairedWith(this, s, other.CardId, enemy) ? other.CardId : s.MainScheme.CardId;

    // --- encounter decks ---------------------------------------------------------------------
    // Cards of one encounter deck, top first. With a single deck this is the whole zone.
    public static IEnumerable<string> EncounterPile(GameState s, Zone zone, string? pile) => s.Zones[zone].Where(id => s.Cards[id].Pile == pile);
    // The Wrecking Crew insert: boost cards are dealt from the active villain's deck, whichever
    // villain attacks (Held Hostage makes another villain attack).
    private static string? BoostPile(GameState s, string enemy) => s.Villain.Pile;
    internal void ShufflePile(GameState s, string? pile)
    {
        var cards = s.Zones[Zone.EncounterDeck];
        if (cards.All(id => s.Cards[id].Pile == pile)) { Shuffle(s, Zone.EncounterDeck, random); return; }
        // Shuffle only this pile's cards, in the positions they occupy.
        var positions = Enumerable.Range(0, cards.Count).Where(i => s.Cards[cards[i]].Pile == pile).ToList();
        var ids = positions.Select(i => cards[i]).ToList();
        for (var i = ids.Count - 1; i > 0; i--) { var j = random.Next(s.Random, i + 1); (ids[i], ids[j]) = (ids[j], ids[i]); }
        for (var i = 0; i < positions.Count; i++) cards[positions[i]] = ids[i];
    }

    // --- players -------------------------------------------------------------------------------
    // Players still in the game, in player order from the first player.
    public static IEnumerable<PlayerState> PlayerOrder(GameState s) =>
        Enumerable.Range(0, s.Players.Count).Select(i => s.Players[(s.FirstPlayer + i) % s.Players.Count]).Where(p => !p.Eliminated);
    // RR "each player" (M1.4): in player order from the first player, each as that player ("you", "your hero"). What a
    // player's part queues (scripts prepend) runs as that player, then play returns to the player acting now. A part
    // that needs a choice uses EachPlayerEffects instead.
    internal static void EachPlayer(GameState s, string source, Action act) => ForPlayers(s, AreaPlayers(s).Select(x => s.Players.IndexOf(x)).ToList(), source, act);
    // "Each player" in a game area of its own is each player in it (M1.5, Kang insert FAQ).
    internal static IEnumerable<PlayerState> AreaPlayers(GameState s) { var area = s.Player.Area; return PlayerOrder(s).Where(p => p.Area == area); }
    // RR "Friendly": cards the players control, so another player's identity and allies too (FFG ruling, Apr 2025, the
    // Rogue ally; D039): every player's identity and allies in this game area, in player order.
    internal static List<string> FriendlyCharacters(GameState s) =>
        AreaPlayers(s).SelectMany(p => { var i = s.Players.IndexOf(p); return s.ZonesOf(i)[Zone.Identity].Concat(s.ZonesOf(i)[Zone.Allies]); }).ToList();
    // The player whose identity or ally this is (-1 for any other card).
    internal static int CharacterPlayer(GameState s, string id) =>
        Enumerable.Range(0, s.Players.Count).FirstOrDefault(p => s.ZonesOf(p)[Zone.Identity].Contains(id) || s.ZonesOf(p)[Zone.Allies].Contains(id), -1);
    // A character's state read, or effects on it resolved, as its player (an identity's hit points and statuses are that
    // player's).
    internal static T OfCharacter<T>(GameState s, string id, Func<T> read) { var p = CharacterPlayer(s, id); return p < 0 || p == s.CurrentPlayer ? read() : AsPlayer(s, p, read); }
    internal static List<Effect> AsCharacterPlayer(GameState s, string id, params Effect[] effects) => AsCharacterPlayerOf(s, CharacterPlayer(s, id), effects);
    internal static List<Effect> AsCharacterPlayerOf(GameState s, int p, params Effect[] effects) =>
        p < 0 || p == s.CurrentPlayer ? [.. effects] : [AsPerspective(p, effects[0].SourceId), .. effects, EndPerspective(effects[0].SourceId)];
    // "You" in a minion's text: the player it is engaged with (Q2 minion audit).
    internal static T AsEngagedPlayer<T>(GameState s, string minion, Func<T> read) => AsPlayer(s, s.Players.IndexOf(EngagedPlayer(s, minion)), read);
    internal static bool EngagedWithYou(GameState s, string minion) => s.Zones[Zone.Minions].Contains(minion) && s.Cards[minion].AttachedTo is null && EngagedPlayer(s, minion) == s.Player;
    // A character's status cards (its player's for an identity).
    internal static Statuses CharacterStatus(GameState s, string id) => OfCharacter(s, id, () => id == s.Player.IdentityId ? s.Player.Status : s.Cards[id].Status);
    // "The first player": as the player holding the first player token (a minion engaged with them).
    internal static void AsFirstPlayer(GameState s, string source, Action act) => ForPlayers(s, [s.FirstPlayer], source, act);
    internal static void AsPlayerFor(GameState s, int player, string source, Action act) => ForPlayers(s, [player], source, act);
    private static void ForPlayers(GameState s, List<int> players, string source, Action act)
    {
        if (players.All(p => p == s.CurrentPlayer)) { foreach (var _ in players) act(); return; }
        var home = s.CurrentPlayer; var queued = new List<Effect>();
        foreach (var p in players)
        {
            var before = s.Queue.Count; var paused = Pending(s); s.CurrentPlayer = p;
            try { act(); }
            catch { s.CurrentPlayer = home; throw; }
            var added = s.Queue.Count - before;
            // One player's part that asks them something (an obligation given to its player): play stays with them
            // until it resolves.
            if (Pending(s) is var now && (now.Decision is not null && now.Decision != paused.Decision || now.Window is not null && now.Window != paused.Window || now.Payment is not null && now.Payment != paused.Payment))
            {
                if (players.Count > 1) throw new InvalidOperationException("A choice for each player needs EachPlayerEffects");
                (s.Perspectives ??= []).Add(home); s.Queue.Insert(added, EndPerspective(source)); return;
            }
            s.CurrentPlayer = home;
            if (added > 0) { queued.Add(AsPerspective(p, source)); queued.AddRange(s.Queue.Take(added)); queued.Add(EndPerspective(source)); s.Queue.RemoveRange(0, added); }
        }
        if (queued.Count > 0) s.Queue.InsertRange(0, queued);
    }
    // "Choose a player" (M1.4): solo, you; otherwise each player in player order is an option, and its effects (built
    // as that player) run as them.
    internal void ChoosePlayer(GameState s, string source, string prompt, Func<List<Effect>> effects)
    {
        if (s.Players.Count == 1) { Prepend(s, [.. effects()]); return; }

        Pause(s, source, prompt, AreaPlayers(s).Select(p => s.Players.IndexOf(p)).Select(i => ("player:" + (i + 1), $"{DisplayName(s, s.Players[i].IdentityId)} (Player {i + 1})",
            (List<Effect>)[AsPerspective(i, source), .. AsPlayer(s, i, effects), EndPerspective(source)])).ToList());
    }
    private static (PendingDecision? Decision, InterruptWindow? Window, PendingPayment? Payment) Pending(GameState s) => (s.Decision, s.Window, s.Payment);
    // The same for queued effects built per player (a choice each player makes). Solo, the effects alone.
    internal static List<Effect> EachPlayerEffects(GameState s, string source, Func<IEnumerable<Effect>> effects)
    {
        if (s.Players.Count == 1) return effects().ToList();
        var list = new List<Effect>();
        foreach (var p in AreaPlayers(s).Select(x => s.Players.IndexOf(x)).ToList())
            if (AsPlayer(s, p, () => effects().ToList()) is { Count: > 0 } part) { list.Add(AsPerspective(p, source)); list.AddRange(part); list.Add(EndPerspective(source)); }
        return list;
    }
    public static PlayerState EngagedPlayer(GameState s, string minion) =>
        s.Cards[minion].AssignedTo is { } id && s.Players.FirstOrDefault(p => p.Id == id && !p.Eliminated) is { } player ? player : s.Players[s.FirstPlayer];
    // RR First Player: the token passes clockwise at the end of the round, skipping eliminated players.
    private void PassFirstPlayer(GameState s)
    {
        if (PlayerOrder(s).Skip(1).FirstOrDefault() is { } next) s.FirstPlayer = s.Players.IndexOf(next);
        FollowFirstPlayer(s);
    }
    // Cards the first player controls (the Milano, Odin) move to the new first player's play area; minions that engage the
    // first player (Garm) engage the new one.
    internal void FollowFirstPlayer(GameState s)
    {
        var first = s.Players[s.FirstPlayer];
        foreach (var id in s.Players.Where(p => p != first).SelectMany(p => { var zones = s.ZonesOf(s.Players.IndexOf(p)); return zones[Zone.Supports].Concat(zones[Zone.Allies]); }).Where(id => Script(s, id).FollowsFirstPlayer).ToList())
            GiveControl(s, id, first.Id);
        foreach (var id in s.Zones[Zone.Minions].Where(id => Script(s, id).EngagesFirstPlayer && s.Cards[id].AssignedTo != first.Id).ToList())
        { s.Cards[id].AssignedTo = first.Id; Emit(s, "Engage", TargetName(s, id) + " engages " + DisplayName(s, first.IdentityId) + ", the first player.", id); }
    }
    // RR: an attack against an eliminated player ends: the current activation, or one suspended for a nested activation when it is
    // restored (a teamwork attack eliminating the hero defending the villain's attack: three-player fuzz, C14.5).
    internal void EndActivationAgainst(GameState s, PlayerState player)
    {
        if (s.Activation is not { } a || !(a.TargetId == player.IdentityId || s.Cards.TryGetValue(a.TargetId, out var target) && target.OwnerId == player.Id || a.Home is { } attacked && s.Players[attacked] == player)) return;
        foreach (var id in a.BoostIds.Where(id => s.Cards[id].Zone == Zone.Boost).ToArray()) DiscardBoost(s, id);
        s.Queue.RemoveAll(e => e.SourceId == a.EnemyId && (e.Kind is EffectKind.SelectDefender or EffectKind.RevealBoost or EffectKind.BoostCard or EffectKind.FinishBoostCard or EffectKind.FinishBoosts or EffectKind.ResolveActivation or EffectKind.FinishActivation
            // Its damage window, waiting while an event resolved inside it (Forcefield Projection).
            || e.Kind == EffectKind.ResumeWindow && e.Resume?.TargetId == a.TargetId));
        if (s.Window?.TargetId == a.TargetId) s.Window = null;
        s.Activation = null;
        if (a.Home is { } home && !s.Players[home].Eliminated) s.CurrentPlayer = home;
    }
    // RR Player Elimination. The last player's defeat ends the game; otherwise the player's
    // minions engage the next player and their cards leave the game.
    private void EliminatePlayer(GameState s, PlayerState player)
    {
        var remaining = PlayerOrder(s).Where(p => p != player).ToList();
        if (remaining.Count == 0) { EndGame(s, "Defeat", Catalog.Definitions[Identity(s).HeroFace].Name + " was defeated."); return; }
        var next = PlayerOrder(s).SkipWhile(p => p != player).Skip(1).Concat(remaining).First();
        var scheme = Script(s, s.MainScheme.CardId);
        scheme.CharacterLeavingOrFlipping(this, s, player.IdentityId);
        foreach (var ally in s.ZonesOf(s.Players.IndexOf(player))[Zone.Allies])
            scheme.CharacterLeavingOrFlipping(this, s, ally);
        player.Eliminated = true;
        if (s.Players[s.FirstPlayer] == player) { s.FirstPlayer = s.Players.IndexOf(next); FollowFirstPlayer(s); }
        if (s.Player == player) s.CurrentPlayer = s.Players.IndexOf(next);
        foreach (var minion in s.Zones[Zone.Minions].Where(m => EngagedPlayer(s, m) == player || s.Cards[m].AssignedTo == player.Id)) s.Cards[minion].AssignedTo = next.Id;
        EndActivationAgainst(s, player);
        foreach (var held in s.Cards.Values.Where(c => c.Zone == Zone.Captured && c.AttachedTo == player.IdentityId && c.OwnerId == "encounter").ToArray())
        {
            held.AttachedTo = null;
            Move(s, held.Id, Zone.EncounterDiscard);
        }
        // Encounter attachments on the eliminated identity go to the encounter discard pile; a permanent one resolves its
        // "attach to" text instead (FFG ruling, March 2026, superseding FAQ 1.4: the Power Stone returns to the villain).
        foreach (var attached in s.Cards.Values.Where(c => c.Zone == Zone.Attachments && c.AttachedTo == player.IdentityId && c.OwnerId == "encounter").Select(c => c.Id).ToArray())
            // "Attach to the villain": the active villain while it is in play (Q3.3 E17).
            if (Definition(s, attached).Rules.Has(Keyword.Permanent) && (VillainsInPlay(s).FirstOrDefault(v => v == s.Villain) ?? VillainsInPlay(s).FirstOrDefault()) is { } holder) { s.Cards[attached].AttachedTo = holder.CardId; Emit(s, "Attach", Definition(s, attached).Name + " attaches to " + TargetName(s, holder.CardId) + ".", attached); }
            else { s.Cards[attached].AttachedTo = null; Move(s, attached, Zone.EncounterDiscard); }
        foreach (var card in s.Cards.Values.Where(c => c.OwnerId == player.Id || c.Id == player.IdentityId || c.AssignedTo == player.Id && c.Zone == Zone.DealtEncounter).Select(c => c.Id).ToArray())
            if (s.Cards[card].Zone != Zone.Removed) { s.Cards[card].AttachedTo = null; Move(s, card, s.Cards[card].OwnerId == "encounter" ? Zone.EncounterDiscard : Zone.Removed); }
        Emit(s, "PlayerEliminated", Definition(s, player.IdentityId).Name + " was eliminated.", player.IdentityId);
        // Every player in a game area of its own defeated (M1.5): its main scheme's text says what happens.
        if (player.Area is { } abandoned && s.Areas is { } areas && !s.Players.Any(p => p.Area == abandoned && !p.Eliminated))
            Script(s, areas[abandoned].MainScheme.CardId).AreaAbandoned(this, s, areas[abandoned].MainScheme.CardId);
    }
}
