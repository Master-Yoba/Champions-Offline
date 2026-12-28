using System.Text.Json;
using MarvelChampions.Local.Engine;
using MarvelChampions.Local.Compatibility;
var engine=new GameEngine(new Catalog(Directory.GetCurrentDirectory()));
var tests=new List<(string,Func<Task>)>();
void Check(bool ok,string why){if(!ok)throw new Exception(why);}
void Test(string name,Func<Task> run)=>tests.Add((name,run));
GameState Start()=>engine.Create(Guid.NewGuid().ToString(),2);
string Logical(GameState s){var node=System.Text.Json.Nodes.JsonNode.Parse(engine.Checkpoint(s))!;foreach(var key in new[]{"Revision","Commands","NextId"})node.AsObject().Remove(key);return node.ToJsonString();}
Test("failed durable commit changes neither state nor undo history; delivery failure does not roll back a saved action",async()=>{
 var initial=Start();bool fail=false;SessionCheckpoint? saved=null;var coordinator=new SessionCoordinator(engine,initial,c=>{if(fail)throw new IOException("disk full");saved=c;return Task.CompletedTask;});
 await coordinator.InitializeAsync();fail=true;
 try{await coordinator.ExecuteAsync(new(CommandKind.Mulligan,initial.Player.Id,CardIds:[]));throw new Exception("Failure accepted");}catch(IOException){}
 Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(initial)&&saved!.Undo.Count==0,"Failed commit changed authority");
 fail=false;var result=await coordinator.ExecuteAsync(new(CommandKind.Mulligan,initial.Player.Id,CardIds:[]),_=>throw new IOException("network"));
 Check(result.Accepted&&coordinator.LastDeliveryError is not null&&saved!.Undo.Count==1,"Delivery failure undid saved action");
 var restored=new SessionCoordinator(engine,initial,saved:saved);Check(await restored.ReadAsync(engine.Checkpoint)==engine.Checkpoint(result.State),"Durable authority differs");
});
Test("undo restores a random replacement mulligan and reproduces identical draws and RNG state after restart",async()=>{
 var initial=Start();SessionCheckpoint? saved=null;var coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;});
 var command=new Command(CommandKind.Mulligan,initial.Player.Id,CardIds:[initial.Zones[Zone.Hand][0],initial.Zones[Zone.Hand][1]]);
 var first=await coordinator.ExecuteAsync(command);Check(first.Accepted,"Mulligan rejected");
 coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;},saved);
 var undo=await coordinator.UndoAsync(initial.Player.Id,first.State.Revision);Check(undo.Accepted&&Logical(undo.State)==Logical(initial),"Undo lost full hidden state");
 var replay=await coordinator.ExecuteAsync(command);Check(replay.Accepted&&Logical(first.State)==Logical(replay.State),"Undo/replay changed draws or randomness");
 Check(replay.State.Revision>first.State.Revision,"Transport revision went backwards");
});
Test("failed or concurrent undo is atomic and restores paid Scientist availability",async()=>{
 var initial=Start();bool fail=false;var coordinator=new SessionCoordinator(engine,initial,_=>{if(fail)throw new IOException("disk full");return Task.CompletedTask;});
 await coordinator.ExecuteAsync(new(CommandKind.Mulligan,initial.Player.Id,CardIds:[]));
 var shooter=initial.Zones[Zone.Hand].Single(id=>engine.Definition(initial,id).Id=="01008");
 await coordinator.ExecuteAsync(new(CommandKind.InitiatePlay,initial.Player.Id,shooter));
 var paid=await coordinator.ExecuteAsync(new(CommandKind.PlayCard,initial.Player.Id,shooter,CardIds:[initial.Player.IdentityId]));Check(paid.Accepted&&paid.State.RoundUses["scientist"]==1,"Scientist payment failed");
 fail=true;try{await coordinator.UndoAsync(initial.Player.Id);throw new Exception("Failed undo accepted");}catch(IOException){}
 Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(paid.State),"Failed undo changed authority");
 fail=false;var results=await Task.WhenAll(coordinator.UndoAsync(initial.Player.Id,paid.State.Revision),coordinator.UndoAsync(initial.Player.Id,paid.State.Revision));Check(results.Count(r=>r.Accepted)==1,"Duplicate undo crossed two boundaries");
 var restored=await coordinator.ReadAsync(s=>s);Check(restored.Payment?.CardId==shooter&&restored.Cards[shooter].Zone==Zone.Hand&&restored.RoundUses.GetValueOrDefault("scientist")==0,"Undo omitted payment or resource usage");
 var replay=await coordinator.ExecuteAsync(new(CommandKind.PlayCard,initial.Player.Id,shooter,CardIds:[initial.Player.IdentityId]));Check(replay.Accepted&&replay.State.RoundUses["scientist"]==1,"Restored Scientist could not pay once");
});
Test("checkpointed undo limit and terminal availability are honest",async()=>{
 var s=Start();s=engine.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])).State;
 SessionCheckpoint? saved=null;var coordinator=new SessionCoordinator(engine,s,c=>{saved=c;return Task.CompletedTask;});var id=s.Zones[Zone.Hand].Single(id=>engine.Definition(s,id).Id=="01084");
 for(var i=0;i<20;i++){Check((await coordinator.ExecuteAsync(new(CommandKind.InitiatePlay,s.Player.Id,id))).Accepted,"Payment failed");Check((await coordinator.ExecuteAsync(new(CommandKind.CancelPayment,s.Player.Id))).Accepted,"Cancel failed");}
 var full=saved!;var commits=0;var publications=0;bool fail=true;
 var loaded=new SessionCoordinator(engine,s,c=>{if(fail)throw new IOException("disk full");commits++;saved=c;return Task.CompletedTask;},full);
 var current=await loaded.ReadAsync(x=>x);
 Check(current.UndoHistory.Count==SessionCoordinator.UndoLimit&&current.UndoHistory[0].Description=="Cancel payment","Newest actions missing");
 try{await loaded.UndoAsync(s.Player.Id,steps:SessionCoordinator.UndoLimit);throw new Exception("Failed rewind accepted");}catch(IOException){}
 Check(await loaded.ReadAsync(engine.Checkpoint)==full.Current,"Failed rewind changed the game");
 fail=false;
 Task<Transition> Rewind()=>loaded.UndoAsync(s.Player.Id,current.Revision,_=>{publications++;return Task.CompletedTask;},steps:SessionCoordinator.UndoLimit);
 var results=await Task.WhenAll(Rewind(),Rewind());var target=results.Single(r=>r.Accepted).State;
 Check(commits==1&&publications==1&&target.Revision==current.Revision+1,"Rewind was not atomic");
 Check(Logical(target)==Logical(engine.Restore(full.Undo[0].Checkpoint))&&target.UndoHistory.Count==0&&saved!.Undo.Count==0,"Wrong rewind destination");
 for(var i=0;i<SessionCoordinator.UndoLimit;i++)Check((await coordinator.UndoAsync(s.Player.Id)).Accepted,"Undo history lost");
 Check(!(await coordinator.UndoAsync(s.Player.Id)).Accepted,"Undo exceeded limit");
 s.Phase=Phase.GameOver;s.Result="Defeat";s.Queue.Clear();var terminal=new SessionCoordinator(engine,s);Check(!(await terminal.UndoAsync(s.Player.Id)).Accepted,"Terminal undo advertised");
});
Test("atomic saves preserve previous generation, ignore incomplete temp, recover corruption and reject unsupported versions",async()=>{
 var directory=Path.Combine(Path.GetTempPath(),"mc-save-"+Guid.NewGuid());Directory.CreateDirectory(directory);
 try{
  var s=Start();var initial=new SavedGame(s.GameId,"browser-owner",new(engine.Checkpoint(s),[],DateTime.UtcNow));
  using(var store=new LocalSaveStore(directory)){
   await store.WriteAsync(initial);
   try{using var second=new LocalSaveStore(directory);throw new Exception("Two writers allowed");}catch(IOException){}
   var next=engine.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])).State;await store.WriteAsync(initial with{Session=new(engine.Checkpoint(next),[new(engine.Checkpoint(s),"Mulligan")],DateTime.UtcNow)});
   var path=Path.Combine(directory,s.GameId+".json");Check(File.Exists(path+".bak"),"No previous generation");
   File.WriteAllText(path+".interrupted.tmp","half a write");Check(store.Load().Single().Session.Current==engine.Checkpoint(next),"Temp promoted");
   File.WriteAllText(path,"truncated");try{store.Load(_=>throw new InvalidDataException("Unsupported checkpoint"));throw new Exception("Invalid backup promoted");}catch(InvalidDataException){}Check(File.ReadAllText(path)=="truncated","Invalid checkpoint backup replaced current bytes");Check(store.Load().Single().Session.Current==initial.Session.Current,"Backup recovery failed");Check(Directory.GetFiles(directory,"*.corrupt-*").Length==1,"Corruption not retained");
   var original=File.ReadAllText(path);File.WriteAllText(path,original.Replace("\"version\": 1","\"version\": 999"));
   try{store.Load();throw new Exception("Unsupported version silently recovered");}catch(NotSupportedException){}
   Check(File.ReadAllText(path).Contains("999"),"Unsupported save overwritten");
  }
 }finally{Directory.Delete(directory,true);}
});
Test("quarantine moves unloadable saves to incompatible/ and loads the rest",async()=>{
 var directory=Path.Combine(Path.GetTempPath(),"mc-save-"+Guid.NewGuid());Directory.CreateDirectory(directory);
 try{
  var s=Start();var good=new SavedGame(s.GameId,"browser-owner",new(engine.Checkpoint(s),[],DateTime.UtcNow));
  var bad=Path.Combine(directory,Guid.NewGuid()+".json");
  using(var store=new LocalSaveStore(directory))await store.WriteAsync(good);
  File.WriteAllText(bad,File.ReadAllText(Path.Combine(directory,s.GameId+".json")).Replace("\"version\": 1","\"version\": 999"));
  using(var strict=new LocalSaveStore(directory)){try{strict.Load();throw new Exception("Default store skipped an unloadable save");}catch(NotSupportedException){}}
  var bytes=File.ReadAllText(bad);
  using(var store=new LocalSaveStore(directory,quarantine:true)){
   Check(store.Load().Single().GameId==s.GameId,"Loadable save not kept");
   var moved=Directory.GetFiles(Path.Combine(directory,"incompatible")).Single();
   Check(!File.Exists(bad)&&File.ReadAllText(moved)==bytes,"Unloadable save not moved unchanged");
  }
 }finally{Directory.Delete(directory,true);}
});
Test("C3a payments, chosen stats, recruitment and damage prevention survive restart and undo",async()=>{
 foreach(var kind in new[]{"charge","vision","recruit","prevent"}){
  var s=engine.Create("c3a-"+kind,7,setup:new("captain-marvel","captain-marvel-leadership-core","rhino","standard",["bomb_scare"]));
  GameState Apply(GameState state,Command c){var r=engine.Apply(state,c);Check(r.Accepted,r.Error??"Command rejected");return r.State;}
  s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
  foreach(var card in s.Zones[Zone.Hand].ToArray())Operations.Move(s,card,Zone.PlayerDeck);
  string Put(string code,Zone zone){var id=s.Cards.Values.First(c=>c.DefinitionId==code).Id;Operations.Move(s,id,zone);return id;}
  var energy=Put("01014",Zone.Hand);var source=Put(kind switch{"charge"=>"01018","vision"=>"01068","recruit"=>"01071",_=>"01017"},kind switch{"vision"=>Zone.Allies,"recruit"=>Zone.Hand,_=>Zone.Upgrades});
  string? ally=null;
  if(kind is "charge" or "vision"){
   s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,source));
   if(kind=="vision")s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,source,CardIds:[energy]));
  }else if(kind=="recruit"){
   ally=Put("01067",Zone.PlayerDiscard);
   s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,source,ally,CardIds:[]));
  }else s=engine.BeginAttack(s,s.Villain.CardId,5);
  var initial=s;SessionCheckpoint? saved=null;
  var coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;});await coordinator.InitializeAsync();
  Command Answer(GameState current)=>kind switch{
   "charge"=>new(CommandKind.PlayCard,current.Player.Id,source,CardIds:[energy]),
   "recruit"=>new(CommandKind.PlayCard,current.Player.Id,ally,CardIds:[energy]),
   "vision"=>new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options.Single(o=>o.Value=="Attack").Id),
   _=>new(CommandKind.Interrupt,current.Player.Id,source,DecisionId:current.Window!.Id)};
  bool Effect(GameState current)=>kind switch{
   "charge"=>current.Cards[source].Counters.GetValueOrDefault("energy")==3,
   "recruit"=>current.Zones[Zone.Allies].Contains(ally!),
   "vision"=>engine.Value(current,source,Stat.Attack)==4,
   _=>current.Player.Health==10&&current.Zones[Zone.PlayerDiscard].Contains(source)};
  coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;},saved);
  var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted&&Effect(first.State),kind+": restored pause failed");
  coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;},saved);
  Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),kind+": restart changed state");
  var undo=await coordinator.UndoAsync(initial.Player.Id,first.State.Revision);Check(undo.Accepted&&!Effect(undo.State),kind+": undo lost pending state/cost");
  if(kind=="prevent")Check(!(await coordinator.ExecuteAsync(Answer(initial))).Accepted,"Old interrupt id survived undo");
  var replay=await coordinator.ExecuteAsync(Answer(undo.State));Check(replay.Accepted&&Effect(replay.State),kind+": replay differs");
 }
});

Test("C3b look-at-top choice, generated resources, lasting traits and treachery choices survive restart and undo",async()=>{
 foreach(var kind in new[]{"futurist","pepper","boots","whip"}){
  var s=engine.Create("c3b-"+kind,5,setup:new("iron-man","iron-man-aggression-core","rhino","standard",["bomb_scare"]));
  GameState Apply(GameState state,Command c){var r=engine.Apply(state,c);Check(r.Accepted,r.Error??"Command rejected");return r.State;}
  s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
  if(kind!="futurist")s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
  foreach(var card in s.Zones[Zone.Hand].ToArray())Operations.Move(s,card,Zone.PlayerDeck);
  string Put(string code,Zone zone){var id=s.Cards.Values.Where(c=>c.DefinitionId==code).OrderBy(c=>c.Zone==zone).First().Id;Operations.Move(s,id,zone);return id;}
  string? source=null,pay=null,pepper=null,upgrade=null;List<string>? looked=null;
  if(kind=="futurist"){looked=s.Zones[Zone.PlayerDeck].Take(3).ToList();s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));}
  else if(kind=="pepper"){pepper=Put("01033",Zone.Supports);Put("01089",Zone.PlayerDiscard);source=Put("01036",Zone.Hand);pay=Put("01090",Zone.Hand);s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,source));}
  else if(kind=="boots"){source=Put("01039",Zone.Upgrades);pay=Put("01089",Zone.Hand);s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,source));}
  else{upgrade=Put("01035",Zone.Upgrades);Put("01037",Zone.Upgrades);var whip=Put("01173",Zone.EncounterDeck);s=engine.RevealEncounter(s,whip);
   while(s.Decision is null)s=s.Acknowledgment is not null?Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment.Id)):Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window!.Id));}
  var initial=s;SessionCheckpoint? saved=null;
  var coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;});await coordinator.InitializeAsync();
  Command Answer(GameState current)=>kind switch{
   "futurist"=>new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options.Single(o=>o.Value==looked![1]).Id),
   "pepper"=>new(CommandKind.PlayCard,current.Player.Id,source,CardIds:[pay!],ResourceAbilityIds:[pepper!]),
   "boots"=>new(CommandKind.PlayCard,current.Player.Id,source,CardIds:[pay!]),
   _=>new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options.Single(o=>o.Value=="damage").Id)};
  bool Effect(GameState current)=>kind switch{
   "futurist"=>current.Zones[Zone.Hand].Contains(looked![1])&&current.Zones[Zone.PlayerDiscard].Contains(looked[0])&&current.Zones[Zone.PlayerDiscard].Contains(looked[2]),
   "pepper"=>current.Zones[Zone.Upgrades].Contains(source!)&&current.Player.MaxHealth==15&&!current.Cards[pepper!].Ready,
   "boots"=>engine.HasTrait(current,current.Player.IdentityId,"Aerial")&&!current.Cards[source!].Ready,
   _=>current.Player.Health==7&&current.Zones[Zone.Upgrades].Contains(upgrade!)};
  coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;},saved);
  var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted&&Effect(first.State),kind+": restored pause failed");
  coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;},saved);
  Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),kind+": restart changed state");
  var undo=await coordinator.UndoAsync(initial.Player.Id,first.State.Revision);Check(undo.Accepted&&!Effect(undo.State),kind+": undo lost pending state/cost");
  var replay=await coordinator.ExecuteAsync(Answer(undo.State));Check(replay.Accepted&&Effect(replay.State),kind+": replay differs");
 }
});
Test("C3c setup, Special targets, discard choices, paid cancellation and defense responses survive restart and undo",async()=>{
 foreach(var kind in new[]{"setup","special","knowledge","widow","defense"}){
  var s=engine.Create("c3c-"+kind,5,setup:new("black-panther","black-panther-protection-core","rhino","standard",["bomb_scare"]));
  GameState Apply(GameState state,Command c){var r=engine.Apply(state,c);Check(r.Accepted,r.Error??"Rejected");return r.State;}
  GameState Choose(GameState state,string value)=>Apply(state,new(CommandKind.Choose,state.Player.Id,DecisionId:state.Decision!.Id,ChoiceId:state.Decision.Options.Single(o=>o.Value==value).Id));
  s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
  string? source=null,target=null,pay=null;
  string Put(string code,Zone zone){var id=s.Cards.Values.Where(c=>c.DefinitionId==code).OrderBy(c=>c.Zone==zone).First().Id;Operations.Move(s,id,zone);return id;}
  if(kind=="setup")target=s.Decision!.Options.First(o=>o.Value!="done").Value;
  else{
   s=Choose(s,"done");foreach(var id in s.Zones[Zone.Hand].ToArray())Operations.Move(s,id,Zone.PlayerDeck);
   if(kind!="knowledge")s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
   if(kind is "special" or "knowledge"){
    source=Put(kind=="special"?"01043a":"01042",Zone.Hand);pay=Put("01044",Zone.Hand);
    target=Put(kind=="special"?"01047":"01088",kind=="special"?Zone.Upgrades:Zone.PlayerDiscard);
    if(kind=="knowledge")Put("01047",Zone.PlayerDiscard);
    s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,source));s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,source,CardIds:[pay]));
   }else if(kind=="widow"){
    source=Put("01075",Zone.Allies);pay=Put("01089",Zone.Hand);target=Put("01101",Zone.EncounterDeck);s=engine.RevealEncounter(s,target);
    while(s.Acknowledgment is not null)s=Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment.Id));
   }else{
    source=Put("01082",Zone.Upgrades);target=Put("01157",Zone.Minions);s=engine.ActivateEnemy(s,target,true);
    while(s.Acknowledgment is not null)s=Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment.Id));
    s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:s.Player.IdentityId,DecisionId:s.Activation!.Id));
    while(s.Acknowledgment is not null)s=Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment.Id));
   }
  }
  var initial=s;SessionCheckpoint? saved=null;
  var coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;});await coordinator.InitializeAsync();
  Command Answer(GameState current)=>kind is "widow" or "defense"?new(CommandKind.Interrupt,current.Player.Id,source,DecisionId:current.Window!.Id,CardIds:kind=="widow"?[pay!]:[]):new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options.Single(o=>o.Value==target).Id);
  bool Effect(GameState current)=>kind switch{
   "setup"=>current.Zones[Zone.Hand].Contains(target!),
   "special"=>current.Decision?.SourceId==target,
   "knowledge"=>current.Decision?.Prompt.Contains("1 chosen")==true,
   "widow"=>!current.Cards[source!].Ready,
   _=>current.Zones[Zone.PlayerDiscard].Contains(source!)&&current.Cards[current.Player.IdentityId].Ready};
  coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;},saved);
  var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted&&Effect(first.State),kind+": restored choice");
  coordinator=new SessionCoordinator(engine,initial,c=>{saved=c;return Task.CompletedTask;},saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),kind+": restart");
  var undo=await coordinator.UndoAsync(initial.Player.Id,first.State.Revision);Check(undo.Accepted&&!Effect(undo.State),kind+": undo");
  var again=await coordinator.ExecuteAsync(Answer(undo.State));Check(again.Accepted&&Effect(again.State),kind+": replay");
 }
});

Test("C3d facedown ownership, environment payments and NORAD choices survive restart and undo",async()=>{
 foreach(var kind in new[]{"drone","environment","norad"}){
  var s=engine.Create("c3d-"+kind,71,setup:new("spider-man","spider-man-justice-core","ultron","standard",["under_attack"]));
  GameState Apply(GameState state,Command command){var r=engine.Apply(state,command);Check(r.Accepted,r.Error??"Rejected");return r.State;}
  GameState Settle(GameState state){for(var i=0;i<100;i++){
   if(state.Acknowledgment is {} ack)state=Apply(state,new(CommandKind.Acknowledge,state.Player.Id,DecisionId:ack.Id));
   else if(state.Window is {} w)state=Apply(state,new(CommandKind.Interrupt,state.Player.Id,DecisionId:w.Id));
   else if(state.Decision is {} d)state=Apply(state,new(CommandKind.Choose,state.Player.Id,DecisionId:d.Id,ChoiceId:(d.Options.FirstOrDefault(o=>o.Value=="pass")??d.Options[0]).Id));
   else return state;
  }throw new Exception("Did not settle");}
  s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
  foreach(var id in s.Zones[Zone.Hand].ToArray())Operations.Move(s,id,Zone.PlayerDeck);
  string Put(string code,Zone zone){var id=s.Cards.Values.First(c=>c.DefinitionId==code&&c.Zone is Zone.PlayerDeck or Zone.EncounterDeck).Id;Operations.Move(s,id,zone);return id;}
  var target=s.Zones[Zone.Minions].Single();var original=s.Cards[target].DefinitionId;var payments=new List<string>();
  if(kind=="environment"){
   target=Put("01142",Zone.Attachments);s.Cards[target].AttachedTo=s.Zones[Zone.Environments].Single();
   foreach(var code in new[]{"01088","01089","01090"})payments.Add(Put(code,Zone.Hand));
   s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,target));
  }else if(kind=="norad"){
   s=Settle(engine.BeginThreat(s,s.MainScheme.CardId,3));s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));
   while(s.Decision is null){if(s.Acknowledgment is {} ack)s=Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:ack.Id));else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else throw new Exception("Missing NORAD choice");}
  }
  var initial=s;var droneCount=s.Zones[Zone.Minions].Count;SessionCheckpoint? saved=null;
  Task Save(SessionCheckpoint checkpoint){saved=System.Text.Json.JsonSerializer.Deserialize<SessionCheckpoint>(System.Text.Json.JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
  var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
  Command Answer(GameState current)=>kind switch{
   "drone"=>new(CommandKind.Attack,current.Player.Id,TargetId:target),
   "environment"=>new(CommandKind.PlayCard,current.Player.Id,target,CardIds:payments),
   _=>new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options.Single(o=>o.Value=="drone").Id)};
  bool Effect(GameState current)=>kind switch{
   "drone"=>current.Zones[Zone.PlayerDiscard].Contains(target)&&current.Cards[target].FacedownSourceId is null&&engine.Definition(current,target).Id==original,
   "environment"=>current.Zones[Zone.EncounterDiscard].Contains(target)&&payments.All(current.Zones[Zone.PlayerDiscard].Contains),
   _=>current.Zones[Zone.Minions].Count==droneCount+1};
  coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted&&Effect(first.State),kind+": restored command");
  coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),kind+": restart");
  var undo=await coordinator.UndoAsync(initial.Player.Id,first.State.Revision);Check(undo.Accepted&&!Effect(undo.State),kind+": undo");
  var again=await coordinator.ExecuteAsync(Answer(undo.State));Check(again.Accepted&&Effect(again.State),kind+": replay");
 }
});

Test("C3e attachment choices and defeat replacement survive restart and undo",async()=>{
 foreach(var kind in new[]{"choice","replacement"}){
  var s=engine.CreateSandbox("c3e-"+kind,new("c3e","C3e","",new("spider-man","rhino",["the_doomsday_chair"],"expert"),Hand:[],Minions:["01182","01182"]));
  var target=s.Zones[Zone.Minions][1];var attachment=s.Zones[Zone.EncounterDeck].First(id=>s.Cards[id].DefinitionId=="01185");
  if(kind=="choice"){
   s=engine.RevealEncounter(s,attachment);
   while(s.Decision is null){var r=engine.Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment!.Id));Check(r.Accepted,r.Error??"Ack");s=r.State;}
  }else{Operations.Move(s,attachment,Zone.Attachments);s.Cards[attachment].AttachedTo=target;s.Cards[target].Damage=3;}
  var initial=s;SessionCheckpoint? saved=null;
  Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
  var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
  Command Answer(GameState current)=>kind=="choice"?new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options.Single(o=>o.Value==target).Id):new(CommandKind.Attack,current.Player.Id,TargetId:target);
  bool Effect(GameState current)=>kind=="choice"?current.Cards[attachment].AttachedTo==target:current.Cards[target].Damage==0&&current.Cards[target].Zone==Zone.Minions&&current.Cards[attachment].Zone==Zone.EncounterDiscard&&current.Zones[Zone.DealtEncounter].Count==0;
  coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted&&Effect(first.State),kind+": restored command");
  coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),kind+": restart");
  var undo=await coordinator.UndoAsync(initial.Player.Id,first.State.Revision);Check(undo.Accepted&&!Effect(undo.State),kind+": undo");
  var again=await coordinator.ExecuteAsync(Answer(undo.State));Check(again.Accepted&&Effect(again.State),kind+": replay");
 }
});

Test("C5.1 indirect allocation survives durable restart and undo with both flipped instances",async()=>{
 var s=engine.CreateSandbox("c5.1-continuity",new("c5.1","C5.1","",new("spider-man","risky-business",["goblin_gimmicks"]),Hand:[],Allies:["01083"]));
 SessionCheckpoint? durable=null;var c=new SessionCoordinator(engine,s,save=>{durable=save;return Task.CompletedTask;});
 var attack=await c.ExecuteAsync(new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));Check(attack.Accepted&&attack.State.Decision?.IndirectAmount==3,"Flip did not pause");
 c=new SessionCoordinator(engine,s,save=>{durable=save;return Task.CompletedTask;},durable);
 var decision=attack.State.Decision!;var command=new Command(CommandKind.Choose,s.Player.Id,DecisionId:decision.Id,ChoiceId:JsonSerializer.Serialize(new Dictionary<string,int>{{s.Player.IdentityId,3}}));
 var split=await c.ExecuteAsync(command);Check(split.Accepted,"Restored allocation rejected");
 var undo=await c.UndoAsync(s.Player.Id);Check(undo.Accepted&&undo.State.Decision?.IndirectAmount==3&&undo.State.Cards[s.Villain.CardId].DefinitionId=="02001b","Undo lost flip or allocation");
 var again=await c.ExecuteAsync(command with {DecisionId=undo.State.Decision!.Id});Check(again.Accepted&&Logical(again.State)==Logical(split.State),"Allocation replay changed state");
});
Test("C5.2 Shield Toss cost and Helmet defeat interrupt survive restart and undo",async()=>{
 foreach(var helmet in new[]{false,true}){
  var s=engine.CreateSandbox("c5.2-continuity",new("c5.2","C5.2","",new("captain-america","rhino"),Hand:helmet?[]:["03006","01088"],Upgrades:[helmet?"03008":"03009"]));
  if(helmet)s=engine.BeginAttack(s,s.Villain.CardId,20);
  else {var id=s.Zones[Zone.Hand].Single(id=>s.Cards[id].DefinitionId=="03006");s=engine.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id)).State;s=engine.Apply(s,new(CommandKind.PlayCard,s.Player.Id,id)).State;}
  var initial=s;SessionCheckpoint? saved=null;
  Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
  var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
  Command Answer(GameState current)=>helmet?new(CommandKind.Interrupt,current.Player.Id,current.Zones[Zone.Upgrades].Single(),DecisionId:current.Window!.Id):new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options[0].Id);
  coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted,"Restored answer");
  coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Durable restart");
  var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted&&(helmet?undo.State.Window?.Kind==WindowKind.CharacterDefeat:undo.State.Decision is not null),"Undo restores pause");
  var again=await coordinator.ExecuteAsync(Answer(undo.State));GameState Finish(GameState current)=>helmet?current:engine.Apply(current,new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options[0].Id)).State;
  Check(again.Accepted&&Logical(Finish(again.State))==Logical(Finish(first.State)),"Replay identical after completing target choice");
 }
});
Test("C5.3 event modifier, event response and discard payment survive durable restart and undo",async()=>{
 foreach(var kind in new[]{"modifier","response","discard"}){
  var s=engine.CreateSandbox("c5.3-continuity",new("c5.3","C5.3","",new("ms-marvel","rhino"),Hand:kind=="discard"?["05019","05020"]:["05003","05021"],Upgrades:kind=="discard"?[]:["05010"],DiscardPile:kind=="discard"?["05018"]:[]));
  var card=s.Cards.Values.Single(c=>c.DefinitionId==(kind=="discard"?"05018":"05003")&&c.Zone==(kind=="discard"?Zone.PlayerDiscard:Zone.Hand)).Id;
  s=engine.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card)).State;
  if(kind!="discard")s=engine.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,TargetId:s.Villain.CardId,CardIds:[s.Zones[Zone.Hand].Single(id=>s.Cards[id].DefinitionId=="05021")])).State;
  if(kind=="response")s=engine.Apply(s,new(CommandKind.Interrupt,s.Player.Id,s.Zones[Zone.Upgrades][0],DecisionId:s.Window!.Id)).State;
  var initial=s;SessionCheckpoint? saved=null;Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
  var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
  Command Answer(GameState current)=>kind=="discard"?new(CommandKind.PlayCard,current.Player.Id,card,CardIds:current.Zones[Zone.Hand].ToList()):new(CommandKind.Interrupt,current.Player.Id,kind=="modifier"?current.Zones[Zone.Upgrades][0]:current.Player.IdentityId,DecisionId:current.Window!.Id);
  coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted,"Restored answer");
  coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Durable restart");
  var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted,"Undo restores pending operation");var again=await coordinator.ExecuteAsync(Answer(undo.State));
  GameState Finish(GameState state)=>kind=="modifier"?engine.Apply(state,new(CommandKind.Interrupt,state.Player.Id,state.Player.IdentityId,DecisionId:state.Window!.Id)).State:state;
  Check(again.Accepted&&Logical(Finish(again.State))==Logical(Finish(first.State)),"Replayed pending operation agrees");
 }
});
Test("C5.3 boost interruption and facedown storage survive durable restart and undo",async()=>{
 foreach(var storage in new[]{false,true}){
  var s=engine.CreateSandbox("c5.3-extra",new("c5.3-extra","C5.3","",new("ms-marvel","rhino"),Form:storage?"alter-ego":"hero",Hand:storage?["05003"]:["05014","05019"],Supports:storage?["05007"]:[],EncounterTop:["16120"]));
  if(storage)s=engine.Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Zones[Zone.Supports][0],AbilityIndex:0)).State;
  else {s=engine.ActivateEnemy(s,s.Villain.CardId,true);s=engine.Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id)).State;}
  var initial=s;SessionCheckpoint? saved=null;Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
  var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
  Command Answer(GameState current)=>storage?new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options[0].Id):new(CommandKind.Interrupt,current.Player.Id,current.Zones[Zone.Hand].Single(id=>current.Cards[id].DefinitionId=="05014"),CardIds:[current.Zones[Zone.Hand].Single(id=>current.Cards[id].DefinitionId=="05019")],DecisionId:current.Window!.Id);
  coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted,"Restored answer");
  coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Durable restart");
  var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted,"Undo restores pause");var again=await coordinator.ExecuteAsync(Answer(undo.State));
  GameState Finish(GameState state){for(var i=0;i<20&&(state.Window is not null||state.Acknowledgment is not null);i++)state=engine.Apply(state,state.Window is {} w?new(CommandKind.Interrupt,state.Player.Id,DecisionId:w.Id):new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment!.Id)).State;return state;}
  Check(again.Accepted&&Logical(Finish(again.State))==Logical(Finish(first.State)),"Storage or boost replay agrees");
 }
});
Test("R7 a paused two-villain attack survives durable restart and undo with the active counter moved",async()=>{
 engine.Catalog.Scenarios["r7-rhino-klaw"]=new("r7-rhino-klaw",null,["01097b"],[],new(){["standard"]=["standard"]},[],Name:"Rhino and Klaw",
  Villains:[new("rhino",new(){["standard"]=["01094","01095"]},1,["rhino"]),new("klaw",new(){["standard"]=["01113","01114"]},2,["klaw"])]);
 try{
  var s=engine.Create("r7-continuity",6,setup:new("spider-man","spider-man-justice-core","r7-rhino-klaw","standard",[]));
  s=engine.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])).State;s=engine.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)).State;
  s.ActiveVillain=1;s=engine.ActivateEnemy(s,s.Villains[1].CardId,true);
  // Pass Spider-Sense and other optional pauses before the defender choice.
  for(var i=0;i<20&&s.Activation?.AwaitingDefender!=true;i++)
   s=engine.Apply(s,s.Window is {} w?new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id):s.Acknowledgment is {} a?new(CommandKind.Acknowledge,s.Player.Id,DecisionId:a.Id)
    :new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:(s.Decision.Options.FirstOrDefault(o=>o.Value=="pass")??s.Decision.Options[0]).Id)).State;
  Check(s.Activation?.AwaitingDefender==true,"Klaw awaits a defender");
  var initial=s;SessionCheckpoint? saved=null;Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
  var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
  Command Answer(GameState current)=>new(CommandKind.Defend,current.Player.Id,TargetId:"none",DecisionId:current.Activation!.Id);
  coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted&&first.State.ActiveVillain==1,"Restored answer keeps the active counter");
  coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Durable restart");
  var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted&&undo.State.Villains.Count==2,"Undo restores both villains");var again=await coordinator.ExecuteAsync(Answer(undo.State));
  GameState Finish(GameState state){for(var i=0;i<40&&(state.Window is not null||state.Acknowledgment is not null);i++)state=engine.Apply(state,state.Window is {} w?new(CommandKind.Interrupt,state.Player.Id,DecisionId:w.Id):new(CommandKind.Acknowledge,state.Player.Id,DecisionId:state.Acknowledgment!.Id)).State;return state;}
  Check(again.Accepted&&Logical(Finish(again.State))==Logical(Finish(first.State)),"Replay identical");
 }finally{engine.Catalog.Scenarios.Remove("r7-rhino-klaw");}
});
Test("C5.4 a tied active-counter choice survives durable restart and undo",async()=>{
 var s=engine.Create("twc-continuity",9,setup:engine.Catalog.Setups.First(x=>x.Scenario=="wrecking-crew"));s=engine.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])).State;
 foreach(var scheme in s.Zones[Zone.SideSchemes])s.Cards[scheme].Counters["threat"]=4;
 s.Queue.Add(new(EffectKind.Chosen,s.MainScheme.CardId,Detail:"most"));s.Acknowledgment=new(Operations.NextId(s),"Test","Staged",[]);
 s=engine.Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment.Id)).State;Check(s.Decision?.Options.Count==4,"Four-way tie");
 var initial=s;SessionCheckpoint? saved=null;Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
 var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
 Command Answer(GameState current)=>new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options.Single(o=>o.Value==current.Villains[2].CardId).Id);
 coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted&&first.State.Villain.Key=="piledriver","Restored choice moves the counter");
 coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Durable restart");
 var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted&&undo.State.Villain.Key=="wrecker","Undo restores the counter");var again=await coordinator.ExecuteAsync(Answer(undo.State));
 Check(again.Accepted&&Logical(again.State)==Logical(first.State),"Replay identical");
});
Test("C5.5 a Teamwork ally choice inside the basic-power window and Heimdall's ordering survive restart and undo",async()=>{
 foreach(var kind in new[]{"teamwork","heimdall"}){
  var s=kind=="teamwork"
   ?engine.CreateSandbox("c5.5-continuity",new("c5.5","C5.5","",new("thor","rhino"),Hand:["06032","01088"],Allies:["06002","06011"],MainSchemeThreat:8))
   :engine.CreateSandbox("c5.5-continuity",new("c5.5","C5.5","",new("thor","rhino"),Hand:["06020","01088","01089","01090"],EncounterTop:["01104","01101","01186"]));
  if(kind=="teamwork"){s=engine.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId)).State;var team=s.Zones[Zone.Hand].Single(id=>s.Cards[id].DefinitionId=="06032");s=engine.Apply(s,new(CommandKind.Interrupt,s.Player.Id,team,CardIds:[s.Zones[Zone.Hand].Single(id=>id!=team)],DecisionId:s.Window!.Id)).State;}
  else{var heimdall=s.Zones[Zone.Hand].Single(id=>s.Cards[id].DefinitionId=="06020");s=engine.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,heimdall)).State;s=engine.Apply(s,new(CommandKind.PlayCard,s.Player.Id,heimdall,CardIds:s.Zones[Zone.Hand].Where(id=>id!=heimdall).ToList())).State;
   foreach(var value in new[]{"look",null}){var d=s.Decision!;s=engine.Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:d.Id,ChoiceId:(value is null?d.Options[1]:d.Options.Single(o=>o.Value==value)).Id)).State;}}
  Check(s.Decision is not null,"Paused at the choice");
  var initial=s;SessionCheckpoint? saved=null;Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
  var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
  Command Answer(GameState current)=>new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options[^1].Id);
  coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted,"Restored answer");
  if(kind=="teamwork")Check(first.State.MainScheme.Threat==8-1-1,"Hercules' THW added to the resumed window");
  coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Durable restart");
  var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted&&undo.State.Decision is not null,"Undo restores the pause");var again=await coordinator.ExecuteAsync(Answer(undo.State));
  Check(again.Accepted&&Logical(again.State)==Logical(first.State),"Replay identical");
 }
});
Test("C5.6 the Preparation-resolved response window survives durable restart and undo",async()=>{
 var s=engine.CreateSandbox("c5.6-continuity",new("c5.6","C5.6","",new("black-widow","rhino"),Upgrades:["08010","08009"],EncounterTop:["01101"]));
 s.Cards[s.Player.IdentityId].Ready=false;s=engine.RevealEncounter(s,s.Zones[Zone.EncounterDeck][0]);
 while(s.Acknowledgment is not null)s=engine.Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment.Id)).State;
 s=engine.Apply(s,new(CommandKind.Interrupt,s.Player.Id,s.Zones[Zone.Upgrades].Single(id=>s.Cards[id].DefinitionId=="08010"),DecisionId:s.Window!.Id)).State;
 Check(s.Window?.Kind==WindowKind.PreparationResolved,"Paused at the Preparation-resolved window");
 var initial=s;SessionCheckpoint? saved=null;Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
 var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
 Command Answer(GameState current)=>new(CommandKind.Interrupt,current.Player.Id,current.Zones[Zone.Upgrades].Single(id=>current.Cards[id].DefinitionId=="08009"),DecisionId:current.Window!.Id);
 coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted&&first.State.Cards[first.State.Player.IdentityId].Ready,"Synth-Suit readied Black Widow");
 coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Durable restart");
 var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted&&undo.State.Window?.Kind==WindowKind.PreparationResolved,"Undo restores the window");var again=await coordinator.ExecuteAsync(Answer(undo.State));
 // Undo never reuses an id (SessionCoordinator), so the replay is compared by its outcome.
 string Outcome(GameState current)=>string.Join("|",current.Window?.Kind,current.Cards[current.Player.IdentityId].Ready,string.Join(",",current.Zones[Zone.Upgrades].Select(id=>current.Cards[id].DefinitionId+":"+current.Cards[id].Ready)),string.Join(",",current.Zones[Zone.Minions].Select(id=>current.Cards[id].Damage)),string.Join(",",engine.InterruptOptions(current).Select(id=>current.Cards[id].DefinitionId)));
 Check(again.Accepted&&Outcome(again.State)==Outcome(first.State),"Replay has the same outcome: "+Outcome(again.State)+" vs "+Outcome(first.State));
});
Test("C5.7 an Invocation card waiting for its target survives durable restart and undo",async()=>{
 var s=engine.CreateSandbox("c5.7-continuity",new("c5.7","C5.7","",new("doctor-strange","rhino"),Hand:["01090","01088"],InvocationTop:["09032"]));
 s=engine.Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId)).State;
 s=engine.Apply(s,new(CommandKind.PlayCard,s.Player.Id,s.Player.IdentityId,CardIds:s.Zones[Zone.Hand].ToList())).State;
 Check(s.Decision is not null&&s.Zones[Zone.Resolving].Count==1,"Paused with Crimson Bands resolving");
 var initial=s;SessionCheckpoint? saved=null;Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
 var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
 Command Answer(GameState current)=>new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options.Single(o=>o.Value==current.Villain.CardId).Id);
 coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));
 Check(first.Accepted&&first.State.Villain.Status.Stunned==1&&first.State.Zones[Zone.InvocationDiscard].Count==1,"Resolved after restore");
 coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Durable restart");
 var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted&&undo.State.Decision is not null&&undo.State.Zones[Zone.Resolving].Count==1,"Undo restores the pause");var again=await coordinator.ExecuteAsync(Answer(undo.State));
 string Outcome(GameState current)=>string.Join("|",current.Villain.Health,current.Villain.Status.Stunned,string.Join(",",current.Zones[Zone.InvocationDeck].Select(id=>current.Cards[id].DefinitionId)),string.Join(",",current.Zones[Zone.InvocationDiscard].Select(id=>current.Cards[id].DefinitionId)));
 Check(again.Accepted&&Outcome(again.State)==Outcome(first.State),"Replay has the same outcome: "+Outcome(again.State)+" vs "+Outcome(first.State));
});
Test("C5.8 Hulk Smash payment and Thunderclap targets survive durable restart and undo",async()=>{
 foreach(var kind in new[]{"smash","thunderclap"}){
  var s=engine.CreateSandbox("c5.8-continuity",new("c5.8","Hulk","",new("hulk","rhino"),Hand:kind=="smash"?["10003","10007"]:["10005","10007"],Minions:["01101","01103"]));
  if(kind=="smash")s=engine.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Zones[Zone.Minions][0])).State;
  else{var card=s.Zones[Zone.Hand].Single(id=>s.Cards[id].DefinitionId=="10005");s=engine.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card)).State;s=engine.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,CardIds:s.Zones[Zone.Hand].Where(id=>id!=card).ToList())).State;}
  Check(kind=="smash"?s.Window?.Kind==WindowKind.BasicPower:s.Decision is not null,"Paused at new mechanic");
  var initial=s;SessionCheckpoint? saved=null;Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
  var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
  Command Answer(GameState current)=>kind=="smash"?new(CommandKind.Interrupt,current.Player.Id,current.Zones[Zone.Hand].Single(id=>current.Cards[id].DefinitionId=="10003"),CardIds:[current.Zones[Zone.Hand].Single(id=>current.Cards[id].DefinitionId=="10007")],DecisionId:current.Window!.Id):new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:string.Join(",",current.Decision.Options.Select(o=>o.Id)));
  coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted,"Restored answer "+kind+": "+first.Error);
  coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Durable restart");
  var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted,"Undo restores the pause");var again=await coordinator.ExecuteAsync(Answer(undo.State));
  string Outcome(GameState current)=>string.Join("|",current.Villain.Health,current.Window?.Overkill,current.Window?.Amount,string.Join(",",current.Zones[Zone.Minions].Select(id=>current.Cards[id].DefinitionId+":"+current.Cards[id].Damage)),string.Join(",",current.Zones[Zone.PlayerDiscard].Select(id=>current.Cards[id].DefinitionId)));
  Check(again.Accepted&&Outcome(again.State)==Outcome(first.State),"Replay has same outcome");
 }
});
Test("C6.2 environment resource choice and delay survive durable restart, undo and replay",async()=>{
 var s=engine.CreateSandbox("c6.2-continuity",new("am","Absorbing Man","",new("spider-man","absorbing-man",["hydra_patrol"]),Hand:["01087","01091"],Environments:["04083"],MainSchemeCounters:new(){{"delay",5}}));
 var environment=s.Zones[Zone.Environments].Single();
 s.Queue.Insert(0,new(EffectKind.Chosen,environment,Amount:2));s.Acknowledgment=new(Operations.NextId(s),"Test","Staged response",[]);
 s=engine.Apply(s,new(CommandKind.Acknowledge,s.Player.Id,DecisionId:s.Acknowledgment.Id)).State;
 Check(s.Decision is not null,"Paused at Abandoned Facility resource choice");
 string Outcome(GameState current)=>JsonSerializer.Serialize(new{current.Zones,current.Cards,current.Random,Prompt=current.Decision?.Prompt,Options=current.Decision?.Options.Select(o=>new{o.Value,o.Effects})});
 var initial=s;SessionCheckpoint? saved=null;Task Save(SessionCheckpoint checkpoint){saved=JsonSerializer.Deserialize<SessionCheckpoint>(JsonSerializer.Serialize(checkpoint));return Task.CompletedTask;}
 var coordinator=new SessionCoordinator(engine,initial,Save);await coordinator.InitializeAsync();
 Command Answer(GameState current)=>new(CommandKind.Choose,current.Player.Id,DecisionId:current.Decision!.Id,ChoiceId:current.Decision.Options[0].Id);
 coordinator=new SessionCoordinator(engine,initial,Save,saved);var first=await coordinator.ExecuteAsync(Answer(initial));Check(first.Accepted&&first.State.Decision is not null,"First icon discarded, one still required");
 coordinator=new SessionCoordinator(engine,initial,Save,saved);Check(await coordinator.ReadAsync(engine.Checkpoint)==engine.Checkpoint(first.State),"Pending second discard survives restart");
 var undo=await coordinator.UndoAsync(initial.Player.Id);Check(undo.Accepted&&Outcome(undo.State)==Outcome(initial),"Undo restores hand, environment and counters");
 var again=await coordinator.ExecuteAsync(Answer(undo.State));Check(again.Accepted&&Outcome(again.State)==Outcome(first.State),"Restored response replay matches");
 Check(again.State.Cards[again.State.MainScheme.CardId].Counters["delay"]==5&&again.State.Zones[Zone.Environments].Single()==environment,"Delay and physical environment preserved");
});
MarvelChampions.Local.Continuity.BotSessionChecks.Register(engine, Test, Check);
var results=new List<object>();var failures=0;foreach(var(name,run)in tests){try{await run();results.Add(new{name,passed=true});Console.WriteLine("PASS "+name);}catch(Exception e){failures++;results.Add(new{name,passed=false});Console.Error.WriteLine("FAIL "+name+"\n"+e);}}
var evidenceDirectory=Environment.GetEnvironmentVariable("MC_EVIDENCE_DIR")??".local/evidence";Directory.CreateDirectory(evidenceDirectory);
File.WriteAllText(Path.Combine(evidenceDirectory,"m8-continuity-tests.json"),JsonSerializer.Serialize(new{checkedAtUtc=DateTime.UtcNow,passed=failures==0,checks=results},new JsonSerializerOptions{WriteIndented=true})+"\n");Environment.ExitCode=failures==0?0:1;
