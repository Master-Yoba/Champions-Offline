using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class FalconChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C22.3 "+name,()=>{run();return Task.CompletedTask;}));
        GameState Stage()=>k.Start(k.Setup("falcon","rhino"),53,true);
        foreach(var seats in Enumerable.Range(1,4))
        Test("Per-player costs with "+seats+" seats",()=>{
            SeatSetup[] companions=[new("she-hulk","she-hulk-aggression-core"),new("captain-marvel","captain-marvel-leadership-core"),new("black-panther","black-panther-protection-core")];
            var setup=k.Setup("falcon","rhino") with {Seats=companions.Take(seats-1).ToList()};
            var s=e.Create("falcon",53,setup:setup);
            while(s.Phase==Phase.Mulligan)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            var fire=k.Put(s,"53011",Zone.Hand);
            var diversity=k.Put(s,"53019",Zone.Hand);
            Kit.Check(e.Cost(s,fire)==seats && e.Cost(s,diversity)==2*seats && e.AllianceHelpers(s,diversity).Count==seats-1,"Scaled costs and Alliance");
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,fire));
            var restored=e.Restore(e.Checkpoint(s));
            Kit.Check(restored.Payment?.Cost==seats,"Payment checkpoint");
            s=k.Apply(restored,new(CommandKind.CancelPayment,s.Player.Id));
            if(seats>1)s.Players[^1].Eliminated=true;
            Kit.Check(e.Cost(s,fire)==seats && e.Cost(s,diversity)==2*seats,"Starting count survives elimination");
            s.LastingEffects.Add(new(LastingKind.CostReduction,fire,1,Expiry.NextPaidCard));
            Kit.Check(e.Cost(s,fire)==seats-1,"Reduction after multiplier");
        });
        Test("Redwing cannot use a visible zero and can use a hidden zero",()=>{
            var s=Stage();
            var bird=k.Put(s,"53002",Zone.Allies);
            var deck=s.Zones[Zone.EncounterDeck];
            var zero=deck.First(c=>e.Definition(s,c).Boost==0 && !e.Definition(s,c).BoostStar);
            deck.Remove(zero);deck.Insert(0,zero);
            Kit.Check(GameEngine.VisibleEncounterTop(s)==zero && !e.CanUseAbility(s,bird),"Visible zero");
            s.Cards[s.Player.IdentityId].Counters["blank-until-villain-phase"]=1;
            Kit.Check(!GameEngine.EncounterTopVisible(s) && e.CanUseAbility(s,bird),"Hidden zero");
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,bird)));
            Kit.Check(s.Cards[bird].Zone==Zone.Hand && s.Cards[zero].Zone==Zone.EncounterDiscard,"Pay both costs");
        });
        Test("Aerial Recon deals before adding a counter",()=>{
            var s=Stage();
            var recon=k.Put(s,"53009",Zone.Upgrades);
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,recon)));
            Kit.Check(s.Zones[Zone.DealtEncounter].Count==1 && s.Cards[recon].Counters["recon"]==1 && !s.Cards[recon].Ready,"Deal and counter");
            var deck=s.Zones[Zone.EncounterDeck].Count;
            s.Queue.Insert(0,new(EffectKind.DealEncounters,s.Player.IdentityId,s.Player.Id));
            s.Acknowledgment=new(NextId(s),"Test","Deal",[]);
            s=k.Settle(k.Ack(s),_=>recon);
            Kit.Check(s.Cards[recon].Counters["recon"]==0 && s.Zones[Zone.EncounterDeck].Count==deck,"Prevent before drawing");
        });
        Test("Aerial Recon preserves Cruel Intentions deal order and controller",()=>{
            var setup=GameSetup.Default with {Seats=[new("falcon","falcon-leadership")]};
            var s=e.Create("recon",53,setup:setup);
            while(s.Phase==Phase.Mulligan)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            var recon=AsPlayer(s,1,()=>k.Put(s,"53009",Zone.Upgrades));
            s.Cards[recon].Counters["recon"]=1;
            var cruel=k.Put(s,"24029",Zone.Resolving);
            var top=s.Zones[Zone.EncounterDeck].Take(3).ToArray();
            s.Queue.Insert(0,new(EffectKind.WhenRevealed,cruel));
            s.Acknowledgment=new(NextId(s),"Test","Deal",[]);
            s=k.Ack(s);
            Kit.Check(s.Decision?.OwnerId==s.Players[1].Id && s.CurrentPlayer==1,"Falcon decides for the first player");
            Kit.Check(s.Zones[Zone.EncounterDeck][0]==top[0],"Boost waits for both deals");
            var saved=e.Checkpoint(s);
            s=k.Settle(e.Restore(saved));
            Kit.Check(s.Cards[top[0]].AssignedTo==s.Players[0].Id && s.Cards[top[1]].AssignedTo==s.Players[1].Id &&
                s.Cards[top[2]].Zone==Zone.Boost && s.CurrentPlayer==0,"Pass preserves order and returns to first player");
            s=k.Settle(k.Choose(e.Restore(saved),recon));
            Kit.Check(s.Cards[top[0]].AssignedTo==s.Players[1].Id && s.Cards[top[1]].Zone==Zone.Boost &&
                s.Cards[recon].Counters["recon"]==0 && s.CurrentPlayer==0,"Prevent first deal only");
        });
        Test("Aerial Recon can prevent The Raft dealing a selected prisoner",()=>{
            var s=Stage();
            var recon=k.Put(s,"53009",Zone.Upgrades);
            s.Cards[recon].Counters["recon"]=1;
            var raft=k.Put(s,"51018",Zone.Supports);
            var held=new[]{"01110","01121","01103","01132"}.Select(code=>k.Put(s,code,Zone.Captured)).ToArray();
            foreach(var c in held)s.Cards[c].AttachedTo=raft;
            s.Queue.Insert(0,new(EffectKind.Chosen,raft,Detail:"deal"));
            s.Acknowledgment=new(NextId(s),"Test","Deal",[]);
            s=k.Ack(s);
            var saved=e.Checkpoint(s);
            var selected=s.Decision!.Options.Single(o=>o.Value=="pass").Effects!.Single().SelectedEncounter!;
            s=k.Settle(k.Choose(e.Restore(saved),recon));
            Kit.Check(held.All(c=>s.Cards[c].Zone==Zone.Captured && s.Cards[c].AttachedTo==raft),"Prevention keeps prisoners tucked");
            s=k.Settle(e.Restore(saved));
            Kit.Check(s.Cards[selected].Zone==Zone.DealtEncounter && s.Cards[selected].AttachedTo==null,"Pass deals the selected prisoner");
        });
        Test("Bird of Prey resolves before Eagle-Eyed",()=>{
            var s=Stage();
            var card=k.Put(s,"53003",Zone.Hand);
            var payment=k.Put(s,"53025",Zone.Hand);
            var hp=s.Villain.Health;
            var top=s.Zones[Zone.EncounterDeck][0];
            var d=e.Definition(s,top);
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,s.Villain.CardId));
            s=k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,s.Villain.CardId,CardIds:[payment]));
            Kit.Check(s.Decision?.SourceId==card && s.Zones[Zone.EncounterDeck][0]==top,"Event choice first");
            var choice=s.Decision!.Options.Single(o=>o.Value=="discard");
            s=k.Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision.Id,ChoiceId:choice.Id));
            while(s.Acknowledgment!=null)s=k.Ack(s);
            Kit.Check(s.Villain.Health==hp-4-d.Boost-(d.BoostStar?1:0) && e.InterruptOptions(s).Contains(s.Player.IdentityId),"Bonus before identity");
        });
        Test("Falcon ally matches Sam Wilson but not Joaquin Torres",()=>{
            var s=Stage();
            var ally=k.Put(s,"03011",Zone.Hand);
            Kit.Check(!e.CanPlay(s,ally,out _,true),"Sam matches the identity");
            var other=k.Put(s,"29015",Zone.Hand);
            Kit.Check(e.CanPlay(s,other,out _,true),"Different Falcon");
        });
        Test("Alliance accepts another seat's contribution",()=>{
            var s=e.CreateSandbox("diversity",new("test","test","",new("falcon","rhino",Seats:["she-hulk"]),Hand:["53019","53025"]));
            var eventId=s.Zones[Zone.Hand].First(c=>s.Cards[c].DefinitionId=="53019");
            var own=k.Find(s,"53025");
            var helper=AsPlayer(s,1,()=>k.Put(s,"01089",Zone.Hand));
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,eventId));
            Kit.Check(s.Payment?.Cost==4,"Cost");
            s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,eventId,CardIds:[own,helper])));
            Kit.Check(s.ZonesOf(1)[Zone.PlayerDiscard].Contains(helper) && s.Zones[Zone.PlayerDiscard].Contains(own),"Each owner pays");
        });
        Test("Shield returns from play to deal four damage",()=>{
            var s=Stage();
            var title=k.Put(s,"53023",Zone.Upgrades);
            var shield=k.Put(s,"53034",Zone.Upgrades);
            var payment=k.Put(s,"53003",Zone.Hand);
            var hp=s.Villain.Health;
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,title));
            s=k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,title,CardIds:[payment])),_=>s.Villain.CardId);
            Kit.Check(s.Cards[shield].Zone==Zone.Hand && !s.Cards[title].Ready && s.Villain.Health==hp-4,"Find in play");
        });
        Test("Wingman prevents consequential damage to another Aerial ally",()=>{
            var s=Stage();
            var host=k.Put(s,"53015",Zone.Allies);
            var ally=k.Put(s,"53016",Zone.Allies);
            var wing=k.Put(s,"53024",Zone.Upgrades);
            s.Cards[wing].AttachedTo=host;
            s.Queue.Insert(0,new(EffectKind.Consequence,ally,Amount:1));
            s.Acknowledgment=new(NextId(s),"Test","Consequence",[]);
            s=k.Settle(k.Ack(s),_=>wing);
            Kit.Check(s.Cards[ally].Damage==0 && !s.Cards[host].Ready,"Exhaust only the other ally");
        });
        Test("Title sets aside the Shield",()=>{
            var s=Stage();
            Kit.Check(s.Zones[Zone.SetAside].Count(c=>s.Cards[c].DefinitionId=="53034")==1,"One linked Shield");
        });
        Test("Techno reveals Fixer and Jet Pack prevents three damage",()=>{
            var s=k.Start(k.Setup("falcon","rhino") with {Modules=["techno"]},53,true);
            var fixer=k.Find(s,"53038");
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"53042")));
            Kit.Check(s.Cards[fixer].Zone==Zone.Minions,"Fixer revealed");
            var pack=k.Find(s,"53039");
            s=k.Settle(e.RevealEncounter(s,pack));
            Kit.Check(s.Cards[pack].AttachedTo==fixer && e.HasTrait(s,fixer,"Aerial"),"Aerial");
            s.Queue.Insert(0,new(EffectKind.Damage,s.Player.IdentityId,fixer,3,Detail:"damage"));
            s.Acknowledgment=new(NextId(s),"Test","Deal",[]);
            s=k.Settle(k.Ack(s));
            Kit.Check(s.Cards[fixer].Damage==0 && s.Cards[pack].Zone==Zone.EncounterDiscard,"Jet Pack");
        });
        Test("Fixer starts in Thunderbolts",()=>{
            var s=k.Start(k.Setup("maria-hill","thunderbolts") with {Modules=["gravitational_pull","techno"]},53,true);
            Kit.Check(s.Cards[k.Find(s,"53038")].Zone==Zone.Minions,"Fixer");
        });
        Test("Spectrum tucks a support used for payment",()=>{
            var s=Stage();
            var ally=k.Put(s,"53018",Zone.Hand);
            var source=k.Put(s,"08023",Zone.Supports);
            var cards=new List<string>{k.Put(s,"53025",Zone.Hand),k.Put(s,"53026",Zone.Hand)};
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,ally));
            s=k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,ally,CardIds:cards,ResourceAbilityIds:[source])),g=>g.Decision!.Options.Any(o=>o.Value==source)?source:null);
            Kit.Check(s.Cards[source].Zone==Zone.Captured&&s.Cards[source].AttachedTo==ally,"Used support tucked");
        });
        Test("Soup Kitchen discounts the next matching card across seats",()=>{
            var setup=k.Setup("falcon","rhino") with {Seats=[new("she-hulk","she-hulk-aggression-core")]};
            var s=e.Create("kitchen",53,setup:setup);
            while(s.Phase==Phase.Mulligan)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            var kitchen=k.Put(s,"53007",Zone.Supports);
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,kitchen)));
            AsPlayer(s,1,()=>{
                var ally=k.Put(s,"01084",Zone.Hand);
                Kit.Check(e.Cost(s,ally)==e.Definition(s,ally).Cost-2,"Shared discount");
            });
        });
    }
}
