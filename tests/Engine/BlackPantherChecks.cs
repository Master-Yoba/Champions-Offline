using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C3c; RR Appendix II, Move, Choose (Option), Retaliate, FAQ Ancestral Knowledge/Vibranium Suit.
// Each command resumes a serialized checkpoint, including every sequence, target and payment choice.
static class BlackPantherChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);var setup=new GameSetup("black-panther","black-panther-protection-core","rhino","standard",["bomb_scare"]);
        void Check(bool ok,string msg)=>Kit.Check(ok,msg);
        void Test(string name,Action run)=>tests.Add(("C3c "+name,()=>{run();return Task.CompletedTask;}));
        GameState Apply(GameState s,Command c)=>k.Apply(e.Restore(e.Checkpoint(s)),c);
        GameState Start(bool hero=true){var s=k.Start(setup,5,hero);k.ClearHand(s);s.MainScheme.Limit=100;s.Villain.Health=s.Villain.MaxHealth=100;return s;}
        string Put(GameState s,string code,Zone zone=Zone.Hand)=>k.Put(s,code,zone);
        GameState Choose(GameState s,string value)=>Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:s.Decision.Options.Single(o=>o.Value==value).Id));
        GameState Play(GameState s,string id,List<string>? pay=null){s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id));return Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,CardIds:pay??[]));}
        GameState Use(GameState s,string id)=>Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
        GameState Settle(GameState s)=>k.Settle(e.Restore(e.Checkpoint(s)));
        GameState ToPause(GameState s){while(s.Acknowledgment is not null)s=k.Ack(s);return s;}
        GameState Interrupt(GameState s,string? id=null,List<string>? pay=null)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,id,CardIds:pay,DecisionId:s.Window!.Id));
        GameState Forever(GameState s,string upgrade,string code="01043a") {s=Play(s,Put(s,code),[Put(s,"01044")]);return Choose(s,upgrade);}

        Test("Foresight follows mulligan, searches only Black Panther upgrades and shuffles",()=>{
            var s=e.Create("foresight",5,setup:setup);Check(s.Decision is null&&s.Zones[Zone.Hand].Count==6,"No setup search before mulligan");
            s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));var options=s.Decision!.Options.Where(o=>o.Value!="done").ToList();
            Check(options.Count>0&&options.All(o=>e.HasTrait(s,o.Value,"Black Panther")&&e.Definition(s,o.Value).Type=="upgrade"),"Only eligible deck upgrades");
            var random=s.Random.State;s=Choose(s,options[0].Value);Check(s.Zones[Zone.Hand].Count==7&&s.Random.State!=random,"Search after drawing adds seventh card and shuffles");
            var none=e.Create("no-find",5,setup:setup);none=Apply(none,new(CommandKind.Mulligan,none.Player.Id,CardIds:[]));none=Choose(none,"done");Check(none.Zones[Zone.Hand].Count==6,"May fail a hidden-zone search");
        });
        Test("Shuri optionally searches any upgrade; Golden City draws in alter-ego only",()=>{
            var s=Start(false);var shuri=Put(s,"01041");s=Play(s,shuri,[Put(s,"01044")]);s=Choose(s,"search");
            var selected=s.Decision!.Options.First(o=>o.Value!="done").Value;s=Choose(s,selected);Check(s.Zones[Zone.Hand].Contains(selected),"Upgrade added");
            var city=Put(s,"01045",Zone.Supports);var n=s.Zones[Zone.Hand].Count;s=Use(s,city);Check(s.Zones[Zone.Hand].Count==n+2&&!s.Cards[city].Ready,"City exhausts to draw two");
            var hero=Start();city=Put(hero,"01045",Zone.Supports);Check(!e.CanUseAbility(hero,city),"Alter-ego only");
            var pass=Start();shuri=Put(pass,"01041");pass=Play(pass,shuri,[Put(pass,"01044")]);pass=Choose(pass,"pass");Check(pass.Decision is null,"May pass response");
        });
        Test("Ancestral Knowledge excludes same-title variants and its resolving event, supports early finish",()=>{
            var s=Start(false);var a=Put(s,"01043a",Zone.PlayerDiscard);Put(s,"01043b",Zone.PlayerDiscard);var energy=Put(s,"01088",Zone.PlayerDiscard);
            var knowledge=Put(s,"01042");s=Play(s,knowledge,[Put(s,"01044")]);Check(!s.Decision!.Options.Any(o=>o.Value==knowledge),"Cannot select resolving event");
            s=Choose(s,a);Check(!s.Decision!.Options.Any(o=>s.Cards.TryGetValue(o.Value,out var c)&&e.Definition(s,c.Id).Name=="Wakanda Forever!"),"FAQ: variants share title");
            s=Choose(s,energy);s=Choose(s,"done");Check(s.Zones[Zone.PlayerDeck].Contains(a)&&s.Zones[Zone.PlayerDeck].Contains(energy),"Chosen cards shuffled in");
            var hero=Start();var c=Put(hero,"01042");Put(hero,"01088",Zone.PlayerDiscard);Check(!e.CanPlay(hero,c,out _),"Alter-ego only");
        });
        Test("Wakanda Forever resolves targets before the next Special and doubles only the final step",()=>{
            var s=Start();s.Player.Health=7;s.MainScheme.Threat=5;var claws=Put(s,"01047",Zone.Upgrades);var suit=Put(s,"01049",Zone.Upgrades);var genius=Put(s,"01048",Zone.Upgrades);var daggers=Put(s,"01046",Zone.Upgrades);
            s=Play(s,Put(s,"01043a"),[Put(s,"01044")]);s=Choose(s,claws);Check(s.Decision!.SourceId==claws,"Attack target before next Special");s=Choose(s,s.Villain.CardId);
            s=Choose(s,suit);s=Choose(s,s.Villain.CardId);s=Choose(s,genius);s=Choose(s,s.MainScheme.CardId);s=Choose(s,daggers);s=Settle(s);
            Check(s.Villain.Health==95&&s.Player.Health==8&&s.MainScheme.Threat==4,"2 claws +1 suit +2 final daggers, heal1 and thwart1");
            Check(s.Cards[claws].Ready&&s.Cards[suit].Ready,"Specials do not exhaust");
        });
        Test("Every Wakanda Forever code and final Claws, Genius and Suit bonuses work",()=>{
            foreach(var code in new[]{"01043a","01043b","01043c","01043d"}){
                var s=Start();var claws=Put(s,"01047",Zone.Upgrades);s=Forever(s,claws,code);s=Choose(s,s.Villain.CardId);Check(s.Villain.Health==96,"Final Claws deals4: "+code);
            }
            var t=Start();t.MainScheme.Threat=4;var genius=Put(t,"01048",Zone.Upgrades);t=Forever(t,genius);t=Choose(t,t.MainScheme.CardId);Check(t.MainScheme.Threat==2,"Final Genius removes2");
            var v=Start();v.Player.Health=8;var suit=Put(v,"01049",Zone.Upgrades);v.Villain.Status.Tough=1;v=Forever(v,suit);v=Choose(v,v.Villain.CardId);Check(v.Player.Health==10&&v.Villain.Health==100&&v.Villain.Status.Tough==0,"Suit heals2 and Tough prevents moved damage");
        });
        Test("Special attack/thwart status replacements, Guard and Killmonger immunity",()=>{
            var s=Start();s.Player.Status.Stunned=1;var claws=Put(s,"01047",Zone.Upgrades);s=Settle(Forever(s,claws));Check(s.Player.Status.Stunned==0&&s.Villain.Health==100,"Stunned replaces Claws");
            s=Start();s.Player.Status.Confused=1;s.MainScheme.Threat=3;var genius=Put(s,"01048",Zone.Upgrades);s=Settle(Forever(s,genius));Check(s.MainScheme.Threat==3&&s.Player.Status.Confused==0,"Confused replaces Genius");
            s=Start();claws=Put(s,"01047",Zone.Upgrades);var guard=Put(s,"01101",Zone.Minions);s=Forever(s,claws);Check(s.Decision!.Options.All(o=>o.Value==guard),"Guard blocks villain target");
            s=Start();var daggers=Put(s,"01046",Zone.Upgrades);var kill=Put(s,"01157",Zone.Minions);s.Cards[kill].Status.Tough=1;s=Settle(Forever(s,daggers));Check(s.Cards[kill].Damage==0&&s.Cards[kill].Status.Tough==1&&s.Villain.Health==98,"Immunity prevents damage before Tough");
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:kill));Check(s.Cards[kill].Status.Tough==0,"Basic attack is not an upgrade");
        });
        Test("Unresolvable Specials keep their sequence position; controlled victory advances both villain stages",()=>{
            var s=Start();var suit=Put(s,"01049",Zone.Upgrades);var forever=Put(s,"01043a");Put(s,"01044");
            Check(!e.CanPlay(s,forever,out _),"Suit alone without damage cannot change the game state");
            var claws=Put(s,"01047",Zone.Upgrades);s=Forever(s,claws);s=Choose(s,s.Villain.CardId);s.Player.Status.Stunned=1;
            s=Settle(Choose(s,suit));Check(s.Villain.Health==98&&s.Player.Status.Stunned==1,"Unavailable final Suit neither buffs Claws nor consumes Stunned");
            s=Start();claws=Put(s,"01047",Zone.Upgrades);s.Villain.Health=4;s=Forever(s,claws);s=Settle(Choose(s,s.Villain.CardId));Check(s.Villain.Stage==2,"Advance stage");
            s.Villain.Health=4;s=Forever(s,claws,"01043b");s=Settle(Choose(s,s.Villain.CardId));Check(s.Result=="Victory","Final-stage defeat clears sequence continuations");
        });
        Test("Black Panther retaliates only when attacked himself, including Tough and zero damage",()=>{
            var s=Start();s.Player.Status.Tough=1;var enemy=Put(s,"01101",Zone.Minions);s=Settle(e.ActivateEnemy(s,enemy,true));Check(s.Cards[enemy].Damage==1&&s.Player.Health==11,"Undefended hero retaliates despite Tough");
            s=Start();var ally=Put(s,"01076",Zone.Allies);enemy=Put(s,"01101",Zone.Minions);s=k.Settle(e.ActivateEnemy(s,enemy,true),defender:ally);Check(s.Cards[enemy].Damage==0,"Ally defended, no hero retaliate");
            s=Start(false);enemy=Put(s,"01101",Zone.Minions);s=Settle(e.ActivateEnemy(s,enemy,true));Check(s.Cards[enemy].Damage==0,"Alter-ego lacks Retaliate");
        });
        Test("Black Widow cancels minion and Surge effects, pays mental and reveals a replacement",()=>{
            var s=Start();var widow=Put(s,"01075",Zone.Allies);var mental=Put(s,"01089");var bad=Put(s,"01088");k.Top(s,Zone.EncounterDeck,"01101");
            var card=Put(s,"01158",Zone.EncounterDeck);s=ToPause(e.RevealEncounter(s,card));Check(s.Window!.Kind==WindowKind.EncounterReveal,"Before whole card resolves");
            k.Reject(s,new(CommandKind.Interrupt,s.Player.Id,widow,CardIds:[bad],DecisionId:s.Window.Id));
            s=Interrupt(s,widow,[mental]);s=Settle(s);Check(!s.Cards[widow].Ready&&s.Villain.Status.Tough==0&&s.Zones[Zone.Minions].Count==1,"Cancel Herb including Surge; reveal exactly replacement minion");
            var pass=Start();widow=Put(pass,"01075",Zone.Allies);Put(pass,"01089");card=Put(pass,"01101",Zone.EncounterDeck);pass=ToPause(e.RevealEncounter(pass,card));pass=Settle(Interrupt(pass));Check(pass.Zones[Zone.Minions].Contains(card)&&pass.Cards[widow].Ready,"Passing spends nothing");
        });
        Test("Black Widow can cancel a searched deck card before stage-reveal effects",()=>{
            var s=Start();var widow=Put(s,"01075",Zone.Allies);Put(s,"01089");var side=s.Zones[Zone.EncounterDeck].Single(id=>e.Definition(s,id).Id=="01107");s.Villain.Health=2;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));s=ToPause(s);
            Check(s.Window?.Kind==WindowKind.EncounterReveal&&s.Window.SourceId==side,"Rhino II searches deck; reveal can be cancelled");
            s=Interrupt(s,widow,[s.Zones[Zone.Hand].Single(id=>e.Definition(s,id).Id=="01089")]);s=Settle(s);
            Check(s.Zones[Zone.EncounterDiscard].Contains(side)&&!s.Zones[Zone.SideSchemes].Contains(side),"Cancelled searched side scheme never enters play");
        });
        Test("Get Behind Me cancels When Revealed, attacks instead and preserves Surge",()=>{
            var s=Start();var get=Put(s,"01078");var pay=Put(s,"01044");var before=s.MainScheme.Threat;var card=Put(s,"01178",Zone.EncounterDeck);var surge=k.Top(s,Zone.EncounterDeck,"01101");k.Top(s,Zone.EncounterDeck,"01186");
            s=ToPause(e.RevealEncounter(s,card));s=Interrupt(s,get,[pay]);s=Settle(s);Check(s.MainScheme.Threat==before&&s.Player.Health==9&&s.Zones[Zone.Minions].Contains(surge),"No reveal threat; attack (0-icon boost) and printed surge still resolve");
            var alter=Start(false);get=Put(alter,"01078");Put(alter,"01044");alter=e.BeginTreachery(alter,Put(alter,"01178",Zone.Resolving),[]);Check(alter.Window is null,"Hero interrupt unavailable in alter-ego");
        });
        Test("Counter-Punch and Indomitable follow hero defense; response effects finish before next response",()=>{
            var s=Start();var punch=Put(s,"01077");var ind=Put(s,"01082",Zone.Upgrades);var enemy=Put(s,"01157",Zone.Minions);
            s=e.ActivateEnemy(s,enemy,true);s=ToPause(s);s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:s.Player.IdentityId,DecisionId:s.Activation!.Id));s=ToPause(s);
            while(s.Window?.Kind!=WindowKind.HeroDefended){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is not null)s=Interrupt(s);else throw new Exception("No defense response");}
            Check(s.Cards[enemy].Damage==1,"Retaliate precedes responses");s=Interrupt(s,punch);Check(s.Cards[enemy].Damage==3,"Counter-Punch deals printed ATK before next response");s=Interrupt(s,ind);s=Settle(s);Check(s.Cards[s.Player.IdentityId].Ready&&s.Zones[Zone.PlayerDiscard].Contains(ind),"Indomitable discarded to ready");
        });
        Test("Protection resource bonus, Luke Toughness, Vest DEF and Med Team Uses",()=>{
            var s=Start();var luke=Put(s,"01076");s=Play(s,luke,[Put(s,"01079"),Put(s,"01044")]);Check(s.Cards[luke].Status.Tough==1,"Luke Toughness");
            var vest=Put(s,"01081");s=Play(s,vest,[Put(s,"01044")]);Check(e.Value(s,s.Player.IdentityId,Stat.Defense)==3,"Vest adds DEF");
            var team=Put(s,"01080");s=Play(s,team,[Put(s,"01079"),Put(s,"01044")]);Check(s.Cards[team].Counters["medical"]==3,"Three uses");
            for(var i=0;i<3;i++){s.Cards[team].Ready=true;s.Player.Health=7;s=Use(s,team);s=Choose(s,s.Player.IdentityId);Check(s.Player.Health==9,"Heals2");}
            Check(s.Zones[Zone.PlayerDiscard].Contains(team),"Discard after last counter");
        });
        Test("Affairs of State discards only Panther upgrades and omits an impossible alternative",()=>{
            var s=Start(false);var upgrade=Put(s,"01047",Zone.Upgrades);Put(s,"01081",Zone.Upgrades);var obligation=Put(s,"01155",Zone.EncounterDeck);s=ToPause(e.RevealEncounter(s,obligation));s=Choose(s,"discard");Check(s.Decision!.Options.Count==1,"Only Panther upgrade");s=Settle(Choose(s,upgrade));Check(s.Zones[Zone.PlayerDiscard].Contains(upgrade),"Chosen upgrade discarded");
            s=Start(false);obligation=Put(s,"01155",Zone.EncounterDeck);s=ToPause(e.RevealEncounter(s,obligation));Check(s.Decision!.Options.All(o=>o.Value=="remove"),"No invalid discard choice");s=Settle(Choose(s,"remove"));Check(s.Zones[Zone.Removed].Contains(obligation),"Exhaust/remove branch");
        });
        Test("Ritual Combat counts numeric boost icons and restricts the damage option to hero form",()=>{
            foreach(var hero in new[]{true,false}){
                var s=Start(hero);k.Top(s,Zone.EncounterDeck,"01101");var amount=1+e.Catalog.Definitions["01101"].Boost;var ritual=Put(s,"01159",Zone.EncounterDeck);s=ToPause(e.RevealEncounter(s,ritual));
                Check(s.Decision!.Options.Any(o=>o.Value=="damage")==hero,"Hero target eligibility");var threat=s.MainScheme.Threat;s=Settle(Choose(s,"threat"));Check(s.MainScheme.Threat==threat+amount,"Boost icons plus1 threat");
            }
        });
    }
}
