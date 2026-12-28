using System.Text.Json;

namespace MarvelChampions.Local.Engine;

public enum PendingMoveKind
{
    GameOver,
    Mulligan,
    Acknowledgment,
    IndirectAllocation,
    Decision,
    Defend,
    Window,
    Payment,
    Discard,
    Actions,
}

public sealed record PaymentSource(string Id, bool IsAbility, IReadOnlyList<string> Symbols);
public sealed record PaymentPlan(IReadOnlyList<string> Cards, IReadOnlyList<string> Abilities);

public sealed record PendingMoves(
    PendingMoveKind Kind,
    string PlayerId,
    int PlayerIndex,
    IReadOnlyList<string> DiscardableHandCards,
    bool CanConfirmDiscard = false,
    Acknowledgment? Acknowledgment = null,
    string? ConfirmDefenseActivationId = null,
    PendingDecision? Decision = null,
    IReadOnlyDictionary<string, int>? AllocationTargets = null,
    string? ActivationId = null,
    IReadOnlyList<string>? Defenders = null,
    InterruptWindow? Window = null,
    IReadOnlyList<WindowOption>? WindowOptions = null,
    PendingPayment? Payment = null,
    IReadOnlyList<LegalAction>? Actions = null);

public static class MoveCommands
{
    public static Command Mulligan(string playerId, IEnumerable<string> discardCardIds) =>
        new(CommandKind.Mulligan, playerId, CardIds: discardCardIds.ToList());

    public static Command Acknowledge(string playerId, string decisionId) =>
        new(CommandKind.Acknowledge, playerId, DecisionId: decisionId);

    public static Command ConfirmDefense(string playerId, string activationId) =>
        new(CommandKind.Defend, playerId, TargetId: "confirm", DecisionId: activationId);

    public static Command AllocateIndirect(string playerId, string decisionId, IReadOnlyDictionary<string, int> allocation) =>
        new(CommandKind.Choose, playerId, DecisionId: decisionId, ChoiceId: JsonSerializer.Serialize(allocation));

    public static Command Choose(string playerId, string decisionId, string choiceId) =>
        new(CommandKind.Choose, playerId, DecisionId: decisionId, ChoiceId: choiceId);

    public static Command ChooseMany(string playerId, string decisionId, IEnumerable<string> choiceIds) =>
        new(CommandKind.Choose, playerId, DecisionId: decisionId, ChoiceId: string.Join(",", choiceIds));

    public static Command Defend(string playerId, string activationId, string defenderId) =>
        new(CommandKind.Defend, playerId, TargetId: defenderId, DecisionId: activationId);

    public static Command PassWindow(string playerId, string windowId) =>
        new(CommandKind.Interrupt, playerId, DecisionId: windowId);

    public static Command TriggerWindow(string playerId, string windowId, string sourceId, PaymentPlan? payment = null) =>
        payment is null
            ? new(CommandKind.Interrupt, playerId, SourceId: sourceId, DecisionId: windowId)
            : new(CommandKind.Interrupt, playerId, SourceId: sourceId, DecisionId: windowId, CardIds: payment.Cards.ToList(), ResourceAbilityIds: payment.Abilities.ToList());

    public static Command CancelPayment(string playerId) =>
        new(CommandKind.CancelPayment, playerId);

    public static Command Pay(string playerId, string cardId, PaymentPlan payment) =>
        new(CommandKind.PlayCard, playerId, cardId, CardIds: payment.Cards.ToList(), ResourceAbilityIds: payment.Abilities.ToList());

    public static Command DiscardCard(string playerId, string cardId) =>
        new(CommandKind.DiscardCard, playerId, cardId);

    public static Command ConfirmDiscard(string playerId) =>
        new(CommandKind.ConfirmDiscard, playerId);

    public static Command Action(string playerId, LegalAction action, string? targetId = null) =>
        action.Kind switch
        {
            CommandKind.EndTurn => new(CommandKind.EndTurn, playerId),
            CommandKind.UseAbility => new(CommandKind.UseAbility, playerId, action.SourceId, AbilityIndex: action.AbilityIndex),
            CommandKind.ChangeForm when targetId is not null => new(CommandKind.ChangeForm, playerId, TargetId: targetId),
            CommandKind.InitiatePlay => new(CommandKind.InitiatePlay, playerId, action.SourceId, targetId),
            CommandKind.Attack or CommandKind.Thwart or CommandKind.AllyAttack or CommandKind.AllyThwart =>
                new(action.Kind, playerId, action.SourceId, targetId),
            _ => new(action.Kind, playerId, action.SourceId),
        };
}

public sealed partial class GameEngine
{
    public PendingMoves DescribePending(GameState s)
    {
        var p = s.Player.Id;
        var seat = s.CurrentPlayer;
        if (s.Phase == Phase.GameOver)
            return new(PendingMoveKind.GameOver, p, seat, []);

        if (s.Phase == Phase.Mulligan)
            return new(PendingMoveKind.Mulligan, p, seat, s.Zones[Zone.Hand].Where(c => Discardable(s, c)).ToList());

        if (s.Acknowledgment is { } ack)
        {
            var confirmId = ack.Kind == "BoostReveal" && s.Activation is { DefenderSelected: true } a ? a.Id : null;
            return new(PendingMoveKind.Acknowledgment, p, seat, [], Acknowledgment: ack, ConfirmDefenseActivationId: confirmId);
        }

        if (s.Decision is { } d)
        {
            if (d.IndirectAmount is not null)
                return new(PendingMoveKind.IndirectAllocation, p, seat, [], Decision: d, AllocationTargets: AllocationTargets(s, d));
            return new(PendingMoveKind.Decision, p, seat, [], Decision: d);
        }

        if (s.Activation?.AwaitingDefender == true)
            return new(PendingMoveKind.Defend, p, seat, [], ActivationId: s.Activation.Id, Defenders: Defenders(s));

        if (s.Window is { } w)
            return new(PendingMoveKind.Window, p, seat, [], Window: w, WindowOptions: WindowOptions(s));

        if (s.Payment is { } pending)
            return new(PendingMoveKind.Payment, p, seat, [], Payment: pending);

        if (s.Phase == Phase.Discard)
        {
            var discardable = s.Zones[Zone.Hand].Where(c => Discardable(s, c)).ToList();
            var canConfirm = s.Zones[Zone.Hand].Count <= HandSize(s) || discardable.Count == 0;
            return new(PendingMoveKind.Discard, p, seat, discardable, CanConfirmDiscard: canConfirm);
        }

        return new(PendingMoveKind.Actions, p, seat, [], Actions: LegalActions(s));
    }

    public IReadOnlyList<PaymentSource> PaymentSources(GameState s, string payingFor)
    {
        var only = RequiredPlaySymbol(s, payingFor);
        var sources = s.Zones[Zone.Hand]
            .Where(id => id != payingFor)
            .Select(id =>
            {
                var handResources = HandResources(s, id);
                var total = Math.Max(1, handResources.Sum(x => x.Amount));
                var value = ResourceValue(s, id, payingFor);
                var symbols = handResources.SelectMany(r => Enumerable.Repeat(r.Symbol, r.Amount * value / total)).ToList();
                return new PaymentSource(id, false, symbols);
            })
            .Concat(ResourceAbilities(s, payingFor)
                .GroupBy(a => a.Id)
                .Select(g => new PaymentSource(g.Key, true, g.Select(a => a.Symbol).ToList())))
            .Where(x => x.Symbols.Count > 0 && (only is null || x.Symbols.All(v => v == only || v == "Wild")))
            .ToList();
        return sources;
    }

    public PaymentPlan? BuildPayment(
        GameState s,
        string payingFor,
        int cost,
        string? required,
        IReadOnlyList<PaymentSource> orderedSources,
        bool variable = false,
        Func<bool>? shouldOverpay = null)
    {
        if (required == "Different")
        {
            for (var i = 0; i < orderedSources.Count; i++)
            for (var j = i; j < orderedSources.Count; j++)
            {
                var chosen = i == j ? new[] { orderedSources[i] } : new[] { orderedSources[i], orderedSources[j] };
                var pool = chosen.SelectMany(x => x.Symbols).ToList();
                if (pool.Count >= 2 && (pool.Contains("Wild") || pool.Distinct().Count() > 1))
                    return new(chosen.Where(x => !x.IsAbility).Select(x => x.Id).ToList(), chosen.Where(x => x.IsAbility).Select(x => x.Id).ToList());
            }
            return null;
        }

        // Mixed-symbol ability costs use the same comma-separated format as Spend.
        // Match printed symbols first so a Wild can fill any remaining gap.
        if (required?.Contains(',') == true)
        {
            var needed = required.Split(',');
            var selected = new List<PaymentSource>();
            var used = new HashSet<string>();
            foreach (var source in orderedSources)
            {
                var exhausts = source.IsAbility
                    ? new List<string> { ResourceCard(source.Id) }
                    : s.Cards[source.Id].PaymentExhaustions ?? [];
                if (exhausts.Any(used.Contains)) continue;
                if (!source.Symbols.Any(sym => sym == "Wild" || needed.Contains(sym))) continue;
                selected.Add(source);
                used.UnionWith(exhausts);
                bool Enough() => selected.Sum(x => x.Symbols.Count) >= cost &&
                    Covers(selected.SelectMany(x => x.Symbols), needed);
                if (!Enough()) continue;
                // Drop redundant sources, preferring earlier sources on a tie.
                for (int i = selected.Count - 1; i >= 0; i--)
                {
                    var candidate = selected[i];
                    selected.RemoveAt(i);
                    if (!Enough()) selected.Insert(i, candidate);
                }
                return new(selected.Where(x => !x.IsAbility).Select(x => x.Id).ToList(),
                    selected.Where(x => x.IsAbility).Select(x => x.Id).ToList());
            }
            return null;
        }

        bool Counts(string symbol) => required is null || symbol == required || symbol == "Wild";
        var cards = new List<string>();
        var abilities = new List<string>();
        var paid = 0;
        var remaining = orderedSources.ToList();

        // RR Requirement (Resources): first a source for each listed symbol (exact, else wild), then the rest of the cost.
        if (required is null && RequiredResources(s, payingFor) is { } requirement)
        {
            foreach (var symbol in requirement.Split(','))
            {
                var pick = remaining.FirstOrDefault(x => x.Symbols.Contains(symbol))
                    ?? remaining.FirstOrDefault(x => x.Symbols.Contains("Wild"));
                if (pick is null) return null;
                remaining.Remove(pick);
                (pick.IsAbility ? abilities : cards).Add(pick.Id);
                paid += pick.Symbols.Count;
            }
        }

        var exhausted = new HashSet<string>();
        foreach (var source in remaining)
        {
            if (paid >= cost && ((cost > 0 && !variable) || shouldOverpay is null || !shouldOverpay())) break;
            var useful = source.Symbols.Count(Counts);
            if (useful == 0) continue;
            var costs = source.IsAbility
                ? new List<string> { ResourceCard(source.Id) }
                : s.Cards[source.Id].PaymentExhaustions ?? [];
            if (costs.Any(exhausted.Contains)) continue;
            exhausted.UnionWith(costs);
            (source.IsAbility ? abilities : cards).Add(source.Id);
            paid += useful;
        }

        // A zero-cost event targeting a discard-pile card has a further payment for that target.
        if (cost == 0 && PlayTargets(s, payingFor).Any(id => s.Zones[Zone.PlayerDiscard].Contains(id)))
            return new([], []);

        return paid >= cost ? new(cards, abilities) : null;
    }

    public bool ValidatePaymentCommand(GameState s, PendingPayment pending, Command command)
    {
        var discardTarget = pending.TargetId is { } t && Enumerable.Range(0, s.Players.Count).Any(i => s.ZonesOf(i)[Zone.PlayerDiscard].Contains(t));
        return !discardTarget && !HasPaidRequirement(s, pending.CardId)
            || Apply(Restore(Checkpoint(s)), command).Accepted;
    }

    public IReadOnlyList<Command> EnumerateLegalCommands(GameState s)
    {
        var pending = DescribePending(s);
        var p = pending.PlayerId;
        var list = new List<Command>();
        switch (pending.Kind)
        {
            case PendingMoveKind.GameOver:
                return list;
            case PendingMoveKind.Mulligan:
                list.Add(MoveCommands.Mulligan(p, []));
                if (pending.DiscardableHandCards.Count > 0)
                    list.Add(MoveCommands.Mulligan(p, pending.DiscardableHandCards));
                return list;
            case PendingMoveKind.Acknowledgment:
                list.Add(MoveCommands.Acknowledge(p, pending.Acknowledgment!.Id));
                if (pending.ConfirmDefenseActivationId is { } confirmId)
                    list.Add(MoveCommands.ConfirmDefense(p, confirmId));
                return list;
            case PendingMoveKind.IndirectAllocation:
            {
                var d = pending.Decision!;
                var targets = pending.AllocationTargets!;
                var allocation = new Dictionary<string, int>();
                var left = Math.Min(d.IndirectAmount!.Value, targets.Values.Sum());
                foreach (var pair in targets)
                {
                    if (left <= 0) break;
                    var n = Math.Min(left, pair.Value);
                    if (n > 0) { allocation[pair.Key] = n; left -= n; }
                }
                list.Add(MoveCommands.AllocateIndirect(p, d.Id, allocation));
                return list;
            }
            case PendingMoveKind.Decision:
            {
                var d = pending.Decision!;
                if (d.MaxSelections > 1)
                {
                    var min = Math.Clamp(d.MinSelections, 0, d.Options.Count);
                    list.Add(MoveCommands.ChooseMany(p, d.Id, d.Options.Take(min).Select(o => o.Id)));
                    var max = Math.Clamp(d.MaxSelections, min, d.Options.Count);
                    if (max > min)
                        list.Add(MoveCommands.ChooseMany(p, d.Id, d.Options.Take(max).Select(o => o.Id)));
                }
                else
                {
                    foreach (var o in d.Options)
                        list.Add(MoveCommands.Choose(p, d.Id, o.Id));
                }
                return list;
            }
            case PendingMoveKind.Defend:
                foreach (var id in pending.Defenders!)
                    list.Add(MoveCommands.Defend(p, pending.ActivationId!, id));
                return list;
            case PendingMoveKind.Window:
            {
                var w = pending.Window!;
                list.Add(MoveCommands.PassWindow(p, w.Id));
                foreach (var o in pending.WindowOptions!)
                {
                    if (!o.FromHand && o.Cost == 0)
                        list.Add(MoveCommands.TriggerWindow(p, w.Id, o.CardId));
                    else if (BuildPayment(s, o.CardId, o.Cost, o.Required, PaymentSources(s, o.CardId)) is { } pay)
                        list.Add(MoveCommands.TriggerWindow(p, w.Id, o.CardId, pay));
                }
                return list;
            }
            case PendingMoveKind.Payment:
            {
                var payState = pending.Payment!;
                list.Add(MoveCommands.CancelPayment(p));
                if (BuildPayment(s, payState.CardId, payState.Cost, payState.Required, PaymentSources(s, payState.CardId), payState.Variable && !payState.Ability) is { } pay)
                {
                    var command = MoveCommands.Pay(p, payState.CardId, pay);
                    if (ValidatePaymentCommand(s, payState, command))
                        list.Add(command);
                }
                return list;
            }
            case PendingMoveKind.Discard:
                foreach (var id in pending.DiscardableHandCards)
                    list.Add(MoveCommands.DiscardCard(p, id));
                if (pending.CanConfirmDiscard)
                    list.Add(MoveCommands.ConfirmDiscard(p));
                return list;
            case PendingMoveKind.Actions:
                foreach (var a in pending.Actions!)
                {
                    switch (a.Kind)
                    {
                        case CommandKind.Attack:
                        case CommandKind.Thwart:
                        case CommandKind.AllyAttack:
                        case CommandKind.AllyThwart:
                            foreach (var t in a.Targets ?? [])
                                list.Add(MoveCommands.Action(p, a, t));
                            break;
                        case CommandKind.InitiatePlay:
                            var targets = PlayTargets(s, a.SourceId!);
                            if (targets.Count == 0)
                                list.Add(MoveCommands.Action(p, a));
                            else
                                foreach (var t in targets)
                                    list.Add(MoveCommands.Action(p, a, t));
                            break;
                        case CommandKind.ChangeForm when a.Targets is { Count: > 0 }:
                            foreach (var t in a.Targets)
                                list.Add(MoveCommands.Action(p, a, t));
                            break;
                        default:
                            list.Add(MoveCommands.Action(p, a));
                            break;
                    }
                }
                return list;
            default:
                return list;
        }
    }
}
