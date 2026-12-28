using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Bots;

// B1.2 baseline bot: wraps the fuzzer's sensible policy on top of GameEngine.DescribePending,
// using deterministic hash tie-breaking (never GameState.Random) and reading only visible state.
public sealed class SensibleFuzzerBot : IBot
{
    public string Name => "sensible-fuzzer";

    private sealed record Weighted(Command Command, int Weight);

    public Command Decide(GameEngine engine, GameState state, BotSettings settings)
    {
        var pending = engine.DescribePending(state);
        var p = pending.PlayerId;
        var seat = pending.PlayerIndex;
        var salt = 0;
        int Next(int maxExclusive) => BotTieBreaker.NextInt(state.Seed, state.Revision, seat, salt++, maxExclusive);

        var list = new List<Weighted>();
        var urgent = state.MainScheme.Threat >= Math.Max(1, state.MainScheme.Limit - 4) || state.Zones[Zone.SideSchemes].Count > 0;
        var hurt = state.Player.Health * 2 <= state.Player.MaxHealth;

        int SensibleWeight(CommandKind kind, int weight) => kind switch
        {
            CommandKind.Thwart or CommandKind.AllyThwart => urgent ? 20 : 1,
            CommandKind.Attack or CommandKind.AllyAttack => urgent ? 2 : 12,
            CommandKind.Recover => hurt ? 12 : 0,
            CommandKind.ChangeForm => state.Player.Form == Form.AlterEgo ? (hurt && GameEngine.CanRecover(state) ? 0 : 30) : (hurt && !urgent ? 15 : 0),
            CommandKind.InitiatePlay or CommandKind.UseAbility => 4,
            CommandKind.EndTurn => 1,
            _ => weight,
        };

        void Add(Command cmd, int weight = 1, int factor = 1)
        {
            var w = SensibleWeight(cmd.Kind, weight) * factor;
            if (w > 0) list.Add(new(cmd, w));
        }

        PaymentPlan? BuildSensiblePayment(string payingFor, int cost, string? required, bool variable = false)
        {
            var ordered = engine.PaymentSources(state, payingFor)
                .OrderBy(x => x.IsAbility || engine.Definition(state, x.Id).Type == "resource" ? 0 : 1)
                .ThenBy(x => BotTieBreaker.Hash(state.Seed, state.Revision, seat, $"pay:{payingFor}:{x.Id}"))
                .ToList();
            return engine.BuildPayment(state, payingFor, cost, required, ordered, variable, () => Next(4) == 0);
        }

        switch (pending.Kind)
        {
            case PendingMoveKind.Mulligan:
            {
                var discard = pending.DiscardableHandCards.Where(_ => Next(3) == 0).ToList();
                return MoveCommands.Mulligan(p, discard);
            }
            case PendingMoveKind.Acknowledgment:
            {
                Add(MoveCommands.Acknowledge(p, pending.Acknowledgment!.Id));
                if (pending.ConfirmDefenseActivationId is { } confirmId)
                    Add(MoveCommands.ConfirmDefense(p, confirmId));
                break;
            }
            case PendingMoveKind.IndirectAllocation:
            {
                var d = pending.Decision!;
                var targets = pending.AllocationTargets!;
                var allocation = new Dictionary<string, int>();
                var left = Math.Min(d.IndirectAmount!.Value, targets.Values.Sum());
                if (d.Continuation == EffectKind.Divide)
                {
                    var keys = targets.Keys.ToList();
                    for (; left > 0; left--)
                    {
                        var t = keys[Next(keys.Count)];
                        allocation[t] = allocation.GetValueOrDefault(t) + 1;
                    }
                }
                else
                {
                    foreach (var pair in targets.OrderBy(kv => BotTieBreaker.Hash(state.Seed, state.Revision, seat, $"ind:{kv.Key}")))
                    {
                        var n = Math.Min(left, pair.Value);
                        allocation[pair.Key] = n;
                        left -= n;
                    }
                }
                return MoveCommands.AllocateIndirect(p, d.Id, allocation);
            }
            case PendingMoveKind.Decision:
            {
                var d = pending.Decision!;
                if (d.MaxSelections > 1)
                {
                    var span = Math.Max(1, d.MaxSelections - d.MinSelections + 1);
                    var count = d.MinSelections + Next(span);
                    var chosen = d.Options
                        .OrderBy(o => BotTieBreaker.Hash(state.Seed, state.Revision, seat, $"opt:{o.Id}"))
                        .Take(count)
                        .Select(o => o.Id);
                    return MoveCommands.ChooseMany(p, d.Id, chosen);
                }
                foreach (var o in d.Options)
                    Add(MoveCommands.Choose(p, d.Id, o.Id));
                break;
            }
            case PendingMoveKind.Defend:
            {
                foreach (var id in pending.Defenders!)
                    Add(MoveCommands.Defend(p, pending.ActivationId!, id), id == state.Player.IdentityId ? 6 : 1);
                break;
            }
            case PendingMoveKind.Window:
            {
                var w = pending.Window!;
                Add(MoveCommands.PassWindow(p, w.Id), 2);
                foreach (var o in pending.WindowOptions!)
                {
                    if (!o.FromHand && o.Cost == 0)
                        Add(MoveCommands.TriggerWindow(p, w.Id, o.CardId), 3);
                    else if (BuildSensiblePayment(o.CardId, o.Cost, o.Required) is { } pay)
                        Add(MoveCommands.TriggerWindow(p, w.Id, o.CardId, pay), 3);
                }
                break;
            }
            case PendingMoveKind.Payment:
            {
                var payState = pending.Payment!;
                Add(MoveCommands.CancelPayment(p));
                if (BuildSensiblePayment(payState.CardId, payState.Cost, payState.Required, payState.Variable && !payState.Ability) is { } pay)
                {
                    var cmd = MoveCommands.Pay(p, payState.CardId, pay);
                    if (engine.ValidatePaymentCommand(state, payState, cmd))
                        Add(cmd, 8);
                }
                break;
            }
            case PendingMoveKind.Discard:
            {
                foreach (var id in pending.DiscardableHandCards)
                    Add(MoveCommands.DiscardCard(p, id));
                if (pending.CanConfirmDiscard)
                    Add(MoveCommands.ConfirmDiscard(p), 3);
                break;
            }
            case PendingMoveKind.Actions:
            {
                foreach (var a in pending.Actions!)
                {
                    switch (a.Kind)
                    {
                        case CommandKind.Attack:
                        case CommandKind.Thwart:
                        case CommandKind.AllyAttack:
                        case CommandKind.AllyThwart:
                            foreach (var t in a.Targets ?? [])
                                Add(MoveCommands.Action(p, a, t), a.Kind is CommandKind.Attack or CommandKind.AllyAttack ? 4 : 2, t == state.Villain.CardId ? 3 : 1);
                            break;
                        case CommandKind.InitiatePlay:
                        {
                            var targets = engine.PlayTargets(state, a.SourceId!);
                            var played = engine.Definition(state, a.SourceId!);
                            var target = targets.Count > 0 && Next(2) == 0 ? targets[Next(targets.Count)] : null;
                            Add(MoveCommands.Action(p, a, target), 3, played.Type == "event" ? 3 : 1);
                            break;
                        }
                        case CommandKind.UseAbility:
                            Add(MoveCommands.Action(p, a), 2);
                            break;
                        case CommandKind.EndTurn:
                            Add(MoveCommands.Action(p, a), 2);
                            break;
                        case CommandKind.ChangeForm when a.Targets is { Count: > 0 }:
                            foreach (var t in a.Targets)
                                Add(MoveCommands.Action(p, a, t), 1);
                            break;
                        default:
                            Add(MoveCommands.Action(p, a));
                            break;
                    }
                }
                break;
            }
            default:
                throw new InvalidOperationException($"Cannot decide in terminal state ({pending.Kind})");
        }

        if (list.Count == 0)
            return engine.EnumerateLegalCommands(state)[0];

        var total = list.Sum(x => x.Weight);
        var roll = Next(total);
        foreach (var item in list)
        {
            if (roll < item.Weight) return item.Command;
            roll -= item.Weight;
        }
        return list[^1].Command;
    }
}
