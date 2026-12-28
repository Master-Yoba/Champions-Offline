using Dto = MarvelChampions.Web.Shared.Contracts;
using System.Text.Json;
using MarvelChampions.Local.Engine;
using MarvelChampions.Local.Compatibility;
using PinnedSnapshot = MarvelChampions.Web.Shared.Models.GameStateSnapshot;
var root = args.Length>0?args[0]:Directory.GetCurrentDirectory();
System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(Path.Combine(root,"vendor/client/client-ab4d4c34a009b9b3/_framework/MarvelChampions.Web.Shared.wal9x781dg.dll")));
var engine=new GameEngine(new Catalog(root));var projection=new EngineProjection(engine);var state=engine.Create("contract-game",2);
if(args.Length==3 && args[1]=="--cycle-eight-fixtures") { await CycleEightFixtures.Write(engine,args[2]); return; }
if(args.Length==3 && args[1]=="--response-fixture") { await ResponseFixture.Write(engine,args[2]); return; }
int snapshots=0;
ProjectionChecks.Run(engine, projection);
await ProjectionChecks.Bots(engine, projection, root);
// The interrupt selector prints option text verbatim: no card markup or icon tokens.
void PlainOptions(JsonElement wire){if(wire.TryGetProperty("pendingDecision",out var d)&&d.ValueKind==JsonValueKind.Object&&d.TryGetProperty("interruptOptions",out var options)&&options.ValueKind==JsonValueKind.Array)
    foreach(var o in options.EnumerateArray())foreach(var key in new[]{"description","abilityText"})if(o.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String&&System.Text.RegularExpressions.Regex.IsMatch(v.GetString()!,@"<[a-z/]|\[[a-z_]+\]|\[\["))throw new Exception("Markup in interrupt option "+key+": "+v.GetString());}
JsonElement Check(){var wire=projection.Snapshot(state);PlainOptions(wire);var decoded=wire.Deserialize<PinnedSnapshot>(new JsonSerializerOptions(JsonSerializerDefaults.Web))??throw new Exception("Missing pinned snapshot");snapshots++;return JsonSerializer.SerializeToElement(decoded,new JsonSerializerOptions(JsonSerializerDefaults.Web));}
void Apply(Command c){var r=engine.Apply(state,c);if(!r.Accepted)throw new Exception(r.Error);state=r.State;Check();}
Check();Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
var nick=state.Zones[Zone.Hand].Single(id=>engine.Definition(state,id).Id=="01084");
Apply(new(CommandKind.InitiatePlay,state.Player.Id,nick));
Apply(new(CommandKind.PlayCard,state.Player.Id,nick,CardIds:state.Zones[Zone.Hand].Where(id=>id!=nick).ToList()));
var d=state.Decision!;Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:d.Id,ChoiceId:d.Options.Single(o=>o.Value=="damage").Id));
d=state.Decision!;Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:d.Id,ChoiceId:d.Options[0].Id));
Apply(new(CommandKind.ChangeForm,state.Player.Id));Apply(new(CommandKind.Attack,state.Player.Id,TargetId:state.Villain.CardId));
Console.WriteLine("Pinned shared DTO deserialization passed for computed setup/payment/nested decisions/actions.");

void Assert(bool value,string description){if(!value)throw new Exception(description);}
string Put(string code,Zone zone){var id=state.Cards.Values.First(c=>c.DefinitionId==code&&c.Zone is Zone.PlayerDeck or Zone.Hand or Zone.EncounterDeck).Id;Operations.Move(state,id,zone);return id;}
void Reset(params string[] hand){state=engine.Create("contract-m5",2);Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));foreach(var id in state.Zones[Zone.Hand].ToArray())Operations.Move(state,id,Zone.PlayerDeck);foreach(var code in hand)Put(code,Zone.Hand);}
JsonElement Player(JsonElement wire)=>wire.GetProperty("players").EnumerateObject().Single().Value;
// A defense ability leaves an optional basic defense in the pinned client.
{
    state = engine.CreateSandbox("contract-defense", new("defense", "hulkling", "",
        new("hulkling", "rhino"), Hand: ["56050"], Form: "hero"));
    var cuts = state.Zones[Zone.Hand].Single();
    state.Queue.Add(new(EffectKind.Activate, state.Villain.CardId, Detail: "attack-noboost"));
    state.Acknowledgment = new(Operations.NextId(state), "Test", "Attack", []);
    Apply(new(CommandKind.Acknowledge, state.Player.Id, DecisionId: state.Acknowledgment.Id));
    Apply(new(CommandKind.Interrupt, state.Player.Id, cuts, DecisionId: state.Window!.Id));
    state = engine.Restore(engine.Checkpoint(state));
    var defense = Check().GetProperty("pendingDecision");
    Assert(defense.GetProperty("attackAlreadyDefended").GetBoolean() &&
        !defense.GetProperty("defenderSelected").GetBoolean() &&
        defense.GetProperty("options").EnumerateArray().Select(o => o.GetProperty("id").GetString())
            .SequenceEqual(["identity", "no_defend"]), "Optional basic defense lost in pinned DTO");
}
// C17.1 uses the ordinary hand, payment, player choice and shared scheme DTOs.
{
    Reset();
    string AddScheme(string code)
    {
        var id = Operations.NextId(state);
        state.Cards[id] = new(id, code, state.Player.Id, Zone.Hand);
        state.Zones[Zone.Hand].Add(id);
        return id;
    }
    var purge = AddScheme("40006");
    var handCard = Player(Check()).GetProperty("hand")[0];
    Assert(handCard.GetProperty("type").GetString() == "PlayerSideScheme" &&
        handCard.GetProperty("maxPerDeck").GetInt32() == 1 && handCard.GetProperty("baseThreat").GetInt32() == 5,
        "Player side scheme hand fields lost");
    Apply(new(CommandKind.PlayCard, state.Player.Id, purge, CardIds: []));
    var shared = Check().GetProperty("sideSchemes")[0];
    Assert(shared.GetProperty("uniqueId").GetString() == purge && shared.GetProperty("threat").GetInt32() == 5,
        "Shared scheme ID or starting threat lost");
    var guards = AddScheme("40054");
    Apply(new(CommandKind.PlayCard, state.Player.Id, guards, CardIds: []));
    state = engine.Restore(engine.Checkpoint(state));
    var overflow = Check().GetProperty("pendingDecision");
    Assert(overflow.GetProperty("ownerPlayerNumber").GetInt32() == 1 &&
        state.Decision is { AllowPass: false, Options.Count: 2 }, "Scheme limit choice lost");
    var pending = state.Decision!;
    Apply(new(CommandKind.Choose, state.Player.Id, DecisionId: pending.Id,
        ChoiceId: pending.Options.Single(o => o.Value == purge).Id));
    Assert(Check().GetProperty("sideSchemes")[0].GetProperty("uniqueId").GetString() == guards &&
        Check().GetProperty("victoryDisplayCount").GetInt32() == 0, "Excess scheme granted Victory");

    state = engine.Create("contract-recovery", 7, setup: engine.Catalog.FirstSetup((identity, _) => identity == "domino", "rhino")!);
    Apply(new(CommandKind.Mulligan, state.Player.Id, CardIds: []));
    state.Player.Health = 1;
    var field = Put("40049", Zone.Upgrades);
    Apply(new(CommandKind.Recover, state.Player.Id));
    state = engine.Restore(engine.Checkpoint(state));
    var recovery = Check().GetProperty("pendingDecision");
    Assert(recovery.GetProperty("prompt").GetString()!.Contains("recovers") &&
        recovery.GetProperty("interruptOptions")[0].GetProperty("sourceCardUniqueId").GetString() == field,
        "Recovery interrupt must identify the basic power and Probability Field");
    Apply(new(CommandKind.Interrupt, state.Player.Id, field, DecisionId: state.Window!.Id));
}
Reset("01008");var heli=Put("01092",Zone.Supports);Apply(new(CommandKind.UseAbility,state.Player.Id,heli,AbilityIndex:0));
var shooter=state.Zones[Zone.Hand][0];Apply(new(CommandKind.InitiatePlay,state.Player.Id,shooter));
Assert(Check().GetProperty("pendingCardPayment").GetProperty("currentCost").GetInt32()==0,"Discount cost lost in pinned DTO");
Apply(new(CommandKind.PlayCard,state.Player.Id,shooter,CardIds:[]));Apply(new(CommandKind.ChangeForm,state.Player.Id));
var resource=Player(Check()).GetProperty("availableResourceAbilities").EnumerateArray().Single(a=>a.GetProperty("sourceCardName").GetString()=="Web-Shooter");
Assert(resource.GetProperty("available").GetBoolean()&&resource.GetProperty("usesRemaining").GetInt32()==3,"Resource ability fields lost");
var tenacity=Put("01093",Zone.Upgrades);Put("01090",Zone.Hand);Operations.Exhaust(state,state.Player.IdentityId);Apply(new(CommandKind.UseAbility,state.Player.Id,tenacity));
Assert(Check().GetProperty("pendingCardPayment").GetProperty("requirement")[0].GetString()=="Physical","Physical payment requirement lost");
Apply(new(CommandKind.CancelPayment,state.Player.Id));
var minion=Put("01110",Zone.Minions);var tracer=Put("01007",Zone.Upgrades);state.Cards[tracer].AttachedTo=minion;
var side=Put("01108",Zone.SideSchemes);state.Cards[side].Counters["threat"]=3;
var wire=Check();Assert(wire.GetProperty("minions")[0].GetProperty("attachments")[0].GetProperty("cardId").GetString()=="01007","Minion attachment lost");
Assert(wire.GetProperty("sideSchemes")[0].GetProperty("crisis").GetBoolean(),"Side-scheme crisis lost");
var hazard=Put("01107",Zone.SideSchemes);state.Cards[hazard].Counters["threat"]=3;Assert(!Check().GetProperty("sideSchemes").EnumerateArray().Single(c=>c.GetProperty("uniqueId").GetString()==hazard).GetProperty("assault").GetBoolean(),"Observed Breakin and Takin DTO flag differs");Assert(engine.Definition(state,hazard).Hazard==1,"Printed hazard effect must remain independent of the observed DTO flag");
Reset("01002","01088");var cat=state.Zones[Zone.Hand].Single(id=>engine.Definition(state,id).Id=="01002");
Apply(new(CommandKind.InitiatePlay,state.Player.Id,cat));Apply(new(CommandKind.PlayCard,state.Player.Id,cat,CardIds:state.Zones[Zone.Hand].Where(id=>id!=cat).ToList()));
var catWire=Check();Assert(catWire.GetProperty("pendingDecision").ValueKind==JsonValueKind.Null,"Black Cat used the villain-step component");
Assert(catWire.GetProperty("pendingAcknowledgment").GetProperty("acknowledgmentType").GetString()=="EncounterDiscard","Black Cat acknowledgment discriminator lost");
Assert(catWire.GetProperty("pendingAcknowledgment").GetProperty("cards").GetArrayLength()==2,"Black Cat discarded art lost in frozen DTO");
Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment!.Id));
foreach(var code in new[]{"01003","01004","01061","01085"})
{
    Reset(code,"01088");Apply(new(CommandKind.ChangeForm,state.Player.Id));
    if(code=="01003"){
        state=engine.BeginAttack(state,state.Villain.CardId,3);var choice=state.Decision!;
        Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:choice.Id,ChoiceId:choice.Options.Single(o=>o.Value=="pass").Id));
    }
    else if(code=="01004")state=engine.BeginTreachery(state,state.Zones[Zone.EncounterDeck].First(id=>engine.Definition(state,id).Type=="treachery"),[]);
    else if(code=="01061")state=engine.BeginThreat(state,state.MainScheme.CardId,3);
    else state=engine.BeginScheme(state,3);
    var window=state.Window!;var decision=Check().GetProperty("pendingDecision");
    Assert(decision.GetProperty("decisionType").GetString()=="InterruptSelection","Interrupt prompt discriminator wrong");
    var option=decision.GetProperty("interruptOptions")[0];var card=state.Zones[Zone.Hand].Single(id=>engine.Definition(state,id).Id==code);
    Assert(option.GetProperty("interruptId").GetString()==window.Id+":"+card&&option.GetProperty("sourceCardUniqueId").GetString()==card,"Interrupt ID/source lost");
    Apply(new(CommandKind.Interrupt,state.Player.Id,card,CardIds:code=="01004"?[state.Zones[Zone.Hand].Single(id=>engine.Definition(state,id).Id=="01088")]:[],DecisionId:window.Id));
}
Reset("01088");Apply(new(CommandKind.EndTurn,state.Player.Id));Assert(Check().GetProperty("currentPhase").GetString()=="Discard Phase","Discard phase lost");Apply(new(CommandKind.ConfirmDiscard,state.Player.Id));
Assert(Check().GetProperty("availableActions").GetArrayLength()==0,"Villain boundary exposed player action");
Console.WriteLine($"M5 pinned shared DTO contract checks passed ({snapshots} snapshots): abilities, discounts, physical payment, attachments, side schemes, all four interrupts and discard boundary.");
await ProjectionChecks.Playback(engine,projection,state);
var m6Start=snapshots;
void SettleProjected(){for(var i=0;i<150&&state.Phase!=Phase.GameOver;i++){
    var projected=Check();
    if(state.Acknowledgment is {} ack){var pause=projected.GetProperty("pendingDecision");Assert(projected.GetProperty("pendingAcknowledgment").ValueKind==JsonValueKind.Null,"Unexpected generic acknowledgment");Assert(pause.GetProperty("decisionId").GetString()==(state.Activation is {Attack:true}&&ack.Kind=="BoostReveal"?state.Activation.Id:ack.Id),"Continuation identity lost");if(ack.Kind=="BoostReveal"){Assert(projected.GetProperty("revealedBoostCards")[0].GetProperty("boostIcons").GetInt32()==engine.Definition(state,state.Zones[Zone.Boost][0]).Boost,"Boost icons lost");}Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:ack.Id));}
    else if(state.Decision is {} choice)Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:choice.Id,ChoiceId:choice.Options.FirstOrDefault(o=>o.Value=="pass")?.Id??choice.Options[0].Id));
    else if(state.Activation?.AwaitingDefender==true){Assert(projected.GetProperty("pendingDecision").GetProperty("decisionType").GetString()=="DefendDecision","Defender prompt lost");Apply(new(CommandKind.Defend,state.Player.Id,TargetId:"none",DecisionId:state.Activation.Id));}
    else if(state.Window is {} w)Apply(new(CommandKind.Interrupt,state.Player.Id,DecisionId:w.Id));
    else return;
}}
Reset();Apply(new(CommandKind.ChangeForm,state.Player.Id));state=engine.ActivateEnemy(state,state.Villain.CardId,true);SettleProjected();
void CheckReveal(string id,string code){
    // The frozen encounter DTO consumes CardType, unlike the generic card/boost DTOs' Type.
    var revealed=projection.Snapshot(state).Deserialize<PinnedSnapshot>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!.PendingDecision!.RevealedEncounterCards.Single();
    var expectedType=engine.Definition(state,id).Type=="side_scheme"?"SideScheme":char.ToUpperInvariant(engine.Definition(state,id).Type[0])+engine.Definition(state,id).Type[1..];
    Assert(revealed.CardType==expectedType,"Encounter reveal lost its card type/orientation: "+code);
}
foreach(var code in engine.Catalog.EncounterDeck.Keys.Concat(engine.Catalog.Nemesis.Keys).Distinct()){
    Reset();state.Player.MaxHealth=state.Player.Health=100;state.MainScheme.Limit=100;
    var id=state.Cards.Values.First(c=>c.DefinitionId==code).Id;state=engine.RevealEncounter(state,id);
    CheckReveal(id,code);
    SettleProjected();
}
Reset();Apply(new(CommandKind.ChangeForm,state.Player.Id));state.Villain.Health=1;Apply(new(CommandKind.Attack,state.Player.Id,TargetId:state.Villain.CardId));SettleProjected();
Operations.Ready(state,state.Player.IdentityId);state.Villain.Health=1;Apply(new(CommandKind.Attack,state.Player.Id,TargetId:state.Villain.CardId));
Assert(Check().GetProperty("result").GetString()=="Victory","Victory result lost");
Console.WriteLine($"M6 frozen DTO checks passed: {snapshots-m6Start} additional snapshots ({snapshots} total).");

Reset();var advance=state.Cards.Values.First(c=>c.DefinitionId=="01186"&&c.Zone==Zone.EncounterDeck).Id;
state=engine.RevealEncounter(state,advance);Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment!.Id));
var summary=Check().GetProperty("pendingDecision");Assert(summary.GetProperty("villainPhaseStepType").GetString()=="EncounterCardRevealed"&&summary.GetProperty("villainPhaseBoostCards").GetArrayLength()==1&&summary.GetProperty("revealedEncounterCards").GetArrayLength()==0,"Advance summary boost lost in pinned DTO");
Reset("01092");Apply(new(CommandKind.ChangeForm,state.Player.Id));var shadows=state.Cards.Values.Single(c=>c.DefinitionId=="01190").Id;
state=engine.RevealEncounter(state,shadows);Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment!.Id));
var tucked=Check().GetProperty("sideSchemes")[0].GetProperty("attachedCards")[0];Assert(tucked.GetProperty("type").GetString()=="Tucked"&&tucked.GetProperty("cardId").GetString()=="01092","Captured physical card missing from pinned side-scheme attachment");
// C3a client contracts, including a restore at every new payment/choice/window boundary.
state=engine.Create("contract-c3a",7,setup:new("captain-marvel","captain-marvel-leadership-core","rhino","standard",["bomb_scare"]));
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
foreach(var id in state.Zones[Zone.Hand].ToArray())Operations.Move(state,id,Zone.PlayerDeck);
var commander=Check().GetProperty("availableActions").EnumerateArray().Single(a=>a.GetProperty("sourceCardId").GetString()==state.Cards[state.Player.IdentityId].DefinitionId&&a.GetProperty("actionType").GetString()=="UseAbility");
Assert(commander.GetProperty("abilityIndex").GetInt32()==0,"Identity action index missing");
Apply(new(CommandKind.UseAbility,state.Player.Id,state.Player.IdentityId,AbilityIndex:0));
Apply(new(CommandKind.ChangeForm,state.Player.Id));state.Player.Health--;
var absorption=Put("01014",Zone.Hand);Apply(new(CommandKind.UseAbility,state.Player.Id,state.Player.IdentityId));
state=engine.Restore(engine.Checkpoint(state));Assert(Check().GetProperty("pendingCardPayment").GetProperty("requirement")[0].GetString()=="Energy","Rechannel requirement");
Apply(new(CommandKind.CancelPayment,state.Player.Id));
var channel=Put("01018",Zone.Upgrades);state.Cards[channel].Counters["energy"]=1;
var actions=Check().GetProperty("availableActions").EnumerateArray().Where(a=>a.GetProperty("sourceCardId").GetString()==channel).ToArray();
Assert(actions.Select(a=>a.GetProperty("abilityIndex").GetInt32()).SequenceEqual([0,1]),"Two Energy Channel actions");
Apply(new(CommandKind.UseAbility,state.Player.Id,channel,AbilityIndex:0));state=engine.Restore(engine.Checkpoint(state));
var variable=Check().GetProperty("pendingCardPayment");Assert(variable.GetProperty("variableCost").GetBoolean()&&variable.GetProperty("canOverpay").GetBoolean(),"Variable payment flags");
Apply(new(CommandKind.PlayCard,state.Player.Id,channel,CardIds:[absorption]));
var channelDto=Player(Check()).GetProperty("upgrades").EnumerateArray().Single(c=>c.GetProperty("uniqueId").GetString()==channel);
Assert(channelDto.GetProperty("tokens")[0].GetProperty("type").GetString()=="Energy"&&channelDto.GetProperty("tokens")[0].GetProperty("count").GetInt32()==4,"Energy token fields");
var flight=Put("01017",Zone.Upgrades);Put("01016",Zone.Upgrades);
Assert(projection.Card(state,state.Player.IdentityId)["traits"]!.AsArray().Any(t=>t!.GetValue<string>()=="Aerial")&&Player(Check()).GetProperty("defense").GetInt32()==3,"Gained trait and derived defense");
state=engine.BeginAttack(state,state.Villain.CardId,4);state=engine.Restore(engine.Checkpoint(state));
var cosmic=Check().GetProperty("pendingDecision").GetProperty("interruptOptions").EnumerateArray().Single(o=>o.GetProperty("sourceCardUniqueId").GetString()==flight);
Assert(cosmic.GetProperty("sourceLocation").GetString()=="play"&&cosmic.GetProperty("isFree").GetBoolean(),"Cosmic Flight play-area interrupt");
Apply(new(CommandKind.Interrupt,state.Player.Id,flight,DecisionId:state.Window!.Id));
var hawkeye=Put("01066",Zone.Allies);state.Cards[hawkeye].Counters["arrow"]=4;
var inspired=Put("01074",Zone.Upgrades);state.Cards[inspired].AttachedTo=hawkeye;
var hawkDto=Player(Check()).GetProperty("allies").EnumerateArray().Single(c=>c.GetProperty("uniqueId").GetString()==hawkeye);
Assert(hawkDto.GetProperty("tokens")[0].GetProperty("type").GetString()=="Arrow"&&hawkDto.GetProperty("attack").GetInt32()==2&&hawkDto.GetProperty("thwart").GetInt32()==2&&hawkDto.GetProperty("attachedCards")[0].GetProperty("cardId").GetString()=="01074","Ally counters, stats, attachment");
var maria=Put("01067",Zone.PlayerDiscard);var power=Put("01072",Zone.Hand);var call=Put("01071",Zone.Hand);
Apply(new(CommandKind.InitiatePlay,state.Player.Id,call));Apply(new(CommandKind.PlayCard,state.Player.Id,call,CardIds:[]));state=engine.Restore(engine.Checkpoint(state));
var recruit=Check().GetProperty("pendingDecision").GetProperty("cardChoiceOptions").EnumerateArray().Single(o=>o.GetProperty("card").GetProperty("uniqueId").GetString()==maria);
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:recruit.GetProperty("choiceId").GetString()));state=engine.Restore(engine.Checkpoint(state));
Assert(Check().GetProperty("pendingCardPayment").GetProperty("cardUniqueId").GetString()==maria,"Payment names discarded ally");
Assert(Player(Check()).GetProperty("hand").EnumerateArray().Single(c=>c.GetProperty("uniqueId").GetString()==maria).GetProperty("isPhantom").GetBoolean(),"Recruitment phantom needed by HandPayment");
Apply(new(CommandKind.PlayCard,state.Player.Id,maria,CardIds:[power]));
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value=="draw").Id));
Console.WriteLine("C3a frozen DTO checks passed: identity and indexed actions, variable payments, counters, gained traits, prevention, attachments and recruitment.");
// C3b client contracts: Futurist's look-at-top choice, Pepper Potts' generated resources, hero hit points.
state=engine.Create("contract-c3b",5,setup:new("iron-man","iron-man-aggression-core","rhino","standard",["bomb_scare"]));
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
foreach(var id in state.Zones[Zone.Hand].ToArray())Operations.Move(state,id,Zone.PlayerDeck);
var looked=state.Zones[Zone.PlayerDeck].Take(3).ToList();
Apply(new(CommandKind.UseAbility,state.Player.Id,state.Player.IdentityId));state=engine.Restore(engine.Checkpoint(state));
var futurist=Check().GetProperty("pendingDecision").GetProperty("cardChoiceOptions").EnumerateArray().ToArray();
Assert(futurist.Select(o=>o.GetProperty("card").GetProperty("uniqueId").GetString()).SequenceEqual(looked),"Futurist shows the top 3 cards");
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:futurist[0].GetProperty("choiceId").GetString()));
var pepper=Put("01033",Zone.Supports);Put("01089",Zone.PlayerDiscard);
var generatedDto=Player(Check()).GetProperty("availableResourceAbilities").EnumerateArray().Single(a=>a.GetProperty("sourceCardUniqueId").GetString()==pepper);
Assert(generatedDto.GetProperty("resourceType").GetString()=="Mental"&&generatedDto.GetProperty("amount").GetInt32()==2&&generatedDto.GetProperty("available").GetBoolean(),"Pepper Potts generates 2 mental from Genius");
Apply(new(CommandKind.ChangeForm,state.Player.Id));var armor=Put("01036",Zone.Hand);
Apply(new(CommandKind.InitiatePlay,state.Player.Id,armor));Apply(new(CommandKind.PlayCard,state.Player.Id,armor,CardIds:[Put("01090",Zone.Hand)],ResourceAbilityIds:[pepper]));
Assert(Player(Check()).GetProperty("maxHealth").GetInt32()==15&&Player(Check()).GetProperty("health").GetInt32()==15,"Mark V Armor raises the hero's hit points");
Console.WriteLine("C3b frozen DTO checks passed: look-at-top choice, generated resources and hero hit points.");

// C3c: post-mulligan setup, Special ordering/targets and paid play-area reveal interrupts.
state=engine.Create("contract-c3c",5,setup:new("black-panther","black-panther-protection-core","rhino","standard",["bomb_scare"]));
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
var bpSetup=Check().GetProperty("pendingDecision");
Assert(bpSetup.GetProperty("cardChoiceOptions").EnumerateArray().Any(o=>o.GetProperty("card").ValueKind==JsonValueKind.Object),"Foresight shows searchable upgrade art");
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value=="done").Id));
Apply(new(CommandKind.ChangeForm,state.Player.Id));
foreach(var id in state.Zones[Zone.Hand].ToArray())Operations.Move(state,id,Zone.PlayerDeck);
var bpClaws=Put("01047",Zone.Upgrades);var bpGenius=Put("01048",Zone.Upgrades);state.MainScheme.Threat=4;
var bpForever=Put("01043a",Zone.Hand);var bpResource=Put("01044",Zone.Hand);
Apply(new(CommandKind.InitiatePlay,state.Player.Id,bpForever));Apply(new(CommandKind.PlayCard,state.Player.Id,bpForever,CardIds:[bpResource]));
Assert(Check().GetProperty("pendingDecision").GetProperty("cardChoiceOptions").GetArrayLength()==2,"Choose the order of two Specials");
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value==bpClaws).Id));
Assert(Check().GetProperty("pendingDecision").GetProperty("sourceCard").GetProperty("cardId").GetString()=="01047","Claws target precedes next Special");
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value==state.Villain.CardId).Id));
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value==bpGenius).Id));
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value==state.MainScheme.CardId).Id));
var bpWidow=Put("01075",Zone.Allies);var bpMental=Put("01089",Zone.Hand);var bpEncounter=Put("01101",Zone.EncounterDeck);
state=engine.RevealEncounter(state,bpEncounter);while(state.Acknowledgment is not null)Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment.Id));
var bpInterrupt=Check().GetProperty("pendingDecision").GetProperty("interruptOptions").EnumerateArray().Single(o=>o.GetProperty("sourceCardName").GetString()=="Black Widow");
Assert(bpInterrupt.GetProperty("cost").GetInt32()==1&&!bpInterrupt.GetProperty("isFree").GetBoolean()&&bpInterrupt.GetProperty("sourceLocation").GetString()=="play","Black Widow opens paid interrupt controls");
Apply(new(CommandKind.Interrupt,state.Player.Id,bpWidow,DecisionId:state.Window!.Id,CardIds:[bpMental]));
Assert(!state.Cards[bpWidow].Ready&&state.Zones[Zone.EncounterDiscard].Contains(bpEncounter),"Paid reveal cancellation exhausted Widow");
Console.WriteLine("C3c frozen DTO checks passed: setup search, ordered Specials and paid play-area cancellation.");

// C3d: preserve player-card privacy in every minion/target view and use existing environment DTOs.
state=engine.Create("c3d-contract",71,setup:new("spider-man","spider-man-justice-core","ultron","standard",["under_attack"]));
var droneId=state.Zones[Zone.Minions].Single();var droneOriginal=state.Cards[droneId].DefinitionId;
var droneWire=Check().GetProperty("minions")[0];
Assert(droneWire.GetProperty("minionId").GetString()=="facedown-minion"&&droneWire.GetProperty("name").GetString()=="Drone"&&droneWire.GetProperty("imageUrl").GetString()=="/images/player-card-back.svg","Minion exposes the underlying player card");
var droneCard=projection.Card(state,droneId);
Assert(droneCard["faceUp"]!.GetValue<bool>()==false&&droneCard["cardId"]!.GetValue<string>()=="facedown-minion"&&droneCard["resources"]!.AsArray().Count==0&&droneCard["text"]!.GetValue<string>()=="","Target card exposes underlying text/resources");
var env=Check().GetProperty("environments")[0];Assert(env.GetProperty("cardId").GetString()=="01140"&&env.GetProperty("type").GetString()=="Environment","Environment missing from frozen DTO");
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));Apply(new(CommandKind.ChangeForm,state.Player.Id));
foreach(var id in state.Zones[Zone.Hand].ToArray())Operations.Move(state,id,Zone.PlayerDeck);
var environmentUpgrade=Put("01142",Zone.Attachments);state.Cards[environmentUpgrade].AttachedTo=state.Zones[Zone.Environments].Single();
var payEnergy=Put("01088",Zone.Hand);var payMental=Put("01089",Zone.Hand);var payPhysical=Put("01090",Zone.Hand);
var environmentWire=Check().GetProperty("environments")[0];Assert(environmentWire.GetProperty("attachedCards")[0].GetProperty("uniqueId").GetString()==environmentUpgrade,"Environment attachment is not nested");
Assert(Check().GetProperty("minions")[0].GetProperty("maxHealth").GetInt32()==2,"Drone modifiers missing");
Apply(new(CommandKind.UseAbility,state.Player.Id,environmentUpgrade));state=engine.Restore(engine.Checkpoint(state));
Assert(Check().GetProperty("pendingCardPayment").GetProperty("requirement").GetArrayLength()==3,"Environment attachment payment lost symbol requirements");
Apply(new(CommandKind.CancelPayment,state.Player.Id));
Apply(new(CommandKind.UseAbility,state.Player.Id,environmentUpgrade));Apply(new(CommandKind.PlayCard,state.Player.Id,environmentUpgrade,CardIds:[payEnergy,payMental,payPhysical]));
Assert(Check().GetProperty("environments")[0].GetProperty("attachedCards").GetArrayLength()==0,"Paid attachment remained displayed");
var attack=projection.Snapshot(state).GetProperty("availableActions").EnumerateArray().Single(a=>a.GetProperty("actionType").GetString()=="Attack");
Assert(attack.GetProperty("targetOptions").EnumerateArray().Single(t=>t.GetProperty("targetId").GetString()==droneId).GetProperty("name").GetString()=="Drone","Attack target exposes card identity");
Apply(new(CommandKind.Attack,state.Player.Id,TargetId:droneId));
Assert(projection.Card(state,droneId)["cardId"]!.GetValue<string>()==droneOriginal&&state.Cards[droneId].FacedownSourceId is null,"Defeated Drone did not restore physical card view");
state=engine.BeginThreat(state,state.MainScheme.CardId,3);SettleProjected();
Assert(Check().GetProperty("mainSchemes")[0].GetProperty("stage").GetInt32()==2&&Check().GetProperty("mainSchemes")[0].GetProperty("totalStages").GetInt32()==3,"Three-stage scheme progression lost");
state=engine.BeginThreat(state,state.MainScheme.CardId,10);SettleProjected();state.MainScheme.Threat=1;
var finalScheme=Check().GetProperty("mainSchemes")[0];Assert(finalScheme.GetProperty("isFinalStage").GetBoolean()&&!finalScheme.GetProperty("canThwart").GetBoolean(),"Protected final scheme incorrectly offers thwart");
Console.WriteLine("C3d frozen DTO checks passed: facedown privacy, environments, attachment payment and main-scheme stages.");

// C3e: use the existing card choice and minion attachment DTOs at the tied-host pause.
state=engine.CreateSandbox("c3e-contract",new("c3e","C3e","",new("spider-man","rhino",["the_doomsday_chair"],"expert"),Hand:[],Minions:["01182","01182"]));
Assert(Check().GetProperty("villain").GetProperty("stage").GetInt32()==2,"Expert starts at stage II");
var bio=Put("01185",Zone.EncounterDeck);state=engine.RevealEncounter(state,bio);
while(state.Decision is null){if(state.Acknowledgment is {} ack)Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:ack.Id));else throw new Exception("Missing attachment choice");}
state=engine.Restore(engine.Checkpoint(state));var bioChoice=Check().GetProperty("pendingDecision");
Assert(bioChoice.GetProperty("decisionType").GetString()=="CardChoice"&&bioChoice.GetProperty("cardChoiceOptions").GetArrayLength()==2,"Tied minions use frozen CardChoice");
Assert(bioChoice.GetProperty("cardChoiceOptions").EnumerateArray().All(o=>o.GetProperty("card").GetProperty("cardId").GetString()=="01182"),"Host choices show minion art");
var bioHost=state.Decision!.Options[1].Value;
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision.Id,ChoiceId:state.Decision.Options[1].Id));
Assert(Check().GetProperty("minions").EnumerateArray().Single(m=>m.GetProperty("uniqueId").GetString()==bioHost).GetProperty("attachments")[0].GetProperty("cardId").GetString()=="01185","Chosen minion displays attachment");
state=engine.CreateSandbox("c3e-stage-contract",new("c3e-stage","C3e stage","",new("spider-man","rhino",["bomb_scare"],"expert"),VillainStage:2));
Assert(Check().GetProperty("villain").GetProperty("stage").GetInt32()==3&&Check().GetProperty("villain").GetProperty("toughCount").GetInt32()==1,"Expert final stage displays III and Tough");
Console.WriteLine("C3e frozen DTO checks passed: Expert stage, restored tied-host choices and minion attachments.");

async Task BoardFixture(int index)
{
    if (Environment.GetEnvironmentVariable("MC_MISSION_FIXTURE") is not {} directory) return;
    var id=$"c1900000-0000-4000-8000-{index:D12}";
    using var store=new LocalSaveStore(directory);
    var copy=engine.Restore(engine.Checkpoint(state));
    copy.GameId=id;
    await store.WriteAsync(new SavedGame(id,"local",new SessionCheckpoint(engine.Checkpoint(copy),[],DateTime.UtcNow)));
}
state=engine.Create("c19-horsemen",2,setup:GameSetup.Default with {Scenario="four-horsemen",Modules=["dystopian_nightmare","hounds"]});
foreach(var horseman in state.Villains)
{
    state.ActiveVillain=state.Villains.IndexOf(horseman);
    var horsemen=Check();
    var active=horsemen.GetProperty("additionalVillains").EnumerateArray().Append(horsemen.GetProperty("villain"))
        .Single(v=>v.GetProperty("isActiveVillain").GetBoolean());
    Assert(active.GetProperty("uniqueId").GetString()==horseman.CardId,"C19.5 active counter");
}
state.ActiveVillain=state.Villains.FindIndex(v=>v.Order==state.Villains.Min(v=>v.Order));
await BoardFixture(5);
state=engine.Create("c19-apocalypse",2,setup:GameSetup.Default with {Scenario="apocalypse",Modules=["dark_riders","infinites"]});
var worthy=state.Cards.Values.Single(c=>c.DefinitionId=="45105b").Id;
Operations.Move(state,worthy,Zone.Attachments);
state.Cards[worthy].AttachedTo=state.Villain.CardId;
Assert(Check().GetProperty("villain").GetProperty("attachments").EnumerateArray().Any(a=>a.GetProperty("cardId").GetString()=="45105b"),"C19.6 No Longer Worthy");
await BoardFixture(6);
state=engine.Create("c19-settings",2,setup:GameSetup.Default with {Scenario="dark-beast",Modules=["dystopian_nightmare"]});
int settingIndex=70;
foreach(var code in new[]{"45127","45133","45139"})
{
    var old=state.Zones[Zone.Environments].Single(c=>engine.HasTrait(state,c,"Setting"));
    Operations.Move(state,old,Zone.SetAside);
    Operations.Move(state,state.Cards.Values.Single(c=>c.DefinitionId==code).Id,Zone.Environments);
    Assert(Check().GetProperty("environments").EnumerateArray().Single().GetProperty("cardId").GetString()==code,"C19.7 setting");
    await BoardFixture(++settingIndex);
}
state=engine.Create("c19-forms",2,setup:GameSetup.Default with {Scenario="en-sabah-nur",Modules=["celestial_tech","clan_akkaba"]});
var formId=state.Villain.CardId;
foreach(var (face,keyword,formAttack,formScheme) in new[]{("45184a","Overkill",2,1),("45184b","Retaliate 1",1,2),("45184c","Stalwart",2,2)})
{
    state.Cards[formId]=state.Cards[formId] with {DefinitionId=face};
    state=engine.Restore(engine.Checkpoint(state));
    await BoardFixture(81+face[^1]-'a');
    var formDto=Check().GetProperty("villain");
    Assert(formDto.GetProperty("uniqueId").GetString()==formId && formDto.GetProperty("stage").GetInt32()==1 &&
        formDto.GetProperty("imageUrl").GetString()!.Contains(face) && formDto.GetProperty("health").GetInt32()==16 &&
        formDto.GetProperty("attack").GetInt32()==formAttack && formDto.GetProperty("scheme").GetInt32()==formScheme &&
        formDto.GetProperty("activeKeywords").EnumerateArray().Any(k=>k.GetString()==keyword),"C19.8 "+face);
}

state=engine.Create("c19-mission",3,setup:GameSetup.Default with {Scenario="unus",Modules=["dystopian_nightmare"],
    Campaign=new("age-of-apocalypse",1,Steps:["45167a","45179a"])});
var missionSnapshot=Check().GetProperty("mission");
Assert(missionSnapshot.GetProperty("enemies")[0].GetProperty("isOverseer").GetBoolean() &&
    missionSnapshot.GetProperty("attemptCounters").GetInt32()==0 && missionSnapshot.GetProperty("maxAttempts").GetInt32()==4 &&
    missionSnapshot.GetProperty("schemeId").GetString()==state.Mission!.Scheme,"C19.9 initial mission");
var missionAlly=Put("01084",Zone.Mission);
state=engine.Restore(engine.Checkpoint(state));
var allyRow=Check().GetProperty("mission").GetProperty("allies")[0];
Assert(allyRow.GetProperty("uniqueId").GetString()==missionAlly && allyRow.GetProperty("ownerSeat").GetInt32()==1 &&
    allyRow.GetProperty("icons").GetArrayLength()>0 && allyRow.GetProperty("health").GetInt32()==3,"C19.9 ally after reload");

if (Environment.GetEnvironmentVariable("MC_MISSION_FIXTURE") is {} fixtureDirectory)
{
    state=engine.Create("c1900000-0000-4000-8000-000000000009",5,setup:state.Setup);
    Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options[0].Id));
    Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
    Put("01084",Zone.Mission);
    var missionTop=Put("01062",Zone.PlayerDeck);
    state.Zones[Zone.PlayerDeck].Remove(missionTop);
    state.Zones[Zone.PlayerDeck].Insert(0,missionTop);
    var beforeAttempt=engine.Checkpoint(state);
    Apply(new(CommandKind.UseAbility,state.Player.Id,state.Mission!.Team));
    Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,
        ChoiceId:state.Decision.Options.Single(x=>x.Value=="attempt").Id));
    Assert(state.Decision!=null && state.Mission!.Discards.Count==1,"Pending assignment");
    using var fixtureStore=new LocalSaveStore(fixtureDirectory);
    await fixtureStore.WriteAsync(new SavedGame(state.GameId,"local",
        new SessionCheckpoint(engine.Checkpoint(state),[new UndoFrame(beforeAttempt,"Use Mission Team")],DateTime.UtcNow)));
}

// C5.1: use the actual frozen IndirectDamage DTO, including renderer capacity fields.
state=engine.CreateSandbox("c5.1-contract",new("c5.1","C5.1","",new("spider-man","risky-business",["goblin_gimmicks"]),Hand:[],Allies:["01083"]));
var goblinInstance=state.Villain.CardId;var environmentInstance=state.Zones[Zone.Environments].Single();
Apply(new(CommandKind.Attack,state.Player.Id,TargetId:goblinInstance));
var indirect=Check().GetProperty("pendingDecision");
Assert(indirect.GetProperty("decisionType").GetString()=="IndirectDamage"&&indirect.GetProperty("totalIndirectDamage").GetInt32()==3,"Indirect discriminator/amount lost");
var splitTargets=indirect.GetProperty("indirectDamageTargets");
Assert(splitTargets.GetArrayLength()==2&&splitTargets.EnumerateArray().All(t=>t.GetProperty("maxAssignable").GetInt32()==t.GetProperty("currentHealth").GetInt32()),"Renderer capacities lost");
Assert(Check().GetProperty("villain").GetProperty("imageUrl").GetString()!.Contains("02001b"),"Flipped villain art lost");
Assert(Check().GetProperty("environments")[0].GetProperty("cardId").GetString()=="02006b","Flipped environment lost");
state=engine.Restore(engine.Checkpoint(state));
Assert(state.Villain.CardId==goblinInstance&&state.Zones[Zone.Environments].Single()==environmentInstance,"Flip changed physical instance");
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:JsonSerializer.Serialize(new Dictionary<string,int>{{state.Zones[Zone.Allies][0],2},{state.Player.IdentityId,1}})));
Assert(Player(Check()).GetProperty("health").GetInt32()==9,"Allocated identity damage lost");
Console.WriteLine("C5.1 frozen DTO checks passed: indirect allocation, capacities, flips and restored physical instances.");

// C5.2: original choice and interrupt components carry the new timing windows.
state=engine.CreateSandbox("cap-contract",new("cap","Cap","",new("captain-america","rhino"),Hand:["03006","01088","01089"],Upgrades:["03009"]));
var tossId=state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="03006");
Apply(new(CommandKind.InitiatePlay,state.Player.Id,tossId));Apply(new(CommandKind.PlayCard,state.Player.Id,tossId));
var tossChoice=Check().GetProperty("pendingDecision");Assert(tossChoice.GetProperty("maxSelections").GetInt32()==1,"Single Shield Toss discard limit");
state=engine.Restore(engine.Checkpoint(state));Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options[0].Id));
Assert(Player(Check()).GetProperty("hand").EnumerateArray().Any(c=>c.GetProperty("cardId").GetString()=="03009"),"Shield returns before target selection");
state=engine.CreateSandbox("cap-helmet-contract",new("cap-helmet","Cap helmet","",new("captain-america","rhino"),Hand:[],Upgrades:["03008"]));
state=engine.BeginAttack(state,state.Villain.CardId,20);var helmetWire=Check().GetProperty("pendingDecision");
Assert(helmetWire.GetProperty("decisionType").GetString()=="InterruptSelection"&&helmetWire.GetProperty("interruptOptions")[0].GetProperty("sourceLocation").GetString()=="play","Helmet in-play interrupt");
Assert(Player(Check()).GetProperty("health").GetInt32()==0&&Check().GetProperty("result").GetString()=="InProgress","Defeat is paused at zero health");
state=engine.CreateSandbox("cap-jet-contract",new("cap-jet","Cap jet","",new("captain-america","rhino"),Hand:[],Supports:["03019"]));
state.Cards[state.Zones[Zone.Supports][0]].Counters["time"]=2;
Assert(Player(Check()).GetProperty("supports")[0].GetProperty("tokens")[0].GetProperty("type").GetString()=="Time","Quinjet counter type");
state=engine.CreateSandbox("cap-resource-contract",new("cap-resources","Cap resources","",new("captain-america","rhino"),Hand:["03004","01088"],Upgrades:["03010","03034"]));
var capResources=Player(Check()).GetProperty("availableResourceAbilities");Assert(capResources.EnumerateArray().Count(a=>a.GetProperty("available").GetBoolean())==2,"Serum and Awareness expose resource controls");
Assert(capResources.EnumerateArray().Single(a=>a.GetProperty("sourceCardId").GetString()=="03034").GetProperty("usesRemaining").GetInt32()==3,"Awareness shows mental counters");
Console.WriteLine("C5.2 frozen DTO checks passed: single discard, returned Shield, defeat interrupt and time counters.");

// C5.3: event timing, discard play, facedown storage, resources and minion actions use existing DTOs.
state=engine.CreateSandbox("msm-contract",new("msm","Ms. Marvel","",new("ms-marvel","rhino"),Hand:["05003","05021"],Upgrades:["05010","05009"]));
var big=state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="05003");var strength=state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="05021");
Apply(new(CommandKind.InitiatePlay,state.Player.Id,big));
Assert(Player(Check()).GetProperty("availableResourceAbilities").EnumerateArray().Any(a=>a.GetProperty("sourceCardId").GetString()=="05009"&&a.GetProperty("available").GetBoolean()),"Suit available for event payment");
Apply(new(CommandKind.PlayCard,state.Player.Id,big,TargetId:state.Villain.CardId,CardIds:[strength]));
Assert(Check().GetProperty("pendingDecision").GetProperty("triggerType").GetString()=="EventPlaying","Event interrupt projected");
var embiggen=state.Zones[Zone.Upgrades].Single(id=>state.Cards[id].DefinitionId=="05010");Apply(new(CommandKind.Interrupt,state.Player.Id,embiggen,DecisionId:state.Window!.Id));
Assert(Check().GetProperty("pendingDecision").GetProperty("triggerType").GetString()=="EventPlayed","Event response projected after damage");
state=engine.Restore(engine.Checkpoint(state));Apply(new(CommandKind.Interrupt,state.Player.Id,state.Player.IdentityId,DecisionId:state.Window!.Id));Assert(Player(Check()).GetProperty("hand").EnumerateArray().Any(c=>c.GetProperty("cardId").GetString()=="05003"),"Returned event visible");
state=engine.CreateSandbox("msm-dog-contract",new("dog","Lockjaw","",new("ms-marvel","rhino"),Hand:["05019","05020"],DiscardPile:["05018"]));
var dog=Player(Check()).GetProperty("hand").EnumerateArray().Single(c=>c.GetProperty("cardId").GetString()=="05018");Assert(dog.GetProperty("isPhantom").GetBoolean()&&dog.GetProperty("canPlay").GetBoolean()&&Player(Check()).GetProperty("handCount").GetInt32()==2,"Discard play phantom preserves hand count");
state=engine.CreateSandbox("msm-bruno-contract",new("bruno","Bruno","",new("ms-marvel","rhino"),Form:"alter-ego",Hand:["05003"],Supports:["05007"]));
Apply(new(CommandKind.UseAbility,state.Player.Id,state.Zones[Zone.Supports][0],AbilityIndex:0));Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options[0].Id));
var stored=Player(Check()).GetProperty("supports")[0].GetProperty("attachedCards")[0];Assert(!stored.GetProperty("faceUp").GetBoolean()&&stored.GetProperty("imageUrl").GetString()=="/images/player-card-back.svg","Stored card is facedown");
state=engine.CreateSandbox("msm-robot-contract",new("robot","Robot","",new("ms-marvel","rhino"),Hand:["05020"],Minions:["05028"]));Assert(Check().GetProperty("minions")[0].GetProperty("hasActionAbility").GetBoolean(),"Robot action exposed");
Console.WriteLine("C5.3 frozen DTO checks passed: event timing, discard play, facedown storage, event resources and minion action.");

// R7: several villains project as Villain plus AdditionalVillains, with per-villain encounter decks.
engine.Catalog.Scenarios["r7-rhino-klaw"]=new("r7-rhino-klaw",null,["01097b"],[],new(){["standard"]=["standard"]},[],Name:"Rhino and Klaw",
    Villains:[new("rhino",new(){["standard"]=["01094","01095"]},1,["rhino"]),new("klaw",new(){["standard"]=["01113","01114"]},2,["klaw"])]);
state=engine.Create("r7-contract",4,setup:new("spider-man","spider-man-justice-core","r7-rhino-klaw","standard",[]));Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
state.ActiveVillain=1;var r7=Check();
Assert(r7.GetProperty("villain").GetProperty("uniqueId").GetString()==state.Villains[0].CardId&&!r7.GetProperty("villain").GetProperty("isActiveVillain").GetBoolean(),"First villain in the main slot");
var extraVillains=r7.GetProperty("additionalVillains");
Assert(extraVillains.GetArrayLength()==1&&extraVillains[0].GetProperty("uniqueId").GetString()==state.Villains[1].CardId&&extraVillains[0].GetProperty("isActiveVillain").GetBoolean(),"Second villain additional and active");
var villainDecks=r7.GetProperty("villainEncounterDecks");
Assert(villainDecks.EnumerateObject().Count()==2&&villainDecks.EnumerateObject().All(d=>d.Value.GetArrayLength()>0),"One encounter deck per villain");
Assert(r7.GetProperty("encounterDeckCount").GetInt32()==GameEngine.EncounterPile(state,Zone.EncounterDeck,"klaw").Count(),"Encounter deck is the active villain's");
Assert(r7.GetProperty("minions").EnumerateArray().All(m=>m.GetProperty("engagedWithPlayerId").GetString()==state.Player.Id),"Minions engaged with the player");
engine.Catalog.Scenarios.Remove("r7-rhino-klaw");
Console.WriteLine("R7 frozen DTO checks passed: additional villains, active villain and villain encounter decks.");

// C5.4: The Wrecking Crew. Four villains, signature side schemes, attachments on a side scheme,
// a tied counter move and a defeated villain use the frozen client types.
var twcSetup=engine.Catalog.Setups.First(x=>x.Scenario=="wrecking-crew"&&x.Identity=="spider-man");
state=engine.Create("twc-contract",8,setup:twcSetup);Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
var twc=Check();
Assert(twc.GetProperty("villain").GetProperty("name").GetString()=="Wrecker"&&twc.GetProperty("villain").GetProperty("isActiveVillain").GetBoolean(),"Wrecker in the main slot and active");
Assert(twc.GetProperty("additionalVillains").EnumerateArray().Select(v=>v.GetProperty("name").GetString()).SequenceEqual(["Thunderball","Piledriver","Bulldozer"]),"Three additional villains in activation order");
Assert(twc.GetProperty("villainEncounterDecks").EnumerateObject().Count()==4&&twc.GetProperty("sideSchemes").GetArrayLength()==4,"Four decks and four side schemes");
var hostageId=state.Cards.Values.First(c=>c.DefinitionId=="07005").Id;state=engine.RevealEncounter(state,hostageId);while(state.Acknowledgment is not null)Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment.Id));
Assert(Check().GetProperty("sideSchemes").EnumerateArray().Single(x=>x.GetProperty("name").GetString()=="Day of Reckoning").GetProperty("attachedCards").EnumerateArray().Any(c=>c.GetProperty("cardId").GetString()=="07005"),"Held Hostage shown on Day of Reckoning");
var reckoning=state.Zones[Zone.SideSchemes].Single(x=>state.Cards[x].DefinitionId=="07004");var clearRoad=state.Zones[Zone.SideSchemes].Single(x=>state.Cards[x].DefinitionId=="07048");
state.Cards[reckoning].Counters["threat"]=7;state.Cards[clearRoad].Counters["threat"]=7;
state.Queue.Add(new(EffectKind.Chosen,state.MainScheme.CardId,Detail:"most"));state.Acknowledgment=new(Operations.NextId(state),"Test","Staged",[]);Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment.Id));
var tieChoice=Check().GetProperty("pendingDecision");Assert(tieChoice.GetProperty("decisionType").GetString()=="CardChoice","Tied counter move is a card choice");
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value==state.Villains[3].CardId).Id));
Assert(Check().GetProperty("additionalVillains").EnumerateArray().Single(v=>v.GetProperty("name").GetString()=="Bulldozer").GetProperty("isActiveVillain").GetBoolean(),"Bulldozer marked active");
state.Villains[1].Health=1;state.Cards[state.Player.IdentityId].Ready=true;if(state.Player.Form!=Form.Hero)Apply(new(CommandKind.ChangeForm,state.Player.Id));
Apply(new(CommandKind.Attack,state.Player.Id,TargetId:state.Villains[1].CardId));while(state.Acknowledgment is not null)Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment.Id));
twc=Check();Assert(twc.GetProperty("additionalVillains").GetArrayLength()==2&&twc.GetProperty("sideSchemes").GetArrayLength()==3&&twc.GetProperty("villainEncounterDecks").EnumerateObject().Count()==3,"Thunderball, his scheme and his deck leave the board");
Console.WriteLine("C5.4 frozen DTO checks passed: four villains, side scheme attachments, tied counter choice and villain defeat.");

// C5.5: Thor. The basic-power interrupt window, a variable event payment, an upgrade attached to
// the main scheme, glory counters and Thor's engage response use the frozen client types.
state=engine.CreateSandbox("thor-contract",new("thor","Thor","",new("thor","rhino"),Hand:["06015","06006","01088","01090"],Upgrades:["06009"],Minions:["01121"]));
Apply(new(CommandKind.Attack,state.Player.Id,TargetId:state.Villain.CardId));
var basic=Check().GetProperty("pendingDecision");Assert(basic.GetProperty("decisionType").GetString()=="InterruptSelection"&&basic.GetProperty("triggerType").GetString()=="BasicPower"&&basic.GetProperty("prompt").GetString()!.Contains("attacks Rhino for 3"),"Basic attack interrupt window projected");
Assert(basic.GetProperty("interruptOptions").EnumerateArray().Single().GetProperty("sourceCardId").GetString()=="06015","Mean Swing offered from hand");
Apply(new(CommandKind.Interrupt,state.Player.Id,state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="06015"),CardIds:[state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="01090")],DecisionId:state.Window!.Id));
Assert(Check().GetProperty("villain").GetProperty("health").GetInt32()==8,"Mean Swing adds 3 to the attack");
var strike=state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="06006");state.Cards[state.Player.IdentityId].Ready=true;Apply(new(CommandKind.InitiatePlay,state.Player.Id,strike));
var strikePayment=Check().GetProperty("pendingCardPayment");Assert(strikePayment.GetProperty("variableCost").GetBoolean()&&strikePayment.GetProperty("canOverpay").GetBoolean()&&strikePayment.GetProperty("currentCost").GetInt32()==1,"Lightning Strike keeps the payment open");
Apply(new(CommandKind.CancelPayment,state.Player.Id));
state=engine.CreateSandbox("thor-surveillance-contract",new("surveillance","Surveillance","",new("thor","rhino"),Hand:["06031","01090"],Supports:["06017"]));
var limit=Check().GetProperty("mainSchemes")[0].GetProperty("threatLimit").GetInt32();var surveillance=state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="06031");
Apply(new(CommandKind.InitiatePlay,state.Player.Id,surveillance,TargetId:state.MainScheme.CardId));Apply(new(CommandKind.PlayCard,state.Player.Id,surveillance,TargetId:state.MainScheme.CardId,CardIds:[state.Zones[Zone.Hand].Single(id=>id!=surveillance)]));
var main=Check().GetProperty("mainSchemes")[0];Assert(main.GetProperty("threatLimit").GetInt32()==limit+4&&main.GetProperty("attachedCards").EnumerateArray().Single().GetProperty("cardId").GetString()=="06031","Under Surveillance shown on the main scheme");
state.Cards[state.Zones[Zone.Supports][0]].Counters["glory"]=2;
Assert(Player(Check()).GetProperty("supports")[0].GetProperty("tokens").EnumerateArray().Single().GetProperty("type").GetString()=="Glory","Glory counters are typed tokens");
state=engine.CreateSandbox("thor-engage-contract",new("engage","Engage","",new("thor","rhino"),Hand:["06003"],EncounterTop:["01121"],MainSchemeThreat:5));
Apply(new(CommandKind.InitiatePlay,state.Player.Id,state.Zones[Zone.Hand][0]));Apply(new(CommandKind.PlayCard,state.Player.Id,state.Zones[Zone.Hand][0],CardIds:[]));
var engage=Check().GetProperty("pendingDecision");Assert(engage.GetProperty("triggerType").GetString()=="MinionEntered"&&engage.GetProperty("interruptOptions").EnumerateArray().Single().GetProperty("sourceCardId").GetString()=="06001a","Thor's response uses the identity face code");
Console.WriteLine("C5.5 frozen DTO checks passed: basic power window, variable event payment, main scheme attachment, glory and engage response.");

// C5.6: Black Widow. The Preparation-resolved response window, a boost window on a villain scheme,
// the surge interrupt window and Mission Prep's response offer use the frozen client types.
state=engine.CreateSandbox("bkw-contract",new("bkw","Black Widow","",new("black-widow","rhino"),Upgrades:["08010","08009"],EncounterTop:["01101"]));
state.Cards[state.Player.IdentityId].Ready=false;
void AckAll(){while(state.Acknowledgment is not null)Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment.Id));}
state=engine.RevealEncounter(state,state.Zones[Zone.EncounterDeck][0]);AckAll();
Assert(Check().GetProperty("pendingDecision").GetProperty("triggerType").GetString()=="MinionEntered","Widow's Bite offered as the minion enters");
Apply(new(CommandKind.Interrupt,state.Player.Id,state.Zones[Zone.Upgrades].Single(id=>state.Cards[id].DefinitionId=="08010"),DecisionId:state.Window!.Id));
var prep=Check().GetProperty("pendingDecision");Assert(prep.GetProperty("triggerType").GetString()=="PreparationResolved"&&prep.GetProperty("triggerDescription").GetString()!.Contains("response"),"Preparation-resolved response window");
Assert(prep.GetProperty("interruptOptions").EnumerateArray().Select(o=>o.GetProperty("sourceCardId").GetString()).OrderBy(x=>x).SequenceEqual(["08001a","08009"]),"Widowmaker (face code) and Synth-Suit offered");
state=engine.CreateSandbox("bkw-scheme-boost",new("bkw","Black Widow","",new("black-widow","rhino"),Upgrades:["08024"],EncounterTop:["06029"]));
state=engine.ActivateEnemy(state,state.Villain.CardId,attack:false);AckAll();
Assert(Check().GetProperty("pendingDecision").GetProperty("triggerType").GetString()=="BoostRevealed","Target Acquired offered on a villain scheme's boost card");
state=engine.CreateSandbox("bkw-surge",new("bkw","Black Widow","",new("black-widow","rhino"),Upgrades:["08033"],EncounterTop:["01121"]));
state=engine.RevealEncounter(state,state.Zones[Zone.EncounterDeck][0]);AckAll();
for(var i=0;i<5&&state.Window is {Kind:not WindowKind.Surge};i++){Apply(new(CommandKind.Interrupt,state.Player.Id,DecisionId:state.Window.Id));AckAll();}
Assert(Check().GetProperty("pendingDecision").GetProperty("triggerType").GetString()=="Surge","Surge interrupt window projected");
state=engine.CreateSandbox("bkw-mission",new("bkw","Natasha","",new("black-widow","rhino"),Form:"alter-ego",Hand:["08024","01090"]));
var target=state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="08024");Apply(new(CommandKind.InitiatePlay,state.Player.Id,target));Apply(new(CommandKind.PlayCard,state.Player.Id,target,CardIds:[state.Zones[Zone.Hand].Single(id=>id!=target)]));
Assert(Check().GetProperty("pendingDecision").GetProperty("prompt").GetString()=="Mission Prep: draw 1 card?","Mission Prep offered");
Console.WriteLine("C5.6 frozen DTO checks passed: Preparation response window, scheme boost window, surge window and Mission Prep.");

// C5.7: Doctor Strange. The Invocation deck (faceup top card after the mulligan, pile counts and
// discards), Spell Mastery's paid identity action, a multi-target Special, Counterspell attached to
// the hero, Iron Fist's attack offer and a play target chosen before paying (Iron Man).
state=engine.Create("drs-mulligan",3,setup:engine.Catalog.Setups.First(x=>x.Identity=="doctor-strange"));
var drs=Player(Check());Assert(drs.GetProperty("invocationDeckCount").GetInt32()==5&&drs.GetProperty("invocationDeck").GetArrayLength()==0,"Top Invocation card hidden until the mulligan ends");
state=engine.CreateSandbox("drs-contract",new("drs","Doctor Strange","",new("doctor-strange","rhino"),Hand:["01090","01088"],InvocationTop:["09032","09034"]));
drs=Player(Check());var invocation=drs.GetProperty("invocationDeck");
Assert(invocation.GetArrayLength()==5&&invocation[0].GetProperty("cardId").GetString()=="09032"&&drs.GetProperty("invocationDiscardCount").GetInt32()==0,"Crimson Bands shown on top of five");
var mastery=Check().GetProperty("availableActions").EnumerateArray().Single(a=>a.GetProperty("actionType").GetString()=="UseAbility");
Assert(mastery.GetProperty("sourceCardId").GetString()=="09001a"&&mastery.GetProperty("description").GetString()!.Contains("Crimson Bands"),"Spell Mastery uses the face code and names the Invocation card");
Apply(new(CommandKind.UseAbility,state.Player.Id,state.Player.IdentityId));
var spellPayment=Check().GetProperty("pendingCardPayment");Assert(spellPayment.GetProperty("currentCost").GetInt32()==2,"Spell Mastery pays the Invocation card's cost");
Apply(new(CommandKind.PlayCard,state.Player.Id,state.Player.IdentityId,CardIds:state.Zones[Zone.Hand].ToList()));
Assert(Check().GetProperty("pendingDecision").GetProperty("decisionType").GetString()=="CardChoice","Crimson Bands chooses an enemy");
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value==state.Villain.CardId).Id));AckAll();
drs=Player(Check());Assert(drs.GetProperty("invocationDiscardCount").GetInt32()==1&&drs.GetProperty("invocationDiscards")[0].GetProperty("cardId").GetString()=="09032"&&drs.GetProperty("invocationDeck")[0].GetProperty("cardId").GetString()=="09034","Discarded; Seven Rings revealed");
state.Cards[state.Player.IdentityId].Ready=true;state.Zones[Zone.Hand].Add(Operations.NextId(state));var rings=state.Zones[Zone.Hand][^1];state.Cards[rings]=new(rings,"01088",state.Player.Id,Zone.Hand);
Apply(new(CommandKind.UseAbility,state.Player.Id,state.Player.IdentityId));Apply(new(CommandKind.PlayCard,state.Player.Id,state.Player.IdentityId,CardIds:[rings]));
var ringsChoice=Check().GetProperty("pendingDecision");Assert(ringsChoice.GetProperty("maxSelections").GetInt32()==ringsChoice.GetProperty("cardChoiceOptions").GetArrayLength()&&ringsChoice.GetProperty("maxSelections").GetInt32()>1&&ringsChoice.GetProperty("minSelections").GetInt32()==0,"Seven Rings chooses up to 3 characters (here the hero and Rhino)");
state=engine.CreateSandbox("drs-counterspell",new("drs","Doctor Strange","",new("doctor-strange","rhino"),EncounterTop:["09030"]));
state=engine.RevealEncounter(state,state.Zones[Zone.EncounterDeck][0]);AckAll();
Assert(Player(Check()).GetProperty("identityAttachments").EnumerateArray().Single().GetProperty("cardId").GetString()=="09030","Counterspell attached to you");
state=engine.CreateSandbox("drs-iron-fist",new("drs","Doctor Strange","",new("doctor-strange","rhino"),Allies:["09014","09039"],Hand:["01074"]));
var fist=state.Zones[Zone.Allies].Single(id=>state.Cards[id].DefinitionId=="09014");
Assert(Player(Check()).GetProperty("allies").EnumerateArray().Single(a=>a.GetProperty("cardId").GetString()=="09014").GetProperty("tokens").EnumerateArray().Single().GetProperty("type").GetString()=="Mystic","Mystic counters are typed tokens");
Apply(new(CommandKind.AllyAttack,state.Player.Id,fist,state.Villain.CardId));
Assert(Check().GetProperty("pendingDecision").GetProperty("prompt").GetString()!.StartsWith("Iron Fist attacks"),"Iron Fist's interrupt offered");
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value=="pass").Id));AckAll();
Apply(new(CommandKind.InitiatePlay,state.Player.Id,state.Zones[Zone.Hand].Single()));
var where=Check().GetProperty("pendingDecision");Assert(where.GetProperty("decisionType").GetString()=="CardChoice"&&state.Payment is null,"Inspired chooses its ally before paying");
Console.WriteLine("C5.7 frozen DTO checks passed: Invocation deck, Spell Mastery payment, multi-target Special, Counterspell, Iron Fist and a pre-payment target.");

// C5.8: Hulk form-restricted resources, physical-only payment, movable threat counters,
// multi-ability supports and the enemy-attack response use the frozen client shapes.
state=engine.CreateSandbox("hlk-ae-contract",new("hlk","Bruce Banner","",new("hulk","rhino"),Form:"alter-ego",Hand:["10007","10032"],Supports:["10008"]));
var resourceful=state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="10032");Apply(new(CommandKind.InitiatePlay,state.Player.Id,resourceful));
var raw=projection.Snapshot(state);Assert(Player(raw).GetProperty("hand").EnumerateArray().Single(c=>c.GetProperty("cardId").GetString()=="10007").GetProperty("localUnspendable").GetBoolean(),"Limitless Strength blocked during AE payment");
Assert(Player(Check()).GetProperty("availableResourceAbilities").EnumerateArray().Any(a=>a.GetProperty("sourceCardId").GetString()=="10008"),"Laboratory resource offered in AE");
Apply(new(CommandKind.CancelPayment,state.Player.Id));
state=engine.CreateSandbox("hlk-physical-contract",new("hlk","Hulk","",new("hulk","rhino"),Hand:["10002","10007","01088"]));
var crushing=state.Zones[Zone.Hand].Single(id=>state.Cards[id].DefinitionId=="10002");Apply(new(CommandKind.InitiatePlay,state.Player.Id,crushing,TargetId:state.Villain.CardId));
raw=projection.Snapshot(state);Assert(raw.GetProperty("pendingCardPayment").GetProperty("localRequired").GetString()=="Physical"&&Player(raw).GetProperty("hand").EnumerateArray().Single(c=>c.GetProperty("cardId").GetString()=="01088").GetProperty("localUnspendable").GetBoolean(),"Crushing Blow rejects energy resources");
Apply(new(CommandKind.CancelPayment,state.Player.Id));
state=engine.CreateSandbox("hlk-cop-contract",new("hlk","Hulk","",new("hulk","rhino"),Supports:["10029"],Minions:["01101"],MainSchemeThreat:4));
var cop=state.Zones[Zone.Supports].Single();state.Cards[cop].Counters["threat"]=2;
Assert(Player(Check()).GetProperty("supports")[0].GetProperty("tokens")[0].GetProperty("type").GetString()=="Threat","Beat Cop threat survives typed-token deserialization");
Assert(Check().GetProperty("availableActions").EnumerateArray().Count(a=>a.TryGetProperty("sourceCardId",out var code)&&code.GetString()==cop)==2,"Beat Cop exposes both indexed actions");
Apply(new(CommandKind.UseAbility,state.Player.Id,cop,AbilityIndex:0));Assert(Check().GetProperty("pendingDecision").GetProperty("decisionType").GetString()=="CardChoice","Beat Cop chooses a scheme");
state=engine.CreateSandbox("hlk-response-contract",new("hlk","Hulk","",new("hulk","rhino"),Hand:["10016","01090"],EncounterTop:["10026"],MainSchemeThreat:5));
state=engine.ActivateEnemy(state,state.Villain.CardId,attack:true);AckAll();Apply(new(CommandKind.Defend,state.Player.Id,TargetId:"none",DecisionId:state.Activation!.Id));AckAll();
for(var i=0;i<20&&state.Window?.Kind!=WindowKind.EnemyAttackResolved;i++){if(state.Window is {} window)Apply(new(CommandKind.Interrupt,state.Player.Id,DecisionId:window.Id));else if(state.Acknowledgment is not null)AckAll();else break;}
Assert(Check().GetProperty("pendingDecision").GetProperty("triggerType").GetString()=="EnemyAttackResolved"&&Check().GetProperty("pendingDecision").GetProperty("triggerDescription").GetString()!.Contains("response"),"You'll Pay for That response window");
Console.WriteLine("C5.8 frozen DTO checks passed: form restrictions, physical payment, Beat Cop counters/actions and attack response.");

// C6.1: Crossbones' Machine Gun ammo is a typed token on a villain attachment; the Experimental
// Weapons deck is not counted in the encounter deck; the main-scheme stages are listed.
state=engine.CreateSandbox("cb-contract",new("cb","Crossbones","",new("spider-man","crossbones",["hydra_assault","weap_master","legions_of_hydra"]),VillainAttachments:["04064","04148"]));
var villainDto=Check().GetProperty("villain");
var gunDto=villainDto.GetProperty("attachments").EnumerateArray().Single(c=>c.GetProperty("cardId").GetString()=="04064");
Assert(gunDto.GetProperty("tokens")[0].GetProperty("type").GetString()=="Ammo"&&gunDto.GetProperty("tokens")[0].GetProperty("count").GetInt32()==2,"Machine Gun ammo survives typed-token deserialization");
var ordinary=GameEngine.EncounterPile(state,Zone.EncounterDeck,state.Villain.Pile).Count();
Assert(state.Zones[Zone.EncounterDeck].Count==ordinary+4,"Four Experimental cards held apart");
Assert(Check().GetProperty("encounterDeckCount").GetInt32()==ordinary,"The encounter deck count excludes the Experimental Weapons deck");
Console.WriteLine("C6.1 frozen DTO checks passed: ammo tokens on villain attachments and the separate Experimental Weapons deck.");

// C6.2: environment art, derived traits and delay counters use the frozen client's existing DTOs.
state=engine.CreateSandbox("am-contract",new("am","Absorbing Man","",new("spider-man","absorbing-man",["hydra_patrol"]),Environments:["04083"],MainSchemeCounters:new(){{"delay",5}}));
var amDto=Check();var delayToken=amDto.GetProperty("mainSchemes")[0].GetProperty("tokens")[0];
Assert(delayToken.GetProperty("type").GetString()=="Delay"&&delayToken.GetProperty("count").GetInt32()==5,"Main scheme has a typed Delay token");
Assert(amDto.GetProperty("environments")[0].GetProperty("cardId").GetString()=="04083"&&amDto.GetProperty("environments")[0].GetProperty("imageUrl").GetString()!.EndsWith("04083.jpg"),"Environment uses its face and art");
Assert(engine.HasTrait(state,state.Villain.CardId,"Metal"),"Environment trait reaches villain rules");
// The main scheme card in target/zoom DTOs must expose the same counter type.
var schemeCard=projection.Card(state,state.MainScheme.CardId);
Assert(schemeCard["tokens"]![0]!["type"]!.GetValue<string>()=="Delay","Card/zoom delay counter is typed");
Console.WriteLine("C6.2 frozen DTO checks passed: environments and main-scheme Delay tokens.");

// C6.3: a Captive ally facedown beneath Captured by Hydra shows only a player card back; nothing names it.
state=engine.CreateSandbox("tm-contract",new("tm","Taskmaster","",new("spider-man","taskmaster",["weap_master"]),SideSchemes:[new("04107",1,["04100"])]));
var tmDto=Check();var captured=tmDto.GetProperty("sideSchemes").EnumerateArray().Single(x=>x.GetProperty("name").GetString()=="Captured by Hydra");
var captive=captured.GetProperty("attachedCards")[0];
Assert(captive.GetProperty("type").GetString()=="Tucked"&&!captive.GetProperty("faceUp").GetBoolean()&&captive.GetProperty("imageUrl").GetString()=="/images/player-card-back.svg","Captive shown facedown");
Assert(captive.GetProperty("cardId").GetString()==""&&captive.GetProperty("name").GetString()=="Facedown card"&&!tmDto.GetRawText().Contains("Elektra"),"The Captive ally is not named anywhere");
Assert(tmDto.GetProperty("sideSchemes").EnumerateArray().Any(x=>x.GetProperty("name").GetString()=="Hydra Patrol"&&x.GetProperty("crisis").GetBoolean()),"Hydra Patrol in play with its crisis icon");
Console.WriteLine("C6.3 frozen DTO checks passed: a facedown Captive ally beneath Captured by Hydra.");

// C6.4: test counters are typed tokens on the main scheme; Hydra Prison holds the player's own ally facedown.
state=engine.CreateSandbox("zola-contract",new("zola","Zola","",new("spider-man","zola",["under_attack"]),MainSchemeCounters:new(){{"test",2}}));
var zolaDto=Check();var testToken=zolaDto.GetProperty("mainSchemes")[0].GetProperty("tokens").EnumerateArray().Single(t=>t.GetProperty("type").GetString()=="Test");
Assert(testToken.GetProperty("count").GetInt32()==2,"Test counters are a typed main-scheme token");
var prisonDto=zolaDto.GetProperty("sideSchemes").EnumerateArray().Single(x=>x.GetProperty("name").GetString()=="Hydra Prison");
Assert(prisonDto.GetProperty("threat").GetInt32()==3&&prisonDto.GetProperty("attachedCards")[0].GetProperty("type").GetString()=="Tucked"&&prisonDto.GetProperty("attachedCards")[0].GetProperty("cardId").GetString()=="01002","Hydra Prison shows the player's held ally");
Console.WriteLine("C6.4 frozen DTO checks passed: Test tokens and Hydra Prison.");

// C6.6: an Arrow held by Hawkeye's Quiver is shown faceup on the Quiver and offered as a phantom hand card.
state=engine.CreateSandbox("hawkeye-contract",new("hk","Hawkeye","",new("hawkeye","rhino",["bomb_scare"]),Upgrades:["04002","04003"],Hand:["01088","01089"]));
var quiverId=state.Zones[Zone.Upgrades].Single(id=>state.Cards[id].DefinitionId=="04003");
var heldArrow=state.Zones[Zone.PlayerDeck].First(id=>state.Cards[id].DefinitionId=="04009");state.Zones[Zone.PlayerDeck].Remove(heldArrow);state.Zones[Zone.Captured].Add(heldArrow);
state.Cards[heldArrow]=state.Cards[heldArrow] with {Zone=Zone.Captured};state.Cards[heldArrow].AttachedTo=quiverId;
var hkDto=Check();var hkPlayer=hkDto.GetProperty("players").EnumerateObject().First().Value;
var onQuiver=hkPlayer.GetProperty("upgrades").EnumerateArray().Single(c=>c.GetProperty("cardId").GetString()=="04003").GetProperty("attachedCards")[0];
Assert(onQuiver.GetProperty("cardId").GetString()=="04009"&&onQuiver.GetProperty("faceUp").GetBoolean()&&onQuiver.GetProperty("imageUrl").GetString()!.EndsWith("04009.jpg"),"The held Arrow is faceup on the Quiver");
Assert(hkPlayer.GetProperty("hand").EnumerateArray().Any(c=>c.GetProperty("uniqueId").GetString()==heldArrow&&c.GetProperty("isPhantom").GetBoolean()&&c.GetProperty("canPlay").GetBoolean()),"The held Arrow is a playable phantom hand card");
Console.WriteLine("C6.6 frozen DTO checks passed: an Arrow held faceup by Hawkeye's Quiver and playable from it.");

Console.WriteLine($"M7 frozen DTO checks passed ({snapshots} total snapshots).");

Reset("01087","01090");Apply(new(CommandKind.ChangeForm,state.Player.Id));state.Villain.Status.Tough=1;
var haymaker=state.Zones[Zone.Hand].Single(id=>engine.Definition(state,id).Id=="01087");
Apply(new(CommandKind.InitiatePlay,state.Player.Id,haymaker));Apply(new(CommandKind.PlayCard,state.Player.Id,haymaker,CardIds:state.Zones[Zone.Hand].Where(id=>id!=haymaker).ToList()));
var toughWire=Check();var toughTarget=toughWire.GetProperty("pendingDecision").GetProperty("cardChoiceOptions")[0].GetProperty("card");
Assert(toughTarget.GetProperty("tough").GetBoolean()&&toughTarget.GetProperty("toughCount").GetInt32()==0&&toughWire.GetProperty("villain").GetProperty("toughCount").GetInt32()==1,"Observed target Tough flag/count distinction lost");

// Later main scheme stages are set aside by their A side, as a spoiler group the live game counts (Crossbones: 8).
state=engine.Create("contract-stages",3,setup:engine.Catalog.Setups.First(x=>x.Scenario=="crossbones"&&x.Difficulty=="standard"));
var stagesWire=Check();var stageGroups=stagesWire.GetProperty("setAside").EnumerateArray().ToList();
Assert(stageGroups.Select(g=>g.GetProperty("label").GetString()).SequenceEqual(new[]{"Villain Stages","Main Scheme Stages","Nemesis Set"}),"Set-aside groups in live order");
var stageCards=stageGroups[1].GetProperty("cards").EnumerateArray().ToList();
Assert(stageGroups[1].GetProperty("isSpoiler").GetBoolean()&&stageCards.Select(c=>c.GetProperty("cardId").GetString()+" "+c.GetProperty("name").GetString()).SequenceEqual(new[]{"04062a The Infinity Stone 2A","04063a The Getaway 3A"}),"Main scheme stages by their A side");
Assert(stageCards.All(c=>c.GetProperty("type").GetString()=="MainScheme"&&c.GetProperty("imageUrl").GetString()=="/images/cards/"+c.GetProperty("cardId").GetString()+".jpg"),"Stage type and art");
Assert(stagesWire.GetProperty("setAsideCount").GetInt32()==stageGroups.Sum(g=>g.GetProperty("cards").GetArrayLength()),"The set-aside count includes the stages");
state=engine.Create("contract-rhino",2);Assert(Check().GetProperty("setAside").EnumerateArray().Select(g=>g.GetProperty("label").GetString()).SequenceEqual(new[]{"Villain Stages","Nemesis Set"}),"Rhino (one stage) has no stages group, as live");
Console.WriteLine("Set-aside frozen DTO checks passed: main scheme stages by their A side, counted; none for a one-stage scheme.");

// The selected pair survives the frozen board and session projections before public enablement.
{
    var scenario = engine.Catalog.Scenarios["captain-marvel-villain"];
    var custom = GameSetup.Default with { Scenario = scenario.Id, Difficulty = "expert", Modules = scenario.DefaultModules,
        MainSchemeStage1 = "Public Outrage", MainSchemeStage2 = "No Going Back" };
    state = engine.Create("custom", 24, setup: custom);
    var snapshot = Check();
    var active = snapshot.GetProperty("mainSchemes")[0];
    Assert(active.GetProperty("name").GetString()!.Contains("Public Outrage") && active.GetProperty("stage").GetInt32() == 1 &&
        active.GetProperty("totalStages").GetInt32() == 2, "Custom scheme stage 1");
    var later = snapshot.GetProperty("setAside").EnumerateArray().Single(g => g.GetProperty("label").GetString() == "Main Scheme Stages");
    Assert(later.GetProperty("cards")[0].GetProperty("cardId").GetString() == "56124b", "Chosen second stage spoiler");
    Assert(later.GetProperty("cards")[0].GetProperty("imageUrl").GetString()!.Contains("56124b", StringComparison.OrdinalIgnoreCase), "Playable scheme preview art");
    var upcoming = snapshot.GetProperty("setAside").EnumerateArray().Single(g => g.GetProperty("label").GetString() == "Villain Stages");
    Assert(upcoming.GetProperty("cards").GetArrayLength() == 1 && upcoming.GetProperty("cards")[0].GetProperty("cardId").GetString() == "56095",
        "Leader IV belongs with villain stages");
    var leader = snapshot.GetProperty("villain");
    Assert(leader.GetProperty("stage").GetInt32() == 3 && leader.GetProperty("attachments")[0].GetProperty("cardId").GetString() == "56098",
        "Expert leader and permanent attachment");
    var session = projection.Session(engine.Restore(engine.Checkpoint(state)));
    Assert(session.GetProperty("mainSchemeStage1").GetString() == custom.MainSchemeStage1 &&
        session.GetProperty("mainSchemeStage2").GetString() == custom.MainSchemeStage2, "Session scheme titles");
    foreach (var (id, permanent) in new[] { ("captain-america-villain", "56143"), ("spider-woman-villain", "56174") })
    {
        var resistance = engine.Catalog.Scenarios[id];
        state = engine.Create("resistance", 24, setup: GameSetup.Default with
        {
            Scenario = id, Modules = resistance.DefaultModules, MainSchemeStage1 = "Going Underground",
            MainSchemeStage2 = "Guerilla Warfare"
        });
        var board = Check();
        Assert(board.GetProperty("villain").GetProperty("attachments")[0].GetProperty("cardId").GetString() == permanent,
            "Resistance leader permanent");
        var spoiler = board.GetProperty("setAside").EnumerateArray().Single(g => g.GetProperty("label").GetString() == "Main Scheme Stages");
        Assert(spoiler.GetProperty("cards")[0].GetProperty("cardId").GetString() == "56201b", "Resistance stage preview");
    }
    Console.WriteLine("C24.1 frozen DTO checks passed for custom schemes and expert leader.");
}
{
    foreach (var (id, stage1, stage2, expectedAttachment, expectedStage2) in new[]
    {
        ("she-hulk-villain", "Enforce The Law", "Mighty Avengers", "57007", "57006b"),
        ("vision-villain", "Protect Secret Identities", "Expose Overreach", "57046a", "57045b")
    })
    {
        var sc = engine.Catalog.Scenarios[id];
        state = engine.Create("c25-" + id, 57, setup: GameSetup.Default with
        {
            Scenario = id, Modules = sc.DefaultModules, MainSchemeStage1 = stage1, MainSchemeStage2 = stage2
        });
        var board = Check();
        Assert(board.GetProperty("villain").GetProperty("attachments")[0].GetProperty("cardId").GetString() == expectedAttachment,
            $"{id} setup attachment");
        var spoiler = board.GetProperty("setAside").EnumerateArray().Single(g => g.GetProperty("label").GetString() == "Main Scheme Stages");
        Assert(spoiler.GetProperty("cards")[0].GetProperty("cardId").GetString() == expectedStage2, $"{id} stage 2 preview");
        if (id == "vision-villain")
        {
            state = engine.Apply(state, new(CommandKind.Mulligan, state.Player.Id, CardIds: [])).State;
            state = engine.Apply(state, new(CommandKind.EndTurn, state.Player.Id)).State;
            while (state.Phase == Phase.Discard && state.Zones[Zone.Hand].Count > engine.HandSize(state))
                state = engine.Apply(state, new(CommandKind.DiscardCard, state.Player.Id, state.Zones[Zone.Hand][0])).State;
            if (state.Phase == Phase.Discard) state = engine.Apply(state, new(CommandKind.ConfirmDiscard, state.Player.Id)).State;
            while (state.Acknowledgment is { } ack) state = engine.Apply(state, new(CommandKind.Acknowledge, state.Player.Id, DecisionId: ack.Id)).State;
            var visionFlipped = Check();
            Assert(visionFlipped.GetProperty("villain").GetProperty("attachments").EnumerateArray().Any(a => a.GetProperty("cardId").GetString() == "57046b"),
                "Vision mass form projects Intangible (57046b) after Step 1 flip");
        }
    }
    Console.WriteLine("C25.2 frozen DTO checks passed for She-Hulk, Vision mass form flip, and custom schemes.");
}

// Exercise the staged support through the frozen snapshot without listing the new starter.
state=engine.CreateSandbox("support-staff",new("support-staff","Support Staff","",new("spider-man","rhino"),Hand:[],Supports:["01091"]));
var staffId=state.Zones[Zone.Supports].Single();
state.Cards[staffId]=state.Cards[staffId] with {DefinitionId="50008"};
state.Cards[staffId].Counters["staff"]=3;
JsonElement StaffAbility() => Player(Check()).GetProperty("availableResourceAbilities").EnumerateArray().Single(a=>a.GetProperty("sourceCardUniqueId").GetString()==staffId);
Assert(!StaffAbility().GetProperty("available").GetBoolean(),"Support Staff requires a S.H.I.E.L.D. identity");
state.Cards[state.Player.IdentityId]=state.Cards[state.Player.IdentityId] with {DefinitionId="50001a"};
var staffAbility=StaffAbility();
Assert(staffAbility.GetProperty("available").GetBoolean()&&staffAbility.GetProperty("usesRemaining").GetInt32()==3&&staffAbility.GetProperty("resourceType").GetString()=="Wild","Support Staff wild resource and remaining uses");
Console.WriteLine("C21.2 frozen DTO checks passed for Support Staff.");
// One physical upgrade keeps its instance and threat on either face.
state=engine.CreateSandbox("suit-form",new("suit-form","Suit form","",new("spider-man","rhino"),Hand:[],Upgrades:["01008"]));
var suitInstance=state.Zones[Zone.Upgrades].Single();
state.Cards[suitInstance].Counters.Clear();
state.Cards[suitInstance].Counters["threat"]=4;
foreach(var face in new[]{"50035a","50035b","50035a"})
{
    state.Cards[suitInstance]=state.Cards[suitInstance] with {DefinitionId=face};
    state=engine.Restore(engine.Checkpoint(state));
    var suitDto=Player(Check()).GetProperty("upgrades").EnumerateArray().Single();
    Assert(suitDto.GetProperty("uniqueId").GetString()==suitInstance && suitDto.GetProperty("cardId").GetString()==face,"Suit instance and active face");
    var token=suitDto.GetProperty("tokens").EnumerateArray().Single();
    Assert(token.GetProperty("type").GetString()=="Threat" && token.GetProperty("count").GetInt32()==4,"Suit threat survives flip and restore");
}
Console.WriteLine("C21.3 frozen DTO checks passed for the two suit faces and threat.");
state=engine.Create("c21-cells",7,setup:GameSetup.Default with {Scenario="modok",Modules=["scientist_supreme"]});
var cellBoard=Check();
Assert(cellBoard.GetProperty("holdingCellDeckCount").GetInt32()==4,"Holding Cell deck count");
var topCell=cellBoard.GetProperty("environments").EnumerateArray().Single(c=>c.GetProperty("cardId").GetString() is "50105a" or "50106a" or "50107a" or "50108a");
Assert(topCell.GetProperty("tokens").EnumerateArray().Single().GetProperty("count").GetInt32()==2,"Faceup cell has two locks");
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
SettleProjected();
state.Queue.Insert(0,new(EffectKind.Damage,state.Player.IdentityId,state.Villain.CardId,40));
state.Acknowledgment=new(Operations.NextId(state),"Test","Unlock",[]);
Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment.Id));
SettleProjected();
var freed=Player(Check()).GetProperty("allies").EnumerateArray().Single(a=>a.GetProperty("uniqueId").GetString()==topCell.GetProperty("uniqueId").GetString());
Assert(freed.GetProperty("cardId").GetString()==topCell.GetProperty("cardId").GetString()![..^1]+"b" && Check().GetProperty("holdingCellDeckCount").GetInt32()==3,"Freed ally retains cell instance");
Console.WriteLine("C21.6 Holding Cell projection passed.");
state=engine.Create("c23-gaze",55,setup:GameSetup.Default with {Scenario="enchantress",Modules=["trickster_magic"]});
var gazeId=state.Zones[Zone.Attachments].Single();
var gazeSnapshot=projection.Snapshot(state).GetRawText();
var gazeCard=state.Cards[gazeId];
state.Cards[gazeId]=gazeCard with {DefinitionId=gazeCard.DefinitionId=="55007a"?"55011a":"55007a"};
Assert(gazeSnapshot==projection.Snapshot(state).GetRawText(),"Hidden reverse must not affect the public snapshot");
state.Cards[gazeId]=gazeCard;
gazeCard.Counters["charm"]=4;
var gazeDto=Player(Check()).GetProperty("identityAttachments")[0];
Assert(gazeDto.GetProperty("hideFlipSide").GetBoolean() && gazeDto.GetProperty("cardId").GetString()=="55007a" &&
    gazeDto.GetProperty("tokens")[0].GetProperty("count").GetInt32()==4,"Hidden gaze and charm counters");
Console.WriteLine("C23.2 hidden attachment projection passed.");
state=engine.Create("c23-avatar",55,setup:GameSetup.Default with {Scenario="god-of-lies",Modules=["trickster_magic"]});
var avatarWire=Check();
var hiddenAvatars=state.Zones[Zone.SetAside].Where(c=>engine.Definition(state,c).Name.StartsWith("Loki the ")).ToList();
Assert(hiddenAvatars.Count==3 && hiddenAvatars.All(c=>!avatarWire.GetRawText().Contains(state.Cards[c].DefinitionId) && !avatarWire.GetRawText().Contains(c)),"Set-aside avatars stay concealed");
Assert(avatarWire.GetProperty("villain").GetProperty("health").GetInt32()==15 &&
    avatarWire.GetProperty("environments").GetArrayLength()==4,"Only the active avatar and synergy environments are in play");
Console.WriteLine("C23.3 avatar projection passed.");
state=engine.Create("c21-evidence",7,setup:GameSetup.Default with {Scenario="baron-zemo",Modules=["scientist_supreme","s.h.i.e.l.d."]});
var publicDossier=Check().GetProperty("evidence");
Assert(publicDossier.GetProperty("aimSealed").GetInt32()==3 && publicDossier.GetProperty("shieldRemaining").GetInt32()==6,"Envelope counts");
Assert(publicDossier.GetProperty("moleName").ValueKind==JsonValueKind.Null && publicDossier.GetProperty("rows").GetArrayLength()==3 &&
    publicDossier.GetProperty("rows").EnumerateArray().All(r=>r.GetProperty("items").GetArrayLength()==3 &&
        r.GetProperty("items").EnumerateArray().All(i=>!i.GetProperty("ruledOut").GetBoolean())),"Three full evidence categories");
var beforeSwap=projection.Snapshot(state).GetRawText();
var evidence=state.Evidence!;
(evidence.Sealed[0],evidence.Remaining[0])=(evidence.Remaining[0],evidence.Sealed[0]);
Assert(projection.Snapshot(state).GetRawText()==beforeSwap,"Sealed choices do not affect public snapshot or log");
(evidence.Sealed[0],evidence.Remaining[0])=(evidence.Remaining[0],evidence.Sealed[0]);
var memberIds=Check().GetProperty("environments").EnumerateArray().Select(c=>c.GetProperty("uniqueId").GetString()).ToHashSet();
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
Apply(new(CommandKind.EndTurn,state.Player.Id));
Apply(new(CommandKind.ConfirmDiscard,state.Player.Id));
void ChooseEvidence(string value)
{
    var choice=state.Decision!;
    Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:choice.Id,ChoiceId:choice.Options.Single(o=>o.Value==value).Id));
}
ChooseEvidence("accuse");
ChooseEvidence(string.Join("-",evidence.Sealed));
var revealedBoard=Check();
Assert(revealedBoard.GetProperty("evidence").GetProperty("moleName").GetString()!=null &&
    revealedBoard.GetProperty("villain").GetProperty("attachments").EnumerateArray().Count(c=>memberIds.Contains(c.GetProperty("uniqueId").GetString()))==1,"Unmasked mole moved to villain attachments");
Console.WriteLine("C21.8 Evidence dossier privacy passed.");
// C20.1: Iceman's set-aside kit (six Frostbites) is its own pile, apart from the nemesis set; Ice Wall (a support)
// shows its accumulated damage as a Damage token, and a Frostbite attached to an enemy shows on that enemy.
state=engine.Create("contract-iceman",2,setup:engine.Catalog.FirstSetup((h,_)=>h=="iceman","rhino")!);
var icemanAside=Check().GetProperty("setAside").EnumerateArray().ToList();
Assert(icemanAside.Select(g=>g.GetProperty("label").GetString()).SequenceEqual(new[]{"Villain Stages","Nemesis Set","Frostbite"}),"Iceman set-aside splits the Frostbite kit from the nemesis set");
Assert(icemanAside[1].GetProperty("cards").GetArrayLength()==5&&icemanAside[2].GetProperty("cards").GetArrayLength()==6,"Five nemesis cards and six Frostbites, in their piles");
state=engine.CreateSandbox("iceman-wall",new("iceman-wall","Ice Wall","",new("iceman","rhino"),Hand:[],Supports:["46008"]));
state.Cards[state.Zones[Zone.Supports][0]].Damage=5;
Assert(Player(Check()).GetProperty("supports")[0].GetProperty("tokens").EnumerateArray().Single(t=>t.GetProperty("type").GetString()=="Damage").GetProperty("count").GetInt32()==5,"Ice Wall damage token");
var frost=state.Zones[Zone.SetAside].First(id=>state.Cards[id].DefinitionId=="46002");
Operations.Move(state,frost,Zone.Upgrades);state.Cards[frost].AttachedTo=state.Villain.CardId;
Assert(Check().GetProperty("villain").GetProperty("attachments").EnumerateArray().Any(c=>c.GetProperty("cardId").GetString()=="46002"),"Frostbite attached to the enemy shows on it");
Console.WriteLine("C20.1 frozen DTO checks passed: the Frostbite kit pile, Ice Wall damage tokens and an enemy-attached Frostbite.");
state=engine.CreateSandbox("falcon",new("falcon","Falcon","",new("falcon","rhino"),Hand:[]));
var eagle=Check();
Assert(eagle.GetProperty("canPeekEncounterTop").GetBoolean() &&
    eagle.GetProperty("topEncounterCard").GetProperty("cardId").GetString()==state.Cards[state.Zones[Zone.EncounterDeck][0]].DefinitionId,
    "Falcon sees the encounter top");
state.Cards[state.Player.IdentityId].Counters["blank-until-villain-phase"]=1;
Assert(!Check().GetProperty("canPeekEncounterTop").GetBoolean(),"Blanked Falcon");
state.Cards[state.Player.IdentityId].Counters.Remove("blank-until-villain-phase");
state.Phase=Phase.Villain;
Assert(!Check().GetProperty("canPeekEncounterTop").GetBoolean(),"Villain phase hides the encounter top");
state=engine.CreateSandbox("sam",new("sam","Sam","",new("falcon","rhino"),Form:"alter-ego",Hand:[]));
Assert(!Check().GetProperty("canPeekEncounterTop").GetBoolean(),"Alter-ego hides the encounter top");
state=engine.CreateSandbox("silk",new("silk","Silk","",new("silk","rhino",["bomb_scare"]),Hand:[]));
var silkTuck=state.Zones[Zone.EncounterDeck].First();
Operations.Move(state,silkTuck,Zone.Captured);state.Cards[silkTuck].AttachedTo=state.Player.IdentityId;
var silkDto=Player(Check()).GetProperty("identityAttachments")[0];
Assert(silkDto.GetProperty("faceUp").GetBoolean() && silkDto.GetProperty("cardId").GetString()==state.Cards[silkTuck].DefinitionId &&
    !silkDto.GetProperty("imageUrl").GetString()!.Contains("card-back"),"Silk shows the tucked encounter face");
state=engine.CreateSandbox("raft",new("raft","Raft","",new("black-panther-shuri","rhino",["bomb_scare"]),Hand:[],Supports:["51018"]));
var raft=state.Zones[Zone.Supports].Single(c=>state.Cards[c].DefinitionId=="51018");
var prisoner=state.Zones[Zone.EncounterDeck].First(c=>engine.Definition(state,c).Type=="minion");
Operations.Move(state,prisoner,Zone.Captured);
state.Cards[prisoner].AttachedTo=raft;
var raftDto=Player(Check()).GetProperty("supports").EnumerateArray().Single(c=>c.GetProperty("cardId").GetString()=="51018");
var tuckedMinion=raftDto.GetProperty("attachedCards")[0];
Assert(tuckedMinion.GetProperty("faceUp").GetBoolean() && tuckedMinion.GetProperty("cardId").GetString()==state.Cards[prisoner].DefinitionId &&
    tuckedMinion.GetProperty("name").GetString()==engine.Definition(state,prisoner).Name,"The Raft shows a faceup minion");
state=engine.CreateSandbox("tuck",new("tuck","Gambit","",new("nightcrawler","rhino"),Hand:[],Allies:["48021"],Upgrades:["48006"]));
var gambitTuckId=state.Zones[Zone.EncounterDeck][0];
Operations.Move(state,gambitTuckId,Zone.Captured);
state.Cards[gambitTuckId].AttachedTo=state.Zones[Zone.Allies][0];
state.Cards[state.Zones[Zone.Upgrades][0]].AttachedTo=state.Villain.CardId;
var tuckView=Check();
var gambitField=Player(tuckView).GetProperty("allies")[0].GetProperty("attachedCards")[0];
Assert(gambitField.GetProperty("boostIcons").GetInt32()==engine.Definition(state,gambitTuckId).Boost && gambitField.GetProperty("cardId").GetString()=="","Tuck projects printed boost icons without exposing encounter text");
Assert(tuckView.GetProperty("villain").GetProperty("attachments").EnumerateArray().Any(c=>c.GetProperty("cardId").GetString()=="48006"),"Bamf projects on the enemy");

// C7.1: an obligation that stays in your play area (Kang's Weakened) shows in the player's Obligations zone.
state=engine.Create("contract-kang",5,setup:new GameSetup("spider-man","spider-man-justice-core","kang","standard",["temporal"]));
var weakenedId=state.Cards.Values.First(c=>c.DefinitionId=="11018").Id;Operations.Move(state,weakenedId,Zone.Supports);
var kangWire=Check();var kangPlayer=Player(kangWire);
Assert(kangPlayer.GetProperty("obligations").EnumerateArray().Single().GetProperty("cardId").GetString()=="11018"&&!kangPlayer.GetProperty("supports").EnumerateArray().Any(c=>c.GetProperty("cardId").GetString()=="11018"),"Weakened in the Obligations zone, not the supports");
Console.WriteLine("C7.1 frozen DTO checks passed: obligations in their own zone.");

// C7.3: Ant-Man's three-sided identity: the client's third-form flag, the hero art of the current hero face, and the
// form choice as named target options (live TargetOptionDto) that the change-form action accepts.
state=engine.Create("contract-ant-man",5,setup:new GameSetup("ant-man","ant-man-leadership","rhino","standard",["bomb_scare"]));
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
var antWire=Check();var antPlayer=Player(antWire);
var changeForm=antWire.GetProperty("availableActions").EnumerateArray().Single(a=>a.GetProperty("actionType").GetString()=="ChangeForm");
var formOptions=changeForm.GetProperty("targetOptions").EnumerateArray().Select(o=>(o.GetProperty("targetId").GetString(),o.GetProperty("targetName").GetString())).ToList();
Assert(antPlayer.GetProperty("identityHasThirdForm").GetBoolean()&&formOptions.SequenceEqual([("12001a","Ant-Man (Tiny)"),("12001c","Ant-Man (Giant)")]),"Scott Lang offers the Tiny and Giant forms: "+string.Join(",",formOptions));
Apply(new(CommandKind.ChangeForm,state.Player.Id,TargetId:"12001c"));
antPlayer=Player(Check());
Assert(antPlayer.GetProperty("isHeroForm").GetBoolean()&&antPlayer.GetProperty("heroImageUrl").GetString()!.Contains("12001c")&&antPlayer.GetProperty("identityCardId").GetString()=="12001c","Giant Ant-Man with his art");
Console.WriteLine("C7.3 frozen DTO checks passed: a three-sided identity's form choice.");

// C18.2 uses separate hero names on the same three-sided identity.
state=engine.Create("contract-angel",11,setup:new GameSetup("angel","angel-protection","rhino","standard",["bomb_scare"]));
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
var angelWire=Check();
var wings=angelWire.GetProperty("availableActions").EnumerateArray().Single(a=>a.GetProperty("actionType").GetString()=="ChangeForm");
Assert(Player(angelWire).GetProperty("identityHasThirdForm").GetBoolean() &&
    wings.GetProperty("targetOptions").EnumerateArray().Select(o=>o.GetProperty("targetId").GetString()).SequenceEqual(["42001a","42001c"]), "Both hero faces offered");
Apply(new(CommandKind.ChangeForm,state.Player.Id,TargetId:"42001c"));
var archangel=Player(Check());
Assert(archangel.GetProperty("identityCardId").GetString()=="42001c" && archangel.GetProperty("heroImageUrl").GetString()!.Contains("42001c"), "Archangel art and face");

// Cycle 7 reuses the ordinary upgrade, typed token and pending choice fields.
state=engine.Create("contract-x23",11,setup:new GameSetup("x23","x23-aggression","rhino","standard",["bomb_scare"]));
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
Assert(Player(Check()).GetProperty("upgrades").EnumerateArray().Single().GetProperty("cardId").GetString()=="43002","Claws after setup");
state=engine.Create("contract-pink",11,setup:new GameSetup("deadpool","deadpool-pool","rhino","standard",["bomb_scare"]));
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
var pinkAlly=Put("44013",Zone.Allies);
var boardId=Operations.NextId(state);
state.Cards[boardId]=new(boardId,"44057",state.Player.Id,Zone.Upgrades);
state.Zones[Zone.Upgrades].Add(boardId);
state.Cards[boardId].Counters["space-4"]=1;
var pinkPlayer=Player(Check());
Assert(pinkPlayer.GetProperty("allies")[0].GetProperty("accelerationIcons").GetInt32()==1,"Printed ally icon");
Assert(pinkPlayer.GetProperty("upgrades")[0].GetProperty("tokens")[0].GetProperty("type").GetString()=="Space-4","Board space");
var gitGud=Put("44028",Zone.Hand);
Apply(new(CommandKind.InitiatePlay,state.Player.Id,gitGud));
var priorWire=Check().GetProperty("pendingDecision");
state=engine.Restore(engine.Checkpoint(state));
Assert(priorWire.GetProperty("cardChoiceOptions").GetArrayLength()==3 &&
    Check().GetProperty("pendingDecision").GetRawText()==priorWire.GetRawText(),"Restored prior-game answer choices");

// C7.4: Giant Wasp divides her basic attack: the client's allocation panel lists the villain and each minion, each able
// to take all of it.
state=engine.Create("contract-wasp",5,setup:new GameSetup("wasp","wasp-aggression","rhino","standard",["bomb_scare"]));
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
Apply(new(CommandKind.ChangeForm,state.Player.Id,TargetId:"13001c"));
while(state.Window is {} formWindow)Apply(new(CommandKind.Interrupt,state.Player.Id,DecisionId:formWindow.Id));
var shocker=state.Cards.Values.First(c=>c.DefinitionId=="01103").Id;Operations.Move(state,shocker,Zone.Minions);state.Villain.Status=new();
Apply(new(CommandKind.Attack,state.Player.Id,TargetId:shocker));
while(state.Window is {} powerWindow)Apply(new(CommandKind.Interrupt,state.Player.Id,DecisionId:powerWindow.Id));
var divide=Check().GetProperty("pendingDecision");
Assert(divide.GetProperty("allocationUnit").GetString()=="damage","A divided attack is not indirect damage");
var divideTargets=divide.GetProperty("indirectDamageTargets").EnumerateArray().ToList();
Assert(divide.GetProperty("decisionType").GetString()=="IndirectDamage"&&divide.GetProperty("totalIndirectDamage").GetInt32()==2&&divideTargets.Count==2
    &&divideTargets.All(t=>t.GetProperty("maxAssignable").GetInt32()==2&&!t.GetProperty("isIdentity").GetBoolean()),"Divide 2 damage between Rhino and Shocker: "+divide);
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:JsonSerializer.Serialize(new Dictionary<string,int>{[shocker]=1,[state.Villain.CardId]=1})));
Console.WriteLine("C7.4 frozen DTO checks passed: a divided basic attack in the allocation panel.");

// I9: the client lists what is left in the deck "in name order, not draw order", as it is sent: by name, never in draw
// order. A paid response names the resources it needs (Jarnbjorn: a physical), which keeps the rest of the hand open
// until they are picked.
state=engine.Create("contract-deck",5);
var deckWire=Player(Check()).GetProperty("deck").EnumerateArray().ToList();
var deckNames=deckWire.Select(c=>c.GetProperty("name").GetString()!).ToList();
Assert(deckWire.Select(c=>c.GetProperty("uniqueId").GetString()).OrderBy(x=>x).SequenceEqual(state.Zones[Zone.PlayerDeck].OrderBy(x=>x))&&deckNames.SequenceEqual(deckNames.OrderBy(x=>x,StringComparer.Ordinal)),"The deck is sent by name");
Assert(!deckWire.Select(c=>c.GetProperty("uniqueId").GetString()).SequenceEqual(state.Zones[Zone.PlayerDeck]),"Not in draw order");
state=engine.Create("contract-thor",5,setup:new GameSetup("thor","thor-aggression","rhino","standard",["bomb_scare"]));
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
Put("06019",Zone.Upgrades);
if(!state.Zones[Zone.Hand].Any(id=>engine.Definition(state,id).Resources.Any(r=>r.Symbol=="Physical")))Operations.Move(state,state.Zones[Zone.PlayerDeck].First(id=>engine.Definition(state,id).Resources.Any(r=>r.Symbol=="Physical")),Zone.Hand);
Apply(new(CommandKind.ChangeForm,state.Player.Id));
while(state.Window is {} thorWindow)Apply(new(CommandKind.Interrupt,state.Player.Id,DecisionId:thorWindow.Id));
state.Villain.Status=new();Apply(new(CommandKind.Attack,state.Player.Id,TargetId:state.Villain.CardId));
var jarnbjorn=Check().GetProperty("pendingDecision").GetProperty("interruptOptions").EnumerateArray().Single(o=>o.GetProperty("sourceCardId").GetString()=="06019");
Assert(jarnbjorn.GetProperty("cost").GetInt32()==1&&jarnbjorn.GetProperty("requirement").EnumerateArray().Select(r=>r.GetString()).SequenceEqual(["Physical"]),"Jarnbjorn needs a physical: "+jarnbjorn);
// The result screen's Stats tab: once the game is over, each player's damage, threat and cards played.
Assert(Check().GetProperty("gameStats").ValueKind==JsonValueKind.Null,"No stats before the game is over");
state=engine.Create("contract-stats",5);Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
Apply(new(CommandKind.ChangeForm,state.Player.Id));while(state.Window is {} statsWindow)Apply(new(CommandKind.Interrupt,state.Player.Id,DecisionId:statsWindow.Id));
state.Villain.Status=new();Apply(new(CommandKind.Attack,state.Player.Id,TargetId:state.Villain.CardId));
while(state.Window is {} attackWindow)Apply(new(CommandKind.Interrupt,state.Player.Id,DecisionId:attackWindow.Id));
Apply(new(CommandKind.Concede,state.Player.Id));
var stats=Check().GetProperty("gameStats");var statsPlayer=stats.GetProperty("players").EnumerateArray().Single();
Assert(stats.GetProperty("result").GetString()=="Defeat"&&statsPlayer.GetProperty("heroName").GetString()=="Spider-Man"&&statsPlayer.GetProperty("damageToVillains").GetInt32()==2&&stats.GetProperty("damageDealt").GetInt32()==2,"Spider-Man's basic attack in the Stats tab: "+stats);
Console.WriteLine("I9 frozen DTO checks passed: the deck by name, a paid response's required resources, the Stats tab.");

// C12.2: boost cards placed on an identity (Venom) are held facedown beneath it: among its attachments, "Tucked", with the
// encounter back, and nothing names them; the Bell Tower's chime counters are a typed token.
state=engine.CreateSandbox("venom-contract",new("v","Venom","",new("spider-man","venom",["down_to_earth"])));
var heldBoost=state.Zones[Zone.EncounterDeck][0];var heldName=engine.Definition(state,heldBoost).Name;
Operations.Move(state,heldBoost,Zone.Captured);state.Cards[heldBoost].AttachedTo=state.Player.IdentityId;state.Cards[heldBoost].Counters["internal:held-boost"]=1;
var tower=state.Zones[Zone.Environments].Single();state.Cards[tower].Counters["chime"]=2;
var venomDto=Check();var heldDto=Player(venomDto).GetProperty("identityAttachments").EnumerateArray().Single();
Assert(heldDto.GetProperty("type").GetString()=="Tucked"&&!heldDto.GetProperty("faceUp").GetBoolean()&&heldDto.GetProperty("imageUrl").GetString()=="/images/encounter-card-back.svg","A held boost card shows the encounter back, facedown");
Assert(heldDto.GetProperty("cardId").GetString()==""&&heldDto.GetProperty("name").GetString()=="Facedown card","A held boost card is not named");
var chime=venomDto.GetProperty("environments")[0].GetProperty("tokens")[0];
Assert(chime.GetProperty("type").GetString()=="Chime"&&chime.GetProperty("count").GetInt32()==2,"The Bell Tower's chime counters are typed");
Console.WriteLine("C12.2 frozen DTO checks passed: boost cards held on an identity, the Bell Tower's chime counters.");

// C12.3: an encounter card in a player's deck (Mysterio) shows only its back, in the deck list (listed apart, so its place
// in the name order names nothing) and as the "Top of deck" card; nothing names it.
state=engine.CreateSandbox("mysterio-contract",new("m","Mysterio","",new("spider-man","mysterio",["whispers_of_paranoia"])));
var inDeck=state.Zones[Zone.EncounterDeck][0];var inDeckName=engine.Definition(state,inDeck).Name;
Operations.Move(state,inDeck,Zone.PlayerDeck);state.Zones[Zone.PlayerDeck].Remove(inDeck);state.Zones[Zone.PlayerDeck].Insert(0,inDeck);
var mysterioDto=Check();var mysterioPlayer=Player(mysterioDto);
var listed=mysterioPlayer.GetProperty("deck").EnumerateArray().First();
Assert(listed.GetProperty("cardId").GetString()==""&&listed.GetProperty("name").GetString()=="Facedown card"&&!listed.GetProperty("faceUp").GetBoolean()&&listed.GetProperty("imageUrl").GetString()=="/images/encounter-card-back.svg","The deck lists the encounter card first, masked, with the encounter back");
var topCard=mysterioPlayer.GetProperty("revealedTopCard");
Assert(topCard.ValueKind==JsonValueKind.Object&&topCard.GetProperty("imageUrl").GetString()=="/images/encounter-card-back.svg"&&topCard.GetProperty("cardId").GetString()=="","The top of the deck shows the encounter back");
Assert(!mysterioPlayer.GetRawText().Contains(inDeckName)||state.Zones[Zone.PlayerDeck].Concat(state.Zones[Zone.Hand]).Any(x=>state.Cards[x].OwnerId!="encounter"&&engine.Definition(state,x).Name==inDeckName),"The encounter card is not named");
Console.WriteLine("C12.3 frozen DTO checks passed: encounter cards in a player's deck.");

// C19.3: the board's PlayTopCard invokes the identity, and HandPayment needs a phantom.
state=engine.Create("deck-top-contract",11,setup:engine.Catalog.FirstSetup((h,_)=>h=="magik","rhino")!);
Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
Assert(!Player(Check()).TryGetProperty("revealedTopCard",out var hiddenTop) || hiddenTop.ValueKind==JsonValueKind.Null,"Alter ego hides deck top");
var topSpell=Put("45036",Zone.PlayerDeck);
state.Zones[Zone.PlayerDeck].Remove(topSpell);
state.Zones[Zone.PlayerDeck].Insert(0,topSpell);
Apply(new(CommandKind.ChangeForm,state.Player.Id));
var magicPlayer=Player(Check());
Assert(magicPlayer.GetProperty("revealedTopCardPlayable").GetBoolean() &&
    magicPlayer.GetProperty("revealedTopCard").GetProperty("uniqueId").GetString()==topSpell,"Playable top spell");
Apply(new(CommandKind.UseAbility,state.Player.Id,state.Player.IdentityId));
var magicPayment=Player(Check());
Assert(magicPayment.GetProperty("revealedTopCard").GetProperty("uniqueId").GetString()!=topSpell &&
    magicPayment.GetProperty("hand").EnumerateArray().Any(c=>c.GetProperty("uniqueId").GetString()==topSpell && c.GetProperty("isPhantom").GetBoolean()),"Top payment");
Apply(new(CommandKind.CancelPayment,state.Player.Id));
Assert(Player(Check()).GetProperty("revealedTopCardPlayable").GetBoolean(),"Restored after cancel");

// C12.5: Venom Goblin's three main schemes, the glider counter on one, and each scheme's own acceleration tokens, typed.
state=engine.Create("venom-goblin-contract",7,setup:engine.Catalog.Setups.First(x=>x.Scenario=="venom-goblin"));
var lowerScheme=state.GliderlessMainSchemes!.Single(m=>state.Cards[m.CardId].DefinitionId=="27117a").CardId;state.Cards[lowerScheme].Counters[GameEngine.SchemeAcceleration]=1;
var gliderDto=Check().GetProperty("mainSchemes");
Assert(gliderDto.GetArrayLength()==3,"Three main schemes");
string TokenTypes(JsonElement scheme)=>string.Join(",",scheme.GetProperty("tokens").EnumerateArray().Select(x=>x.GetProperty("type").GetString()+":"+x.GetProperty("count").GetInt32()));
var byName=gliderDto.EnumerateArray().ToDictionary(x=>x.GetProperty("name").GetString()!,TokenTypes);
Assert(byName["Midtown Manhattan C"]=="Glider:1"&&byName["Lower Manhattan B"]=="Acceleration:1"&&byName["Upper Manhattan D"]=="","The glider on Midtown; Lower's own acceleration token: "+string.Join(" ; ",byName));
Assert(gliderDto.EnumerateArray().All(x=>!x.GetProperty("isFinalStage").GetBoolean()),"No Symbiote environment yet: completing a scheme does not lose, so none is the final stage");
var flipped=state.GliderlessMainSchemes!.Single(m=>state.Cards[m.CardId].DefinitionId=="27119a").CardId;state.GliderlessMainSchemes!.RemoveAll(m=>m.CardId==flipped);
Operations.Move(state,flipped,Zone.Environments);state.Cards[flipped]=state.Cards[flipped] with {DefinitionId="27119b"};
Assert(Check().GetProperty("mainSchemes").EnumerateArray().All(x=>x.GetProperty("isFinalStage").GetBoolean()),"With one Symbiote environment, each remaining scheme is the last");
Console.WriteLine("C12.5 frozen DTO checks passed: three main schemes, the glider counter, per-scheme acceleration tokens, the final stage.");

// C12.6: an event George Stacy holds facedown is listed beside the hand as a phantom, face up for its owner; out of play it
// shows only its back.
state=engine.Create("ghost-spider-contract",7,setup:engine.Catalog.Setups.First(x=>x.Identity=="ghost-spider"));
state=engine.Apply(state,new Command(CommandKind.Mulligan,state.Player.Id,CardIds:[])).State;
var georgeCard=state.Cards.Values.First(x=>x.DefinitionId=="27007").Id;Operations.Move(state,georgeCard,Zone.Supports);state.Cards[georgeCard].Ready=true;
var heldKick=state.Cards.Values.First(x=>x.DefinitionId=="27002").Id;Operations.Move(state,heldKick,Zone.Captured);state.Cards[heldKick].AttachedTo=georgeCard;
var georgeDto=Player(Check());
var heldPhantom=georgeDto.GetProperty("hand").EnumerateArray().FirstOrDefault(x=>x.GetProperty("uniqueId").GetString()==heldKick);
Assert(heldPhantom.ValueKind==JsonValueKind.Object&&heldPhantom.GetProperty("isPhantom").GetBoolean()&&heldPhantom.GetProperty("faceUp").GetBoolean()&&heldPhantom.GetProperty("cardId").GetString()=="27002","George Stacy's held event is a face-up phantom beside the hand");
Console.WriteLine("C12.6 frozen DTO checks passed: an event held facedown by George Stacy, playable as if from hand.");

state=engine.CreateSandbox("weather-contract",new("weather","Weather","",new("storm","rhino",["shadow_king"])));
var weather=Player(Check());
Assert(weather.GetProperty("weatherDeckCount").GetInt32()==3 &&
    weather.GetProperty("weatherDeck").EnumerateArray().Select(c=>c.GetProperty("cardId").GetString()).Order().SequenceEqual(new[]{"36003","36004","36005"}),
    "Weather deck excludes the active Clear Skies");
Apply(new(CommandKind.UseAbility,state.Player.Id,state.Player.IdentityId));
state=engine.Restore(engine.Checkpoint(state));
var swap=state.Decision!;
Apply(new(CommandKind.Choose,state.Player.Id,DecisionId:swap.Id,ChoiceId:swap.Options.Single(o=>state.Cards[o.Value].DefinitionId=="36004").Id));
Assert(Player(Check()).GetProperty("weatherDeck").EnumerateArray().Any(c=>c.GetProperty("cardId").GetString()=="36002"),"Clear Skies returned to the deck");
Console.WriteLine("C15.4 weather deck and restored swap passed.");
state=engine.CreateSandbox("charge-contract",new("charge","Charge","",new("gambit","rhino",["exodus"]),IdentityCounters:new(){{"charge",2}}));
Apply(new(CommandKind.UseAbility,state.Player.Id,state.Player.IdentityId));
var chargeToken=Player(Check()).GetProperty("tokens").EnumerateArray().Single(t=>t.GetProperty("type").GetString()=="Charge");
Assert(chargeToken.GetProperty("count").GetInt32()==3,"Charged identity token");
Console.WriteLine("C15.5 identity Charge token passed.");

// G4: deck builder replies decode as the pinned client's contracts, with no field the client does not know.
await DeckBuilderContracts();
async Task DeckBuilderContracts()
{
    var strict=new JsonSerializerOptions(JsonSerializerDefaults.Web){UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow};
    var temp=Directory.CreateTempSubdirectory("mc-contract-decks-");
    try
    {
        var adapter=new EngineAdapter(root,new NoPublisher(),5,null,Path.Combine(temp.FullName,"decks"));
        async Task<JsonElement> Call(string method,string path,object? body=null)
        {
            var reply=await adapter.HandleAsync(new(method,path,body is null?null:JsonSerializer.SerializeToElement(body,WireJson.Web),"profile:contract"),default);
            Assert(reply.StatusCode==200,path+": "+reply.Payload);return reply.Payload;
        }
        T Decode<T>(JsonElement e)=>e.Deserialize<T>(strict)??throw new Exception("Missing "+typeof(T).Name);
        var catalog=Decode<MarvelChampions.Web.Shared.Contracts.DeckCatalogDto>(await Call("GET","/api/deck-builder/catalog"));
        Assert(catalog.Heroes.Count>=13&&catalog.Cards.Count>100&&catalog.Heroes.All(h=>h.Faces.Count==2&&h.SignatureCards.Count>0),"Deck catalog");
        var deckIds=(await Call("GET","/api/precons/catalog")).EnumerateArray().Select(d=>d.GetProperty("deckId").GetInt64()).ToList();
        Assert(deckIds.All(id=>id>0) && deckIds.Distinct().Count()==deckIds.Count, "Precon selections need distinct positive IDs");
        var imported=Decode<MarvelChampions.Web.Shared.Contracts.BuilderImportDto>(await Call("POST","/api/deck-builder/import",new{deckId=31300}));
        Assert(imported.Draft is {HeroName:"Spider-Man"}&&imported.Error is null,"Builder import");
        var legality=Decode<MarvelChampions.Web.Shared.Contracts.DeckLegalityDto>(await Call("POST","/api/deck-builder/validate",imported.Draft));
        Assert(legality.IsLegal&&legality.CountedCards==40,"Deck legality");
        var problems=Decode<MarvelChampions.Web.Shared.Contracts.DeckLegalityDto>(await Call("POST","/api/deck-builder/validate",new{heroName="Spider-Man",aspect="Justice",aspects=new[]{"Justice"},name="x",slots=new Dictionary<string,int>()}));
        Assert(!problems.IsLegal&&problems.Problems.Single().Severity==MarvelChampions.Web.Shared.Contracts.DeckProblemSeverity.Error,"Deck problems");
        var saved=Decode<MarvelChampions.Web.Shared.Contracts.SavedDraftDto>(await Call("POST","/api/deck-builder/decks",new{id=(Guid?)null,draft=imported.Draft}));
        Assert(Decode<List<MarvelChampions.Web.Shared.Contracts.SavedDraftDto>>(await Call("GET","/api/deck-builder/decks")).Single().Id==saved.Id,"Saved decks");
    }
    finally{temp.Delete(true);}
    Console.WriteLine("G4 frozen DTO checks passed: deck catalog, import, legality and saved decks.");
}

// G2: campaign replies decode as the pinned client's campaign contracts, with no field the client does not know.
// A local function: the pinned assembly loads at run time, after Main is compiled.
await CampaignContracts();
async Task CampaignContracts()
{
    var strict=new JsonSerializerOptions(JsonSerializerDefaults.Web){UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow};
    var temp=Directory.CreateTempSubdirectory("mc-contract-campaigns-");
    try
    {
        // A run that won chapter 2 (as its victory steps leave it): a pending Condition choice, log and deck changes.
        Directory.CreateDirectory(Path.Combine(temp.FullName,"campaigns"));
        File.WriteAllText(Path.Combine(temp.FullName,"campaigns","7.json"),JsonSerializer.Serialize(new StoredCampaignRun{Owner="profile:contract",Run=new CampaignRun{Id=7,CampaignId="rise-of-red-skull",ChapterIndex=2,Attempts=3,CreatedAt=DateTime.UtcNow,
            Seats=[new(){Identity="spider-man",DeckId="spider-man-justice-core",Aspect="justice",Added=["04156","04100"],Banned=["01002"]}],
            Log=[new(){Key="identity",Value="spider-man",Label="Spider-Man",Seat=1},new(){Key="delay",Value="2",Label="2 delay counters"}],
            Choices=[new(){Key="condition",Label="You may choose a Basic Condition.",Optional=true,DistinctAcrossSeats=true,Options=[new("04161a","Defense Upgrade",["04161a"])]}],
            LastResult=new(){ChapterNumber=2,ChapterTitle="Absorbing Man",Won=true,Outcome="advanced",At=DateTime.UtcNow,Changes=[new("delay",null,"2 delay counters",null,"2")],DeckChanges=[new(1,"added","04100"),new(1,"banned","01002"),new(1,"removed","04155")]}}},WireJson.Web));
        // C8.8: an expert Galaxy's Most Wanted run after chapter 1, with units, a market card and hit points to heal.
        File.WriteAllText(Path.Combine(temp.FullName,"campaigns","8.json"),JsonSerializer.Serialize(new StoredCampaignRun{Owner="profile:contract",Run=new CampaignRun{Id=8,CampaignId="galaxys-most-wanted",Expert=true,ExpertTier=1,ChapterIndex=1,CreatedAt=DateTime.UtcNow,
            Seats=[new(){Identity="spider-man",DeckId="spider-man-justice-core",Aspect="justice",Units=6,RemainingHitPoints=5,Added=["16150"],Locked=["01088","aspect:justice"]}],
            Log=[new(){Key="identity",Value="spider-man",Label="Spider-Man",Seat=1},new(){Key="units",Value="6",Label="6",Seat=1}]}},WireJson.Web));
        var adapter=new EngineAdapter(root,new NoPublisher(),5,null,null,null,Path.Combine(temp.FullName,"campaigns"));
        async Task<JsonElement> Call(string method,string path,object? body=null)
        {
            var reply=await adapter.HandleAsync(new(method,path,body is null?null:JsonSerializer.SerializeToElement(body,WireJson.Web),"profile:contract"),default);
            Assert(reply.StatusCode==200,path+": "+reply.Payload);return reply.Payload;
        }
        T Decode<T>(JsonElement e)=>e.Deserialize<T>(strict)??throw new Exception("Missing "+typeof(T).Name);
        Assert(Decode<List<MarvelChampions.Web.Shared.Contracts.CampaignSummaryDto>>(await Call("GET","/api/campaigns")) is {Count:9} summaries&&summaries.Count(x=>x.ChapterCount==5)==8&&summaries.Count(x=>x.ChapterCount==3)==1,"Campaign summaries");
        Assert(Decode<MarvelChampions.Web.Shared.Contracts.CampaignDetailDto>(await Call("GET","/api/campaigns/mutant-genesis")).Chapters.Count==5,"Mutant Genesis campaign detail");
        Assert(Decode<MarvelChampions.Web.Shared.Contracts.CampaignDetailDto>(await Call("GET","/api/campaigns/mojomania")).Chapters.Count==3,"MojoMania campaign detail");
        Assert(Decode<MarvelChampions.Web.Shared.Contracts.CampaignDetailDto>(await Call("GET","/api/campaigns/next-evolution")).Chapters.Count==5,"NeXt Evolution campaign detail");
        Assert(Decode<MarvelChampions.Web.Shared.Contracts.CampaignDetailDto>(await Call("GET","/api/campaigns/mad-titans-shadow")).Chapters.Count==5,"The Mad Titan's Shadow campaign detail");
        Assert(Decode<MarvelChampions.Web.Shared.Contracts.CampaignDetailDto>(await Call("GET","/api/campaigns/rise-of-red-skull")).Chapters.Count==5,"Campaign detail");
        var started=Decode<MarvelChampions.Web.Shared.Contracts.CampaignRunDto>(await Call("POST","/api/campaigns/start",new{campaignId="rise-of-red-skull",expert=false,deckRestrictions=false,name=(string?)null,standardTier=1,expertTier=0,anotherRun=true}));
        var launched=Decode<MarvelChampions.Web.Shared.Contracts.LaunchChapterResponse>(await Call("POST",$"/api/campaigns/runs/{started.Id}/launch",new{campaignId="rise-of-red-skull",seats=new[]{new{heroName="Spider-Man",aspect="justice",deckId=31300,preconId=(string?)null,picks=new Dictionary<string,string>()}}}));
        await Call("POST",$"/api/game/{launched.GameId}/concede");
        var postGame=Decode<MarvelChampions.Web.Shared.Contracts.PostGameContextDto>(await Call("GET",$"/api/post-game/{launched.GameId}"));
        Assert(postGame.CampaignRunId==started.Id,"Post-game campaign link");
        // I9: the result screen names the sets the game used.
        Assert(postGame.DifficultySets.SequenceEqual(["Standard I"])&&postGame.ModularSets.Count>0,"Post-game sets: "+string.Join(", ",postGame.DifficultySets.Concat(postGame.ModularSets)));
        Assert(Decode<MarvelChampions.Web.Shared.Contracts.CampaignInterludeDto>(await Call("GET",$"/api/campaigns/runs/{started.Id}/interlude")).Run.LastResult!.Outcome=="replay","Replay interlude");
        var interlude=Decode<MarvelChampions.Web.Shared.Contracts.CampaignInterludeDto>(await Call("POST","/api/campaigns/runs/7/interlude/decide",new{key="condition",seat=1,value="04161a"}));
        Assert(interlude.Choices.Single().Decision=="04161a"&&interlude.Run.Seats.Single().Overlay.Banned.Single()=="Black Cat"&&interlude.Run.LastResult!.DeckChanges.Count==2,"Interlude choice, overlay and deck changes");
        Assert(Decode<MarvelChampions.Web.Shared.Contracts.CampaignDetailDto>(await Call("GET","/api/campaigns/runs/7")).Runs.Count==2,"Run detail");
        Assert(Decode<List<MarvelChampions.Web.Shared.Contracts.CampaignRunDto>>(await Call("GET","/api/campaigns/runs")).Count==3,"Run list");
        // C8.8: The Market and the expert deck lock.
        Assert(Decode<MarvelChampions.Web.Shared.Contracts.CampaignDetailDto>(await Call("GET","/api/campaigns/galaxys-most-wanted")).ExpertDeckLock=="mandatory","Expert deck lock: mandatory");
        var market=Decode<MarvelChampions.Web.Shared.Contracts.CampaignInterludeDto>(await Call("GET","/api/campaigns/runs/8/interlude")).Market!;
        Assert(market.Open&&market.HealOffered&&market.Cards.Count==28&&market.Seats.Single() is {Units:6,CanHeal:true,RemainingHitPoints:5} seat&&seat.Owned.Single()=="16150","Market: open, 28 cards, the seat's units and heal");
        var bought=Decode<MarvelChampions.Web.Shared.Contracts.CampaignInterludeDto>(await Call("POST","/api/campaigns/runs/8/market",new{seat=1,action="buy",code="16166"}));
        Assert(bought.Market!.Seats.Single() is {Units:1} after&&after.Returnable.Single()=="16166"&&bought.Market.Cards.Single(c=>c.Code=="16166").OwnedBySeat==1,"Bought Ardent Resolve for 5 units; returnable");
        var healed=Decode<MarvelChampions.Web.Shared.Contracts.CampaignInterludeDto>(await Call("POST","/api/campaigns/runs/8/market",new{seat=1,action="heal",code=(string?)null}));
        var agency=Decode<MarvelChampions.Web.Shared.Contracts.CampaignRunDto>(await Call("POST","/api/campaigns/start",new{campaignId="agents-of-shield",expert=false,standardTier=1,expertTier=0,anotherRun=true}));
        using(var file=JsonDocument.Parse(agency.Log.Single(l=>l.Key.EndsWith("Dossier")).Value))
        {
            var view=file.RootElement;
            Assert(view.GetProperty("ShieldRemaining").GetInt32()==6 && !view.GetProperty("Revealed").GetBoolean() &&
                view.GetProperty("Solution").ValueKind==JsonValueKind.Null && view.GetProperty("Members").EnumerateArray().Sum(m=>m.GetProperty("Combos").GetArrayLength())==27,"Blind Executive Board dossier");
        }

        Assert(healed.Market!.Seats.Single() is {Units:0,HealPaid:true}&&healed.Run.Seats.Single().Overlay.DeckLocked,"Healed for 1 unit; the deck is locked");

        // Offline Edition client pages: Cards library, Records, Achievements, Nameplates.
        var libIndex=Decode<MarvelChampions.Web.Shared.Contracts.CardLibraryIndexDto>(await Call("GET","/api/library"));
        Assert(libIndex.Heroes.Count==engine.Catalog.SupportedIdentityList.Count&&libIndex.Villains.Count==engine.Catalog.SupportedScenarioList.Count&&libIndex.Sets.Count>=60,$"Library index counts: {libIndex.Heroes.Count}/{libIndex.Villains.Count}/{libIndex.Sets.Count}");
        var heroDetail=Decode<MarvelChampions.Web.Shared.Contracts.CardLibraryDetailDto>((await adapter.HandleAsync(new("GET","/api/library/hero",null,"profile:contract"){Query=new Dictionary<string,string>{["name"]="Spider-Man"}},default)).Payload);
        Assert(heroDetail.Kind=="hero"&&heroDetail.Sections.Count>=3,"Hero library detail");
        var villainDetail=Decode<MarvelChampions.Web.Shared.Contracts.CardLibraryDetailDto>(await Call("GET","/api/library/villain/rhino"));
        Assert(villainDetail.Kind=="villain"&&villainDetail.Sections.Count>=3&&villainDetail.Related.Count>=1,"Villain library detail");
        var modDetail=Decode<MarvelChampions.Web.Shared.Contracts.CardLibraryDetailDto>(await Call("GET","/api/library/set/bomb_scare"));
        Assert(modDetail.Kind=="set"&&modDetail.Sections[0].Cards.Count>0,"Modular set library detail");
        var aspectDetail=Decode<MarvelChampions.Web.Shared.Contracts.CardLibraryDetailDto>(await Call("GET","/api/library/set/aspect:justice"));
        Assert(aspectDetail.Kind=="set"&&aspectDetail.Sections[0].Cards.Count>10,"Aspect set library detail");
        var heroRecords=Decode<List<MarvelChampions.Web.Shared.Contracts.HeroRecordDto>>(await Call("GET","/api/records/heroes"));
        Assert(heroRecords.Any(r=>r.HeroName=="Spider-Man"&&r.Losses>=1),"Hero records from local history");
        var personalBests=Decode<List<MarvelChampions.Web.Shared.Contracts.PersonalBestDto>>(await Call("GET","/api/records/personal-bests"));
        Assert(personalBests is not null,"Personal bests list");
        await Call("POST","/api/achievements/progress",new{achievementId="first_win",amount=1,increment=true});
        await Call("POST","/api/achievements/unlock",new{achievementId="first_win"});
        var achProgress=await Call("GET","/api/achievements/progress");
        Assert(achProgress.GetProperty("first_win").GetProperty("isUnlocked").GetBoolean(),"Achievement unlock persisted");
        var nameplates=Decode<MarvelChampions.Web.Shared.Contracts.MyNameplatesDto>(await Call("GET","/api/nameplates/me"));
        Assert(nameplates.Heroes.Count==engine.Catalog.SupportedIdentityList.Count&&nameplates.Villains.Count==engine.Catalog.SupportedScenarioList.Count&&nameplates.Available==(engine.Catalog.SupportedIdentityList.Count+engine.Catalog.SupportedScenarioList.Count)*3,"Nameplates subjects");
        var updatedNp=Decode<MarvelChampions.Web.Shared.Contracts.MyNameplatesDto>(await Call("PUT","/api/nameplates/me",new{wornTitleId="hero:spider-man:t1",hidden=true,dynamic=1}));
        Assert(updatedNp.WornTitleId=="hero:spider-man:t1"&&updatedNp.Hidden&&updatedNp.Dynamic==MarvelChampions.Web.Shared.Contracts.NameplateDynamic.Hero,"Nameplate preferences updated");
        var reportReply=await Call("POST","/api/feedback",new{gameSessionId=launched.GameId,turnNumber=1,phase="Player",category="Bug",text="Local diagnostic test",heroName="Spider-Man",villainName="Crossbones",contextJson="{\"test\":true}"});
        var reportId=reportReply.GetProperty("id").GetGuid();
        var reportFile=reportReply.GetProperty("filePath").GetString()!;
        Assert(reportId!=Guid.Empty&&File.Exists(reportFile)&&File.ReadAllText(reportFile).Contains("checkpoint"),"Local bug report saved with checkpoint");
        await Call("POST",$"/api/feedback/{reportId}/withdraw");
        Assert(!File.Exists(reportFile),"Withdrawn bug report removed");
        // Endeavor uses the frozen contracts and the same game save boundary as a host restart.
        {
            using var saves = new LocalSaveStore(Path.Combine(temp.FullName, "missions"));
            EngineAdapter Restart() => new(root, new NoPublisher(), 5, saves, Path.Combine(temp.FullName, "missions", "decks"));
            var original = adapter;
            adapter = Restart();
            const string route = "/api/endeavor/";
            async Task<Dto.EndeavorStateDto> Progress(string action = "state", object? data = null) =>
                Decode<Dto.EndeavorStateDto>(await Call(action == "state" ? "GET" : "POST", route + action, data));
            var blank = await Progress();
            Assert(!blank.HasProfile && blank.StarterHeroOptions.Count >= 5, "Endeavor starter options");
            var journey = await Progress("create", new { starterHero = "Spider-Man", startingBand = 0 });
            var library = Decode<Dto.EndeavorLibraryDto>(await Call("GET", route + "library"));
            Assert(journey.HasProfile && journey.ShopOffers.Count > 0 && library.UnlockedCount > 0 && library.Cards.Any(c => c.Buyable), "Starting library and shop");
            var builder = Decode<Dto.DeckCatalogDto>(await Call("GET", "/api/deck-builder/catalog/endeavor"));
            Assert(builder.Heroes.Count == 1 && builder.Cards.Count == library.UnlockedCount, "Builder respects unlocks");
            foreach (var deckId in new[] { 31300, 900019 })
            {
                var response = await Call("POST", "/api/challenge/validate-deck", new { deckId, endeavor = true });
                Assert(response.GetProperty("isValid").GetBoolean() == (deckId == 31300), "Endeavor validation " + response);
            }
            var focus = library.Cards.First(c => c.Buyable).Pack;
            Assert((await Progress("salvage", new { pool = focus })).SalvagePool == focus, "Salvage focus");
            var rules = new GameEngine(new Catalog(root));
            List<string> missions = [];
            async Task<Dto.EndeavorGameRewardsDto> Rewards(string id) => Decode<Dto.EndeavorGameRewardsDto>(await Call("GET", route + "game/" + id));
            for (int round = 0; round < 4; round++)
            {
                var briefing = Decode<Dto.EndeavorBriefingDto>(await Call("POST", route + "roll", new { }));
                var option = briefing.Options.Last();
                var game = Decode<Dto.PresetChallengeResponse>(await Call("POST", "/api/challenge/play-preset", new
                {
                    name = "Mission", heroId = "Spider-Man", option.VillainId, moduleIds = Array.Empty<string>(), difficulty = "Expert",
                    deckId = 31300, aspect = "justice", endeavorVtChallengeId = option.VtChallengeId, endeavorExpert = true,
                    endeavorStandardTier = round == 1 ? 2 : 1, endeavorExpertTier = 1
                }));
                var id = game.GameSessionId;
                missions.Add(id);
                Assert(!(await Rewards(id)).Applied, "No rewards before game over");
                await Call("POST", "/api/game/" + id + "/concede");
                if (round > 0)
                {
                    var save = saves.Load().Single(s => s.GameId == id);
                    var finished = rules.Restore(save.Session.Current);
                    finished.Result = "Victory";
                    await saves.WriteAsync(save with { Session = save.Session with { Current = rules.Checkpoint(finished) } });
                }
            }
            adapter = Restart();
            foreach (var id in missions)
            {
                var rewards = await Task.WhenAll(Rewards(id), Rewards(id));
                Assert(rewards.Count(r => r.Applied) == 1 && rewards.All(r => r.Cards.Count == (id == missions[0] ? 0 : 3)), "Single mission reward");
            }
            adapter = Restart();
            Assert(!(await Rewards(missions.Last())).Applied, "Reward survives restart");
            journey = await Progress();
            Assert(journey is { Wins: 3, Losses: 1, MaxBand: 1, PendingRecruitments: 1 }, $"Mission advancement {journey.Wins}/{journey.Losses}, band {journey.MaxBand}, recruits {journey.PendingRecruitments}");
            var choice = journey.RecruitChoices.First();
            Assert((await Progress("recruit", new { hero = choice })).UnlockedHeroes.Contains(choice), "Recruitment");
            var offer = (await Progress()).ShopOffers.First();
            var purchased = await Progress("shop/buy", new { cardId = offer.Id });
            Assert(!purchased.ShopOffers.Any(c => c.Id == offer.Id), "Shop purchase");
            Assert((await Progress("shop/crate")).CrateCards.Count == 3, "Crate");
            var direct = Decode<Dto.EndeavorLibraryDto>(await Call("GET", route + "library")).Cards.First(c => c.Buyable);
            var directPurchase = await Progress("shop/buy-direct", new { cardId = direct.Id });
            var wild = directPurchase.LadderHeroes.First();
            Assert((await Progress("recruit-wildcard", new { hero = wild })).UnlockedHeroes.Contains(wild), "Wildcard");
            Assert((await Progress("switch-rules")).IsClassic, "Classic rules");
            Assert(!(await Progress("reset", new { confirm = "RESET" })).HasProfile, "Reset");
            var pair = await Progress("create", new { starterHero = "Spider-Man", secondHero = blank.SecondHeroOptions.First().Name });
            var pairDeck = (await Call("GET", "/api/precons/catalog")).EnumerateArray().First(d => d.GetProperty("heroName").GetString() == pair.UnlockedHeroes.Last()).GetProperty("deckId").GetInt64();
            var partner = await Call("POST", "/api/challenge/validate-deck", new { deckId = pairDeck, endeavor = true });
            Assert(partner.GetProperty("isValid").GetBoolean(), "Second starter deck " + partner);
            var pairMission = Decode<Dto.EndeavorBriefingDto>(await Call("POST", route + "roll", new { })).Options.First();
            var paired = Decode<Dto.PresetChallengeResponse>(await Call("POST", "/api/challenge/play-preset", new
            {
                name = "Pair", heroId = "Spider-Man", pairMission.VillainId, moduleIds = Array.Empty<string>(), difficulty = "Standard",
                deckId = 31300, aspect = "justice", endeavorVtChallengeId = pairMission.VtChallengeId,
                extraSeats = new[] { new { heroId = pair.UnlockedHeroes.Last(), deckId = pairDeck, aspect = partner.GetProperty("aspect").GetString() } }
            }));
            Assert((await Rewards(paired.GameSessionId)).HasProfile, "Multi-handed mission");
            adapter = original;
        }
        // Play something new: dynamic randomizer config, filtered vt-challenges, and local challenge progress.
        var rndCfg=Decode<MarvelChampions.Web.Shared.Contracts.RandomizerConfigDto>(await Call("GET","/api/randomizer/config"));
        Assert(!rndCfg.DisabledVillainIds.Contains("rhino")&&!rndCfg.DisabledModuleIds.Contains("bomb-scare"),"Supported villain/module enabled in randomizer");
        Assert(!rndCfg.DisabledModuleIds.Contains("shield-executive-board"),"Executive Board is available as a bonus encounter");
        Assert(!rndCfg.DisabledVillainIds.Contains("apocalypse")&&!rndCfg.DisabledVillainIds.Contains("en-sabah-nur")&&!rndCfg.DisabledDifficulties.Contains("Standard III")&&!rndCfg.DisabledDifficulties.Contains("Standard II"),"MC45 scenarios and alternatives enabled in randomizer");
        var snapId=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"vendor/client/current.json"))).RootElement.GetProperty("snapshotId").GetString()!;
        var vtFiltered=JsonDocument.Parse(adapter.FilterVtChallenges(File.ReadAllText(Path.Combine(root,"vendor/client",snapId,"data/vt-challenges.json")))).RootElement.GetProperty("challenges");
        Assert(vtFiltered.GetArrayLength()>=100&&vtFiltered.EnumerateArray().All(c=>!rndCfg.DisabledVillainIds.Contains(c.GetProperty("villainId").GetString()!)),$"Filtered vt-challenges playable ({vtFiltered.GetArrayLength()})");
        Assert(!rndCfg.DisabledModuleIds.Intersect(["guerrilla-tactics", "guerilla-tactics"]).Any(), "VT and picker module spellings enabled");
        var tactics = vtFiltered.EnumerateArray().Where(c => c.GetProperty("moduleIds").EnumerateArray()
            .Any(m => m.GetString() == "guerrilla-tactics")).ToList();
        string[] tacticsIds = ["a-i-hivemind-ultron", "crafty-goblins-mutagen-formula", "mutate-teamwork",
            "ghostbusters-red-skull", "the-perfect-couple", "hela-from-the-other-side"];
        Assert(!tacticsIds.Except(tactics.Select(c => c.GetProperty("id").GetString())).Any(), "All six Guerrilla Tactics missions available");
        foreach (var mission in tactics.Where(c => tacticsIds.Contains(c.GetProperty("id").GetString())))
        {
            var preset = await Call("POST", "/api/challenge/play-preset", new
            {
                name = mission.GetProperty("name").GetString(), heroId = "Spider-Man", villainId = mission.GetProperty("villainId").GetString(),
                moduleIds = mission.GetProperty("moduleIds"), difficulty = "Standard", deckId = 31300, aspect = "justice"
            });
            await Call("POST", $"/api/game/{preset.GetProperty("gameSessionId").GetString()}/concede");
        }
        await Call("POST","/api/challenge-assignments/daily",new{dateKey="2026-12-15",vtChallengeId="default-modular-rhino"});
        var dailyHist=await Call("GET","/api/challenge-assignments/daily");
        Assert(dailyHist.GetProperty("2026-12-15").GetString()=="default-modular-rhino","Daily assignment persisted");
        await Call("POST","/api/challenge-assignments/weekly",new{dateKey="2026-12-14",vtChallengeId="smash-and-grab"});
        var weeklyHist=await Call("GET","/api/challenge-assignments/weekly");
        Assert(weeklyHist.GetProperty("2026-12-14").GetString()=="smash-and-grab","Weekly assignment persisted");
        var wonProg=await Call("POST","/api/challenge-progress/won",new{challengeId="daily-2026-12-15",difficulty="Expert",standardLevel=2,expertLevel=1,heroName="Spider-Man"});
        Assert(wonProg.GetProperty("wonExpert").GetBoolean()&&wonProg.GetProperty("bestStandard").GetInt32()==2,"Challenge win persisted");
        var allProg=await Call("GET","/api/challenge-progress");
        Assert(allProg.GetProperty("daily-2026-12-15").GetProperty("wonStandard").GetBoolean(),"Challenge progress reloaded");
        var heroProg=await Call("GET","/api/challenge-progress/heroes");
        Assert(heroProg.GetProperty("daily-2026-12-15")[0].GetProperty("heroName").GetString()=="Spider-Man","Challenge hero win recorded");
        await Call("DELETE","/api/challenge-progress");
        Assert((await Call("GET","/api/challenge-progress")).EnumerateObject().Count()==0,"Challenge progress cleared");
        var wcPreset=await Call("POST","/api/challenge/play-preset",new{name="Random - Spider-Man vs Wrecking Crew",heroId="Spider-Man",villainId="wrecking-crew",moduleIds=new[]{"Standard","bomb-scare"},difficulty="Standard",deckId=31300,aspect="justice"});
        Assert(!string.IsNullOrEmpty(wcPreset.GetProperty("gameSessionId").GetString()),"Wrecking Crew randomizer roll with attached module starts cleanly");
        var tutJson=await Call("POST","/api/game/tutorial/rhino");
        var tutSnap=JsonSerializer.Deserialize<MarvelChampions.Web.Shared.Models.GameStateSnapshot>(tutJson,new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var tutHand=tutSnap.Players.Values.First().Hand!;
        Assert(tutSnap.TutorialId=="rhino"&&tutSnap.CurrentPhase=="Mulligan Phase"&&tutHand.Count==6&&tutHand.Any(c=>c.Name=="First Aid")&&tutHand.Any(c=>c.Name=="Aunt May")&&tutHand.Any(c=>c.Name=="Swinging Web Kick"),"Learn to play Rhino tutorial starts with scripted hand and TutorialId");
    }
    finally{temp.Delete(true);}
    Console.WriteLine("G2 + Endeavor/Cards/Records/Achievements/Nameplates/Challenges/Tutorial frozen DTO checks passed.");
}

// C10.1: Ebony Maw's Spell environments belong in the shared Environment list beside the side schemes (as live does),
// not in a player's supports. Stage 1B puts one in each player's play area at setup.
{
    state=engine.Create("ebony-env",7,setup:new("spider-man","spider-man-justice-core","ebony-maw","standard",["black_order"]));
    Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
    var spell=state.Zones[Zone.Environments].Single(id=>state.Cards[id].AssignedTo==state.Player.Id);
    var envWire=Check();
    Assert(envWire.GetProperty("environments").EnumerateArray().Any(e=>e.GetProperty("uniqueId").GetString()==spell),
        "Ebony Maw's Spell renders in the Environment list beside the side schemes");
    Assert(!Player(envWire).GetProperty("supports").EnumerateArray().Any(c=>c.GetProperty("uniqueId").GetString()==spell),
        "The Spell environment is diverted into the player's supports");
    Console.WriteLine("C10.1 frozen DTO checks passed: Ebony Maw's Spell environment shows beside the side schemes, not in supports.");
}
// Multiplayer: each player's Spell stays in the shared Environment list and carries its owner's name for "Applies to".
{
    state=engine.Create("ebony-env-mp",7,setup:new("spider-man","spider-man-justice-core","ebony-maw","standard",["black_order"],Seats:[new SeatSetup("she-hulk","she-hulk-aggression-core")]));
    for(var i=0;i<4&&state.Phase==Phase.Mulligan;i++)Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
    var mpOwned=state.Zones[Zone.Environments].Where(id=>state.Cards[id].AssignedTo is not null).ToList();
    Assert(mpOwned.Count==2,"Two-player Ebony Maw: one Spell in each player's area");
    var mpListed=Check().GetProperty("environments").EnumerateArray().ToList();
    foreach(var mpId in mpOwned)
    {
        var mpEnv=mpListed.Single(e=>e.GetProperty("uniqueId").GetString()==mpId);
        var mpOwner=state.Players.First(p=>p.Id==state.Cards[mpId].AssignedTo);
        Assert(mpEnv.TryGetProperty("ownerName",out var mpOwnerName)&&mpOwnerName.GetString()==engine.Definition(state,mpOwner.IdentityId).Name,
            "Each Spell environment carries its owner's name for the Applies-to label");
    }
    Console.WriteLine("C10.1 frozen DTO checks passed: multiplayer Spell environments are listed with their owners.");
}
// Client-wiring audit: villain tokens/retaliate/activeKeywords, identity activeKeywords, and hidden bookkeeping counter filtering.
{
    state=engine.Create("wiring-ronan",7,setup:new("black-panther","black-panther-protection-core","ronan","standard",["kree_militants"]));
    Apply(new(CommandKind.Mulligan,state.Player.Id,CardIds:[]));
    while(state.Decision is {} pd)Apply(new(CommandKind.Choose,state.Player.Id,ChoiceId:pd.Options[0].Id,DecisionId:pd.Id));
    while(state.Acknowledgment is {} pa)Apply(new(CommandKind.Acknowledge,state.Player.Id,DecisionId:pa.Id));
    Apply(new(CommandKind.ChangeForm,state.Player.Id)); // Black Panther Hero has Retaliate 1
    state.Cards[state.Villain.CardId].Counters["momentum"]=2;
    state.Cards[state.Villain.CardId].Counters["triggered"]=1;
    state.Cards[state.MainScheme.CardId].Counters["searched"]=1;
    var wiringWire=Check();
    var v=wiringWire.GetProperty("villain");
    var vKw=v.GetProperty("activeKeywords").EnumerateArray().Select(x=>x.GetString()).ToHashSet();
    Assert(vKw.Contains("Stalwart"),"Ronan activeKeywords include Stalwart");
    var vTokens=v.GetProperty("tokens").EnumerateArray().ToList();
    Assert(vTokens.Any(t=>t.GetProperty("type").GetString()=="Momentum"&&t.GetProperty("count").GetInt32()==2),"Villain tokens project real counters");
    Assert(!vTokens.Any(t=>t.TryGetProperty("type",out var ty)&&ty.GetString()=="Triggered"),"Hidden bookkeeping counters do not leak onto villain tokens");
    var msTokens=wiringWire.GetProperty("mainSchemes")[0].GetProperty("tokens").EnumerateArray().ToList();
    Assert(!msTokens.Any(t=>t.TryGetProperty("type",out var ty)&&ty.GetString()=="Searched"),"Hidden bookkeeping counters do not leak onto main scheme tokens");
    var pKw=Player(wiringWire).GetProperty("activeKeywords").EnumerateArray().Select(x=>x.GetString()).ToHashSet();
    Assert(pKw.Contains("Retaliate 1"),"Black Panther hero activeKeywords include Retaliate 1");
    Console.WriteLine("Client-wiring frozen DTO checks passed: villain/identity activeKeywords, villain tokens, and hidden counter suppression.");
}

// Optional full reviewed replay check: npm run test:compare creates these computed checkpoints.
if(Array.IndexOf(args,"--validation-replay") is var replayArgument&&replayArgument>=0){
    using var replay=JsonDocument.Parse(File.ReadAllText(args[replayArgument+1]));
    Assert(replay.RootElement.GetProperty("failure").ValueKind==JsonValueKind.Null,"Incomplete validation replay");
    var before=snapshots;
    foreach(var boundary in replay.RootElement.GetProperty("boundaries").EnumerateArray()){
        state=engine.Restore(boundary.GetProperty("checkpoint").GetRawText());var original=projection.Snapshot(state);var decoded=Check();
        foreach(var field in new[]{"pendingDecision","pendingAcknowledgment"})
            Assert(original.GetProperty(field).ValueKind==decoded.GetProperty(field).ValueKind,"Frozen DTO lost "+field);
    }
    Console.WriteLine($"Validation replay frozen DTO checks passed ({snapshots-before} additional snapshots; {snapshots} total).");
}
sealed class NoPublisher:IGameStatePublisher{public Task PublishAsync(string gameId,JsonElement snapshot)=>Task.CompletedTask;}
