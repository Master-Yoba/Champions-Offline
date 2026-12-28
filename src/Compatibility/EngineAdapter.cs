using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

public sealed partial class EngineAdapter : ICompatibilityAdapter, IGameSessionAccess, IDisposable
{
    // PlayerIds: each seat as the client names it (local_N in local multiplayer).
    private sealed record Session(string Owner, IReadOnlyList<string> PlayerIds, SessionCoordinator Coordinator);
    private static List<string> ClientIds(GameState s)=>[.. s.Players.Select((_,i)=>EngineProjection.WireId(s,i))];
    private readonly ConcurrentDictionary<string, Session> sessions = new();
    private readonly SemaphoreSlim creation = new(1,1);
    private readonly GameEngine engine;
    private readonly string root;
    private readonly EngineProjection projection;
    private readonly IGameStatePublisher publisher;
    private readonly uint? fixedSeed;
    private readonly LocalSaveStore? store;
    private readonly LocalDeckStore? decks;
    private readonly MarvelCdbDecks marvelCdb;
    private readonly LocalCampaignStore? campaignStore;
    private readonly IReadOnlyList<CampaignDefinition> campaignDefinitions;
    private readonly string? profileDataRoot;
    private readonly BotSessionDriver botDriver;
    // decksDirectory null: no imported decks (tests); marvelCdb null: no network access at all; campaignsDirectory
    // null: no campaigns (G2).
    public EngineAdapter(string root, IGameStatePublisher publisher, uint? fixedSeed = null, LocalSaveStore? store = null, string? decksDirectory = null, MarvelCdbDecks? marvelCdb = null, string? campaignsDirectory = null,
        int botMoveDelayMs = BotSessionDriver.DefaultDelayMs, Bots.IBot? bot = null, string? botEvidenceDir = null)
    {
        this.root=root;engine = new(new Catalog(root)); projection = new(engine); this.publisher = publisher; this.fixedSeed = fixedSeed;this.store=store;
        decks=decksDirectory is null?null:new LocalDeckStore(decksDirectory,engine.Catalog);this.marvelCdb=marvelCdb??new MarvelCdbDecks(null);
        campaignStore=campaignsDirectory is null?null:new LocalCampaignStore(campaignsDirectory);campaignDefinitions=CampaignPlay.Load(root).Where(c=>CampaignPlay.Supported(c.Id)).ToList();
        profileDataRoot=decksDirectory is not null?Path.GetDirectoryName(Path.GetFullPath(decksDirectory)):campaignsDirectory is not null?Path.GetDirectoryName(Path.GetFullPath(campaignsDirectory)):null;
        botDriver=new BotSessionDriver(engine, bot, botMoveDelayMs, botEvidenceDir ?? Path.Combine(root, ".local", "evidence", "b1"));
        foreach(var saved in store?.Load(saved=>{var restored=engine.Restore(saved.Session.Current);if(restored.GameId!=saved.GameId)throw new InvalidDataException("Save game identity mismatch");_ = new SessionCoordinator(engine,restored,saved:saved.Session);})??[]){
            var state=engine.Restore(saved.Session.Current);
            if(state.GameId!=saved.GameId)throw new InvalidDataException("Save game identity mismatch");
            var coordinator=Coordinator(state,saved.Owner,saved.Session);sessions[state.GameId]=new(saved.Owner,ClientIds(state),coordinator);
            if(state.Setup.HasBots&&state.Phase!=Phase.GameOver&&!saved.Session.Forgotten&&state.Setup.IsBotSeat(state.CurrentPlayer))
                KickBots(state.GameId,coordinator);
        }
    }
    public void Dispose()=>botDriver.Dispose();
    private void KickBots(string gameId,SessionCoordinator coordinator)=>botDriver.Kick(gameId,coordinator,s=>publisher.PublishAsync(gameId,projection.Snapshot(s)));
    public async Task WaitForBotsAsync(string gameId,string? owner,CancellationToken cancellationToken=default)
    {
        var session=Find(gameId,owner);if(session is null)return;
        await botDriver.WaitIdleAsync(gameId,session.Coordinator,cancellationToken);
    }
    public string? BotErrorFor(string gameId)=>botDriver.ErrorFor(gameId);
    public async Task<object?> GetBotsAsync(string gameId,string? owner,CancellationToken cancellationToken=default)
    {
        var session=Find(gameId,owner);if(session is null)return null;
        var focuses=await session.Coordinator.ReadBotFocusesAsync(cancellationToken);
        return await session.Coordinator.ReadAsync<object>(s=>new
        {
            bots=(s.Setup.Bots??[]).OrderBy(b=>b.Seat).Select(b=>new{seat=b.Seat,playerId=EngineProjection.WireId(s,b.Seat-1),focus=focuses.GetValueOrDefault(b.Seat,b.Focus)}).ToArray(),
            botError=botDriver.ErrorFor(gameId),
        },cancellationToken);
    }
    public async Task<(int Status,object Payload)> SetBotFocusAsync(string gameId,string? owner,int seat,string? focus,CancellationToken cancellationToken=default)
    {
        var session=Find(gameId,owner);if(session is null)return (404,new{error="Local game not found for this browser"});
        if(string.IsNullOrWhiteSpace(focus)||!Bots.BotSettings.TryParseFocus(focus,out var parsed))
            return (400,new{error="Unknown focus. Use Balanced, Threat, Villain, Minions, or Protect."});
        try
        {
            var focuses=await session.Coordinator.SetBotFocusAsync(seat,parsed.ToString(),cancellationToken);
            var payload=await session.Coordinator.ReadAsync<object>(s=>new
            {
                bots=(s.Setup.Bots??[]).OrderBy(b=>b.Seat).Select(b=>new{seat=b.Seat,playerId=EngineProjection.WireId(s,b.Seat-1),focus=focuses.GetValueOrDefault(b.Seat,b.Focus)}).ToArray(),
                botError=botDriver.ErrorFor(gameId),
            },cancellationToken);
            return (200,payload);
        }
        catch(ArgumentException ex){return (400,new{error=ex.Message});}
        catch(InvalidOperationException ex){return (409,new{error=ex.Message});}
    }
    // Playtest positions (host --sandbox): read from content/sandbox on each request, so edits apply without a restart.
    // A group named after the position's hero is a hero group; others (villains, modular sets) are encounter groups.
    public object SandboxPositions()=>Engine.SandboxPositions.Load(root).Select(p=>new{p.Id,p.Name,p.Description,group=p.Group??HeroName(p.Setup.Identity),section=(p.Group??HeroName(p.Setup.Identity))==HeroName(p.Setup.Identity)?"Heroes":"Villains and encounter sets",hero=HeroName(p.Setup.Identity),villain=catalog.Definitions[catalog.Scenarios[p.Setup.Scenario].VillainList[0].Stages.Values.First()[0]].Name}).ToArray();
    public async Task<string?> CreateSandboxAsync(string owner,string positionId,CancellationToken cancellationToken)
    {
        var position=Engine.SandboxPositions.Load(root).FirstOrDefault(p=>p.Id==positionId);
        if(position is null||string.IsNullOrEmpty(owner))return null;
        await creation.WaitAsync(cancellationToken);
        try
        {
            var id=Guid.NewGuid().ToString();var state=engine.CreateSandbox(id,position);var coordinator=Coordinator(state,owner);
            await coordinator.InitializeAsync();sessions[id]=new(owner,ClientIds(state),coordinator);return id;
        }
        finally{creation.Release();}
    }
    // Saves record the session's current owner, which changes when a browser signs into a profile (G1).
    private SessionCoordinator Coordinator(GameState state,string owner,SessionCheckpoint? saved=null)=>new(engine,state,store is null?null:checkpoint=>store.WriteAsync(new(state.GameId,sessions.TryGetValue(state.GameId,out var current)?current.Owner:owner,checkpoint)),saved);
    // G1: a browser that signs into a profile brings its games, decks and campaign runs; `legacy` also moves the
    // decks imported before profiles existed (first profile on this host).
    public async Task<(int Games,int Decks)> AdoptAsync(string from,string to,bool legacy,CancellationToken cancellationToken)
    {
        var games=0;
        foreach(var (id,session) in sessions.ToArray())
            if(session.Owner==from){sessions[id]=session with{Owner=to};await session.Coordinator.SaveAsync();games++;}
        if(campaignStore is not null&&from.Length>0){using var held=await campaignStore.LockAsync(cancellationToken);campaignStore.Adopt(from,to);}
        return (games,decks is null?0:await decks.AdoptAsync(from,to,legacy,cancellationToken));
    }
    private static CompatibilityReply Reply(int status, object data) => new(status, JsonSerializer.SerializeToElement(data));
    private static CompatibilityReply Reject(int status, string title) => Reply(status,new{type="urn:marvel-local:engine",status,title});
    private Session? Find(string id, string? owner) => owner is not null && sessions.TryGetValue(id,out var s) && s.Owner == owner && !s.Coordinator.Forgotten ? s : null;
    public bool IsPlayer(string gameId,string playerId,string? owner) => Find(gameId,owner)?.PlayerIds.Contains(playerId)==true;
    public Task SendStateAsync(string gameId,string? owner,Func<JsonElement,Task> send)
    {
        var session = Find(gameId,owner) ?? throw new InvalidOperationException("Local game not found");
        return session.Coordinator.SendAsync(s=>send(projection.Snapshot(s)));
    }
    public async Task<object?> Progress(string id,string? owner)
    {
        var session=Find(id,owner);if(session is null)return null;
        var botError=botDriver.ErrorFor(id);
        return await session.Coordinator.ReadAsync<object>(s=>new{stage=s.Revision,saved=store is not null,savedAt=session.Coordinator.SavedAt,complete=s.Phase==Phase.GameOver,botActing=s.Phase!=Phase.GameOver&&s.Setup.IsBotSeat(s.CurrentPlayer),botError,canEndTurn=s.Phase==Phase.Player&&!s.Setup.IsBotSeat(s.CurrentPlayer)&&s.Payment is null&&s.Decision is null&&s.Window is null&&s.Acknowledgment is null,instruction=botError ?? s.BoundaryReason ?? s.Acknowledgment?.Message ?? (s.Phase!=Phase.GameOver&&s.Setup.IsBotSeat(s.CurrentPlayer)?"Waiting for computer player...":s.Phase==Phase.Mulligan?"Keep or replace opening cards.":s.Decision?.Prompt ?? (s.Payment is { } p ? "Pay for "+engine.Definition(s,p.CardId).Name+" or cancel." : s.Phase==Phase.Discard?"Discard any unwanted cards, then draw up and ready.":s.Phase==Phase.Villain?"Resolve the villain and encounter prompts.":"Play your turn, then end turn to resolve the villain phase."))});
    }
    public async Task<string?> Checkpoint(string id,string? owner)
    {
        var session=Find(id,owner);return session is null?null:await session.Coordinator.ReadAsync(engine.Checkpoint);
    }
    public async ValueTask<CompatibilityReply> HandleAsync(CompatibilityRequest request,CancellationToken cancellationToken)
    {
        try{return await HandleCoreAsync(request,cancellationToken);}
        catch(Exception error)when(error is IOException or UnauthorizedAccessException){Console.Error.WriteLine("Local save failed: "+error.Message);return Reject(503,"Could not save the game. The action was not accepted; free disk space or restore write access and try again.");}
    }
    private Catalog catalog=>engine.Catalog;
    // Two supported identities with one hero name (Sinister Motives' second hero of a name): the later one by card code
    // is named with its alter-ego in parentheses, everywhere the client sees or sends a hero name.
    private Dictionary<string,string>? heroNames;
    private string HeroName(string identity)
    {
        heroNames??=QualifiedHeroNames();
        return heroNames.TryGetValue(identity,out var name)?name:catalog.Definitions[catalog.Identities[identity].HeroFace].Name;
    }
    private Dictionary<string,string> QualifiedHeroNames()
    {
        var supported=SupportedIdentities.Select(i=>catalog.Identities[i]).ToList();
        return supported.ToDictionary(i=>i.Id,i=>
        {
            var face=catalog.Definitions[i.HeroFace];
            var first=supported.Where(o=>catalog.Definitions[o.HeroFace].Name==face.Name).MinBy(o=>o.HeroFace,StringComparer.Ordinal)!;
            return first.Id==i.Id?face.Name:$"{face.Name} ({catalog.Definitions[i.AlterEgoFace].Name})";
        });
    }
    private string HeroName(GameSetup setup)=>HeroName(setup.Identity);
    // The identities with an offered setup, in catalog order (each deck plays every supported scenario).
    private IEnumerable<string> SupportedIdentities=>catalog.SupportedIdentityList.Where(i=>i.Decks.Count>0&&catalog.ScenarioModules.Values.Any(m=>m.Count>0)).Select(i=>i.Identity);
    // The scenarios with an offered setup, and their difficulties, in catalog order.
    private IEnumerable<SupportedScenario> OfferedScenarios=>catalog.SupportedScenarioList.Where(sc=>catalog.ScenarioModules[sc.Scenario].Count>0&&catalog.SupportedIdentityList.Any(i=>i.Decks.Count>0));
    // The first offered setup of a hero (by name) whose deck passes, on a scenario and difficulty title.
    private GameSetup? FirstSetup(string? hero,Func<DeckDefinition,bool> deck,string? scenario,string? difficulty=null)=>scenario is null?null
        :catalog.FirstSetup((i,d)=>HeroName(i)==hero&&deck(catalog.Decks[d]),scenario,difficulty is null?null:x=>Title(x)==difficulty);
    // The client's module list: difficulty sets, then modular sets in its hyphenated form.
    // The client's difficulty controls always send "Standard" (and "Expert"), even for a scenario that
    // uses neither set (The Wrecking Crew); they select the difficulty, then the modular sets follow.
    private IEnumerable<string> ModuleIds(GameSetup setup)=>DifficultyIds(setup).Concat(FixedModules(setup.Scenario).Concat(setup.Modules).Select(ClientModule));
    // The client's difficulty ids, "Standard" and "Expert", or an alternative set's name instead ("Standard II", C11.3).
    private IEnumerable<string> DifficultyIds(GameSetup setup)=>(setup.Difficulty=="expert"?new[]{"standard","expert"}:["standard"])
        .Select(set=>catalog.AlternativeSets.FirstOrDefault(a=>a.Replaces==set&&setup.AlternativeSets?.Contains(a.Set)==true) is {} alternative?AlternativeName(alternative):Title(set));
    private string AlternativeName(AlternativeSet alternative)=>catalog.SetNames.GetValueOrDefault(alternative.Set,alternative.Set);
    // A request's modular sets (without the client's fixed ones) and alternative sets; null when it names a set the
    // catalog does not know.
    private (List<string> Modules,List<string> Alternatives)? Choices(PresetRequest setup)
    {
        var fixedIds=FixedModules(setup.VillainId??"").Select(ClientModule).ToHashSet();var modules=new List<string>();var alternatives=new List<string>();
        foreach(var id in (setup.ModuleIds??[]).Select(NormalizeModuleId))
        {
            if(id is "Standard" or "Expert"||fixedIds.Contains(id))continue;
            if(catalog.AlternativeSets.FirstOrDefault(a=>AlternativeName(a)==id) is {} alternative){alternatives.Add(alternative.Set);continue;}
            if(catalog.ModularSets.Concat(catalog.OptionalEncounters.Keys).FirstOrDefault(m=>ClientModule(m)==id) is not {} set)return null;
            modules.Add(set);
        }
        // Scenarios with 0 modular sets (e.g. Wrecking Crew): ignore a randomizer-attached modular set.
        if(catalog.ScenarioModules.TryGetValue(setup.VillainId??"",out var sc)&&sc.Count>0&&sc[0].Count==0)modules.RemoveAll(m=>!catalog.OptionalEncounters.ContainsKey(m));
        return (modules,alternatives);
    }
    // The offered setup for a request's choices, starting from a listed setup of its deck, scenario and difficulty.
    private GameSetup? Offered(GameSetup? listed,PresetRequest setup)=>listed is null||Choices(setup) is not {} choices?null:catalog.WithChoices(listed with { MainSchemeStage1=setup.MainSchemeStage1, MainSchemeStage2=setup.MainSchemeStage2 },choices.Modules,choices.Alternatives,setup.ExtraSeats?.Count);
    // The pinned VT data spells this ID differently from the frozen module picker.
    // Keep the picker ID on output and accept either spelling on input.
    private static string NormalizeModuleId(string id) => id == "guerrilla-tactics" ? "guerilla-tactics" : id;
    private string ClientModule(string set)=>catalog.ClientModuleIds.GetValueOrDefault(set,set.Replace('_','-'));
    private IEnumerable<string> FixedModules(string scenario)=>catalog.Scenarios.TryGetValue(scenario,out var definition)?definition.ClientFixedModules??[]:[];
    private string VillainLabel(string scenario)=>catalog.Scenarios[scenario].ClientName??catalog.Scenarios[scenario].Name??catalog.Definitions[catalog.Scenarios[scenario].VillainList[0].Stages.Values.First()[0]].Name;
    // What the setup screen may offer (read by client-patches/board-demo.js).
    private string ModuleLabel(string m) => catalog.ClientModuleNames.GetValueOrDefault(m) ?? catalog.SetNames.GetValueOrDefault(m,m);
    public object Supported()=>new{
        optionalModules=catalog.OptionalEncounters.Keys.Select(ModuleLabel).ToArray(),
        modulePools=OfferedScenarios.Where(sc=>sc.AllowedModules!=null||catalog.Scenarios[sc.Scenario].ExcludedModules!=null).ToDictionary(sc=>VillainLabel(sc.Scenario),sc=>catalog.ModulePool(sc).Select(ModuleLabel).ToArray()),
        extraModulePerSeat=OfferedScenarios.Where(sc=>sc.ExtraModulePerSeat).Select(sc=>VillainLabel(sc.Scenario)).ToArray(),
        heroes=SupportedIdentities.Select(HeroName).Distinct().ToArray(),
        difficulties=OfferedScenarios.SelectMany(x=>x.Difficulties).Select(Title).Distinct().ToArray(),
        villains=OfferedScenarios.SelectMany(x=>x.Difficulties.Select(d=>catalog.Scenarios[x.Scenario].ClientName??catalog.Scenarios[x.Scenario].Name??catalog.Definitions[catalog.Scenarios[x.Scenario].VillainList[0].Stages[d][0]].Name)).Distinct().ToArray(),
        // How many modular sets each villain's scenario takes (the module picker patch keeps to it).
        moduleCounts=catalog.ScenarioModules.ToDictionary(x=>VillainLabel(x.Key),x=>catalog.SupportedScenarios[x.Key].MaxModuleCount??x.Value[0].Count),
        mainSchemeOptions=OfferedScenarios.Select(sc=>catalog.Scenarios[sc.Scenario]).Where(sc=>sc.MainSchemeStage1Options!=null)
            .ToDictionary(sc=>VillainLabel(sc.Id),sc=>new{stage1=sc.MainSchemeStage1Options!.Keys,stage2=sc.MainSchemeStage2Options!.Keys}),
        modules=OfferedModules.Select(m=>catalog.ClientModuleIds.GetValueOrDefault(m,m)).Distinct().ToArray(),
        // The alternative difficulty sets any scenario requiring Standard or Expert may use (the "II" buttons, C11.3).
        editions=catalog.AlternativeSets.Select(AlternativeName).ToArray(),
        // Names as the client's module picker shows them; every supported setup uses exactly one.
        moduleNames=OfferedModules.Concat(catalog.OptionalEncounters.Keys).Distinct().Select(ModuleLabel).ToArray()};
    // Every modular set some offered setup uses, in the order the setups list them.
    private IEnumerable<string> OfferedModules=>OfferedScenarios.SelectMany(x=>
        x.ModulesByRule || x.ExtraModulePerSeat ? catalog.ModulePool(x) : catalog.ScenarioModules[x.Scenario].SelectMany(m=>m)).Distinct();
    // Why a requested setup is not offered, in the player's terms (the full list is tens of thousands long).
    private string Unsupported(PresetRequest? setup)
    {
        if(setup is null)return "Choose a hero deck and a villain.";
        if(setup.ExtraSeats is {Count:>3})return "A local game has at most four heroes.";
        if(setup.ExtraSeats is {Count:>0} seats&&seats.Select(x=>x.HeroId).Append(setup.HeroId).Distinct().Count()!=seats.Count+1)return "Each hero can be played only once in a game.";
        if(setup.ExtraSeats is {Count:>0} others&&others.FirstOrDefault(x=>SeatSetup(x,setup)==null) is {} unknown)return $"{unknown.HeroId}'s deck is not supported locally.";
        if(setup.ExtraSeats is {Count:>0} named&&named[0].FirstPlayerSeat is {} first&&(first<0||first>named.Count+1))return "Choose one of the heroes, or Random, as the first player.";
        if(catalog.Scenarios.TryGetValue(setup.VillainId??"",out var scenario)&&!scenario.AcceptsStages(setup.MainSchemeStage1,setup.MainSchemeStage2))return "Invalid main scheme stages for this scenario.";
        if(!catalog.ScenarioModules.TryGetValue(setup.VillainId??"",out var choices))return "That villain is not supported locally yet.";
        var fixedIds=FixedModules(setup.VillainId!).Select(ClientModule).ToHashSet();
        var count=choices[0].Count+(catalog.SupportedScenarios[setup.VillainId!].ExtraModulePerSeat ? setup.ExtraSeats?.Count??0 : 0);
        var picked=(setup.ModuleIds??[]).Select(NormalizeModuleId).Count(m=>m is not ("Standard" or "Expert")&&!fixedIds.Contains(m)&&!catalog.OptionalEncounters.Keys.Select(ClientModule).Contains(m)&&catalog.AlternativeSets.All(a=>AlternativeName(a)!=m));
        if(catalog.SupportedScenarios[setup.VillainId!] is {MaxModuleCount:{} max, ModuleCount:{} min})
            return $"{VillainLabel(setup.VillainId!)} requires {min} to {max} distinct modular sets from its allowed pool.";
        if(picked!=count)return $"{VillainLabel(setup.VillainId!)} uses exactly {count} modular set{(count==1?"":"s")}; {picked} {(picked==1?"is":"are")} chosen.";
        return "That combination of deck, villain, difficulty and modular sets is not supported locally.";
    }
    // A seat's hero and deck: a starter deck answering its deck ID, or an imported deck, as for the first seat.
    private SeatSetup? SeatSetup(SeatRequest seat,PresetRequest setup,string? owner=null)
    {
        var request=setup with {HeroId=seat.HeroId,Aspect=seat.Aspect??"",DeckId=seat.DeckId??0,ExtraSeats=null};
        var found=FirstSetup(request.HeroId,d=>d.Answers(request.DeckId)&&(request.Aspect.Length==0||d.Aspect==request.Aspect),request.VillainId)
            ?? ImportedSetup(request with {ExtraSeats=setup.ExtraSeats},owner);
        return found is null?null:new(found.Identity,found.Deck,found.DeckList);
    }
    private static string Title(string value)=>value.Length==0?"":char.ToUpperInvariant(value[0])+value[1..];
    // --- Imported decks (C4) -------------------------------------------------------------------
    private static string DeckAspect(string aspect)=>aspect.Length==0?"basic":aspect;
    private object DeckResponse(bool valid,string? name,string? identity,string? aspect,IEnumerable<string> errors,IEnumerable<string> warnings,string? aspect2=null)
    {
        var list=errors.ToList();
        return new{isValid=valid&&list.Count==0,error=list.Count==0?null:string.Join("; ",list),deckName=name,heroName=identity is null?null:HeroName(identity),aspect=aspect is null?null:DeckAspect(aspect),aspect2=string.IsNullOrEmpty(aspect2)?null:aspect2,errors=list,warnings=warnings.ToList()};
    }
    private IEnumerable<DeckDefinition> Precons=>SupportedIdentities.SelectMany(i=>catalog.SupportedIdentityList.First(x=>x.Identity==i).Decks).Select(d=>catalog.Decks[d]).DistinctBy(d=>d.Id);
    // An identity's first deck: its printed starter.
    private string FirstDeck(string identity)=>catalog.SupportedIdentityList.First(x=>x.Identity==identity).Decks[0];
    // Starter decks first (no network), then this host's imported decks, then MarvelCDB, whose
    // result is cached so the deck validates and plays offline afterwards.
    private async Task<object> ValidateDeckAsync(long? requested,string? owner,CancellationToken cancellationToken)
    {
        if(requested is not {} id||id<=0)return DeckResponse(false,null,null,null,["Enter a MarvelCDB deck ID or URL, or import a deck file."],[]);
        if(Precons.FirstOrDefault(d=>d.Answers(id)) is {} precon)return DeckResponse(true,precon.PreconName,precon.Identity,precon.Aspect,[],[],precon.Aspect2);
        var cached=decks?.Find(id);
        // A local deck (file import or the deck builder, G4) is checked here: a builder draft may be illegal.
        if(id>LocalDeckStore.LocalOffset)return (cached=decks?.Find(id,owner)) is null?DeckResponse(false,null,null,null,["That deck is not among your imported decks."],[]):decks!.Check(cached) is var check?DeckResponse(check.IsValid,cached.Name,cached.Identity,cached.Aspect,check.Errors,check.Warnings,check.Aspect2):null!;
        if(MarvelCdbDecks.IsMc4db(id))return DeckResponse(false,null,null,null,["MC4DB decks cannot be fetched by this host. Download the deck file and import it instead."],[]);
        var fetched=await marvelCdb.FetchAsync(id,cancellationToken);
        if(fetched.Json is null)
            return cached is not null&&fetched.Unreachable&&await decks!.AddOwnerAsync(id,owner,cancellationToken) is not null?DeckResponse(true,cached.Name,cached.Identity,cached.Aspect,[],[$"MarvelCDB is unavailable; using the copy saved on {cached.ImportedAt:yyyy-MM-dd}."],decks.Check(cached).Aspect2)
                :DeckResponse(false,null,null,null,[fetched.Error!],[]);
        var parsed=DeckImport.FromMarvelCdbJson(catalog,fetched.Json);
        if(!parsed.IsValid||decks is null)return DeckResponse(false,parsed.Deck?.Name,parsed.Deck?.Identity,parsed.Deck?.Aspect,decks is null?parsed.AllErrors.Append("This host does not store imported decks."):parsed.AllErrors,parsed.Deck?.Check.Warnings??[]);
        var saved=await decks.SaveAsync(parsed.Deck!,"marvelcdb:"+id,id,owner,cancellationToken);
        return DeckResponse(true,saved.Name,saved.Identity,saved.Aspect,[],parsed.Deck!.Check.Warnings,parsed.Deck.Check.Aspect2);
    }
    // A deck file from MarvelCDB (.txt, .o8d) or its API JSON; only legal decks are kept.
    public async Task<object> ImportDeckAsync(string content,string fileName,string? owner,CancellationToken cancellationToken)
    {
        var parsed=DeckImport.Parse(catalog,content,Path.GetFileNameWithoutExtension(fileName));
        if(!parsed.IsValid||decks is null)return new{deckId=(long?)null,validation=DeckResponse(false,parsed.Deck?.Name,parsed.Deck?.Identity,parsed.Deck?.Aspect,decks is null?parsed.AllErrors.Append("This host does not store imported decks."):parsed.AllErrors,parsed.Deck?.Check.Warnings??[])};
        var saved=await decks.SaveAsync(parsed.Deck!,"file:"+Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant(),null,owner,cancellationToken);
        return new{deckId=(long?)saved.Ref,validation=DeckResponse(true,saved.Name,saved.Identity,saved.Aspect,[],parsed.Deck!.Check.Warnings,parsed.Deck.Check.Aspect2)};
    }
    public Task<bool> DeleteDeckAsync(long reference,string? owner,CancellationToken cancellationToken)=>decks?.DeleteAsync(reference,owner,cancellationToken)??Task.FromResult(false);
    // play-preset for an imported deck: its hero, with any offered scenario/difficulty/module choice.
    private GameSetup? ImportedSetup(PresetRequest setup,string? owner)
    {
        var id=setup.DeckId;
        if(decks?.Find(id,owner) is not {} deck||!decks.Check(deck).IsValid||HeroName(deck.Identity)!=setup.HeroId||!string.Equals(DeckAspect(deck.Aspect),string.IsNullOrEmpty(setup.Aspect)?"basic":setup.Aspect,StringComparison.OrdinalIgnoreCase))return null;
        var offered=setup.VillainId is null?null:Offered(catalog.FirstSetup((i,_)=>i==deck.Identity,setup.VillainId,x=>Title(x)==setup.Difficulty),setup);
        return offered is null?null:offered with{Deck=id.ToString(System.Globalization.CultureInfo.InvariantCulture),DeckList=new(deck.Name,deck.Aspect,new(deck.Cards),deck.Source)};
    }
    private async ValueTask<CompatibilityReply> HandleCoreAsync(CompatibilityRequest request,CancellationToken cancellationToken)
    {
        var(method,path,body,owner)=request;
        if(method=="GET")
        {
            if(path=="/api/game/resumable"){
                var list=new List<object>();
                foreach(var entry in sessions.Values.Where(x=>x.Owner==owner&&!x.Coordinator.Forgotten)){
                    var item=await entry.Coordinator.ReadAsync(s=>s.Phase==Phase.GameOver?null:new{gameId=s.GameId,heroName=HeroName(s.Setup),villainName=engine.OpponentName(s),difficulty=Title(s.Setup.Difficulty),turn=s.Turn,playerCount=s.Players.Count,isLocalMultiplayer=s.Players.Count>1,savedAt=entry.Coordinator.SavedAt},cancellationToken);
                    if(item is not null)list.Add(item);
                }
                return Reply(200,list);
            }
            switch(path)
            {
                case "/api/auth/me":return Reply(200,new{success=false,message="Not authenticated",user=(object?)null});
                // The picker shows only HeroName: a printed starter keeps the plain name, other aspects add theirs.
                case "/api/precons/catalog":return Reply(200,Precons.Select(d=>new{id=d.PreconId,heroName=FirstDeck(d.Identity)==d.Id?HeroName(d.Identity):HeroName(d.Identity)+" · "+Title(d.Aspect),imageUrl="/images/cards/"+catalog.Identities[d.Identity].HeroFace+".jpg",deckId=d.MarvelCdbDeckId,enabled=true,unreleased=false}));
                case "/api/cards/heroes":return Reply(200,SupportedIdentities.Select(x=>{
                    var identity=catalog.Identities[x];var deck=catalog.Decks[FirstDeck(x)];var hero=catalog.Definitions[identity.HeroFace];var alterEgo=catalog.Definitions[identity.AlterEgoFace];
                    return new{id=identity.Id,name=HeroName(identity.Id),alterEgo=alterEgo.Name,aspect=Title(deck.Aspect),health=hero.Health,handSize=hero.HandSize,attack=hero.Attack,thwart=hero.Thwart,defense=hero.Defense,recovery=alterEgo.Recovery,
                        pack=catalog.Packs[hero.PackCode].Name,signatureCardCount=deck.Cards.Where(c=>catalog.Definitions[c.Key].SetCode==hero.SetCode).Sum(c=>c.Value)};}));
                case "/api/announcement":case "/api/game/open":case "/api/feedback/my/resolved":return Reply(200,Array.Empty<object>());
                case "/api/live-games":return Reply(200,new{gamesInProgress=0,windowMinutes=10});
                case "/api/randomizer/config":return Reply(200,RandomizerConfig());
                // I8 client: there are no release notes and no league season. G2 serves campaigns.
                case "/api/labs":return Reply(200,new{campaigns=campaignStore is not null&&campaignDefinitions.Count>0});
                case "/api/changelog":return Reply(200,Array.Empty<object>());
                case "/api/league/active":return new(200,JsonSerializer.SerializeToElement<object?>(null));
                // I9 client: no public games to watch, no nameplates, no private (unreleased) scenarios.
                case "/api/cards/custom-heroes": return Reply(200, Array.Empty<string>());
                case "/api/user-preferences/settings": return Reply(200, new {}); // Preferences stay in browser storage.
                case "/api/library/encounter": return new(200, JsonSerializer.SerializeToElement<object?>(null)); // No local encounter preview.
                case "/api/live-games/public":return Reply(200,Array.Empty<object>());
                case "/api/cards/private-scenarios":return Reply(200,new{hidden=Array.Empty<string>(),visible=Array.Empty<string>()});
                // G1: requests a signed-in client makes for online-only features (the alt-art
                // wall, challenge ladders and daily/weekly challenges).
                case "/api/progression":case "/api/altart/wall":return new(200,JsonSerializer.SerializeToElement<object?>(null));
                case "/api/reminders/preferences":return Reply(200,new{});
            }
        }
        if(HandleLibrary(request) is {} libraryReply)return libraryReply;
        if(await HandleRecordsAsync(request,cancellationToken) is {} recordsReply)return recordsReply;
        if(HandleAchievements(request) is {} achievementsReply)return achievementsReply;
        if(await HandleNameplatesAsync(request,cancellationToken) is {} nameplatesReply)return nameplatesReply;
        if(await HandleFeedbackAsync(request,cancellationToken) is {} feedbackReply)return feedbackReply;
        if(await HandleChallengesAsync(request,cancellationToken) is {} challengeReply)return challengeReply;
        if(await HandleTutorialAsync(request,cancellationToken) is {} tutorialReply)return tutorialReply;
        if(await HandleCampaignAsync(method,path,body,owner,request.OwnerName,cancellationToken) is {} campaignReply)return campaignReply;
        if(path.StartsWith("/api/endeavor/",StringComparison.Ordinal)||path is "/api/deck-builder/catalog/endeavor" or "/api/deck-builder/validate/endeavor")
            return await HandleEndeavorAsync(request,cancellationToken);
        if(await HandleDeckBuilderAsync(method,path,body,owner,cancellationToken) is {} deckReply)return deckReply;
        if(await HandleHistoryAsync(request,cancellationToken) is {} historyReply)return historyReply;
        if(method=="POST"&&path=="/api/support/event")return Reply(200,new{accepted=false});
        if(method=="POST"&&path=="/api/challenge/validate-deck")
        {
            var requested=body is { } input && input.TryGetProperty("deckId",out var deck)&&deck.ValueKind==JsonValueKind.Number&&deck.TryGetInt64(out var number)?number:(long?)null;
            var validation=Reply(200,await ValidateDeckAsync(requested,owner,cancellationToken));
            if(body?.TryGetProperty("endeavor",out var flag)==true && flag.ValueKind==JsonValueKind.True && validation.Payload.GetProperty("isValid").GetBoolean())
                return await HandleEndeavorAsync(request,cancellationToken,validation:validation);
            return validation;
        }
        if(method=="POST"&&path=="/api/challenge/play-preset")
        {
            PresetRequest? setup;
            try{setup=body?.Deserialize<PresetRequest>(WireJson.Requests);}catch(JsonException){return Reject(400,"Invalid setup payload");}
            if (setup?.Competitive != null) return Reject(400,"Competitive play is unavailable locally.");
            if (setup?.DeckSlots is { Count: > 0 } || setup?.OneShotId != null || setup?.OneShotScenarioId != null)
                return Reject(400, "Inline decks and one-shot challenges are unavailable locally. Choose a saved deck or precon.");
            if(setup?.EndeavorVtChallengeId is not null)return await HandleEndeavorAsync(request,cancellationToken,setup);
            if(setup is not null)setup=setup with {ModuleIds=WithoutTeamUpSwap(setup.ModuleIds)};
            var chosen=ChooseSetup(setup,owner);
            if(chosen is null||string.IsNullOrEmpty(owner))return Reject(400,Unsupported(setup));
            var (id,refused)=await CreateGameAsync(owner,chosen,cancellationToken);
            return id is null?refused!:Reply(200,new PresetResponse(id));
        }
        // Multi-handed (M1.2 + B1.5 bot seats): the same choice as play-preset, under the game ID the client picked; it opens /game/{id}.
        if(method=="POST"&&path=="/api/game/local")
        {
            CreateLocalGameRequest? local;
            try{local=body?.Deserialize<CreateLocalGameRequest>(WireJson.Requests);}catch(JsonException){return Reject(400,"Invalid setup payload");}
            if (local?.Competitive != null) return Reject(400,"Competitive play is unavailable locally.");
            if(local is null||!Guid.TryParse(local.GameId,out _)||local.Players is not {Count:>=2})return Reject(400,"Choose two to four heroes.");
            if(local.Players[0].IsBot)return Reject(400,"Seat 1 must be human.");
            var botSeats=new List<BotSeatSetup>();
            for(var bi=1;bi<local.Players.Count;bi++)
            {
                if(!local.Players[bi].IsBot)continue;
                if(!Bots.BotSettings.TryParseFocus(local.Players[bi].BotFocus,out var parsedFocus))
                    return Reject(400,$"Unknown bot focus '{local.Players[bi].BotFocus}'. Use Balanced, Threat, Villain, Minions, or Protect.");
                botSeats.Add(new(bi+1,parsedFocus.ToString()));
            }
            var seats=local.Players.Select(x=>new SeatRequest(x.HeroId,x.Aspect,x.MarvelCdbDeckId,local.FirstPlayerSeat)).ToList();
            var setup=new PresetRequest("",seats[0].HeroId,local.VillainId,WithoutTeamUpSwap(local.Modules),local.Difficulty,seats[0].DeckId??0,seats[0].Aspect??"",local.MainSchemeStage1,local.MainSchemeStage2,seats[1..]);
            var chosen=ChooseSetup(setup,owner);
            if(chosen is null||string.IsNullOrEmpty(owner))return Reject(400,Unsupported(setup));
            if(botSeats.Count>0)chosen=chosen with { Bots=botSeats };
            if(sessions.ContainsKey(local.GameId))return Reject(409,"That game already exists.");
            var (id,refused)=await CreateGameAsync(owner,chosen,cancellationToken,local.GameId);
            return id is null?refused!:new(200,await sessions[id].Coordinator.ReadAsync(projection.Snapshot,cancellationToken));
        }
        if(method=="GET"&&path.StartsWith("/api/post-game/",StringComparison.Ordinal))
        {
            var id=path[15..];var ended=Find(id,owner);if(ended is null)return Reject(404,"Local game not found for this browser");
            // A campaign chapter offers "Back to the campaign" (G2).
            var run=campaignStore?.ForGame(id,owner);var campaignTitle=run is null?null:Campaign(run.Run.CampaignId)?.Title;
            var record=await PostGameRecordAsync(owner!,id,cancellationToken);
            return await ended.Coordinator.ReadAsync(s=>s.Phase!=Phase.GameOver?Reject(409,"Game is still in progress"):Reply(200,new {gameSessionId=s.GameId,won=s.Result=="Victory",turns=s.Turn,heroName=HeroName(s.Setup),heroNames=new[]{HeroName(s.Setup)}.Concat((s.Setup.Seats??[]).Select(x=>HeroName(x.Identity))).ToArray(),villainName=engine.OpponentName(s),difficulty=Title(s.Setup.Difficulty),
                winsThisWeek=record?.WinsThisWeek??0,totalWins=record?.TotalWins??0,isNewPersonalBest=record?.IsNewPersonalBest??false,priorBestTurns=record?.PriorBestTurns,isFirstWinVsVillain=record?.IsFirstWinVsVillain??false,heroWinCount=record?.HeroWinCount??0,currentWinStreak=record?.CurrentWinStreak??0,leagueRun=(object?)null,campaignRunId=run?.Run.Id,campaignTitle,
                // I9: the sets the game used, under the result (only the first Standard and Expert sets exist locally).
                difficultySets=s.Setup.Difficulty=="expert"?new[]{"Standard I","Expert I"}:["Standard I"],modularSets=FixedModules(s.Setup.Scenario).Concat(s.Setup.Modules).Select(m=>catalog.SetNames.GetValueOrDefault(m,m)).ToArray()}),cancellationToken);
        }
        if(method=="DELETE"&&path.StartsWith("/api/game/resumable/",StringComparison.Ordinal)){
            var forgotten=Find(path[20..],owner);if(forgotten is null)return Reject(404,"Local game not found for this browser");
            await forgotten.Coordinator.ForgetAsync(cancellationToken);return Reply(200,new{forgotten=true});
        }
        var parts=path.Split('/',StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length is <3 or >5||parts[0]!="api"||parts[1]!="game")return Reject(404,"Operation not available in the local game");
        var gameId=parts[2];var session=Find(gameId,owner);
        if(session is null)return Reject(404,"Local game not found for this browser");
        if(method=="GET"&&parts.Length==3)return new(200,await session.Coordinator.ReadAsync(projection.Session,cancellationToken));
        if(method=="GET"&&parts.Length==4&&parts[3]=="state")return new(200,await session.Coordinator.ReadAsync(projection.Snapshot,cancellationToken));
        // The seat acting now: the client's id for it (local_N in local multiplayer) and the engine's.
        var (wire,acting,isBotActing,undoActor)=await session.Coordinator.ReadAsync(s=>(
            EngineProjection.WireId(s,s.CurrentPlayer),
            s.Player.Id,
            s.Phase!=Phase.GameOver&&s.Setup.IsBotSeat(s.CurrentPlayer),
            s.Setup.HasBots&&s.Setup.IsBotSeat(s.CurrentPlayer)?s.Players[0].Id:s.Player.Id),cancellationToken);
        if(method=="POST"&&parts.Length==4&&parts[3]=="undo"){
            if(body is not null)return Reject(400,"Undo has no request body");
            int steps=1;
            if(request.Query.TryGetValue("steps",out var count) &&
                (!int.TryParse(count,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out steps)
                 || steps<1 || steps>SessionCoordinator.UndoLimit))
                return Reject(400,$"Choose between 1 and {SessionCoordinator.UndoLimit} actions to undo.");
            botDriver.ClearError(gameId);
            var undone=await session.Coordinator.UndoAsync(undoActor,request.ExpectedRevision,s=>publisher.PublishAsync(gameId,projection.Snapshot(s)),cancellationToken,steps);
            if(undone.Accepted&&undone.State.Setup.HasBots&&undone.State.Phase!=Phase.GameOver&&undone.State.Setup.IsBotSeat(undone.State.CurrentPlayer))
                KickBots(gameId,session.Coordinator);
            return undone.Accepted?new(200,projection.Snapshot(undone.State,steps)):Reject(409,undone.Error!);
        }
        var continuation=parts.Length==5&&parts[3]=="villain-phase"&&parts[4]=="continue";
        // The client's Settings menu concedes with no request body (G2: a conceded campaign chapter replays).
        var concede=parts.Length==4&&parts[3]=="concede";
        if(method!="POST"||(!continuation&&!concede&&(parts.Length!=4||body is null)))return Reject(405,"Unsupported operation");
        // B1.5: refuse human gameplay commands while a computer seat is acting (undo and concede stay with the human).
        if(isBotActing&&!concede)return Reject(409,"Waiting for computer player to finish its move.");
        Command command;
        try{
            if((continuation||concede)&&body is not null)throw new RuleViolation((concede?"Concede":"Continuation")+" has no request body");
            command=concede?new(CommandKind.Concede,acting):continuation?new(CommandKind.Acknowledge,acting):Translate(parts[3],body!.Value,wire) with {PlayerId=acting};
            if(command.Kind==CommandKind.UseAbility)
                command=await session.Coordinator.ReadAsync(s=>command with {SourceId=command.SourceId==s.Cards[s.Player.IdentityId].DefinitionId?s.Player.IdentityId:command.SourceId,ExpectedRevision=s.Revision},cancellationToken);
            if(command.Kind is CommandKind.Acknowledge or CommandKind.Defend or CommandKind.Interrupt || command.Kind==CommandKind.Choose&&command.DecisionId is null)
                command=await session.Coordinator.ReadAsync(s=>{
                    if(command.Kind==CommandKind.Choose&&command.ChoiceId=="")
                    {
                        if(s.Decision is not {MinSelections:0,IndirectAmount:null,Continuation:EffectKind.Chosen} optional)
                            throw new RuleViolation("This decision does not accept an empty selection");
                        return command with {DecisionId=optional.Id,ExpectedRevision=s.Revision};
                    }
                    if(command.Kind==CommandKind.Interrupt&&EngineProjection.IsOfferedAbility(s))
                    {
                        var d=s.Decision!;
                        if(command.SourceId is not null&&command.SourceId!=d.SourceId||(command.CardIds?.Count??0)>0||(command.ResourceAbilityIds?.Count??0)>0)throw new RuleViolation("This ability has no resource cost or alternate source");
                        return new Command(CommandKind.Choose,s.Player.Id,DecisionId:command.DecisionId??d.Id,ChoiceId:d.Options.Single(o=>command.SourceId is null?o.Value=="pass":o.Value!="pass").Id,ExpectedRevision:s.Revision);
                    }
                    return command with {DecisionId=command.DecisionId??(command.Kind switch {CommandKind.Acknowledge=>s.Acknowledgment?.Id,CommandKind.Defend=>s.Activation?.Id,_=>s.Window?.Id??s.Decision?.Id}),ExpectedRevision=s.Revision,TargetId=command.Kind==CommandKind.Defend?command.TargetId switch {"identity"=>s.Player.IdentityId,"no_defend"=>"none",_=>command.TargetId}:command.TargetId};
                },cancellationToken);
        }
        catch(Exception error) when(error is JsonException or RuleViolation or InvalidOperationException){return Reject(400,error.Message);}
        if(request.ExpectedRevision is {} revision)command=command with{ExpectedRevision=revision};
        var outcome=await session.Coordinator.ExecuteAsync(command,s=>publisher.PublishAsync(gameId,projection.Snapshot(s)),cancellationToken);
        if(outcome.Accepted&&outcome.State.Setup.HasBots&&outcome.State.Phase!=Phase.GameOver&&outcome.State.Setup.IsBotSeat(outcome.State.CurrentPlayer))
            KickBots(gameId,session.Coordinator);
        return outcome.Accepted?new(200,projection.Snapshot(outcome.State)):Reject(409,outcome.Error!);
    }
    // The I9 client adds the "team-up-swap" mode to multi-handed setups by default (the builder's Modes row, hidden
    // locally): the live game then replaces an identity card matching another seat's hero with a Team-Up card. Locally
    // the Unique rule applies instead (that ally cannot be played while the matching hero is in play).
    private static List<string> WithoutTeamUpSwap(List<string> modules)=>modules?.Where(m=>!string.Equals(m,"team-up-swap",StringComparison.OrdinalIgnoreCase)).ToList()!;
    // A requested setup as the engine plays it: a starter or imported deck for the first seat, then each extra seat's.
    private GameSetup? ChooseSetup(PresetRequest? setup,string? owner)
    {
        var chosen=setup is null||setup.ExtraSeats is {Count:>3}||setup.ModuleIds is null?null
            :Offered(FirstSetup(setup.HeroId,d=>d.Answers(setup.DeckId)&&d.Aspect==setup.Aspect,setup.VillainId,setup.Difficulty),setup)
                ?? ImportedSetup(setup,owner);
        if(chosen is null||setup!.ExtraSeats is not {Count:>0} extra)return chosen;
        var seats=extra.Select(x=>SeatSetup(x,setup,owner)).ToList();
        // I9: every seat repeats the first player the setup screen chose (seat 1 is this setup's own hero; 0 is Random).
        var first=extra[0].FirstPlayerSeat is 0?GameSetup.RandomFirstPlayer:(extra[0].FirstPlayerSeat??1)-1;
        if(seats.Any(x=>x is null)||seats.Select(x=>x!.Identity).Append(chosen.Identity).Distinct().Count()!=seats.Count+1||first<GameSetup.RandomFirstPlayer||first>seats.Count)return null;
        var botSeats=new List<BotSeatSetup>();
        for(var bi=0;bi<extra.Count;bi++)
        {
            if(!extra[bi].IsBot)continue;
            if(!Bots.BotSettings.TryParseFocus(extra[bi].BotFocus,out var parsedFocus))return null;
            botSeats.Add(new(bi+2,parsedFocus.ToString()));
        }
        return chosen with {Seats=seats.Select(x=>x!).ToList(),FirstPlayer=first,Bots=botSeats.Count>0?botSeats:null};
    }
    private async Task<(string? Id,CompatibilityReply? Refused)> CreateGameAsync(string owner,GameSetup setup,CancellationToken cancellationToken,string? requestedId=null)
    {
        await creation.WaitAsync(cancellationToken);
        try
        {
            var active=0;foreach(var entry in sessions.Values.Where(x=>!x.Coordinator.Forgotten))if(await entry.Coordinator.ReadAsync(s=>s.Phase!=Phase.GameOver,cancellationToken))active++;
            if(active>=100)return (null,Reject(503,"Local unfinished-game limit reached; forget an old game first."));
            var id=requestedId??Guid.NewGuid().ToString();var seed=fixedSeed??BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4));
            var state=engine.Create(id,seed,setup:setup);var coordinator=Coordinator(state,owner);
            await coordinator.InitializeAsync();
            sessions[id]=new(owner,ClientIds(state),coordinator);
            if(state.Setup.HasBots&&state.Phase!=Phase.GameOver&&state.Setup.IsBotSeat(state.CurrentPlayer))
                KickBots(id,coordinator);
            return (id,null);
        }
        finally{creation.Release();}
    }
    private static Command Translate(string operation,JsonElement body,string playerId)
    {
        if(operation=="mulligan")
        {
            var request=body.Deserialize<MulliganRequest>(WireJson.Requests)??throw new RuleViolation("Missing mulligan request");
            if(request.CardIdsToMulligan is null)throw new RuleViolation("Missing card selection");
            return new(CommandKind.Mulligan,playerId,CardIds:request.CardIdsToMulligan);
        }
        if(operation=="acknowledge")
        {
            if(body.ValueKind!=JsonValueKind.Object||body.EnumerateObject().Any())throw new RuleViolation("Expected empty acknowledgment body");
            return new(CommandKind.Acknowledge,playerId);
        }
        if(operation=="defend")
        {
            var request=body.Deserialize<DefenderRequest>(WireJson.Requests)??throw new RuleViolation("Missing defender");
            return new(CommandKind.Defend,playerId,TargetId:request.DefenderId);
        }
        if(operation=="interrupt")
        {
            var request=body.Deserialize<InterruptRequest>(WireJson.Requests)??throw new RuleViolation("Missing interrupt request");
            if(request.TargetId is not null)throw new RuleViolation("This interrupt has no selectable target");
            var parts=request.InterruptId?.Split(':');
            if(parts is not null&&(parts.Length!=2||!Guid.TryParse(parts[0],out _)||!Guid.TryParse(parts[1],out _)))throw new RuleViolation("Invalid interrupt identity");
            return new(CommandKind.Interrupt,playerId,parts?[1],CardIds:request.ResourceCardIds,DecisionId:parts?[0],ResourceAbilityIds:request.ResourceAbilityIds);
        }
        if(operation=="indirect-damage")
        {
            var request=body.Deserialize<IndirectDamageRequest>(WireJson.Requests)??throw new RuleViolation("Missing allocation JSON");
            return new(CommandKind.Choose,playerId,ChoiceId:request.AllocationJson);
        }
        if(operation=="choice")
        {
            var request=body.Deserialize<ChoiceRequest>(WireJson.Requests)??throw new RuleViolation("Missing choice request");
            if(request.PlayerId is not null&&request.PlayerId!=playerId)throw new RuleViolation("Choice belongs to another player");
            // The hand picker joins an empty selection as "", while PromptHost uses "none".
            // Bind the decision and revision under the coordinator lock, as for indirect damage.
            if(request.ChoiceId is "" or "none")return new(CommandKind.Choose,playerId,ChoiceId:"");
            // A multi-select arrives as comma-joined option ids ("decision:0,decision:3"); all must name one decision.
            var picks=(request.ChoiceId??"").Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Select(x=>x.Split(':')).ToList();
            if(picks.Count==0||picks.Any(p=>p.Length!=2||!Guid.TryParse(p[0],out _))||picks.Select(p=>p[0]).Distinct().Count()!=1)throw new RuleViolation("Missing decision identity");
            return new(CommandKind.Choose,playerId,DecisionId:picks[0][0],ChoiceId:request.ChoiceId);
        }
        if(operation!="action")throw new RuleViolation("Unsupported operation");
        var action=body.Deserialize<PlayerAction>(WireJson.Requests)??throw new RuleViolation("Missing action");
        if(action.PlayerId!=playerId||action.ActAsPlayerId is not null)throw new RuleViolation("Action belongs to another player");
        if(action.Parameters is not null)throw new RuleViolation("Unsupported action parameters");
        var kind=action.ActionType switch{
            "ChangeForm"=>CommandKind.ChangeForm,"Attack"=>CommandKind.Attack,"Thwart"=>CommandKind.Thwart,"Recover"=>CommandKind.Recover,
            "UseAbility"=>CommandKind.UseAbility,"AllyAttack"=>CommandKind.AllyAttack,"AllyThwart"=>CommandKind.AllyThwart,
            "Pass"=>CommandKind.EndTurn,"DiscardCard"=>CommandKind.DiscardCard,"ConfirmDiscard"=>CommandKind.ConfirmDiscard,
            "InitiatePlayCard"=>CommandKind.InitiatePlay,"CancelPayment"=>CommandKind.CancelPayment,"PlayCard"=>CommandKind.PlayCard,
            _=>throw new RuleViolation("Action not yet supported")};
        if(action.AbilityIndex is not null&&(kind!=CommandKind.UseAbility||action.AbilityIndex<0))throw new RuleViolation("Unsupported ability index");
        if(kind==CommandKind.DiscardCard&&action.TargetCardId is not null)throw new RuleViolation("Discard has no target");
        if(kind!=CommandKind.PlayCard&&action.ResourceCardIds is {Count:>0})throw new RuleViolation("Unexpected resources");
        if(kind is CommandKind.ChangeForm or CommandKind.Recover or CommandKind.CancelPayment or CommandKind.EndTurn or CommandKind.ConfirmDiscard && (action.SourceCardId is not null||action.TargetCardId is not null&&kind!=CommandKind.ChangeForm))throw new RuleViolation("Unexpected source or target");
        return new(kind,playerId,action.SourceCardId,action.TargetCardId,action.ResourceCardIds,AbilityIndex:action.AbilityIndex);
    }
}
