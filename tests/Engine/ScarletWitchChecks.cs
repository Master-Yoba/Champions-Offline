using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C7.6: Scarlet Witch — counting boost icons (rulesheet: whenever a game step or card ability determines the exact number):
// Chaos Control replaces a count and her Crest changes one by 1 (rulings 115, 203, 221, 222), The Next Evolution adds 1
// while in play (ruling 106); her signature and Justice cards, the pack's basic and aspect cards, Slipping Sanity and
// Luminous's nemesis set.
static class ScarletWitchChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C7.6 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Start(bool hero=true,string scenario="rhino"){var s=k.Start(k.Setup("scarlet-witch",scenario),7,hero);k.ClearHand(s);s.TurnUses.Clear();s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Settle(GameState s,Func<GameState,string?>? choose=null)=>k.Settle(Fresh(s),choose);
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        string Put(GameState s,string code,Zone zone){var id=k.Put(s,code,zone);s.Cards[id].Ready=true;return id;}
        GameState Play(GameState s,string card,string? target=null,params string[] pay)
        {s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));return s.Payment is null?s:Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:pay.ToList()));}
        GameState Respond(GameState s,string? card)
        {
            if(card is not null&&s.Window is {} open&&e.InterruptOptions(s).Contains(card))return Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:card,DecisionId:open.Id));
            while(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
            return s;
        }
        string Energy(GameState s)=>Put(s,"01088",Zone.Hand);
        string Mental(GameState s)=>Put(s,"01089",Zone.Hand);
        string Minion(GameState s,string code){var id=k.Put(s,code,Zone.Minions);s.Cards[id].Status=new();return id;}
        Func<GameState,string?> Pick(string value)=>x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==value)?.Value;
        // Explosion (2 boost icons), Hard to Keep Down (0).
        const string Two="01111",Zero="01104";
        var precon=e.Catalog.Decks["scarlet-witch-justice"];

        Test("deck: the printed Justice starter is legal; Molecular Decay counts 2 encounter cards' boost icons; The Next Evolution adds 1 to each",()=>
        {
            var check=DeckRules.Validate(e.Catalog,"scarlet-witch","justice",precon.Cards);
            Check(check is {IsValid:true,Count:40,Aspect:"justice"},"Scarlet Witch Justice starter: "+string.Join("; ",check.Errors));
            var s=Start();s.Villain.Status=new();var hp=s.Villain.Health;k.Top(s,Zone.EncounterDeck,Zero);k.Top(s,Zone.EncounterDeck,Two);var decay=Put(s,"15005",Zone.Hand);
            s.RoundUses["chaos-control:player"]=1;
            s=Play(s,decay,s.Villain.CardId,Energy(s),Energy(s));s=Respond(s,null);s=Settle(s);
            Check(s.Villain.Health==hp-7,"5 + 2 + 0: "+(hp-s.Villain.Health));
            var n=Start();var next=k.Put(n,"15024",Zone.SideSchemes);n.Cards[next].Counters["threat"]=2;var two=k.Put(n,Two,Zone.EncounterDiscard);var zero=k.Put(n,Zero,Zone.EncounterDiscard);
            Check(e.BoostIcons(n,two)==3&&e.BoostIcons(n,zero)==1,"The Next Evolution: +1 on each encounter card");
            Move(n,next,Zone.EncounterDiscard);Check(e.BoostIcons(n,two)==2,"Only while it is in play");
        });
        Test("Chaos Control replaces a count with the top card's icons (once per phase); the Crest counts 1 more or 1 less; both on a villain's boost card too",()=>
        {
            var s=Start();s.Villain.Status=new();var hp=s.Villain.Health;k.Top(s,Zone.EncounterDeck,Two);k.Top(s,Zone.EncounterDeck,Zero);k.Top(s,Zone.EncounterDeck,Zero);var decay=Put(s,"15005",Zone.Hand);
            s=Play(s,decay,s.Villain.CardId,Energy(s),Energy(s));
            Check(s.Window is {Kind:WindowKind.BoostCounted}&&e.WindowOptions(s).Any(o=>o.CardId==s.Player.IdentityId),"Chaos Control offered as the first card is counted");
            s=Respond(s,s.Player.IdentityId);s=Respond(s,null);s=Settle(s);
            Check(s.Villain.Health==hp-7,"Chaos Control counted Explosion (2) instead of the first card (0): "+(hp-s.Villain.Health));
            Check(s.RoundUses.GetValueOrDefault("chaos-control:player")==1,"Used this phase");
            var c=Start();var crest=Put(c,"15009",Zone.Upgrades);c.RoundUses["chaos-control:player"]=1;c.Villain.Status=new();hp=c.Villain.Health;
            k.Top(c,Zone.EncounterDeck,Zero);k.Top(c,Zone.EncounterDeck,Two);var decay2=Put(c,"15005",Zone.Hand);
            c=Play(c,decay2,c.Villain.CardId,Energy(c),Energy(c));c=Respond(c,crest);c=Respond(c,null);c=Settle(c,Pick("more"));
            Check(c.Villain.Health==hp-8&&!c.Cards[crest].Ready,"The Crest: Explosion counted as 3: "+(hp-c.Villain.Health));
            var v=Start();var vc=Put(v,"15009",Zone.Upgrades);v.RoundUses["chaos-control:villain"]=1;v.Villain.Status=new();var mine=v.Player.Health;k.Top(v,Zone.EncounterDeck,Two);
            v.Queue.Insert(0,new Effect(EffectKind.Activate,v.Villain.CardId,Detail:"attack"));v.Acknowledgment=new(NextId(v),"Test","Staged",[]);v=k.Ack(Fresh(v));
            v=Apply(v,new(CommandKind.Defend,v.Player.Id,TargetId:"none",DecisionId:v.Activation!.Id));
            Check(v.Window is {Kind:WindowKind.BoostRevealed}&&e.WindowOptions(v).Any(o=>o.CardId==vc),"The Crest offered on Rhino's boost card");
            v=Respond(v,vc);v=Respond(v,null);v=Settle(v,Pick("less"));
            Check(mine-v.Player.Health==2+1,"Rhino 2 + Explosion counted 1: "+(mine-v.Player.Health));
        });
        Test("signature cards: Hex Bolt resolves each count, Warp Reality cancels a reveal, Chaos Magic plays a card free, Agatha Harkness, Magic Shield, the Quicksilver ally, Wanda's Superpowered Siblings",()=>
        {
            var s=Start();s.MainScheme.Threat=5;s.Villain.Status=new();var hp=s.Villain.Health;s.RoundUses["chaos-control:player"]=1;
            k.Top(s,Zone.EncounterDeck,"01101");k.Top(s,Zone.EncounterDeck,Two);k.Top(s,Zone.EncounterDeck,Zero);var bolt=Put(s,"15004",Zone.Hand);var pay1=Energy(s);var pay2=Energy(s);var deck=s.Zones[Zone.PlayerDeck].Count;
            s=Play(s,bolt,null,pay1,pay2);
            s=Settle(s,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==x.Villain.CardId||o.Value==x.MainScheme.CardId)?.Value??x.Decision?.Options.FirstOrDefault(o=>o.Value.StartsWith("stun:"))?.Value);
            Check(s.Villain.Health==hp-2,"0 icons: 2 damage");
            Check(s.Zones[Zone.PlayerDeck].Count==deck-1,"2 icons: draw 1");
            Check(s.MainScheme.Threat==3,"1 icon: remove 2 threat");
            var w=Start();var warp=Put(w,"15006",Zone.Hand);var pay=Put(w,"01090",Zone.Hand);var shocker=k.Put(w,"01103",Zone.EncounterDeck);w.Zones[Zone.EncounterDeck].Remove(shocker);w.Zones[Zone.EncounterDeck].Insert(0,shocker);
            var discardBefore=w.Zones[Zone.EncounterDiscard].Count;var mine=w.Player.Health;
            w=Run(w,new Effect(EffectKind.RevealCard,shocker));
            for(var i=0;i<5&&w.Window is null&&w.Acknowledgment is not null;i++)w=k.Ack(Fresh(w));
            if(w.Window is {Kind:WindowKind.EncounterReveal} reveal&&e.InterruptOptions(w).Contains(warp))
            {
                w=Apply(w,new(CommandKind.Interrupt,w.Player.Id,SourceId:warp,CardIds:[pay],DecisionId:reveal.Id));w=Settle(w);
                Check(w.Cards[shocker].Zone==Zone.EncounterDiscard&&!w.Zones[Zone.Minions].Contains(shocker)&&w.Player.Health==mine,"Warp Reality: Shocker cancelled and discarded, no damage");
            }
            else Check(false,"Warp Reality offered on the reveal: "+w.Window?.Kind);
            var c=Start();var magic=Put(c,"15003",Zone.Hand);var ally=Put(c,"15010",Zone.Hand);var discard=c.Zones[Zone.EncounterDiscard].Count;
            c=Play(c,magic,null,Mental(c));c=Settle(c,Pick(ally));
            Check(c.Payment is {Cost:0}&&c.Payment.CardId==ally,"Speed's payment costs nothing");
            c=Apply(c,new(CommandKind.PlayCard,c.Player.Id,ally,CardIds:[]));c=Settle(c);
            Check(c.Zones[Zone.Allies].Contains(ally)&&c.Zones[Zone.EncounterDiscard].Count==discard+4,"Chaos Magic: Speed (cost 4) played free; 4 encounter cards discarded");
            var a=Start(hero:false);var agatha=Put(a,"15007",Zone.Supports);var top=a.Zones[Zone.PlayerDeck].Take(3).ToList();
            a=Apply(a,new(CommandKind.UseAbility,a.Player.Id,agatha));a=Settle(a,Pick(top[1]));
            Check(a.Zones[Zone.Hand].Contains(top[1])&&a.Zones[Zone.PlayerDeck].TakeLast(2).SequenceEqual([top[0],top[2]]),"Agatha: 1 to hand, 2 to the bottom");
            var m=Start();var shield=Put(m,"15008",Zone.Upgrades);mine=m.Player.Health;
            m=Run(m,new Effect(EffectKind.DamageFriendly,m.Villain.CardId,m.Player.IdentityId,4));m=Respond(m,shield);m=Respond(m,null);m=Settle(m);
            Check(m.Player.Health==mine-1&&m.Cards[shield].Zone==Zone.PlayerDiscard,"Magic Shield prevented 3 of 4");
            var q=Start();var qs=Put(q,"15002",Zone.Allies);Exhaust(q,qs);Check(e.CanUseAbility(q,qs),"The Quicksilver ally readies himself");
            q=Apply(q,new(CommandKind.UseAbility,q.Player.Id,qs));Check(q.Cards[qs].Ready,"Ready");Exhaust(q,qs);Check(!e.CanUseAbility(q,qs),"Once per phase");
            var sib=Start(hero:false);Put(sib,"15002",Zone.Allies);Put(sib,"01088",Zone.Hand);Put(sib,"01089",Zone.Hand);
            sib=Apply(sib,new(CommandKind.UseAbility,sib.Player.Id,sib.Player.IdentityId));sib=Settle(sib);Check(sib.Zones[Zone.Hand].Count==3,"Superpowered Siblings: 3 with Pietro Maximoff in play");
        });
        Test("Justice and basic: Speed readies after thwarting, Wiccan's damage per boost icon, Crisis Averted ignores crisis with [mental], Multitasking, Swift Retribution, Turn the Tide after clearing a scheme, Spiritual Meditation",()=>
        {
            var s=Start();s.MainScheme.Threat=5;var speed=Put(s,"15010",Zone.Allies);
            s=Apply(s,new(CommandKind.AllyThwart,s.Player.Id,speed,s.MainScheme.CardId));s=Settle(s,Pick("ready"));
            Check(s.Cards[speed].Ready&&s.MainScheme.Threat==3,"Speed thwarted 2 and readied");
            var w=Start();w.MainScheme.Threat=5;var wiccan=Put(w,"15011",Zone.Allies);w.Villain.Status=new();var hp=w.Villain.Health;k.Top(w,Zone.EncounterDeck,Two);w.RoundUses["chaos-control:player"]=1;
            w=Apply(w,new(CommandKind.AllyThwart,w.Player.Id,wiccan,w.MainScheme.CardId));w=Settle(w,x=>Pick("discard")(x)??Pick(x.Villain.CardId)(x));
            Check(w.Villain.Health==hp-2,"Wiccan: Explosion's 2 icons, 2 damage");
            var c=Start();c.MainScheme.Threat=8;var side=k.Put(c,"01107",Zone.SideSchemes);c.Cards[side].Counters["threat"]=3;
            var crisisCard=e.Catalog.Definitions["01107"].Crisis;var averted=Put(c,"15012",Zone.Hand);
            c=Play(c,averted,null,Mental(c),Energy(c));c=Settle(c);
            Check(c.MainScheme.Threat==2,"Crisis Averted paid with [mental]: 6 threat from the main scheme"+(crisisCard>0?" despite the crisis icon":""));
            var mt=Start();mt.MainScheme.Threat=5;var side2=k.Put(mt,"01107",Zone.SideSchemes);mt.Cards[side2].Counters["threat"]=3;var multi=Put(mt,"15013",Zone.Hand);
            mt=Play(mt,multi,side2,Mental(mt));mt=Settle(mt,Pick(mt.MainScheme.CardId));
            Check(mt.Cards[side2].Counters["threat"]==1&&mt.MainScheme.Threat==(crisisCard>0?5:3),"Multitasking with [mental]: 2 from each of two schemes");
            var r=Start();r.Villain.Status=new();hp=r.Villain.Health;var threat=r.MainScheme.Threat;var swift=Put(r,"15014",Zone.Hand);
            r=Play(r,swift,null,Mental(r));r=Settle(r);
            Check(r.Villain.Health==hp-4&&r.MainScheme.Threat>threat,"Swift Retribution: Rhino schemes, then 4 damage");
            var t=Start();t.MainScheme.Threat=2;t.Villain.Status=new();hp=t.Villain.Health;var tide=Put(t,"15015",Zone.Hand);var en=Energy(t);
            t=Apply(t,new(CommandKind.Thwart,t.Player.Id,TargetId:t.MainScheme.CardId));
            for(var i=0;i<6&&!(t.Window is {Kind:WindowKind.SchemeCleared});i++){if(t.Window is {} other)t=Apply(t,new(CommandKind.Interrupt,t.Player.Id,DecisionId:other.Id));else break;}
            Check(t.Window is {Kind:WindowKind.SchemeCleared}&&e.InterruptOptions(t).Contains(tide),"Turn the Tide offered after the basic thwart cleared the main scheme");
            t=Apply(t,new(CommandKind.Interrupt,t.Player.Id,SourceId:tide,CardIds:[en],DecisionId:t.Window!.Id));t=Settle(t,Pick(t.Villain.CardId));
            Check(t.Villain.Health==hp-3,"3 damage");
            var sm=Start();var med=Put(sm,"15019",Zone.Hand);var hand=sm.Zones[Zone.Hand].Count;sm=Play(sm,med,null,Mental(sm));sm=Settle(sm);
            Check(sm.Zones[Zone.Hand].Count==hand-1+2-1,"Spiritual Meditation: draw 2, discard 1");
        });
        Test("aspect cards: Browbeat by stage number, Last Stand +3 ATK then the ally is discarded, Bait and Switch, Recuperation",()=>
        {
            var s=Start();s.Villain.Status=new();var hp=s.Villain.Health;var brow=Put(s,"15028",Zone.Hand);s=Play(s,brow,null,Energy(s),Energy(s));s=Settle(s);
            Check(s.Villain.Health==hp-3,"Browbeat at stage I: 3 damage");
            var l=Start();var ally=Put(l,"15011",Zone.Allies);l.Villain.Status=new();hp=l.Villain.Health;var last=Put(l,"15029",Zone.Hand);var pay=Mental(l);
            l=Apply(l,new(CommandKind.AllyAttack,l.Player.Id,ally,l.Villain.CardId));
            Check(l.Window is {Kind:WindowKind.AllyAttacking}&&e.InterruptOptions(l).Contains(last),"Last Stand offered as the ally attacks");
            l=Apply(l,new(CommandKind.Interrupt,l.Player.Id,SourceId:last,CardIds:[pay],DecisionId:l.Window!.Id));l=Settle(l);
            Check(l.Villain.Health==hp-4&&l.Cards[ally].Zone==Zone.PlayerDiscard,"Wiccan attacked for 1 + 3, then was discarded");
            var b=Start();b.MainScheme.Threat=6;var mine=b.Player.Health;var bait=Put(b,"15030",Zone.Hand);b=Play(b,bait,null,Energy(b));b=Settle(b);
            Check(b.Player.Health<mine&&b.MainScheme.Threat==2,"Bait and Switch: Rhino attacks, then 4 threat removed");
            var r=Start(hero:false);r.Player.Health=90;var rec=Put(r,"15031",Zone.Hand);r=Play(r,rec,null,Energy(r),Energy(r));r=Settle(r);
            Check(r.Player.Health==90+e.Value(r,r.Player.IdentityId,Stat.Recovery),"Recuperation healed REC");
        });
        Test("Slipping Sanity; Luminous deals an encounter card on a count of 2 or more; Magical Suspension costs 1 more; Chaos Manipulation brings Luminous",()=>
        {
            var s=Start(hero:false);var sanity=k.Put(s,"15023",Zone.EncounterDeck);var threat=s.MainScheme.Threat;
            // The top 5: two boost stars (Kree Manipulator, Ultimate Bio-Servant) among three without; a sixth star stays.
            k.Top(s,Zone.EncounterDeck,"01178");foreach(var code in new[]{"01104","04114","01111","01178","01101"})k.Top(s,Zone.EncounterDeck,code);
            s=Settle(e.RevealEncounter(Fresh(s),sanity),Pick("discard"));
            Check(s.MainScheme.Threat==threat+2&&s.Cards[sanity].Zone==Zone.EncounterDiscard,$"Slipping Sanity: 1 threat per star among the top 5, then discarded: {s.MainScheme.Threat-threat}, {s.Cards[sanity].Zone}");
            var l=Start();var luminous=Minion(l,"15025");k.Top(l,Zone.EncounterDeck,Two);k.Top(l,Zone.EncounterDeck,Zero);l.RoundUses["chaos-control:player"]=1;l.RoundUses["chaos-control:villain"]=1;var dealt=l.Zones[Zone.DealtEncounter].Count;
            l=Settle(Run(l,new Effect(EffectKind.Activate,luminous,Detail:"attack")));
            Check(l.Cards.Values.Count(c=>c.DefinitionId==Zero&&c.Zone==Zone.EncounterDiscard)>=1,"Luminous discarded the top card (0 icons): no encounter card");
            var m=Start();var susp=k.Put(m,"15026",Zone.Resolving);m=Settle(Run(m,new Effect(EffectKind.WhenRevealed,susp)));var card=Put(m,"15010",Zone.Hand);
            Check(m.Cards[susp].AttachedTo==m.Player.IdentityId&&e.Cost(m,card)==5,"Magical Suspension: Speed costs 5");
            var c=Start();k.Put(c,"15025",Zone.EncounterDeck);var manip=k.Put(c,"15027",Zone.Resolving);c=Settle(Run(c,new Effect(EffectKind.WhenRevealed,manip)));
            Check(c.Zones[Zone.Minions].Any(x=>c.Cards[x].DefinitionId=="15025"),"Chaos Manipulation: Luminous engaged with you");
        });
        Test("Scarlet Witch plays to a result with every deck and against several villains (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var setups=e.Catalog.Decks.Values.Where(d=>d.Identity=="scarlet-witch").Select(d=>new GameSetup("scarlet-witch",d.Id,"rhino","standard",["bomb_scare"]))
                .Concat([new GameSetup("scarlet-witch","scarlet-witch-justice","kang","expert",["temporal"]),new GameSetup("scarlet-witch","scarlet-witch-justice","red-skull","standard",["hydra_assault","hydra_patrol"]),
                    new GameSetup("scarlet-witch","scarlet-witch-justice","zola","expert",["under_attack"]),new GameSetup("quicksilver","quicksilver-protection","wrecking-crew","standard",[])]);
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c7.6-fuzz-failures");
                    Check(result.Passed,$"{setup.Deck} vs {setup.Scenario} seed {seed}: {result.Failure}");
                }
        });
    }
}
