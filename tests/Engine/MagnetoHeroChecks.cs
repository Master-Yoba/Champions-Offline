using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class MagnetoHeroChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action body)=>tests.Add(("C20.4 "+name,()=>{body();return Task.CompletedTask;}));
        GameState Start()=>k.Start(e.Catalog.FirstSetup((h,_)=>h=="magneto","rhino")!,hero:true);
        GameState Play(GameState s,string code,string? target=null,params string[] resources)
        {
            k.ClearHand(s);
            var card=k.Put(s,code,Zone.Hand);
            var pay=resources.Select(c=>k.Put(s,c,Zone.Hand)).ToList();
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));
            return k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:pay));
        }
        Test("White Queen removes one held or active status from a Steady character",()=>{
            foreach(var stun in new[]{true,false})
            foreach(var count in new[]{1,2})
            {
                var s=Start();
                var m=k.Put(s,"49028",Zone.Minions);
                var status=s.Cards[m].Status;
                if(stun) {status.Stunned=count-1;status.HeldStun=1;}
                else {status.Confused=count-1;status.HeldConfuse=1;}
                s=k.Settle(Play(s,"49021",null,"49024","49004"),g=>g.Decision!.Options.First(o=>o.Value!="pass").Value);
                status=s.Cards[m].Status;
                Kit.Check(status.StunCards+status.ConfuseCards==count-1 && status.Stunned+status.Confused==0,"single status discard");
            }
        });
        Test("Collector redirects Missile's discard without cancelling its damage",()=>{
            var s=k.Start(e.Catalog.FirstSetup((h,_)=>h=="magneto","collector-infiltrate")!,hero:true);
            var m=k.Put(s,"01101",Zone.Minions);
            s.Cards[k.Put(s,"49007",Zone.Upgrades)].AttachedTo=m;
            var hp=s.Villain.Health;
            s=k.Settle(Play(s,"49010",m,"01087"));
            Kit.Check(s.Cards[m].Zone==Zone.Collection && s.Villain.Health==hp-5 && s.Villain.Status.Stunned==1,"redirected discard");
        });

        Test("Magnetic Pull counts the found card and Old Grievances damages once per discard",()=>{
            var s=Start();
            var me=s.Player.IdentityId;
            var hp=s.Player.Health;
            k.Put(s,"49027",Zone.Supports);
            var magnetic=k.Top(s,Zone.PlayerDeck,"49011");
            var other=k.Top(s,Zone.PlayerDeck,"49024");
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,me)));
            Kit.Check(s.Player.Health==hp-2 && s.Zones[Zone.PlayerDiscard].Contains(other) &&
                s.Zones[Zone.Hand].Contains(magnetic) && !e.CanUseAbility(s,me),"pull");
        });
        Test("A failed Pull resets the deck once without a Cape ready",()=>{
            var s=Start();
            var me=s.Player.IdentityId;
            s.Cards[me].Ready=false;
            k.Put(s,"49005",Zone.Upgrades);
            foreach(var c in s.Zones[Zone.PlayerDeck].ToArray()) Move(s,c,Zone.PlayerDiscard);
            k.Top(s,Zone.PlayerDeck,"49025");
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,me));
            s=k.Settle(e.Restore(e.Checkpoint(s)),x=>x.Decision!.Options[0].Value);
            Kit.Check(!s.Cards[me].Ready && s.Zones[Zone.PlayerDeck].Count>0 && s.Zones[Zone.DealtEncounter].Count==1,"failed pull");
        });
        Test("Wrapped minions are blank and cannot activate, then Missile discards before targeting",()=>{
            var s=Start();
            var m=k.Put(s,"49040",Zone.Minions);
            var wrap=k.Put(s,"49007",Zone.Upgrades);
            s.Cards[wrap].AttachedTo=m;
            Kit.Check(GameEngine.TextBlanked(s,m) && !e.HasKeyword(s,m,Keyword.Guard),"blanking");
            var hp=s.Player.Health;
            s=k.Settle(e.ActivateEnemy(s,m,true));
            Kit.Check(s.Player.Health==hp,"activation");
            var villain=s.Villain.Health;
            s=k.Settle(Play(s,"49010",m,"01087"));
            Kit.Check(s.Cards[m].Zone==Zone.EncounterDiscard && s.Cards[wrap].Zone==Zone.PlayerDiscard &&
                s.Villain.Health==villain-5 && s.Villain.Status.Stunned==1,"Missile");
        });
        Test("Face the Past finds Exodus and blocks only hero attacks against villains",()=>{
            var s=Start();
            s.Cards[s.Player.IdentityId].Ready=false;
            s=k.Settle(Play(s,"49022"));
            var nemesis=k.Find(s,"49028");
            Kit.Check(s.Zones[Zone.Minions].Contains(nemesis) && s.Cards[s.Player.IdentityId].Ready &&
                s.Zones[Zone.Hand].Count==3 && s.Zones[Zone.Removed].Any(c=>s.Cards[c].DefinitionId=="49022"),"nemesis reward");
            Kit.Check(!e.EnemyTargets(s,true).Contains(s.Villain.CardId) && e.EnemyTargets(s,true).Contains(nemesis) &&
                e.EnemyTargets(s,true,byAlly:true).Contains(s.Villain.CardId),"attack lock");
        });
        Test("Children of the Atom grants team traits only while controlled",()=>{
            var s=Start();
            var support=k.Put(s,"49037",Zone.Supports);
            var ally=k.Put(s,"49012",Zone.Allies);
            Kit.Check(e.HasTrait(s,ally,"X-Force") && e.HasTrait(s,s.Player.IdentityId,"X-Factor"),"shared traits");
            Move(s,support,Zone.PlayerDiscard);
            Kit.Check(!e.HasTrait(s,ally,"X-Force") && !e.HasTrait(s,s.Player.IdentityId,"X-Factor"),"stale traits");
        });
        Test("Shaw takes a facedown boost and resists repeat attacks even when Tough stops the first",()=>{
            var s=Start();
            var shaw=k.Put(s,"49038",Zone.Minions);
            s.Cards[shaw].Status.Tough=1;
            s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:shaw)));
            Kit.Check(!e.EnemyTargets(s,true).Contains(shaw) && e.EnemyTargets(s).Contains(shaw) &&
                s.Zones[Zone.Boost].Any(c=>s.Cards[c].AttachedTo==shaw),"Shaw response");
        });
        foreach(var count in new[]{2,4})
        Test($"{count} seats select distinct linked allies and pass Crazy Gang schemers",()=>{
            var seats=new SeatSetup[]{new("jubilee","jubilee-justice"),new("nightcrawler","nightcrawler-protection"),new("iceman","iceman-aggression")};
            var setup=new GameSetup("magneto","magneto-leadership","rhino","standard",["crazy_gang"],Seats:[..seats.Take(count-1)]);
            var s=e.Create("linked",7,setup:setup);
            while(s.Phase==Phase.Mulligan) s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            var m=k.Put(s,"48035",Zone.Minions);
            k.Put(s,"48033",Zone.SideSchemes);
            s=k.Settle(e.ActivateEnemy(s,m,false));
            Kit.Check(s.Cards[m].Zone==Zone.DealtEncounter && s.Cards[m].AssignedTo==s.Players[1].Id,"pass");
            s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            var linked=s.Zones[Zone.SetAside].Where(c=>e.Definition(s,c).Rules.Has(Keyword.Linked)).ToList();
            Kit.Check(linked.Count==4,"setup");
            var scheme=k.Put(s,"49020",Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"]=1;
            s=k.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:scheme));
            s=k.Settle(e.Restore(e.Checkpoint(s)));
            for(int i=0;i<count;i++) Kit.Check(s.ZonesOf(i)[Zone.Hand].Count(linked.Contains)==1,"missing linked ally at seat "+i);
        });
    }
}
