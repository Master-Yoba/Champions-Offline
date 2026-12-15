using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class EncounterChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        void Test(string name,Action run)=>tests.Add((name,()=>{run();return Task.CompletedTask;}));
        GameState Apply(GameState s,Command c){var r=e.Apply(s,c);Check(r.Accepted,r.Error??"Rejected");return r.State;}
        void Reject(GameState s,Command c){var before=e.Checkpoint(s);var r=e.Apply(s,c);Check(!r.Accepted&&e.Checkpoint(r.State)==before,"Invalid command mutated state");}
        GameState Start(bool hero=false){var s=e.Create("m6",73);s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));if(hero)s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));return s;}
        string Find(GameState s,string code)=>s.Cards.Values.First(c=>c.DefinitionId==code).Id;
        string Put(GameState s,string code,Zone z){var id=Find(s,code);Move(s,id,z);return id;}
        void Top(GameState s,string code){var id=Put(s,code,Zone.EncounterDeck);s.Zones[Zone.EncounterDeck].Remove(id);s.Zones[Zone.EncounterDeck].Insert(0,id);}
        GameState Choose(GameState s,string value){var d=s.Decision!;return Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:d.Id,ChoiceId:d.Options.Single(o=>o.Value==value).Id));}
        GameState Ack(GameState s)=>Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment!.Id));
        GameState Settle(GameState s,Func<GameState,string?>? choose=null,string defender="none",bool useInterrupt=false)
        {
            for(var n=0;n<300&&s.Phase!=Phase.GameOver;n++)
            {
                s=e.Restore(e.Checkpoint(s));
                if(s.Acknowledgment is not null){s=Ack(s);continue;}
                if(s.Decision is {} d){var v=choose?.Invoke(s);s=Choose(s,v??d.Options.FirstOrDefault(o=>o.Value=="pass")?.Value??d.Options[0].Value);continue;}
                if(s.Activation?.AwaitingDefender==true){s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:defender,DecisionId:s.Activation.Id));continue;}
                if(s.Window is {} w){s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:useInterrupt?e.InterruptOptions(s).FirstOrDefault():null,DecisionId:w.Id));continue;}
                Check(s.Queue.Count==0&&s.Activation is null,"Unpaused resolution stalled");return s;
            }
            Check(s.Phase==Phase.GameOver,"Resolution exceeded bounded steps");return s;
        }
        GameState Reveal(GameState s,string code)=>e.RevealEncounter(s,Find(s,code));
        void EndPlayer(ref GameState s)
        {
            s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));while(s.Zones[Zone.Hand].Count>(s.Player.Form==Form.Hero?5:6))s=Apply(s,new(CommandKind.DiscardCard,s.Player.Id,s.Zones[Zone.Hand][0]));s=Apply(s,new(CommandKind.ConfirmDiscard,s.Player.Id));
        }
        // Q1: a fully defended attack deals no damage, so Backflip ("when your hero would take damage") is not offered (D11).
        Test("M7 Shadows completes setup and theft before checkpointed Quickstrike; a fully defended attack offers no Backflip",()=>{
            var s=Start(true);foreach(var id in s.Zones[Zone.Hand].ToArray())Move(s,id,Zone.PlayerDeck);
            foreach(var id in s.Cards.Values.Where(c=>c.DefinitionId=="01003").Select(c=>c.Id).ToArray())Move(s,id,Zone.Hand);
            Put(s,"01092",Zone.Hand);s=Ack(Reveal(s,"01190"));
            Check(s.Activation?.AwaitingDefender==true&&s.Zones[Zone.Minions].Contains(Find(s,"01167"))&&s.Zones[Zone.SideSchemes].Contains(Find(s,"01166")),"Quickstrike preceded nemesis setup");
            Check(s.Zones[Zone.Captured].Count==1&&s.Zones[Zone.SetAside].Count==1&&s.Cards[Find(s,"01190")].Zone==Zone.EncounterDiscard,"Theft/shuffle/parent discard incomplete at defender boundary");
            foreach(var id in s.Cards.Values.Where(c=>c.DefinitionId=="01003").Select(c=>c.Id).ToArray()){Move(s,id,Zone.Hand);s.Cards[id].AttachedTo=null;}
            s=e.Restore(e.Checkpoint(s));s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:s.Player.IdentityId,DecisionId:s.Activation!.Id));
            Check(s.Window is null&&s.Activation is null&&s.Acknowledgment is {Kind:"EncounterComplete",Cards.Count:0}&&s.Player.Health==10&&!s.Cards[s.Player.IdentityId].Ready,"Quickstrike completed without a Backflip offer");
            s=Ack(s);Check(s.Acknowledgment is null&&s.Queue.Count==0,"Extra nested reveal/activation pause");
        });
        Test("M7 Advance applies known boost before one checkpointed summary and preserves discard order",()=>{
            var s=Start();foreach(var id in s.Zones[Zone.Hand].ToArray())Move(s,id,Zone.PlayerDeck);Top(s,"01101");
            s=Ack(Reveal(s,"01186"));
            Check(s.Acknowledgment is {Kind:"EncounterSchemeComplete",Cards.Count:1}&&s.MainScheme.Threat==2&&s.Activation is null,"Advance stopped before applying its scheme or lost boost summary");
            Check(s.Acknowledgment!.Cards[0]==Find(s,"01101")&&s.Zones[Zone.EncounterDiscard].TakeLast(2).SequenceEqual(new[]{Find(s,"01186"),Find(s,"01101")}),"Advance/boost discard order differs");
            var ack=new Command(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment.Id);s=Apply(e.Restore(e.Checkpoint(s)),ack);Reject(s,ack);Check(s.MainScheme.Threat==2,"Reload repeated scheme");
        });
        Test("M7 checkpoint rejects old schema and unknown encounter continuation references",()=>{
            var s=Start();var version=s.SchemaVersion;s.SchemaVersion=5;try{e.Restore(e.Checkpoint(s));throw new Exception("Old schema accepted");}catch(InvalidDataException){}
            s.SchemaVersion=version;s.Queue.Add(new(EffectKind.FinishReveal,Find(s,"01186"),Cards:["unknown"]));try{e.Validate(s);throw new Exception("Unknown carried boost accepted");}catch(InvalidDataException){}
        });
        Test("M6 every encounter/nemesis definition resolves normally from a checkpointed reveal",()=>{
            foreach(var code in e.Catalog.EncounterDeck.Keys.Concat(e.Catalog.Nemesis.Keys).Distinct())
            {
                var s=Start();s.Player.MaxHealth=s.Player.Health=100;s.MainScheme.Limit=100;
                s=Settle(Reveal(s,code));e.Validate(s);
                Check(s.Phase!=Phase.GameOver,code+" unexpectedly ended controlled scenario");
                var id=Find(s,code);var type=e.Definition(s,id).Type;
                Check(type switch {"attachment"=>s.Cards[id].Zone==Zone.Attachments,"minion"=>s.Cards[id].Zone==Zone.Minions,"side_scheme"=>s.Cards[id].Zone==Zone.SideSchemes,"obligation"=>s.Cards[id].Zone==Zone.Removed,_=>s.Cards[id].Zone is Zone.EncounterDiscard or Zone.EncounterDeck},code+" ended in wrong zone");
            }
        });
        Test("M6 every printed boost resolves independently of normal card text",()=>{
            foreach(var code in e.Catalog.EncounterDeck.Keys.Concat(e.Catalog.Nemesis.Keys).Distinct())
            {
                var s=Start();s.MainScheme.Limit=100;Top(s,code);
                s=Settle(e.ActivateEnemy(s,s.Villain.CardId,false));
                Check(s.MainScheme.Threat==1+e.Catalog.Definitions[code].Boost,code+" boost amount wrong");
                Check(s.Zones[Zone.Minions].Count+s.Zones[Zone.SideSchemes].Count+s.Zones[Zone.Attachments].Count==0,code+" ran normal reveal as boost");
                Check(!s.Player.Status.Stunned.Equals(1),"Scheme boost star stunned a character without damage");
            }
        });
        Test("M6 complete villain round orders threat, activations, hazards, reveals and round reset",()=>{
            var s=Start();var fury=Put(s,"01084",Zone.Allies);s.RoundUses["scientist"]=1;
            Top(s,"01104");Top(s,"01102"); // Sandman boost, heal-full then surge at reveal.
            EndPlayer(ref s);Check(s.Phase==Phase.Villain&&s.Acknowledgment is not null&&s.MainScheme.Threat==0,"Villain start skipped acknowledgment");
            s=Settle(s);Check(s.Phase==Phase.Player&&s.Round==2&&s.Turn==2&&s.RoundUses.Count==0,"Round failed to return to player");
            Check(s.Cards[fury].Zone==Zone.PlayerDiscard,"Fury survived round end");
        });
        Test("M6 defense is chosen before boost reveal; exhausted/foreign/stale choices are atomic",()=>{
            var s=Start(true);Top(s,"01102");s=e.ActivateEnemy(s,s.Villain.CardId,true);s=Choose(s,"pass");
            Check(s.Activation!.AwaitingDefender&&s.Acknowledgment is null&&s.Player.Health==10,"Attack timing wrong");
            Reject(s,new(CommandKind.Defend,s.Player.Id,TargetId:"other",DecisionId:s.Activation.Id));
            var c=new Command(CommandKind.Defend,s.Player.Id,TargetId:s.Player.IdentityId,DecisionId:s.Activation.Id);
            s=Apply(s,c);Check(s.Acknowledgment?.Kind=="BoostReveal"&&s.Player.Health==10&&!s.Cards[s.Player.IdentityId].Ready,"Defense/boost ordering wrong");Reject(s,c);
            var ack=new Command(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment!.Id);s=Apply(s,ack);s=Settle(s);Check(s.Player.Health==9,"DEF 3 did not reduce attack 4 to 1");Reject(s,ack);
        });
        Test("M6 Charge grants attack and overkill, then discards; tough ally prevents spillover",()=>{
            foreach(var tough in new[]{false,true})
            {
                var s=Start(true);var cat=Put(s,"01002",Zone.Allies);s.Cards[cat].Status.Tough=tough?1:0;
                s=Settle(Reveal(s,"01099"));Top(s,"01104");s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true),defender:cat);
                Check(s.Player.Health==(tough?10:7),"Overkill damage wrong");Check(s.Cards[Find(s,"01099")].Zone==Zone.EncounterDiscard,"Charge persisted after actual attack");
            }
        });
        Test("M6 Backflip prevents overkill identity damage while ally still suffers attack",()=>{
            var s=Start(true);var cat=Put(s,"01002",Zone.Allies);Put(s,"01003",Zone.Hand);s=Settle(Reveal(s,"01099"));Top(s,"01104");
            s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true),defender:cat,useInterrupt:true);
            Check(s.Player.Health==10&&s.Cards[cat].Zone==Zone.PlayerDiscard,"Overkill Backflip target incorrect");
        });
        Test("M6 stun/confuse/Webbed Up replace activation without boosts, defense or consuming Charge",()=>{
            var s=Start(true);s=Settle(Reveal(s,"01099"));var charge=Find(s,"01099");var web=Put(s,"01009",Zone.Upgrades);s.Cards[web].AttachedTo=s.Villain.CardId;s.Villain.Status.Stunned=1;
            var deck=s.Zones[Zone.EncounterDeck].ToArray();s=e.ActivateEnemy(s,s.Villain.CardId,true);Check(s.Activation is null&&s.Zones[Zone.EncounterDeck].SequenceEqual(deck)&&s.Cards[web].Zone==Zone.Upgrades,"Stun consumed attack effects");
            Check(s.Acknowledgment?.Kind=="ActivationPrevented","Missing observed stun pause");s=Ack(e.Restore(e.Checkpoint(s)));
            s=e.ActivateEnemy(s,s.Villain.CardId,true);Check(s.Villain.Status.Stunned==1&&s.Cards[web].Zone==Zone.PlayerDiscard&&s.Cards[charge].Zone==Zone.Attachments,"Webbed Up/Charge timing wrong");
            Check(s.Acknowledgment?.Kind=="ActivationPrevented","Missing observed Webbed Up pause");s=Ack(e.Restore(e.Checkpoint(s)));
            s.Villain.Status.Confused=1;s=e.ActivateEnemy(s,s.Villain.CardId,false);Check(s.MainScheme.Threat==0&&s.Zones[Zone.EncounterDeck].SequenceEqual(deck),"Confused scheme consumed boost");
        });
        Test("Validation empty-hand end turn advances once and preserves pending threat interrupt",()=>{
            var s=Start(true);foreach(var id in s.Zones[Zone.Hand].ToArray())Move(s,id,Zone.PlayerDeck);TopPlayerResponsibility();
            void TopPlayerResponsibility(){var id=Put(s,"01061",Zone.PlayerDeck);s.Zones[Zone.PlayerDeck].Remove(id);s.Zones[Zone.PlayerDeck].Insert(0,id);}
            s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));Check(s.Phase==Phase.Villain&&s.Zones[Zone.Hand].Count==5,"Empty hand required a redundant discard confirmation");
            s=Ack(s);Check(s.Window?.Kind==WindowKind.ThreatPlacement&&s.MainScheme.Threat==0,"Threat interrupt was skipped");
            var restored=e.Restore(e.Checkpoint(s));var card=restored.Zones[Zone.Hand].Single(id=>e.Definition(restored,id).Id=="01061");
            s=Apply(restored,new(CommandKind.Interrupt,s.Player.Id,card,DecisionId:restored.Window!.Id));Check(s.Player.Health==9&&s.MainScheme.Threat==0,"Threat replacement differs after restore");
        });
        Test("Validation armor absorbs damage before Tough and acknowledges each packet",()=>{
            var s=Start(true);s=Settle(Reveal(s,"01098"));var armor=Find(s,"01098");s.Villain.Status.Tough=1;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));Check(s.Cards[armor].Damage==2&&s.Villain.Health==14&&s.Villain.Status.Tough==1&&s.Acknowledgment?.Kind=="ForcedInterrupt","Observed armor priority differs");
            for(var i=0;i<2;i++){var ack=new Command(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment!.Id);s=Apply(e.Restore(e.Checkpoint(s)),ack);Reject(s,ack);Operations.Ready(s,s.Player.IdentityId);s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));}
            Check(s.Villain.Health==14&&s.Cards[armor].Zone==Zone.EncounterDiscard,"Armor threshold/spillover wrong");
        });
        Test("M6 Enhanced Ivory Horn requires three physical/wild resources and removes modifier",()=>{
            var s=Start(true);s=Settle(Reveal(s,"01100"));var horn=Find(s,"01100");foreach(var id in s.Zones[Zone.Hand].ToArray())Move(s,id,Zone.PlayerDeck);
            var strength=Put(s,"01090",Zone.Hand);var back=Put(s,"01003",Zone.Hand);var genius=Put(s,"01089",Zone.Hand);
            Check(e.VillainAttack(s)==3,"Horn attack modifier missing");s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,horn));
            Reject(s,new(CommandKind.PlayCard,s.Player.Id,horn,CardIds:[strength,genius]));
            s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,horn,CardIds:[strength,back]));Check(e.VillainAttack(s)==2&&s.Cards[horn].Zone==Zone.EncounterDiscard,"Horn cost/effect wrong");
        });
        Test("M6 Rhino II carries attachments/statuses, searches side scheme, drops excess, then wins",()=>{
            var s=Start(true);s.Villain.Health=1;var old=s.Villain.CardId;var web=Put(s,"01009",Zone.Upgrades);s.Cards[web].AttachedTo=old;s.Villain.Status.Confused=1;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:old));Check(s.Villain.Stage==2&&s.Villain.Health==15&&s.Villain.Status.Confused==1&&s.Cards[web].AttachedTo==s.Villain.CardId,"Stage carryover or excess damage wrong");
            s=Settle(s);Check(s.Zones[Zone.SideSchemes].Any(id=>e.Definition(s,id).Id=="01107")&&s.Cards[Find(s,"01107")].Counters["threat"]==3,"Stage setup omitted side scheme");
            Operations.Ready(s,s.Player.IdentityId);s.Villain.Health=1;s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));Check(s.Result=="Victory"&&s.Queue.Count==0&&s.Phase==Phase.GameOver,"Final villain defeat not terminal");Reject(s,new(CommandKind.EndTurn,s.Player.Id));
        });
        Test("M6 main scheme and hero defeat clear continuations; Great Responsibility can prevent scheme loss",()=>{
            var s=Start();s.MainScheme.Threat=6;EndPlayer(ref s);s=Settle(s);Check(s.Result=="Defeat"&&s.Player.Health==10,"Threat threshold did not end game before activation");
            var t=Start(true);t.MainScheme.Threat=6;Put(t,"01061",Zone.Hand);t=e.BeginThreat(t,t.MainScheme.CardId,1);t=Apply(t,new(CommandKind.Interrupt,t.Player.Id,Find(t,"01061"),DecisionId:t.Window!.Id));Check(t.Phase!=Phase.GameOver&&t.MainScheme.Threat==6&&t.Player.Health==9,"Threat redirection came after loss");
            var u=Start(true);u.Player.Health=1;Top(u,"01104");u=Settle(e.ActivateEnemy(u,u.Villain.CardId,true));Check(u.Result=="Defeat"&&u.Queue.Count==0&&u.Activation is null,"Hero defeat left pending effects");
        });
        Test("M6 encounter exhaustion excludes resolving/boost cards and adds acceleration",()=>{
            var s=Start();var boost=Find(s,"01102");foreach(var id in s.Zones[Zone.EncounterDeck].Where(id=>id!=boost).ToArray())Move(s,id,Zone.EncounterDiscard);
            s=e.ActivateEnemy(s,s.Villain.CardId,false);Check(s.Acknowledgment?.Kind=="SchemeComplete"&&s.Counters["acceleration"]==1&&s.Cards[boost].Zone==Zone.EncounterDiscard&&!s.Zones[Zone.EncounterDeck].Contains(boost),"Boost reentered reshuffle");
            s=Settle(s);Check(s.Cards[boost].Zone==Zone.EncounterDiscard,"Resolved boost not discarded");
        });
        Test("M6 minion reveal choices, toughness, hero-only Shocker, guard and quickstrike",()=>{
            var s=Start();s=Settle(Reveal(s,"01103"));Check(s.Player.Health==10,"Shocker damaged alter ego");s=Settle(Reveal(s,"01102"));Check(s.Cards[Find(s,"01102")].Status.Tough==1,"Sandman lacks toughness");
            s=Settle(Reveal(s,"01110"),_=>"threat");Check(s.MainScheme.Threat==1,"Bomber threat branch wrong");
            var t=Start(true);t=Settle(Reveal(t,"01103"));Check(t.Player.Health==9,"Shocker failed to damage hero");t=Settle(Reveal(t,"01167"));Check(t.Player.Health==6,"Vulture quickstrike missing");t=Settle(Reveal(t,"01101"));Check(!e.EnemyTargets(t,true).Contains(t.Villain.CardId),"Mercenary guard ignored");
        });
        Test("M6 Stampede and Sweeping Swoop boost stun only characters actually damaged",()=>{
            foreach(var defense in new[]{false,true})
            {
                var s=Start(true);Top(s,"01168");s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true),defender:defense?s.Player.IdentityId:"none");Check(s.Player.Status.Stunned==(defense?0:1),"Boost stun ignored actual damage");
                var t=Start(true);Top(t,"01104");t=Settle(Reveal(t,"01106"),defender:defense?t.Player.IdentityId:"none");Check(t.Player.Status.Stunned==(defense?0:1),"Stampede stun ignored actual damage");
            }
        });
        Test("M6 optional obligation flip does not use form-change limit; exhausted Parker must take alternate branch",()=>{
            var s=Start(true);s=Settle(Reveal(s,"01165"),x=>x.Decision!.Options.Any(o=>o.Value=="flip")?"flip":"remove");Check(s.Player.Form==Form.AlterEgo&&!s.Cards[s.Player.IdentityId].Ready&&s.Cards[Find(s,"01165")].Zone==Zone.Removed,"Obligation removal wrong");
            var t=Start();Exhaust(t,t.Player.IdentityId);var hand=t.Zones[Zone.Hand].Count;t=Settle(Reveal(t,"01165"));Check(t.Zones[Zone.Hand].Count<=hand-1&&t.Cards[Find(t,"01165")].Zone!=Zone.Removed,"Exhausted Parker removed obligation");
        });
        Test("M6 Shadows reveals nemesis, quickstrikes, captures/returns random card, and shuffles remaining set",()=>{
            var s=Start(true);var hand=s.Zones[Zone.Hand].Count;s=Settle(Reveal(s,"01190"));Check(s.Zones[Zone.Minions].Contains(Find(s,"01167"))&&s.Player.Health==7,"Nemesis quickstrike missing");
            var robbery=Find(s,"01166");Check(s.Zones[Zone.SideSchemes].Contains(robbery)&&s.Zones[Zone.Captured].Count==1&&s.Zones[Zone.Hand].Count==hand-1,"Highway Robbery capture missing");Check(!s.Zones[Zone.SetAside].Any(id=>e.Catalog.Nemesis.ContainsKey(e.Definition(s,id).Id)),"Nemesis cards not shuffled in");
            s.Cards[robbery].Counters["threat"]=1;s=Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:robbery));Check(s.Zones[Zone.Captured].Count==0&&s.Zones[Zone.Hand].Count==hand,"Robbery defeat did not return card");
        });
        Test("M6 Explosion allocates damage before tough prevention and treachery cancellation prevents all effects",()=>{
            var s=Start(true);s=Settle(Reveal(s,"01109"));var cat=Put(s,"01002",Zone.Allies);s.Cards[cat].Status.Tough=1;s=Settle(Reveal(s,"01111"),_=>cat);Check(s.Cards[cat].Zone==Zone.Allies&&s.Cards[cat].Damage==0&&s.Cards[cat].Status.Tough==0,"Explosion applied allocations as separate damage packets");
            var t=Start(true);Put(t,"01004",Zone.Hand);var energy=Put(t,"01088",Zone.Hand);t=Ack(Reveal(t,"01190"));Check(t.Window?.Kind==WindowKind.Treachery,"Missing cancellation window");t=Apply(t,new(CommandKind.Interrupt,t.Player.Id,Find(t,"01004"),CardIds:[energy],DecisionId:t.Window!.Id));Check(t.Zones[Zone.SetAside].Count==6&&t.Zones[Zone.Captured].Count==0,"Cancelled Shadows resolved nemesis effects");
        });
        Test("M6 conditional treacheries heal, confuse, surge, discard upgrades and count distinct resources",()=>{
            var s=Start();s.Villain.Health=8;s=Settle(Reveal(s,"01104"));Check(s.Villain.Health==12,"Heal four missing");
            s=Settle(Reveal(s,"01112"));Check(s.Player.Status.Confused==1,"False Alarm did not confuse alter ego");
            var extra=Find(s,"01102");Top(s,"01102");s=Settle(Reveal(s,"01112"));Check(s.Cards[extra].Zone==Zone.Minions,"Already confused did not surge");
            var t=Start();var support=Put(t,"01006",Zone.Supports);t=Settle(Reveal(t,"01188"),_=>support);Check(t.Cards[support].Zone==Zone.PlayerDiscard,"Caught Off Guard left chosen support");
            var u=Start();foreach(var card in u.Zones[Zone.Hand].ToArray())Move(u,card,Zone.PlayerDeck);Put(u,"01088",Zone.Hand);u=Settle(Reveal(u,"01169"));Check(u.MainScheme.Threat==1&&u.Zones[Zone.Hand].Count==0,"Double printed energy counted as two resource types");
            var v=Start(true);v=Settle(Reveal(v,"01168"));Check(v.Player.Status.Stunned==1,"Normal Sweeping Swoop did not stun hero");
            var w=Start();w=Settle(Reveal(w,"01168"));Check(w.Player.Status.Stunned==0,"Normal Sweeping Swoop stunned alter ego");
        });
        Test("M6 Gang-Up activates every current minion; Emergency cannot interrupt a minion scheme",()=>{
            var s=Start(true);s.Player.MaxHealth=s.Player.Health=30;Put(s,"01101",Zone.Minions);Put(s,"01110",Zone.Minions);Top(s,"01104");
            s=Settle(Reveal(s,"01189"));Check(s.Player.Health==26,"Gang-Up omitted or duplicated an attacker");
            var t=Start();var minion=Put(t,"01110",Zone.Minions);Put(t,"01085",Zone.Hand);t=e.ActivateEnemy(t,minion,false);Check(t.Window is null&&t.MainScheme.Threat==1,"Emergency was offered for a minion scheme");t=Settle(t);
        });
        Test("M6 side-scheme hazard deals extra cards and acceleration increases start threat",()=>{
            var s=Start();s.MainScheme.Limit=100;s=Settle(Reveal(s,"01107"));s=Settle(Reveal(s,"01166"));
            var start=s.Events.Count;s.Villain.Status.Confused=1;EndPlayer(ref s);s=Settle(s);
            Check(s.Events.Skip(start).Any(x=>x.Kind=="Threat"&&x.Amount==2)||s.MainScheme.Threat>=2,"Acceleration omitted");
            Check(s.Events.Skip(start).Count(x=>x.Kind=="Notice"&&x.Message.StartsWith("Revealed "))>=2,"Hazard did not deal an extra encounter");
        });
        Test("M6 defense confirmation validates the active boost pause and survives checkpoint",()=>{
            var s=Start(true);s=e.ActivateEnemy(s,s.Villain.CardId,true);s=Choose(s,"pass");
            Reject(s,new(CommandKind.Defend,s.Player.Id,TargetId:"confirm",DecisionId:s.Activation!.Id));
            s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));
            s=e.Restore(e.Checkpoint(s));var command=new Command(CommandKind.Defend,s.Player.Id,TargetId:"confirm",DecisionId:s.Activation!.Id);
            s=Apply(s,command);Reject(s,command);s=Settle(s);Check(s.Player.Health<10,"Confirmation failed to resolve attack");
        });
        Test("M6 ordinary deterministic games reach terminal results across varied encounter orders",()=>{
            for(uint seed=1;seed<=30;seed++)
            {
                var s=e.Create("complete",seed);s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
                for(var turn=0;turn<20&&s.Phase!=Phase.GameOver;turn++)
                {
                    if(s.Player.Form==Form.AlterEgo)s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
                    var target=e.EnemyTargets(s,true).FirstOrDefault();if(target is not null&&GameEngine.CanAttack(s))s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:target));s=Settle(s);
                    if(s.Phase==Phase.GameOver)break;EndPlayer(ref s);s=Settle(s);
                }
                Check(s.Phase==Phase.GameOver,"Game failed to finish for seed "+seed);e.Validate(s);
            }
        });
    }
}
