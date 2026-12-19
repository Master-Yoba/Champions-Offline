using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    // Only the printed counter is transferable. CardInstance.Counters also holds
    // keyword grants, limits and other engine state.
    public string CounterType(GameState s, string id) =>
        Script(s,id).CounterType ?? Definition(s,id).Rules.Get(Keyword.Uses)?.Detail
        ?? (s.Players.Any(p => p.IdentityId == id) ? OfCharacter(s,id,()=>Identity(s).Counter) : null)
        ?? "all-purpose";

    public void PlaceCounters(GameState s, string source, string destination, int amount, string? from = null)
    {
        Require(amount > 0 && from != destination, "Invalid counter transfer");
        var type = CounterType(s,destination);
        var counters = s.Cards[destination].Counters;
        var discardEmpty = false;
        var total = checked(counters.GetValueOrDefault(type) + amount);
        if (from != null)
        {
            var previous = CounterType(s,from);
            var held = s.Cards[from].Counters;
            var remaining = held.GetValueOrDefault(previous) - amount;
            Require(remaining >= 0, "Insufficient counters");
            if (remaining == 0)
            {
                held.Remove(previous);
                discardEmpty = Definition(s,from).Rules.Has(Keyword.Uses);
            }
            else held[previous] = remaining;
        }
        counters[type] = total;
        Emit(s,"Counter",$"{TargetName(s,destination)} gained {amount} {type} counter(s).",source,destination,amount);
        if (discardEmpty) Discard(s,from!);
    }
}
