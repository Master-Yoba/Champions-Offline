using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class UltronChecks
{
    public static readonly GameSetup Setup=new("spider-man","spider-man-justice-core","ultron","standard",["under_attack"]);
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        void Test(string name,Action run)=>tests.Add(("C3d "+name,()=>{run();return Task.CompletedTask;}));
        GameState Apply(GameState s,Command c)=>k.Apply(e.Restore(e.Checkpoint(s)),c);
        GameState Choose(GameState s,string value)=>k.Choose(e.Restore(e.Checkpoint(s)),value);
        GameState Settle(GameState s,string defender="none")=>k.Settle(e.Restore(e.Checkpoint(s)),defender:defender);
        GameState Start(bool hero=true,uint seed=71){var s=k.Start(Setup,seed,hero);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth=50;return s;}
        void ClearDrones(GameState s){foreach(var id in s.Zones[Zone.Minions].ToArray())Move(s,id,s.Cards[id].OwnerId==s.Player.Id?Zone.PlayerDiscard:Zone.EncounterDiscard);}
        void Stack(GameState s,params string[] codes){foreach(var code in codes.Reverse())k.Top(s,Zone.EncounterDeck,code);}
        GameState Reveal(GameState s,string code)=>e.RevealEncounter(s,s.Zones[Zone.EncounterDeck].FirstOrDefault(id=>s.Cards[id].DefinitionId==code)??k.Put(s,code,Zone.EncounterDeck));
        GameState Decision(GameState s)
        {
            for(var i=0;i<50&&s.Decision is null;i++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(s);
                else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else throw new Exception("Expected a decision");
            }
            return e.Restore(e.Checkpoint(s));
        }
        GameState AwaitDefense(GameState s)
        {
            for(var i=0;i<50&&s.Activation?.AwaitingDefender!=true;i++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(s);
                else if(s.Decision is not null)s=Choose(s,"pass");
                else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else throw new Exception("Expected defense");
            }
            return s;
        }
        GameState StageTwo(GameState s)
        {
            ClearDrones(s);s.Villain.Health=1;s.Cards[s.Player.IdentityId].Ready=true;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            s.Cards[s.Player.IdentityId].Ready=true;return s;
        }
        string Drone(GameState s)=>s.Zones[Zone.Minions].First(id=>s.Cards[id].FacedownSourceId is not null);
        Test("Ultron physical recipe, environment and pre-hand Drone setup preserve card ownership",()=>
        {
            var recipe=e.Catalog.Recipes(Setup).Encounter;
            Check(!recipe.ContainsKey("01144")&&new[]{"01144a","01144b","01144c"}.All(c=>recipe[c]==1),"Use the three physical boost variants, not the aggregate record");
            Check(recipe.Values.Sum()==31+1,"18 scenario encounters + environment + 7 Standard + 5 modular + obligation");
            var s=e.Create("ultron",71,setup:Setup);var drone=Drone(s);var card=s.Cards[drone];
            Check(s.Phase==Phase.Mulligan&&s.Zones[Zone.Environments].Count==1&&s.Zones[Zone.Hand].Count==6,"Environment and Drone resolve before the opening hand");
            Check(card.OwnerId==s.Player.Id&&card.Zone==Zone.Minions&&e.Catalog.Definitions[card.DefinitionId].Type!="minion","Player card keeps physical identity and ownership");
            var d=e.Definition(s,drone);
            Check(d.Name=="Drone"&&d.Type=="minion"&&d.Resources.Length==0&&d.Traits.SequenceEqual(["Drone"])&&e.HitPoints(s,drone)==1&&e.Value(s,drone,Stat.Attack)==1&&e.Value(s,drone,Stat.Scheme)==1,"Printed player text, traits and stats are suppressed");
            Check(e.Checkpoint(e.Restore(e.Checkpoint(s)))==e.Checkpoint(s),"Facedown state round trips");
        });
        Test("A defeated facedown Drone returns its original card to the player discard",()=>
        {
            var s=Start();var drone=Drone(s);var code=s.Cards[drone].DefinitionId;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:drone)));
            Check(s.Zones[Zone.PlayerDiscard].Contains(drone)&&!s.Zones[Zone.EncounterDiscard].Contains(drone)&&s.Cards[drone].FacedownSourceId is null,"Correct owner discard and role reset");
            Check(e.Definition(s,drone).Id==code,"Original card definition restored");
        });
        Test("Schema 6 checkpoints acquire the environment zone; malformed facedown roles are rejected",()=>
        {
            var old=e.Create("legacy",2);var json=System.Text.Json.Nodes.JsonNode.Parse(e.Checkpoint(old))!;
            json["SchemaVersion"]=6;json["Zones"]!.AsObject().Remove("Environments");
            var restored=e.Restore(json.ToJsonString());Check(restored.SchemaVersion==GameEngine.SchemaVersion&&restored.Zones[Zone.Environments].Count==0,"Schema 6 migrated without changing gameplay");
            var s=Start();s.Cards[Drone(s)].FacedownSourceId=s.Villain.CardId;
            try{e.Validate(s);throw new Exception("Invalid role accepted");}catch(InvalidDataException){}
        });
        Test("Ultron I offers threat or a Drone after attacking, including ally defense; stun replaces the ability",()=>
        {
            foreach(var allyDefends in new[]{false,true})
            {
                var s=Start();Stack(s,"01142");var count=s.Zones[Zone.Minions].Count;
                var defender=allyDefends?k.Put(s,"01084",Zone.Allies):"none";
                s=e.ActivateEnemy(s,s.Villain.CardId,true);
                s=k.Settle(s,defender:defender,choose:state=>state.Decision!.Options.Any(o=>o.Value=="drone")?"drone":state.Decision.Options[0].Value);
                Check(s.Zones[Zone.Minions].Count==count+1,"After attacking you also includes ally defense");
            }
            var t=Start();Stack(t,"01142");t=Settle(e.ActivateEnemy(t,t.Villain.CardId,true));Check(t.MainScheme.Threat==1,"Threat branch");
            var stunned=Start();stunned.Villain.Status.Stunned=1;var n=stunned.Zones[Zone.Minions].Count;
            stunned=Settle(e.ActivateEnemy(stunned,stunned.Villain.CardId,true));Check(stunned.Zones[Zone.Minions].Count==n&&stunned.MainScheme.Threat==0,"Stun skips attack and after-attack ability");
        });
        Test("Ultron I's queued response survives a stage change caused by Retaliate",()=>
        {
            foreach(var choice in new[]{"threat","drone"})
            {
                var setup=Setup with {Identity="black-panther",Deck="black-panther-protection-core"};
                var s=k.Start(setup,42,true);k.ClearHand(s);ClearDrones(s);
                s.Player.Health=s.Player.MaxHealth=50;s.Villain.Health=1;Stack(s,"01142");
                var old=s.Villain.CardId;
                s=Decision(SettleToResponse(e.ActivateEnemy(s,s.Villain.CardId,true)));
                Check(s.Villain.Stage==2&&s.Cards[old].Zone==Zone.Removed,"Retaliate advances Ultron before the forced response");
                s=Settle(Choose(s,choice));
                Check(s.MainScheme.Threat==(choice=="threat"?1:0)&&s.Zones[Zone.Minions].Count==(choice=="drone"?1:0),"Original response completes after checkpoint restore");
            }
            GameState SettleToResponse(GameState s)
            {
                s=AwaitDefense(s);
                return Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));
            }
        });
        Test("Ultron I's forced response resolves before optional hero-defense responses",()=>
        {
            // RR Simultaneous Timing Priority: forced responses precede responses such as Counter-Punch,
            // which could otherwise defeat Ultron I before his forced response resolves.
            var setup=Setup with {Identity="black-panther",Deck="black-panther-protection-core"};
            var s=k.Start(setup,42,true);k.ClearHand(s);ClearDrones(s);
            s.Player.Health=s.Player.MaxHealth=50;s.Villain.Health=3;Stack(s,"01142");
            var punch=k.Put(s,"01077",Zone.Hand);var first=s.Villain.CardId;
            s=AwaitDefense(e.ActivateEnemy(s,s.Villain.CardId,true));
            s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:s.Player.IdentityId,DecisionId:s.Activation!.Id));
            for(var i=0;i<50&&s.Decision is null&&s.Window?.Kind!=WindowKind.HeroDefended;i++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(s);
                else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else throw new Exception("Expected the forced response or defense window");
            }
            Check(s.Decision is not null&&s.Window is null&&s.Villain.CardId==first&&s.Villain.Health==2,"Retaliate, then Ultron I's forced response before Counter-Punch");
            s=Choose(s,"threat");
            for(var i=0;i<50&&s.Window?.Kind!=WindowKind.HeroDefended;i++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(s);else throw new Exception("Expected the hero-defense window");
            }
            Check(e.WindowOptions(s).Any(o=>o.CardId==punch),"Counter-Punch offered after the forced response");
            s=Settle(Apply(s,new(CommandKind.Interrupt,s.Player.Id,punch,CardIds:[],DecisionId:s.Window!.Id)));
            Check(s.Villain.Stage==2&&s.MainScheme.Threat==1,"Counter-Punch advances Ultron after his response placed threat");
        });
        Test("Ultron II creates a Drone before defense and updates its ATK after a boost creates another",()=>
        {
            var s=StageTwo(Start());Stack(s,"01144a");
            s=AwaitDefense(e.ActivateEnemy(s,s.Villain.CardId,true));
            Check(s.Zones[Zone.Minions].Count==1&&s.Activation is {AwaitingDefender:true},"Forced interrupt creates Drone before defense");
            s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));
            s=Decision(s);Check(s.Decision!.Options.Any(o=>o.Value=="drone"),"Boost continuation survives acknowledgment");
            s=Settle(Choose(s,"drone"));
            Check(s.Zones[Zone.Minions].Count==2&&s.Player.Health==46,"Base 2 plus both current Drones, no numeric boost");
        });
        Test("Ultron III buffs all Drone minions and is immune until they leave play",()=>
        {
            var s=Start();var old=s.Villain.CardId;var third=k.Put(s,"01136",Zone.Villain);Move(s,old,Zone.Removed);s.Villain.CardId=third;s.Villain.Health=s.Villain.MaxHealth=27;
            var drone=Drone(s);var advanced=k.Put(s,"01143",Zone.Minions);
            Check(e.HitPoints(s,drone)==2&&e.Value(s,drone,Stat.Attack)==2&&e.HitPoints(s,advanced)==5,"Facedown and printed Drones gain the bonus");
            Move(s,advanced,Zone.EncounterDiscard);s.Villain.Status.Tough=1;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:third)));
            Check(s.Villain.Health==27&&s.Villain.Status.Tough==1,"Immunity prevents damage before Tough is spent");
            ClearDrones(s);s.Villain.Status.Tough=0;s.Cards[s.Player.IdentityId].Ready=true;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:third)));Check(s.Villain.Health==25,"Damage allowed after all Drones leave");
        });
        Test("Three main schemes create Drones; Countdown forbids threat removal and completes in defeat",()=>
        {
            var s=Start(false);var n=s.Zones[Zone.Minions].Count;
            s=Settle(e.BeginThreat(s,s.MainScheme.CardId,3));
            Check(s.Cards[s.MainScheme.CardId].DefinitionId=="01138b"&&s.MainScheme.Limit==10&&s.Zones[Zone.Minions].Count==n+1,"NORAD revealed and Drone created");
            s=Settle(e.BeginThreat(s,s.MainScheme.CardId,10));
            Check(s.Cards[s.MainScheme.CardId].DefinitionId=="01139b"&&s.Zones[Zone.Minions].Count==n+2,"Countdown revealed and Drone created");
            s=Settle(e.BeginThreat(s,s.MainScheme.CardId,1));Check(!e.SchemeTargets(s).Contains(s.MainScheme.CardId),"Threat cannot be removed");
            s=Settle(e.BeginThreat(s,s.MainScheme.CardId,4));Check(s.Result=="Defeat","Final scheme completion loses");
        });
        Test("NORAD offers its choice only after positive phase-start threat on that stage",()=>
        {
            var s=Start(false);s=Settle(e.BeginThreat(s,s.MainScheme.CardId,3));ClearDrones(s);s.Villain.Status.Confused=1;
            var before=s.Zones[Zone.Minions].Count;s=k.EndTurn(s);
            s=Decision(s);Check(s.Decision!.SourceId==s.MainScheme.CardId&&s.MainScheme.Threat==1,"Phase-start response");
            s=Choose(s,"drone");Check(s.Zones[Zone.Minions].Count==before+1,"Drone branch resolves before villain activation");
            var direct=Start(false);direct=Settle(e.BeginThreat(direct,direct.MainScheme.CardId,3));direct=Settle(e.BeginThreat(direct,direct.MainScheme.CardId,1));
            Check(direct.MainScheme.Threat==1&&direct.Decision is null,"Non-phase threat does not trigger NORAD");
        });
        Test("Advanced Ultron Drone has Guard and creates a facedown replacement when defeated",()=>
        {
            var s=Start();ClearDrones(s);var advanced=k.Put(s,"01143",Zone.Minions);s.Cards[advanced].Damage=3;
            Check(!e.EnemyTargets(s,true).Contains(s.Villain.CardId),"Guard prevents villain attacks");
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:advanced)));
            Check(s.Zones[Zone.EncounterDiscard].Contains(advanced)&&s.Zones[Zone.Minions].Count==1&&s.Cards[Drone(s)].OwnerId==s.Player.Id,"Defeat interrupt creates replacement player-card Drone");
        });
        Test("Upgraded Drones attaches to the environment, stacks, and losing HP defeats damaged Drones",()=>
        {
            var s=Start();var drone=Drone(s);var advanced=k.Put(s,"01143",Zone.Minions);
            s=Settle(Reveal(s,"01142"));var first=s.Zones[Zone.Attachments].Single();s=Settle(Reveal(s,"01142"));
            Check(s.Zones[Zone.Attachments].All(id=>s.Cards[id].AttachedTo==s.Zones[Zone.Environments].Single()),"Both attachments have the environment host");
            Check(e.HitPoints(s,drone)==3&&e.Value(s,drone,Stat.Attack)==3&&e.HitPoints(s,advanced)==4,"Only facedown Drones gain the stacked bonus");
            s.Cards[drone].Damage=2;var energy=k.Put(s,"01088",Zone.Hand);var mental=k.Put(s,"01089",Zone.Hand);var physical=k.Put(s,"01090",Zone.Hand);
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,first));s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,first,CardIds:[energy,mental,physical]));s=Settle(s);
            Check(s.Zones[Zone.PlayerDiscard].Contains(drone)&&s.Zones[Zone.Attachments].Count==1&&s.Cards[s.Player.IdentityId].Ready,"Removing HP bonus defeats Drone; action does not exhaust hero");
        });
        Test("Android Efficiency reveal variants and each boost resource/drone choice",()=>
        {
            foreach(var pair in new[]{("01144a","01088"),("01144b","01089"),("01144c","01090")})
            {
                var s=StageTwo(Start());var resource=k.Put(s,pair.Item2,Zone.Hand);Stack(s,pair.Item1);
                s=AwaitDefense(e.ActivateEnemy(s,s.Villain.CardId,true));s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));s=Decision(s);
                Check(s.Decision!.Options.Any(o=>o.Value==resource),"Matching resource is offered");s=Settle(Choose(s,resource));
                Check(s.Zones[Zone.PlayerDiscard].Contains(resource)&&s.Zones[Zone.Minions].Count==1,"Paid boost avoids second Drone");
                s=Settle(Reveal(s,pair.Item1));Check(s.Zones[Zone.Minions].Count==2,"Every physical variant creates a Drone when revealed");
            }
        });
        Test("Rage of Ultron discards actual attack damage or scheme threat and stops at deck reset",()=>
        {
            var s=StageTwo(Start());Stack(s,"01142");var deck=s.Zones[Zone.PlayerDeck].Count;s=Settle(Reveal(s,"01145"));
            Check(s.Player.Health==47&&s.Zones[Zone.PlayerDeck].Count==deck-4,"One Drone plus three cards discarded for damage");
            var t=Start(false);ClearDrones(t);Stack(t,"01142");deck=t.Zones[Zone.PlayerDeck].Count;t=Settle(Reveal(t,"01145"));
            Check(t.MainScheme.Threat==1&&t.Zones[Zone.PlayerDeck].Count==deck-1,"Alter-ego discards actual scheme threat");
            var shortDeck=Start();ClearDrones(shortDeck);var last=k.Top(shortDeck,Zone.PlayerDeck,"01088");
            foreach(var id in shortDeck.Zones[Zone.PlayerDeck].Where(id=>id!=last).ToArray())Move(shortDeck,id,Zone.PlayerDiscard);
            Stack(shortDeck,"01142");shortDeck=Settle(Reveal(shortDeck,"01145"));
            Check(shortDeck.Player.Health==48&&shortDeck.Zones[Zone.PlayerDiscard].Count==0&&shortDeck.Zones[Zone.PlayerDeck].Contains(last),"Discard stops after the original final card, then reshuffles");
            var tough=StageTwo(Start());tough.Player.Status.Tough=1;Stack(tough,"01142");deck=tough.Zones[Zone.PlayerDeck].Count;tough=Settle(Reveal(tough,"01145"));
            Check(tough.Player.Health==50&&tough.Zones[Zone.PlayerDeck].Count==deck-1,"Prevented damage discards nothing; only the attack-created Drone leaves deck");
        });
        Test("Repair Sequence counts printed and facedown Drones, heals on boost, and surges when no healing occurs",()=>
        {
            var s=Start();k.Put(s,"01143",Zone.Minions);s.Villain.Health-=6;s=Settle(Reveal(s,"01146"));Check(s.Villain.Health==15,"Two Drones heal four");
            Stack(s,"01146");s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.Villain.Health==17,"Boost heals one per Drone");
            var full=Start();Stack(full,"01144a");full=Settle(Reveal(full,"01146"));Check(full.Zones[Zone.Minions].Count==2,"No healing gives Surge and reveals Android Efficiency");
        });
        Test("Swarm Attack activates Drone minions only and creates one if no attack occurred",()=>
        {
            var s=Start();k.Put(s,"01143",Zone.Minions);k.Put(s,"01120",Zone.Minions);s=Settle(Reveal(s,"01147"));Check(s.Player.Health==48,"Facedown and printed Drones attack; other minion does not");
            var stunned=Start();stunned.Cards[Drone(stunned)].Status.Stunned=1;stunned=Settle(Reveal(stunned,"01147"));Check(stunned.Player.Health==50&&stunned.Zones[Zone.Minions].Count==2,"All attacks replaced by stun: create a Drone");
            var alter=Start(false);alter=Settle(Reveal(alter,"01147"));Check(alter.Player.Health==50&&alter.Zones[Zone.Minions].Count==2,"No hero: no attacks, create a Drone");
        });
        Test("Ultron side schemes create, count and discard player cards with printed icons",()=>
        {
            var s=Start();s=Settle(Reveal(s,"01148"));var factory=s.Zones[Zone.SideSchemes].Single();Check(s.Cards[factory].Counters["threat"]==6&&s.Zones[Zone.Minions].Count==2,"Drone Factory counts its new Drone");
            var before=s.Zones[Zone.PlayerDeck].Count;s=Settle(Reveal(s,"01149"));Check(s.Zones[Zone.PlayerDeck].Count==before-3,"Invasive AI discards three");
            s=Settle(Reveal(s,"01150"));Check(s.Zones[Zone.Minions].Count==4&&s.Zones[Zone.SideSchemes].Count==3,"Imperative creates two Drones");
        });
        Test("Program Transmitter adds SCH and threat to each side scheme after a scheme",()=>
        {
            var s=Start(false);ClearDrones(s);s=Settle(Reveal(s,"01141"));var side=k.Put(s,"01151",Zone.SideSchemes);s.Cards[side].Counters["threat"]=3;Stack(s,"01142");
            s=Settle(e.ActivateEnemy(s,s.Villain.CardId,false));Check(s.MainScheme.Threat==2&&s.Cards[side].Counters["threat"]==4,"+1 SCH and after-scheme threat");
        });
        Test("Under Attack offers only legal hero damage or threat choices and retains crisis",()=>
        {
            var s=Decision(Reveal(Start(),"01151"));var side=s.Zones[Zone.SideSchemes].Single();s=Settle(Choose(s,"damage"));Check(s.Player.Health==47&&s.Cards[side].Counters["threat"]==3,"Hero damage branch");
            var t=Decision(Reveal(Start(false),"01151"));Check(t.Decision!.Options.Count==1&&t.Decision.Options[0].Value=="threat","Alter-ego cannot take hero damage");
            t=Settle(Choose(t,"threat"));Check(t.Cards[t.Zones[Zone.SideSchemes].Single()].Counters["threat"]==5,"Threat branch adds two");
            t.MainScheme.Threat=1;Check(!e.SchemeTargets(t).Contains(t.MainScheme.CardId),"Crisis blocks the main scheme");
        });
        Test("Vibranium Armor gains Tough after damage, while Concussion Blasters grants Retaliate and +1 ATK",()=>
        {
            var s=Start();ClearDrones(s);s=Settle(Reveal(s,"01152"));var atk=e.Value(s,s.Villain.CardId,Stat.Attack);s=Settle(Reveal(s,"01153"));
            Check(e.Value(s,s.Villain.CardId,Stat.Attack)==atk+1,"Concussion Blasters' printed +1 ATK (card corrections)");
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));Check(s.Villain.Health==15&&s.Villain.Status.Tough==1&&s.Player.Health==49,"Damage triggers Tough and attack triggers Retaliate");
            s.Cards[s.Player.IdentityId].Ready=true;s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));Check(s.Villain.Health==15&&s.Villain.Status.Tough==0&&s.Player.Health==48,"Tough absorbs damage without retriggering armor");
        });
        Test("Exhaust-hero attachment costs cancel cleanly, enforce symbols and exhaust only on payment",()=>
        {
            foreach(var pair in new[]{("01141","01089"),("01152","01090"),("01153","01088")})
            {
                var s=Start();s=Settle(Reveal(s,pair.Item1));var attachment=s.Zones[Zone.Attachments].Single();var resource=k.Put(s,pair.Item2,Zone.Hand);
                s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,attachment));s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(s.Cards[s.Player.IdentityId].Ready,"Cancel does not exhaust hero");
                var wrong=k.Put(s,pair.Item2=="01088"?"01089":"01088",Zone.Hand);
                s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,attachment));
                k.Reject(s,new(CommandKind.PlayCard,s.Player.Id,attachment,CardIds:[wrong]));
                s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,attachment,CardIds:[resource]));
                Check(!s.Cards[s.Player.IdentityId].Ready&&s.Zones[Zone.EncounterDiscard].Contains(attachment)&&s.Zones[Zone.PlayerDiscard].Contains(resource),"Pays two matching resources and exhausts hero");
            }
        });
        Test("Concussive Blast damages every friendly character, including alter-ego and a defending ally",()=>
        {
            var s=Start(false);var ally=k.Put(s,"01084",Zone.Allies);s.Player.Status.Tough=1;s=Settle(Reveal(s,"01154"));Check(s.Player.Health==50&&s.Player.Status.Tough==0&&s.Cards[ally].Damage==1,"Reveal hits identity and ally; Tough replaces identity damage");
            var t=StageTwo(Start());ally=k.Put(t,"01084",Zone.Allies);t.Cards[ally].Damage=2;Stack(t,"01154");
            t=Settle(e.ActivateEnemy(t,t.Villain.CardId,true),ally);Check(t.Zones[Zone.PlayerDiscard].Contains(ally)&&t.Player.Health==46,"Boost kills defender; one boost damage plus undefended attack for three");
        });
        Test("New Drones join the minion activation step and cannot reactivate twice",()=>
        {
            var s=Start();Stack(s,"01142","01144a");s=k.EndTurn(s);
            s=k.Settle(s,choose:current=>current.Decision!.Options.Any(o=>o.Value=="drone")?"drone":current.Decision.Options.FirstOrDefault(o=>o.Value=="pass")?.Value??current.Decision.Options[0].Value);
            var activations=s.Events.Where(ev=>ev.Kind=="Activation"&&ev.SourceId!=s.Villain.CardId).ToArray();
            Check(activations.Length==2&&activations.Select(ev=>ev.SourceId).Distinct().Count()==2,"Initial Drone and attack-created Drone each activate once");
            Check(s.Player.Health==46&&s.Zones[Zone.Minions].Count==3,"Encounter-created Drone waits until the next phase");
        });
        Test("Weapons Runner put into play by a villain boost activates in the same minion step",()=>
        {
            var s=k.Start(KlawChecks.BombScare,71,hero:true);s.Player.Health=s.Player.MaxHealth=50;ClearDrones(s);
            Stack(s,"01121","01123","01124");var runner=s.Zones[Zone.EncounterDeck][0];
            s=Settle(k.EndTurn(s));
            Check(s.Events.Count(ev=>ev.Kind=="Activation"&&ev.SourceId==runner)==1,"Boost-created Weapons Runner joins the minion step exactly once");
        });
        Test("Hawkeye can defeat an attack-created Drone before Ultron II computes damage",()=>
        {
            var s=StageTwo(Start());var hawkeye=k.Put(s,"01066",Zone.Allies);s.Cards[hawkeye].Counters["arrow"]=4;Stack(s,"01142");
            s=e.ActivateEnemy(s,s.Villain.CardId,true);
            if(s.Decision is not null)s=Choose(s,"pass");
            Check(s.Window is {Kind:WindowKind.MinionEntered},"Drone entry offers Hawkeye before defense");
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,hawkeye,DecisionId:s.Window!.Id));s=AwaitDefense(s);
            Check(s.Zones[Zone.Minions].Count==0&&s.Cards[hawkeye].Counters["arrow"]==3,"Hawkeye defeated the new Drone");
            s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));s=Settle(s);
            Check(s.Player.Health==48,"Ultron's bonus shrinks when a Drone leaves before damage");
        });
        Test("Drone creation exhausts the player deck without shuffling the facedown card into it",()=>
        {
            var s=Start(false);ClearDrones(s);var last=k.Top(s,Zone.PlayerDeck,"01088");
            foreach(var id in s.Zones[Zone.PlayerDeck].Where(id=>id!=last).ToArray())Move(s,id,Zone.PlayerDiscard);
            s=Settle(Reveal(s,"01144a"));
            Check(s.Zones[Zone.Minions].Contains(last)&&s.Cards[last].FacedownSourceId is not null,"Last card becomes a Drone");
            Check(s.Zones[Zone.PlayerDeck].Count>0&&!s.Zones[Zone.PlayerDeck].Contains(last)&&s.Zones[Zone.DealtEncounter].Count==1,"Discard reshuffles and deals an encounter, excluding the Drone");
        });
        Test("Ultron III stage reveal searches for Imperative and a controlled Standard game reaches victory",()=>
        {
            var scenario=e.Catalog.Scenarios["ultron"];
            try
            {
                // Exercise III's real stage entry without advertising Expert before C3e.
                e.Catalog.Scenarios["ultron"]=scenario with {VillainStages=new(){["standard"]=["01135","01136"]}};
                var s=Start();ClearDrones(s);s.Villain.Health=1;
                s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
                Check(s.Cards[s.Villain.CardId].DefinitionId=="01136"&&s.Zones[Zone.SideSchemes].Any(id=>s.Cards[id].DefinitionId=="01150")&&s.Zones[Zone.Minions].Count==2,"III reveals Imperative and creates two Drones");
            }
            finally{e.Catalog.Scenarios["ultron"]=scenario;}
            var victory=StageTwo(Start());victory.Villain.Health=1;
            victory=Settle(Apply(victory,new(CommandKind.Attack,victory.Player.Id,TargetId:victory.Villain.CardId)));Check(victory.Result=="Victory","Both Standard villain stages defeated");
        });
    }
}
