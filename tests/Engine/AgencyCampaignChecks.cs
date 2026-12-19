using MarvelChampions.Local.Engine;
using System.Text.Json;

static class AgencyCampaignChecks
{
    internal static void Register(GameEngine engine,List<(string Name,Func<Task> Run)> tests)
    {
        var catalog=engine.Catalog;
        var definition=CampaignPlay.Load(".").Single(c=>c.Id=="agents-of-shield");
        var kit=new Kit(engine);
        var now=DateTime.UnixEpoch;
        CampaignLaunchSeat[] seats=[new("spider-man","spider-man-justice-core","justice",null),new("she-hulk","she-hulk-aggression-core","aggression",null),
            new("maria-hill","maria-hill-leadership","leadership",null),new("nick-fury","nick-fury-justice","justice",null)];
        foreach(var expert in new[]{false,true})
        foreach(var count in new[]{1,2,4})
        tests.Add(($"C21.9 five chapters, expert {expert}, {count} seats",()=>{
            var run=CampaignPlay.Start(catalog,definition,7,"Agency",expert,1,expert?1:0,now);
            GameSetup Launch()=>CampaignPlay.Launch(catalog,definition,run,seats[..count],new Random(7));
            for(int chapter=1;chapter<=5;chapter++)
            {
                run=JsonSerializer.Deserialize<CampaignRun>(JsonSerializer.Serialize(run))!;
                var setup=Launch();
                var s=engine.Create("agency",11,setup:setup);
                Kit.Check(engine.Checkpoint(s)==engine.Checkpoint(engine.Create("agency",11,setup:setup)),"Deterministic setup");
                var members=s.Cards.Values.Where(c=>c.DefinitionId is "50181a" or "50182a" or "50183a" or "50181b" or "50182b" or "50183b").OrderBy(c=>c.DefinitionId).ToArray();
                Kit.Check(members.Length==3 && members.All(c=>c.Zone is Zone.Environments or Zone.Attachments),"Board setup");
                if(chapter>1)Kit.Check(members[0].Zone==Zone.Attachments && members[1].Counters["secret"]==0,"Betrayal and secret carryover");
                s=kit.Settle(engine.Restore(engine.Checkpoint(s)));
                while(s.Phase==Phase.Mulligan)s=kit.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
                s=kit.Settle(engine.Restore(engine.Checkpoint(s)));
                if(expert && chapter>1 && count>1) Kit.Check(s.Players[1].Health>0,"Recovered eliminated seat");
                if(chapter==5)
                {
                    Kit.Check(s.Evidence?.RuledOut.Count==4 && s.Evidence.Remaining.Count==2,"Four earned clues");
                    Kit.Check(s.Cards.Values.Count(c=>c.DefinitionId=="50113")==catalog.Definitions["50113"].Quantity,"Adaptoids added once");
                    var retry=JsonSerializer.Deserialize<CampaignRun>(JsonSerializer.Serialize(run))!;
                    s.Result="Defeat";
                    var loss=CampaignPlay.Record(catalog,definition,retry,s,now);
                    Kit.Check(loss.Outcome==(expert?"lost":"replay"),"Final loss");
                    if(!expert)
                    {
                        var replay=engine.Create("retry",11,setup:CampaignPlay.Launch(catalog,definition,retry,seats[..count],new Random(3)));
                        Kit.Check(replay.Evidence!.RuledOut.Count==4 && !replay.Evidence.Sealed.Intersect(replay.Evidence.RuledOut).Any(),"Fresh envelopes");
                    }
                    foreach(var code in s.Evidence!.Sealed)s.Counters["guess:"+code]=1;
                }
                if(chapter==1)
                {
                    var first=s.Cards[members[0].Id];
                    s.Cards[first.Id]=first with{DefinitionId="50181b"};
                    Operations.Move(s,first.Id,Zone.Attachments);
                    s.Cards[first.Id].AttachedTo=s.Villain.CardId;
                }
                s.Cards[members[1].Id].Counters["secret"]=0;
                if(count>1 && expert && chapter==1)s.Players[1].Eliminated=true;
                s.Result="Victory";
                CampaignPlay.Record(catalog,definition,run,s,now);
                using var dossier=JsonDocument.Parse(run.Log.Single(l=>l.Key.EndsWith("Dossier")).Value);
                Kit.Check(dossier.RootElement.GetProperty("History").GetArrayLength()==chapter &&
                    dossier.RootElement.GetProperty("Revealed").GetBoolean()==(chapter==5),"Dossier visibility");
            }
            Kit.Check(run.Status=="Won","Campaign complete");
            return Task.CompletedTask;
        }));
    }
}
