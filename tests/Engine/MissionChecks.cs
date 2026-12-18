using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class MissionChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        var c=e.Catalog;
        var era=CampaignPlay.Load(".").Single(x=>x.Id=="age-of-apocalypse");
        var now=DateTime.UnixEpoch;
        void Test(string name,Action body)=>tests.Add(("C19.9 "+name,()=>{body();return Task.CompletedTask;}));
        CampaignRun Start(bool expert=false)=>CampaignPlay.Start(c,era,1,null,expert,1,expert?1:0,now);
        GameSetup Launch(CampaignRun run,int seats=1)=>CampaignPlay.Launch(c,era,run,new CampaignLaunchSeat[]{
            new("spider-man","spider-man-justice-core","justice",null),new("hulk","hulk-aggression","aggression",null),
            new("bishop","bishop-leadership","leadership",null),new("magik","magik-aggression","aggression",null)
        }.Take(seats).ToList(),new Random(5));
        GameState Reload(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Open(GameSetup setup)
        {
            var s=k.Settle(Reload(e.Create("era",5,setup:setup)));
            while (s.Phase==Phase.Mulligan) s=k.Settle(k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
            return s;
        }
        GameState Mission(string boss="45179a",string code="45166a") =>
            Open(GameSetup.Default with {Campaign=new("age-of-apocalypse",1,Steps:[code,boss])});
        GameState Use(GameState s,string choice)
        {
            var team=s.Mission!.Team;
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,team));
            return k.Choose(Reload(s),choice);
        }
        foreach (var destination in new[]{"area","mission"})
        Test("Star-Lord combines payment options with Mission Team in "+destination,()=>{
            var s=Open(GameSetup.Default with {Identity="star-lord",Deck="star-lord-leadership",
                Campaign=new("age-of-apocalypse",1,Steps:["45166a","45179a"])});
            s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            k.ClearHand(s);
            var ally=k.Put(s,"01084",Zone.Hand);
            var resource=k.Put(s,"01083",Zone.Hand);
            s=Use(s,"discount");
            var dealt=s.Zones[Zone.DealtEncounter].Count;
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,ally));
            s=k.Choose(Reload(s),destination);
            s=k.Choose(Reload(s),"discount");
            var mission=destination=="mission";
            Kit.Check(s.Payment is {} p && p.ToMission==mission && p.Cost==(mission?0:1),"combined cost");
            Kit.Check(s.Zones[Zone.DealtEncounter].Count==dealt+1,"paid encounter cost");
            s=k.Settle(k.Apply(Reload(s),new(CommandKind.PlayCard,s.Player.Id,ally,CardIds:mission?[]:[resource])));
            Kit.Check(s.Cards[ally].Zone==(mission?Zone.Mission:Zone.Allies) && s.Mission!.Discount==!mission,"placement and discount");
        });
        Test("ally discount, placement and blanking",()=>{
            var s=Mission();
            var ally=k.Put(s,"01084",Zone.Hand);
            s=Use(s,"discount");
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,ally));
            s=k.Choose(s,"mission");
            Kit.Check(s.Payment is {Cost:2,ToMission:true},"discount");
            s=k.Apply(Reload(s),new(CommandKind.CancelPayment,s.Player.Id));
            Kit.Check(s.Mission!.Discount,"cancel");
            s=k.Choose(k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,ally)),"mission");
            var payment=k.Put(s,"01088",Zone.Hand);
            s=k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,ally,CardIds:[payment])));
            Kit.Check(s.Cards[ally].Zone==Zone.Mission && GameEngine.TextBlanked(s,ally) && !s.Mission!.Discount,"placement");
        });
        Test("assignment, shield, damage and restore",()=>{
            var s=Mission();
            var m=s.Mission!;
            var ally=k.Put(s,"01084",Zone.Mission);
            var agent=k.Put(s,"45164",Zone.Mission);
            k.Top(s,Zone.PlayerDeck,"01062");
            s=Use(s,"attempt");
            Kit.Check(s.Decision!=null && s.Mission!.Discards.Count==1,"assign");
            s=k.Choose(Reload(s),ally);
            Kit.Check(s.Decision!.Options.Single().Value==agent,"shield");
            var copy=Reload(s);
            Kit.Check(e.Checkpoint(k.Settle(copy))==e.Checkpoint(k.Settle(s)),"replay");
            s=k.Settle(s);
            Kit.Check(s.Cards[agent].Damage==2 && s.Cards[ally].Damage==1 && s.Mission!.Attempts==1 && s.Mission.Threat==m.Threat-2,"resolve");
        });
        tests.Add(("C19.9 undo damage and assignment",async ()=>{
            var s=Mission();
            var ally=k.Put(s,"01084",Zone.Mission);
            k.Top(s,Zone.PlayerDeck,"01062");
            s=Use(s,"attempt");
            var session=new SessionCoordinator(e,s);
            async Task<GameState> Select(GameState current,string value)
            {
                var decision=current.Decision!;
                var result=await session.ExecuteAsync(new(CommandKind.Choose,current.Player.Id,DecisionId:decision.Id,
                    ChoiceId:decision.Options.Single(o=>o.Value==value).Id));
                Kit.Check(result.Accepted,"decision");
                return result.State;
            }
            var damage=await Select(s,ally);
            await Select(damage,s.Mission!.Overseer);
            var first=await session.UndoAsync(s.Player.Id);
            Kit.Check(first.Accepted && first.State.Decision?.Prompt==damage.Decision!.Prompt && first.State.Decision!.Id!=damage.Decision.Id,"damage undo");
            var second=await session.UndoAsync(s.Player.Id);
            Kit.Check(second.Accepted && second.State.Decision?.Prompt==s.Decision!.Prompt && second.State.Decision!.Id!=s.Decision.Id,"assignment undo");
        }));
        Test("mental and physical overseer responses count each icon",()=>{
            var s=Mission("45180a");
            var threat=s.Mission!.Threat;
            k.Put(s,"01084",Zone.Mission);
            k.Top(s,Zone.PlayerDeck,"01089");
            s=Reload(Use(s,"attempt"));
            Kit.Check(s.Mission!.Threat==threat+4,"double mental");
            s=Mission("45182a");
            s.Cards[s.Mission!.Overseer].Damage=4;
            k.Put(s,"01084",Zone.Mission);
            k.Top(s,Zone.PlayerDeck,"01090");
            s=Reload(Use(s,"attempt"));
            Kit.Check(s.Cards[s.Mission!.Overseer].Damage==0,"heal capped");
        });
        Test("Abyss keeps wild cards across a deck reset",()=>{
            var s=Mission("45181a");
            var ally=k.Put(s,"01084",Zone.Mission);
            var wild=k.Top(s,Zone.PlayerDeck,"01062");
            foreach(var id in s.Zones[Zone.PlayerDeck].Skip(1).ToArray()) Move(s,id,Zone.PlayerDiscard);
            s=Reload(k.Settle(Use(s,"attempt")));
            Kit.Check(s.Cards[wild].AttachedTo==s.Mission!.Overseer && s.Cards[ally].Damage==1 &&
                s.Zones[Zone.PlayerDeck].Count>0 && s.Cards[s.Mission.Overseer].Damage==0,"wild captured");
        });
        Test("energy response resolves before assignment",()=>{
            var s=Mission("45183a");
            var ally=k.Put(s,"01084",Zone.Mission);
            k.Top(s,Zone.PlayerDeck,"01088");
            s=k.Choose(Reload(Use(s,"attempt")),ally);
            s=k.Choose(Reload(s),ally);
            Kit.Check(s.Cards[ally].Damage==2 && s.Mission!.Attempts==0,"two energy hits");
        });
        Test("success flips and shuffles",()=>{
            var s=Mission();
            var m=s.Mission!;
            var ally=k.Put(s,"01084",Zone.Mission);
            k.Top(s,Zone.PlayerDeck,"01062");
            m.Threat=1; s.Cards[m.Overseer].Damage=4;
            s=k.Settle(Use(s,"attempt"));
            Kit.Check(s.Mission!.Defeated && s.Cards[m.Team].DefinitionId=="45171b" && s.Cards[ally].Zone==Zone.PlayerDeck &&
                s.Cards[m.Overseer].Zone==Zone.VictoryDisplay && s.Zones[Zone.Hand].Any(x=>s.Cards[x].DefinitionId=="45176"),"reward");
        });
        foreach(var code in new[]{"45169a","45167a"})
            Test("mission reward offers entering-hand response "+code,()=>{
                var s=Mission(code:code);
                var reward=code=="45169a" ? k.Find(s,"45174") : k.Put(s,"45174",Zone.PlayerDiscard);
                k.Put(s,"01084",Zone.Mission);
                k.Top(s,Zone.PlayerDeck,"01062");
                s.Mission!.Threat=1;
                s.Cards[s.Mission.Overseer].Damage=4;
                var offered=false;
                s=k.Settle(Use(s,"attempt"),current=>{
                    var d=current.Decision!;
                    if (d.SourceId==reward)
                    {
                        Kit.Check(!offered && current.Cards[reward].Zone==Zone.Hand &&
                            current.Cards[reward].OwnerId==current.Player.Id,"reward ownership and timing");
                        offered=true;
                        return "use";
                    }
                    return d.Options.Any(o=>o.Value==reward) ? reward : null;
                });
                Kit.Check(offered && s.Villain.Status.Confused==1,"reward response");
            });
        Test("failure removes team at four attempts",()=>{
            var s=Mission();
            k.Put(s,"01084",Zone.Mission);
            s.Mission!.Attempts=3;
            s=k.Settle(Use(s,"attempt"));
            Kit.Check(s.Mission!.Finished && !s.Mission.Defeated && s.Cards[s.Mission.Team].Zone==Zone.Removed && s.MainScheme.Threat==2,"failed");
        });
        foreach(var n in new[]{2,4})
            Test(n+" seats and eliminated rejoin",()=>{
                var run=Start(true);
                var s=Open(Launch(run,n));
                Kit.Check(s.Players.Count==n && s.Zones[Zone.Mission].Count==2,"seats");
                var one=k.Put(s,"01084",Zone.Mission);
                var two=k.Put(s,"01083",Zone.Mission);
                s.Cards[two]=s.Cards[two] with {OwnerId=s.Players[1].Id};
                s=k.Settle(Use(s,"attempt"));
                Kit.Check(s.Mission!.Attempts==1 && s.Cards[one].Damage==1 && s.Cards[two].Damage==1,"shared attempt");
                s.Players[1].Eliminated=true;
                s.Result="Victory";
                CampaignPlay.Record(c,era,run,s,now);
                Kit.Check(run.Seats[1].RemainingHitPoints==0,"HP");
                s=Open(Launch(run,n));
                Kit.Check(s.Mission!.Threat==5*n+3 && !s.Players[1].Eliminated,"rejoin");
            });
        foreach(var expert in new[]{false,true})
            Test("five chapter campaign "+expert,()=>{
                var run=Start(expert);
                for (int chapter=1;chapter<=5;chapter++)
                {
                    foreach(var choice in CampaignPlay.Pending(run).ToList())
                        CampaignPlay.Decide(run,choice.Key,choice.Seat,choice.Options.First().Value,now);
                    var setup=Launch(run);
                    var s=Open(setup);
                    Kit.Check(s.Mission!=null && s.Setup.Campaign!.Chapter==chapter,"chapter");
                    if (chapter==1)
                    {
                        s.Result="Defeat";
                        CampaignPlay.Record(c,era,run,s,now);
                        Kit.Check(run.ChapterIndex==0 && run.Seats[0].Added.Count==0,"retry");
                        var retry=Launch(run);
                        Kit.Check(retry.Campaign!.Steps!.Take(2).SequenceEqual(setup.Campaign!.Steps!.Take(2)),"retry pair");
                        s=Open(retry);
                    }
                    var m=s.Mission!;
                    m.Defeated=m.Finished=true;
                    Move(s,m.Overseer,Zone.VictoryDisplay);
                    s.Result="Victory";
                    CampaignPlay.Record(c,era,run,Reload(s),now);
                }
                Kit.Check(run.Status=="Won" && run.Seats[0].Added.Count==4 && run.Log.Count(l=>l.Key.StartsWith("strike"))==10,"campaign log");
            });
        Test("unsuccessful evacuation carries one penalty through reload",()=>{
            var run=Start();
            CampaignPlay.Log(run,null,"mission1","45167a","Evacuate Survivors");
            var s=Open(Launch(run));
            s.Result="Victory";
            CampaignPlay.Record(c,era,run,s,now);
            s=Reload(Reload(Open(Launch(run))));
            Kit.Check(s.Cards.Values.Count(c=>c.DefinitionId=="45178")==1,"one penalty");
        });
        Test("all 220 MC45 faces are reachable",()=>{
            var faces=c.Definitions.Values.Where(d=>d.PackCode=="aoa" && !(d.Type=="main_scheme" && c.Definitions.ContainsKey(d.Id+"a"))).Select(d=>d.Id).ToArray();
            var missing=faces.Except(c.Supported).ToList();
            Kit.Check(faces.Length==220 && missing.Count==0,$"{faces.Length} faces, {c.Supported.Count} supported, missing {string.Join(",",missing)}");
        });
        foreach(var seats in new[]{2,4})
            Test("all chapters with "+seats+" players",()=>{
                var fuzzer=new Fuzzer(e);
                var coverage=new Fuzzer.Coverage();
                for(var chapter=0;chapter<era.Chapters.Count;chapter++)
                {
                    var run=Start(seats==4);
                    run.ChapterIndex=chapter;
                    var setup=Launch(run,seats);
                    var result=fuzzer.Play(setup,2,coverage,prepare:s=>k.Settle(s));
                    Kit.Check(result.Passed,$"{setup.Scenario} with {seats} seats: {result.Failure}");
                }
            });
        Test("final victory requires professor",()=>{
            var run=Start();
            run.ChapterIndex=4;
            var s=Open(Launch(run));
            var professor=k.Put(s,"32019",Zone.Hand);
            Kit.Check(!e.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,professor)).Accepted,"professor cannot enter");
            s.Result="Victory";
            CampaignPlay.Record(c,era,run,s,now);
            Kit.Check(run.Status=="Lost" && run.LastResult!.Outcome=="lost","professor");
        });
    }
}
