using System.Text.Json.Nodes;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

public sealed partial class EngineProjection
{
    // One batch per committed command. The client remembers the highest sequence seen and
    // starts a fresh game/rejoin at the current batch's end. No timers or commands on the host.
    private JsonArray Playback(GameState s, JsonObject board)
    {
        var beats = new JsonArray();
        if (s.PreviousCheckpoint is not {} checkpoint)
            return beats;
        var before = engine.Restore(checkpoint);

        // Reserve a range per revision, including after an undo rewinds the domain event log.
        void Add(string caption, JsonObject? reveal = null, JsonArray? changes = null)
        {
            beats.Add(new JsonObject {
                ["seq"] = (s.Revision << 16) + beats.Count + 1, ["villainPhase"] = true,
                ["caption"] = caption, ["changes"] = changes ?? new JsonArray(), ["reveal"] = reveal
            });
        }

        // A deal shows the attacking enemy and a count only. Never read a facedown boost's name or art.
        if (s.Activation is { AwaitingDefender: true, BoostIds.Count: > 0 } a &&
            (before.Activation?.Id != a.Id || before.Activation.AwaitingDefender == false))
        {
            Add("", Obj(new { kind="boost-deal", total=a.BoostIds.Count, cardId=a.EnemyId,
                name=engine.DisplayName(s,a.EnemyId), imageUrl=Art(s,a.EnemyId) }));
        }
        // Only use reveal lists already visible in this snapshot. Each public boost can be
        // present in two places, and encounter completion repeats the previous cards.
        var decision = board["pendingDecision"];
        var boosts = board["revealedBoostCards"]!.AsArray();
        if (boosts.Count == 0 && decision?["villainPhaseBoostCards"] is JsonArray schemeBoosts)
            boosts = schemeBoosts;
        for (int i=0; i<boosts.Count; i++)
        {
            var card = boosts[i]!;
            Add("", new JsonObject {
                ["kind"]="boost", ["index"]=i, ["total"]=boosts.Count,
                ["cardId"]=card["uniqueId"]!.DeepClone(), ["name"]=card["name"]!.DeepClone(),
                ["type"]=card["type"]!.DeepClone(), ["imageUrl"]=card["imageUrl"]!.DeepClone(),
                ["boostIcons"]=card["boostIcons"]!.DeepClone(), ["abilityText"]=card["boostAbilityText"]?.DeepClone()
            });
        }
        if (decision?["revealedEncounterCards"] is JsonArray cards)
        {
            foreach (var card in cards.OfType<JsonObject>())
            {
                var id = card["uniqueId"]!.GetValue<string>();
                if (!s.EncounterReveals.Contains(id) || before.EncounterReveals.Contains(id)) continue;
                Add("", new JsonObject {
                    ["kind"]="encounter", ["cardId"]=id, ["name"]=card["name"]!.DeepClone(),
                    ["type"]=card["cardType"]!.DeepClone(), ["imageUrl"]=card["imageUrl"]!.DeepClone()
                });
            }
        }

        // Compare the values actually printed on both boards. The client animates a clone of
        // the earlier board, so replacements, removed cards and infinite HP must snap to final state.
        var old = Counters(Board(before,0));
        var current = Counters(board);
        var order = s.Events.Skip(before.Events.Count).Select(e=>e.TargetId).OfType<string>();
        foreach (var id in order.Concat(current.Keys).Distinct())
        {
            if (!old.TryGetValue(id,out var prior) || !current.TryGetValue(id,out var now) ||
                prior.Kind != now.Kind || prior.Value == now.Value) continue;
            var delta = now.Value - prior.Value;
            var label = now.Kind=="threat" ? "threat" : "HP";
            Add($"{now.Name} {delta:+0;-0} {label}", changes: new JsonArray(Obj(new { cardId=id, kind=now.Kind, delta })));
        }
        return beats;
    }

    private static Dictionary<string,(string Kind,int Value,string Name)> Counters(JsonObject board)
    {
        var values = new Dictionary<string,(string,int,string)>();
        void Read(JsonNode? card, string kind="health", bool identity=false)
        {
            if (card?[kind] is not JsonValue counter || !counter.TryGetValue<int>(out var value) ||
                value == GameEngine.InfiniteHitPoints) return;
            var id = card[identity?"identityUniqueId":"uniqueId"]!.GetValue<string>();
            values[id] = (kind,Math.Max(0,value),card[identity?"heroName":"name"]!.GetValue<string>());
        }
        void Area(JsonNode area)
        {
            Read(area["villain"]);
            foreach (var name in new[]{"mainSchemes","sideSchemes"})
                foreach (var scheme in area[name]!.AsArray()) Read(scheme,"threat");
        }
        Area(board);
        foreach (var area in board["gameAreas"]!.AsArray()) Area(area!);
        foreach (var name in new[]{"additionalVillains","minions"})
            foreach (var enemy in board[name]!.AsArray()) Read(enemy);
        foreach (var seat in board["players"]!.AsObject())
        {
            Read(seat.Value,identity:true);
            foreach (var ally in seat.Value!["allies"]!.AsArray()) Read(ally);
        }
        return values;
    }
}
