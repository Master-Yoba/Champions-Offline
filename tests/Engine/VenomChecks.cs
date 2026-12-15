using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C9.4: Venom and his pack's aspect and basic cards. Rules: the printed cards; RR Restricted with Venom's extra upgrade and
// Side Holster's extra weapon (FFG ruling March 2024); "paid using only [type]" (wild resources stand in, as for Hulk);
// Grasping Tendrils (the attack is cancelled, and he has defended: ruling 114); Struggle for Control (its second option
// stays available: rulings 183-184); Shadow of the Past puts every set-aside Enraged Symbiote into play (rulesheet FAQ).
static class VenomChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C9.4 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Venom(string scenario="rhino",string deck="venom-justice")=>new("venom",deck,scenario,"standard",[scenario=="rhino"?"bomb_scare":"masters_of_evil"]);
        GameState Start(bool hero=true){var s=k.Start(Venom(),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;foreach(var d in s.Zones[Zone.DealtEncounter].ToList())Move(s,d,Zone.EncounterDeck);return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null,string defender="none")=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null,defender:defender);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string Card(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);if(zone is Zone.Upgrades&&e.Definition(s,id).Rules.Get(Keyword.Uses) is {} uses)s.Cards[id].Counters[uses.Detail!]=uses.Value;return id;}
        // Resource cards of one kind: Energy (2 energy), Genius (2 mental), Strength (2 physical).
        void Pay(GameState s,int n,string code="01089"){for(var i=0;i<n;i++)Card(s,code,Zone.Hand);}
        string last="";
        GameState Play(GameState s,string code,string? target=null,int resources=2,string resource="01089"){var id=last=Card(s,code,Zone.Hand);Pay(s,resources,resource);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Payment is not null)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id&&e.Definition(s,c).Type=="resource").Take((s.Payment.Cost+1)/2).ToList()));return s;}
        string Ally(GameState s,string code){var a=Card(s,code,Zone.Allies);s.Cards[a].Ready=true;return a;}
        string Minion(GameState s,string code="01103"){var m=k.Put(s,code,Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;return m;}
        GameState VillainAttacks(GameState s){k.Top(s,Zone.EncounterDeck,"01104");return Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));}
        GameState Until(GameState s,Func<GameState,bool> done,string defender="none")
        {
            for(var n=0;n<200&&!done(s);n++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(Fresh(s));
                else if(s.Decision is {} d)s=k.Choose(Fresh(s),d.Options.FirstOrDefault(o=>o.Value=="pass")?.Value??d.Options[0].Value);
                else if(s.Activation?.AwaitingDefender==true)s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:defender,DecisionId:s.Activation.Id));
                else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else break;
            }
            return s;
        }
        GameState PlayInWindow(GameState s,string card,string resource="01089",string defender="none")
        {
            s=Until(s,x=>x.Window is not null&&e.InterruptOptions(x).Contains(card),defender);
            Check(s.Window is not null&&e.InterruptOptions(s).Contains(card),e.Definition(s,card).Name+" offered");
            return Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:card,CardIds:s.Zones[Zone.Hand].Where(c=>s.Cards[c].DefinitionId==resource).Take((e.Cost(s,card)+1)/2).ToList(),DecisionId:s.Window!.Id));
        }
        GameState Respond(GameState s,string source)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:source,DecisionId:s.Window!.Id));

        Test("setup: the printed Venom Justice starter (40 cards), 12 hit points; Armed and Ready finds a weapon",()=>
        {
            var c=e.Catalog;Check(c.Decks["venom-justice"].Cards.Values.Sum()==40&&DeckRules.Validate(c,"venom","justice",c.Decks["venom-justice"].Cards).IsValid,"The precon is legal");
            Check(c.Decks.Values.Count(d=>d.Identity=="venom")==1,"Only the official precon is offered (C10.6b)");
            var s=k.Start(Venom(),7);Check(s.Player.MaxHealth==12,"12 hit points");
            Check(s.Zones[Zone.Hand].Any(x=>e.Definition(s,x).Type=="upgrade"&&e.HasTrait(s,x,"Weapon")),"A weapon upgrade in hand after setup");
            Check(s.Zones[Zone.SetAside].Count(x=>s.Cards[x].DefinitionId=="20025")==4,"4 Enraged Symbiotes set aside");
        });
        Test("restricted: Venom controls 3, Side Holster a 4th that is a weapon; other heroes 2",()=>
        {
            var s=Start();Card(s,"20022",Zone.Upgrades);Card(s,"20015",Zone.Upgrades);s=Play(s,"20010",resources:1);Check(s.Decision is null&&s.Zones[Zone.Upgrades].Count==3,"A third restricted upgrade stays");
            s=Play(s,"20008",resources:2);Check(s.Decision?.Prompt.Contains("(limit 3)")==true,"A fourth asks for a discard (limit 3)");
            var h=Start();Card(h,"20021",Zone.Upgrades);Card(h,"20022",Zone.Upgrades);Card(h,"20015",Zone.Upgrades);Card(h,"20010",Zone.Upgrades);h=Play(h,"20008",resources:2);
            Check(h.Decision is null,"With Side Holster: 4 restricted weapons");
            var g=k.Start(new GameSetup("gamora","gamora-aggression","rhino","standard",["bomb_scare"]),7,true);Card(g,"20022",Zone.Upgrades);Card(g,"20015",Zone.Upgrades);g=Play(g,"20010",resources:1);
            Check(g.Decision?.Prompt.Contains("(limit 2)")==true,"Gamora: limit 2");
        });
        Test("Symbiotic Bond: 1 damage for a wild resource, once per phase; the paid-only events",()=>
        {
            var s=Start();var pistol=Card(s,"20010",Zone.Hand);Check(e.CanPlay(s,pistol,out var why),"Payable with Symbiotic Bond: "+why);var hp=s.Player.Health;
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:pistol));s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:pistol,ResourceAbilityIds:[s.Player.IdentityId])));
            Check(s.Player.Health==hp-1&&s.Zones[Zone.Upgrades].Contains(pistol),"1 damage, the pistol played");
            var again=Card(s,"20010",Zone.Hand);Check(!e.CanPlay(s,again,out _),"Once per phase");
            var a=Start();var m=Minion(a);var av=a.Villain.Health;a=Settle(Play(a,"20006",m,resource:"01088"));Check(!a.Zones[Zone.Minions].Contains(m)&&av-a.Villain.Health==5-3,"Savage Attack paid with energy: overkill");
            var b=Start();var bm=Minion(b);var bv=b.Villain.Health;b=Settle(Play(b,"20006",bm,resource:"01090"));Check(b.Villain.Health==bv,"Paid with physical: no overkill");
            var t=Start();t.MainScheme.Threat=5;t=Play(t,"20002");t=k.Choose(Fresh(t),t.MainScheme.CardId);t=Settle(t,take:t.Villain.CardId);Check(t.MainScheme.Threat==2&&t.Villain.Status.Confused>0,"Behind Enemy Lines paid with mental: 3 threat, the villain confused");
            var t2=Start();t2.MainScheme.Threat=5;t2=Settle(Play(t2,"20002",resource:"01088"),take:t2.MainScheme.CardId);Check(t2.Villain.Status.Confused==0,"Paid with energy: no confusion");
            var g=Start();var tendrils=Card(g,"20003",Zone.Hand);Pay(g,1,"01090");var ghp=g.Player.Health;g=Settle(PlayInWindow(VillainAttacks(g),tendrils,"01090"));
            Check(g.Player.Health==ghp&&g.Villain.Status.Stunned>0&&g.Events.Any(x=>x.Message.EndsWith("attack is cancelled.")),"Grasping Tendrils paid with physical: cancelled, the villain stunned");
        });
        Test("his cards: Locked and Loaded, Run and Gun, Project Rebirth 2.0, Multi-Gun, Spider-Sense, Venom's Pistol",()=>
        {
            var l=Start();l=Settle(Play(l,"20004",resources:0));Check(l.Zones[Zone.Hand].Any(x=>e.HasTrait(l,x,"Weapon")),"Locked and Loaded finds a weapon");
            var r=Start();var gun=Card(r,"20022",Zone.Upgrades);r.Cards[gun].Ready=false;r.Cards[r.Player.IdentityId].Ready=false;r=Settle(Play(r,"20005",resources:2));
            Check(r.Cards[gun].Ready&&r.Cards[r.Player.IdentityId].Ready,"Run and Gun readies Venom and his weapons");
            var p=Start(false);var rebirth=Card(p,"20007",Zone.Supports);p.Player.Health=6;p=Apply(p,new(CommandKind.UseAbility,p.Player.Id,SourceId:rebirth));p=Settle(k.Choose(Fresh(p),"heal"));Check(p.Player.Health==9,"Project Rebirth: heal 3");
            var mg=Start();var multi=Card(mg,"20008",Zone.Upgrades);var m1=Minion(mg);var m2=Minion(mg,"01101");mg=Apply(mg,new(CommandKind.UseAbility,mg.Player.Id,SourceId:multi));mg=Settle(k.Choose(Fresh(mg),"minions"));
            Check(mg.Cards[m1].Damage==1&&mg.Cards[m2].Damage==1&&!mg.Cards[multi].Ready,"Multi-Gun: 1 damage to each engaged minion");
            var ss=Start();var sense=Card(ss,"20009",Zone.Upgrades);var hand=ss.Zones[Zone.Hand].Count;ss=Until(VillainAttacks(ss),x=>x.Window is {Kind:WindowKind.AttackInitiated});
            Check(e.InterruptOptions(ss).Contains(sense),"Spider-Sense offered as the villain attacks");ss=Settle(Respond(ss,sense));Check(ss.Zones[Zone.Hand].Count>=hand+1,"Drew 1");
            var vp=Start();var vpistol=Card(vp,"20010",Zone.Upgrades);var vv=vp.Villain.Health;vp=Apply(vp,new(CommandKind.Attack,vp.Player.Id,TargetId:vp.Villain.CardId));vp=Settle(Respond(vp,vpistol));
            Check(vv-vp.Villain.Health==e.Definition(vp,vp.Player.IdentityId).Attack+1&&!vp.Cards[vpistol].Ready,"Venom's Pistol: +1 to his basic attack");
        });
        Test("aspect and basic cards: Jack Flag, Scare Tactic, Making an Entrance, Sonic Rifle, Star-Lord, Plasma Pistol, Fusillade, \"Welcome Aboard\", Shake it Off, Crew Quarters",()=>
        {
            var j=Start();var jack=Ally(j,"20011");j.MainScheme.Threat=5;j=Settle(Apply(j,new(CommandKind.AllyThwart,j.Player.Id,SourceId:jack,TargetId:j.MainScheme.CardId)),take:"ammo");
            Check(j.Cards[jack].Counters.GetValueOrDefault("ammo")==1,"Jack Flag: an ammo counter after he thwarts");j.Cards[jack].Ready=true;var jv=j.Villain.Health;
            j=Apply(j,new(CommandKind.UseAbility,j.Player.Id,SourceId:jack));j=Settle(j,take:j.Villain.CardId);Check(jv-j.Villain.Health==2&&j.Cards[jack].Counters.GetValueOrDefault("ammo")==0,"Spent: 2 damage");
            var sc=Start();var scare=Card(sc,"20012",Zone.Hand);Pay(sc,1);Check(!e.CanPlay(sc,scare,out _),"Scare Tactic needs a confused enemy");sc.Villain.Status.Confused=1;var scv=sc.Villain.Health;
            sc=Settle(Play(sc,"20012",sc.Villain.CardId,resources:1));Check(scv-sc.Villain.Health==3,"3 damage to the confused villain");
            var me=Start();me.MainScheme.Threat=3;me.Player.Health=8;var entrance=Card(me,"20013",Zone.Hand);Pay(me,1,"01090");me=Apply(me,new(CommandKind.Thwart,me.Player.Id,TargetId:me.MainScheme.CardId));me=Settle(PlayInWindow(me,entrance,"01090"));
            Check(me.MainScheme.Threat==0&&me.Player.Health==10,"Making an Entrance: +2 THW cleared the scheme, 2 healed");
            var so=Start();var rifle=Card(so,"20015",Zone.Upgrades);so=Apply(so,new(CommandKind.UseAbility,so.Player.Id,SourceId:rifle));so=Settle(k.Choose(Fresh(so),so.Villain.CardId));
            Check(so.Villain.Status.Confused>0&&so.Cards[rifle].Counters.GetValueOrDefault("charge")==1,"Sonic Rifle confuses Rhino");so.Cards[rifle].Ready=true;var sov=so.Villain.Health;
            so=Apply(so,new(CommandKind.UseAbility,so.Player.Id,SourceId:rifle));so=Settle(k.Choose(Fresh(so),so.Villain.CardId));Check(sov-so.Villain.Health==3&&so.Cards[rifle].Zone==Zone.PlayerDiscard,"Then 3 damage to the confused Rhino; its last charge discards it");
            var sl=Start();sl=Settle(Play(sl,"20016",resources:1));var lord=last;Check(e.HasKeyword(sl,lord,Keyword.Ranged)&&sl.Zones[Zone.DealtEncounter].Count(x=>sl.Cards[x].AssignedTo==sl.Player.Id)==1,"Star-Lord (ally): ranged; deals you an encounter card");
            var pp=Start();var plasma=Card(pp,"20022",Zone.Upgrades);Check(pp.Cards[plasma].Counters.GetValueOrDefault("charge")==3,"Plasma Pistol: 3 charge counters");var ppv=pp.Villain.Health;
            pp=Apply(pp,new(CommandKind.UseAbility,pp.Player.Id,SourceId:plasma));pp=Settle(pp,take:pp.Villain.CardId);Check(ppv-pp.Villain.Health==1,"1 damage");
            var f=Start();var weapon=Card(f,"20022",Zone.Upgrades);var fv=f.Villain.Health;f=Play(f,"20026");f=Settle(f,take:f.Villain.CardId);Check(fv-f.Villain.Health==5&&!f.Cards[weapon].Ready,"Fusillade: the weapon exhausted, 5 damage");
            var w=Start();w=Settle(Play(w,"20027",resources:0));var ally=Card(w,"20011",Zone.Hand);Check(e.Cost(w,ally)==2,"\"Welcome Aboard\": Jack Flag costs 4 - 2");
            var w2=Card(w,"20027",Zone.Hand);Check(!e.CanPlay(w,w2,out _),"Max 1 per round");
            var sh=Start();var shake=Card(sh,"20028",Zone.Hand);Pay(sh,1,"01090");sh=Settle(PlayInWindow(VillainAttacks(sh),shake,"01090"));Check(sh.Player.Status.Tough==1,"Shake it Off: Venom (a Guardian) took damage, now tough");
            var cq=Start(false);var crew=Card(cq,"20029",Zone.Supports);cq.Player.Health=10;cq=Settle(Apply(cq,new(CommandKind.UseAbility,cq.Player.Id,SourceId:crew)));Check(cq.Player.Health==11,"Crew Quarters: 1 healed");
        });
        Test("obligation and nemesis: Struggle for Control, Klyntar Frenzy, Enraged Symbiote, Shadow of the Past",()=>
        {
            var o=Start(false);var ob=k.Put(o,"20023",Zone.EncounterDeck);var hp=o.Player.Health;o=e.RevealEncounter(Fresh(o),ob);while(o.Acknowledgment is not null&&o.Decision is null)o=k.Ack(Fresh(o));
            o=Settle(k.Choose(Fresh(o),"remove"));Check(o.Player.Health==hp-2&&!o.Cards[o.Player.IdentityId].Ready&&o.Cards[ob].Zone==Zone.EncounterDiscard,"Exhaust Flash Thompson, 2 damage, discarded");
            var c=Start();var ob2=k.Put(c,"20023",Zone.EncounterDeck);c=e.RevealEncounter(Fresh(c),ob2);while(c.Acknowledgment is not null&&c.Decision is null)c=k.Ack(Fresh(c));
            c=k.Choose(Fresh(c),"stay");c=Settle(k.Choose(Fresh(c),"discard"));Check(c.Zones[Zone.Minions].Count(x=>c.Cards[x].DefinitionId=="20025")==1,"An Enraged Symbiote enters play");
            var f=Start();var frenzy=k.Put(f,"20024",Zone.SideSchemes);f.Cards[frenzy].Counters["threat"]=3;Check(e.SchemeTargets(f,f.Player.IdentityId).Contains(frenzy),"Threat removable without a Symbiote");
            Minion(f,"20025");Check(!e.SchemeTargets(f,f.Player.IdentityId).Contains(frenzy),"Not while a Symbiote enemy is in play");
            var b=Start();foreach(var x in b.Zones[Zone.SetAside].Where(x=>b.Cards[x].DefinitionId=="20025").Skip(1).ToList())Move(b,x,Zone.Removed);
            var boost=b.Zones[Zone.SetAside].First(x=>b.Cards[x].DefinitionId=="20025");Move(b,boost,Zone.EncounterDeck);b.Zones[Zone.EncounterDeck].Remove(boost);b.Zones[Zone.EncounterDeck].Insert(0,boost);
            b=Settle(Run(b,new Effect(EffectKind.Activate,b.Villain.CardId,Detail:"attack")));Check(b.Zones[Zone.Minions].Contains(boost),"Enraged Symbiote's boost puts it into play");
            var sp=Start();var shadow=k.Put(sp,"01190",Zone.EncounterDeck);sp=Settle(e.RevealEncounter(Fresh(sp),shadow));
            Check(sp.Zones[Zone.Minions].Count(x=>sp.Cards[x].DefinitionId=="20025")==4&&sp.Zones[Zone.SideSchemes].Any(x=>sp.Cards[x].DefinitionId=="20024"),"Shadow of the Past: all 4 Enraged Symbiotes and Klyntar Frenzy");
        });
        Test("Venom plays to a result; his pack's aspect and basic cards with Venom and Drax (stress decks, fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Venom(),Venom("klaw","venom-justice"),new GameSetup("venom","venom-justice","drang","expert",["band_of_badoon"],Seats:[new("drax","drax-protection"),new("star-lord","star-lord-leadership")])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c9.4-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            foreach(var hero in new[]{"venom","drax"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="vnm"&&(d.Aspect==aspect||d.Aspect=="basic")&&d.Type is not ("hero" or "alter_ego")).OrderBy(d=>d.Id).ToList();
                foreach(var d in pack)cards[d.Id]=d.Unique?1:d.DeckLimit;
                foreach(var d in e.Catalog.Definitions.Values.Where(d=>d.Aspect==aspect||d.Aspect=="basic").OrderBy(d=>d.Id))
                {
                    if(cards.Values.Sum()>=50)break;
                    if(cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))continue;
                    cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,50-cards.Values.Sum());
                    if(DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors.Any(error=>!error.StartsWith("A deck has ")))cards.Remove(d.Id);
                }
                Check(DeckRules.Validate(e.Catalog,hero,aspect,cards) is {IsValid:true,Count:50},hero+" "+aspect+" stress deck: "+string.Join("; ",DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors));
                Check(pack.All(d=>cards.ContainsKey(d.Id)),"All pack cards for this aspect included");
                var setup=k.Setup(hero,"ultron") with {Deck="2000000201",DeckList=new("Venom pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c9.4-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
            Check(new[]{"20008","20010","20026"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Venom's cards were seen");
        });
    }
}
