using MarvelChampions.Local.Engine;
using MarvelChampions.Local.Compatibility;
using static MarvelChampions.Local.Engine.Operations;

// Export real command boundaries, including the undo frame, for the two board runtimes.
static class CycleEightFixtures
{
    internal static async Task Write(GameEngine engine,string directory)
    {
        using var store=new LocalSaveStore(directory);
        GameState Stage(int n,string hero,string[] hand,string[]? upgrades=null,string form="hero") =>
            engine.CreateSandbox($"c2000000-0000-4000-8000-{n:D12}",new("cycle-eight",hero,"",
                new(hero,"rhino"),Hand:[..hand],Form:form,Upgrades:upgrades?.ToList()));
        string Card(GameState s,string code,Zone zone)=>s.Zones[zone].First(c=>s.Cards[c].DefinitionId==code);
        async Task<GameState> Run(GameState start,params Command[] commands)
        {
            var session=new SessionCoordinator(engine,start,
                save=>store.WriteAsync(new SavedGame(start.GameId,"local",save)));
            foreach(var command in commands)
            {
                var before=await session.ReadAsync(engine.Checkpoint);
                var result=await session.ExecuteAsync(command);
                if(!result.Accepted) throw new Exception(start.GameId+" "+result.Error);
                var replay=engine.Apply(engine.Restore(before),command);
                if(!replay.Accepted || engine.Checkpoint(replay.State)!=engine.Checkpoint(result.State))
                    throw new Exception("Cycle 8 replay diverged at "+command.Kind);
            }
            return await session.ReadAsync(s=>s);
        }
        var s=Stage(1,"iceman",[]);
        s=await Run(s,new Command(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));
        s=await Run(s,new Command(CommandKind.Interrupt,s.Player.Id,s.Player.IdentityId,DecisionId:s.Window!.Id));
        if(!s.Zones[Zone.Upgrades].Any(c=>s.Cards[c].AttachedTo==s.Villain.CardId)) throw new Exception("Frostbite");
        s=Stage(2,"jubilee",["47007a","47010a"],["47005"]);
        var fire=Card(s,"47007a",Zone.Hand);
        s=await Run(s,new(CommandKind.InitiatePlay,s.Player.Id,fire,s.Villain.CardId),
            new(CommandKind.PlayCard,s.Player.Id,fire,s.Villain.CardId,CardIds:[Card(s,"47010a",Zone.Hand)]));
        if(s.Window?.PaidTypes?.Count!=2) throw new Exception("Payment types");
        s=Stage(3,"jubilee",[],form:"alter-ego");
        s=await Run(s,new Command(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
        _=Card(s,"47003",Zone.SideSchemes);
        s=Stage(4,"nightcrawler",["48011","48006"]);
        var bamf=Card(s,"48006",Zone.Hand);
        s=await Run(s,new(CommandKind.InitiatePlay,s.Player.Id,bamf,s.Villain.CardId),
            new(CommandKind.PlayCard,s.Player.Id,bamf,s.Villain.CardId,CardIds:[]));
        if(s.Cards[bamf].AttachedTo!=s.Villain.CardId) throw new Exception("Bamf! attachment");
        s=engine.ActivateEnemy(s,s.Villain.CardId,true);
        s=await Run(s,new Command(CommandKind.Interrupt,s.Player.Id,bamf,DecisionId:s.Window!.Id));
        if(s.Activation?.DefenseSource!=bamf) throw new Exception("Defender");
        s=Stage(5,"nightcrawler",["48021","48023","48024"]);
        var gambit=Card(s,"48021",Zone.Hand);
        s=await Run(s,new(CommandKind.InitiatePlay,s.Player.Id,gambit),
            new(CommandKind.PlayCard,s.Player.Id,gambit,CardIds:[Card(s,"48023",Zone.Hand),Card(s,"48024",Zone.Hand)]));
        for(int i=0;i<2 && s.Decision is {} choice;i++)
            s=await Run(s,new Command(CommandKind.Choose,s.Player.Id,DecisionId:choice.Id,ChoiceId:choice.Options.First(o=>o.Value!="pass").Id));
        if(!s.Zones[Zone.Captured].Any(c=>s.Cards[c].AttachedTo==gambit)) throw new Exception("Gambit tuck");
        s=Stage(6,"magneto",[],["49004"]);
        var top=Card(s,"49011",Zone.PlayerDeck);
        s.Zones[Zone.PlayerDeck].Remove(top); s.Zones[Zone.PlayerDeck].Insert(0,top);
        s=await Run(s,new Command(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
        if(!s.Zones[Zone.Hand].Contains(top)) throw new Exception("Magnetic Pull");
        s=Stage(7,"magneto",[]);
        var recruits=Card(s,"49020",Zone.PlayerDeck);
        Move(s,recruits,Zone.SideSchemes);
        s.Cards[recruits].Counters["threat"]=1;
        s=await Run(s,new Command(CommandKind.Thwart,s.Player.Id,TargetId:recruits));
        if(s.Decision?.Options.Count!=4) throw new Exception("New Recruits");
        s=Stage(8,"magneto",["49022"]);
        var past=Card(s,"49022",Zone.Hand);
        s=await Run(s,new Command(CommandKind.PlayCard,s.Player.Id,past,CardIds:[]));
        _=Card(s,"49028",Zone.Minions);
        if(s.Cards[past].Zone!=Zone.Removed) throw new Exception("Face the Past");
    }
}
