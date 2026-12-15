using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class PlayerCardChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        void Test(string name,Action run)=>tests.Add((name,()=>{run();return Task.CompletedTask;}));
        GameState Apply(GameState s,Command c){var result=e.Apply(s,c);Check(result.Accepted,result.Error??"Command failed");return result.State;}
        void Reject(GameState s,Command c){var before=e.Checkpoint(s);var r=e.Apply(s,c);Check(!r.Accepted,"Invalid command accepted");Check(before==e.Checkpoint(r.State),"Invalid command mutated state");}
        string Find(GameState s,string code)=>s.Cards.Values.First(c=>c.DefinitionId==code&&c.Zone is Zone.PlayerDeck or Zone.Hand or Zone.EncounterDeck or Zone.SetAside).Id;
        string Put(GameState s,string code,Zone zone){var id=Find(s,code);Move(s,id,zone);return id;}
        GameState Arrange(params string[] hand){var s=e.Create("m5-tests",29);s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));foreach(var id in s.Zones[Zone.Hand].ToArray())Move(s,id,Zone.PlayerDeck);foreach(var code in hand)Put(s,code,Zone.Hand);return s;}
        GameState Hero(GameState s)=>Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
        GameState Choice(GameState s,string value){var d=s.Decision!;return Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:d.Id,ChoiceId:d.Options.Single(o=>o.Value==value).Id));}
        GameState Pay(GameState s,string code,string[]? resources=null,string? target=null)
        {
            var id=s.Zones[Zone.Hand].First(id=>e.Definition(s,id).Id==code);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id));
            var paid=resources is null?s.Zones[Zone.Hand].Where(c=>c!=id).ToList():resources.ToList();
            return Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,target,paid));
        }
        Test("M7 Nick Fury offers the observed zero-threat option without inventing threat",()=>{
            var s=Arrange("01084","01088","01089");s=Pay(s,"01084");
            Check(s.MainScheme.Threat==0&&s.Decision!.Options.Any(o=>o.Value=="threat"),"Zero-threat Fury option missing");
            s=Choice(e.Restore(e.Checkpoint(s)),"threat");Check(s.MainScheme.Threat==0&&s.Decision is null,"Zero-threat choice stalled or changed threat");
        });
        Test("M5 all frozen non-interrupt permanents can enter play; resources remain payment-only",()=>{
            foreach(var code in e.Catalog.PlayerDeck.Keys.Where(code=>e.Catalog.Definitions[code].Type is "ally" or "support" or "upgrade"))
            {
                var s=Hero(Arrange(code,"01088","01089","01090"));
                if(code=="01007")Put(s,"01110",Zone.Minions);
                Check(e.CanPlay(s,Find(s,code),out var reason),code+": "+reason);
                s=Pay(s,code);Check(s.Cards.Values.Any(c=>c.DefinitionId==code&&c.Zone is Zone.Allies or Zone.Supports or Zone.Upgrades),code+" not in play");
            }
            var r=Arrange("01088","01089","01090","01062");
            foreach(var id in r.Zones[Zone.Hand])Check(!e.CanPlay(r,id,out _),"Resource must not be played as an event");
        });
        Test("M5 Scientist pays without exhausting, cancels without spending, once per round across forms",()=>{
            var s=Arrange("01006","01008");var may=Find(s,"01006");
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,may));s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(s.RoundUses.Count==0,"Cancel spent Scientist");
            s=Pay(s,"01006",[s.Player.IdentityId]);Check(s.RoundUses["scientist"]==1&&s.Cards[s.Player.IdentityId].Ready,"Scientist cost wrong");
            Check(!e.ResourceAbilities(s).Any(a=>a.Id==s.Player.IdentityId),"Scientist reused");
            s=Hero(s);Check(!e.ResourceAbilities(s).Any(a=>a.Id==s.Player.IdentityId),"Scientist exposed in hero form");
        });
        Test("M5 The Power of Justice doubles only for Justice; For Justice mental and wild bonuses",()=>{
            var s=Hero(Arrange("01060","01062"));s.MainScheme.Threat=6;var power=Find(s,"01062");
            s=Pay(s,"01060",[power]);s=Choice(s,s.MainScheme.CardId);Check(s.MainScheme.Threat==2,"Wild bonus or doubled payment lost");
            var t=Hero(Arrange("01060","01088"));t.MainScheme.Threat=6;t=Pay(t,"01060");t=Choice(t,t.MainScheme.CardId);Check(t.MainScheme.Threat==3,"Energy incorrectly gave mental bonus");
            var u=Arrange("01084","01062","01088");var nick=Find(u,"01084");u=Apply(u,new(CommandKind.InitiatePlay,u.Player.Id,nick));
            Reject(u,new(CommandKind.PlayCard,u.Player.Id,nick,CardIds:[Find(u,"01062"),Find(u,"01088")]));
        });
        Test("M5 Web-Shooter hero resource, exhaustion and third-use discard",()=>{
            var s=Hero(Arrange("01006","01063","01007"));var shooter=Put(s,"01008",Zone.Upgrades);s.Cards[shooter].Counters["web"]=3;
            foreach(var code in new[]{"01006","01063","01007"})
            {
                if(code=="01007")Put(s,"01110",Zone.Minions);
                s=Pay(s,code,[shooter]);Check(!e.ResourceAbilities(s).Any(a=>a.Id==shooter),"Spent Web-Shooter remains available");
                if(s.Decision is not null)s=Choice(s,s.Zones[Zone.Minions][0]);
                Operations.Ready(s,shooter);
            }
            Check(s.Cards[shooter].Zone==Zone.PlayerDiscard,"Empty Web-Shooter not discarded");
            var a=Arrange();var web=Put(a,"01008",Zone.Upgrades);a.Cards[web].Counters["web"]=3;Check(!e.ResourceAbilities(a).Any(x=>x.Id==web),"Web-Shooter usable in alter ego");
        });
        Test("M5 Swinging Web Kick and Haymaker use hero attacks, guard, stun and tough",()=>{
            foreach(var (code,damage) in new[]{("01005",8),("01087",3)})
            {
                var s=Arrange(code,"01088","01089");Check(!e.CanPlay(s,Find(s,code),out _),"Hero event playable in alter ego");s=Hero(s);
                s=Pay(s,code);s=Choice(s,s.Villain.CardId);Check(s.Villain.Health==14-damage,"Incorrect attack damage");
            }
            var t=Hero(Arrange("01005","01088","01089"));var guard=Put(t,"01101",Zone.Minions);Check(!e.PlayTargets(t,Find(t,"01005")).Contains(t.Villain.CardId),"Guard ignored");
            t.Player.Status.Stunned=1;t=Pay(t,"01005");Check(t.Player.Status.Stunned==0&&t.Cards[guard].Damage==0,"Attack stun replacement failed");
        });
        Test("M5 Black Cat printed mental filter and zero attack consequential damage",()=>{
            var s=Arrange("01002","01088");var mental=Find(s,"01004");var wild=Find(s,"01062");
            s.Zones[Zone.PlayerDeck].Remove(mental);s.Zones[Zone.PlayerDeck].Remove(wild);s.Zones[Zone.PlayerDeck].InsertRange(0,[mental,wild]);
            s=Pay(s,"01002");Check(s.Cards[mental].Zone==Zone.Hand&&s.Cards[wild].Zone==Zone.PlayerDiscard,"Black Cat treated wild as printed mental");
            Check(s.Acknowledgment is {Kind:"PlayerDiscard"}&&s.Acknowledgment.Cards.SequenceEqual(new[]{mental,wild}),"Discard acknowledgment lost physical order");
            var ack=new Command(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment!.Id);
            Reject(s,new(CommandKind.AllyAttack,s.Player.Id,s.Zones[Zone.Allies][0],s.Villain.CardId));
            s=Apply(e.Restore(e.Checkpoint(s)),ack);Reject(s,ack);
            var cat=s.Zones[Zone.Allies][0];s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,cat,s.Villain.CardId));Check(s.Cards[cat].Damage==0&&s.Villain.Health==13,"Black Cat attack consequence wrong");
        });
        Test("M5 Aunt May alter-ego heal, exhaustion and bounded healing",()=>{
            var s=Arrange();var may=Put(s,"01006",Zone.Supports);s.Player.Health=8;
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,may));Check(s.Player.Health==10&&!s.Cards[may].Ready,"Aunt May wrong");
            Reject(s,new(CommandKind.UseAbility,s.Player.Id,may));Operations.Ready(s,may);s=Hero(s);s.Player.Health=5;Reject(s,new(CommandKind.UseAbility,s.Player.Id,may));
        });
        Test("M5 Spider-Tracer defeat trigger and Interrogation Room identity-only optional response",()=>{
            var s=Hero(Arrange("01007","01088"));s.MainScheme.Threat=6;var minion=Put(s,"01110",Zone.Minions);var room=Put(s,"01063",Zone.Supports);
            s=Pay(s,"01007");s=Choice(s,minion);var tracer=s.Zones[Zone.Upgrades][0];Check(s.Cards[tracer].AttachedTo==minion,"Tracer not attached");
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:minion));Check(s.MainScheme.Threat==3,"Tracer wrong");
            s=Choice(e.Restore(e.Checkpoint(s)),"use");Check(s.Acknowledgment?.Kind=="ForcedInterrupt","Tracer acknowledgment missing after Room");Check(s.MainScheme.Threat==2&&!s.Cards[room].Ready,"Interrogation did not exhaust");Check(s.Cards[tracer].Zone==Zone.PlayerDiscard,"Defeated attachment retained");
            var t=Arrange();var ally=Put(t,"01059",Zone.Allies);var m=Put(t,"01110",Zone.Minions);Put(t,"01063",Zone.Supports);t.MainScheme.Threat=4;t=Apply(t,new(CommandKind.AllyAttack,t.Player.Id,ally,m));Check(t.Decision is null&&t.MainScheme.Threat==4,"Ally defeat incorrectly triggered you response");
        });
        Test("M5 Webbed Up attachment restriction and status-before-forced-interrupt priority",()=>{
            var s=Hero(Arrange("01009","01088","01089"));s=Pay(s,"01009");s=Choice(s,s.Villain.CardId);var web=s.Zones[Zone.Upgrades][0];
            s.Villain.Status.Stunned=1;s=e.BeginAttack(s,s.Villain.CardId,3);Check(s.Cards[web].Zone==Zone.Upgrades&&s.Villain.Status.Stunned==0&&s.Decision is null,"Stun must replace attack before Webbed Up");
            s=e.BeginAttack(s,s.Villain.CardId,3);Check(s.Cards[web].Zone==Zone.PlayerDiscard&&s.Villain.Status.Stunned==1&&s.Decision is null,"Webbed Up replacement wrong");
        });
        Test("M5 Jessica Jones counts side schemes, ally exhaustion and consequential defeat",()=>{
            var s=Arrange();var jess=Put(s,"01059",Zone.Allies);var side=Put(s,"01108",Zone.SideSchemes);s.Cards[side].Counters["threat"]=4;s.MainScheme.Threat=4;
            Check(e.AllyThwart(s,jess)==2&&!e.SchemeTargets(s).Contains(s.MainScheme.CardId),"Side-scheme modifier or crisis ignored");
            s.Cards[jess].Damage=2;s=Apply(s,new(CommandKind.AllyThwart,s.Player.Id,jess,side));Check(s.Cards[side].Counters["threat"]==2&&s.Cards[jess].Zone==Zone.PlayerDiscard,"Ally consequence/defeat wrong");
        });
        // Q1: consequential damage follows the abilities the thwart triggered (RR v1.8); the live game applied it first.
        Test("Daredevil's response resolves before his consequential damage, which then defeats him",()=>{
            var s=Arrange();s.MainScheme.Threat=4;var dare=Put(s,"01058",Zone.Allies);s.Cards[dare].Damage=2;
            s=Apply(s,new(CommandKind.AllyThwart,s.Player.Id,dare,s.MainScheme.CardId));Check(s.Cards[dare].Zone==Zone.Allies&&s.Cards[dare].Damage==2&&s.Decision is {AllowPass:false},"The response comes first");
            var saved=e.Checkpoint(s);s=Choice(e.Restore(saved),s.Villain.CardId);Check(s.Villain.Health==13&&s.Cards[dare].Zone==Zone.PlayerDiscard,"Daredevil response/consequence wrong");
        });
        Test("M5 Mockingbird optional stun and uniqueness; fourth ally selects a discard",()=>{
            var s=Arrange("01083","01088","01089");Put(s,"01110",Zone.Minions);s=Pay(s,"01083");s=Choice(s,"pass");Check(s.Villain.Status.Stunned==0,"Optional stun was forced");
            var t=Arrange("01083","01088","01089");t=Pay(t,"01083");t=Choice(t,t.Villain.CardId);Check(t.Villain.Status.Stunned==1,"Mockingbird failed to stun");
            var u=Arrange("01084","01088","01089");var a=Put(u,"01002",Zone.Allies);Put(u,"01058",Zone.Allies);Put(u,"01059",Zone.Allies);
            u=Pay(u,"01084");Check(u.Zones[Zone.Allies].Count==4&&u.Decision is not null,"Ally replacement missing");Check(u.Decision!.Continuation!=EffectKind.FuryResponse,"Q1: the ally limit precedes Nick Fury's choice");u=Choice(e.Restore(e.Checkpoint(u)),a);Check(u.Zones[Zone.Allies].Count==3&&u.Decision?.Continuation==EffectKind.FuryResponse,"Ally replacement, then Fury's choice");var deck=u.Zones[Zone.PlayerDeck].Count;u=Choice(e.Restore(e.Checkpoint(u)),"draw");Check(u.Zones[Zone.PlayerDeck].Count==deck-3&&u.Zones[Zone.Allies].Count==3&&u.Decision is null,"Fury draw after the replacement");
            var v=Arrange("01083","01088","01089");Put(v,"01002",Zone.Allies);Put(v,"01058",Zone.Allies);Put(v,"01059",Zone.Allies);
            v=Pay(v,"01083");var bird=v.Zones[Zone.Allies].Single(id=>e.Definition(v,id).Id=="01083");v=Choice(v,bird);
            Check(v.Decision is null&&v.Villain.Status.Stunned==0,"Discarded entering ally still triggered its response");
        });
        Test("M5 Surveillance Team counter costs and depletion, Heroic Intuition max-one",()=>{
            var s=Arrange();var team=Put(s,"01064",Zone.Supports);s.Cards[team].Counters["snoop"]=1;s.MainScheme.Threat=3;
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,team));Check(s.MainScheme.Threat==2&&s.Cards[team].Zone==Zone.PlayerDiscard,"Surveillance cost or effect wrong");
            var t=Arrange("01065","01088");var held=t.Zones[Zone.Hand].First(id=>e.Definition(t,id).Id=="01065");var other=t.Zones[Zone.PlayerDeck].First(id=>e.Definition(t,id).Id=="01065");Move(t,other,Zone.Upgrades);Check(!e.CanPlay(t,held,out _),"Duplicate Heroic Intuition allowed");
        });
        Test("M5 First Aid accepts damaged characters and rejects undamaged targets",()=>{
            var s=Arrange("01086","01088");var ally=Put(s,"01058",Zone.Allies);s.Cards[ally].Damage=2;
            s=Pay(s,"01086");s=Choice(s,ally);Check(s.Cards[ally].Damage==0,"First Aid did not heal ally");
            var t=Arrange("01086","01088");Check(!e.CanPlay(t,Find(t,"01086"),out _),"First Aid without healable target");
        });
        Test("M5 Avengers Mansion draws once per ready; Helicarrier discount survives cancel then expires",()=>{
            var s=Arrange("01006");var mansion=Put(s,"01091",Zone.Supports);var heli=Put(s,"01092",Zone.Supports);
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,mansion));Check(s.Zones[Zone.Hand].Count==2,"Mansion draw wrong");Reject(s,new(CommandKind.UseAbility,s.Player.Id,mansion));
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,heli));var may=Find(s,"01006");s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,may));Check(s.Payment!.Cost==0,"Helicarrier discount absent");
            s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(e.PendingCostReductions(s)==1,"Cancel consumed discount");
            s=Pay(s,"01006",[]);Check(e.PendingCostReductions(s)==0,"Played card failed to consume discount");
        });
        Test("M5 Tenacity requires physical or wild, discards itself and readies hero atomically",()=>{
            var s=Hero(Arrange("01089","01090"));var tenacity=Put(s,"01093",Zone.Upgrades);Exhaust(s,s.Player.IdentityId);
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,tenacity));Reject(s,new(CommandKind.PlayCard,s.Player.Id,tenacity,CardIds:[Find(s,"01089")]));
            s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,tenacity,CardIds:[Find(s,"01090")]));Check(s.Cards[s.Player.IdentityId].Ready&&s.Cards[tenacity].Zone==Zone.PlayerDiscard,"Tenacity wrong");
        });
        Test("M5 Spider-Sense optional draw; Backflip prevents attack damage and rejects stale answers",()=>{
            var s=Hero(Arrange("01003"));var hand=s.Zones[Zone.Hand].Count;s=e.BeginAttack(s,s.Villain.CardId,5);s=Choice(s,"draw");Check(s.Zones[Zone.Hand].Count==hand+1,"Spider-Sense failed");
            var w=s.Window!;var back=Find(s,"01003");var command=new Command(CommandKind.Interrupt,s.Player.Id,back,DecisionId:w.Id);
            s=Apply(e.Restore(e.Checkpoint(s)),command);Check(s.Player.Health==10&&s.Window is null&&s.Cards[back].Zone==Zone.PlayerDiscard,"Backflip failed");Reject(s,command);
            var t=Hero(Arrange());var h=t.Zones[Zone.Hand].Count;t=e.BeginAttack(t,t.Villain.CardId,2);t=Choice(t,"pass");Check(t.Zones[Zone.Hand].Count==h&&t.Player.Health==8,"Spider-Sense pass wrong");
        });
        Test("M5 Enhanced Spider-Sense pays and cancels only the pending treachery continuation",()=>{
            var s=Hero(Arrange("01004","01088"));var treachery=s.Zones[Zone.EncounterDeck].First(id=>e.Definition(s,id).Type=="treachery");
            s=e.BeginTreachery(s,treachery,[new(EffectKind.Draw,s.Player.IdentityId,Amount:2)]);var before=s.Zones[Zone.Hand].Count;
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,Find(s,"01004"),CardIds:[Find(s,"01088")],DecisionId:s.Window!.Id));Check(s.Zones[Zone.Hand].Count==before-2&&s.Window is null,"Treachery cancellation failed");
            var t=Arrange("01004","01088");t=e.BeginTreachery(t,treachery,[]);Check(t.Window is null,"Hero interrupt offered in alter ego");
        });
        Test("M5 Emergency reduces villain scheme; Great Responsibility redirects threat to damage",()=>{
            var s=Hero(Arrange("01085","01061"));s=e.BeginScheme(s,3);s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,Find(s,"01085"),DecisionId:s.Window!.Id));
            Check(s.Window?.Kind==WindowKind.ThreatPlacement&&s.Window.Amount==2,"Emergency reduction wrong");
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,Find(s,"01061"),DecisionId:s.Window!.Id));Check(s.MainScheme.Threat==0&&s.Player.Health==8,"Great Responsibility redirect wrong");
            var t=Arrange("01085");t.Player.Status.Confused=1;t=e.BeginScheme(t,3);t=Apply(t,new(CommandKind.Interrupt,t.Player.Id,Find(t,"01085"),DecisionId:t.Window!.Id));Check(t.MainScheme.Threat==3&&t.Player.Status.Confused==0,"Confused should replace Emergency thwart");
        });
        Test("M5 ally defense takes attack damage and is defeated without damaging identity",()=>{
            var s=Arrange();var ally=Put(s,"01002",Zone.Allies);s=e.BeginAttack(s,s.Villain.CardId,3,ally);Check(s.Cards[ally].Zone==Zone.PlayerDiscard&&s.Player.Health==10,"Ally defense wrong");
        });
        Test("M5 end turn discards/draws to form hand size, readies, and stops at villain boundary",()=>{
            var s=Hero(Arrange("01088","01089","01090","01062","01003","01004"));var fury=Put(s,"01084",Zone.Allies);Exhaust(s,fury);Exhaust(s,s.Player.IdentityId);s.RoundUses["scientist"]=1;
            s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));Reject(s,new(CommandKind.ConfirmDiscard,s.Player.Id));
            s=Apply(s,new(CommandKind.DiscardCard,s.Player.Id,s.Zones[Zone.Hand][0]));s=Apply(s,new(CommandKind.ConfirmDiscard,s.Player.Id));
            Check(s.Phase==Phase.Villain&&s.Acknowledgment is not null&&s.Zones[Zone.Hand].Count==5&&s.Cards[fury].Ready&&s.Cards[s.Player.IdentityId].Ready,"End turn wrong");
            Check(s.Cards[fury].Zone==Zone.Allies&&s.RoundUses["scientist"]==1,"Round ended prematurely");
            s.Phase=Phase.VillainBoundary;s.Acknowledgment=null;s.Queue.Clear();s=e.CompleteRound(s);Check(s.Cards[fury].Zone==Zone.PlayerDiscard&&s.RoundUses.Count==0&&s.TurnUses.Count==0&&s.Round==2,"Nick Fury expiry or round limits wrong");
        });
        Test("M5 player deck recycling preserves instances and queues a real encounter card",()=>{
            var s=Arrange();var mansion=Put(s,"01091",Zone.Supports);
            foreach(var id in s.Zones[Zone.PlayerDeck].Skip(1).ToArray())Move(s,id,Zone.PlayerDiscard);
            var before=s.Cards.Keys.Order().ToArray();s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,mansion));
            Check(s.Zones[Zone.DealtEncounter].Count==1&&s.Zones[Zone.PlayerDeck].Count>0&&s.Zones[Zone.PlayerDiscard].Count==0,"Recycling/encounter debt wrong");Check(before.SequenceEqual(s.Cards.Keys.Order()),"Recycling changed instances");
        });
        Test("M5 every ally's printed attack/thwart consequences, exhaustion and status replacement",()=>{
            foreach(var code in e.Catalog.PlayerDeck.Keys.Where(code=>e.Catalog.Definitions[code].Type=="ally"))
            foreach(var attack in new[]{true,false})
            {
                var s=Arrange();s.MainScheme.Threat=6;var ally=Put(s,code,Zone.Allies);var d=e.Definition(s,ally);
                var command=new Command(attack?CommandKind.AllyAttack:CommandKind.AllyThwart,s.Player.Id,ally,attack?s.Villain.CardId:s.MainScheme.CardId);
                s=Apply(s,command);if(s.Decision is not null)s=Choice(s,s.Decision.Options.Any(o=>o.Value=="pass")?"pass":s.Villain.CardId);
                Check(s.Cards[ally].Damage==(attack?d.AttackConsequence:d.ThwartConsequence)&&!s.Cards[ally].Ready,code+" wrong consequence");
                Reject(s,command);
                var t=Arrange();var a=Put(t,code,Zone.Allies);
                if(attack)t.Cards[a].Status.Stunned=1;else t.Cards[a].Status.Confused=1;
                t=Apply(t,new(attack?CommandKind.AllyAttack:CommandKind.AllyThwart,t.Player.Id,a,attack?t.Villain.CardId:t.MainScheme.CardId));
                Check(t.Cards[a].Damage==0&&t.Villain.Health==14&&t.MainScheme.Threat==0&&t.Cards[a].Status.Stunned+t.Cards[a].Status.Confused==0,"Status replacement caused an effect/consequence");
            }
        });
        Test("M5 empty deck waits for a discard before resetting and dealing an encounter card",()=>{
            var s=Arrange();var mansion=Put(s,"01091",Zone.Supports);
            foreach(var id in s.Zones[Zone.PlayerDeck].Skip(1).ToArray())Move(s,id,Zone.Hand);
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,mansion));
            Check(s.Zones[Zone.DealtEncounter].Count==0&&s.Zones[Zone.PlayerDeck].Count==0,"Encounter penalty preceded the deck reset");
            s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));
            s=Apply(s,new(CommandKind.DiscardCard,s.Player.Id,s.Zones[Zone.Hand][0]));
            Check(s.Zones[Zone.DealtEncounter].Count==1&&s.Zones[Zone.PlayerDeck].Count==1,"First new discard did not reset deck");
            s=Apply(s,new(CommandKind.DiscardCard,s.Player.Id,s.Zones[Zone.Hand][0]));
            Check(s.Zones[Zone.DealtEncounter].Count==1&&s.Zones[Zone.PlayerDiscard].Count==1,"Later discard caused a duplicate reset");
        });
        Test("M5 Black Cat stops discarding when the player deck resets",()=>{
            var s=Arrange("01002","01088");
            foreach(var id in s.Zones[Zone.PlayerDeck].Skip(1).ToArray())Move(s,id,Zone.PlayerDiscard);
            s=Pay(s,"01002");
            Check(s.Zones[Zone.DealtEncounter].Count==1&&s.Zones[Zone.PlayerDiscard].Count==0&&s.Zones[Zone.Hand].Count==0,"Black Cat discarded from the newly shuffled deck");
        });
    }
}
