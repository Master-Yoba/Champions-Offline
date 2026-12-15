using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C6.4: the Zola scenario (test counters, Hydra Prison, Tech attachments, Zola's Experiments) with its
// recommended Under Attack modular. Rules: The Rise of Red Skull rulebook (Zola), FFG rulings 32 and 53
// (attachments put on by card abilities ignore "attach to"), FFG rulings (Caleb) on test counters leaving
// with the stage and on upgrades not being attachments.
static class ZolaChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C6.4 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameSetup Setup(string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core",string module="under_attack")=>new(identity,deck,"zola",difficulty,[module]);
        GameState Start(bool hero=true,string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core")
        {var s=k.Start(Setup(difficulty,identity,deck),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Revealed(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id));}
        GameState Activate(GameState s,bool attack,string? boost=null,string defender="none")
        {k.Top(s,Zone.EncounterDeck,boost??"01104");return Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:attack?"attack":"scheme")),defender);}
        int Tests(GameState s)=>s.Cards[s.MainScheme.CardId].Counters.GetValueOrDefault("test");
        string Minion(GameState s,string code){var id=k.Put(s,code,Zone.Minions);s.Cards[id].Damage=0;return id;}
        List<string> On(GameState s,string host)=>s.Zones[Zone.Attachments].Where(a=>s.Cards[a].AttachedTo==host).ToList();
        void Clear(GameState s){foreach(var m in s.Zones[Zone.Minions].ToArray())Move(s,m,Zone.Removed);foreach(var a in s.Zones[Zone.Attachments].ToArray())Move(s,a,Zone.Removed);}
        // A copy of `code` from the encounter deck (Kit.Put may reuse a copy already placed elsewhere).
        string Copy(GameState s,string code,Zone to){var id=s.Cards.Values.First(c=>c.DefinitionId==code&&c.Zone is Zone.EncounterDeck or Zone.SetAside).Id;Move(s,id,to);if(to==Zone.EncounterDeck){s.Zones[to].Remove(id);s.Zones[to].Insert(0,id);}return id;}
        GameState RevealCopy(GameState s,string code){var id=Copy(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id));}
        string Stage(GameState s){s.Villain.Status.Tough=0;s.Villains[0].Health=1;return e.Definition(s,s.Villain.CardId).Id;}

        Test("setup: Hydra Prison holds the hero-specific ally with its cost as threat, Ultimate Bio-Servant engaged and tough; recipes; Expert II reveals Test Subjects",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"})
            {
                var s=e.Create("setup",7,setup:Setup(difficulty));
                var prison=s.Zones[Zone.SideSchemes].Single(c=>e.Definition(s,c).Id=="04122");
                var held=s.Zones[Zone.Captured].Where(c=>s.Cards[c].AttachedTo==prison).ToList();
                Check(held.Count==1&&e.Definition(s,held[0]).Id=="01002","Black Cat beneath Hydra Prison");
                Check(s.Cards[prison].Counters["threat"]==1+2,"Threat 1 + Black Cat's cost 2");
                Check(!s.Zones[Zone.Hand].Contains(held[0])&&s.Zones[Zone.Hand].Count==e.HandSize(s),"The opening hand is drawn after");
                var servant=s.Zones[Zone.Minions].Single();Check(e.Definition(s,servant).Id=="04114"&&s.Cards[servant].Status.Tough==1,"Bio-Servant engaged with toughness");
                Check(s.Cards.Values.Count(c=>e.Definition(s,c.Id).SetCode=="zola"&&e.Definition(s,c.Id).Type is not ("villain" or "main_scheme"))==26,"26 Zola encounter cards (31 physical cards, 3 villains and 2 main schemes)");
                Check(s.Zones[Zone.SideSchemes].Count(c=>e.Definition(s,c).Id=="04123")==(difficulty=="expert"?1:0),"Expert: Zola II reveals Test Subjects");
                Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
            }
            var bw=e.Create("bw",3,setup:Setup(identity:"black-widow",deck:"black-widow-justice"));
            var bwHeld=bw.Zones[Zone.Captured].Single();Check(e.Definition(bw,bwHeld).Aspect=="hero"&&e.Definition(bw,bwHeld).Type=="ally","Black Widow's hero-specific ally held");
        });
        Test("Hydra Prison: defeating it returns the ally to its owner's hand and removes the scheme from the game",()=>
        {
            var s=Start();var prison=s.Zones[Zone.SideSchemes].Single(c=>e.Definition(s,c).Id=="04122");var cat=s.Zones[Zone.Captured].Single();
            s.Cards[prison].Counters["threat"]=1;s.Cards[s.Player.IdentityId].Ready=true;
            s=Settle(k.Apply(Fresh(s),new(CommandKind.Thwart,s.Player.Id,TargetId:prison)));
            Check(s.Cards[prison].Zone==Zone.Removed&&s.Cards[cat].Zone==Zone.Hand&&s.Cards[cat].AttachedTo is null,"Ally back in hand, scheme removed");
            var shown=Start();Check(shown.Zones[Zone.Captured].All(c=>s.Cards[c].OwnerId==shown.Player.Id),"The held ally is the player's own card");
        });
        Test("The Island of Dr. Zola: a test counter after each step one; at 3, discard to a minion, put it into play engaged, remove 3",()=>
        {
            var s=Start();Clear(s);var scheme=s.MainScheme.CardId;
            s=Run(s,new Effect(EffectKind.VillainPhaseStepOneEnded,scheme));s=Settle(s);Check(Tests(s)==1,"One counter");
            s.Cards[scheme].Counters["test"]=2;var junk=k.Top(s,Zone.EncounterDeck,"04120");var minion=s.Zones[Zone.EncounterDeck].First(c=>e.Definition(s,c).Type=="minion"&&e.Definition(s,c).Id!="04115");
            s.Zones[Zone.EncounterDeck].Remove(minion);s.Zones[Zone.EncounterDeck].Insert(1,minion);
            s=Settle(Run(s,new Effect(EffectKind.VillainPhaseStepOneEnded,scheme)));
            Check(Tests(s)==0&&s.Zones[Zone.Minions].Contains(minion)&&s.Cards[junk].Zone==Zone.EncounterDiscard,"Minion put into play, three counters removed");
            // In the villain phase, after step one's threat.
            var v=Start();Clear(v);k.Top(v,Zone.EncounterDeck,"04120");k.Top(v,Zone.EncounterDeck,"01104");v=k.Settle(k.EndTurn(v));Check(Tests(v)==1,"The phase adds a test counter");
            // Test counters leave with the stage (FFG ruling).
            var st=Start();st.Cards[st.MainScheme.CardId].Counters["test"]=2;st.MainScheme.Limit=1;st=Settle(Run(st,new Effect(EffectKind.AddThreat,st.Villain.CardId,st.MainScheme.CardId,5)));
            Check(e.Definition(st,st.MainScheme.CardId).Id=="04113b"&&Tests(st)==0,"Stage 2 starts without test counters");
        });
        Test("The Mad Doctor: revealing it searches for a minion (chosen when several differ); completing it loses",()=>
        {
            var s=Start();Clear(s);s.MainScheme.Limit=1;var before=s.Zones[Zone.Minions].Count;
            s=Run(s,new Effect(EffectKind.AddThreat,s.Villain.CardId,s.MainScheme.CardId,5));
            Check(e.Definition(s,s.MainScheme.CardId).Id=="04113b","Stage 2");
            Check(s.Decision is {} d&&d.Options.Count>1&&d.Options.All(o=>e.Definition(s,o.Value).Type=="minion"),"A choice of different minions");
            var pick=s.Decision!.Options[^1].Value;s=Settle(k.Choose(Fresh(s),pick));Check(s.Zones[Zone.Minions].Contains(pick),"The chosen minion is revealed");
            var l=Start();l.MainScheme.Limit=1;l=Settle(Run(l,new Effect(EffectKind.AddThreat,l.Villain.CardId,l.MainScheme.CardId,5)));
            l.MainScheme.Limit=1;l=Settle(Run(l,new Effect(EffectKind.AddThreat,l.Villain.CardId,l.MainScheme.CardId,5)));Check(l.Result=="Defeat","Completing The Mad Doctor loses");
        });
        Test("Zola: retaliate 1; II reveals Test Subjects from the discard pile; III searches for a minion; the last stage's defeat wins",()=>
        {
            var s=Start();var vh=s.Villain.Health;var hp=s.Player.Health;s=Settle(k.Apply(Fresh(s),new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            Check(s.Player.Health==hp-1&&s.Villain.Health<vh,"Retaliate 1");
            var t=Start();var subjects=t.Cards.Values.First(c=>c.DefinitionId=="04123").Id;Move(t,subjects,Zone.EncounterDiscard);Stage(t);
            t=Settle(Run(t,new Effect(EffectKind.Damage,t.Player.IdentityId,t.Villain.CardId,1,Detail:"damage")));
            Check(e.Definition(t,t.Villain.CardId).Id=="04110"&&t.Zones[Zone.SideSchemes].Any(c=>e.Definition(t,c).Id=="04123"),"Stage II reveals a Test Subjects");
            var only=Start();foreach(var c in only.Cards.Values.Where(c=>c.DefinitionId=="04123").ToList())Move(only,c.Id,Zone.EncounterDiscard);Stage(only);
            only=Settle(Run(only,new Effect(EffectKind.Damage,only.Player.IdentityId,only.Villain.CardId,1,Detail:"damage")));
            Check(only.Zones[Zone.SideSchemes].Any(c=>e.Definition(only,c).Id=="04123"),"Found in the discard pile");
            var x=Start(true,"expert");Clear(x);Stage(x);x=Run(x,new Effect(EffectKind.Damage,x.Player.IdentityId,x.Villain.CardId,1,Detail:"damage"));
            Check(e.Definition(x,x.Villain.CardId).Id=="04111"&&(x.Decision is not null||x.Zones[Zone.Minions].Count>0),"Stage III searches for a minion");
            foreach(var (difficulty,last) in new[]{("standard","04110"),("expert","04111")})
            {
                var w=Start(true,difficulty);Clear(w);
                for(var i=0;i<3&&w.Phase!=Phase.GameOver;i++){Stage(w);Clear(w);w=k.Settle(Fresh(Run(w,new Effect(EffectKind.Damage,w.Player.IdentityId,w.Villain.CardId,1,Detail:"damage"))));Clear(w);}
                Check(w.Result=="Victory","Victory in "+difficulty);
            }
        });
        Test("Ultimate Bio-Servant: toughness, +1 ATK per attachment (not upgrades); boost gives the villain tough",()=>
        {
            var s=Start();Clear(s);s=Revealed(s,"04114");var bio=s.Zones[Zone.Minions].Single();var atk=e.Value(s,bio,Stat.Attack);
            Check(s.Cards[bio].Status.Tough==1,"Toughness");
            var tech=k.Put(s,"04119",Zone.Attachments);s.Cards[tech].AttachedTo=bio;Check(e.Value(s,bio,Stat.Attack)==atk+1+2,"+1 per attachment, plus Implants' +2");
            var tracer=k.Put(s,"01007",Zone.Upgrades);s.Cards[tracer].AttachedTo=bio;Check(e.Value(s,bio,Stat.Attack)==atk+3,"An upgrade is not an attachment");
            var b=Start();b.Villain.Status.Tough=0;b=Activate(b,true,"04114");Check(b.Villain.Status.Tough==1,"Boost: tough");
        });
        Test("Zola's Mutate discards to a Tech attachment and attaches it (ignoring its attach-to); its boost shuffles it into the encounter deck",()=>
        {
            var s=Start();Clear(s);var big=Minion(s,"01101");k.Top(s,Zone.EncounterDeck,"04119");k.Top(s,Zone.EncounterDeck,"04120");
            s=Revealed(s,"04115");var mutate=s.Zones[Zone.Minions].First(m=>e.Definition(s,m).Id=="04115");
            Check(On(s,mutate).Select(a=>e.Definition(s,a).Id).SequenceEqual(new[]{"04119"}),"Implants on the Mutate, not the minion with more hit points");
            Check(e.HitPoints(s,mutate)==5+2,"+2 hit points");
            var b=Start();var boost=k.Top(b,Zone.EncounterDeck,"04115");b=Settle(Run(b,new Effect(EffectKind.Activate,b.Villain.CardId,Detail:"attack")));
            Check(b.Cards[boost].Zone==Zone.EncounterDeck,"Boost: shuffled into the encounter deck, not discarded");
        });
        Test("Berserk Mutate: quickstrike; boost places a test counter and adds the count to Zola's activation",()=>
        {
            var s=Start();Clear(s);var hp=s.Player.Health;s=Revealed(s,"04116");Check(s.Player.Health<hp,"Quickstrike attack");
            foreach(var attack in new[]{true,false})
            {
                var a=Start(attack);Clear(a);a.Cards[a.MainScheme.CardId].Counters["test"]=1;var ah=a.Player.Health;var threat=a.MainScheme.Threat;
                a=Activate(a,attack,"04116");
                var c=Start(attack);Clear(c);c.Cards[c.MainScheme.CardId].Counters["test"]=1;var ch=c.Player.Health;var ct=c.MainScheme.Threat;c=Activate(c,attack,"01104");
                var boostDiff=e.Catalog.Definitions["04116"].Boost-e.Catalog.Definitions["01104"].Boost;
                Check(Tests(a)==2,"A test counter placed");
                if(attack)Check((ah-a.Player.Health)-(ch-c.Player.Health)==2+boostDiff,"+2 ATK for two counters");
                else Check((a.MainScheme.Threat-threat)-(c.MainScheme.Threat-ct)==2+boostDiff,"+2 SCH for two counters");
            }
        });
        Test("Tech attachments go to the minion with the most remaining hit points without a copy, else surge; +2 hit points, guard or retaliate",()=>
        {
            var s=Start();Clear(s);var small=Minion(s,"01101");var big=Minion(s,"04114");
            s=RevealCopy(s,"04117");Check(On(s,big).Any(a=>e.Definition(s,a).Id=="04117")&&e.HasKeyword(s,big,Keyword.Guard)&&e.HitPoints(s,big)==4+2,"Defensive Programming on the Bio-Servant: guard, +2 HP");
            s=RevealCopy(s,"04117");Check(On(s,small).Any(a=>e.Definition(s,a).Id=="04117"),"The second copy goes to the other minion");
            var next=k.Top(s,Zone.EncounterDeck,"01104");s=RevealCopy(s,"04117");Check(s.EncounterReveals.Contains(next),"No eligible minion: surge");
            var r=Start();Clear(r);var m=Minion(r,"04114");r.Cards[m].Damage=3;var other=Minion(r,"01101");r=Revealed(r,"04118");
            Check(e.KeywordValue(r,other,Keyword.Retaliate)==1,"Pain Inhibitors: retaliate 1");
            Check(On(r,other).Any(a=>e.Definition(r,a).Id=="04118")&&On(r,m).Count==0,"Remaining hit points decide: the undamaged Mercenary (3 left) over the Bio-Servant (1 left)");
            var d=Start();Clear(d);var dm=Minion(d,"04114");var tech=k.Put(d,"04119",Zone.Attachments);d.Cards[tech].AttachedTo=dm;d.Cards[dm].Damage=5;
            d=Settle(Run(d,new Effect(EffectKind.Discard,d.Player.IdentityId,tech)));Check(d.Cards[dm].Zone!=Zone.Minions,"Losing +2 hit points defeats the damaged minion");
        });
        Test("Mind Ray: Zola schemes then you are confused (alter-ego); attacks then you are stunned (hero)",()=>
        {
            var a=Start(false);Clear(a);var threat=a.MainScheme.Threat;k.Top(a,Zone.EncounterDeck,"01104");a=Revealed(a,"04120");
            Check(a.MainScheme.Threat>threat&&a.Player.Status.Confused==1,"Schemes, confused");
            var h=Start();Clear(h);var hp=h.Player.Health;k.Top(h,Zone.EncounterDeck,"01104");h=Revealed(h,"04120");
            Check(h.Player.Health<hp&&h.Player.Status.Stunned==1,"Attacks, stunned");
        });
        Test("Technological Enhancements: incite 1 and a test counter; its boost adds a test counter",()=>
        {
            var s=Start();Clear(s);var threat=s.MainScheme.Threat;s=Revealed(s,"04121");Check(s.MainScheme.Threat==threat+1&&Tests(s)==1,"Incite 1, one counter");
            var b=Start();Clear(b);b=Activate(b,true,"04121");Check(Tests(b)==1,"Boost counter");
        });
        Test("Test Subjects: when defeated, discard to a minion and reveal it",()=>
        {
            var s=Start();Clear(s);var scheme=k.Put(s,"04123",Zone.SideSchemes);s.Cards[scheme].Counters["threat"]=1;
            var junk=k.Top(s,Zone.EncounterDeck,"04120");var minion=s.Zones[Zone.EncounterDeck].First(c=>e.Definition(s,c).Id=="04116");s.Zones[Zone.EncounterDeck].Remove(minion);s.Zones[Zone.EncounterDeck].Insert(1,minion);
            s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,1)));
            Check(s.Zones[Zone.Minions].Contains(minion)&&s.Cards[junk].Zone==Zone.EncounterDiscard,"Minion revealed (Berserk Mutate)");
        });
        Test("Zola's Experiments attaches the topmost Tech attachment in the discard pile to each minion entering play; with Zola's Mutate both attach (FFG ruling 32)",()=>
        {
            var s=Start();Clear(s);k.Put(s,"04124",Zone.SideSchemes);var lower=k.Put(s,"04118",Zone.EncounterDiscard);var top=k.Put(s,"04119",Zone.EncounterDiscard);
            s=Revealed(s,"04114");var bio=s.Zones[Zone.Minions].Single();Check(On(s,bio).SequenceEqual(new[]{top}),"The topmost Tech attaches");
            var m=Start();Clear(m);k.Put(m,"04124",Zone.SideSchemes);Copy(m,"04119",Zone.EncounterDiscard);Copy(m,"04119",Zone.EncounterDeck);
            m=RevealCopy(m,"04115");var mutate=m.Zones[Zone.Minions].Single();Check(On(m,mutate).Count==2&&On(m,mutate).All(a=>e.Definition(m,a).Id=="04119"),"Both Neurological Implants attach");
        });
        Test("Zola plays to a result in Standard and Expert with two heroes (fuzz, 10 seeds each)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var difficulty in new[]{"standard","expert"})foreach(var (identity,deck) in new[]{("spider-man","spider-man-justice-core"),("thor","thor-aggression")})
                foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {var result=fuzzer.Play(Setup(difficulty,identity,deck),seed,coverage,failureDirectory:".local/evidence/c6.4-fuzz-failures");Check(result.Passed,$"{identity} {difficulty} seed {seed}: {result.Failure}");}
        });
    }
}
