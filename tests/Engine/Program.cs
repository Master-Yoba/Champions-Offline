using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var engine = new GameEngine(new Catalog(root));
// Run reports go to the ignored .local/evidence/ (MC_EVIDENCE_DIR overrides); docs/legacy/evidence/ is frozen history.
var evidenceDirectory=Environment.GetEnvironmentVariable("MC_EVIDENCE_DIR")??Path.Combine(root,".local/evidence");
if (args.Contains("--cycle-eight-decks")) { CycleEightDecks.Run(engine); return; }
if (args.Contains("--shield-decks")) { ShieldDecks.Run(engine); return; }
if (args.Contains("--shield-seats")) { ShieldDecks.Seats(engine); return; }
if (args.Contains("--cycle-eight-seats")) { CycleEightSeats.Run(engine, root); return; }
if (args.Contains("--fuzz")) { Environment.ExitCode = FuzzChecks.Run(engine, args, evidenceDirectory); return; }
// `--opening IDENTITY CODE [COUNT]`: first seeds whose opening hand holds CODE (for browser smokes).
if (args.Contains("--opening"))
{
    var i = Array.IndexOf(args, "--opening"); var identity = args[i + 1]; var code = args[i + 2]; var wanted = args.Length > i + 3 ? int.Parse(args[i + 3]) : 5;
    var setup = engine.Catalog.FirstSetup((i, _) => i == identity) ?? throw new ArgumentException("Unknown identity");
    for (uint seed = 1, found = 0; seed < 100000 && found < wanted; seed++)
    {
        var g = engine.Create("seed", seed, setup: setup);
        if (g.Zones[Zone.Hand].Any(id => g.Cards[id].DefinitionId == code)) { Console.WriteLine(seed); found++; }
    }
    return;
}
var tests = new List<(string Name, Func<Task> Run)>();
void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
void Test(string name, Action run) => tests.Add((name, () => { run(); return Task.CompletedTask; }));
GameState Accept(GameState s, Command c)
{
    var r = engine.Apply(s, c); Check(r.Accepted, r.Error ?? "Rejected command"); return r.State;
}
void RejectUnchanged(GameState s, Command c)
{
    var before = engine.Checkpoint(s); var r = engine.Apply(s, c);
    Check(!r.Accepted, "Invalid command accepted"); Check(before == engine.Checkpoint(r.State), "Rejected command changed state");
}
GameState Ready(uint seed = 1)
{
    var s = engine.Create("test-game", seed); return Accept(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
}
(GameState State, string Card) WithCard(string definition)
{
    for (uint seed = 1; seed < 10000; seed++)
    {
        var s = Ready(seed); var id = s.Zones[Zone.Hand].FirstOrDefault(id => engine.Definition(s, id).Id == definition);
        if (id is not null && engine.CanPlay(s, id, out _)) return (s, id);
    }
    throw new Exception("No qualifying deterministic seed");
}
List<string> Resources(GameState s, string card)
{
    var ids = new List<string>(); var cost = engine.Definition(s, card).Cost;
    foreach (var id in s.Zones[Zone.Hand].Where(x => x != card))
    {
        ids.Add(id); cost -= engine.Definition(s, id).Resources.Sum(r => r.Amount); if (cost <= 0) break;
    }
    return ids;
}
GameState FuryDecision()
{
    var (s, id) = WithCard("01084"); s = Accept(s, new(CommandKind.InitiatePlay, s.Player.Id, id));
    return Accept(s, new(CommandKind.PlayCard, s.Player.Id, id, CardIds: Resources(s, id)));
}
Command Choice(GameState s, string value)
{
    var d = s.Decision!;return new(CommandKind.Choose, s.Player.Id, DecisionId:d.Id, ChoiceId:d.Options.Single(o=>o.Value==value).Id);
}
Test("seeded setup conserves exact recipes, stable instances and RNG state", () => {
    var a = engine.Create("same-game", 123); var b = engine.Create("same-game", 123);
    Check(engine.Checkpoint(a) == engine.Checkpoint(b), "Setup differs for same seed");
    Check(!a.Zones[Zone.Hand].SequenceEqual(engine.Create("same-game", 124).Zones[Zone.Hand]), "Seed did not change hand");
    var actual = a.Zones[Zone.Hand].Concat(a.Zones[Zone.PlayerDeck]).GroupBy(id => a.Cards[id].DefinitionId).ToDictionary(g => g.Key, g => g.Count());
    Check(actual.Count == engine.Catalog.PlayerDeck.Count && actual.All(p => engine.Catalog.PlayerDeck[p.Key] == p.Value), "Player recipe drift");
    Check(a.Zones[Zone.EncounterDeck].Count == 31 && a.Zones[Zone.SetAside].Count == 6, "Encounter recipe drift");
    Check(engine.Checkpoint(a) == engine.Checkpoint(engine.Restore(engine.Checkpoint(a))), "Checkpoint round trip differs");
});
Test("outcome tape is injectable, bounded and checkpointed", () => {
    var a = engine.Create("tape", 1, new int[69]); // Fisher–Yates 39 + 30 draws.
    Check(a.Random.Position == 69, "Unexpected random consumption");
    Check(engine.Restore(engine.Checkpoint(a)).Random.Tape!.Length == 69, "Tape lost");
    try { engine.Create("tape", 1, [99]); throw new Exception("Invalid tape accepted"); } catch (RuleViolation) { }
});
Test("mulligan excludes discards from replacement and rejects stale/foreign/duplicate selections", () => {
    var s = engine.Create("mulligan", 8); var selected = s.Zones[Zone.Hand].Take(3).ToList();
    RejectUnchanged(s, new(CommandKind.Mulligan, "other", CardIds: selected));
    RejectUnchanged(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [selected[0], selected[0]]));
    var next = Accept(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: selected));
    Check(next.Zones[Zone.Hand].Count == 6 && next.Zones[Zone.PlayerDiscard].SequenceEqual(selected), "Mulligan zones incorrect");
    Check(!next.Zones[Zone.Hand].Intersect(selected).Any(), "Redrew a discarded mulligan card");
    Check(next.Zones[Zone.PlayerDeck].Count == 31, "Mulligan deck count incorrect");
    RejectUnchanged(next, new(CommandKind.Mulligan, next.Player.Id, CardIds: []));
});
Test("basic actions share eligibility, form limits, target validation and status replacement", () => {
    var s = Ready(); RejectUnchanged(s, new(CommandKind.Attack, s.Player.Id, TargetId:s.Villain.CardId));
    var identity = s.Player.IdentityId;
    s = Accept(s, new(CommandKind.ChangeForm, s.Player.Id)); Check(identity == s.Player.IdentityId, "Form changed instance identity");
    RejectUnchanged(s, new(CommandKind.ChangeForm, s.Player.Id));
    RejectUnchanged(s, new(CommandKind.Attack, s.Player.Id, TargetId:"wrong"));
    var attacked = Accept(s, new(CommandKind.Attack, s.Player.Id, TargetId:s.Villain.CardId));
    Check(attacked.Villain.Health == 12 && !attacked.Cards[identity].Ready, "Attack not computed");
    RejectUnchanged(attacked, new(CommandKind.Attack, s.Player.Id, TargetId:s.Villain.CardId));
    s.Player.Status.Stunned = 1; var stunned = Accept(s, new(CommandKind.Attack, s.Player.Id, TargetId:s.Villain.CardId));
    Check(stunned.Villain.Health == 14 && stunned.Player.Status.Stunned == 0, "Stun replacement wrong");
    s.Player.Status.Stunned = 0; s.Villain.Status.Tough = 1;
    var tough = Accept(s, new(CommandKind.Attack, s.Player.Id, TargetId:s.Villain.CardId));
    Check(tough.Villain.Health == 14 && tough.Villain.Status.Tough == 0, "Tough replacement wrong");
});
Test("payment is atomic, ordered, cancellable and cannot pay with the played card", () => {
    var (s, id) = WithCard("01065"); s = Accept(s, new(CommandKind.InitiatePlay, s.Player.Id, id));
    RejectUnchanged(s, new(CommandKind.PlayCard, s.Player.Id, id, CardIds:[]));
    RejectUnchanged(s, new(CommandKind.PlayCard, s.Player.Id, id, CardIds:[id]));
    var resources = Resources(s, id);
    RejectUnchanged(s, new(CommandKind.PlayCard, s.Player.Id, id, CardIds:[resources[0],resources[0]]));
    RejectUnchanged(s, new(CommandKind.PlayCard, s.Player.Id, id, TargetId:"wrong", CardIds:resources));
    s = Accept(s, new(CommandKind.CancelPayment, s.Player.Id)); Check(s.Payment is null, "Cancel left payment");
    s = Accept(s, new(CommandKind.InitiatePlay, s.Player.Id, id));
    s = Accept(s, new(CommandKind.PlayCard, s.Player.Id, id, CardIds:resources));
    Check(s.Zones[Zone.PlayerDiscard].SequenceEqual(resources) && s.Zones[Zone.Upgrades].Contains(id), "Resource order or card movement wrong");
    // THW belongs to the hero face; check the modifier in hero form.
    Check(engine.ThwartValue(Accept(s, new(CommandKind.ChangeForm, s.Player.Id))) == 2, "Upgrade modifier not computed");
    RejectUnchanged(s, new(CommandKind.PlayCard, s.Player.Id, id, CardIds:resources));
});
Test("nested forced response survives checkpoint and resolves exactly once", () => {
    var s = FuryDecision(); Check(s.Decision?.Window == TimingWindow.Response, "Missing response timing");
    var first = Choice(s, "damage");
    s = engine.Restore(engine.Checkpoint(s)); s = Accept(s, first);
    Check(s.Decision is not null && s.Villain.Health == 14, "Nested choice applied damage early");
    RejectUnchanged(s, first);
    var second = Choice(s, s.Villain.CardId); var checkpoint = engine.Checkpoint(s);
    var resolved = Accept(engine.Restore(checkpoint), second);
    Check(resolved.Villain.Health == 10 && resolved.Decision is null && resolved.Queue.Count == 0, "Continuation did not finish");
    RejectUnchanged(resolved, second);
    Check(engine.Checkpoint(resolved) == engine.Checkpoint(Accept(engine.Restore(checkpoint), second)), "Restored continuation is nondeterministic");
});
Test("draw and threat response branches compute different outcomes", () => {
    var s = FuryDecision(); var hand = s.Zones[Zone.Hand].Count; var deck = s.Zones[Zone.PlayerDeck].Count;
    s = Accept(s, Choice(s, "draw")); Check(s.Zones[Zone.Hand].Count == hand + 3 && s.Zones[Zone.PlayerDeck].Count == deck - 3, "Draw effect wrong");
    var (t, id) = WithCard("01084"); PlaceThreat(t.MainScheme, 1);
    t = Accept(t, new(CommandKind.InitiatePlay, t.Player.Id, id)); t = Accept(t, new(CommandKind.PlayCard, t.Player.Id, id, CardIds:Resources(t,id)));
    t = Accept(t, Choice(t, "threat")); t = Accept(t, Choice(t, t.MainScheme.CardId)); Check(t.MainScheme.Threat == 0, "Threat removal not clamped");
});
Test("recovery/thwart, usage limits and checkpoint validation", () => {
    var s = Ready(); s.Player.Health = 9; s = Accept(s, new(CommandKind.Recover, s.Player.Id)); Check(s.Player.Health == 10, "Recovery exceeded max");
    Operations.Ready(s, s.Player.IdentityId); s = Accept(s, new(CommandKind.ChangeForm, s.Player.Id)); PlaceThreat(s.MainScheme, 3);
    s = Accept(s, new(CommandKind.Thwart, s.Player.Id, TargetId:s.MainScheme.CardId)); Check(s.MainScheme.Threat == 2, "Thwart wrong");
    UseLimit(s.RoundUses,"scientist"); var saved=engine.Restore(engine.Checkpoint(s)); Check(saved.RoundUses["scientist"]==1,"Round usage lost");
    try {UseLimit(saved.RoundUses,"scientist");throw new Exception("Usage limit ignored");}catch(RuleViolation){}
    StartRoundLimits(saved);UseLimit(saved.RoundUses,"scientist");
    foreach (var broken in new[] { engine.Checkpoint(s).Replace("\"RulesVersion\":1", "\"RulesVersion\":0"), engine.Checkpoint(s).Replace("\"Scenario\":\"rhino\"", "\"Scenario\":\"unknown\"") })
        try {engine.Restore(broken);throw new Exception("Wrong content accepted");}catch(InvalidDataException){}
});
tests.Add(("coordinator serializes races, rejects stale revisions, isolates callers and retains commits after delivery failure", async () => {
    var s = Ready(); var coordinator = new SessionCoordinator(engine, s);
    var cmd = new Command(CommandKind.ChangeForm, s.Player.Id, ExpectedRevision:s.Revision);
    var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_=>coordinator.ExecuteAsync(cmd)));
    Check(results.Count(x=>x.Accepted)==1,"Race applied more than once");
    var canonical = await coordinator.ReadAsync(x=>x); results[0].State.Player.Health=0;
    Check(await coordinator.ReadAsync(x=>x.Player.Health)==10,"Response escaped mutation boundary");
    var attack = new Command(CommandKind.Attack, canonical.Player.Id, TargetId:canonical.Villain.CardId);
    var outcome = await coordinator.ExecuteAsync(attack, _=>throw new IOException("socket closed"));
    Check(outcome.Accepted && coordinator.LastDeliveryError is not null,"Delivery failure rolled back accepted command");
    Check(await coordinator.ReadAsync(x=>x.Villain.Health)==12,"Committed effect lost");
    Check(!(await coordinator.ExecuteAsync(attack)).Accepted,"Retry repeated damage");
}));
Test("reviewed live opening outcomes match computed zones, form, readiness and damage", () => {
    using var doc=System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"fixtures/engine/m3-opening-outcomes.json")));
    var fixture=doc.RootElement;
    var source=fixture.GetProperty("source");
    var sourcePath=Path.Combine(root,source.GetProperty("path").GetString()!);
    if(File.Exists(sourcePath)){
        var digest=Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(sourcePath)));
        Check(digest==source.GetProperty("sha256").GetString(),"Reviewed evidence changed");
    }
    var tape=fixture.GetProperty("randomTape").EnumerateArray().Select(x=>x.GetInt32()).ToArray();
    var state=engine.Create("observed-outcomes",41,tape);
    string[] Codes(Zone zone)=>state.Zones[zone].Select(id=>engine.Definition(state,id).Id).ToArray();
    string[] Values(System.Text.Json.JsonElement element)=>element.EnumerateArray().Select(x=>x.GetString()!).ToArray();
    Check(Codes(Zone.Hand).SequenceEqual(Values(fixture.GetProperty("initialHand"))),"Opening order differs");
    foreach(var step in fixture.GetProperty("steps").EnumerateArray()){
        var name=step.GetProperty("action").GetString()!;
        var kind=name=="InitiatePlayCard"?CommandKind.InitiatePlay:Enum.Parse<CommandKind>(name);
        var sourceCode=step.GetProperty("sourceDefinition").GetString();
        var id=sourceCode is null?null:state.Zones[Zone.Hand].First(c=>engine.Definition(state,c).Id==sourceCode);
        var resources=new List<string>();
        foreach(var code in Values(step.GetProperty("resourceDefinitions")))resources.Add(state.Zones[Zone.Hand].First(c=>!resources.Contains(c)&&engine.Definition(state,c).Id==code));
        state=Accept(state,new(kind,state.Player.Id,id,kind==CommandKind.Attack?state.Villain.CardId:null,resources));
        var expected=step.GetProperty("expected");
        foreach(var (field,zone) in new[]{("hand",Zone.Hand),("discard",Zone.PlayerDiscard),("upgrades",Zone.Upgrades)})
            Check(Codes(zone).SequenceEqual(Values(expected.GetProperty(field))),name+" differs in "+field);
        Check((state.Player.Form==Form.Hero)==expected.GetProperty("heroForm").GetBoolean(),"Form differs");
        Check(state.Cards[state.Player.IdentityId].Ready==expected.GetProperty("ready").GetBoolean(),"Readiness differs");
        Check(state.Villain.Health==expected.GetProperty("villainHealth").GetInt32(),"Health differs");
    }
});
Test("reviewed M5 replacement and Scientist payment match ordered zones, identity state and resource availability", () => {
    using var f=System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"fixtures/engine/m5-opening-outcomes.json")));
    var source=f.RootElement.GetProperty("source");
    var sourcePath=Path.Combine(root,source.GetProperty("path").GetString()!);
    if(!File.Exists(sourcePath))return;
    var bytes=File.ReadAllBytes(sourcePath);
    Check(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes))==source.GetProperty("sha256").GetString(),"M5 source evidence changed");
    using var evidence=System.Text.Json.JsonDocument.Parse(bytes);var ev=evidence.RootElement;
    var state=engine.Create("m5-observed-outcomes",51,f.RootElement.GetProperty("randomTape").EnumerateArray().Select(x=>x.GetInt32()).ToArray());
    void Compare(System.Text.Json.JsonElement expected) {
        foreach(var(field,zone) in new[]{("hand",Zone.Hand),("deck",Zone.PlayerDeck),("discard",Zone.PlayerDiscard),("supports",Zone.Supports)})
            Check(state.Zones[zone].Select(id=>engine.Definition(state,id).Id).SequenceEqual(expected.GetProperty(field).EnumerateArray().Select(x=>x.GetString()!)),"M5 "+field+" differs");
        Check((state.Player.Form==Form.Hero)==expected.GetProperty("heroForm").GetBoolean(),"M5 form differs");
        Check(state.Cards[state.Player.IdentityId].Ready==expected.GetProperty("ready").GetBoolean(),"M5 ready differs");
        Check(engine.ResourceAbilities(state).Any(a=>a.Id==state.Player.IdentityId)==expected.GetProperty("scientistAvailable").GetBoolean(),"M5 Scientist availability differs");
    }
    Compare(ev.GetProperty("initial"));
    state=Accept(state,new(CommandKind.Mulligan,state.Player.Id,CardIds:[state.Zones[Zone.Hand][ev.GetProperty("selectedHandIndex").GetInt32()]]));Compare(ev.GetProperty("afterMulligan"));
    var card=state.Zones[Zone.Hand].Single(id=>engine.Definition(state,id).Id=="01063");state=Accept(state,new(CommandKind.InitiatePlay,state.Player.Id,card));
    Check(state.Payment!.Cost==ev.GetProperty("pendingPayment").GetProperty("cost").GetInt32(),"M5 cost differs");
    state=Accept(state,new(CommandKind.PlayCard,state.Player.Id,card,CardIds:[state.Player.IdentityId]));Compare(ev.GetProperty("afterPayment"));
});
PlayerCardChecks.Register(engine,tests);
HulkChecks.Register(engine,tests);
CrossbonesChecks.Register(engine,tests);
AbsorbingManChecks.Register(engine,tests);
TaskmasterChecks.Register(engine,tests);
ZolaChecks.Register(engine,tests);
RedSkullChecks.Register(engine,tests);
HawkeyeChecks.Register(engine,tests);
SpiderWomanChecks.Register(engine,tests);
CampaignChecks.Register(engine,tests);
StatsChecks.Register(engine,tests);
KangChecks.Register(engine,tests);
MasterOfTimeChecks.Register(engine,tests);
AntManChecks.Register(engine,tests);
WaspChecks.Register(engine,tests);
QuicksilverChecks.Register(engine,tests);
ScarletWitchChecks.Register(engine,tests);
MultiplayerChecks.Register(engine,tests);
EncounterChecks.Register(engine,tests);
ValidationChecks.Register(engine,tests);
RefactorChecks.Register(engine,tests,root);
SheHulkChecks.Register(engine,tests);
AggressionChecks.Register(engine,tests);
SheHulkNemesisChecks.Register(engine,tests);
KlawChecks.Register(engine,tests);
CaptainMarvelChecks.Register(engine,tests);
LeadershipChecks.Register(engine,tests);
SandboxChecks.Register(engine,tests,root);
IronManChecks.Register(engine,tests);
BlackPantherChecks.Register(engine,tests);
CycleNineDecks.Register(engine,tests,root,"51","bp","black-panther-shuri","black-panther","justice");
CycleNineDecks.Register(engine,tests,root,"52","silk","silk","spider-man","protection");
CycleNineDecks.Register(engine,tests,root,"53","falcon","falcon","captain-marvel","leadership");
ShuriChecks.Register(engine,tests,root);
SilkChecks.Register(engine,tests);
FalconChecks.Register(engine,tests);
WinterSoldierChecks.Register(engine,tests);
TricksterChecks.Register(engine,tests);
CycleNineDecks.Register(engine,tests,root,"54","winter","winter-soldier","falcon","aggression");
UltronChecks.Register(engine,tests);
ExpertModularChecks.Register(engine,tests);
GreenGoblinChecks.Register(engine,tests);
CaptainAmericaChecks.Register(engine,tests);
MsMarvelChecks.Register(engine,tests);
ThorChecks.Register(engine,tests);
BlackWidowChecks.Register(engine,tests);
DoctorStrangeChecks.Register(engine,tests);
RulingsChecks.Register(engine,tests);
R7Checks.Register(engine,tests);
WreckingCrewChecks.Register(engine,tests);
DeckChecks.Register(engine,tests,root);
LiveCaseChecks.Register(engine,tests);
Q5Checks.Register(engine,tests);
DrangChecks.Register(engine,tests);
CollectorChecks.Register(engine,tests);
EscapeChecks.Register(engine,tests);
NebulaChecks.Register(engine,tests);
RonanChecks.Register(engine,tests);
GrootChecks.Register(engine,tests);
RocketChecks.Register(engine,tests);
GalaxyCampaignChecks.Register(engine,tests);
StarLordChecks.Register(engine,tests);
GamoraChecks.Register(engine,tests);
DraxChecks.Register(engine,tests);
VenomChecks.Register(engine,tests);
EbonyMawChecks.Register(engine,tests);
TowerDefenseChecks.Register(engine,tests);
ThanosChecks.Register(engine,tests);
HelaChecks.Register(engine,tests);
LokiChecks.Register(engine,tests);
SpectrumChecks.Register(engine,tests);
AdamWarlockChecks.Register(engine,tests,root);
MadTitanCampaignChecks.Register(engine,tests);
NebulaHeroChecks.Register(engine,tests);
WarMachineChecks.Register(engine,tests);
HoodChecks.Register(engine,tests);
CivilWarChecks.Register(engine,tests,root);
RegistrationChecks.Register(engine,tests);
ResistanceChecks.Register(engine,tests);
CivilWarInteractions.Register(engine,tests);
CivilWarReveals.Register(engine,tests);
CivilWarBranches.Register(engine,tests);
SynthezoidChecks.Register(engine,tests);
HulklingChecks.Register(engine,tests);
TigraChecks.Register(engine,tests);
ShieldFoundationChecks.Register(engine,tests,root);
MariaHillChecks.Register(engine,tests);
FurySuitChecks.Register(engine,tests,root);
WidowChecks.Register(engine,tests);
EmbassyChecks.Register(engine,tests);
CellChecks.Register(engine,tests);
ThunderboltChecks.Register(engine,tests);
ZemoChecks.Register(engine,tests);
ShieldScenarioChecks.Register(engine,tests);
StandardIIIChecks.Register(engine,tests);
BishopChecks.Register(engine,tests);
MagikChecks.Register(engine,tests);
UnusChecks.Register(engine,tests);
HorsemenChecks.Register(engine,tests);
ApocalypseChecks.Register(engine,tests);
DarkBeastChecks.Register(engine,tests);
NurChecks.Register(engine,tests);
MissionChecks.Register(engine,tests);
HoodModularChecks.Register(engine,tests);
ValkyrieChecks.Register(engine,tests);
VisionChecks.Register(engine,tests);
SandmanChecks.Register(engine,tests);
SabretoothChecks.Register(engine,tests);
WideawakeChecks.Register(engine,tests);
MasterMoldChecks.Register(engine,tests);
MansionAttackChecks.Register(engine,tests);
MagnetoChecks.Register(engine,tests);
ColossusChecks.Register(engine,tests);
CycleSixChecks.Register(engine,tests);
MojoManiaChecks.Register(engine,tests);
NextEvolutionChecks.Register(engine,tests);
CableChecks.Register(engine, tests);
DominoChecks.Register(engine, tests);
PsylockeChecks.Register(engine, tests);
AngelChecks.Register(engine, tests);
X23Checks.Register(engine, tests);
PoolChecks.Register(engine, tests);
DeadpoolChecks.Register(engine, tests);
MorlockChecks.Register(engine, tests);
EvolutionCampaignChecks.Register(engine, tests);
ShadowcatChecks.Register(engine,tests);
MutantGenesisCampaignChecks.Register(engine,tests);
VenomScenarioChecks.Register(engine,tests);
MysterioChecks.Register(engine,tests);
SinisterSixChecks.Register(engine,tests);
VenomGoblinChecks.Register(engine,tests);
GhostSpiderChecks.Register(engine,tests);
MilesMoralesChecks.Register(engine,tests);
MotivesCampaignChecks.Register(engine,tests);
AgencyCampaignChecks.Register(engine,tests);
NovaChecks.Register(engine,tests);
IronheartChecks.Register(engine,tests);
SpiderHamChecks.Register(engine,tests);
SpdrChecks.Register(engine,tests);
DeckResetChecks.Register(engine,tests);
OpenQuestionsChecks.Register(engine,tests);
IcemanChecks.Register(engine,tests);
JubileeChecks.Register(engine,tests);
NightcrawlerChecks.Register(engine,tests);
MagnetoHeroChecks.Register(engine,tests);
AuditChecks.Register(engine,tests);
R8Checks.Register(engine,tests);
PendingMovesChecks.Register(engine,tests);
DecklistChecks.Register(engine,tests,root);
if(Array.IndexOf(args,"--filter") is var filterIndex && filterIndex>=0)tests=tests.Where(t=>t.Name.Contains(args[filterIndex+1],StringComparison.OrdinalIgnoreCase)).ToList();
// --shard I/N: splits checks across N processes (either round-robin by default, or balanced LPT when --shard-timings is passed).
var shard=Array.IndexOf(args,"--shard") is var shardIndex&&shardIndex>=0&&args[shardIndex+1].Split('/') is [var part,var parts]?(Index:int.Parse(part),Count:int.Parse(parts)):(Index:0,Count:1);
if(shard.Count<1||shard.Index<0||shard.Index>=shard.Count)throw new ArgumentException("--shard I/N needs 0 <= I < N");
var timingsPath=Array.IndexOf(args,"--shard-timings") is var timingsIndex&&timingsIndex>=0&&timingsIndex+1<args.Length?args[timingsIndex+1]:null;
var indexedTests=tests.Select((t,idx)=>(Index:idx,t.Name,t.Run)).ToList();
if(shard.Count>1)
{
    var timings=new Dictionary<string,double>(StringComparer.Ordinal);
    if(timingsPath is not null&&File.Exists(timingsPath))
    {
        using var doc=System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(timingsPath));
        if(doc.RootElement.ValueKind==System.Text.Json.JsonValueKind.Object)
        {
            if(doc.RootElement.TryGetProperty("checks",out var checksEl)&&checksEl.ValueKind==System.Text.Json.JsonValueKind.Array)
            {
                foreach(var c in checksEl.EnumerateArray())
                    if(c.TryGetProperty("name",out var n)&&c.TryGetProperty("seconds",out var s)&&n.GetString() is {} key)
                        timings[key]=Math.Max(0.01,s.GetDouble());
            }
            else
            {
                foreach(var prop in doc.RootElement.EnumerateObject())
                    if(prop.Value.ValueKind==System.Text.Json.JsonValueKind.Number)
                        timings[prop.Name]=Math.Max(0.01,prop.Value.GetDouble());
            }
        }
    }
    if(timings.Count>0)
    {
        var load=new double[shard.Count];
        var bucket=new int[indexedTests.Count];
        foreach(var item in indexedTests.OrderByDescending(x=>timings.GetValueOrDefault(x.Name,0.05)).ThenBy(x=>x.Index))
        {
            var best=0;
            for(var sIdx=1;sIdx<shard.Count;sIdx++)if(load[sIdx]<load[best])best=sIdx;
            load[best]+=timings.GetValueOrDefault(item.Name,0.05);
            bucket[item.Index]=best;
        }
        indexedTests=indexedTests.Where(x=>bucket[x.Index]==shard.Index).ToList();
    }
    else
    {
        indexedTests=indexedTests.Where((_,i)=>i%shard.Count==shard.Index).ToList();
    }
}
var failed=0;
var results=new List<object>();
foreach(var (idx,name,run) in indexedTests){var clock=System.Diagnostics.Stopwatch.StartNew();try{await run();results.Add(new{index=idx,name,passed=true,seconds=Math.Round(clock.Elapsed.TotalSeconds,2)});Console.WriteLine("PASS "+name);}catch(Exception error){failed++;results.Add(new{index=idx,name,passed=false,seconds=Math.Round(clock.Elapsed.TotalSeconds,2)});Console.Error.WriteLine("FAIL "+name+"\n"+error);}}
Console.WriteLine($"{indexedTests.Count-failed}/{indexedTests.Count} engine checks passed");
if(failed>0)Environment.ExitCode=1;

var sample=WithCard("01084");
Console.WriteLine($"Nick Fury sample seed: {sample.State.Seed}");
if(args.Contains("--report")){Directory.CreateDirectory(evidenceDirectory);}
if(args.Contains("--report")) File.WriteAllText(Path.Combine(evidenceDirectory,(Environment.GetEnvironmentVariable("MC_EVIDENCE_MILESTONE")??"M6").ToLowerInvariant()+"-engine-tests"+(shard.Count>1?$"-shard{shard.Index}of{shard.Count}":"")+".json"),System.Text.Json.JsonSerializer.Serialize(new{checkedAtUtc=DateTime.UtcNow,checks=results,passed=failed==0,sampleSeed=sample.State.Seed,contentFingerprint=engine.Catalog.Fingerprint},new System.Text.Json.JsonSerializerOptions{WriteIndented=true})+"\n");
