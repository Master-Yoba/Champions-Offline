using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C7.3: Ant-Man — a three-sided identity (any form to any other; card effects do not use the turn's change: Ant-Man
// rulesheet), Team-Up, his signature cards, the Leadership and basic cards of the pack, Care for Cassie and Yellowjacket's
// nemesis set (Tech Theft blanks Tech player cards). FFG rulings: Pym Particles (June 2022), Team-Building Exercise and
// the Ant-Man ally (158), Moxie, Moment of Triumph (Boggs: overkill counts), Muster Courage (11).
static class AntManChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C7.3 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Start(bool hero=true,string scenario="rhino"){var s=k.Start(k.Setup("ant-man",scenario),7,hero);k.ClearHand(s);s.TurnUses.Clear();s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Settle(GameState s,Func<GameState,string?>? choose=null)=>k.Settle(Fresh(s),choose);
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        string Put(GameState s,string code,Zone zone){var id=k.Put(s,code,zone);s.Cards[id].Ready=true;return id;}
        GameState Play(GameState s,string card,string? target=null,params string[] pay)
        {s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));return s.Payment is null?s:Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:pay.ToList()));}
        // Use the offered window ability or response of the given card (or pass with null).
        GameState Respond(GameState s,string? card)
        {
            if(card is not null&&s.Window is {} open&&e.InterruptOptions(s).Contains(card))return Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:card,DecisionId:open.Id));
            while(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
            return s;
        }
        string Face(GameState s)=>s.Cards[s.Player.IdentityId].DefinitionId;
        string Energy(GameState s)=>Put(s,"01088",Zone.Hand);
        string Mental(GameState s)=>Put(s,"01089",Zone.Hand);
        const string Tiny="12001a",Giant="12001c",Scott="12001b";
        var precon=e.Catalog.Decks["ant-man-leadership"];

        Test("deck: the printed Leadership starter is legal; Team-Up cards need a named identity",()=>
        {
            var check=DeckRules.Validate(e.Catalog,"ant-man","leadership",precon.Cards);
            Check(check is {IsValid:true,Count:40,Aspect:"leadership"},"Ant-Man Leadership starter: "+string.Join("; ",check.Errors));
            var spider=new Dictionary<string,int>(e.Catalog.Decks["spider-man-justice-core"].Cards);spider.Remove(spider.Keys.First(c=>e.Catalog.Definitions[c].Aspect=="basic"));spider["12020"]=1;
            Check(DeckRules.Validate(e.Catalog,"spider-man","justice",spider).Errors.Any(x=>x.Contains("Swarm Tactics needs a Ant-Man or Wasp identity")),"Swarm Tactics refused for Spider-Man: "+string.Join("; ",DeckRules.Validate(e.Catalog,"spider-man","justice",spider).Errors));
            Check(e.Catalog.Setups.Count(x=>x.Identity=="ant-man")>0&&e.Catalog.Decks.Values.Count(d=>d.Identity=="ant-man")==1,"Ant-Man plays with his starter");
        });
        Test("three forms: from Tiny to Giant or Scott Lang and back, any form to any other, once per turn; stats, hand size and responses follow the face",()=>
        {
            var s=Start();
            Check(Face(s)==Tiny&&s.Player.Form==Form.Hero&&e.HandSize(s)==5,"Starts in Tiny form (hand size 5)");
            var change=e.LegalActions(s).Single(a=>a.Kind==CommandKind.ChangeForm);
            Check(change.Targets!.Order().SequenceEqual(new[]{Giant,Scott}.Order()),"Tiny can change to Giant or Scott Lang");
            var hp=s.Villain.Health;s.Villain.Status=new();
            s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id,TargetId:Giant));
            Check(Face(s)==Giant&&s.Player.Form==Form.Hero&&e.Value(s,s.Player.IdentityId,Stat.Attack)==3&&e.HandSize(s)==4,"Giant form: ATK 3, hand size 4");
            Check(e.WindowOptions(s).Any(o=>o.CardId==s.Player.IdentityId),"Giant Nuisance offered");
            s=Respond(s,s.Player.IdentityId);s=Settle(s,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==x.Villain.CardId)?.Value);
            Check(s.Villain.Health==hp-1,"Giant Nuisance dealt 1 damage");
            Check(!e.LegalActions(s).Any(a=>a.Kind==CommandKind.ChangeForm),"One form change per turn");
            k.Reject(s,new(CommandKind.ChangeForm,s.Player.Id,TargetId:Tiny));
            var a=Start(hero:false);Check(Face(a)==Scott&&e.HandSize(a)==6,"Scott Lang: hand size 6");
            Check(e.LegalActions(a).Single(x=>x.Kind==CommandKind.ChangeForm).Targets!.Order().SequenceEqual(new[]{Tiny,Giant}.Order()),"Scott Lang can change to either hero form");
            a=Apply(a,new(CommandKind.ChangeForm,a.Player.Id,TargetId:Giant));Check(Face(a)==Giant,"Straight to Giant");
            var t=Start();t.MainScheme.Threat=5;t.Player.Health=90;t=Apply(t,new(CommandKind.ChangeForm,t.Player.Id,TargetId:Scott));
            Check(Face(t)==Scott&&t.Player.Form==Form.AlterEgo,"Tiny to Scott Lang");
            t=Respond(t,t.Player.IdentityId);Check(t.Player.Health==91,"Time to Unwind healed 1");
            var g=Start();g.Turn=2;g.MainScheme.Threat=5;g=Apply(g,new(CommandKind.ChangeForm,g.Player.Id,TargetId:Giant));g=Respond(g,null);
            g.TurnUses.Clear();g=Apply(g,new(CommandKind.ChangeForm,g.Player.Id,TargetId:Tiny));g=Respond(g,g.Player.IdentityId);g=Settle(g);
            Check(Face(g)==Tiny&&g.MainScheme.Threat==4,"Giant to Tiny: Puny Pest removed 1 threat");
            Check(e.FormLabel(Giant)=="Ant-Man (Giant)"&&e.FormLabel(Tiny)=="Ant-Man (Tiny)"&&e.FormLabel(Scott)=="Scott Lang","Form labels");
            Check(e.Checkpoint(g)==e.Checkpoint(Fresh(g)),"Checkpoint roundtrip");
        });
        Test("Resize and Swarm Tactics change to the other hero form without using the turn's change (rulesheet); Swarm Tactics needs Wasp in play (Team-Up) and readies you",()=>
        {
            var s=Start();var resize=Put(s,"12005",Zone.Hand);var hand=s.Zones[Zone.Hand].Count;
            s=Play(s,resize);s=Respond(s,null);
            Check(Face(s)==Giant&&s.Zones[Zone.Hand].Count==hand-1+1,"Resize: Giant form, drew 1");
            Check(e.LegalActions(s).Any(a=>a.Kind==CommandKind.ChangeForm),"The turn's form change is still available");
            var t=Start();var swarm=Put(t,"12020",Zone.Hand);Mental(t);
            Check(!e.CanPlay(t,swarm,out var why)&&why.Contains("Team-Up"),"Swarm Tactics without Wasp: "+why);
            Put(t,"12002",Zone.Allies);Exhaust(t,t.Player.IdentityId);
            Check(e.CanPlay(t,swarm,out why),"With the Wasp ally in play: "+why);
            t=Play(t,swarm,null,t.Zones[Zone.Hand].First(c=>c!=swarm));t=Respond(t,null);
            Check(Face(t)==Giant&&t.Cards[t.Player.IdentityId].Ready,"Swarm Tactics: Giant form, ready");
        });
        Test("Giant and Tiny cards: Giant Stomp, Hive Mind with Army of Ants, Army of Ants, Pym Particles (after the cost: ruling of June 2022), Ant-Man's Helmet, Giant Strength, Wrist Gauntlets",()=>
        {
            var s=Start();var stomp=Put(s,"12003",Zone.Hand);
            Check(!e.CanPlay(s,stomp,out _),"Giant Stomp only in Giant form");
            s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id,TargetId:Giant));s=Respond(s,null);
            var minion=k.Put(s,"01103",Zone.Minions);s.Cards[minion].Status=new();s.Villain.Status=new();var hp=s.Villain.Health;
            s=Play(s,stomp,null,Energy(s),Energy(s),Energy(s));s=Settle(s,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==x.Villain.CardId)?.Value);
            Check(s.Cards[minion].Damage==1||s.Cards[minion].Zone!=Zone.Minions,"1 damage to each minion");
            Check(s.Villain.Health==hp-8,$"8 damage to the villain: {hp-s.Villain.Health}; {string.Join(" / ",s.Events.TakeLast(10).Select(x=>x.Kind+":"+x.Message))}");
            var h=Start();h.MainScheme.Threat=10;var mind=Put(h,"12004",Zone.Hand);Put(h,"12007",Zone.Supports);Put(h,"12007",Zone.Supports);
            h=Play(h,mind,h.MainScheme.CardId,Energy(h),Energy(h));h=Settle(h);
            Check(h.MainScheme.Threat==10-4,"Hive Mind: 2 + 1 per Army of Ants");
            var a=Start();var ants=Put(a,"12007",Zone.Supports);a.Villain.Status=new();hp=a.Villain.Health;
            Check(e.CanUseAbility(a,ants),"Army of Ants in Tiny form");
            a=Apply(a,new(CommandKind.UseAbility,a.Player.Id,ants));a=Settle(a,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==x.Villain.CardId)?.Value);
            Check(a.Villain.Health==hp-1&&!a.Cards[ants].Ready,"1 damage, exhausted");
            var p=Start();var pym=Put(p,"12006",Zone.Hand);var first=Put(p,"01087",Zone.Hand);var deck=p.Zones[Zone.PlayerDeck].Count;p.Villain.Status=new();
            p=Play(p,first,p.Villain.CardId,pym,Energy(p));p=Settle(p,x=>x.Decision!.Options.Any(o=>o.Value=="use")?"use":null); // a Hero Response, offered (Q2 LC-15)
            Check(p.Zones[Zone.PlayerDeck].Count==deck-1,"Pym Particles in Tiny form: drew 1");
            var helm=Start();Put(helm,"12008",Zone.Upgrades);Put(helm,"12009",Zone.Upgrades);helm.Player.Health=50;
            helm=Apply(helm,new(CommandKind.ChangeForm,helm.Player.Id,TargetId:Giant));
            var helmet=helm.Zones[Zone.Upgrades].First(c=>helm.Cards[c].DefinitionId=="12008");var strength=helm.Zones[Zone.Upgrades].First(c=>helm.Cards[c].DefinitionId=="12009");
            Check(e.WindowOptions(helm).Select(o=>o.CardId).Contains(helmet)&&e.WindowOptions(helm).Select(o=>o.CardId).Contains(strength),"Helmet and Giant Strength respond to Giant form");
            helm=Respond(helm,helmet);helm=Respond(helm,strength);helm=Respond(helm,null);
            Check(helm.Player.Health==52&&e.Value(helm,helm.Player.IdentityId,Stat.Attack)==4,"Helmet healed 2; Giant Strength +1 ATK");
            var w=Start();var gauntlets=Put(w,"12010",Zone.Upgrades);Energy(w);Energy(w);
            Check(e.CanUseAbility(w,gauntlets),"Wrist Gauntlets in Tiny form");
            w=Apply(w,new(CommandKind.UseAbility,w.Player.Id,gauntlets));
            w=Apply(w,new(CommandKind.PlayCard,w.Player.Id,gauntlets,CardIds:w.Zones[Zone.Hand].ToList()));w=Settle(w,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==x.Villain.CardId)?.Value);
            Check(w.Villain.Status.Confused==1&&!w.Cards[gauntlets].Ready,"Two [energy] confused the villain");
        });
        Test("Leadership: the Ant-Man ally's pym counters from overpaying (not from a cost reduction: ruling 158), Giant-Man, Ronin, Stinger outside the ally limit, Call for Aid, Moxie, Power Gloves, Reinforced Suit",()=>
        {
            // Moxie gives a single [mental] resource; the basic Energy gives two.
            var s=Start();var ant=Put(s,"12011",Zone.Hand);
            s=Play(s,ant,null,Put(s,"12016",Zone.Hand),Put(s,"12016",Zone.Hand),Put(s,"12016",Zone.Hand));s=Settle(s);
            Check(s.Zones[Zone.Allies].Contains(ant)&&s.Cards[ant].Counters["pym"]==3&&e.HitPoints(s,ant)==3,$"3 overpaid: 3 pym counters, 3 hit points ({s.Cards[ant].Zone}, {string.Join(",",s.Cards[ant].Counters)}; {string.Join(" / ",s.Events.TakeLast(8).Select(x=>x.Kind+":"+x.Message))})");
            var z=Start();var zero=Put(z,"12011",Zone.Hand);z=Play(z,zero);z=Settle(z);
            Check(z.Cards[zero].Zone==Zone.PlayerDiscard,"Without overpaying he has no hit points and is defeated");
            var g=Start();var giant=Put(g,"12012",Zone.Allies);Check(e.Value(g,giant,Stat.Attack)==4,"Giant-Man +2 ATK at full health");g.Cards[giant].Damage=2;Check(e.Value(g,giant,Stat.Attack)==2,"Not below 3 remaining");
            var r=Start();var ronin=Put(r,"12013",Zone.Allies);Check(e.Value(r,ronin,Stat.Thwart)==1,"Ronin without an upgrade");
            var suit=Put(r,"12018",Zone.Upgrades);r.Cards[suit].AttachedTo=ronin;
            Check(e.Value(r,ronin,Stat.Thwart)==2&&e.Value(r,ronin,Stat.Attack)==3&&e.HitPoints(r,ronin)==5,"With Reinforced Suit: +1 THW, +1 ATK, +2 HP");
            var st=Start();Put(st,"12012",Zone.Allies);Put(st,"12013",Zone.Allies);Put(st,"12002",Zone.Allies);var stinger=Put(st,"12014",Zone.Hand);
            st=Play(st,stinger,null,Energy(st));st=Settle(st);
            Check(st.Zones[Zone.Allies].Count==4&&st.Zones[Zone.Allies].Contains(stinger),"Stinger does not count against the ally limit");
            var ae=Start(hero:false);var stinger2=Put(ae,"12014",Zone.Hand);Energy(ae);Check(!e.CanPlay(ae,stinger2,out _),"Stinger needs an Avenger identity (not Scott Lang)");
            var c=Start();var aid=Put(c,"12015",Zone.Hand);k.Top(c,Zone.PlayerDeck,"12013");k.Top(c,Zone.PlayerDeck,"01088");
            c=Play(c,aid);c=Settle(c);
            Check(c.Zones[Zone.Hand].Any(x=>c.Cards[x].DefinitionId=="12013")&&c.Zones[Zone.PlayerDiscard].Any(x=>c.Cards[x].DefinitionId=="01088"),"Call for Aid: Ronin to hand, Energy discarded");
            var m=Start();m.Turn=2;var moxie=Put(m,"12016",Zone.Hand);
            m=Apply(m,new(CommandKind.ChangeForm,m.Player.Id,TargetId:Giant));
            Check(e.WindowOptions(m).Any(o=>o.CardId==moxie),"Moxie after a change of form");
            m=Respond(m,moxie);m=Respond(m,null);
            Check(e.Value(m,m.Player.IdentityId,Stat.Attack)==4&&e.Value(m,m.Player.IdentityId,Stat.Defense)==4,"Moxie: +1 ATK, +1 DEF");
            var pg=Start();var ally=Put(pg,"12013",Zone.Allies);var gloves=Put(pg,"12017",Zone.Upgrades);pg.Cards[gloves].AttachedTo=ally;pg.MainScheme.Threat=5;pg.Villain.Status=new();var vhp=pg.Villain.Health;
            pg=Apply(pg,new(CommandKind.AllyThwart,pg.Player.Id,ally,pg.MainScheme.CardId));pg=Settle(pg,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value=="damage"||o.Value==x.Villain.CardId)?.Value);
            Check(pg.Villain.Health==vhp-1,"Power Gloves: 1 damage after the ally thwarts");
        });
        Test("Team-Building Exercise plays a card sharing a trait with your hero for 1 less; aspect cards: Moment of Triumph heals the excess (overkill too), Lay Down the Law 4 with [mental], Muster Courage by stage number, Assess the Situation",()=>
        {
            var s=Start();var tbe=Put(s,"12024",Zone.Supports);var ronin=Put(s,"12013",Zone.Hand);Energy(s);Energy(s);
            Check(e.CanUseAbility(s,tbe),"Ronin (Avenger) shares a trait with Ant-Man");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,tbe));s=Settle(s,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==ronin)?.Value);
            Check(s.Payment is {Cost:2}&&s.Payment.CardId==ronin,"Ronin's payment costs 2");
            var pay=s.Zones[Zone.Hand].Where(c=>c!=ronin).ToList();
            Check(pay.Count==2,"Two Energy cards in hand: "+string.Join(",",pay.Select(c=>s.Cards[c].DefinitionId)));
            s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,ronin,CardIds:pay));s=Settle(s);
            Check(s.Zones[Zone.Allies].Contains(ronin)&&!s.Cards[tbe].Ready,"Ronin in play for 2");
            var m=Start();m=Apply(m,new(CommandKind.ChangeForm,m.Player.Id,TargetId:Giant));m=Respond(m,null);m.Player.Health=50;
            var minion=k.Put(m,"01110",Zone.Minions);m.Cards[minion].Status=new();var triumph=Put(m,"12030",Zone.Hand);
            var hp=e.HitPoints(m,minion);m=Apply(m,new(CommandKind.Attack,m.Player.Id,TargetId:minion));
            Check(e.WindowOptions(m).Any(o=>o.CardId==triumph)||hp>=3,"Moment of Triumph offered after a defeating attack with excess");
            if(hp<3){m=Respond(m,triumph);Check(m.Player.Health==50+(3-hp),"Healed the excess "+(3-hp));}
            var l=Start(hero:false);l.Turn=2;l.MainScheme.Threat=10;var law=Put(l,"12031",Zone.Hand);var genius=Mental(l);
            l=Apply(l,new(CommandKind.ChangeForm,l.Player.Id,TargetId:Tiny));
            l=Apply(l,new(CommandKind.Interrupt,l.Player.Id,SourceId:law,CardIds:[genius],DecisionId:l.Window!.Id));
            l=Settle(l,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==x.MainScheme.CardId)?.Value);
            Check(l.MainScheme.Threat==10-4,"Lay Down the Law paid with [mental]: 4 threat removed (Puny Pest may follow): "+l.MainScheme.Threat);
            var c=Start();var courage=Put(c,"12032",Zone.Hand);var a1=Put(c,"12013",Zone.Allies);c.Villain.Stage=1;
            c=Play(c,courage,null,Energy(c),Energy(c),Energy(c));c=Settle(c,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==a1)?.Value);
            Check(c.Cards[a1].Status.Tough==1^c.Player.Status.Tough==1,"Muster Courage at stage I: one tough status card");
            var x2=Start();var assess=Put(x2,"12033",Zone.Hand);x2=Play(x2,assess);x2=Settle(x2);Check(e.HandSize(x2)==6,"Assess the Situation: hand size 6");
        });
        Test("Care for Cassie locks your form until your next turn ends; Tech Theft blanks Tech player cards; Yellowjacket gains Giant and retaliate or Tiny and +1 ATK; Size Increase loses a counter each activation; Yellowjacket's Plan reveals a nemesis card",()=>
        {
            var s=Start(hero:false);var cassie=k.Put(s,"12025",Zone.Resolving);var card=Put(s,"01087",Zone.Hand);
            s=Settle(Run(s,new Effect(EffectKind.WhenRevealed,cassie)),x=>x.Decision?.Options.FirstOrDefault(o=>o.Value=="discard")?.Value??x.Decision?.Options.FirstOrDefault(o=>o.Value==card)?.Value);
            Check(s.Cards[card].Zone==Zone.PlayerDiscard,"Care for Cassie: a card discarded");
            Check(!e.LegalActions(s).Any(a=>a.Kind==CommandKind.ChangeForm),"No form change this turn");
            s.Turn++;s.TurnUses.Clear();Check(!GameEngine.CanChangeFormByEffect(s),"Nor during your next turn");
            s.Turn++;Check(GameEngine.CanChangeFormByEffect(s),"Afterwards again");
            var t=Start();var gauntlets=Put(t,"12010",Zone.Upgrades);Energy(t);Energy(t);
            Check(e.CanUseAbility(t,gauntlets),"Wrist Gauntlets usable");
            var theft=k.Put(t,"12026",Zone.SideSchemes);t.Cards[theft].Counters["threat"]=2;
            Check(!e.CanUseAbility(t,gauntlets),"Tech Theft blanks the Tech upgrade");
            Move(t,theft,Zone.EncounterDiscard);Check(e.CanUseAbility(t,gauntlets),"Usable again once Tech Theft leaves");
            var y=Start();var jacket=k.Put(y,"12027",Zone.Minions);
            Check(e.HasTrait(y,jacket,"Tiny")&&e.Value(y,jacket,Stat.Attack)==3&&e.KeywordValue(y,jacket,Keyword.Retaliate)==0,"Tiny: Tiny trait, +1 ATK");
            y=Apply(y,new(CommandKind.ChangeForm,y.Player.Id,TargetId:Giant));y=Respond(y,null);
            Check(e.HasTrait(y,jacket,"Giant")&&e.Value(y,jacket,Stat.Attack)==2&&e.KeywordValue(y,jacket,Keyword.Retaliate)==1,"Giant: Giant trait, retaliate 1");
            var z=Start();var yj=k.Put(z,"12027",Zone.Minions);z.Cards[yj].Status=new();var size=k.Put(z,"12028",Zone.Resolving);
            z=Settle(Run(z,new Effect(EffectKind.WhenRevealed,size)));
            Check(z.Cards[size].AttachedTo==yj&&z.Cards[size].Counters.GetValueOrDefault("size")==3&&e.Value(z,yj,Stat.Attack)==5,$"Size Increase on Yellowjacket: 3 counters, +2 ATK ({z.Cards[size].Zone}, {z.Cards[size].AttachedTo==yj}, {string.Join(",",z.Cards[size].Counters)}, ATK {e.Value(z,yj,Stat.Attack)})");
            z=Settle(Run(z,new Effect(EffectKind.Activate,yj,Detail:"attack")));
            Check(z.Cards[size].Counters["size"]==2,"A counter removed after Yellowjacket activates");
            var v=Start();var vsize=k.Put(v,"12028",Zone.Resolving);v=Settle(Run(v,new Effect(EffectKind.WhenRevealed,vsize)));
            Check(v.Cards[vsize].AttachedTo==v.Villain.CardId,"Without Yellowjacket it attaches to the villain");
            var p=Start();k.Top(p,Zone.EncounterDeck,"12026");k.Top(p,Zone.EncounterDeck,"01104");var plan=k.Put(p,"12029",Zone.Resolving);
            p=Settle(Run(p,new Effect(EffectKind.WhenRevealed,plan)));
            Check(p.Zones[Zone.SideSchemes].Any(c=>p.Cards[c].DefinitionId=="12026"),"Yellowjacket's Plan revealed Tech Theft");
        });
        Test("Ant-Man plays to a result with every deck and against several villains (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var setups=e.Catalog.Decks.Values.Where(d=>d.Identity=="ant-man").Select(d=>new GameSetup("ant-man",d.Id,"rhino","standard",["bomb_scare"]))
                .Concat([new GameSetup("ant-man","ant-man-leadership","kang","expert",["temporal"]),new GameSetup("ant-man","ant-man-leadership","red-skull","standard",["hydra_assault","hydra_patrol"]),
                    new GameSetup("ant-man","ant-man-leadership","wrecking-crew","standard",[]),new GameSetup("ant-man","ant-man-leadership","mutagen-formula","expert",["goblin_gimmicks"])]);
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c7.3-fuzz-failures");
                    Check(result.Passed,$"{setup.Deck} vs {setup.Scenario} seed {seed}: {result.Failure}");
                }
        });
    }
}
