using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C9.1: Star-Lord and his pack's aspect and basic cards. Rules: the printed cards; FFG rulings on "What could go wrong?"
// (it interrupts playing the card, cost included: February 2023), his allies' Guardian trait (lost in alter-ego), Mister
// Knife (not when Shadow of the Past revealed him: June 2022, February 2026), Star-Lord's Helmet (its +3 maximum is its own:
// March 2026), Blaze of Glory (allies entering later that phase get the bonus), Cosmo (a player deck or the encounter deck:
// RR v1.8 errata, replacing ruling 105).
static class StarLordChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C9.1 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Quill(string scenario="rhino",string deck="star-lord-leadership")=>new("star-lord",deck,scenario,"standard",[scenario=="rhino"?"bomb_scare":"masters_of_evil"]);
        GameState Start(bool hero=true,string scenario="rhino"){var s=k.Start(Quill(scenario),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;foreach(var d in s.Zones[Zone.DealtEncounter].ToList())Move(s,d,Zone.EncounterDeck);return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        void Pay(GameState s,int n){foreach(var r in new[]{"01089","01090","01088","01088","01090"}.Take(n)){var id=NextId(s);s.Cards[id]=new(id,r,s.Player.Id,Zone.Hand);s.Zones[Zone.Hand].Add(id);}}
        // Plays a card from hand, answering Star-Lord's "What could go wrong?" offer with `discount`.
        GameState Play(GameState s,string code,string? target=null,bool discount=false,int resources=3){var id=k.Put(s,code,Zone.Hand);Pay(s,resources);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Decision is {} d&&d.Options.Any(o=>o.Value=="discount"))s=k.Choose(Fresh(s),discount?"discount":"full");
            if(s.Payment is not null)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id&&e.Definition(s,c).Type=="resource").Take(s.Payment.Cost).ToList()));return s;}
        int Dealt(GameState s)=>s.Zones[Zone.DealtEncounter].Count(c=>s.Cards[c].AssignedTo==s.Player.Id);
        void Deal(GameState s,int n){for(var i=0;i<n;i++){var c=s.Zones[Zone.EncounterDeck][0];Move(s,c,Zone.DealtEncounter);}}
        string Ally(GameState s,string code){var a=k.Put(s,code,Zone.Allies);s.Cards[a].Ready=true;return a;}
        string Minion(GameState s,string code="01103"){var m=k.Put(s,code,Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;return m;}

        Test("setup: the printed Star-Lord Leadership starter (40 cards); Peter Quill's Setup finds Element Gun",()=>
        {
            Check(e.Catalog.Decks["star-lord-leadership"].Cards.Values.Sum()==40,"40 cards");
            Check(e.Catalog.Decks.Values.Count(d=>d.Identity=="star-lord")==1,"Only the official precon is offered (C10.6b)");
            var s=k.Start(Quill(),7);Check(s.Player.MaxHealth==10&&s.Zones[Zone.Hand].Any(c=>s.Cards[c].DefinitionId=="17007"),"10 hit points; Element Gun in hand after setup");
        });
        Test("\"What could go wrong?\": deal yourself an encounter card to play a card for 3 less, once per round, hero form only",()=>
        {
            var s=Start();var nova=k.Put(s,"17002",Zone.Hand);Pay(s,2);
            Check(e.CanPlay(s,nova,out var why),"Nova Prime (cost 5) is playable with 2 resources and the discount: "+why);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:nova));Check(s.Decision?.Options.Any(o=>o.Value=="discount")==true,"Offered before paying");
            s=k.Choose(Fresh(s),"discount");Check(s.Payment is {Cost:2}&&Dealt(s)==1,"Dealt an encounter card; the payment is 2");
            s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:nova,CardIds:s.Zones[Zone.Hand].Where(c=>c!=nova).Take(2).ToList()));s=Settle(s);
            Check(s.Zones[Zone.Allies].Contains(nova),"Nova Prime is in play");
            var gun=k.Put(s,"17007",Zone.Hand);Pay(s,3);s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:gun));Check(s.Decision is null&&s.Payment is {Cost:3},"Once per round: no second offer");
            var a=Start(false);var gun2=k.Put(a,"17007",Zone.Hand);Pay(a,3);a=Apply(a,new(CommandKind.InitiatePlay,a.Player.Id,SourceId:gun2));Check(a.Decision is null&&a.Payment is not null,"Peter Quill: no offer");
            var c=Start();c=Settle(Play(c,"17007"));Check(Dealt(c)==0&&c.Zones[Zone.Upgrades].Any(u=>c.Cards[u].DefinitionId=="17007"),"Paying in full deals nothing");
        });
        Test("facedown encounter cards in front of you: Gutsy Move, Sliding Shot, Daring Escape, Star-Lord's Helmet and Jet Boots",()=>
        {
            var s=Start();Deal(s,2);s.MainScheme.Threat=10;s=Settle(Play(s,"17004"),take:s.MainScheme.CardId);Check(s.MainScheme.Threat==10-6,"Gutsy Move: 2 + 2 × 2");
            var t=Start();var slide=k.Put(t,"17005",Zone.Hand);Pay(t,3);Check(!e.CanPlay(t,slide,out _),"Sliding Shot needs an Element Gun");
            k.Put(t,"17007",Zone.Upgrades);Deal(t,1);var vh=t.Villain.Health;t=Settle(Play(t,"17005",t.Villain.CardId),take:t.Villain.CardId);Check(vh-t.Villain.Health==7,"Sliding Shot: 5 + 2");
            var d=Start();d.Cards[d.Player.IdentityId].Ready=false;var hand=d.Zones[Zone.Hand].Count;d=Settle(Play(d,"17003",resources:0));
            Check(Dealt(d)==1&&d.Cards[d.Player.IdentityId].Ready&&d.Zones[Zone.Hand].Count==hand+1,"Daring Escape: dealt one, ready, draw");
            var h=Start();k.Put(h,"17010",Zone.Upgrades);var size=e.HandSize(h);Deal(h,4);Check(e.HandSize(h)==size+3,"Helmet: +1 each, at most +3");
            var j=Start();var boots=k.Put(j,"17008",Zone.Upgrades);Deal(j,2);Check(e.HasTrait(j,j.Player.IdentityId,"Aerial"),"Jet Boots: Aerial");
            var hp=j.Player.Health;k.Top(j,Zone.EncounterDeck,"01104");j=Run(j,new Effect(EffectKind.Activate,j.Villain.CardId,Detail:"attack"));j=k.Settle(Fresh(j),useInterrupt:true);
            Check(!j.Cards[boots].Ready&&hp-j.Player.Health==Math.Max(0,e.VillainAttack(j)-2),"Jet Boots: 2 prevented");
        });
        Test("Element Gun (paid, piercing), Bad Boy, Smooth Talker, Banishment",()=>
        {
            var s=Start();var gun=k.Put(s,"17007",Zone.Upgrades);s.Villain.Status.Tough=1;Pay(s,1);var vh=s.Villain.Health;
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:gun));s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:gun,CardIds:s.Zones[Zone.Hand].Take(1).ToList()));s=Settle(s,take:s.Villain.CardId);
            Check(s.Villain.Status.Tough==0&&vh-s.Villain.Health==3&&!s.Cards[gun].Ready,"3 damage through tough (piercing); exhausted");
            var b=Start();var bad=k.Put(b,"17006",Zone.Supports);var hp=b.Player.Health;var hand=b.Zones[Zone.Hand].Count;k.Top(b,Zone.EncounterDeck,"01104");
            b=Run(b,new Effect(EffectKind.Activate,b.Villain.CardId,Detail:"attack"));b=k.Settle(Fresh(b),useInterrupt:true);
            Check(b.Player.Health==hp&&b.Player.Form==Form.AlterEgo&&b.Cards[bad].Zone==Zone.PlayerDiscard&&b.Zones[Zone.Hand].Count>=hand+2,"Bad Boy: no damage, alter-ego, 2 cards");
            var q=Start(false);var card=k.Put(q,"17016",Zone.Hand);var top=q.Zones[Zone.PlayerDeck][0];q=Apply(q,new(CommandKind.UseAbility,q.Player.Id,SourceId:q.Player.IdentityId));q=k.Choose(Fresh(q),card);
            Check(q.Zones[Zone.PlayerDeck][0]==card&&q.Zones[Zone.Hand].Contains(top),"Smooth Talker swapped");
            Check(!e.CanUseAbility(q,q.Player.IdentityId),"Once per round");
            var o=Start();var g=k.Put(o,"17007",Zone.Upgrades);var ob=k.Put(o,"17024",Zone.EncounterDeck);o=e.RevealEncounter(Fresh(o),ob);o=Settle(o,take:"stay");o=Settle(o,take:"discard");
            Check(o.Cards[g].Zone==Zone.PlayerDiscard,"Banishment discards the Element Gun");
        });
        Test("Guardian allies: the trait in hero form, Leader of the Guardians, Laser Blaster, Knowhere, Blaze of Glory",()=>
        {
            var s=Start();var ally=Ally(s,"01083");Check(e.HasTrait(s,ally,"Guardian"),"Star-Lord's allies are Guardians");
            var a=Start(false);var ally2=Ally(a,"01083");Check(!e.HasTrait(a,ally2,"Guardian"),"Not while he is Peter Quill (ruling February 2023)");
            var thw=e.Value(s,ally,Stat.Thwart);k.Put(s,"17009",Zone.Upgrades);Check(e.Value(s,ally,Stat.Thwart)==thw+1&&e.ThwartValue(s)==e.Definition(s,s.Player.IdentityId).Thwart+1,"Leader of the Guardians: +1 THW");
            var l=Start();var cosmo=Ally(l,"17020");l=Settle(Play(l,"17019",cosmo));var atk=e.Value(l,cosmo,Stat.Attack);
            Check(atk==e.Definition(l,cosmo).Attack+1&&e.HasKeyword(l,cosmo,Keyword.Overkill),"Laser Blaster: +1 ATK, overkill");
            var n=Start();var where=k.Put(n,"17022",Zone.Supports);n.Cards[where].Ready=true;Check(e.AllyLimit(n)==4,"Knowhere: ally limit 4");
            var hand=n.Zones[Zone.Hand].Count;n=Play(n,"01083");n=Settle(n,take:"draw");Check(n.Zones[Zone.Hand].Count>=hand+1&&!n.Cards[n.Zones[Zone.Supports].Single(c=>n.Cards[c].DefinitionId=="17022")].Ready,"Knowhere: a Guardian ally played, 1 card drawn");
            var z=Start(false);var kh=k.Put(z,"17022",Zone.Hand);Pay(z,2);Check(!e.CanPlay(z,kh,out _),"Knowhere needs a Guardian identity (Peter Quill is an Outlaw)");
            var g=Start();var cos=Ally(g,"17020");var t0=e.Value(g,cos,Stat.Thwart);g=Settle(Play(g,"17015"));Check(e.Value(g,cos,Stat.Thwart)==t0+2&&e.Value(g,g.Player.IdentityId,Stat.Attack)==e.Definition(g,g.Player.IdentityId).Attack+2,"Blaze of Glory: +2 THW, +2 ATK");
            var hp=g.Player.Health;g=k.EndTurn(Fresh(g));Check(g.Cards[cos].Damage==1&&g.Player.Health<=hp-1,"End of the phase: 1 damage to each Guardian character");
        });
        Test("allies: Nova Prime, Beta Ray Bill, Yondu, Adam Warlock and Cosmo",()=>
        {
            var s=Start();var m=Minion(s);s=k.Settle(Fresh(Play(s,"17002",resources:5)),useInterrupt:true);Check(!s.Zones[Zone.Minions].Contains(m),"Nova Prime defeats Shocker");
            var b=Start();var bill=Ally(b,"17012");var mb=Minion(b);b.MainScheme.Threat=5;b=Apply(b,new(CommandKind.AllyAttack,b.Player.Id,SourceId:bill,TargetId:mb));b=k.Settle(Fresh(b),useInterrupt:true);
            Check(b.MainScheme.Threat==3,"Beta Ray Bill defeats a minion: 2 threat removed");
            var y=Start();var yondu=Ally(y,"17013");Check(e.HasKeyword(y,yondu,Keyword.Ranged),"Yondu's attacks gain ranged");
            var w=Start();var adam=Ally(w,"17011");w.MainScheme.Threat=6;var str=k.Put(w,"01090",Zone.Hand);
            w=Apply(w,new(CommandKind.AllyThwart,w.Player.Id,SourceId:adam,TargetId:w.MainScheme.CardId));w=k.Settle(Fresh(w),choose:x=>x.Decision!.Options.Any(o=>o.Value=="discard")?"discard":null);
            Check(w.Cards[str].Zone==Zone.PlayerDiscard&&w.MainScheme.Threat==6-e.Value(w,adam,Stat.Thwart)-3,"Adam Warlock discards Strength (physical): 3 more threat removed");
            var c=Start();var cosmo=Ally(c,"17020");var mc=Minion(c);k.Top(c,Zone.EncounterDeck,"01104");
            c=Apply(c,new(CommandKind.AllyAttack,c.Player.Id,SourceId:cosmo,TargetId:mc));c=Apply(c,new(CommandKind.Interrupt,c.Player.Id,SourceId:cosmo,DecisionId:c.Window!.Id));
            c=k.Choose(Fresh(c),"treachery");c=k.Choose(Fresh(c),"encounter");c=Settle(c);Check(c.Cards[cosmo].Damage==0,"Cosmo named treachery and discarded Hard to Keep Down: no consequential damage");
        });
        Test("events and supports: Air Supremacy, Target Practice, Pulse Grenade, C.I.T.T., and the Aerial events",()=>
        {
            var s=Start();k.Put(s,"17008",Zone.Upgrades);var m1=Minion(s);var vh=s.Villain.Health;s=Play(s,"17014");
            Check(s.Decision is {MaxSelections:1},"Air Supremacy: one Aerial character, one enemy");s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:s.Decision.Options.First(o=>o.Value==s.Villain.CardId).Id));s=Settle(s);
            Check(vh-s.Villain.Health==3,"3 damage");
            var t=Start();var cosmo=Ally(t,"17020");var blaster=k.Put(t,"17019",Zone.Upgrades);t.Cards[blaster].AttachedTo=cosmo;var tp=k.Put(t,"17017",Zone.Supports);var th=t.Villain.Health;
            t=Apply(t,new(CommandKind.AllyAttack,t.Player.Id,SourceId:cosmo,TargetId:t.Villain.CardId));Check(t.Window is {Kind:WindowKind.AllyAttacking}&&e.InterruptOptions(t).Contains(tp),"Target Practice offered");
            t=Apply(t,new(CommandKind.Interrupt,t.Player.Id,SourceId:tp,DecisionId:t.Window!.Id));t=Settle(t);Check(th-t.Villain.Health==e.Definition(t,cosmo).Attack+1+2,"+1 Laser Blaster, +2 Target Practice");
            var p=Start();var gren=k.Put(p,"17023",Zone.Upgrades);k.Top(p,Zone.EncounterDeck,"01111");k.Top(p,Zone.EncounterDeck,"01111");var ph=p.Villain.Health;
            p=Apply(p,new(CommandKind.UseAbility,p.Player.Id,SourceId:gren));p=k.Choose(Fresh(p),p.Villain.CardId);p=Settle(p);
            Check(p.Cards[gren].Zone==Zone.PlayerDiscard&&ph-p.Villain.Health==4,"Pulse Grenade: 1 damage per boost icon (2+2)");
            var c=Start();var citt=k.Put(c,"17021",Zone.Supports);var al=Ally(c,"17020");c.Cards[al].Ready=false;Pay(c,2);
            c=Apply(c,new(CommandKind.UseAbility,c.Player.Id,SourceId:citt));c=Apply(c,new(CommandKind.PlayCard,c.Player.Id,SourceId:citt,CardIds:c.Zones[Zone.Hand].Take(2).ToList()));c=Settle(c);
            Check(c.Cards[al].Ready&&!c.Cards[citt].Ready,"C.I.T.T. readied Cosmo");
            var a=Start();var dive=k.Put(a,"17028",Zone.Hand);Pay(a,4);Check(!e.CanPlay(a,dive,out _),"Dive Bomb needs an Aerial identity");
            k.Put(a,"17008",Zone.Upgrades);var ma=Minion(a);var ah=a.Villain.Health;a=Settle(Play(a,"17028",a.Villain.CardId,resources:4));
            Check(ah-a.Villain.Health==7&&a.Cards[ma].Damage==1,"Dive Bomb: 7, and 1 to each other enemy");
            var v=Start();k.Put(v,"17008",Zone.Upgrades);v.MainScheme.Threat=5;v.Cards[v.Player.IdentityId].Ready=false;v=Settle(Play(v,"17030"));
            Check(v.MainScheme.Threat==3&&v.Cards[v.Player.IdentityId].Ready,"Ever Vigilant");
        });
        Test("Mister Knife gives the first treachery each villain phase surge; Spartoi Cunning",()=>
        {
            var t=Start();Minion(t,"17026");t.Phase=Phase.Villain;var tr=k.Put(t,"01104",Zone.EncounterDeck);t=e.RevealEncounter(Fresh(t),tr);
            Check(t.Events.Count(x=>x.Message=="Hard to Keep Down gains surge.")==1,"The first treachery this villain phase gains surge");
            var tr2=k.Put(t,"01105",Zone.EncounterDeck);var before=t.Events.Count;t=e.RevealEncounter(Fresh(Settle(t)),tr2);
            Check(!t.Events.Skip(before).Any(x=>x.Message.EndsWith("gains surge.")&&x.Message.StartsWith("\"I'm Tough\"")),"Not the second");
            var c=Start();var card=k.Put(c,"01090",Zone.Hand);var hp=c.Player.Health;var th=c.MainScheme.Threat;var sc=k.Put(c,"17027",Zone.EncounterDeck);c=Settle(e.RevealEncounter(Fresh(c),sc));
            Check(c.Cards[card].Zone==Zone.PlayerDiscard&&c.Player.Health==hp-1&&c.MainScheme.Threat==th+1,"Spartoi Cunning: discard, damage, threat");
        });
        Test("Star-Lord plays to a result; his pack's aspect and basic cards with Star-Lord and Groot (stress decks, fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Quill(),Quill("klaw","star-lord-leadership"),new GameSetup("star-lord","star-lord-leadership","drang","expert",["band_of_badoon"],Seats:[new("groot","groot-protection")])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c9.1-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            foreach(var hero in new[]{"star-lord","groot"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="stld"&&(d.Aspect==aspect||d.Aspect=="basic")).OrderBy(d=>d.Id).ToList();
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
                var setup=k.Setup(hero,"ultron") with {Deck="2000000171",DeckList=new("Star-Lord pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c9.1-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
            Check(new[]{"17002","17007","17020"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Star-Lord's cards were seen");
        });
    }
}
