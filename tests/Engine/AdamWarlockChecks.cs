using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C10.7: Adam Warlock. Rules: his cards (Avatar of Life, Battle Mage), the rulebook's starter list (p. 3), RR v1.8; deck rules
// for four aspects (equal counts, one copy of each card that is not his).
static class AdamWarlockChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests,string root)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C10.7 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Warlock(string scenario="rhino",params SeatSetup[] seats)=>new("adam-warlock","adam-warlock-all",scenario,"standard",[e.Catalog.Setups.First(x=>x.Scenario==scenario).Modules is var m&&m.Count>0?m[0]:"bomb_scare"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string scenario="rhino"){var s=k.Start(Warlock(scenario),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null,bool use=false)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null,useInterrupt:use);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string NewCard(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        GameState Play(GameState s,string code,string? target=null,string? take=null)
        {
            var id=NewCard(s,code,Zone.Hand);foreach(var r in new[]{"01088","01089","01090"})NewCard(s,r,Zone.Hand);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Payment is {} p)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id&&e.Definition(s,c).Type=="resource").Take(Math.Max(1,(p.Cost+1)/2)).ToList()));
            return Settle(s,take);
        }
        GameState Reveal(GameState s,string code,string? take=null){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id),take);}
        GameState BattleMage(GameState s,string card,string? take=null,bool use=false){var c=NewCard(s,card,Zone.Hand);s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));return Settle(k.Choose(Fresh(s),c),take,use);}

        Test("Avatar of Life: the printed four-aspect starter is legal; unequal aspects, a second copy, or one aspect are refused",()=>
        {
            var deck=e.Catalog.Decks["adam-warlock-all"].Cards;var check=DeckRules.Validate(e.Catalog,"adam-warlock",null,deck);
            Check(check.IsValid&&check.Count==40&&check.Aspect=="all","The precon: 40 cards, aspect all");
            Check(e.Catalog.Setups.Where(x=>x.Identity=="adam-warlock").Select(x=>x.Deck).Distinct().SequenceEqual(["adam-warlock-all"]),"Only his printed precon is offered");
            var two=new Dictionary<string,int>(deck){["21044"]=2};Check(DeckRules.Validate(e.Catalog,"adam-warlock",null,two).Errors.Any(x=>x.Contains("At most 1x Uppercut")),"A second copy of a card that is not his is refused");
            var unequal=new Dictionary<string,int>(deck);unequal.Remove("21041");unequal[e.Catalog.Definitions.Values.Where(d=>d.Aspect=="justice"&&e.Catalog.Supported.Contains(d.Id)&&!d.Unique&&!deck.Keys.Any(c=>e.Catalog.Definitions[c].Name==d.Name)).OrderBy(d=>d.Id).First().Id]=1;
            Check(DeckRules.Validate(e.Catalog,"adam-warlock",null,unequal).Errors.Any(x=>x.Contains("equal number of cards from all four aspects")),"Unequal aspects are refused");
            var basicOnly=DeckRules.Signature(e.Catalog,"adam-warlock");foreach(var c in e.Catalog.Definitions.Values.Where(d=>d.Aspect=="basic"&&!d.Unique).Take(25))basicOnly[c.Id]=1;
            Check(DeckRules.Validate(e.Catalog,"adam-warlock",null,basicOnly).Errors.Any(x=>x.Contains("all four aspects")),"Basic cards only: refused (no aspect cards)");
            var text=File.ReadAllText(Path.Combine(root,"fixtures/decks/adam-warlock-precon.txt"));var imported=DeckImport.Parse(e.Catalog,text,"adam-warlock.txt");
            Check(imported.Deck is {} d&&d.Identity=="adam-warlock"&&d.Check.IsValid&&d.Check.Count==40&&d.Check.Aspect=="all","A MarvelCDB text export of his precon imports as a legal four-aspect deck: "+string.Join("; ",imported.AllErrors));
        });
        Test("Battle Mage: by the discarded card's aspect; once per phase; Warlock's Cape readies him, Mystic Senses draws",()=>
        {
            var a=Start();var vh=a.Villain.Health;a=BattleMage(a,"21044");Check(a.Villain.Health==vh-2,"Aggression: 2 damage to an enemy");
            Check(!e.LegalActions(a).Any(x=>x.Kind==CommandKind.UseAbility&&x.SourceId==a.Player.IdentityId),"Once per phase");
            var j=Start();var side=k.Put(j,"01113",Zone.SideSchemes);j.Cards[side].Counters["threat"]=3;j=BattleMage(j,"21049",side);Check(j.Cards[side].Counters["threat"]==1,"Justice: 2 threat removed");
            var p=Start();var ally=k.Put(p,"01083",Zone.Allies);p.Cards[ally].Damage=2;p=BattleMage(p,"21062");Check(p.Cards[ally].Damage==1,"Protection: 1 damage healed from an ally");
            var l=Start();var atk=e.Value(l,l.Player.IdentityId,Stat.Attack);l=BattleMage(l,"21057");Check(e.Value(l,l.Player.IdentityId,Stat.Attack)==atk+1&&e.ThwartValue(l)==2,"Leadership: +1 THW, ATK and DEF this round");
            var b=Start();var basic=BattleMage(b,"21065");Check(basic.Villain.Health==b.Villain.Health,"A basic card: no effect");
            var c=Start();var cape=k.Put(c,"21035",Zone.Upgrades);c.Cards[cape].Ready=true;c.Cards[c.Player.IdentityId].Ready=false;c=BattleMage(c,"21065","ready");
            Check(c.Cards[c.Player.IdentityId].Ready&&!c.Cards[cape].Ready,"Warlock's Cape: exhausted, Adam Warlock readied");
            var m=Start();k.Put(m,"21037",Zone.Upgrades);var hand=m.Zones[Zone.Hand].Count;m=BattleMage(m,"21065","draw");Check(m.Zones[Zone.Hand].Count==hand+1,"Mystic Senses: draw 1 (the discarded card replaced)");
        });
        Test("his alter-ego's action, Karmic Staff, Soul World, Quantum Magic",()=>
        {
            var a=Start(false);a.Player.Status.Stunned=1;k.Put(a,"01088",Zone.Hand);a=Apply(a,new(CommandKind.UseAbility,a.Player.Id,a.Player.IdentityId));a=Settle(a);
            Check(a.Player.Status.Stunned==0&&a.Zones[Zone.Hand].Count==0,"Discard a card: the stun is removed");
            var k2=Start();var staff=k.Put(k2,"21034",Zone.Upgrades);k2.Cards[staff].Ready=true;Check(e.ResourceAbilities(k2).Any(x=>x.Id==staff&&x.Symbol=="Wild"),"Karmic Staff: a [wild]");
            var sw=Start(false);var soul=k.Put(sw,"21033",Zone.Supports);sw.Cards[soul].Ready=true;foreach(var c in sw.Zones[Zone.PlayerDeck].ToList())Move(sw,c,Zone.PlayerDiscard);
            sw=Settle(Run(sw,new Effect(EffectKind.Draw,soul,Amount:1)));Check(sw.Cards[soul].Counters.GetValueOrDefault("soul")==1,"The deck runs out: a soul counter");
            sw.Player.Health-=5;sw=Settle(Apply(sw,new(CommandKind.UseAbility,sw.Player.Id,soul)));Check(sw.Player.Health==sw.Player.MaxHealth&&sw.Cards[soul].Counters["soul"]==0,"Soul World heals all damage");
            var q=Start();var gone=NewCard(q,"21044",Zone.PlayerDiscard);q=Play(q,"21040",take:gone);Check(q.Zones[Zone.Hand].Contains(gone),"Quantum Magic: a card from the discard pile to hand");
        });
        Test("Karmic Blast and Cosmic Awareness: 1 more per different aspect discarded; Cosmic Ward cancels a treachery",()=>
        {
            var s=Start();foreach(var c in new[]{"21064","21057","21049","21044"})k.Top(s,Zone.PlayerDeck,c);var vh=s.Villain.Health;
            s=Play(s,"21038",s.Villain.CardId,"4");Check(s.Villain.Health==vh-8,"Four aspects discarded: 4 + 4 damage");
            var t=Start();var side=k.Put(t,"01113",Zone.SideSchemes);t.Cards[side].Counters["threat"]=9;foreach(var c in new[]{"21044","21045"})k.Top(t,Zone.PlayerDeck,c);
            t=Play(t,"21039",side,"2");Check(t.Cards[side].Counters["threat"]==9-4,"Two aggression cards: 3 + 1 threat");
            var st=Start();st.Player.Status.Stunned=1;foreach(var c in new[]{"21064","21057"})k.Top(st,Zone.PlayerDeck,c);var sh=st.Villain.Health;
            st=Play(st,"21038",st.Villain.CardId,"2");Check(st.Villain.Health==sh-4&&st.Player.Status.Stunned==0,"Stunned: the cost's 4 damage is dealt, the more damage replaced");
            var cf=Start();cf.Player.Status.Confused=1;var side2=k.Put(cf,"01113",Zone.SideSchemes);cf.Cards[side2].Counters["threat"]=9;
            cf=Play(cf,"21039",side2,"1");Check(cf.Cards[side2].Counters["threat"]==9-3&&cf.Player.Status.Confused==0,"Confused: the cost's 3 threat is removed");
            var few=Start();few.MainScheme.Threat=2;var low=k.Put(few,"01113",Zone.SideSchemes);few.Cards[low].Counters["threat"]=2;var aw=NewCard(few,"21039",Zone.Hand);
            foreach(var r in new[]{"01088","01089"})NewCard(few,r,Zone.Hand);Check(!e.CanPlay(few,aw,out _),"Cosmic Awareness needs a scheme with 3 threat");
            few.Cards[low].Counters["threat"]=3;Check(e.CanPlay(few,aw,out _),"With 3 threat it can be played");
            var opts=Start();var kb=NewCard(opts,"21038",Zone.Hand);foreach(var r in new[]{"01088","01089","01090"})NewCard(opts,r,Zone.Hand);
            opts=Apply(opts,new(CommandKind.InitiatePlay,opts.Player.Id,SourceId:kb,TargetId:opts.Villain.CardId));
            opts=Apply(opts,new(CommandKind.PlayCard,opts.Player.Id,SourceId:kb,TargetId:opts.Villain.CardId,CardIds:opts.Zones[Zone.Hand].Where(c=>e.Definition(opts,c).Type=="resource").Take(2).ToList()));
            for(var n=0;n<6&&opts.Decision is null;n++)opts=opts.Acknowledgment is not null?k.Ack(Fresh(opts)):opts;
            Check(opts.Decision?.Options.First().Value=="1","Karmic Blast: at least 1 card is discarded");
            var w=Start();var ward=k.Put(w,"21036",Zone.Upgrades);var hp=w.Player.Health;var assault=k.Put(w,"01187",Zone.EncounterDeck);w=Settle(e.RevealEncounter(Fresh(w),assault));
            Check(w.Cards[ward].Zone==Zone.PlayerDiscard&&w.Cards[assault].Zone==Zone.EncounterDiscard&&w.Player.Health==hp,"Cosmic Ward: the treachery's When Revealed cancelled, both discarded");
        });
        Test("Pip the Troll: from hand, when a player is attacked, spend [energy][mental] → into play under that player's control",()=>
        {
            var s=Start();var pip=NewCard(s,"21032",Zone.Hand);var en=NewCard(s,"01088",Zone.Hand);var gen=NewCard(s,"01089",Zone.Hand);k.Top(s,Zone.EncounterDeck,"01104");
            var x=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
            for(var n=0;n<10&&x.Window?.Kind!=WindowKind.AttackInitiated;n++)x=x.Acknowledgment is not null?k.Ack(Fresh(x)):x.Window is {} w0?Apply(x,new(CommandKind.Interrupt,x.Player.Id,DecisionId:w0.Id)):x;
            Check(x.Window?.Kind==WindowKind.AttackInitiated&&e.InterruptOptions(x).Contains(pip),"Pip is offered as Rhino attacks");
            x=Settle(Apply(x,new(CommandKind.Interrupt,x.Player.Id,pip,CardIds:[en,gen],DecisionId:x.Window!.Id)));
            Check(x.Zones[Zone.Allies].Contains(pip),"Pip the Troll enters play under Adam Warlock's control");
        });
        Test("his nemesis set and obligation: The Magus, Universal Church of Truth, Zealot of Truth, Cosmic Inquisition, Regeneration Cycle",()=>
        {
            var m=Start();var magus=k.Put(m,"21067",Zone.Minions);m.Cards[magus].AssignedTo=m.Player.Id;var deck=m.Zones[Zone.PlayerDeck].Count;k.Top(m,Zone.EncounterDeck,"01104");
            m=Settle(Run(m,new Effect(EffectKind.Activate,magus,Detail:"attack")));Check(m.Zones[Zone.PlayerDiscard].Count>=5,"The Magus activates: the top 5 cards discarded");
            var c=Start();c=Reveal(c,"21070");Check(c.Zones[Zone.SideSchemes].Any(x=>c.Cards[x].DefinitionId=="21068"),"Cosmic Inquisition finds and reveals the Universal Church of Truth");
            var before=c.Zones[Zone.PlayerDiscard].Count;c=Reveal(c,"21070");Check(c.Zones[Zone.PlayerDiscard].Count==before+10,"With the Church in play: the top 10 cards discarded");
            var ch=Start();var church=k.Put(ch,"21068",Zone.SideSchemes);ch.Cards[church].Counters["threat"]=2;foreach(var x in ch.Zones[Zone.PlayerDeck].ToList())Move(ch,x,Zone.PlayerDiscard);
            ch=Settle(Run(ch,new Effect(EffectKind.Draw,church,Amount:1)));Check(ch.Player.Status.Stunned==1&&!ch.Cards[ch.Player.IdentityId].Ready,"A deck reset: Adam Warlock exhausted and stunned");
            var z=Start();var ch2=k.Put(z,"21068",Zone.SideSchemes);z.Cards[ch2].Counters["threat"]=2;var zealot=k.Put(z,"21069",Zone.Minions);Check(!e.SchemeTargets(z,z.Player.IdentityId).Contains(ch2),"A Zealot of Truth protects the Church");
            var zb=Start();k.Top(zb,Zone.EncounterDeck,"21069");zb=Settle(Run(zb,new Effect(EffectKind.Activate,zb.Villain.CardId,Detail:"attack")));
            Check(zb.Zones[Zone.Minions].Any(x=>zb.Cards[x].DefinitionId=="21069"),"Zealot's boost: it enters play engaged with you");
            var r=Start(false);foreach(var x in new[]{"21044","21049","21057","21064","21065"})k.Top(r,Zone.PlayerDeck,x);var th=r.MainScheme.Threat;r=Reveal(r,"21066","discard");
            Check(r.MainScheme.Threat==th+4,"Regeneration Cycle's second option: 1 threat per different aspect discarded (4)");
        });
        Test("Adam Warlock plays to a result: solo against several villains, multi-handed (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Warlock(),Warlock("thanos"),Warlock("loki"),Warlock("klaw",new SeatSetup("spectrum","spectrum-leadership"))})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c10.7-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            Check(new[]{"21038","21039"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Karmic Blast and Cosmic Awareness were seen");
        });
    }
}
