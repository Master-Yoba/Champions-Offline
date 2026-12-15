using System.Text.Json.Nodes;
using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// R7: players and villains as lists. No supported scenario has several villains yet (The
// Wrecking Crew arrives in C5.4), so these checks add a controlled Rhino-and-Klaw scenario.
static class R7Checks
{
    const string TwoVillains = "r7-rhino-klaw";
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("R7 "+name,()=>{
            e.Catalog.Scenarios[TwoVillains]=new(TwoVillains,null,["01097b"],[],new(){["standard"]=["standard"]},[],Name:"Rhino and Klaw",
                Villains:[new("rhino",new(){["standard"]=["01094","01095"]},1,["rhino"]),new("klaw",new(){["standard"]=["01113","01114"]},2,["klaw"])]);
            try{run();}finally{e.Catalog.Scenarios.Remove(TwoVillains);}
            return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(uint seed=5)=>k.Start(new GameSetup("spider-man","spider-man-justice-core",TwoVillains,"standard",[]),seed,true);
        GameState Run(GameState s,params Effect[] effects)
        {s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Attack(GameState s,string target)
        {s.Cards[s.Player.IdentityId].Ready=true;return k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:target)));}
        EnemyState Villain(GameState s,string key)=>s.Villains.Single(v=>v.Key==key);
        string Pile(GameState s,string id)=>s.Cards[id].Pile??"shared";

        Test("several villains enter play in activation order, each with its own encounter deck",()=>
        {
            var s=Start();
            Check(s.Villains.Select(v=>v.Key).SequenceEqual(["rhino","klaw"])&&s.ActiveVillain==0&&s.Villain.Key=="rhino","Activation order and active counter");
            Check(s.Villains.All(v=>s.Zones[Zone.Villain].Contains(v.CardId)&&v.Health==v.MaxHealth&&v.MaxHealth>0),"Both villains in play at full health");
            Check(s.Zones[Zone.EncounterDeck].All(id=>Pile(s,id)==(e.Definition(s,id).SetCode switch {"rhino"=>"rhino","klaw"=>"klaw",_=>"shared"})),"Cards sorted into their villain's deck");
            Check(s.Villains.All(v=>e.EnemyTargets(s,true).Contains(v.CardId)),"Either villain can be attacked");
            var restored=e.Restore(e.Checkpoint(s));Check(e.Checkpoint(restored)==e.Checkpoint(s),"Checkpoint round trip");
        });
        Test("defeating one villain's final stage removes it, moves the active counter and continues; the last one wins",()=>
        {
            var s=Start();var rhino=Villain(s,"rhino");var first=rhino.CardId;
            rhino.Health=1;s=Attack(s,first);rhino=Villain(s,"rhino");
            Check(rhino.Stage==2&&!rhino.Defeated&&rhino.Health==rhino.MaxHealth&&s.Phase!=Phase.GameOver,"Rhino advances to stage II");
            rhino.Health=1;s=Attack(s,rhino.CardId);rhino=Villain(s,"rhino");var klaw=Villain(s,"klaw");
            Check(rhino.Defeated&&s.Cards[rhino.CardId].Zone==Zone.Removed&&s.Phase!=Phase.GameOver,"Rhino defeated, game continues");
            Check(s.Villain==klaw&&!e.EnemyTargets(s).Contains(rhino.CardId)&&!e.HealTargets(s).Contains(rhino.CardId),"Active counter moved to Klaw");
            e.Restore(e.Checkpoint(s));
            klaw.Health=1;s=Attack(s,klaw.CardId);klaw=Villain(s,"klaw");klaw.Health=1;s=Attack(s,klaw.CardId);
            Check(s.Phase==Phase.GameOver&&s.Result=="Victory","Defeating the last villain wins");
        });
        Test("dealing and boosts use the active villain's deck, and each deck reshuffles alone",()=>
        {
            var s=Start();s.Zones[Zone.DealtEncounter].ToList().ForEach(id=>Move(s,id,Zone.EncounterDiscard));
            var top=GameEngine.EncounterPile(s,Zone.EncounterDeck,"rhino").First();
            s=Run(s,new Effect(EffectKind.DealEncounters,s.Villain.CardId));
            Check(s.Zones[Zone.DealtEncounter].SequenceEqual([top])&&s.Cards[top].AssignedTo==s.Player.Id,"Rhino's top card dealt to the player");
            // The Wrecking Crew insert: boost cards come from the active villain's deck, even when
            // another villain attacks. Klaw's own ability adds a second boost card.
            var klaw=Villain(s,"klaw");s=e.ActivateEnemy(s,klaw.CardId,true);
            Check(s.Activation!.BoostIds.Count>0&&s.Activation.BoostIds.All(b=>Pile(s,b)=="rhino"),"Klaw's boost cards come from the active villain's deck");
            s=Start();var klawDiscard=GameEngine.EncounterPile(s,Zone.EncounterDeck,"klaw").First();Move(s,klawDiscard,Zone.EncounterDiscard);
            foreach(var id in GameEngine.EncounterPile(s,Zone.EncounterDeck,"rhino").ToArray())Move(s,id,Zone.EncounterDiscard);
            s=Run(s,new Effect(EffectKind.DealEncounters,s.Villain.CardId));
            Check(GameEngine.EncounterPile(s,Zone.EncounterDiscard,"rhino").Count()==0&&s.Cards[klawDiscard].Zone==Zone.EncounterDiscard&&s.Zones[Zone.DealtEncounter].All(id=>Pile(s,id)=="rhino"),"Only Rhino's discard reshuffled");
            s=Start();s.ActiveVillain=1;s=Run(s,new Effect(EffectKind.Activate,s.Villains[0].CardId,Detail:"active-villain"));
            Check(s.Activation?.EnemyId==klaw.CardId||s.Events.Any(x=>x.Kind=="Activation"&&x.SourceId==Villain(s,"klaw").CardId),"The villain holding the counter when step 2 begins activates");
        });
        Test("schema 6, 7 and 8 checkpoints migrate to one player and one villain, with empty Invocation zones",()=>
        {
            var s=k.Start(null,3,true);var current=e.Checkpoint(s);
            foreach(var version in new[]{8,7,6})
            {
                var old=JsonNode.Parse(current)!.AsObject();old["SchemaVersion"]=version;
                foreach(var zone in new[]{"InvocationDeck","InvocationDiscard"})old["Zones"]!.AsObject().Remove(zone);
                if(version==8){Check(e.Checkpoint(e.Restore(old.ToJsonString()))==current,"Schema 8 gains the Invocation zones");continue;}
                old["Player"]=old["Players"]![0]!.DeepClone();old["Villain"]=old["Villains"]![0]!.DeepClone();
                foreach(var key in new[]{"Players","Villains","FirstPlayer","CurrentPlayer","ActiveVillain"})old.Remove(key);
                foreach(var v in new[]{"Key","Order","Pile","Defeated"})old["Villain"]!.AsObject().Remove(v);
                old["Player"]!.AsObject().Remove("Eliminated");
                if(version==6)old["Zones"]!.AsObject().Remove("Environments");
                Check(e.Checkpoint(e.Restore(old.ToJsonString()))==current,"Schema "+version+" migrates without changing the game");
            }
        });
        Test("elimination: the last player's defeat loses; otherwise minions engage the next player and the token passes",()=>
        {
            var s=k.Start(null,3,true);var hp=s.Player.Health;s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,s.Player.IdentityId,hp));
            Check(s.Phase==Phase.GameOver&&s.Result=="Defeat"&&!s.Player.Eliminated,"Solo defeat unchanged");
            s=k.Start(null,3,true);var first=s.Player;
            var second=new PlayerState{Id=NextId(s),Form=Form.Hero,Health=10,MaxHealth=10};
            second.IdentityId=NextId(s);s.Cards[second.IdentityId]=new(second.IdentityId,"01010a",second.Id,Zone.Identity);s.Players.Add(second);s.ZonesOf(s.Players.Count-1)[Zone.Identity].Add(second.IdentityId);
            var minion=k.Put(s,"01102",Zone.Minions);s.Cards[minion].AssignedTo=first.Id;
            s=Run(s,new Effect(EffectKind.DealEncounters,s.Villain.CardId));
            Check(s.Zones[Zone.DealtEncounter].Select(id=>s.Cards[id].AssignedTo).Order().SequenceEqual(new[]{first.Id,second.Id}.Order()),"One encounter card to each player");
            s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,first.IdentityId,first.Health));
            var p1=s.Players[0];
            Check(s.Phase!=Phase.GameOver&&p1.Eliminated&&s.FirstPlayer==1&&s.Player.Id==second.Id,"First player eliminated; token and turn pass");
            Check(s.Cards[minion].AssignedTo==second.Id&&s.Cards[p1.IdentityId].Zone==Zone.Removed&&s.Cards.Values.All(c=>c.OwnerId!=p1.Id||c.Zone==Zone.Removed),"Minion re-engages; eliminated play area leaves the game");
            e.Restore(e.Checkpoint(s));
        });
        Test("the first player token passes at the end of the round",()=>
        {
            var s=k.Start(null,3,true);var second=new PlayerState{Id=NextId(s),Form=Form.Hero,Health=10,MaxHealth=10};
            second.IdentityId=NextId(s);s.Cards[second.IdentityId]=new(second.IdentityId,"01010a",second.Id,Zone.Identity);s.Players.Add(second);s.ZonesOf(s.Players.Count-1)[Zone.Identity].Add(second.IdentityId);
            s=Run(s,new Effect(EffectKind.RoundEnd,s.Villain.CardId));Check(s.FirstPlayer==1&&s.Player.Id==second.Id,"Token passed; the new first player acts");
            s=Run(s,new Effect(EffectKind.RoundEnd,s.Villain.CardId));Check(s.FirstPlayer==0,"And back");
        });
    }
}
