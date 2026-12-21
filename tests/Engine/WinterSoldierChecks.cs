using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class WinterSoldierChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C22.4 rules "+name,()=>{run();return Task.CompletedTask;}));
        GameState Stage(bool hero=true)=>k.Start(k.Setup("winter-soldier","rhino"),54,hero);
        GameState Play(GameState s,string id,string[] pay,string? target=null)
        {
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,target));
            return k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,id,target,CardIds:pay.ToList()));
        }
        Test("Arm Block prevents damage taken while Sonic Boom sees damage dealt",()=>{
            var s=Stage();
            var block=k.Put(s,"54004",Zone.Hand);
            var arm=k.Put(s,"54002",Zone.Upgrades);
            var hp=s.Player.Health;
            var villain=s.Villain.Health;
            k.Top(s,Zone.EncounterDeck,"01123");
            s.Queue.Insert(0,new(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
            s.Acknowledgment=new(NextId(s),"Test","Attack",[]);
            while(s.Acknowledgment!=null)s=k.Ack(s);
            Kit.Check(s.Window?.Kind==WindowKind.AttackInitiated&&e.InterruptOptions(s).Contains(block),"Arm Block offered");
            s=k.Settle(k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,block,DecisionId:s.Window!.Id,ResourceAbilityIds:[arm])));
            Kit.Check(s.Player.Health==hp&&!s.Cards[s.Player.IdentityId].Ready&&!s.Cards[arm].Ready&&s.Villain.Health==villain-4,"Prevention and boost");
        });
        Test("Bucky retrieves the Arm from discard",()=>{
            var s=Stage(false);
            var arm=k.Put(s,"54002",Zone.PlayerDiscard);
            var payment=k.Put(s,"54011",Zone.Hand);
            var hero=s.Player.IdentityId;
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,hero));
            s=k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,hero,CardIds:[payment])));
            Kit.Check(s.Cards[arm].Zone==Zone.Upgrades&&s.Cards[hero].Ready&&s.Cards[payment].Zone==Zone.PlayerDiscard,"Search");
        });
        Test("Winter Armor and Mask grant steady, hit points and Spy",()=>{
            var s=Stage();
            var hp=s.Player.MaxHealth;
            s=k.Settle(Play(s,k.Put(s,"54009",Zone.Hand),[k.Put(s,"54024",Zone.Hand)]));
            s=k.Settle(Play(s,k.Put(s,"54010",Zone.Hand),[k.Put(s,"54011",Zone.Hand)]));
            Kit.Check(s.Player.MaxHealth==hp+3&&e.HasKeyword(s,s.Player.IdentityId,Keyword.Steady)&&e.HasTrait(s,s.Player.IdentityId,"Spy"),"Armor and Mask");
        });
        Test("Sidearm targets a SHIELD character once",()=>{
            var s=Stage();
            var sidearm=k.Put(s,"54020",Zone.Hand);
            var other=k.Put(s,"54020",Zone.Hand);
            s=k.Settle(Play(s,sidearm,[k.Put(s,"54024",Zone.Hand)],s.Player.IdentityId));
            Kit.Check(s.Cards[sidearm].Counters["ammo"]==3&&!e.PlayTargets(s,other).Contains(s.Player.IdentityId),"Ammo and limit");
        });
        Test("Slippery Conditions exhausts an entering ally",()=>{
            var s=Stage();
            k.Put(s,"54036",Zone.SideSchemes);
            s=k.Settle(Play(s,k.Put(s,"54003",Zone.Hand),[k.Put(s,"54024",Zone.Hand),k.Put(s,"54011",Zone.Hand)]));
            Kit.Check(!s.Cards[s.Zones[Zone.Allies].Single()].Ready,"Exhaust");
        });
        Test("Cancel retains the Arm and restores a paid punch",()=>{
            var s=Stage();
            var arm=k.Put(s,"54002",Zone.Upgrades);
            var card=k.Put(s,"54005",Zone.Hand);
            var energy=k.Put(s,"54024",Zone.Hand);
            var hp=s.Villain.Health;
            Kit.Check(!e.ResourceAbilities(s,energy).Any(a=>a.Id==arm),"Attack events only");
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            s=k.Apply(s,new(CommandKind.CancelPayment,s.Player.Id));
            Kit.Check(s.Cards[arm].Ready&&s.Cards[card].Counters.Count==0,"Cancellation");
            s=k.Settle(Play(s,card,[energy,arm],s.Villain.CardId));
            Kit.Check(hp-s.Villain.Health==8&&!s.Cards[arm].Ready&&!s.Cards[card].Counters.ContainsKey("event:attack-resource"),"Paid once");
        });
        Test("Man on the Wall reduces a punch with Guard and overkill",()=>{
            var s=Stage();
            var wall=k.Put(s,"54019",Zone.Upgrades);
            var arm=k.Put(s,"54002",Zone.Upgrades);
            var card=k.Put(s,"54005",Zone.Hand);
            var minion=k.Put(s,"54031",Zone.Minions);
            var hp=s.Villain.Health;
            Kit.Check(!e.EnemyTargets(s,true).Contains(s.Villain.CardId),"Guard");
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,wall)));
            Kit.Check(e.Cost(s,card)==2,"One minion");
            s=k.Settle(Play(s,card,[arm,k.Put(s,"54011",Zone.Hand)],minion));
            Kit.Check(s.Cards[minion].Zone==Zone.EncounterDiscard&&hp-s.Villain.Health==8-e.HitPoints(s,minion),"Excess damage");
        });
        Test("Electrical Discharge spends energy and stuns",()=>{
            var s=Stage();
            var hp=s.Villain.Health;
            s=k.Settle(Play(s,k.Put(s,"54006",Zone.Hand),[k.Put(s,"54024",Zone.Hand)],s.Villain.CardId));
            Kit.Check(hp-s.Villain.Health==4&&s.Villain.Status.Stunned==1,"Energy");
        });
        Test("Firepower exhausts three weapons for three ranged packets",()=>{
            var s=Stage();
            string[] weapons=["54011","54018","54020"];
            var ids=weapons.Select(c=>k.Put(s,c,Zone.Upgrades)).ToArray();
            var hp=s.Villain.Health;
            s=k.Settle(Play(s,k.Put(s,"54014",Zone.Hand),[k.Put(s,"54024",Zone.Hand)]));
            Kit.Check(ids.All(c=>!s.Cards[c].Ready)&&hp-s.Villain.Health==9,"Three hits");
        });
        Test("Silent Infiltration and Lethal Protector resolve on a kill",()=>{
            var s=Stage();
            var prep=k.Put(s,"54008",Zone.Upgrades);
            var minion=k.Put(s,"54031",Zone.Minions);
            s.Cards[minion].Damage=e.HitPoints(s,minion)-1;
            s.MainScheme.Threat=3;
            s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:minion)),g=>g.Decision!.Options.First(o=>o.Value is not ("pass" or "decline")).Value);
            Kit.Check(s.MainScheme.Threat==1&&s.Cards[prep].Zone==Zone.PlayerDiscard&&s.Villain.Status.Confused==1&&s.Cards[s.Player.IdentityId].Ready,"Response sequence");
        });
        Test("Bambino, Winter Rifle and Sidearm modify a basic attack",()=>{
            foreach(var code in new[]{"54011","54018","54020"})
            {
                var s=Stage();
                var weapon=k.Put(s,code,Zone.Upgrades);
                var hp=s.Villain.Health;
                if(code!="54011"){s.Cards[weapon].AttachedTo=s.Player.IdentityId;s.Cards[weapon].Counters["ammo"]=3;}
                var attack=e.Value(s,s.Player.IdentityId,Stat.Attack);
                s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)),useInterrupt:true);
                Kit.Check(hp-s.Villain.Health==attack+(code=="54011"?2:code=="54018"?3:1),code+" damage "+(hp-s.Villain.Health));
                Kit.Check(s.Cards[weapon].Ready==(code=="54018")&&(code=="54011"||s.Cards[weapon].Counters["ammo"]==2),"Weapon cost");
            }
        });
        Test("Safe House draws after engaging a minion",()=>{
            var s=Stage(false);
            var house=k.Put(s,"54007",Zone.Supports);
            var count=s.Zones[Zone.Hand].Count;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,house)));
            Kit.Check(s.Zones[Zone.Minions].Count==1&&s.Zones[Zone.Hand].Count==count+1&&!s.Cards[house].Ready,"Search and draw");
        });
        Test("Spoiling and Aggressive Stance",()=>{
            var s=Stage();
            var stance=k.Put(s,"54017",Zone.Upgrades);
            var eventId=k.Put(s,"54016",Zone.Hand);
            var count=s.Zones[Zone.Hand].Count;
            Exhaust(s,s.Player.IdentityId);
            s=k.Settle(Play(s,eventId,[]),useInterrupt:true);
            Kit.Check(s.Cards[s.Player.IdentityId].Ready&&s.Zones[Zone.Minions].Count==1&&s.Cards[stance].Zone==Zone.PlayerDiscard&&s.Zones[Zone.Hand].Count==count,"Ready and search");
        });
        Test("Deputy errata and cleanup",()=>{
            var s=Stage();
            var host=k.Put(s,"54003",Zone.Allies);
            var other=k.Put(s,"54033",Zone.Hand);
            var deputy=k.Put(s,"54033",Zone.Hand);
            var hp=e.HitPoints(s,host);
            s=k.Settle(Play(s,deputy,[k.Put(s,"54024",Zone.Hand)],host));
            Kit.Check(!e.PlayTargets(s,other).Contains(host)&&e.HitPoints(s,host)==hp+1,"One per host");
            s.Queue.Insert(0,new(EffectKind.Discard,host,host));s.Acknowledgment=new(NextId(s),"Test","Discard",[]);s=k.Settle(k.Ack(s));
            Kit.Check(s.Cards[deputy].Zone==Zone.PlayerDiscard,"Host cleanup");
        });
        Test("Bucky conflicts with both allies",()=>{
            var s=Stage();
            foreach(var code in new[]{"08002","53035"})Kit.Check(!e.CanPlay(s,k.Put(s,code,Zone.Hand),out _,true),"Duplicate "+code);
        });
        Test("Encased in Ice blocks attacks and transfers excess",()=>{
            var s=Stage();
            var ice=k.Put(s,"54035",Zone.EncounterDeck);
            s=k.Settle(e.RevealEncounter(s,ice));
            Kit.Check(e.EnemyTargets(s,true).SequenceEqual([ice])&&!e.EnemyTargets(s).Contains(ice),"Ice only for attacks");
            var hp=s.Player.Health;
            s=k.Settle(Play(s,k.Put(s,"54005",Zone.Hand),[k.Put(s,"54024",Zone.Hand),k.Put(s,"54011",Zone.Hand)],ice));
            Kit.Check(s.Cards[ice].Zone==Zone.EncounterDiscard&&s.Player.Health==hp-4,"Transfer four");
        });
        Test("Whiteout finds Blizzard",()=>{
            var s=k.Start(k.Setup("winter-soldier","rhino") with {Modules=["whiteout"]},54,true);
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"54037")));
            Kit.Check(s.Cards[k.Find(s,"54034")].Zone==Zone.Minions&&s.Zones[Zone.Attachments].Any(c=>s.Cards[c].DefinitionId=="54035"),"Blizzard attack");
        });
        Test("Five modules for four seats",()=>{
            var setup=k.Setup("winter-soldier","thunderbolts") with {Modules=["gravitational_pull","extreme_risk","growing_strong","techno","whiteout"],
                Seats=[new("she-hulk","she-hulk-aggression-core"),new("captain-marvel","captain-marvel-leadership-core"),new("black-panther","black-panther-protection-core")]};
            var s=e.Create("winter",54,setup:setup);
            while(s.Phase==Phase.Mulligan)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            Kit.Check(s.Players.Count==4&&s.Zones[Zone.Minions].Count==5&&s.Cards[k.Find(s,"54034")].Zone==Zone.Minions,"Five Elites");
        });
        Test("Team-Up skips a second Aggressive Stance but still attacks",()=>{
            var s=Stage();
            k.Put(s,"54003",Zone.Allies);
            var held=k.Put(s,"54017",Zone.Upgrades);
            var spare=s.Cards.Values.First(c=>c.DefinitionId=="54017"&&c.Id!=held).Id;
            Move(s,spare,Zone.PlayerDiscard);
            var hp=s.Villain.Health;
            s=k.Settle(Play(s,k.Put(s,"54023",Zone.Hand),[k.Put(s,"54024",Zone.Hand),k.Put(s,"54011",Zone.Hand)]));
            Kit.Check(s.Villain.Health==hp-4&&s.Cards[spare].Zone==Zone.PlayerDiscard,"Only damage");
        });
        foreach(var replace in new[]{true,false})
        Test("Red Room Programming with Front Organization "+replace,()=>{
            var s=Stage(false);
            k.ClearHand(s);
            var support=k.Put(s,"50028",Zone.Supports);
            var card=k.Put(s,"54005",Zone.Hand);
            var other=k.Put(s,"54011",Zone.Hand);
            var hp=s.Player.Health;
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"54027")),g=>new[]{"discard",card,replace?"replace":"pass"}.FirstOrDefault(c=>g.Decision!.Options.Any(o=>o.Value==c)));
            Kit.Check(s.Player.Health==hp-3&&s.Cards[other].Zone==Zone.Hand,"Damage follows selected printed cost");
            Kit.Check(s.Cards[card].Zone==(replace?Zone.Hand:Zone.PlayerDiscard)&&s.Cards[support].Zone==(replace?Zone.PlayerDiscard:Zone.Supports),"One discard only");
        });
    }
}
