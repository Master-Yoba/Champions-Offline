using System.Text.Json;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

public sealed partial class EngineAdapter
{
    private const int Wildcard = 12, OfferPrice = 3, DirectPrice = 5, CratePrice = 6, Bundle = 3;
    private const int BandWins = 3, VillainWins = 2, TopBand = 4;
    private sealed record Mission(string VtChallengeId, string VillainId, int Rating, bool IsExpert, bool IsFrontier, int RpReward, int DropCount);
    private sealed record Drop(string Id, string Name, string Aspect, int Cycle, string ImageUrl, bool IsNew);
    private sealed record Reward(bool HasProfile, bool Applied, List<Drop> Cards, List<string> Milestones, List<string> PoolsOpened, int PendingRecruitments);
    private sealed class Journey
    {
        public List<string> Heroes { get; set; } = [];
        public HashSet<string> Cards { get; set; } = [];
        public List<string> Villains { get; set; } = [];
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int Band { get; set; }
        public int FrontierWins { get; set; }
        public int Points { get; set; }
        public int Pending { get; set; }
        public bool Classic { get; set; }
        public bool ExpertWin { get; set; }
        public string? Focus { get; set; }
        public List<string> Choices { get; set; } = [];
        public List<string> Offers { get; set; } = [];
        public List<string> Drops { get; set; } = [];
        public List<string> Crate { get; set; } = [];
        public List<string> Milestones { get; set; } = [];
        public Dictionary<string, Mission> PendingMissions { get; set; } = [];
        public Dictionary<string, Reward> AppliedRewards { get; set; } = [];
    }

    private sealed record HeroOption(string Name, string Pack, string ImageUrl);
    private sealed record Pool(PackDefinition Pack, int Cycle, bool IsBox, List<string> Cards);
    private sealed record Challenge(string Id, string Name, string VillainId, string Villain, string[] ModuleIds,
        string[] Modules, int Difficulty, int Cycle, string? Notes);
    private sealed record Opponent(string Id, string Name, int MinRating);
    private sealed record JourneyCatalog(List<HeroOption> Heroes, List<Pool> Pools, Challenge[] Challenges,
        List<Opponent> Villains, Dictionary<string, Pool> Sources);
    private JourneyCatalog? journeyCatalog;
    private JourneyCatalog JourneyContent()
    {
        if (journeyCatalog != null) return journeyCatalog;
        var folder = Path.Combine(root, "vendor", "client");
        using var current = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "current.json")));
        var snapshot = current.RootElement.GetProperty("snapshotId").GetString()!;
        using var vt = JsonDocument.Parse(FilterVtChallenges(File.ReadAllText(Path.Combine(folder, snapshot, "data", "vt-challenges.json"))));
        var challenges = vt.RootElement.GetProperty("challenges").Deserialize<Challenge[]>(ChallengeJson)!
            // Some curated introductory missions have negative difficulty. Clearance starts at zero.
            .Select(c => c with { Difficulty = Math.Max(0, c.Difficulty) }).ToArray();
        var villains = OfferedScenarios.Select(s => s.Scenario)
            .Where(id => challenges.Any(c => c.VillainId == id))
            .Select(id => new Opponent(id, VillainLabel(id), challenges.Where(c => c.VillainId == id).Min(c => c.Difficulty)))
            .OrderBy(v => v.MinRating).ToList();

        List<HeroOption> heroes = [];
        List<Pool> pools = [];
        var cycle = 0;
        var cards = BuilderCards().ToLookup(d => d.PackCode);
        foreach (var pack in catalog.Packs.Values)
        {
            var members = SupportedIdentities.Where(i => catalog.Definitions[catalog.Identities[i].HeroFace].PackCode == pack.Code).ToList();
            heroes.AddRange(members.Select(i => new HeroOption(HeroName(i), pack.Code, "/images/cards/" + catalog.Identities[i].HeroFace + ".jpg")));
            if (members.Count > 1 && pack.Code != "core") cycle++;
            if (cards.Contains(pack.Code)) pools.Add(new(pack, cycle, members.Count != 1, cards[pack.Code].Select(d => d.Id).ToList()));
        }
        return journeyCatalog = new(heroes, pools, challenges, villains,
            pools.SelectMany(p => p.Cards.Select(id => (id, p))).ToDictionary(x => x.id, x => x.p));
    }

    private string? Locked(Journey j, string identity, IEnumerable<string> ids)
    {
        if (j.Heroes.Count == 0) return "Create an Endeavor profile first.";
        if (!j.Heroes.Contains(HeroName(identity))) return "Recruit " + HeroName(identity) + " first.";
        var signature = DeckRules.Signature(catalog, identity);
        var locked = ids.Where(id => !signature.ContainsKey(id)).Select(Canonical).Distinct()
            .Where(id => JourneyContent().Sources.ContainsKey(id) && !j.Cards.Contains(id)).Select(id => catalog.Definitions[id].Name).ToList();
        return locked.Count == 0 ? null : "Locked cards: " + string.Join(", ", locked);
    }

    private readonly SemaphoreSlim journeyGate = new(1, 1);
    private Dictionary<string, Journey>? journeys;
    private async Task<CompatibilityReply> HandleEndeavorAsync(CompatibilityRequest request, CancellationToken ct,
        PresetRequest? setup = null, CompatibilityReply? validation = null)
    {
        var (method, path, body, owner) = request;
        if (string.IsNullOrEmpty(owner)) return Reject(401, "A local profile is required.");
        await journeyGate.WaitAsync(ct);
        try
        {
            var file = profileDataRoot == null ? null : Path.Combine(profileDataRoot, "endeavor.json");
            journeys ??= File.Exists(file) ? JsonSerializer.Deserialize<Dictionary<string, Journey>>(File.ReadAllText(file), ChallengeJson)
                ?? throw new JsonException("Invalid Endeavor store.") : [];
            // Work on a private copy so a rejected request or failed write cannot spend points.
            var j = journeys.TryGetValue(owner, out var saved)
                ? JsonSerializer.SerializeToElement(saved, ChallengeJson).Deserialize<Journey>(ChallengeJson)! : new Journey();
            async Task<CompatibilityReply> Save(CompatibilityReply reply)
            {
                var updated = new Dictionary<string, Journey>(journeys);
                if (j.Heroes.Count == 0) updated.Remove(owner);
                else updated[owner] = j;
                if (file != null)
                {
                    Directory.CreateDirectory(profileDataRoot!);
                    await File.WriteAllTextAsync(file + ".tmp", JsonSerializer.Serialize(updated, ChallengeJson), CancellationToken.None);
                    File.Move(file + ".tmp", file, true);
                }
                journeys = updated;
                return reply;
            }
            if (validation != null)
            {
                var id = body!.Value.GetProperty("deckId").GetInt64();
                var deck = Precons.FirstOrDefault(d => d.Answers(id));
                var local = decks?.Find(id, owner);
                var error = deck != null ? Locked(j, deck.Identity, deck.Cards.Keys)
                    : local != null ? Locked(j, local.Identity, local.Cards.Keys) : "Deck unavailable.";
                return error == null ? validation : Reply(200, DeckResponse(false, null, null, null, [error], []));
            }
            if (path == "/api/deck-builder/catalog/endeavor" && method == "GET") return Reply(200, BuildCatalog(j));
            if (path == "/api/deck-builder/validate/endeavor" && method == "POST")
                return Reply(200, Legality(Body<DeckDraftRequest>(body) ?? throw new RuleViolation("Missing deck."), j));

            var active = j.Heroes.Count != 0;
            const string gamePath = "/api/endeavor/game/";
            if (method == "GET" && path.StartsWith(gamePath, StringComparison.Ordinal))
            {
                var id = path[gamePath.Length..];
                if (j.AppliedRewards.TryGetValue(id, out var prior)) return WebReply(prior with { Applied = false });
                if (Find(id, owner) is not {} game) return Reject(404, "Local game not found for this browser");
                if (!j.PendingMissions.TryGetValue(id, out var mission)) return WebReply(new Reward(false, false, [], [], [], 0));
                var result = await game.Coordinator.ReadAsync(s => s.Phase == Phase.GameOver ? s.Result : null, ct);
                if (result == null) return WebReply(new Reward(active, false, [], [], [], j.Pending));
                var reward = FinishMission(j, mission, result == "Victory");
                j.PendingMissions.Remove(id);
                j.AppliedRewards[id] = reward;
                return await Save(WebReply(reward));
            }
            if (method == "GET" && path == "/api/endeavor/state") return JourneyState(j);
            if (method == "GET" && path == "/api/endeavor/library") return JourneyLibrary(j);
            if (method != "POST") return Reject(404, "Unknown Endeavor request.");
            if (!active && path != "/api/endeavor/create") return Reject(400, "Create an Endeavor profile first.");
            if (setup != null)
            {
                var challenge = Available(j).FirstOrDefault(c => c.Id == setup.EndeavorVtChallengeId && c.VillainId == setup.VillainId);
                if (challenge == null || setup.EndeavorStandardTier is < 0 or > 3 || setup.EndeavorExpertTier is < 0 or > 2)
                    return Reject(400, "Unavailable mission or difficulty.");
                var tier = Math.Max(setup.EndeavorExpert ? 1 : 0, setup.EndeavorExpertTier);
                var modules = challenge.ModuleIds.Where(m => m is not ("Standard" or "Expert")).ToList();
                modules.Add(setup.EndeavorStandardTier switch { 3 => "Standard III", 2 => "Standard II", _ => "Standard" });
                if (tier > 0) modules.Add(tier == 2 ? "Expert II" : "Expert");
                var preset = setup with { ModuleIds = modules, Difficulty = tier > 0 ? "Expert" : "Standard" };
                var chosen = ChooseSetup(preset, owner);
                if (chosen == null) return Reject(400, Unsupported(preset));
                foreach (var seat in (chosen.Seats ?? []).Append(new SeatSetup(chosen.Identity, chosen.Deck, chosen.DeckList)))
                    if (Locked(j, seat.Identity, (seat.DeckList?.Cards ?? catalog.Decks[seat.Deck].Cards).Keys) is {} error)
                        return Reject(400, error);
                var (id, refused) = await CreateGameAsync(owner, chosen, ct);
                if (id == null) return refused!;
                // Match the frozen briefing's StepUpRp for upgrading the rolled sets.
                var terms = Terms(j, challenge, setup.EndeavorExpert);
                var bonus = 50 * ((setup.EndeavorStandardTier == 2 ? 1 : 0) + tier - (setup.EndeavorExpert ? 1 : 0));
                j.PendingMissions[id] = terms with { IsExpert = tier > 0, RpReward = terms.RpReward + bonus };
                return await Save(Reply(200, new PresetResponse(id)));
            }
            string? Field(string key) => body is {ValueKind: JsonValueKind.Object} b && b.TryGetProperty(key, out var value) ? value.GetString()?.Trim() : null;
            var data = JourneyContent();
            switch (path)
            {
                case "/api/endeavor/create":
                    if (active) return Reject(409, "Reset the existing Endeavor first.");
                    var band = body is {ValueKind: JsonValueKind.Object} input && input.TryGetProperty("startingBand", out var n) ? n.GetInt32() : 0;
                    var first = Starters(data).Find(h => SameHero(h, Field("starterHero")));
                    var second = Seconds(data).Find(h => SameHero(h, Field("secondHero")));
                    if (band is < 0 or > 2 || first == null || (!string.IsNullOrEmpty(Field("secondHero")) && (second == null || second == first)))
                        return Reject(400, "Choose valid starting heroes and band.");
                    j.Band = band;
                    j.Heroes.Add(first.Name);
                    if (second != null) j.Heroes.Add(second.Name);
                    j.Villains = data.Villains.Where(v => v.MinRating <= band).Take(3).Select(v => v.Id).ToList();
                    foreach (var pool in data.Pools.Where(p => p.Pack.Code == "core" || p.Pack.Code == first.Pack || p.Pack.Code == second?.Pack))
                        j.Cards.UnionWith(pool.Cards);
                    Refresh(j);
                    break;
                case "/api/endeavor/reset":
                    if (Field("confirm") != "RESET") return Reject(400, "Confirm with RESET.");
                    j = new();
                    break;
                case "/api/endeavor/roll":
                    return Briefing(j, Field("villainId"));
                case "/api/endeavor/switch-rules":
                    j.Classic = !j.Classic;
                    Refresh(j);
                    break;
                case "/api/endeavor/salvage":
                    var focus = Field("pool");
                    if (!string.IsNullOrEmpty(focus) && !Open(j).Any(p => p.Pack.Code == focus)) return Reject(400, "Choose an open pool.");
                    j.Focus = string.IsNullOrEmpty(focus) ? null : focus;
                    break;
                case "/api/endeavor/recruit":
                case "/api/endeavor/recruit-wildcard":
                    var wild = path.EndsWith("-wildcard", StringComparison.Ordinal);
                    var hero = data.Heroes.Find(h => SameHero(h, Field("hero")));
                    if (hero == null || j.Heroes.Contains(hero.Name) || (wild ? j.Points < Wildcard : j.Pending == 0 || !j.Choices.Contains(hero.Name)))
                        return Reject(400, "Recruitment unavailable.");
                    if (wild) j.Points -= Wildcard;
                    else j.Pending--;
                    j.Heroes.Add(hero.Name);
                    j.Drops = Grant(j, data.Pools.Where(p => p.Pack.Code == hero.Pack).SelectMany(p => p.Cards), Bundle);
                    RecruitOptions(j);
                    Refresh(j);
                    break;
                case "/api/endeavor/shop/buy":
                case "/api/endeavor/shop/buy-direct":
                    var direct = path.EndsWith("-direct", StringComparison.Ordinal);
                    var price = direct ? DirectPrice : OfferPrice;
                    var card = Field("cardId");
                    if (card == null || j.Points < price || !Stock(j).Contains(card) || (!direct && !j.Offers.Contains(card)))
                        return Reject(400, "Purchase unavailable.");
                    j.Points -= price;
                    j.Cards.Add(card);
                    j.Offers.Remove(card);
                    break;
                case "/api/endeavor/shop/crate":
                    if (j.Points < CratePrice || Stock(j).Count() < Bundle) return Reject(400, "Crate unavailable.");
                    j.Points -= CratePrice;
                    j.Crate = Grant(j, Stock(j), Bundle);
                    j.Offers.RemoveAll(j.Cards.Contains);
                    break;
                default: return Reject(404, "Unknown Endeavor request.");
            }
            return await Save(JourneyState(j));
        }
        catch (Exception ex) when (ex is RuleViolation or JsonException or InvalidOperationException or FormatException)
        {
            return Reject(400, ex.Message);
        }
        finally { journeyGate.Release(); }
    }

    private static CompatibilityReply WebReply(object value) => new(200, JsonSerializer.SerializeToElement(value, ChallengeJson));
    private static bool SameHero(HeroOption h, string? name) => string.Equals(h.Name, name, StringComparison.OrdinalIgnoreCase);
    private static List<HeroOption> Starters(JourneyCatalog data)
    {
        var core = data.Heroes.Where(h => h.Pack == "core").ToList();
        return core.Count == 0 ? data.Heroes.Take(5).ToList() : core;
    }

    private static List<HeroOption> Seconds(JourneyCatalog data) => data.Heroes
        .Where(h => data.Pools.Any(p => p.Cycle == 0 && !p.IsBox && p.Pack.Code == h.Pack)).ToList();

    private IEnumerable<Challenge> Available(Journey j) => JourneyContent().Challenges
        .Where(c => j.Villains.Contains(c.VillainId) && c.Difficulty <= j.Band + 1);
    private static Mission Terms(Journey j, Challenge c, bool expert) =>
        new(c.Id, c.VillainId, c.Difficulty, expert, c.Difficulty >= j.Band, 2 + c.Difficulty + (expert ? 2 : 0), expert ? 3 : 2);
    private CompatibilityReply Briefing(Journey j, string? villain)
    {
        if (!string.IsNullOrEmpty(villain) && !j.Villains.Contains(villain)) return Reject(400, "Villain locked.");
        var candidates = Available(j).Where(c => string.IsNullOrEmpty(villain) || c.VillainId == villain).Shuffle().ToList();
        var picks = candidates.OrderBy(c => c.Difficulty).Take(1)
            .Concat(candidates.OrderByDescending(c => c.Difficulty).Take(1)).Concat(candidates).DistinctBy(c => c.Id).Take(3);
        return WebReply(new { options = picks.Select((c, i) =>
        {
            var m = Terms(j, c, i == 2);
            return new
            {
                m.VtChallengeId, c.Name, c.VillainId, villainName = c.Villain, moduleNames = c.Modules, c.ModuleIds,
                requiredModuleNames = FixedModules(c.VillainId).Select(id => catalog.SetNames.GetValueOrDefault(id, id)),
                m.Rating, c.Cycle, c.Notes, m.IsExpert, m.IsFrontier, m.RpReward, m.DropCount
            };
        }) });
    }

    private int Clearance(Journey j) => Math.Min(j.Band + 1 + j.Wins / 6, JourneyContent().Pools.Max(p => p.Cycle));
    private static string CycleLabel(int cycle) => cycle == 0 ? "Core" : $"Cycle {cycle}";
    private IEnumerable<Pool> Open(Journey j)
    {
        var data = JourneyContent();
        var clearance = Clearance(j);
        var packs = data.Heroes.Where(h => j.Heroes.Contains(h.Name)).Select(h => h.Pack).ToHashSet();
        return data.Pools.Where(p => j.Heroes.Count > 0 && (j.Classic ? p.Cycle <= clearance :
            packs.Contains(p.Pack.Code) || p.IsBox && p.Cycle <= clearance));
    }
    private IEnumerable<string> Stock(Journey j) => Open(j).SelectMany(p => p.Cards).Where(id => !j.Cards.Contains(id));
    private void Refresh(Journey j)
    {
        if (!Open(j).Any(p => p.Pack.Code == j.Focus)) j.Focus = null;
        j.Offers = Stock(j).Shuffle().Take(5).ToList();
    }
    private void RecruitOptions(Journey j)
    {
        var remaining = JourneyContent().Heroes.Select(h => h.Name).Except(j.Heroes).ToList();
        j.Pending = Math.Min(j.Pending, remaining.Count);
        j.Choices = j.Pending == 0 ? [] : remaining.Shuffle().Take(3).ToList();
    }
    private List<string> Grant(Journey j, IEnumerable<string> source, int count)
    {
        var sources = JourneyContent().Sources;
        var ids = source.Except(j.Cards).Shuffle().OrderByDescending(id => sources[id].Pack.Code == j.Focus).Take(count).ToList();
        j.Cards.UnionWith(ids);
        return ids;
    }
    private Drop CardDrop(string id, bool fresh)
    {
        var d = catalog.Definitions[id];
        return new(id, d.Name, Title(d.Aspect), JourneyContent().Sources[id].Cycle, "/images/cards/" + id + ".jpg", fresh);
    }
    private sealed record Milestone(string Id, string Title, string Description, bool Achieved);
    private static IEnumerable<Milestone> Goals(Journey j)
    {
        yield return new("first", "First victory", "Win a mission.", j.Wins > 0);
        yield return new("expert", "Expert victory", "Win on Expert.", j.ExpertWin);
        yield return new("ten", "Veteran", "Win ten missions.", j.Wins >= 10);
        for (int band = 1; band <= TopBand; band++)
            yield return new($"band-{band}", $"Clearance {band}", $"Reach band {band}.", j.Band >= band);
    }
    private Reward FinishMission(Journey j, Mission mission, bool won)
    {
        j.Points += won ? mission.RpReward : 1;
        j.Drops = [];
        j.Milestones = [];
        if (!won)
        {
            j.Losses++;
            return new(true, true, [], [], [], j.Pending);
        }
        var previous = Goals(j).Where(g => g.Achieved).Select(g => g.Title).ToList();
        var open = Open(j).ToList();
        j.Drops = Grant(j, Stock(j), mission.DropCount);
        j.Wins++;
        j.ExpertWin |= mission.IsExpert;
        if (j.Wins % VillainWins == 0 && JourneyContent().Villains.FirstOrDefault(v => !j.Villains.Contains(v.Id)) is {} next)
            j.Villains.Add(next.Id);
        if (j.Band < TopBand && (mission.Rating >= j.Band || mission.IsFrontier) && ++j.FrontierWins >= BandWins)
        {
            j.Band++;
            j.FrontierWins = 0;
        }
        if (j.Wins % 3 == 0)
        {
            j.Pending++;
            RecruitOptions(j);
        }
        j.Milestones = Goals(j).Where(g => g.Achieved).Select(g => g.Title).Except(previous).ToList();
        Refresh(j);
        return new(true, true, j.Drops.Select(id => CardDrop(id, true)).ToList(), j.Milestones,
            Open(j).Except(open).Select(p => p.Pack.Name).ToList(), j.Pending);
    }

    private CompatibilityReply JourneyLibrary(Journey j)
    {
        var data = JourneyContent();
        var open = Open(j).ToHashSet();
        var cards = data.Sources.Select(entry =>
        {
            var (id, p) = entry;
            var card = CardDrop(id, j.Drops.Contains(id) || j.Crate.Contains(id));
            var unlocked = j.Cards.Contains(id);
            return new
            {
                card.Id, card.Name, card.Aspect, card.Cycle, cycleName = CycleLabel(p.Cycle), unlocked,
                source = unlocked && !open.Contains(p) ? "bonus" : "pack", pack = p.Pack.Code, packName = p.Pack.Name,
                buyable = !unlocked && open.Contains(p), card.IsNew, card.ImageUrl
            };
        }).ToList();
        return WebReply(new { unlockedCount = cards.Count(c => c.unlocked), totalCount = cards.Count, maxCycle = Clearance(j), cards });
    }

    private CompatibilityReply JourneyState(Journey j)
    {
        var data = JourneyContent();
        var starters = Starters(data);
        var remaining = data.Heroes.Where(h => !j.Heroes.Contains(h.Name)).ToList();
        var next = data.Villains.FirstOrDefault(v => !j.Villains.Contains(v.Id));
        var available = Available(j).ToLookup(c => c.VillainId);
        var open = Open(j).ToHashSet();
        var cycle = Clearance(j);
        var pools = data.Pools.Select(p => new
        {
            id = p.Pack.Code, p.Pack.Name, p.Cycle, cycleName = CycleLabel(p.Cycle), p.IsBox, open = open.Contains(p),
            owned = p.Cards.Count(j.Cards.Contains), total = p.Cards.Count,
            howToOpen = open.Contains(p) ? null : j.Classic || p.IsBox ? "Advance clearance to " + CycleLabel(p.Cycle) : "Recruit the pack hero."
        }).ToList();
        return WebReply(new
        {
            hasProfile = j.Heroes.Count > 0, starterHeroChoices = starters.Select(h => h.Name), starterHeroOptions = starters,
            secondHeroOptions = Seconds(data), recruitChoiceOptions = j.Choices.Select(name => data.Heroes.First(h => h.Name == name)),
            starterHero = j.Heroes.FirstOrDefault(), j.Wins, j.Losses, maxBand = j.Band, winsAtMaxBand = j.FrontierWins,
            winsForNextBand = BandWins, atMaxBand = j.Band == TopBand, unlockedHeroes = j.Heroes,
            unlockedHeroOptions = data.Heroes.Where(h => j.Heroes.Contains(h.Name)), nextHero = remaining.FirstOrDefault()?.Name,
            winsUntilNextHero = 3 - j.Wins % 3, unlockedVillains = data.Villains.Where(v => j.Villains.Contains(v.Id))
                .Select(v => new { v.Id, v.Name, playableScenarios = available[v.Id].Count(), v.MinRating }),
            totalVillains = data.Villains.Count, nextVillain = next?.Name, nextVillainId = next?.Id, nextVillainMinRating = next?.MinRating ?? 0,
            scenarioPoolSize = available.Sum(g => g.Count()), scenarioPoolTotal = data.Challenges.Length,
            maxCycle = cycle, maxCycleName = CycleLabel(cycle), nextCycleName = data.Pools.Any(p => p.Cycle > cycle) ? CycleLabel(cycle + 1) : null,
            libraryCardCount = pools.Sum(p => p.owned), libraryCardTotal = data.Sources.Count,
            bonusCards = data.Sources.Where(e => !open.Contains(e.Value) && j.Cards.Contains(e.Key)).Select(e => CardDrop(e.Key, j.Drops.Contains(e.Key))),
            lastDrops = j.Drops.Select(id => CardDrop(id, true)), pendingRecruitments = j.Pending, recruitChoices = j.Choices,
            requisitionPoints = j.Points, wildcardRecruitCost = Wildcard, ladderHeroes = remaining.Select(h => h.Name),
            ladderHeroOptions = remaining, shopCardCost = OfferPrice, shopOffers = j.Offers.Select(id => CardDrop(id, false)),
            shopCycleName = CycleLabel(cycle), milestones = Goals(j), lastMilestones = j.Milestones, isClassic = j.Classic,
            allowsCustomHeroes = false, pools, salvagePool = j.Focus, directBuyCost = DirectPrice, recruitPackCards = Bundle,
            crateCost = CratePrice, crateSize = Bundle, openPoolCardsLeft = Stock(j).Count(), crateCards = j.Crate.Select(id => CardDrop(id, true)),
            villainProgress = j.Wins % VillainWins, villainProgressNeeded = VillainWins,
            recruitChoiceReasons = j.Choices.Select(_ => "Mission victories")
        });
    }
}
