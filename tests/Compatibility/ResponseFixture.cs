using MarvelChampions.Local.Engine;
using MarvelChampions.Local.Compatibility;
using static MarvelChampions.Local.Engine.Operations;

static class ResponseFixture
{
    internal static async Task Write(GameEngine engine, string directory)
    {
        using var store = new LocalSaveStore(directory);
        var setup = engine.Catalog.FirstSetup((i,_) => i=="hawkeye","rhino")!;
        var s = engine.Create("c8000000-0000-4000-8000-000000000001",5,
            setup:setup with { Seats=[new("spider-man","spider-man-justice-core")] });
        foreach (var kind in new[]{CommandKind.Mulligan,CommandKind.Mulligan,CommandKind.ChangeForm,CommandKind.EndTurn,CommandKind.ChangeForm})
        {
            var step = engine.Apply(s,new(kind,s.Player.Id));
            if (!step.Accepted) throw new Exception(step.Error);
            s = step.State;
        }
        foreach (var seat in new[]{0,1}) AsPlayer(s,seat,() =>
        {
            foreach (var card in s.Zones[Zone.Hand].ToList()) Move(s,card,Zone.PlayerDeck);
            var id = NextId(s);
            s.Cards[id] = new(id,"04047",s.Player.Id,Zone.Upgrades);
            s.Zones[Zone.Upgrades].Add(id);
        });
        var scheme = NextId(s);
        s.Cards[scheme] = new(scheme,"01107","encounter",Zone.SideSchemes);
        s.Zones[Zone.SideSchemes].Add(scheme);
        s.Cards[scheme].Counters["threat"] = 1;
        var session = new SessionCoordinator(engine,s,save => store.WriteAsync(new(s.GameId,"local",save)));
        var result = await session.ExecuteAsync(new(CommandKind.Thwart,s.Player.Id,TargetId:scheme));
        if (!result.Accepted || result.State.Decision?.OwnerId != s.Players[0].Id) throw new Exception("Missing first offer");
        var wire = new EngineProjection(engine).Snapshot(result.State);
        if (wire.GetProperty("activePlayerId").GetString() != "local_1" ||
            wire.GetProperty("pendingDecision").GetProperty("cardChoiceOptions").GetArrayLength()!=2)
            throw new Exception("Expected a single response and pass");
    }
}
