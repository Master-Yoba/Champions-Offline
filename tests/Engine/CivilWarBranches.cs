using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class CivilWarBranches
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        void Test(string name, Action run) => tests.Add(("C24.6 branch " + name, () => { run(); return Task.CompletedTask; }));
        var k = new Kit(e);
        GameState Stage(string scenario, bool hero = true)
        {
            var sc = e.Catalog.Scenarios[scenario];
            var s = k.Start(GameSetup.Default with { Scenario = scenario, Modules = sc.DefaultModules }, 56, hero);
            if (scenario == "iron-man-villain")
            {
                foreach (var id in s.Zones[Zone.Attachments].ToArray()) Move(s, id, Zone.EncounterDiscard);
                s.Villain.Status.Tough = 0;
            }
            k.ClearHand(s);
            return s;
        }
        GameState Resolve(GameState s, Effect effect)
        {
            s.Queue.Add(effect);
            s.Acknowledgment = new(NextId(s), "Test", "Resolve", []);
            var checkpoint = e.Checkpoint(k.Ack(s));
            GameState Finish() => k.Settle(e.Restore(checkpoint));
            var result = Finish();
            Kit.Check(e.Checkpoint(result) == e.Checkpoint(Finish()), "Replay " + effect.Kind);
            return result;
        }
        GameState Reveal(GameState s, string code) => Resolve(s, new(EffectKind.RevealCard, k.Put(s, code, Zone.Resolving)));
        int Energy(GameState s) => s.Cards[k.Find(s, "56098")].Counters.GetValueOrDefault("energy");

        Test("Iron Man gear keywords, tough and the three-Tech scheme cap", () =>
        {
            var s = Stage("iron-man-villain");
            var leader = s.Villain.CardId;
            var scheme = e.Value(s, leader, Stat.Scheme);
            s = Reveal(s, "56065");
            Kit.Check(e.HasKeyword(s, leader, Keyword.Ranged), "Ranged");
            s = Reveal(s, "56066");
            Kit.Check(e.HasTrait(s, leader, "Aerial"), "Aerial");
            s = Reveal(s, "56067");
            Kit.Check(e.HasKeyword(s, leader, Keyword.Stalwart) && s.Villain.Status.Tough == 1, "Stalwart and tough");
            s.Villain.Status.Tough = 0;
            s = Reveal(s, "56068");
            Kit.Check(e.KeywordValue(s, leader, Keyword.Retaliate) == 1 && s.Villain.Status.Tough == 1 &&
                e.Value(s, leader, Stat.Scheme) == scheme + 3, "Retaliate, tough, cap");
        });
        Test("Shield Toss and Shield Block check who holds the shield", () =>
        {
            foreach (var attached in new[] { false, true })
            foreach (var code in new[] { "56146", "56147" })
            {
                var s = Stage("captain-america-villain");
                var shield = k.Find(s, "56143");
                var ally = k.Put(s, "01084", Zone.Allies);
                var hp = s.Player.Health;
                s.Villain.Status.Tough = 0;
                if (!attached) s.Cards[shield].AttachedTo = s.Player.IdentityId;
                s = Reveal(s, code);
                var damage = attached && code == "56147" ? 2 : 0;
                Kit.Check(s.Player.Health == hp - damage && s.Cards[ally].Damage == damage &&
                    s.Cards[shield].AttachedTo == s.Villain.CardId && s.Villain.Status.Tough == (damage == 0 ? 1 : 0),
                    "Shield holder, tough and damage " + code);
                Kit.Check(s.Zones[Zone.Boost].Count(c => s.Cards[c].AttachedTo == s.Villain.CardId) ==
                    (code == "56146" ? 1 : 0), "Facedown boost");
            }
        });
        Test("Super-Soldier Serum lasts one attack and Heroic Strike stuns on damage", () =>
        {
            var s = Reveal(Stage("captain-america-villain"), "56145");
            var serum = k.Find(s, "56145");
            Kit.Check(e.HasKeyword(s, s.Villain.CardId, Keyword.Overkill), "Overkill");
            k.Top(s, Zone.EncounterDeck, "01101");
            s = Reveal(s, "56148");
            Kit.Check(s.Player.Status.Stunned == 1 && s.Cards[serum].Zone == Zone.EncounterDiscard,
                "Remove serum and stun the damaged hero");
            s = Stage("captain-america-villain", false);
            var upgrade = k.Put(s, "01006", Zone.Upgrades);
            s = Reveal(s, "56148");
            Kit.Check(s.Cards[upgrade].Zone == Zone.PlayerDiscard && s.Player.Status.Stunned == 0,
                "Alter ego loses an upgrade");
        });
        Test("Contaminant Immunity replaces stun and confusion with tough", () =>
        {
            foreach (var stun in new[] { true, false })
            {
                var s = Reveal(Stage("spider-woman-villain"), "56175");
                var immunity = k.Find(s, "56175");
                if (stun) s.Villain.Status.Stunned = 1;
                else s.Villain.Status.Confused = 1;
                s = Resolve(s, new(EffectKind.Draw, s.Player.IdentityId, Amount: 1));
                Kit.Check(s.Cards[immunity].Zone == Zone.EncounterDiscard &&
                    s.Villain.Status is { Tough: 1, Stunned: 0, Confused: 0 }, "Replace one status");
            }
        });
        Test("Inconspicuous restricts discard to the most expensive card", () =>
        {
            var s = Stage("spider-woman-villain");
            var cheap = k.Put(s, "01006", Zone.Upgrades);
            var costly = k.Put(s, "01084", Zone.Allies);
            s = Reveal(s, "56178");
            Kit.Check(s.Cards[cheap].Zone == Zone.Upgrades && s.Cards[costly].Zone == Zone.PlayerDiscard,
                "Highest-cost ally discarded");
        });
        Test("Registration and Resistance boosts apply to the attacked player", () =>
        {
            foreach (var code in new[] { "56073", "56074", "56075", "56078", "56079", "56109", "56150", "56151",
                "56152", "56153", "56155", "56156", "56157", "56176", "56184", "56185", "56189", "56191", "56194", "56195" })
            {
                var s = Stage("rhino");
                var upgrade = k.Put(s, "01006", Zone.Upgrades);
                var minion = k.Put(s, "56078", Zone.Minions);
                var card = k.Top(s, Zone.EncounterDeck, code);
                var hp = s.Player.Health;
                var threat = s.MainScheme.Threat;
                var damage = e.Value(s, s.Villain.CardId, Stat.Attack) + e.Definition(s, card).Boost;
                s = Resolve(s, new(EffectKind.Activate, s.Villain.CardId, Detail: "attack"));
                Kit.Check(code switch
                {
                    "56073" or "56152" => s.Villain.Status.Tough == 1,
                    "56074" or "56194" => s.MainScheme.Threat == threat + 1,
                    "56075" or "56195" => s.Player.Health == hp - damage - 1,
                    "56078" or "56150" or "56153" or "56157" or "56185" => s.Player.Status.Confused == 1,
                    "56079" or "56151" or "56176" or "56184" => s.Player.Status.Stunned == 1,
                    "56109" => s.Cards[card].Zone == Zone.Minions,
                    "56155" => !s.Cards[upgrade].Ready,
                    "56156" or "56189" => !s.Cards[s.Player.IdentityId].Ready,
                    "56191" => s.Cards[card].AttachedTo == minion && e.HasKeyword(s, minion, Keyword.Stalwart) &&
                        e.HitPoints(s, minion) == e.Definition(s, minion).Health + 4,
                    _ => false
                }, "Boost " + code);
            }
        });
        Test("Avengers boost alternatives and Inconspicuous count existing status cards", () =>
        {
            foreach (var code in new[] { "56150", "56151", "56152", "56176", "56178" })
            {
                var s = Stage("rhino");
                s.Player.Status.Confused = code == "56176" ? 0 : 1;
                s.Player.Status.Stunned = 1;
                s.Villain.Status.Tough = 1;
                var card = k.Top(s, Zone.EncounterDeck, code);
                var damage = e.Value(s, s.Villain.CardId, Stat.Attack) + e.Definition(s, card).Boost;
                var hp = s.Player.Health;
                s = Resolve(s, new(EffectKind.Activate, s.Villain.CardId, Detail: "attack"));
                Kit.Check(s.Player.Status.Confused == 1 && s.Player.Health == hp - damage - (code == "56176" ? 0 : 2),
                    "Boost with statuses " + code);
            }
        });
        Test("Cloak and Dagger reveal one another from boost", () =>
        {
            foreach (var (member, partner) in new[] { ("56194", "56195"), ("56195", "56194") })
            {
                var s = Stage("rhino");
                k.Put(s, partner, Zone.Minions);
                var card = k.Top(s, Zone.EncounterDeck, member);
                s = Resolve(s, new(EffectKind.Activate, s.Villain.CardId, Detail: "attack"));
                Kit.Check(s.Cards[card].Zone == Zone.Minions && s.Zones[Zone.Minions].Count == 2, member);
            }
        });
        Test("Spider-Man searches only if no attack was made, including stun replacement", () =>
        {
            foreach (var stunned in new[] { false, true })
            {
                var s = Stage("rhino");
                var minion = k.Put(s, "56180", Zone.Minions);
                var web = k.Put(s, "56181", Zone.Attachments);
                s.Cards[web].AttachedTo = s.Player.IdentityId;
                var copy = k.Put(s, "56181", Zone.Attachments);
                Move(s, copy, Zone.EncounterDeck);
                s.Cards[minion].Status.Stunned = stunned ? 1 : 0;
                s = Resolve(s, new(EffectKind.RepeatReveal, minion));
                Kit.Check(s.Cards[minion].Status.Stunned == 0 && s.Cards[copy].Zone ==
                    (stunned ? Zone.DealtEncounter : Zone.EncounterDeck), "Search only if no attack occurred");
            }
        });
        Test("Two Cosmic Flights reduce one hit only once", () =>
        {
            var s = Reveal(Stage("captain-marvel-villain"), "56100");
            var second = s.Zones[Zone.EncounterDeck].Single(c => s.Cards[c].DefinitionId == "56100");
            Move(s, second, Zone.Resolving);
            s = Resolve(s, new(EffectKind.RevealCard, second));
            var hp = s.Villain.Health;
            s = Resolve(s, new(EffectKind.Damage, s.Player.IdentityId, s.Villain.CardId, 6, Detail: "basic-attack"));
            Kit.Check(s.Villain.Health == hp - 3 && s.Zones[Zone.Attachments].Count(c =>
                s.Cards[c].DefinitionId == "56100") == 1, "The second interrupt is no longer eligible");
        });
        Test("Jigsaw adds threat once per damaged character through overkill", () =>
        {
            var s = Stage("rhino");
            var scheme = k.Put(s, "56025", Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"] = 1;
            var enemy = k.Put(s, "56028", Zone.Minions);
            var ally = k.Put(s, "01002", Zone.Allies);
            s.Cards[ally].Damage = 1;
            s.Queue.Add(new(EffectKind.Activate, enemy, Detail: "attack-overkill"));
            s.Acknowledgment = new(NextId(s), "Test", "Attack", []);
            s = k.Settle(k.Ack(s), defender: ally);
            Kit.Check(s.Cards[ally].Zone == Zone.PlayerDiscard && s.Cards[scheme].Counters["threat"] == 5,
                "Two threat for the ally, two for the hero");
        });
        Test("Bring Them In deals Unregistered Super when nobody can exhaust", () =>
        {
            foreach (var registered in new[] { false, true })
            {
                var s = Stage("rhino");
                if (!registered) s = Reveal(s, "56106");
                s.Cards[s.Player.IdentityId].Ready = false;
                var copy = k.Top(s, Zone.EncounterDeck, "56114");
                s = Reveal(s, "56107");
                Kit.Check(s.Cards[copy].Zone == Zone.DealtEncounter && s.Cards[copy].AssignedTo == s.Player.Id,
                    "No eligible identity");
            }
        });
        Test("Mighty Avengers repeats Wasp and Drafted grants Avenger and hit points", () =>
        {
            foreach (var code in new[] { "56076", "56081" })
            {
                var s = Stage("rhino");
                var minion = k.Top(s, Zone.EncounterDeck, "56074");
                var threat = s.MainScheme.Threat;
                s = Reveal(s, "56080");
                Kit.Check(s.MainScheme.Threat == threat + 1 && s.Cards[k.Find(s, "56080")].AttachedTo == minion &&
                    e.HasTrait(s, minion, "Avenger") && e.HitPoints(s, minion) == e.Definition(s, minion).Health + 2, "Drafted");
                s = Reveal(s, code);
                Kit.Check(s.MainScheme.Threat == threat + 2, "Repeat Wasp");
            }
        });
        Test("Bullseye and Shang-Chi discard upgrades, Colleen Wing and Switching Sides discard allies", () =>
        {
            foreach (var code in new[] { "56088", "56113", "56112", "56158" })
            {
                var s = Stage("rhino");
                var ally = k.Put(s, "01084", Zone.Allies);
                var upgrade = k.Put(s, "01006", Zone.Upgrades);
                var discardAlly = code is "56112" or "56158";
                s = Reveal(s, code);
                Kit.Check(s.Cards[discardAlly ? ally : upgrade].Zone == Zone.PlayerDiscard &&
                    s.Cards[discardAlly ? upgrade : ally].Zone != Zone.PlayerDiscard, code);
            }
        });
        Test("Rapid Response and Atlanteans read the discarded card in each form", () =>
        {
            foreach (var hero in new[] { true, false })
            foreach (var code in new[] { "56110", "56166" })
            {
                var s = Stage("rhino", hero);
                var minion = k.Top(s, Zone.EncounterDeck, "56028");
                foreach (var c in new[] { "01088", "01089", "01006" }) k.Top(s, Zone.PlayerDeck, c);
                var hp = s.Player.Health;
                var threat = s.MainScheme.Threat;
                var amount = code == "56166" ? 2 : hero ? e.Definition(s, minion).Attack : e.Definition(s, minion).Scheme;
                s = Reveal(s, code);
                Kit.Check(s.MainScheme.Threat == threat + (hero ? 0 : amount) && s.Player.Health == hp - (hero ? amount : 0), code);
            }
        });
        Test("Paladin, his pistol and Bounty Hunting resolve both discard modes", () =>
        {
            foreach (var unregistered in new[] { false, true })
            foreach (var code in new[] { "56117", "56119" })
            {
                var s = Stage("rhino", false);
                if (unregistered) s = Reveal(s, "56114");
                var pay = k.Put(s, "01088", Zone.Hand);
                var threat = s.MainScheme.Threat;
                s = Reveal(s, code);
                Kit.Check(s.Cards[pay].Zone == Zone.PlayerDiscard && s.MainScheme.Threat == threat +
                    (code == "56117" ? 0 : 2), "Printed icons " + code);
                var host = code == "56117" ? k.Find(s, code) : s.Villain.CardId;
                s = Reveal(s, "56118");
                Kit.Check(s.Cards[k.Find(s, "56118")].AttachedTo == host && e.HasKeyword(s, host, Keyword.Ranged) &&
                    e.HasKeyword(s, host, Keyword.Overkill), "Pistol host");
            }
        });
        Test("Venom and Iron Fist activate on reveal, Street Defenders and Justice activate each minion", () =>
        {
            foreach (var code in new[] { "56087", "56190", "56089", "56187", "56192" })
            {
                var s = Stage("rhino");
                var own = code is "56087" or "56190";
                var enemy = own ? null : k.Put(s, "01101", Zone.Minions);
                var hp = s.Player.Health;
                s = Reveal(s, code);
                enemy ??= k.Find(s, code);
                Kit.Check(s.Player.Health == hp - e.Value(s, enemy, Stat.Attack) &&
                    (code != "56087" || e.HasKeyword(s, enemy, Keyword.Piercing)), code);
            }
        });
        GameState Defeat(GameState s, string code)
        {
            var scheme = k.Put(s, code, Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"] = 0;
            return Resolve(s, new(EffectKind.DefeatScheme, s.Player.IdentityId, scheme));
        }
        Test("Arrest Order, Heroes for Hire and the Helicarrier resolve on defeat", () =>
        {
            var s = Stage("rhino");
            var soldier = k.Put(s, "56109", Zone.EncounterDiscard);
            s = Defeat(s, "56108");
            Kit.Check(s.Cards[soldier].Zone == Zone.DealtEncounter, "Deal the discarded soldier");
            var obligation = k.Top(s, Zone.EncounterDeck, "56114");
            s = Defeat(s, "56116");
            Kit.Check(s.Cards[obligation].Zone == Zone.DealtEncounter, "Deal the obligation");
            var ally = k.Put(s, "01084", Zone.Allies);
            var minion = k.Put(s, "01101", Zone.Minions);
            var hp = s.Player.Health;
            s = Defeat(s, "56086");
            Kit.Check(s.Player.Health == hp - 1 && s.Cards[ally].Damage == 1 && s.Cards[minion].Damage == 1,
                "Damage hero, ally and engaged minion");
        });
        Test("Defeating New Avengers, Secret Avengers and Cloak and Dagger", () =>
        {
            var s = Stage("rhino");
            var minion = k.Put(s, "56150", Zone.EncounterDiscard);
            s = Defeat(s, "56154");
            Kit.Check(s.Cards[minion].Zone == Zone.EncounterDeck, "Shuffle back the minion");
            var top = s.Zones[Zone.EncounterDeck].Take(5).ToList();
            s = Defeat(s, "56159");
            var boost = s.Zones[Zone.Boost].Single();
            Kit.Check(top.Contains(boost) && s.Cards[boost].AttachedTo == s.Villain.CardId &&
                !s.Zones[Zone.EncounterDeck].Take(4).SequenceEqual(top.Where(c => c != boost)), "Top five, then shuffle");
            s.Villain.Health -= 4;
            s = Defeat(s, "56198");
            Kit.Check(s.Villain.Health == s.Villain.MaxHealth - 1 && s.Villain.Status.Tough == 1, "Heal three and tough");
        });
        Test("Namor and the leader receive the Trident and Horn and activate for Imperius Rex", () =>
        {
            foreach (var namor in new[] { false, true })
            {
                var s = Stage("rhino", false);
                var host = namor ? k.Put(s, "56160", Zone.Minions) : s.Villain.CardId;
                s = Reveal(s, "56161");
                s = Reveal(s, "56162");
                Kit.Check(e.HasKeyword(s, host, Keyword.Piercing) && s.Zones[Zone.Attachments].Count(c =>
                    s.Cards[c].AttachedTo == host) == 2, "Both attach to the same target");
                k.Top(s, Zone.EncounterDeck, "01101");
                s = Reveal(s, "56163");
                Kit.Check((namor ? s.Cards[host].Status : s.Villain.Status).Tough == 1, "Scheme gives tough");
            }
        });
        Test("Atlantean Guard mills three and Ruler of Atlantis prevents damage", () =>
        {
            var s = Stage("rhino");
            var count = s.Zones[Zone.PlayerDeck].Count;
            s = Reveal(s, "56165");
            var guard = k.Find(s, "56165");
            Kit.Check(s.Zones[Zone.PlayerDeck].Count == count - 3 && e.HasKeyword(s, guard, Keyword.Guard), "Guard");
            s = Reveal(s, "56164");
            s = Resolve(s, new(EffectKind.Damage, s.Player.IdentityId, guard, 1));
            Kit.Check(s.Cards[guard].Damage == 0, "Protected Atlantis minion");
        });
        Test("Patrol and Defenders grant guard and Hell's Kitchen blocks removal", () =>
        {
            foreach (var code in new[] { "56111", "56188" })
            {
                var s = Stage("rhino");
                var luke = k.Put(s, "56184", Zone.Minions);
                s = Reveal(s, code);
                Kit.Check(e.HasKeyword(s, luke, Keyword.Guard), "Grant guard " + code);
                s = Reveal(s, "56193");
                var side = k.Find(s, "56193");
                Kit.Check(!e.SchemeTargets(s).Contains(side), "Defender protects the scheme");
                Move(s, luke, Zone.EncounterDiscard);
                Kit.Check(e.SchemeTargets(s).Contains(side), "Protection ends with the last Defender");
            }
        });
        Test("Spectacular and Neighborhood Hero add threat, Protect the Innocent grants tough", () =>
        {
            var s = Stage("rhino");
            var minion = k.Put(s, "01101", Zone.Minions);
            var threat = s.MainScheme.Threat;
            s = Reveal(s, "56182");
            Kit.Check(s.MainScheme.Threat == threat + 2, "Main scheme threat");
            s = Reveal(s, "56183");
            var side = k.Find(s, "56183");
            Kit.Check(s.Cards[side].Counters["threat"] == e.Definition(s, side).BaseThreat + 2, "Side scheme threat");
            s = Reveal(s, "56186");
            Kit.Check(s.Villain.Status.Tough == 1 && s.Cards[minion].Status.Tough == 1, "Both gain tough");
        });
        Test("Darkforce discards on successful scheme and Lightforce heals and deals indirect damage", () =>
        {
            var s = Reveal(Stage("rhino", false), "56196");
            var dark = k.Find(s, "56196");
            Kit.Check(s.Villain.Status.Tough == 1, "Darkforce gives tough");
            k.Top(s, Zone.EncounterDeck, "01101");
            s = Resolve(s, new(EffectKind.Activate, s.Villain.CardId, Detail: "scheme"));
            Kit.Check(s.Cards[dark].Zone == Zone.EncounterDiscard, "Successful scheme discards Darkforce");
            s = Stage("rhino");
            s.Villain.Health -= 4;
            var hp = s.Player.Health;
            s = Reveal(s, "56197");
            Kit.Check(s.Villain.Health == s.Villain.MaxHealth - 1 && s.Player.Health == hp - 3, "Heal and indirect damage");
        });
        Test("Supersonic Punch checks for Tech before piercing or confusing", () =>
        {
            foreach (var tech in new[] { false, true })
            foreach (var hero in new[] { false, true })
            {
                var s = Stage("iron-man-villain", hero);
                if (tech) s = Reveal(s, "56066");
                s.Player.Status.Tough = 1;
                var hp = s.Player.Health;
                var threat = s.MainScheme.Threat;
                k.Top(s, Zone.EncounterDeck, "01101");
                s = Reveal(s, "56071");
                Kit.Check(hero ? (s.Player.Health < hp) == tech && s.Player.Status.Tough == 0 :
                    s.MainScheme.Threat > threat && s.Player.Status.Confused == (tech ? 1 : 0), "Tech requirement");
            }
        });
        Test("Fearless Determination returns the shield before Captain America activates", () =>
        {
            var s = Stage("captain-america-villain");
            var shield = k.Find(s, "56143");
            s.Cards[shield].AttachedTo = s.Player.IdentityId;
            var side = k.Find(s, "56149");
            s.Cards[side].Counters["threat"] = 0;
            k.Top(s, Zone.EncounterDeck, "01101");
            var hp = s.Player.Health;
            s = Resolve(s, new(EffectKind.DefeatScheme, s.Player.IdentityId, side));
            Kit.Check(s.Cards[shield].AttachedTo == s.Villain.CardId && s.Player.Health < hp, "Shield and attack");
        });
        Test("Self-propelled Glide reduces attacks by the skill count, leaving other damage unchanged", () =>
        {
            var s = Stage("spider-woman-villain");
            Kit.Check(s.Cards[k.Find(s, "56179")].Zone == Zone.SideSchemes, "Setup");
            s.Cards[k.Find(s, "56174")].Counters["skill"] = 2;
            var hp = s.Villain.Health;
            s = Resolve(s, new(EffectKind.Damage, s.Player.IdentityId, s.Villain.CardId, 3, Detail: "basic-attack"));
            Kit.Check(s.Villain.Health == hp - 1, "Attack reduced");
            s = Resolve(s, new(EffectKind.Damage, s.Player.IdentityId, s.Villain.CardId, 3));
            Kit.Check(s.Villain.Health == hp - 4, "Non-attack damage is unaffected");
        });
        Test("Mark V Armor absorbs all damage including the packet crossing five", () =>
        {
            var s = Reveal(Stage("iron-man-villain"), "56069");
            var armor = s.Zones[Zone.Attachments].Single();
            var hp = s.Villain.Health;
            var packet = new Effect(EffectKind.Damage, s.Player.IdentityId, s.Villain.CardId, 4);
            s = Resolve(s, packet);
            Kit.Check(s.Cards[armor].Damage == 4 && s.Villain.Health == hp, "First packet");
            s = Resolve(s, packet);
            Kit.Check(s.Cards[armor].Zone == Zone.EncounterDiscard && s.Villain.Health == hp, "Discard without spillover");
        });
        Test("Cosmic Flight caps only attacks above three and the helmet grants stalwart", () =>
        {
            var s = Reveal(Stage("captain-marvel-villain"), "56099");
            Kit.Check(e.HasKeyword(s, s.Villain.CardId, Keyword.Stalwart), "Helmet");
            s = Reveal(s, "56100");
            var flight = k.Find(s, "56100");
            foreach (var amount in new[] { 3, 5 })
            {
                var hp = s.Villain.Health;
                s = Resolve(s, new(EffectKind.Damage, s.Player.IdentityId, s.Villain.CardId, amount, Detail: "basic-attack"));
                Kit.Check(s.Villain.Health == hp - 3 && s.Cards[flight].Zone ==
                    (amount == 3 ? Zone.Attachments : Zone.EncounterDiscard), "Three damage threshold");
            }
        });
        Test("Repulsor Blast counts printed energy and Photonic Blast discards an ally in alter ego", () =>
        {
            var s = Stage("iron-man-villain");
            foreach (var card in new[] { "01088", "01089", "01090", "01088" }) k.Top(s, Zone.PlayerDeck, card);
            var hp = s.Player.Health;
            var cards = s.Zones[Zone.PlayerDeck].Count;
            s = Reveal(s, "56070");
            Kit.Check(s.Player.Health == hp - 4 && s.Zones[Zone.PlayerDeck].Count == cards - 4, "Four printed energy");
            foreach (var (card, zone, code) in new[] { ("56070", Zone.Upgrades, "01006"), ("56101", Zone.Allies, "01002") })
            {
                s = Stage(card == "56070" ? "iron-man-villain" : "captain-marvel-villain", false);
                var loss = k.Put(s, code, zone);
                s = Reveal(s, card);
                Kit.Check(s.Cards[loss].Zone == Zone.PlayerDiscard, "Alter ego discard " + card);
            }
        });
        Test("Energy Absorption heals by the new count and Crisis Interdiction hits each scheme", () =>
        {
            var s = Stage("captain-marvel-villain");
            s.Villain.Health -= 5;
            s.Cards[k.Find(s, "56098")].Counters["energy"] = 2;
            s = Reveal(s, "56103");
            Kit.Check(Energy(s) == 3 && s.Villain.Health == s.Villain.MaxHealth - 2, "Add before healing");
            var threat = s.MainScheme.Threat;
            var side = k.Find(s, "56104");
            var tokens = s.Cards[side].Counters["threat"];
            s = Reveal(s, "56102");
            Kit.Check(s.MainScheme.Threat == threat + 2 && s.Cards[side].Counters["threat"] == tokens + 2,
                "Main and side schemes");
        });
    }
}
