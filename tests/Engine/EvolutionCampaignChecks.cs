using System.Text.Json;
using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class EvolutionCampaignChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        var c=e.Catalog;
        var campaign=CampaignPlay.Load(".").Single(x=>x.Id=="next-evolution");
        var now=DateTime.UnixEpoch;
        CampaignRun Start(bool expert) => CampaignPlay.Start(c,campaign,1,null,expert,1,expert?1:0,now);
        GameSetup Launch(CampaignRun run) => CampaignPlay.Launch(c,campaign,run,"spider-man","spider-man-justice-core","justice",null,new Random(1));
        void Pick(CampaignRun run,string scheme) => CampaignPlay.Decide(run,"scheme"+(run.ChapterIndex+1),1,scheme,now);
        GameState Reload(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Earn(GameState s,string scheme)
        {
            var id=s.Zones[Zone.SideSchemes].Single(x=>s.Cards[x].DefinitionId==scheme);
            s.Queue.Insert(0,new(EffectKind.RemoveThreat,s.Player.IdentityId,id,99));
            s.Acknowledgment=new(NextId(s),"Test","Remove threat",[]);
            s=k.Settle(k.Ack(Reload(s)));
            Kit.Check(s.Cards[id].Zone==Zone.Environments && s.Cards[id].DefinitionId==scheme[..^1]+"b","earned "+scheme);
            return s;
        }
        void Test(string name, Action body) => tests.Add(("C17.9 "+name,()=>{body();return Task.CompletedTask;}));
        Test("All six choices flip, survive reload and reset on retry",()=>
        {
            foreach (var option in Start(false).Choices.Single().Options)
            {
                var run=Start(false);
                Pick(run,option.Value);
                var s=Earn(k.Start(Launch(run)),option.Value);
                var reward=s.Zones[Zone.Environments].Single(c=>s.Cards[c].DefinitionId==option.Cards[1]);
                if (option.Value is not ("40194a" or "40195a"))
                {
                    s=k.Settle(k.Apply(Reload(s),new(CommandKind.UseAbility,s.Player.Id,reward)));
                    Kit.Check(!e.CanUseAbility(s,reward),"one activation");
                }
                s.Result="Defeat";
                CampaignPlay.Record(c,campaign,run,s,now);
                run=JsonSerializer.Deserialize<CampaignRun>(JsonSerializer.Serialize(run))!;
                var retry=k.Start(Launch(run));
                Kit.Check(retry.Zones[Zone.SideSchemes].Any(x=>retry.Cards[x].DefinitionId==option.Value) &&
                    retry.Cards.Values.Count(x=>x.DefinitionId==option.Cards[2])==1,"retry");
            }
        });
        Test("Five staged chapters carry earned and missed schemes, health, damage and exclusions",()=>
        {
            foreach (bool expert in new[]{false,true})
            {
                var run=Start(expert);
                string[] schemes=["40195a","40192a","40190a","40191a","40193a"];
                string[] cards=["40202","40203","40199","40201","40200"];
                for (int chapter=1;chapter<=5;chapter++)
                {
                    Kit.Check(run.Choices.Single().Options.Count==7-chapter,"unused");
                    Pick(run,schemes[chapter-1]);
                    var setup=Launch(run);
                    var s=e.Create("campaign",17,setup:setup);
                    if (chapter>1 && expert) Kit.Check(s.Player.Health==6,"carried health");
                    s=k.Settle(k.Apply(Reload(s),new(CommandKind.Mulligan,s.Player.Id,CardIds:[])),
                        choose:x=>x.Decision!.Options.FirstOrDefault(o=>o.Value is "heal" or "threat" or "pass")?.Value);
                    s=Reload(Reload(s));
                    Kit.Check(cards.Take(chapter).All(code=>s.Cards.Values.Count(c=>c.DefinitionId==code)==1),"encounters "+chapter);
                    if (chapter is 2 or 4 && expert) Kit.Check(s.Counters.GetValueOrDefault("acceleration")>=1,"healed");
                    if (chapter==1)
                    {
                        var routed=s.Zones[Zone.Environments].Single(x=>s.Cards[x].DefinitionId.StartsWith("40081"));
                        foreach (var v in s.Zones[Zone.SetAside].Where(x=>e.Definition(s,x).Type=="villain").Take(3).ToArray())
                        { Move(s,v,Zone.Captured); s.Cards[v].AttachedTo=routed; }
                        k.Put(s,"40079",Zone.Allies);
                    }
                    if (chapter==2)
                    {
                        var excluded=run.Log.Single(l=>l.Key=="routed").Value.Split(',');
                        Kit.Check(!excluded.Contains(e.Definition(s,s.Villain.CardId).Name) && s.Villain.Status.Tough==1,"excluded villains and tough");
                        Kit.Check(excluded.All(name=>s.Cards.Values.Any(card=>e.Definition(s,card.Id).Name==name &&
                            e.Definition(s,card.Id).Type=="minion" && card.Zone!=Zone.Removed)),"matching minions remain");
                    }
                    if (chapter==3) Kit.Check(s.Cards[s.Villain.CardId].Counters["momentum"]==2 &&
                        s.Zones[Zone.DealtEncounter].Count==(expert?2:1),"momentum and deal");
                    if (chapter is 3 or 4)
                        s.Cards[s.Zones[Zone.Allies].Single(x=>s.Cards[x].DefinitionId=="40130")].Damage=1;
                    if (chapter is 4 or 5)
                    {
                        var side=s.Zones[Zone.SideSchemes].Single(x=>s.Cards[x].DefinitionId is "40146" or "40168a");
                        Kit.Check(s.Cards[side].Counters["threat"]>e.Definition(s,side).BaseThreat,"carried threat");
                    }
                    if (chapter!=2) s=Earn(s,schemes[chapter-1]);
                    s.Player.Health=6;
                    if (expert && chapter==5)
                    {
                        var loss=JsonSerializer.Deserialize<CampaignRun>(JsonSerializer.Serialize(run))!;
                        s.Result="Defeat";
                        CampaignPlay.Record(c,campaign,loss,s,now);
                        Kit.Check(loss.Status=="Lost","expert loss");
                    }
                    s.Result="Victory";
                    CampaignPlay.Record(c,campaign,run,s,now);
                    run=JsonSerializer.Deserialize<CampaignRun>(JsonSerializer.Serialize(run))!;
                }
                Kit.Check(run.Status=="Won" && run.Log.Single(x=>x.Key=="scheme2").Value.EndsWith(":missed"),"won");
            }
        });
        Test("Expert survivors carry health and an eliminated teammate pays for rejoining",()=>
        {
            var run=Start(true);
            Pick(run,"40191a");
            GameSetup Duo() => CampaignPlay.Launch(c,campaign,run,[new("spider-man","spider-man-justice-core","justice",null),
                new("hulk","hulk-aggression","aggression",null)],new Random(2));
            var s=k.Start(Duo(),3);
            s.Players[0].Health=4;
            s.Players[1].Eliminated=true;
            s.Players[1].Health=0;
            s.Result="Victory";
            CampaignPlay.Record(c,campaign,run,s,now);
            Kit.Check(run.Seats[1].RemainingHitPoints==0,"defeat logged");
            Pick(run,"40193a");
            s=k.Start(Duo(),4);
            while (s.Phase==Phase.Mulligan)
                s=k.Settle(k.Apply(Reload(s),new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
            Kit.Check(s.Players[0].Health==4 && s.Players[1].Health==s.Players[1].MaxHealth &&
                s.Counters.GetValueOrDefault("acceleration")==1,"one rejoin cost");
        });
        Test("Campaign refuses a deck containing the basic Hope ally",()=>
        {
            var run=Start(false);
            Pick(run,"40192a");
            var deck=new PlayerDeckList("Test","justice",new() { ["40204"]=1 });
            try { CampaignPlay.Launch(c,campaign,run,"spider-man","custom","justice",deck,new Random(1)); }
            catch (RuleViolation) { Kit.Check(CampaignPlay.Pending(run).Count()==0 && run.Choices.Count==1,"choice retained"); return; }
            throw new Exception("Accepted a matching ally");
        });
        Test("Two and four seats play every scenario through a result",()=>
        {
            var fuzzer=new Fuzzer(e);
            var coverage=new Fuzzer.Coverage();
            foreach (var chapter in campaign.Chapters)
            foreach (var players in new[]{2,4})
            {
                SeatSetup[] seats=[new("hulk","hulk-aggression"),new("domino","domino-justice"),new("cable","cable-leadership")];
                var setup=k.Setup("spider-man",chapter.Scenario) with {Seats=seats.Take(players-1).ToList(),Difficulty=players==4?"expert":"standard"};
                var result=fuzzer.Play(setup,2,coverage);
                Kit.Check(result.Passed,$"{chapter.Scenario} {players} seats: {result.Failure}");
            }
        });
        Test("Malice discards cross-seat upgrades attached to a possessed ally",()=>
        {
            var setup=k.Setup("spider-man","rhino") with {Seats=[new("cable","cable-leadership")]};
            var s=e.Create("malice-multiplayer",5,setup:setup);
            while (s.Phase==Phase.Mulligan) s=k.Settle(k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
            s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            var ally=k.Put(s,"01002",Zone.Allies);
            s.CurrentPlayer=1;
            var sidearm=k.Put(s,"40030",Zone.Upgrades);
            s.Cards[sidearm].AttachedTo=ally;
            s.CurrentPlayer=0;
            var malice=k.Put(s,"40199",Zone.Minions);
            s.Cards[malice].Damage=3;
            s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:malice)));
            Kit.Check(s.Cards[ally].Zone==Zone.Minions && s.Cards[sidearm].Zone==Zone.PlayerDiscard,"cross-seat upgrade discarded");
        });
    }
}
