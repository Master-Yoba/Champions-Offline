using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class ValidationChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        void Test(string name,Action run)=>tests.Add((name,()=>{run();return Task.CompletedTask;}));
        GameState Apply(GameState s,Command c){var r=e.Apply(s,c);Check(r.Accepted,r.Error??"Rejected");return r.State;}
        void Reject(GameState s,Command c){var before=e.Checkpoint(s);var r=e.Apply(s,c);Check(!r.Accepted&&e.Checkpoint(r.State)==before,"Rejected command changed state");}
        GameState Start(){var s=e.Create("validation",73);return Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));}
        string Put(GameState s,string code,Zone z){var id=s.Cards.Values.First(c=>c.DefinitionId==code).Id;Move(s,id,z);return id;}
        GameState Ack(GameState s)=>Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment!.Id));
        Test("Validation missing additive checkpoint fields default and unknown reveal history is rejected",()=>{
            var s=Start();
            var node=System.Text.Json.Nodes.JsonNode.Parse(e.Checkpoint(s))!;node.AsObject().Remove("EncounterReveals");
            s=e.Restore(node.ToJsonString());Check(s.EncounterReveals.Count==0,"Missing additive field did not default");
            s.EncounterReveals.Add("unknown");try{e.Checkpoint(s);throw new Exception("Unknown revealed card accepted");}catch(InvalidDataException){}
        });
        Test("Validation fully defended normal Rhino skips Backflip and rejects stale defense",()=>{
            var s=Start();s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));Put(s,"01003",Zone.Hand);
            var boost=Put(s,"01104",Zone.EncounterDeck);s.Zones[Zone.EncounterDeck].Remove(boost);s.Zones[Zone.EncounterDeck].Insert(0,boost);
            s=e.ActivateEnemy(s,s.Villain.CardId,true);var d=s.Decision!;s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:d.Id,ChoiceId:d.Options.Single(o=>o.Value=="pass").Id));
            s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:s.Player.IdentityId,DecisionId:s.Activation!.Id));
            var confirm=new Command(CommandKind.Defend,s.Player.Id,TargetId:"confirm",DecisionId:s.Activation!.Id);
            s=Apply(e.Restore(e.Checkpoint(s)),confirm);
            Check(s.Window is null&&s.Acknowledgment?.Kind=="ActivationComplete"&&s.Player.Health==10,"Zero damage offered Backflip or lost continuation");Reject(s,confirm);
        });
        Test("Validation Team spends its counter only after a checkpointed multi-scheme selection",()=>{
            var s=Start();s.MainScheme.Threat=2;var side=Put(s,"01166",Zone.SideSchemes);s.Cards[side].Counters["threat"]=3;
            var team=Put(s,"01064",Zone.Supports);s.Cards[team].Counters["snoop"]=1;
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,team));
            Check(!s.Cards[team].Ready&&s.Cards[team].Counters["snoop"]==1&&s.Decision!.Options.Count==2,"Counter spent before selection");
            var select=new Command(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:s.Decision.Options.Single(o=>o.Value==side).Id);
            s=Apply(e.Restore(e.Checkpoint(s)),select);Check(s.Cards[team].Zone==Zone.PlayerDiscard&&s.Cards[side].Counters["threat"]==2&&s.MainScheme.Threat==2,"Wrong counter or target");Reject(s,select);
        });
        Test("Validation refill reset acknowledgment precedes readying and survives reload exactly once",()=>{
            var s=Start();var mansion=Put(s,"01091",Zone.Supports);Exhaust(s,mansion);
            foreach(var id in s.Zones[Zone.Hand].ToArray())Move(s,id,Zone.PlayerDiscard);
            foreach(var id in s.Zones[Zone.PlayerDeck].Skip(1).ToArray())Move(s,id,Zone.PlayerDiscard);
            s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));
            Check(s.Phase==Phase.Player&&s.Acknowledgment?.Kind=="EncounterCardDealt"&&!s.Cards[mansion].Ready&&s.Zones[Zone.DealtEncounter].Count==1,"Reset boundary differs");
            var random=s.Random.Position;var hand=s.Zones[Zone.Hand].ToArray();var ack=new Command(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment!.Id);
            s=Apply(e.Restore(e.Checkpoint(s)),ack);Check(s.Phase==Phase.Villain&&s.Cards[mansion].Ready&&s.Random.Position==random&&s.Zones[Zone.Hand].SequenceEqual(hand)&&s.Zones[Zone.DealtEncounter].Count==1,"Reload repeated reset or missed readying");Reject(s,ack);
        });
        // Q1: the live game's extra zero-threat window (VAL-006) is not a rule; after the threat is placed, none opens.
        Test("Validation phase-start threat placement opens no zero-threat follow-up (Q1)",()=>{
            var s=Start();s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));Put(s,"01061",Zone.Hand);
            while(s.Zones[Zone.Hand].Count>5)Move(s,s.Zones[Zone.Hand].First(id=>e.Definition(s,id).Id!="01061"),Zone.PlayerDeck);
            s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));s=Apply(s,new(CommandKind.ConfirmDiscard,s.Player.Id));s=Ack(s);
            var decline=new Command(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window!.Id);s=Apply(s,decline);
            Check(s.MainScheme.Threat==1&&s.Window is not {Kind:WindowKind.ThreatPlacement,Amount:0}&&s.Player.Health==10,"No zero-threat follow-up window");Reject(s,decline);
        });
        Test("Validation Haymaker payment preserves completed Daredevil attack and Mansion draw",()=>{
            var s=Start();s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
            foreach(var id in s.Zones[Zone.Hand].ToArray())Move(s,id,Zone.PlayerDeck);
            var dare=Put(s,"01058",Zone.Allies);var mansion=Put(s,"01091",Zone.Supports);var merc=Put(s,"01101",Zone.Minions);
            var hay=Put(s,"01087",Zone.Hand);var intuition=Put(s,"01065",Zone.Hand);var room=Put(s,"01063",Zone.Hand);var kick=Put(s,"01005",Zone.PlayerDeck);
            s.Zones[Zone.PlayerDeck].Remove(kick);s.Zones[Zone.PlayerDeck].Insert(0,kick);
            s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,dare,merc));s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,mansion));
            var deck=s.Zones[Zone.PlayerDeck].ToArray();s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,hay));
            s=Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,hay,CardIds:[intuition,room]));
            Check(s.Cards[merc].Damage==2&&s.Cards[dare].Damage==1&&!s.Cards[dare].Ready&&!s.Cards[mansion].Ready&&s.Zones[Zone.Hand].Contains(kick)&&s.Zones[Zone.PlayerDeck].SequenceEqual(deck),"Payment rolled back completed actions");
            // Resolving until its effect finishes (Q3.1: every event, not only tracked ones).
            Check(s.Decision is not null&&s.Cards[hay].Zone==Zone.Resolving,"Payment failed to resolve normally");
        });
    }
}
