using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C11.6: Vision. Rules: his cards, the rulesheet (additional forms, Alliance), RR v1.8 (Permanent, Defense, Stalwart, the
// FAQ's constant damage reduction before a tough status card), and the FFG rulings recorded in docs/rules/rulings.md (the
// mass form's setup, Intangible, Solar Beam, Just Passing Through, Phase Disruption, Defiance, Flow Like Water, Machine Man).
static class VisionChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C11.6 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Vis(params SeatSetup[] seats)=>new("vision","vision-protection","rhino","standard",["bomb_scare"],Seats:seats.Length>0?[.. seats]:null);
        string MassForm(GameState s)=>s.Zones[Zone.Upgrades].First(c=>s.Cards[c].DefinitionId is "26002a" or "26002b");
        void Flip(GameState s){var f=MassForm(s);s.Cards[f]=s.Cards[f] with {DefinitionId=s.Cards[f].DefinitionId=="26002a"?"26002b":"26002a"};}
        GameState Start(bool hero=true,bool dense=false){var s=k.Start(Vis(),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;if(dense)Flip(s);return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        string? Pick(GameState x,string take)=>x.Decision!.Options.FirstOrDefault(o=>o.Value==take||o.Value.Contains(take,StringComparison.Ordinal)||o.Label.Contains(take,StringComparison.OrdinalIgnoreCase))?.Value;
        GameState Settle(GameState s,string? take=null,bool use=false)=>k.Settle(Fresh(s),choose:take is null?null:x=>Pick(x,take),useInterrupt:use);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string NewCard(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);if(zone is Zone.Upgrades or Zone.Supports or Zone.Allies)s.Cards[id].Ready=true;return id;}
        string Minion(GameState s,string code="01110"){var m=k.Put(s,code,Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;return m;}
        List<string> Res(GameState s,int n,string code="01089")=>Enumerable.Range(0,n).Select(_=>NewCard(s,code,Zone.Hand)).ToList();
        GameState PlayCard(GameState s,string id,string? target=null,string? take=null)
        {
            var res=Res(s,4);
            Check(e.CanPlay(s,id,out var why),s.Cards[id].DefinitionId+" playable: "+why);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Payment is {} p)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:res.Take(p.Cost).ToList()));
            return Settle(s,take);
        }
        GameState Play(GameState s,string code,string? target=null,string? take=null)=>PlayCard(s,NewCard(s,code,Zone.Hand),target,take);
        // The villain attacks with a known boost card (Hard to Keep Down: no boost icons; Explosion: 2).
        GameState VillainAttacks(GameState s,string boost="01104"){k.Top(s,Zone.EncounterDeck,boost);return Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));}
        // Step the attack to the next window (declaring `defender`), answering nothing.
        GameState ToWindow(GameState s,string defender="none")
        {
            for(var n=0;n<20;n++)
            {
                if(s.Acknowledgment is not null){s=k.Ack(Fresh(s));continue;}
                if(s.Activation?.AwaitingDefender==true){s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:defender,DecisionId:s.Activation.Id));continue;}
                return s;
            }
            return s;
        }
        GameState Use(GameState s,string id,params string[] pay)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:id,CardIds:pay.Length>0?[.. pay]:null,DecisionId:s.Window!.Id));
        GameState Pass(GameState s)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window!.Id));
        // Pass windows until one offers `id` (or none is left).
        GameState Until(GameState s,string id){for(var n=0;n<20&&s.Window is not null&&!e.InterruptOptions(s).Contains(id);n++)s=ToWindow(Pass(s));return s;}

        Test("his printed Protection starter (MarvelCDB 16198) is legal; the mass form starts in play Intangible, never in the deck, after the mulligan",()=>
        {
            var deck=e.Catalog.Decks["vision-protection"];
            Check(deck.MarvelCdbDeckId==16198&&DeckRules.Validate(e.Catalog,"vision","protection",deck.Cards) is {IsValid:true,Count:40},"40 cards and the mass form, legal");
            foreach(var seed in new uint[]{1,2,3,4,5})
            {
                var s=k.Start(Vis(),seed);
                Check(s.Zones[Zone.Upgrades].Count(c=>s.Cards[c].DefinitionId is "26002a" or "26002b")==1&&s.Cards[MassForm(s)].DefinitionId=="26002a","Intangible side faceup");
                Check(s.Zones[Zone.Hand].Count+s.Zones[Zone.PlayerDeck].Count==40&&!s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.Hand]).Any(c=>s.Cards[c].DefinitionId.StartsWith("26002")),"Not in the deck or hand");
                Check(s.Zones[Zone.Hand].Count==5&&e.Value(s,s.Player.IdentityId,Stat.HandSize)==6,"Five opening cards, then Intangible raises hand size to six");
            }
        });
        Test("Density Manipulation flips the mass form once per round, without the turn's change of form; Dense: +2 ATK and DEF, draws 1; the alter-ego's REC and hand size follow the form",()=>
        {
            var s=Start();var f=MassForm(s);var me=s.Player.IdentityId;
            Check(e.Value(s,me,Stat.Attack)==0&&e.Value(s,me,Stat.Defense)==0,"Intangible: ATK 0, DEF 0");
            Check(e.CanUseAbility(s,me),"Density Manipulation offered");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,me));
            Check(s.Cards[f].DefinitionId=="26002b"&&s.Window?.Kind==WindowKind.FormChanged&&e.InterruptOptions(s).Contains(f),"Dense, its draw offered");
            s=Settle(s,use:true);
            Check(s.Zones[Zone.Hand].Count==1&&e.Value(s,me,Stat.Attack)==2&&e.Value(s,me,Stat.Defense)==2,"Drew 1; ATK 2, DEF 2");
            Check(!e.CanUseAbility(s,me),"Once per round");
            var x=k.Start(Vis(),7);x.Cards[x.Player.IdentityId].Ready=true;x=Apply(x,new(CommandKind.ChangeForm,x.Player.Id));x.TurnUses.Remove("change-form");
            x=Settle(Apply(x,new(CommandKind.UseAbility,x.Player.Id,x.Player.IdentityId)));
            Check(GameEngine.CanChangeForm(x),"Flipping the mass form does not use the turn's change of form");
            x=Settle(Apply(x,new(CommandKind.ChangeForm,x.Player.Id)));
            Check(e.Value(x,me,Stat.Recovery)==5&&e.Value(x,me,Stat.HandSize)==5&&e.Value(x,me,Stat.Attack)==0,"Dense alter-ego: REC 3 + 2, hand size 5; no ATK bonus outside hero form");
            var r=Fresh(s);Check(r.Cards[f].DefinitionId=="26002b"&&e.Checkpoint(r)==e.Checkpoint(s),"A checkpoint keeps the Dense side faceup");
        });
        Test("Intangible: Vision cannot attack or defend (no basic attack, no attack or Defense card in an attack), and takes 2 less from each attack, keeping a tough card",()=>
        {
            var s=Start();var me=s.Player.IdentityId;
            Check(!GameEngine.CanAttack(s)&&!e.LegalActions(s).Any(a=>a.Kind==CommandKind.Attack),"No basic attack");
            k.Reject(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));
            var up=NewCard(s,"01054",Zone.Hand);Res(s,3);Check(!e.CanPlay(s,up,out _),"No attack event (Uppercut)");
            var grenade=NewCard(s,"17023",Zone.Upgrades);Check(!e.CanUseAbility(s,grenade),"No (attack) ability of an upgrade (Pulse Grenade)");
            Flip(s);Check(e.CanUseAbility(s,grenade)&&e.CanPlay(s,up,out _),"Dense: both available");
            var a=Start();var step=NewCard(a,"26019",Zone.Hand);Res(a,1);a.Player.Status.Tough=1;var hp=a.Player.Health;
            a=VillainAttacks(a);while(a.Acknowledgment is not null)a=k.Ack(Fresh(a));
            Check(a.Activation is not null&&!e.Defenders(a).Contains(me),"Not a defender");
            a=ToWindow(a);
            Check(a.Window is null||!e.InterruptOptions(a).Contains(step),"Side Step is not offered during the attack");
            a=Settle(a);
            Check(a.Player.Health==hp&&a.Player.Status.Tough==1&&a.Zones[Zone.Hand].Contains(step),"2 damage reduced to 0; the tough card is kept (RR v1.8 FAQ)");
            var d=Start(dense:true);d.Player.Status.Tough=1;hp=d.Player.Health;d=Settle(VillainAttacks(d));
            Check(d.Player.Status.Tough==0&&d.Player.Health==hp,"Dense: the tough card absorbs the attack");
        });
        Test("Corrupted Programming blanks the mass form's text box, not its keywords; Vision removes it in alter-ego form",()=>
        {
            var s=Start();var ob=k.Put(s,"26028",Zone.Supports);var me=s.Player.IdentityId;
            Check(GameEngine.CanAttack(s),"Blank Intangible: Vision can attack");
            var hp=s.Player.Health;s=Settle(VillainAttacks(s));Check(s.Player.Health==hp-2,"and takes the full 2");
            var d=Start(dense:true);k.Put(d,"26028",Zone.Supports);var viv=NewCard(d,"26003",Zone.Allies);
            Check(e.Value(d,me,Stat.Attack)==0&&e.Value(d,viv,Stat.Attack)==3,"Blank Dense: no +2 ATK; Vivian still reads Dense mass form");
            var a=Start(false);var r=k.Top(a,Zone.EncounterDeck,"26028");a=Settle(Run(a,new Effect(EffectKind.RevealCard,r)));
            Check(a.Zones[Zone.Supports].Contains(r),"Revealed: it stays in his play area");
            Check(e.CanUseAbility(a,r),"Alter-Ego Action offered");
            a=Apply(a,new(CommandKind.UseAbility,a.Player.Id,r));
            Check(a.Cards[r].Zone==Zone.Removed&&!a.Cards[a.Player.IdentityId].Ready,"Removed from the game; Vision exhausted");
        });
        Test("Solar Beam resolves the ability of his form (ruling, October 18, 2024); Superdense Strike (piercing) and Mass Increase only in Dense, Just Passing Through and Phase Disruption only in Intangible",()=>
        {
            var d=Start(dense:true);var vh=d.Villain.Health;d=Play(d,"26008",d.Villain.CardId);Check(d.Villain.Health==vh-7,"Dense: 7 damage");
            var i=Start();i.MainScheme.Threat=10;var sb=NewCard(i,"26008",Zone.Hand);
            Check(e.PlayTargets(i,sb).Contains(i.MainScheme.CardId)&&!e.PlayTargets(i,sb).Contains(i.Villain.CardId),"Intangible: a scheme, not an enemy");
            i=PlayCard(i,sb,i.MainScheme.CardId);Check(i.MainScheme.Threat==5,"Intangible: 5 threat");
            var p=Start(dense:true);p.Villain.Status.Tough=1;vh=p.Villain.Health;p=Play(p,"26009",p.Villain.CardId);
            Check(p.Villain.Health==vh-5&&p.Villain.Status.Tough==0,"Superdense Strike pierces the villain's tough card");
            var no=Start();Res(no,3);Check(!e.CanPlay(no,NewCard(no,"26009",Zone.Hand),out _),"Superdense Strike: not in Intangible");
            var j=Start();j.MainScheme.Threat=10;var crowd=k.Put(j,"01108",Zone.SideSchemes);j.Cards[crowd].Counters["threat"]=2;Minion(j,"16132");
            var jpt=NewCard(j,"26010",Zone.Hand);var fj=NewCard(j,"01060",Zone.Hand);
            Check(!e.PlayTargets(j,fj).Contains(j.MainScheme.CardId),"For Justice!: crisis and patrol keep the main scheme out");
            Check(e.PlayTargets(j,jpt).Contains(j.MainScheme.CardId),"Just Passing Through ignores both");
            j=PlayCard(j,jpt,j.MainScheme.CardId);Check(j.MainScheme.Threat==7,"3 threat removed");
            var jd=Start(dense:true);jd.Player.Status.Confused=1;Res(jd,2);Check(!e.CanPlay(jd,NewCard(jd,"26010",Zone.Hand),out _),"Not in Dense, even to remove confused (ruling, April 17, 2025)");
            var ph=Start();var horn=k.Put(ph,"01100",Zone.Attachments);ph.Cards[horn].AttachedTo=ph.Villain.CardId;
            ph=Play(ph,"26011",ph.Villain.CardId,horn);
            Check(ph.Villain.Status.Confused==1&&ph.Cards[horn].Zone==Zone.EncounterDiscard,"Phase Disruption: villain confused, Enhanced Ivory Horn discarded");
            var pm=Start();var m=Minion(pm);pm=Play(pm,"26011",m);Check(pm.Cards[m].Status.Confused==1,"Without an attachment: still confuses (ruling, July 2022)");
            var mi=Start(dense:true);var inc=NewCard(mi,"26012",Zone.Hand);Res(mi,1);var hp=mi.Player.Health;
            mi=ToWindow(VillainAttacks(mi,"01111"),mi.Player.IdentityId);
            Check(mi.Window?.Kind==WindowKind.HeroDefending&&e.InterruptOptions(mi).Contains(inc),"Mass Increase offered as Vision defends");
            mi=Settle(Use(mi,inc,mi.Zones[Zone.Hand].First(c=>c!=inc)));
            Check(mi.Player.Health==hp&&mi.Villain.Status.Stunned==1,"4 against DEF 2: all prevented; Rhino stunned after the attack");
        });
        Test("Vision's Cape, Solar Gem, Vivian, 616 Hickory Branch Lane and Density Control",()=>
        {
            var s=Start(dense:true);var me=s.Player.IdentityId;NewCard(s,"26006",Zone.Upgrades);
            Check(e.HasKeyword(s,me,Keyword.Retaliate)&&!e.HasKeyword(s,me,Keyword.Stalwart),"Dense: retaliate 1");
            var t=Start();NewCard(t,"26006",Zone.Upgrades);t.Player.Status.Stunned=1;t=Run(t);
            Check(e.HasKeyword(t,t.Player.IdentityId,Keyword.Stalwart)&&t.Player.Status.Stunned==0,"Intangible: stalwart, stunned removed");
            var g=Start();var gem=NewCard(g,"26005",Zone.Upgrades);
            Check(e.HasTrait(g,g.Player.IdentityId,"Aerial")&&e.ResourceAbilities(g).Any(r=>r.Id==gem&&r.Symbol=="Wild"),"Solar Gem: Aerial, a wild resource");
            var v=Start();var viv=NewCard(v,"26003",Zone.Allies);Check(e.Value(v,viv,Stat.Thwart)==3&&e.Value(v,viv,Stat.Attack)==1,"Vivian in Intangible: THW 3");
            Flip(v);Check(e.Value(v,viv,Stat.Thwart)==1&&e.Value(v,viv,Stat.Attack)==3,"Vivian in Dense: ATK 3");
            var h=Start(false);var lane=NewCard(h,"26004",Zone.Supports);var joc=k.Put(h,"26013",Zone.PlayerDiscard);
            h=Settle(Apply(h,new(CommandKind.UseAbility,h.Player.Id,lane)),joc);
            Check(h.Zones[Zone.Hand].Contains(joc)&&!h.Cards[lane].Ready,"616 Hickory Branch Lane: an Android ally from the discard pile");
            var c=Start();var dc=NewCard(c,"26007",Zone.Upgrades);var beam=NewCard(c,"26008",Zone.PlayerDiscard);
            c=Apply(c,new(CommandKind.UseAbility,c.Player.Id,c.Player.IdentityId));
            Check(c.Window?.Kind==WindowKind.FormChanged&&e.InterruptOptions(c).Contains(dc),"Density Control offered after changing mass form");
            c=Settle(Use(c,dc),beam);
            Check(c.Zones[Zone.Hand].Contains(beam)&&c.Cards[dc].Zone==Zone.PlayerDiscard,"Solar Beam back in hand; Density Control discarded");
        });
        Test("Jocasta holds a Defense event facedown, played from beneath her in an attack's damage window",()=>
        {
            var s=Start(dense:true);var step=NewCard(s,"26019",Zone.PlayerDiscard);s=Play(s,"26013",take:"attach");s=Settle(s,step);
            var joc=s.Zones[Zone.Allies].First(c=>s.Cards[c].DefinitionId=="26013");
            Check(s.Cards[step].Zone==Zone.Captured&&s.Cards[step].AttachedTo==joc,"Side Step attached facedown");
            var r=NewCard(s,"01089",Zone.Hand);var hp=s.Player.Health;
            s=Until(ToWindow(VillainAttacks(s,"01111")),step);
            Check(s.Window?.Kind==WindowKind.AttackDamage&&e.InterruptOptions(s).Contains(step),"Offered from beneath Jocasta");
            s=Settle(Use(s,step,r));
            Check(s.Player.Health==hp-1&&s.Cards[step].Zone==Zone.PlayerDiscard&&s.Cards[step].AttachedTo is null,"4 damage, 3 prevented; Side Step in the discard pile");
        });
        Test("Protector (once per round, [mental]), Victor Mancha (1 less per attack) and Flow Like Water (only in an attack: ruling, June 24, 2022)",()=>
        {
            var s=Start();var pro=NewCard(s,"26014",Zone.Allies);var m1=NewCard(s,"01089",Zone.Hand);
            s=ToWindow(VillainAttacks(s),pro);s=Until(s,pro);
            Check(s.Window?.Kind==WindowKind.AttackDamage&&e.InterruptOptions(s).Contains(pro),"Protector's interrupt offered");
            s=Settle(Use(s,pro,m1));Check(s.Cards[pro].Damage==1,"2 damage reduced to 1");
            s.Cards[pro].Ready=true;NewCard(s,"01089",Zone.Hand);s=ToWindow(VillainAttacks(s),pro);
            Check(s.Window is null||!e.InterruptOptions(s).Contains(pro),"Not again this round");
            var w=Start();var vic=NewCard(w,"26015",Zone.Allies);w=k.Settle(Fresh(VillainAttacks(w,"01111")),defender:vic);
            Check(w.Cards[vic].Damage==3,"Victor Mancha takes 3 of 4");
            var f=Start(dense:true);var flow=NewCard(f,"26016",Zone.Upgrades);var step=NewCard(f,"26019",Zone.Hand);var r=NewCard(f,"01089",Zone.Hand);var vh=f.Villain.Health;
            f=Until(ToWindow(VillainAttacks(f)),step);f=Use(f,step,r);
            for(var n=0;n<10&&!(f.Window is {Kind:WindowKind.EventPlayed});n++)f=f.Acknowledgment is not null?k.Ack(Fresh(f)):f.Window is not null?Pass(f):f;
            Check(f.Window?.Kind==WindowKind.EventPlayed&&e.InterruptOptions(f).Contains(flow),"Flow Like Water offered after Side Step");
            f=Settle(Use(f,flow));Check(f.Villain.Health==vh-1,"1 damage to the attacking villain");
        });
        Test("Defiance discards a boost card before it is turned faceup, against an attack on you only (ruling, March 15, 2024)",()=>
        {
            var s=Start(dense:true);var def=NewCard(s,"26018",Zone.Hand);var hp=s.Player.Health;
            s=ToWindow(VillainAttacks(s,"01111"));
            Check(s.Window?.Kind==WindowKind.BoostTurning&&e.InterruptOptions(s).Contains(def),"Offered before the boost card is turned faceup");
            var boost=s.Window!.SourceId;s=Settle(Use(s,def));
            Check(s.Player.Health==hp-2&&s.Cards[boost].Zone==Zone.EncounterDiscard,"Rhino's 2 ATK, no boost icons; the boost card discarded");
            var n=Start(dense:true);hp=n.Player.Health;n=Settle(VillainAttacks(n,"01111"));Check(n.Player.Health==hp-4,"Without it: 2 + 2 boost");
            var a=Start(dense:true);def=NewCard(a,"26018",Zone.Hand);var viv=NewCard(a,"26003",Zone.Allies);
            a=ToWindow(VillainAttacks(a,"01111"),viv);Check(a.Window is null||!e.InterruptOptions(a).Contains(def),"Not while an ally defends");
            var vm=Start(dense:true);def=NewCard(vm,"26018",Zone.Hand);var pile=Minion(vm,"24067");hp=vm.Player.Health;k.Top(vm,Zone.EncounterDeck,"01111");
            vm=ToWindow(Run(vm,new Effect(EffectKind.Activate,pile,Detail:"attack")));
            Check(vm.Window?.Kind==WindowKind.BoostTurning&&e.InterruptOptions(vm).Contains(def),"A villainous minion's boost card too (Piledriver)");
            vm=Settle(Use(vm,def));Check(vm.Player.Health==hp-2,"Piledriver's 2 ATK, no boost icons");
            var i=Start();def=NewCard(i,"26018",Zone.Hand);i=ToWindow(VillainAttacks(i,"01111"));Check(i.Window is null||!e.InterruptOptions(i).Contains(def),"Not in Intangible: Vision cannot defend");
        });
        Test("Machine Man spends up to 3 resources for +1 ATK or THW each, for that use only; cancelling the payment leaves him unused",()=>
        {
            var s=Start();var mm=NewCard(s,"26022",Zone.Allies);var res=Res(s,3);var vh=s.Villain.Health;
            s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,mm,s.Villain.CardId));
            Check(s.Decision?.Options.Count==4,"Spend none to 3");
            s=k.Choose(Fresh(s),"spend:2");Check(s.Payment is {Cost:2,Ability:true},"Pay 2");
            s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:mm,TargetId:s.Villain.CardId,CardIds:res.Take(1).ToList())));
            Check(s.Villain.Health==vh-3&&!s.Cards[mm].Ready&&s.Cards[mm].Damage==1,"ATK 1 + 2; exhausted, consequential damage");
            Check(e.Value(s,mm,Stat.Attack)==1,"The bonus is gone after the use");
            var t=Start();mm=NewCard(t,"26022",Zone.Allies);res=Res(t,3);t.MainScheme.Threat=10;
            t=k.Choose(Apply(t,new(CommandKind.AllyThwart,t.Player.Id,mm,t.MainScheme.CardId)),"spend:3");
            t=Settle(Apply(t,new(CommandKind.PlayCard,t.Player.Id,SourceId:mm,TargetId:t.MainScheme.CardId,CardIds:res.Take(2).ToList())));
            Check(t.MainScheme.Threat==6,"THW 1 + 3 (two Genius cards: the 3 chosen, not 4)");
            var z=Start();mm=NewCard(z,"26022",Zone.Allies);Res(z,1);vh=z.Villain.Health;z=Settle(k.Choose(Apply(z,new(CommandKind.AllyAttack,z.Player.Id,mm,z.Villain.CardId)),"spend:0"));
            Check(z.Villain.Health==vh-1,"Spend none: ATK 1");
            var c=Start();mm=NewCard(c,"26022",Zone.Allies);Res(c,2);vh=c.Villain.Health;
            c=Apply(k.Choose(Apply(c,new(CommandKind.AllyAttack,c.Player.Id,mm,c.Villain.CardId)),"spend:1"),new(CommandKind.CancelPayment,c.Player.Id));
            Check(c.Cards[mm].Ready&&c.Villain.Health==vh&&c.Payment is null,"Cancelled: not used");
            var x=Start();mm=NewCard(x,"26022",Zone.Allies);vh=x.Villain.Health;x=Settle(Apply(x,new(CommandKind.AllyAttack,x.Player.Id,mm,x.Villain.CardId)));
            Check(x.Villain.Health==vh-1,"No resources: no choice, ATK 1");
        });
        Test("Reboot, Meditation, Chance Encounter, Assault Training and the reprints",()=>
        {
            var s=Start();var me=s.Player.IdentityId;Exhaust(s,me);s.Player.Health-=2;var hp=s.Player.Health;s=Play(s,"26024",me);
            Check(s.Cards[me].Ready&&s.Player.Health==hp+1,"Reboot: Vision readied and healed 1");
            var a=Start();var viv=NewCard(a,"26003",Zone.Allies);Exhaust(a,viv);a.Cards[viv].Damage=1;var mock=NewCard(a,"01083",Zone.Allies);
            var rb=NewCard(a,"26024",Zone.Hand);Check(!e.PlayTargets(a,rb).Contains(mock),"Not a non-Android ally");
            a=PlayCard(a,rb,viv);Check(a.Cards[viv].Ready&&a.Cards[viv].Damage==0,"Vivian readied and healed");
            var m=Start(false);var pro=NewCard(m,"26014",Zone.Hand);var one=NewCard(m,"01089",Zone.Hand);var med=NewCard(m,"26036",Zone.Hand);
            Check(e.CanPlay(m,med,out var why),"Meditation playable: "+why);
            m=Apply(m,new(CommandKind.InitiatePlay,m.Player.Id,SourceId:med));if(m.Payment is not null)m=Apply(m,new(CommandKind.PlayCard,m.Player.Id,SourceId:med,CardIds:[]));m=Settle(m,pro);
            Check(m.Payment is {Cost:1} p&&p.CardId==pro&&!m.Cards[m.Player.IdentityId].Ready,"Protector for 4 - 3; the alter-ego exhausted");
            m=Settle(Apply(m,new(CommandKind.PlayCard,m.Player.Id,SourceId:pro,CardIds:[one])));Check(m.Zones[Zone.Allies].Contains(pro),"Protector in play");
            var c=Start();var side=k.Put(c,"01108",Zone.SideSchemes);c.Cards[side].Counters["threat"]=2;var ally=k.Put(c,"26015",Zone.PlayerDeck);
            var ce=NewCard(c,"26034",Zone.Hand);c=PlayCard(c,ce,side);Check(c.Cards[ce].AttachedTo==side,"Attached to the side scheme");
            Check(!e.PlayTargets(c,NewCard(c,"26034",Zone.Hand)).Contains(side),"Max 1 per scheme");
            c=Run(c,new Effect(EffectKind.RemoveThreat,c.Player.IdentityId,side,2));
            c=k.Settle(Fresh(c),choose:x=>x.Decision!.Options.FirstOrDefault(o=>x.Cards.TryGetValue(o.Value,out var card)&&card.DefinitionId=="26015")?.Value??x.Decision.Options.FirstOrDefault(o=>o.Value!="pass")?.Value);
            Check(c.Zones[Zone.Hand].Any(h=>c.Cards[h].DefinitionId=="26015")&&c.Cards[ce].Zone==Zone.PlayerDiscard,"Defeated: Victor Mancha found; Chance Encounter discarded");
            var t=Start(false);var at=NewCard(t,"26033",Zone.Hand);t=PlayCard(t,at);var up=NewCard(t,"01054",Zone.PlayerDiscard);
            t=Settle(Apply(t,new(CommandKind.UseAbility,t.Player.Id,at)),up);Check(t.Zones[Zone.PlayerDeck].Contains(up)&&t.Cards[at].Counters["training"]==1,"Assault Training shuffles an Aggression event in");
            foreach(var (code,original) in new[]{("26017","01082"),("26019","14015"),("26020","01078"),("26021","21064"),("26023","01091")})
                Check(e.Catalog.Supported.Contains(code)&&GameEngine.ScriptedDefinitionIds.Contains(code)&&e.Catalog.Definitions[code].Name==e.Catalog.Definitions[original].Name,code+" shares "+original+"'s script");
        });
        Test("Joining Forces (Alliance): another seat helps pay; the group puts an Avenger and a Guardian ally into play from their hands, each under its owner's control",()=>
        {
            var s=e.Create("two",7,setup:Vis(new SeatSetup("star-lord","star-lord-leadership")));
            for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));s=k.Settle(s);
            if(s.Player.Form!=Form.Hero)s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));k.ClearHand(s);var other=1-s.CurrentPlayer;
            var jf=NewCard(s,"26035",Zone.Hand);var joc=NewCard(s,"26013",Zone.Hand);var mine=Res(s,1);
            var theirs=AsPlayer(s,other,()=>{var ids=new List<string>();foreach(var code in new[]{"16019","01089","01089"}){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,Zone.Hand);s.Zones[Zone.Hand].Add(id);ids.Add(id);}return ids;});
            var rocket=theirs[0];
            Check(e.CanPlay(s,jf,out var why),"Playable with help: "+why);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:jf));
            s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:jf,CardIds:[mine[0],theirs[1]]));
            Check(s.Decision is {} d&&d.Options.Any(o=>o.Value==joc),"An Avenger ally offered");
            s=k.Choose(Fresh(s),joc);Check(s.Decision is {} g&&g.Options.Any(o=>o.Value==rocket),"A Guardian ally from the other hand offered");
            s=k.Settle(k.Choose(Fresh(s),rocket));
            Check(s.Zones[Zone.Allies].Contains(joc)&&s.ZonesOf(other)[Zone.Allies].Contains(rocket),"Jocasta in Vision's play area; Rocket in Star-Lord's");
        });
        Test("Encounter-owned card on top of a player deck keeps its owner as a Drone", () =>
        {
            var s=Start();
            var card=k.Top(s,Zone.PlayerDeck,"01106");
            var environment=k.Find(s,"26031");
            var scheme=k.Top(s,Zone.EncounterDeck,"26030");
            s=Settle(Run(s,new Effect(EffectKind.RevealCard,scheme)));
            s=e.Restore(e.Checkpoint(s));
            Check(s.Cards[card].FacedownSourceId==environment && s.Cards[card].OwnerId=="encounter","Drone role and owner");
            Flip(s);
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:card)));
            Check(s.Cards[card].Zone==Zone.EncounterDiscard && s.Cards[card].FacedownSourceId==null,"Original discard pile");
        });
        Test("his nemesis set: Ultron makes a Drone from your deck as he attacks; Ultron Unleashed brings Ultron Drones; Relentless Android; a defeated Drone goes to its owner's discard pile",()=>
        {
            var s=Start();var deck=s.Zones[Zone.PlayerDeck].Count;var ul=k.Top(s,Zone.EncounterDeck,"26030");var drones=k.Find(s,"26031");
            Check(s.Cards[drones].Zone==Zone.SetAside,"The nemesis set's Ultron Drones starts set aside");
            s=Settle(Run(s,new Effect(EffectKind.RevealCard,ul)));
            Check(s.Zones[Zone.Environments].Contains(drones)&&s.Zones[Zone.SideSchemes].Contains(ul),"Ultron Drones in play from the set-aside area");
            var drone=s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].FacedownSourceId==drones);
            Check(drone is not null&&s.Zones[Zone.PlayerDeck].Count==deck-1&&e.Definition(s,drone).Name=="Drone"&&e.Value(s,drone,Stat.Attack)==1,"A facedown Drone from the top of the deck");
            var top=s.Zones[Zone.PlayerDeck][0];var ultron=Minion(s,"26029");s.Cards[ultron].Status.Tough=0;
            s=Settle(Run(s,new Effect(EffectKind.Activate,ultron,Detail:"attack")));
            Check(s.Zones[Zone.Minions].Contains(top)&&s.Cards[top].FacedownSourceId is not null,"Ultron's attack made another Drone");
            var owner=s.Cards[drone!].OwnerId;Flip(s);s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:drone)));
            Check(s.Cards[drone!].Zone==Zone.PlayerDiscard&&owner==s.Player.Id,"The defeated Drone is in its owner's discard pile");
            var r=Start();k.Put(r,"26031",Zone.Environments);deck=r.Zones[Zone.PlayerDeck].Count;var ra=k.Top(r,Zone.EncounterDeck,"26032");r=Settle(Run(r,new Effect(EffectKind.RevealCard,ra)));
            Check(r.Zones[Zone.Minions].Count(c=>r.Cards[c].FacedownSourceId is not null)==2&&r.Zones[Zone.PlayerDeck].Count==deck-2,"Relentless Android: 2 Drones");
            var n=Start();Res(n,3);var hand=n.Zones[Zone.Hand].Count;ra=k.Top(n,Zone.EncounterDeck,"26032");n=Settle(Run(n,new Effect(EffectKind.RevealCard,ra)));
            Check(n.Zones[Zone.Hand].Count==hand-2&&!n.Zones[Zone.Minions].Any(c=>n.Cards[c].FacedownSourceId is not null),"Without Ultron Drones: 2 random discards");
            var u=k.Start(new GameSetup("vision","vision-protection","ultron","standard",["under_attack"]),3,true);k.Put(u,"26031",Zone.Environments);
            var core=u.Zones[Zone.Environments].Single(c=>u.Cards[c].DefinitionId=="01140");var un=k.Top(u,Zone.EncounterDeck,"26032");var made=u.Zones[Zone.Minions].Count;
            u=Settle(Run(u,new Effect(EffectKind.RevealCard,un)));
            Check(u.Zones[Zone.Minions].Count(c=>u.Cards[c].FacedownSourceId==core)>=2,"Against Ultron, with both environments: the Drones are made through the core set's (Upgraded Drones attaches to it)");
        });
        Test("Vision plays to a result; his pack's aspect and basic cards with Vision and War Machine (stress decks, fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Vis(),new GameSetup("vision","vision-protection","ultron","standard",["under_attack"]),new GameSetup("vision","vision-protection","klaw","expert",["masters_of_evil"]),
                new GameSetup("vision","vision-protection","risky-business","standard",["goblin_gimmicks"],Seats:[new("war-machine","war-machine-leadership")])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c11.6-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            foreach(var hero in new[]{"vision","war-machine"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="vision"&&(d.Aspect==aspect||d.Aspect=="basic")&&d.Type is not ("hero" or "alter_ego")&&d.SetCode!="vision").OrderBy(d=>d.Id).ToList();
                foreach(var d in pack)if(!cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))cards[d.Id]=d.Unique?1:d.DeckLimit;
                foreach(var d in e.Catalog.Definitions.Values.Where(d=>d.Aspect==aspect||d.Aspect=="basic").OrderBy(d=>d.Id))
                {
                    if(cards.Where(p=>!e.Catalog.Definitions[p.Key].Permanent).Sum(p=>p.Value)>=50)break;
                    if(cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))continue;
                    cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,50-cards.Where(p=>!e.Catalog.Definitions[p.Key].Permanent).Sum(p=>p.Value));
                    if(DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors.Any(error=>!error.StartsWith("A deck has ")))cards.Remove(d.Id);
                }
                Check(DeckRules.Validate(e.Catalog,hero,aspect,cards) is {IsValid:true,Count:50},hero+" "+aspect+" stress deck: "+string.Join("; ",DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors));
                Check(pack.All(d=>cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name)),"All pack cards for this aspect included");
                var setup=k.Setup(hero,"ultron") with {Deck="2000000261",DeckList=new("Vision pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c11.6-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
            var seen=new[]{"26002a","26002b","26008","26013","26018","26022","26036"};
            Check(seen.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Intangible, Dense, Solar Beam, Jocasta, Defiance, Machine Man and Meditation were seen: "+string.Join(",",seen.Where(c=>!coverage.DefinitionsSeen.ContainsKey(c))));
        });
    }
}
