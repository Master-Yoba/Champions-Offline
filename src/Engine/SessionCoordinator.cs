using System.Text.Json.Serialization;

namespace MarvelChampions.Local.Engine;

public sealed record FocusChange(long Revision, int Seat, string Focus);
public sealed record UndoFrame(string Checkpoint,string Description,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<FocusChange>? FocusChanges = null)
{
    // Derived from the checkpoint on load, including saves made before multi-step undo.
    [JsonIgnore] public int Seat { get; init; }
}
public sealed record UndoStep(string Description,int Seat);
// StartedAt and FinishedAt (G4 History): when the game was created and when it ended; null in older saves.
// FocusChanges (B1.5): bot seat focus overrides with their revision; omitted when empty so older saves load unchanged.
public sealed record SessionCheckpoint(string Current,List<UndoFrame> Undo,DateTime SavedAt,bool Forgotten=false,DateTime? StartedAt=null,DateTime? FinishedAt=null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<FocusChange>? FocusChanges = null);

// Persist before publishing or accepting a command. Reads and reconnects never advance state.
public sealed class SessionCoordinator
{
    public const int UndoLimit=32;
    private const int BotFrameCap=UndoLimit*16;
    private readonly SemaphoreSlim gate=new(1,1);
    private readonly GameEngine engine;
    private readonly Func<SessionCheckpoint,Task>? persist;
    private GameState state;
    private List<UndoFrame> history;
    private List<FocusChange> focusChanges;
    public bool Forgotten { get; private set; }
    public DateTime SavedAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public Exception? LastDeliveryError { get; private set; }
    public SessionCoordinator(GameEngine engine,GameState initial,Func<SessionCheckpoint,Task>? persist=null,SessionCheckpoint? saved=null)
    {
        this.engine=engine;this.persist=persist;state=engine.Restore(saved?.Current??engine.Checkpoint(initial));history=saved?.Undo.ToList()??[];focusChanges=saved?.FocusChanges?.ToList()??[];SavedAt=saved?.SavedAt??DateTime.UtcNow;Forgotten=saved?.Forgotten??false;
        StartedAt=saved is null?SavedAt:saved.StartedAt;FinishedAt=saved?.FinishedAt??(saved is null&&state.Phase==Phase.GameOver?SavedAt:null);
        var hasBots=state.Setup.HasBots;
        if(!hasBots&&history.Count>UndoLimit)throw new InvalidDataException("Undo history exceeds supported limit");
        if(hasBots&&history.Count>BotFrameCap)throw new InvalidDataException("Undo history exceeds supported limit");
        for(int i=0;i<history.Count;i++)
        {
            var frame=history[i];
            var previous=engine.Restore(frame.Checkpoint);
            if(previous.GameId!=state.GameId||!previous.Players.Select(p=>p.Id).SequenceEqual(state.Players.Select(p=>p.Id))||previous.Revision>=state.Revision)
                throw new InvalidDataException("Undo history belongs to another game or revision");
            history[i]=frame with { Seat=previous.CurrentPlayer+1 };
            if (i==history.Count-1) state.PreviousCheckpoint=PlaybackSource(previous,state,frame);
        }
        if(hasBots&&history.Count(f=>!state.Setup.IsBotSeat(f.Seat-1))>UndoLimit)
            throw new InvalidDataException("Undo history exceeds supported limit");
    }

    // Only the latest committed villain-phase transition can play. Undo points to an
    // older history frame, and the next command starts a new sequence from there.
    private static string? PlaybackSource(GameState previous, GameState next, UndoFrame? frame)
    {
        if (previous.Phase != Phase.Villain || next.Revision != previous.Revision+1 ||
            next.Commands.LastOrDefault()?.Command.Kind == CommandKind.Undo) return null;
        return frame?.Checkpoint;
    }
    private GameState Copy(GameState value)
    {
        var copy=engine.Restore(engine.Checkpoint(value));
        if(copy.Phase!=Phase.GameOver)
        {
            var visible = value.Setup.HasBots
                ? history.Where(f=>!value.Setup.IsBotSeat(f.Seat-1))
                : history;
            copy.UndoHistory=visible.Reverse().Select(f=>new UndoStep(f.Description,f.Seat)).ToArray();
        }
        copy.PreviousCheckpoint=value.PreviousCheckpoint;
        return copy;
    }
    private Dictionary<int,string> BuildBotFocuses(GameState s, List<FocusChange> changes)
    {
        var map=new Dictionary<int,string>();
        if(s.Setup.Bots is {Count:>0} bots)
            foreach(var b in bots) map[b.Seat]=b.Focus;
        foreach(var fc in changes)
            if(map.ContainsKey(fc.Seat)) map[fc.Seat]=fc.Focus;
        return map;
    }
    public async Task<Dictionary<int,string>> ReadBotFocusesAsync(CancellationToken cancellation=default)
    {
        await gate.WaitAsync(cancellation);
        try{return BuildBotFocuses(state,focusChanges);}finally{gate.Release();}
    }
    public async Task<Dictionary<int,string>> SetBotFocusAsync(int seat,string focus,CancellationToken cancellation=default)
    {
        await gate.WaitAsync(cancellation);
        try
        {
            if(Forgotten)throw new InvalidOperationException("Game was forgotten");
            if(!state.Setup.IsBotSeat(seat-1))throw new ArgumentException($"Seat {seat} is not a computer seat.");
            var nextChanges=focusChanges.Append(new FocusChange(state.Revision,seat,focus)).ToList();
            var savedAt=DateTime.UtcNow;
            if(persist is not null)await persist(Save(state,history,savedAt,false,focusOverride:nextChanges));
            focusChanges=nextChanges;SavedAt=savedAt;
            return BuildBotFocuses(state,focusChanges);
        }
        finally{gate.Release();}
    }
    public async Task<T> ReadAsync<T>(Func<GameState,T> read,CancellationToken cancellation=default){await gate.WaitAsync(cancellation);try{return read(Copy(state));}finally{gate.Release();}}
    public async Task SendAsync(Func<GameState,Task> send,CancellationToken cancellation=default){await gate.WaitAsync(cancellation);try{await send(Copy(state));}finally{gate.Release();}}
    // Rewrites the current save unchanged (its owner changed, G1).
    public async Task SaveAsync(){await gate.WaitAsync();try{if(persist is not null)await persist(Save(state,history,SavedAt,Forgotten));}finally{gate.Release();}}
    public async Task InitializeAsync(){await gate.WaitAsync();try{if(persist is not null)await persist(Save(state,history,SavedAt,false));}finally{gate.Release();}}
    private SessionCheckpoint Save(GameState value,List<UndoFrame> undo,DateTime savedAt,bool forgotten,DateTime? finished=null,List<FocusChange>? focusOverride=null)
    {
        var changes=focusOverride??focusChanges;
        return new(engine.Checkpoint(value),undo,savedAt,forgotten,StartedAt,finished??FinishedAt,changes.Count>0?changes.ToList():null);
    }
    private async Task Commit(GameState next,List<UndoFrame> undo,Func<GameState,Task>? publish,List<FocusChange>? nextFocus=null)
    {
        var savedAt=DateTime.UtcNow;var finished=FinishedAt??(next.Phase==Phase.GameOver?savedAt:null);
        var changes=nextFocus??focusChanges;
        if(persist is not null)await persist(Save(next,undo,savedAt,false,finished,changes));
        next.PreviousCheckpoint=PlaybackSource(state,next,undo.LastOrDefault());
        state=next;history=undo;focusChanges=changes;SavedAt=savedAt;FinishedAt=finished;
        if(publish is not null){try{await publish(Copy(state));LastDeliveryError=null;}catch(Exception error){LastDeliveryError=error;}}
    }
    private static List<UndoFrame> TrimHistory(GameState s, List<UndoFrame> frames)
    {
        if(!s.Setup.HasBots) return frames.TakeLast(UndoLimit).ToList();
        var list=frames.ToList();
        // Cap counts human moves (B1.5): drop oldest frames only when human frames exceed UndoLimit.
        while(list.Count(f=>!s.Setup.IsBotSeat(f.Seat-1))>UndoLimit)
        {
            var firstHuman=list.FindIndex(f=>!s.Setup.IsBotSeat(f.Seat-1));
            if(firstHuman<0) break;
            list.RemoveRange(0,firstHuman+1);
        }
        if(list.Count>BotFrameCap) list=list.TakeLast(BotFrameCap).ToList();
        return list;
    }
    private string Describe(Command c)=>c.Kind switch{
        CommandKind.InitiatePlay=>"Start playing "+engine.Definition(state,c.SourceId!).Name,
        CommandKind.PlayCard=>"Pay for "+engine.Definition(state,c.SourceId!).Name,
        CommandKind.ChangeForm=>"Change form",CommandKind.EndTurn=>"End turn",CommandKind.ConfirmDiscard=>"Finish player phase",
        CommandKind.Choose=>"Resolve a choice",CommandKind.Interrupt=>"Resolve an interrupt",CommandKind.Defend=>"Resolve defense",
        CommandKind.Acknowledge=>"Continue villain phase",CommandKind.DiscardCard=>"Discard a card",CommandKind.UseAbility=>"Use an ability",
        CommandKind.AllyAttack=>"Ally attack",CommandKind.AllyThwart=>"Ally thwart",CommandKind.CancelPayment=>"Cancel payment",_=>c.Kind.ToString()};
    public async Task<Transition> ExecuteAsync(Command command,Func<GameState,Task>? publish=null,CancellationToken cancellation=default)
    {
        await gate.WaitAsync(cancellation);
        try{
            if(Forgotten)return new(false,Copy(state),"Game was forgotten");
            var result=engine.Apply(state,command);
            if(result.Accepted)
            {
                var frameChanges=focusChanges.Count>0?focusChanges.ToList():null;
                var frame=new UndoFrame(engine.Checkpoint(state),Describe(command),frameChanges){ Seat=state.CurrentPlayer+1 };
                var undo=TrimHistory(state,history.Append(frame).ToList());
                await Commit(result.State,undo,publish);
            }
            return result with {State=Copy(state)};
        }finally{gate.Release();}
    }
    public async Task ForgetAsync(CancellationToken cancellation=default)
    {
        await gate.WaitAsync(cancellation);try{var at=DateTime.UtcNow;if(persist is not null)await persist(Save(state,history,at,true));Forgotten=true;SavedAt=at;}finally{gate.Release();}
    }
    public async Task<Transition> UndoAsync(string playerId,long? expectedRevision=null,Func<GameState,Task>? publish=null,CancellationToken cancellation=default,int steps=1)
    {
        await gate.WaitAsync(cancellation);
        try{
            var hasBots=state.Setup.HasBots;
            var playerIdx=state.Players.FindIndex(p=>p.Id==playerId);
            var validActor=hasBots?(playerIdx>=0&&!state.Setup.IsBotSeat(playerIdx)):playerId==state.Player.Id;
            if(Forgotten||!validActor||expectedRevision is not null&&expectedRevision!=state.Revision)return new(false,Copy(state),"Stale state or wrong player");
            if(state.Phase==Phase.GameOver||steps<1)return new(false,Copy(state),"No supported action to undo");

            int targetIndex;
            if(!hasBots)
            {
                if(steps>history.Count)return new(false,Copy(state),"No supported action to undo");
                targetIndex=history.Count-steps;
            }
            else
            {
                // Human-level undo (B1.5): rewind to before the steps-th most recent human command.
                var humanIndices=new List<int>();
                for(var i=0;i<history.Count;i++)
                    if(!state.Setup.IsBotSeat(history[i].Seat-1)) humanIndices.Add(i);
                if(steps>humanIndices.Count)return new(false,Copy(state),"No supported action to undo");
                targetIndex=humanIndices[^steps];
            }

            var targetFrame=history[targetIndex];
            var next=engine.Restore(targetFrame.Checkpoint);
            // Preserve monotonic transport revisions and diagnostic command history. Never reuse a decision ID after undo.
            next.Revision=state.Revision+1;next.Commands=state.Commands.ToList();next.Commands.Add(new(next.Revision,new(CommandKind.Undo,playerId,ExpectedRevision:state.Revision),next.Random.Position));
            next.NextId=Math.Max(next.NextId,state.NextId);
            if(next.Decision is {} d){var id=Operations.NextId(next);next.Decision=d with{Id=id,Options=d.Options.Select((o,i)=>o with{Id=id+":"+i}).ToList()};}
            if(next.Payment is {} p)next.Payment=p with{Id=Operations.NextId(next)};
            if(next.Window is {} w)w.Id=Operations.NextId(next);
            if(next.Activation is {} a)a.Id=Operations.NextId(next);
            if(next.Acknowledgment is {} ack)next.Acknowledgment=ack with{Id=Operations.NextId(next)};
            var restoredFocus=targetFrame.FocusChanges?.ToList()??[];
            await Commit(next,history.Take(targetIndex).ToList(),publish,restoredFocus);
            return new(true,Copy(state),null);
        }finally{gate.Release();}
    }
}
