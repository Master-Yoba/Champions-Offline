using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C10.6: Spectrum, and every aspect and basic card of The Mad Titan's Shadow. Rules: the rulebook (docs/rules/mad-titans-shadow-rules.md:
// additional forms; the starter decks), RR v1.8 and the printed cards; FFG rulings on Loss of Control (no energy form flips
// faceup, 177), Gamma Blast (Gamma's response after the whole first sentence), Pulsar Shield (DEF used once, 96), the Cosmic
// Entity events (encounter cards once shuffled in; a boost goes to its owner's discard pile), Magic Attack (the number chosen
// first), Innovation (spent while overpaying), Permanent cards outside the deck size.
static class SpectrumChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C10.6 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        const string Gamma="21002",Photon="21003",Pulsar="21004";
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Spec(string scenario="rhino",string deck="spectrum-leadership")=>new("spectrum",deck,scenario,"standard",[e.Catalog.Setups.First(x=>x.Scenario==scenario).Modules is var m&&m.Count>0?m[0]:"bomb_scare"]);
        string Card(GameState s,string code)=>s.Cards.Values.First(c=>c.DefinitionId==code).Id;
        bool FaceUp(GameState s,string id)=>!s.Cards[id].Counters.ContainsKey(GameEngine.FacedownCounter);
        GameState Settle(GameState s,string? take=null,bool use=false)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null,useInterrupt:use);
        // Solo against Rhino after the mulligan; in hero form with this energy form chosen by Energy Transformation.
        GameState Start(string? form=Gamma,string scenario="rhino")
        {
            var s=e.Create("kit",7,setup:Spec(scenario));s=k.Settle(k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
            if(form is not null){s=k.Apply(Fresh(s),new(CommandKind.ChangeForm,s.Player.Id));s=Settle(s,Card(s,form));}
            k.ClearHand(s);s.MainScheme.Limit=100;return s;
        }
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        // A new copy played from hand, paid with fresh resource cards (overpaying is allowed).
        string NewCard(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        GameState Play(GameState s,string code,string? target=null,string? take=null,bool use=false)
        {
            var id=NewCard(s,code,Zone.Hand);foreach(var r in new[]{"01088","01089","01090"})NewCard(s,r,Zone.Hand);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Payment is {} p)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id&&e.Definition(s,c).Type=="resource").Take(Math.Max(1,(p.Cost+1)/2)).ToList()));
            return Settle(s,take,use);
        }
        GameState Reveal(GameState s,string code,string? take=null){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id),take);}
        GameState Activate(GameState s,string enemy,string detail="attack"){k.Top(s,Zone.EncounterDeck,"01104");return Settle(Run(s,new Effect(EffectKind.Activate,enemy,Detail:detail)));}

        Test("setup: the three energy forms begin in play facedown (outside the deck size); Energy Transformation flips the chosen one faceup; Power Down turns them facedown again",()=>
        {
            var a=e.Create("kit",7,setup:Spec());
            Check(new[]{Gamma,Photon,Pulsar}.All(c=>a.Zones[Zone.Upgrades].Contains(Card(a,c))&&!FaceUp(a,Card(a,c)))&&a.Zones[Zone.PlayerDeck].Count+a.Zones[Zone.Hand].Count==40,"Three facedown energy forms in play before the opening hand; 40 cards in deck and hand");
            var s=Start(Photon);var atk=e.Value(s,s.Player.IdentityId,Stat.Attack);
            Check(FaceUp(s,Card(s,Photon))&&!FaceUp(s,Card(s,Gamma))&&e.Value(s,s.Player.IdentityId,Stat.Thwart)==3,"Energy Transformation: Photon faceup, Spectrum THW 1 + 2");
            s.TurnUses.Clear();s=Settle(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            Check(s.Player.Form==Form.AlterEgo&&new[]{Gamma,Photon,Pulsar}.All(c=>!FaceUp(s,Card(s,c))),"Power Down: all facedown in alter-ego");
            var lc=Start(null);var loss=k.Put(lc,"21026",Zone.EncounterDeck);lc=Settle(e.RevealEncounter(Fresh(lc),loss));
            Check(lc.Zones[Zone.Supports].Contains(loss),"Loss of Control stays in Monica's play area");
            lc=Settle(Apply(lc,new(CommandKind.ChangeForm,lc.Player.Id)));
            Check(lc.Player.Form==Form.Hero&&new[]{Gamma,Photon,Pulsar}.All(c=>!FaceUp(lc,Card(lc,c))),"With Loss of Control, changing to hero form leaves every energy form facedown (ruling 177)");
            var rm=Start(null);var l2=k.Put(rm,"21026",Zone.EncounterDeck);rm=Settle(e.RevealEncounter(Fresh(rm),l2));
            rm=Settle(Apply(rm,new(CommandKind.UseAbility,rm.Player.Id,l2)));Check(rm.Cards[l2].Zone==Zone.Removed&&!rm.Cards[rm.Player.IdentityId].Ready,"Its Alter-Ego Action: exhaust Monica → removed from the game");
        });
        Test("changing energy forms: the form's own response, Moxie (it counts as changing form), not Taskmaster's 'changes to hero form'; Speed of Light and Blue Marvel",()=>
        {
            var s=Start(Gamma);var hand=s.Zones[Zone.Hand].Count;
            s=Play(s,"21010",take:Card(s,Photon));
            Check(FaceUp(s,Card(s,Photon))&&!FaceUp(s,Card(s,Gamma))&&s.Zones[Zone.Hand].Count>=hand,"Speed of Light: Photon faceup and a card drawn");
            var mx=Start(Gamma);var moxie=NewCard(mx,"21017",Zone.Hand);var sol=NewCard(mx,"21010",Zone.Hand);
            mx=Apply(mx,new(CommandKind.InitiatePlay,mx.Player.Id,SourceId:sol));
            for(var n=0;n<10&&mx.Window?.Kind!=WindowKind.FormChanged;n++)
                mx=mx.Payment is not null?Apply(mx,new(CommandKind.PlayCard,mx.Player.Id,SourceId:sol,CardIds:[])):mx.Decision is {} d?k.Choose(Fresh(mx),d.Options.Any(o=>o.Value==Card(mx,Photon))?Card(mx,Photon):d.Options[0].Value):mx.Acknowledgment is not null?k.Ack(Fresh(mx)):mx.Window is {} w?Apply(mx,new(CommandKind.Interrupt,mx.Player.Id,DecisionId:w.Id)):mx;
            Check(mx.Window?.Kind==WindowKind.FormChanged&&e.InterruptOptions(mx).Contains(moxie),"Moxie is offered after the energy form change");
            var t=Start(Gamma);var vh=t.Villain.Health;t=Play(t,"21010",take:Card(t,Photon));
            Check(t.Events.Any(x=>x.Message.Contains("Photon"))&&e.Value(t,t.Player.IdentityId,Stat.Thwart)==3&&e.Value(t,t.Player.IdentityId,Stat.Attack)==1,"Photon: +2 THW, Gamma's +2 ATK gone");
            var b=Start(Pulsar);var blue=NewCard(b,"21005",Zone.Hand);foreach(var r in new[]{"01088","01089"})NewCard(b,r,Zone.Hand);
            b=Apply(b,new(CommandKind.InitiatePlay,b.Player.Id,SourceId:blue));
            b=Apply(b,new(CommandKind.PlayCard,b.Player.Id,SourceId:blue,CardIds:b.Zones[Zone.Hand].Where(c=>c!=blue).Take(2).ToList()));
            var gamma=Card(b,Gamma);
            for(var n=0;n<12&&(b.Decision is not null||b.Window is not null||b.Acknowledgment is not null);n++)
                b=b.Decision is {} d?k.Choose(Fresh(b),d.Options.Any(o=>o.Value=="change")?"change":d.Options.Any(o=>o.Value==gamma)?gamma:d.Options[0].Value):b.Acknowledgment is not null?k.Ack(Fresh(b)):Apply(b,new(CommandKind.Interrupt,b.Player.Id,DecisionId:b.Window!.Id));
            Check(b.Zones[Zone.Allies].Contains(blue)&&FaceUp(b,Card(b,Gamma)),"Blue Marvel enters play: change energy forms (to Gamma)");
        });
        Test("Spectrum's events: Gamma Blast, Photon Speed, Pulsar Shield; Energy Duplication",()=>
        {
            var g=Start(Photon);var vh=g.Villain.Health;g=Play(g,"21007",g.Villain.CardId);
            Check(FaceUp(g,Card(g,Gamma))&&g.Villain.Health<=vh-7,"Gamma Blast: Gamma energy form and 7 damage (plus Gamma's 1 if taken)");
            var g2=Start(Gamma);var m=k.Put(g2,"01092",Zone.Minions);g2.Cards[m].AssignedTo=g2.Player.Id;var vh2=g2.Villain.Health;g2=Play(g2,"21007",m);
            Check(g2.Cards[m].Zone!=Zone.Minions&&g2.Villain.Health<vh2,"Already in Gamma: the attack gains overkill (excess to Rhino)");
            var p=Start(Gamma);var side=k.Put(p,"01113",Zone.SideSchemes);p.Cards[side].Counters["threat"]=5;p=Play(p,"21008",take:side);
            Check(FaceUp(p,Card(p,Photon))&&p.Cards[side].Counters["threat"]==1,"Photon Speed: Photon energy form and 4 threat removed");
            // A crisis scheme (Crowd Control) in play: from Pulsar it still applies; already in Photon the thwart ignores it.
            var ps=Start(Pulsar);var crisis=k.Put(ps,"01108",Zone.SideSchemes);ps.Cards[crisis].Counters["threat"]=3;ps.MainScheme.Threat=5;
            ps=Play(ps,"21008",take:ps.MainScheme.CardId);Check(FaceUp(ps,Card(ps,Photon))&&ps.MainScheme.Threat==5,"Photon Speed from Pulsar: the crisis icon keeps the main scheme's threat");
            var pp=Start(Photon);var crisis2=k.Put(pp,"01108",Zone.SideSchemes);pp.Cards[crisis2].Counters["threat"]=3;pp.MainScheme.Threat=5;
            pp=Play(pp,"21008",take:pp.MainScheme.CardId);Check(pp.MainScheme.Threat==1&&pp.Cards[crisis2].Counters["threat"]==3,"Photon Speed already in Photon: crisis ignored, 4 threat removed from the main scheme");
            var pc=Start(Photon);var cr=k.Put(pc,"21028",Zone.SideSchemes);pc.Cards[cr].Counters["threat"]=2;
            var en=k.Put(pc,"21006",Zone.Upgrades);Check(e.ResourceAbilities(pc).Any(a=>a.Id==en&&a.Symbol=="Mental"),"Energy Duplication: Photon's printed [mental]");
            var sh=Start(Gamma);var shield=k.Put(sh,"21009",Zone.Hand);sh.Cards[sh.Player.IdentityId].Ready=true;k.Put(sh,"01088",Zone.Hand);
            k.Top(sh,Zone.EncounterDeck,"01104");var x=Run(sh,new Effect(EffectKind.Activate,sh.Villain.CardId,Detail:"attack"));
            for(var n=0;n<20&&!(x.Window?.Kind==WindowKind.HeroDefending);n++){if(x.Acknowledgment is not null)x=k.Ack(Fresh(x));else if(x.Activation?.AwaitingDefender==true)x=Apply(x,new(CommandKind.Defend,x.Player.Id,TargetId:x.Player.IdentityId,DecisionId:x.Activation.Id));else if(x.Window is {} w)x=Apply(x,new(CommandKind.Interrupt,x.Player.Id,DecisionId:w.Id));else break;}
            Check(x.Window?.Kind==WindowKind.HeroDefending&&e.InterruptOptions(x).Contains(shield),"Pulsar Shield is offered as Spectrum defends");
            x=Settle(Apply(x,new(CommandKind.Interrupt,x.Player.Id,shield,CardIds:[x.Zones[Zone.Hand].First(c=>c!=shield)],DecisionId:x.Window!.Id)));
            Check(FaceUp(x,Card(x,Pulsar))&&x.Cards[x.Player.IdentityId].Ready,"Pulsar energy form; Spectrum readied");
        });
        Test("Spectrum's nemesis set: Radioactive Man, Reactor Meltdown, Sap Power, Radioactive Blast",()=>
        {
            var s=Start(Gamma);var ally=k.Put(s,"01083",Zone.Allies);var man=k.Put(s,"21027",Zone.Minions);s.Cards[man].AssignedTo=s.Player.Id;var hp=s.Player.Health;
            s=Activate(s,man,"scheme");Check(s.Cards[ally].Damage==1&&hp-s.Player.Health==1,"Radioactive Man activates: 1 damage to each of your characters");
            var r=Start(Gamma);var melt=k.Put(r,"21028",Zone.SideSchemes);r.Cards[melt].Counters["threat"]=1;var rh=r.Player.Health;
            r=Settle(Apply(r,new(CommandKind.Thwart,r.Player.Id,TargetId:melt)));Check(rh-r.Player.Health==1,"Reactor Meltdown defeated: 1 damage to each friendly character");
            var sp=Start(Gamma);sp=Reveal(sp,"21029");var sap=sp.Cards.Values.First(c=>c.DefinitionId=="21029").Id;var sh=sp.Player.Health;
            Check(sp.Cards[sap].AttachedTo==sp.Player.IdentityId,"Sap Power attaches to Spectrum");
            sp=k.EndTurn(Fresh(sp));for(var n=0;n<10&&sp.Acknowledgment is not null;n++)sp=k.Ack(Fresh(sp)); // the villain phase opens; no enemy attack resolves without a defender choice
            Check(sp.Player.Health==sh-1&&sp.Events.Any(x=>x.Message.StartsWith("Sap Power: ")),"After her turn ends, she takes 1 damage");
            var b=Start(Gamma);var bh=b.Player.Health;b=Reveal(b,"21030");Check(bh-b.Player.Health==2,"Radioactive Blast (hero): 2 damage");
        });
        Test("the Leadership and basic cards of Spectrum's precon",()=>
        {
            var c=Start(Gamma);var cap=k.Put(c,"21011",Zone.Hand);k.Put(c,"01051",Zone.Allies);Check(e.Cost(c,cap)==6-2,"Captain America costs 1 less per Avenger character (Spectrum and Tigra)");
            var pm=Start(Gamma);var man=k.Put(pm,"21012",Zone.Hand);pm=Play(pm,"21012");man=pm.Cards.Values.First(x=>x.DefinitionId=="21012"&&x.Zone==Zone.Allies).Id;
            Check(pm.Cards[man].Counters.GetValueOrDefault("chi")==2,"Power Man enters with 2 chi counters");
            pm=Settle(Apply(pm,new(CommandKind.UseAbility,pm.Player.Id,man)),"2");Check(e.Value(pm,man,Stat.Attack)==4&&pm.Cards[man].Counters["chi"]==0,"Discarding 2 chi: +4 ATK this phase");
            var wt=Start(Gamma);wt=Play(wt,"21013",use:true);Check(wt.Events.Any(x=>x.Message=="White Tiger: draw 1 card(s)."),"White Tiger: draw 1 (Rhino I is stage 1)");
            var ma=Start(Gamma);var mighty=k.Put(ma,"21015",Zone.Supports);var bird=k.Put(ma,"01051",Zone.Allies);
            Check(e.Value(ma,bird,Stat.Attack)==e.Catalog.Definitions["01051"].Attack+1,"Mighty Avengers: each Avenger ally gets +1 ATK while all your characters are Avengers");
            var mon=Start(null);var m2=k.Put(mon,"21015",Zone.Supports);var b2=k.Put(mon,"01051",Zone.Allies);Check(e.Value(mon,b2,Stat.Attack)==e.Catalog.Definitions["01051"].Attack,"Monica Rambeau is no Avenger: no bonus");
            var bt=Start(Gamma);var band=k.Put(bt,"21018",Zone.Hand);k.Put(bt,"01051",Zone.Allies);k.Put(bt,"01083",Zone.Allies);
            var forCard=k.Put(bt,"21011",Zone.Hand);Check(e.ResourceValue(bt,band,forCard)==2,"Band Together: a [wild] per ally (2)");
            var bl=Start(Gamma);var blade=k.Put(bl,"21019",Zone.Allies);bl.Cards[blade].Ready=true;
            bl=Settle(Apply(bl,new(CommandKind.AllyAttack,bl.Player.Id,blade,TargetId:bl.Villain.CardId)));Check(bl.Cards[blade].Zone==Zone.PlayerDiscard,"Blade attacks with no [physical] in hand: discarded");
            var rr=Start(Gamma);var rumble=k.Put(rr,"21022",Zone.Upgrades);rr.Cards[rr.Player.IdentityId].Ready=false;
            rr=Play(rr,"21010",take:Card(rr,Pulsar),use:true);
            Check(rr.Cards[rumble].Zone==Zone.PlayerDiscard&&rr.Cards[rr.Player.IdentityId].Ready,"Ready to Rumble answers an energy form change: discarded, Spectrum readied");
            var tm=Start(Gamma,"taskmaster");var seen=tm.Events.Count;tm=Play(tm,"21010",take:Card(tm,Photon));
            Check(!tm.Events.Skip(seen).Any(x=>x.SourceId is {} src&&tm.Cards.TryGetValue(src,out var c)&&c.DefinitionId.StartsWith("04")&&e.Definition(tm,src).Type=="villain"),"Taskmaster's 'after a player changes to hero form' ignores an energy form change");
        });
        Test("the Cosmic Entity events: shuffled into the encounter deck; revealed, their effect and removed from the game; as a boost card, to the encounter discard pile (RR v1.8 FAQ; Q3.3 E11); discarded from the deck, to their owner's",()=>
        {
            var s=Start(Gamma);var deck=s.Zones[Zone.EncounterDeck].Count;s=Play(s,"21042");var ib=Card(s,"21042");
            Check(s.Cards[ib].Zone==Zone.EncounterDeck&&s.Zones[Zone.EncounterDeck].Count==deck+1,"In-Betweener shuffled into the encounter deck");
            var vh=s.Villain.Health;s=Settle(e.RevealEncounter(Fresh(s),ib));Check(s.Villain.Health==vh-2&&s.Cards[ib].Zone==Zone.Removed,"Revealed: 2 damage to Rhino, removed from the game");
            var t=Start(Gamma);t.MainScheme.Threat=5;var lt=k.Put(t,"21048",Zone.EncounterDeck);t.Cards[lt]=t.Cards[lt] with{OwnerId=t.Player.Id};t=Settle(e.RevealEncounter(Fresh(t),lt));Check(t.MainScheme.Threat==3&&t.Cards[lt].Zone==Zone.Removed,"Living Tribunal: 2 threat removed");
            var g=Start(Gamma);g.Player.Health-=3;var gh=g.Player.Health;var gd=k.Put(g,"21060",Zone.EncounterDeck);g.Cards[gd]=g.Cards[gd] with{OwnerId=g.Player.Id};g=Settle(e.RevealEncounter(Fresh(g),gd));Check(g.Player.Health==gh+2,"The Gardener: heal 2");
            var b=Start(Gamma);var et=k.Put(b,"21054",Zone.EncounterDeck);b.Cards[et]=b.Cards[et] with{OwnerId=b.Player.Id};b.Zones[Zone.EncounterDeck].Remove(et);b.Zones[Zone.EncounterDeck].Insert(0,et);
            b=Settle(Run(b,new Effect(EffectKind.Activate,b.Villain.CardId,Detail:"attack")));Check(b.Cards[et].Zone==Zone.EncounterDiscard,"Eternity as a boost card goes to the encounter discard pile");
            var dd=k.Start(new GameSetup("spectrum","spectrum-leadership","rhino","standard",["infinity_gauntlet"]),7,false);var space=dd.Cards.Values.First(c=>c.DefinitionId=="21134").Id;Move(dd,space,Zone.Environments);dd.Cards[space].Pile=null;
            var e2=k.Put(dd,"21054",Zone.EncounterDeck);dd.Cards[e2]=dd.Cards[e2] with{OwnerId=dd.Player.Id};dd.Zones[Zone.EncounterDeck].Remove(e2);dd.Zones[Zone.EncounterDeck].Insert(0,e2);
            dd=Settle(Run(dd,new Effect(EffectKind.Chosen,space,Detail:"special")));Check(dd.Cards[e2].Zone==Zone.PlayerDiscard,"Discarded from the encounter deck (the Space Stone): its owner's discard pile");
        });
        Test("the box's aspect cards: Marvel Boy, the Mystic spells (Doctor Strange), Audacity, Determination, Innovation, Preservation, Quasar, Major Victory, Martinex, Charlie-27",()=>
        {
            var mb=Start(Gamma);var boy=k.Put(mb,"21041",Zone.Allies);mb.Cards[boy].Ready=true;mb.Villain.Status.Tough=1;k.Put(mb,"01090",Zone.Hand);
            var a=Apply(mb,new(CommandKind.AllyAttack,mb.Player.Id,boy,TargetId:mb.Villain.CardId));
            Check(a.Window?.Kind==WindowKind.AllyAttacking&&e.InterruptOptions(a).Contains(boy),"Marvel Boy's interrupt is offered as he attacks");
            a=Settle(Apply(a,new(CommandKind.Interrupt,a.Player.Id,boy,CardIds:[a.Zones[Zone.Hand][0]],DecisionId:a.Window!.Id)));
            Check(a.Villain.Status.Tough==0&&a.Villain.Health<a.Villain.MaxHealth&&!a.Cards[boy].Counters.ContainsKey("piercing"),"Piercing discards the tough card; the gained keywords end with the attack");
            var ds=k.Start(new GameSetup("doctor-strange","doctor-strange-protection","rhino","standard",["bomb_scare"]),7,true);k.ClearHand(ds);
            var vh=ds.Villain.Health;ds=Play(ds,"21043",ds.Villain.CardId,"3");Check(ds.Villain.Health==vh-3,"Magic Attack: 3 cards discarded, 3 damage");
            var spec=Start(Gamma);var ma=k.Put(spec,"21043",Zone.Hand);Check(!e.LegalActions(spec).Any(x=>x.SourceId==ma),"Spectrum is no Mystic: Magic Attack cannot be played");
            var au=Start(Gamma);var aud=k.Put(au,"21046",Zone.Hand);var up=k.Put(au,"21044",Zone.Hand);k.Put(au,"01090",Zone.Hand);var avh=au.Villain.Health;
            au=Apply(au,new(CommandKind.InitiatePlay,au.Player.Id,SourceId:up,TargetId:au.Villain.CardId));
            au=Settle(Apply(au,new(CommandKind.PlayCard,au.Player.Id,SourceId:up,TargetId:au.Villain.CardId,CardIds:[aud,au.Zones[Zone.Hand].First(c=>c!=aud&&c!=up)])),"use");
            Check(au.Villain.Health==avh-6,"Audacity spent for Uppercut: 1 more damage to the villain (5 + 1)");
            var q=Start(Gamma);q.MainScheme.Threat=3;var side=k.Put(q,"01113",Zone.SideSchemes);q.Cards[side].Counters["threat"]=2;q=Play(q,"21047",take:"remove");
            Check(q.Cards[side].Counters["threat"]==1,"Quasar: 1 threat removed from each scheme (the crisis side scheme too)");
            var mv=Start(Gamma);var vic=k.Put(mv,"21053",Zone.Allies);var guard=k.Put(mv,"21065",Zone.Allies);mv.Cards[guard].Ready=false;
            mv=Settle(Run(mv,new Effect(EffectKind.DamageFriendly,k.Put(mv,"01104",Zone.Removed),vic,9)),guard,use:true);
            Check(mv.Cards[vic].Zone==Zone.PlayerDiscard&&mv.Cards[guard].Ready,"Major Victory defeated: Martinex (Guardian) readied");
            var mx=Start(Gamma);var tin=k.Put(mx,"21065",Zone.Hand);Check(e.Cost(mx,tin)==3,"Martinex: full cost for a non-Guardian identity");
            var sl=k.Start(new GameSetup("star-lord","star-lord-leadership","rhino","standard",["bomb_scare"]),7,true);var tin2=k.Put(sl,"21065",Zone.Hand);Check(e.Cost(sl,tin2)==2,"Martinex: 1 less for Star-Lord (Guardian)");
            var c27=Start(Gamma);var charlie=k.Put(c27,"21059",Zone.Allies);Check(e.KeywordValue(c27,charlie,Keyword.Retaliate)==1,"Charlie-27: retaliate 1");
        });
        Test("Spectrum plays to a result; the box's aspect and basic cards with Spectrum and Doctor Strange (stress decks, fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Spec(),Spec("thanos","spectrum-leadership"),new GameSetup("spectrum","spectrum-leadership","hela","expert",["legions_of_hel","frost_giants"],Seats:[new("doctor-strange","doctor-strange-protection")])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c10.6-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            foreach(var hero in new[]{"spectrum","doctor-strange"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                int Size()=>cards.Where(p=>!e.Catalog.Definitions[p.Key].Permanent).Sum(p=>p.Value);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="mts"&&(d.Aspect==aspect||d.Aspect=="basic")&&d.Type is not ("hero" or "alter_ego")&&d.SetCode=="").OrderBy(d=>d.Id).ToList();
                foreach(var d in pack)if(!cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))cards[d.Id]=1;
                foreach(var d in e.Catalog.Definitions.Values.Where(d=>d.Aspect==aspect||d.Aspect=="basic").OrderBy(d=>d.Id))
                {
                    if(Size()>=50)break;
                    if(cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))continue;
                    cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,50-Size());
                    if(DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors.Any(error=>!error.StartsWith("A deck has ")))cards.Remove(d.Id);
                }
                while(Size()>50&&cards.Keys.FirstOrDefault(code=>!pack.Any(d=>d.Id==code)&&!DeckRules.Signature(e.Catalog,hero).ContainsKey(code)) is {} extra){if(--cards[extra]==0)cards.Remove(extra);}
                Check(DeckRules.Validate(e.Catalog,hero,aspect,cards) is {IsValid:true},hero+" "+aspect+" stress deck: "+string.Join("; ",DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors));
                Check(pack.All(d=>cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name)),"Every pack card of this aspect included");
                var setup=k.Setup(hero,"ultron") with {Deck="2000000211",DeckList=new("MTS box stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c10.6-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
            Check(new[]{"21007","21008","21010","21016"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Spectrum's events and Mass Attack were seen");
        });
    }
}
