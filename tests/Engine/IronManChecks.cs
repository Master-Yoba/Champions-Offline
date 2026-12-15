using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Iron Man, his signature cards, Business Problems and the Whiplash nemesis set (C3b).
// Rules Reference v1.8: Iron Man errata, Repulsor Blast / Pepper Potts / Rocket Boots FAQ,
// Counterspell FAQ ("your hero"). Every command below runs on a restored checkpoint.
static class IronManChecks
{
    public static readonly GameSetup Setup = new("iron-man", "iron-man-aggression-core", "rhino", "standard", ["bomb_scare"]);
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Check(bool ok, string message) => Kit.Check(ok, message);
        void Test(string name, Action run) => tests.Add(("C3b " + name, () => { run(); return Task.CompletedTask; }));
        GameState Resume(GameState s) { var json = e.Checkpoint(s); var restored = e.Restore(json); Check(e.Checkpoint(restored) == json, "Checkpoint changed"); return restored; }
        GameState Apply(GameState s, Command c) => k.Apply(Resume(s), c);
        // Large villain and scheme so single effects are easy to read; the hero keeps printed hit points.
        GameState Start(bool hero = true, uint seed = 5) { var s = k.Start(Setup, seed, hero); k.ClearHand(s); s.MainScheme.Limit = 100; s.Villain.MaxHealth = s.Villain.Health = 100; return s; }
        GameState Choose(GameState s, string value) { var d = s.Decision!; return Apply(s, new(CommandKind.Choose, s.Player.Id, DecisionId: d.Id, ChoiceId: d.Options.Single(o => o.Value == value).Id)); }
        GameState Play(GameState s, string id, List<string>? pay = null, string? target = null, List<string>? abilities = null)
        {
            s = Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, id, target));
            return Apply(s, new(CommandKind.PlayCard, s.Player.Id, id, target, CardIds: pay ?? [], ResourceAbilityIds: abilities));
        }
        GameState Use(GameState s, string id) => Apply(s, new(CommandKind.UseAbility, s.Player.Id, id));
        GameState Settle(GameState s) => k.Settle(Resume(s));
        string Hand(GameState s, string code) => k.Put(s, code, Zone.Hand);
        string Upgrade(GameState s, string code) => k.Put(s, code, Zone.Upgrades);
        void Stack(GameState s, params string[] codes) { foreach (var code in codes.Reverse()) k.Top(s, Zone.PlayerDeck, code); }
        GameState Reveal(GameState s, string code) { var id = k.Put(s, code, Zone.EncounterDeck); return e.RevealEncounter(Resume(s), id); }
        string Code(GameState s, string id) => s.Cards[id].DefinitionId;

        Test("Iron Man recipe, printed values and hand size +1 per Tech upgrade, capped at +6", () =>
        {
            var s = k.Start(Setup, 3);
            Check(e.Catalog.Recipes(Setup).Player.Values.Sum() == 40 && s.Player.MaxHealth == 9 && e.HandSize(s) == 6 && s.Zones[Zone.Hand].Count == 6, "Tony Stark: 9 hit points, hand size 6");
            s = Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            Check(e.HandSize(s) == 1 && e.Value(s, s.Player.IdentityId, Stat.Thwart) == 2, "Iron Man: hand size 1, THW 2");
            Upgrade(s, "01035"); Upgrade(s, "01037"); Upgrade(s, "01057");
            Check(e.HandSize(s) == 3, "Two Tech upgrades (Combat Training is not Tech)");
            for (var i = 0; i < 6; i++) Upgrade(s, "01038");
            Check(e.HandSize(s) == 7, "Eight Tech upgrades: +6 at most (errata)");
            var tony = k.Start(Setup, 3); for (var i = 0; i < 3; i++) Upgrade(tony, "01038");
            Check(e.HandSize(tony) == 6, "The bonus is Iron Man's only: Tony Stark keeps 6");
        });

        Test("Futurist looks at the top 3, keeps 1 and discards the others, once per round without exhausting", () =>
        {
            var s = Start(hero: false); Stack(s, "01035", "01036", "01037");
            var top = s.Zones[Zone.PlayerDeck].Take(3).ToList();
            s = Use(s, s.Player.IdentityId);
            Check(s.Decision!.Options.Select(o => o.Value).SequenceEqual(top) && s.Cards[s.Player.IdentityId].Ready, "Choose among the top 3; Tony stays ready");
            s = Choose(s, top[1]);
            Check(s.Zones[Zone.Hand].SequenceEqual([top[1]]) && s.Zones[Zone.PlayerDiscard].Contains(top[0]) && s.Zones[Zone.PlayerDiscard].Contains(top[2]), "Kept Mark V Armor; the others discarded");
            Check(!e.CanUseAbility(s, s.Player.IdentityId), "Once per round");
            var shortDeck = Start(hero: false);
            foreach (var id in shortDeck.Zones[Zone.PlayerDeck].Skip(2).ToArray()) Move(shortDeck, id, Zone.PlayerDiscard);
            shortDeck = Use(shortDeck, shortDeck.Player.IdentityId);
            Check(shortDeck.Decision!.Options.Count == 2, "Only 2 cards left: look at 2");
            var hero = Start(); Check(!e.LegalActions(hero).Any(a => a.Kind == CommandKind.UseAbility && a.SourceId == hero.Player.IdentityId), "Not offered as Iron Man");
        });

        Test("Mark V Armor and Rocket Boots raise hit points; losing them keeps damage and can defeat Iron Man", () =>
        {
            var s = Start(); var armor = Hand(s, "01036"); var boots = Hand(s, "01039");
            s = Play(s, armor, [Hand(s, "01090"), Hand(s, "01088")]);
            s = Play(s, boots, [Hand(s, "01089")]);
            Check(s.Player.MaxHealth == 16 && s.Player.Health == 16, "9 + 6 + 1, damage unchanged");
            s.Player.Health = 10;
            s = Settle(Reveal(s, "01188")); // Caught Off Guard: discard an upgrade or support (the first option: the armor)
            Check(s.Player.MaxHealth == 10 && s.Player.Health == 4 && s.Zones[Zone.PlayerDiscard].Contains(armor), "Armor gone: 6 damage stays on 10 hit points");
            s.Player.Health = 1;
            s = Settle(Reveal(s, "01188"));
            Check(s.Result == "Defeat", "Rocket Boots FAQ: 1 hit point left and the boots leave play, so Iron Man is defeated");
        });

        Test("Repulsor Blast discards 5 and adds 2 per printed energy as one amount; Stunned discards nothing", () =>
        {
            var s = Start(); Stack(s, "01088", "01032", "01090", "01089", "01035");
            var blast = Hand(s, "01031");
            s = Settle(Play(s, blast, [Hand(s, "01090")], s.Villain.CardId));
            Check(s.Villain.Health == 91 && s.Zones[Zone.PlayerDiscard].Count(id => Code(s, id) is "01088" or "01032" or "01089" or "01035") >= 4, "Energy (2) + Supersonic Punch + Arc Reactor = 4 energy: 1 + 8 damage");
            var tough = Start(); Stack(tough, "01088", "01088", "01088", "01088", "01088"); tough.Villain.Status.Tough = 1;
            tough = Settle(Play(tough, Hand(tough, "01031"), [Hand(tough, "01090")], tough.Villain.CardId));
            Check(tough.Villain.Health == 100 && tough.Villain.Status.Tough == 0, "FAQ: a tough status absorbs all of it");
            var stunned = Start(); stunned.Player.Status.Stunned = 1; var blast2 = Hand(stunned, "01031"); var pay2 = Hand(stunned, "01090"); var deck = stunned.Zones[Zone.PlayerDeck].Count;
            stunned = Settle(Play(stunned, blast2, [pay2], stunned.Villain.CardId));
            Check(stunned.Player.Status.Stunned == 0 && stunned.Zones[Zone.PlayerDeck].Count == deck && stunned.Villain.Health == 100, "Stunned: the attack, and its discard, are replaced");
        });

        Test("Supersonic Punch deals 8 with Aerial from Rocket Boots, which lasts until the end of the phase", () =>
        {
            var s = Start(); var boots = Upgrade(s, "01039");
            s = Settle(Play(s, Hand(s, "01032"), [Hand(s, "01090")], s.Villain.CardId));
            Check(s.Villain.Health == 96, "4 without Aerial");
            var energy = Hand(s, "01088"); var genius = Hand(s, "01089");
            s = Use(s, boots); k.Reject(s, new(CommandKind.PlayCard, s.Player.Id, boots, CardIds: [energy]));
            s = Apply(s, new(CommandKind.PlayCard, s.Player.Id, boots, CardIds: [genius]));
            Check(e.HasTrait(s, s.Player.IdentityId, "Aerial") && !s.Cards[boots].Ready, "Mental spent, boots exhausted, Aerial");
            s = Settle(Play(s, Hand(s, "01032"), [Hand(s, "01090")], s.Villain.CardId));
            Check(s.Villain.Health == 88, "8 with Aerial");
            s = k.EndTurn(s);
            Check(!e.HasTrait(s, s.Player.IdentityId, "Aerial"), "Aerial expired with the player phase");
        });

        Test("Pepper Potts generates the top discard's printed resources, not doubled, not the card being spent", () =>
        {
            var s = Start(); var pepper = k.Put(s, "01033", Zone.Supports); k.Put(s, "01089", Zone.PlayerDiscard);   // Genius: 2 mental
            Check(e.ResourceAbilities(s).Count(a => a.Id == pepper && a.Symbol == "Mental") == 2, "Two mental from Genius on top");
            s = Settle(Play(s, Hand(s, "01032"), [], s.Villain.CardId, [pepper]));
            Check(s.Villain.Health == 96 && !s.Cards[pepper].Ready, "Pepper alone paid Supersonic Punch (cost 2); exhausted");
            var power = Start(); pepper = k.Put(power, "01033", Zone.Supports); k.Put(power, "01055", Zone.PlayerDiscard);  // The Power of Aggression: 1 wild
            var assault = Hand(power, "01053");   // Relentless Assault, Aggression, cost 2
            Check(e.ResourceAbilities(power).Count(a => a.Id == pepper && a.Symbol == "Wild") == 1 && !e.CanPlay(power, assault, out _), "FAQ: Pepper generates 1 wild, not doubled for an Aggression card");
            var spent = Start(); pepper = k.Put(spent, "01033", Zone.Supports); k.Put(spent, "01090", Zone.PlayerDiscard);   // Strength on top
            spent = Settle(Play(spent, Hand(spent, "01054"), [Hand(spent, "01089")], spent.Villain.CardId, [pepper]));
            Check(spent.Villain.Health == 95, "Genius (2) + Pepper as Strength (2) paid Uppercut: the spent Genius is not on top yet");
            var none = Start(); pepper = k.Put(none, "01033", Zone.Supports);
            Check(!e.ResourceAbilities(none).Any(a => a.Id == pepper), "Empty discard pile: nothing to generate");
        });

        Test("Stark Tower returns the topmost Tech upgrade in alter-ego; Arc Reactor readies Iron Man", () =>
        {
            var s = Start(hero: false); var tower = k.Put(s, "01034", Zone.Supports);
            var helmet = k.Put(s, "01037", Zone.PlayerDiscard); k.Put(s, "01057", Zone.PlayerDiscard);
            s = Use(s, tower);
            Check(s.Zones[Zone.Hand].SequenceEqual([helmet]) && !s.Cards[tower].Ready, "Topmost Tech upgrade (not the Combat Training on top) returned; exhausted");
            Check(!e.CanUseAbility(s, tower), "Exhausted");
            var hero = Start(); tower = k.Put(hero, "01034", Zone.Supports); k.Put(hero, "01037", Zone.PlayerDiscard);
            Check(!e.CanUseAbility(hero, tower), "Alter-Ego Action");
            var reactor = Upgrade(hero, "01035"); Check(!e.CanUseAbility(hero, reactor), "Iron Man is ready: nothing to ready");
            hero = Settle(Apply(hero, new(CommandKind.Attack, hero.Player.Id, TargetId: hero.Villain.CardId)));
            hero = Use(hero, reactor);
            Check(hero.Cards[hero.Player.IdentityId].Ready && !hero.Cards[reactor].Ready, "Iron Man readied");
        });

        Test("Mark V Helmet thwarts 1, or each scheme with Aerial; Confused replaces it", () =>
        {
            var s = Start(); var helmet = Upgrade(s, "01037"); s.MainScheme.Threat = 5;
            var side = k.Put(s, "01107", Zone.SideSchemes); s.Cards[side].Counters["threat"] = 3;
            s = Choose(Use(s, helmet), s.MainScheme.CardId);
            Check(s.MainScheme.Threat == 4 && s.Cards[side].Counters["threat"] == 3, "1 threat from a chosen scheme");
            var flying = Start(); helmet = Upgrade(flying, "01037"); flying.MainScheme.Threat = 5;
            side = k.Put(flying, "01107", Zone.SideSchemes); flying.Cards[side].Counters["threat"] = 3;
            flying.LastingEffects.Add(new(LastingKind.Trait, helmet, 0, Expiry.EndOfPhase, flying.Player.IdentityId, Trait: "Aerial"));
            flying = Settle(Use(flying, helmet));
            Check(flying.MainScheme.Threat == 4 && flying.Cards[side].Counters["threat"] == 2, "Aerial: 1 from each scheme");
            var confused = Start(); helmet = Upgrade(confused, "01037"); confused.MainScheme.Threat = 5; confused.Player.Status.Confused = 1;
            confused = Settle(Use(confused, helmet));
            Check(confused.MainScheme.Threat == 5 && confused.Player.Status.Confused == 0 && !confused.Cards[helmet].Ready, "Confused removed instead; exhaust still paid");
        });

        Test("Powered Gauntlets attack for 1, 2 with Aerial; Whiplash retaliates against Iron Man", () =>
        {
            var s = Start(); var gauntlets = Upgrade(s, "01038");
            s = Choose(Use(s, gauntlets), s.Villain.CardId);
            Check(s.Villain.Health == 99 && !s.Cards[gauntlets].Ready, "1 damage; exhausted");
            var whip = Start(); gauntlets = Upgrade(whip, "01038"); var whiplash = k.Put(whip, "01172", Zone.Minions);
            whip.LastingEffects.Add(new(LastingKind.Trait, gauntlets, 0, Expiry.EndOfPhase, whip.Player.IdentityId, Trait: "Aerial"));
            whip = Settle(Choose(Use(whip, gauntlets), whiplash));
            Check(whip.Cards[whiplash].Damage == 2 && whip.Player.Health == 8, "Aerial: 2 damage to Whiplash; retaliate 1 to Iron Man");
            var stunned = Start(); gauntlets = Upgrade(stunned, "01038"); stunned.Player.Status.Stunned = 1;
            stunned = Settle(Use(stunned, gauntlets));
            Check(stunned.Villain.Health == 100 && stunned.Player.Status.Stunned == 0 && !stunned.Cards[gauntlets].Ready, "Stunned replaces the attack; exhaust still paid");
        });

        Test("War Machine takes 2 damage as a cost and deals 1 to each enemy, even if the cost defeats him", () =>
        {
            var s = Start(); var war = k.Put(s, "01030", Zone.Allies); var merc = k.Put(s, "01101", Zone.Minions);
            s = Settle(Use(s, war));
            Check(s.Cards[war].Damage == 2 && !s.Cards[war].Ready && s.Villain.Health == 99 && s.Cards[merc].Damage == 1, "2 to War Machine; 1 to the villain and the minion");
            var lethal = Start(); war = k.Put(lethal, "01030", Zone.Allies); lethal.Cards[war].Damage = 2;
            lethal = Settle(Use(lethal, war));
            Check(lethal.Zones[Zone.PlayerDiscard].Contains(war) && lethal.Villain.Health == 99, "Defeated by the cost; the damage still resolves");
        });

        Test("Business Problems exhausts each upgrade; Imminent Overload enters with 3 + 1 per hero threat", () =>
        {
            var s = Start(hero: false); var a = Upgrade(s, "01035"); var b = Upgrade(s, "01037");
            var problems = k.Put(s, "01170", Zone.EncounterDeck);
            s = e.RevealEncounter(Resume(s), problems); while (s.Acknowledgment is not null) s = k.Ack(s);
            s = Settle(Choose(s, "discard"));
            Check(!s.Cards[a].Ready && !s.Cards[b].Ready && s.Zones[Zone.EncounterDiscard].Contains(problems), "Upgrades exhausted; obligation discarded");
            var overload = Start(); var scheme = k.Put(overload, "01171", Zone.EncounterDeck);
            overload = Settle(e.RevealEncounter(Resume(overload), scheme));
            Check(overload.Cards[scheme].Counters["threat"] == 4, "3 + 1");
        });

        Test("Electric Whip Attack: damage per upgrade or discard one; discard in alter-ego; boost on undefended attacks", () =>
        {
            var s = Start(); var a = Upgrade(s, "01035"); Upgrade(s, "01037");
            s = Reveal(s, "01173"); while (s.Decision is null) s = s.Acknowledgment is not null ? k.Ack(s) : Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: s.Window!.Id));
            Check(s.Decision.Options.Select(o => o.Value).SequenceEqual(["damage", "discard"]), "Both options");
            var damage = Settle(Choose(s, "damage"));
            Check(damage.Player.Health == 7, "1 damage per upgrade");
            var discard = Settle(Choose(Choose(s, "discard"), a));
            Check(discard.Zones[Zone.PlayerDiscard].Contains(a) && discard.Player.Health == 9, "Chosen upgrade discarded instead");
            var alter = Start(hero: false); Upgrade(alter, "01035");
            alter = Settle(Reveal(alter, "01173"));
            Check(alter.Player.Health == 9 && alter.Zones[Zone.Upgrades].Count == 0, "RR Choose (Option): no hero target, so discard an upgrade");
            var boost = Start(); var upgrade = Upgrade(boost, "01035"); k.Top(boost, Zone.EncounterDeck, "01173");
            boost = Settle(e.ActivateEnemy(Resume(boost), boost.Villain.CardId, attack: true));
            Check(boost.Zones[Zone.PlayerDiscard].Contains(upgrade), "Undefended villain attack: an upgrade discarded");
            var defended = Start(); upgrade = Upgrade(defended, "01035"); k.Top(defended, Zone.EncounterDeck, "01173");
            defended = k.Settle(e.ActivateEnemy(Resume(defended), defended.Villain.CardId, attack: true), defender: defended.Player.IdentityId);
            Check(defended.Zones[Zone.Upgrades].Contains(upgrade), "Defended: no discard");
        });

        Test("Electromagnetic Backlash discards the top 5 and deals 1 damage per printed energy", () =>
        {
            var s = Start(hero: false); Stack(s, "01088", "01035", "01090", "01089", "01036");
            s = Settle(Reveal(s, "01174"));
            Check(s.Player.Health == 6, "Energy (2) + Arc Reactor (1): 3 damage, also in alter-ego form");
            var none = Start(hero: false); Stack(none, "01090", "01089", "01036", "01037", "01039");
            none = Settle(Reveal(none, "01174"));
            Check(none.Player.Health == 9, "No energy: no damage");
        });

        Test("Discard effects stop at an empty player deck and Sonic Boom pays Pepper resources atomically", () =>
        {
            // RR Player Deck: discarding stops at the reshuffle (unlike drawing).
            var s = Start(hero: false); var energy = k.Put(s, "01088", Zone.PlayerDeck);
            foreach(var id in s.Zones[Zone.PlayerDeck].Where(x => x != energy).ToArray()) Move(s, id, Zone.PlayerDiscard);
            s = Settle(Reveal(s, "01174"));
            Check(s.Player.Health == 7 && s.Zones[Zone.PlayerDiscard].Count == 0, "Only the original Energy card discarded and counted");
            // RR Pepper Potts FAQ: all resources for one payment are generated simultaneously.
            s = Start(); var pepper = k.Put(s, "01033", Zone.Supports); k.Put(s, "01089", Zone.PlayerDiscard);
            energy = Hand(s, "01088"); var strength = Hand(s, "01090");
            s = Reveal(s, "01123");
            while(s.Decision is null) s = s.Acknowledgment is not null ? k.Ack(s) : Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId:s.Window!.Id));
            s = Choose(s, "spend"); s = Choose(s, energy);
            Check(s.Decision is not null && s.Zones[Zone.Hand].Contains(energy), "Selection does not mutate discard before the payment commits");
            s = Choose(s, pepper); s = Settle(Choose(s, strength));
            Check(!s.Cards[pepper].Ready && s.Zones[Zone.Hand].Count == 0 && s.Cards[s.Player.IdentityId].Ready, "All three resources paid; character not exhausted");
        });

        Test("Iron Man draws up to his modified hand size at the end of the player phase", () =>
        {
            var s = Start(); Upgrade(s, "01035"); Upgrade(s, "01037");
            s = k.EndTurn(s);
            Check(s.Zones[Zone.Hand].Count == 3, "Hand size 1 + 2 Tech upgrades");
        });
    }
}
