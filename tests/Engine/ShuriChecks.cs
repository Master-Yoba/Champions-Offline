using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class ShuriChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests,string root)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C22.1 "+name,()=>{run();return Task.CompletedTask;}));
        GameState Stage(bool hero=true)
        {
            var s=k.Start(k.Setup("black-panther-shuri","rhino"),51,hero);
            return s;
        }
        GameState Run(GameState s,Effect effect,params string[] picks)
        {
            s.Queue.Insert(0,effect);
            s.Acknowledgment=new(NextId(s),"Test","Resolve",[]);
            return k.Settle(k.Ack(s),state=>picks.FirstOrDefault(p=>state.Decision!.Options.Any(o=>o.Value==p)));
        }
        Test("Starter and Linked setup",()=>{
            var s=Stage();
            var deck=e.Catalog.Decks[s.Setup.Deck];
            Kit.Check(deck.Cards.Values.Sum()==40 && deck.Cards["51025"]==1,"Starter size and Team-Up limit");
            Kit.Check(s.Zones[Zone.SetAside].Count(c=>s.Cards[c].DefinitionId=="51036")==1,"One set-aside Redemption");
            var illegal=new Dictionary<string,int>(deck.Cards){["51036"]=1};
            Kit.Check(DeckRules.Validate(e.Catalog,deck.Identity,"justice",illegal).Errors.Any(x=>x.Contains("linked")),"Linked deck rejection");
            var ally=k.Put(s,"01041",Zone.Hand);
            Kit.Check(!e.CanPlay(s,ally,out _,true),"Shuri ally matches alter-ego even in hero form");
            var team=k.Put(s,"51025",Zone.Hand);
            Kit.Check(!e.CanPlay(s,team,out _,true),"Team-Up requires partner");
            k.Put(s,"51002",Zone.Allies);
            Kit.Check(e.CanPlay(s,team,out _,true),"T'Challa satisfies Team-Up");
        });
        Test("The Raft tucks a discarded minion and releases it on departure",()=>{
            var s=Stage();
            var raft=k.Put(s,"51018",Zone.Supports);
            var minion=k.Put(s,"01110",Zone.Minions);
            s.MainScheme.Threat=5;
            var sch=e.Definition(s,minion).Scheme;
            s=Run(s,new(EffectKind.Damage,raft,minion,10,Detail:"damage"),"tuck",s.MainScheme.CardId);
            Kit.Check(s.Cards[minion].Zone==Zone.Captured && s.Cards[minion].AttachedTo==raft && s.MainScheme.Threat==5-sch,"Captured and removed printed SCH");
            s=Run(e.Restore(e.Checkpoint(s)),new(EffectKind.Discard,raft,raft));
            Kit.Check(s.Cards[minion].Zone==Zone.EncounterDiscard && s.Cards[minion].AttachedTo==null,"Cleanup");
        });
        foreach(var seats in new[]{2,4})
        Test("The Raft captures across "+seats+" seats",()=>{
            var setup=GameSetup.Default with {Seats=[new("black-panther-shuri","black-panther-shuri-justice")]};
            if(seats==4) setup=setup with {Seats=[..setup.Seats!,new("she-hulk","she-hulk-aggression-core"),new("captain-marvel","captain-marvel-leadership-core")]};
            var s=e.Create("raft",51,setup:setup);
            while(s.Phase==Phase.Mulligan) s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            var raft=AsPlayer(s,1,()=>k.Put(s,"51018",Zone.Supports));
            var minion=k.Put(s,"01110",Zone.Minions);
            s.MainScheme.Threat=5;
            s=Run(s,new(EffectKind.Damage,s.Player.IdentityId,minion,10,Detail:"damage"),"tuck",s.MainScheme.CardId);
            Kit.Check(s.Cards[minion].Zone==Zone.Captured && s.Cards[minion].AttachedTo==raft && s.CurrentPlayer==0,"Capture and return priority");
        });
        Test("Show of Empathy converts a minion",()=>{
            var s=Stage();
            var scheme=k.Put(s,"51017",Zone.SideSchemes);
            var minion=k.Put(s,"01110",Zone.Minions);
            var hp=e.HitPoints(s,minion);
            var sch=e.Definition(s,minion).Scheme;
            s.Cards[scheme].Counters["threat"]=hp;
            s=Run(s,new(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,hp),minion);
            var ally=e.Definition(s,minion);
            Kit.Check(s.Cards[scheme].Zone==Zone.VictoryDisplay && s.Cards[minion].Zone==Zone.Allies,"Scheme victory and control");
            Kit.Check(ally.Type=="ally" && ally.Thwart==sch && ally.Text=="" && ally.Traits.Contains("Redeemed") &&
                ally.AttackConsequence==1 && ally.ThwartConsequence==1,"Redeemed printed stats");
        });
        Test("Basic attack resolves only Shuri's upgrade",()=>{
            var s=Stage();
            var upgrade=k.Put(s,"51011",Zone.Upgrades);
            k.Put(s,"01047",Zone.Upgrades);
            var hp=s.Villain.Health;
            s=k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));
            var selected=false;
            s=k.Settle(s,state=>{
                var options=state.Decision!.Options;
                if (options.Any(o=>o.Value==upgrade)) { selected=true; Kit.Check(options.Count==1,"Exclusive upgrade pool"); }
                return options.FirstOrDefault(o=>o.Value=="special" || o.Value==upgrade || o.Value=="keep")?.Value;
            });
            Kit.Check(selected && s.Villain.Health==hp-3,"One basic damage plus two from Claws");
        });
        Test("Target Spotter redirects before entry and prevents an activation",()=>{
            var setup=GameSetup.Default with {Seats=[new("black-panther-shuri","black-panther-shuri-justice")]};
            var s=e.Create("engage",51,setup:setup);
            while(s.Phase==Phase.Mulligan) s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            var support=AsPlayer(s,1,()=>k.Put(s,"51038",Zone.Supports));
            s.Cards[support].Counters["target"]=2;
            var minion=k.Put(s,"01121",Zone.Resolving);
            s.Queue.Insert(0,new(EffectKind.RevealCard,minion));
            s.Acknowledgment=new(NextId(s),"Test","Reveal",[]);
            s=k.Ack(s);
            while(s.Acknowledgment!=null) s=k.Ack(s);
            Kit.Check(s.Window?.Kind==WindowKind.MinionWouldEngage && s.CurrentPlayer==1 &&
                !s.Zones[Zone.Minions].Contains(minion),"Interrupt before engagement");
            s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.Interrupt,s.Player.Id,support,DecisionId:s.Window!.Id)));
            Kit.Check(s.Cards[minion].AssignedTo==s.Players[1].Id && s.Cards[support].Counters["target"]==1,"Redirected");
            var before=s.Events.Count;
            s=Run(s,new(EffectKind.Activate,minion,Detail:"scheme"));
            Kit.Check(!Kit.Since(s,before).Any(ev=>ev.Kind=="Activation"),"No activation this phase");
        });
        Test("Spider Bites only stuns survivors",()=>{
            var s=Stage();
            var upgrade=k.Put(s,"51012",Zone.Upgrades);
            var minion=k.Put(s,"01110",Zone.Minions);
            s.Cards[minion].Damage=e.HitPoints(s,minion)-1;
            s=Run(s,new(EffectKind.Chosen,upgrade,Detail:"special"),"discard");
            Kit.Check(s.Cards[minion].Zone==Zone.EncounterDiscard && s.Villain.Status.Stunned==1,"Stun skipped defeated minion");
        });
        Test("Dora Milaje can select a healthy ally",()=>{
            var s=Stage();
            var support=k.Put(s,"51030",Zone.Supports);
            var ayo=k.Put(s,"51023",Zone.Allies);
            var hp=s.Villain.Health;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,support)));
            Kit.Check(s.Cards[ayo].Damage==0 && s.Villain.Health==hp-1 && !s.Cards[support].Ready,"Resolved without healing");
        });
        Test("Fourth Raft prisoner returns as one facedown encounter",()=>{
            var s=Stage();
            var raft=k.Put(s,"51018",Zone.Supports);
            var held=new List<string>();
            foreach (var code in new[]{"01110","01121","01103","01132"})
            {
                var minion=k.Put(s,code,Zone.Minions);
                held.Add(minion);
                s=Run(s,new(EffectKind.Damage,raft,minion,10,Detail:"damage"),"tuck");
            }
            Kit.Check(held.Count(c=>s.Cards[c].Zone==Zone.Captured)==3 &&
                held.Count(c=>s.Cards[c].Zone==Zone.DealtEncounter && s.Cards[c].AssignedTo==s.Player.Id && s.Cards[c].AttachedTo==null)==1,"Four become three plus a dealt card");
        });
        Test("Kimoyo Beads removes threat then confuses",()=>{
            var s=Stage();
            var beads=k.Put(s,"51010",Zone.Upgrades);
            s.MainScheme.Threat=2;
            s=Run(s,new(EffectKind.Chosen,beads,Detail:"special"),"discard");
            Kit.Check(s.MainScheme.Threat==1 && s.Villain.Status.Confused==1 && s.Cards[beads].Zone==Zone.PlayerDiscard,"Enhanced thwart");
        });
        Test("Suit moves damage and grants tough",()=>{
            var s=Stage();
            var suit=k.Put(s,"51013",Zone.Upgrades);
            s.Player.Health--;
            var hp=s.Villain.Health;
            s=Run(s,new(EffectKind.Chosen,suit,Detail:"special"),"discard");
            Kit.Check(s.Player.Health==s.Player.MaxHealth && s.Villain.Health==hp-1 && s.Player.Status.Tough==1,"Enhanced attack");
        });
        Test("Wakanda supports exhaust and recover",()=>{
            var s=Stage(false);
            var queen=k.Put(s,"51008",Zone.Supports);
            var trunk=k.Put(s,"51007",Zone.Supports);
            var ally=k.Put(s,"51002",Zone.Allies);
            var hand=s.Zones[Zone.Hand].Count;
            s.Player.Health=1;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,queen)));
            Kit.Check(s.Player.Health==1+e.Value(s,s.Player.IdentityId,Stat.Recovery),"Ramonda heals REC");
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,trunk)),state=>ally);
            Kit.Check(!s.Cards[trunk].Ready && !s.Cards[ally].Ready && s.Zones[Zone.Hand].Count==hand+2,"Trunk counts both exhausted cards");
        });
        Test("Obligation costs and victory",()=>{
            var s=Stage();
            var obligation=k.Find(s,"51031");
            var card=k.Put(s,"51003",Zone.Hand);
            var cost=e.Cost(s,card);
            s=Run(s,new(EffectKind.RevealCard,obligation));
            Kit.Check(e.Cost(s,card)==cost+1 && s.Cards[obligation].Counters["doubt"]==4,"Cost increase and counters");
            s.MainScheme.Threat=4;
            for (var i=0;i<4;i++) s=Run(s,new(EffectKind.RemoveThreat,s.Player.IdentityId,s.MainScheme.CardId,1,Detail:GameEngine.Thwarting));
            Kit.Check(s.Cards[obligation].Zone==Zone.VictoryDisplay && e.Cost(s,card)==cost,"Victory at zero");
        });
        Test("The Scream stuns characters and damages stunned allies",()=>{
            var s=Stage();
            var ally=k.Put(s,"51002",Zone.Allies);
            s.Cards[ally].Status.Stunned=1;
            var scream=k.Find(s,"51035");
            s=Run(s,new(EffectKind.RevealCard,scream));
            Kit.Check(s.Player.Status.Stunned==1 && s.Cards[ally].Damage==1,"Separate status checks");
        });
        foreach (var first in new[]{"51033","51034"})
        Test("M.U.S.I.C. link from "+first,()=>{
            var s=Stage();
            s.MainScheme.Limit=100;
            var minion=k.Find(s,"51034");
            var scheme=k.Find(s,"51033");
            s=Run(s,new(EffectKind.RevealCard,k.Find(s,first)));
            Kit.Check(s.Cards[minion].Zone==Zone.Minions && s.Cards[scheme].Zone==Zone.SideSchemes,"Pair in play");
            var amount=s.Cards[scheme].Counters["threat"];
            var threat=s.MainScheme.Threat;
            if (first=="51033") s=Run(s,new(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,amount));
            else s=Run(s,new(EffectKind.Damage,s.Player.IdentityId,minion,20,Detail:"damage"));
            Kit.Check(s.Cards[minion].Zone==Zone.EncounterDiscard && s.Cards[scheme].Zone==Zone.EncounterDiscard &&
                s.MainScheme.Threat==threat+(first=="51034"?amount:0),"Defeat cleanup and threat transfer");
        });
        Test("Sting Operation discards a non-Elite after scheming",()=>{
            var s=Stage();
            var sting=k.Put(s,"51021",Zone.Upgrades);
            var minion=k.Put(s,"01110",Zone.Minions);
            s=Run(s,new(EffectKind.Activate,minion,Detail:"scheme"),"sting");
            Kit.Check(s.Cards[minion].Zone==Zone.EncounterDiscard && s.Cards[sting].Zone==Zone.PlayerDiscard,"Both discarded");
        });
        Test("Invisibility Gear replaces an attack",()=>{
            var s=Stage();
            var gear=k.Put(s,"51019",Zone.Upgrades);
            var minion=k.Put(s,"01110",Zone.Minions);
            var hp=s.Player.Health;
            var threat=s.MainScheme.Threat;
            s=e.ActivateEnemy(s,minion,true);
            Kit.Check(e.InterruptOptions(s).Contains(gear),"Gear offered before activation");
            s=k.Settle(k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,gear,DecisionId:s.Window!.Id)));
            Kit.Check(s.Cards[gear].Zone==Zone.PlayerDiscard && s.Player.Health==hp && s.MainScheme.Threat==threat+1,"Scheme instead");
        });
        Test("Infiltration discards five and puts one minion into play",()=>{
            var s=Stage();
            var card=k.Put(s,"51015",Zone.Resolving);
            var minion=k.Top(s,Zone.EncounterDeck,"01110");
            s.MainScheme.Threat=6;
            s=Run(s,new(EffectKind.ResolveEvent,card,s.MainScheme.CardId,Symbols:[]),"5",minion);
            Kit.Check(s.MainScheme.Threat==1 && s.Cards[minion].Zone==Zone.Minions && s.Cards[minion].AssignedTo==s.Player.Id,"Discard and engage");
        });
        Test("Going Undercover protects scenario cards and orders the rest",()=>{
            var s=Stage();
            var scheme=k.Put(s,"51016",Zone.SideSchemes);
            var eligible=k.Top(s,Zone.EncounterDeck,"01110");
            var scenario=k.Top(s,Zone.EncounterDeck,"01103");
            s.Cards[scheme].Counters["threat"]=1;
            s=Run(s,new(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,1),eligible,"bottom"+scenario);
            Kit.Check(s.Cards[scheme].Zone==Zone.VictoryDisplay && s.Cards[eligible].Zone==Zone.VictoryDisplay &&
                s.Zones[Zone.EncounterDeck].Last()==scenario,"Victory and reorder");
        });
        Test("Klaw gets a boost only on attacks",()=>{
            var s=Stage();
            var minion=k.Put(s,"51032",Zone.Minions);
            var before=s.Events.Count;
            s=Run(s,new(EffectKind.Activate,minion,Detail:"scheme"));
            Kit.Check(!Kit.Since(s,before).Any(ev=>ev.Kind=="Boost"),"No scheme boost");
            k.Top(s,Zone.EncounterDeck,"01110");
            s=Run(s,new(EffectKind.Activate,minion,Detail:"attack"));
            Kit.Check(Kit.Since(s,before).Count(ev=>ev.Kind=="Boost")==1,"One attack boost");
        });
        Test("White Wolf adds threat after attacking",()=>{
            var s=Stage();
            var ally=k.Put(s,"51037",Zone.Allies);
            var initial=s.MainScheme.Threat;
            s=k.Settle(k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,s.Villain.CardId)));
            Kit.Check(s.MainScheme.Threat==initial+1,"One threat");
        });
        Test("T'Challa triggers Kimoyo Beads after attacking",()=>{
            var s=Stage();
            var ally=k.Put(s,"51002",Zone.Allies);
            var beads=k.Put(s,"51010",Zone.Upgrades);
            s.MainScheme.Threat=2;
            s=k.Settle(k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,s.Villain.CardId)),
                state=>state.Decision!.Options.FirstOrDefault(o=>o.Value=="special" || o.Value==beads || o.Value=="keep")?.Value);
            Kit.Check(s.MainScheme.Threat==1 && s.Cards[beads].Zone==Zone.Upgrades,"Optional Special kept");
        });
        Test("Wakanda Forever resolves both Specials once",()=>{
            var s=Stage();
            var card=k.Put(s,"51005",Zone.Resolving);
            var claws=k.Put(s,"51011",Zone.Upgrades);
            k.Put(s,"51010",Zone.Upgrades);
            s.MainScheme.Threat=3;
            var hp=s.Villain.Health;
            s=Run(s,new(EffectKind.ResolveEvent,card,Symbols:[]),claws,"keep");
            Kit.Check(s.MainScheme.Threat==2 && s.Villain.Health==hp-2,"One damage packet and one thwart");
        });
        Test("Two Black Panthers keep separate identities and ally restrictions",()=>{
            var setup=k.Setup("black-panther-shuri","rhino") with {Seats=[new("black-panther","black-panther-protection-core")]};
            var s=e.Create("panthers",51,setup:setup);
            while(s.Phase==Phase.Mulligan) s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            Kit.Check(s.Players[0].IdentityId!=s.Players[1].IdentityId,"Distinct identities");
            var tchalla=k.Put(s,"51002",Zone.Hand);
            Kit.Check(!e.CanPlay(s,tchalla,out _,true),"T'Challa matches second identity");
            AsPlayer(s,1,()=>{
                var ally=k.Put(s,"01041",Zone.Hand);
                Kit.Check(!e.CanPlay(s,ally,out _,true),"Shuri matches first identity");
            });
            var team=k.Put(s,"51025",Zone.Hand);
            foreach(var player in s.Players)
            {
                player.Form=Form.Hero;
                s.Cards[player.IdentityId]=s.Cards[player.IdentityId] with {DefinitionId=AsPlayer(s,s.Players.IndexOf(player),()=>e.Identity(s).HeroFace)};
            }
            Kit.Check(e.CanPlay(s,team,out var reason,true),"Team-Up across seats "+reason);
        });
        Test("Energy Truncheon attaches to Joystick, pierces and draws",()=>{
            var s=k.Start(k.Setup("black-panther-shuri","rhino") with {Modules=["extreme_risk"]},51,true);
            var minion=k.Put(s,"51039",Zone.Minions);
            var truncheon=k.Find(s,"51040");
            s=Run(s,new(EffectKind.RevealCard,truncheon));
            Kit.Check(s.Cards[truncheon].AttachedTo==minion && e.HasKeyword(s,minion,Keyword.Piercing),"Preferred host");
            var hp=s.Player.Health;
            var hand=s.Zones[Zone.Hand].Count;
            s.Player.Status.Tough=1;
            k.Top(s,Zone.EncounterDeck,"01110");
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,truncheon)),state=>
                state.Decision!.Options.FirstOrDefault(o=>o.Value=="tough")?.Value);
            Kit.Check(s.Player.Health<hp && s.Player.Status.Tough==0 && s.Cards[truncheon].Zone==Zone.EncounterDiscard &&
                s.Zones[Zone.Hand].Count==hand+1,"Piercing attack and reward");
        });
        Test("Extreme Risk surges when activation is prevented",()=>{
            var s=k.Start(k.Setup("black-panther-shuri","rhino") with {Modules=["extreme_risk"]},51,true);
            var minion=k.Put(s,"51039",Zone.Minions);
            var card=k.Find(s,"51042");
            s.Cards[minion].Status.Stunned=1;
            k.Top(s,Zone.EncounterDeck,"01121");
            s=Run(s,new(EffectKind.RevealCard,card));
            Kit.Check(s.Cards[minion].Status.Stunned==0 && s.Zones[Zone.Minions].Any(c=>s.Cards[c].DefinitionId=="01121"),"Revealed one replacement");
        });
        Test("Manifold retrieves a player side scheme",()=>{
            var s=Stage();
            var card=k.Put(s,"51014",Zone.Hand);
            var scheme=k.Put(s,"51016",Zone.PlayerDiscard);
            k.Put(s,"51027",Zone.Hand);
            var pay=s.Zones[Zone.Hand].Where(c=>c!=card).Take(4).ToList();
            var payment=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            s=k.Settle(k.Apply(payment,new(CommandKind.PlayCard,s.Player.Id,card,CardIds:pay)),
                state=>state.Decision!.Options.FirstOrDefault(o=>o.Value=="search" || o.Value==scheme)?.Value);
            Kit.Check(s.Zones[Zone.Hand].Contains(scheme),"Discard pile search");
        });
        Test("Campaign launch preserves Shuri's printed setup",()=>{
            var campaign=CampaignPlay.Load(root).Single(x=>x.Id=="mutant-genesis");
            var run=CampaignPlay.Start(e.Catalog,campaign,1,"MC51",false,1,0,DateTime.UnixEpoch);
            var setup=CampaignPlay.Launch(e.Catalog,campaign,run,[new("black-panther-shuri","black-panther-shuri-justice","justice",null)],new Random(51));
            var s=e.Create("campaign",51,setup:setup);
            Kit.Check(s.Cards[s.Player.IdentityId].DefinitionId=="51001b" && s.Cards.Values.Any(c=>c.DefinitionId=="51036" &&
                c.Zone==Zone.SetAside),"Campaign identity and Linked setup");
        });
        Test("Resource reprints and Vibranium",()=>{
            var s=Stage();
            Kit.Check(s.Cards[s.Player.IdentityId].DefinitionId=="51001a","Hero face");
            foreach (var (code,symbol) in new[]{("51006","Wild"),("51027","Energy"),("51028","Mental"),("51029","Physical")})
            {
                var resources=e.HandResources(s,k.Put(s,code,Zone.Hand));
                Kit.Check(resources.Sum(r=>r.Amount)==2 && resources.All(r=>r.Symbol==symbol),code+" double resources");
            }
        });
        foreach (var attack in new[]{true,false})
        Test(attack?"Clawed Strike then Special":"On the Prowl then Special",()=>{
            var s=Stage();
            var card=k.Put(s,attack?"51003":"51004",Zone.Resolving);
            var claws=k.Put(s,"51011",Zone.Upgrades);
            s.MainScheme.Threat=4;
            var hp=s.Villain.Health;
            s=Run(s,new(EffectKind.ResolveEvent,card,attack?s.Villain.CardId:s.MainScheme.CardId,Symbols:[]),claws,"keep");
            Kit.Check(s.Villain.Health==hp-(attack?6:2) && s.MainScheme.Threat==(attack?4:1),"Printed effect and Special");
        });
        Test("Sonic Rifle and Build Support use their original scripts",()=>{
            var s=Stage();
            var scheme=k.Put(s,"51026",Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"]=1;
            var queen=k.Put(s,"51008",Zone.PlayerDiscard);
            s=Run(s,new(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,1),"search",queen);
            Kit.Check(s.Cards[queen].Zone==Zone.Supports,"Support retrieved");
            var rifle=k.Put(s,"51020",Zone.Upgrades);
            s.Cards[rifle].Counters["charge"]=2;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,rifle)));
            Kit.Check(s.Villain.Status.Confused==1 && s.Cards[rifle].Counters["charge"]==1,"First charge confuses");
            s.Cards[rifle].Ready=true;
            var hp=s.Villain.Health;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,rifle)));
            Kit.Check(s.Villain.Health==hp-3 && s.Cards[rifle].Zone==Zone.PlayerDiscard,"Last charge damages");
        });
        Test("Aneka calls Okoye after thwarting",()=>{
            var s=Stage();
            var aneka=k.Put(s,"51022",Zone.Allies);
            var okoye=k.Put(s,"51024",Zone.Allies);
            s.MainScheme.Threat=5;
            s=k.Settle(k.Apply(s,new(CommandKind.AllyThwart,s.Player.Id,aneka,s.MainScheme.CardId)),
                state=>state.Decision!.Options.FirstOrDefault(o=>o.Value=="special" || o.Value==okoye || o.Value==state.Player.IdentityId)?.Value);
            Kit.Check(e.Value(s,s.Player.IdentityId,Stat.Attack)==2 && e.Value(s,s.Player.IdentityId,Stat.Thwart)==3,"Okoye boosts both powers");
        });
        Test("Heart of the Panther searches and resolves a Special",()=>{
            var s=Stage();
            var card=k.Put(s,"51025",Zone.Resolving);
            k.Put(s,"51002",Zone.Allies);
            var claws=k.Put(s,"51011",Zone.PlayerDiscard);
            var hp=s.Villain.Health;
            s=Run(s,new(EffectKind.ResolveEvent,card,Symbols:[]),claws,"keep");
            Kit.Check(s.Cards[claws].Zone==Zone.Upgrades && s.Villain.Health==hp-2,"Searched upgrade entered and resolved once");
        });
        foreach(var cancel in new[]{true,false})
        Test("Inventor payment cancel="+cancel,()=>{
            var s=Stage(false);
            var card=k.Put(s,"51011",Zone.PlayerDeck);
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
            s=k.Choose(s,card);
            Kit.Check(s.Payment?.Cost==0 && !s.Cards[s.Player.IdentityId].Ready,"Reduced cost and exhausted");
            s=k.Settle(k.Apply(s,new(cancel?CommandKind.CancelPayment:CommandKind.PlayCard,s.Player.Id,card,CardIds:[])));
            Kit.Check(s.Cards[card].Zone==(cancel?Zone.PlayerDeck:Zone.Upgrades),"Searched card destination");
            s.Cards[s.Player.IdentityId].Ready=true;
            k.Reject(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
        });
        foreach(var discard in new[]{true,false})
        Test("Panther Claws discard="+discard,()=>{
            var s=Stage();
            var card=k.Put(s,"51011",Zone.Upgrades);
            s.Villain.Status.Tough=1;
            var hp=s.Villain.Health;
            s=Run(s,new(EffectKind.Chosen,card,Detail:"special"),discard?"discard":"keep",s.Villain.CardId);
            Kit.Check(s.Villain.Health==hp-(discard?5:0) && s.Villain.Status.Tough==0,"Piercing only on discard");
            Kit.Check(s.Cards[card].Zone==(discard?Zone.PlayerDiscard:Zone.Upgrades),"Claws destination");
        });
        Test("Aja-Adanna recycles an identity event",()=>{
            var s=Stage();
            var card=k.Put(s,"51009",Zone.Upgrades);
            var signature=k.Put(s,"51003",Zone.PlayerDiscard);
            var basic=k.Put(s,"01088",Zone.PlayerDiscard);
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,card));
            Kit.Check(s.Decision!.Options.All(o=>o.Value!=basic),"No basic card");
            s=k.Choose(s,signature);
            Kit.Check(s.Cards[signature].Zone==Zone.PlayerDeck && !s.Cards[card].Ready,"Recycled and exhausted");
        });
        Test("Beat Cop moves Show of Empathy threat only once",()=>{
            var s=Stage();
            var cop=k.Put(s,"10029",Zone.Supports);
            var scheme=k.Put(s,"51017",Zone.SideSchemes);
            var minion=k.Put(s,"01110",Zone.Minions);
            s.Cards[scheme].Counters["threat"]=2;
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,cop,AbilityIndex:0)),g=>g.Decision!.Options.Any(o=>o.Value==scheme)?scheme:minion);
            Kit.Check(s.Cards[cop].Counters.GetValueOrDefault("threat")==0&&s.Cards[scheme].Counters["threat"]==1&&s.Cards[minion].Counters["threat"]==1,"One token");
        });
    }
}
