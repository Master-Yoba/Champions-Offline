using System.Text.Json;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

// A playtest position (content/sandbox/*.json): a supported setup with cards staged in chosen
// zones, so a situation can be played by hand without having to reach it in a game. Development
// only: the host offers positions with --sandbox, never in the package.
public sealed record SandboxPosition(string Id, string Name, string Description, SandboxSetup Setup, uint Seed = 1, string Form = "hero",
    List<string>? Hand = null, List<string>? Allies = null, List<string>? Supports = null, List<string>? Upgrades = null,
    List<string>? Minions = null, List<SandboxScheme>? SideSchemes = null, List<string>? VillainAttachments = null,
    List<string>? EncounterTop = null, int VillainStage = 1, int VillainDamage = 0, int HeroDamage = 0, int? MainSchemeThreat = null, List<string>? DiscardPile = null, int MainSchemeStage = 1, List<string>? FacedownMinions = null, List<string>? EnvironmentAttachments = null, string? Group = null,
    List<string>? InvocationTop = null, List<string>? Environments = null, Dictionary<string,int>? MainSchemeCounters = null, List<string>? PlayerDeckTop = null,
    Dictionary<string,int>? IdentityCounters = null);
// Group: the sandbox page's heading for the position (its hero when omitted).
// InvocationTop: Invocation cards placed on top of the Invocation deck, first on top.
// PlayerDeckTop: encounter cards placed on top of the player's deck, first on top (Mysterio: dealt when drawn).
// Modules null: the scenario's first supported module set.
// Seats: other heroes at the table (local multiplayer), each with its starter deck; the position stages the first.
// AlternativeSets: Standard II or Expert II instead of the difficulty's own set. Modules may be any choice the catalog
// checks by rule (The Hood's seven sets), not only a listed one.
public sealed record SandboxSetup(string Identity, string Scenario, List<string>? Modules = null, string Difficulty = "standard", List<string>? Seats = null, List<string>? AlternativeSets = null);
// Threat null: the scheme's starting threat. Beneath: cards held facedown beneath it (Captured by Hydra's Captive ally).
public sealed record SandboxScheme(string Code, int? Threat = null, List<string>? Beneath = null);

public static class SandboxPositions
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    public static List<SandboxPosition> Load(string root)
    {
        var directory = Path.Combine(root, "content/sandbox");
        if (!Directory.Exists(directory)) return [];
        return Directory.GetFiles(directory, "*.json").Order(StringComparer.Ordinal).Select(path =>
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
            if (doc.RootElement.GetProperty("schemaVersion").GetInt32() != 1) throw new InvalidDataException("Unsupported sandbox schema: " + path);
            var position = doc.RootElement.Deserialize<SandboxPosition>(Json) ?? throw new InvalidDataException("Empty sandbox position: " + path);
            if (position.Id != Path.GetFileNameWithoutExtension(path)) throw new InvalidDataException("Sandbox id must match its file name: " + path);
            return position;
        }).ToList();
    }
}

public sealed partial class GameEngine
{
    // A supported game after the mulligan, then the position staged directly: cards are taken from
    // where they are in this game (or created if the setup has none), placed without triggering
    // "When Revealed" or enters-play responses, and the state is validated. Villain stages are
    // advanced through the normal stage change, so their own abilities resolve as in play.
    public GameState CreateSandbox(string gameId, SandboxPosition p)
    {
        var listed = Catalog.FirstSetup((i, _) => i == p.Setup.Identity, p.Setup.Scenario, d => d == p.Setup.Difficulty);
        var setup = (listed is null ? null : Catalog.WithChoices(listed, p.Setup.Modules ?? listed.Modules, p.Setup.AlternativeSets ?? []))
            ?? throw new InvalidDataException($"Sandbox {p.Id}: setup is not supported");
        if (p.Setup.Seats is { Count: > 0 } seats)
            setup = setup with { Seats = seats.Select(identity => Catalog.FirstSetup((i, _) => i == identity)!).Select(x => new SeatSetup(x.Identity, x.Deck)).ToList() };
        var s = Create(gameId, p.Seed, setup: setup);
        while (s.Phase == Phase.Mulligan)
        {
            var kept = Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = kept.Accepted ? kept.State : throw new InvalidDataException("Sandbox mulligan failed: " + kept.Error);
        }
        // Resolve setup searches and the reveals after the mulligans (Hela's Gnipahellir and Garm) before staging the position.
        for(var n=0;n<100&&(s.Decision is not null||s.Acknowledgment is not null||s.Window is not null);n++)
        {
            Command command;
            if(s.Decision is {} setupDecision)
            {
                var choice=setupDecision.Options.FirstOrDefault(o=>o.Value=="done")??setupDecision.Options[0];
                command=new(CommandKind.Choose,s.Player.Id,DecisionId:setupDecision.Id,ChoiceId:choice.Id);
            }
            else if(s.Acknowledgment is {} acknowledgment)command=new(CommandKind.Acknowledge,s.Player.Id,DecisionId:acknowledgment.Id);
            else command=new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window!.Id);
            var picked=Apply(s,command);
            s=picked.Accepted?picked.State:throw new InvalidDataException("Sandbox setup failed: "+picked.Error);
        }
        while (s.Villain.Stage < p.VillainStage) { AdvanceVillain(s); Drain(s); Quiet(s, p); }
        while (MainSchemeStageNumber(s) < p.MainSchemeStage) { CompleteMainSchemeStage(s); Drain(s); Quiet(s, p); }
        if (p.Form == "hero") SetForm(s, Form.Hero, responses: false);
        string Take(string code, bool encounter)
        {
            var zones = encounter ? new[] { Zone.EncounterDeck, Zone.EncounterDiscard, Zone.SetAside } : new[] { Zone.PlayerDeck, Zone.PlayerDiscard };
            var id = zones.SelectMany(z => s.Zones[z]).FirstOrDefault(x => s.Cards[x].DefinitionId == code);
            if (id is not null) return id;
            if (!Catalog.Definitions.ContainsKey(code)) throw new InvalidDataException($"Sandbox {p.Id}: unknown card {code}");
            id = NextId(s); s.Cards[id] = new(id, code, encounter ? "encounter" : s.Player.Id, Zone.Removed); s.Zones[Zone.Removed].Add(id);
            return id;
        }
        void Place(string id, Zone zone) { Move(s, id, zone); s.Cards[id].Damage = 0; s.Cards[id].Status = new(); s.Cards[id].Counters.Clear(); s.Cards[id].Ready = true; }
        if (p.Hand is { } hand)
        {
            foreach (var id in s.Zones[Zone.Hand].ToArray()) Move(s, id, Zone.PlayerDeck);
            foreach (var code in hand) Move(s, Take(code, false), Zone.Hand);
        }
        foreach (var code in p.DiscardPile ?? []) Move(s, Take(code, false), Zone.PlayerDiscard);
        foreach (var (codes, zone) in new[] { (p.Allies, Zone.Allies), (p.Supports, Zone.Supports), (p.Upgrades, Zone.Upgrades) })
            foreach (var code in codes ?? []) { var id = Take(code, false); Place(id, zone); EntersPlay(s, id); }
        RefreshPlayerHitPoints(s);   // Mark V Armor, Rocket Boots
        // Listing minions replaces the ones engaged (setup put one into play for Klaw); [] clears them.
        if (p.Minions is { } minions)
        {
            foreach (var id in s.Zones[Zone.Minions].ToArray()) Discard(s, id);
            foreach (var code in minions) { var id = Take(code, true); Place(id, Zone.Minions); EntersPlay(s, id); }
        }
        foreach (var code in p.FacedownMinions ?? [])
        {
            var id=Take(code,false);Place(id,Zone.PlayerDeck);s.Zones[Zone.PlayerDeck].Remove(id);s.Zones[Zone.PlayerDeck].Insert(0,id);
            PutFacedownMinion(s,s.Zones[Zone.Environments].Single(c=>Script(s,c).FacedownMinionDefinition is not null));
        }
        if(p.Environments is {} environments)
        {
            foreach(var old in s.Zones[Zone.Environments].ToArray())Discard(s,old);
            foreach(var code in environments)PutEnvironmentIntoPlay(s,Take(code,true));
        }
        foreach(var (key,value) in p.MainSchemeCounters ?? [])s.Cards[s.MainScheme.CardId].Counters[key]=value;
        // Counters on the identity (Ironheart's progress counters).
        foreach(var (key,value) in p.IdentityCounters ?? [])s.Cards[s.Player.IdentityId].Counters[key]=value;
        foreach (var code in p.EnvironmentAttachments ?? [])
        {
            var id=Take(code,true);Place(id,Zone.Attachments);s.Cards[id].AttachedTo=Script(s,id).AttachmentTarget(this,s,id)??throw new InvalidDataException("Missing environment attachment host");
        }
        foreach (var scheme in p.SideSchemes ?? [])
        {
            // A scheme already in play (revealed by a villain stage) keeps its place; only its threat is set.
            var id = s.Zones[Zone.SideSchemes].FirstOrDefault(x => s.Cards[x].DefinitionId == scheme.Code);
            if (id is null) { id = Take(scheme.Code, true); Place(id, Zone.SideSchemes); }
            s.Cards[id].Counters["threat"] = scheme.Threat ?? SideSchemeStartingThreat(s, id);
            foreach (var code in scheme.Beneath ?? []) { var held = Take(code, true); Place(held, Zone.Captured); s.Cards[held].AttachedTo = id; }
        }
        RefreshVillainHitPoints(s);
        foreach (var code in p.VillainAttachments ?? []) { var id = Take(code, true); Place(id, Zone.Attachments); s.Cards[id].AttachedTo = s.Villain.CardId; Script(s, id).InitializeInPlay(this, s, id); }
        var encounterTop=new List<string>();
        foreach(var code in p.EncounterTop??[]){var id=Take(code,true);Move(s,id,Zone.Resolving);encounterTop.Add(id);}
        foreach(var id in Enumerable.Reverse(encounterTop)){Move(s,id,Zone.EncounterDeck);s.Zones[Zone.EncounterDeck].Remove(id);s.Zones[Zone.EncounterDeck].Insert(0,id);}
        foreach(var code in Enumerable.Reverse(p.PlayerDeckTop??[])){var id=Take(code,true);Move(s,id,Zone.PlayerDeck);s.Zones[Zone.PlayerDeck].Remove(id);s.Zones[Zone.PlayerDeck].Insert(0,id);}
        foreach(var code in Enumerable.Reverse(p.InvocationTop??[]))
        {
            var id=s.Zones[Zone.InvocationDeck].FirstOrDefault(x=>s.Cards[x].DefinitionId==code)??throw new InvalidDataException($"Sandbox {p.Id}: {code} is not in the Invocation deck");
            s.Zones[Zone.InvocationDeck].Remove(id);s.Zones[Zone.InvocationDeck].Insert(0,id);
        }
        s.Villain.Health = Math.Max(1, s.Villain.MaxHealth - p.VillainDamage);
        s.Player.Health = Math.Max(1, s.Player.MaxHealth - p.HeroDamage);
        if (p.MainSchemeThreat is { } threat) s.MainScheme.Threat = threat;
        Quiet(s, p);
        Emit(s, "Sandbox", "Sandbox position: " + p.Name + ".");
        Validate(s); return s;
    }
    private static void Quiet(GameState s, SandboxPosition p)
    {
        if (s.Queue.Count > 0 || s.Decision is not null || s.Window is not null || s.Acknowledgment is not null || s.Activation is not null || s.Phase != Phase.Player)
            throw new InvalidDataException($"Sandbox {p.Id}: staging left something to resolve");
    }
}
