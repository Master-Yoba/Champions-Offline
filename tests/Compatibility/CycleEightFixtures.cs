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
        var shape = Stage(18, "hulkling", ["56033", "01088"], ["56032"]);
        shape.Cards[shape.Player.IdentityId].Ready = false;
        var replacement = Card(shape, "56033", Zone.Hand);
        await Run(shape, new Command(CommandKind.InitiatePlay, shape.Player.Id, replacement),
            new Command(CommandKind.PlayCard, shape.Player.Id, replacement, CardIds: [Card(shape, "01088", Zone.Hand)]));

        var claws = Stage(19, "tigra", [], ["56005"]);
        claws = await Run(claws, new Command(CommandKind.Attack, claws.Player.Id, TargetId: claws.Villain.CardId));
        await Run(claws, new Command(CommandKind.Interrupt, claws.Player.Id, Card(claws, "56005", Zone.Upgrades),
            DecisionId: claws.Window!.Id));

        var hunt = Stage(20, "tigra", ["56007"]);
        var hunted = Card(hunt, "56007", Zone.Hand);
        await Run(hunt, new Command(CommandKind.InitiatePlay, hunt.Player.Id, hunted),
            new Command(CommandKind.PlayCard, hunt.Player.Id, hunted, CardIds: []));

        var tigra = engine.CreateSandbox("c2000000-0000-4000-8000-000000000021", new("tigra-ally", "Tigra", "",
            new("spider-man", "rhino", ["bomb_scare"]), Hand: [], Form: "hero", Allies: ["01051"], Minions: ["01101"]));
        var ally = Card(tigra, "01051", Zone.Allies);
        var mercenary = Card(tigra, "01101", Zone.Minions);
        tigra.Cards[ally].Damage = engine.Definition(tigra, ally).Health - 1;
        tigra.Cards[mercenary].Damage = 1;
        await Run(tigra, new Command(CommandKind.AllyAttack, tigra.Player.Id, ally, mercenary));

        var leader = engine.Catalog.Scenarios["captain-marvel-villain"];
        var channel = engine.Create("c2000000-0000-4000-8000-000000000022", 24,
            setup: GameSetup.Default with { Scenario = leader.Id, Modules = leader.DefaultModules,
                MainSchemeStage1 = "Public Outrage", MainSchemeStage2 = "No Going Back" });
        channel = await Run(channel, new Command(CommandKind.Mulligan, channel.Player.Id, CardIds: []),
            new Command(CommandKind.ChangeForm, channel.Player.Id));
        channel.Cards[Card(channel, "56098", Zone.Attachments)].Counters["energy"] = 3;
        channel = await Run(channel, new Command(CommandKind.Attack, channel.Player.Id, TargetId: channel.Villain.CardId));
        if (channel.Activation is not { Attack: true, Overkill: true } || channel.Activation.TargetId != channel.Player.IdentityId)
            throw new Exception("Expected directed overkill attack");

        // MC55 uses the same desktop-save import and undo probes as the hero packs.
        foreach(var (number,scenario) in new[]{(16,"enchantress"),(17,"god-of-lies")})
        {
            var game=engine.Create($"c2000000-0000-4000-8000-{number:D12}",55,
                setup:GameSetup.Default with {Scenario=scenario,Modules=["trickster_magic"]});
            game=await Run(game,new Command(CommandKind.Mulligan,game.Player.Id,CardIds:[]));
            if(number==16)
            {
                var gaze=game.Zones[Zone.Attachments].Single();
                game.Cards[gaze].Counters["charm"]=4;
                var temptation=Card(game,"55014",Zone.EncounterDeck);
                Move(game,temptation,Zone.Attachments);
                game.Cards[temptation].AttachedTo=game.Player.IdentityId;
                await Run(game,new Command(CommandKind.UseAbility,game.Player.Id,temptation));
            }
            else
            {
                game=await Run(game,new Command(CommandKind.ChangeForm,game.Player.Id));
                game.Villain.Health=1;
                game.Cards[game.Villain.CardId].Counters["shatter"]=1;
                await Run(game,new Command(CommandKind.Attack,game.Player.Id,TargetId:game.Villain.CardId));
            }
        }
        async Task Shuri(int n,bool capture)
        {
            var game=engine.CreateSandbox($"c2000000-0000-4000-8000-{n:D12}",new("shuri","Shuri","",
                new("black-panther-shuri","rhino",["bomb_scare"]),Hand:[],Supports:capture?["51018"]:[],
                Upgrades:["51011"],Minions:capture?["01110"]:[],MainSchemeThreat:2));
            var target=capture?game.Zones[Zone.Minions].Single():game.Villain.CardId;
            if (capture) game.Cards[target].Damage=engine.HitPoints(game,target)-1;
            game=await Run(game,new Command(CommandKind.Attack,game.Player.Id,TargetId:target));
            for (var step=0;step<12;step++)
            {
                if (capture && game.Zones[Zone.Captured].Contains(target)) return;
                if (!capture && game.Decision?.Options.Any(o=>o.Value=="discard")==true) return;
                if (game.Acknowledgment is {} ack)
                    game=await Run(game,new Command(CommandKind.Acknowledge,game.Player.Id,DecisionId:ack.Id));
                else if (game.Decision is {} decision)
                {
                    var option=decision.Options.FirstOrDefault(o=>o.Value=="tuck") ??
                        decision.Options.FirstOrDefault(o=>o.Value==(capture?"pass":"special")) ?? decision.Options.First();
                    game=await Run(game,new Command(CommandKind.Choose,game.Player.Id,DecisionId:decision.Id,ChoiceId:option.Id));
                }
                else if (game.Window is {} window)
                    game=await Run(game,new Command(CommandKind.Interrupt,game.Player.Id,DecisionId:window.Id));
                else break;
            }
            throw new Exception("Missing Shuri fixture boundary "+n);
        }
        await Shuri(9,true);
        await Shuri(10,false);
        var silk=engine.CreateSandbox("c2000000-0000-4000-8000-000000000011",new("silk","Silk","",
            new("silk","rhino",["bomb_scare"]),Hand:[],Upgrades:["52008"]));
        var memory=Card(silk,"52008",Zone.Upgrades);
        var held=Card(silk,"01110",Zone.EncounterDeck);
        Move(silk,held,Zone.Captured);
        silk.Cards[held].AttachedTo=silk.Player.IdentityId;
        silk=engine.RevealEncounter(silk,Card(silk,"01111",Zone.EncounterDeck));
        while(silk.Acknowledgment is {} reveal)
            silk=await Run(silk,new Command(CommandKind.Acknowledge,silk.Player.Id,DecisionId:reveal.Id));
        silk=await Run(silk,new Command(CommandKind.Interrupt,silk.Player.Id,memory,DecisionId:silk.Window!.Id));
        if(silk.Decision is {} swap)
            silk=await Run(silk,new Command(CommandKind.Choose,silk.Player.Id,DecisionId:swap.Id,ChoiceId:swap.Options.Single().Id));
        if(!silk.Zones[Zone.Captured].Any(c=>silk.Cards[c].DefinitionId=="01111"))throw new Exception("Swap");
        var falcon=engine.CreateSandbox("c2000000-0000-4000-8000-000000000012",new("falcon","Falcon","",
            new("falcon","rhino",Seats:["she-hulk"]),Hand:["53011","53025"],Upgrades:["53009"]));
        falcon=await Run(falcon,new Command(CommandKind.InitiatePlay,falcon.Player.Id,Card(falcon,"53011",Zone.Hand)));
        if(falcon.Payment?.Cost!=2 || GameEngine.VisibleEncounterTop(falcon)==null)throw new Exception("Falcon payment");
        var recon=Stage(13,"falcon",[],["53009"]);
        recon=await Run(recon,new Command(CommandKind.UseAbility,recon.Player.Id,Card(recon,"53009",Zone.Upgrades)));
        if(recon.Zones[Zone.DealtEncounter].Count!=1)throw new Exception("Aerial Recon");
        var winter=Stage(14,"winter-soldier",["54005","54024"],["54002"]);
        var punch=Card(winter,"54005",Zone.Hand);
        var arm=Card(winter,"54002",Zone.Upgrades);
        var health=winter.Villain.Health;
        winter=await Run(winter,new(CommandKind.InitiatePlay,winter.Player.Id,punch,winter.Villain.CardId),
            new(CommandKind.PlayCard,winter.Player.Id,punch,winter.Villain.CardId,CardIds:[Card(winter,"54024",Zone.Hand),arm]));
        if(winter.Cards[arm].Ready||winter.Villain.Health!=health-8)throw new Exception("Cybernetic Arm");
        var weapons=Stage(15,"winter-soldier",["54014","54024"],["54011","54018"]);
        var firepower=Card(weapons,"54014",Zone.Hand);
        weapons=await Run(weapons,new(CommandKind.InitiatePlay,weapons.Player.Id,firepower),
            new(CommandKind.PlayCard,weapons.Player.Id,firepower,CardIds:[Card(weapons,"54024",Zone.Hand)]));
        var rifle=Card(weapons,"54011",Zone.Upgrades);
        weapons=await Run(weapons,new Command(CommandKind.Choose,weapons.Player.Id,DecisionId:weapons.Decision!.Id,
            ChoiceId:weapons.Decision.Options.Single(o=>o.Value==rifle).Id));
        if(weapons.Cards[rifle].Ready||weapons.Decision==null)throw new Exception("Firepower");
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
