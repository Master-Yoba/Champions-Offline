using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C10.2: The Mad Titan's Shadow scenario #2, Tower Defense. Rules: the rulebook (docs/rules/mad-titans-shadow-rules.md: two
// main schemes, two villains, Avengers Tower, modular difficulty, the active villain), RR v1.8 and the printed cards; FFG
// rulings on "the villain" for player cards (the player chooses) and constant abilities (the active villain), Proxima's Power
// and Corvus's Cunning (only the stat the activation uses), threat moved to "the main scheme" (the Focused Defense one).
static class TowerDefenseChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C10.2 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Td(string difficulty="standard",params SeatSetup[] seats)=>new("spider-man","spider-man-justice-core","tower-defense",difficulty,["armies_of_titan"],Seats:seats.Length>0?[.. seats]:null);
        // Solo, after the mulligan; the setup Besieger's choice answered with `answer`.
        GameState Start(bool hero=true,string difficulty="standard",string answer="identity")
        {
            var s=e.Create("kit",7,setup:Td(difficulty));s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            for(var n=0;n<20&&(s.Decision is not null||s.Acknowledgment is not null);n++)
                s=s.Decision is {} d?k.Choose(Fresh(s),d.Options.Any(o=>o.Value==answer)?answer:d.Options[0].Value):k.Ack(Fresh(s));
            if(hero){s=k.Apply(Fresh(s),new(CommandKind.ChangeForm,s.Player.Id));if(s.Window is {} w)s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));}
            k.ClearHand(s);return s;
        }
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null,string defender="none")=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null,defender:defender);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code,string? take=null){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id),take);}
        string Tower(GameState s)=>s.Zones[Zone.Environments].Single(c=>s.Cards[c].DefinitionId is "21100a" or "21100b");
        EnemyState Villain(GameState s,string name)=>GameEngine.VillainsInPlay(s).Single(v=>e.Definition(s,v.CardId).Name==name);
        string Code(GameState s,string id)=>s.Cards[id].DefinitionId;
        SchemeState Scheme(GameState s,string code)=>s.MainScheme.CardId is var m&&Code(s,m)==code?s.MainScheme:s.OtherMainScheme!;

        Test("setup: two main schemes and two villains; Focused Defense on The Armies of Thanos (Corvus Glaive active); Avengers Tower Stronghold with 1 damage (2 in expert); a Besieger engages each player after the mulligan",()=>
        {
            var s=Start();
            Check(s.OtherMainScheme is not null&&Code(s,s.MainScheme.CardId)=="21099b"&&Code(s,s.OtherMainScheme!.CardId)=="21098b","Both main schemes in play; the Focused Defense one is 2B");
            Check(e.Definition(s,s.Villain.CardId).Name=="Corvus Glaive"&&GameEngine.VillainsInPlay(s).Count()==2,"Two villains; Corvus Glaive is active");
            var fd=s.Cards.Values.Single(c=>c.DefinitionId=="21101");Check(fd.Zone==Zone.Attachments&&fd.AttachedTo==s.MainScheme.CardId,"Focused Defense attached to 2B");
            Check(Code(s,Tower(s))=="21100a"&&s.Cards[Tower(s)].Damage==1,"Avengers Tower: Stronghold, 1 damage");
            Check(s.Zones[Zone.Minions].Count(m=>Code(s,m)=="21102")==1&&s.Player.Health==s.Player.MaxHealth-2,"A Besieger engaged; its choice: 2 damage to the identity");
            var t=Start(answer:"tower");Check(t.Cards[Tower(t)].Damage==2,"Or 1 damage to Avengers Tower");
            var x=Start(difficulty:"expert");Check(x.Cards[Tower(x)].Damage==2&&Code(x,Villain(x,"Corvus Glaive").CardId)=="21096","Expert: 2 damage; stage II villains");
        });
        Test("two main schemes: both gain threat in step one and from an encounter card's 'main scheme'; each villain schemes on its own; players thwart either",()=>
        {
            var s=Start();var a=s.MainScheme.Threat;var b=s.OtherMainScheme!.Threat;
            s=Settle(Run(s,new Effect(EffectKind.AddThreat,k.Put(s,"01104",Zone.Removed),s.MainScheme.CardId,2)));
            Check(s.MainScheme.Threat==a+2&&s.OtherMainScheme!.Threat==b+2,"An encounter card's threat on the main scheme goes on both");
            var p=Start(false);var prox=Villain(p,"Proxima Midnight").CardId;var under=Scheme(p,"21098b").Threat;var armies=Scheme(p,"21099b").Threat;k.Top(p,Zone.EncounterDeck,"01104");
            p=Settle(Run(p,new Effect(EffectKind.Activate,prox,Detail:"scheme")));Check(Scheme(p,"21098b").Threat>under&&Scheme(p,"21099b").Threat==armies,"Proxima Midnight schemes on Under Siege only");
            var c=Start(false);var corv=Villain(c,"Corvus Glaive").CardId;var u2=Scheme(c,"21098b").Threat;var a2=Scheme(c,"21099b").Threat;k.Top(c,Zone.EncounterDeck,"01104");
            c=Settle(Run(c,new Effect(EffectKind.Activate,corv,Detail:"scheme")));Check(Scheme(c,"21099b").Threat>a2&&Scheme(c,"21098b").Threat==u2,"Corvus Glaive on The Armies of Thanos only");
            var t=Start();t.OtherMainScheme!.Threat=4;var other=t.OtherMainScheme.CardId;Check(e.SchemeTargets(t,t.Player.IdentityId).Contains(other)&&e.SchemeTargets(t,t.Player.IdentityId).Contains(t.MainScheme.CardId),"Both are thwart targets");
            t=Settle(Apply(t,new(CommandKind.Thwart,t.Player.Id,TargetId:other)));Check(Scheme(t,Code(t,other)).Threat==4-e.ThwartValue(t),"A basic thwart on the other main scheme");
            var v=Start();var u0=Scheme(v,"21098b").Threat;var a0=Scheme(v,"21099b").Threat;v=k.EndTurn(Fresh(v));
            v=Settle(v);
            Check(Scheme(v,"21098b").Threat>u0&&Scheme(v,"21099b").Threat>a0,"Step one: both main schemes gain threat");
        });
        Test("Focused Defense moves to the other main scheme after the player phase; the active villain follows",()=>
        {
            var s=Start();var active=e.Definition(s,s.Villain.CardId).Name;var main=Code(s,s.MainScheme.CardId);
            s=Settle(k.EndTurn(Fresh(s)));
            Check(Code(s,s.MainScheme.CardId)!=main&&e.Definition(s,s.Villain.CardId).Name!=active,"After the player phase: Under Siege holds Focused Defense, Proxima Midnight is active");
            var fd=s.Cards.Values.Single(c=>c.DefinitionId=="21101");Check(fd.AttachedTo==s.MainScheme.CardId,"Focused Defense attached to it");
        });
        Test("completion and Avengers Tower: Under Siege 1B deals 6 per player to the Tower instead; the Stronghold flips at 9; the Damaged side destroyed loses; 2B deals each player a card",()=>
        {
            var s=Start();var tower=Tower(s);s.Cards[tower].Damage=4;var under=Scheme(s,"21098b");under.Threat=under.Limit-1;
            s=Settle(Run(s,new Effect(EffectKind.AddThreat,k.Put(s,"01104",Zone.Removed),under.CardId,5)));
            Check(Scheme(s,"21098b").Threat==0&&Code(s,Tower(s))=="21100b"&&s.Cards[Tower(s)].Damage==0&&s.Phase!=Phase.GameOver,"Under Siege: threat removed instead; 4 + 6 ≥ 9: the Tower flips to Damaged");
            s.Cards[Tower(s)].Damage=8;var r=k.Put(s,"21109",Zone.EncounterDeck);s=Settle(e.RevealEncounter(Fresh(s),r));
            Check(s.Phase==Phase.GameOver&&s.Result=="Defeat","Rain Fire destroys the Damaged side: the players lose");
            var a=Start();var armies=Scheme(a,"21099b");var dealt=a.Zones[Zone.DealtEncounter].Count;armies.Threat=armies.Limit-1;
            a=Run(a,new Effect(EffectKind.AddThreat,k.Put(a,"01104",Zone.Removed),armies.CardId,3));
            Check(Scheme(a,"21099b").Threat==0&&a.Zones[Zone.DealtEncounter].Count==dealt+1,"The Armies of Thanos: threat removed instead; each player dealt a card");
            var sup=Start();var support=k.Put(sup,"03024",Zone.Hand);foreach(var res in new[]{"01089","01090"})k.Put(sup,res,Zone.Hand);
            Check(e.CanPlay(sup,support,out _),"The Avengers Tower support is playable beside the Stronghold");
            sup=Settle(Apply(sup,new(CommandKind.InitiatePlay,sup.Player.Id,SourceId:support)));if(sup.Payment is not null)sup=Settle(Apply(sup,new(CommandKind.PlayCard,sup.Player.Id,SourceId:support,CardIds:sup.Zones[Zone.Hand].Where(c=>c!=support).ToList())));
            Check(sup.Zones[Zone.Supports].Contains(support),"Played");sup.Cards[Tower(sup)].Damage=8;
            var u=Scheme(sup,"21098b");u.Threat=u.Limit-1;sup=Settle(Run(sup,new Effect(EffectKind.AddThreat,k.Put(sup,"01104",Zone.Removed),u.CardId,5)));
            Check(Code(sup,Tower(sup))=="21100b"&&sup.Cards[support].Zone==Zone.PlayerDiscard,"Flipping to Damaged discards each other Avengers Tower");
        });
        Test("the villains: one at 0 hit points is not defeated while the other has hit points, and still activates; both at 0 are defeated together",()=>
        {
            var s=Start();var prox=Villain(s,"Proxima Midnight");var corv=Villain(s,"Corvus Glaive");var pStage=Code(s,prox.CardId);
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,prox.CardId,prox.Health,Detail:"damage")));
            prox=Villain(s,"Proxima Midnight");Check(prox.Health==0&&Code(s,prox.CardId)==pStage,"Proxima Midnight at 0, still in play at her stage");
            var hp=s.Player.Health;k.Top(s,Zone.EncounterDeck,"01104");s=Settle(Run(s,new Effect(EffectKind.Activate,prox.CardId,Detail:"attack")),take:"atk");Check(s.Player.Health<hp,"She still activates");
            var held=Fresh(s);held=Reveal(held,"21108");Check(Villain(held,"Proxima Midnight").Health==2,"Bound by Blood heals her from 0");
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,Villain(s,"Corvus Glaive").CardId,Villain(s,"Corvus Glaive").Health,Detail:"damage")));
            Check(Code(s,Villain(s,"Proxima Midnight").CardId)=="21093"&&Code(s,Villain(s,"Corvus Glaive").CardId)=="21096","Corvus Glaive at 0 too: both defeated, both at stage II");
            var w=Start(difficulty:"expert");
            for(var round=0;round<2&&w.Phase!=Phase.GameOver;round++)
                foreach(var name in new[]{"Proxima Midnight","Corvus Glaive"}){if(w.Phase==Phase.GameOver)break;var v=Villain(w,name);w=Settle(Run(w,new Effect(EffectKind.Damage,w.Player.IdentityId,v.CardId,v.Health,Detail:"damage")));}
            Check(w.Phase==Phase.GameOver&&w.Result=="Victory","Expert: both villains defeated at stage II, then both at stage III: the players win");
        });
        Test("the villains' abilities and the encounter cards: Proxima's choice, Corvus's undefended attack, their weapons, Direct Assault, Proxima's Power, Bound by Blood, City Under Attack",()=>
        {
            var p=Start();var prox=Villain(p,"Proxima Midnight").CardId;var tw=p.Cards[Tower(p)].Damage;k.Top(p,Zone.EncounterDeck,"01104");
            p=Settle(Run(p,new Effect(EffectKind.Activate,prox,Detail:"attack")),take:"tower");Check(p.Cards[Tower(p)].Damage==tw+1,"Proxima Midnight attacks: 1 damage to Avengers Tower chosen");
            var q=Start();var hp=q.Player.Health;k.Top(q,Zone.EncounterDeck,"01104");q=Settle(Run(q,new Effect(EffectKind.Activate,Villain(q,"Proxima Midnight").CardId,Detail:"attack")),take:"atk");
            Check(hp-q.Player.Health==e.Value(q,Villain(q,"Proxima Midnight").CardId,Stat.Attack)+2,"Or +2 ATK for the attack");
            var c=Start();var corv=Villain(c,"Corvus Glaive").CardId;var t0=c.Cards[Tower(c)].Damage;k.Top(c,Zone.EncounterDeck,"01104");var icon=k.Put(c,"21085",Zone.EncounterDeck);c.Zones[Zone.EncounterDeck].Remove(icon);c.Zones[Zone.EncounterDeck].Insert(1,icon);
            c=Settle(Run(c,new Effect(EffectKind.Activate,corv,Detail:"attack")));Check(c.Cards[Tower(c)].Damage==t0+e.BoostIcons(c,icon),"Corvus Glaive's undefended attack: the Tower takes the discarded card's boost icons");
            var sp=Start();var spear=k.Put(sp,"21103",Zone.EncounterDeck);sp=Settle(e.RevealEncounter(Fresh(sp),spear));var pid=Villain(sp,"Proxima Midnight").CardId;
            Check(sp.Cards[spear].AttachedTo==pid&&e.HasKeyword(sp,pid,Keyword.Overkill)&&e.HasKeyword(sp,pid,Keyword.Piercing),"Proxima's Spear: overkill and piercing");
            foreach(var r in new[]{"01089","01088"})k.Put(sp,r,Zone.Hand);var sphp=sp.Player.Health;sp=Apply(sp,new(CommandKind.UseAbility,sp.Player.Id,SourceId:spear));
            if(sp.Payment is not null)sp=Apply(sp,new(CommandKind.PlayCard,sp.Player.Id,SourceId:spear,CardIds:sp.Zones[Zone.Hand].ToList()));sp=Settle(sp);
            Check(sp.Cards[spear].Zone==Zone.EncounterDiscard&&sp.Player.Health==sphp-1,"Its action: 1 damage and energy + mental to discard it");
            var g=Start();var glaive=k.Put(g,"21104",Zone.EncounterDeck);g=Settle(e.RevealEncounter(Fresh(g),glaive));Check(e.KeywordValue(g,Villain(g,"Corvus Glaive").CardId,Keyword.Retaliate)==1,"Corvus's Glaive: retaliate 1");
            var d=Start();var assault=k.Put(d,"21105",Zone.EncounterDeck);d=Settle(e.RevealEncounter(Fresh(d),assault));Check(d.Cards[assault].AttachedTo==Villain(d,"Proxima Midnight").CardId,"Direct Assault: on the villain who is not active");
            var ally=k.Put(d,"01083",Zone.Allies);d.Cards[ally].Ready=true;d.Cards[ally].Damage=e.HitPoints(d,ally)-1;var td=d.Cards[Tower(d)].Damage;k.Top(d,Zone.EncounterDeck,"01104");
            d=Settle(Run(d,new Effect(EffectKind.Activate,Villain(d,"Proxima Midnight").CardId,Detail:"attack")),take:"atk",defender:ally);
            Check(d.Cards[assault].Zone==Zone.EncounterDiscard&&d.Cards[Tower(d)].Damage==td+3,"Its attack defeats the ally: 3 damage to the Tower; Direct Assault discarded");
            var pw=Start();var php=pw.Player.Health;var patk=e.Value(pw,Villain(pw,"Proxima Midnight").CardId,Stat.Attack);k.Top(pw,Zone.EncounterDeck,"01104");pw=Reveal(pw,"21106","atk");
            Check(pw.Player.Health==php-(patk+2),$"Proxima's Power: Proxima Midnight attacks you (her ATK {patk} +2, a 0-icon boost), though Corvus is active: {php-pw.Player.Health}");
            var b=Start();foreach(var v in GameEngine.VillainsInPlay(b))v.Health=v.MaxHealth-3;b=Reveal(b,"21108");
            Check(GameEngine.VillainsInPlay(b).All(v=>v.Health==v.MaxHealth-1&&v.Status.Tough>0),"Bound by Blood: each villain healed 2 and tough");
            var ci=Start();var city=k.Put(ci,"21110",Zone.SideSchemes);ci.Cards[city].Counters["threat"]=1;var hand=ci.Zones[Zone.Hand].Count;ci=Settle(Apply(ci,new(CommandKind.Thwart,ci.Player.Id,TargetId:city)));
            Check(ci.Cards[city].Zone!=Zone.SideSchemes&&ci.Zones[Zone.Hand].Count==hand+1,"City Under Attack defeated: its defeater draws 1");
        });
        Test("Tower Defense plays to a result: solo standard and expert, two and four players, and Armies of Titan (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Td(),Td("expert"),Td(seats:new SeatSetup("she-hulk","she-hulk-aggression-core")),Td("standard",new SeatSetup("she-hulk","she-hulk-aggression-core"),new SeatSetup("iron-man","iron-man-aggression-core"),new SeatSetup("groot","groot-protection"))})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c10.2-fuzz-failures");Check(result.Passed,$"{setup.Identity}+{setup.Seats?.Count??0} vs tower-defense {setup.Difficulty} seed {seed}: {result.Failure}");}
            Check(new[]{"21092","21095","21102"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Both villains and a Besieger were seen");
        });
    }
}
