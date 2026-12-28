using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class ShieldFoundationChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests,string root)
    {
        var kit=new Kit(e);
        tests.Add(("C21.1 Standalone Board uses only front faces and preserves required modules",()=>{
            var catalog=new Catalog(root);
            var board=catalog.Definitions["50181a"].SetCode;
            Kit.Check(catalog.OptionalEncounters[board]=="50181a","Board is a bonus module");
            var setup=catalog.WithChoices(GameSetup.Default,[board,..GameSetup.Default.Modules],[])!;
            Kit.Check(catalog.WithChoices(GameSetup.Default,[board],[])==null,"Board cannot replace a required set");
            var state=new Kit(new GameEngine(catalog)).Start(setup);
            var members=state.Zones[Zone.Environments].Where(id=>catalog.Definitions[state.Cards[id].DefinitionId].SetCode==board).ToList();
            Kit.Check(members.Count==3 && members.All(id=>state.Cards[id].Counters["secret"]==2),"Three members with two secrets each");
            var deck=state.Zones[Zone.EncounterDeck].Select(id=>state.Cards[id].DefinitionId).Where(code=>catalog.Definitions[code].SetCode==board);
            Kit.Check(deck.Order().SequenceEqual(new[]{"50184a","50184b","50184c"}),"Only three treacheries shuffled in");
            return Task.CompletedTask;
        }));
        tests.Add(("C21.1 Another player's defender takes overkill but boost you stays with the attacked ally",()=>{
            var setup=GameSetup.Default with {Seats=[new("she-hulk","she-hulk-aggression-core")]};
            var s=e.Create("shield",1,setup:setup);
            while(s.Phase==Phase.Mulligan)s=kit.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=kit.Settle(s);
            var villain=s.Villain.CardId;
            s.Cards[villain]=s.Cards[villain] with {DefinitionId="50086a"};
            Kit.Check(GameEngine.HitPoints(s,e.Definition(s,villain))==8,"Printed health does not scale");
            var ally=kit.Put(s,"01002",Zone.Allies);
            var defender=AsPlayer(s,1,()=>kit.Put(s,"01050",Zone.Allies));
            kit.Top(s,Zone.EncounterDeck,"01129");
            var hands=s.Players.Select((p,i)=>s.ZonesOf(i)[Zone.Hand].Count).ToArray();
            var hp=s.Players.Select(p=>p.Health).ToArray();
            s.Queue.Insert(0,new(EffectKind.Activate,villain,Amount:4,Detail:"attack-overkill",Cards:[ally]));
            s.Acknowledgment=new(NextId(s),"Test","Attack",[]);
            s=kit.Settle(kit.Ack(e.Restore(e.Checkpoint(s))),defender:defender);
            Kit.Check(s.ZonesOf(0)[Zone.Hand].Count==hands[0]-1 && s.ZonesOf(1)[Zone.Hand].Count==hands[1],"Boost discards from attacked player");
            Kit.Check(s.Cards[defender].Zone==Zone.PlayerDiscard && s.Cards[ally].Damage==0,"Defender takes damage");
            Kit.Check(s.Players[0].Health==hp[0] && s.Players[1].Health<hp[1],"Excess to defending controller");
            return Task.CompletedTask;
        }));
        tests.Add(("C21.1 Minion attack on ally skips after attacks you",()=>{
            var s=Stage("50086a");
            var ally=kit.Put(s,"01002",Zone.Allies);
            var minion=kit.Put(s,"01129",Zone.Minions);
            s.Cards[minion].AssignedTo=s.Player.Id;
            var hand=s.Zones[Zone.Hand].Count;
            s=Resolve(s,new(EffectKind.Activate,minion,Detail:"attack",Cards:[ally]));
            Kit.Check(s.Zones[Zone.Hand].Count==hand && (s.Cards[ally].Damage>0 || s.Cards[ally].Zone==Zone.PlayerDiscard),"No random discard");
            return Task.CompletedTask;
        }));
        GameState Stage(string code)
        {
            var s=kit.Start(hero:true);
            var id=s.Villain.CardId;
            s.Cards[id]=s.Cards[id] with {DefinitionId=code};
            s.Villain.MaxHealth=e.Definition(s,id).Health;
            s.Villain.Health=1;
            return s;
        }
        GameState Resolve(GameState s,Effect effect)
        {
            s.Queue.Insert(0,effect);
            s.Acknowledgment=new(NextId(s),"Test","Resolve",[]);
            return kit.Settle(kit.Ack(e.Restore(e.Checkpoint(s))));
        }
        tests.Add(("C21.1 Reassignment and Director resolve through restored choices",()=>{
            var s=kit.Start(hero:true);
            var hero=s.Player.IdentityId;
            s.Cards[hero]=s.Cards[hero] with {DefinitionId="50001a"};
            var director=kit.Put(s,"50011",Zone.Upgrades);
            var staff=kit.Put(s,"50008",Zone.Supports);
            var bunker=kit.Put(s,"23003",Zone.Supports);
            s=kit.Apply(s,new(CommandKind.UseAbility,s.Player.Id,director));
            s=kit.Choose(e.Restore(e.Checkpoint(s)),staff);
            Kit.Check(!s.Cards[director].Ready && s.Cards[staff].Counters["staff"]==1,"Director places staff");
            s=kit.Apply(s,new(CommandKind.UseAbility,s.Player.Id,hero));
            s=kit.Choose(s,staff);
            s=kit.Choose(e.Restore(e.Checkpoint(s)),bunker);
            Kit.Check(s.Cards[bunker].Counters["ammo"]==1 && s.Cards[staff].Zone==Zone.PlayerDiscard,"Last use moved as ammo");
            Kit.Check(!e.CanUseAbility(s,hero),"Reassignment limited");
            return Task.CompletedTask;
        }));
        tests.Add(("C21.1 Counter transfers adopt the destination type",()=>{
            var s=kit.Start();
            var staff=kit.Put(s,"50008",Zone.Supports);
            var ship=kit.Put(s,"50009",Zone.Supports);
            var generic=kit.Put(s,"01006",Zone.Supports);
            var source=s.Player.IdentityId;
            e.PlaceCounters(s,source,staff,3);
            s.Cards[staff].Counters["ready"]=1;
            e.PlaceCounters(s,source,ship,2,staff);
            e.PlaceCounters(s,source,generic,2,ship);
            Kit.Check(s.Cards[staff].Counters["staff"]==1 && s.Cards[staff].Counters["ready"]==1,"Only printed counters move");
            Kit.Check(!s.Cards[ship].Counters.ContainsKey("mission") && !s.Cards[ship].Counters.ContainsKey("staff"),"Empty source");
            Kit.Check(s.Cards[generic].Counters["all-purpose"]==2,"Untyped destination");
            return Task.CompletedTask;
        }));
        tests.Add(("C21.1 Module IDs and four-seat capacity",()=>{
            var catalog=e.Catalog;
            var rule=catalog.ModuleChoiceRules["thunderbolts"];
            var sc=rule.Apply(new(rule.Scenario,["standard"]));
            Kit.Check(sc.ExtraModulePerSeat && sc.ModuleCount==2 && rule.Required(4)==5,"Per-player choice count");
            Kit.Check(rule.ModuleChoicePool.Select(m=>catalog.ClientModuleIds[m]).SequenceEqual(
                new[]{"gravitational-pull","hard-sound","pale-little-spider","power-of-the-atom","supersonic","the-leaper","extreme-risk","growing-strong","techno","whiteout","taskmaster-cw"}),"Elite pool");
            var board=catalog.Definitions["50181a"].SetCode;
            Kit.Check(catalog.ClientModuleIds[board]=="shield-executive-board" && !rule.ModuleChoicePool.Contains(board),"Non-counting board");
            Kit.Check(catalog.SupportedScenarios[rule.Scenario].AllowedModules!.SequenceEqual(rule.ModuleChoicePool),"Live module choices");
            return Task.CompletedTask;
        }));
        foreach(var code in new[]{"50086a","50086b","50103a","50103b","50165a","50166a"})
        tests.Add(($"C21.1 {code} replaces lethal overkill",()=>{
            var s=Stage(code);
            var villain=s.Villain.CardId;
            var minion=kit.Put(s,"50093",Zone.Minions);
            s.Cards[minion].AssignedTo=s.Player.Id;
            var env=kit.Put(s,code.StartsWith("50103")?"50105a":"50181a",Zone.Environments);
            var key=code.StartsWith("50103")?"lock":"secret";
            s.Cards[env].Counters[key]=4;
            s.MainScheme.Threat=5;
            s=Resolve(s,new(EffectKind.Damage,s.Player.IdentityId,minion,5,Detail:"basic-attack-overkill"));
            Kit.Check(s.Villain.CardId==villain && s.Villain.Health==e.Definition(s,villain).Health && s.Phase!=Phase.GameOver,"Reset printed HP");
            Kit.Check(s.Cards[minion].Zone==Zone.EncounterDiscard && !s.Events.Any(x=>x.Kind=="VillainDefeated"),"Only minion defeated");
            Kit.Check(code.StartsWith("50086")?s.MainScheme.Threat==0:s.Cards[env].Counters[key]==(key=="lock"?2:1),"Interrupt benefit");
            return Task.CompletedTask;
        }));
        tests.Add(("C21.1 No Holding Cell wins without defeating or resetting the villain",()=>{
            var s=Stage("50103a");
            s=Resolve(s,new(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,1));
            Kit.Check(s.Phase==Phase.GameOver && s.Villain.Health==0 && !s.Events.Any(x=>x.Kind=="VillainDefeated"),"Printed win replacement");
            return Task.CompletedTask;
        }));
        tests.Add(("C21.1 Overkill waits for the full board choice before minion defeat",()=>{
            var s=Stage("50165a");
            var minion=kit.Put(s,"50094",Zone.Minions);
            s.Cards[minion].AssignedTo=s.Player.Id;
            var a=kit.Put(s,"50181a",Zone.Environments);
            var b=kit.Put(s,"50182a",Zone.Environments);
            s.Cards[a].Counters["secret"]=s.Cards[b].Counters["secret"]=2;
            s.Queue.Insert(0,new(EffectKind.Damage,s.Player.IdentityId,minion,5,Detail:"basic-attack-overkill"));
            s.Acknowledgment=new(NextId(s),"Test","Overkill",[]);
            s=kit.Ack(s);
            Kit.Check(s.Decision!=null && s.Cards[minion].Zone==Zone.Minions,"Defeat waits");
            s=kit.Choose(e.Restore(e.Checkpoint(s)),a);
            s=kit.Settle(kit.Choose(s,a));
            Kit.Check(s.Cards[minion].Zone==Zone.EncounterDiscard && s.Cards[b].Counters["secret"]==1,"Resume once after choosing");
            return Task.CompletedTask;
        }));
        tests.Add(("C21.1 Direct ally attack skips attacks-you triggers and spills over",()=>{
            var s=Stage("50086a");
            var ally=kit.Put(s,"01002",Zone.Allies);
            var hp=s.Player.Health;
            var hand=s.Zones[Zone.Hand].Count;
            s=Resolve(s,new(EffectKind.Activate,s.Villain.CardId,Amount:3,Detail:"attack-overkill",Cards:[ally],Optional:true));
            Kit.Check(s.Cards[ally].Zone==Zone.PlayerDiscard && s.Player.Health<hp,"Ally takes damage then controller takes excess");
            Kit.Check(s.Zones[Zone.Hand].Count==hand,"No Spider-Sense draw");
            return Task.CompletedTask;
        }));
        tests.Add(("C21.1 Printed Vulnerable wins over simultaneous lethal damage",()=>{
            var s=kit.Start();
            var id=kit.Put(s,"50093",Zone.Minions);
            s.Cards[id].AssignedTo=s.Player.Id;
            s.Cards[id].Damage=3;
            s.Cards[id].Status.Stunned=1;
            s.Acknowledgment=new(NextId(s),"Test","Check status",[]);
            s=kit.Ack(e.Restore(e.Checkpoint(s)));
            Kit.Check(s.Cards[id].Zone==Zone.EncounterDiscard && (s.Stats?.GetValueOrDefault("minionsDefeated")??0)==0,"Discard instead of defeat");
            return Task.CompletedTask;
        }));
        tests.Add(("C21.1 Restricted modular pools scale independently of bonus sets",()=>{
            var catalog=e.Catalog;
            foreach(var scenario in catalog.SupportedScenarios.Values.Where(x=>x.ExtraModulePerSeat))
            {
                var setup=kit.Setup(scenario:scenario.Scenario);
                var pool=catalog.ModulePool(scenario);
                var outside=catalog.ModularSets.First(m=>!pool.Contains(m));
                foreach(var bonus in catalog.OptionalEncounters.Keys)
                for(int seats=1;seats<=4;seats++)
                {
                    var required=pool.Take(seats+1).ToList();
                    GameSetup? Pick(List<string> modules)=>catalog.WithChoices(setup,modules,[],seats-1);
                    var chosen=Pick([bonus,..required]);
                    Kit.Check(chosen!=null&&chosen.Modules.SequenceEqual(required.Append(bonus)),"Bonus stays outside the pool");
                    Kit.Check(Pick([bonus,..required.Skip(1)])==null,"Bonus cannot fill a required slot");
                    Kit.Check(Pick([outside,..required.Skip(1)])==null,"Reject an unrelated modular set");
                    Kit.Check(Pick([..required,required[0]])==null,"Reject duplicate modules");
                }
            }
            return Task.CompletedTask;
        }));
        foreach(var keyword in new[]{"","Steady.","Stalwart."})
        foreach(var stun in new[]{true,false})
        tests.Add(($"C21.1 Vulnerable {keyword} {(stun?"stun":"confuse")}",()=>{
            const string code="01101";
            var s=kit.Start();
            var id=kit.Put(s,code,Zone.Minions);
            s.Cards[id].AssignedTo=s.Player.Id;
            foreach(var rule in KeywordParser.Parse("Vulnerable. "+keyword).Keywords)
                s.Cards[id].Counters[rule.Kind.ToString().ToLowerInvariant()]=1;
            for(int i=1;i<=2;i++)
            {
                if(stun)s.Cards[id].Status.Stunned=1;
                else s.Cards[id].Status.Confused=1;
                s.Acknowledgment=new(NextId(s),"Test","Check status",[]);
                s=kit.Ack(e.Restore(e.Checkpoint(s)));
                var discarded=keyword==""||keyword=="Steady."&&i==2;
                Kit.Check(s.Cards[id].Zone==(discarded?Zone.EncounterDiscard:Zone.Minions),"Vulnerable threshold");
                if(discarded)break;
            }
            Kit.Check((s.Stats?.GetValueOrDefault("minionsDefeated")??0)==0,"Discard is not defeat");
            return Task.CompletedTask;
        }));
    }
}
