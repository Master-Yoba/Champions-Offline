using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C12.2: Venom and Symbiotic Strength. Rules: the Sinister Motives rulebook (boost cards on your identity, FAQ on the Bell
// Tower), the printed cards, RR v1.8 (Overkill: damage from an attack, not an attack against the villain; Steady,
// Toughness), and the FFG rulings in docs/rules/rulings.md (Bell Tower 34, 162, 195; Tooth and Nail 64; Royal Flush 308).
static class VenomScenarioChecks
{
    const string Quiet = "27077a", Ringing = "27077b", Angry = "27078", Guard = "27079", Lashing = "27080", Tooth = "27081", Biting = "27082",
        Tolls = "27083", Improvised = "27164", Violent = "27165", Webbed = "27166", Enraged = "27167", Swinging = "27168", Unstable = "27169";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C12.2 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Venom(string difficulty = "standard", string identity = "spider-man", string module = "down_to_earth", string scenario = "venom") =>
            c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == difficulty && x.Modules.SequenceEqual([module]));
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7, bool tough = false)
        { var s = k.Start(setup ?? Venom(), seed, hero); k.ClearHand(s); s.MainScheme.Limit = 100; if (!tough) s.Villain.Status.Tough = 0; return s; }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
        GameState RevealNow(GameState s, string code) { var id = k.Put(s, code, Zone.EncounterDeck); return e.RevealEncounter(Fresh(s), id); }
        GameState Until(GameState s, Func<GameState, bool> stop, string defender = "none")
        {
            for (var n = 0; n < 200 && !stop(s) && s.Phase != Phase.GameOver; n++)
            {
                if (s.Acknowledgment is not null) s = k.Ack(s);
                else if (s.Decision is { IndirectAmount: not null }) s = k.AllocateIndirect(s);
                else if (s.Decision is { } d) s = k.Choose(s, d.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? d.Options[0].Value);
                else if (s.Activation?.AwaitingDefender == true) s = k.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: defender, DecisionId: s.Activation.Id));
                else if (s.Window is { } w) s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w.Id));
                else break;
            }
            return s;
        }
        string Tower(GameState s) => s.Zones[Zone.Environments].Single(x => s.Cards[x].DefinitionId is Quiet or Ringing);
        int Chimes(GameState s) => s.Cards[Tower(s)].Counters.GetValueOrDefault("chime");
        void SetChimes(GameState s, int n, string? face = null) { var t = Tower(s); s.Cards[t].Counters["chime"] = n; if (face is not null) s.Cards[t] = s.Cards[t] with { DefinitionId = face }; }
        List<string> Held(GameState s) => s.Zones[Zone.Captured].Where(x => s.Cards[x].AttachedTo == s.Player.IdentityId).ToList();
        string Mine(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id] = s.Cards[id] with { ControllerId = s.Player.Id }; s.Cards[id].Ready = true; return id; }
        string Minion(GameState s, string code) { var id = k.Put(s, code, Zone.Minions); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id }; return id; }
        GameState Attack(GameState s, string? answer = "no") { s = k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)); return answer is null ? s : Settle(s, answer); }

        Test("catalog: Venom in both modes with Symbiotic Strength required and Down to Earth recommended; one Bell Tower", () =>
        {
            var (_, enc, _) = c.Recipes(Venom());
            Check(enc.ContainsKey(Quiet) && !enc.ContainsKey(Ringing) && enc.ContainsKey(Enraged) && enc[Enraged] == 3 && enc.ContainsKey("27131"), "One two-sided Bell Tower; Symbiotic Strength and Down to Earth");
            Check(c.ScenarioModules["venom"][0].SequenceEqual(["down_to_earth"]) && c.Scenarios["venom"].ClientFixedModules!.SequenceEqual(["symbiotic_strength"]), "Down to Earth first; Symbiotic Strength fixed");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["symbiotic_strength"])) && c.Setups.Any(x => x.Scenario == "sandman" && x.Modules.SequenceEqual(["symbiotic_strength"])), "Symbiotic Strength joins the pool");
        });
        Test("setup: the Bell Tower Quiet side in play; expert's Venom (II) puts Tooth and Nail into play", () =>
        {
            var s = k.Start(Venom(), 7);
            Check(e.Definition(s, s.Villain.CardId).Id == "27073" && s.Villain.Status.Tough == 1 && e.Definition(s, Tower(s)).Id == Quiet, "Venom (I), tough, on the Quiet Bell Tower");
            var x = k.Start(Venom("expert"), 7);
            Check(e.Definition(x, x.Villain.CardId).Id == "27074" && x.Zones[Zone.SideSchemes].Any(id => x.Cards[id].DefinitionId == Tooth), "Expert: Tooth and Nail in play");
        });
        Test("Vengeance: attacking and damaging Venom places a facedown boost card on your identity; a tough card absorbing it places none", () =>
        {
            var s = Start(); s = Attack(s);
            Check(Held(s).Count == 1 && s.Villain.Health < s.Villain.MaxHealth, "Damaged: 1 held card");
            var tough = Start(tough: true); tough = Attack(tough);
            Check(Held(tough).Count == 0, "The tough card took it: no card");
            var ally = Start(); var maria = Mine(ally, "01067", Zone.Allies);
            ally = Settle(k.Apply(Fresh(ally), new(CommandKind.AllyAttack, ally.Player.Id, maria, ally.Villain.CardId)), "no");
            Check(Held(ally).Count == 1, "An ally you control: 1 held card");
        });
        Test("Leave Us Alone!: Venom's activation against you moves your held cards to him as boost cards", () =>
        {
            var s = Start(); s = Attack(s); s.Cards[s.Player.IdentityId].Ready = true; s = Attack(s);
            var held = Held(s); Check(held.Count >= 1, "Held cards");
            s = Until(Fresh(e.ActivateEnemy(s, s.Villain.CardId, true)), x => x.Activation is { BoostDealt: true });
            Check(Held(s).Count == 0 && held.All(h => s.Activation!.BoostIds.Contains(h)), "All held cards are his boost cards for this activation");
        });
        Test("Bell Tower (Quiet): attack damage to Venom may become chime counters; at 3 per player it flips", () =>
        {
            var s = Start(); var hp = s.Villain.Health;
            var asked = k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
            Check(asked.Decision is { } d && d.Options.Select(o => o.Value).SequenceEqual(["no", "yes"]), "The attacking player is asked");
            var chimed = Settle(asked, "yes");
            Check(chimed.Villain.Health == hp && Chimes(chimed) == 2 && Held(chimed).Count == 0, "2 chime counters instead of the damage; no Vengeance");
            var dealt = Settle(asked, "no"); Check(dealt.Villain.Health == hp - 2, "Or the damage");
            var f = Start(); SetChimes(f, 2); f = Attack(f, "yes");
            Check(e.Definition(f, Tower(f)).Id == Ringing && Chimes(f) == 4, "4 of 3: flips to Ringing");
        });
        Test("Bell Tower (Ringing): Venom takes 1 more damage; his attacks spend chime counters to prevent damage to an identity; none left: Quiet", () =>
        {
            var s = Start(); SetChimes(s, 2, Ringing); var hp = s.Villain.Health;
            s = Attack(s, null); s = Settle(s);
            Check(s.Villain.Health == hp - 3, "2 ATK + 1");
            var a = Start(); SetChimes(a, 2, Ringing); var health = a.Player.Health;
            a = Until(Fresh(e.ActivateEnemy(a, a.Villain.CardId, true)), x => x.Activation is null && x.Decision is null && x.Window is null && x.Acknowledgment is null);
            Check(Chimes(a) == 0 && e.Definition(a, Tower(a)).Id == Quiet, "Counters spent, flipped back to Quiet");
            Check(a.Events.Any(x => x.Message.StartsWith("Bell Tower prevents 2 damage")), "2 damage prevented");
        });
        Test("Guard the Bell Tower: the Bell Tower is blank (no offer, no +1) and resets to Quiet with no counters", () =>
        {
            var s = Start(); SetChimes(s, 2, Ringing); s = Reveal(s, Guard);
            Check(Chimes(s) == 0 && e.Definition(s, Tower(s)).Id == Quiet, "Reset");
            var hp = s.Villain.Health; s = k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
            Check(s.Decision is null || !s.Decision.Options.Any(o => o.Value == "yes"), "No offer while blank");
            s = Settle(s); Check(s.Villain.Health == hp - 2, "The damage is dealt");
        });
        Test("\"Now We're Angry!\": +1 ATK and overkill for Venom; each time he takes attack damage it loses a rage counter, then leaves", () =>
        {
            var s = Start(); var angry = k.Put(s, Angry, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), angry));
            Check(s.Cards[angry].AttachedTo == s.Villain.CardId && s.Cards[angry].Counters["rage"] == 2, "Attached with 2 rage counters");
            Check(e.Value(s, s.Villain.CardId, Stat.Attack) == 3 && e.HasKeyword(s, s.Villain.CardId, Keyword.Overkill), "3 ATK and overkill");
            s = Attack(s); Check(s.Cards[angry].Counters["rage"] == 1, "1 left");
            s.Cards[s.Player.IdentityId].Ready = true; s = Attack(s); Check(s.Cards[angry].Zone == Zone.EncounterDiscard, "Discarded when empty");
        });
        Test("Lashing Out and Tooth and Nail: after Venom takes attack damage, its player may remove that much threat; their boosts", () =>
        {
            var s = Start(); var lash = k.Put(s, Lashing, Zone.SideSchemes); s.Cards[lash].Counters["threat"] = 9;
            s = k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)); s = Settle(s, "no");
            Check(s.Cards[lash].Counters["threat"] == 9, "Passed by default");
            var u = Start(); var tooth = k.Put(u, Tooth, Zone.SideSchemes); u.Cards[tooth].Counters["threat"] = 8;
            u = k.Apply(Fresh(u), new(CommandKind.Attack, u.Player.Id, TargetId: u.Villain.CardId)); u = k.Settle(Fresh(u), choose: x => x.Decision!.Options.FirstOrDefault(o => o.Value is "use" or "no")?.Value);
            Check(u.Cards[tooth].Counters["threat"] == 6, "Used: 2 threat removed");
            var tb = Start(); k.Top(tb, Zone.EncounterDeck, Tooth);
            tb = Until(Fresh(e.ActivateEnemy(tb, tb.Villain.CardId, true)), x => x.Events.Any(m => m.Message.StartsWith("Tooth and Nail:")) || x.Activation is null);
            Check(tb.Activation is { Piercing: true }, "Tooth and Nail's boost: piercing");
            var lb = Start(); k.Top(lb, Zone.EncounterDeck, Lashing);
            lb = Until(Fresh(e.ActivateEnemy(lb, lb.Villain.CardId, true)), x => x.Decision is { IndirectAmount: not null } || x.Activation is null);
            Check(lb.Decision is { IndirectAmount: 2 }, "Lashing Out's boost: 2 indirect damage");
        });
        Test("Biting Retort: Venom activates against you with +1 boost icon on each boost card; its boost removes a chime counter", () =>
        {
            var s = Start(); s = RevealNow(s, Biting); s = Until(s, x => x.Activation is { BoostDealt: true });
            Check(s.Activation!.ExtraBoostIcons == 1 && s.Activation.Attack, "Attack with +1 icon per boost card");
            var b = Start(); SetChimes(b, 2); k.Top(b, Zone.EncounterDeck, Biting);
            b = Until(Fresh(e.ActivateEnemy(b, b.Villain.CardId, true)), x => x.Activation is null && x.Decision is null && x.Window is null && x.Acknowledgment is null);
            Check(Chimes(b) == 1 && b.Events.Any(x => x.Message.StartsWith("Biting Retort: 1 chime counter(s) removed")), "As a boost card: 1 chime counter removed");
        });
        Test("For Whom the Bell Tolls: 2 chime counters off; Quiet: take 1 damage; Ringing: remove 1 threat from the main scheme", () =>
        {
            var s = Start(); SetChimes(s, 2); var hp = s.Player.Health; s = Reveal(s, Tolls);
            Check(Chimes(s) == 0 && s.Player.Health == hp - 1, "Quiet: 1 damage");
            var r = Start(); SetChimes(r, 5, Ringing); r.MainScheme.Threat = 4; r = Reveal(r, Tolls);
            Check(Chimes(r) == 3 && r.MainScheme.Threat == 3, "Ringing: 1 threat removed");
            var z = Start(); SetChimes(z, 2, Ringing); z.MainScheme.Threat = 4; var zhp = z.Player.Health; z = Reveal(z, Tolls);
            Check(e.Definition(z, Tower(z)).Id == Quiet && z.Player.Health == zhp - 1, "The last counters flip it to Quiet first: 1 damage");
        });
        Test("Venom (III): 2 facedown boost cards on each identity as he is revealed; Retribution places 2 on the first attack of the turn, 1 after", () =>
        {
            var s = Start(Venom("expert")); Move(s, s.Villain.CardId, Zone.SetAside); var three = k.Put(s, "27075", Zone.Villain); s.Villains[0].CardId = three;
            s = k.Settle(Fresh(s)); var before = Held(s).Count;
            s.Queue.Add(new Effect(EffectKind.StageSetup, three)); s.Acknowledgment = new(NextId(s), "Test", "Staged", []); s = k.Settle(k.Ack(s));
            Check(Held(s).Count == before + 2, "When Revealed: 2 held cards");
            s.Villain.Status.Tough = 0; s = Attack(s); Check(Held(s).Count == before + 4, "First attack this turn: 2");
            s.Cards[s.Player.IdentityId].Ready = true; s.Villain.Status.Tough = 0; s = Attack(s); Check(Held(s).Count == before + 5, "Second: 1");
        });
        Test("Symbiotic Strength: Improvised Weapons' amplify icon; Violent Tendencies; Unstable Sentience and its boost", () =>
        {
            var s = Start(); var amplify = e.AmplifyIcons(s); var weapons = k.Put(s, Improvised, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), weapons));
            Check(s.Cards[weapons].AttachedTo == s.Villain.CardId && e.AmplifyIcons(s) == amplify + 1, "Attached; one more amplify icon in play");
            var v = Start(); var violent = k.Put(v, Violent, Zone.EncounterDeck); v = Settle(e.RevealEncounter(Fresh(v), violent));
            var boosts = v.Zones[Zone.Boost].Count; v = Attack(v);
            Check(v.Zones[Zone.Boost].Count == boosts + 1 && v.Cards[violent].Zone == Zone.Attachments, "2 damage: a boost card, stays");
            var big = Start(); var vt = k.Put(big, Violent, Zone.EncounterDeck); big = Settle(e.RevealEncounter(Fresh(big), vt));
            var kick = k.Put(big, "01005", Zone.Hand); foreach (var code in new[] { "01088", "01089", "01090" }) k.Put(big, code, Zone.Hand);
            big = k.Apply(Fresh(big), new(CommandKind.InitiatePlay, big.Player.Id, kick)); big = k.Apply(Fresh(big), new(CommandKind.PlayCard, big.Player.Id, kick, big.Villain.CardId, CardIds: big.Zones[Zone.Hand].Where(x => x != kick).ToList()));
            big = Settle(big, "no"); Check(big.Cards[vt].Zone == Zone.EncounterDiscard, "Swinging Web Kick's 8: discarded");
            var u = Start(); u = Reveal(u, Unstable);
            Check(u.Events.Any(x => x.Message.StartsWith("Unstable Sentience gives")), "A facedown boost card for the villain");
            var ub = Start(); k.Top(ub, Zone.EncounterDeck, Unstable);
            ub = Until(Fresh(e.ActivateEnemy(ub, ub.Villain.CardId, true)), x => x.Events.Any(m => m.Message.StartsWith("Unstable Sentience:")) || x.Activation is null);
            Check(ub.Events.Any(m => m.Message.StartsWith("Unstable Sentience: 2 boost icon(s)")) && ub.Activation is { Overkill: true }, "As a boost: +2 icons and overkill");
        });
        Test("Webbed Up: your hero's next attack discards it instead and stuns you; a stunned hero's attack leaves it; its boost", () =>
        {
            var s = Start(); var web = k.Put(s, Webbed, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), web));
            Check(s.Cards[web].AttachedTo == s.Player.IdentityId, "On your identity");
            var hp = s.Villain.Health; s = Settle(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
            Check(s.Villain.Health == hp && s.Cards[web].Zone == Zone.EncounterDiscard && s.Player.Status.Stunned == 1, "Attack replaced; discarded; stunned");
            var st = Start(); var w2 = k.Put(st, Webbed, Zone.EncounterDeck); st = Settle(e.RevealEncounter(Fresh(st), w2)); st.Player.Status.Stunned = 1;
            st = Settle(k.Apply(Fresh(st), new(CommandKind.Attack, st.Player.Id, TargetId: st.Villain.CardId)));
            Check(st.Cards[w2].Zone == Zone.Attachments && st.Player.Status.Stunned == 0, "Already stunned: the stun goes, Webbed Up stays");
            var ev = Start(); var w3 = k.Put(ev, Webbed, Zone.EncounterDeck); ev = Settle(e.RevealEncounter(Fresh(ev), w3));
            var kick = k.Put(ev, "01005", Zone.Hand); foreach (var code in new[] { "01088", "01089", "01090" }) k.Put(ev, code, Zone.Hand); var vhp = ev.Villain.Health;
            ev = k.Apply(Fresh(ev), new(CommandKind.InitiatePlay, ev.Player.Id, kick)); ev = Settle(k.Apply(Fresh(ev), new(CommandKind.PlayCard, ev.Player.Id, kick, ev.Villain.CardId, CardIds: ev.Zones[Zone.Hand].Where(x => x != kick).ToList())), "no");
            Check(ev.Villain.Health == vhp && ev.Cards[w3].Zone == Zone.EncounterDiscard && ev.Player.Status.Stunned == 1, "An attack event is cancelled the same way");
            var wb = Start(); k.Top(wb, Zone.EncounterDeck, Webbed);
            wb = Until(Fresh(e.ActivateEnemy(wb, wb.Villain.CardId, true)), x => x.Events.Any(m => m.Message.StartsWith("Webbed Up: you are stunned")) || x.Activation is null);
            Check(wb.Player.Status.Stunned == 1, "As a boost: you are stunned");
        });
        Test("Enraged Symbiote (guard, patrol), Swinging Assault (alter-ego: to hero form, attacked; hero: an extra boost card)", () =>
        {
            var s = Start(); var sym = Minion(s, Enraged);
            Check(e.HasKeyword(s, sym, Keyword.Guard) && e.HasKeyword(s, sym, Keyword.Patrol), "Guard and patrol");
            var a = Start(hero: false); a = RevealNow(a, Swinging); a = Until(a, x => x.Activation is not null);
            Check(a.Player.Form == Form.Hero && a.Activation is { Attack: true }, "Alter-ego: changed to hero form and attacked");
            var h = Start(); h = RevealNow(h, Swinging); h = Until(h, x => x.Activation is { BoostDealt: true });
            Check(h.Activation!.BoostIds.Count == 2, "Hero: 2 boost cards");
        });
        Test("checkpoint: the Bell Tower's offer restores to the same outcome", () =>
        {
            var s = Start(); s = k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
            Check(e.Checkpoint(Settle(s, "yes")) == e.Checkpoint(Settle(e.Restore(e.Checkpoint(s)), "yes")), "Restores");
        });
        Test("fuzz: both modes, three players, and Symbiotic Strength against other villains", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var setups = new List<GameSetup> { Venom(), Venom("expert", "thor"),
                Venom() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] },
                Venom("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("hulk", "hulk-aggression")] },
                Venom(scenario: "rhino", module: "symbiotic_strength"), Venom("expert", scenario: "sandman", module: "symbiotic_strength") };
            foreach (var setup in setups) for (uint seed = 1; seed <= 6; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
        });
    }
}
