using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// G4: the statistics History reads from a finished game that the event log does not hold.
static class StatsChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("G4 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));

        Test("Statuses received are counted, survive a checkpoint and stay out of it while zero",()=>
        {
            var s=k.Start(GameSetup.Default,7,true);
            Check(!e.Checkpoint(s).Contains("Times")&&!e.Checkpoint(s).Contains("\"Stats\""),"A fresh game writes no statistics");
            s.Player.Status.Stunned=1;s.Player.Status.Stunned=0;s.Player.Status.Stunned=1;s.Player.Status.Tough=1;s.Player.Status.Tough=1;
            var r=Fresh(s);
            Check(r.Player.Status.StunnedTimes==2&&r.Player.Status.ToughTimes==1&&r.Player.Status.ConfusedTimes==0&&r.Player.Status.Stunned==1&&r.Player.Status.Tough==1,"Stunned twice, tough once, restored exactly");
            Check(Fresh(r).Player.Status.StunnedTimes==2,"A second round trip keeps the count");
        });
        Test("Defeated minions and defended or undefended attacks are counted",()=>
        {
            var s=k.Start(GameSetup.Default,7,true);
            var minion=k.Put(s,"01110",Zone.Minions);s.Cards[minion].Damage=e.HitPoints(s,minion)-1;
            s=k.Settle(k.Apply(Fresh(s),new(CommandKind.Attack,s.Player.Id,TargetId:minion)));
            Check(s.Stats?.GetValueOrDefault("minionsDefeated")==1&&!s.Zones[Zone.Minions].Contains(minion),"One minion defeated");
            foreach(var card in s.Zones[Zone.Hand].ToArray())Move(s,card,Zone.PlayerDeck);s=k.Apply(Fresh(s),new(CommandKind.EndTurn,s.Player.Id));if(s.Phase==Phase.Discard)s=k.Apply(Fresh(s),new(CommandKind.ConfirmDiscard,s.Player.Id));s=k.Settle(Fresh(s),defender:"none");
            Check(s.Stats!.GetValueOrDefault("attacksUndefended")>=1,"The villain's undefended attack is counted");
        });
    }
}
