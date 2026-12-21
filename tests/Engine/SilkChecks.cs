using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class SilkChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C22.2 "+name,()=>{run();return Task.CompletedTask;}));
        GameState Stage(bool hero=true)=>k.Start(k.Setup("silk","rhino"),52,hero);
        string Tuck(GameState s,string code)
        {
            var c=k.Put(s,code,Zone.Captured);
            s.Cards[c].AttachedTo=s.Player.IdentityId;
            return c;
        }
        foreach(var attack in new[]{true,false})
        Test(attack?"Stunned cancels Swinging Silk Kick":"Confused cancels Wallcrawl",()=>{
            var s=Stage();
            var held=Tuck(s,"01101");
            var card=k.Put(s,attack?"52003":"52004",Zone.Hand);
            var target=attack?s.Villain.CardId:s.MainScheme.CardId;
            var hp=s.Villain.Health;
            s.MainScheme.Threat=5;
            s.Player.Status.Stunned=s.Player.Status.Confused=1;
            var payment=new List<string>{k.Put(s,"01093",Zone.Hand)};
            if(attack)payment.Add(k.Put(s,"01088",Zone.Hand));
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));
            s=k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:payment));
            Kit.Check(s.Decision==null && s.Villain.Health==hp && s.MainScheme.Threat==5 && s.Cards[held].Zone==Zone.Captured,"No primary or tucked-card effect");
            Kit.Check(s.Player.Status.Stunned==(attack?0:1) && s.Player.Status.Confused==(attack?1:0),"Only matching status removed");
            Kit.Check(payment.Append(card).All(c=>s.Cards[c].Zone==Zone.PlayerDiscard),"Event and payment spent");
        });
        foreach(var amount in new[]{1,3,4})
        Test("Energy Shield variable payment against "+amount+" damage",()=>{
            var s=Stage();
            var shield=k.Put(s,"52018",Zone.Upgrades);
            s.Cards[shield].AttachedTo=s.Player.IdentityId;
            var energy=k.Put(s,"01088",Zone.Hand);
            var single=k.Put(s,"01093",Zone.Hand);
            var mental=k.Put(s,"01089",Zone.Hand);
            var hp=s.Player.Health;
            s=e.BeginAttack(s,s.Villain.CardId,amount);
            var pay=new Command(CommandKind.Interrupt,s.Player.Id,shield,DecisionId:s.Window!.Id,CardIds:[energy]);
            if(amount==1)k.Reject(s,pay with {CardIds=[energy,mental]});
            s=k.Apply(s,amount==4?pay with {CardIds=[energy,single]}:pay);
            Kit.Check(s.Window==null || !e.InterruptOptions(s).Contains(shield),"Only one interrupt per damage instance");
            s=k.Settle(s);
            Kit.Check(s.Player.Health==hp-(amount==1?0:1) && s.Cards[energy].Zone==Zone.PlayerDiscard,"Count each energy and cap prevention at incoming damage");
        });
        Test("Silk Sense tucks a defeated minion",()=>{
            var s=Stage();
            var m=k.Put(s,"01110",Zone.Minions);
            s.Cards[m].Damage=e.HitPoints(s,m)-1;
            s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:m)),_=>"tuck");
            Kit.Check(s.Cards[m].Zone==Zone.Captured && s.Cards[m].AttachedTo==s.Player.IdentityId && e.HeldFaceUp(s,m),"Faceup capture");
        });
        Test("Cindy spends a tucked card once per round",()=>{
            var s=Stage(false);
            var held=Tuck(s,"01110");
            var hand=s.Zones[Zone.Hand].Count;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId)));
            Kit.Check(s.Zones[Zone.Hand].Count==hand+2 && s.Cards[held].Zone==Zone.EncounterDiscard,"Draw two");
            Tuck(s,"01110");
            Kit.Check(!e.CanUseAbility(s,s.Player.IdentityId),"Limit once");
        });
        Test("Spider Claws counts matching cards and pierces tough",()=>{
            var s=Stage();
            var claws=k.Put(s,"52011",Zone.Upgrades);
            Tuck(s,"01101");
            var target=s.Villain.CardId;
            var hp=s.Villain.Health;
            var power=e.Value(s,s.Player.IdentityId,Stat.Attack);
            s.Villain.Status.Tough=1;
            s=k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:target));
            s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.Interrupt,s.Player.Id,claws,DecisionId:s.Window!.Id)));
            Kit.Check(s.Villain.Health==hp-power-1 && !s.Cards[claws].Ready,"Piercing and bonus");
        });
        Test("Eidetic Memory swaps a matching reveal",()=>{
            var s=Stage();
            var upgrade=k.Put(s,"52008",Zone.Upgrades);
            var replacement=Tuck(s,"01110");
            var incoming=k.Put(s,"01111",Zone.EncounterDeck);
            s=e.RevealEncounter(s,incoming);
            while(s.Acknowledgment!=null)s=k.Ack(s);
            Kit.Check(e.InterruptOptions(s).Contains(upgrade),"Matching reveal");
            s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.Interrupt,s.Player.Id,upgrade,DecisionId:s.Window!.Id)));
            Kit.Check(!s.Cards[upgrade].Ready && s.Cards[replacement].Zone==Zone.Minions && s.Cards[incoming].Zone==Zone.Captured,"Swap");
        });
        Test("Organic Webbing spends a tucked card and grants Aerial",()=>{
            var s=Stage();
            var web=k.Put(s,"52009",Zone.Upgrades);
            var held=Tuck(s,"01110");
            Exhaust(s,s.Player.IdentityId);
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,web)));
            Kit.Check(s.Cards[web].Ready==false && s.Cards[s.Player.IdentityId].Ready &&
                s.Cards[held].Zone==Zone.EncounterDiscard && e.HasTrait(s,s.Player.IdentityId,"Aerial"),"Ready, Aerial and cost");
        });
        Test("Fifth tuck discards the chosen card",()=>{
            var s=Stage();
            var first=Tuck(s,"01101");
            foreach(var code in new[]{"01102","01103","01104"})Tuck(s,code);
            var m=k.Put(s,"01110",Zone.Minions);
            s.Cards[m].Damage=e.HitPoints(s,m)-1;
            s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:m)),
                x=>x.Decision!.Options.Any(o=>o.Value=="tuck")?"tuck":first);
            Kit.Check(s.Cards[first].Zone==Zone.EncounterDiscard && s.Cards[m].Zone==Zone.Captured &&
                s.Zones[Zone.Captured].Count==4,"Choice at limit");
        });
        Test("Eidetic Memory rejects a different set",()=>{
            var s=Stage();
            var memory=k.Put(s,"52008",Zone.Upgrades);
            Tuck(s,"01110");
            s=e.RevealEncounter(s,k.Find(s,"01101"));
            while(s.Acknowledgment!=null)s=k.Ack(s);
            Kit.Check(!e.InterruptOptions(s).Contains(memory),"Bomb Scare cannot swap with Rhino");
        });
        Test("Growing Strong reveals Atlas",()=>{
            var s=k.Start(k.Setup("silk","rhino") with {Modules=["growing_strong"]},52,true);
            var atlas=k.Find(s,"52035");
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"52037")));
            Kit.Check(s.Cards[atlas].Zone==Zone.Minions,"Atlas revealed");
            var hp=e.HitPoints(s,atlas);
            s.Cards[atlas].Counters["growth"]=3;
            Kit.Check(e.HitPoints(s,atlas)==hp+6,"Hit points per growth");
        });
        Test("Grow Invulnerable loses at ten counters",()=>{
            var s=k.Start(k.Setup("silk","rhino") with {Modules=["growing_strong"]},52,true);
            var atlas=k.Put(s,"52035",Zone.Minions);
            s.Cards[atlas].Counters["growth"]=10;
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"52036")));
            Kit.Check(s.Phase==Phase.GameOver && s.Result=="Defeat","Ten growth counters");
        });
        Test("Get the Scoop exhausts Cindy and tucks one of two",()=>{
            var s=Stage(false);
            var scheme=k.Put(s,"52005",Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"]=2;
            var top=s.Zones[Zone.EncounterDeck].Take(2).ToList();
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,scheme)),_=>top[1]);
            Kit.Check(!s.Cards[s.Player.IdentityId].Ready && s.Cards[top[1]].AttachedTo==s.Player.IdentityId &&
                s.Zones[Zone.EncounterDeck][0]==top[0],"Choose second card, preserve top");
        });
        Test("Hunting the Spider-Bride damages Cindy when spent",()=>{
            var s=Stage(false);
            var hunt=Tuck(s,"52031");
            var hp=s.Player.Health;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId)));
            Kit.Check(s.Cards[hunt].Zone==Zone.EncounterDiscard && s.Player.Health==hp-2,"Forced damage");
        });
        Test("Atlas starts in Thunderbolts",()=>{
            var s=k.Start(k.Setup("maria-hill","thunderbolts") with {Modules=["gravitational_pull","growing_strong"]},52,true);
            Kit.Check(s.Cards[k.Find(s,"52035")].Zone==Zone.Minions,"Atlas");
        });
    }
}
