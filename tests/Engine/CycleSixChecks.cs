using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class CycleSixChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        var c=e.Catalog;
        void Test(string name,Action body)=>tests.Add(("C15.1 "+name,()=>{body();return Task.CompletedTask;}));
        var setup=c.FirstSetup((h,_)=>h=="cyclops","rhino")!;
        GameState Start(bool hero=true)
        {
            var s=k.Start(setup,7,hero);
            k.ClearHand(s);s.MainScheme.Threat=5;s.MainScheme.Limit=100;return s;
        }
        GameState Resume(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Play(GameState s,string code,string? target=null,params string[] pay)
        {
            var card=k.Put(s,code,Zone.Hand);
            var ids=pay.Select(p=>k.Put(s,p,Zone.Hand)).ToList();
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));
            if(s.Payment!=null)s=k.Apply(Resume(s),new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:ids));
            return k.Settle(Resume(s),choose:x=>x.Decision!.Options[0].Value);
        }
        Test("Scott Summers accepts off-aspect X-Men allies only",()=>{
            var d=c.Decks[setup.Deck];
            var cards=new Dictionary<string,int>(d.Cards);
            Kit.Check(DeckRules.Validate(c,"cyclops",null,cards) is {IsValid:true,Aspect:"leadership"},"infer Leadership with Dust, Rockslide and Blindfold");
            foreach(var bad in new[]{"33032","33033","33034","01050"})
            {
                cards[bad]=1;Kit.Check(!DeckRules.Validate(c,"cyclops","leadership",cards).IsValid,"reject "+bad);cards.Remove(bad);
            }
        });
        Test("Constant Training checkpoint and once per round",()=>{
            var s=Start(false);var id=s.Player.IdentityId;
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
            Kit.Check(s.Decision!.Options.All(o=>e.Definition(s,o.Value).Type=="upgrade" && e.HasTrait(s,o.Value,"Tactic")),"Tactics only");
            var card=s.Decision.Options[0].Value;
            var restored=k.Choose(Resume(s),card);
            Kit.Check(e.Checkpoint(restored)==e.Checkpoint(k.Choose(s,card)) && restored.Zones[Zone.Hand].Contains(card),"same search after reload");
            k.Reject(restored,new(CommandKind.UseAbility,restored.Player.Id,id));
        });
        Test("Practiced Defense, Optic Blast, Ruby Quartz Visor and Full Blast",()=>{
            var s=Start();var id=s.Player.IdentityId;var v=s.Villain.CardId;
            var visor=k.Put(s,"33003",Zone.Upgrades);s.Cards[visor].Ready=true;
            var full=k.Put(s,"33008",Zone.Hand);var cost=k.Put(s,"33024",Zone.Hand);
            Kit.Check(!e.CanUseAbility(s,id),"requires upgrade");
            var atk=e.Value(s,v,Stat.Attack);
            s=Play(s,"33006",v);Kit.Check(e.Value(s,v,Stat.Attack)==atk-1,"attached");
            s.Villain.Status.Tough=1;var hp=s.Villain.Health;
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
            var cancelled=k.Apply(Resume(s),new(CommandKind.CancelPayment,s.Player.Id));
            Kit.Check(cancelled.Cards[visor].Ready && e.CanUseAbility(cancelled,id),"payment not committed");
            s=k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,ResourceAbilityIds:[visor]));
            s=k.Choose(Resume(s),v);
            Kit.Check(e.InterruptOptions(s).Contains(full),"offer Full Blast");
            s=k.Apply(Resume(s),new(CommandKind.Interrupt,s.Player.Id,full,DecisionId:s.Window!.Id,CardIds:[cost]));
            s=k.Settle(s);
            Kit.Check(s.Villain.Health==hp-11 && s.Villain.Status.Tough==0 && !s.Cards[id].Ready && !s.Cards[visor].Ready,"piercing and exhaust");
            Kit.Check(!e.HasKeyword(s,id,Keyword.Piercing) && !e.CanUseAbility(s,id),"modifier expired and once per round");
        });
        Test("Tactics follow the villain across stages and leave with defeated minions",()=>{
            var s=Start();var v=s.Villain.CardId;s.Villain.Health=1;k.Put(s,"33003",Zone.Upgrades);
            s=Play(s,"33006",v);
            s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:v)));
            Kit.Check(s.Villain.Stage==2 && e.CanUseAbility(s,s.Player.IdentityId),"upgraded stage two");
            var m=k.Put(s,"01102",Zone.Minions);var u=k.Put(s,"33005",Zone.Upgrades);s.Cards[u].AttachedTo=m;
            s=Play(s,"33009",m,"33024");
            Kit.Check(s.Cards[u].Zone==Zone.PlayerDiscard && s.Cards[u].AttachedTo==null,"discard and detach");
        });
        Test("v1.8 FAQ Ricochet Beam and Exploit Weakness add one per damage instance",()=>{
            var s=Start();var v=s.Villain.CardId;
            s=Play(s,"33005",v,"33018");
            var other=s.Zones[Zone.PlayerDeck].First(c=>s.Cards[c].DefinitionId=="33005");Move(s,other,Zone.Hand);
            Kit.Check(!e.PlayTargets(s,other).Contains(v),"max one per enemy");
            var hp=s.Villain.Health;s=Play(s,"33009",v,"33024");
            Kit.Check(s.Villain.Health==hp-8,"4 + 4");
        });
        Test("Tactical Brilliance thwarts and returns a Tactic",()=>{
            var s=Start();var tactic=k.Put(s,"33005",Zone.PlayerDiscard);
            s=Play(s,"33010",s.MainScheme.CardId,"33025");
            Kit.Check(s.MainScheme.Threat==2 && s.Zones[Zone.Hand].Contains(tactic),"return after thwart");
        });
        Test("Training, Game Time and Honorary X-Men target restrictions",()=>{
            var s=Start();var ally=k.Put(s,"33013",Zone.Allies);var thw=e.Value(s,ally,Stat.Thwart);
            s.Cards[ally].Ready=false;s.Cards[ally].Damage=1;
            s=Play(s,"33015",ally,"33018");
            Kit.Check(e.Value(s,ally,Stat.Thwart)==thw+1 && e.KeywordValue(s,ally,Keyword.Retaliate)==1,"training and retaliate");
            s=Play(s,"33022",ally);
            Kit.Check(s.Cards[ally].Ready && s.Cards[ally].Damage==0,"ready and heal");
            var outsider=k.Put(s,"01084",Zone.Allies);var hp=e.Value(s,outsider,Stat.HitPoints);
            s=Play(s,"33035",outsider);
            Kit.Check(e.HasTrait(s,outsider,"X-Men") && e.Value(s,outsider,Stat.HitPoints)==hp+1,"grant trait and hit point");
        });
        Test("Angel discount, Effective Leadership and Utopia",()=>{
            var s=Start();var hero=s.Player.IdentityId;s.Cards[hero].Ready=false;
            var support=k.Put(s,"33020",Zone.Supports);s.Cards[support].Ready=true;
            var angel=k.Put(s,"33019",Zone.Hand);Kit.Check(e.Cost(s,angel)==2,"discount");
            Move(s,angel,Zone.PlayerDeck);s=Play(s,"33019",null,"33018","33003");
            Kit.Check(e.Value(s,angel,Stat.Attack)==e.Definition(s,angel).Attack+1 && e.AllyLimit(s)==4,"phase bonus and ally limit");
            Kit.Check(s.Cards[hero].Ready && !s.Cards[support].Ready,"Utopia readies a character");
        });
        Test("Priority Target, Marked, Pinned Down, Befuddle and Coordinated Attack",()=>{
            var s=Start();var m=k.Put(s,"33028",Zone.Minions);var hero=s.Player.IdentityId;
            var ally=k.Put(s,"33013",Zone.Allies);s.Cards[ally].Ready=true;
            foreach(var code in new[]{"33007","33032","33033","33034","33016"})
            {
                var u=k.Put(s,code,Zone.Upgrades);s.Cards[u].AttachedTo=m;
            }
            Kit.Check(e.Value(s,m,Stat.Attack)==0,"attack floor");
            s.Cards[m].Damage=e.Value(s,m,Stat.HitPoints)-1;
            var hp=s.Villain.Health;
            s=k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,m));
            Kit.Check(e.InterruptOptions(s).Any(i=>s.Cards[i].DefinitionId=="33033"),"Befuddle available to ally");
            s=k.Settle(Resume(s));
            Kit.Check(s.Cards[m].Zone==Zone.EncounterDiscard && s.Villain.Health<hp,"overkill");
            Kit.Check(s.Zones[Zone.Hand].Count==2 && s.Cards[ally].Damage==1,$"hand {s.Zones[Zone.Hand].Count}, damage {s.Cards[ally].Damage}");
        });
        Test("Dust attacks all minions and pays the additional consequence once",()=>{
            var s=Start();var a=k.Put(s,"33012",Zone.Allies);s.Cards[a].Ready=true;
            var m=k.Put(s,"33028",Zone.Minions);var n=k.Put(s,"01102",Zone.Minions);
            s=k.Settle(k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,a,m)));
            Kit.Check(s.Cards[m].Damage>0 && s.Cards[n].Damage>0 && s.Cards[a].Damage>=2,$"damage {s.Cards[m].Damage} {s.Cards[n].Damage} ally {s.Cards[a].Zone} {s.Cards[a].Damage}");
        });
        Test("Danger Room attaches Training from the deck and Blindfold discards from the top five",()=>{
            var s=Start(false);var room=k.Put(s,"33021",Zone.Supports);s.Cards[room].Ready=true;
            var top=s.Zones[Zone.EncounterDeck].Take(5).ToList();
            s=Play(s,"33014",null,"33024","33003");
            var ally=k.Find(s,"33014");
            Kit.Check(!s.Cards[room].Ready && s.Zones[Zone.Upgrades].Any(c=>s.Cards[c].AttachedTo==ally),"training attached");
            Kit.Check(top.Count(c=>s.Zones[Zone.EncounterDiscard].Contains(c))==1 && s.Zones[Zone.EncounterDeck].Take(4).SequenceEqual(top.Where(c=>s.Zones[Zone.EncounterDeck].Contains(c))),"rest keep order");
        });
        Test("Beast searches for a resource, Phoenix recovers a card and Psychic Rapport readies the pair",()=>{
            var s=Start();var id=s.Player.IdentityId;
            s=Play(s,"33011",null,"33024","33025");
            Kit.Check(s.Zones[Zone.Hand].Any(c=>e.Definition(s,c).Type=="resource"),"Beast returns resource");
            var tactic=k.Put(s,"33006",Zone.PlayerDiscard);
            s=Play(s,"33002",null,"33026","33004");
            Kit.Check(s.Zones[Zone.Hand].Contains(tactic),"Phoenix returns signature");
            var phoenix=k.Find(s,"33002");s.Cards[id].Ready=s.Cards[phoenix].Ready=false;
            s=Play(s,"33023",null,"33025");
            Kit.Check(s.Cards[id].Ready && s.Cards[phoenix].Ready,"team-up");
        });
        Test("Lost Visor removes attack options until Scott retrieves the upgrade",()=>{
            var s=Start();var visor=k.Put(s,"33003",Zone.Upgrades);
            var lost=k.Put(s,"33027",Zone.EncounterDeck);
            s=k.Settle(e.RevealEncounter(s,lost));
            Kit.Check(s.Cards[visor].AttachedTo==lost && !GameEngine.CanAttack(s),"visor captured");
            s.Player.Form=Form.AlterEgo;
            s.Cards[s.Player.IdentityId]=s.Cards[s.Player.IdentityId] with {DefinitionId="33001b"};
            s=k.Apply(Resume(s),new(CommandKind.UseAbility,s.Player.Id,lost));
            Kit.Check(s.Cards[lost].Zone==Zone.Removed && s.Zones[Zone.Hand].Contains(visor) && !s.Cards[s.Player.IdentityId].Ready,"retrieved");
        });
        Test("Genetic Manipulation finds Gene Therapy and Concussive Force activates Mister Sinister",()=>{
            var s=Start();var m=k.Put(s,"33028",Zone.Minions);var gene=k.Put(s,"33030",Zone.EncounterDiscard);
            var side=k.Put(s,"33029",Zone.EncounterDeck);
            s=k.Settle(e.RevealEncounter(s,side));
            s=Play(s,"33010",side,"33025");
            Kit.Check(s.Cards[gene].AttachedTo==m && e.HasKeyword(s,m,Keyword.Piercing) && e.HasKeyword(s,m,Keyword.Overkill),"attach to lowest ATK");
            var hp=s.Player.Health;var force=k.Put(s,"33031",Zone.EncounterDeck);
            s=k.Settle(e.RevealEncounter(s,force));
            Kit.Check(s.Player.Health<hp && s.Cards[gene].Zone==Zone.EncounterDiscard,"one activation");
            foreach(var hero in new[]{true,false})
            {
                s=Start(hero);var health=s.Player.Health;var threat=s.MainScheme.Threat;
                s=k.Settle(e.RevealEncounter(s,k.Put(s,"33031",Zone.EncounterDeck)));
                Kit.Check(hero?s.Player.Health==health-2:s.MainScheme.Threat==threat+2,"absent nemesis");
            }
        });
        Test("Field Commander starts a turn once without moving the first player token and retains minion Tactics",()=>{
            var s=e.Create("field",7,setup:setup with {Seats=[new("spider-man","spider-man-justice-core")]});
            while(s.Phase==Phase.Mulligan)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);s.MainScheme.Limit=100;
            k.Put(s,"33004",Zone.Upgrades);
            var minion=k.Put(s,"01102",Zone.Minions);
            var kept=k.Put(s,"33005",Zone.Upgrades);s.Cards[kept].AttachedTo=minion;
            var temporary=k.Put(s,"33006",Zone.Upgrades);s.Cards[temporary].AttachedTo=s.Villain.CardId;
            Kit.Check(!e.HasKeyword(s,kept,Keyword.Temporary) && e.HasKeyword(s,temporary,Keyword.Temporary),"minion only");
            var round=s.Round;
            for(var i=0;i<15 && s.Round==round;i++)
            {
                if(s.Phase==Phase.Player)s=k.Apply(s,new(CommandKind.EndTurn,s.Player.Id));
                else if(s.Phase==Phase.Discard)
                {
                    while(s.Zones[Zone.Hand].Count>e.HandSize(s))s=k.Apply(s,new(CommandKind.DiscardCard,s.Player.Id,s.Zones[Zone.Hand][0]));
                    s=k.Apply(s,new(CommandKind.ConfirmDiscard,s.Player.Id));
                }
                s=k.Settle(s);
            }
            Kit.Check(s.CurrentPlayer==0 && s.FirstPlayer==1 && s.Round==round+1,"Cyclops acts before the new first player");
            Kit.Check(s.Cards[kept].Zone==Zone.Upgrades && s.Cards[temporary].Zone!=Zone.Upgrades,"round-end expiry");
            s=k.Apply(Resume(s),new(CommandKind.EndTurn,s.Player.Id));
            Kit.Check(s.CurrentPlayer==1 && s.Phase==Phase.Player,"first player next");
            s=k.Apply(s,new(CommandKind.EndTurn,s.Player.Id));
            Kit.Check(s.Phase==Phase.Discard,"no second turn");
        });
        Test("imported stress decks cover compatible aspect and basic cards",()=>Stress(e,"cyclops","cyclops","colossus"));
        void Phoenix(string name,Action body)=>tests.Add(("C15.2 "+name,()=>{body();return Task.CompletedTask;}));
        GameState Jean(bool hero=true)
        {
            var s=k.Start(c.FirstSetup((h,_)=>h=="phoenix","rhino"),7,hero);
            k.ClearHand(s);s.MainScheme.Threat=5;s.MainScheme.Limit=100;return s;
        }
        string Force(GameState s)=>s.Zones[Zone.Upgrades].Single(u=>s.Cards[u].DefinitionId.StartsWith("34002"));
        Phoenix("Marvel Girl cannot remove main scheme threat through Crisis", () =>
        {
            foreach (var crisis in new[] { false, true })
            {
                var s = Jean();
                var ally = k.Put(s, "34015", Zone.Allies);
                var minion = k.Put(s, "01101", Zone.Minions);
                if (crisis) s.Cards[k.Put(s, "01108", Zone.SideSchemes)].Counters["threat"] = 3;
                s = k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, ally, minion));
                Kit.Check((s.Window != null && e.InterruptOptions(s).Contains(ally)) == !crisis, "Legal threat removal only");
            }
        });
        Phoenix("Jean Grey sets up one Restrained Force after mulligan",()=>{
            var s=Jean(false);var f=Force(s);
            Kit.Check(s.Cards[f].Counters["power"]==4 && e.HasTrait(s,s.Player.IdentityId,"Restrained"),"four counters");
            s.Player.Health-=3;
            s=k.Apply(s,new(CommandKind.Recover,s.Player.Id));
            s=k.Choose(Resume(s),"use");
            Kit.Check(s.Cards[f].Counters["power"]==5,"no cap");
        });
        Phoenix("Psionic Bond flips Phoenix Suit before Telekinetic Attack and White Hot Room restores it",()=>{
            var s=Jean();var f=Force(s);var id=s.Player.IdentityId;s.Cards[f].Counters["power"]=1;
            k.Put(s,"34005",Zone.Upgrades);
            Kit.Check(e.HasKeyword(s,id,Keyword.Steady) && e.HasTrait(s,id,"Aerial"),"steady");
            var attack=k.Put(s,"34010",Zone.Hand);var cost=k.Put(s,"34025",Zone.Hand);
            var v=s.Villain.CardId;var hp=s.Villain.Health;
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,attack,v));
            s=k.Apply(Resume(s),new(CommandKind.PlayCard,s.Player.Id,attack,v,CardIds:[cost],ResourceAbilityIds:[id]));
            s=k.Settle(s);
            Kit.Check(s.Villain.Health==hp-9 && s.Cards[f].DefinitionId=="34002b","nine damage after payment");
            Kit.Check(e.HasKeyword(s,id,Keyword.Retaliate) && !e.HasKeyword(s,id,Keyword.Steady) && e.Value(s,id,Stat.Attack)==3 && e.Value(s,id,Stat.Thwart)==1,"unleashed stats");
            s.Player.Form=Form.AlterEgo;s.Cards[id]=s.Cards[id] with {DefinitionId="34001b"};s.Player.Health--;
            s.Cards[f].Counters["power"]=3;var room=k.Put(s,"34004",Zone.Supports);
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,room));
            var heal=k.Choose(Resume(s),"heal");Kit.Check(heal.Player.Health==heal.Player.MaxHealth && heal.Cards[f].Counters["power"]==3,"heal instead");
            s=k.Choose(Resume(s),"power");
            Kit.Check(s.Cards[f].DefinitionId=="34002a" && e.HasKeyword(s,id,Keyword.Steady) && !s.Cards[room].Ready,"restrained again");
        });
        Phoenix("Burning Hunger reveals Dark Phoenix and Consume the World, permanent and defeat",()=>{
            var s=Jean();var f=Force(s);s.Cards[f]=s.Cards[f] with {DefinitionId="34002b"};s.Cards[f].Counters["power"]=0;
            var hunger=k.Put(s,"34028",Zone.EncounterDeck);s=k.Settle(e.RevealEncounter(s,hunger));
            var world=s.Zones[Zone.SideSchemes].Single(x=>s.Cards[x].DefinitionId=="34030");
            Kit.Check(s.Zones[Zone.Minions].Any(m=>s.Cards[m].DefinitionId=="34029") && s.Cards[hunger].Zone==Zone.Removed,"nemesis and obligation");
            s.Cards[world].Counters["threat"]=0;Kit.Check(e.AmplifyIcons(s)==0,"no amplify");
            s.Cards[world].Counters["threat"]=11;Kit.Check(e.AmplifyIcons(s)==1,"amplify");
            s=k.Settle(e.BeginThreat(Resume(s),world,1));
            Kit.Check(s.Phase==Phase.GameOver,"12 threat");
        });
        Phoenix("Mind Control turns a minion into an ally with blank text and consequence",()=>{
            var s=Jean();var m=k.Put(s,"01103",Zone.Minions);
            s=Play(s,"34009",m,"34025","34026");
            Kit.Check(s.Zones[Zone.Allies].Contains(m) && e.HasTrait(s,m,"Controlled") && e.Definition(s,m).Text=="" && e.Definition(s,m).ThwartConsequence==1,"controlled");
            s=k.Settle(k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,m,s.Villain.CardId)));
            Kit.Check(s.Cards[m].Damage==1 || s.Cards[m].Zone==Zone.EncounterDiscard,"one damage");
        });
        Phoenix("Caught Off Guard releases the Mind Control host", () =>
        {
            var s = Jean();
            var minion = k.Put(s, "01103", Zone.Minions);
            s = Play(s, "34009", minion, "34025", "34026");
            var upgrade = s.Cards[minion].AllySourceId!;
            var caught = k.Put(s, "01188", Zone.EncounterDeck);
            s = k.Settle(e.RevealEncounter(Resume(s), caught), choose: st =>
                st.Decision!.Options.Any(o => o.Value == upgrade) ? upgrade : null);
            Kit.Check(s.Cards[upgrade].Zone == Zone.PlayerDiscard, "upgrade discarded");
            Kit.Check(s.Zones[Zone.Minions].Contains(minion) && s.Cards[minion].AllySourceId == null &&
                e.Definition(s, minion).Type == "minion" && GameEngine.EngagedPlayer(s, minion) == s.Player,
                "minion restored and engaged");
        });
        Phoenix("Tough absorbs an enemy attack before Telekinetic Shield", () =>
        {
            var s = Jean();
            s = Play(s, "34007", s.Player.IdentityId, "34025");
            var shield = k.Find(s, "34007");
            s.Player.Status.Tough = 1;
            var hp = s.Player.Health;
            s = k.Settle(e.BeginAttack(s, s.Villain.CardId, 5));
            Kit.Check(s.Player.Status.Tough == 0 && s.Player.Health == hp &&
                s.Cards[shield].Zone == Zone.Upgrades && s.Cards[shield].Damage == 0, "Tough used first");
        });
        Phoenix("Mental Paralysis falls off on changing form",()=>{
            var s=Jean();var m=k.Put(s,"01103",Zone.Minions);s=Play(s,"34008",m,"34025");
            var u=s.Zones[Zone.Upgrades].Single(x=>s.Cards[x].DefinitionId=="34008");
            s.TurnUses.Remove("change-form");
            s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            Kit.Check(s.Cards[u].Zone==Zone.PlayerDiscard,"paralysis discarded");
        });
        Phoenix("Psionic decks",()=>Stress(e,"phoenix","phoenix","shadowcat"));
        Phoenix("Telekinetic Shield accumulates attack damage, Rise from the Ashes saves Jean",()=>{
            var s=Jean();var id=s.Player.IdentityId;var v=s.Villain.CardId;
            s=Play(s,"34007",id,"34025");var shield=s.Zones[Zone.Upgrades].Single(x=>s.Cards[x].DefinitionId=="34007");
            var hp=s.Player.Health;s=k.Settle(e.BeginAttack(s,v,3));
            Kit.Check(s.Player.Health==hp && s.Cards[shield].Damage==3,"first attack");
            s=k.Settle(e.BeginAttack(Resume(s),v,6));
            Kit.Check(s.Player.Health==hp && s.Cards[shield].Zone==Zone.PlayerDiscard,"whole attack absorbed");
            var rise=k.Put(s,"34006",Zone.Upgrades);Exhaust(s,id);
            s=k.Settle(e.BeginAttack(s,v,20),useInterrupt:true);
            Kit.Check(s.Cards[id].Ready && s.Player.Health==hp && s.Cards[rise].Zone==Zone.Removed && s.Cards[Force(s)].DefinitionId=="34002b","survived");
        });
        Phoenix("Psychic Manipulation replaces scheme even at zero threat (Rhino seed 5)",()=>{
            foreach(var threat in new[]{0,5})
            {
                var s=Jean(false);s.MainScheme.Threat=threat;
                var card=k.Put(s,"34017",Zone.Hand);var a=k.Put(s,"34025",Zone.Hand);var b=k.Put(s,"34026",Zone.Hand);
                s=e.BeginScheme(s,2);
                s=k.Settle(k.Apply(Resume(s),new(CommandKind.Interrupt,s.Player.Id,card,DecisionId:s.Window!.Id,CardIds:[a,b])));
                Kit.Check(s.MainScheme.Threat==Math.Max(0,threat-2),"replacement");
            }
        });
        Phoenix("Firebird and Psychic Rapport restore power with Cyclops in play",()=>{
            var s=Jean();var id=s.Player.IdentityId;var f=Force(s);
            var ally=k.Put(s,"34003",Zone.Allies);Exhaust(s,id);Exhaust(s,ally);
            s=Play(s,"34013",null,"34025");Kit.Check(s.Cards[id].Ready && s.Cards[f].Counters["power"]==3,"Firebird");
            Exhaust(s,id);s=Play(s,"34023",null,"34026");
            Kit.Check(s.Cards[id].Ready && s.Cards[ally].Ready && s.Cards[f].Counters["power"]==5,"Rapport");
        });
        Phoenix("Cerebro searches entire deck for Jean and Mission Training raises THW and HP",()=>{
            var s=Jean(false);var support=k.Put(s,"34022",Zone.Supports);
            var ally=k.Put(s,"34014",Zone.PlayerDeck);
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,support));
            s=k.Choose(Resume(s),ally);Kit.Check(s.Zones[Zone.Hand].Contains(ally),"Banshee found");
            Move(s,ally,Zone.Allies);
            var hp=e.Value(s,ally,Stat.HitPoints);var thw=e.Value(s,ally,Stat.Thwart);
            s=Play(s,"34016",ally,"34025");
            Kit.Check(e.Value(s,ally,Stat.Thwart)==thw+1 && e.Value(s,ally,Stat.HitPoints)==hp+2,"training");
        });
        void Wolverine(string name,Action body)=>tests.Add(("C15.3 "+name,()=>{body();return Task.CompletedTask;}));
        GameState Logan(bool hero=true)
        {
            var s=k.Start(c.FirstSetup((h,_)=>h=="wolverine","rhino")! with {Modules=["deathstrike"]},7,hero);
            k.ClearHand(s);s.MainScheme.Threat=3;s.MainScheme.Limit=100;return s;
        }
        GameState Claw(GameState s,string code)
        {
            var claws=k.Find(s,"35002");var card=k.Put(s,code,Zone.Hand);
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,claws));
            var cancelled=k.Choose(Resume(s),"cancel");
            Kit.Check(cancelled.Cards[claws].Ready && cancelled.Player.Health==s.Player.Health && cancelled.Zones[Zone.Hand].Contains(card),"cancellation");
            return k.Choose(Resume(s),card);
        }
        Wolverine("Logan sets up Claws, pays printed cost, Lunging Strike gains piercing and overkill",()=>{
            var s=Logan();var claw=k.Find(s,"35002");var m=k.Put(s,"01101",Zone.Minions);
            s.Cards[m].Status.Tough=1;var hp=s.Player.Health;var v=s.Villain.Health;
            s=k.Settle(Claw(s,"35010"),choose:x=>m);
            Kit.Check(!s.Cards[claw].Ready && s.Player.Health==hp-3,"health paid");
            Kit.Check(s.Cards[m].Zone==Zone.EncounterDiscard && s.Villain.Health==v-8+e.Definition(s,m).Health,"overkill");
        });
        Wolverine("Claws cannot pay with lethal damage and a tough status prevents cost damage",()=>{
            var s=Logan();var claw=k.Find(s,"35002");k.Put(s,"35010",Zone.Hand);
            s.Player.Health=3;Kit.Check(!e.CanUseAbility(s,claw),"no lethal cost");
            s=Logan();s.Player.Status.Tough=1;var hp=s.Player.Health;
            s=k.Settle(Claw(s,"35010"));
            Kit.Check(s.Player.Status.Tough==0 && s.Player.Health==hp && s.Villain.Health==6,"prevented cost");
        });
        Wolverine("Slice and Dice gains piercing on first attack only",()=>{
            var s=Logan();var m=k.Put(s,"01102",Zone.Minions);var v=s.Villain.CardId;
            s.Cards[m].Status.Tough=1;s.Villain.Status.Tough=1;
            s=Claw(s,"35009");s=k.Choose(Resume(s),m);s=k.Settle(k.Choose(Resume(s),v));
            Kit.Check(s.Cards[m].Damage==3 && s.Villain.Health==14 && s.Villain.Status.Tough==0,"pierce once");
        });
        Wolverine("Berserker Barrage repeat damage is separate from enemy attacks",()=>{
            var s=Logan();var m=k.Put(s,"01101",Zone.Minions);k.Put(s,"35005",Zone.Upgrades);
            var hp=s.Player.Health;
            s=k.Settle(Claw(s,"35008"),choose:x=>x.Decision!.Options.Any(o=>o.Value=="use")?"use":x.Decision.Options[0].Value);
            Kit.Check(s.Cards[m].Zone==Zone.EncounterDiscard && s.Villain.Health==10 && s.Player.Health==hp-4 && s.Zones[Zone.Hand].Count==0,"repeat");
        });
        Wolverine("Precision Strike at full health and Track by Scent clearing the main scheme",()=>{
            var s=Logan();var m=k.Put(s,"01103",Zone.Minions);s.Cards[m].Damage=e.Definition(s,m).Health-1;
            s=Play(s,"35018",m,"35024");Kit.Check(s.Cards[m].Zone==Zone.EncounterDiscard,"defeated");
            s=Play(s,"35011",s.MainScheme.CardId,"35025");Kit.Check(s.MainScheme.Threat==0 && s.Zones[Zone.Hand].Count==2,"clear and draw");
        });
        Wolverine("Death Factor can replace recovery",()=>{
            var s=Logan(false);s.Player.Health-=5;var hp=s.Player.Health;
            var a=k.Put(s,"35030",Zone.EncounterDeck);s=k.Settle(e.RevealEncounter(s,a));
            s=k.Apply(s,new(CommandKind.Recover,s.Player.Id));
            var pass=k.Settle(k.Choose(Resume(s),"pass"));Kit.Check(pass.Player.Health>hp && pass.Cards[a].Zone==Zone.Attachments,"normal recovery");
            s=k.Settle(k.Choose(Resume(s),"use"));Kit.Check(s.Player.Health==hp && s.Cards[a].Zone==Zone.EncounterDiscard,"replaced recovery");
        });
        Wolverine("Lady Deathstrike enters from discard, Quickstrike discards one card, activation repeats",()=>{
            var s=Logan();var lady=k.Put(s,"35034",Zone.EncounterDiscard);var side=k.Put(s,"35035",Zone.EncounterDeck);
            k.Put(s,"35024",Zone.Hand);k.Put(s,"35025",Zone.Hand);var hp=s.Player.Health;
            s=k.Settle(e.RevealEncounter(s,side));
            Kit.Check(s.Zones[Zone.Minions].Contains(lady) && s.Player.Health<hp && s.Zones[Zone.Hand].Count==1,"Quickstrike");
            s=k.Settle(e.ActivateEnemy(s,lady,true));Kit.Check(s.Zones[Zone.Hand].Count==0,"second attack");
        });
        Wolverine("Hack 'n' Slash discards random resources on reveal and boost",()=>{
            foreach(var boost in new[]{true,false})
            {
                var s=Logan();var card=k.Put(s,"35024",Zone.Hand);var hp=s.Player.Health;
                var encounter=k.Top(s,Zone.EncounterDeck,"35037");
                s=k.Settle(boost?e.ActivateEnemy(s,s.Villain.CardId,true):e.RevealEncounter(s,encounter));
                Kit.Check(s.Player.Health<=hp-2 && s.Cards[card].Zone==Zone.PlayerDiscard,"discard and printed resource damage");
            }
        });
        Wolverine("Adamantium Upgrades pierce Tough and take three symbols to discard",()=>{
            var s=Logan();var v=s.Villain.CardId;var a=k.Put(s,"35036",Zone.EncounterDeck);
            s=k.Settle(e.RevealEncounter(s,a));Kit.Check(e.HasKeyword(s,v,Keyword.Piercing),"piercing");
            var cards=new[]{"35024","35025","35026"}.Select(code=>k.Put(s,code,Zone.Hand)).ToList();
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,a));
            s=k.Apply(Resume(s),new(CommandKind.PlayCard,s.Player.Id,a,CardIds:cards));
            Kit.Check(s.Cards[a].Zone==Zone.EncounterDiscard,"discard");
        });
        Wolverine("imported decks",()=>Stress(e,"wolv","wolverine","cyclops"));
        Wolverine("Berserker Frenzy draws only after damage from an enemy attack and leaves on flipping",()=>{
            var s=Logan();var frenzy=k.Put(s,"35005",Zone.Upgrades);var m=k.Put(s,"01103",Zone.Minions);
            s=k.Settle(e.ActivateEnemy(s,m,true),useInterrupt:true);
            Kit.Check(s.Zones[Zone.Hand].Count==1,"one response");
            s.TurnUses.Remove("change-form");s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            Kit.Check(s.Cards[frenzy].Zone==Zone.PlayerDiscard,"forced discard");
        });
        Wolverine("Skeleton, Regenerative Healing and Logan's Cabin",()=>{
            var s=Logan();var hp=s.Player.MaxHealth;var id=s.Player.IdentityId;
            s=Play(s,"35004",null,"35024");
            Kit.Check(s.Player.MaxHealth==hp+4 && e.Value(s,id,Stat.Attack)==3 && e.HasKeyword(s,id,Keyword.Piercing),"skeleton");
            s.Player.Health-=4;var before=s.Player.Health;s=Play(s,"35012",null,"35025");
            Kit.Check(s.Player.Health==before+4,"heal");
            s=Logan(false);var cabin=k.Put(s,"35007",Zone.Supports);var card=k.Put(s,"35010",Zone.PlayerDiscard);
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,cabin)));
            Kit.Check(s.Zones[Zone.PlayerDeck].Contains(card),"shuffle");
        });
        void Storm(string name,Action body)=>tests.Add(("C15.4 "+name,()=>{body();return Task.CompletedTask;}));
        var weatherSetup=c.FirstSetup((h,_)=>h=="storm","rhino")! with {Modules=["shadow_king"]};
        GameState Ororo()
        {
            var s=k.Start(weatherSetup,7,true);k.ClearHand(s);s.MainScheme.Threat=4;s.MainScheme.Limit=100;return s;
        }
        GameState Swap(GameState s,string code)
        {
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
            return k.Choose(Resume(s),k.Find(s,code));
        }
        Storm("four setup choices, no setup Special, retained deck across restore",()=>{
            var s=e.Create("weather",4,setup:weatherSetup);
            s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            Kit.Check(s.Decision!.Options.Count==4,"four Weather choices");
            foreach(var option in s.Decision.Options)
            {
                var ready=k.Settle(k.Choose(Resume(s),option.Value));
                Kit.Check(ready.Zones[Zone.Supports].Contains(option.Value) && ready.Zones[Zone.WeatherDeck].Count==3,"one active");
                Kit.Check(ready.Villain.Health==14 && ready.Zones[Zone.Hand].Count==6,"no damage or draw");
            }
        });
        Storm("Thunderstorm buffs both sides, Special and Cape, Goddess swaps again",()=>{
            var s=Ororo();var v=s.Villain.CardId;var id=s.Player.IdentityId;var a=e.Value(s,id,Stat.Attack);var b=e.Value(s,v,Stat.Attack);
            Kit.Check(e.HasKeyword(s,v,Keyword.Stalwart) && e.HasKeyword(s,id,Keyword.Stalwart),"Clear Skies");
            var cape=k.Put(s,"36007",Zone.Upgrades);Exhaust(s,id);
            s=k.Settle(Swap(s,"36004"),choose:x=>x.Decision!.Options[0].Value);
            Kit.Check(s.Villain.Health==12 && e.Value(s,id,Stat.Attack)==a+1 && e.Value(s,v,Stat.Attack)==b+1,"both ATK and Special");
            Kit.Check(s.Cards[id].Ready && !s.Cards[cape].Ready && !e.CanUseAbility(s,id),"cape and once per round");
            var goddess=k.Put(s,"36009",Zone.Hand);
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,goddess));
            if(s.Payment!=null)s=k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,goddess,CardIds:[]));
            s=k.Settle(k.Choose(Resume(s),k.Find(s,"36003")));
            Kit.Check(e.Value(s,v,Stat.Attack)==b && s.MainScheme.Threat==2 && e.HasKeyword(s,v,Keyword.Retaliate),"Hurricane replaces Thunderstorm");
        });
        Storm("Blizzard blanks a non-Elite guard while retaining traits",()=>{
            var s=Ororo();var m=k.Put(s,"01101",Zone.Minions);var other=k.Put(s,"01102",Zone.Minions);
            s=Swap(s,"36005");Kit.Check(s.Decision!.Options.All(o=>o.Value!=other),"exclude elite");
            s=k.Choose(Resume(s),m);
            Kit.Check(GameEngine.TextBlanked(s,m) && !e.HasKeyword(s,m,Keyword.Guard) && e.HasTrait(s,m,"Hydra"),"blank");
        });
        Storm("Claustrophobia locks hero form until Ororo exhausts",()=>{
            var s=Ororo();var o=k.Put(s,"36030",Zone.EncounterDeck);
            s=k.Settle(e.RevealEncounter(s,o));
            Kit.Check(s.Player.Form==Form.AlterEgo && !GameEngine.CanChangeFormByEffect(s),"locked");
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,o));
            Kit.Check(GameEngine.CanChangeFormByEffect(s) && s.Cards[o].Zone==Zone.Removed,"released");
        });
        Storm("Shadow King searches Possessed, tied lowest THW, scheme defeat restores ally",()=>{
            var s=Ororo();var a=k.Put(s,"36014",Zone.Allies);var b=k.Put(s,"36016",Zone.Allies);
            var king=k.Put(s,"36036",Zone.EncounterDeck);
            s=e.RevealEncounter(s,king);
            while(s.Acknowledgment!=null)s=k.Ack(s);
            Kit.Check(s.Decision!=null && s.Decision.Options.Count==2,"lowest THW tie");
            s=k.Settle(k.Choose(Resume(s),a));
            Kit.Check(s.Cards[a].Zone==Zone.Minions && e.HasTrait(s,a,"Controlled") && s.Cards[b].Zone==Zone.Allies,"possessed");
            var side=k.Put(s,"36037",Zone.SideSchemes);s.Cards[side].Counters["threat"]=1;
            s=k.Settle(k.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:side)));
            Kit.Check(s.Cards[a].Zone==Zone.Allies && s.Cards[a].MinionSourceId==null && e.Definition(s,a).Type=="ally","return");
        });
        Storm("Possessed without eligible allies surges",()=>{
            var s=Ororo();var possession=k.Put(s,"36038",Zone.EncounterDeck);var next=k.Top(s,Zone.EncounterDeck,"01103");
            s=k.Settle(e.RevealEncounter(s,possession));
            Kit.Check(s.Zones[Zone.Minions].Contains(next) && s.Cards[possession].Zone==Zone.EncounterDiscard,"surge");
        });
        Storm("Weather crosses seats and Possessed engages the ally's controller",()=>{
            var s=e.Create("weather-seats",7,setup:weatherSetup with {Seats=[new("spider-man","spider-man-justice-core")]});
            while(s.Phase==Phase.Mulligan)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            s=k.Settle(Swap(s,"36004"));
            s.CurrentPlayer=1;var a=k.Put(s,"01002",Zone.Allies);
            Kit.Check(e.Value(s,a,Stat.Attack)==e.Definition(s,a).Attack+1,"active on second seat");
            s.CurrentPlayer=0;var p=k.Put(s,"36038",Zone.EncounterDeck);
            s=k.Settle(e.RevealEncounter(s,p));Kit.Check(GameEngine.EngagedPlayer(s,a)==s.Players[1],"engaged controller");
            var side=k.Put(s,"36037",Zone.SideSchemes);s.Cards[side].Counters["threat"]=1;
            s=k.Settle(k.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:side)));
            Kit.Check(s.ZonesOf(1)[Zone.Allies].Contains(a),"returned to second seat");
        });
        Storm("Flash Freeze under Blizzard blanks a guard during an attack",()=>{
            var s=k.Settle(Swap(Ororo(),"36005"));var m=k.Put(s,"01101",Zone.Minions);
            var card=k.Put(s,"36012",Zone.Hand);var cost=k.Put(s,"36027",Zone.Hand);
            s=e.ActivateEnemy(s,s.Villain.CardId,true);
            while(s.Acknowledgment!=null)s=k.Ack(s);
            Kit.Check(e.InterruptOptions(s).Contains(card),"defense offered");
            s=k.Apply(Resume(s),new(CommandKind.Interrupt,s.Player.Id,card,DecisionId:s.Window!.Id,CardIds:[cost]));
            s=k.Settle(s);Kit.Check(GameEngine.TextBlanked(s,m),"special resolved");
        });
        Storm("Leadership Skill modifies ally thwarts and Gentle takes extra consequence against villains",()=>{
            var s=Ororo();var skill=k.Put(s,"36019",Zone.Upgrades);s.Cards[skill].Counters["leadership"]=3;
            var gentle=k.Put(s,"36016",Zone.Allies);
            s=k.Settle(k.Apply(s,new(CommandKind.AllyThwart,s.Player.Id,gentle,s.MainScheme.CardId)),useInterrupt:true);
            Kit.Check(s.MainScheme.Threat==2 && s.Cards[skill].Counters["leadership"]==2,"boosted thwart");
            Operations.Ready(s,gentle);var dmg=s.Cards[gentle].Damage;
            s=k.Settle(k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,gentle,s.Villain.CardId)));
            Kit.Check(s.Cards[gentle].Damage==dmg+2 || s.Cards[gentle].Zone==Zone.PlayerDiscard,"extra damage");
        });
        Storm("imported decks",()=>Stress(e,"storm","storm","cyclops"));
        void Gambit(string name,Action body)=>tests.Add(("C15.5 "+name,()=>{body();return Task.CompletedTask;}));
        GameState Remy(bool hero=true)
        {
            var s=k.Start(c.FirstSetup((h,_)=>h=="gambit","rhino")! with {Modules=["exodus"]},7,hero);
            k.ClearHand(s);s.MainScheme.Threat=5;s.MainScheme.Limit=100;return s;
        }
        GameState Throw(GameState s,string code,string? target=null)
        {
            var id=s.Player.IdentityId;var card=k.Put(s,code,Zone.Hand);
            var paid=new[]{"37022","37023"}.Take(code=="37007"?2:1).Select(c=>k.Put(s,c,Zone.Hand)).ToList();
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));
            s=k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:paid));
            Kit.Check(e.InterruptOptions(s).Contains(id),"Throw de Card offered");
            return k.Apply(Resume(s),new(CommandKind.Interrupt,s.Player.Id,id,DecisionId:s.Window!.Id));
        }
        Gambit("Royal Flush spends before gaining charge, all three instances and reset",()=>{
            foreach(var n in new[]{1,2,3,4})
            {
                var s=Remy();var id=s.Player.IdentityId;s.Cards[id].Counters["charge"]=n-1;
                s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
                Kit.Check(!e.CanUseAbility(s,id),"once per round");
                s=Throw(s,"37007");
                var amount=Math.Min(3,n);Kit.Check(s.Decision!.Options.Count==amount+1,"only existing counters");
                var zero=k.Settle(k.Choose(Resume(s),"0"));Kit.Check(zero.Villain.Health==14 && zero.Cards[id].Counters["charge"]==n+1,"zero");
                s=k.Settle(k.Choose(Resume(s),amount.ToString()));
                Kit.Check(s.Villain.Health==14-3*amount && s.Cards[id].Counters["charge"]==n+1-amount,"all three instances");
                s=Play(s,"37006",s.Villain.CardId,"37022");
                Kit.Check(s.Villain.Health==10-3*amount,"no bonus carried into next attack");
            }
        });
        Gambit("Charged Card ranged piercing overkill and Rogue discount",()=>{
            var s=Remy();s.Cards[s.Player.IdentityId].Counters["charge"]=3;
            var rogue=k.Put(s,"37002",Zone.Hand);Kit.Check(e.Cost(s,rogue)==1,"discount");
            var m=k.Put(s,"01101",Zone.Minions);s.Cards[m].Status.Tough=1;
            s=k.Settle(k.Choose(Throw(s,"37006",m),"3"));
            Kit.Check(s.Cards[m].Zone==Zone.EncounterDiscard && s.Villain.Health==7+e.Definition(s,m).Health && e.Cost(s,rogue)==4,$"pierce and overkill {s.Cards[m].Zone}, {s.Villain.Health} expected {7+e.Definition(s,m).Health}, cost {e.Cost(s,rogue)}");
        });
        Gambit("Remy sees only top two and Thieves Guild clears the rest",()=>{
            var s=Remy(false);var guild=k.Put(s,"37003",Zone.Supports);
            var keep=k.Top(s,Zone.EncounterDeck,"01103");var discard=k.Top(s,Zone.EncounterDeck,"01102");
            s.MainScheme.Threat=e.BoostIcons(s,discard)+1;
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
            Kit.Check(s.Decision!.Options.Select(o=>o.Value).SequenceEqual(new[]{discard,keep}),"top two only");
            s=k.Settle(k.Choose(Resume(s),discard),choose:x=>x.Decision!.Options[0].Value);
            Kit.Check(s.Zones[Zone.EncounterDeck][0]==keep && !s.Cards[guild].Ready && s.MainScheme.Threat==0 && s.Zones[Zone.Hand].Count==1,"discard, remove and draw");
        });
        Gambit("Creole Charmer clears and confuses",()=>{
            var s=Remy(false);s.MainScheme.Threat=3;s=Play(s,"37009",s.MainScheme.CardId,"37022");
            Kit.Check(s.MainScheme.Threat==0 && s.Villain.Status.Confused==1,"confused");
        });
        Gambit("Bishop responds only to attacks against his controller", () =>
        {
            var setup = c.FirstSetup((h, _) => h == "gambit", "rhino")! with
                { Seats = [new("spider-man", "spider-man-justice-core")] };
            var s = e.Create("bishop-team", 7, setup: setup);
            while (s.Phase == Phase.Mulligan) s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Settle(s);
            var bishop = k.Put(s, "37011", Zone.Allies);
            foreach (var seat in new[] { 1, 0 })
            {
                s.CurrentPlayer = seat;
                var minion = k.Put(s, "01101", Zone.Minions);
                s = k.Settle(e.ActivateEnemy(s, minion, true), choose: st =>
                    st.Decision!.Options.Any(o => o.Value == "use") ? "use" : null);
                Kit.Check(s.Cards[bishop].Counters.GetValueOrDefault("energy") == 1 - seat, $"attack on seat {seat}");
            }
        });
        Gambit("Herald of Avalon finds Exodus and Shield replaces defeat without re-entry",()=>{
            var s=Remy();var side=k.Put(s,"37033",Zone.SideSchemes);s.Cards[side].Counters["threat"]=1;
            s=k.Settle(k.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:side)));
            var m=s.Zones[Zone.Minions].Single(c=>s.Cards[c].DefinitionId=="37032");
            var shield=s.Zones[Zone.Attachments].Single(a=>s.Cards[a].AttachedTo==m);
            s.Cards[m].Damage=e.Value(s,m,Stat.HitPoints)-1;s.Cards[m].Status.Confused=1;
            var other=k.Put(s,"33006",Zone.Upgrades);s.Cards[other].AttachedTo=m;
            s=Play(Resume(s),"37014",m,"37022","37023");
            Kit.Check(s.Cards[m].Zone==Zone.Minions && s.Cards[m].Damage==0 && s.Cards[m].Status.Confused==1,"same minion healed");
            Kit.Check(s.Cards[shield].Zone==Zone.EncounterDiscard && s.Cards[other].AttachedTo==m && s.MainScheme.Threat==5,"only Shield left play");
        });
        Gambit("Guild Business costs an exhaust and energy, cancellation leaves both",()=>{
            var s=Remy(false);var o=k.Put(s,"37025",Zone.EncounterDeck);var cost=k.Put(s,"37022",Zone.Hand);
            s=k.Settle(e.RevealEncounter(s,o));s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,o));
            var cancel=k.Apply(Resume(s),new(CommandKind.CancelPayment,s.Player.Id));
            Kit.Check(cancel.Cards[s.Player.IdentityId].Ready && cancel.Zones[Zone.Hand].Contains(cost),"cancelled");
            s=k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,o,CardIds:[cost]));
            Kit.Check(!s.Cards[s.Player.IdentityId].Ready && s.Cards[o].Zone==Zone.Removed,"paid");
        });
        Gambit("Acolyte Frenzy boost stuns and confuses",()=>{
            var s=Remy();k.Top(s,Zone.EncounterDeck,"37035");s=k.Settle(e.ActivateEnemy(s,s.Villain.CardId,true));
            Kit.Check(s.Player.Status.Stunned==1 && s.Player.Status.Confused==1,"boost");
        });
        Gambit("imported decks",()=>Stress(e,"gambit","gambit","phoenix"));
        void Rogue(string name,Action body)=>tests.Add(("C15.6 "+name,()=>{body();return Task.CompletedTask;}));
        var rogueSetup=c.FirstSetup((h,_)=>h=="rogue","rhino")! with {Modules=["reavers"]};
        GameState Anna(bool hero=true)
        {
            var s=k.Start(rogueSetup,7,hero);k.ClearHand(s);s.MainScheme.Threat=5;s.MainScheme.Limit=100;return s;
        }
        GameState Touch(GameState s,string host)
        {
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
            Kit.Check(s.Decision!.Options.All(o=>o.Value!=s.Player.IdentityId),"cannot touch self");
            return k.Choose(Resume(s),host);
        }
        Rogue("find Touched, gain retaliate and keep gained traits after Withdrawn",()=>{
            var s=Anna();var id=s.Player.IdentityId;var t=k.Find(s,"38002");var v=s.Villain.CardId;
            Kit.Check(s.Cards[t].Zone==Zone.SetAside,"setup");
            Move(s,t,Zone.PlayerDiscard);k.Put(s,"38004",Zone.Upgrades);var atk=e.Value(s,id,Stat.Attack);
            s=Touch(s,v);
            Kit.Check(s.Cards[t].AttachedTo==v && e.HasKeyword(s,id,Keyword.Retaliate) && e.Value(s,id,Stat.Attack)==atk+1,"attached");
            s=Play(s,"38006",v,"38021","38022");Kit.Check(s.Villain.Health==8 && s.Villain.Status.Stunned==1,"Southern Cross");
            s.TurnUses.Remove("change-form");s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            Kit.Check(s.Cards[t].Zone==Zone.SetAside && s.Cards[t].AttachedTo==null && e.HasTrait(s,id,"Criminal"),"withdraw and keep traits");
        });
        Rogue("Energy Transfer moves the single Touched, heals and readies",()=>{
            var s=Anna();var id=s.Player.IdentityId;var ally=k.Put(s,"38003",Zone.Allies);var t=k.Find(s,"38002");
            s=Touch(s,ally);Kit.Check(e.HasTrait(s,id,"Aerial"),"ally grants Aerial");
            s=Play(s,"38005",s.MainScheme.CardId,"38021");Kit.Check(s.MainScheme.Threat==0,"Aerial bonus");
            s.Player.Health-=2;Exhaust(s,id);s=Play(s,"38007",s.Villain.CardId,"38022");
            Kit.Check(s.Cards[t].AttachedTo==s.Villain.CardId && !e.HasTrait(s,id,"Aerial") && s.Cards[id].Ready && s.Player.Health==s.Player.MaxHealth && s.Villain.Health==12,"moved");
        });
        Rogue("minion overkill survives target departure and discards Touched",()=>{
            var s=Anna();var id=s.Player.IdentityId;var m=k.Put(s,"01101",Zone.Minions);var t=k.Find(s,"38002");
            s=Touch(s,m);Kit.Check(e.HasKeyword(s,id,Keyword.Overkill),"overkill");
            s=Play(s,"38006",m,"38021","38022");
            Kit.Check(s.Villain.Health==11 && s.Cards[t].Zone==Zone.PlayerDiscard && e.HasTrait(s,id,"Hydra") && !e.HasKeyword(s,id,Keyword.Overkill),"host gone");
        });
        Rogue("Bulletproof Belle prevents all attack damage and grants Tough",()=>{
            var s=Anna();s=Touch(s,s.Villain.CardId);var belle=k.Put(s,"38008",Zone.Hand);var cost=k.Put(s,"38021",Zone.Hand);
            s=e.ActivateEnemy(s,s.Villain.CardId,true);
            while(s.Acknowledgment!=null)s=k.Ack(s);
            s=k.Settle(k.Apply(Resume(s),new(CommandKind.Interrupt,s.Player.Id,belle,DecisionId:s.Window!.Id,CardIds:[cost])));
            Kit.Check(s.Player.Health==s.Player.MaxHealth && s.Player.Status.Tough==1,"prevent then Tough");
        });
        Rogue("Gambit hero grants stalwart and Superpower Adaptation returns the event to its owner",()=>{
            var s=e.Create("partners",7,setup:rogueSetup with {Seats=[new("gambit","gambit-justice")]});
            while(s.Phase==Phase.Mulligan)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);s.CurrentPlayer=1;s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            var partner=s.Player.IdentityId;var card=k.Put(s,"37006",Zone.PlayerDiscard);k.Put(s,"37014",Zone.PlayerDiscard);
            s.CurrentPlayer=0;s.TurnUses.Remove("change-form");s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            s=Touch(s,partner);Kit.Check(e.HasKeyword(s,s.Player.IdentityId,Keyword.Stalwart),"stalwart");
            s=Play(s,"38009");
            Kit.Check(s.Zones[Zone.Hand].Contains(card) && s.Cards[card].OwnerId==s.Players[1].Id,"borrowed signature");
            var cost=k.Put(s,"38021",Zone.Hand);
            s=k.Apply(Resume(s),new(CommandKind.InitiatePlay,s.Player.Id,card,s.Villain.CardId));
            s=k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,s.Villain.CardId,CardIds:[cost])));
            Kit.Check(s.ZonesOf(1)[Zone.PlayerDiscard].Contains(card) && !s.Zones[Zone.PlayerDiscard].Contains(card),"owner discard");
        });
        Rogue("Karma creates a blank ally until she leaves play",()=>{
            var s=Anna();var m=k.Put(s,"01103",Zone.Minions);
            s=Play(s,"38011",null,"38021","38022");
            Kit.Check(s.Zones[Zone.Allies].Contains(m) && e.Definition(s,m).AttackConsequence==2,"controlled");
            var karma=k.Find(s,"38011");s.Cards[karma].Damage=e.Value(s,karma,Stat.HitPoints)-1;
            s=k.Settle(k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,karma,s.Villain.CardId)));
            Kit.Check(s.Zones[Zone.Minions].Contains(m) && e.Definition(s,m).Type=="minion","released");
        });
        Rogue("Med Lab captures a consequential defeat and replays the ally exhausted",()=>{
            var s=Anna();var lab=k.Put(s,"38028",Zone.Supports);var ally=k.Put(s,"01041",Zone.Allies);
            s.Cards[ally].Damage=e.Value(s,ally,Stat.HitPoints)-1;s.Cards[ally].Status.Tough=0;
            s=k.Settle(k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,s.Villain.CardId)),choose:x=>x.Decision!.Options[0].Value);
            Kit.Check(s.Cards[ally].AttachedTo==lab,"captured");
            s.TurnUses.Remove("change-form");s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            Operations.Ready(s,lab);var pay=k.Put(s,"38021",Zone.Hand);
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,lab));
            s=k.Settle(k.Apply(Resume(s),new(CommandKind.PlayCard,s.Player.Id,ally,CardIds:[pay])));
            Kit.Check(s.Zones[Zone.Allies].Contains(ally) && !s.Cards[ally].Ready,"played exhausted");
        });
        Rogue("Mystique shuffles Misled into the player deck and it stays in hand",()=>{
            var s=Anna();var m=k.Put(s,"38025",Zone.EncounterDeck);s=k.Settle(e.RevealEncounter(s,m));
            var card=s.Zones[Zone.PlayerDeck].Single(c=>s.Cards[c].DefinitionId=="38027");
            s.Zones[Zone.PlayerDeck].Remove(card);s.Zones[Zone.PlayerDeck].Insert(0,card);
            s.MainScheme.Threat=1;var draw=k.Put(s,"01091",Zone.Supports);
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,draw)));
            Kit.Check(s.Zones[Zone.Hand].Contains(card) && s.MainScheme.Threat==3,"Misled remains");
        });
        Rogue("Klaw setup defers Reaver responses until after mulligan",()=>{
            var setup=GameSetup.Default with {Scenario="klaw", Modules=["reavers"]};
            var seen=new HashSet<string>();
            for(uint seed=1;seed<=100 && seen.Count<2;seed++)
            {
                var s=e.Create("setup",seed,setup:setup);
                var minion=s.Zones[Zone.Minions].FirstOrDefault();
                if(minion is null || s.Cards[minion].DefinitionId is not ("38030" or "38031")) continue;
                var code=s.Cards[minion].DefinitionId;
                var threat=s.MainScheme.Threat;
                var health=s.Player.Health;
                s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
                Kit.Check(code=="38030" ? s.MainScheme.Threat==threat+1 : s.Player.Health==health-1,"response resolves once");
                seen.Add(code);
            }
            Kit.Check(seen.Count==2,"both Reavers entered during setup");
        });
        Rogue("Reavers find enhancements, block damage and discard after an attack",()=>{
            var s=Anna();var m=k.Put(s,"38032",Zone.EncounterDeck);s=k.Settle(e.RevealEncounter(s,m));
            var a=s.Zones[Zone.Attachments].Single(c=>s.Cards[c].AttachedTo==m);
            s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:m)));
            Kit.Check(s.Cards[m].Damage==0,"immune");
            s=k.Settle(e.ActivateEnemy(s,m,true));Kit.Check(s.Cards[a].Zone==Zone.EncounterDiscard,"one attack");
        });
        Rogue("Skullbuster and Bonebreaker resolve their engagement effects",()=>{
            var s=Anna();var m=k.Put(s,"38030",Zone.EncounterDeck);s=k.Settle(e.RevealEncounter(s,m));
            Kit.Check(s.MainScheme.Threat==6 && s.Cards[m].Status.Tough==1,"threat and tough");
            var hp=s.Player.Health;s=k.Settle(e.RevealEncounter(s,k.Put(s,"38031",Zone.EncounterDeck)));
            Kit.Check(s.Player.Health<=hp-2,"indirect and Teamwork");
        });
        Storm("Weather reaches all four X-Men seats", () =>
        {
            var s = e.Create("weather-team", 7, setup: weatherSetup with
            {
                Seats = [new("cyclops", "cyclops-leadership"), new("phoenix", "phoenix-justice"), new("wolverine", "wolverine-aggression")]
            });
            while (s.Phase == Phase.Mulligan) s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Settle(s);
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            s = k.Settle(Swap(s, "36004"));
            s.CurrentPlayer = 1;
            var target = k.Put(s, "01101", Zone.Minions);
            var tactic = k.Put(s, "33006", Zone.Upgrades);
            s.Cards[tactic].AttachedTo = target;
            string[] allies = ["01066", "01068", "01058", "01050"];
            for (int seat = 0; seat < 4; seat++)
            {
                s.CurrentPlayer = seat;
                Kit.Check(e.Value(s, target, Stat.Attack) == e.Definition(s, target).Attack, $"Tactic offsets Thunderstorm in seat {seat}");
                var ally = k.Put(s, allies[seat], Zone.Allies);
                Kit.Check(e.Definition(s, ally).Type == "ally", allies[seat]);
                Kit.Check(e.Value(s, ally, Stat.Attack) == e.Definition(s, ally).Attack + 1, $"Weather in seat {seat}");
            }
        });
        Rogue("imported decks",()=>Stress(e,"rogue","rogue","cyclops"));
    }

    static void Stress(GameEngine e,string pack,string hero,string earlier)
    {
        var c=e.Catalog;var fuzz=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
        var pool=c.Definitions.Values.Where(d=>c.Supported.Contains(d.Id) && (DeckRules.Aspects.Contains(d.Aspect)||d.Aspect=="basic")
            && d.Type is "event" or "ally" or "support" or "upgrade" or "resource").OrderBy(d=>d.Id).ToArray();
        foreach(var identity in new[]{hero,earlier})foreach(var aspect in DeckRules.Aspects)
        {
            var cards=DeckRules.Signature(c,identity);
            int Count()=>cards.Where(x=>!c.Definitions[x.Key].Permanent).Sum(x=>x.Value);
            foreach(var d in pool.Where(d=>d.Aspect==aspect||d.Aspect=="basic").OrderByDescending(d=>d.PackCode==pack))
            {
                if(Count()>=50)break;
                if(cards.Keys.Any(k=>c.Definitions[k].Name==d.Name))continue;
                cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,50-Count());
                if(DeckRules.Validate(c,identity,aspect,cards).Errors.Any(x=>!x.StartsWith("A deck has ")))cards.Remove(d.Id);
            }
            var check=DeckRules.Validate(c,identity,aspect,cards);
            Kit.Check(check is {IsValid:true,Count:50},identity+" "+aspect+" "+string.Join("; ",check.Errors));
            foreach(var d in pool.Where(d=>d.PackCode==pack && (d.Aspect==aspect || d.Aspect=="basic") && DeckRules.TeamUp(d)==null))
                Kit.Check(cards.ContainsKey(d.Id) || cards.Keys.Any(k=>c.Definitions[k].Name==d.Name),d.Name+" missing");
            var setup=c.FirstSetup((h,_)=>h==identity,"ultron")! with {Deck="2000000300",DeckList=new("Cycle six",aspect,cards,"test")};
            for(uint seed=1;seed<=4;seed++)
            {
                var game=fuzz.Play(setup,seed,coverage);
                Kit.Check(game.Passed,$"{identity} {aspect} seed {seed}: {game.Failure}");
            }
        }
    }
}
