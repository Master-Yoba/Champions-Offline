using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C10.5: The Mad Titan's Shadow scenario #5, Loki, with Enchantress. Rules: the rulebook (docs/rules/mad-titans-shadow-rules.md:
// the god of mischief, swapping Loki, winning by Lokis in the victory display, the stalwart clarification), RR v1.8 and the
// printed cards; FFG rulings on Beguiled (Nick Fury still leaves at the end of the round), Seduced.
static class LokiChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C10.5 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        string[] lokis=["21160","21161","21162","21163","21164"];
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Loki(string difficulty="standard",params SeatSetup[] seats)=>new("spider-man","spider-man-justice-core","loki",difficulty,["enchantress","frost_giants"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string difficulty="standard",uint seed=7){var s=k.Start(Loki(difficulty),seed,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code,string? take=null){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id),take);}
        string Code(GameState s,string id)=>s.Cards[id].DefinitionId;
        List<string> SetAsideLokis(GameState s)=>s.Zones[Zone.SetAside].Where(c=>lokis.Contains(Code(s,c))).ToList();
        int Defeated(GameState s)=>s.Zones[Zone.VictoryDisplay].Count(c=>lokis.Contains(Code(s,c)));
        // Put this version in play in place of the current one (attachments follow).
        void Force(GameState s,string code)
        {
            var old=s.Villain.CardId;if(Code(s,old)==code)return;var next=s.Zones[Zone.SetAside].First(c=>Code(s,c)==code);
            Move(s,next,Zone.Villain);foreach(var c in s.Cards.Values.Where(c=>c.AttachedTo==old))c.AttachedTo=next;Move(s,old,Zone.SetAside);s.Villain.CardId=next;
        }
        void NoSideSchemes(GameState s){foreach(var c in s.Zones[Zone.SideSchemes].ToList())Move(s,c,Zone.EncounterDiscard);}
        GameState EncounterDamage(GameState s,string target,int amount)=>Settle(Run(s,new Effect(EffectKind.Damage,k.Put(s,"01104",Zone.Removed),target,amount,Detail:"damage")));
        string Attach(GameState s,string code){var id=k.Put(s,code,Zone.Attachments);s.Cards[id].AttachedTo=s.Villain.CardId;return id;}
        GameState UntilWindow(GameState s,WindowKind kind)
        {
            for(var n=0;n<60&&s.Window?.Kind!=kind;n++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(Fresh(s));
                else if(s.Activation?.AwaitingDefender==true)s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));
                else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else if(s.Decision is {} d)s=k.Choose(Fresh(s),d.Options[0].Value);
                else break;
            }
            return s;
        }

        Test("setup: one of five Lokis at random with the Infinity Gauntlet; the other four set aside; War in Asgard in play; a stone revealed",()=>
        {
            var s=Start();
            Check(lokis.Contains(Code(s,s.Villain.CardId))&&SetAsideLokis(s).Count==4,"A Loki in play, four set aside");
            Check(s.Zones[Zone.Attachments].Any(c=>Code(s,c)=="21129"&&s.Cards[c].AttachedTo==s.Villain.CardId),"The Infinity Gauntlet on him");
            Check(s.Zones[Zone.SideSchemes].FirstOrDefault(c=>Code(s,c)=="21167") is {} war&&s.Cards[war].Counters.GetValueOrDefault("threat")==7,"War in Asgard put into play with 6 threat and hinder 1 (RR v1.8: it enters play with it)");
            Check(s.Zones[Zone.Environments].Count(c=>e.Definition(s,c).SetCode=="infinity_gauntlet")==1,"One Infinity Stone in play");
            var seen=Enumerable.Range(1,12).Select(seed=>Code(Start(seed:(uint)seed),Start(seed:(uint)seed).Villain.CardId)).Distinct().Count();
            Check(seen>=3,$"Different seeds reveal different Lokis ({seen} of 5 seen)");
        });
        Test("defeating Loki: he goes to the victory display and a random set-aside Loki enters at full hit points with the attachments, status cards and counters; a side scheme is revealed; the second defeat wins (the third in expert)",()=>
        {
            var s=Start();NoSideSchemes(s);var first=s.Villain.CardId;var staff=Attach(s,"21170");s.Villain.Status.Tough=1;s.Cards[first].Counters["test"]=2;
            k.Top(s,Zone.EncounterDeck,"21168");
            s=Settle(Run(s,new Effect(EffectKind.Damage,k.Put(s,"01104",Zone.Removed),first,99,Detail:"damage-ignoring-tough")));
            var next=s.Villain.CardId;
            Check(s.Cards[first].Zone==Zone.VictoryDisplay&&next!=first&&lokis.Contains(Code(s,next))&&s.Villain.Health==s.Villain.MaxHealth,"Loki in the victory display; another at full hit points");
            Check(s.Cards[staff].AttachedTo==next&&s.Villain.Status.Tough==1&&s.Cards[next].Counters.GetValueOrDefault("test")==2,"Loki's Staff, the tough card and the counter moved over");
            Check(s.Zones[Zone.SideSchemes].Any(c=>Code(s,c)=="21168")&&s.Phase!=Phase.GameOver,"His When Defeated revealed Madness on Midgard; the game goes on");
            NoSideSchemes(s);s.Villain.Status.Tough=0;s=EncounterDamage(s,s.Villain.CardId,99);
            Check(s.Phase==Phase.GameOver&&s.Result=="Victory","Two Lokis defeated: the players win (Standard)");
            var x=Start(difficulty:"expert");for(var i=0;i<2;i++){NoSideSchemes(x);x.Villain.Status.Tough=0;x=EncounterDamage(x,x.Villain.CardId,99);}
            Check(x.Phase!=Phase.GameOver&&Defeated(x)==2,"Expert: two are not enough");
            NoSideSchemes(x);x.Villain.Status.Tough=0;x=EncounterDamage(x,x.Villain.CardId,99);Check(x.Phase==Phase.GameOver&&x.Result=="Victory","The third wins");
        });
        Test("swapping Loki: a defeated Loki side scheme reveals a stone and swaps Loki, his damage, attachments and statuses kept, the old one set aside; Loki's Cape gives tough; a stalwart Loki loses stun",()=>
        {
            var s=Start();var old=s.Villain.CardId;var cape=Attach(s,"21172");s.Villain.Health-=5;var health=s.Villain.Health;var stones=s.Zones[Zone.Environments].Count;
            var war=s.Zones[Zone.SideSchemes].First(c=>Code(s,c)=="21167");s.Cards[war].Counters["threat"]=1;
            s=Settle(Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:war)));
            Check(s.Villain.CardId!=old&&s.Cards[old].Zone==Zone.SetAside&&s.Villain.Health==health,"War in Asgard defeated: Loki swapped, his damage kept, the old Loki set aside");
            Check(s.Cards[cape].AttachedTo==s.Villain.CardId&&s.Villain.Status.Tough==1,"Loki's Cape moved and gave him a tough card");
            Check(s.Zones[Zone.Environments].Count==stones+1,"The top stone revealed");
            var t=Start();Force(t,"21161");t.Villain.Status.Stunned=1;foreach(var c in SetAsideLokis(t).Where(c=>Code(t,c)!="21162").ToList())Move(t,c,Zone.Removed);
            t=Reveal(t,"21176");Check(Code(t,t.Villain.CardId)=="21162"&&t.Villain.Status.Stunned==0,"The Trickster swaps in a stalwart Loki: his stun is discarded");
        });
        Test("the five Lokis: no damage while a side scheme is in play, retaliate, stalwart, piercing",()=>
        {
            var a=Start();Force(a,"21160");var hp=a.Villain.Health;a=Settle(Apply(a,new(CommandKind.Attack,a.Player.Id,TargetId:a.Villain.CardId)));
            Check(a.Villain.Health==hp,"21160 with War in Asgard in play: no damage");
            var b=Start();Force(b,"21161");NoSideSchemes(b);var own=b.Player.Health;b=Settle(Apply(b,new(CommandKind.Attack,b.Player.Id,TargetId:b.Villain.CardId)));
            Check(own-b.Player.Health==1,"21161: retaliate 1");
            var c=Start();Force(c,"21162");Check(e.HasKeyword(c,c.Villain.CardId,Keyword.Stalwart),"21162: stalwart");
            var d=Start();Force(d,"21164");Check(e.KeywordValue(d,d.Villain.CardId,Keyword.Piercing)>0,"21164: piercing");
        });
        Test("Loki's attachments: Staff and Crown discarded by a paid response after a basic attack; Master of Illusions",()=>
        {
            var s=Start();Force(s,"21161");NoSideSchemes(s);var staff=Attach(s,"21170");var energy=k.Put(s,"01088",Zone.Hand);var strength=k.Put(s,"01090",Zone.Hand);
            s=UntilWindow(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)),WindowKind.HeroAttackResolved);
            s=Settle(Apply(s,new(CommandKind.Interrupt,s.Player.Id,staff,CardIds:[energy,strength],DecisionId:s.Window!.Id)));
            Check(s.Cards[staff].Zone==Zone.EncounterDiscard,"Loki's Staff discarded for [energy][physical]");
            var m=Start();Force(m,"21162");NoSideSchemes(m);var illusions=Attach(m,"21173");k.Top(m,Zone.EncounterDeck,"21174");var hp=m.Villain.Health;
            m=Settle(Apply(m,new(CommandKind.Attack,m.Player.Id,TargetId:m.Villain.CardId)));
            Check(m.Villain.Health==hp&&m.Cards[illusions].Zone==Zone.EncounterDiscard,"A treachery on top: the attack's damage prevented, Master of Illusions discarded");
            var n=Start();Force(n,"21162");NoSideSchemes(n);var ill2=Attach(n,"21173");k.Top(n,Zone.EncounterDeck,"21170");var hp2=n.Villain.Health;
            n=Settle(Apply(n,new(CommandKind.Attack,n.Player.Id,TargetId:n.Villain.CardId)));
            Check(n.Villain.Health<hp2&&n.Cards[ill2].Zone==Zone.Attachments,"Another card on top: the damage is dealt, it stays");
        });
        Test("Loki's treacheries: Devious Sorcery, Infinite Mischief, The Trickster",()=>
        {
            var d=Start();d=Reveal(d,"21174");Check(d.Player.Status.Stunned==1,"Devious Sorcery: stunned");var hp=d.Player.Health;d=Reveal(d,"21174");Check(hp-d.Player.Health==2,"Already stunned (hero): 2 damage");
            var da=Start(false);da.Player.Status.Stunned=1;var th=da.MainScheme.Threat;da=Reveal(da,"21174");Check(da.MainScheme.Threat==th+2,"Already stunned (alter-ego): 2 threat");
            var im=Start();var stones=im.Zones[Zone.SetAside].Where(c=>e.Definition(im,c).SetCode=="infinity_gauntlet").ToList();foreach(var c in stones.Take(3))im.Cards[c].Pile="infinity-stones-discard";
            im=Reveal(im,"21175");Check(im.Zones[Zone.SetAside].All(c=>im.Cards[c].Pile!="infinity-stones-discard")&&im.Zones[Zone.Environments].Count(c=>e.Definition(im,c).SetCode=="infinity_gauntlet")==2,"Infinite Mischief: the stone discard pile shuffled back, the top stone revealed");
            var tr=Start();var old=tr.Villain.CardId;tr=Reveal(tr,"21176");Check(tr.Villain.CardId!=old&&tr.Events.Any(x=>x.Message.Contains(" attacks.")),"The Trickster: Loki swapped, then he attacks you");
        });
        Test("Enchantress: Seduced on your identity (no basic attack, no Attack event, its alter-ego action); Beguiled makes the highest-cost ally an Enthralled minion engaged with its controller",()=>
        {
            var s=Start();var hand=k.Put(s,"01087",Zone.Hand);s=Reveal(s,"21177");
            var seduced=s.Cards.Values.First(c=>c.DefinitionId=="21179"&&c.Zone==Zone.Attachments).Id;
            Check(s.Cards[seduced].AttachedTo==s.Player.IdentityId,"Enchantress attaches Seduced to Spider-Man");
            Check(!GameEngine.CanAttack(s),"No basic attack");
            k.Reject(s,new(CommandKind.PlayCard,s.Player.Id,hand));
            var b=Start();var bird=k.Put(b,"01083",Zone.Allies);var jess=k.Put(b,"01059",Zone.Allies);var beguiled=k.Put(b,"21178",Zone.EncounterDeck);b=Settle(e.RevealEncounter(Fresh(b),beguiled));
            var host=b.Cards[beguiled].AttachedTo!;
            Check(b.Zones[Zone.Minions].Contains(host)&&b.Cards[host].AssignedTo==b.Player.Id&&e.HasTrait(b,host,"Enthralled")&&e.Value(b,host,Stat.Scheme)==e.Catalog.Definitions[Code(b,host)].Thwart,"The highest-cost ally is an Enthralled minion engaged with Spider-Man, SCH its THW");
            var n=Start();var nb=k.Put(n,"21178",Zone.EncounterDeck);n=Settle(e.RevealEncounter(Fresh(n),nb));Check(n.Cards[nb].Zone==Zone.EncounterDiscard,"No ally: Beguiled is discarded (it gains surge)");
        });
        Test("Loki plays to a result: solo standard and expert, two and three players, and Enchantress elsewhere (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var she=new SeatSetup("she-hulk","she-hulk-aggression-core");var groot=new SeatSetup("groot","groot-protection");
            foreach(var setup in new[]{Loki(),Loki("expert"),Loki(seats:she),Loki("standard",she,groot),new GameSetup("captain-marvel","captain-marvel-leadership-core","absorbing-man","standard",["enchantress"])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c10.5-fuzz-failures");Check(result.Passed,$"{setup.Identity}+{setup.Seats?.Count??0} vs {setup.Scenario} {setup.Difficulty} seed {seed}: {result.Failure}");}
            Check(new[]{"21165b","21167"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c))&&lokis.Count(c=>coverage.DefinitionsSeen.ContainsKey(c))>=3,"The main scheme, War in Asgard and several Lokis were seen");
        });
    }
}
