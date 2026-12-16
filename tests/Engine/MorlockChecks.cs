using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class MorlockChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C17.4 " + name, () => { body(); return Task.CompletedTask; }));
        GameSetup Setup(bool expert = false) => k.Setup("spider-man", "morlock-siege") with { Difficulty = expert ? "expert" : "standard" };
        GameState Run(GameState s, params Effect[] effects)
        {
            s.Queue.InsertRange(0, effects);
            s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []);
            return k.Ack(s);
        }
        Test("Morlock Siege randomizes all seven Marauders on the correct side", () =>
        {
            foreach (var expert in new[] { false, true })
            {
                var seen = new HashSet<string>();
                for (uint seed = 1; seed <= 100 && seen.Count < 7; seed++)
                {
                    var s = k.Start(Setup(expert), seed);
                    var villain = s.Cards[s.Villain.CardId].DefinitionId;
                    seen.Add(villain);
                    var deck = s.Zones[Zone.SetAside].Where(c => e.Definition(s, c).Type == "villain").ToList();
                    Kit.Check(deck.Count == 6 && s.Zones[Zone.Villain].Count == 1, "one active villain");
                    Kit.Check(deck.Append(s.Villain.CardId).All(c => s.Cards[c].DefinitionId.EndsWith(expert ? "b" : "a")), "difficulty face");
                    Kit.Check(s.Zones[Zone.Environments].Any(c => s.Cards[c].DefinitionId == (expert ? "40081b" : "40081a")), "Routed");
                    Kit.Check(s.Zones[Zone.SetAside].Count(c => s.Cards[c].DefinitionId == "40079") == 4 &&
                        s.Zones[Zone.SetAside].Any(c => s.Cards[c].DefinitionId == "40080"), "set aside");
                    Kit.Check(e.Restore(e.Checkpoint(s)).Zones[Zone.SetAside].SequenceEqual(s.Zones[Zone.SetAside]), "deck order");
                }
                Kit.Check(seen.Count == 7, "seed coverage " + seen.Count);
            }
        });

        Test("Route three villains, clearing attachments and statuses and increasing expert retaliate", () =>
        {
            var s = k.Start(Setup(true), 7, hero: true);
            for (int i = 1; i <= 3; i++)
            {
                var old = s.Villain.CardId;
                s.Villain.Status.Confused = 1;
                var attachment = k.Put(s, "40082", Zone.Attachments);
                s.Cards[attachment].AttachedTo = old;
                s.Cards[old].Counters["test"] = 1;
                s = Run(s, new Effect(EffectKind.Damage, s.Player.IdentityId, old, s.Villain.Health, Detail: "damage"));
                Kit.Check(s.Cards[old].Zone == Zone.Captured && s.Cards[old].Counters.Count == 0 &&
                    s.Cards[attachment].Zone == Zone.EncounterDiscard && s.Villain.Status.Confused == 0, "route " + i);
                if (i == 3) break;
                Kit.Check(e.KeywordValue(s, s.Villain.CardId, Keyword.Retaliate) == i, "retaliate " + i);
                Kit.Check(s.Activation != null || s.Queue.Any(x => x.Kind == EffectKind.Activate), "new villain activates");
                s = k.Settle(s);
                s.Player.Health = s.Player.MaxHealth;
                s.Villain.Status.Tough = 0;
            }
            Kit.Check(s.Phase == Phase.GameOver && s.Result == "Victory", "third defeat");
        });

        Test("Assault uses ATK and attack consequential damage while remaining a thwart", () =>
        {
            var s = k.Start(Setup(), 7, hero: true);
            var side = k.Put(s, "40087", Zone.SideSchemes);
            s.Cards[side].Counters["threat"] = 10;
            s.Player.Status.Stunned = 1;
            s = k.Settle(k.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: side)));
            Kit.Check(s.Cards[side].Counters["threat"] == 8 && s.Player.Status.Stunned == 1, "hero thwart");
            var ally = k.Put(s, "01011", Zone.Allies);
            var amount = e.Value(s, ally, Stat.Attack);
            s = k.Settle(k.Apply(s, new(CommandKind.AllyThwart, s.Player.Id, ally, side)));
            Kit.Check(s.Cards[side].Counters["threat"] == 8 - amount && s.Cards[ally].Damage == e.Value(s, ally, Stat.AttackConsequence), "ally thwart");
        });
        Test("Knock counters give two solo Morlocks tough, threat advancement does not, and losing both ends the game", () =>
        {
            foreach (var knock in new[] { false, true })
            {
                var s = k.Start(Setup(), 12, hero: true);
                var main = s.MainScheme.CardId;
                if (knock)
                {
                    for (int i = 0; i < 3; i++)
                        s = k.Settle(Run(s, new Effect(EffectKind.VillainPhaseStepOneEnded, main)));
                }
                else s = k.Settle(Run(s, new Effect(EffectKind.AddThreat, main, main, e.MainSchemeLimit(s))));
                var allies = s.Zones[Zone.Allies].ToArray();
                Kit.Check(allies.Length == 2 && allies.All(c => s.Cards[c].Status.Tough == (knock ? 1 : 0)), "solo Morlocks");
                Kit.Check(s.Cards[k.Find(s, "40080")].Zone == Zone.EncounterDeck, "Hide shuffled");
                var enemy = k.Put(s, "01101", Zone.Minions);
                s = Run(s, new Effect(EffectKind.Activate, enemy, Detail: "attack"));
                Kit.Check(s.Decision?.Options.Count == 2, "choose Morlock");
                s = k.Settle(k.Choose(s, allies[1]));
                Kit.Check(s.Cards[allies[1]].Damage == (knock ? 0 : 1) && s.Player.Health == s.Player.MaxHealth, "direct damage");
                foreach (var c in allies)
                {
                    s.Cards[c].Status.Tough = 0;
                    s = k.Settle(Run(s, new Effect(EffectKind.DamageFriendly, enemy, c, 5)));
                }
                Kit.Check(s.Result == "Defeat", "last Morlock");
            }
        });

        Test("A second seat can defend a Morlock and overkill reaches the defending ally's controller", () =>
        {
            var s = k.Start(Setup() with { Seats = [new("hulk", "hulk-aggression")] }, 12);
            while (s.Phase == Phase.Mulligan)
                s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            var main = s.MainScheme.CardId;
            s = k.Settle(Run(s, new Effect(EffectKind.AddThreat, main, main, e.MainSchemeLimit(s))));
            var original = s.Zones[Zone.Allies].Single();
            var defender = AsPlayer(s, 1, () => k.Put(s, "01011", Zone.Allies));
            s.Cards[defender].Damage = e.HitPoints(s, defender) - 1;
            var enemy = k.Put(s, "01102", Zone.Minions);
            s = Run(s, new Effect(EffectKind.Activate, enemy, Detail: "attack-overkill"));
            Kit.Check(s.Activation?.AttackedAllyId == original && e.Defenders(s).Contains(defender), "direct target and defenders");
            s = k.Settle(e.Restore(e.Checkpoint(s)), defender: defender);
            Kit.Check(s.Cards[original].Damage == 0 && s.Cards[defender].Zone == Zone.PlayerDiscard &&
                s.Players[1].Health == s.Players[1].MaxHealth - 2 && s.Player.Health == s.Player.MaxHealth, $"overkill controller {s.Cards[original].Damage} {s.Cards[defender].Zone} {s.Players[1].Health} {s.Player.Health} {e.Definition(s,enemy).Attack}");
        });
        Test("A matching unique Marauder is discarded and replaced by a facedown card", () =>
        {
            var s = k.Start(Setup(), 12);
            var name = e.Definition(s, s.Villain.CardId).Name;
            var matching = s.Zones[Zone.EncounterDeck].Single(c => e.Definition(s, c).Name == name);
            var count = s.Zones[Zone.DealtEncounter].Count;
            s = k.Settle(Run(s, new Effect(EffectKind.RevealCard, matching)));
            Kit.Check(s.Cards[matching].Zone == Zone.EncounterDiscard && s.Zones[Zone.DealtEncounter].Count == count + 1, "unique replacement");
        });
        tests.Add(("C17.5 Same Marauder must be defeated twice with minions on each stage", () =>
        {
            foreach (var difficulty in new[] {"standard","expert"})
            {
                var s = k.Start(k.Setup("spider-man","on-the-run") with {Difficulty=difficulty}, 12);
                var v = s.Villain.CardId;
                var hp = s.Villain.Health;
                Kit.Check(s.Zones[Zone.Minions].Count == 1 && s.Zones[Zone.EncounterDeck].All(c=>e.Definition(s,c).Name!=e.Definition(s,v).Name), "search");
                Kit.Check(e.HasKeyword(s,s.Zones[Zone.Minions][0],Keyword.Steady), "steady");
                s = k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,v,hp,Detail:"damage")));
                Kit.Check(s.Result == "InProgress" && s.Villain.CardId == v && s.Villain.Health == hp + 6 && s.Villain.Status.Tough == 1, $"captor {s.Result} {hp} {s.Villain.Health} {s.Villain.Status.Tough} {s.Cards[s.MainScheme.CardId].DefinitionId}");
                Kit.Check(s.Zones[Zone.Minions].Count == 2 && s.Zones[Zone.Minions].All(m=>e.HasKeyword(s,m,Keyword.Guard)), "guard");
                s.Villain.Status.Tough = 0;
                s = k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,v,hp+6,Detail:"damage")));
                Kit.Check(s.Result == "Victory", "second defeat");
            }
            return Task.CompletedTask;
        }));
        tests.Add(("C17.5 Captor redirects attacks and losing the first main scheme ends play", () =>
        {
            var s = k.Start(k.Setup("spider-man","on-the-run"), 3, hero:true);
            var first = s.MainScheme.CardId;
            var threat = s.MainScheme.Threat;
            s = k.Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")));
            Kit.Check(s.MainScheme.Threat > threat && s.Player.Health == s.Player.MaxHealth,"scheme instead");
            s = k.Settle(Run(s,new Effect(EffectKind.AddThreat,first,first,e.MainSchemeLimit(s))));
            Kit.Check(s.MainScheme.CardId == first && s.Result == "Defeat","first stage defeat");
            return Task.CompletedTask;
        }));
        tests.Add(("C17.6 Juggernaut carries momentum and Helmet across stages", () =>
        {
            foreach (var difficulty in new[] {"standard","expert"})
            {
                var s = k.Start(k.Setup("spider-man","juggernaut") with {Difficulty=difficulty}, 12);
                var v = s.Villain.CardId;
                Kit.Check(e.HasKeyword(s,v,Keyword.Stalwart) && e.HasKeyword(s,v,Keyword.Overkill) && s.Villain.Status.Tough == 1, "helmet");
                Kit.Check(s.Cards[v].Counters["momentum"] == 1 && e.Value(s,v,Stat.Attack) == e.Definition(s,v).Attack+1,"momentum");
                s.Villain.Status.Tough=0;
                s = k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,v,s.Villain.Health,Detail:"damage")));
                Kit.Check(s.Villain.CardId != v && s.Cards[s.Villain.CardId].Counters["momentum"] == 2, "carried momentum");
            }
            return Task.CompletedTask;
        }));
        tests.Add(("C17.6 Hope is optional outside her scenarios, can be rescued and must survive", () =>
        {
            foreach (var scenario in new[]{"rhino","juggernaut"})
            {
                var setup = k.Setup("spider-man",scenario);
                var s = k.Start(setup with {Modules=[..setup.Modules,"hope_summers"]}, 12,hero:true);
                var ally = s.Zones[Zone.Allies].Single(c=>s.Cards[c].DefinitionId == "40130");
                Kit.Check(e.Value(s,ally,Stat.Attack)==e.Value(s,s.Player.IdentityId,Stat.Attack),"mirror");
                var captive = s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="40131");
                s = k.Settle(Run(s,new Effect(EffectKind.RevealCard,captive)));
                Kit.Check(!s.Cards[ally].Ready && !CanReady(s,ally,true),"captured");
                s = k.Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,captive,99)));
                Kit.Check(CanReady(s,ally,true),"rescued");
                s = k.Settle(Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,ally,99)));
                Kit.Check(s.Result=="Defeat","hope lost");
            }
            return Task.CompletedTask;
        }));
        tests.Add(("C17.5 Get Nasty reveals Ruckus and stuns every character", () =>
        {
            var s = k.Start(k.Setup("spider-man","on-the-run"), 3);
            var ally = k.Put(s,"01002",Zone.Allies);
            var nasty = s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="40117");
            var ruckus = s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="40115");
            s = Run(s,new Effect(EffectKind.RevealCard,nasty));
            s = k.Settle(s,choose:x=>x.Decision!.Options.Any(o=>o.Value==ruckus)?ruckus:null);
            Kit.Check(s.Player.Status.Stunned == 1 && s.Cards[ally].Status.Stunned == 1 && s.Cards[ruckus].Zone==Zone.Minions,"Ruckus");
            return Task.CompletedTask;
        }));
        tests.Add(("C17.6 Black Tom cannot be damaged until the last Willow is gone", () =>
        {
            var s = k.Start(k.Setup("spider-man","juggernaut"), 3);
            var tom = s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="40132");
            s = k.Settle(Run(s,new Effect(EffectKind.RevealCard,tom)));
            var willow = s.Zones[Zone.Minions].Single(c=>s.Cards[c].DefinitionId=="40133");
            s = k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,tom,1,Detail:"damage")));
            Kit.Check(s.Cards[tom].Damage==0,"willow protects");
            s = k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,willow,99,Detail:"damage")));
            s = k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,tom,1,Detail:"damage")));
            Kit.Check(s.Cards[tom].Damage==1,"tom vulnerable");
            return Task.CompletedTask;
        }));
        tests.Add(("C17.6 Paying three matching resources exposes Juggernaut until he schemes", () =>
        {
            var s = k.Start(k.Setup("spider-man","juggernaut"), 4,hero:true);
            var helmet = s.Zones[Zone.Attachments].Single(c=>s.Cards[c].DefinitionId=="40122a");
            var pay = new List<string>{k.Put(s,"01089",Zone.Hand),k.Put(s,"01089",Zone.Hand)};
            s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,helmet));
            s = k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,helmet,CardIds:pay)));
            var v = s.Villain.CardId;
            Kit.Check(s.Cards[helmet].DefinitionId=="40122b" && !s.Cards[v].Counters.ContainsKey("momentum") &&
                !e.HasKeyword(s,v,Keyword.Stalwart),"exposed");
            s = k.Settle(Run(s,new Effect(EffectKind.Activate,v,Detail:"scheme")));
            Kit.Check(s.Cards[helmet].DefinitionId=="40122a" && s.Cards[v].Counters["momentum"]==1,"recovered");
            return Task.CompletedTask;
        }));
        tests.Add(("C17.7 Six experiment orders, two difficulties and deterministic stage transitions", () =>
        {
            foreach (var level in new[]{"standard","expert"})
            {
                var orders = new HashSet<string>();
                for (uint seed=1;seed<90 && orders.Count<6;seed++)
                {
                    var setup=k.Setup("spider-man","mister-sinister") with {Difficulty=level};
                    var s=k.Start(setup,seed);
                    var first=s.MainScheme.CardId;
                    var order=s.Cards[first].DefinitionId+s.Cards[s.Zones[Zone.MainSchemeDeck][0]].DefinitionId;
                    orders.Add(order);
                    Kit.Check(s.Zones[Zone.Attachments].Count==1 && s.Zones[Zone.MainSchemeDeck].Count==2,"one power");
                    Kit.Check(s.MainScheme.Threat==e.Definition(s,first).BaseThreat+(level=="expert"?2:0),"setup threat "+s.MainScheme.Threat);
                    var copy=e.Restore(e.Checkpoint(s));
                    var step=new Effect(EffectKind.AddThreat,first,first,e.MainSchemeLimit(s));
                    s=k.Settle(Run(s,step));
                    Kit.Check(e.Checkpoint(s)==e.Checkpoint(k.Settle(Run(copy,step))) && s.Zones[Zone.Attachments].Count==2,"second experiment");
                    var second=s.MainScheme.CardId;
                    s=k.Settle(Run(s,new Effect(EffectKind.AddThreat,second,second,e.MainSchemeLimit(s))));
                    Kit.Check(s.Cards[s.MainScheme.CardId].DefinitionId=="40143b" && s.Zones[Zone.DealtEncounter].Count==1,"final stage");
                    s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
                    Kit.Check(s.Activation?.AttackedAllyId is {} target && s.Cards[target].DefinitionId=="40130","attack Hope");
                }
                Kit.Check(orders.Count==6,"six orders");
            }
            return Task.CompletedTask;
        }));
        tests.Add(("C17.7 Status threat, Teleported Away and all three Setup attachments outside the lab", () =>
        {
            var s=k.Start(k.Setup("spider-man","mister-sinister"),1,hero:true);
            var main=s.MainScheme.CardId;
            var initial=s.MainScheme.Threat;
            s.Villain.Status.Tough=1;
            s=k.Settle(Run(s,new Effect(EffectKind.Draw,s.Player.IdentityId,Amount:1)));
            Kit.Check(s.MainScheme.Threat==initial+1,"status");
            var away=s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="40146");
            s=k.Settle(Run(s,new Effect(EffectKind.RevealCard,away)));
            s.Villain.Status.Tough=0;
            s=k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,1,Detail:"damage")));
            Kit.Check(s.Villain.Health==s.Villain.MaxHealth,"damage blocked");
            s=k.Start(k.Setup("spider-man","crossbones") with {Modules=["flight","super_strength","telepathy"]},1);
            Kit.Check(e.HasTrait(s,s.Villain.CardId,"Aerial") && e.HasTrait(s,s.Villain.CardId,"Brute") && e.HasTrait(s,s.Villain.CardId,"Psionic"),"setup");
            return Task.CompletedTask;
        }));
        tests.Add(("C17.8 Grasp flips on either defeat, Bomb carries threat and prevents villain defeat", () =>
        {
            foreach (bool clear in new[]{true,false})
            {
                var s=k.Start(k.Setup("spider-man","stryfe"),14,hero:true);
                var grasp=s.Zones[Zone.SideSchemes].Single();
                var hope=s.Zones[Zone.Allies].Single();
                Kit.Check(e.SchemeTargets(s,hope).SequenceEqual([grasp]) && s.Cards[grasp].Counters["threat"]==10,"grasp");
                var v=s.Villain.CardId;
                s=k.Settle(Run(s,clear ? new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,grasp,10) :
                    new Effect(EffectKind.Damage,s.Player.IdentityId,v,s.Villain.Health,Detail:"damage")));
                Kit.Check(s.Cards[grasp].DefinitionId=="40168b" && s.Cards[grasp].Counters["threat"]==(clear?3:13),"flip");
                Kit.Check(e.HasKeyword(s,s.Villain.CardId,Keyword.Stalwart) && e.HandSize(s)==7,"left to your fate");
                v=s.Villain.CardId;
                if (s.Zones[Zone.Attachments].Any(c=>s.Cards[c].DefinitionId=="40169"))
                {
                    s=k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,v,1,Detail:"damage")));
                    Kit.Check(s.Player.Health==s.Player.MaxHealth-1,"transferal");
                }
                s=k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,v,s.Villain.Health,Detail:"damage")));
                Kit.Check(s.Villain.CardId==v && s.Result=="InProgress",$"protected {clear} {s.Result} {s.BoundaryReason}");
                s=k.Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,grasp,99)));
                Kit.Check(s.Cards[grasp].Zone==Zone.VictoryDisplay && (clear ? s.Villain.CardId!=v : s.Result=="Victory"),"released");
            }
            return Task.CompletedTask;
        }));
        tests.Add(("C17.8 Spider-Sense changes X and Backflip prevents the calculated damage packet", () =>
        {
            foreach (var draw in new[]{true,false})
            {
                var s=k.Start(k.Setup("spider-man","stryfe"),19,hero:true);
                k.ClearHand(s);
                var back=k.Put(s,"01003",Zone.Hand);
                k.Put(s,"01004",Zone.Hand);
                k.Put(s,"40006",Zone.Hand);
                k.Put(s,"40006",Zone.Hand);
                k.Top(s,Zone.PlayerDeck,"01005");
                s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack-noboost"));
                s=k.Choose(s,draw?"draw":"pass");
                while (s.Acknowledgment!=null) s=k.Ack(s);
                s=k.Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));
                while (s.Acknowledgment!=null) s=k.Ack(s);
                Kit.Check(s.Window?.Amount==(draw?3:2),"damage "+s.Window?.Amount);
                s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.Interrupt,s.Player.Id,back,DecisionId:s.Window!.Id)));
                Kit.Check(s.Player.Health==s.Player.MaxHealth && s.Cards[back].Zone==Zone.PlayerDiscard,"backflip");
            }
            return Task.CompletedTask;
        }));
        tests.Add(("C17.8 All six hand types and an empty hand determine Stryfe's attack", () =>
        {
            foreach (var code in new[]{"01002","01003","40006","01089","01015","01008",""})
            {
                var s=k.Start(k.Setup("spider-man","stryfe"),15,hero:true);
                k.ClearHand(s);
                if (code!="") { k.Put(s,code,Zone.Hand); k.Put(s,code,Zone.Hand); }
                s=k.Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack-noboost")));
                Kit.Check(s.Player.Health==s.Player.MaxHealth-(code==""?0:2),"X for "+code);
            }
            return Task.CompletedTask;
        }));
        tests.Add(("C17.2 Frenemies resolves when payment lacks an explicit first scheme", () =>
        {
            var result=new Fuzzer(e).Play(k.Setup("cable","rhino"),32,new Fuzzer.Coverage());
            Kit.Check(result.Passed,result.Failure??"Frenemies");
            return Task.CompletedTask;
        }));
        tests.Add(("C17.10 Domino's Pistol needs a damageable target unless stunned and always pays its discard", () =>
        {
            var s=k.Start(k.Setup("domino","mister-sinister"),2,hero:true);
            var away=s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="40146");
            s=k.Settle(Run(s,new Effect(EffectKind.RevealCard,away)));
            var pistol=k.Put(s,"40046",Zone.Upgrades);
            s.Cards[pistol].Ready=true;
            var top=k.Top(s,Zone.PlayerDeck,"01089");
            Kit.Check(!e.CanUseAbility(s,pistol),"damage prohibited");
            s.Player.Status.Stunned=1;
            s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.UseAbility,s.Player.Id,pistol)));
            Kit.Check(!s.Cards[pistol].Ready && s.Cards[top].Zone==Zone.PlayerDiscard && s.Player.Status.Stunned==0,"costs");
            return Task.CompletedTask;
        }));
        tests.Add(("C17.10 Mental Transferal finds Hope across seats and Hope follows a surviving first player", () =>
        {
            var setup=k.Setup("spider-man","stryfe") with {Seats=[new("hulk","hulk-aggression")]};
            var s=k.Start(setup,3);
            s=k.Settle(k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
            var hope=s.Zones[Zone.Allies].Single();
            var card=s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="40169");
            s.CurrentPlayer=1;
            s=k.Settle(Run(s,new Effect(EffectKind.RevealCard,card)));
            Kit.Check(s.Cards[card].AttachedTo==hope,"Hope on the other seat");
            s.CurrentPlayer=0;
            s=k.Settle(Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,s.Player.IdentityId,99)));
            Kit.Check(s.FirstPlayer==1 && s.Players[0].Eliminated && s.Cards[hope].ControllerId==s.Players[1].Id &&
                s.Cards[hope].Zone==Zone.Allies && s.Result=="InProgress","Hope survives");
            return Task.CompletedTask;
        }));
        tests.Add(("C17.10 Imported pack stress decks cover every MC40 aspect and basic card", () =>
        {
            var catalog=e.Catalog;
            var fuzzer=new Fuzzer(e);
            var coverage=new Fuzzer.Coverage();
            var pool=catalog.Definitions.Values.Where(d=>catalog.Supported.Contains(d.Id) &&
                (DeckRules.Aspects.Contains(d.Aspect) || d.Aspect=="basic") &&
                d.Type is "event" or "ally" or "support" or "upgrade" or "resource" or "player_side_scheme")
                .OrderByDescending(d=>d.PackCode=="next_evol").ThenBy(d=>d.Id).ToArray();
            var missing=pool.Where(d=>d.PackCode=="next_evol").Select(d=>d.Id).ToHashSet();
            foreach (var hero in new[]{"cable","domino","spider-man"})
            foreach (var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(catalog,hero);
                foreach (var d in pool.Where(d=>d.Aspect==aspect || d.Aspect=="basic"))
                {
                    if (cards.Keys.Any(c=>catalog.Definitions[c].Name==d.Name)) continue;
                    if (cards.Where(c=>!catalog.Definitions[c.Key].Permanent).Sum(c=>c.Value)>=40) break;
                    cards[d.Id]=1;
                    if (DeckRules.Validate(catalog,hero,aspect,cards).Errors.Any(x=>!x.StartsWith("A deck has "))) cards.Remove(d.Id);
                }
                var check=DeckRules.Validate(catalog,hero,aspect,cards);
                Kit.Check(check.IsValid,hero+" "+aspect+" "+string.Join(", ",check.Errors));
                missing.ExceptWith(cards.Keys);
                var setup=k.Setup(hero,"ultron") with {Deck="2000000300",DeckList=new("NeXt Evolution",aspect,cards,"test")};
                for (uint seed=1;seed<=2;seed++)
                {
                    var game=fuzzer.Play(setup,seed,coverage);
                    Kit.Check(game.Passed,$"{hero} {aspect} seed {seed}: {game.Failure}");
                }
            }
            Kit.Check(missing.Count==0,"missing "+string.Join(", ",missing));
            return Task.CompletedTask;
        }));
        tests.Add(("C17.10 Hidden in the Clutter triggers once with Retaliate, and I'll Take That skips Permanent upgrades", () =>
        {
            var s=k.Start(k.Setup("black-panther","on-the-run"),7,hero:true);
            var clutter=k.Put(s,"40106",Zone.Attachments);
            s.Cards[clutter].AttachedTo=s.Villain.CardId;
            s=k.Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,3,Detail:"attack")));
            Kit.Check(s.Cards[clutter].Zone==Zone.EncounterDiscard && s.Phase==Phase.Player,"Clutter resolves once without looping on Retaliate");

            s=k.Start(k.Setup("spectrum","mister-sinister") with {Modules=["telepathy"]},7,hero:true);
            var drop=k.Put(s,"01092",Zone.Upgrades);
            var card=k.Put(s,"40158",Zone.EncounterDeck);
            s=k.Settle(e.RevealEncounter(s,card));
            Kit.Check(s.Cards[drop].Zone==Zone.PlayerDiscard,"I'll Take That skips 0-cost Permanent upgrades");
            return Task.CompletedTask;
        }));
    }
}
