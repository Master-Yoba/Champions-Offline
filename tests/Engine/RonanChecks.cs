using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C8.5: The Galaxy's Most Wanted scenario #5, Ronan the Accuser, with Kree Militants. Rules: the printed cards, RR v1.8
// (Uses, Toughness, Guard, Patrol, Stalwart) and FFG rulings (Power Stone).
static class RonanChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C8.5 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Ronan(string difficulty="standard",params SeatSetup[] seats)=>new("spider-man","spider-man-justice-core","ronan",difficulty,["kree_militant"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string difficulty="standard"){var s=k.Start(Ronan(difficulty),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Choose(GameState s,string v)=>k.Choose(Fresh(s),v);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return e.RevealEncounter(Fresh(s),id);}
        void Boost(GameState s,string code)=>k.Top(s,Zone.EncounterDeck,code);
        string Stone(GameState s)=>s.Cards.Values.Single(c=>c.DefinitionId=="16149").Id;
        string Milano(GameState s)=>s.Cards.Values.Single(c=>c.DefinitionId=="16142").Id;
        GameState Activate(GameState s,string enemy,string detail,string defender="none")=>Settle(Run(s,new Effect(EffectKind.Activate,enemy,Detail:detail)),defender);

        Test("setup: Kree Command Ship and the Milano in play, the Universal Weapon on Ronan, the Power Stone on the first player",()=>
        {
            var s=Start();
            Check(s.Zones[Zone.Environments].Any(c=>s.Cards[c].DefinitionId=="16108")&&s.Zones[Zone.Supports].Any(c=>s.Cards[c].DefinitionId=="16142"),"Kree Command Ship and the Milano");
            Check(s.Zones[Zone.Attachments].Any(c=>s.Cards[c].DefinitionId=="16109"&&s.Cards[c].AttachedTo==s.Villain.CardId),"Universal Weapon on Ronan");
            Check(s.Cards[Stone(s)].AttachedTo==s.Player.IdentityId,"The Power Stone on the first player");
            Check(e.HasKeyword(s,s.Villain.CardId,Keyword.Stalwart)&&s.Villain.Status.Tough==1,"Stalwart (Universal Weapon); tough (Toughness)");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("Ronan gets an additional boost card against the player who controls the Power Stone",()=>
        {
            var s=Start();var seen=s.Events.Count;Boost(s,"01104");Boost(s,"01104");s=Activate(s,s.Villain.CardId,"scheme");
            Check(s.Events.Skip(seen).Count(x=>x.Kind=="Boost"&&x.Message.Contains("boost icon"))==2,"Two boost cards");
            var n=Start();PowerStoneTo(n,n.Villain.CardId);var seen2=n.Events.Count;Boost(n,"01104");Boost(n,"01104");n=Activate(n,n.Villain.CardId,"scheme");
            Check(n.Events.Skip(seen2).Count(x=>x.Kind=="Boost"&&x.Message.Contains("boost icon"))==1,"Without the Power Stone: one");
        });
        void PowerStoneTo(GameState s,string host)=>s.Cards[Stone(s)].AttachedTo=host;
        Test("\"Take What Is Mine\": the Power Stone back to Ronan; while he holds it, no threat can be removed; Superior Tactics keeps it on him",()=>
        {
            var s=Start();s=Settle(Run(s,new Effect(EffectKind.CompleteScheme,s.MainScheme.CardId)));
            Check(s.Cards[s.MainScheme.CardId].DefinitionId=="16107b"&&s.Cards[Stone(s)].AttachedTo==s.Villain.CardId,"2A attaches the Power Stone to Ronan");
            s.MainScheme.Threat=5;Check(!e.CanThwart(s)&&!e.SchemeTargets(s,s.Player.IdentityId).Contains(s.MainScheme.CardId),"No threat removal while he holds it");
            var t=Start();PowerStoneTo(t,t.Villain.CardId);t=Settle(Reveal(t,"16113"));
            t=Settle(Run(t,new Effect(EffectKind.Damage,t.Player.IdentityId,t.Villain.CardId,4,Detail:"basic-attack")));
            Check(t.Cards[Stone(t)].AttachedTo==t.Villain.CardId,"Superior Tactics: it cannot be unattached from Ronan");
            var u=Start();u=Settle(Reveal(u,"16113"));Check(u.Cards[Stone(u)].AttachedTo==u.Villain.CardId,"Superior Tactics revealed: the Power Stone to Ronan");
        });
        Test("Kree Command Ship: the first player may exhaust the Milano and spend 1 resource to cancel a treachery's When Revealed effects",()=>
        {
            var s=Start();k.Put(s,"01089",Zone.Hand);var hp=s.Player.Health;var phys=k.Put(s,"16115",Zone.EncounterDeck);
            s=e.RevealEncounter(Fresh(s),phys);
            for(var n=0;n<10&&s.Window is null;n++){if(s.Acknowledgment is not null)s=k.Ack(s);else break;}
            Check(s.Window is {Kind:WindowKind.Treachery}&&e.InterruptOptions(s).Any(o=>s.Cards[o].DefinitionId=="16108"),"Offered in the treachery window");
            var ship=e.InterruptOptions(s).First(o=>s.Cards[o].DefinitionId=="16108");
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:ship,DecisionId:s.Window!.Id,CardIds:s.Zones[Zone.Hand].ToList()));
            s=Settle(s);Check(s.Player.Health==hp&&!s.Cards[Milano(s)].Ready,"Kree Physiology cancelled (Ronan already tough would have dealt 1 damage); the Milano exhausted");
        });
        Test("Fanaticism: surge, 1 + 1 per player fury counters, overkill and piercing, one counter each attack",()=>
        {
            var s=Start();var atk0=e.Value(s,s.Villain.CardId,Stat.Attack);s=Settle(Reveal(s,"16110"));var fan=s.Zones[Zone.Attachments].Single(c=>s.Cards[c].DefinitionId=="16110");
            Check(s.Cards[fan].Counters.GetValueOrDefault("fury")==2,"2 fury counters solo: "+string.Join(",",s.Cards[fan].Counters.Select(c=>c.Key+"="+c.Value)));
            Check(e.Catalog.Definitions["16110"].Rules.Has(Keyword.Surge),"Surge");
            Check(e.Value(s,s.Villain.CardId,Stat.Attack)==atk0+1,"+1 ATK");
            s.Player.Status.Tough=1;Boost(s,"01104");var hp=s.Player.Health;s=Activate(s,s.Villain.CardId,"attack");
            Check(s.Player.Status.Tough==0&&s.Player.Health<hp&&s.Cards[fan].Counters["fury"]==1,"Piercing; 1 fury counter left");
            s.Player.Health=s.Player.MaxHealth;Boost(s,"01104");s=Activate(s,s.Villain.CardId,"attack");Check(s.Cards[fan].Zone==Zone.EncounterDiscard,"No counters left: discarded: "+s.Cards[fan].Zone+" "+string.Join(",",s.Cards[fan].Counters.Select(c=>c.Key+"="+c.Value))+" | "+string.Join(" / ",s.Events.TakeLast(12).Select(x=>x.Message)));
        });
        Test("Universal Weapon, Cut the Power, Single-Minded Fury, Kree Physiology and You Stand Accused!",()=>
        {
            var s=Start();var weapon=s.Zones[Zone.Attachments].Single(c=>s.Cards[c].DefinitionId=="16109");var hp=s.Player.Health;
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:weapon));s=Settle(s);
            Check(s.Cards[weapon].Zone==Zone.EncounterDeck&&s.Player.Health==hp-2,"Universal Weapon shuffled back for 2 damage and an encounter card");
            var c=Start();Boost(c,"16111");var thr=c.MainScheme.Threat;c=Run(c,new Effect(EffectKind.Activate,c.Villain.CardId,Detail:"scheme"));
            for(var n=0;n<10&&c.Decision is null;n++){if(c.Acknowledgment is not null)c=k.Ack(c);else if(c.Window is {} w)c=Apply(c,new(CommandKind.Interrupt,c.Player.Id,DecisionId:w.Id));else break;}
            c=Choose(c,"milano");c=Settle(c);Check(!c.Cards[Milano(c)].Ready,"Cut the Power's boost: the Milano exhausted");
            var f=Start(hero:false);var fh=f.Player.Health;Boost(f,"01104");f=Settle(Reveal(f,"16114"));Check(f.Player.Health<fh,"Single-Minded Fury: Ronan attacks the Power Stone's holder in alter-ego form");
            var g=Start();PowerStoneTo(g,g.Villain.CardId);g=Reveal(g,"16114");g=Settle(g);Check(g.Events.Any(x=>x.Kind=="Surge"),"No holder: surge");
            var p=Start();var ph=p.Player.Health;p=Settle(Reveal(p,"16115"));Check(p.Player.Health==ph-1,"Kree Physiology: Ronan already tough, 1 damage");
            var y=Start(hero:false);var thr2=y.MainScheme.Threat;Boost(y,"01104");y=Settle(Reveal(y,"16116"));Check(y.MainScheme.Threat>=thr2+e.Value(y,y.Villain.CardId,Stat.Scheme)+1,"You Stand Accused!: Ronan schemes with +1 SCH");
        });
        Test("Kree Militants: Kree Combat Armor on the highest ATK enemy, 1 less damage, removed with 3 resources of one type; the minions' boosts",()=>
        {
            var s=Start();s=Settle(Reveal(s,"16131"));var armor=s.Zones[Zone.Attachments].Single(c=>s.Cards[c].DefinitionId=="16131");
            Check(s.Cards[armor].AttachedTo==s.Villain.CardId,"On Ronan");

            var x=Start();var ax=k.Put(x,"16131",Zone.Attachments);x.Cards[ax].AttachedTo=x.Villain.CardId;Exhaust(x,Milano(x));foreach(var r in new[]{"08008","08008","08008"})k.Put(x,r,Zone.Hand);
            Check(e.CanUseAbility(x,ax),"Three mental");
            var y=Start();var ay=k.Put(y,"16131",Zone.Attachments);y.Cards[ay].AttachedTo=y.Villain.CardId;Exhaust(y,Milano(y));foreach(var r in new[]{"08008","08008","08006"})k.Put(y,r,Zone.Hand);
            Check(!e.CanUseAbility(y,ay),"Not two mental and a physical");
            var l=Start();var lt=k.Put(l,"16133",Zone.Minions);l.Cards[lt].AssignedTo=l.Player.Id;Check(e.HasKeyword(l,lt,Keyword.Guard)&&e.HasKeyword(l,lt,Keyword.Stalwart),"Kree Lieutenant: guard, stalwart");
            var b=Start();Boost(b,"16133");var bh=b.Player.Health;b=Activate(b,b.Villain.CardId,"attack");Check(bh-b.Player.Health>=e.Value(b,b.Villain.CardId,Stat.Attack)+3,"Kree Lieutenant's boost: +3 icons on an attack");
        });
        Test("Ronan with two, three and four heroes, and Kree Militants with other villains, play to a result (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var seats=new SeatSetup[]{new("she-hulk","she-hulk-aggression-core"),new("hulk","hulk-aggression"),new("ms-marvel","ms-marvel-protection")};
            var setups=new List<GameSetup>();
            foreach(var count in new[]{0,1,3})foreach(var difficulty in new[]{"standard","expert"})setups.Add(Ronan(difficulty,[.. seats.Take(count)]));
            setups.Add(new("thor","thor-aggression","nebula","standard",["kree_militant"],Seats:[new("wasp","wasp-aggression")]));
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c8.5-fuzz-failures");
                    Check(result.Passed,$"{setup.Identity}+{setup.Seats?.Count??0} vs {setup.Scenario} {setup.Difficulty} seed {seed}: {result.Failure}");
                }
        });
    }
}
