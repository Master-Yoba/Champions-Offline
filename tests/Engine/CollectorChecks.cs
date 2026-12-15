using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C8.2: The Galaxy's Most Wanted scenario #2, Infiltrate the Museum, with Galactic Artifacts and Menagerie Medley. Rules:
// RR v1.8 (Victory X, Victory Display, Indirect Damage, Guard, Patrol), the rulebook (The Collection and its FAQ:
// docs/rules/galaxys-most-wanted-rules.md) and the printed cards.
static class CollectorChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C8.2 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Museum(string difficulty="standard",params SeatSetup[] seats)=>new("spider-man","spider-man-justice-core","collector-infiltrate",difficulty,["menagerie_medley"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string difficulty="standard"){var s=k.Start(Museum(difficulty),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Choose(GameState s,string v)=>k.Choose(Fresh(s),v);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return e.RevealEncounter(Fresh(s),id);}
        GameState RevealToChoice(GameState s,string code){s=Reveal(s,code);for(var n=0;n<20&&s.Decision is null;n++){if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else if(s.Acknowledgment is not null)s=k.Ack(s);else break;}return s;}
        void Boost(GameState s,string code)=>k.Top(s,Zone.EncounterDeck,code);
        List<string> Collection(GameState s)=>s.Zones[Zone.Collection].ToList();
        void Empty(GameState s){foreach(var c in s.Zones[Zone.Collection].ToList())Move(s,c,Zone.PlayerDiscard);}
        GameState Activate(GameState s,string enemy,string detail,string defender="none")=>Settle(Run(s,new Effect(EffectKind.Activate,enemy,Detail:detail)),defender);
        string Attach(GameState s,string code,string host){var id=k.Put(s,code,Zone.Attachments);s.Cards[id].AttachedTo=host;return id;}

        Test("setup: The Collection holds the top card of each player's deck; Galactic Artifacts is part of the scenario",()=>
        {
            var s=Start();
            Check(Collection(s).Count==1&&s.Cards[Collection(s)[0]].OwnerId==s.Player.Id,"One card of yours in The Collection");
            Check(e.Catalog.ScenarioModules["collector-infiltrate"].All(m=>!m.Contains("galactic_artifacts")),"Galactic Artifacts is its own set, not a module choice");
            Check(e.Catalog.Setups.Any(x=>x.Scenario=="klaw"&&x.Modules.SequenceEqual(["galactic_artifacts"]))&&e.Catalog.Setups.Any(x=>x.Scenario=="rhino"&&x.Modules.SequenceEqual(["menagerie_medley"])),"Both sets join the pool");
            Check(s.MainScheme.Threat==4,"The Grand Collection: 4 threat solo");
            var two=e.Create("mp",7,setup:Museum(seats:new SeatSetup("she-hulk","she-hulk-aggression-core")));
            Check(two.Zones[Zone.Collection].Count==2&&two.MainScheme.Threat==8,"Two players: two cards, 8 threat");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("Collector: cards leaving play for a discard pile go into The Collection; not resolving treacheries, events, hand or deck discards",()=>
        {
            var s=Start();Empty(s);
            var ally=k.Put(s,"01083",Zone.Allies);s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,ally,20));s=Settle(s);
            Check(s.Cards[ally].Zone==Zone.Collection,"A defeated ally");
            var up=k.Put(s,"01093",Zone.Upgrades);s=Run(s,new Effect(EffectKind.Discard,s.Villain.CardId,up));Check(s.Cards[up].Zone==Zone.Collection,"A discarded upgrade");
            var minion=k.Put(s,"16136",Zone.Minions);s.Cards[minion].AssignedTo=s.Player.Id;s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,minion,10));s=Settle(s);
            Check(s.Cards[minion].Zone==Zone.Collection,"A defeated minion");
            var hand=k.Put(s,"01089",Zone.Hand);s=Run(s,new Effect(EffectKind.DiscardFromHand,s.Villain.CardId,hand));Check(s.Cards[hand].Zone==Zone.PlayerDiscard,"A discard from hand stays a discard");
            var t=Start();Empty(t);t=RevealToChoice(t,"16077");if(t.Decision is not null)t=Choose(t,t.Decision.Options[0].Value);t=Settle(t);
            Check(t.Zones[Zone.EncounterDiscard].Any(c=>t.Cards[c].DefinitionId=="16077"),"A resolved treachery is not in play: encounter discard pile");
        });
        Test("The Grand Collection: exhaust your hero or spend 2 resources to return a card to its owner's discard pile, once per round; 5 per player loses",()=>
        {
            var s=Start();var card=Collection(s)[0];var main=s.MainScheme.CardId;
            var actions=e.LegalActions(s).Where(a=>a.Kind==CommandKind.UseAbility&&a.SourceId==main).ToList();
            Check(actions.Select(a=>a.AbilityIndex).SequenceEqual(new int?[]{0}),"Exhaust the hero (no resources for the other)");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:main,AbilityIndex:0));s=Choose(s,card);s=Settle(s);
            Check(s.Cards[card].Zone==Zone.PlayerDiscard&&!s.Cards[s.Player.IdentityId].Ready,"Back to your discard pile; your hero exhausted");
            k.Put(s,"01089",Zone.Collection);foreach(var r in new[]{"01089","01090"})k.Put(s,r,Zone.Hand);
            Check(!e.LegalActions(s).Any(a=>a.Kind==CommandKind.UseAbility&&a.SourceId==main),"Once per round");
            var p=Start();var c2=Collection(p)[0];foreach(var r in new[]{"08008","08006"})k.Put(p,r,Zone.Hand);
            p=Apply(p,new(CommandKind.UseAbility,p.Player.Id,SourceId:main,AbilityIndex:1));
            p=Apply(p,new(CommandKind.PlayCard,p.Player.Id,SourceId:main,CardIds:p.Zones[Zone.Hand].ToList()));p=Choose(p,c2);p=Settle(p);
            Check(p.Cards[c2].Zone==Zone.PlayerDiscard&&p.Cards[p.Player.IdentityId].Ready,"Paid with 2 resources, the hero stays ready");
            var l=Start();for(var i=0;i<4;i++)k.Put(l,i%2==0?"01089":"01090",Zone.Collection);
            l=Run(l,new Effect(EffectKind.Acknowledge,l.Villain.CardId,Detail:"Check."));
            Check(l.Phase==Phase.GameOver&&l.Result=="Defeat","Five cards in The Collection solo: the players lose");
        });
        Test("Collector (II) asks each player: top card into The Collection or 3 damage; at expert setup it waits for the mulligan",()=>
        {
            var s=Start();Empty(s);var hp=s.Player.Health;s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,s.Villain.Health));
            for(var n=0;n<20&&s.Decision is null&&s.Phase!=Phase.GameOver;n++){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else break;}
            Check(s.Decision is {} d&&d.Options.Any(o=>o.Value=="collection")&&d.Options.Any(o=>o.Value=="damage"),"The choice");
            s=Choose(s,"damage");s=Settle(s);Check(s.Player.Health==hp-3&&Collection(s).Count==0,"3 damage");
            var x=e.Create("kit",7,setup:Museum("expert"));Check(x.Decision is null&&x.Cards[x.Villain.CardId].Counters.ContainsKey("internal:reveal-after-mulligan"),"Setup does not pause");
            x=k.Apply(x,new(CommandKind.Mulligan,x.Player.Id,CardIds:[]));
            Check(x.Decision is {} xd&&xd.Options.Any(o=>o.Value=="collection"),"The choice comes after the mulligan");
            x=k.Choose(x,"collection");x=k.Settle(x);Check(x.Zones[Zone.Collection].Count==2,"Setup's card and the chosen top card");
        });
        Test("Collector (III): the top card of each deck, threat per card in The Collection, and 1 threat whenever he takes a card",()=>
        {
            var s=Start(difficulty:"expert");s=Settle(s);var before=Collection(s).Count;
            s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,s.Villain.Health));s=Settle(s);
            Check(e.Definition(s,s.Villain.CardId).Stage=="III","Collector (III)");
            var threat=s.MainScheme.Threat;var ally=k.Put(s,"01083",Zone.Allies);s=Run(s,new Effect(EffectKind.Discard,s.Villain.CardId,ally));s=Settle(s);
            Check(s.Cards[ally].Zone==Zone.Collection&&s.MainScheme.Threat==threat+1,"A collected card adds 1 threat");
        });
        Test("Biogram Image: Collector's damage goes into threat and the card into The Collection; tough comes first; as a boost it is revealed afterwards",()=>
        {
            var s=Start();Empty(s);var img=Attach(s,"16074",s.Villain.CardId);var hp=s.Villain.Health;var threat=s.MainScheme.Threat;
            s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,4));s=Settle(s);
            Check(s.Villain.Health==hp&&s.MainScheme.Threat==threat+4&&s.Cards[img].Zone==Zone.Collection,"4 damage prevented, 4 threat, the card collected");
            var b=Start();Empty(b);Boost(b,"16074");b=Activate(b,b.Villain.CardId,"scheme");
            Check(b.Zones[Zone.Attachments].Any(c=>b.Cards[c].DefinitionId=="16074"),"Revealed after the activation: attached to Collector");
        });
        Test("Inconspicuous Box, View the Cosmos, Stay Awhile and Caught Off Guard",()=>
        {
            var s=Start();Empty(s);var cheap=k.Put(s,"01083",Zone.Allies);s=Settle(Reveal(s,"16076"));Check(s.Cards[cheap].Zone==Zone.Collection,"Box: your lowest cost card");
            var n=Start();Empty(n);var dealt=n.EncounterReveals.Count;n=Reveal(n,"16076");n=Settle(n);Check(n.Events.Any(x=>x.Kind=="Surge"),"Nothing in play: surge");
            var v=Start();Empty(v);var big=k.Put(v,"01058",Zone.Hand);k.Put(v,"01089",Zone.Hand);v=RevealToChoice(v,"16077");
            Check(v.Decision!.Options.Count==2,"One highest cost card: two options");var th=v.MainScheme.Threat;v=Choose(v,"discard:"+big);v=Settle(v);
            Check(v.Cards[big].Zone==Zone.PlayerDiscard&&v.MainScheme.Threat==th+4,"Discarded Daredevil; 4 threat");
            var a=Start(hero:false);Empty(a);a=RevealToChoice(a,"16078");Check(a.Decision!.Options.Select(o=>o.Value).SequenceEqual(["alternative"]),"Alter-ego without physical resources: only the Collection");
            a=Choose(a,"alternative");a=Settle(a);Check(Collection(a).Count==1,"Top card collected");
            var h=Start();Empty(h);Boost(h,"01104");h=Reveal(h,"16078");h=Settle(h);Check(Collection(h).Count==1,"Hero damaged by the attack: top card collected");
            var c=Start();Empty(c);var sup=k.Put(c,"01092",Zone.Supports);c=RevealToChoice(c,"16079");c=Choose(c,sup);c=Settle(c);Check(c.Cards[sup].Zone==Zone.Collection,"Caught Off Guard's discard goes into The Collection");
        });
        Test("Galactic Artifacts: enemy targets by stat, Obedience Potion's -1s, The Poison's growing damage, and each Hero Action's cost",()=>
        {
            var s=Start(difficulty:"standard");Empty(s);var bot=k.Put(s,"16136",Zone.Minions);s.Cards[bot].AssignedTo=s.Player.Id;
            s=RevealToChoice(s,"16122");Check(s.Decision!.Options.Select(o=>o.Value).OrderBy(x=>x).SequenceEqual(new[]{bot,s.Villain.CardId}.OrderBy(x=>x)),"Collector and Servant Bot share the lowest ATK: a choice");
            s=Choose(s,bot);s=Settle(s);var cloak=s.Zones[Zone.Attachments].Single(c=>s.Cards[c].DefinitionId=="16122");
            Check(s.Cards[cloak].AttachedTo==bot&&e.Value(s,bot,Stat.Attack)==1+3,"Cloak on Servant Bot, +3 ATK");
            s=Settle(Reveal(s,"16124"));var blazer=s.Zones[Zone.Attachments].Single(c=>s.Cards[c].DefinitionId=="16124");
            Check(s.Cards[blazer].AttachedTo==s.Villain.CardId&&e.AmplifyIcons(s)==1,"Blazer on the highest SCH enemy; an amplify icon");
            var o=Start();Empty(o);var thw=e.Value(o,o.Player.IdentityId,Stat.Thwart);o=Settle(Reveal(o,"16123"));var potion=o.Zones[Zone.Attachments].Single(c=>o.Cards[c].DefinitionId=="16123");
            Check(e.Value(o,o.Player.IdentityId,Stat.Thwart)==thw-1,"-1 THW");
            foreach(var r in new[]{"08008","08008"})k.Put(o,r,Zone.Hand);var hp=o.Player.Health;
            o=Apply(o,new(CommandKind.UseAbility,o.Player.Id,SourceId:potion));o=Apply(o,new(CommandKind.PlayCard,o.Player.Id,SourceId:potion,CardIds:o.Zones[Zone.Hand].ToList()));o=Settle(o);
            Check(o.Player.Health==hp-1&&o.Cards[potion].Zone==Zone.Collection,"1 damage and two mental: discarded (into The Collection)");
            var p=Start();Empty(p);p=Settle(Reveal(p,"16125"));var hp2=p.Player.Health;
            for(var turn=0;turn<2;turn++){p.Phase=Phase.VillainBoundary;p=e.CompleteRound(p);p=Settle(p);}
            Check(hp2-p.Player.Health==1+2,"Two turns: 1 then 2 damage");
        });
        Test("Galactic Artifacts side schemes: Victory 0 sends them to the victory display; the defeating player's When Defeated option",()=>
        {
            var s=Start();Empty(s);s=Settle(Reveal(s,"16129"));var stone=s.Zones[Zone.SideSchemes].Single(c=>s.Cards[c].DefinitionId=="16129");
            Check(s.Cards[stone].Counters["threat"]==3+2,"3 + hinder 2");
            var hand=s.Zones[Zone.Hand].Count;s=Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,stone,5));
            for(var n=0;n<10&&s.Decision is null;n++){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else break;}
            Check(s.Decision is {} d&&d.Options.Any(o=>o.Value=="use"),"Philosopher's Stone offers to draw 2");s=Choose(s,"use");s=Settle(s);
            Check(s.Cards[stone].Zone==Zone.VictoryDisplay&&s.Zones[Zone.Hand].Count==hand+2,"Victory display, not The Collection; 2 cards drawn");
            var t=Start();Empty(t);t.Player.Health-=5;t=Settle(Reveal(t,"16128"));var teapot=t.Zones[Zone.SideSchemes].Single(c=>t.Cards[c].DefinitionId=="16128");var hp=t.Player.Health;
            t=Run(t,new Effect(EffectKind.RemoveThreat,t.Player.IdentityId,teapot,5));t=k.Settle(Fresh(t),choose:x=>x.Decision!.Options.Any(o=>o.Value=="use")?"use":null);
            Check(t.Player.Health==hp+4,"Magical Teapot heals 4");
        });
        Test("Menagerie Medley: Psionic Ghost confuses, then damages; Servant Bot guards and patrols; Starshark's attack deals indirect damage",()=>
        {
            var s=Start();s=Settle(Reveal(s,"16135"));Check(s.Player.Status.Confused==1,"Confused");var hp=s.Player.Health;
            s=Settle(Reveal(s,"16135"));Check(s.Player.Health==hp-1,"Already confused: 1 damage");
            var b=Start();var bot=k.Put(b,"16136",Zone.Minions);b.Cards[bot].AssignedTo=b.Player.Id;b.MainScheme.Threat=5;
            Check(!e.EnemyTargets(b,true).Contains(b.Villain.CardId)&&!e.CanThwart(b),"Guard and patrol");
            var x=Start(hero:false);var ally=k.Put(x,"01083",Zone.Allies);var shark=k.Put(x,"16137",Zone.Minions);x.Cards[shark].AssignedTo=x.Player.Id;
            x=Run(x,new Effect(EffectKind.Activate,shark,Detail:"attack"));
            for(var n=0;n<20&&x.Decision is not {IndirectAmount:not null};n++){if(x.Activation?.AwaitingDefender==true)x=Apply(x,new(CommandKind.Defend,x.Player.Id,TargetId:"none",DecisionId:x.Activation.Id));else if(x.Acknowledgment is not null)x=k.Ack(x);else if(x.Window is {} w)x=Apply(x,new(CommandKind.Interrupt,x.Player.Id,DecisionId:w.Id));else break;}
            Check(x.Decision is {IndirectAmount:3},"Starshark's 3 damage is indirect: the player assigns it");
        });
        Test("multi-handed: a hit point bonus stays with its player when another player's hit points are refreshed (found by fuzz)",()=>
        {
            var s=e.Create("mp",7,setup:new GameSetup("thor","thor-aggression","rhino","standard",["bomb_scare"],Seats:[new("wasp","wasp-aggression")]));
            for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));s=k.Settle(s);
            s.CurrentPlayer=0;var thor=s.Players[0].MaxHealth;var wasp=s.Players[1].MaxHealth;
            k.Put(s,"06010",Zone.Upgrades);var spare=k.Put(s,"01093",Zone.Upgrades);s=Run(s,new Effect(EffectKind.Discard,s.Player.IdentityId,spare));
            Check(s.Players[0].MaxHealth==thor+5,"Thor gets +5");
            s.CurrentPlayer=1;var other=k.Put(s,"01093",Zone.Upgrades);s=Run(s,new Effect(EffectKind.Discard,s.Player.IdentityId,other));
            Check(s.Players[0].MaxHealth==thor+5&&s.Players[1].MaxHealth==wasp,"Refreshing Wasp's hit points leaves both alone");
        });
        Test("Infiltrate the Museum with two, three and four heroes, and its sets with other villains, play to a result (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var seats=new SeatSetup[]{new("she-hulk","she-hulk-aggression-core"),new("hulk","hulk-aggression"),new("ms-marvel","ms-marvel-protection")};
            var setups=new List<GameSetup>();
            foreach(var count in new[]{0,1,3})foreach(var difficulty in new[]{"standard","expert"})setups.Add(new("spider-man","spider-man-justice-core","collector-infiltrate",difficulty,["menagerie_medley"],Seats:count>0?[.. seats.Take(count)]:null));
            setups.Add(new("thor","thor-aggression","drang","standard",["galactic_artifacts"],Seats:[new("wasp","wasp-aggression")]));
            setups.Add(new("hulk","hulk-aggression","kang","expert",["menagerie_medley"]));
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c8.2-fuzz-failures");
                    Check(result.Passed,$"{setup.Identity}+{setup.Seats?.Count??0} vs {setup.Scenario} {setup.Difficulty} seed {seed}: {result.Failure}");
                }
        });
    }
}
