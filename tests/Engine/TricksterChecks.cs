using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class TricksterChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C23 "+name,()=>{run();return Task.CompletedTask;}));
        GameState Resolve(GameState s,params Effect[] effects)
        {
            s.Queue.InsertRange(0,effects);
            s.Acknowledgment=new(NextId(s),"Test","Resolve",[]);
            return k.Settle(k.Ack(e.Restore(e.Checkpoint(s))));
        }
        foreach(var scenario in new[]{"enchantress","god-of-lies"})
        foreach(var count in new[]{2,4})
        Test("multiplayer fuzz "+scenario+" "+count,()=>{
            SeatSetup[] partners=[new("she-hulk","she-hulk-aggression-core"),new("iceman","iceman-aggression"),new("jubilee","jubilee-justice")];
            var setup=GameSetup.Default with {Scenario=scenario,Modules=["trickster_magic"],Seats=[..partners.Take(count-1)]};
            var fuzz=new Fuzzer(e);
            var coverage=new Fuzzer.Coverage();
            var seeds=uint.Parse(Environment.GetEnvironmentVariable("MC_C23_SEEDS")??"1");
            var failures=new List<string>();
            for(uint seed=1;seed<=seeds;seed++)
            {
                var result=fuzz.Play(setup,seed,coverage);
                if(!result.Passed)failures.Add($"seed {seed} {result.Failure}");
            }
            Kit.Check(failures.Count==0,string.Join(Environment.NewLine,failures));
        });
        foreach(var count in new[]{2,3,4})
        Test("magic Standard III seats "+count,()=>{
            SeatSetup[] seats=[new("she-hulk","she-hulk-aggression-core"),new("iceman","iceman-aggression"),new("jubilee","jubilee-justice")];
            var s=e.Create("linked",55,setup:GameSetup.Default with {Modules=["trickster_magic"],AlternativeSets=["standard_iii"],Seats=[..seats.Take(count-1)]});
            Kit.Check(s.Zones[Zone.SetAside].Count(c=>e.Definition(s,c).Rules.Has(Keyword.Linked))==4,"one shared linked pool");
            Kit.Check(s.Zones[Zone.EncounterDeck].Count(c=>e.Definition(s,c).SetCode=="trickster_magic")==7,"seven encounter cards");
        });
        foreach(var scenario in new[]{"rhino","klaw","crossbones"})
        foreach(var difficulty in new[]{"standard","expert"})
        Test("magic "+scenario+" "+difficulty,()=>{
            var setup=k.Setup("spider-man",scenario);
            var s=k.Start(setup with {Difficulty=difficulty,Modules=["trickster_magic",..setup.Modules.Skip(1)]},55);
            for(int i=0;i<4;i++)
            {
                var minion=k.Find(s,(55056+i).ToString());
                var ally=k.Find(s,(55063+i).ToString());
                Kit.Check(s.Cards[ally].Zone==Zone.SetAside,"linked ally in deck");
                Move(s,minion,Zone.Minions);
                s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,minion,10));
                Kit.Check(s.Cards[minion].Zone==Zone.VictoryDisplay && s.Cards[ally].Zone==Zone.Allies,"defeat "+i);
            }
            var scheme=k.Find(s,"55061");
            s=Resolve(s,new Effect(EffectKind.RevealCard,scheme));
            Kit.Check(s.Cards[scheme].Counters["threat"]==(difficulty=="expert"?3:2),"hinder");
            Kit.Check(!e.SchemeTargets(s,k.Find(s,"55064")).Contains(scheme),"ally thwart");
            var tango=k.Find(s,"55060");
            s.Villain.Status.Stunned=1;
            s=Resolve(s,new Effect(EffectKind.RevealCard,tango));
            Kit.Check(s.Villain.Status.Stunned==0 && e.HasKeyword(s,s.Villain.CardId,Keyword.Stalwart),"stalwart");
        });
        foreach(var difficulty in new[]{"standard","expert"})
        Test("Enchantress "+difficulty,()=>{
            var s=k.Start(GameSetup.Default with {Scenario="enchantress",Difficulty=difficulty,Modules=["trickster_magic"]},55);
            var gaze=s.Zones[Zone.Attachments].Single();
            Kit.Check(e.HasTrait(s,s.Player.IdentityId,"Defiant"),"defiant");
            s.Cards[gaze].Counters["charm"]=4;
            var temptation=k.Find(s,"55014");
            s=Resolve(s,new Effect(EffectKind.RevealCard,temptation));
            k.Reject(s,new(CommandKind.EndTurn,s.Player.Id));
            s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.UseAbility,s.Player.Id,temptation)));
            Kit.Check(s.Cards[gaze].DefinitionId.EndsWith('b') && !s.Cards[gaze].Counters.ContainsKey("charm") && e.HasTrait(s,s.Player.IdentityId,"Enthralled"),"trance");
            s.Villain.Status.Tough=0;
            s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,s.Villain.Health));
            Kit.Check(s.Cards[k.Find(s,"55006")].Counters["threat"]==(difficulty=="expert"?6:5),"despair");
        });
        foreach(var difficulty in new[]{"standard","expert"})
        foreach(var n in new[]{1,2,3,4})
        Test("God of Lies "+difficulty+" seats "+n,()=>{
            SeatSetup[] seats=[new("she-hulk","she-hulk-aggression-core"),new("iceman","iceman-aggression"),new("jubilee","jubilee-justice")];
            var setup=GameSetup.Default with {Scenario="god-of-lies",Difficulty=difficulty,Modules=["trickster_magic"],Seats=[..seats.Take(n-1)]};
            var s=e.Create("shatter",55,setup:setup);
            while(s.Phase==Phase.Mulligan)s=k.Settle(k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
            var id=s.Villain.CardId;
            Kit.Check(s.Villain.Health==n*(difficulty=="expert"?17:15),"avatar HP");
            var first=s.Cards[id].DefinitionId;
            var attachment=k.Put(s,"55036",Zone.Attachments);
            s.Cards[attachment].AttachedTo=id;
            s.Cards[id].Counters["shatter"]=2;
            s.Villain.Status.Tough=1;
            s.Villain.Health-=3;
            var story=k.Find(s,"55051");
            var checkpoint=e.Checkpoint(s);
            GameState Swap()=>Resolve(e.Restore(checkpoint),new Effect(EffectKind.RevealCard,story));
            s=Swap();
            Kit.Check(e.Checkpoint(s)==e.Checkpoint(Swap()),"swap replay");
            Kit.Check(s.Cards[id].DefinitionId!=first && s.Cards[attachment].AttachedTo==id && s.Villain.Status.Tough==1 &&
                s.Cards[id].Counters["shatter"]==2 && s.Villain.Health==s.Villain.MaxHealth-3,"swap carried state");
            s.Villain.Status.Tough=0;
            var previous=s.Cards[id].DefinitionId;
            s.FirstPlayer=n-1;
            var recipients=GameEngine.PlayerOrder(s).Select(p=>p.Id).ToArray();
            var top=s.Zones[Zone.EncounterDeck].Take(n).ToArray();
            var dealtBefore=s.Zones[Zone.DealtEncounter].Count;
            s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,id,s.Villain.Health));
            Kit.Check(s.Cards[id].DefinitionId!=previous && s.Villain.Health==15*n &&
                s.Villain.MaxHealth==(difficulty=="expert"?17:15)*n && s.Cards[attachment].AttachedTo==id &&
                !s.Cards[id].Counters.ContainsKey("shatter") && s.Cards[s.MainScheme.CardId].Counters["Loki HP"]==15*n-2,"figment swap");
            Kit.Check(s.Zones[Zone.DealtEncounter].Count==dealtBefore+n,"shatter step 3 deals each player 1 facedown encounter card");
            Kit.Check(top.All(c=>s.Cards[c].Zone==Zone.DealtEncounter) &&
                top.Select(c=>s.Cards[c].AssignedTo).SequenceEqual(recipients),"one card in rotated first-player order");
            var award=previous switch {"55029a"=>"55055","55030a"=>"55054","55031a"=>"55052",_=>"55053"};
            Kit.Check(s.Cards[k.Find(s,award)].Counters["synergy"]==n,"synergy uses the outgoing figment");
        });
        foreach(var count in new[]{2,4})
        Test("Enchantress concurrent Gazes and undo "+count,()=>{
            SeatSetup[] seats=[new("she-hulk","she-hulk-aggression-core"),new("iceman","iceman-aggression"),new("jubilee","jubilee-justice")];
            var setup=GameSetup.Default with {Scenario="enchantress",Modules=["trickster_magic"],Seats=[..seats.Take(count-1)]};
            var s=e.Create("gazes",55,setup:setup);
            while(s.Phase==Phase.Mulligan)s=k.Settle(k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
            var gazes=s.Zones[Zone.Attachments].ToList();
            Kit.Check(gazes.Count==count && gazes.Select(c=>s.Cards[c].DefinitionId).Distinct().Count()==count,"draw without replacement");
            foreach(var c in gazes)s.Cards[c].Counters["charm"]=4;
            var temptation=k.Find(s,"55014");
            s=Resolve(s,new Effect(EffectKind.RevealCard,temptation));
            var gaze=gazes.Single(c=>s.Cards[c].AttachedTo==s.Player.IdentityId);
            var session=new SessionCoordinator(e,s);
            var command=new Command(CommandKind.UseAbility,s.Player.Id,temptation);
            var flip=session.ExecuteAsync(command).Result;
            Kit.Check(flip.Accepted && flip.State.Cards[gaze].DefinitionId.EndsWith('b') && gazes.Where(c=>c!=gaze).All(c=>flip.State.Cards[c].Counters["charm"]==4),"only acting player flips");
            var undone=session.UndoAsync(flip.State.Player.Id).Result;
            Kit.Check(undone.Accepted && undone.State.Cards[gaze].Counters["charm"]==4 && undone.State.Cards[temptation].Ready,"restore before flip");
            var replay=session.ExecuteAsync(command).Result;
            Kit.Check(replay.State.Cards[gaze].DefinitionId==flip.State.Cards[gaze].DefinitionId,"same concealed reverse after undo");
        });
        foreach(var mode in new[]{"standard","expert"})
        Test("God of Lies focus and victory "+mode,()=>{
            var s=k.Start(GameSetup.Default with {Scenario="god-of-lies",Difficulty=mode,Modules=["trickster_magic"]},55);
            var id=s.Villain.CardId;
            for(var i=1;i<=4;i++)
            {
                s.Villain.Status.Tough=0;
                var dealtBefore=s.Zones[Zone.DealtEncounter].Count;
                s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,id,s.Villain.Health));
                Kit.Check(s.Cards[s.MainScheme.CardId].Counters["Loki HP"]==20-5*i,"separate dial");
                Kit.Check(s.Zones[Zone.DealtEncounter].Count==dealtBefore+(i<4?1:0),"step 3 encounter deal skipped on victory");
                if(i==3)
                    Kit.Check(s.Villain.Health==15 && s.Villain.MaxHealth==(mode=="expert"?18:17) &&
                        s.Cards[k.Find(s,mode=="expert"?"55034b":"55034a")].AttachedTo==id,"printed dial with Focus still attached");
                if(i==2)
                {
                    Kit.Check(s.Villain.Health==(mode=="expert"?16:17) && s.Villain.MaxHealth==(mode=="expert"?18:17) && e.HasKeyword(s,id,Keyword.Steady),"focus at half");
                    if(mode=="expert")Kit.Check(s.Cards[k.Find(s,"55036")].Zone==Zone.Attachments && e.HasKeyword(s,id,Keyword.Stalwart),"total focus scepter");
                }
            }
            Kit.Check(s.Result=="Victory","zero on global dial");
        });
        Test("Shatter pauses for Recon before synergy and Focus",()=>{
            var s=k.Start(GameSetup.Default with {Scenario="god-of-lies",Modules=["trickster_magic"]},55);
            var id=s.Villain.CardId;
            var recon=k.Put(s,"53009",Zone.Upgrades);
            s.Cards[recon].Counters["recon"]=1;
            s.Cards[id].Counters["shatter"]=5;
            var top=s.Zones[Zone.EncounterDeck].Take(3).ToArray();
            var outgoing=s.Cards[id].DefinitionId;
            s.Queue.Insert(0,new(EffectKind.Damage,s.Player.IdentityId,id,s.Villain.Health));
            s.Acknowledgment=new(NextId(s),"Test","Shatter",[]);
            s=k.Ack(s);
            Kit.Check(s.Decision?.Options.Any(o=>o.Value==recon)==true && s.Cards[id].DefinitionId!=outgoing &&
                s.Villain.Health==15 && s.Cards[s.MainScheme.CardId].Counters["Loki HP"]==10,"damage and swap before deal");
            Kit.Check(s.Cards[k.Find(s,"55034a")].Zone==Zone.SetAside && s.Zones[Zone.EncounterDeck][0]==top[0] &&
                s.Zones[Zone.Environments].All(c=>s.Cards[c].Counters.GetValueOrDefault("synergy")==0),"follow-up waits for Recon");
            var saved=e.Checkpoint(s);
            GameState Resume(string choice)=>k.Settle(k.Choose(e.Restore(saved),choice));
            var pass=Resume("pass");
            Kit.Check(e.Checkpoint(pass)==e.Checkpoint(Resume("pass")) && pass.Cards[top[0]].AssignedTo==s.Player.Id &&
                pass.Cards[top[1]].Zone==Zone.EncounterDiscard && pass.Cards[top[2]].Zone==Zone.EncounterDiscard,"deal before Focus discard and exact replay");
            var prevent=Resume(recon);
            Kit.Check(prevent.Cards[top[0]].Zone==Zone.EncounterDiscard && prevent.Cards[top[2]].Zone==Zone.EncounterDeck &&
                prevent.Zones[Zone.DealtEncounter].Count==0,"prevent skips only the deal");
            foreach(var result in new[]{pass,prevent})
                Kit.Check(result.Villain.Health==17 && result.Zones[Zone.Environments].Sum(c=>result.Cards[c].Counters.GetValueOrDefault("synergy"))==1,"one award and one Focus");
        });
        Test("Worlds Collide completion and identity defeat",()=>{
            var s=k.Start(GameSetup.Default with {Scenario="god-of-lies",Modules=["trickster_magic"]},55,true);
            var id=s.MainScheme.CardId;
            s=Resolve(s,new Effect(EffectKind.AddThreat,id,id,8));
            Kit.Check(s.MainScheme.Threat==0 && s.Cards[id].Counters["Worlds Collide"]==1,"lost main scheme");
            s=Resolve(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,99));
            Kit.Check(s.Player.Health==1 && s.Player.Form==Form.AlterEgo && s.Phase==Phase.Player && s.Cards[id].Counters["Worlds Collide"]==2,"survive until phase end");
            s=k.Apply(s,new(CommandKind.EndTurn,s.Player.Id));
            Kit.Check(s.Result=="Defeat","deferred defeat");
        });
        GameState Stage(string scenario="enchantress",string mode="standard",bool hero=false)=>
            k.Start(GameSetup.Default with {Scenario=scenario,Difficulty=mode,Modules=["trickster_magic"]},55,hero);
        foreach(var attack in new[]{true,false})
        Test("Synergy event "+(attack?"Swinging Web Kick":"For Justice!"),()=>{
            var s=Stage("god-of-lies",hero:true);
            k.ClearHand(s);
            var force=k.Find(s,"55052");
            var resistance=k.Find(s,"55054");
            var synergy=attack?force:resistance;
            var other=attack?resistance:force;
            s.Cards[force].Counters["synergy"]=s.Cards[resistance].Counters["synergy"]=1;
            var card=k.Put(s,attack?"01005":"01060",Zone.Hand);
            var energy=k.Put(s,"01088",Zone.Hand);
            var extra=k.Put(s,"01007",Zone.Hand);
            s.MainScheme.Threat=7;
            var hp=s.Villain.Health;
            var target=attack?s.Villain.CardId:s.MainScheme.CardId;
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,TargetId:target));
            s=k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,TargetId:target,CardIds:attack?[energy,extra]:[energy]));
            Kit.Check(s.Window?.Kind==WindowKind.EventPlaying && e.InterruptOptions(s).Contains(synergy)
                && !e.InterruptOptions(s).Contains(other),"only matching event interrupt");
            var saved=e.Checkpoint(s);
            var passed=k.Settle(e.Restore(saved));
            Kit.Check((attack?hp-passed.Villain.Health:7-passed.MainScheme.Threat)==(attack?8:3),"ordinary event amount");
            s=k.Settle(k.Apply(e.Restore(saved),new(CommandKind.Interrupt,s.Player.Id,synergy,DecisionId:s.Window!.Id)));
            Kit.Check((attack?hp-s.Villain.Health:7-s.MainScheme.Threat)==(attack?12:7),"boost event by four");
            Kit.Check(s.Cards[synergy].Counters.GetValueOrDefault("synergy")==0 && s.Cards[other].Counters["synergy"]==1,"spend matching counter once");
            Kit.Check(!s.Cards[card].Counters.ContainsKey("event:damage") && !s.Cards[card].Counters.ContainsKey("event:threat"),"bonus ends with event");
        });
        Test("Whirlwind removes threat from Puppet Master without thwarting",()=>{
            var s=Stage("rhino",hero:true);
            var ally=k.Find(s,"55065");
            var minion=k.Find(s,"55058");
            Move(s,minion,Zone.Minions);
            s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,minion,6));
            var scheme=k.Find(s,"55061");
            s=Resolve(s,new Effect(EffectKind.RevealCard,scheme));
            s.MainScheme.Threat=1;
            Kit.Check(!e.Apply(s,new(CommandKind.AllyThwart,s.Player.Id,ally,TargetId:scheme)).Accepted,"ally thwart forbidden");
            var hp=s.Villain.Health;
            s=k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,TargetId:s.Villain.CardId));
            s=k.Settle(k.Choose(s,"wind"));
            Kit.Check(s.Cards[scheme].Counters["threat"]==1 && s.MainScheme.Threat==0,"remove one from each scheme");
            Kit.Check(s.Villain.Health==hp-2,"one ATK per threat actually removed");
        });
        foreach(var code in new[]{"55052","55053","55054","55055"})
        Test("Spend synergy "+code,()=>{
            var s=Stage("god-of-lies",hero:true);
            var id=k.Find(s,code);
            s.Cards[id].Counters["synergy"]=1;
            var hp=s.Player.Health;
            var villain=s.Villain.Health;
            s.MainScheme.Threat=6;
            if(code=="55055")
            {
                var card=k.Put(s,"01081",Zone.Hand);
                Kit.Check(e.ResourceAbilities(s,card).Count(a=>a.Id==id&&a.Symbol=="Wild")==2,"two wild");
                s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
                s=k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,ResourceAbilityIds:[id])));
                Kit.Check(!e.ResourceAbilities(s).Any(a=>a.Id==id),"spent");
            }
            else
            {
                if(code=="55053")
                {
                    s.Queue.Insert(0,new(EffectKind.DamageFriendly,s.Villain.CardId,s.Player.IdentityId,5));
                    s.Acknowledgment=new(NextId(s),"Test","Resolve",[]);
                    s=k.Ack(s);
                }
                else s=k.Apply(s,new(code=="55052"?CommandKind.Attack:CommandKind.Thwart,s.Player.Id,
                    TargetId:code=="55052"?s.Villain.CardId:s.MainScheme.CardId));
                Kit.Check(s.Window!=null && e.InterruptOptions(s).Contains(id),"synergy interrupt available");
                s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.Interrupt,s.Player.Id,id,DecisionId:s.Window!.Id)));
                Kit.Check(code switch {
                    "55052"=>s.Villain.Health==villain-6,
                    "55053"=>s.Player.Health==hp-1,
                    _=>s.MainScheme.Threat==1
                },"four point adjustment");
            }
            Kit.Check(s.Cards[id].Counters.GetValueOrDefault("synergy")==0,"counter spent once");
        });
        GameState Reveal(GameState s,string code)=>Resolve(s,new Effect(EffectKind.RevealCard,k.Find(s,code)));
        foreach(var mode in new[]{"standard","expert"})
        {
            Test("Aura of Stasis "+mode,()=>{
                var s=Stage("god-of-lies",mode);
                k.Top(s,Zone.EncounterDeck,"55050");
                k.Top(s,Zone.EncounterDeck,"55038");
                k.Top(s,Zone.EncounterDeck,"55039");
                var count=s.Zones[Zone.EncounterDiscard].Count;
                s=Reveal(s,"55045");
                Kit.Check(s.Zones[Zone.EncounterDiscard].Count==count+(mode=="expert"?3:2) &&
                    s.Cards[s.Player.IdentityId].Ready==(mode=="standard"),"third card is the only treachery");
            });
            Test("Dirty Trick "+mode,()=>{
                var s=Stage("god-of-lies",mode);
                var hp=s.Player.Health;
                s.Cards[s.Villain.CardId].Counters["shatter"]=2;
                var knave=s.Cards[s.Villain.CardId].DefinitionId=="55031a";
                s=Reveal(s,"55050");
                Kit.Check(s.Cards[s.Villain.CardId].Counters["shatter"]==1 && s.Player.Health==hp-(mode=="expert"?3:2)-(knave?1:0),"damage and counter");
            });
            Test("Ulik "+mode,()=>{
                var s=Reveal(Stage(mode:mode),"55020");
                var id=k.Find(s,"55020");
                Kit.Check(s.Cards[id].Status.Tough==(mode=="expert"?1:0),"Ulik toughness");
                s.Villain.Status.Tough=0;
                var hp=s.Player.Health;
                s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,1));
                Kit.Check(s.Player.Health==hp-3,"forced attack");
            });
        }
        foreach(var treachery in new[]{true,false})
        Test("Draugr Buddy "+treachery,()=>{
            var s=Stage("god-of-lies");
            var id=k.Find(s,"55037");
            Move(s,id,Zone.Minions);
            var top=k.Top(s,Zone.EncounterDeck,treachery?"55050":"55038");
            s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,id,2));
            Kit.Check(s.Cards[top].Zone==Zone.EncounterDiscard && s.Cards[id].Zone==(treachery?Zone.DealtEncounter:Zone.EncounterDiscard),"redeal on treachery");
        });
        foreach(var tough in new[]{true,false})
        Test("Spell Shards "+tough,()=>{
            var s=Stage();
            var hp=s.Player.Health;
            s.Player.Status.Tough=tough?1:0;
            s=Reveal(s,"55026");
            Kit.Check(s.Player.Health==hp-(tough?0:3) && s.Cards[s.Zones[Zone.Attachments].Single()].Counters.GetValueOrDefault("charm")==(tough?0:1),"charm requires damage");
        });
        Test("Spellbound and Magical Restraints",()=>{
            var s=Reveal(Stage(),"55022");
            var id=s.Zones[Zone.Attachments].Single();
            Kit.Check(s.Cards[id].Counters["charm"]==1,"defiant");
            s=Reveal(s,"55024");
            Kit.Check(s.Player.Status.Stunned==1 && s.Player.Status.Confused==0 && s.Cards[id].Counters["charm"]==2,"first choice");
        });
        Test("Law of Attraction",()=>{
            var s=Stage();
            var brute=k.Top(s,Zone.EncounterDeck,"55018");
            var skipped=k.Top(s,Zone.EncounterDeck,"55024");
            s=Reveal(s,"55021");
            Kit.Check(s.Cards[skipped].Zone==Zone.EncounterDiscard && s.Cards[brute].Zone==Zone.Minions && e.HitPoints(s,brute)==4,"reveal first enthralled minion");
        });
        foreach(var greed in new[]{false,true})
        foreach(var targets in new[]{1,2})
        Test((greed?"Trance of Greed":"Alluring Call")+" mandatory payment and retargeting "+targets,()=>{
            var s=Stage(hero:true);
            var gaze=s.Zones[Zone.Attachments].Single();
            if(greed)s.Cards[gaze]=s.Cards[gaze] with {DefinitionId="55008b"};
            else s=Reveal(s,"55012");
            var source=greed?gaze:k.Find(s,"55012");
            k.ClearHand(s);
            var resource=k.Put(s,"01089",Zone.Hand);
            var card=greed?k.Top(s,Zone.PlayerDeck,"01007"):k.Put(s,"01007",Zone.Hand);
            var first=k.Put(s,"55017",Zone.Minions);
            var last=targets==2?k.Put(s,"55018",Zone.Minions):first;
            var hp=s.Player.Health;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,source,AbilityIndex:0)));
            Kit.Check(s.Player.Health==hp && s.Payment?.CardId==card && s.Payment.TargetId==first,"offer playable Spider-Tracer");
            var deck=s.Zones[Zone.PlayerDeck].Count;
            s=k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.CancelPayment,s.Player.Id));
            Kit.Check(s.Decision?.Options.Single().Value==card && !s.Cards[source].Ready,"return to mandatory play");
            Kit.Check(s.Zones[Zone.PlayerDeck].Count==deck && s.Cards[gaze].Counters.GetValueOrDefault("charm")== (greed?0:1),"no repeated draw or charm");
            s=k.Choose(s,card);
            if(targets==2)s=k.Choose(s,last);
            Kit.Check(s.Payment?.TargetId==last && s.Payment.Cost==(greed?1:0),"target and discount retained");
            s=k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,CardIds:greed?[resource]:[])));
            Kit.Check(s.Cards[card].AttachedTo==last && s.Player.Health==hp,"attach to chosen minion");
        });
        Test("Trance of Greed damages only when the drawn card cannot be played",()=>{
            var s=Stage(hero:true);
            var gaze=s.Zones[Zone.Attachments].Single();
            s.Cards[gaze]=s.Cards[gaze] with {DefinitionId="55008b"};
            k.Top(s,Zone.PlayerDeck,"01089");
            var hp=s.Player.Health;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,gaze,AbilityIndex:0)));
            Kit.Check(s.Player.Health==hp-1 && s.Payment==null,"unplayable resource");
        });
        Test("Whirlwind cannot attack protected Enchantress",()=>{
            var s=Stage(hero:true);
            var ally=k.Find(s,"55065");
            var minion=k.Find(s,"55058");
            Move(s,minion,Zone.Minions);
            s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,minion,6));
            Kit.Check(s.Cards[ally].Zone==Zone.Allies,"linked ally enters");
            Kit.Check(e.AllyAttackTargets(s,ally).Contains(s.Villain.CardId),"initial target");
            var scheme=k.Find(s,"55006");
            s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,s.Villain.Health));
            Kit.Check(s.Cards[scheme].Zone==Zone.SideSchemes && s.Cards[scheme].Counters["threat"]==5,"protected stage");
            var attack=e.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,TargetId:s.Villain.CardId));
            Kit.Check(!attack.Accepted,"Whirlwind attack was accepted against protected Enchantress");
            Kit.Check(!e.AllyAttackTargets(s,ally).Contains(s.Villain.CardId),"Future of Despair removes villain target");
            s=Resolve(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,5));
            Kit.Check(e.AllyAttackTargets(s,ally).Contains(s.Villain.CardId),"villain becomes a legal target again");
        });
        Test("Love Triangle restriction, cleanup and ally victory",()=>{
            var s=Stage("rhino");
            var minion=k.Find(s,"55057");
            Move(s,minion,Zone.Minions);
            s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,minion,8));
            var ally=k.Find(s,"55064");
            Kit.Check(e.HasKeyword(s,ally,Keyword.Piercing)&&e.HasKeyword(s,ally,Keyword.Overkill),"Titania's attack");
            var love=k.Find(s,"55062");
            s=Resolve(s,new Effect(EffectKind.RevealCard,love));
            Kit.Check(s.Cards[love].AttachedTo==ally && !e.AllyAttackTargets(s,ally).Contains(s.Villain.CardId),"triangle target");
            s=Resolve(s,new Effect(EffectKind.DamageFriendly,ally,ally,5));
            Kit.Check(s.Cards[ally].Zone==Zone.VictoryDisplay && s.Cards[love].Zone==Zone.EncounterDiscard && s.Cards[love].AttachedTo==null,"host leaves play");
        });
        foreach(var code in new[]{"55007a","55008a","55009a","55010a","55011a"})
        Test("Forced Trance "+code,()=>{
            var s=Stage();
            var gaze=s.Zones[Zone.Attachments].Single();
            var other=k.Find(s,code);
            s.Cards[other]=s.Cards[other] with {DefinitionId=s.Cards[gaze].DefinitionId};
            s.Cards[gaze]=s.Cards[gaze] with {DefinitionId=code};
            s.Cards[gaze].Counters["charm"]=4;
            if(code=="55011a")k.Top(s,Zone.EncounterDeck,"55018");
            var kiss=k.Find(s,"55013");
            s=Resolve(s,new Effect(EffectKind.RevealCard,kiss));
            var start=s.Zones[Zone.PlayerDeck].Count;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,kiss,AbilityIndex:0)));
            Kit.Check(s.Cards[gaze].DefinitionId==code[..^1]+"b" && s.Cards[gaze].Ready && !s.Cards[kiss].Ready,"flipped, forced action remains");
            Kit.Check(code switch {
                "55007a"=>s.Zones[Zone.PlayerDeck].Count==start-9,
                "55008a"=>s.Player.Status.Confused==1,
                "55009a"=>!s.Cards[s.Player.IdentityId].Ready,
                "55010a"=>s.Player.Status.Stunned==1,
                _=>s.Zones[Zone.Minions].Any(c=>s.Cards[c].DefinitionId=="55018" && e.HitPoints(s,c)==7)
            },"when revealed "+code);
            k.Reject(s,new(CommandKind.EndTurn,s.Player.Id));
            var threat=s.MainScheme.Threat;
            var hp=s.Player.Health;
            s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.UseAbility,s.Player.Id,gaze)));
            Kit.Check(!s.Cards[gaze].Ready,"exhausted trance");
            if(code=="55007a")Kit.Check(s.Zones[Zone.Boost].Count==1 && s.Cards[s.Player.IdentityId].Ready,"Envy");
            if(code=="55009a")Kit.Check(s.MainScheme.Threat==threat+1,"Pride");
            if(code=="55011a")Kit.Check(s.Player.Health==hp-1 && s.Cards[s.Zones[Zone.Minions].Single()].Damage==2,"Wrath");
        });
        foreach(var code in new[]{"55038","55039","55040","55041","55042","55043","55044","55046","55047","55048"})
        Test("Shatter counters "+code,()=>{
            var s=Stage("god-of-lies");
            var card=k.Find(s,code);
            if(e.Definition(s,card).Type=="minion")
            {
                Move(s,card,Zone.Minions);
                s=Resolve(s,new Effect(EffectKind.Damage,s.Player.IdentityId,card,15));
            }
            else
            {
                Move(s,card,Zone.SideSchemes);
                s.Cards[card].Counters["threat"]=1;
                s=Resolve(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,card,1));
            }
            Kit.Check(s.Cards[s.Villain.CardId].Counters["shatter"]==(code is "55039" or "55040" or "55047"?2:3),"shatter amount");
            var counters=s.Zones[Zone.Environments].Sum(c=>s.Cards[c].Counters.GetValueOrDefault("synergy"));
            Kit.Check(counters==(code is "55041" or "55042" or "55043" or "55044" or "55046" or "55048"?1:0),"synergy awarded");
        });
    }
}
