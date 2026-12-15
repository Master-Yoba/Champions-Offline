using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C6.7: Spider-Woman — two-aspect decks (Double Agent; FFG ruling 153: her aspect-coloured signature cards count
// toward their aspect), Superhuman Agility (FFG ruling 100), her signature cards, Uncertain Loyalties and The Viper.
static class SpiderWomanChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C6.7 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Start(bool hero=true,string scenario="rhino"){var s=k.Start(k.Setup("spider-woman",scenario),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Settle(GameState s)=>k.Settle(Fresh(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        string Put(GameState s,string code,Zone zone){var id=k.Put(s,code,zone);s.Cards[id].Ready=true;return id;}
        GameState Play(GameState s,string card,string? target=null,params string[] pay)
        {s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));return s.Payment is null?s:Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:pay.ToList()));}
        string Energy(GameState s)=>Put(s,"01088",Zone.Hand);
        var precon=e.Catalog.Decks["spider-woman-aggression-justice"];

        Test("Double Agent: two aspects with equal counts, signature cards counting by their aspect (FFG ruling 153)",()=>
        {
            var check=DeckRules.Validate(e.Catalog,"spider-woman","aggression",precon.Cards);
            Check(check is {IsValid:true,Count:40,Aspect:"aggression",Aspect2:"justice"},"The printed starter: aggression 13, justice 13: "+string.Join("; ",check.Errors));
            Check(DeckRules.Validate(e.Catalog,"spider-woman","justice",precon.Cards) is {Aspect:"justice",Aspect2:"aggression"},"The chosen aspect comes first");
            Check(DeckRules.Validate(e.Catalog,"spider-woman",null,precon.Cards) is {IsValid:true,Aspect:"aggression",Aspect2:"justice"},"Inferred");
            var uneven=new Dictionary<string,int>(precon.Cards);uneven.Remove("04040");uneven["01087"]=1;
            Check(DeckRules.Validate(e.Catalog,"spider-woman","aggression",uneven).Errors.Any(x=>x.Contains("equal number")),"12 aggression against 13 justice is refused");
            var third=new Dictionary<string,int>(precon.Cards);third.Remove("04040");third["01074"]=1;
            Check(!DeckRules.Validate(e.Catalog,"spider-woman","aggression",third).IsValid,"A third aspect's own card is refused");
            // Leadership and protection: Pheromones (2) counts as leadership, Contaminant Immunity (2) as protection.
            var sig=DeckRules.Signature(e.Catalog,"spider-woman");
            var lp=new Dictionary<string,int>(sig);foreach(var (c,n) in new[]{("01070",2),("01072",2),("01074",3),("01068",1),("01067",1)})lp[c]=n;
            foreach(var (c,n) in new[]{("01079",2),("01081",3),("01082",3),("01080",1)})lp[c]=n;
            var lpCheck=DeckRules.Validate(e.Catalog,"spider-woman","leadership",lp);
            var lead=lp.Where(x=>e.Catalog.Definitions[x.Key].Aspect=="leadership").Sum(x=>x.Value);var prot=lp.Where(x=>e.Catalog.Definitions[x.Key].Aspect=="protection").Sum(x=>x.Value);
            Check(lead!=prot||lpCheck.Aspect2=="protection","Counted by aspect including her signature");
            Check(sig.ContainsKey("04035")&&sig.ContainsKey("04036")&&sig.Count==8,"Her signature includes her aspect events");
            var hawkeye=new Dictionary<string,int>(e.Catalog.Decks["hawkeye-leadership"].Cards){["04036"]=1};
            Check(DeckRules.Validate(e.Catalog,"hawkeye","leadership",hawkeye).Errors.Any(x=>x.Contains("Pheromones")),"Other heroes cannot include her Pheromones");
        });
        Test("Superhuman Agility: +1 THW/ATK/DEF until the end of the round when she plays an aspect card, once per aspect per round",()=>
        {
            var s=Start();var id=s.Player.IdentityId;int V(GameState x,Stat st)=>e.Value(x,x.Player.IdentityId,st);var atk=V(s,Stat.Attack);var thw=V(s,Stat.Thwart);var def=V(s,Stat.Defense);
            var blast=Put(s,"04035",Zone.Hand);Energy(s);Energy(s);s=Settle(Play(s,blast,s.Villain.CardId,s.Zones[Zone.Hand].Where(c=>c!=blast).ToArray()));
            Check(V(s,Stat.Attack)==atk+1&&V(s,Stat.Thwart)==thw+1&&V(s,Stat.Defense)==def+1,"Venom Blast (her aggression card) triggers it");
            var strike=Put(s,"04044",Zone.Hand);Energy(s);Energy(s);s=Settle(Play(s,strike,s.Villain.CardId,s.Zones[Zone.Hand].Where(c=>c!=strike).ToArray()));
            Check(V(s,Stat.Attack)==atk+1,"Not twice for aggression in a round");
            var clear=Put(s,"04049",Zone.Hand);s.MainScheme.Threat=5;Energy(s);s=Settle(Play(s,clear,s.MainScheme.CardId,s.Zones[Zone.Hand].Where(c=>c!=clear).ToArray()));
            Check(V(s,Stat.Attack)==atk+2,"Once more for justice");
            var b=Start();var batk=V(b,Stat.Attack);var wm=Put(b,"04020",Zone.Hand);for(var i=0;i<4;i++)Energy(b);b=Settle(Play(b,wm,null,b.Zones[Zone.Hand].Where(c=>c!=wm).ToArray()));Check(V(b,Stat.Attack)==batk,"A basic card does not");
            var r=Start();var ratk=V(r,Stat.Attack);var rb=Put(r,"04035",Zone.Hand);Energy(r);Energy(r);r=Settle(Play(r,rb,r.Villain.CardId,r.Zones[Zone.Hand].Where(c=>c!=rb).ToArray()));
            r=k.Settle(k.EndTurn(Fresh(r)));Check(V(r,Stat.Attack)==ratk,"Ends with the round");
        });
        Test("Jessica Drew looks at the top card of a deck once per round; Jessica Drew's Apartment searches the top 5 for an aspect card",()=>
        {
            var s=Start(false);var top=s.Zones[Zone.PlayerDeck][0];s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
            Check(s.Decision!.Options.Select(o=>o.Value).SequenceEqual(new[]{"player","encounter"}),"Either deck");s=Settle(k.Choose(Fresh(s),"player"));
            Check(s.Zones[Zone.PlayerDeck][0]==top&&!e.CanUseAbility(s,s.Player.IdentityId),"Looked; once per round");
            var a=Start(false);var apt=Put(a,"04034",Zone.Supports);var aspectCard=k.Top(a,Zone.PlayerDeck,"04043");for(var i=0;i<2;i++)k.Top(a,Zone.PlayerDeck,"01088");
            a=Apply(a,new(CommandKind.UseAbility,a.Player.Id,apt));a=Settle(k.Choose(Fresh(a),aspectCard));Check(a.Zones[Zone.Hand].Contains(aspectCard)&&!a.Cards[apt].Ready,"Found and exhausted");
            var h=Start();var apt2=Put(h,"04034",Zone.Supports);Check(!e.CanUseAbility(h,apt2),"Alter-ego only");
        });
        Test("Captain Marvel draws after her basic attack or thwart; Finesse pays aspect cards in hero form",()=>
        {
            var s=Start();var cm=Put(s,"04032",Zone.Allies);var hand=s.Zones[Zone.Hand].Count;s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,cm,s.Villain.CardId));
            s=k.Settle(Fresh(s),choose:st=>st.Decision!.Options.Any(o=>o.Value=="draw")?"draw":null);Check(s.Zones[Zone.Hand].Count==hand+1,"Attack: draw 1");
            var t=Start();var cm2=Put(t,"04032",Zone.Allies);t.MainScheme.Threat=5;var th=t.Zones[Zone.Hand].Count;t=Apply(t,new(CommandKind.AllyThwart,t.Player.Id,cm2,t.MainScheme.CardId));
            t=k.Settle(Fresh(t),choose:st=>st.Decision!.Options.Any(o=>o.Value=="draw")?"draw":null);Check(t.Zones[Zone.Hand].Count==th+1,"Thwart: draw 1");
            var f=Start();var fin=Put(f,"04033",Zone.Upgrades);var venom=Put(f,"04035",Zone.Hand);var wm=Put(f,"04020",Zone.Hand);
            Check(e.ResourceAbilities(f,venom).Any(a=>a.Id==fin)&&!e.ResourceAbilities(f,wm).Any(a=>a.Id==fin),"Only for an aspect card");
        });
        Test("Venom Blast, Pheromones, Contaminant Immunity, Inconspicuous and Self-Propelled Glide",()=>
        {
            var s=Start();var vh=s.Villain.Health;var blast=Put(s,"04035",Zone.Hand);Energy(s);Energy(s);s=Settle(Play(s,blast,s.Villain.CardId,s.Zones[Zone.Hand].Where(c=>c!=blast).ToArray()));Check(s.Villain.Health==vh-5,"5 damage");
            var p=Start();var ph=Put(p,"04036",Zone.Hand);Energy(p);Energy(p);p=Settle(Play(p,ph,p.Villain.CardId,p.Zones[Zone.Hand].Where(c=>c!=ph).ToArray()));Check(p.Villain.Status.Stunned==1&&p.Villain.Status.Confused==1,"Stunned and confused");
            var c=Start();c.Player.Health=90;var ci=Put(c,"04037",Zone.Hand);Energy(c);Energy(c);c=Settle(Play(c,ci,null,c.Zones[Zone.Hand].Where(x=>x!=ci).ToArray()));Check(c.Player.Health==93&&c.Player.Status.Tough==1,"Heal 3, tough");
            var i=Start();i.MainScheme.Threat=2;var side=k.Put(i,"01107",Zone.SideSchemes);i.Cards[side].Counters["threat"]=4;var inc=Put(i,"04038",Zone.Hand);Energy(i);
            i=Play(i,inc,null,i.Zones[Zone.Hand].Where(x=>x!=inc).ToArray());var picks=new[]{i.MainScheme.CardId,side,side};var n=0;
            i=k.Settle(Fresh(i),choose:st=>st.Decision!.Options.Any(o=>o.Value==picks[Math.Min(n,2)])?picks[Math.Min(n++,2)]:null);
            Check(i.MainScheme.Threat==1&&i.Cards[side].Counters["threat"]==2,"3 threat split among schemes");
            var g=Start();g.Cards[g.Player.IdentityId].Ready=false;var glide=Put(g,"04039",Zone.Hand);Energy(g);g=Settle(Play(g,glide,null,g.Zones[Zone.Hand].Where(x=>x!=glide).ToArray()));
            Check(g.Cards[g.Player.IdentityId].Ready&&e.HasTrait(g,g.Player.IdentityId,"Aerial"),"Ready and aerial");g=k.Settle(k.EndTurn(Fresh(g)));Check(!e.HasTrait(g,g.Player.IdentityId,"Aerial"),"Aerial until the end of the round");
        });
        Test("Uncertain Loyalties offers no flip; The Viper reduces hand size; The Viper's Ambition adds 1 per hero; the nemesis Hydra Regular incites",()=>
        {
            var s=Start();var ob=k.Put(s,"04053",Zone.EncounterDeck);var threat=s.MainScheme.Threat;s=e.RevealEncounter(Fresh(s),ob);
            for(var i=0;i<10&&s.Decision is null;i++)s=s.Window is {} w?Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id)):s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            Check(s.Decision!.Options.Select(o=>o.Value).SequenceEqual(new[]{"discard"}),"Hero form: only the consequence, no flip");s=Settle(k.Choose(Fresh(s),"discard"));Check(s.MainScheme.Threat==threat+3,"3 threat");
            var a=Start(false);var ob2=k.Put(a,"04053",Zone.EncounterDeck);a=e.RevealEncounter(Fresh(a),ob2);
            for(var i=0;i<10&&a.Decision is null;i++)a=a.Window is {} w?Apply(a,new(CommandKind.Interrupt,a.Player.Id,DecisionId:w.Id)):a.Acknowledgment is not null?k.Ack(Fresh(a)):a;
            a=Settle(k.Choose(Fresh(a),"remove"));Check(a.Cards[ob2].Zone==Zone.Removed&&!a.Cards[a.Player.IdentityId].Ready,"Exhaust Jessica Drew to remove it");
            var v=Start();var hs=e.HandSize(v);k.Put(v,"04054",Zone.Minions);Check(e.HandSize(v)==hs-1,"The Viper: hand size -1");
            var amb=Start();amb=Settle(e.RevealEncounter(Fresh(amb),k.Put(amb,"04055",Zone.EncounterDeck)));Check(amb.Cards[amb.Zones[Zone.SideSchemes].Single()].Counters["threat"]==3,"2 + 1 per hero");
            var hr=Start();var ht=hr.MainScheme.Threat;hr=Settle(e.RevealEncounter(Fresh(hr),k.Put(hr,"04056",Zone.EncounterDeck)));Check(hr.MainScheme.Threat==ht+1,"Incite 1 (reminder text without italics)");
        });
        Test("Spider-Woman plays to a result with her starter and an imported Leadership/Protection deck (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var (scenario,modules) in new[]{("rhino",new List<string>{"bomb_scare"}),("red-skull",new List<string>{"hydra_assault","hydra_patrol"})})
                foreach(var difficulty in new[]{"standard","expert"})foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {var result=fuzzer.Play(new("spider-woman","spider-woman-aggression-justice",scenario,difficulty,modules),seed,coverage,failureDirectory:".local/evidence/c6.7-fuzz-failures");Check(result.Passed,$"{scenario} {difficulty} seed {seed}: {result.Failure}");}
            // Every other aspect pair from the Core kits: the signature plus 11-13 cards of each aspect, equal counts.
            foreach(var (first,second) in new[]{("leadership","protection"),("aggression","leadership"),("justice","protection")})
            {
                var cards=DeckRules.Signature(e.Catalog,"spider-woman");
                int Of(string a)=>cards.Where(x=>e.Catalog.Definitions[x.Key].Aspect==a).Sum(x=>x.Value);
                foreach(var aspect in new[]{first,second})
                    foreach(var d in e.Catalog.Definitions.Values.Where(d=>d.Aspect==aspect&&d.PackCode=="core").OrderBy(d=>d.Id))
                    {if(Of(aspect)>=13)break;cards[d.Id]=Math.Min(d.Unique?1:Math.Min(d.DeckLimit,2),13-Of(aspect));if(!DeckRules.Validate(e.Catalog,"spider-woman",first,cards).Errors.All(x=>x.StartsWith("A deck has ")||x.Contains("equal number")))cards.Remove(d.Id);}
                foreach(var d in e.Catalog.Definitions.Values.Where(d=>d.Aspect=="basic"&&d.PackCode=="core").OrderBy(d=>d.Id)){if(cards.Values.Sum()>=40)break;cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,40-cards.Values.Sum());if(!DeckRules.Validate(e.Catalog,"spider-woman",first,cards).Errors.All(x=>x.StartsWith("A deck has ")))cards.Remove(d.Id);}
                var check=DeckRules.Validate(e.Catalog,"spider-woman",first,cards);
                Check(check.IsValid&&check.Aspect2==second,first+"/"+second+": "+string.Join("; ",check.Errors));
                var setup=k.Setup("spider-woman","ultron") with {Deck="2000000109",DeckList=new(first+"/"+second+" test",first,cards,"test")};
                foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c6.7-import-failures");Check(result.Passed,first+"/"+second+" seed "+seed+": "+result.Failure);}
            }
        });
    }
}
