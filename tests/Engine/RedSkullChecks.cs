using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C6.5: the Red Skull scenario (side-scheme deck with its own discard pile, The Red House, The Sleeper) with its
// recommended Hydra Assault and Hydra Patrol modulars. Rules: The Rise of Red Skull rulebook (Red Skull, side-scheme
// deck), FFG rulings 9 (Bitter Rival), 15 (Twisted Reality), 45 (player side schemes), 207 (Exo-Soldier), and the
// Red House rulings (Hulk's dash THW; Black Cat's consequential damage).
static class RedSkullChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        const string Pile="sidescheme";
        void Test(string name,Action run)=>tests.Add(("C6.5 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameSetup Setup(string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core")=>new(identity,deck,"red-skull",difficulty,["hydra_assault","hydra_patrol"]);
        GameState Start(bool hero=true,string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core")
        {var s=k.Start(Setup(difficulty,identity,deck),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        string Copy(GameState s,string code,Zone to){var id=s.Cards.Values.First(c=>c.DefinitionId==code&&c.Zone is Zone.EncounterDeck or Zone.SetAside or Zone.EncounterDiscard&&c.Pile==null).Id;Move(s,id,to);if(to==Zone.EncounterDeck){s.Zones[to].Remove(id);s.Zones[to].Insert(0,id);}return id;}
        GameState Revealed(GameState s,string code){var id=s.Cards.Values.FirstOrDefault(c=>c.DefinitionId==code&&c.Zone is Zone.EncounterDeck or Zone.SetAside or Zone.EncounterDiscard)?.Id??k.Put(s,code,Zone.EncounterDeck);s.Cards[id].Pile=null;Move(s,id,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id));}
        GameState Activate(GameState s,bool attack,string? boost=null,string defender="none")
        {if(boost is not null)k.Top(s,Zone.EncounterDeck,boost);else k.Top(s,Zone.EncounterDeck,"01104");return Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:attack?"attack":"scheme")),defender);}
        string House(GameState s)=>s.Zones[Zone.SideSchemes].First(c=>e.Definition(s,c).Id=="04139");
        List<string> SideDeck(GameState s,Zone zone)=>GameEngine.EncounterPile(s,zone,Pile).ToList();
        void NoHouse(GameState s){foreach(var c in s.Zones[Zone.SideSchemes].ToArray())Move(s,c,Zone.Removed);}
        string Scheme(GameState s,string code,int threat){var id=s.Cards.Values.First(c=>c.DefinitionId==code&&c.Zone!=Zone.SideSchemes).Id;Move(s,id,Zone.SideSchemes);s.Cards[id].Counters["threat"]=threat;return id;}

        Test("setup: The Red House in play, The Sleeper set aside, every other encounter side scheme in the side-scheme deck; Expert II deals an encounter card",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"})
            {
                var s=e.Create("setup",7,setup:Setup(difficulty));
                Check(s.Zones[Zone.SideSchemes].Select(c=>e.Definition(s,c).Id).SequenceEqual(new[]{"04139"})&&s.Cards[House(s)].Counters["threat"]==3,"The Red House in play with 3 threat");
                Check(s.Zones[Zone.SetAside].Any(c=>e.Definition(s,c).Id=="04130"),"The Sleeper set aside");
                var deck=SideDeck(s,Zone.EncounterDeck);
                Check(deck.All(c=>e.Definition(s,c).Type=="side_scheme")&&deck.Count==6&&deck.Any(c=>e.Definition(s,c).Id=="04154"),"Five Red Skull side schemes and Hydra Patrol's form the side-scheme deck");
                Check(!GameEngine.EncounterPile(s,Zone.EncounterDeck,null).Any(c=>e.Definition(s,c).Type=="side_scheme"),"No side scheme left in the encounter deck");
                Check(s.Cards.Values.Count(c=>e.Definition(s,c.Id).SetCode=="red_skull"&&e.Definition(s,c.Id).Type is not ("villain" or "main_scheme"))==23,"23 Red Skull encounter cards");
                Check(s.Zones[Zone.DealtEncounter].Count==(difficulty=="expert"?1:0),"Expert: Red Skull II deals an encounter card");
                Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
            }
        });
        Test("The Rise of the Red Skull reveals the top side scheme after step one; defeated side schemes go to their own discard pile, which reshuffles without acceleration",()=>
        {
            var s=Start();var top=SideDeck(s,Zone.EncounterDeck)[0];var count=s.Zones[Zone.SideSchemes].Count;
            s=Settle(Run(s,new Effect(EffectKind.VillainPhaseStepOneEnded,s.MainScheme.CardId)));
            Check(s.Zones[Zone.SideSchemes].Contains(top)||e.Definition(s,top).Id=="04140","The top side scheme is in play");
            var d=Start();NoHouse(d);var scheme=SideDeck(d,Zone.EncounterDeck).First(c=>e.Definition(d,c).Id=="04142");Move(d,scheme,Zone.SideSchemes);d.Cards[scheme].Counters["threat"]=1;
            d=Settle(Run(d,new Effect(EffectKind.RemoveThreat,d.Player.IdentityId,scheme,1)));
            Check(d.Cards[scheme].Zone==Zone.EncounterDiscard&&d.Cards[scheme].Pile==Pile,"Defeated into the side-scheme discard pile");
            Check(!GameEngine.EncounterPile(d,Zone.EncounterDiscard,null).Contains(scheme),"Not in the encounter discard pile");
            var r=Start();foreach(var c in SideDeck(r,Zone.EncounterDeck).Skip(1))Move(r,c,Zone.EncounterDiscard);var only=SideDeck(r,Zone.EncounterDeck).Single();Move(r,only,Zone.EncounterDiscard);
            var acceleration=r.Counters.GetValueOrDefault("acceleration");r=Settle(Run(r,new Effect(EffectKind.VillainPhaseStepOneEnded,r.MainScheme.CardId)));
            Check(r.Counters.GetValueOrDefault("acceleration")==acceleration&&r.Zones[Zone.SideSchemes].Count>=2,"Empty deck: its discard pile reshuffles, no acceleration token");
            var w=Start();w.MainScheme.Limit=1;var before=w.Zones[Zone.SideSchemes].Count;w=Settle(Run(w,new Effect(EffectKind.AddThreat,w.Villain.CardId,w.MainScheme.CardId,5)));
            Check(e.Definition(w,w.MainScheme.CardId).Id=="04129b"&&w.Zones[Zone.SideSchemes].Count>before,"New World Hydra 2A reveals a side scheme");
            w.MainScheme.Limit=1;w=Settle(Run(w,new Effect(EffectKind.AddThreat,w.Villain.CardId,w.MainScheme.CardId,20)));Check(w.Result=="Defeat","Completing New World Hydra loses");
        });
        Test("Red Skull gets +1 ATK per side scheme; The Red House prevents his damage until it leaves play",()=>
        {
            var s=Start();var atk=e.Definition(s,s.Villain.CardId).Attack;Check(e.Value(s,s.Villain.CardId,Stat.Attack)==atk+1,"+1 for The Red House");
            Scheme(s,"04142",3);Check(e.Value(s,s.Villain.CardId,Stat.Attack)==atk+2,"+2 with two side schemes");
            var vh=s.Villain.Health;s=Settle(k.Apply(Fresh(s),new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));Check(s.Villain.Health==vh,"No damage while The Red House is in play");
            var n=Start();NoHouse(n);var nh=n.Villain.Health;n=Settle(k.Apply(Fresh(n),new(CommandKind.Attack,n.Player.Id,TargetId:n.Villain.CardId)));Check(n.Villain.Health<nh,"Damage without it");
        });
        Test("The Red House: the hero may thwart with ATK in the basic-thwart window; an ally chooses, with ATK's consequential damage",()=>
        {
            var s=Start();var house=House(s);var threat=s.Cards[house].Counters["threat"];
            s=k.Apply(Fresh(s),new(CommandKind.Thwart,s.Player.Id,TargetId:house));Check(s.Window?.Kind==WindowKind.BasicPower&&e.InterruptOptions(s).Contains(house),"The Red House's interrupt is offered");
            s=Settle(k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,SourceId:house,DecisionId:s.Window!.Id)));
            Check(s.Cards[house].Counters["threat"]==threat-e.Value(s,s.Player.IdentityId,Stat.Attack),"Spider-Man removes his ATK (2)");
            var p=Start();var ph=House(p);var pt=p.Cards[ph].Counters["threat"];p=k.Apply(Fresh(p),new(CommandKind.Thwart,p.Player.Id,TargetId:ph));p=Settle(k.Apply(Fresh(p),new(CommandKind.Interrupt,p.Player.Id,DecisionId:p.Window!.Id)));
            Check(p.Cards[ph].Counters["threat"]==pt-1,"Passing thwarts with THW (1)");
            // Black Cat: THW 1 with consequential damage 1? ATK 1 without (FFG ruling).
            var a=Start();var ah=House(a);a.Cards[ah].Counters["threat"]=5;var cat=k.Put(a,"01002",Zone.Allies);a=k.Apply(Fresh(a),new(CommandKind.AllyThwart,a.Player.Id,cat,ah));
            Check(a.Decision is {} d&&d.Options.Select(o=>o.Value).SequenceEqual(new[]{"thw","atk"}),"The ally chooses");
            a=Settle(k.Choose(Fresh(a),"atk"));Check(a.Cards[ah].Counters["threat"]==5-e.Value(a,cat,Stat.Attack)&&a.Cards[cat].Damage==e.Definition(a,cat).AttackConsequence,"ATK and its consequence");
            var t=Start();var th=House(t);t.Cards[th].Counters["threat"]=5;var cat2=k.Put(t,"01002",Zone.Allies);t=Settle(k.Choose(Fresh(k.Apply(Fresh(t),new(CommandKind.AllyThwart,t.Player.Id,cat2,th))),"thw"));
            Check(t.Cards[th].Counters["threat"]==5-e.Value(t,cat2,Stat.Thwart)&&t.Cards[cat2].Damage==e.Definition(t,cat2).ThwartConsequence,"THW and its consequence");
            var o=Start();var oh=House(o);var other=Scheme(o,"04142",3);var ally=k.Put(o,"01002",Zone.Allies);o=k.Apply(Fresh(o),new(CommandKind.AllyThwart,o.Player.Id,ally,other));Check(o.Decision is null,"No choice against another scheme");
        });
        Test("The Sleeper Awakened puts The Sleeper into play; the scheme stays at 0 threat while it is in play; defeating The Sleeper removes both; Twisted Reality then deals nothing",()=>
        {
            var s=Start();var awakened=SideDeck(s,Zone.EncounterDeck).First(c=>e.Definition(s,c).Id=="04140");
            s.Zones[Zone.EncounterDeck].Remove(awakened);s.Zones[Zone.EncounterDeck].Insert(0,awakened);
            s=Settle(Run(s,new Effect(EffectKind.VillainPhaseStepOneEnded,s.MainScheme.CardId)));
            var sleeper=s.Zones[Zone.Minions].Single(m=>e.Definition(s,m).Id=="04130");
            Check(s.Zones[Zone.SideSchemes].Contains(awakened)&&e.HasKeyword(s,sleeper,Keyword.Guard)&&s.Cards[sleeper].Status.Tough==1&&e.KeywordValue(s,sleeper,Keyword.Retaliate)==1,"The Sleeper in play: guard, tough, retaliate 1");
            var twisted=k.Put(s,"04135",Zone.Attachments);s.Cards[twisted].AttachedTo=awakened;
            Check(s.Cards[awakened].Counters.GetValueOrDefault("threat")==0&&e.Catalog.Definitions["04140"].BaseThreat==0,"In play at 0 threat");
            var dealt=s.Zones[Zone.DealtEncounter].Count;s.Cards[sleeper].Status.Tough=0;
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,sleeper,99,Detail:"damage")));
            Check(s.Cards[sleeper].Zone==Zone.Removed&&s.Cards[awakened].Zone==Zone.Removed,"Both removed from the game");
            Check(s.Zones[Zone.DealtEncounter].Count==dealt&&s.Cards[twisted].Zone==Zone.EncounterDiscard,"Twisted Reality discarded without dealing (FFG ruling)");
        });
        Test("Hydra Exo-Soldier: toughness; boost gives the villain tough and another boost card",()=>
        {
            var s=Start();NoHouse(s);s.Villain.Status.Tough=0;var second=k.Top(s,Zone.EncounterDeck,"01104");var boost=k.Top(s,Zone.EncounterDeck,"04131");
            s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
            s=k.Settle(Fresh(s),choose:null);Check(s.Villain.Status.Tough==1,"Tough");
            Check(s.Cards[boost].Zone==Zone.EncounterDiscard&&s.Cards[second].Zone==Zone.EncounterDiscard,"Another boost card was given: the staged second card left the deck");
            var m=Start();m=Revealed(m,"04131");Check(m.Cards[m.Zones[Zone.Minions].Single()].Status.Tough==1,"Toughness");
        });
        Test("Red Skull's Luger: piercing, ranged; its boost attaches to Red Skull and counts for this attack; Right Hook retaliate 1; Hero Actions need all three resources",()=>
        {
            var s=Start();NoHouse(s);var luger=k.Put(s,"04132",Zone.Attachments);s.Cards[luger].AttachedTo=s.Villain.CardId;
            Check(e.HasKeyword(s,s.Villain.CardId,Keyword.Piercing)&&e.HasKeyword(s,s.Villain.CardId,Keyword.Ranged),"Piercing and ranged");
            k.Put(s,"01088",Zone.Hand);k.Put(s,"01089",Zone.Hand);Check(!e.CanUseAbility(s,luger),"Two resources are not enough");k.Put(s,"01090",Zone.Hand);Check(e.CanUseAbility(s,luger),"Energy, mental and physical");
            var b=Start();NoHouse(b);var hp=b.Player.Health;var boost=k.Top(b,Zone.EncounterDeck,"04132");b=Settle(Run(b,new Effect(EffectKind.Activate,b.Villain.CardId,Detail:"attack")));
            var c=Start();NoHouse(c);var ch=c.Player.Health;k.Top(c,Zone.EncounterDeck,"01104");c=Settle(Run(c,new Effect(EffectKind.Activate,c.Villain.CardId,Detail:"attack")));
            Check(b.Cards[boost].Zone==Zone.Attachments&&b.Cards[boost].AttachedTo==b.Villain.CardId,"Boost: attached, not discarded");
            Check((hp-b.Player.Health)-(ch-c.Player.Health)==1+e.Catalog.Definitions["04132"].Boost-e.Catalog.Definitions["01104"].Boost,"+1 ATK in the same attack");
            var h=Start();NoHouse(h);var hook=k.Put(h,"04133",Zone.Attachments);h.Cards[hook].AttachedTo=h.Villain.CardId;Check(e.KeywordValue(h,h.Villain.CardId,Keyword.Retaliate)==1,"Right Hook: retaliate 1");
        });
        Test("Master Strategist: one additional boost card per side scheme when Red Skull activates, then discarded",()=>
        {
            var s=Start();var ms=k.Put(s,"04134",Zone.Attachments);s.Cards[ms].AttachedTo=s.Villain.CardId;Scheme(s,"04142",3);
            for(var i=0;i<3;i++)k.Top(s,Zone.EncounterDeck,"01104");var discard=s.Zones[Zone.EncounterDiscard].Count;
            s=Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"scheme")));
            Check(s.Cards[ms].Zone==Zone.EncounterDiscard,"Discarded");
            Check(s.Zones[Zone.EncounterDiscard].Count-discard==1+1+2,"Three boost cards (one plus two side schemes) and Master Strategist discarded");
        });
        Test("Twisted Reality: incite 1; attaches to a side scheme (else surge); its defeat deals the first player an encounter card",()=>
        {
            var s=Start();var threat=s.MainScheme.Threat;s=Revealed(s,"04135");var tr=s.Zones[Zone.Attachments].Single(a=>e.Definition(s,a).Id=="04135");
            Check(s.MainScheme.Threat==threat+1&&s.Cards[tr].AttachedTo==House(s),"Incite 1, attached to The Red House");
            var house=House(s);s.Cards[house].Counters["threat"]=1;var dealt=s.Zones[Zone.DealtEncounter].Count;
            s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,house,1)));Check(s.Zones[Zone.DealtEncounter].Count==dealt+1,"Defeat deals an encounter card");
            var n=Start();NoHouse(n);var nt=n.MainScheme.Threat;var next=k.Top(n,Zone.EncounterDeck,"01104");n=Revealed(n,"04135");Check(n.MainScheme.Threat==nt+1&&n.EncounterReveals.Contains(next),"No side scheme: incite still applies, surge");
        });
        Test("Bitter Rival exhausts one character per side scheme (chosen when there are more); its boost exhausts one",()=>
        {
            var s=Start();Scheme(s,"04142",3);var ally=k.Put(s,"01083",Zone.Allies);var other=k.Put(s,"01002",Zone.Allies);s.Cards[ally].Ready=s.Cards[other].Ready=true;
            s=Run(s,new Effect(EffectKind.RevealCard,Copy(s,"04136",Zone.Resolving)));
            for(var n=0;n<20&&s.Decision is null;n++){if(s.Window is {} w)s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else if(s.Acknowledgment is not null)s=k.Ack(Fresh(s));else break;}
            Check(s.Decision is {MinSelections:2} d&&d.Options.Count==3,"Choose two of three characters");
            s=k.Apply(Fresh(s),new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:string.Join(',',s.Decision.Options.Where(o=>o.Value!=s.Player.IdentityId).Select(o=>o.Id))));s=Settle(s);
            Check(!s.Cards[ally].Ready&&!s.Cards[other].Ready&&s.Cards[s.Player.IdentityId].Ready,"The chosen allies exhausted");
            var one=Start();NoHouse(one);Scheme(one,"04142",3);one=Revealed(one,"04136");Check(!one.Cards[one.Player.IdentityId].Ready,"Only the hero: exhausted");
            var b=Start();NoHouse(b);b=Activate(b,false,"04136");Check(!b.Cards[b.Player.IdentityId].Ready,"Boost exhausts the hero");
        });
        Test("review: Inner Demons on a hero Bitter Rival already exhausted does nothing more (fuzz, Hulk Leadership vs Red Skull Expert, seed 71)",()=>
        {
            var s=k.Start(new("hulk","hulk-aggression","red-skull","expert",["running_interference","exper_weapon"]),7,false);s.MainScheme.Limit=100;
            s.Cards[s.Player.IdentityId].Ready=false;var demons=k.Put(s,"10025",Zone.EncounterDeck);
            s=Settle(e.RevealEncounter(Fresh(s),demons));Check(s.Player.Form==Form.Hero&&!s.Cards[s.Player.IdentityId].Ready,"Flipped to hero, still exhausted, no error");
        });
        Test("Spreading Lies places 2 threat on each scheme; its boost makes Red Skull tough. Infinite Power: tough, then an attack or scheme",()=>
        {
            var s=Start();var house=House(s);var ht=s.Cards[house].Counters["threat"];var mt=s.MainScheme.Threat;s=Revealed(s,"04137");
            Check(s.MainScheme.Threat==mt+2&&s.Cards[house].Counters["threat"]==ht+2,"2 threat on each scheme");
            var b=Start();b.Villain.Status.Tough=0;b=Activate(b,false,"04137");Check(b.Villain.Status.Tough==1,"Boost: tough");
            var h=Start();NoHouse(h);Scheme(h,"04142",3);h.Villain.Status.Tough=0;var hp=h.Player.Health;k.Top(h,Zone.EncounterDeck,"01104");h=Revealed(h,"04138");Check(h.Villain.Status.Tough==1&&h.Player.Health<hp,"Hero: tough and an attack");
            var a=Start(false);a.Villain.Status.Tough=0;var at=a.MainScheme.Threat;k.Top(a,Zone.EncounterDeck,"01104");a=Revealed(a,"04138");Check(a.Villain.Status.Tough==1&&a.MainScheme.Threat>at,"Alter-ego: tough and a scheme");
        });
        Test("Side-scheme defeats: Prison Camps puts an ally into play; Censor the Past returns up to 3 cards; Hydra Reinforcements discards a non-Elite minion; Mass Chaos counts resource types",()=>
        {
            var p=Start();var camps=Scheme(p,"04141",1);p=Run(p,new Effect(EffectKind.RemoveThreat,p.Player.IdentityId,camps,1));
            Check(p.Decision is {} pd&&pd.Options.Count>1&&pd.Options.All(o=>e.Definition(p,o.Value).Type=="ally"),"A choice of allies from the deck and discard pile");
            var cat=p.Decision!.Options.First(o=>e.Definition(p,o.Value).Id=="01002").Value;
            p=Settle(k.Choose(Fresh(p),cat));Check(p.Zones[Zone.Allies].Contains(cat),"Black Cat put into play");
            var c=Start();var censor=Scheme(c,"04142",1);var cards=new[]{"01088","01089","01090","01088"}.Select(x=>k.Put(c,x,Zone.PlayerDiscard)).ToList();
            c=Run(c,new Effect(EffectKind.RemoveThreat,c.Player.IdentityId,censor,1));
            Check(c.Decision is {MaxSelections:3,MinSelections:0},"Up to three");
            c=Settle(k.Apply(Fresh(c),new(CommandKind.Choose,c.Player.Id,DecisionId:c.Decision!.Id,ChoiceId:string.Join(',',c.Decision.Options.Take(3).Select(o=>o.Id)))));
            Check(c.Zones[Zone.PlayerDiscard].Count(x=>cards.Contains(x))==1,"Three returned to the deck");
            var r=Start();NoHouse(r);var rein=Scheme(r,"04143",1);var elite=k.Put(r,"04130",Zone.Minions);var minion=k.Put(r,"01101",Zone.Minions);
            r=Settle(Run(r,new Effect(EffectKind.RemoveThreat,r.Player.IdentityId,rein,1)));Check(r.Zones[Zone.Minions].Contains(elite)&&!r.Zones[Zone.Minions].Contains(minion),"The non-Elite minion discarded");
            var m=Start();foreach(var x in new[]{"01088","01089","01088","01090","01044"})k.Top(m,Zone.PlayerDeck,x);var chaos=SideDeck(m,Zone.EncounterDeck).First(x=>e.Definition(m,x).Id=="04144");
            m.Zones[Zone.EncounterDeck].Remove(chaos);m.Zones[Zone.EncounterDeck].Insert(0,chaos);m=Settle(Run(m,new Effect(EffectKind.VillainPhaseStepOneEnded,m.MainScheme.CardId)));
            Check(m.Cards[chaos].Counters["threat"]==4,"Energy, mental, physical and wild: 4 threat");
        });
        Test("Defeating Red Skull's last stage wins in Standard and Expert once The Red House is gone",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"})
            {
                var s=Start(true,difficulty);NoHouse(s);
                for(var i=0;i<3&&s.Phase!=Phase.GameOver;i++){NoHouse(s);foreach(var a in s.Zones[Zone.Attachments].ToArray())Move(s,a,Zone.Removed);s.Villain.Status.Tough=0;s.Villains[0].Health=1;s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,1,Detail:"damage")));}
                Check(s.Result=="Victory","Victory in "+difficulty);
            }
        });
        Test("Red Skull plays to a result in Standard and Expert with two heroes (fuzz, 10 seeds each)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var difficulty in new[]{"standard","expert"})foreach(var (identity,deck) in new[]{("spider-man","spider-man-justice-core"),("captain-america","captain-america-leadership")})
                foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {var result=fuzzer.Play(Setup(difficulty,identity,deck),seed,coverage,failureDirectory:".local/evidence/c6.5-fuzz-failures");Check(result.Passed,$"{identity} {difficulty} seed {seed}: {result.Failure}");}
        });
    }
}
