using System.Text.Json;
using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class GreenGoblinChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C5.1 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(string scenario="risky-business",bool hero=true,string difficulty="standard")
        {var s=k.Start(new("spider-man","spider-man-justice-core",scenario,difficulty,["goblin_gimmicks"]),71,hero);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth=50;return s;}
        GameState Run(GameState s,params Effect[] effects)
        {s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Resolve staged effect",[]);return k.Ack(s);}
        GameState Settle(GameState s)=>k.Settle(e.Restore(e.Checkpoint(s)));
        GameState Reveal(GameState s,string code)
        {
            var id=s.Zones[Zone.EncounterDeck].FirstOrDefault(id=>s.Cards[id].DefinitionId==code)??k.Put(s,code,Zone.EncounterDeck);
            s=e.RevealEncounter(s,id);
            while(s.Acknowledgment is not null||s.Window is not null)
                s=s.Acknowledgment is not null?k.Ack(s):k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window!.Id));
            return s;
        }
        string Played(GameState s,string code)=>s.Cards.Values.First(c=>c.DefinitionId==code&&c.Zone is Zone.Attachments or Zone.SideSchemes or Zone.Minions).Id;
        string Env(GameState s)=>s.Zones[Zone.Environments].Single();
        GameState Flip(GameState s)=>Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,20)));
        void Stack(GameState s,params string[] codes)
        {
            foreach(var c in codes.Reverse())
            {var id=s.Zones[Zone.EncounterDeck].FirstOrDefault(id=>s.Cards[id].DefinitionId==c)??k.Put(s,c,Zone.EncounterDeck);s.Zones[Zone.EncounterDeck].Remove(id);s.Zones[Zone.EncounterDeck].Insert(0,id);}
        }
        GameState Choose(GameState s,string value)=>k.Choose(e.Restore(e.Checkpoint(s)),value);
        Test("Klaw scheme advancement suspends activation for Scorpion Quickstrike (fuzz seed 2)",()=>
        {
            var s=Start("klaw");s.MainScheme.Threat=s.MainScheme.Limit-1;Stack(s,"01186","02038");
            s=Settle(e.ActivateEnemy(s,s.Villain.CardId,false));
            Check(s.Cards[s.MainScheme.CardId].DefinitionId=="01117b"&&s.Zones[Zone.Minions].Any(id=>s.Cards[id].DefinitionId=="02038"),"Scorpion entered during stage advancement");
            Check(s.Player.Health==47&&s.Player.Status.Stunned==1&&s.Activation is null,"Nested attack and parent activation both completed");
        });
        Test("phase threat and its zero continuation complete a main scheme exactly once",()=>
        {
            foreach(var scenario in new[]{"ultron","klaw","risky-business"})
            {
                var s=Start(scenario);s.MainScheme.Threat=s.MainScheme.Limit-1;
                var next=s.Zones[Zone.MainSchemeDeck][0];
                s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.MainScheme.CardId,s.MainScheme.CardId,1,Detail:"phase-start")));
                Check(s.MainScheme.CardId==next&&s.Result=="InProgress","One advancement despite zero-threat follow-up");
            }
        });
        Test("Goblin Nation entering as a boost increases the current attack",()=>
        {
            var s=Start("mutagen-formula");Stack(s,"02027");var hp=s.Player.Health;
            s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));
            Check(s.Player.Health==hp-3&&s.Zones[Zone.SideSchemes].Any(id=>s.Cards[id].DefinitionId=="02027"),"Constant ATK modifier applies during the attack");
        });
        Test("physical recipes and both difficulty setups exclude duplicate faces",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"})
            {
                var s=Start(difficulty:difficulty);Check(s.Cards.Values.Count(c=>e.Definition(s,c.Id).Type=="environment")==1,"One physical environment");
                Check(s.Cards[Env(s)].DefinitionId=="02006a"&&s.Cards[Env(s)].Counters["infamy"]==2,"Criminal Enterprise setup");
                Check(e.Definition(s,s.Villain.CardId).Stage==(difficulty=="standard"?"I":"II"),"Initial stage");
                var m=Start("mutagen-formula",difficulty:difficulty);Check(m.Zones[Zone.Minions].Count==1&&m.Cards[m.Zones[Zone.Minions][0]].DefinitionId=="02024","Setup Thrall");
                Check(m.Zones[Zone.DealtEncounter].Count==(difficulty=="expert"?2:0),"Expert opening encounter cards");
            }
        });
        Test("Norman attack replacement respects stun and does not spend boosts (RR Norman FAQ)",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"})
            {
                var s=Start(difficulty:difficulty);var deck=s.Zones[Zone.EncounterDeck].Count;s.Villain.Status.Stunned=1;
                s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.Cards[Env(s)].Counters["infamy"]==2&&s.Villain.Status.Stunned==0,"Stun first");
                s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.Cards[Env(s)].Counters["infamy"]==(difficulty=="standard"?3:4)&&s.Zones[Zone.EncounterDeck].Count==deck,"Replacement instead of activation");
            }
        });
        Test("Norman damage replacement, Tough, flip identity and indirect allocation caps (RR Flip/Indirect Damage)",()=>
        {
            var s=Start();var villain=s.Villain.CardId;var env=Env(s);s.Villain.Status.Tough=1;
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,villain,9)));Check(s.Cards[env].Counters["infamy"]==2&&s.Villain.Status.Tough==0,"Tough before forced interrupt");
            var ally=k.Put(s,"01083",Zone.Allies);s.Cards[ally].Damage=2;s.Cards[ally].Status.Tough=1;
            s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,villain,9));
            Check(s.Decision?.IndirectAmount==3&&s.Villain.CardId==villain&&Env(s)==env&&s.Villain.Health==14,"Physical identity and no overflow damage");
            Check(s.Cards[env].Counters["madness"]==2&&e.IndirectDamageTargets(s)[ally]==1,"Flip counters and Tough cap");
            Command Allocation(string json)=>new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:json);
            k.Reject(s,Allocation(JsonSerializer.Serialize(new Dictionary<string,int>{{ally,3}})));
            k.Reject(s,Allocation("{}"));k.Reject(s,Allocation("{\"unknown\":3}"));k.Reject(s,Allocation("{\""+ally+"\":1,\""+ally+"\":2}"));
            var command=Allocation(JsonSerializer.Serialize(new Dictionary<string,int>{{ally,1},{s.Player.IdentityId,2}}));
            var direct=k.Apply(s,command);var resumed=k.Apply(e.Restore(e.Checkpoint(s)),command);
            Check(e.Checkpoint(direct)==e.Checkpoint(resumed)&&direct.Player.Health==48&&direct.Cards[ally].Damage==2&&direct.Cards[ally].Status.Tough==0,"Allocation is checkpointed and Tough prevents assigned packet");
        });
        Test("Goblin scheme replacement, confused priority, reverse flip and boost-time ATK (RR Green Goblin FAQ)",()=>
        {
            var s=Flip(Start());var env=Env(s);s.Villain.Status.Confused=1;
            s=Settle(e.ActivateEnemy(s,s.Villain.CardId,false));Check(s.Cards[env].Counters["madness"]==2,"Confused before replacement");
            s.Cards[env].Counters["madness"]=1;Stack(s,"02008");var hp=s.Player.Health;
            s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));
            Check(s.Cards[s.Villain.CardId].DefinitionId=="02001a"&&s.Player.Health==hp-e.Catalog.Definitions["02008"].Boost,"Boost flip recalculates base ATK without replacing underway attack");
            s=Flip(s);s.Cards[Env(s)].Counters["madness"]=1;s=Settle(e.ActivateEnemy(s,s.Villain.CardId,false));
            Check(s.Cards[Env(s)].DefinitionId=="02006a"&&s.Cards[Env(s)].Counters["infamy"]==2,"Scheme flips to Norman");
        });
        Test("Risky stage advance keeps face and statuses; III reveal is direct damage; final stage wins",()=>
        {
            var s=Flip(Start(difficulty:"expert"));s.Villain.Status.Confused=1;var hp=s.Player.Health;
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,99)));
            Check(s.Cards[s.Villain.CardId].DefinitionId=="02003b"&&s.Villain.Status.Confused==1&&s.Player.Health==hp-4,"Same face, status and III reveal");
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,99)));Check(s.Result=="Victory","Final stage victory");
        });
        Test("Risky I reveal affects hero only, II both forms, and zero damage cannot flip",()=>
        {
            foreach(var hero in new[]{false,true})foreach(var expert in new[]{false,true})
            {
                var s=Start(hero:hero,difficulty:expert?"expert":"standard");var hp=s.Player.Health;
                s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,0)));Check(s.Cards[Env(s)].Counters["infamy"]==2,"Zero does nothing");
                s=Flip(s);Check(s.Player.Health==hp-(expert?4:hero?3:0),"Form-dependent reveal: 3 at stage I (hero form), 4 at stage II as printed");
            }
        });
        Test("Hostile Takeover completes before advancement, then Corporate Acquisition loses",()=>
        {
            var s=Start();var deck=s.Zones[Zone.PlayerDeck].Count;
            s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.MainScheme.CardId,s.MainScheme.CardId,7)));
            Check(s.Cards[s.MainScheme.CardId].DefinitionId=="02005b"&&s.Cards[Env(s)].Counters["infamy"]==3&&s.Zones[Zone.PlayerDeck].Count==deck-3,"Completion effect before new stage");
            s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.MainScheme.CardId,s.MainScheme.CardId,10)));Check(s.Result=="Defeat","Final scheme defeat");
        });
        Test("Hired Gun offers infamy only on Norman; boost and infamy choices survive checkpoints",()=>
        {
            var s=Reveal(Start(),"02007");Check(s.Decision!.Options.Count==2,"Norman choices");s=Settle(Choose(s,"infamy"));Check(s.Cards[Env(s)].Counters["infamy"]==4,"Infamy choice");
            s=Reveal(Flip(Start()),"02007");Check(s.Decision!.Options.Count==1,"Goblin cannot place infamy");s=Settle(Choose(s,"boost"));Check(s.Zones[Zone.Boost].Count==1,"Facedown boost held");
            s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.Zones[Zone.Boost].Count==0,"Facedown boost used next activation");
        });
        foreach(var code in new[]{"02008","02009","02011","02012"})Test(code+" boost adds infamy or removes madness",()=>
        {
            var s=Start();s.Cards[Env(s)].Counters["infamy"]=5;
            // Force a scheme to reach the boost while Norman is faceup.
            Stack(s,code);s=Settle(e.ActivateEnemy(s,s.Villain.CardId,false));Check(s.Cards[Env(s)].Counters["infamy"]==6,"Boost infamy");
            s=Flip(Start());Stack(s,code);s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.Cards[Env(s)].Counters["madness"]==1,"Boost madness");
        });
        Test("Oscorp, Day's Work and Mad Genius distinguish faces and forms",()=>
        {
            var s=Settle(Reveal(Start(),"02010"));Check(s.Cards[Played(s,"02010")].Counters["threat"]==3,"Norman bonus");
            s=Settle(Reveal(Flip(Start()),"02010"));Check(s.Cards[Played(s,"02010")].Counters["threat"]==2,"Goblin base");
            s=Settle(Reveal(Start(),"02012"));Check(s.Cards[Env(s)].Counters["infamy"]==4,"Day's Work infamy");
            s=Settle(Reveal(Flip(Start()),"02012"));Check(s.Cards[Env(s)].DefinitionId=="02006a","Day's Work flip");
            s=Start();var deck=s.Zones[Zone.PlayerDeck].Count;s=Settle(Reveal(s,"02013"));Check(s.Zones[Zone.PlayerDeck].Count==deck-2,"Genius discard");
            s=Flip(Start());var hp=s.Player.Health;Stack(s,"01186");s=Settle(Reveal(s,"02013"));Check(s.Player.Health<hp,"Genius attack");
        });
        Test("Mutagen completion searches only without Goblins and Cloud escalation counts every Goblin enemy",()=>
        {
            var s=Start("mutagen-formula");foreach(var m in s.Zones[Zone.Minions].ToArray())Move(s,m,Zone.EncounterDiscard);
            Stack(s,"02023","01186","02024");s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.MainScheme.CardId,s.MainScheme.CardId,7)));
            Check(s.Zones[Zone.Minions].Count==1&&s.Cards[s.Zones[Zone.Minions][0]].DefinitionId=="02023","Only first discarded Goblin enters");
            Check(e.Value(s,s.MainScheme.CardId,Stat.EscalationThreat)==2,"Cloud counts villain plus Soldier");
        });
        Test("Mutagen villains add threat only after damaging identity and deal stage encounters",()=>
        {
            var s=Start("mutagen-formula");Stack(s,"01186");var threat=s.MainScheme.Threat;s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.MainScheme.Threat==threat+1,"Damage to identity");
            s.Villain.Status.Stunned=1;threat=s.MainScheme.Threat;s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.MainScheme.Threat==threat,"Stun no damage");
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,99)));Check(s.Zones[Zone.DealtEncounter].Count==2,"II deals two");
        });
        foreach(var code in new[]{"02019","02033","02020","02021","02034","02048","02049"})Test(code+" attachment target, resource cost, cancellation and removal",()=>
        {
            var s=Settle(Reveal(Start("mutagen-formula"),code));var id=Played(s,code);
            Check(s.Cards[id].AttachedTo==(code is "02048" or "02049"?s.Player.IdentityId:s.Villain.CardId),"Correct host");
            if(code=="02049"){s.Player.Form=Form.AlterEgo;s.Cards[s.Player.IdentityId]=s.Cards[s.Player.IdentityId] with {DefinitionId="01001b"};}
            var resources=code switch {"02019" or "02033"=>new[]{"01088"},"02020"=>new[]{"01089"},"02021" or "02034"=>new[]{"01090"},"02049"=>new[]{"01089"},_=>new[]{"01089","01090"}};
            var pay=resources.Select(c=>k.Put(s,c,Zone.Hand)).ToList();
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));Check(s.Payment is not null,"Payment opened");
            s=k.Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(s.Cards[id].Zone==Zone.Attachments,"Cancel preserves attachment");
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));k.Reject(s,new(CommandKind.PlayCard,s.Player.Id,id,CardIds:[]));
            s=Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,id,CardIds:pay)));Check(s.Cards[id].Zone==Zone.EncounterDiscard,"Paid removal");
        });
        Test("Gliders respect duplicate title across packs and printed HP ties",()=>
        {
            var s=Start("mutagen-formula");var a=k.Put(s,"02019",Zone.Attachments);s.Cards[a].AttachedTo=s.Villain.CardId;
            var first=k.Put(s,"02022",Zone.Minions);var second=k.Put(s,"02038",Zone.Minions);
            s=Reveal(s,"02033");Check(s.Decision!.Options.Select(o=>o.Value).ToHashSet().SetEquals([first,second]),"Equal highest printed HP choice");
            s=Settle(Choose(s,first));Check(s.Cards[Played(s,"02033")].AttachedTo==first,"Tied host choice");
        });
        Test("All Tied Up prevents all ready and form changes; Media Coverage repeats only revealed text",()=>
        {
            var s=Settle(Reveal(Start("mutagen-formula"),"02048"));s.Cards[s.Player.IdentityId].Ready=false;Operations.Ready(s,s.Player.IdentityId);
            Check(!s.Cards[s.Player.IdentityId].Ready&&!GameEngine.CanChangeForm(s),"Ready/form blocked");
            s=Settle(Run(s,new Effect(EffectKind.ReadyHero,s.Player.IdentityId)));Check(!s.Cards[s.Player.IdentityId].Ready,"Card effect ready blocked");
            s=Settle(Reveal(Start("mutagen-formula"),"02049"));s=Settle(Reveal(s,"02025"));Check(s.Player.Status.Stunned==1&&s.Player.Health==48,"Monster revealed text repeated without reinitializing status");
        });
        Test("Goblin Soldier defeat and boost entry, Thrall Guard, Monster stun branch",()=>
        {
            var s=Start("mutagen-formula");var m=k.Put(s,"02023",Zone.Minions);var hp=s.Player.Health;
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,m,9)));Check(s.Player.Health==hp-1,"Soldier defeat damage");
            foreach(var code in new[]{"02023","02024"}){s=Start("mutagen-formula");Stack(s,code);s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.Zones[Zone.Minions].Any(id=>s.Cards[id].DefinitionId==code),"Boost enters");}
            s=Settle(Reveal(Start("mutagen-formula"),"02025"));Check(s.Player.Status.Stunned==1,"Monster stun");s=Settle(Reveal(s,"02025"));Check(s.Player.Health==48,"Already stunned damage");
        });
        foreach(var code in new[]{"02022","02025"})Test(code+" boost shuffles back after attacks and schemes",()=>
        {
            foreach(var attack in new[]{true,false}){var s=Start("mutagen-formula");Stack(s,code);var id=k.Find(s,code);s=Settle(e.ActivateEnemy(s,s.Villain.CardId,attack));Check(s.Cards[id].Zone==Zone.EncounterDeck,"Boost shuffled");}
        });
        Test("Goblin Knight, Reinforcements, Nation and Overrun use Goblin counts and entry rules",()=>
        {
            var s=Start("mutagen-formula");var knight=k.Put(s,"02022",Zone.Minions);Stack(s,"02023");s=Settle(e.ActivateEnemy(s,knight,true));Check(s.Zones[Zone.Minions].Count==3,"Knight puts discarded Goblin");
            s=Settle(Reveal(s,"02026"));Check(s.Cards[Played(s,"02026")].Counters["threat"]==5,"Reinforcements count");
            s=Settle(Reveal(s,"02027"));Check(e.VillainAttack(s)==3,"Nation modifier");
            s=Settle(Reveal(s,"02028"));var overrun=Played(s,"02028");Stack(s,"02024","02023");s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,overrun,99)));Check(s.Zones[Zone.Minions].Count==5,"Overrun puts both");
        });
        Test("A side scheme defeat pending in the queue resolves once and skips a scheme whose threat returned",()=>
        {
            var s=Start("mutagen-formula");var overrun=k.Put(s,"02028",Zone.SideSchemes);s.Cards[overrun].Counters["threat"]=2;
            s=Settle(Run(s,new Effect(EffectKind.DefeatScheme,s.Player.IdentityId,overrun)));Check(s.Cards[overrun].Zone==Zone.SideSchemes,"Scheme with threat stays in play");
            s.Cards[overrun].Counters["threat"]=1;Stack(s,"02024","02023","01158");var minions=s.Zones[Zone.Minions].Count;
            s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,overrun,1),new Effect(EffectKind.DefeatScheme,s.Player.IdentityId,overrun)));
            Check(s.Cards[overrun].Zone==Zone.EncounterDiscard&&s.Zones[Zone.Minions].Count==minions+2&&s.Cards[s.Zones[Zone.EncounterDeck][0]].DefinitionId=="01158","Overrun resolved exactly once");
        });
        Test("insert: Norman's replaced attack is no attack; his ATK and Green Goblin's SCH cannot be modified",()=>
        {
            var s=Start();var bombs=k.Put(s,"02021",Zone.Attachments);s.Cards[bombs].AttachedTo=s.Villain.CardId;
            var nation=k.Put(s,"02027",Zone.SideSchemes);s.Cards[nation].Counters["threat"]=3;
            Check(e.VillainAttack(s)==0,"Norman has no attack value to modify");
            var infamy=s.Cards[Env(s)].Counters["infamy"];var hp=s.Player.Health;
            s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));
            Check(s.Cards[Env(s)].Counters["infamy"]==infamy+1&&s.Player.Health==hp&&s.Cards[bombs].Zone==Zone.Attachments,"Infamy placed; no attack, so Pumpkin Bombs does not trigger");
            Check(!s.Events.Any(x=>x.Kind=="Activation"&&x.SourceId==s.Villain.CardId),"No attack activation");
            s=Flip(Start());Check(e.Value(s,s.Villain.CardId,Stat.Scheme)==0,"Green Goblin has no scheme value to modify");
        });
        Test("insert: a Goblin minion put into play by a step 2 boost activates in the same step",()=>
        {
            var s=Start("mutagen-formula");foreach(var m in s.Zones[Zone.Minions].ToArray())Move(s,m,Zone.EncounterDiscard);
            Stack(s,"02023");var soldier=s.Zones[Zone.EncounterDeck][0];
            s=k.Settle(k.EndTurn(s));
            Check(s.Events.Any(x=>x.Kind=="Activation"&&x.SourceId==soldier),"Boosted Goblin Soldier activates against the engaged player");
        });
        Test("Death from Above stage bonus; I See You attacks alter ego without a boost; Overconfidence threshold",()=>
        {
            var s=Start("mutagen-formula",hero:false);var hp=s.Player.Health;var deck=s.Zones[Zone.EncounterDeck].Count;
            s=Settle(Reveal(s,"02030"));Check(s.Player.Health==hp-2,"Alter ego attacked");
            s=Start("mutagen-formula");Stack(s,"01186");hp=s.Player.Health;s=Settle(Reveal(s,"02029"));Check(s.Player.Health==hp-3,"Stage I attack bonus");
            s=Start("mutagen-formula",hero:false);Stack(s,"01186");var threat=s.MainScheme.Threat;s=Settle(Reveal(s,"02029"));Check(s.MainScheme.Threat==threat+2,"Stage I scheme bonus");
            s=Start("mutagen-formula");Stack(s,"01186");hp=s.Player.Health;s=Settle(Reveal(s,"02031"));Check(s.Player.Health==hp-2&&!s.Events.Any(ev=>ev.Kind=="Surge"&&s.Cards[ev.SourceId!].DefinitionId=="02031"),"Under threshold (2 damage) no surge");
            s=Start("mutagen-formula");Stack(s,"01188","01186");hp=s.Player.Health;s=Settle(Reveal(s,"02031"));Check(s.Player.Health==hp-3&&s.Events.Any(ev=>ev.Kind=="Surge"&&s.Cards[ev.SourceId!].DefinitionId=="02031"),"Control: 3 damage (1-icon boost) surges");
        });
        Test("Wicked Ambitions branches resume, and encounter discard stops at reset",()=>
        {
            var s=Start("mutagen-formula");Stack(s,"02023","02024");s=Reveal(s,"02032");s=Choose(s,"damage");Check(s.Decision is not null,"Second choice retained");s=Settle(Choose(s,"minion"));Check(s.Player.Health==47&&s.Zones[Zone.Minions].Count==2,"Both consequences");
            s=Start("mutagen-formula");var pulse=k.Put(s,"02043",Zone.SetAside);foreach(var id in s.Zones[Zone.EncounterDeck].ToArray())Move(s,id,Zone.EncounterDiscard);Stack(s,"01186");s=Settle(e.RevealEncounter(s,pulse));Check(s.Counters["acceleration"]>=1,"Deck recycled without unbounded discard");
        });
        Test("Intimidation payment commits atomically and boost grants another boost",()=>
        {
            var s=Start("mutagen-formula");var energy=k.Put(s,"01088",Zone.Hand);s=Reveal(s,"02035");s=Choose(s,"pay");Check(s.Cards[energy].Zone==Zone.Hand,"Uncommitted payment");s=Settle(Choose(s,energy));Check(s.Cards[energy].Zone==Zone.PlayerDiscard&&s.Zones[Zone.Boost].Count==0,"Paid with double resource");
            s=Start("mutagen-formula");s=Settle(Choose(Reveal(s,"02035"),"alternative"));Check(s.Zones[Zone.Boost].Count==1,"Fallback boost");
        });
        Test("Regenerative Healing heal and no-heal surge, including boost",()=>
        {
            var s=Start("mutagen-formula");s.Villain.Health-=5;s=Settle(Reveal(s,"02036"));Check(s.Villain.Health==s.Villain.MaxHealth-3,"Stage-scaled healing");
            s=Start("mutagen-formula");Stack(s,"02024");s=Settle(Reveal(s,"02036"));Check(s.Events.Any(ev=>ev.Kind=="Surge"),"No heal surge");
            s=Start("mutagen-formula");s.Villain.Health-=3;Stack(s,"02036");s=Settle(e.ActivateEnemy(s,s.Villain.CardId,true));Check(s.Villain.Health==s.Villain.MaxHealth-1,"Boost heals two");
        });
        Test("A Mess of Things counts stunned friendly characters; Scorpion stuns damaged defender",()=>
        {
            var s=Start("mutagen-formula");var ally=k.Put(s,"01083",Zone.Allies);s.Cards[ally].Status.Stunned=1;s.Player.Status.Stunned=1;s=Settle(Reveal(s,"02037"));Check(s.Cards[k.Find(s,"02037")].Counters["threat"]==6,"Both characters counted");
            s=Start("mutagen-formula");var scorpion=k.Put(s,"02038",Zone.Minions);s=Settle(e.ActivateEnemy(s,scorpion,true));Check(s.Player.Status.Stunned==1,"Damaged identity stunned");
            s=Start("mutagen-formula");s.Player.Status.Tough=1;scorpion=k.Put(s,"02038",Zone.Minions);s=Settle(e.ActivateEnemy(s,scorpion,true));Check(s.Player.Status.Stunned==0,"Tough prevents stun condition");
        });
        Test("Gang-Up attacks every enemy in hero form; Tail Sweep fallback and boost stun",()=>
        {
            var s=Start("mutagen-formula");Stack(s,"01186");var hp=s.Player.Health;s=Settle(Reveal(s,"02039"));Check(s.Player.Health==hp-3,"Villain and Thrall attack");
            s=Settle(Reveal(Start("mutagen-formula"),"02040"));Check(s.Player.Status.Stunned==1,"No Scorpion fallback");
            s=Start("mutagen-formula");var scorpion=k.Put(s,"02038",Zone.Minions);s=Settle(Reveal(s,"02040"));Check(s.Player.Health==47&&s.Player.Status.Stunned==1,"Named Scorpion attacks");
        });
        Test("Power Drain discards resources after defeat and resumes mandatory choices",()=>
        {
            var s=Settle(Reveal(Start("mutagen-formula"),"02041"));var energy=k.Put(s,"01088",Zone.Hand);Stack(s,"01188","01186");
            var scheme=k.Find(s,"02041");s=Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,99));s=Settle(s);Check(s.Cards[energy].Zone==Zone.PlayerDiscard,"Resource discarded: "+s.Cards[energy].Zone+"; "+string.Join(" | ",s.Events.TakeLast(8).Select(x=>x.Message)));
        });
        foreach(var code in new[]{"02042","02043","02044","02045"})Test(code+" boost discards three cards",()=>
        {
            var s=Start("mutagen-formula");Stack(s,code,"01186","01187","01188");var cards=s.Zones[Zone.EncounterDeck].Take(4).ToArray();s=Settle(e.ActivateEnemy(s,s.Villain.CardId,false));Check(cards.All(id=>s.Cards[id].Zone==Zone.EncounterDiscard),"Boost plus three discards");
        });
        Test("Electro and Lightning Bolt count boost icons as indirect damage; Pulse finds Electro; Shock Therapy heals",()=>
        {
            var s=Start("mutagen-formula");var electro=k.Put(s,"02042",Zone.Minions);Stack(s,"01188");s=Settle(e.ActivateEnemy(s,electro,true));Check(s.Player.Health==47,"Electro attack (2) plus 1 icon");
            s=Start("mutagen-formula");Stack(s,"01187","01188");s=Settle(Reveal(s,"02044"));Check(s.Player.Health==50-e.Catalog.Definitions["01187"].Boost-e.Catalog.Definitions["01188"].Boost,"Lightning icons");
            s=Start("mutagen-formula");Stack(s,"02042","01186","01187","01188","02023","02024","02025");s=Settle(Reveal(s,"02043"));Check(s.Zones[Zone.Minions].Any(id=>s.Cards[id].DefinitionId=="02042"),"Pulse puts Electro");
            s=Start("mutagen-formula");s.Villain.Health-=5;Stack(s,"01188");s=Settle(Reveal(s,"02045"));Check(s.Villain.Health==s.Villain.MaxHealth-4,"Shock heals icon count (1)");
        });
        Test("Running Interference payment or threat; Tombstone discards only qualifying resources after damage",()=>
        {
            var s=Reveal(Start("mutagen-formula"),"02046");s=Settle(Choose(s,"alternative"));Check(s.Cards[k.Find(s,"02046")].Counters["threat"]==3,"Threat branch");
            s=Start("mutagen-formula");var mental=k.Put(s,"01089",Zone.Hand);var physical=k.Put(s,"01090",Zone.Hand);s=Choose(Reveal(s,"02046"),"pay");s=Choose(s,mental);Check(s.Cards[mental].Zone==Zone.Hand,"Partial payment uncommitted");s=Settle(Choose(s,physical));Check(s.Cards[k.Find(s,"02046")].Counters["threat"]==1,"Paid branch");
            s=Start("mutagen-formula");mental=k.Put(s,"01089",Zone.Hand);var energy=k.Put(s,"01088",Zone.Hand);var tomb=k.Put(s,"02047",Zone.Minions);s=Settle(e.ActivateEnemy(s,tomb,true));Check(s.Cards[mental].Zone==Zone.PlayerDiscard&&s.Cards[energy].Zone==Zone.Hand,"Only mental/physical discarded");
        });
    }
}
