using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Bots;

// B1.3 bot: whole-turn deterministic beam search with canonical payment pruning,
// hidden-info boundary replanning, dedicated lethal check, expected Villain Phase reply,
// deck-role weighting, and focus nudges under safety cliffs.
public sealed class PlannerBot(int beamWidth = 8, int maxDepth = 6) : IBot
{
    public string Name => "planner";

    private sealed record BeamNode(GameState State, Command FirstCommand, double Score, bool Terminal);

    public Command Decide(GameEngine engine, GameState state, BotSettings settings)
    {
        var pending = engine.DescribePending(state);
        var seat = pending.PlayerIndex;
        var focus = settings.FocusFor(seat);
        var weights = DeckRole.Compute(engine, state, seat, focus);

        return pending.Kind switch
        {
            PendingMoveKind.Mulligan => DecideMulligan(engine, state, pending, weights),
            PendingMoveKind.Acknowledgment => DecideAcknowledgment(pending),
            PendingMoveKind.IndirectAllocation => DecideIndirect(engine, state, pending, weights),
            PendingMoveKind.Decision => DecideChoice(engine, state, pending, seat, weights),
            PendingMoveKind.Defend => DecideDefend(engine, state, pending, seat, weights),
            PendingMoveKind.Window => DecideWindow(engine, state, pending, seat, weights),
            PendingMoveKind.Payment => DecidePayment(engine, state, pending, seat, weights),
            PendingMoveKind.Discard => DecideDiscard(engine, state, pending, weights),
            PendingMoveKind.Actions => PlanHeroTurn(engine, state, pending, seat, weights),
            _ => throw new InvalidOperationException($"Cannot decide in terminal state ({pending.Kind})"),
        };
    }

    // Whole-turn deterministic beam search with lethal shortcut & hidden-info boundary handling.
    private Command PlanHeroTurn(GameEngine engine, GameState rootState, PendingMoves rootPending, int seat, SeatWeights weights)
    {
        var endTurnCmd = MoveCommands.Action(rootPending.PlayerId, new LegalAction(CommandKind.EndTurn));
        var bestScore = double.NegativeInfinity;
        Command? bestCmd = null;

        // Evaluate stopping now (EndTurn) as the baseline floor.
        var rootEval = StateEvaluator.Evaluate(engine, rootState, seat, weights);
        bestScore = rootEval;
        bestCmd = endTurnCmd;

        var frontier = new List<BeamNode>();
        var rootSnap = BotVisibility.CaptureSnapshot(engine, rootState);
        var firstActions = EnumerateHeroStepCommands(engine, rootState, rootPending);

        // Rule #1 of card-game sequencing: if a free, non-self-damage card-draw / look-at-top ability
        // (Avengers Mansion, Carol Danvers, Tony Stark Futurist, Alpha Flight Station, etc.) is legal
        // right now, take it FIRST so the 6-ply turn planner sees the drawn card before committing resources!
        foreach (var cmd in firstActions)
        {
            if (cmd.Kind != CommandKind.UseAbility || cmd.SourceId is not { } srcId || !rootState.Cards.ContainsKey(srcId))
                continue;
            var def = engine.Definition(rootState, srcId);
            var text = def.Text;
            var isFreeDraw = (text.Contains("draw 1 card", StringComparison.OrdinalIgnoreCase)
                || text.Contains("draws 1 card", StringComparison.OrdinalIgnoreCase)
                || text.Contains("draw 2 card", StringComparison.OrdinalIgnoreCase)
                || text.Contains("draws 2 card", StringComparison.OrdinalIgnoreCase)
                || text.Contains("look at the top 3", StringComparison.OrdinalIgnoreCase))
                && !text.Contains("take 1 damage", StringComparison.OrdinalIgnoreCase)
                && !text.Contains("deal 1 damage to", StringComparison.OrdinalIgnoreCase)
                && !text.Contains("spend a", StringComparison.OrdinalIgnoreCase);
            var isHealthySelfDmgDraw = text.Contains("draw 1 card", StringComparison.OrdinalIgnoreCase)
                && text.Contains("take 1 damage", StringComparison.OrdinalIgnoreCase)
                && rootState.Player.Health >= 8
                && rootState.Zones[Zone.Hand].Count >= 3;
            if (!isFreeDraw && !isHealthySelfDmgDraw) continue;
            var probe = BotVisibility.TryApply(engine, rootState, rootSnap, cmd, out var afterDraw);
            if (probe == BotVisibility.TrialOutcome.HiddenBoundary || (probe == BotVisibility.TrialOutcome.Deterministic && afterDraw.Decision is not null))
                return cmd;
        }

        foreach (var cmd in firstActions)
        {
            if (cmd.Kind == CommandKind.EndTurn) continue;

            var outcome = TryStepMacro(engine, rootState, rootSnap, cmd, seat, weights, out var nextState, out var hiddenBonus);
            if (outcome == BotVisibility.TrialOutcome.Deterministic)
            {
                if (nextState.Phase == Phase.GameOver && nextState.Result == "Victory")
                    return cmd; // Dedicated lethal shortcut!

                var sc = StateEvaluator.Evaluate(engine, nextState, seat, weights) + hiddenBonus;
                if (IsBetter(sc, bestScore, rootState, seat, cmd, bestCmd))
                {
                    bestScore = sc;
                    bestCmd = cmd;
                }

                // Only continue expanding if still on our hero turn and we didn't hit a hidden-info boundary.
                if (hiddenBonus == 0.0 && nextState.Phase == Phase.Player && nextState.CurrentPlayer == seat && nextState.Window is null && nextState.Decision is null && nextState.Payment is null && nextState.Acknowledgment is null)
                    frontier.Add(new(nextState, cmd, sc, false));
            }
            else if (outcome == BotVisibility.TrialOutcome.HiddenBoundary)
            {
                // Command consumes randomness or reveals hidden cards (e.g., card draw / tutor):
                // evaluate without peeking at the outcome, then replan once revealed.
                var est = rootEval + EstimateHiddenCommandValue(engine, rootState, cmd, weights);
                if (IsBetter(est, bestScore, rootState, seat, cmd, bestCmd))
                {
                    bestScore = est;
                    bestCmd = cmd;
                }
            }
        }

        // Expand beam across subsequent plies of the same turn.
        for (var depth = 1; depth < maxDepth && frontier.Count > 0; depth++)
        {
            frontier = PruneBeam(frontier, beamWidth);
            var nextFrontier = new List<BeamNode>();

            foreach (var node in frontier)
            {
                var p = engine.DescribePending(node.State);
                if (p.Kind != PendingMoveKind.Actions || p.PlayerIndex != seat) continue;

                var nodeSnap = BotVisibility.CaptureSnapshot(engine, node.State);
                var stepCmds = EnumerateHeroStepCommands(engine, node.State, p);
                foreach (var cmd in stepCmds)
                {
                    if (cmd.Kind == CommandKind.EndTurn) continue;

                    var outcome = TryStepMacro(engine, node.State, nodeSnap, cmd, seat, weights, out var nextState, out var hiddenBonus);
                    if (outcome == BotVisibility.TrialOutcome.Deterministic)
                    {
                        if (nextState.Phase == Phase.GameOver && nextState.Result == "Victory")
                            return node.FirstCommand; // Dedicated multi-step lethal line!

                        var sc = StateEvaluator.Evaluate(engine, nextState, seat, weights) + hiddenBonus;
                        if (IsBetter(sc, bestScore, rootState, seat, node.FirstCommand, bestCmd))
                        {
                            bestScore = sc;
                            bestCmd = node.FirstCommand;
                        }

                        if (hiddenBonus == 0.0 && nextState.Phase == Phase.Player && nextState.CurrentPlayer == seat && nextState.Window is null && nextState.Decision is null && nextState.Payment is null && nextState.Acknowledgment is null)
                            nextFrontier.Add(new(nextState, node.FirstCommand, sc, false));
                    }
                    else if (outcome == BotVisibility.TrialOutcome.HiddenBoundary)
                    {
                        var est = node.Score + EstimateHiddenCommandValue(engine, node.State, cmd, weights);
                        if (IsBetter(est, bestScore, rootState, seat, node.FirstCommand, bestCmd))
                        {
                            bestScore = est;
                            bestCmd = node.FirstCommand;
                        }
                    }
                }
            }

            frontier = nextFrontier;
        }

        return bestCmd ?? engine.EnumerateLegalCommands(rootState)[0];
    }

    // Applies a hero-phase command and folds any immediate deterministic Payment/Decision/Acknowledgment
    // macro-steps (canonical payment pruning) without crossing a hidden-info/RNG boundary.
    private BotVisibility.TrialOutcome TryStepMacro(GameEngine engine, GameState state, BotVisibility.StateSnapshot stateSnap, Command cmd, int seat, SeatWeights weights, out GameState result, out double hiddenBonus)
    {
        hiddenBonus = 0.0;
        var firstOutcome = BotVisibility.TryApply(engine, state, stateSnap, cmd, out var cur);
        if (firstOutcome != BotVisibility.TrialOutcome.Deterministic)
        {
            result = state;
            return firstOutcome;
        }

        // Resolve immediate sub-steps (e.g., InitiatePlay -> canonical Pay -> Wakanda Forever! chain / target choices).
        for (var sub = 0; sub < 10; sub++)
        {
            if (cur.Phase == Phase.GameOver || cur.CurrentPlayer != seat) break;
            var p = engine.DescribePending(cur);

            if (p.Kind == PendingMoveKind.Payment)
            {
                var payState = p.Payment!;
                var payPlan = CanonicalPayment(engine, cur, payState.CardId, payState.Cost, payState.Required, weights, payState.Variable && !payState.Ability);
                if (payPlan is null) { result = state; return BotVisibility.TrialOutcome.Rejected; }
                var payCmd = MoveCommands.Pay(p.PlayerId, payState.CardId, payPlan);
                var paySnap = BotVisibility.CaptureSnapshot(engine, cur);
                var payOutcome = BotVisibility.TryApply(engine, cur, paySnap, payCmd, out var afterPay);
                if (payOutcome == BotVisibility.TrialOutcome.Rejected)
                {
                    result = state;
                    return BotVisibility.TrialOutcome.Rejected;
                }
                if (payOutcome == BotVisibility.TrialOutcome.HiddenBoundary)
                {
                    // Paying the card itself triggered a draw/shuffle/reveal — stop at hidden boundary
                    // and credit the expected value of playing this card!
                    hiddenBonus = EstimatePlayedCardHiddenValue(engine, cur, payState.CardId, payPlan, weights);
                    result = cur;
                    return BotVisibility.TrialOutcome.Deterministic;
                }
                cur = afterPay;
                continue;
            }

            if (p.Kind == PendingMoveKind.Acknowledgment)
            {
                var ackCmd = DecideAcknowledgment(p);
                if (!BotVisibility.TryApplyDeterministic(engine, cur, ackCmd, out var afterAck)) break;
                cur = afterAck;
                continue;
            }

            if (p.Kind == PendingMoveKind.Decision && p.Decision!.MaxSelections == 1 && p.Decision.Options.Count <= 20)
            {
                var choiceCmd = DecideChoice(engine, cur, p, seat, weights);
                var choiceSnap = BotVisibility.CaptureSnapshot(engine, cur);
                var choiceOutcome = BotVisibility.TryApply(engine, cur, choiceSnap, choiceCmd, out var afterChoice);
                if (choiceOutcome == BotVisibility.TrialOutcome.HiddenBoundary)
                {
                    var chosenOpt = p.Decision.Options.FirstOrDefault(o => o.Id == choiceCmd.ChoiceId);
                    if (chosenOpt is not null)
                        hiddenBonus += EstimateHiddenChoiceDelta(chosenOpt.Label, p.Decision.Prompt, weights);
                    break;
                }
                if (choiceOutcome != BotVisibility.TrialOutcome.Deterministic) break;
                cur = afterChoice;
                continue;
            }

            if (p.Kind == PendingMoveKind.Window)
            {
                var winCmd = DecideWindow(engine, cur, p, seat, weights);
                if (!BotVisibility.TryApplyDeterministic(engine, cur, winCmd, out var afterWin)) break;
                cur = afterWin;
                continue;
            }

            break;
        }

        result = cur;
        return BotVisibility.TrialOutcome.Deterministic;
    }

    private static List<Command> EnumerateHeroStepCommands(GameEngine engine, GameState state, PendingMoves pending)
    {
        var p = pending.PlayerId;
        var cmds = new List<Command>();
        foreach (var a in pending.Actions ?? [])
        {
            switch (a.Kind)
            {
                case CommandKind.Attack:
                case CommandKind.Thwart:
                case CommandKind.AllyAttack:
                case CommandKind.AllyThwart:
                    foreach (var t in a.Targets ?? [])
                        cmds.Add(MoveCommands.Action(p, a, t));
                    break;
                case CommandKind.InitiatePlay:
                {
                    var targets = engine.PlayTargets(state, a.SourceId!);
                    if (targets.Count == 0)
                        cmds.Add(MoveCommands.Action(p, a));
                    else
                    {
                        var picked = targets.Count <= 6
                            ? targets
                            : targets.Where(t => t == state.Villain.CardId).Concat(targets.Where(t => t != state.Villain.CardId).Take(5)).ToList();
                        foreach (var t in picked)
                            cmds.Add(MoveCommands.Action(p, a, t));
                    }
                    break;
                }
                case CommandKind.ChangeForm when a.Targets is { Count: > 0 }:
                    foreach (var t in a.Targets)
                        cmds.Add(MoveCommands.Action(p, a, t));
                    break;
                default:
                    cmds.Add(MoveCommands.Action(p, a));
                    break;
            }
        }
        return cmds;
    }

    private static List<BeamNode> PruneBeam(List<BeamNode> nodes, int width)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var kept = new List<BeamNode>(width);
        foreach (var n in nodes.OrderByDescending(x => x.Score))
        {
            var fp = StateFingerprint(n.State);
            if (!seen.Add(fp)) continue;
            kept.Add(n);
            if (kept.Count >= width) break;
        }
        return kept;
    }

    private static string StateFingerprint(GameState s)
    {
        var v = s.Villain;
        var p = s.Player;
        var idReady = s.Cards.TryGetValue(p.IdentityId, out var ic) && ic.Ready ? 1 : 0;
        var allies = s.Zones[Zone.Allies].Count;
        var upgrades = s.Zones[Zone.Upgrades].Count + s.Zones[Zone.Supports].Count;
        var minions = s.Zones[Zone.Minions].Count;
        var sideSchemes = s.Zones[Zone.SideSchemes].Count;
        var attDmg = s.Zones[Zone.Attachments].Sum(id => s.Cards.TryGetValue(id, out var c) ? c.Damage : 0);
        return $"{s.CurrentPlayer}:{v.Stage}:{v.Health}:{v.Status.Tough}:{v.Status.Stunned}:{v.Status.Confused}:{s.MainScheme.Threat}:{p.Health}:{p.Form}:{idReady}:{s.Zones[Zone.Hand].Count}:{allies}:{upgrades}:{minions}:{sideSchemes}:{s.Zones[Zone.Attachments].Count}:{attDmg}";
    }

    private static double EstimateHiddenCommandValue(GameEngine engine, GameState state, Command cmd, SeatWeights weights)
    {
        // A basic Attack / AllyAttack only hits a hidden/RNG boundary when it triggers an effect
        // such as advancing the villain stage (searching/shuffling for stage II setup), a draw response,
        // or a defeated-minion trigger — all of which are strongly positive progress!
        if (cmd.Kind is CommandKind.Attack or CommandKind.AllyAttack)
        {
            if (cmd.TargetId == state.Villain.CardId)
            {
                var dmg = cmd.Kind == CommandKind.Attack
                    ? engine.Value(state, state.Player.IdentityId, Stat.Attack)
                    : (cmd.SourceId is not null && state.Cards.ContainsKey(cmd.SourceId) ? engine.Value(state, cmd.SourceId, Stat.Attack) : 2);
                var advancesStage = state.Villain.Status.Tough == 0 && dmg >= state.Villain.Health;
                return (advancesStage ? 240.0 : dmg * 6.5 + 8.0) * weights.Villain;
            }
            if (cmd.TargetId is { } mId && state.Zones[Zone.Minions].Contains(mId))
                return 26.0 * weights.Minions;
        }
        if (cmd.Kind is CommandKind.Thwart or CommandKind.AllyThwart)
        {
            if (cmd.TargetId is { } ssId && state.Zones[Zone.SideSchemes].Contains(ssId))
                return 32.0 * weights.Threat;
            return 14.0 * weights.Threat;
        }
        if (cmd.SourceId is { } srcId && state.Cards.ContainsKey(srcId))
        {
            var def = engine.Definition(state, srcId);
            var text = def.Text;
            double bonus = 4.0;
            var selfDmg = text.Contains("take 1 damage", StringComparison.OrdinalIgnoreCase)
                || text.Contains("deal 1 damage to your", StringComparison.OrdinalIgnoreCase)
                || text.Contains("deal 1 damage to ", StringComparison.OrdinalIgnoreCase) && text.Contains("hero", StringComparison.OrdinalIgnoreCase);
            if (text.Contains("draw", StringComparison.OrdinalIgnoreCase))
            {
                // Self-damage draw abilities (e.g. Focused Rage) should not drain HP when low or empty-handed.
                if (selfDmg)
                    bonus += state.Player.Health >= 8 && state.Zones[Zone.Hand].Count >= 2 ? 2.5 : -12.0;
                else
                    bonus += cmd.Kind == CommandKind.UseAbility ? 11.0 : 9.0;
            }
            if (text.Contains("search", StringComparison.OrdinalIgnoreCase)) bonus += 7.5;
            if (!selfDmg && (text.Contains("(attack)", StringComparison.OrdinalIgnoreCase) || text.Contains("damage", StringComparison.OrdinalIgnoreCase)))
            {
                bonus += (cmd.TargetId == state.Villain.CardId && state.Villain.Health <= 8 ? 200.0 : 20.0) * weights.Villain;
            }
            if (text.Contains("(thwart)", StringComparison.OrdinalIgnoreCase) || text.Contains("threat", StringComparison.OrdinalIgnoreCase))
                bonus += 16.0 * weights.Threat;
            return bonus;
        }
        return 4.0;
    }

    private static double EstimatePlayedCardHiddenValue(GameEngine engine, GameState state, string cardId, PaymentPlan plan, SeatWeights weights)
    {
        if (!state.Cards.ContainsKey(cardId)) return 2.0;
        var def = engine.Definition(state, cardId);
        double value = def.Type switch
        {
            "ally" => 18.0 * weights.Board,
            "upgrade" or "support" => 16.0 * weights.Board,
            "event" => 12.0,
            _ => 6.0,
        };
        if (def.Text.Contains("draw", StringComparison.OrdinalIgnoreCase)) value += 8.5;
        if (def.Text.Contains("search", StringComparison.OrdinalIgnoreCase)) value += 7.5;
        if (def.Text.Contains("thwart", StringComparison.OrdinalIgnoreCase) || def.Text.Contains("threat", StringComparison.OrdinalIgnoreCase)) value += 12.0 * weights.Threat;
        if (def.Text.Contains("attack", StringComparison.OrdinalIgnoreCase) || def.Text.Contains("damage", StringComparison.OrdinalIgnoreCase))
            value += (state.Villain.Health <= 8 ? 120.0 : 14.0) * weights.Villain;
        // Cards are redrawn at end of turn, so paying from hand has low opportunity cost.
        return value - plan.Cards.Count * 0.6;
    }

    // Smart exact-change canonical payment:
    // 1. Free resource abilities first (Helicarrier, Web-Shooter, Peter Parker, etc.).
    // 2. Match remaining cost without wasting 2- or 3-resource cards (Genius/Energy/Strength/Energy Absorption/Vibranium)
    //    on 1-cost plays, and avoid burning two 2-resource cards on a 3-cost play when a 1-resource card exists.
    private static PaymentPlan? CanonicalPayment(GameEngine engine, GameState state, string payingFor, int cost, string? required, SeatWeights weights, bool variable = false)
    {
        var all = engine.PaymentSources(state, payingFor);
        if (all.Count == 0)
            return engine.BuildPayment(state, payingFor, cost, required, all, variable);

        var abilities = all.Where(x => x.IsAbility).OrderBy(x => x.Id, StringComparer.Ordinal).ToList();
        var handCards = all.Where(x => !x.IsAbility).ToList();

        // Detect optional bonus resource symbol (e.g. For Justice! -> mental, Relentless Assault -> physical).
        string? bonusSym = null;
        if (required is null && cost > 0 && state.Cards.ContainsKey(payingFor))
        {
            var payText = engine.Definition(state, payingFor).Text;
            if (payText.Contains("using a [mental]", StringComparison.OrdinalIgnoreCase) || payText.Contains("using a mental", StringComparison.OrdinalIgnoreCase))
                bonusSym = "mental";
            else if (payText.Contains("using a [physical]", StringComparison.OrdinalIgnoreCase) || payText.Contains("using a physical", StringComparison.OrdinalIgnoreCase))
                bonusSym = "physical";
            else if (payText.Contains("using an [energy]", StringComparison.OrdinalIgnoreCase) || payText.Contains("using an energy", StringComparison.OrdinalIgnoreCase))
                bonusSym = "energy";
        }
        bool HasBonus(PaymentSource s) => bonusSym is not null && s.Symbols.Any(sym =>
            sym.Equals(bonusSym, StringComparison.OrdinalIgnoreCase) || sym.Equals("wild", StringComparison.OrdinalIgnoreCase));

        // Estimate remaining cost after free abilities (when no special symbol requirement).
        var abilityPower = required is null ? abilities.Sum(a => a.Symbols.Count) : 0;
        var rem = Math.Max(0, cost - abilityPower);

        List<PaymentSource> orderedCards;
        if (rem == 1)
        {
            // Never waste a 2- or 3-resource card on a 1-cost play if any 1-resource card is available!
            orderedCards = handCards
                .OrderBy(x => x.Symbols.Count == 1 ? 0 : 1)
                .ThenBy(x => HasBonus(x) ? 0 : 1)
                .ThenBy(x => StateEvaluator.CardKeepValue(engine, state, x.Id, weights))
                .ThenBy(x => x.Id, StringComparer.Ordinal)
                .ToList();
        }
        else if (rem == 2)
        {
            // Prefer exact-change 2-resource cards first, then 1-resource cards (preferring bonus symbol), 3-resource cards last.
            orderedCards = handCards
                .OrderBy(x => bonusSym is not null && HasBonus(x) && x.Symbols.Count <= 2 ? 0 : x.Symbols.Count == 2 ? 1 : x.Symbols.Count == 1 ? 2 : 3)
                .ThenBy(x => x.Symbols.Count == 2 ? 0 : x.Symbols.Count == 1 ? 1 : 2)
                .ThenBy(x => StateEvaluator.CardKeepValue(engine, state, x.Id, weights))
                .ThenBy(x => x.Id, StringComparer.Ordinal)
                .ToList();
        }
        else if (rem == 3)
        {
            // Exact change for 3: 3-resource card first; otherwise ONE 2-resource card + ONE 1-resource card (not two 2-resource cards!).
            var threes = handCards.Where(x => x.Symbols.Count >= 3).OrderBy(x => HasBonus(x) ? 0 : 1).ThenBy(x => StateEvaluator.CardKeepValue(engine, state, x.Id, weights)).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();
            var twos = handCards.Where(x => x.Symbols.Count == 2).OrderBy(x => HasBonus(x) ? 0 : 1).ThenBy(x => StateEvaluator.CardKeepValue(engine, state, x.Id, weights)).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();
            var ones = handCards.Where(x => x.Symbols.Count == 1).OrderBy(x => HasBonus(x) ? 0 : 1).ThenBy(x => StateEvaluator.CardKeepValue(engine, state, x.Id, weights)).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();
            orderedCards = [];
            orderedCards.AddRange(threes);
            if (twos.Count > 0 && ones.Count > 0)
            {
                orderedCards.Add(twos[0]);
                orderedCards.Add(ones[0]);
                orderedCards.AddRange(twos.Skip(1));
                orderedCards.AddRange(ones.Skip(1));
            }
            else
            {
                orderedCards.AddRange(twos);
                orderedCards.AddRange(ones);
            }
        }
        else
        {
            // Cost >= 4 (or 0): highest-value resource cards first, then lowest keep-value cards.
            orderedCards = handCards
                .OrderByDescending(x => x.Symbols.Count)
                .ThenBy(x => HasBonus(x) ? 0 : 1)
                .ThenBy(x => StateEvaluator.CardKeepValue(engine, state, x.Id, weights))
                .ThenBy(x => x.Id, StringComparer.Ordinal)
                .ToList();
        }

        var ordered = new List<PaymentSource>(abilities.Count + orderedCards.Count);
        ordered.AddRange(abilities);
        ordered.AddRange(orderedCards);
        return engine.BuildPayment(state, payingFor, cost, required, ordered, variable);
    }

    private static Command DecideMulligan(GameEngine engine, GameState state, PendingMoves pending, SeatWeights weights)
    {
        var discard = new List<string>();
        foreach (var id in pending.DiscardableHandCards)
        {
            var def = engine.Definition(state, id);
            var text = def.Text;
            var isDisposable = text.Contains("and discard it", StringComparison.OrdinalIgnoreCase)
                || text.Contains($"discard {def.Name}", StringComparison.OrdinalIgnoreCase);
            // Mulligan aggressively for setup engine: keep resource cards, permanent upgrades/supports (even Avengers Mansion!),
            // and strong allies (cost <= 4); dig away disposable upgrades (Tenacity) and situational/basic events.
            if (def.Type == "resource") continue;
            if (def.Type is "upgrade" or "support" && !isDisposable && def.Cost <= 4) continue;
            if (def.Type == "ally" && def.Cost <= 4) continue;
            discard.Add(id);
        }
        return MoveCommands.Mulligan(pending.PlayerId, discard);
    }

    private static Command DecideAcknowledgment(PendingMoves pending) =>
        pending.ConfirmDefenseActivationId is { } confirmId
            ? MoveCommands.ConfirmDefense(pending.PlayerId, confirmId)
            : MoveCommands.Acknowledge(pending.PlayerId, pending.Acknowledgment!.Id);

    private static Command DecideIndirect(GameEngine engine, GameState state, PendingMoves pending, SeatWeights weights)
    {
        var d = pending.Decision!;
        var targets = pending.AllocationTargets!;
        var allocation = new Dictionary<string, int>();
        var left = Math.Min(d.IndirectAmount!.Value, targets.Values.Sum());

        // Prefer soaking indirect damage on expendable allies first, hero last.
        var ordered = targets.OrderBy(kv =>
        {
            if (kv.Key == state.Player.IdentityId) return 100.0;
            if (state.Cards.TryGetValue(kv.Key, out var c) && c.Zone == Zone.Allies)
                return kv.Value; // soak on low-remaining-HP allies first
            return 50.0;
        }).ThenBy(kv => kv.Key, StringComparer.Ordinal);

        foreach (var pair in ordered)
        {
            if (left <= 0) break;
            var n = Math.Min(left, pair.Value);
            if (n > 0) { allocation[pair.Key] = n; left -= n; }
        }
        return MoveCommands.AllocateIndirect(pending.PlayerId, d.Id, allocation);
    }

    private static Command DecideChoice(GameEngine engine, GameState state, PendingMoves pending, int seat, SeatWeights weights, int depth = 0)
    {
        var d = pending.Decision!;
        if (d.MaxSelections > 1)
        {
            var scored = d.Options.Select(o =>
            {
                var val = state.Cards.ContainsKey(o.Id) ? StateEvaluator.CardKeepValue(engine, state, o.Id, weights) : 0.0;
                return (o.Id, Val: val);
            }).ToList();

            // For discard-like continuations pick lowest value up to MinSelections; otherwise highest up to MaxSelections.
            var isNegative = d.Continuation is EffectKind.Discard or EffectKind.DiscardFromHand or EffectKind.AllyLimit or EffectKind.RestrictedLimit;
            var pickCount = isNegative ? d.MinSelections : Math.Min(d.MaxSelections, d.Options.Count);
            var chosen = (isNegative ? scored.OrderBy(x => x.Val) : scored.OrderByDescending(x => x.Val))
                .ThenBy(x => x.Id, StringComparer.Ordinal)
                .Take(pickCount)
                .Select(x => x.Id);
            return MoveCommands.ChooseMany(pending.PlayerId, d.Id, chosen);
        }

        Command? bestCmd = null;
        var bestScore = double.NegativeInfinity;
        var rootEval = StateEvaluator.Evaluate(engine, state, seat, weights);
        var snap = BotVisibility.CaptureSnapshot(engine, state);
        var actingHeroName = state.Cards.ContainsKey(state.Player.IdentityId)
            ? engine.Definition(state, state.Player.IdentityId).Name
            : "";
        var hasPassOption = d.Options.Any(x => x.Label.Equals("Pass", StringComparison.OrdinalIgnoreCase));
        var isDiscardChoice = d.Prompt.Contains("discard", StringComparison.OrdinalIgnoreCase);
        foreach (var o in d.Options)
        {
            var cmd = MoveCommands.Choose(pending.PlayerId, d.Id, o.Id);
            double sc;
            var outcome = BotVisibility.TryApply(engine, state, snap, cmd, out var next);
            if (outcome == BotVisibility.TrialOutcome.Deterministic)
            {
                // Resolve immediate nested single-select Decisions for optional two-step triggers
                // (e.g. Interrogation Room: "Exhaust -> choose scheme") so they aren't scored at 0 vs Pass!
                if (depth == 0 && hasPassOption && next.Phase != Phase.GameOver && next.Decision is { MaxSelections: 1, Options.Count: <= 10 })
                {
                    var np = engine.DescribePending(next);
                    if (np.Kind == PendingMoveKind.Decision)
                    {
                        var childCmd = DecideChoice(engine, next, np, seat, weights, 1);
                        if (BotVisibility.TryApplyDeterministic(engine, next, childCmd, out var afterChild))
                            next = afterChild;
                    }
                }
                sc = StateEvaluator.Evaluate(engine, next, seat, weights);
                if (state.Players.Count > 1 && !string.IsNullOrEmpty(actingHeroName)
                    && o.Label.Contains(actingHeroName, StringComparison.OrdinalIgnoreCase)
                    && (d.Prompt.Contains("reduce", StringComparison.OrdinalIgnoreCase) || d.Prompt.Contains("draw", StringComparison.OrdinalIgnoreCase)))
                    sc += 8.0;
            }
            else if (outcome == BotVisibility.TrialOutcome.HiddenBoundary)
            {
                sc = rootEval + EstimateHiddenChoiceDelta(o.Label, d.Prompt, weights);
                // When choosing a card to discard for a draw/cycle effect (e.g. Alpha Flight Station), discard the lowest keep-value card!
                if (isDiscardChoice && state.Cards.ContainsKey(o.Id))
                    sc -= StateEvaluator.CardKeepValue(engine, state, o.Id, weights);
                if (state.Players.Count > 1 && !string.IsNullOrEmpty(actingHeroName)
                    && o.Label.Contains(actingHeroName, StringComparison.OrdinalIgnoreCase)
                    && (d.Prompt.Contains("draw", StringComparison.OrdinalIgnoreCase) || d.Prompt.Contains("search", StringComparison.OrdinalIgnoreCase)))
                    sc += 6.0;
            }
            else
            {
                continue;
            }

            if (IsBetter(sc, bestScore, state, seat, cmd, bestCmd))
            {
                bestScore = sc;
                bestCmd = cmd;
            }
        }
        return bestCmd ?? MoveCommands.Choose(pending.PlayerId, d.Id, d.Options[0].Id);
    }

    private static double EstimateHiddenChoiceDelta(string label, string prompt, SeatWeights weights)
    {
        var text = (label + " " + prompt).ToLowerInvariant();
        if (label.Equals("pass", StringComparison.OrdinalIgnoreCase) || text.Contains("do nothing"))
            return -0.5;
        // Negative hidden-zone outcomes (spawning Ultron drones, dealing encounter cards, discarding from deck, etc.).
        if (text.Contains("drone") || text.Contains("minion into play"))
            return -38.0 * weights.Minions;
        if (text.Contains("encounter card") || text.Contains("facedown") || text.Contains("nemesis"))
            return -24.0 * weights.Minions;
        if (text.Contains("exhaust") && text.Contains("obligation"))
            return -10.0;
        // Positive hidden-zone outcomes (drawing cards, searching deck for hero/upgrade/ally).
        if (text.Contains("draw 3")) return 24.0;
        if (text.Contains("draw 2")) return 16.0;
        if (text.Contains("draw")) return 9.0;
        if (text.Contains("search") || text.Contains("add it to your hand")) return 8.0;
        return 1.0;
    }

    private static Command DecideDefend(GameEngine engine, GameState state, PendingMoves pending, int seat, SeatWeights weights)
    {
        var defenders = pending.Defenders!;
        var actId = pending.ActivationId!;
        var hero = state.Player;
        var isVillainAttack = state.Activation is { EnemyId: { } eid } && eid == state.Villain.CardId;
        var attackerAtk = state.Activation is { EnemyId: { } atkId } && state.Cards.ContainsKey(atkId)
            ? engine.Value(state, atkId, Stat.Attack)
            : engine.VillainAttack(state);
        var attackerText = state.Activation is { EnemyId: { } tid } && state.Cards.ContainsKey(tid)
            ? engine.Definition(state, tid).Text
            : "";
        var boostMult = isVillainAttack && (attackerText.Contains("additional boost card", StringComparison.OrdinalIgnoreCase)
            || attackerText.Contains("two boost cards", StringComparison.OrdinalIgnoreCase)) ? 2.0 : 1.0;
        // Villain attacks receive boost card(s); minions do not.
        var expectedHit = attackerAtk + (isVillainAttack ? 1.6 * boostMult : 0.0);
        var worstHit = attackerAtk + (isVillainAttack ? 3.0 * boostMult : 0.0);

        var hasOverkill = state.Activation is { EnemyId: { } okId } && state.Cards.ContainsKey(okId)
            && engine.HasKeyword(state, okId, Keyword.Overkill);

        string bestId = defenders[0];
        var bestScore = double.NegativeInfinity;

        foreach (var id in defenders)
        {
            double sc;
            if (id == "none")
            {
                var dmg = hero.Status.Tough > 0 ? 0.0 : expectedHit;
                var lethal = hero.Status.Tough == 0 && expectedHit >= hero.Health;
                var spikeLethal = hero.Status.Tough == 0 && worstHit >= hero.Health;
                // Proportional low-HP danger so a 1-ATK drone doesn't force a hero to exhaust unless truly lethal.
                var lowHpPenalty = dmg > 0 && hero.Health - dmg <= 4 ? dmg * 4.0 : 0.0;
                sc = (lethal ? -600.0 : spikeLethal ? -130.0 : 0.0) - dmg * 4.8 * weights.Protect - lowHpPenalty + 3.0;
            }
            else if (state.Players.FirstOrDefault(p => p.IdentityId == id) is { } defHero)
            {
                var def = engine.Value(state, defHero.IdentityId, Stat.Defense);
                var dmg = defHero.Status.Tough > 0 ? 0.0 : Math.Max(0.0, expectedHit - def);
                var lethal = defHero.Status.Tough == 0 && dmg >= defHero.Health;
                // Don't exhaust a hero to block a 1-ATK minion unless it would literally kill the hero.
                var tinyMinionPenalty = !isVillainAttack && attackerAtk <= 1 && expectedHit < hero.Health ? 18.0 : 0.0;
                // Check if defHero has a ready-after-defending upgrade (e.g. Indomitable) or Retaliate.
                var defSeatIdx = state.Players.FindIndex(p => p.Id == defHero.Id);
                var hasReadyAfterDef = defSeatIdx >= 0 && state.ZonesOf(defSeatIdx)[Zone.Upgrades].Any(uId =>
                    state.Cards.ContainsKey(uId)
                    && engine.Definition(state, uId).Text.Contains("after your hero defends", StringComparison.OrdinalIgnoreCase)
                    && engine.Definition(state, uId).Text.Contains("ready your hero", StringComparison.OrdinalIgnoreCase));
                var hasRetaliate = state.Cards.ContainsKey(defHero.IdentityId)
                    && engine.Definition(state, defHero.IdentityId).Text.Contains("Retaliate", StringComparison.OrdinalIgnoreCase);
                // High-DEF heroes (Spider-Man 3 DEF, Black Panther + Armored Vest) and Indomitable get great defense value.
                var exhaustCost = hasReadyAfterDef ? 1.5 : hero.Health <= worstHit + 2 ? 4.5 : (def >= 3 ? 8.5 : 12.5);
                var retaliateBonus = hasRetaliate && isVillainAttack ? 4.5 : 0.0;
                var teammateSaveBonus = defHero.Id != hero.Id && worstHit >= hero.Health && !lethal ? 80.0 : 0.0;
                sc = (lethal ? -450.0 : -dmg * 4.4 * weights.Protect) - exhaustCost - tinyMinionPenalty + retaliateBonus + teammateSaveBonus;
            }
            else if (state.Cards.TryGetValue(id, out var ally))
            {
                // Chump-blocking absorbs the entire attack (unless Overkill leaks excess damage to the hero).
                var remHp = Math.Max(1, engine.HitPoints(state, id) - ally.Damage);
                var isMine = ally.OwnerId == hero.Id || ally.ControllerId == hero.Id;
                var allyCost = 2.5 + remHp * 3.2 + (ally.Status.Tough > 0 ? -7.0 : 0.0);
                var overkillLeak = hasOverkill ? Math.Max(0.0, expectedHit - remHp) * 4.8 * weights.Protect : 0.0;
                var overkillLethal = hasOverkill && expectedHit - remHp >= hero.Health ? -400.0 : 0.0;
                var villainBlockBonus = isVillainAttack ? 6.0 : 0.0;
                sc = -allyCost - overkillLeak + overkillLethal + villainBlockBonus + (worstHit >= hero.Health && !hasOverkill ? 140.0 : 0.0) + (isMine ? 0.5 : 0.0);
            }
            else
            {
                sc = -20.0;
            }

            var cmd = MoveCommands.Defend(pending.PlayerId, actId, id);
            if (IsBetter(sc, bestScore, state, seat, cmd, MoveCommands.Defend(pending.PlayerId, actId, bestId)))
            {
                bestScore = sc;
                bestId = id;
            }
        }
        return MoveCommands.Defend(pending.PlayerId, actId, bestId);
    }

    private static Command DecideWindow(GameEngine engine, GameState state, PendingMoves pending, int seat, SeatWeights weights)
    {
        var w = pending.Window!;
        var passCmd = MoveCommands.PassWindow(pending.PlayerId, w.Id);
        var bestCmd = passCmd;
        var snap = BotVisibility.CaptureSnapshot(engine, state);
        var bestScore = BotVisibility.TryApplyDeterministic(engine, state, snap, passCmd, out var afterPass)
            ? StateEvaluator.Evaluate(engine, afterPass, seat, weights)
            : StateEvaluator.Evaluate(engine, state, seat, weights);

        foreach (var o in pending.WindowOptions!)
        {
            var def = state.Cards.ContainsKey(o.CardId) ? engine.Definition(state, o.CardId) : null;
            // Never suicide with self-damage threat redirects (e.g. Great Responsibility) or waste them on non-urgent schemes!
            if (def is not null && def.Text.Contains("take that much damage instead", StringComparison.OrdinalIgnoreCase))
            {
                var hpAfter = state.Player.Health - w.Amount;
                var isFinal = state.Zones[Zone.MainSchemeDeck].Count == 0;
                var wouldSchemeOut = isFinal && state.MainScheme.Threat + w.Amount >= state.MainScheme.Limit;
                if (hpAfter <= 0 || (!wouldSchemeOut && hpAfter <= 4))
                    continue;
            }

            Command cmd;
            PaymentPlan? pay = null;
            if (!o.FromHand && o.Cost == 0)
            {
                cmd = MoveCommands.TriggerWindow(pending.PlayerId, w.Id, o.CardId);
            }
            else
            {
                pay = CanonicalPayment(engine, state, o.CardId, o.Cost, o.Required, weights);
                if (pay is null) continue;
                cmd = MoveCommands.TriggerWindow(pending.PlayerId, w.Id, o.CardId, pay);
            }

            double sc;
            var outcome = BotVisibility.TryApply(engine, state, snap, cmd, out var next);
            if (outcome == BotVisibility.TrialOutcome.Rejected)
                continue;

            if (outcome == BotVisibility.TrialOutcome.Deterministic)
            {
                // Resolve immediate target Decisions or inner damage/ack windows so triggers like She-Hulk's flip damage
                // or Great Responsibility's self-damage are evaluated AFTER their actual effect!
                for (var sub = 0; sub < 4 && next.Phase != Phase.GameOver; sub++)
                {
                    var np = engine.DescribePending(next);
                    if (np.Kind == PendingMoveKind.Decision && np.Decision!.MaxSelections == 1 && np.Decision.Options.Count <= 20)
                    {
                        var ch = DecideChoice(engine, next, np, seat, weights);
                        if (!BotVisibility.TryApplyDeterministic(engine, next, ch, out var afterCh)) break;
                        next = afterCh;
                    }
                    else if (np.Kind == PendingMoveKind.Window && np.Window is { Kind: WindowKind.CharacterDamage or WindowKind.AttackDamage } innerW)
                    {
                        var innerPass = MoveCommands.PassWindow(np.PlayerId, innerW.Id);
                        if (!BotVisibility.TryApplyDeterministic(engine, next, innerPass, out var afterInner)) break;
                        next = afterInner;
                    }
                    else if (np.Kind == PendingMoveKind.Acknowledgment)
                    {
                        if (!BotVisibility.TryApplyDeterministic(engine, next, DecideAcknowledgment(np), out var afterAck)) break;
                        next = afterAck;
                    }
                    else
                    {
                        break;
                    }
                }
                sc = StateEvaluator.Evaluate(engine, next, seat, weights);
            }
            else
            {
                // Free responses/interrupts (draw, prevent, cancel) are generally strong; paid ones need clear value.
                var freeBonus = o.Cost == 0 && !o.FromHand ? 9.0 : 4.5;
                if (def is not null && (def.Text.Contains("cancel", StringComparison.OrdinalIgnoreCase) || def.Text.Contains("prevent", StringComparison.OrdinalIgnoreCase)))
                    freeBonus += 8.0 * weights.Protect;
                if (def is not null && def.Text.Contains("draw", StringComparison.OrdinalIgnoreCase))
                    freeBonus += 6.5;
                sc = bestScore + freeBonus - (pay?.Cards.Count ?? 0) * 3.5;
            }

            if (IsBetter(sc, bestScore, state, seat, cmd, bestCmd))
            {
                bestScore = sc;
                bestCmd = cmd;
            }
        }
        return bestCmd;
    }

    private static Command DecidePayment(GameEngine engine, GameState state, PendingMoves pending, int seat, SeatWeights weights)
    {
        var payState = pending.Payment!;
        if (CanonicalPayment(engine, state, payState.CardId, payState.Cost, payState.Required, weights, payState.Variable && !payState.Ability) is { } pay)
        {
            var cmd = MoveCommands.Pay(pending.PlayerId, payState.CardId, pay);
            if (engine.ValidatePaymentCommand(state, payState, cmd))
                return cmd;
        }
        return MoveCommands.CancelPayment(pending.PlayerId);
    }

    private static Command DecideDiscard(GameEngine engine, GameState state, PendingMoves pending, SeatWeights weights)
    {
        if (pending.CanConfirmDiscard)
        {
            // Even when at/below hand size, discard truly weak leftover cards (< 6.0) to draw fresh cards.
            var weak = pending.DiscardableHandCards
                .Select(id => (Id: id, Keep: StateEvaluator.CardKeepValue(engine, state, id, weights), Def: engine.Definition(state, id)))
                .Where(x => x.Def.Type != "resource" && x.Keep < 6.0)
                .OrderBy(x => x.Keep)
                .ThenBy(x => x.Id, StringComparer.Ordinal)
                .FirstOrDefault();
            if (weak.Id is not null)
                return MoveCommands.DiscardCard(pending.PlayerId, weak.Id);
            return MoveCommands.ConfirmDiscard(pending.PlayerId);
        }
        var worst = pending.DiscardableHandCards
            .OrderBy(id => StateEvaluator.CardKeepValue(engine, state, id, weights))
            .ThenBy(id => id, StringComparer.Ordinal)
            .First();
        return MoveCommands.DiscardCard(pending.PlayerId, worst);
    }

    private static bool IsBetter(double score, double bestScore, GameState state, int seat, Command candidate, Command? currentBest)
    {
        if (currentBest is null) return true;
        if (score > bestScore + 1e-6) return true;
        if (score < bestScore - 1e-6) return false;
        // Tie-break on logical game state (Seed, Turn, Random.Position, seat) rather than transport Revision
        // so undoing and replaying a human move reproduces identical bot moves (B1.5).
        var logicalStep = ((long)state.Turn << 32) | (uint)state.Random.Position;
        var hA = BotTieBreaker.Hash(state.Seed, logicalStep, seat, $"{candidate.Kind}:{candidate.SourceId}:{candidate.TargetId}:{candidate.ChoiceId}");
        var hB = BotTieBreaker.Hash(state.Seed, logicalStep, seat, $"{currentBest.Kind}:{currentBest.SourceId}:{currentBest.TargetId}:{currentBest.ChoiceId}");
        return hA > hB;
    }
}
