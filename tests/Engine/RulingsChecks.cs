using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Official FFG rulings applied to content before C5.5 (docs/rules/rulings.md), and the Rules
// Reference v1.8 surge definition they rely on.
static class RulingsChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("Rulings "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(string identity,string scenario,bool hero=true){var s=k.Start(k.Setup(identity,scenario),5,hero);k.ClearHand(s);return s;}
        GameState Restored(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Restored(s),c);
        GameState Settle(GameState s)=>k.Settle(Restored(s));
        GameState Play(GameState s,string id,List<string>? paid=null,string? target=null){s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,target));return Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,target,CardIds:paid??[]));}
        string Fresh(GameState s,string code,Zone zone){var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        GameState Until(GameState s,WindowKind kind){for(var i=0;i<20&&s.Window?.Kind!=kind;i++){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is not null)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window.Id));else break;}return s;}

        Test("a fixed number of encounter discards continues through the deck reset (Wicked Ambitions)",()=>
        {
            var s=Start("spider-man","mutagen-formula");foreach(var c in s.Zones[Zone.EncounterDeck].ToArray())Move(s,c,Zone.Removed);
            var only=Fresh(s,"01186",Zone.EncounterDeck);Fresh(s,"01187",Zone.EncounterDiscard);Fresh(s,"01188",Zone.EncounterDiscard);var before=s.Counters.GetValueOrDefault("acceleration");
            var ambitions=Fresh(s,"02032",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,ambitions));
            Check(s.Counters.GetValueOrDefault("acceleration")==before+1&&s.Zones[Zone.EncounterDiscard].Count>=2,"Discarding went on after the reset");
        });
        Test("Energy Daggers hits only the active villain of The Wrecking Crew",()=>
        {
            var s=Start("black-panther","wrecking-crew");var daggers=k.Put(s,"01046",Zone.Upgrades);var healths=s.Villains.Select(v=>v.Health).ToList();
            s=Settle(Play(s,k.Put(s,"01043a",Zone.Hand),[k.Put(s,"01044",Zone.Hand)]));
            Check(s.Villain.Health==healths[s.ActiveVillain]-2&&s.Villains.Where((_,i)=>i!=s.ActiveVillain).Select(v=>v.Health).SequenceEqual(healths.Where((_,i)=>i!=s.ActiveVillain)),"Active villain only");
        });
        Test("Hysteria gives no boost card to an I See You attack in alter-ego form",()=>
        {
            var s=Start("spider-man","mutagen-formula",hero:false);var hysteria=k.Put(s,"02020",Zone.Attachments);s.Cards[hysteria].AttachedTo=s.Villain.CardId;
            // Two-icon cards on top: any boost card given (the activation's or Hysteria's) would add 2 damage.
            var top=new[]{k.Top(s,Zone.EncounterDeck,"01111"),k.Top(s,Zone.EncounterDeck,"01111")};
            var see=Fresh(s,"02030",Zone.EncounterDeck);var hp=s.Player.Health;var before=s.Events.Count;s=Settle(e.RevealEncounter(s,see));
            Check(s.Events.Skip(before).Any(x=>x.Kind=="Activation")&&s.Player.Health==hp-e.Value(s,s.Villain.CardId,Stat.Attack),$"Green Goblin attacks with his printed ATK: {hp-s.Player.Health}");
            Check(!s.Events.Skip(before).Any(x=>x.Kind=="Boost")&&top.All(s.Zones[Zone.EncounterDeck].Contains),"No boost card given or revealed");
        });
        Test("Legal Practice needs a card to discard; Sonic Boom must spend when every character is exhausted",()=>
        {
            var s=Start("she-hulk","rhino",hero:false);var legal=k.Put(s,"01023",Zone.Hand);Check(!e.CanPlay(s,legal,out _),"Nothing to discard");
            s=Start("spider-man","klaw");foreach(var r in new[]{"01088","01089","01090"})Fresh(s,r,Zone.Hand);s.Cards[s.Player.IdentityId].Ready=false;
            var boom=Fresh(s,"01123",Zone.EncounterDeck);s=Until(e.RevealEncounter(s,boom),WindowKind.Treachery);if(s.Window is not null)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window.Id));
            Check(s.Decision is null||s.Decision.Options.All(o=>o.Value!="exhaust"),"Only spending can fully resolve");
        });
        Test("Tackle needs an enemy that can be stunned; Concussive Blow one that can be confused",()=>
        {
            var s=Start("ms-marvel","rhino");s.Villain.Status.Stunned=1;var tackle=k.Put(s,"05015",Zone.Hand);Check(!e.PlayTargets(s,tackle).Contains(s.Villain.CardId),"Stunned villain is no target");
            s.Villain.Status.Stunned=0;s.Villain.Status.Confused=1;var blow=k.Put(s,"05031",Zone.Hand);Check(!e.PlayTargets(s,blow).Contains(s.Villain.CardId)&&e.PlayTargets(s,tackle).Contains(s.Villain.CardId),"Confused villain is no target for Concussive Blow");
        });
        Test("Media Coverage repeats surge, a When Revealed ability (RR v1.8 Surge)",()=>
        {
            var s=Start("spider-man","risky-business");var media=k.Put(s,"02049",Zone.Attachments);s.Cards[media].AttachedTo=s.Player.IdentityId;
            foreach(var c in s.Zones[Zone.EncounterDeck].ToArray())Move(s,c,Zone.Removed);Fresh(s,"01186",Zone.EncounterDeck);Fresh(s,"01186",Zone.EncounterDeck);Fresh(s,"01186",Zone.EncounterDeck);
            var runner=k.Top(s,Zone.EncounterDeck,"01121");s=Settle(e.RevealEncounter(s,runner));
            Check(s.EncounterReveals.Count==3,"Weapons Runner and two surge cards: "+s.EncounterReveals.Count);
        });
    }
}
