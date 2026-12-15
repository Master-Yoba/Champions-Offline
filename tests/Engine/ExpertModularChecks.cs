using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class ExpertModularChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        void Test(string name,Action run)=>tests.Add(("C3e "+name,()=>{run();return Task.CompletedTask;}));
        GameSetup Setup(string scenario="rhino",string module="legions_of_hydra",string difficulty="standard")=>new("spider-man","spider-man-justice-core",scenario,difficulty,[module]);
        GameState Start(string module="legions_of_hydra",bool hero=true,string scenario="rhino",string difficulty="standard")
        {var s=k.Start(Setup(scenario,module,difficulty),71,hero);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth=50;return s;}
        GameState Settle(GameState s)=>k.Settle(e.Restore(e.Checkpoint(s)));
        GameState Reveal(GameState s,string code)=>e.RevealEncounter(s,s.Zones[Zone.EncounterDeck].FirstOrDefault(id=>s.Cards[id].DefinitionId==code)??k.Put(s,code,Zone.EncounterDeck));
        void Stack(GameState s,params string[] codes){foreach(var code in codes.Reverse())k.Top(s,Zone.EncounterDeck,code);}
        void Clear(GameState s,Zone zone){foreach(var id in s.Zones[zone].ToArray())Move(s,id,Zone.SetAside);}
        string One(GameState s,string code,Zone zone)=>s.Zones[zone].Single(id=>s.Cards[id].DefinitionId==code);
        GameState Attack(GameState s,string id){s.Cards[s.Player.IdentityId].Ready=true;return Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:id)));}
        GameState Decision(GameState s)
        {
            for(var i=0;i<50&&s.Decision is null;i++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(s);
                else if(s.Window is {} w)s=k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else throw new Exception("No decision reached");
            }
            return e.Restore(e.Checkpoint(s));
        }
        Test("Expert recipes use II-III, Standard plus Expert sets and exact six-card modular inventories",()=>
        {
            foreach(var scenario in new[]{"rhino","klaw","ultron"})foreach(var module in new[]{"legions_of_hydra","the_doomsday_chair"})
            {
                var setup=Setup(scenario,module,"expert");var recipe=e.Catalog.Recipes(setup).Encounter;
                Check(new[]{"01191","01192","01193"}.All(c=>recipe[c]==1),"Three Expert cards");
                Check(recipe.Where(p=>e.Catalog.Definitions[p.Key].SetCode==module).Sum(p=>p.Value)==6,"Two schemes, one elite, three other encounters");
                var s=e.Create("expert-setup",71,setup:setup);
                Check(e.Definition(s,s.Villain.CardId).Stage=="II"&&s.Zones[Zone.SetAside].Any(id=>e.Definition(s,id).Type=="villain"&&e.Definition(s,id).Stage=="III"),"Correct stages selected");
                Check(!s.Cards.Values.Any(c=>e.Catalog.Definitions[c.DefinitionId].Type=="villain"&&e.Catalog.Definitions[c.DefinitionId].Stage=="I"),"Stage I excluded");
            }
        });
        Test("Expert setup resolves each stage II ability before the opening hand",()=>
        {
            var r=e.Create("r",71,setup:Setup("rhino","bomb_scare","expert"));Check(r.Zones[Zone.SideSchemes].Any(id=>r.Cards[id].DefinitionId=="01107"),"Rhino II's Breakin' & Takin'");
            var c=e.Create("k",71,setup:Setup("klaw","masters_of_evil","expert"));Check(c.Zones[Zone.SideSchemes].Any(id=>c.Cards[id].DefinitionId=="01127")&&c.Villain.MaxHealth==28,"Klaw II's Immortal Klaw and +10 HP");
            var u=e.Create("u",71,setup:Setup("ultron","under_attack","expert"));Check(u.Zones[Zone.Environments].Count==1&&u.Zones[Zone.Minions].Count==1&&u.Zones[Zone.Hand].Count==6,"Ultron setup Drone before hand");
        });
        Test("Rhino III and Klaw III enter with Toughness; Rhino stuns only a hero",()=>
        {
            foreach(var scenario in new[]{"rhino","klaw"})foreach(var hero in new[]{false,true})
            {
                var s=Start("bomb_scare",hero,scenario,"expert");Clear(s,Zone.Minions);s.Villain.Health=1;
                var ally=k.Put(s,"01084",Zone.Allies);s=k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,s.Villain.CardId));s=Settle(s);
                Check(e.Definition(s,s.Villain.CardId).Stage=="III"&&s.Villain.Status.Tough==1,"New stage's Toughness applies to villain status");
                Check(s.Player.Status.Stunned==(scenario=="rhino"&&hero?1:0),"Rhino targets hero, not alter ego");
                if(scenario=="klaw") {Stack(s,"01122","01118");s=e.ActivateEnemy(s,s.Villain.CardId,true);while(s.Activation?.AwaitingDefender!=true){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Decision is not null)s=k.Choose(s,"pass");else break;}Check(s.Activation!.BoostIds.Count==2,"Klaw III gets its additional boost before defense");}
            }
        });
        Test("Each Expert stage sequence ends in controlled victory after stage III",()=>
        {
            foreach(var scenario in new[]{"rhino","klaw","ultron"})
            {
                var s=Start("bomb_scare",true,scenario,"expert");Clear(s,Zone.Minions);s.Villain.Health=1;s=Attack(s,s.Villain.CardId);
                Check(s.Phase!=Phase.GameOver&&e.Definition(s,s.Villain.CardId).Stage=="III","Stage II does not end Expert");
                Clear(s,Zone.Minions);s.Villain.Health=1;s.Villain.Status.Tough=0;s.Player.Status.Stunned=0;s=Attack(s,s.Villain.CardId);
                Check(s.Result=="Victory","Stage III victory");
            }
        });
        Test("Legions searches deck or discard without duplicating Madame Hydra and counts Hydra enemies",()=>
        {
            foreach(var location in new[]{Zone.EncounterDeck,Zone.EncounterDiscard,Zone.Minions})
            {
                var s=Start();k.Put(s,"01181",location);k.Put(s,"01182",Zone.Minions);s=Settle(Reveal(s,"01180"));
                Check(s.Zones[Zone.Minions].Count(id=>s.Cards[id].DefinitionId=="01181")==1,"One Madame Hydra");
                Check(s.Cards[One(s,"01180",Zone.SideSchemes)].Counters["threat"]==7,"Three base plus two per Hydra");
                s=Settle(Reveal(s,"01180"));Check(s.Zones[Zone.SideSchemes].Count==2,"Both physical scheme copies can enter");
            }
        });
        Test("Legions and Doomsday searches can fail when the named minion is outside searched zones",()=>
        {
            foreach(var pair in new[]{("legions_of_hydra","01180","01181"),("the_doomsday_chair","01183","01184")})
            {
                var s=Start(pair.Item1);k.Put(s,pair.Item3,Zone.SetAside);s=Settle(Reveal(s,pair.Item2));
                Check(!s.Zones[Zone.Minions].Any(id=>s.Cards[id].DefinitionId==pair.Item3),"No impossible search result");
            }
        });
        Test("Madame Hydra is immune with either Legions copy and adds threat after attack or scheme",()=>
        {
            var s=Settle(Reveal(Start(),"01180"));s=Settle(Reveal(s,"01180"));var madame=One(s,"01181",Zone.Minions);
            s.Cards[madame].Status.Tough=1;s=Attack(s,madame);Check(s.Cards[madame].Damage==0&&s.Cards[madame].Status.Tough==1,"Immunity before Tough");
            var threats=s.Zones[Zone.SideSchemes].ToDictionary(id=>id,id=>s.Cards[id].Counters["threat"]);
            s=Settle(e.ActivateEnemy(s,madame,true));s=Settle(e.ActivateEnemy(s,madame,false));
            Check(threats.All(p=>s.Cards[p.Key].Counters["threat"]==p.Value+4),"Both referential side schemes receive both responses");
            s.Cards[madame].Status.Stunned=1;s=Settle(e.ActivateEnemy(s,madame,true));Check(threats.All(p=>s.Cards[p.Key].Counters["threat"]==p.Value+4),"Stun skips after-attack response");
            Clear(s,Zone.SideSchemes);s.Cards[madame].Status.Tough=0;s=Attack(s,madame);Check(s.Cards[madame].Damage==2,"Damage allowed after all Legions copies leave");
        });
        Test("Hydra Soldier Guard and defeat deal a facedown encounter without revealing it",()=>
        {
            var s=Start();var soldier=k.Put(s,"01182",Zone.Minions);k.Reject(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));
            s.Cards[soldier].Damage=2;var before=s.Zones[Zone.DealtEncounter].Count;s=Attack(s,soldier);
            Check(s.Cards[soldier].Zone==Zone.EncounterDiscard&&s.Zones[Zone.DealtEncounter].Count==before+1&&s.Acknowledgment is null,"Deal now, reveal during encounter phase");
        });
        Test("Doomsday puts M.O.D.O.K. into play once; Retaliate 2 needs a surviving attacked character",()=>
        {
            var s=Start("the_doomsday_chair");k.Put(s,"01184",Zone.EncounterDiscard);s=Settle(Reveal(s,"01183"));s=Settle(Reveal(s,"01183"));
            var modok=One(s,"01184",Zone.Minions);s.Cards[modok].Status.Tough=1;s=Attack(s,modok);Check(s.Player.Health==48&&s.Cards[modok].Damage==0,"Tough stops damage but not Retaliate");
            s.Cards[modok].Damage=6;s=Attack(s,modok);Check(s.Player.Health==48&&s.Cards[modok].Zone==Zone.EncounterDiscard,"Defeated character does not retaliate");
        });
        Test("Biomechanical Upgrades picks highest printed HP, excludes occupied hosts and restores tied choices",()=>
        {
            var s=Start("the_doomsday_chair");var low=k.Put(s,"01182",Zone.Minions);var high=k.Put(s,"01184",Zone.Minions);var hpBonus=k.Put(s,"01163",Zone.Attachments);s.Cards[hpBonus].AttachedTo=low;
            // A second bonus makes Soldier 10 HP, above MODOK 8, but its printed HP stays 4.
            var hpBonus2=k.Put(s,"01163",Zone.Attachments);s.Cards[hpBonus2].AttachedTo=low;Stack(s,"01118");
            s=Settle(Reveal(s,"01185"));Check(s.Cards[One(s,"01185",Zone.Attachments)].AttachedTo==high,"Highest printed HP");
            var second=k.Put(s,"01182",Zone.Minions);Stack(s,"01119");s=Decision(Reveal(s,"01185"));
            Check(s.Decision!.Options.Select(o=>o.Value).ToHashSet().SetEquals([low,second]),"Occupied MODOK excluded; equal printed HP offered");
            k.Reject(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision.Id,ChoiceId:"stale"));
            s=Settle(k.Choose(e.Restore(e.Checkpoint(s)),second));Check(s.Zones[Zone.Attachments].Any(a=>s.Cards[a].DefinitionId=="01185"&&s.Cards[a].AttachedTo==second),"Chosen host survives checkpoint");
        });
        Test("Biomechanical Upgrades heals instead of defeat, suppresses Soldier's defeat response and Overkill",()=>
        {
            var s=Start("the_doomsday_chair");var soldier=k.Put(s,"01182",Zone.Minions);var upgrade=k.Put(s,"01185",Zone.Attachments);s.Cards[upgrade].AttachedTo=soldier;s.Cards[soldier].Damage=3;
            // RR Overkill requires an actual defeat, not replaced lethal damage.
            var eventId=k.Put(s,"01053",Zone.Hand);var resource=k.Put(s,"01090",Zone.Hand);var villain=s.Villain.Health;
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,eventId,soldier));s=Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,eventId,CardIds:[resource])));
            Check(s.Cards[soldier].Zone==Zone.Minions&&s.Cards[soldier].Damage==0&&s.Cards[upgrade].Zone==Zone.EncounterDiscard,"Heal replaces defeat and consumes attachment");
            Check(s.Villain.Health==villain&&s.Zones[Zone.DealtEncounter].Count==0,"No defeat means no Overkill or Soldier encounter");
            s.Cards[soldier].Damage=2;s=Attack(s,soldier);Check(s.Zones[Zone.DealtEncounter].Count==1,"Next defeat works normally");
        });
        Test("M.O.D.O.K. still retaliates after Biomechanical Upgrades replaces lethal damage",()=>
        {
            var s=Start("the_doomsday_chair");var modok=k.Put(s,"01184",Zone.Minions);var attachment=k.Put(s,"01185",Zone.Attachments);s.Cards[attachment].AttachedTo=modok;s.Cards[modok].Damage=7;
            s=Attack(s,modok);Check(s.Cards[modok].Damage==0&&s.Player.Health==48,"Surviving M.O.D.O.K. retaliates after healing");
        });
        Test("Biomechanical Upgrades with no eligible minion surges exactly once",()=>
        {
            var s=Start("the_doomsday_chair");Stack(s,"01118");s=Settle(Reveal(s,"01185"));
            Check(!s.Zones[Zone.Attachments].Any(a=>s.Cards[a].DefinitionId=="01185")&&s.Zones[Zone.Attachments].Any(a=>s.Cards[a].DefinitionId=="01118"),"No host, one printed Surge");
            Check(s.EncounterReveals.Count==2,"Only the attachment and one extra encounter");
        });
        Test("Exhaustion exhausts either identity form and surges even if already exhausted",()=>
        {
            foreach(var hero in new[]{true,false})foreach(var ready in new[]{true,false})
            {var s=Start("bomb_scare",hero,"rhino","expert");s.Cards[s.Player.IdentityId].Ready=ready;Stack(s,"01118");s=Settle(Reveal(s,"01191"));Check(!s.Cards[s.Player.IdentityId].Ready&&s.Zones[Zone.Attachments].Any(a=>s.Cards[a].DefinitionId=="01118"),"Exhaust plus Surge");}
        });
        Test("Masterplan adds four to each scheme or discards and reveals a found side scheme",()=>
        {
            var s=Start("bomb_scare",true,"rhino","expert");var other=k.Put(s,"01109",Zone.SideSchemes);s.Cards[other].Counters["threat"]=2;
            var before=s.Zones[Zone.SideSchemes].ToDictionary(id=>id,id=>s.Cards[id].Counters["threat"]);s=Settle(Reveal(s,"01192"));Check(before.All(p=>s.Cards[p.Key].Counters["threat"]==p.Value+4),"Every side scheme gains four");
            Clear(s,Zone.SideSchemes);Stack(s,"01103","01109");s=Settle(Reveal(s,"01192"));Check(s.Zones[Zone.SideSchemes].Any(id=>s.Cards[id].DefinitionId=="01109"),"Discarded side scheme is revealed");
        });
        Test("Masterplan stops discarding at deck exhaustion even when the reshuffle contains a side scheme",()=>
        {
            var s=Start("bomb_scare",true,"rhino","expert");Clear(s,Zone.SideSchemes);Clear(s,Zone.EncounterDeck);Clear(s,Zone.EncounterDiscard);
            k.Put(s,"01109",Zone.EncounterDiscard);Stack(s,"01103");var acceleration=e.Acceleration(s);s=Settle(Reveal(s,"01192"));
            Check(s.Zones[Zone.SideSchemes].Count==0&&e.Acceleration(s)==acceleration+1,"RR Encounter Deck: discard stops at reset");
        });
        Test("Under Fire resolves a nested reveal and its Surge before its own Surge",()=>
        {
            var s=Start("bomb_scare",true,"rhino","expert");Stack(s,"01191","01118","01119");s=Settle(Reveal(s,"01193"));
            Check(!s.Cards[s.Player.IdentityId].Ready&&s.Zones[Zone.Attachments].Any(a=>s.Cards[a].DefinitionId=="01118")&&s.Zones[Zone.Attachments].Any(a=>s.Cards[a].DefinitionId=="01119"),"Nested Exhaustion, nested Surge, then parent Surge");
            Check(s.EncounterReveals.Select(id=>s.Cards[id].DefinitionId).SequenceEqual(["01193","01191","01118","01119"]),"Serialized reveal order");
        });
        Test("Biomechanical replacement also protects a Drone losing an HP modifier",()=>
        {
            var s=Start("the_doomsday_chair",true,"ultron");var drone=s.Zones[Zone.Minions].Single();
            var bonus=k.Put(s,"01142",Zone.Attachments);s.Cards[bonus].AttachedTo=s.Zones[Zone.Environments].Single();
            var bio=k.Put(s,"01185",Zone.Attachments);s.Cards[bio].AttachedTo=drone;s.Cards[drone].Damage=1;
            var payments=new[]{"01088","01089","01090"}.Select(c=>k.Put(s,c,Zone.Hand)).ToList();
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,bonus));s=Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,bonus,CardIds:payments)));
            Check(s.Cards[drone].Zone==Zone.Minions&&s.Cards[drone].FacedownSourceId is not null&&s.Cards[drone].Damage==0&&s.Cards[bio].Zone==Zone.EncounterDiscard,"HP loss is replaced without losing facedown ownership");
        });
        Test("Simultaneous HP loss does not defeat a Drone already healed by another discard's checks",()=>
        {
            var s=e.CreateSandbox("c3e-hp-loss",new("hp-loss","HP loss","",new("spider-man","ultron",["the_doomsday_chair"]),Hand:["01088","01089","01090"],Minions:[],FacedownMinions:["01084","01085"],EnvironmentAttachments:["01142"]));
            var drones=s.Zones[Zone.Minions].ToArray();var bonus=s.Zones[Zone.Attachments].Single();
            foreach(var drone in drones){var bio=k.Put(s,"01185",Zone.Attachments);s.Cards[bio].AttachedTo=drone;s.Cards[drone].Damage=1;}
            var payments=s.Zones[Zone.Hand].ToList();s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,bonus));s=Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,bonus,CardIds:payments)));
            Check(drones.All(d=>s.Cards[d].Zone==Zone.Minions&&s.Cards[d].Damage==0)&&s.Zones[Zone.Attachments].Count==0,"Both healed Drones survive the outer HP-loss iteration");
        });
        Test("Canceling an Expert treachery's When Revealed also cancels its printed Surge (RR v1.8 Surge; FFG ruling)",()=>
        {
            foreach(var code in new[]{"01191","01192","01193"})
            {
                var s=Start("bomb_scare",true,"rhino","expert");var cancel=k.Put(s,"01004",Zone.Hand);var pay=k.Put(s,"01088",Zone.Hand);Stack(s,"01118","01119");
                var threat=s.Cards[s.Zones[Zone.SideSchemes][0]].Counters["threat"];s=Reveal(s,code);
                while(s.Window is null&&s.Acknowledgment is not null)s=k.Ack(s);
                Check(s.Window is not null,"Treachery interrupt offered");
                s=Settle(k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,cancel,DecisionId:s.Window!.Id,CardIds:[pay])));
                Check(s.Cards[s.Player.IdentityId].Ready&&s.Cards[s.Zones[Zone.SideSchemes][0]].Counters["threat"]==threat,"Canceled text does not exhaust or add threat");
                Check(s.EncounterReveals.Count==1,"Surge is a When Revealed ability and is cancelled with it; Under Fire's nested reveal does not happen");
            }
        });
        Test("Expert boosts use numeric icons without resolving revealed text",()=>
        {
            foreach(var code in new[]{"01180","01181","01182","01183","01184","01185","01191","01192","01193"})
            {var s=Start("bomb_scare",true,"rhino","expert");Stack(s,code);var threat=s.Cards[s.Zones[Zone.SideSchemes][0]].Counters["threat"];s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.Player.Health==50-3-e.Catalog.Definitions[code].Boost&&s.Cards[s.Player.IdentityId].Ready&&s.Cards[s.Zones[Zone.SideSchemes][0]].Counters["threat"]==threat,"Only boost icons resolve");}
        });
    }
}
