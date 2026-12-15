using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C9.3: Drax and his pack's aspect and basic cards. Rules: the printed cards; FFG rulings on Payback ("after the villain
// attacks you" includes your allies: December 2025), Too Stubborn to Die (only when the damage is his: ruling 113), Martyr
// (she must take the consequential damage: ruling 273), Hard Knocks (sentence by sentence: July 2025), Leading Blow (its
// check follows the attack's damage).
static class DraxChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C9.3 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Drax(string scenario="rhino",string deck="drax-protection")=>new("drax",deck,scenario,"standard",[scenario=="rhino"?"bomb_scare":"masters_of_evil"]);
        GameState Start(bool hero=true){var s=k.Start(Drax(),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;foreach(var d in s.Zones[Zone.DealtEncounter].ToList())Move(s,d,Zone.EncounterDeck);return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null,string defender="none")=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null,defender:defender);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string Card(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        void Pay(GameState s,int n){foreach(var r in new[]{"01089","01090","01088","01088","01090"}.Take(n))Card(s,r,Zone.Hand);}
        string last="";
        GameState Play(GameState s,string code,string? target=null,int resources=3){var id=last=Card(s,code,Zone.Hand);Pay(s,resources);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Payment is not null)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id&&e.Definition(s,c).Type=="resource").Take(s.Payment.Cost).ToList()));return s;}
        string Ally(GameState s,string code){var a=Card(s,code,Zone.Allies);s.Cards[a].Ready=true;return a;}
        string Minion(GameState s,string code="01103"){var m=k.Put(s,code,Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;return m;}
        // The villain attacks (no boost icons on the top card).
        GameState VillainAttacks(GameState s){k.Top(s,Zone.EncounterDeck,"01104");return Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));}
        // Step (passing, defending with `defender`) until the condition holds or the game waits for an action.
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
        // Step until a window offers the card, then play it from hand paying with resource cards.
        GameState PlayInWindow(GameState s,string card,string defender="none")
        {
            s=Until(s,x=>x.Window is not null&&e.InterruptOptions(x).Contains(card),defender);
            Check(s.Window is not null&&e.InterruptOptions(s).Contains(card),e.Definition(s,card).Name+" offered");
            return Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:card,CardIds:s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Type=="resource").Take(e.Cost(s,card)).ToList(),DecisionId:s.Window!.Id));
        }
        GameState Respond(GameState s,string source)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:source,DecisionId:s.Window!.Id));
        int Vengeance(GameState s)=>s.Cards[s.Player.IdentityId].Counters.GetValueOrDefault("vengeance");

        Test("setup: the printed Drax Protection starter (40 cards), 14 hit points",()=>
        {
            var c=e.Catalog;Check(c.Decks["drax-protection"].Cards.Values.Sum()==40&&DeckRules.Validate(c,"drax","protection",c.Decks["drax-protection"].Cards).IsValid,"The precon is legal");
            Check(c.Decks.Values.Count(d=>d.Identity=="drax")==1,"Only the official precon is offered (C10.6b)");
            var s=k.Start(Drax(),7);Check(s.Player.MaxHealth==14,"14 hit points");
        });
        Test("vengeance counters: after the villain attacks Drax (not his ally), +1 ATK each up to 3, then a card; removed as he changes to alter-ego, healing 2 each",()=>
        {
            var s=Start();var atk=e.Value(s,s.Player.IdentityId,Stat.Attack);s=Settle(VillainAttacks(s),take:"vengeance");
            Check(Vengeance(s)==1&&e.Value(s,s.Player.IdentityId,Stat.Attack)==atk+1,"1 vengeance counter: +1 ATK");
            s.Cards[s.Player.IdentityId].Counters["vengeance"]=3;var hand=s.Zones[Zone.Hand].Count;s=Settle(VillainAttacks(s),take:"vengeance");
            Check(Vengeance(s)==3&&s.Zones[Zone.Hand].Count==hand+1,"At 3: draw 1 card instead");
            var a=Start();var ally=Ally(a,"01083");a=Settle(VillainAttacks(a),defender:ally);Check(Vengeance(a)==0&&!a.Events.Any(x=>x.Message.Contains("vengeance")),"Not when his ally defends");
            var f=Start();f.TurnUses.Remove("change-form");f.Cards[f.Player.IdentityId].Counters["vengeance"]=2;f.Player.Health=6;f=Settle(Apply(f,new(CommandKind.ChangeForm,f.Player.Id)));
            Check(Vengeance(f)==0&&f.Player.Health==10,"Alter-ego: counters removed, 4 healed");
        });
        Test("events: Knife Leap (cheaper, +5 ATK, overkill and piercing), Parry, Payback, Intimidation, \"Fight Me, Coward!\"",()=>
        {
            var s=Start();s.Cards[s.Player.IdentityId].Counters["vengeance"]=2;var leap=Card(s,"19005",Zone.Hand);Check(e.Cost(s,leap)==1,"Knife Leap costs 3 - 2");
            Pay(s,1);s.Villain.Status.Tough=1;var vh=s.Villain.Health;var atk=e.Value(s,s.Player.IdentityId,Stat.Attack);
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));s=Settle(PlayInWindow(s,leap));
            Check(s.Villain.Status.Tough==0&&vh-s.Villain.Health==atk+5,"Knife Leap: piercing removes tough; +5 ATK");
            var o=Start();var m=Minion(o);var leap2=Card(o,"19005",Zone.Hand);Pay(o,3);var ov=o.Villain.Health;var oatk=e.Value(o,o.Player.IdentityId,Stat.Attack);
            o=Apply(o,new(CommandKind.Attack,o.Player.Id,TargetId:m));o=Settle(PlayInWindow(o,leap2));
            Check(!o.Zones[Zone.Minions].Contains(m)&&ov-o.Villain.Health==oatk+5-3,"Overkill: the excess goes to the villain");
            var p=Start();var parry=Card(p,"19006",Zone.Hand);var hp=p.Player.Health;p=VillainAttacks(p);p=Settle(PlayInWindow(p,parry));
            Check(hp-p.Player.Health==Math.Max(0,e.VillainAttack(p)-2*e.Value(p,p.Player.IdentityId,Stat.Attack)),"Parry: double ATK prevented");
            var b=Start();var pay=Card(b,"19007",Zone.Hand);var bv=b.Villain.Health;b=VillainAttacks(b);b=Settle(PlayInWindow(b,pay));
            Check(bv-b.Villain.Health==e.Value(b,b.Player.IdentityId,Stat.Attack),"Payback: ATK damage to the villain");
            var ba=Start();var pay2=Card(ba,"19007",Zone.Hand);var al=Ally(ba,"01083");var bav=ba.Villain.Health;ba=Settle(PlayInWindow(VillainAttacks(ba),pay2,defender:al));
            Check(bav-ba.Villain.Health==e.Value(ba,ba.Player.IdentityId,Stat.Attack),"Payback after an attack on his ally too");
            var i=Start();i.MainScheme.Threat=6;i.Cards[i.Player.IdentityId].Counters["vengeance"]=2;i=Settle(Play(i,"19004"),take:i.MainScheme.CardId);Check(i.MainScheme.Threat==6-e.Value(i,i.Player.IdentityId,Stat.Attack),"Intimidation: X = ATK");
            var f=Start();f.Cards[f.Player.IdentityId].Ready=false;var fh=f.Zones[Zone.Hand].Count;var fhp=f.Player.Health;k.Top(f,Zone.EncounterDeck,"01104");f=Settle(Play(f,"19003",resources:0));
            Check(f.Cards[f.Player.IdentityId].Ready&&f.Zones[Zone.Hand].Count>=fh+1&&f.Player.Health==fhp-e.VillainAttack(f),"\"Fight Me, Coward!\": ready, draw, the villain attacks");
        });
        Test("upgrades: Drax's Knife, Drax's Other Knife, DWI Theet Mastery, Too Stubborn to Die",()=>
        {
            var s=Start();var atk=e.Value(s,s.Player.IdentityId,Stat.Attack);Card(s,"19008",Zone.Upgrades);Card(s,"19009",Zone.Upgrades);
            Check(e.Value(s,s.Player.IdentityId,Stat.Attack)==atk+1&&e.KeywordValue(s,s.Player.IdentityId,Keyword.Retaliate)==1,"+1 ATK, retaliate 1");
            var d=Start();var dwi=Card(d,"19010",Zone.Upgrades);var hand=d.Zones[Zone.Hand].Count;d=Apply(d,new(CommandKind.Attack,d.Player.Id,TargetId:d.Villain.CardId));
            Check(d.Window is {Kind:WindowKind.HeroAttackResolved}&&e.InterruptOptions(d).Contains(dwi),"DWI Theet Mastery after a basic attack");d=Settle(Respond(d,dwi));Check(d.Zones[Zone.Hand].Count==hand+1,"Drew 1");
            var t=Start();var stubborn=Card(t,"19011",Zone.Upgrades);t.Player.Health=1;t=Until(VillainAttacks(t),x=>x.Window is {Kind:WindowKind.CharacterDefeat});
            Check(t.Window is {Kind:WindowKind.CharacterDefeat}&&e.InterruptOptions(t).Contains(stubborn),"Too Stubborn to Die offered as he would be defeated");
            t=Settle(Respond(t,stubborn));Check(t.Player.Health==4&&t.Player.Form==Form.AlterEgo&&t.Cards[stubborn].Zone==Zone.Removed&&t.Phase!=Phase.GameOver,"4 hit points, alter-ego, removed from the game");
        });
        Test("allies: Mantis, Martyr, Moondragon, Gamora; Regroup",()=>
        {
            var s=Start();var mantis=Ally(s,"19002");s.Player.Health=8;s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:mantis));s=Settle(s);
            Check(s.Player.Health==11&&s.Cards[mantis].Damage==1&&!s.Cards[mantis].Ready,"Mantis: 1 damage to her, 3 healed");
            var m=Start();var martyr=Ally(m,"19012");var mn=Minion(m);m.Cards[mn].Damage=1;m=Apply(m,new(CommandKind.AllyAttack,m.Player.Id,SourceId:martyr,TargetId:mn));m=Settle(m,take:"tough");
            Check(!m.Zones[Zone.Minions].Contains(mn)&&m.Cards[martyr].Damage==1&&m.Cards[martyr].Status.Tough==1,"Martyr defeats Shocker, takes 1, gains tough");
            var mt=Start();var martyr2=Ally(mt,"19012");mt.Cards[martyr2].Status.Tough=1;var mn2=Minion(mt);mt.Cards[mn2].Damage=1;mt=Apply(mt,new(CommandKind.AllyAttack,mt.Player.Id,SourceId:martyr2,TargetId:mn2));mt=Settle(mt,take:"tough");
            Check(mt.Cards[martyr2].Damage==0&&mt.Cards[martyr2].Status.Tough==0,"Already tough: the consequential damage is prevented, no new tough");
            var o=Start();var moon=Ally(o,"19013");var om=Minion(o);var ov=o.Villain.Health;o=Apply(o,new(CommandKind.UseAbility,o.Player.Id,SourceId:moon));o=k.Choose(Fresh(o),om);o=Settle(k.Choose(Fresh(o),o.Villain.CardId));
            Check(o.Cards[moon].Zone==Zone.PlayerDiscard&&ov-o.Villain.Health==e.Value(o,om,Stat.Attack),"Moondragon: Shocker attacks Rhino");
            var g=Start();var gam=Ally(g,"19020");g.MainScheme.Threat=5;foreach(var x in g.Zones[Zone.PlayerDeck].ToList())Move(g,x,Zone.Removed);
            Card(g,"01088",Zone.PlayerDeck);var ev=Card(g,"19003",Zone.PlayerDeck);Card(g,"01088",Zone.PlayerDeck);
            g=Apply(g,new(CommandKind.AllyThwart,g.Player.Id,SourceId:gam,TargetId:g.MainScheme.CardId));g=Settle(g,take:"dig");
            Check(g.Zones[Zone.Hand].Contains(ev)&&g.Zones[Zone.PlayerDiscard].Count(x=>g.Cards[x].DefinitionId=="01088")==1,"Gamora (ally): discard until an event, take it");
            var q=Start(false);var gq=Card(q,"19020",Zone.Hand);Pay(q,3);Check(!e.CanPlay(q,gq,out _),"Gamora (ally) needs a Guardian identity");
            var r=Start();var regroup=Card(r,"19032",Zone.Supports);var weak=Ally(r,"01083");r.Cards[weak].Damage=e.HitPoints(r,weak)-1;r=Until(VillainAttacks(r),x=>x.Window is {Kind:WindowKind.CharacterDefeat},defender:weak);
            Check(r.Window is {Kind:WindowKind.CharacterDefeat}&&e.InterruptOptions(r).Contains(regroup),"Regroup offered as the ally is defeated by the attack");
            r=Settle(Respond(r,regroup));Check(r.Zones[Zone.Hand].Contains(weak),"Regroup: the ally returns to hand");
        });
        Test("protection and other events: Deflection, Hard Knocks, Leading Blow, Subdue, \"Bring It!\", \"Think Fast!\"",()=>
        {
            var s=Start();var defl=Card(s,"19015",Zone.Hand);Pay(s,2);var deck=s.Zones[Zone.PlayerDeck].Count;var hp=s.Player.Health;s.Villain.Status.Stunned=0;
            s=VillainAttacks(s);s=Settle(PlayInWindow(s,defl));var prevented=Math.Min(5,e.VillainAttack(s));
            Check(s.Player.Health==hp-(e.VillainAttack(s)-prevented)&&s.Zones[Zone.PlayerDeck].Count<=deck-prevented,"Deflection: up to 5 prevented, that many cards discarded");
            var h=Start();var hm=Minion(h);h=Settle(Play(h,"19016",hm));Check(!h.Zones[Zone.Minions].Contains(hm)&&h.Player.Status.Tough==1,"Hard Knocks defeats Shocker: tough");
            var h2=Start();h2=Settle(Play(h2,"19016",h2.Villain.CardId));Check(h2.Player.Status.Tough==0,"Hard Knocks on Rhino (not defeated): no tough");
            var h3=Start();var hm3=Minion(h3);h3=Play(h3,"19016");h3=Settle(k.Choose(Fresh(h3),hm3));Check(h3.Player.Status.Tough==1,"Hard Knocks played without a target asks for one");
            var l=Start();var lead=Card(l,"19017",Zone.Hand);k.Top(l,Zone.EncounterDeck,"01104");var lv=l.Villain.Health;l=Apply(l,new(CommandKind.Attack,l.Player.Id,TargetId:l.Villain.CardId));l=Settle(PlayInWindow(l,lead));
            Check(lv-l.Villain.Health==e.Value(l,l.Player.IdentityId,Stat.Attack)&&l.Cards[l.Player.IdentityId].Ready,"Leading Blow: no boost icons, damage dealt, hero readied");
            var l2=Start();var lead2=Card(l2,"19017",Zone.Hand);k.Top(l2,Zone.EncounterDeck,"01103");var lv2=l2.Villain.Health;l2=Apply(l2,new(CommandKind.Attack,l2.Player.Id,TargetId:l2.Villain.CardId));l2=Settle(PlayInWindow(l2,lead2));
            Check(l2.Villain.Health==lv2&&!l2.Cards[l2.Player.IdentityId].Ready,"Leading Blow: 2 boost icons reduce ATK 1 to 0, no damage, not readied");
            var u=Start();var sub=Card(u,"19018",Zone.Hand);Pay(u,1);var uhp=u.Player.Health;u=VillainAttacks(u);u=Settle(PlayInWindow(u,sub));Check(u.Player.Health==uhp-Math.Max(0,e.VillainAttack(u)-3),"Subdue: -3 ATK");
            var b=Start();Minion(b);Minion(b,"01101");var bh=b.Zones[Zone.Hand].Count;b=Settle(Play(b,"19030",resources:0));Check(b.Zones[Zone.Hand].Count==bh+2,"\"Bring It!\": 2 minions, 2 cards");
            var b2=Card(b,"19030",Zone.Hand);Check(!e.CanPlay(b,b2,out _),"Max 1 per phase");
            var t=Start();var thp=t.Player.Health;t=Settle(Play(t,"19031"));Check(t.Player.Health==thp-1&&t.Villain.Status.Confused>0,"\"Think Fast!\": 1 damage, the villain confused");
        });
        Test("obligation and nemesis: Memories of Another Life, Cull the Weak, Challenge Accepted, \"I Will Destroy You!\"",()=>
        {
            var o=Start();var ob=k.Put(o,"19025",Zone.EncounterDeck);o=e.RevealEncounter(Fresh(o),ob);while(o.Acknowledgment is not null&&o.Decision is null)o=k.Ack(Fresh(o));
            o=k.Choose(Fresh(o),"stay");o=Settle(k.Choose(Fresh(o),"discard"));Check(o.Player.Status.Stunned>0,"Memories of Another Life: stunned");
            var c=Start();var atk=e.Value(c,c.Villain.CardId,Stat.Attack);var m=Minion(c);var matk=e.Value(c,m,Stat.Attack);k.Put(c,"19026",Zone.SideSchemes);
            Check(e.Value(c,c.Villain.CardId,Stat.Attack)==atk+2&&e.Value(c,m,Stat.Attack)==matk+2,"Cull the Weak: each enemy +2 ATK");
            var a=Start();var ca=k.Put(a,"19028",Zone.EncounterDeck);a=Settle(e.RevealEncounter(Fresh(a),ca));Check(a.Cards[ca].AttachedTo==a.Villain.CardId&&e.Value(a,a.Villain.CardId,Stat.Attack)==e.Definition(a,a.Villain.CardId).Attack+2,"Challenge Accepted: on Rhino, +2 ATK");
            a=Settle(Play(a,"19016",a.Villain.CardId));Check(a.Cards[ca].Zone==Zone.EncounterDiscard,"Discarded after Drax deals 4 with one attack");
            var w=Start(false);var wy=k.Put(w,"19029",Zone.EncounterDeck);w=Settle(e.RevealEncounter(Fresh(w),wy));Check(w.Events.Any(x=>x.Message=="\"I Will Destroy You!\" gains surge."),"Alter-ego: surge");
            var y=Start();var yotat=Minion(y,"19027");var yhp=y.Player.Health;var yatk=e.Value(y,yotat,Stat.Attack);var yw=k.Put(y,"19029",Zone.EncounterDeck);k.Top(y,Zone.EncounterDeck,"01104");y=Settle(e.RevealEncounter(Fresh(y),yw));
            Check(yhp-y.Player.Health==yatk+1,"Hero: Yotat attacks with +1 ATK");
            var v=Start();var vhp=v.Player.Health;var vw=k.Put(v,"19029",Zone.EncounterDeck);k.Top(v,Zone.EncounterDeck,"01104");v=Settle(e.RevealEncounter(Fresh(v),vw));
            Check(vhp-v.Player.Health==e.VillainAttack(v),"No Yotat: the villain attacks");
        });
        Test("Drax plays to a result; his pack's aspect and basic cards with Drax and Gamora (stress decks, fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Drax(),Drax("klaw","drax-protection"),new GameSetup("drax","drax-protection","drang","expert",["band_of_badoon"],Seats:[new("gamora","gamora-aggression")])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c9.3-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            foreach(var hero in new[]{"drax","gamora"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="drax"&&(d.Aspect==aspect||d.Aspect=="basic")&&d.Type is not ("hero" or "alter_ego")
                    &&!(hero=="gamora"&&d.Id=="19020")).OrderBy(d=>d.Id).ToList();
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
                var setup=k.Setup(hero,"ultron") with {Deck="2000000191",DeckList=new("Drax pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c9.3-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
            Check(new[]{"19002","19008","19016"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Drax's cards were seen");
        });
    }
}
