using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Setup-agnostic helpers for content tests (docs/roadmap.md, I1). Existing MVP checks keep
// their local helpers; new tests should use these.
sealed class Kit(GameEngine e)
{
    public GameEngine Engine => e;

    public static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    // Log entries since a point, so a check reads what its own action did rather than the whole game's log (Q3.5).
    public static IEnumerable<DomainEvent> Since(GameState s, int before) => s.Events.Skip(before);

    // A supported setup, chosen by identity and scenario ids (first match), or the default.
    public GameSetup Setup(string? identity = null, string? scenario = null) =>
        e.Catalog.FirstSetup((i, _) => identity is null || i == identity, scenario)
        ?? throw new InvalidOperationException("No matching setup");
    // Same form as tools/Observe/setups.mjs; a scenario played without a modular set is "none".
    // Setups for the exhaustive one-round checks: every deck, scenario and difficulty; every module
    // choice of a one-set scenario; for a several-set scenario its default combination, then further
    // combinations until each pool set has appeared once (Crossbones: about 4 of 165).
    public static IEnumerable<GameSetup> OneRoundSlice(Catalog c) =>
        OneRoundSlice(c.SupportedIdentityList, c.SupportedScenarioList, c.ScenarioModules,
            Environment.GetEnvironmentVariable("MC_KIT_EXHAUSTIVE") == "1" ? c.Setups : null);

    internal static IEnumerable<GameSetup> OneRoundSlice(IReadOnlyList<SupportedIdentity> identities,
        IReadOnlyList<SupportedScenario> scenarios, IReadOnlyDictionary<string,IReadOnlyList<List<string>>> modulesByScenario,
        IEnumerable<GameSetup>? exhaustive)
    {
        var chosen = new Dictionary<string, HashSet<string>>();
        foreach (var (scenario, choices) in modulesByScenario)
        {
            if (choices.All(m => m.Count <= 1)) { chosen[scenario] = choices.Select(m => string.Join("+", m)).ToHashSet(); continue; }
            var keep = new HashSet<string>(); var seen = new HashSet<string>();
            foreach (var m in choices) if (keep.Count == 0 || m.Any(x => !seen.Contains(x))) { keep.Add(string.Join("+", m)); seen.UnionWith(m); }
            chosen[scenario] = keep;
        }
        if (exhaustive != null)
            return exhaustive.Where(s => chosen[s.Scenario].Contains(string.Join("+", s.Modules)));

        var decks = identities.SelectMany(i => i.Decks.Select(d => (i.Identity, Deck: d))).ToArray();
        var segments = scenarios.Where(sc => modulesByScenario[sc.Scenario].Count > 0)
            .SelectMany(sc => sc.Difficulties.Select(d => (sc.Scenario, Difficulty: d))).ToArray();
        var picked = new List<GameSetup>();
        var keys = new HashSet<string>();
        void Pick((string Identity, string Deck) deck, string scenario, string difficulty, List<string> modules)
        {
            var setup = new GameSetup(deck.Identity, deck.Deck, scenario, difficulty, modules);
            if (keys.Add(Name(setup))) picked.Add(setup);
        }
        foreach (var deck in decks)
            foreach (var (scenario, difficulty) in segments)
                Pick(deck, scenario, difficulty, modulesByScenario[scenario][0]);

        // Rotate even when a default has already been emitted.
        int index = 0;
        foreach (var (scenario, difficulty) in segments)
            foreach (var modules in modulesByScenario[scenario])
                if (chosen[scenario].Contains(string.Join("+", modules)))
                    Pick(decks[index++ % decks.Length], scenario, difficulty, modules);
        return picked;
    }
    // The difficulty segment names any alternative sets after the difficulty: "expert+standard_ii" (C11.3).
    // Only explicit pairs add a suffix, leaving existing replay names stable.
    public static string Name(GameSetup s) => $"{s.Identity}/{s.Deck}/{s.Scenario}/{string.Join("+", (s.AlternativeSets ?? []).Prepend(s.Difficulty))}/{(s.Modules.Count == 0 ? "none" : string.Join("+", s.Modules))}" +
        (s.MainSchemeStage1 is {} first && s.MainSchemeStage2 is {} second ? $"/{first}+{second}" : "") +
        (s.Seats is { Count: > 0 } ? "@" + string.Join(",", s.Seats.Select(p => p.Identity)) : "");
    // A setup by its Name: a listed one, or a choice the catalog checks by rule (The Hood's sets, alternative sets).
    public static GameSetup? FromName(Catalog c, string name)
    {
        if (name.Split('@') is [var primary, var partners])
        {
            var game = FromName(c, primary);
            if (game == null) return null;
            var seats = new List<SeatSetup>();
            foreach (var partner in partners.Split(','))
            {
                if (partner == game.Identity || seats.Any(s => s.Identity == partner) || seats.Count == 3 ||
                    c.FirstSetup((i, _) => i == partner, game.Scenario) is not {} other) return null;
                seats.Add(new(partner, other.Deck));
            }
            return game with { Seats = seats };
        }
        var parts = name.Split('/');
        if (parts.Length is not (5 or 6)) return null;
        var (identity, deck, scenario, difficulty, modules) = (parts[0], parts[1], parts[2], parts[3], parts[4]);
        var editions = difficulty.Split('+');
        var listed = c.FirstSetup((i, d) => i == identity && d == deck, scenario, d => d == editions[0]);
        if (listed != null && parts.Length == 6)
        {
            if (parts[5].Split('+') is not [var first, var second]) return null;
            listed = listed with { MainSchemeStage1 = first, MainSchemeStage2 = second };
        }
        return listed is null ? null : c.WithChoices(listed, modules == "none" ? [] : modules.Split('+'), editions[1..]);
    }

    // A new game after keeping the opening hand; optionally flipped to hero form, passing any
    // response the flip offers (She-Hulk's "Do You Even Lift?").
    public GameState Start(GameSetup? setup = null, uint seed = 1, bool hero = false)
    {
        var s = e.Create("kit", seed, setup: setup ?? GameSetup.Default);
        s = Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
        if(s.Decision is not null||s.Acknowledgment is not null)s=Settle(s); // Player setup abilities and deferred setup reveals (Hela) resolve after mulligan.
        if (!hero) return s;
        s = Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
        // Changing to hero form can ask something (Spectrum's Energy Transformation): settle it with the defaults.
        return s.Window is not null || s.Decision is not null || s.Acknowledgment is not null ? Settle(s) : s;
    }

    public GameState Apply(GameState s, Command c)
    {
        var r = e.Apply(s, c); Check(r.Accepted, r.Error ?? "Rejected command"); return r.State;
    }
    public void Reject(GameState s, Command c)
    {
        var before = e.Checkpoint(s); var r = e.Apply(s, c);
        Check(!r.Accepted && e.Checkpoint(r.State) == before, "Invalid command accepted or changed state");
    }

    // Card instances by definition. Put moves an existing copy, or creates one if this setup has
    // none (any card in the loaded packs), so tests can stage cards from other content.
    public string Find(GameState s, string code) => s.Cards.Values.First(c => c.DefinitionId == code).Id;
    public string Put(GameState s, string code, Zone zone)
    {
        var existing = s.Cards.Values.FirstOrDefault(c => c.DefinitionId == code && c.Zone != zone);
        if (existing is not null) { Move(s, existing.Id, zone); return existing.Id; }
        Check(e.Catalog.Definitions.TryGetValue(code, out var d), "Unknown card " + code);
        var id = NextId(s);
        var encounter = d!.Type is "villain" or "main_scheme" or "attachment" or "minion" or "treachery" or "side_scheme" or "environment" or "obligation";
        s.Cards[id] = new(id, code, encounter ? "encounter" : s.Player.Id, zone); s.Zones[zone].Add(id);
        return id;
    }
    public string Top(GameState s, Zone deck, string code)
    {
        var id = Put(s, code, deck); s.Zones[deck].Remove(id); s.Zones[deck].Insert(0, id); return id;
    }
    public void ClearHand(GameState s) { foreach (var id in s.Zones[Zone.Hand].ToArray()) Move(s, id, Zone.PlayerDeck); }

    public GameState Choose(GameState s, string value)
    {
        var d = s.Decision ?? throw new Exception("No pending decision");
        return Apply(s, new(CommandKind.Choose, s.Player.Id, DecisionId: d.Id, ChoiceId: d.Options.Single(o => o.Value == value).Id));
    }
    public GameState Ack(GameState s) => Apply(s, new(CommandKind.Acknowledge, s.Player.Id, DecisionId: s.Acknowledgment!.Id));

    // Resolve pending pauses with simple defaults (pass, first option, no defender) until the
    // player can act again or the game ends.
    public GameState Settle(GameState s, Func<GameState, string?>? choose = null, string defender = "none", bool useInterrupt = false, int limit = 500)
    {
        for (var n = 0; n < limit && s.Phase != Phase.GameOver; n++)
        {
            if (s.Acknowledgment is not null) { s = Ack(s); continue; }
            if(s.Payment is {ByEffect:true,Ability:true}) { s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id)); continue; }
            if(s.Decision is {IndirectAmount: not null}){s=AllocateIndirect(s);continue;}
            if(s.Decision is {MinSelections:>1} multiple&&choose is null)
            {s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:multiple.Id,ChoiceId:string.Join(',',multiple.Options.Take(multiple.MinSelections).Select(o=>o.Id))));continue;}
            if (s.Decision is { } d) { s = Choose(s, choose?.Invoke(s) ?? d.Options.FirstOrDefault(o => o.Value is "pass" or "decline")?.Value ?? d.Options[0].Value); continue; }
            if (s.Activation?.AwaitingDefender == true) { s = Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: defender, DecisionId: s.Activation.Id)); continue; }
            if (s.Window is { } w) { s = Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: useInterrupt ? e.InterruptOptions(s).FirstOrDefault() : null, DecisionId: w.Id)); continue; }
            return s;
        }
        Check(s.Phase == Phase.GameOver, $"Resolution exceeded bounded steps in {Name(s.Setup)} at {s.Decision?.Prompt} {s.Acknowledgment?.Message} {s.Window?.Kind} {s.Payment?.CardId}"); return s;
    }

    // Assign a pending indirect-damage packet in target order, as much as each can take.
    public GameState AllocateIndirect(GameState s)
    {
        var indirect=s.Decision!;var allocation=new Dictionary<string,int>();var targets=e.AllocationTargets(s,indirect);var left=Math.Min(indirect.IndirectAmount!.Value,targets.Values.Sum());
        foreach(var pair in targets){var assigned=Math.Min(left,pair.Value);allocation[pair.Key]=assigned;left-=assigned;}
        return Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:indirect.Id,ChoiceId:System.Text.Json.JsonSerializer.Serialize(allocation)));
    }
    // End the player turn: discard down to hand size from the front, then draw and ready.
    public GameState EndTurn(GameState s)
    {
        s = Apply(s, new(CommandKind.EndTurn, s.Player.Id));
        if (s.Phase != Phase.Discard) return s;
        while (s.Zones[Zone.Hand].Count > e.HandSize(s)) s = Apply(s, new(CommandKind.DiscardCard, s.Player.Id, s.Zones[Zone.Hand][0]));
        return Apply(s, new(CommandKind.ConfirmDiscard, s.Player.Id));
    }
}
