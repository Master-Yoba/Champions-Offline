using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class AbsorbingManChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C6.2 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameSetup Setup(string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core",string scenario="absorbing-man",params string[] modules)=>new(identity,deck,scenario,difficulty,modules.Length>0?modules.ToList():["hydra_patrol"]);
        GameState Start(bool hero=true,string difficulty="standard")
        {var s=k.Start(Setup(difficulty),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(e.Restore(e.Checkpoint(s)));}
        GameState Settle(GameState s,string defender="none")=>k.Settle(e.Restore(e.Checkpoint(s)),defender:defender);
        GameState Revealed(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(e.Restore(e.Checkpoint(s)),id));}
        string Environment(GameState s,string code)
        {foreach(var old in s.Zones[Zone.Environments].ToArray())Move(s,old,Zone.EncounterDiscard);return k.Put(s,code,Zone.Environments);}
        void Delay(GameState s,int count)=>s.Cards[s.MainScheme.CardId].Counters["delay"]=count;
        GameState Attack(GameState s,string? boost=null,string defender="none")
        {k.Top(s,Zone.EncounterDeck,boost??"01104");return Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),defender);}
        GameState Stage(GameState s)
        {s.Villain.Status.Tough=0;s.Villains[0].Health=1;return Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,1,Detail:"damage")));}
        GameState UntilChoice(GameState s)
        {for(var n=0;n<80&&s.Decision is null;n++){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is {} w)s=k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else if(s.Activation?.AwaitingDefender==true)s=k.Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));else break;}return s;}

        Test("setup uses one environment without surge, correct recipes and Expert II's Super Absorbing Power",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"})
            {
                var s=e.Create("setup",7,setup:Setup(difficulty));
                Check(s.Zones[Zone.Environments].Count==1&&s.EncounterReveals.Count==0,"Setup puts one environment into play without surge");
                Check(s.Zones[Zone.EncounterDiscard].Count==0&&s.Zones[Zone.Hand].Count==6,"Discard reshuffled before the opening hand");
                Check(e.Definition(s,s.Villain.CardId).Id==(difficulty=="expert"?"04077":"04076"),"Starting stage");
                Check(s.Zones[Zone.SideSchemes].Count==(difficulty=="expert"?1:0),"Expert reveals Super Absorbing Power");
                var cards=s.Cards.Values.Where(c=>e.Definition(s,c.Id).SetCode=="hydra_patrol").ToList();
                Check(cards.Count==6&&cards.Count(c=>c.DefinitionId=="04152")==2&&cards.Count(c=>c.DefinitionId=="04153")==3,"Six physical modular cards");
                Check(e.Checkpoint(s)==e.Checkpoint(e.Restore(e.Checkpoint(s))),"Setup checkpoint roundtrip");
            }
        });
        Test("environments replace each other on reveal and boost; revealed surge only; traits follow their presence",()=>
        {
            foreach(var (code,trait) in new[]{("04080","Wood"),("04081","Ice"),("04082","Stone"),("04083","Metal")})
            {
                var s=Start();var old=Environment(s,code=="04080"?"04081":"04080");var top=k.Top(s,Zone.EncounterDeck,"04152");
                s=Revealed(s,code);Check(s.EncounterReveals.Contains(top),"Revealed environment surges");
                Check(s.Zones[Zone.Environments].Count==1&&s.Cards[old].Zone==Zone.EncounterDiscard&&e.HasTrait(s,s.Villain.CardId,trait),"Replacement and trait "+trait);
                var b=Start();Environment(b,code=="04080"?"04081":"04080");b=Attack(b,code,b.Player.IdentityId);
                Check(b.Zones[Zone.Environments].Count==1&&e.Definition(b,b.Zones[Zone.Environments][0]).Id==code,"Boost puts environment in play");
                Check(b.EncounterReveals.Count==0,"Boost does not surge");
            }
            var p=Start();Environment(p,"04080");p=Revealed(p,"04092");
            Check(new[]{"Wood","Ice","Metal","Stone"}.All(t=>e.HasTrait(p,p.Villain.CardId,t)),"Super Absorbing Power grants all four");
            var power=p.Zones[Zone.SideSchemes].Single();p.Cards[power].Counters["threat"]=1;p=Settle(Run(p,new Effect(EffectKind.RemoveThreat,p.Player.IdentityId,power,1)));
            Check(e.HasTrait(p,p.Villain.CardId,"Wood")&&!e.HasTrait(p,p.Villain.CardId,"Metal"),"Defeat removes granted traits");
        });
        Test("delay increases after step one even when Jennifer Walters prevents all threat, and persists at victory",()=>
        {
            var s=k.Start(Setup(identity:"she-hulk",deck:"she-hulk-aggression-core"),7);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;
            k.Top(s,Zone.EncounterDeck,"04152");k.Top(s,Zone.EncounterDeck,"01104");
            s=k.EndTurn(s);while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Window?.Kind==WindowKind.ThreatPlacement,"Phase-one threat window");
            s=k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:s.Player.IdentityId,DecisionId:s.Window!.Id));
            s=Settle(s);Check(s.Cards[s.MainScheme.CardId].Counters.GetValueOrDefault("delay")==1,"Delay despite preventing all phase threat");
            Delay(s,7);s=Stage(s);s=Stage(s);Check(s.Result=="Victory"&&s.Cards[s.MainScheme.CardId].Counters["delay"]==7,"Campaign can read delay at victory");
        });
        Test("environment responses require undefended attacks, count five delay, and survive checkpoint pauses",()=>
        {
            foreach(var delay in new[]{4,5})foreach(var code in new[]{"04080","04081","04082","04083"})foreach(var defended in new[]{false,true})
            {
                var s=Start();Environment(s,code);Delay(s,delay);s.Villains[0].Health-=5;var vh=s.Villain.Health;var hp=s.Player.Health;var threat=s.MainScheme.Threat;
                k.Put(s,"01087",Zone.Hand);k.Put(s,"01091",Zone.Hand);
                var ally=defended?k.Put(s,"01083",Zone.Allies):"none";s=Attack(s,defender:ally);var amount=delay>=5?2:1;
                if(code=="04080"&&!defended)Check(s.Player.Health==hp-e.Definition(s,s.Villain.CardId).Attack-amount,"Indirect damage "+delay);
                if(code=="04081")Check(s.MainScheme.Threat==threat+(defended?0:amount),"Threat only undefended");
                if(code=="04082")Check(s.Villain.Health==vh+(defended?0:amount),"Heal only undefended");
                // Spider-Man draws on attack initiation, so count actual hand discards instead.
                if(code=="04083")Check(s.Zones[Zone.PlayerDiscard].Count(c=>e.Definition(s,c).Type!="ally")== (defended?0:amount),"Discard icons from hand (ally defense discards defeated ally)");
            }
            var full=Start();Environment(full,"04082");full=Attack(full);Check(full.Villain.Health==full.Villain.MaxHealth,"Healing a full-health villain does nothing");
            var tough=Start();Environment(tough,"04081");tough.Player.Status.Tough=1;var before=tough.MainScheme.Threat;tough=Attack(tough);Check(tough.MainScheme.Threat==before+1,"Tough does not make an attack defended");
            var retaliate=k.Start(Setup(identity:"black-panther",deck:"black-panther-protection-core"),7,true);retaliate.MainScheme.Limit=100;retaliate.Player.Health=retaliate.Player.MaxHealth=100;
            Environment(retaliate,"04082");retaliate.Villains[0].Health=1;retaliate=Attack(retaliate);
            Check(e.Definition(retaliate,retaliate.Villain.CardId).Id=="04077"&&retaliate.Villain.Health==retaliate.Villain.MaxHealth,"Retaliate advances the stage before Rocky Outcrop's queued heal; new full-health stage needs no healing");
            var stun=Start();Environment(stun,"04081");stun.Villain.Status.Stunned=1;var t=stun.MainScheme.Threat;stun=Attack(stun);Check(stun.MainScheme.Threat==t,"Stunned attack has no response");
        });
        Test("Abandoned Facility discards printed icons, including a double resource, and exhausts an insufficient hand",()=>
        {
            foreach(var doubleResource in new[]{true,false})
            {
                var s=Start();Environment(s,"04083");Delay(s,5);var card=k.Put(s,doubleResource?"01089":"01091",Zone.Hand);
                // A direct response continuation isolates the resource-icon payment from Spider-Man's draw.
                var env=s.Zones[Zone.Environments][0];s=UntilChoice(Run(s,new Effect(EffectKind.Chosen,env,Amount:2)));
                Check(s.Decision is not null,"Discard choice");var saved=e.Checkpoint(s);k.Reject(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:"illegal"));
                s=Settle(k.Choose(e.Restore(saved),card));var other=Settle(k.Choose(e.Restore(saved),card));
                Check(s.Zones[Zone.Hand].Count==0&&e.Checkpoint(s)==e.Checkpoint(other),"Discard available icons; deterministic restore");
            }
        });
        Test("stage II reveals or deals an encounter card, and stage III applies both trait groups after attacks and schemes",()=>
        {
            var s=Start();s=Stage(s);Check(s.Zones[Zone.SideSchemes].Any(c=>e.Definition(s,c).Id=="04092"),"II searches and reveals");
            var present=Start();present=Revealed(present,"04092");var count=present.Zones[Zone.DealtEncounter].Count;present=Stage(present);Check(present.Zones[Zone.DealtEncounter].Count==count+1,"Already in play: deal encounter");
            foreach(var attack in new[]{false,true})
            {
                var x=Start(attack,"expert");x=Stage(x);var hp=x.Player.Health;var threat=x.MainScheme.Threat;k.Top(x,Zone.EncounterDeck,"01104");
                x=Settle(Run(x,new Effect(EffectKind.Activate,x.Villain.CardId,Detail:attack?"attack":"scheme")),attack?x.Player.IdentityId:"none");
                Check(x.MainScheme.Threat==threat+(attack?0:e.Value(x,x.Villain.CardId,Stat.Scheme))+1,"Only one threat for Ice or Stone");
                Check(x.Player.Health==hp-1,"Only one indirect damage for Metal or Wood (the attack is fully defended)");
            }
            var missing=Start();foreach(var c in missing.Cards.Values.Where(c=>c.DefinitionId=="04092").ToArray())Move(missing,c.Id,Zone.Removed);
            missing=Stage(missing);Check(e.Definition(missing,missing.Villain.CardId).Id=="04077","Missing search target resolves");
        });
        Test("Ball and Chain boosts reveal it, grants printed ATK/SCH and shuffles into deck for a physical Hero Action",()=>
        {
            var s=Start();Environment(s,"04082");s=Attack(s,"04084",s.Player.IdentityId);var chain=s.Zones[Zone.Attachments].Single(c=>e.Definition(s,c).Id=="04084");
            Check(s.Cards[chain].AttachedTo==s.Villain.CardId&&e.Value(s,s.Villain.CardId,Stat.Attack)==e.Definition(s,s.Villain.CardId).Attack+1,"Attachment boost");
            k.ClearHand(s);k.Put(s,"01089",Zone.Hand);Check(!e.CanUseAbility(s,chain),"Mental cannot pay the physical action");k.ClearHand(s);var resource=k.Put(s,"01090",Zone.Hand);Check(e.CanUseAbility(s,chain),"Physical resource pays");
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,chain));Check(s.Payment is not null,"Payment opens");
            s=k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,chain,CardIds:[resource]));
            Check(s.Cards[chain].Zone==Zone.EncounterDeck&&s.Cards[chain].AttachedTo is null,"Shuffled into encounter deck");
            var ae=Start(false);ae=Revealed(ae,"04084");k.Put(ae,"01090",Zone.Hand);Check(!e.CanUseAbility(ae,ae.Zones[Zone.Attachments].Single()),"Hero action only");
        });
        Test("Stall Tactics floors delay/2, surges when no threat placed, and its boost deals indirect at five delay",()=>
        {
            foreach(var delay in new[]{0,1,4,5,6})
            {
                var s=Start();Delay(s,delay);var threat=s.MainScheme.Threat;var top=k.Top(s,Zone.EncounterDeck,"04153");s=Revealed(s,"04085");
                Check(s.MainScheme.Threat==threat+delay/2&&s.EncounterReveals.Contains(top)==(delay<2),"Revealed delay "+delay);
                var b=Start();Environment(b,"04082");Delay(b,delay);var hp=b.Player.Health;b=Attack(b,"04085",b.Player.IdentityId);
                var expected=Math.Max(0,e.Value(b,b.Villain.CardId,Stat.Attack)+e.Catalog.Definitions["04085"].Boost-e.Value(b,b.Player.IdentityId,Stat.Defense))+(delay>=5?1:0);
                Check(b.Player.Health==hp-expected,"Boost delay "+delay);
            }
        });
        Test("Swinging Stone activates in either form with Stone bonus only for that activation",()=>
        {
            foreach(var hero in new[]{true,false})foreach(var stone in new[]{true,false})
            {
                var s=Start(hero);Environment(s,stone?"04082":"04080");k.Top(s,Zone.EncounterDeck,"01104");var hp=s.Player.Health;var threat=s.MainScheme.Threat;
                s=Revealed(s,"04086");Check(hero?s.Player.Health==hp-e.Value(s,s.Villain.CardId,Stat.Attack)-(stone?1:0)-(stone?0:1):s.MainScheme.Threat==threat+e.Value(s,s.Villain.CardId,Stat.Scheme)+(stone?1:0),"Form/trait branch");
            }
        });
        Test("Steel Kick, Piercing Thorns, Omni-Morph Duplication and Icy Grip resolve each trait branch and boosts",()=>
        {
            foreach(var (code,trait) in new[]{("04080","Wood"),("04081","Ice"),("04082","Stone"),("04083","Metal")})
            {
                foreach(var hero in new[]{true,false})
                {var s=Start(hero);Environment(s,code);var hp=s.Player.Health;var threat=s.MainScheme.Threat;s=Revealed(s,"04087");Check(hero?s.Player.Health==hp-(trait=="Metal"?4:3):s.MainScheme.Threat==threat+(trait=="Metal"?3:2),"Steel Kick "+trait);}
                var th=Start();Environment(th,code);k.Put(th,"01090",Zone.Hand);var support=k.Put(th,"01091",Zone.Supports);th=Revealed(th,"04088");Check(th.Zones[Zone.Hand].Count==0&&(th.Cards[support].Zone==Zone.PlayerDiscard)==(trait=="Wood"),"Thorns random and controlled discards");
                var omni=Start();Environment(omni,code);omni.Villains[0].Health-=3;var vh=omni.Villain.Health;k.Put(omni,"01090",Zone.Hand);omni=Revealed(omni,"04089");
                Check(omni.Cards[omni.Player.IdentityId].Ready==(trait!="Ice"),"Ice exhaust");Check((omni.Villain.Status.Tough==1)==(trait=="Metal")&&omni.Villain.Health==vh+(trait=="Metal"?1:0),"Metal tough/heal");Check(omni.Zones[Zone.Boost].Count==(trait=="Stone"?1:0),"Stone facedown boost");Check(omni.Zones[Zone.Hand].Count==(trait=="Wood"?0:1),"Wood random discard");
                var icy=Start();Environment(icy,code);var hp2=icy.Player.Health;icy=Revealed(icy,"04090");Check(icy.Player.Status.Stunned==1&&icy.Player.Health==hp2-(trait=="Ice"?2:0),"Icy Grip reveal");
                var b=Start();Environment(b,code);b=Attack(b,"04090",b.Player.IdentityId);Check((b.Villain.Status.Tough==1)==(trait is "Ice" or "Metal"),"Icy Grip boost");
                var tb=Start();Environment(tb,code);tb=Attack(tb,"04088",tb.Player.IdentityId);Check((tb.Player.Status.Stunned==1)==(trait is "Stone" or "Wood"),"Thorns boost");
            }
            var all=Start(difficulty:"expert");k.Put(all,"01090",Zone.Hand);all=Revealed(all,"04089");Check(!all.Cards[all.Player.IdentityId].Ready&&all.Villain.Status.Tough==1&&all.Zones[Zone.Boost].Count==1&&all.Zones[Zone.Hand].Count==0,"Omni applies all four with Super Absorbing Power at full health");
            all=Revealed(all,"04089");Check(!all.Cards[all.Player.IdentityId].Ready&&all.Zones[Zone.Boost].Count==2,"Already exhausted, tough, full health and empty hand: resolve as much as possible (fuzz Hulk seed 78)");
        });
        Test("Avalanche offers only payable energy or indirect damage, restores payment and scales at five delay",()=>
        {
            foreach(var delay in new[]{4,5})foreach(var pay in new[]{false,true})
            {
                var s=Start();Delay(s,delay);if(pay)k.Put(s,"01088",Zone.Hand);var hp=s.Player.Health;var id=k.Put(s,"04091",Zone.EncounterDeck);s=UntilChoice(e.RevealEncounter(s,id));
                Check(s.Decision!.Options.Any(o=>o.Value=="pay")==pay,"Offer pay only if payable");
                s=k.Choose(e.Restore(e.Checkpoint(s)),pay?"pay":"alternative");s=Settle(s);
                Check(s.Player.Health==hp-(pay?0:delay>=5?3:2),"Avalanche consequence");
                Check(s.Cards[id].Zone==Zone.SideSchemes,"Side scheme remains");
            }
        });
        Test("Hydra Patrol works with Rhino and Crossbones: Incite only revealed, Guard, defeat deal, and search without Incite",()=>
        {
            foreach(var scenario in new[]{"rhino","crossbones"})
            {
                var setup=scenario=="rhino"?Setup(scenario:scenario):Setup(scenario:scenario,modules:["hydra_patrol","weap_master","legions_of_hydra"]);
                var s=k.Start(setup,5,true);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;
                var threat=s.MainScheme.Threat;s=Revealed(s,"04152");Check(s.MainScheme.Threat==threat+1,"Regular incites on reveal");
                s=Revealed(s,"04153");var soldier=s.Zones[Zone.Minions].First(c=>e.Definition(s,c).Id=="04153");k.Reject(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));
                var dealt=s.Zones[Zone.DealtEncounter].Count;s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,soldier,10,Detail:"damage")));Check(s.Zones[Zone.DealtEncounter].Count==dealt+1,"Defeat deals encounter");
                var scheme=k.Put(s,"04154",Zone.SideSchemes);s.Cards[scheme].Counters["threat"]=1;var regular=k.Put(s,"04152",Zone.EncounterDiscard);var before=s.MainScheme.Threat;
                s=UntilChoice(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,1)));Check(s.Decision!.Options.Any(o=>o.Value==regular),"Search includes discard");
                var checkpoint=e.Checkpoint(s);s=Settle(k.Choose(e.Restore(checkpoint),regular));Check(s.Cards[regular].Zone==Zone.Minions&&s.MainScheme.Threat==before,"Search puts into play without Incite");
                Check(e.Checkpoint(s)==e.Checkpoint(Settle(k.Choose(e.Restore(checkpoint),regular))),"Search restore equivalence");
            }
        });
        Test("boost reveal finishes before the next boost and Ball and Chain modifies this activation",()=>
        {
            foreach(var attack in new[]{true,false})
            {
                var s=Start(attack);Environment(s,"04080");var power=k.Put(s,"04092",Zone.Boost);s.Cards[power].AttachedTo=s.Villain.CardId;
                k.Top(s,Zone.EncounterDeck,"04090");s=Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:attack?"attack":"scheme")),attack?s.Player.IdentityId:"none");
                Check(s.Zones[Zone.SideSchemes].Contains(power)&&s.Villain.Status.Tough==1,"Power revealed before Icy Grip checks Ice/Metal");
                var b=Start(attack);Environment(b,"04082");var hp=b.Player.Health;var threat=b.MainScheme.Threat;k.Top(b,Zone.EncounterDeck,"04084");
                b=Settle(Run(b,new Effect(EffectKind.Activate,b.Villain.CardId,Detail:attack?"attack":"scheme")),attack?b.Player.IdentityId:"none");
                var stat=e.Value(b,b.Villain.CardId,attack?Stat.Attack:Stat.Scheme)+e.Catalog.Definitions["04084"].Boost;
                Check(attack?b.Player.Health==hp-Math.Max(0,stat-e.Value(b,b.Player.IdentityId,Stat.Defense)):b.MainScheme.Threat==threat+stat,"Ball and Chain changes the current stat");
            }
        });
        Test("new boosts dealt by earlier boosts also finish card reveals before testing traits",()=>
        {
            var s=Start();Environment(s,"04080");
            foreach(var n in new[]{0,1}){var intimidation=k.Put(s,"02035",Zone.Boost);s.Cards[intimidation].AttachedTo=s.Villain.CardId;}
            k.Top(s,Zone.EncounterDeck,"04090");k.Top(s,Zone.EncounterDeck,"04092");k.Top(s,Zone.EncounterDeck,"01104");
            s=Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),s.Player.IdentityId);
            Check(s.Zones[Zone.SideSchemes].Any(c=>e.Definition(s,c).Id=="04092")&&s.Villain.Status.Tough==1,"Intimidation dealt Power and Icy Grip; new boosts resolve in order");
        });
        Test("Stall Tactics surges when its threat is fully prevented",()=>
        {
            var s=k.Start(Setup(identity:"she-hulk",deck:"she-hulk-aggression-core"),7);Delay(s,2);var top=k.Top(s,Zone.EncounterDeck,"04153");var stall=k.Put(s,"04085",Zone.EncounterDeck);
            s=e.RevealEncounter(s,stall);while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Window?.Kind==WindowKind.ThreatPlacement,"Threat can be prevented");
            s=k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:s.Player.IdentityId,DecisionId:s.Window!.Id));s=Settle(s);
            Check(s.EncounterReveals.Contains(top),"No threat actually placed: surge");
        });
        Test("Hydra Patrol with no search target resolves and its search allows quickstrike and engagement responses",()=>
        {
            var s=Start();foreach(var c in s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Where(c=>e.Definition(s,c).Type=="minion").ToArray())Move(s,c,Zone.Removed);
            var patrol=k.Put(s,"04154",Zone.SideSchemes);s.Cards[patrol].Counters["threat"]=1;
            s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,patrol,1)));Check(s.Decision is null,"Missing target is not a dead end");
            var t=k.Start(Setup(identity:"thor",deck:"thor-aggression",scenario:"crossbones",modules:["hydra_patrol","weap_master","legions_of_hydra"]),7,true);t.MainScheme.Limit=100;t.Player.Health=t.Player.MaxHealth=100;
            var scheme=k.Put(t,"04154",Zone.SideSchemes);t.Cards[scheme].Counters["threat"]=1;var jet=k.Put(t,"04146",Zone.EncounterDiscard);var hand=t.Zones[Zone.Hand].Count;var hp=t.Player.Health;
            t=UntilChoice(Run(t,new Effect(EffectKind.RemoveThreat,t.Player.IdentityId,scheme,1)));t=k.Choose(e.Restore(e.Checkpoint(t)),jet);
            t=k.Settle(t,useInterrupt:true);Check(t.Cards[jet].Zone==Zone.Minions&&t.Player.Health<hp,"Quickstrike resolves on engagement");
            Check(t.Zones[Zone.Hand].Count==hand+2,"Thor responds to the searched minion engaging");
        });
        Test("final-stage victory in both difficulties, and completing None Shall Pass loses",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"}){var s=Start(difficulty:difficulty);s=Stage(s);s=Stage(s);Check(s.Result=="Victory","Final stage wins "+difficulty);}
            var lost=Start();lost.MainScheme.Limit=10;lost.MainScheme.Threat=9;lost=Settle(Run(lost,new Effect(EffectKind.AddThreat,lost.Villain.CardId,lost.MainScheme.CardId,1)));Check(lost.Result=="Defeat","Scheme completion loses");
        });

        Test("review: Absorbing Man II shuffles the encounter deck whenever it searches, also when Super Absorbing Power is in the discard pile",()=>
        {
            var s=Start();var power=s.Cards.Values.First(c=>c.DefinitionId=="04092").Id;Move(s,power,Zone.EncounterDiscard);
            var order=s.Zones[Zone.EncounterDeck].ToList();s=Stage(s);
            Check(s.Zones[Zone.SideSchemes].Contains(power),"Found in the discard pile and revealed");
            Check(!s.Zones[Zone.EncounterDeck].Take(order.Count).SequenceEqual(order.Where(s.Zones[Zone.EncounterDeck].Contains)),"The searched encounter deck is shuffled");
        });
        Test("review: Piercing Thorns with Wood discards a card in play only; a card you control is in play (RR Ownership and Control)",()=>
        {
            var s=Start();Environment(s,"04080");k.Put(s,"01090",Zone.Hand);k.Put(s,"01089",Zone.Hand);k.Put(s,"01083",Zone.Allies);
            s=Revealed(s,"04088");
            Check(s.Zones[Zone.Hand].Count==1&&s.Zones[Zone.Allies].Count==0,"A random hand card and the ally are discarded");
            var only=Start();Environment(only,"04080");k.Put(only,"01090",Zone.Hand);k.Put(only,"01089",Zone.Hand);
            only=Revealed(only,"04088");Check(only.Zones[Zone.Hand].Count==1,"With nothing in play, no second card is discarded from hand");
        });
    }
}
